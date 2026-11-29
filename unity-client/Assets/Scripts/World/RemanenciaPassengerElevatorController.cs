using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Authoritative runtime vertical movement and synchronized passenger transport controller for Bay 1 South.
    /// Runs at DefaultExecutionOrder(-50) strictly before FirstPersonPlayer.Update() (order 0).
    ///
    /// Synchronized CharacterController.Move() transport protocol (zero transform teleport, zero reparenting):
    ///   - Ascent (deltaY > 0): Player CharacterController.Move(+deltaY) executes FIRST (via FirstPersonPlayer
    ///     pulling pending delta inside HandleMovement, or LateUpdate fallback for standalone test CCs),
    ///     followed immediately by cabinRoot ascent + Physics.SyncTransforms(). Rising deck never clips player.
    ///   - Descent (deltaY < 0): cabinRoot descends FIRST + Physics.SyncTransforms(), followed by
    ///     CharacterController.Move(deltaY - 0.005f) keeping the capsule seated smoothly on the deck.
    ///   - Empty dispatch works cleanly when registeredPassenger == null.
    ///
    /// Strictly Bay 1 only: never references or affects Bay 2 (North).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class RemanenciaPassengerElevatorController : MonoBehaviour
    {
        [Header("Authoritative Bay 1 References")]
        public Transform cabinRoot;
        public RemanenciaElevatorDoorController doorController;

        [Header("Movement Profile (Single Source of Truth)")]
        public float travelDurationSeconds = RemanenciaElevatorTravelStateMachine.DefaultTravelDurationSeconds;

        // Clear cabin interior bounds used to validate genuine physical boarding
        public const float CabinInteriorMinX = 1.350f;
        public const float CabinInteriorMaxX = 2.980f;
        public const float CabinInteriorMinZ = 4.650f;
        public const float CabinInteriorMaxZ = 6.530f;
        public const float CabinDeckThicknessY = 0.040f;

        private RemanenciaElevatorTravelStateMachine travelMachine;
        private CharacterController registeredPassenger;
        private float latchedPassengerDeckClearanceY;
        private float pendingPassengerDeltaY;
        private bool hasPendingPassengerDelta;
        private bool hasDeferredCabinAscent;
        private float deferredCabinTargetY;
        private bool arrivalPendingAfterDeferredAscent;
        private bool isDriverFrameActive;

        public RemanenciaElevatorTravelStateMachine TravelMachine
        {
            get
            {
                EnsureInitialized();
                return travelMachine;
            }
        }

        public ElevatorTravelState CurrentState => TravelMachine.State;
        public ElevatorLandingId CurrentStop => TravelMachine.CurrentStop;
        public bool IsMoving => TravelMachine.IsMoving;
        public bool IsFaulted => TravelMachine.State == ElevatorTravelState.Faulted;
        public CharacterController RegisteredPassenger => registeredPassenger;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void Update()
        {
            StepElevator(Time.deltaTime, autoApplyStandalonePassengerInStep: false);
        }

        private void LateUpdate()
        {
            // If a standalone PlayMode CharacterController (without FirstPersonPlayer.HandleMovement) is latched,
            // finish its exact-once CharacterController.Move() transport here in LateUpdate().
            FlushUnconsumedPassengerTransport();
        }

        /// <summary>
        /// Deterministic elevator step used by Update() and automated PlayMode tests.
        /// When autoApplyStandalonePassengerInStep is true (e.g. direct test stepping), applies any
        /// unconsumed CharacterController.Move() immediately in safe order within the same step.
        /// </summary>
        public void StepElevator(float deltaSeconds, bool autoApplyStandalonePassengerInStep = false)
        {
            EnsureInitialized();
            if (cabinRoot == null || doorController == null)
            {
                TriggerFault("Missing cabinRoot or doorController reference.");
                return;
            }

            // Flush any previous frame's unconsumed transport before computing next frame
            FlushUnconsumedPassengerTransport();

            if (travelMachine.State == ElevatorTravelState.Faulted)
            {
                doorController.SetCabinMovementState(cabinRoot.position.y, moving: false);
                return;
            }

            // 1. If a trip is queued (DoorsClosing), verify doors are closed & unobstructed before departing
            if (travelMachine.State == ElevatorTravelState.DoorsClosing && travelMachine.PendingDestination.HasValue)
            {
                ElevatorLandingId curStop = travelMachine.CurrentStop;
                ElevatorDoorState activeDoorState = doorController.Interlock.GetLandingState(curStop);
                bool obstructed = doorController.IsThresholdObstructed(curStop);

                if (obstructed || activeDoorState == ElevatorDoorState.Blocked || activeDoorState == ElevatorDoorState.Opening)
                {
                    // Anti-pinch triggered during closing: abort pending departure cleanly!
                    travelMachine.CancelPendingTripDueToObstruction();
                    return;
                }

                if (activeDoorState == ElevatorDoorState.Open)
                {
                    // Initiate door closure if not yet closing
                    if (!doorController.RequestCloseForTravel())
                    {
                        travelMachine.CancelPendingTripDueToObstruction();
                        return;
                    }
                }

                if (doorController.AreAllDoorsClosedAndLockedForTravel && !obstructed)
                {
                    // All 9 departure conditions verified: latch any valid passenger physically inside cabin & depart!
                    LatchPassengerInsideCabinIfPresent();
                    if (travelMachine.TryBeginTravel(doorController.Interlock, obstructed, cabinRoot.position.y))
                    {
                        doorController.SetCabinMovementState(cabinRoot.position.y, moving: true);
                    }
                }
                return;
            }

            // 2. Active vertical travel (MovingUp or MovingDown)
            if (travelMachine.IsMoving)
            {
                // Safety invariant: all doors MUST stay closed & locked during motion
                if (doorController.Interlock.LowerOpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance ||
                    doorController.Interlock.UpperOpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance ||
                    doorController.Interlock.CabinOpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance)
                {
                    TriggerFault("Door interlock breach detected during cabin movement.");
                    return;
                }

                if (travelMachine.StepTravel(deltaSeconds, out float targetY, out float deltaY, out bool arrived))
                {
                    isDriverFrameActive = true;
                    bool hasPassenger = registeredPassenger != null && registeredPassenger.enabled;

                    if (deltaY > 0f)
                    {
                        if (hasPassenger)
                        {
                            // ASCENT WITH PASSENGER (closed-loop against CharacterController.minMoveDistance):
                            // Hold cabin until passenger CC.Move(+correctedDeltaY) executes first!
                            float correctedDeltaY = ComputeClosedLoopPassengerDeltaY(registeredPassenger, targetY, deltaY);
                            pendingPassengerDeltaY = correctedDeltaY;
                            hasPendingPassengerDelta = true;
                            deferredCabinTargetY = targetY;
                            hasDeferredCabinAscent = true;
                            arrivalPendingAfterDeferredAscent = arrived;
                        }
                        else
                        {
                            // EMPTY ASCENT: Move cabin directly
                            SetCabinRootY(targetY);
                            if (arrived) FinalizeArrival();
                        }
                    }
                    else
                    {
                        // DESCENT (with or without passenger): Move cabin DOWN first + SyncTransforms!
                        SetCabinRootY(targetY);
                        if (hasPassenger)
                        {
                            float correctedDeltaY = ComputeClosedLoopPassengerDeltaY(registeredPassenger, targetY, deltaY);
                            pendingPassengerDeltaY = correctedDeltaY;
                            hasPendingPassengerDelta = true;
                        }
                        if (arrived)
                        {
                            arrivalPendingAfterDeferredAscent = hasPassenger;
                            if (!hasPassenger) FinalizeArrival();
                        }
                    }

                    if (autoApplyStandalonePassengerInStep)
                    {
                        FlushUnconsumedPassengerTransport();
                    }
                }
                return;
            }

            // 3. Idle: keep travel state synchronized with manual door open/close state
            ElevatorDoorState idleDoorState = doorController.Interlock.GetLandingState(travelMachine.CurrentStop);
            travelMachine.SyncIdleDoorState(idleDoorState);
        }

        /// <summary>
        /// Called inside FirstPersonPlayer.HandleMovement() so passenger vertical displacement is applied
        /// through FirstPersonPlayer's single per-frame CharacterController.Move() call, exactly once.
        /// </summary>
        public bool TryConsumePassengerTransportForPlayer(
            CharacterController playerCC,
            out float deltaY,
            out bool shouldSuppressGravity,
            out bool needsDeferredCabinCommit)
        {
            deltaY = 0f;
            shouldSuppressGravity = false;
            needsDeferredCabinCommit = false;

            if (playerCC == null || registeredPassenger != playerCC) return false;
            if (!IsMoving && !hasPendingPassengerDelta) return false;

            shouldSuppressGravity = true;
            if (hasPendingPassengerDelta)
            {
                deltaY = pendingPassengerDeltaY;
                pendingPassengerDeltaY = 0f;
                hasPendingPassengerDelta = false;
                needsDeferredCabinCommit = hasDeferredCabinAscent || arrivalPendingAfterDeferredAscent;
                return true;
            }

            // Still moving with zero delta this frame (e.g., dt == 0): keep gravity suppressed cleanly.
            return true;
        }

        /// <summary>
        /// Called immediately AFTER FirstPersonPlayer's CharacterController.Move() during ascent or final arrival frame.
        /// </summary>
        public void CommitAfterPlayerMove()
        {
            if (hasDeferredCabinAscent)
            {
                SetCabinRootY(deferredCabinTargetY);
                hasDeferredCabinAscent = false;
            }
            if (arrivalPendingAfterDeferredAscent)
            {
                arrivalPendingAfterDeferredAscent = false;
                FinalizeArrival();
            }
            isDriverFrameActive = false;
        }

        private void FlushUnconsumedPassengerTransport()
        {
            if (!hasPendingPassengerDelta && !hasDeferredCabinAscent && !arrivalPendingAfterDeferredAscent)
            {
                return;
            }

            if (hasPendingPassengerDelta && registeredPassenger != null && registeredPassenger.enabled)
            {
                float dy = pendingPassengerDeltaY;
                pendingPassengerDeltaY = 0f;
                hasPendingPassengerDelta = false;

                // Exact-once real CharacterController.Move() with gentle downward seating on descent
                float appliedY = dy < 0f ? dy - 0.005f : dy;
                registeredPassenger.Move(new Vector3(0f, appliedY, 0f));
            }
            else
            {
                pendingPassengerDeltaY = 0f;
                hasPendingPassengerDelta = false;
            }

            CommitAfterPlayerMove();
        }

        // =====================================================================
        // PUBLIC DISPATCH & CONTROL API (HALL CALLS + CABIN DESTINATION)
        // =====================================================================
        public bool RequestHallCall(ElevatorLandingId hallStop, out string statusCode)
        {
            EnsureInitialized();
            if (IsFaulted)
            {
                statusCode = "faulted";
                return false;
            }
            if (travelMachine.IsBusy)
            {
                statusCode = "in_transit";
                return false;
            }

            float actualY = cabinRoot != null ? cabinRoot.position.y : RemanenciaElevatorTravelStateMachine.LowerStopY;
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(actualY, out ElevatorLandingId actualStop))
            {
                TriggerFault($"Hall call rejected: cabin Y={actualY:F4} between stops.");
                statusCode = "faulted";
                return false;
            }

            // Already at requested floor -> do NOT start a pointless movement cycle; simply toggle doors!
            if (actualStop == hallStop)
            {
                statusCode = "already_here";
                return doorController.RequestToggleLanding(hallStop);
            }

            // Cabin is at the opposite floor -> dispatch to hallStop (closing active doors first if open)
            if (travelMachine.RequestTrip(hallStop, actualY, openDoorsOnArrival: true))
            {
                ElevatorDoorState activeState = doorController.Interlock.GetLandingState(actualStop);
                if (activeState == ElevatorDoorState.Open || activeState == ElevatorDoorState.Opening)
                {
                    if (!doorController.RequestCloseForTravel())
                    {
                        travelMachine.CancelPendingTripDueToObstruction();
                        statusCode = "obstructed";
                        return false;
                    }
                }
                statusCode = "dispatched";
                return true;
            }

            statusCode = "rejected";
            return false;
        }

        public bool RequestCabinRideToOppositeFloor(CharacterController requesterCC, out string statusCode)
        {
            EnsureInitialized();
            if (IsFaulted)
            {
                statusCode = "faulted";
                return false;
            }
            if (travelMachine.IsBusy)
            {
                statusCode = "in_transit";
                return false;
            }
            if (!IsCharacterInsideCabin(requesterCC))
            {
                statusCode = "outside_cabin";
                return false;
            }

            float actualY = cabinRoot != null ? cabinRoot.position.y : RemanenciaElevatorTravelStateMachine.LowerStopY;
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(actualY, out ElevatorLandingId actualStop))
            {
                TriggerFault($"Cabin ride rejected: cabin Y={actualY:F4} between stops.");
                statusCode = "faulted";
                return false;
            }

            ElevatorLandingId dest = actualStop == ElevatorLandingId.Lower
                ? ElevatorLandingId.Upper
                : ElevatorLandingId.Lower;

            if (travelMachine.RequestTrip(dest, actualY, openDoorsOnArrival: true))
            {
                // Pre-register the validated requester as passenger (re-verified upon actual departure)
                registeredPassenger = requesterCC;
                ElevatorDoorState activeState = doorController.Interlock.GetLandingState(actualStop);
                if (activeState == ElevatorDoorState.Open || activeState == ElevatorDoorState.Opening)
                {
                    if (!doorController.RequestCloseForTravel())
                    {
                        travelMachine.CancelPendingTripDueToObstruction();
                        registeredPassenger = null;
                        statusCode = "obstructed";
                        return false;
                    }
                }
                statusCode = "dispatched";
                return true;
            }

            statusCode = "rejected";
            return false;
        }

        public void TriggerFault(string reason)
        {
            EnsureInitialized();
            travelMachine.TriggerFault(reason);
            pendingPassengerDeltaY = 0f;
            hasPendingPassengerDelta = false;
            hasDeferredCabinAscent = false;
            arrivalPendingAfterDeferredAscent = false;
            registeredPassenger = null;

            if (doorController != null && cabinRoot != null)
            {
                // Keep movement locked off and NEVER unlock doors on fault!
                doorController.SetCabinMovementState(cabinRoot.position.y, moving: false);
            }
        }

        // =====================================================================
        // PASSENGER BOARDING VALIDATION (SECTION 4.2)
        // =====================================================================
        public bool IsCharacterInsideCabin(CharacterController cc)
        {
            if (cc == null || !cc.enabled || cabinRoot == null) return false;
            Vector3 p = cc.transform.position;
            float deckTopY = cabinRoot.position.y + CabinDeckThicknessY;
            float footY = p.y + cc.center.y - cc.height * 0.5f;

            bool insideXZ = p.x >= CabinInteriorMinX && p.x <= CabinInteriorMaxX &&
                            p.z >= CabinInteriorMinZ && p.z <= CabinInteriorMaxZ;
            bool insideY = footY >= deckTopY - 0.14f && footY <= deckTopY + 0.65f;
            bool supported = cc.isGrounded || Mathf.Abs(footY - deckTopY) <= 0.14f;
            return insideXZ && insideY && supported;
        }

        private void LatchPassengerInsideCabinIfPresent()
        {
            if (registeredPassenger != null && IsCharacterInsideCabin(registeredPassenger))
            {
                RecordPassengerDeckClearance(registeredPassenger);
                return;
            }

            registeredPassenger = null;
            CharacterController[] allCCs = FindObjectsByType<CharacterController>(FindObjectsSortMode.None);
            for (int i = 0; i < allCCs.Length; i++)
            {
                if (IsCharacterInsideCabin(allCCs[i]))
                {
                    registeredPassenger = allCCs[i];
                    RecordPassengerDeckClearance(registeredPassenger);
                    return;
                }
            }
        }

        private void RecordPassengerDeckClearance(CharacterController cc)
        {
            if (cc == null || cabinRoot == null)
            {
                latchedPassengerDeckClearanceY = 0.04f;
                return;
            }
            float deckTopY = cabinRoot.position.y + CabinDeckThicknessY;
            float footY = cc.transform.position.y + cc.center.y - cc.height * 0.5f;
            latchedPassengerDeckClearanceY = Mathf.Clamp(footY - deckTopY, 0.0f, cc.skinWidth + 0.015f);
        }

        private float ComputeClosedLoopPassengerDeltaY(CharacterController cc, float targetCabinY, float rawDeltaY)
        {
            if (cc == null) return rawDeltaY;
            float targetDeckTopY = targetCabinY + CabinDeckThicknessY;
            float currentFootY = cc.transform.position.y + cc.center.y - cc.height * 0.5f;
            float desiredFootY = targetDeckTopY + latchedPassengerDeckClearanceY;
            float closedLoopDeltaY = desiredFootY - currentFootY;

            // Clamp closed-loop correction so single-frame displacement stays smooth and physically coherent
            float maxMag = Mathf.Max(Mathf.Abs(rawDeltaY) * 4.0f, 0.06f);
            return Mathf.Clamp(closedLoopDeltaY, -maxMag, maxMag);
        }

        private void SetCabinRootY(float newY)
        {
            if (cabinRoot == null) return;
            Vector3 pos = cabinRoot.position;
            pos.y = newY;
            cabinRoot.position = pos;
            Physics.SyncTransforms();
        }

        private void FinalizeArrival()
        {
            if (cabinRoot == null || doorController == null) return;
            bool openOnArrival = travelMachine.OpenDoorsOnArrival;

            if (travelMachine.ConfirmArrival(cabinRoot.position.y, out ElevatorLandingId arrivedStop))
            {
                // Snap exact datum, confirm endpoint, unlock ONLY arrivedStop, keep nondestination locked!
                SetCabinRootY(RemanenciaElevatorTravelStateMachine.GetStopY(arrivedStop));
                doorController.allowUpperLandingOperation = true;
                doorController.SetCabinMovementState(cabinRoot.position.y, moving: false);
                registeredPassenger = null;

                if (openOnArrival)
                {
                    doorController.RequestOpenLanding(arrivedStop);
                }
            }
            else
            {
                registeredPassenger = null;
                doorController.SetCabinMovementState(cabinRoot.position.y, moving: false);
            }
        }

        private void EnsureInitialized()
        {
            if (travelMachine != null) return;
            if (doorController == null) doorController = GetComponent<RemanenciaElevatorDoorController>();
            if (cabinRoot == null && doorController != null) cabinRoot = doorController.cabinRoot;

            float initialY = cabinRoot != null ? cabinRoot.position.y : RemanenciaElevatorTravelStateMachine.LowerStopY;
            travelMachine = new RemanenciaElevatorTravelStateMachine(initialY, travelDurationSeconds);

            if (doorController != null)
            {
                // Upper landing operation is enabled in 07.30, still strictly gated by +/-2mm endpoint interlock!
                doorController.allowUpperLandingOperation = true;
                doorController.Interlock.AllowUpperLandingOperation = true;
                doorController.SetCabinMovementState(initialY, moving: false);
            }
        }
    }
}
