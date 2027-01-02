using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Runtime spawner that instantiates "El Riman" (`NPC_ElRiman`) cleanly into
    /// BorderCorridorScene without modifying BorderCorridorScene.unity on disk
    /// (preserving byte-for-byte scene SHA-256 integrity invariants).
    /// </summary>
    public static class ElRimanRuntimeSpawner
    {
        public const string CharacterId = "el-riman";
        public const string ObjectName = "NPC_ElRiman";
        private static bool _sceneHookRegistered = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeOnSceneLoad()
        {
            if (!_sceneHookRegistered)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                _sceneHookRegistered = true;
            }
            TrySpawnInScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TrySpawnInScene(scene);
        }

        /// <summary>
        /// Spawns or retrieves NPC_ElRiman inside BorderCorridorScene.
        /// Safe to call from both runtime and automated EditMode/PlayMode tests.
        /// </summary>
        public static ElRimanPeripheralController EnsureSpawned(bool forceEvenOutsideBorderScene = false)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!forceEvenOutsideBorderScene && !IsBorderCorridorScene(activeScene))
            {
                return null;
            }

            ElRimanPeripheralController existing = UnityEngine.Object.FindFirstObjectByType<ElRimanPeripheralController>();
            if (existing != null)
            {
                return existing;
            }

            GameObject root = new GameObject(ObjectName);
            root.transform.position = ElRimanPeripheralController.SouthOriginPosition;
            root.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

            // Solid capsule collider (disabled automatically while off_stage)
            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.84f, 0f);
            capsule.radius = 0.28f;
            capsule.height = 1.68f;

            // Stylized one-legged Bobblehead + weathered gray aluminum crutches (no satchel)
            BobbleheadCharacter bobble = root.AddComponent<BobbleheadCharacter>();
            bobble.Initialize(BobbleheadConfig.CreateElRimanConfig());

            // Authoritative InteractionPoint metadata
            InteractionPoint point = root.AddComponent<InteractionPoint>();
            point.category = InteractionCategory.PeripheralResident;
            point.characterId = CharacterId;
            point.characterName = "El Riman";
            point.characterRole = "Habitante de Av. Juárez · Genio Matemático Anónimo";
            point.avatar = "[Riman]";
            point.actorArchetype = "community_player_proxy";
            point.hasEmploymentSchedule = false;
            point.canEnterOffDuty = true;
            point.isWitness = false;
            point.witnessClassification = "none";
            point.witnessId = "";
            point.landmarkId = "corridor:av-juarez-mexico-magico-wall";
            point.title = "El Riman";
            point.subtitle = "Av. Benito Juárez · 9:00 AM – 8:00 PM";
            point.address = "Av. Benito Juárez Poniente, junto a México Mágico";
            point.description = "Un genio matemático caído en indigencia que llega cada mañana con muletas desde el sur de Av. Benito Juárez. Nadie sabe su nombre real.";
            point.backendFeatureNotice = "AI Peripheral Resident · Grounded persona with deterministic 9:00 AM – 8:00 PM southern crutch commute.";
            point.interactionRadius = 2.15f;
            point.promptText = "Press [E] to talk to El Riman";
            point.isHiddenUntilAuthoritativeSync = true;
            point.canInteract = false;
            point.activityState = "off_duty";
            point.interactionAvailability = "off_duty";
            point.suggestedPromptsEn = new[]
            {
                "Why does everyone on Avenida Juárez call you \"El Riman\"?",
                "What is your real name, before the street?",
                "You walk all the way from the south on those crutches every morning?",
                "Do you happen to know the combination to that gray door right next to you?"
            };
            point.suggestedPromptsEs = new[]
            {
                "¿Por qué te dicen \"El Riman\" aquí en la Avenida Juárez?",
                "¿Cómo te llamas en realidad, cuál es tu verdadero nombre?",
                "¿Todos los días vienes desde el sur apoyado en tus muletas?",
                "¿De casualidad conoces la combinación de esa puerta gris que tienes aquí al lado?"
            };

            // Procedural crutch swing-through gait + silent outstretched right hand controller
            NpcAnimationController animCtrl = root.AddComponent<NpcAnimationController>();
            animCtrl.Bind(point, bobble, bobble.VisualRoot);

            // Peripheral southern arrival/departure & server state sync controller
            ElRimanPeripheralController controller = root.AddComponent<ElRimanPeripheralController>();
            controller.BindComponents(point, bobble, animCtrl, capsule);

            // Notify FirstPersonPlayer so its InteractionPoint cache includes El Riman immediately
            FirstPersonPlayer player = UnityEngine.Object.FindFirstObjectByType<FirstPersonPlayer>();
            if (player != null)
            {
                player.InvalidateCachedInteractionPoints();
            }

            return controller;
        }

        private static void TrySpawnInScene(Scene scene)
        {
            if (!IsBorderCorridorScene(scene)) return;
            EnsureSpawned(forceEvenOutsideBorderScene: false);
        }

        private static bool IsBorderCorridorScene(Scene scene)
        {
            return scene.IsValid() &&
                   string.Equals(scene.name, "BorderCorridorScene", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Presentation &amp; peripheral presence controller for "El Riman" (`el-riman`).
    ///
    /// Invariants:
    /// 1. Consumes authoritative World Core state via GET /api/world/peripheral-npcs/el-riman/state
    ///    with deterministic America/Ciudad_Juarez offline fallback matching `el-riman-character.ts`.
    /// 2. Enters from South Av. Benito Juárez (-8.85, 0.20, -58.50) at 08:58:55 on crutches (~0.73 m/s)
    ///    across the accessible SW &amp; NW Calle Azucenas curb ramps to arrive at (-11.52, 0.20, -13.05)
    ///    at 09:00:00 sharp, backed against the narrow wall between México Mágico and the gray keypad door.
    /// 3. Departs at 20:00:00 along the reverse path and disappears cleanly into `off_stage` at 20:01:05
    ///    with renderers, collider, minimap/radar blips, and [E] prompt fully suppressed.
    /// 4. Never emits unsolicited speech when extending his right hand; lowers his right hand immediately
    ///    when the player opens dialogue (`NotifyDialogueState(true)`).
    /// </summary>
    public class ElRimanPeripheralController : MonoBehaviour
    {
        public static readonly Vector3 SouthOriginPosition = new Vector3(-8.85f, 0.20f, -108.00f);
        public static readonly Vector3 WallStationPosition = new Vector3(-11.44f, 0.20f, -13.04f);
        public static readonly Vector3 WallStationForward = Vector3.right; // +X facing Avenida Benito Juárez
        public static readonly Vector3 BonanzaDeadSignWorldPosition = new Vector3(-10.70f, 2.34f, -20.62f);
        public const float MorningGlanceStartZ = -23.00f;
        public const float MorningGlanceEndZ = -20.80f;

        public const float CrutchSpeedMps = 0.7277f;
        public const float TransitDurationSeconds = 130.0f;
        private const int StationStartSec = 9 * 3600;                  // 09:00:00
        private const int InboundStartSec = StationStartSec - 130;     // 08:57:50
        private const int StationEndSec = 20 * 3600;                   // 20:00:00
        private const int OutboundEndSec = StationEndSec + 130;        // 20:02:10

        public static readonly Vector3[] InboundWaypoints = new[]
        {
            new Vector3(-8.85f, 0.20f, -108.00f),
            new Vector3(-8.85f, 0.20f, -46.00f),
            new Vector3(-7.70f, 0.20f, -38.26f),
            new Vector3(-7.70f, 0.20f, -28.51f),
            new Vector3(-8.50f, 0.20f, -14.80f),
            new Vector3(-11.44f, 0.20f, -13.04f)
        };

        [Header("References")]
        [SerializeField] private ApiClient apiClient;
        [SerializeField] private InteractionPoint interactionPoint;
        [SerializeField] private BobbleheadCharacter bobbleheadCharacter;
        [SerializeField] private NpcAnimationController animationController;
        [SerializeField] private CapsuleCollider bodyCollider;

        [Header("Polling")]
        [SerializeField] private float pollIntervalSeconds = 1.0f;

        private Coroutine _pollCoroutine;
        private bool _isDialogueOpen = false;
        private bool _isCurrentlyPresent = false;
        private bool _hasSnappedInitialPosition = false;
        private bool _hasServerSync = false;
        private float _secondsSinceLastServerSync = 999f;

        private string _presencePhase = "off_stage";
        private string _movementState = "stationary";
        private string _activityState = "off_duty";
        private string _currentWaypointId = "wp_riman_south_origin";
        private Vector3 _targetPosition = SouthOriginPosition;
        private Vector3 _targetHeading = Vector3.forward;
        private Vector3 _activeSegmentEnd = SouthOriginPosition;
        private bool _hasActiveSegmentEnd = false;
        private float _authoritativeSpeedMps = 0f;
        private float _authoritativeMaxCatchUpSpeedMps = 0f;
        private NpcPositionResyncReason _lastResyncReason = NpcPositionResyncReason.None;
        private float _secondsSinceTargetUpdate = 0f;
        public NpcPositionResyncReason LastResyncReason => _lastResyncReason;
        public float AuthoritativeMaxCatchUpSpeedMps => _authoritativeMaxCatchUpSpeedMps;
        public float VisualSpeedMps => _visualSpeedMps;
        private bool _isSuspendedByDialogue = false;
        private bool _isPerformingMorningSignGlance = false;
        private Vector3 _lastFramePosition = SouthOriginPosition;
        private float _visualSpeedMps = 0f;

        public const float ServerUnavailabilityThresholdSeconds = 3.5f;

        private readonly NpcAuthorityClockCoordinator _clockCoordinator = new NpcAuthorityClockCoordinator();
        private bool _isRequestInFlight = false;
        private int _requestGeneration = 0;
        private const float RequestInFlightTimeoutSeconds = 13.0f;
        private bool _hasPollStartedMonotonicSec = false;
        private double _pollStartedMonotonicSec = 0.0;
        private double _requestStartedMonotonicSec = 0.0;
        private bool _hasLastPollAttemptMonotonicSec = false;
        private double _lastPollAttemptMonotonicSec = 0.0;
        private bool _hasLastFallbackTickMonotonicSec = false;
        private double _lastFallbackTickMonotonicSec = 0.0;

        private Func<double> _monotonicClockProvider = NpcAuthorityClockCoordinator.GetMonotonicRuntimeSeconds;
        private Func<DateTime> _fallbackUtcNowProvider = () => DateTime.UtcNow;
        private Action<string, Action<ElRimanStateResponseDto>, Action<string>> _stateTransportOverride;

        public NpcSnapshotAuthority ActiveAuthority => _clockCoordinator.ActiveAuthority;
        public DateTime LastWorldCoreWatermarkUtc => _clockCoordinator.LastWorldCoreWatermarkUtc;
        public DateTime LastLocalFallbackWatermarkUtc => _clockCoordinator.LastLocalFallbackWatermarkUtc;
        public int RejectedStaleSnapshotCount { get; private set; }
        public int RejectedInvalidSnapshotCount { get; private set; }
        public int RejectedMissingSnapshotCount { get; private set; }
        public float SecondsSinceLastServerSync => _secondsSinceLastServerSync;
        public bool IsRequestInFlight => _isRequestInFlight;
        public int CurrentRequestGeneration => _requestGeneration;
        public int DispatchedRequestCount { get; private set; }
        public int FallbackApplyCount { get; private set; }
        public int IgnoredLateCallbackCount { get; private set; }
        public bool IsWorldCoreAvailableNow => _clockCoordinator.IsWorldCoreAvailable(
            GetMonotonicNowSeconds(),
            ServerUnavailabilityThresholdSeconds);

        private double GetMonotonicNowSeconds()
        {
            return _monotonicClockProvider != null
                ? _monotonicClockProvider()
                : NpcAuthorityClockCoordinator.GetMonotonicRuntimeSeconds();
        }

        /// <summary>
        /// Configures deterministic clock and transport hooks for asynchronous PlayMode tests
        /// exercising the real <see cref="PollStateRoutine"/> loop without altering ApiClient.
        /// Passing <c>null</c> preserves/restores the production default for that hook.
        /// </summary>
        public void ConfigureAsyncRuntimeForTesting(
            Func<double> monotonicClockProvider,
            Func<DateTime> fallbackUtcNowProvider,
            Action<string, Action<ElRimanStateResponseDto>, Action<string>> stateTransportOverride)
        {
            _monotonicClockProvider = monotonicClockProvider ?? NpcAuthorityClockCoordinator.GetMonotonicRuntimeSeconds;
            _fallbackUtcNowProvider = fallbackUtcNowProvider ?? (() => DateTime.UtcNow);
            _stateTransportOverride = stateTransportOverride;
        }

        public void SimulateServerSilenceSecondsForTesting(float elapsedSeconds)
        {
            _clockCoordinator.ShiftWorldCoreAvailabilityForTesting(elapsedSeconds);
            _secondsSinceLastServerSync = _clockCoordinator.HasWorldCoreAvailability
                ? (float)_clockCoordinator.GetSecondsSinceLastWorldCoreResponse(GetMonotonicNowSeconds())
                : 999f;
        }

        public bool TryApplyLocalFallbackIfWorldCoreUnavailable(DateTime utcNow)
        {
            if (IsWorldCoreAvailableNow)
            {
                return false;
            }
            ApplyDeterministicLocalClockFallback(utcNow, forceResync: false);
            return true;
        }

        public string CurrentPresencePhase => _presencePhase;
        public bool IsPresentInScene => _isCurrentlyPresent;
        public bool IsPerformingMorningSignGlance => _isPerformingMorningSignGlance;
        public InteractionPoint Point => interactionPoint;
        public BobbleheadCharacter Character => bobbleheadCharacter;
        public NpcAnimationController AnimationController => animationController;

        public void BindComponents(
            InteractionPoint point,
            BobbleheadCharacter bobble,
            NpcAnimationController anim,
            CapsuleCollider col)
        {
            interactionPoint = point;
            bobbleheadCharacter = bobble;
            animationController = anim;
            bodyCollider = col;
            NpcGroundingUtility.EnsureIgnoredAgainstPlayer(transform);
            SetPresenceVisible(false);
        }

        private void Awake()
        {
            if (interactionPoint == null) interactionPoint = GetComponent<InteractionPoint>();
            if (bobbleheadCharacter == null) bobbleheadCharacter = GetComponent<BobbleheadCharacter>();
            if (animationController == null) animationController = GetComponent<NpcAnimationController>();
            if (bodyCollider == null) bodyCollider = GetComponent<CapsuleCollider>();
            _lastFramePosition = transform.position;
            SetPresenceVisible(false);
        }

        private void Start()
        {
            if (apiClient == null)
            {
                apiClient = FindAnyObjectByType<ApiClient>();
            }
            NpcGroundingUtility.EnsureIgnoredAgainstPlayer(transform);
            if (Application.isPlaying && _pollCoroutine == null)
            {
                _pollCoroutine = StartCoroutine(PollStateRoutine());
            }
        }

        private void OnDestroy()
        {
            if (_pollCoroutine != null)
            {
                StopCoroutine(_pollCoroutine);
                _pollCoroutine = null;
            }
        }

        /// <summary>
        /// Called by FirstPersonPlayer when dialogue opens or closes with El Riman.
        /// Immediately lowers his outstretched right hand and pauses any active crutch walk.
        /// </summary>
        public void NotifyDialogueState(bool isOpen)
        {
            _isDialogueOpen = isOpen;
            if (animationController != null)
            {
                animationController.SetPlayerDialogueActive(isOpen);
            }
        }

        private IEnumerator PollStateRoutine()
        {
            yield return null;
            while (enabled)
            {
                double nowMono = GetMonotonicNowSeconds();
                if (!_hasPollStartedMonotonicSec)
                {
                    _pollStartedMonotonicSec = nowMono;
                    _hasPollStartedMonotonicSec = true;
                }

                // 1. Timeout in-flight request strictly by monotonic runtime clock.
                if (_isRequestInFlight && (nowMono - _requestStartedMonotonicSec) >= RequestInFlightTimeoutSeconds)
                {
                    _requestGeneration++;
                    _isRequestInFlight = false;
                }

                // 2. Dispatch next request on poll cadence without overlapping an in-flight request.
                double pollCadence = Mathf.Max(0.5f, pollIntervalSeconds);
                if (!_isRequestInFlight &&
                    (!_hasLastPollAttemptMonotonicSec || (nowMono - _lastPollAttemptMonotonicSec) >= pollCadence))
                {
                    if (_stateTransportOverride == null && apiClient == null)
                    {
                        apiClient = FindAnyObjectByType<ApiClient>();
                    }

                    if (_stateTransportOverride != null || apiClient != null)
                    {
                        _isRequestInFlight = true;
                        _requestStartedMonotonicSec = nowMono;
                        _hasLastPollAttemptMonotonicSec = true;
                        _lastPollAttemptMonotonicSec = nowMono;
                        int reqGen = ++_requestGeneration;
                        DispatchedRequestCount++;

                        Action<ElRimanStateResponseDto> onSuccess = res =>
                        {
                            if (reqGen != _requestGeneration)
                            {
                                IgnoredLateCallbackCount++;
                                return;
                            }
                            _isRequestInFlight = false;
                            if (res != null && res.success && res.state != null)
                            {
                                ApplyAuthoritativeStateDetailed(
                                    res.state,
                                    forceResync: false,
                                    authority: NpcSnapshotAuthority.WorldCore,
                                    requireTimestamp: true);
                            }
                        };

                        Action<string> onError = _ =>
                        {
                            if (reqGen != _requestGeneration)
                            {
                                IgnoredLateCallbackCount++;
                                return;
                            }
                            _isRequestInFlight = false;
                        };

                        if (_stateTransportOverride != null)
                        {
                            _stateTransportOverride("player-1", onSuccess, onError);
                        }
                        else
                        {
                            apiClient.GetElRimanState("player-1", onSuccess, onError);
                        }
                    }
                }

                // 3. Evaluate availability and controlled fallback independently of HTTP wait.
                //    Allows LocalFallback to activate past 3.5 s even while a request stays pending.
                EvaluatePendingAvailabilityAndFallback(nowMono);

                yield return null;
            }
        }

        private void EvaluatePendingAvailabilityAndFallback(double nowMono)
        {
            if (_clockCoordinator.IsWorldCoreAvailable(nowMono, ServerUnavailabilityThresholdSeconds))
            {
                _hasLastFallbackTickMonotonicSec = false;
                return;
            }

            if (!_clockCoordinator.HasWorldCoreAvailability &&
                _isRequestInFlight &&
                (nowMono - _pollStartedMonotonicSec) <= ServerUnavailabilityThresholdSeconds)
            {
                return;
            }

            double fallbackCadence = Mathf.Max(0.5f, pollIntervalSeconds);
            if (_hasLastFallbackTickMonotonicSec && (nowMono - _lastFallbackTickMonotonicSec) < fallbackCadence)
            {
                return;
            }

            _hasLastFallbackTickMonotonicSec = true;
            _lastFallbackTickMonotonicSec = nowMono;
            DateTime fallbackUtc = _fallbackUtcNowProvider != null ? _fallbackUtcNowProvider() : DateTime.UtcNow;
            if (TryApplyLocalFallbackIfWorldCoreUnavailable(fallbackUtc))
            {
                FallbackApplyCount++;
            }
        }

        /// <summary>
        /// Applies an authoritative state snapshot received from GET /api/world/peripheral-npcs/el-riman/state.
        /// Distance alone NEVER triggers a snap; snaps require initial placement, stage transition,
        /// or explicit resynchronization (<paramref name="forceResync"/> or <c>dto.forceResync</c>).
        /// </summary>
        public bool ApplyAuthoritativeState(
            ElRimanWorldStateDto dto,
            bool forceResync = false,
            NpcSnapshotAuthority authority = NpcSnapshotAuthority.WorldCore,
            bool requireTimestamp = false)
        {
            SnapshotAcceptResult res = ApplyAuthoritativeStateDetailed(dto, forceResync, authority, requireTimestamp);
            return NpcAuthorityClockCoordinator.IsFreshAcceptance(res) || res == SnapshotAcceptResult.DuplicateTimestamp;
        }

        public SnapshotAcceptResult ApplyAuthoritativeStateDetailed(
            ElRimanWorldStateDto dto,
            bool forceResync = false,
            NpcSnapshotAuthority authority = NpcSnapshotAuthority.WorldCore,
            bool requireTimestamp = false)
        {
            if (dto == null) return SnapshotAcceptResult.RejectedInvalidTimestamp;

            SnapshotAcceptResult clockRes = _clockCoordinator.EvaluateAndAccept(
                authority,
                dto.evaluatedAt,
                forceResync || dto.forceResync,
                requireTimestamp);
            if (clockRes == SnapshotAcceptResult.RejectedStaleTimestamp)
            {
                RejectedStaleSnapshotCount++;
                return clockRes;
            }
            if (clockRes == SnapshotAcceptResult.RejectedInvalidTimestamp)
            {
                RejectedInvalidSnapshotCount++;
                return clockRes;
            }
            if (clockRes == SnapshotAcceptResult.RejectedMissingTimestamp)
            {
                RejectedMissingSnapshotCount++;
                return clockRes;
            }
            if (authority == NpcSnapshotAuthority.WorldCore &&
                NpcAuthorityClockCoordinator.IsValidServerAvailabilityResponse(clockRes))
            {
                _clockCoordinator.RecordWorldCoreAvailability(
                    clockRes,
                    GetMonotonicNowSeconds());
                _hasServerSync = true;
                _secondsSinceLastServerSync = 0f;
                _hasLastFallbackTickMonotonicSec = false;
            }
            if (clockRes == SnapshotAcceptResult.DuplicateTimestamp)
            {
                // Strict idempotency: keep World Core availability/authority updated above,
                // but NEVER re-apply duplicate state or snap, even if forceResync is true.
                return clockRes;
            }

            bool wasPresent = _isCurrentlyPresent;
            _presencePhase = string.IsNullOrEmpty(dto.presencePhase) ? "off_stage" : dto.presencePhase;
            _isCurrentlyPresent = dto.isPresentInScene;
            _movementState = string.IsNullOrEmpty(dto.movementState) ? "stationary" : dto.movementState;
            _activityState = string.IsNullOrEmpty(dto.activityState) ? "off_duty" : dto.activityState;
            _currentWaypointId = dto.currentWaypointId ?? "";
            _authoritativeSpeedMps = Mathf.Max(0f, dto.currentSpeedMps);
            _authoritativeMaxCatchUpSpeedMps = _authoritativeSpeedMps > 0.05f
                ? NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(_authoritativeSpeedMps, dto.maxCatchUpSpeedMps)
                : (!float.IsNaN(dto.maxCatchUpSpeedMps) && !float.IsInfinity(dto.maxCatchUpSpeedMps) && dto.maxCatchUpSpeedMps > 0.01f
                    ? dto.maxCatchUpSpeedMps
                    : NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(CrutchSpeedMps));
            _isSuspendedByDialogue = dto.isSuspendedByPlayerInteraction || _isDialogueOpen;
            _secondsSinceTargetUpdate = 0f;

            if (dto.position != null)
            {
                _targetPosition = new Vector3(dto.position.x, dto.position.y, dto.position.z);
            }
            if (dto.forwardHeading != null)
            {
                Vector3 h = new Vector3(dto.forwardHeading.x, 0f, dto.forwardHeading.z);
                if (h.sqrMagnitude > 0.0001f) _targetHeading = h.normalized;
            }
            if (dto.activeSegmentEndPosition != null)
            {
                _activeSegmentEnd = new Vector3(
                    dto.activeSegmentEndPosition.x,
                    dto.activeSegmentEndPosition.y,
                    dto.activeSegmentEndPosition.z);
                _hasActiveSegmentEnd = true;
            }
            else
            {
                _hasActiveSegmentEnd = false;
            }

            if (interactionPoint != null)
            {
                interactionPoint.canInteract = dto.canInteract && _isCurrentlyPresent;
                interactionPoint.activityState = _activityState;
                interactionPoint.movementState = _movementState;
                interactionPoint.currentWaypointId = _currentWaypointId;
                interactionPoint.destinationWaypointId = dto.destinationWaypointId ?? "";
                interactionPoint.activeRouteId = dto.activeRouteId ?? "";
                interactionPoint.progression = dto.progression;
                interactionPoint.isSuspendedByPlayerInteraction = _isSuspendedByDialogue;
                interactionPoint.interactionAvailability = !_isCurrentlyPresent
                    ? "off_duty"
                    : (_movementState == "moving" ? "available_in_transit" : "available_normal");
                interactionPoint.interactionMode = !_isCurrentlyPresent
                    ? "closed"
                    : (_movementState == "moving" ? "in_transit" : "normal_service");
                if (dto.activityTitle != null)
                {
                    interactionPoint.activityTitleEn = dto.activityTitle.en ?? "";
                    interactionPoint.activityTitleEs = dto.activityTitle.es ?? "";
                }
            }

            // Snap ONLY on initial placement, off_stage -> on_stage transition, or explicit resync.
            NpcPositionResyncReason resyncReason = NpcPositionResyncReason.None;
            if (_isCurrentlyPresent)
            {
                if (!_hasSnappedInitialPosition)
                {
                    resyncReason = NpcPositionResyncReason.InitialPlacement;
                }
                else if (!wasPresent)
                {
                    resyncReason = NpcPositionResyncReason.StageTransition;
                }
                else if (forceResync || dto.forceResync)
                {
                    resyncReason = NpcPositionResyncReason.ExplicitAuthoritativeResync;
                }
            }
            _lastResyncReason = resyncReason;

            if (_isCurrentlyPresent && resyncReason != NpcPositionResyncReason.None)
            {
                Vector3 grounded = _targetPosition;
                grounded.y = ResolveGroundedSurfaceY(grounded);
                transform.position = grounded;
                if (_targetHeading.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(_targetHeading, Vector3.up);
                }
                _lastFramePosition = grounded;
                _hasSnappedInitialPosition = true;
            }
            else if (!_isCurrentlyPresent)
            {
                _hasSnappedInitialPosition = false;
            }

            SetPresenceVisible(_isCurrentlyPresent);
            UpdateMorningSignGlance();
            return clockRes;
        }

        /// <summary>
        /// Pure deterministic local evaluation mirroring `evaluateElRimanWorldState` in TypeScript
        /// when running standalone without the Node.js server or during deterministic EditMode/PlayMode tests.
        /// Uses the independent <see cref="NpcSnapshotAuthority.LocalFallback"/> watermark so it NEVER
        /// contaminates World Core's chronological state.
        /// </summary>
        public void ApplyDeterministicLocalClockFallback(DateTime utcNow, bool forceResync = false)
        {
            DateTime utcKind = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            TimeZoneInfo juarezTz = ResolveJuarezTimeZone();
            DateTime local = juarezTz != null
                ? TimeZoneInfo.ConvertTimeFromUtc(utcKind, juarezTz)
                : utcKind.ToLocalTime();

            double secOfDay = local.Hour * 3600.0 + local.Minute * 60.0 + local.Second + local.Millisecond / 1000.0;
            ApplyDeterministicSecondsOfDay(secOfDay, forceResync: forceResync, evaluatedAtIso: utcKind.ToString("O"));
        }

        /// <summary>
        /// Deterministic evaluation for an explicit civil time-of-day in seconds (0..86400).
        /// Exposed for automated schedule verification tests.
        /// </summary>
        public void ApplyDeterministicSecondsOfDay(double secOfDay, bool forceResync = true, string evaluatedAtIso = null)
        {
            var dto = new ElRimanWorldStateDto
            {
                npcId = ElRimanRuntimeSpawner.CharacterId,
                canonicalName = "El Riman",
                isSuspendedByPlayerInteraction = _isDialogueOpen,
                evaluatedAt = evaluatedAtIso
            };

            if (secOfDay >= InboundStartSec && secOfDay < StationStartSec)
            {
                float progress = Mathf.Clamp01((float)((secOfDay - InboundStartSec) / TransitDurationSeconds));
                SamplePolyline(InboundWaypoints, false, progress, out Vector3 pos, out Vector3 heading, out Vector3 segEnd);
                dto.presencePhase = "inbound_walk";
                dto.isPresentInScene = true;
                dto.canInteract = true;
                dto.movementState = _isDialogueOpen ? "stationary" : "moving";
                dto.activityState = "available";
                dto.currentSpeedMps = _isDialogueOpen ? 0f : CrutchSpeedMps;
                dto.progression = progress;
                dto.position = new Vector3Dto { x = pos.x, y = pos.y, z = pos.z };
                dto.forwardHeading = new HeadingDto { x = heading.x, z = heading.z };
                dto.activeSegmentEndPosition = new Vector3Dto { x = segEnd.x, y = segEnd.y, z = segEnd.z };
            }
            else if (secOfDay >= StationStartSec && secOfDay < StationEndSec)
            {
                dto.presencePhase = "at_wall_station";
                dto.isPresentInScene = true;
                dto.canInteract = true;
                dto.movementState = "stationary";
                dto.activityState = "available";
                dto.currentSpeedMps = 0f;
                dto.progression = 0f;
                dto.currentWaypointId = "wp_riman_wall_station";
                dto.position = new Vector3Dto { x = WallStationPosition.x, y = WallStationPosition.y, z = WallStationPosition.z };
                dto.forwardHeading = new HeadingDto { x = 1f, z = 0f };
                dto.activeSegmentEndPosition = dto.position;
            }
            else if (secOfDay >= StationEndSec && secOfDay < OutboundEndSec)
            {
                float progress = Mathf.Clamp01((float)((secOfDay - StationEndSec) / TransitDurationSeconds));
                SamplePolyline(InboundWaypoints, true, progress, out Vector3 pos, out Vector3 heading, out Vector3 segEnd);
                dto.presencePhase = "outbound_walk";
                dto.isPresentInScene = true;
                dto.canInteract = true;
                dto.movementState = _isDialogueOpen ? "stationary" : "moving";
                dto.activityState = "available";
                dto.currentSpeedMps = _isDialogueOpen ? 0f : CrutchSpeedMps;
                dto.progression = progress;
                dto.position = new Vector3Dto { x = pos.x, y = pos.y, z = pos.z };
                dto.forwardHeading = new HeadingDto { x = heading.x, z = heading.z };
                dto.activeSegmentEndPosition = new Vector3Dto { x = segEnd.x, y = segEnd.y, z = segEnd.z };
            }
            else
            {
                dto.presencePhase = "off_stage";
                dto.isPresentInScene = false;
                dto.canInteract = false;
                dto.movementState = "stationary";
                dto.activityState = "off_duty";
                dto.currentSpeedMps = 0f;
                dto.progression = 0f;
                dto.currentWaypointId = "wp_riman_south_origin";
                dto.position = new Vector3Dto { x = SouthOriginPosition.x, y = SouthOriginPosition.y, z = SouthOriginPosition.z };
                dto.forwardHeading = new HeadingDto { x = 0f, z = 1f };
                dto.activeSegmentEndPosition = dto.position;
            }

            ApplyAuthoritativeState(
                dto,
                forceResync,
                authority: NpcSnapshotAuthority.LocalFallback,
                requireTimestamp: !string.IsNullOrEmpty(evaluatedAtIso));
        }

        private void Update()
        {
            StepVisualMovement(Time.deltaTime);
        }

        public void StepVisualMovement(float dt)
        {
            if (dt < 0f) dt = 0f;
            _secondsSinceLastServerSync = _clockCoordinator.HasWorldCoreAvailability
                ? (float)_clockCoordinator.GetSecondsSinceLastWorldCoreResponse(GetMonotonicNowSeconds())
                : 999f;
            _secondsSinceTargetUpdate += dt;

            if (!_isCurrentlyPresent)
            {
                _visualSpeedMps = 0f;
                return;
            }

            Vector3 goal = _targetPosition;
            bool activelyMoving = string.Equals(_movementState, "moving", StringComparison.OrdinalIgnoreCase) &&
                                  !_isSuspendedByDialogue && !_isDialogueOpen && _authoritativeSpeedMps > 0.05f;

            if (activelyMoving)
            {
                float leadSec = Mathf.Clamp(_secondsSinceTargetUpdate, 0f, Mathf.Min(1.05f, pollIntervalSeconds * 1.05f));
                float leadDist = _authoritativeSpeedMps * leadSec;
                if (_hasActiveSegmentEnd)
                {
                    goal = Vector3.MoveTowards(_targetPosition, _activeSegmentEnd, leadDist);
                }
                else if (_targetHeading.sqrMagnitude > 0.001f)
                {
                    goal = _targetPosition + _targetHeading * leadDist;
                }
            }

            goal.y = ResolveGroundedSurfaceY(goal);

            float distXZ = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(goal.x, goal.z));

            if (distXZ > 0.002f)
            {
                float stepSpeed = activelyMoving
                    ? NpcLocomotionRecoveryPolicy.ComputeBoundedStepSpeed(_authoritativeSpeedMps, distXZ, _authoritativeMaxCatchUpSpeedMps)
                    : NpcLocomotionRecoveryPolicy.ComputeStationarySettleSpeed(CrutchSpeedMps, distXZ);
                Vector3 nextPos = Vector3.MoveTowards(transform.position, goal, stepSpeed * dt);
                float targetY = NpcGroundingUtility.ResolveStepGroundedY(nextPos, _targetHeading);
                nextPos.y = targetY > nextPos.y + 0.015f
                    ? targetY
                    : Mathf.MoveTowards(transform.position.y, targetY, 2.4f * dt);
                transform.position = nextPos;
            }
            else
            {
                transform.position = new Vector3(goal.x, Mathf.Lerp(transform.position.y, goal.y, Mathf.Clamp01(dt * 14f)), goal.z);
            }

            if (_targetHeading.sqrMagnitude > 0.001f)
            {
                Quaternion desiredRot = Quaternion.LookRotation(_targetHeading, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Mathf.Clamp01(dt * 5.5f));
            }

            float movedXZ = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(_lastFramePosition.x, _lastFramePosition.z));
            _visualSpeedMps = dt > 0.0001f ? (movedXZ / dt) : 0f;
            _lastFramePosition = transform.position;

            if (animationController != null)
            {
                UpdateMorningSignGlance();
                animationController.SetPlayerDialogueActive(_isDialogueOpen || _isSuspendedByDialogue);
                animationController.SyncPresentationInputs(
                    _movementState,
                    _movementState == "moving" ? "available_in_transit" : "available_normal",
                    _movementState == "moving" ? "in_transit" : "normal_service",
                    _activityState,
                    _currentWaypointId,
                    true,
                    _visualSpeedMps,
                    "community_player_proxy");
                animationController.SyncAutonomousBehavior(
                    "fixed_anchor_scheduled",
                    (_isDialogueOpen || _isSuspendedByDialogue) ? "player_interaction_paused" : "fixed_station",
                    (_isDialogueOpen || _isSuspendedByDialogue) ? "player_interaction_suspended" : "scheduled_routine_transition",
                    "none",
                    _isDialogueOpen || _isSuspendedByDialogue);
            }
        }

        private void UpdateMorningSignGlance()
        {
            float currentZ = _hasSnappedInitialPosition ? transform.position.z : _targetPosition.z;
            bool shouldGlance =
                _isCurrentlyPresent &&
                !_isDialogueOpen &&
                !_isSuspendedByDialogue &&
                string.Equals(_presencePhase, "inbound_walk", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(_movementState, "moving", StringComparison.OrdinalIgnoreCase) &&
                currentZ >= MorningGlanceStartZ &&
                currentZ <= MorningGlanceEndZ;

            _isPerformingMorningSignGlance = shouldGlance;
            if (animationController != null)
            {
                animationController.SetAmbientGlanceTarget(shouldGlance ? (Vector3?)BonanzaDeadSignWorldPosition : null);
            }
        }

        private void SetPresenceVisible(bool visible)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].enabled = visible;
            }
            if (bodyCollider != null)
            {
                bodyCollider.enabled = visible;
            }
            if (interactionPoint != null)
            {
                interactionPoint.isHiddenUntilAuthoritativeSync = !visible;
            }
        }

        private static void SamplePolyline(
            Vector3[] waypoints,
            bool reverse,
            float progress01,
            out Vector3 position,
            out Vector3 heading,
            out Vector3 segmentEnd)
        {
            int count = waypoints.Length;
            float totalLen = 0f;
            float[] legLens = new float[count - 1];
            for (int i = 0; i < count - 1; i++)
            {
                Vector3 a = reverse ? waypoints[count - 1 - i] : waypoints[i];
                Vector3 b = reverse ? waypoints[count - 2 - i] : waypoints[i + 1];
                legLens[i] = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                totalLen += legLens[i];
            }

            float targetMeters = Mathf.Clamp01(progress01) * totalLen;
            float acc = 0f;
            for (int i = 0; i < count - 1; i++)
            {
                Vector3 a = reverse ? waypoints[count - 1 - i] : waypoints[i];
                Vector3 b = reverse ? waypoints[count - 2 - i] : waypoints[i + 1];
                float len = legLens[i];
                bool isLast = i == count - 2;
                if (targetMeters <= acc + len || isLast)
                {
                    float localT = len > 0.0001f ? Mathf.Clamp01((targetMeters - acc) / len) : 1f;
                    position = Vector3.Lerp(a, b, localT);
                    Vector3 delta = b - a;
                    delta.y = 0f;
                    heading = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.forward;
                    segmentEnd = b;
                    return;
                }
                acc += len;
            }

            position = reverse ? waypoints[0] : waypoints[count - 1];
            heading = reverse ? Vector3.back : Vector3.right;
            segmentEnd = position;
        }

        private static float ResolveGroundedSurfaceY(Vector3 candidatePos)
        {
            return NpcGroundingUtility.ResolveGroundedSurfaceY(candidatePos);
        }

        private static TimeZoneInfo ResolveJuarezTimeZone()
        {
            string[] candidates = { "America/Ciudad_Juarez", "Mountain Standard Time", "America/Denver" };
            for (int i = 0; i < candidates.Length; i++)
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(candidates[i]);
                }
                catch
                {
                    // Try next platform timezone identifier
                }
            }
            return null;
        }
    }
}
