using System;
using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Authoritative runtime vertical movement, synchronized passenger transport, lifecycle,
    /// and recovery controller for Bay 1 South's two-stop passenger elevator.
    /// Runs at DefaultExecutionOrder(-50) strictly before FirstPersonPlayer.Update() (order 0).
    ///
    /// Implementation 07.30 + 07.30B:
    ///   - Exact two-stop travel (-50.000 <-> -46.440, 3.560m, 5.0s smoothstep).
    ///   - Closed-loop CharacterController.Move() synchronized transport (zero teleport, zero reparenting,
    ///     verified <= 0.48mm bidirectional slippage with actual FirstPersonPlayer).
    ///
    /// Implementation 07.31:
    ///   - Deterministic startup validation (endpoint, door states, colliders, references, duplicate controller guard).
    ///   - Verified endpoint recovery acknowledgment (never opens doors, never relocates mid-shaft).
    ///   - Pause/resume freeze (Time.timeScale == 0, OnApplicationPause, SetPaused).
    ///   - Scene unload & OnDisable/OnDestroy cleanup (zero dangling references or dirty scene writes).
    ///   - Graceful passenger disappearance/disablement handling (releases latch, completes empty dispatch).
    ///   - Authoritative mechanical audio events (departure, motor loop, verified arrival, fault, pause).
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
        private bool isInitialized;
        private bool isApplicationPaused;
        private bool isExternallyPaused;
        private bool lastReportedPaused;
        private bool lastReportedMotorRunning;

        public event Action<ElevatorLandingId, ElevatorLandingId> OnDepartureAuthorized;
        public event Action<bool> OnMotorRunningChanged;
        public event Action<ElevatorLandingId> OnArrivalConfirmed;
        public event Action<string> OnFaultEntered;
        public event Action<bool> OnPauseStateChanged;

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
        public bool IsPhysicallyInTransit => TravelMachine.IsPhysicallyInTransit;
        public bool IsPreparingDeparture => TravelMachine.IsPreparingDeparture;
        public bool HasActiveTravelRequest => TravelMachine.HasActiveTravelRequest;
        public bool IsFaulted => TravelMachine.State == ElevatorTravelState.Faulted;
        public bool IsPaused => isApplicationPaused || isExternallyPaused || Time.timeScale <= 0f;
        public bool IsInitialized => isInitialized;
        public string LastFaultReason => travelMachine != null ? travelMachine.FaultReason : string.Empty;
        public CharacterController RegisteredPassenger => registeredPassenger;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            SyncPauseState();
        }

        private void OnDisable()
        {
            // Stop motor audio and clear transient per-frame transport state without mutating cabin transform or scene!
            NotifyMotorRunningIfChanged(false);
            ClearPendingTransportBuffers(releasePassenger: true, logReason: "Controller disabled");
        }

        private void OnDestroy()
        {
            NotifyMotorRunningIfChanged(false);
            ClearPendingTransportBuffers(releasePassenger: true, logReason: "Controller destroyed / scene unloaded");
            OnDepartureAuthorized = null;
            OnMotorRunningChanged = null;
            OnArrivalConfirmed = null;
            OnFaultEntered = null;
            OnPauseStateChanged = null;
            Debug.Log("[RemanenciaElevator] Lifecycle cleanup completed on destroy/unload (zero persistent save writes).");
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            isApplicationPaused = pauseStatus;
            SyncPauseState();
        }

        private void Update()
        {
            SyncPauseState();
            if (IsPaused) return;
            StepElevator(Time.deltaTime, autoApplyStandalonePassengerInStep: false);
        }

        private void LateUpdate()
        {
            if (IsPaused) return;
            FlushUnconsumedPassengerTransport();
        }

        public void SetPaused(bool paused)
        {
            isExternallyPaused = paused;
            SyncPauseState();
        }

        /// <summary>
        /// Deterministic elevator step used by Update() and automated PlayMode tests.
        /// </summary>
        public void StepElevator(float deltaSeconds, bool autoApplyStandalonePassengerInStep = false)
        {
            EnsureInitialized();
            if (IsPaused || deltaSeconds <= 0f) return;

            if (cabinRoot == null || doorController == null || !doorController.HasValidReferences())
            {
                TriggerFault("Missing required cabinRoot or door assembly reference during step.");
                return;
            }

            // Flush any previous frame's unconsumed transport before computing next frame
            FlushUnconsumedPassengerTransport();

            if (travelMachine.State == ElevatorTravelState.Faulted)
            {
                doorController.SetFaultLock(true);
                NotifyMotorRunningIfChanged(false);
                return;
            }

            // 1. If a trip is queued (DoorsClosing), verify doors are closed & unobstructed before departing
            if (travelMachine.State == ElevatorTravelState.DoorsClosing && travelMachine.PendingDestination.HasValue)
            {
                ElevatorLandingId curStop = travelMachine.CurrentStop;
                ElevatorLandingId targetStop = travelMachine.PendingDestination.Value;
                ElevatorDoorState activeDoorState = doorController.Interlock.GetLandingState(curStop);
                bool obstructed = doorController.IsThresholdObstructed(curStop);

                if (obstructed || activeDoorState == ElevatorDoorState.Blocked || activeDoorState == ElevatorDoorState.Opening)
                {
                    travelMachine.CancelPendingTripDueToObstruction();
                    ReleasePassenger("Departure aborted due to threshold anti-pinch obstruction");
                    return;
                }

                if (activeDoorState == ElevatorDoorState.Open)
                {
                    if (!doorController.RequestCloseForTravel())
                    {
                        travelMachine.CancelPendingTripDueToObstruction();
                        ReleasePassenger("Door closure for travel rejected");
                        return;
                    }
                }

                if (doorController.AreAllDoorsClosedAndLockedForTravel && !obstructed)
                {
                    LatchPassengerInsideCabinIfPresent();
                    if (travelMachine.TryBeginTravel(doorController.Interlock, obstructed, cabinRoot.position.y))
                    {
                        doorController.SetCabinMovementState(cabinRoot.position.y, moving: true);
                        Debug.Log($"[RemanenciaElevator] Departure authorized: {curStop} -> {targetStop} (passenger={(registeredPassenger != null ? registeredPassenger.name : "empty")}).");
                        OnDepartureAuthorized?.Invoke(curStop, targetStop);
                        NotifyMotorRunningIfChanged(true);
                    }
                }
                return;
            }

            // 2. Active vertical travel (MovingUp or MovingDown)
            if (travelMachine.IsMoving)
            {
                // Safety invariant A: all doors MUST stay closed & locked with active colliders during motion
                if (doorController.Interlock.LowerOpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance ||
                    doorController.Interlock.UpperOpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance ||
                    doorController.Interlock.CabinOpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance ||
                    !doorController.cabinDoors.AreCollidersEnabled() ||
                    !doorController.lowerLandingDoors.AreCollidersEnabled() ||
                    !doorController.upperLandingDoors.AreCollidersEnabled())
                {
                    TriggerFault("Door interlock or collider breach detected during cabin movement.");
                    return;
                }

                // Safety invariant B: detect unexpected external cabin transform tampering during travel
                if (Mathf.Abs(cabinRoot.position.y - travelMachine.CurrentCabinY) > 0.15f)
                {
                    TriggerFault($"Cabin transform diverged unexpectedly during travel (actual={cabinRoot.position.y:F4}, expected={travelMachine.CurrentCabinY:F4}).");
                    return;
                }

                // Safety invariant C: gracefully handle passenger disablement or destruction mid-travel
                ValidateRegisteredPassengerOrRelease();

                if (travelMachine.StepTravel(deltaSeconds, out float targetY, out float deltaY, out bool arrived))
                {
                    isDriverFrameActive = true;
                    bool hasPassenger = IsRegisteredPassengerAliveAndActive();

                    if (deltaY > 0f)
                    {
                        if (hasPassenger)
                        {
                            float correctedDeltaY = ComputeClosedLoopPassengerDeltaY(registeredPassenger, targetY, deltaY);
                            pendingPassengerDeltaY = correctedDeltaY;
                            hasPendingPassengerDelta = true;
                            deferredCabinTargetY = targetY;
                            hasDeferredCabinAscent = true;
                            arrivalPendingAfterDeferredAscent = arrived;
                        }
                        else
                        {
                            SetCabinRootY(targetY);
                            if (arrived) FinalizeArrival();
                        }
                    }
                    else
                    {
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
            NotifyMotorRunningIfChanged(false);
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

            if (IsPaused || IsFaulted) return false;
            if (playerCC == null || !playerCC.enabled || !playerCC.gameObject.activeInHierarchy) return false;
            if (registeredPassenger != playerCC) return false;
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

            ValidateRegisteredPassengerOrRelease();

            if (hasPendingPassengerDelta && IsRegisteredPassengerAliveAndActive())
            {
                float dy = pendingPassengerDeltaY;
                pendingPassengerDeltaY = 0f;
                hasPendingPassengerDelta = false;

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
        // PUBLIC DISPATCH, FAULT & RECOVERY API
        // =====================================================================
        public bool RequestHallCall(ElevatorLandingId hallStop, out string statusCode)
        {
            EnsureInitialized();
            if (!isInitialized || !isActiveAndEnabled)
            {
                statusCode = "uninitialized";
                return false;
            }
            if (IsPaused)
            {
                statusCode = "paused";
                return false;
            }
            if (IsFaulted)
            {
                statusCode = "faulted";
                return false;
            }
            if (travelMachine.IsPhysicallyInTransit)
            {
                statusCode = "in_transit";
                return false;
            }
            if (travelMachine.IsPreparingDeparture)
            {
                statusCode = "preparing_departure";
                return false;
            }
            if (cabinRoot == null || doorController == null || !doorController.HasValidReferences())
            {
                TriggerFault("Hall call rejected: missing cabinRoot or door assembly references.");
                statusCode = "faulted";
                return false;
            }

            float actualY = cabinRoot.position.y;
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(actualY, out ElevatorLandingId actualStop))
            {
                TriggerFault($"Hall call rejected: cabin Y={actualY:F4} between stops.");
                statusCode = "faulted";
                return false;
            }

            if (actualStop == hallStop)
            {
                statusCode = "already_here";
                return doorController.RequestToggleLanding(hallStop);
            }

            if (doorController.IsThresholdObstructed(actualStop))
            {
                statusCode = "obstructed";
                return false;
            }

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
            if (!isInitialized || !isActiveAndEnabled)
            {
                statusCode = "uninitialized";
                return false;
            }
            if (IsPaused)
            {
                statusCode = "paused";
                return false;
            }
            if (IsFaulted)
            {
                statusCode = "faulted";
                return false;
            }
            if (travelMachine.IsPhysicallyInTransit)
            {
                statusCode = "in_transit";
                return false;
            }
            if (travelMachine.IsPreparingDeparture)
            {
                statusCode = "preparing_departure";
                return false;
            }
            if (!IsCharacterInsideCabin(requesterCC))
            {
                statusCode = "outside_cabin";
                return false;
            }
            if (cabinRoot == null || doorController == null || !doorController.HasValidReferences())
            {
                TriggerFault("Cabin ride rejected: missing cabinRoot or door assembly references.");
                statusCode = "faulted";
                return false;
            }

            float actualY = cabinRoot.position.y;
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(actualY, out ElevatorLandingId actualStop))
            {
                TriggerFault($"Cabin ride rejected: cabin Y={actualY:F4} between stops.");
                statusCode = "faulted";
                return false;
            }

            if (doorController.IsThresholdObstructed(actualStop))
            {
                statusCode = "obstructed";
                return false;
            }

            ElevatorLandingId dest = actualStop == ElevatorLandingId.Lower
                ? ElevatorLandingId.Upper
                : ElevatorLandingId.Lower;

            if (travelMachine.RequestTrip(dest, actualY, openDoorsOnArrival: true))
            {
                registeredPassenger = requesterCC;
                RecordPassengerDeckClearance(requesterCC);
                ElevatorDoorState activeState = doorController.Interlock.GetLandingState(actualStop);
                if (activeState == ElevatorDoorState.Open || activeState == ElevatorDoorState.Opening)
                {
                    if (!doorController.RequestCloseForTravel())
                    {
                        travelMachine.CancelPendingTripDueToObstruction();
                        ReleasePassenger("Cabin departure blocked by threshold obstruction");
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

        public bool CancelPendingDepartureForManualDoorReopen()
        {
            EnsureInitialized();
            if (!travelMachine.IsPreparingDeparture || doorController == null) return false;
            ElevatorLandingId curStop = travelMachine.CurrentStop;
            ReleasePassenger("Manual door reopen cancelled pending departure");
            travelMachine.CancelPendingDeparture(doorController.Interlock.GetLandingState(curStop));
            return true;
        }

        /// <summary>
        /// Implementation 07.31: Verified endpoint recovery acknowledgment.
        /// Never opens doors and never relocates a mid-shaft cabin.
        /// </summary>
        public bool TryAcknowledgeRecovery(out string message)
        {
            EnsureInitialized();
            if (cabinRoot == null || doorController == null || !doorController.HasValidReferences())
            {
                message = "Recovery rejected: missing cabinRoot or door assembly reference.";
                Debug.LogWarning($"[RemanenciaElevator] {message}");
                return false;
            }
            if (HasDuplicateActiveController())
            {
                message = "Recovery rejected: duplicate RemanenciaPassengerElevatorController detected in scene.";
                Debug.LogWarning($"[RemanenciaElevator] {message}");
                return false;
            }
            if (hasPendingPassengerDelta || hasDeferredCabinAscent || arrivalPendingAfterDeferredAscent)
            {
                message = "Recovery rejected: pending passenger movement operation remains active.";
                Debug.LogWarning($"[RemanenciaElevator] {message}");
                return false;
            }

            float actualY = cabinRoot.position.y;
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(actualY, out ElevatorLandingId stop))
            {
                message = $"Recovery rejected: cabin Y={actualY:F4} is between floors (automatic relocation prohibited).";
                Debug.LogWarning($"[RemanenciaElevator] {message}");
                return false;
            }

            bool obstructed = doorController.IsThresholdObstructed(stop);
            if (!doorController.cabinDoors.AreCollidersEnabled() ||
                !doorController.lowerLandingDoors.AreCollidersEnabled() ||
                !doorController.upperLandingDoors.AreCollidersEnabled() ||
                doorController.cabinDoors.OpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance ||
                doorController.lowerLandingDoors.OpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance ||
                doorController.upperLandingDoors.OpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance)
            {
                message = "Recovery rejected: door assemblies are not all closed with active solid colliders.";
                Debug.LogWarning($"[RemanenciaElevator] {message}");
                return false;
            }

            // Temporarily evaluate interlock at verified endpoint without unlocking any door until state machine approves
            doorController.Interlock.UpdateColliderStates(true, true, true);
            doorController.Interlock.UpdateCabinState(actualY, isMoving: false);

            if (!travelMachine.TryAcknowledgeRecovery(actualY, doorController.Interlock, obstructed, out ElevatorLandingId recoveredStop, out message))
            {
                doorController.SetFaultLock(true);
                Debug.LogWarning($"[RemanenciaElevator] {message}");
                return false;
            }

            ClearPendingTransportBuffers(releasePassenger: true, logReason: null);
            doorController.allowUpperLandingOperation = true;
            doorController.Interlock.AllowUpperLandingOperation = true;
            doorController.SetFaultLock(false);
            doorController.SetCabinMovementState(RemanenciaElevatorTravelStateMachine.GetStopY(recoveredStop), moving: false);
            Debug.Log($"[RemanenciaElevator] Recovery acknowledged: {message}");
            return true;
        }

        public void TriggerFault(string reason)
        {
            if (travelMachine == null)
            {
                float initialY = cabinRoot != null ? cabinRoot.position.y : RemanenciaElevatorTravelStateMachine.LowerStopY;
                travelMachine = new RemanenciaElevatorTravelStateMachine(initialY, travelDurationSeconds);
            }
            travelMachine.TriggerFault(reason);
            ClearPendingTransportBuffers(releasePassenger: true, logReason: null);
            NotifyMotorRunningIfChanged(false);

            if (doorController != null)
            {
                doorController.SetFaultLock(true);
            }

            Debug.LogWarning($"[RemanenciaElevator] FAULT entered: {reason}");
            OnFaultEntered?.Invoke(reason ?? "Unspecified elevator fault");
        }

        // =====================================================================
        // PASSENGER BOARDING VALIDATION & LIFECYCLE SAFETY
        // =====================================================================
        public bool IsCharacterInsideCabin(CharacterController cc)
        {
            if (cc == null || !cc.enabled || !cc.gameObject.activeInHierarchy || cabinRoot == null) return false;
            Vector3 p = cc.transform.position;
            float deckTopY = cabinRoot.position.y + CabinDeckThicknessY;
            float footY = p.y + cc.center.y - cc.height * 0.5f;

            bool insideXZ = p.x >= CabinInteriorMinX && p.x <= CabinInteriorMaxX &&
                            p.z >= CabinInteriorMinZ && p.z <= CabinInteriorMaxZ;
            bool insideY = footY >= deckTopY - 0.14f && footY <= deckTopY + 0.65f;
            bool supported = cc.isGrounded || Mathf.Abs(footY - deckTopY) <= 0.14f;
            return insideXZ && insideY && supported;
        }

        private bool IsRegisteredPassengerAliveAndActive()
        {
            return registeredPassenger != null &&
                   registeredPassenger.enabled &&
                   registeredPassenger.gameObject != null &&
                   registeredPassenger.gameObject.activeInHierarchy;
        }

        private void ValidateRegisteredPassengerOrRelease()
        {
            if (ReferenceEquals(registeredPassenger, null)) return;

            // Detect destroyed Unity object, inactive GameObject, or unexpectedly disabled CharacterController
            if (registeredPassenger == null ||
                !registeredPassenger.gameObject.activeInHierarchy ||
                !registeredPassenger.enabled)
            {
                Debug.LogWarning("[RemanenciaElevator] Registered passenger became disabled or destroyed mid-operation; releasing latch and continuing safely as empty dispatch.");
                registeredPassenger = null;
                pendingPassengerDeltaY = 0f;
                hasPendingPassengerDelta = false;
                if (hasDeferredCabinAscent)
                {
                    CommitAfterPlayerMove();
                }
            }
        }

        private void ReleasePassenger(string reason)
        {
            if (!ReferenceEquals(registeredPassenger, null))
            {
                if (!string.IsNullOrEmpty(reason))
                {
                    Debug.Log($"[RemanenciaElevator] Passenger released ({reason}).");
                }
                registeredPassenger = null;
            }
        }

        private void ClearPendingTransportBuffers(bool releasePassenger, string logReason)
        {
            pendingPassengerDeltaY = 0f;
            hasPendingPassengerDelta = false;
            hasDeferredCabinAscent = false;
            arrivalPendingAfterDeferredAscent = false;
            isDriverFrameActive = false;
            if (releasePassenger)
            {
                ReleasePassenger(logReason);
            }
        }

        private void LatchPassengerInsideCabinIfPresent()
        {
            if (IsRegisteredPassengerAliveAndActive() && IsCharacterInsideCabin(registeredPassenger))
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
                    Debug.Log($"[RemanenciaElevator] Passenger registered inside Bay 1 cabin ({registeredPassenger.name}, clearance={latchedPassengerDeckClearanceY:F4}m).");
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
            if (cabinRoot == null || doorController == null)
            {
                TriggerFault("Arrival aborted: missing cabinRoot or doorController.");
                return;
            }

            bool openOnArrival = travelMachine.OpenDoorsOnArrival;
            NotifyMotorRunningIfChanged(false);

            if (travelMachine.ConfirmArrival(cabinRoot.position.y, out ElevatorLandingId arrivedStop))
            {
                SetCabinRootY(RemanenciaElevatorTravelStateMachine.GetStopY(arrivedStop));
                doorController.allowUpperLandingOperation = true;
                doorController.SetCabinMovementState(cabinRoot.position.y, moving: false);
                ReleasePassenger($"Arrived at {arrivedStop}");

                Debug.Log($"[RemanenciaElevator] Arrival confirmed at {arrivedStop} (Y={cabinRoot.position.y:F3}).");
                OnArrivalConfirmed?.Invoke(arrivedStop);

                if (openOnArrival)
                {
                    doorController.RequestOpenLanding(arrivedStop);
                }
            }
            else
            {
                ReleasePassenger("Arrival confirmation failed");
                doorController.SetFaultLock(true);
                OnFaultEntered?.Invoke(travelMachine.FaultReason);
            }
        }

        private void SyncPauseState()
        {
            bool nowPaused = IsPaused;
            if (doorController != null)
            {
                doorController.SetPaused(isApplicationPaused || isExternallyPaused);
            }
            if (nowPaused != lastReportedPaused)
            {
                lastReportedPaused = nowPaused;
                Debug.Log($"[RemanenciaElevator] {(nowPaused ? "Paused" : "Resumed")} (state={CurrentState}, Y={(cabinRoot != null ? cabinRoot.position.y : 0f):F3}).");
                OnPauseStateChanged?.Invoke(nowPaused);
            }
        }

        private void NotifyMotorRunningIfChanged(bool running)
        {
            bool effective = running && !IsFaulted && isActiveAndEnabled;
            if (effective != lastReportedMotorRunning)
            {
                lastReportedMotorRunning = effective;
                OnMotorRunningChanged?.Invoke(effective);
            }
        }

        private bool HasDuplicateActiveController()
        {
            var all = FindObjectsByType<RemanenciaPassengerElevatorController>(FindObjectsSortMode.None);
            int activeCount = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].isActiveAndEnabled) activeCount++;
            }
            return activeCount > 1;
        }

        /// <summary>
        /// Deterministic, idempotent startup initialization and full consistency validation (Section 3.1).
        /// </summary>
        private void EnsureInitialized()
        {
            if (isInitialized && travelMachine != null) return;
            isInitialized = true;

            if (doorController == null) doorController = GetComponent<RemanenciaElevatorDoorController>();
            if (cabinRoot == null && doorController != null) cabinRoot = doorController.cabinRoot;

            ClearPendingTransportBuffers(releasePassenger: true, logReason: null);

            float initialY = cabinRoot != null ? cabinRoot.position.y : RemanenciaElevatorTravelStateMachine.LowerStopY;
            travelMachine = new RemanenciaElevatorTravelStateMachine(initialY, travelDurationSeconds);

            if (HasDuplicateActiveController())
            {
                TriggerFault("Duplicate RemanenciaPassengerElevatorController instance detected in scene.");
                return;
            }

            if (cabinRoot == null || doorController == null)
            {
                TriggerFault("Missing required cabinRoot or doorController reference at startup.");
                return;
            }

            if (!doorController.ValidateStartupConsistency(out string doorReason))
            {
                TriggerFault($"Startup door/transform validation failed: {doorReason}");
                return;
            }

            if (travelMachine.State == ElevatorTravelState.Faulted)
            {
                TriggerFault(travelMachine.FaultReason);
                return;
            }

            doorController.allowUpperLandingOperation = true;
            doorController.Interlock.AllowUpperLandingOperation = true;
            doorController.SetFaultLock(false);
            doorController.SetCabinMovementState(initialY, moving: false);
            Debug.Log($"[RemanenciaElevator] Startup validated cleanly at {travelMachine.CurrentStop} (state={travelMachine.State}, Y={initialY:F3}).");
        }
    }
}
