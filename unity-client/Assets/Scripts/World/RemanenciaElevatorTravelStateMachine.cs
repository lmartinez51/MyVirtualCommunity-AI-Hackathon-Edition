using System;

namespace MyVirtualCommunity.Client.World
{
    public enum ElevatorTravelState
    {
        IdleAtLower,
        IdleAtUpper,
        DoorsOpening,
        DoorsOpen,
        DoorsClosing,
        PreparingToMove,
        MovingUp,
        MovingDown,
        Arriving,
        Faulted
    }

    /// <summary>
    /// Pure C# deterministic travel trajectory and state machine for Bay 1 South's two-stop elevator.
    /// Zero Unity dependencies so every endpoint, interpolation, monotonicity, dispatch, and fault
    /// invariant can be rigorously verified in EditMode.
    ///
    /// Authoritative cabin root Y datum (deck underside):
    ///   - Lower stop: -50.000 m
    ///   - Upper stop: -46.440 m
    ///   - Total travel: 3.560 m
    ///   - Default duration: 5.0 s
    ///   - Profile: cubic smoothstep f(t) = 3t^2 - 2t^3 (monotonic, zero overshoot, exact endpoint snap)
    /// </summary>
    public sealed class RemanenciaElevatorTravelStateMachine
    {
        public const float LowerStopY = RemanenciaElevatorDoorInterlock.LowerStopCabinRootY; // -50.000f
        public const float UpperStopY = RemanenciaElevatorDoorInterlock.UpperStopCabinRootY; // -46.440f
        public const float TotalTravelDistanceMeters = UpperStopY - LowerStopY;             //   3.560f
        public const float DefaultTravelDurationSeconds = 5.0f;
        public const float StopToleranceMeters = RemanenciaElevatorDoorInterlock.StopToleranceMeters; // 0.002f

        private float travelDurationSeconds;
        private float startY;
        private float targetY;
        private float elapsedSeconds;

        public ElevatorTravelState State { get; private set; }
        public ElevatorLandingId CurrentStop { get; private set; }
        public ElevatorLandingId? PendingDestination { get; private set; }
        public bool OpenDoorsOnArrival { get; private set; }
        public float CurrentCabinY { get; private set; }
        public float NormalizedProgress => travelDurationSeconds > 0f ? Math.Max(0f, Math.Min(1f, elapsedSeconds / travelDurationSeconds)) : 1f;
        public string FaultReason { get; private set; } = string.Empty;

        public float TravelDurationSeconds
        {
            get => travelDurationSeconds;
            set => travelDurationSeconds = value > 0.25f ? value : DefaultTravelDurationSeconds;
        }

        public bool HasActiveTravelRequest => PendingDestination.HasValue;
        public bool IsMoving => State == ElevatorTravelState.MovingUp || State == ElevatorTravelState.MovingDown;
        public bool IsPhysicallyInTransit => State == ElevatorTravelState.MovingUp ||
                                             State == ElevatorTravelState.MovingDown ||
                                             State == ElevatorTravelState.Arriving;
        public bool IsPreparingDeparture => PendingDestination.HasValue &&
                                            (State == ElevatorTravelState.DoorsClosing ||
                                             State == ElevatorTravelState.PreparingToMove);
        // Implementation 07.32: Manual or automatic door closure without an explicit destination request
        // is NEVER busy / in transit. Only active transit or explicit departure preparation is busy.
        public bool IsBusy => IsPhysicallyInTransit || IsPreparingDeparture;

        public RemanenciaElevatorTravelStateMachine(
            float initialCabinRootY = LowerStopY,
            float travelDurationSeconds = DefaultTravelDurationSeconds)
        {
            this.travelDurationSeconds = travelDurationSeconds > 0.25f ? travelDurationSeconds : DefaultTravelDurationSeconds;
            CurrentCabinY = initialCabinRootY;
            if (RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(initialCabinRootY, out ElevatorLandingId stop))
            {
                CurrentStop = stop;
                State = stop == ElevatorLandingId.Lower ? ElevatorTravelState.IdleAtLower : ElevatorTravelState.IdleAtUpper;
            }
            else
            {
                TriggerFault($"Initial cabin position Y={initialCabinRootY:F4} is outside valid endpoint tolerance.");
            }
        }

        public static float GetStopY(ElevatorLandingId stop)
        {
            return stop == ElevatorLandingId.Lower ? LowerStopY : UpperStopY;
        }

        public static float EvaluateSmoothstep(float normalizedT)
        {
            float t = Math.Max(0f, Math.Min(1f, normalizedT));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Queues a deterministic two-stop trip if idle at the opposite endpoint.
        /// Rejects duplicate, same-floor, mid-travel, or faulted requests without reversing or corrupting active trips.
        /// </summary>
        public bool RequestTrip(ElevatorLandingId destination, float actualCabinY, bool openDoorsOnArrival = true)
        {
            if (State == ElevatorTravelState.Faulted) return false;
            if (IsBusy) return false;
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(actualCabinY, out ElevatorLandingId actualStop))
            {
                TriggerFault($"Cannot dispatch: cabin Y={actualCabinY:F4} is not at a recognized stop.");
                return false;
            }
            if (destination == actualStop) return false;

            CurrentStop = actualStop;
            CurrentCabinY = actualCabinY;
            PendingDestination = destination;
            OpenDoorsOnArrival = openDoorsOnArrival;
            State = ElevatorTravelState.DoorsClosing;
            return true;
        }

        public void CancelPendingTripDueToObstruction()
        {
            if (PendingDestination.HasValue &&
                (State == ElevatorTravelState.DoorsClosing || State == ElevatorTravelState.PreparingToMove))
            {
                PendingDestination = null;
                OpenDoorsOnArrival = false;
                State = ElevatorTravelState.DoorsOpen;
            }
        }

        public bool CancelPendingDeparture(ElevatorDoorState resultingDoorState)
        {
            if (!IsPreparingDeparture) return false;
            PendingDestination = null;
            OpenDoorsOnArrival = false;
            SyncIdleDoorState(resultingDoorState);
            return true;
        }

        /// <summary>
        /// Transitions from DoorsClosing/PreparingToMove into MovingUp or MovingDown ONLY when
        /// the authoritative door interlock confirms all 9 departure conditions.
        /// </summary>
        public bool TryBeginTravel(RemanenciaElevatorDoorInterlock interlock, bool anyThresholdObstructed, float actualCabinY)
        {
            if (State == ElevatorTravelState.Faulted || !PendingDestination.HasValue || interlock == null)
            {
                return false;
            }
            if (anyThresholdObstructed) return false;
            if (!interlock.CanCabinDepart()) return false;
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(actualCabinY, out ElevatorLandingId actualStop))
            {
                TriggerFault($"Departure aborted: cabin Y={actualCabinY:F4} out of endpoint tolerance.");
                return false;
            }

            ElevatorLandingId dest = PendingDestination.Value;
            if (dest == actualStop)
            {
                PendingDestination = null;
                State = actualStop == ElevatorLandingId.Lower ? ElevatorTravelState.IdleAtLower : ElevatorTravelState.IdleAtUpper;
                return false;
            }

            State = ElevatorTravelState.PreparingToMove;
            startY = GetStopY(actualStop);
            targetY = GetStopY(dest);
            CurrentCabinY = startY;
            elapsedSeconds = 0f;
            State = targetY > startY ? ElevatorTravelState.MovingUp : ElevatorTravelState.MovingDown;
            return true;
        }

        /// <summary>
        /// Advances the analytical smoothstep trajectory by deltaSeconds and outputs the exact
        /// per-frame vertical displacement (deltaY) and arrival signal.
        /// </summary>
        public bool StepTravel(float deltaSeconds, out float targetCabinY, out float deltaY, out bool arrived)
        {
            targetCabinY = CurrentCabinY;
            deltaY = 0f;
            arrived = false;

            if (!IsMoving || State == ElevatorTravelState.Faulted) return false;
            if (deltaSeconds <= 0f) return false;

            float prevY = CurrentCabinY;
            elapsedSeconds = Math.Min(travelDurationSeconds, elapsedSeconds + deltaSeconds);
            float t = elapsedSeconds / travelDurationSeconds;
            float nextY = t >= 1f
                ? targetY // Explicit exact endpoint snap (zero accumulated drift)
                : startY + (targetY - startY) * EvaluateSmoothstep(t);

            targetCabinY = nextY;
            deltaY = nextY - prevY;
            CurrentCabinY = nextY;

            if (t >= 1f)
            {
                State = ElevatorTravelState.Arriving;
                arrived = true;
            }
            return true;
        }

        /// <summary>
        /// Confirms physical arrival strictly from the actual cabin transform position within +/- 2 mm.
        /// </summary>
        public bool ConfirmArrival(float actualCabinY, out ElevatorLandingId arrivedStop)
        {
            arrivedStop = CurrentStop;
            if (State != ElevatorTravelState.Arriving || !PendingDestination.HasValue)
            {
                return false;
            }

            ElevatorLandingId expected = PendingDestination.Value;
            float expectedY = GetStopY(expected);
            if (Math.Abs(actualCabinY - expectedY) > StopToleranceMeters)
            {
                TriggerFault($"Arrival verification failed: expected Y={expectedY:F3}, actual Y={actualCabinY:F4}.");
                return false;
            }

            CurrentStop = expected;
            CurrentCabinY = expectedY;
            arrivedStop = expected;
            PendingDestination = null;
            State = expected == ElevatorLandingId.Lower ? ElevatorTravelState.IdleAtLower : ElevatorTravelState.IdleAtUpper;
            return true;
        }

        public void SyncIdleDoorState(ElevatorDoorState activeDoorState)
        {
            if (State == ElevatorTravelState.Faulted || IsBusy) return;
            switch (activeDoorState)
            {
                case ElevatorDoorState.Opening:
                case ElevatorDoorState.Blocked:
                    State = ElevatorTravelState.DoorsOpening;
                    break;
                case ElevatorDoorState.Open:
                    State = ElevatorTravelState.DoorsOpen;
                    break;
                case ElevatorDoorState.Closing:
                    State = ElevatorTravelState.DoorsClosing;
                    break;
                default:
                    State = CurrentStop == ElevatorLandingId.Lower
                        ? ElevatorTravelState.IdleAtLower
                        : ElevatorTravelState.IdleAtUpper;
                    break;
            }
        }

        public void TriggerFault(string reason)
        {
            State = ElevatorTravelState.Faulted;
            PendingDestination = null;
            OpenDoorsOnArrival = false;
            FaultReason = reason ?? "Unspecified elevator fault";
        }

        /// <summary>
        /// Implementation 07.31: Verified endpoint recovery acknowledgment.
        /// Succeeds ONLY when cabin is stationary within +/-2mm of a recognized endpoint,
        /// all three door assemblies are closed/locked with enabled colliders, and no
        /// threshold obstruction is active. Never opens doors or relocates a mid-shaft cabin.
        /// </summary>
        public bool TryAcknowledgeRecovery(
            float actualCabinY,
            RemanenciaElevatorDoorInterlock interlock,
            bool anyThresholdObstructed,
            out ElevatorLandingId recoveredStop,
            out string reason)
        {
            recoveredStop = CurrentStop;

            if (IsMoving)
            {
                reason = "Recovery rejected: cabin is currently moving.";
                return false;
            }
            if (interlock == null)
            {
                reason = "Recovery rejected: door interlock is null.";
                return false;
            }
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(actualCabinY, out ElevatorLandingId stop))
            {
                reason = $"Recovery rejected: cabin Y={actualCabinY:F4} is between floors or outside +/-2mm endpoint tolerance.";
                return false;
            }
            if (anyThresholdObstructed)
            {
                reason = $"Recovery rejected: threshold obstruction active at {stop}.";
                return false;
            }
            if (!interlock.CanCabinDepart())
            {
                reason = "Recovery rejected: doors are not all closed/locked with enabled solid colliders.";
                return false;
            }

            CurrentStop = stop;
            CurrentCabinY = GetStopY(stop);
            PendingDestination = null;
            OpenDoorsOnArrival = false;
            FaultReason = string.Empty;
            State = stop == ElevatorLandingId.Lower ? ElevatorTravelState.IdleAtLower : ElevatorTravelState.IdleAtUpper;
            recoveredStop = stop;
            reason = $"Recovered cleanly at verified {stop} stop (Y={CurrentCabinY:F3}).";
            return true;
        }
    }
}
