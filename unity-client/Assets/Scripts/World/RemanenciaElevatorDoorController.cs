using System;
using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Scene-level coordinator for Bay 1 South's three synchronized two-speed telescopic door assemblies
    /// (Cabin, Lower Landing, Upper Landing).
    ///
    /// Strictly Bay 1 only: never discovers or controls Bay 2 objects.
    /// Implementation 07.31 adds startup validation, pause/resume freeze, disable/destroy cleanup,
    /// fault-lock enforcement, and authoritative door-motion events for mechanical audio.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class RemanenciaElevatorDoorController : MonoBehaviour
    {
        [Header("Explicit Bay 1 References (Never Broad-Discovered)")]
        public Transform cabinRoot;
        public RemanenciaElevatorDoorAssembly cabinDoors;
        public RemanenciaElevatorDoorAssembly lowerLandingDoors;
        public RemanenciaElevatorDoorAssembly upperLandingDoors;

        [Header("Operation Policy")]
        public bool allowUpperLandingOperation = false;
        public float moveDurationSeconds = RemanenciaElevatorDoorInterlock.DefaultMoveDurationSeconds;

        // Implementation 07.32: Centralized automatic door-close dwell configuration (scaled time, Bay 1 only)
        public const float DefaultDoorOpenDwellSeconds = 5.0f;
        [Header("Automatic Door-Close Dwell (07.32)")]
        public float doorOpenDwellSeconds = DefaultDoorOpenDwellSeconds;
        public bool enableAutoCloseDwell = true;

        [Header("Threshold Obstruction CheckBox Geometry")]
        public float thresholdCenterX = 3.055f;
        public float thresholdHalfExtentX = 0.090f; // X in [+2.965, +3.145]
        public float thresholdCenterZ = 5.850f;
        public float thresholdHalfExtentZ = 0.540f; // Z in [+5.310, +6.390] inside clear 1.10m portal
        public float thresholdMinOffsetY = 0.080f;
        public float thresholdMaxOffsetY = 2.020f;

        private RemanenciaElevatorDoorInterlock interlock;
        private readonly Collider[] overlapBuffer = new Collider[24];
        private bool isCabinMoving;
        private bool isApplicationPaused;
        private bool isExternallyPaused;
        private bool isFaultLocked;
        private bool lastReportedMotionActive;
        private bool lastReportedPaused;
        private float dwellElapsedSeconds;
        private bool isDwellTimerActive;
        private int autoCloseTriggerCount;

        public event Action<bool> OnDoorMotionChanged;
        public event Action<bool> OnPauseStateChanged;

        public RemanenciaElevatorDoorInterlock Interlock
        {
            get
            {
                EnsureInitialized();
                return interlock;
            }
        }

        public bool AreAllDoorsClosedAndLockedForTravel
        {
            get
            {
                EnsureInitialized();
                SyncColliderStatus();
                return HasValidReferences() && interlock.CanCabinDepart();
            }
        }

        public bool IsCabinMoving => isCabinMoving;
        public bool IsPaused => isApplicationPaused || isExternallyPaused || Time.timeScale <= 0f;
        public bool IsFaultLocked => isFaultLocked;
        public float CurrentDwellElapsedSeconds => dwellElapsedSeconds;
        public bool IsDwellTimerActive => isDwellTimerActive;
        public int AutoCloseTriggerCount => autoCloseTriggerCount;

        public bool IsDoorMotionActive
        {
            get
            {
                if (interlock == null) return false;
                return IsActiveMotionState(interlock.LowerState) ||
                       IsActiveMotionState(interlock.UpperState) ||
                       IsActiveMotionState(interlock.CabinState);
            }
        }

        private static bool IsActiveMotionState(ElevatorDoorState state)
        {
            return state == ElevatorDoorState.Opening ||
                   state == ElevatorDoorState.Closing ||
                   state == ElevatorDoorState.Blocked;
        }

        private void Awake()
        {
            EnsureInitialized();
            ApplyAssembliesToScene();
        }

        private void OnDisable()
        {
            ResetDwellTimer();
            NotifyDoorMotionIfChanged(false);
        }

        private void OnDestroy()
        {
            ResetDwellTimer();
            NotifyDoorMotionIfChanged(false);
            OnDoorMotionChanged = null;
            OnPauseStateChanged = null;
        }

        public void ResetDwellTimer()
        {
            dwellElapsedSeconds = 0f;
            isDwellTimerActive = false;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            isApplicationPaused = pauseStatus;
            SyncPauseNotification();
        }

        private void Update()
        {
            SyncPauseNotification();
            if (IsPaused) return;
            StepController(Time.deltaTime);
        }

        public void SetPaused(bool paused)
        {
            isExternallyPaused = paused;
            SyncPauseNotification();
        }

        public bool HasValidReferences()
        {
            return cabinRoot != null &&
                   cabinDoors != null &&
                   lowerLandingDoors != null &&
                   upperLandingDoors != null;
        }

        /// <summary>
        /// Validates startup reference, physical leaf closure, and collider coherence.
        /// Never silently snaps transforms or enables missing colliders.
        /// </summary>
        public bool ValidateStartupConsistency(out string reason)
        {
            EnsureInitialized();
            if (cabinRoot == null) { reason = "Missing cabinRoot reference on RemanenciaElevatorDoorController."; return false; }
            if (cabinDoors == null) { reason = "Missing cabinDoors assembly reference."; return false; }
            if (lowerLandingDoors == null) { reason = "Missing lowerLandingDoors assembly reference."; return false; }
            if (upperLandingDoors == null) { reason = "Missing upperLandingDoors assembly reference."; return false; }

            if (!cabinDoors.AreCollidersEnabled() || !lowerLandingDoors.AreCollidersEnabled() || !upperLandingDoors.AreCollidersEnabled())
            {
                reason = "One or more Bay 1 door assembly colliders are disabled at startup.";
                return false;
            }

            if (cabinDoors.OpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance ||
                lowerLandingDoors.OpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance ||
                upperLandingDoors.OpenFraction > RemanenciaElevatorDoorInterlock.ClosedFractionTolerance)
            {
                reason = $"Inconsistent door openFraction at startup (Cabin={cabinDoors.OpenFraction:F3}, Lower={lowerLandingDoors.OpenFraction:F3}, Upper={upperLandingDoors.OpenFraction:F3}).";
                return false;
            }

            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(cabinRoot.position.y, out _))
            {
                reason = $"Cabin root Y={cabinRoot.position.y:F4} is outside +/-2mm endpoint tolerance at startup.";
                return false;
            }

            SyncColliderStatus();
            reason = "Door assemblies and colliders validated cleanly.";
            return true;
        }

        public void SetFaultLock(bool locked)
        {
            EnsureInitialized();
            isFaultLocked = locked;
            if (locked)
            {
                ResetDwellTimer();
                // Lock interlock strictly off without opening or snapping transforms
                interlock.UpdateCabinState(cabinRoot != null ? cabinRoot.position.y : RemanenciaElevatorDoorInterlock.LowerStopCabinRootY, isMoving: true);
                NotifyDoorMotionIfChanged(false);
            }
            else
            {
                SyncCabinDatum();
            }
        }

        /// <summary>
        /// Deterministic tick callable from both Unity Update() and automated PlayMode/EditMode tests.
        /// Drives synchronized door interpolation AND scaled-time automatic open-door dwell (default 5.0 s).
        /// </summary>
        public void StepController(float deltaSeconds)
        {
            EnsureInitialized();
            if (isFaultLocked || IsPaused || deltaSeconds <= 0f)
            {
                NotifyDoorMotionIfChanged(false);
                return;
            }

            float cabinY = cabinRoot != null ? cabinRoot.position.y : RemanenciaElevatorDoorInterlock.LowerStopCabinRootY;
            interlock.UpdateCabinState(cabinY, isCabinMoving);
            SyncColliderStatus();

            bool hasValidStop = RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(cabinY, out ElevatorLandingId stop) &&
                                interlock.IsLandingAuthorizedForCurrentPosition(stop);
            bool obstructed = false;
            if (hasValidStop)
            {
                ElevatorDoorState st = interlock.GetLandingState(stop);
                if (st == ElevatorDoorState.Closing || st == ElevatorDoorState.Blocked)
                {
                    obstructed = IsThresholdObstructed(stop);
                }
            }

            interlock.Step(deltaSeconds, obstructed);

            // Implementation 07.32: Scaled-time automatic door-close dwell (strictly after fully open & unobstructed)
            UpdateAutomaticOpenDoorDwell(deltaSeconds, hasValidStop, stop);

            ApplyAssembliesToScene();
            NotifyDoorMotionIfChanged(IsDoorMotionActive);
        }

        private void UpdateAutomaticOpenDoorDwell(float deltaSeconds, bool hasValidStop, ElevatorLandingId activeStop)
        {
            if (!enableAutoCloseDwell || doorOpenDwellSeconds <= 0f || isFaultLocked || isCabinMoving || !hasValidStop || !HasValidReferences())
            {
                ResetDwellTimer();
                return;
            }

            ElevatorDoorState landingState = interlock.GetLandingState(activeStop);
            float landingFrac = interlock.GetLandingOpenFraction(activeStop);
            bool fullyOpenSynchronized =
                landingState == ElevatorDoorState.Open &&
                interlock.CabinState == ElevatorDoorState.Open &&
                landingFrac >= 1f - RemanenciaElevatorDoorInterlock.ClosedFractionTolerance &&
                interlock.CabinOpenFraction >= 1f - RemanenciaElevatorDoorInterlock.ClosedFractionTolerance;

            if (!fullyOpenSynchronized)
            {
                ResetDwellTimer();
                return;
            }

            // Anti-pinch priority: if an obstruction occupies the doorway while open, hold doors open
            // and keep dwell reset so a fresh 5.0 s countdown begins only after the threshold clears!
            if (IsThresholdObstructed(activeStop))
            {
                ResetDwellTimer();
                return;
            }

            isDwellTimerActive = true;
            dwellElapsedSeconds += deltaSeconds;

            if (dwellElapsedSeconds >= doorOpenDwellSeconds)
            {
                ResetDwellTimer();
                // Revalidate live obstruction & interlocks at exact moment of automatic closure
                bool obstructedAtTimeout = IsThresholdObstructed(activeStop);
                if (interlock.RequestClose(activeStop, obstructedAtTimeout))
                {
                    autoCloseTriggerCount++;
                }
            }
        }

        public void SetCabinMovementState(float cabinRootY, bool moving)
        {
            EnsureInitialized();
            isCabinMoving = moving;
            if (moving) ResetDwellTimer();
            if (isFaultLocked)
            {
                interlock.UpdateCabinState(cabinRootY, isMoving: true);
                NotifyDoorMotionIfChanged(false);
                return;
            }
            interlock.UpdateCabinState(cabinRootY, moving);
            ApplyAssembliesToScene();
            NotifyDoorMotionIfChanged(IsDoorMotionActive);
        }

        public bool RequestToggleLanding(ElevatorLandingId landing)
        {
            EnsureInitialized();
            if (isFaultLocked || IsPaused || !HasValidReferences()) return false;
            ResetDwellTimer();
            SyncCabinDatum();
            bool obstructed = IsThresholdObstructed(landing);
            bool accepted = interlock.RequestToggle(landing, obstructed);
            ApplyAssembliesToScene();
            NotifyDoorMotionIfChanged(IsDoorMotionActive);
            return accepted;
        }

        public bool RequestOpenLanding(ElevatorLandingId landing)
        {
            EnsureInitialized();
            if (isFaultLocked || IsPaused || !HasValidReferences()) return false;
            ResetDwellTimer();
            SyncCabinDatum();
            bool accepted = interlock.RequestOpen(landing);
            ApplyAssembliesToScene();
            NotifyDoorMotionIfChanged(IsDoorMotionActive);
            return accepted;
        }

        public bool RequestCloseLanding(ElevatorLandingId landing)
        {
            EnsureInitialized();
            if (isFaultLocked || IsPaused || !HasValidReferences()) return false;
            ResetDwellTimer();
            SyncCabinDatum();
            bool obstructed = IsThresholdObstructed(landing);
            bool accepted = interlock.RequestClose(landing, obstructed);
            ApplyAssembliesToScene();
            NotifyDoorMotionIfChanged(IsDoorMotionActive);
            return accepted;
        }

        public bool RequestToggleFromInsideCabin()
        {
            EnsureInitialized();
            if (isFaultLocked || IsPaused || !HasValidReferences()) return false;
            SyncCabinDatum();
            if (isCabinMoving) return false;
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(interlock.CabinRootY, out ElevatorLandingId stop))
            {
                return false;
            }
            return RequestToggleLanding(stop);
        }

        public bool RequestCloseForTravel()
        {
            EnsureInitialized();
            if (isFaultLocked || IsPaused || !HasValidReferences()) return false;
            SyncCabinDatum();
            if (interlock.CanCabinDepart()) return true;
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(interlock.CabinRootY, out ElevatorLandingId stop))
            {
                return false;
            }
            return RequestCloseLanding(stop);
        }

        /// <summary>
        /// Real Physics.OverlapBox check inside the active Bay 1 doorway threshold.
        /// Ignores own door leaves, cabin architecture, and static shaft/landing walls so only real
        /// dynamic obstructions (such as the player CharacterController capsule) trigger anti-pinch.
        /// </summary>
        public bool IsThresholdObstructed(ElevatorLandingId landing)
        {
            GetThresholdBoxWorld(landing, out Vector3 center, out Vector3 halfExtents);
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, overlapBuffer, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider c = overlapBuffer[i];
                if (c == null || !c.enabled) continue;
                if (IsIgnoredStructuralCollider(c)) continue;
                return true;
            }
            return false;
        }

        public void GetThresholdBoxWorld(ElevatorLandingId landing, out Vector3 center, out Vector3 halfExtents)
        {
            float floorY = landing == ElevatorLandingId.Lower ? -50.000f : -46.400f;
            float minY = floorY + thresholdMinOffsetY;
            float maxY = floorY + thresholdMaxOffsetY;
            center = new Vector3(thresholdCenterX, (minY + maxY) * 0.5f, thresholdCenterZ);
            halfExtents = new Vector3(thresholdHalfExtentX, (maxY - minY) * 0.5f, thresholdHalfExtentZ);
        }

        private bool IsIgnoredStructuralCollider(Collider c)
        {
            if (cabinDoors != null && cabinDoors.OwnsCollider(c)) return true;
            if (lowerLandingDoors != null && lowerLandingDoors.OwnsCollider(c)) return true;
            if (upperLandingDoors != null && upperLandingDoors.OwnsCollider(c)) return true;
            if (cabinRoot != null && c.transform.IsChildOf(cabinRoot)) return true;

            if (c is CharacterController) return false;
            if (c.GetComponentInParent<FirstPersonPlayer>() != null) return false;

            if (c.gameObject.isStatic) return true;

            Transform t = c.transform;
            while (t != null)
            {
                if (t.name == "Hotel_Elevator_Core" ||
                    t.name == "Hotel_UpperPassengerElevatorDoors" ||
                    t.name == "Hotel_UpperPassengerElevatorShaft")
                {
                    return true;
                }
                t = t.parent;
            }
            return false;
        }

        private void SyncPauseNotification()
        {
            bool nowPaused = IsPaused;
            if (nowPaused != lastReportedPaused)
            {
                lastReportedPaused = nowPaused;
                OnPauseStateChanged?.Invoke(nowPaused);
                if (nowPaused)
                {
                    NotifyDoorMotionIfChanged(false);
                }
                else
                {
                    NotifyDoorMotionIfChanged(IsDoorMotionActive);
                }
            }
        }

        private void NotifyDoorMotionIfChanged(bool active)
        {
            bool effective = active && !IsPaused && !isFaultLocked && isActiveAndEnabled;
            if (effective != lastReportedMotionActive)
            {
                lastReportedMotionActive = effective;
                OnDoorMotionChanged?.Invoke(effective);
            }
        }

        private void EnsureInitialized()
        {
            if (interlock != null) return;
            float initialY = cabinRoot != null ? cabinRoot.position.y : RemanenciaElevatorDoorInterlock.LowerStopCabinRootY;
            interlock = new RemanenciaElevatorDoorInterlock(initialY, allowUpperLandingOperation, moveDurationSeconds);
            SyncColliderStatus();
        }

        private void SyncCabinDatum()
        {
            float cabinY = cabinRoot != null ? cabinRoot.position.y : RemanenciaElevatorDoorInterlock.LowerStopCabinRootY;
            interlock.UpdateCabinState(cabinY, isCabinMoving || isFaultLocked);
            SyncColliderStatus();
        }

        private void SyncColliderStatus()
        {
            bool lCol = lowerLandingDoors != null && lowerLandingDoors.AreCollidersEnabled();
            bool uCol = upperLandingDoors != null && upperLandingDoors.AreCollidersEnabled();
            bool cCol = cabinDoors != null && cabinDoors.AreCollidersEnabled();
            interlock.UpdateColliderStates(lCol, uCol, cCol);
        }

        private void ApplyAssembliesToScene()
        {
            if (lowerLandingDoors != null) lowerLandingDoors.ApplyOpenFraction(interlock.LowerOpenFraction);
            if (upperLandingDoors != null) upperLandingDoors.ApplyOpenFraction(interlock.UpperOpenFraction);
            if (cabinDoors != null) cabinDoors.ApplyOpenFraction(interlock.CabinOpenFraction);
            Physics.SyncTransforms();
        }
    }
}
