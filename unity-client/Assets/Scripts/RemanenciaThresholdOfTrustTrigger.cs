using System;
using MyVirtualCommunity.Client.Remanencia;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Implementation 07.12 / 07.50 — Unconventional Exit Trigger inside Room 111-B ("Threshold of Trust").
    /// Requires:
    ///   1. The CCTV surveillance monitor (CctvFrame_Feed) to enter its evidence-unlocked/activated state.
    ///   2. 20 accumulated active gameplay seconds physically inside the Housekeeping Surveillance Room
    ///      (X in [-15.90, -12.11], Z in [12.11, 17.89], Y in [-50.50, -47.30]).
    /// Until authorized for the current Hotel visit, all sibling exit threshold presentation objects under
    /// Room111B_ThresholdOfTrust stay hidden and crossings cannot initiate RequestExitRemanencia("threshold-of-trust").
    /// </summary>
    public class RemanenciaThresholdOfTrustTrigger : MonoBehaviour
    {
        public const string ExitSourceId = "threshold-of-trust";
        public const float RequiredSurveillanceDwellSeconds = 20.0f;

        // Authoritative interior bounds of the Housekeeping Surveillance Room (NorthWing_HousekeepingCore):
        // West interior face X=-15.87 (tolerance -15.90), East partition NorthWing_Housekeeping_StorageWallE
        // interior face X=-12.11 (strictly excludes Maintenance Corridor X > -12.00),
        // South perimeter interior face Z=12.11, North partition NorthWing_Housekeeping_DividerSouth
        // interior face Z=17.89 (strictly excludes Service/Utility Room Z > 18.00),
        // Ground-floor band Y in [-50.50, -47.30] (strictly excludes Upper Floor Y=-46.40).
        public const float SurveillanceRoomMinX = -15.90f;
        public const float SurveillanceRoomMaxX = -12.11f;
        public const float SurveillanceRoomMinZ = 12.11f;
        public const float SurveillanceRoomMaxZ = 17.89f;
        public const float SurveillanceRoomMinY = -50.50f;
        public const float SurveillanceRoomMaxY = -47.30f;

        private const string SurveillanceMonitorObjectName = "CctvFrame_Feed";
        private const string BackroomsSceneName = "BackroomsLevel1Scene";

        [Header("Deliberate Crossing Threshold (World Space)")]
        public float crossingPlaneX = 23.92f;
        public float minZ = 21.80f;
        public float maxZ = 23.00f;
        public float floorY = -50.00f;
        public float maxVerticalOffset = 1.60f;

        private bool hasTriggeredThisVisit = false;
        private bool isThresholdAuthorized = false;
        private float accumulatedSurveillanceDwellSeconds = 0f;

        private SecretBackroomsTransitionController cachedTransition;
        private Transform cachedPlayerTransform;
        private FirstPersonPlayer cachedPlayer;
        private RemanenciaHotelSurvivalTimer cachedSurvivalTimer;
        private RemanenciaTemporalOpticalReveal cachedSurveillanceMonitor;
        private BoxCollider cachedTriggerCollider;

        public bool HasTriggeredThisVisit => hasTriggeredThisVisit;
        public bool IsThresholdAuthorized => isThresholdAuthorized;
        public float AccumulatedSurveillanceDwellSeconds => accumulatedSurveillanceDwellSeconds;

        private void Awake()
        {
            cachedTriggerCollider = GetComponent<BoxCollider>();
            if (Application.isPlaying)
            {
                ResetVisitGate();
            }
        }

        private void OnEnable()
        {
            hasTriggeredThisVisit = false;
            if (Application.isPlaying)
            {
                ApplyThresholdPresentationVisibility(isThresholdAuthorized);
            }
        }

        public void ResetTriggerLatchForTest()
        {
            hasTriggeredThisVisit = false;
        }

        public void ResetVisitGateForTest()
        {
            ResetVisitGate();
        }

        public void SetThresholdAuthorizedForTest(bool authorized)
        {
            isThresholdAuthorized = authorized;
            if (authorized)
            {
                accumulatedSurveillanceDwellSeconds = RequiredSurveillanceDwellSeconds;
            }
            ApplyThresholdPresentationVisibility(authorized);
        }

        private void ResetVisitGate()
        {
            hasTriggeredThisVisit = false;
            isThresholdAuthorized = false;
            accumulatedSurveillanceDwellSeconds = 0f;
            ApplyThresholdPresentationVisibility(false);
        }

        public void ApplyThresholdPresentationVisibility(bool visible)
        {
            Transform thresholdGroup = transform.parent;
            if (thresholdGroup != null)
            {
                for (int i = 0; i < thresholdGroup.childCount; i++)
                {
                    Transform child = thresholdGroup.GetChild(i);
                    if (child == null || child == transform) continue;
                    if (child.gameObject.activeSelf != visible)
                    {
                        child.gameObject.SetActive(visible);
                    }
                }
            }

            if (cachedTriggerCollider == null)
            {
                cachedTriggerCollider = GetComponent<BoxCollider>();
            }
            if (cachedTriggerCollider != null)
            {
                cachedTriggerCollider.enabled = visible;
            }
        }

        public static bool IsInsideSurveillanceRoom(Vector3 playerWorldPos)
        {
            return playerWorldPos.x >= SurveillanceRoomMinX &&
                   playerWorldPos.x <= SurveillanceRoomMaxX &&
                   playerWorldPos.z >= SurveillanceRoomMinZ &&
                   playerWorldPos.z <= SurveillanceRoomMaxZ &&
                   playerWorldPos.y >= SurveillanceRoomMinY &&
                   playerWorldPos.y <= SurveillanceRoomMaxY;
        }

        /// <summary>
        /// Pure, deterministic surveillance-room dwell progression step used at runtime and by tests.
        /// Advances only when the CCTV monitor is evidence-activated, gameplay is unpaused,
        /// and the player is physically inside the Housekeeping Surveillance Room.
        /// Preserves accumulated progress when leaving the room or pausing.
        /// </summary>
        public bool AdvanceSurveillanceDwell(
            Vector3 playerWorldPos,
            bool isMonitorEvidenceActivated,
            bool isGamePaused,
            float deltaTime)
        {
            if (isThresholdAuthorized) return true;
            if (!isMonitorEvidenceActivated) return false;
            if (isGamePaused || deltaTime <= 0f) return false;
            if (!IsInsideSurveillanceRoom(playerWorldPos)) return false;

            accumulatedSurveillanceDwellSeconds = Mathf.Min(
                RequiredSurveillanceDwellSeconds,
                accumulatedSurveillanceDwellSeconds + deltaTime);

            if (accumulatedSurveillanceDwellSeconds >= RequiredSurveillanceDwellSeconds)
            {
                AuthorizeThresholdForCurrentVisit();
                return true;
            }

            return false;
        }

        private void AuthorizeThresholdForCurrentVisit()
        {
            if (isThresholdAuthorized) return;
            isThresholdAuthorized = true;
            ApplyThresholdPresentationVisibility(true);
        }

        public void SyncAuthorizationFromProgression()
        {
            // Legacy 07.54/07.55 phone states and GRANT_ORIGIN permits are inert in the simplified flow.
            // Threshold authorization comes solely from accumulating 20 s inside the Housekeeping Surveillance Room.
            ApplyThresholdPresentationVisibility(isThresholdAuthorized);
        }

        private void Update()
        {
            if (!Application.isPlaying || hasTriggeredThisVisit) return;

            ResolveRuntimeReferences();

            bool activelyInsideHotel = EvaluateActiveHotelPresence();
            if (!activelyInsideHotel)
            {
                return;
            }

            if (cachedPlayerTransform == null) return;

            bool isEliminated = cachedSurvivalTimer != null && cachedSurvivalTimer.IsEliminated;
            if (isEliminated) return;

            bool isMonitorRevealActive = cachedSurveillanceMonitor != null &&
                                         cachedSurveillanceMonitor.IsRevealActive;

            // Silence the looping telephone permanently on first entry into the Housekeeping Surveillance Room.
            if (isMonitorRevealActive && IsInsideSurveillanceRoom(cachedPlayerTransform.position))
            {
                var phone = FindFirstObjectByType<RemanenciaAuxDeskPhone>();
                if (phone != null)
                {
                    var coord = HotelNarrativeCoordinator.EnsureOnPhone(phone, syncIfNeeded: false);
                    if (coord != null)
                    {
                        coord.NotifySurveillanceRoomEntered();
                    }
                }
            }

            if (!isThresholdAuthorized)
            {
                bool isPaused = Time.timeScale <= 0f ||
                                (cachedPlayer != null && (cachedPlayer.IsPauseMenuOpen || cachedPlayer.IsControlsGuideOpen));

                AdvanceSurveillanceDwell(
                    cachedPlayerTransform.position,
                    isMonitorRevealActive,
                    isPaused,
                    Time.deltaTime);
            }

            if (!isThresholdAuthorized || cachedTransition == null) return;

            EvaluatePlayerCrossing(cachedPlayerTransform.position, cachedTransition);
        }

        private void ResolveRuntimeReferences()
        {
            if (cachedTransition == null)
            {
                cachedTransition = FindFirstObjectByType<SecretBackroomsTransitionController>();
            }
            if (cachedPlayer == null)
            {
                cachedPlayer = FindFirstObjectByType<FirstPersonPlayer>();
            }
            if (cachedPlayerTransform == null)
            {
                if (cachedPlayer != null)
                {
                    cachedPlayerTransform = cachedPlayer.transform;
                }
                else
                {
                    CharacterController cc = FindFirstObjectByType<CharacterController>();
                    if (cc != null) cachedPlayerTransform = cc.transform;
                }
            }
            if (cachedSurvivalTimer == null && cachedPlayer != null)
            {
                cachedSurvivalTimer = cachedPlayer.GetComponent<RemanenciaHotelSurvivalTimer>();
            }
            if (cachedSurveillanceMonitor == null)
            {
                GameObject feedGo = GameObject.Find(SurveillanceMonitorObjectName);
                if (feedGo != null)
                {
                    cachedSurveillanceMonitor = feedGo.GetComponent<RemanenciaTemporalOpticalReveal>();
                }
            }
        }

        private bool EvaluateActiveHotelPresence()
        {
            if (cachedTransition != null)
            {
                return cachedTransition.IsPlayerActivelyInRemanencia;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            return cachedPlayerTransform != null &&
                   activeScene.IsValid() &&
                   string.Equals(activeScene.name, BackroomsSceneName, StringComparison.Ordinal);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryHandleCollider(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryHandleCollider(other);
        }

        private void TryHandleCollider(Collider other)
        {
            if (!Application.isPlaying || hasTriggeredThisVisit || !isThresholdAuthorized || other == null) return;
            if (cachedSurvivalTimer != null && cachedSurvivalTimer.IsEliminated) return;

            CharacterController cc = other.GetComponent<CharacterController>() ?? other.GetComponentInParent<CharacterController>();
            if (cc == null) return;

            if (cachedTransition == null)
            {
                cachedTransition = FindFirstObjectByType<SecretBackroomsTransitionController>();
            }
            EvaluatePlayerCrossing(cc.transform.position, cachedTransition);
        }

        /// <summary>
        /// Pure, deterministic crossing predicate used both at runtime and by automated tests.
        /// Returns true strictly when a position is beyond the Room 111-B threshold sill plane.
        /// </summary>
        public bool IsWithinCrossingZone(Vector3 playerWorldPos)
        {
            return playerWorldPos.x >= crossingPlaneX &&
                   playerWorldPos.z >= minZ &&
                   playerWorldPos.z <= maxZ &&
                   Mathf.Abs(playerWorldPos.y - floorY) <= maxVerticalOffset;
        }

        public bool EvaluatePlayerCrossing(Vector3 playerWorldPos, SecretBackroomsTransitionController transition)
        {
            if (!isThresholdAuthorized || hasTriggeredThisVisit || transition == null) return false;
            if (!transition.IsPlayerInBackrooms || transition.IsTransitioning) return false;
            if (!IsWithinCrossingZone(playerWorldPos)) return false;

            bool started = transition.RequestExitRemanencia(ExitSourceId);
            if (started)
            {
                hasTriggeredThisVisit = true;
            }
            return started;
        }
    }
}
