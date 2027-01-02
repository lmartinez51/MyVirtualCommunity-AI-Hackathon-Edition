using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.Progression;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Runtime spawner that instantiates "El Señor de Los Suelos"
    /// (`NPC_ElSenorDeLosSuelos`) cleanly into BorderCorridorScene without
    /// modifying BorderCorridorScene.unity on disk (same pattern as
    /// ElRimanRuntimeSpawner: spawn in runtime, never touch the .unity file).
    /// </summary>
    public static class ElSenorRuntimeSpawner
    {
        public const string CharacterId = "el-senor-de-los-suelos";
        public const string ObjectName = "NPC_ElSenorDeLosSuelos";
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
        /// Spawns or retrieves NPC_ElSenorDeLosSuelos inside BorderCorridorScene.
        /// Safe to call from both runtime and automated EditMode/PlayMode tests.
        /// </summary>
        public static ElSenorPeripheralController EnsureSpawned(bool forceEvenOutsideBorderScene = false)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!forceEvenOutsideBorderScene && !IsBorderCorridorScene(activeScene))
            {
                return null;
            }

            ElSenorPeripheralController existing = UnityEngine.Object.FindFirstObjectByType<ElSenorPeripheralController>();
            if (existing != null)
            {
                return existing;
            }

            GameObject root = new GameObject(ObjectName);
            root.transform.position = ElSenorPeripheralController.FirstNightSurfaceEntry;
            root.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

            // Solid capsule collider (disabled automatically while off_stage)
            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.89f, 0f);
            capsule.radius = 0.28f;
            capsule.height = 1.78f;

            // Stylized Bobblehead: navy polo, short hair, clean-shaven, continuous
            // gold chain with a front-facing "BLC" pendant (no hat, no crutches).
            BobbleheadCharacter bobble = root.AddComponent<BobbleheadCharacter>();
            bobble.Initialize(BobbleheadConfig.CreateElSenorDeLosSuelosConfig());

            // Authoritative InteractionPoint metadata
            InteractionPoint point = root.AddComponent<InteractionPoint>();
            point.category = InteractionCategory.PeripheralResident;
            point.characterId = CharacterId;
            point.characterName = "El Señor de Los Suelos";
            point.characterRole = "Guardián del túnel · Cobra un cruce, abre la puerta";
            point.avatar = "[Señor]";
            point.actorArchetype = "community_player_proxy";
            point.hasEmploymentSchedule = false;
            point.canEnterOffDuty = true;
            point.isWitness = false;
            point.witnessClassification = "none";
            point.witnessId = "";
            point.landmarkId = "corridor:sewer-gardenias-east-door";
            point.title = "El Señor de Los Suelos";
            point.subtitle = "Alcantarillado · El Nudo · 11:50 PM – 12:00 AM";
            point.address = "El Nudo, ramal Gardenias Este, alcantarillado";
            point.description = "Un hombre de polo azul marino y cadena de oro con dije 'BLC' que llega cada noche a las 11:50 PM, espera cinco minutos en El Nudo y abre la puerta metálica del túnel durante sesenta segundos. Un cruce, un precio — nunca vende la llave.";
            point.backendFeatureNotice = "AI Peripheral Resident · Nightly 11:50 PM arrival, 300 s wait at El Nudo, 60 s door window. Payment buys ONE crossing, never the key.";
            point.interactionRadius = 2.15f;
            point.promptText = "Press [E] to talk to El Señor de Los Suelos";
            point.isHiddenUntilAuthoritativeSync = true;
            point.canInteract = false;
            point.activityState = "off_duty";
            point.interactionAvailability = "off_duty";
            point.contextualGreetingEs = "*Se ajusta el polo azul marino y mira hacia la puerta metálica.* \"Buenas noches. Un cruce, un precio. Yo abro, tú pasas, yo cierro.\"";
            point.contextualGreetingEn = "*Straightens his navy polo and glances at the steel door.* \"Good evening. One crossing, one price. I open, you pass, I close.\"";
            point.suggestedPromptsEn = new[]
            {
                "How much is one crossing?",
                "Do you open that steel door yourself?",
                "Why do you only come at night?"
            };
            point.suggestedPromptsEs = new[]
            {
                "¿Cuánto cuesta un cruce?",
                "¿Tú abres esa puerta metálica?",
                "¿Por qué solo vienes de noche?"
            };

            // Procedural walk gait controller (shared NPC animation stack)
            NpcAnimationController animCtrl = root.AddComponent<NpcAnimationController>();
            animCtrl.Bind(point, bobble, bobble.VisualRoot);

            // Peripheral nightly arrival/departure & server state sync controller
            ElSenorPeripheralController controller = root.AddComponent<ElSenorPeripheralController>();
            controller.BindComponents(point, bobble, animCtrl, capsule);

            // Notify FirstPersonPlayer so its InteractionPoint cache includes El Señor immediately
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
    /// Presentation &amp; peripheral presence controller for "El Señor de Los Suelos"
    /// (`el-senor-de-los-suelos`).
    ///
    /// Invariants (approved design 2026-12-10, mirrored by the TS server agent):
    /// 1. Consumes authoritative World Core state via
    ///    GET /api/world/peripheral-npcs/el-senor-de-los-suelos/state with a
    ///    deterministic America/Ciudad_Juarez offline fallback
    ///    (EvaluateLocalFallback) when the server is silent for &gt; 3.5 s.
    /// 2. Arrives 23:50:00 Juarez time. First night: walks strictly on sidewalks
    ///    from (8.80, 0.20, -58.50) north along Av. Juárez East Sidewalk to SE
    ///    Gardenias corner (8.80, 0.20, 23.20), east along Calle Gardenias South
    ///    Sidewalk to (21.50, 0.20, 22.90) — completely clear of the Arch 4
    ///    pedestrian barrier — then north to Manhole #4 rim (21.50, 0.05, 27.55).
    ///    Later nights: fades in (3 s) at the entry manhole chosen by FNV-1a hash
    ///    of "YYYY-MM-DD" (manhole_juarez_azucenas excluded).
    /// 3. Choreographed 12 s manhole descent (open lid, climb partway into shaft,
    ///    pull lid shut overhead, finish ladder climb) and mirror-reverse 12 s
    ///    ascent. Walks dry sewer walkways around the La Cisterna balcony and down
    ///    the SW stairs to the circular central platform (2.15, -6.08, 28.00),
    ///    waits 300 s (last call at 270 s). IF this player paid for tonight's
    ///    crossing, climbs back up to the steel door, opens it for 60 s from
    ///    (20.0, -3.20, 28.95) facing north, closes it, and returns along dry
    ///    walkways to tonight's manhole.
    /// 4. He NEVER enters the tunnel. The payment buys ONE crossing, never the
    ///    key: the controller never touches hasTunnelKey.
    /// 5. canInteract is true only in wait_at_nudo, walk_to_door and
    ///    door_open_window.
    /// </summary>
    public class ElSenorPeripheralController : MonoBehaviour
    {
        // Production default: false (arrival uses 23:50:00 local time).
        // When enabled for debugging, arrival is now + 30 s and isFirstNight
        // is forced true (visible surface walk). Wait and door window stay
        // intact. The server carries the same flag; when it answers, the client
        // uses the server state, so a server anchor and the local anchor may
        // differ by a few seconds — the >10 m snap absorbs the difference.
        public const bool EL_SENOR_TEST_MODE = false;

        public const float WalkSpeedMps = 1.2f;
        public const float DescendAscendSeconds = 12f;
        public const float WaitSeconds = 60f;
        public const float LastCallAtWaitSeconds = 45f;
        public const float DoorWindowSeconds = 60f;
        public const float SurfaceArrivalFadeSeconds = 3f;
        public const float SurfaceDepartureFadeSeconds = 5f;
        public const float TestModeArrivalDelaySeconds = 30f;
        public const int ArrivalHour = 23;
        public const int ArrivalMinute = 50;
        public const int ArrivalSecond = 0;

        // First-night surface walk: strictly on sidewalks — Av. Juárez East Sidewalk
        // (X = 9.65, strictly clear of Bollard_EastAzucenas_Corner_1..3 at X = 7.57..8.78,
        // streetlights at X = 7.35, and Carlos at X = 10.50) north to SE Gardenias corner
        // (9.65, 0.20, 23.10), east along Calle Gardenias South Sidewalk to (21.50, 0.20, 22.90)
        // (clear of Arch4_Diagonal_Closure_Barriers), then north to Manhole #4 south rim.
        public static readonly Vector3 FirstNightSurfaceEntry = new Vector3(10.30f, 0.20f, -108.00f);
        public static readonly Vector3 FirstNightSurfaceAzucenasExit = new Vector3(10.30f, 0.20f, -28.80f);
        public static readonly Vector3 FirstNightSurfaceTurn = new Vector3(9.65f, 0.20f, 23.10f);
        public static readonly Vector3 FirstNightGardeniasWalk = new Vector3(21.50f, 0.20f, 22.90f);
        public static readonly Vector3 FirstNightManholeRim = new Vector3(21.50f, 0.05f, 27.55f);
        public static readonly Vector3[] FirstNightSurfaceRoute = new[]
        {
            FirstNightSurfaceEntry,
            FirstNightSurfaceAzucenasExit,
            FirstNightSurfaceTurn,
            FirstNightGardeniasWalk,
            FirstNightManholeRim
        };

        // La Cisterna circular central island platform at the foot of the SW staircase.
        public static readonly Vector3 WaitPoint = new Vector3(2.15f, -6.08f, 28.00f);
        public static readonly Vector3 WaitHeading = new Vector3(-0.7071f, 0f, -0.7071f); // SW toward bottom of stairs
        public static readonly Vector3 DoorApproachPoint = new Vector3(20.0f, -3.20f, 28.95f);
        public static readonly Vector3 DoorWindowStandPoint = new Vector3(20.0f, -3.20f, 28.95f);
        public static readonly Vector3 NorthHeading = Vector3.forward; // +Z, facing the door

        // Shared La Cisterna outer balcony & SW staircase waypoints (strictly outside piers, Y = -3.20 -> -6.08).
        private static readonly Vector3 VaultEastPortalSouth = new Vector3(10.35f, -3.20f, 26.85f);
        private static readonly Vector3 VaultEastPortalNorth = new Vector3(10.35f, -3.20f, 28.95f);
        private static readonly Vector3 VaultBalconyES = new Vector3(9.45f, -3.20f, 25.00f);
        private static readonly Vector3 VaultBalconySE = new Vector3(5.15f, -3.20f, 20.80f);
        private static readonly Vector3 VaultBalconyS = new Vector3(2.15f, -3.20f, 20.55f);
        private static readonly Vector3 VaultBalconySW = new Vector3(-0.85f, -3.20f, 20.80f);
        private static readonly Vector3 VaultBalconyWS = new Vector3(-5.15f, -3.20f, 25.00f);
        private static readonly Vector3 VaultStairApproach = new Vector3(-3.01f, -3.20f, 22.84f);
        private static readonly Vector3 VaultStairTop = new Vector3(-2.09f, -3.20f, 23.76f);
        private static readonly Vector3 VaultStairBottom = new Vector3(0.11f, -6.08f, 25.96f);

        // Entry manholes in FNV-1a hash order (index = hash % 4).
        // manhole_juarez_azucenas (#1) is EXCLUDED by design (Backrooms shortcut).
        public static readonly string[] EntryManholeIdsInHashOrder = new[]
        {
            "manhole_mariscal_azucenas",
            "manhole_mariscal_gardenias",
            "manhole_gardenias_east",
            "manhole_azucenas_east"
        };
        public static readonly Vector3[] EntryManholeSurfacePositions = new[]
        {
            new Vector3(-58.50f, 0.15f, -32.91f),
            new Vector3(-58.50f, 0.15f, 28.00f),
            new Vector3(21.50f, 0.15f, 28.00f),
            new Vector3(21.50f, 0.15f, -32.91f)
        };
        public static readonly Vector3[] EntryManholeUndergroundPositions = new[]
        {
            new Vector3(-60.40f, -3.20f, -34.06f),
            new Vector3(-60.40f, -3.20f, 29.15f),
            new Vector3(21.15f, -3.20f, 27.02f),
            new Vector3(21.15f, -3.20f, -31.93f)
        };
        // Exact climber XZ inside each hollow circular brick chimney (radius 0.44 m)
        // directly in front of the wall-bolted rusted-iron ladder rungs (UndergroundSewerBuilder.cs).
        public static readonly Vector3[] EntryManholeShaftClimbPositions = new[]
        {
            new Vector3(-60.75f, -3.20f, -34.06f),
            new Vector3(-60.75f, -3.20f, 29.15f),
            new Vector3(21.15f, -3.20f, 26.91f),
            new Vector3(21.15f, -3.20f, -31.82f)
        };
        // Direction the climber faces to grip the rusted-iron ladder rungs inside each chimney.
        public static readonly Vector3[] EntryManholeLadderFaceHeadings = new[]
        {
            Vector3.left,    // Manhole #2: ladder on West wall (-X)
            Vector3.left,    // Manhole #3: ladder on West wall (-X)
            Vector3.back,    // Manhole #4: ladder on South wall (-Z)
            Vector3.forward  // Manhole #5: ladder on North wall (+Z)
        };

        // Underground dry-walkway routes from each entry manhole around the La Cisterna
        // outer balcony and down the SW staircase to the circular central platform.
        // Index matches EntryManholeIdsInHashOrder.
        public static readonly Vector3[][] UndergroundRoutesToNudo = new[]
        {
            new[]
            {
                new Vector3(-60.40f, -3.20f, -34.06f),
                new Vector3(0.95f, -3.20f, -34.06f),
                new Vector3(0.95f, -3.20f, 19.80f),
                VaultBalconySW,
                VaultStairApproach,
                VaultStairTop,
                VaultStairBottom,
                WaitPoint
            },
            new[]
            {
                new Vector3(-60.40f, -3.20f, 29.15f),
                new Vector3(-6.05f, -3.20f, 29.15f),
                new Vector3(-5.40f, -3.20f, 27.60f),
                VaultBalconyWS,
                VaultStairApproach,
                VaultStairTop,
                VaultStairBottom,
                WaitPoint
            },
            new[]
            {
                new Vector3(21.15f, -3.20f, 27.02f),
                VaultEastPortalSouth,
                VaultBalconyES,
                VaultBalconySE,
                VaultBalconyS,
                VaultBalconySW,
                VaultStairApproach,
                VaultStairTop,
                VaultStairBottom,
                WaitPoint
            },
            new[]
            {
                new Vector3(21.15f, -3.20f, -31.93f),
                new Vector3(3.35f, -3.20f, -31.93f),
                new Vector3(3.35f, -3.20f, 19.80f),
                VaultBalconyS,
                VaultBalconySW,
                VaultStairApproach,
                VaultStairTop,
                VaultStairBottom,
                WaitPoint
            }
        };

        // Paid route from the circular central platform up the SW stairs and around
        // the upper balcony to the metal tunnel door on the dry North walkway.
        public static readonly Vector3[] DoorApproachRoute = new[]
        {
            WaitPoint,
            VaultStairBottom,
            VaultStairTop,
            VaultStairApproach,
            VaultBalconySW,
            VaultBalconyS,
            VaultBalconySE,
            VaultBalconyES,
            VaultEastPortalNorth,
            DoorApproachPoint
        };

        // Paid direct return routes from DoorWindowStandPoint along dry upper walkways.
        private static readonly Vector3[][] PaidDoorReturnRoutes = new[]
        {
            new[]
            {
                DoorWindowStandPoint,
                VaultEastPortalNorth,
                VaultBalconyES,
                VaultBalconySE,
                VaultBalconyS,
                VaultBalconySW,
                new Vector3(0.95f, -3.20f, 19.80f),
                new Vector3(0.95f, -3.20f, -34.06f),
                new Vector3(-60.40f, -3.20f, -34.06f)
            },
            new[]
            {
                DoorWindowStandPoint,
                VaultEastPortalNorth,
                VaultBalconyES,
                VaultBalconySE,
                VaultBalconyS,
                VaultBalconySW,
                VaultStairApproach,
                VaultBalconyWS,
                new Vector3(-5.40f, -3.20f, 27.60f),
                new Vector3(-6.05f, -3.20f, 29.15f),
                new Vector3(-60.40f, -3.20f, 29.15f)
            },
            new[]
            {
                DoorWindowStandPoint,
                new Vector3(21.15f, -3.20f, 27.02f)
            },
            new[]
            {
                DoorWindowStandPoint,
                VaultEastPortalNorth,
                VaultBalconyES,
                VaultBalconySE,
                VaultBalconyS,
                new Vector3(3.35f, -3.20f, 19.80f),
                new Vector3(3.35f, -3.20f, -31.93f),
                new Vector3(21.15f, -3.20f, -31.93f)
            }
        };

        public const string ExcludedManholeId = "manhole_juarez_azucenas";
        public const string FirstNightManholeId = "manhole_gardenias_east";

        // Surface-entry stuck recovery: if he makes no progress toward the
        // next waypoint for longer than this while in surface_entry, he is
        // re-placed at SE Gardenias sidewalk corner (8.80, 0.20, 23.20) — clear
        // of the Arch 4 barrier — and continues along Calle Gardenias South Sidewalk.
        public const float SurfaceEntryStuckSeconds = 8f;
        public static readonly Vector3 SurfaceEntryRecoveryPosition = FirstNightSurfaceTurn;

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
        private string _currentWaypointId = "wp_senor_off_stage";
        private Vector3 _targetPosition = FirstNightSurfaceEntry;
        private Vector3 _targetHeading = Vector3.forward;
        private Vector3 _activeSegmentEnd = FirstNightSurfaceEntry;
        private bool _hasActiveSegmentEnd = false;
        private float _authoritativeSpeedMps = 0f;
        private float _authoritativeMaxCatchUpSpeedMps = 0f;
        private NpcPositionResyncReason _lastResyncReason = NpcPositionResyncReason.None;
        private float _secondsSinceTargetUpdate = 0f;
        public NpcPositionResyncReason LastResyncReason => _lastResyncReason;
        public float AuthoritativeMaxCatchUpSpeedMps => _authoritativeMaxCatchUpSpeedMps;
        public float VisualSpeedMps => _visualSpeedMps;
        private bool _isSuspendedByDialogue = false;
        private Vector3 _lastFramePosition = FirstNightSurfaceEntry;
        private float _visualSpeedMps = 0f;

        private string _entryManholeId = FirstNightManholeId;
        private bool _isFirstNight = true;
        private bool _hasPaidSenor = false;
        private bool _paidInCurrentCycle = false;
        private bool _canPay = false;
        private float _waitElapsedSeconds = 0f;
        private float _waitRemainingSeconds = 0f;
        private bool _isLastCallWindow = false;
        private float _doorWindowRemainingSeconds = 0f;
        private bool _testMode = EL_SENOR_TEST_MODE;

        private DateTime? _testAnchorLocal = null;
        private SewerTunnelDoorController _doorController;
        private bool _doorOpenedByKeyholder = false;
        private float _surfaceEntryStuckElapsed = 0f;
        private float _lastSurfaceEntryDistToSegmentEnd = -1f;
        private bool _surfaceEntryRecovered = false;

        // Continuous frame-accurate phase progression prevents poll-interval pauses
        // (eliminating the "2-3 steps then pause" stutter between 1 s HTTP polls)
        // and drives smooth choreographed manhole lid open/descend/close motion.
        private float _continuousPhaseProgression = 0f;
        private float _progressionRateScale = 1f;
        private bool _hasContinuousProgression = false;
        private SewerManholeInteractable _activeManholeInteractable;
        private string _activeManholeCacheId = "";
        private float _lastAppliedLidOpen01 = 0f;
        private bool _lastTransitWasUndergroundStage = false;
        private bool _hasLastTransitStage = false;
        private bool _occludedAcrossVault = false;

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
        private Action<string, Action<ElSenorStateResponseDto>, Action<string>> _stateTransportOverride;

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
            Action<string, Action<ElSenorStateResponseDto>, Action<string>> stateTransportOverride)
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

        // First-night tracking for the local fallback: the first Juarez date
        // ever evaluated in this process is the first night (surface walk);
        // every later date uses the manhole hash. A game restart clears the
        // static, so the walk repeats exactly once per restart.
        private static string _fallbackFirstNightDateKey = null;

        public string CurrentPresencePhase => _presencePhase;
        public bool IsPresentInScene => _isCurrentlyPresent;
        public string CurrentEntryManholeId => _entryManholeId;
        public bool IsFirstNight => _isFirstNight;
        public bool HasPaidSenor => _hasPaidSenor;
        public bool CanPay => _canPay;
        public bool IsLastCallWindow => _isLastCallWindow;
        public float WaitElapsedSeconds => _waitElapsedSeconds;
        public float WaitRemainingSeconds => _waitRemainingSeconds;
        public float DoorWindowRemainingSeconds => _doorWindowRemainingSeconds;
        public bool TestMode => _testMode;
        public DateTime? CurrentTestAnchorLocal => _testAnchorLocal;
        public bool WasSurfaceEntryStuckRecovered => _surfaceEntryRecovered;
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
            if (EL_SENOR_TEST_MODE && !_testAnchorLocal.HasValue)
            {
                // Test anchor: Juarez local now + 30 s. Kept in Juarez civil
                // time so EvaluateLocalFallback can use it directly.
                TimeZoneInfo tz = ResolveJuarezTimeZone();
                DateTime localNow = tz != null
                    ? TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz)
                    : DateTime.UtcNow.ToLocalTime();
                _testAnchorLocal = localNow.AddSeconds(TestModeArrivalDelaySeconds);
            }
            if (apiClient == null)
            {
                apiClient = FindAnyObjectByType<ApiClient>();
            }
            NpcGroundingUtility.EnsureIgnoredAgainstPlayer(transform);
            if (Application.isPlaying)
            {
                // One payment = one crossing; never inherit a prior session's payment flag on launch.
                _paidInCurrentCycle = false;
                _hasPaidSenor = false;
                if (PlayerProgressionService.HasSharedInstance && PlayerProgressionService.Shared.HasPaidSenor)
                {
                    PlayerProgressionService.Shared.ClearSenorPayment(autoSave: false);
                }
            }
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
            EnsureManholeLidClosed();
        }

        /// <summary>
        /// Called by FirstPersonPlayer when dialogue opens or closes with El Señor.
        /// Pauses any active walk via the animation controller (same contract as
        /// El Riman's NotifyDialogueState).
        /// </summary>
        public void NotifyDialogueState(bool isOpen)
        {
            _isDialogueOpen = isOpen;
            if (animationController != null)
            {
                animationController.SetPlayerDialogueActive(isOpen);
            }
        }

        /// <summary>
        /// Called by FirstPersonPlayer right after it records the simulated
        /// payment locally, so the Pay button hides immediately instead of
        /// waiting for the next 1 s poll to pick the flag up.
        /// </summary>
        public void NotifyLocalPaymentRecorded()
        {
            _paidInCurrentCycle = true;
            _hasPaidSenor = true;
            _canPay = false;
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

                        Action<ElSenorStateResponseDto> onSuccess = res =>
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
                            apiClient.GetElSenorState("player-1", onSuccess, onError);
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
        /// Applies an authoritative state snapshot received from
        /// GET /api/world/peripheral-npcs/el-senor-de-los-suelos/state
        /// (or from the local fallback, which fills the same DTO shape).
        /// Distance alone NEVER triggers a snap; snaps require initial placement,
        /// stage transition, manhole shaft handoff, or explicit resync.
        /// </summary>
        public bool ApplyAuthoritativeState(
            ElSenorWorldStateDto dto,
            bool forceResync = false,
            NpcSnapshotAuthority authority = NpcSnapshotAuthority.WorldCore,
            bool requireTimestamp = false)
        {
            SnapshotAcceptResult res = ApplyAuthoritativeStateDetailed(dto, forceResync, authority, requireTimestamp);
            return NpcAuthorityClockCoordinator.IsFreshAcceptance(res) || res == SnapshotAcceptResult.DuplicateTimestamp;
        }

        public SnapshotAcceptResult ApplyAuthoritativeStateDetailed(
            ElSenorWorldStateDto dto,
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
                // but NEVER re-apply duplicate state, door actions, or snap, even if forceResync is true.
                return clockRes;
            }

            bool wasPresent = _isCurrentlyPresent;
            string previousPhase = _presencePhase;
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
                    : NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(WalkSpeedMps));
            _isSuspendedByDialogue = dto.isSuspendedByPlayerInteraction || _isDialogueOpen;
            _secondsSinceTargetUpdate = 0f;

            _entryManholeId = string.IsNullOrEmpty(dto.entryManholeId)
                ? _entryManholeId
                : NormalizeManholeId(dto.entryManholeId);
            _isFirstNight = dto.isFirstNight;
            _testMode = dto.testMode || EL_SENOR_TEST_MODE;

            // Payment is strictly per-crossing for the active cycle — never carried
            // over from stale saved progression or a previous night/session.
            _hasPaidSenor = dto.hasPaidSenor || _paidInCurrentCycle;

            // Synchronize continuous phase progression without backward snaps on HTTP latency.
            bool phaseChanged = !string.Equals(_presencePhase, previousPhase, StringComparison.Ordinal);
            float incomingProg = Mathf.Clamp01(dto.progression);
            float activeDurationSec = GetPhaseDurationSeconds(_presencePhase, _entryManholeId, _isFirstNight, _hasPaidSenor);
            if (!_hasContinuousProgression || phaseChanged || !wasPresent || activeDurationSec <= 0.01f)
            {
                _continuousPhaseProgression = incomingProg;
                _progressionRateScale = 1f;
                _hasContinuousProgression = true;
            }
            else
            {
                float deltaSec = (incomingProg - _continuousPhaseProgression) * activeDurationSec;
                if (Mathf.Abs(deltaSec) > 6.0f)
                {
                    // Large clock jump (e.g., simulated time skip): snap cleanly.
                    _continuousPhaseProgression = incomingProg;
                    _progressionRateScale = 1f;
                }
                else
                {
                    // Gently nudge walking/climbing pace to stay phase-locked with the server
                    // without ever stalling or snapping backward between 1 s polls.
                    _progressionRateScale = Mathf.Clamp(1f + deltaSec * 0.30f, 0.88f, 1.16f);
                }
            }

            // Close any manhole lid cleanly if leaving a manhole transit phase.
            if (phaseChanged && IsManholeTransitPhase(previousPhase) && !IsManholeTransitPhase(_presencePhase))
            {
                EnsureManholeLidClosed();
            }

            // canPay / last-call are enforced locally from the brief's rule
            // (phase wait_at_nudo && !paid; last call at >= 270 s of waiting),
            // which the server implements identically — the DTO fields are
            // advisory and the local rule keeps server and fallback in sync.
            _canPay = string.Equals(_presencePhase, "wait_at_nudo", StringComparison.Ordinal) && !_hasPaidSenor;
            _waitElapsedSeconds = Mathf.Max(0f, dto.waitElapsedSeconds);
            _waitRemainingSeconds = Mathf.Max(0f, dto.waitRemainingSeconds);
            _isLastCallWindow = string.Equals(_presencePhase, "wait_at_nudo", StringComparison.Ordinal) &&
                                _waitElapsedSeconds >= LastCallAtWaitSeconds;
            _doorWindowRemainingSeconds = Mathf.Max(0f, dto.doorWindowRemainingSeconds);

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
                interactionPoint.canInteract = dto.canInteract && IsInteractablePhase(_presencePhase) && _isCurrentlyPresent;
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

            // Door interaction: open once on entering the window, close once
            // on leaving it. Never touches HasTunnelKey.
            if (string.Equals(_presencePhase, "door_open_window", StringComparison.Ordinal) &&
                !string.Equals(previousPhase, "door_open_window", StringComparison.Ordinal))
            {
                SewerTunnelDoorController door = FindDoorController();
                if (door != null)
                {
                    door.OpenByKeyholder();
                    _doorOpenedByKeyholder = true;
                }
            }
            else if (!string.Equals(_presencePhase, "door_open_window", StringComparison.Ordinal) &&
                     string.Equals(previousPhase, "door_open_window", StringComparison.Ordinal) &&
                     _doorOpenedByKeyholder)
            {
                SewerTunnelDoorController door = FindDoorController();
                if (door != null)
                {
                    door.CloseByKeyholder();
                }
                _doorOpenedByKeyholder = false;
            }

            // Payment reset on despawn: one payment buys ONE crossing only. Once
            // he departs, clear local progression AND server crossing state so the
            // player must pay again on the next visit.
            if (wasPresent && !_isCurrentlyPresent)
            {
                // Safety: never leave his door open behind a despawn, even if
                // the phase edge above did not fire (e.g. off_stage straight
                // from door_open_window in a stale snapshot).
                if (_doorOpenedByKeyholder)
                {
                    SewerTunnelDoorController door = FindDoorController();
                    if (door != null)
                    {
                        door.CloseByKeyholder();
                    }
                    _doorOpenedByKeyholder = false;
                }
                if (PlayerProgressionService.HasSharedInstance && PlayerProgressionService.Shared.HasPaidSenor)
                {
                    PlayerProgressionService.Shared.ClearSenorPayment(autoSave: false);
                }
                if ((_paidInCurrentCycle || _hasPaidSenor) && apiClient != null && Application.isPlaying)
                {
                    apiClient.SetElSenorMoney(
                        new ElSenorPayRequestDto { playerId = "player-1", granted = false },
                        null,
                        null);
                }
                _paidInCurrentCycle = false;
                _hasPaidSenor = false;
                _canPay = false;
                _doorOpenedByKeyholder = false;
            }

            // Snap ONLY on initial placement, off_stage -> on_stage transition, or explicit resync.
            bool inManholeTransit = IsManholeTransitPhase(_presencePhase);
            if (!inManholeTransit)
            {
                _occludedAcrossVault = false;
                _hasLastTransitStage = false;
            }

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
                if (!inManholeTransit)
                {
                    grounded.y = ResolveGroundedSurfaceY(grounded);
                }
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
                _hasContinuousProgression = false;
                _occludedAcrossVault = false;
                _hasLastTransitStage = false;
                EnsureManholeLidClosed();
                if (animationController != null)
                {
                    animationController.SetLadderClimbing(false, 0f, false);
                }
            }

            SetPresenceVisible(_isCurrentlyPresent);
            return clockRes;
        }

        /// <summary>
        /// True only in the phases where the player may talk to El Señor
        /// (design rule: wait_at_nudo, walk_to_door, door_open_window).
        /// </summary>
        public static bool IsInteractablePhase(string phase)
        {
            return string.Equals(phase, "wait_at_nudo", StringComparison.Ordinal) ||
                   string.Equals(phase, "walk_to_door", StringComparison.Ordinal) ||
                   string.Equals(phase, "door_open_window", StringComparison.Ordinal);
        }

        private SewerTunnelDoorController FindDoorController()
        {
            if (_doorController == null)
            {
                _doorController = UnityEngine.Object.FindFirstObjectByType<SewerTunnelDoorController>();
            }
            return _doorController;
        }

        /// <summary>
        /// Pure deterministic local evaluation mirroring the server-side El Señor
        /// timeline when running standalone without the Node.js server or during
        /// deterministic EditMode/PlayMode tests. Takes Juarez civil time plus
        /// the payment flag; the test-mode anchor (Start + 30 s) is passed in
        /// when EL_SENOR_TEST_MODE is on, otherwise the anchor is 23:50:00 of
        /// the night key (00:00–00:09:59 belongs to the previous night).
        /// Door phases exist only when hasPaidSenor is true (server rule).
        /// </summary>
        public static ElSenorWorldStateDto EvaluateLocalFallback(
            DateTime juarezLocalNow,
            bool isFirstNight,
            bool hasPaidSenor,
            DateTime? testAnchorLocal)
        {
            bool testMode = testAnchorLocal.HasValue;
            bool firstNight = testMode || isFirstNight;
            DateTime anchor;
            string entryManholeId;
            if (testMode)
            {
                anchor = testAnchorLocal.Value;
                entryManholeId = FirstNightManholeId;
            }
            else
            {
                // Night key: 00:00–00:09:59 belongs to the previous night, so
                // a visit ending just past midnight keeps its anchor.
                DateTime nightDate = juarezLocalNow.TimeOfDay < TimeSpan.FromMinutes(10)
                    ? juarezLocalNow.AddDays(-1)
                    : juarezLocalNow;
                anchor = new DateTime(nightDate.Year, nightDate.Month, nightDate.Day,
                    ArrivalHour, ArrivalMinute, ArrivalSecond);
                entryManholeId = firstNight
                    ? FirstNightManholeId
                    : ResolveEntryManholeId(nightDate.ToString("yyyy-MM-dd"));
            }

            int entryIndex = Array.IndexOf(EntryManholeIdsInHashOrder, NormalizeManholeId(entryManholeId));
            if (entryIndex < 0) entryIndex = 2; // gardenias_east default, never crash on a bad id
            Vector3 entrySurface = EntryManholeSurfacePositions[entryIndex];
            Vector3 entryShaftClimb = EntryManholeShaftClimbPositions[entryIndex];
            Vector3 entryLadderHeading = EntryManholeLadderFaceHeadings[entryIndex];
            Vector3 entryUnderground = EntryManholeUndergroundPositions[entryIndex];
            Vector3[] undergroundRoute = UndergroundRoutesToNudo[entryIndex];
            float undergroundRouteLength = PolylineLength(undergroundRoute);
            float walkToNudoSeconds = undergroundRouteLength / WalkSpeedMps;
            float doorWalkSeconds = PolylineLength(DoorApproachRoute) / WalkSpeedMps;
            float surfaceRouteLength = PolylineLength(FirstNightSurfaceRoute);
            float surfaceWalkSeconds = surfaceRouteLength / WalkSpeedMps;

            double elapsed = (juarezLocalNow - anchor).TotalSeconds;

            var dto = new ElSenorWorldStateDto
            {
                npcId = ElSenorRuntimeSpawner.CharacterId,
                canonicalName = "El Señor de Los Suelos",
                isSuspendedByPlayerInteraction = false,
                entryManholeId = entryManholeId,
                isFirstNight = firstNight,
                hasPaidSenor = hasPaidSenor,
                testMode = testMode,
                evaluatedAt = juarezLocalNow.ToString("yyyy-MM-dd HH:mm:ss"),
                timeZone = "America/Ciudad_Juarez",
                localCivilTime = juarezLocalNow.ToString("HH:mm:ss"),
                peripheralFadeFactor = 1f
            };

            // Before the nightly anchor: off_stage (never present early).
            if (elapsed < 0.0)
            {
                FillStationaryDto(dto, "off_stage", FirstNightSurfaceEntry, NorthHeading,
                    0f, "wp_senor_off_stage", "", "Fuera de escena", "Off stage");
                dto.isPresentInScene = false;
                dto.canInteract = false;
                dto.activityState = "off_duty";
                dto.movementState = "stationary";
                dto.currentSpeedMps = 0f;
                return dto;
            }

            double t = 0.0;
            double surfaceDuration = firstNight ? surfaceWalkSeconds : SurfaceArrivalFadeSeconds;

            // Phase 1: surface_entry (first night) / surface_arrival (later nights, 3 s fade-in)
            if (elapsed < t + surfaceDuration)
            {
                double inPhase = elapsed - t;
                if (firstNight)
                {
                    SamplePolyline(FirstNightSurfaceRoute, false, (float)(inPhase / surfaceWalkSeconds),
                        out Vector3 pos, out Vector3 heading, out Vector3 segEnd);
                    FillMovingDto(dto, "surface_entry", pos, heading, segEnd,
                        (float)(inPhase / surfaceWalkSeconds), "wp_senor_surface_entry",
                        "route_senor_first_night_surface", "Caminando por Av. Juárez", "Walking up Av. Juárez");
                    // Smooth peripheral fade at the south edge of the corridor
                    // (mirrors El Riman / the server): no visual pop-in.
                    dto.peripheralFadeFactor = SurfaceEdgeFade(pos.z);
                }
                else
                {
                    FillStationaryDto(dto, "surface_arrival", entrySurface, NorthHeading,
                        0f, "wp_senor_surface_arrival", "route_senor_surface_arrival",
                        "Llegando a la alcantarilla", "Arriving at the manhole");
                    dto.peripheralFadeFactor = Mathf.Clamp01((float)(inPhase / SurfaceArrivalFadeSeconds));
                }
                return dto;
            }
            t += surfaceDuration;

            // Phase 2: descend_manhole (12 s choreographed lid open -> shaft descent -> lid close -> ladder down)
            if (elapsed < t + DescendAscendSeconds)
            {
                double inPhase = elapsed - t;
                float p = Mathf.Clamp01((float)(inPhase / DescendAscendSeconds));
                EvaluateManholeTransit(entrySurface, entryShaftClimb, entryLadderHeading, entryUnderground, p, false,
                    out Vector3 pos, out Vector3 heading, out float _, out bool _, out bool _);
                FillMovingDto(dto, "descend_manhole", pos, heading, entryUnderground,
                    p, "wp_senor_descend_manhole", "route_senor_descend",
                    "Abriendo y bajando a la alcantarilla", "Opening and descending the manhole");
                dto.currentSpeedMps = 0f; // Server reports 0 while on the ladder.
                return dto;
            }
            t += DescendAscendSeconds;

            // Phase 3: walk_to_nudo (underground dry walkways -> balcony -> SW stairs -> circular platform)
            if (elapsed < t + walkToNudoSeconds)
            {
                double inPhase = elapsed - t;
                SamplePolyline(undergroundRoute, false, (float)(inPhase / walkToNudoSeconds),
                    out Vector3 pos, out Vector3 heading, out Vector3 segEnd);
                FillMovingDto(dto, "walk_to_nudo", pos, heading, segEnd,
                    (float)(inPhase / walkToNudoSeconds), "wp_senor_walk_to_nudo",
                    "route_senor_walk_to_nudo", "Caminando a La Cisterna", "Walking to La Cisterna");
                return dto;
            }
            t += walkToNudoSeconds;

            // Phase 4: wait_at_nudo (300 s on La Cisterna circular central platform, last call at 270 s)
            if (elapsed < t + WaitSeconds)
            {
                double inPhase = elapsed - t;
                FillStationaryDto(dto, "wait_at_nudo", WaitPoint, WaitHeading,
                    (float)(inPhase / WaitSeconds), "wp_senor_wait_at_nudo", "route_senor_wait_at_nudo",
                    "Esperando en La Cisterna — un cruce, un precio", "Waiting at La Cisterna — one crossing, one price");
                dto.canInteract = true;
                dto.waitElapsedSeconds = (float)inPhase;
                dto.waitRemainingSeconds = (float)(WaitSeconds - inPhase);
                dto.isLastCallWindow = inPhase >= LastCallAtWaitSeconds;
                dto.canPay = !hasPaidSenor;
                return dto;
            }
            t += WaitSeconds;

            // Phases 5–6: walk_to_door + door_open_window — ONLY when this
            // player paid for tonight's crossing. Unpaid, both are skipped
            // (zero duration, like the server) and the return starts straight
            // from La Cisterna: nobody paid, the door never opens.
            if (hasPaidSenor)
            {
                // Phase 5: walk_to_door (circular platform -> up SW stairs -> balcony -> steel door)
                if (elapsed < t + doorWalkSeconds)
                {
                    double inPhase = elapsed - t;
                    SamplePolyline(DoorApproachRoute, false, (float)(inPhase / doorWalkSeconds),
                        out Vector3 pos, out Vector3 heading, out Vector3 segEnd);
                    FillMovingDto(dto, "walk_to_door", pos, heading, segEnd,
                        (float)(inPhase / doorWalkSeconds), "wp_senor_walk_to_door",
                        "route_senor_walk_to_door", "Yendo a la puerta", "Heading to the door");
                    dto.canInteract = true;
                    return dto;
                }
                t += doorWalkSeconds;

                // Phase 6: door_open_window (60 s beside the open door on the dry North walkway)
                if (elapsed < t + DoorWindowSeconds)
                {
                    double inPhase = elapsed - t;
                    FillStationaryDto(dto, "door_open_window", DoorWindowStandPoint, NorthHeading,
                        (float)(inPhase / DoorWindowSeconds), "wp_senor_door_open_window", "route_senor_door_window",
                        "Puerta abierta — sesenta segundos", "Door open — sixty seconds");
                    dto.canInteract = true;
                    dto.doorWindowRemainingSeconds = (float)(DoorWindowSeconds - inPhase);
                    return dto;
                }
                t += DoorWindowSeconds;
            }

            // Phase 7: door_close_and_return. Paid: directly along dry upper
            // walkways from the door side to tonight's manhole. Unpaid: up the
            // SW stairs and back along the underground route to the manhole.
            Vector3[] returnRoute = BuildDoorReturnRoute(entryIndex, hasPaidSenor);
            double returnSeconds = PolylineLength(returnRoute) / WalkSpeedMps;
            if (elapsed < t + returnSeconds)
            {
                double inPhase = elapsed - t;
                SamplePolyline(returnRoute, false, (float)(inPhase / returnSeconds),
                    out Vector3 pos, out Vector3 heading, out Vector3 segEnd);
                FillMovingDto(dto, "door_close_and_return", pos, heading, segEnd,
                    (float)(inPhase / returnSeconds), "wp_senor_door_close_and_return",
                    "route_senor_return", "Cerrando y volviendo", "Closing up and heading back");
                return dto;
            }
            t += returnSeconds;

            // Phase 8: ascend_manhole (12 s choreographed ladder climb -> push lid open -> climb out -> close lid)
            if (elapsed < t + DescendAscendSeconds)
            {
                double inPhase = elapsed - t;
                float p = Mathf.Clamp01((float)(inPhase / DescendAscendSeconds));
                EvaluateManholeTransit(entrySurface, entryShaftClimb, entryLadderHeading, entryUnderground, p, true,
                    out Vector3 pos, out Vector3 heading, out float _, out bool _, out bool _);
                FillMovingDto(dto, "ascend_manhole", pos, heading, entrySurface,
                    p, "wp_senor_ascend_manhole", "route_senor_ascend",
                    "Abriendo y saliendo de la alcantarilla", "Opening and climbing out of the manhole");
                dto.currentSpeedMps = 0f; // Server reports 0 while on the ladder.
                return dto;
            }
            t += DescendAscendSeconds;

            // Phase 9: surface_departure (first night: reverse surface walk;
            // later nights: 5 s fade standing at the manhole)
            double departureDuration = firstNight ? surfaceWalkSeconds : SurfaceDepartureFadeSeconds;
            if (elapsed < t + departureDuration)
            {
                double inPhase = elapsed - t;
                if (firstNight)
                {
                    SamplePolyline(FirstNightSurfaceRoute, true, (float)(inPhase / surfaceWalkSeconds),
                        out Vector3 pos, out Vector3 heading, out Vector3 segEnd);
                    FillMovingDto(dto, "surface_departure", pos, heading, segEnd,
                        (float)(inPhase / surfaceWalkSeconds), "wp_senor_surface_departure",
                        "route_senor_first_night_surface", "Volviendo por Av. Juárez", "Heading back down Av. Juárez");
                }
                else
                {
                    FillStationaryDto(dto, "surface_departure", entrySurface, NorthHeading,
                        (float)(inPhase / SurfaceDepartureFadeSeconds), "wp_senor_surface_departure",
                        "route_senor_surface_departure", "Desapareciendo en la noche", "Fading into the night");
                    dto.peripheralFadeFactor = Mathf.Clamp01(1f - (float)(inPhase / SurfaceDepartureFadeSeconds));
                }
                return dto;
            }

            // Before arrival or after departure: off_stage.
            FillStationaryDto(dto, "off_stage", FirstNightSurfaceEntry, NorthHeading,
                0f, "wp_senor_off_stage", "", "Fuera de escena", "Off stage");
            dto.isPresentInScene = false;
            dto.canInteract = false;
            dto.activityState = "off_duty";
            dto.movementState = "stationary";
            dto.currentSpeedMps = 0f;
            return dto;
        }

        private static void FillMovingDto(
            ElSenorWorldStateDto dto, string phase, Vector3 pos, Vector3 heading, Vector3 segEnd,
            float progression, string waypointId, string routeId,
            string activityEs, string activityEn)
        {
            dto.presencePhase = phase;
            dto.isPresentInScene = true;
            dto.canInteract = false;
            dto.movementState = "moving";
            dto.activityState = "available";
            dto.currentSpeedMps = WalkSpeedMps;
            dto.progression = Mathf.Clamp01(progression);
            dto.currentWaypointId = waypointId;
            dto.destinationWaypointId = waypointId;
            dto.activeRouteId = routeId;
            dto.position = new Vector3Dto { x = pos.x, y = pos.y, z = pos.z };
            dto.forwardHeading = new HeadingDto { x = heading.x, z = heading.z };
            dto.activeSegmentEndPosition = new Vector3Dto { x = segEnd.x, y = segEnd.y, z = segEnd.z };
            dto.activityTitle = new BilingualTextDto { en = activityEn, es = activityEs };
        }

        private static void FillStationaryDto(
            ElSenorWorldStateDto dto, string phase, Vector3 pos, Vector3 heading,
            float progression, string waypointId, string routeId,
            string activityEs, string activityEn)
        {
            dto.presencePhase = phase;
            dto.isPresentInScene = true;
            dto.canInteract = false;
            dto.movementState = "stationary";
            dto.activityState = "available";
            dto.currentSpeedMps = 0f;
            dto.progression = Mathf.Clamp01(progression);
            dto.currentWaypointId = waypointId;
            dto.destinationWaypointId = waypointId;
            dto.activeRouteId = routeId;
            dto.position = new Vector3Dto { x = pos.x, y = pos.y, z = pos.z };
            dto.forwardHeading = new HeadingDto { x = heading.x, z = heading.z };
            dto.activeSegmentEndPosition = new Vector3Dto { x = pos.x, y = pos.y, z = pos.z };
            dto.activityTitle = new BilingualTextDto { en = activityEn, es = activityEs };
        }

        /// <summary>
        /// Return route: paid — directly along dry upper walkways from the steel
        /// door side to tonight's entry manhole; unpaid — up the SW stairs from
        /// the La Cisterna circular platform and back along the underground route.
        /// </summary>
        public static Vector3[] BuildDoorReturnRoute(int entryManholeIndex, bool hasPaidSenor)
        {
            int idx = Mathf.Clamp(entryManholeIndex, 0, UndergroundRoutesToNudo.Length - 1);
            if (hasPaidSenor)
            {
                Vector3[] paidRoute = PaidDoorReturnRoutes[idx];
                Vector3[] copy = new Vector3[paidRoute.Length];
                Array.Copy(paidRoute, copy, paidRoute.Length);
                return copy;
            }

            Vector3[] forward = UndergroundRoutesToNudo[idx];
            Vector3[] reversed = new Vector3[forward.Length];
            for (int i = 0; i < forward.Length; i++)
            {
                reversed[i] = forward[forward.Length - 1 - i];
            }
            return reversed;
        }

        /// <summary>
        /// Choreographed manhole entry/exit trajectory (matches TS domain 1:1):
        ///   Descend (p: 0 → 1):
        ///     0.00..0.16: stand at street rim while sliding cast-iron cover open
        ///     0.16..0.38: step into open street manhole and climb down until head clears street rim (Y = 0.02 → -1.78)
        ///     0.38..0.48: pull cast-iron cover shut overhead while below street slab
        ///     0.48..0.92: climb rung-by-rung DOWN the real rusted-iron ladder inside the hollow
        ///                 circular brick chimney at <paramref name="entryShaftClimb"/> (Y = -0.62 → -3.20),
        ///                 facing <paramref name="ladderFaceHeading"/>
        ///     0.92..1.00: step off the ladder foot onto <paramref name="entryUnderground"/>
        ///   Ascend (progress01: 0 → 1): exact mirror reverse (p = 1 - progress01).
        /// </summary>
        public static void EvaluateManholeTransit(
            Vector3 entrySurface,
            Vector3 entryShaftClimb,
            Vector3 ladderFaceHeading,
            Vector3 entryUnderground,
            float progress01,
            bool isAscending,
            out Vector3 position,
            out Vector3 heading,
            out float lidOpen01,
            out bool isLadderClimbing,
            out bool isUndergroundShaftStage)
        {
            float p = isAscending
                ? 1f - Mathf.Clamp01(progress01)
                : Mathf.Clamp01(progress01);

            Vector3 rimStand = new Vector3(entrySurface.x, 0.02f, entrySurface.z - 0.45f);
            Vector3 streetOpeningTop = new Vector3(entrySurface.x, -0.25f, entrySurface.z);
            Vector3 streetOpeningBelow = new Vector3(entrySurface.x, -2.28f, entrySurface.z);
            Vector3 chimneyTop = new Vector3(entryShaftClimb.x, -0.62f, entryShaftClimb.z);
            Vector3 ladderFoot = new Vector3(entryShaftClimb.x, entryUnderground.y, entryShaftClimb.z);
            Vector3 climbHeading = ladderFaceHeading.sqrMagnitude > 0.001f
                ? ladderFaceHeading.normalized
                : Vector3.back;

            if (p < 0.16f)
            {
                position = rimStand;
                heading = Vector3.forward;
                lidOpen01 = Mathf.Clamp01(p / 0.16f);
                isLadderClimbing = false;
                isUndergroundShaftStage = false;
            }
            else if (p < 0.22f)
            {
                position = Vector3.Lerp(rimStand, streetOpeningTop, (p - 0.16f) / 0.06f);
                heading = climbHeading;
                lidOpen01 = 1f;
                isLadderClimbing = true;
                isUndergroundShaftStage = false;
            }
            else if (p < 0.38f)
            {
                position = Vector3.Lerp(streetOpeningTop, streetOpeningBelow, (p - 0.22f) / 0.16f);
                heading = climbHeading;
                lidOpen01 = 1f;
                isLadderClimbing = true;
                isUndergroundShaftStage = false;
            }
            else if (p < 0.48f)
            {
                position = streetOpeningBelow;
                heading = climbHeading;
                lidOpen01 = 1f - Mathf.Clamp01((p - 0.38f) / 0.10f);
                isLadderClimbing = false;
                isUndergroundShaftStage = false;
            }
            else if (p < 0.92f)
            {
                position = Vector3.Lerp(chimneyTop, ladderFoot, (p - 0.48f) / 0.44f);
                heading = climbHeading;
                lidOpen01 = 0f;
                isLadderClimbing = true;
                isUndergroundShaftStage = true;
            }
            else
            {
                position = Vector3.Lerp(ladderFoot, entryUnderground, (p - 0.92f) / 0.08f);
                heading = climbHeading;
                lidOpen01 = 0f;
                isLadderClimbing = false;
                isUndergroundShaftStage = true;
            }
        }

        /// <summary>
        /// Entry manhole for a Juarez date: FNV-1a 32-bit hash of the ASCII
        /// bytes of "YYYY-MM-DD" (offset basis 2166136261, prime 16777619),
        /// mod 4 over [mariscal_azucenas, mariscal_gardenias, gardenias_east,
        /// azucenas_east]. Byte-for-byte identical to the server implementation;
        /// manhole_juarez_azucenas can never be returned.
        /// </summary>
        public static string ResolveEntryManholeId(string yyyyMmDd)
        {
            uint hash = ComputeDateHashFNV1a(yyyyMmDd);
            return EntryManholeIdsInHashOrder[hash % 4];
        }

        public static uint ComputeDateHashFNV1a(string yyyyMmDd)
        {
            uint hash = 2166136261u;
            if (!string.IsNullOrEmpty(yyyyMmDd))
            {
                foreach (char c in yyyyMmDd)
                {
                    hash ^= (byte)c;
                    hash *= 16777619u;
                }
            }
            return hash;
        }

        /// <summary>
        /// Night key (YYYY-MM-DD) an instant belongs to. Nights start at
        /// 23:50:00, and a paid visit can end a few seconds past midnight, so
        /// 00:00:00–00:09:59 still belongs to the previous night's date
        /// (mirrors the server's deriveElSenorNightKey). Callers that resolve
        /// isFirstNight must use this key, not the civil date.
        /// </summary>
        public static string DeriveNightKey(DateTime juarezLocalNow)
        {
            DateTime nightDate = juarezLocalNow.TimeOfDay < TimeSpan.FromMinutes(10)
                ? juarezLocalNow.AddDays(-1)
                : juarezLocalNow;
            return nightDate.ToString("yyyy-MM-dd");
        }
        /// <summary>
        /// First-night rule for the local fallback. In test mode the answer is
        /// always true. Otherwise the first night key ever evaluated in this
        /// process is the first night; every later night key is not.
        /// </summary>
        public static bool ResolveIsFirstNight(string dateKey, bool testMode)
        {
            if (testMode) return true;
            if (_fallbackFirstNightDateKey == null)
            {
                _fallbackFirstNightDateKey = dateKey;
                return true;
            }
            return string.Equals(_fallbackFirstNightDateKey, dateKey, StringComparison.Ordinal);
        }

        public static void ResetFallbackNightTrackingForTesting()
        {
            _fallbackFirstNightDateKey = null;
        }

        /// <summary>
        /// Pure stuck check for the first-night surface walk: no progress
        /// toward the next waypoint for longer than SurfaceEntryStuckSeconds.
        /// </summary>
        public static bool ShouldTriggerSurfaceEntryStuckRecovery(float secondsWithoutProgress)
        {
            return secondsWithoutProgress > SurfaceEntryStuckSeconds;
        }

        /// <summary>
        /// Samples the first-night surface walk. Short leg only (used after a
        /// stuck recovery): SE Gardenias corner (8.80, 0.20, 23.20) along Calle
        /// Gardenias South Sidewalk to Manhole #4 rim (21.50, 0.05, 27.55).
        /// </summary>
        public static Vector3 SampleSurfaceEntryPosition(float elapsedSeconds, bool shortLegOnly, out Vector3 heading)
        {
            Vector3[] route = shortLegOnly
                ? new[] { FirstNightSurfaceTurn, FirstNightGardeniasWalk, FirstNightManholeRim }
                : FirstNightSurfaceRoute;
            float duration = PolylineLength(route) / WalkSpeedMps;
            SamplePolyline(route, false, Mathf.Clamp01(elapsedSeconds / duration),
                out Vector3 pos, out heading, out Vector3 _);
            return pos;
        }

        private static float PolylineLength(Vector3[] waypoints)
        {
            float total = 0f;
            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                // 3D Euclidean length keeps constant natural speed along the SW staircase slope.
                total += Vector3.Distance(waypoints[i], waypoints[i + 1]);
            }
            return total;
        }

        /// <summary>
        /// Smooth peripheral fade at the south edge of the corridor during
        /// the first-night surface walk (mirrors El Riman / the server):
        /// 0.02 at Z &lt;= -107.95, ramping to 1 at Z = -105.0. No visual pop-in.
        /// </summary>
        private static float SurfaceEdgeFade(float z)
        {
            if (z <= -107.95f) return 0.02f;
            if (z < -105.0f) return Mathf.Max(0.02f, Mathf.Min(1f, (z + 108.0f) / 3.0f));
            return 1f;
        }

        /// <summary>
        /// Pure deterministic local evaluation mirroring the server timeline
        /// when running standalone without the Node.js server or during
        /// deterministic EditMode/PlayMode tests.
        /// </summary>
        public void ApplyDeterministicLocalClockFallback(DateTime utcNow, bool forceResync = false)
        {
            DateTime utcKind = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            TimeZoneInfo juarezTz = ResolveJuarezTimeZone();
            DateTime local = juarezTz != null
                ? TimeZoneInfo.ConvertTimeFromUtc(utcKind, juarezTz)
                : utcKind.ToLocalTime();

            bool isFirstNight = EL_SENOR_TEST_MODE
                ? true
                : ResolveIsFirstNight(DeriveNightKey(local), false);
            bool hasPaid = _paidInCurrentCycle || _hasPaidSenor;

            DateTime? anchor = EL_SENOR_TEST_MODE ? _testAnchorLocal : null;
            ElSenorWorldStateDto dto = EvaluateLocalFallback(local, isFirstNight, hasPaid, anchor);
            dto.isSuspendedByPlayerInteraction = _isDialogueOpen;
            dto.evaluatedAt = utcKind.ToString("O");
            ApplyAuthoritativeState(
                dto,
                forceResync: forceResync,
                authority: NpcSnapshotAuthority.LocalFallback,
                requireTimestamp: true);
        }

        private static string NormalizeManholeId(string id)
        {
            if (string.IsNullOrEmpty(id)) return FirstNightManholeId;
            return id.StartsWith("manhole_", StringComparison.Ordinal) ? id : "manhole_" + id;
        }

        private static bool IsManholeTransitPhase(string phase)
        {
            return string.Equals(phase, "descend_manhole", StringComparison.Ordinal) ||
                   string.Equals(phase, "ascend_manhole", StringComparison.Ordinal);
        }

        private static int ResolveManholeIndex(string manholeId)
        {
            int idx = Array.IndexOf(EntryManholeIdsInHashOrder, NormalizeManholeId(manholeId));
            return idx >= 0 ? idx : 2; // gardenias_east default
        }

        private static float GetPhaseDurationSeconds(string phase, string entryManholeId, bool isFirstNight, bool hasPaid)
        {
            int idx = ResolveManholeIndex(entryManholeId);
            switch (phase)
            {
                case "surface_entry":
                    return isFirstNight ? PolylineLength(FirstNightSurfaceRoute) / WalkSpeedMps : SurfaceArrivalFadeSeconds;
                case "surface_departure":
                    return isFirstNight ? PolylineLength(FirstNightSurfaceRoute) / WalkSpeedMps : SurfaceDepartureFadeSeconds;
                case "descend_manhole":
                case "ascend_manhole":
                    return DescendAscendSeconds;
                case "walk_to_nudo":
                    return PolylineLength(UndergroundRoutesToNudo[idx]) / WalkSpeedMps;
                case "walk_to_door":
                    return PolylineLength(DoorApproachRoute) / WalkSpeedMps;
                case "door_close_and_return":
                    return PolylineLength(BuildDoorReturnRoute(idx, hasPaid)) / WalkSpeedMps;
                default:
                    return 0f;
            }
        }

        private bool TrySampleActiveWalkRoute(
            float progress01,
            out Vector3 pos,
            out Vector3 heading,
            out Vector3 segEnd)
        {
            int idx = ResolveManholeIndex(_entryManholeId);
            if (string.Equals(_presencePhase, "surface_entry", StringComparison.Ordinal) && _isFirstNight)
            {
                SamplePolyline(FirstNightSurfaceRoute, false, progress01, out pos, out heading, out segEnd);
                return true;
            }
            if (string.Equals(_presencePhase, "surface_departure", StringComparison.Ordinal) && _isFirstNight)
            {
                SamplePolyline(FirstNightSurfaceRoute, true, progress01, out pos, out heading, out segEnd);
                return true;
            }
            if (string.Equals(_presencePhase, "walk_to_nudo", StringComparison.Ordinal))
            {
                SamplePolyline(UndergroundRoutesToNudo[idx], false, progress01, out pos, out heading, out segEnd);
                return true;
            }
            if (string.Equals(_presencePhase, "walk_to_door", StringComparison.Ordinal))
            {
                SamplePolyline(DoorApproachRoute, false, progress01, out pos, out heading, out segEnd);
                return true;
            }
            if (string.Equals(_presencePhase, "door_close_and_return", StringComparison.Ordinal))
            {
                SamplePolyline(BuildDoorReturnRoute(idx, _hasPaidSenor), false, progress01, out pos, out heading, out segEnd);
                return true;
            }

            pos = _targetPosition;
            heading = _targetHeading;
            segEnd = _activeSegmentEnd;
            return false;
        }

        private SewerManholeInteractable FindActiveManholeInteractable()
        {
            string targetId = NormalizeManholeId(_entryManholeId);
            if (_activeManholeInteractable != null &&
                string.Equals(_activeManholeCacheId, targetId, StringComparison.Ordinal))
            {
                return _activeManholeInteractable;
            }

            SewerManholeInteractable[] all = UnityEngine.Object.FindObjectsByType<SewerManholeInteractable>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && string.Equals(all[i].manholeId, targetId, StringComparison.OrdinalIgnoreCase))
                {
                    _activeManholeInteractable = all[i];
                    _activeManholeCacheId = targetId;
                    return _activeManholeInteractable;
                }
            }
            return null;
        }

        private void ApplyManholeLidOpenAmount(float lidOpen01)
        {
            SewerManholeInteractable manhole = FindActiveManholeInteractable();
            if (manhole == null) return;

            bool startedOpening = _lastAppliedLidOpen01 <= 0.05f && lidOpen01 > 0.05f;
            bool startedClosing = _lastAppliedLidOpen01 >= 0.95f && lidOpen01 < 0.95f;
            if (startedOpening || startedClosing)
            {
                manhole.PlayNpcLidScrape(0.55f);
            }

            manhole.SetNpcLidOpenAmount(lidOpen01);
            _lastAppliedLidOpen01 = lidOpen01;
        }

        private void EnsureManholeLidClosed()
        {
            if (_lastAppliedLidOpen01 <= 0.001f) return;
            SewerManholeInteractable manhole = FindActiveManholeInteractable();
            if (manhole != null)
            {
                manhole.SetNpcLidOpenAmount(0f);
            }
            _lastAppliedLidOpen01 = 0f;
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

            bool inManholeTransit = IsManholeTransitPhase(_presencePhase);
            bool activelyMoving = string.Equals(_movementState, "moving", StringComparison.OrdinalIgnoreCase) &&
                                  !_isSuspendedByDialogue && !_isDialogueOpen;
            float phaseDurationSec = GetPhaseDurationSeconds(_presencePhase, _entryManholeId, _isFirstNight, _hasPaidSenor);

            // Advance continuous phase progression smoothly every frame so walking never
            // pauses between 1 s server polls and manhole descent/ascent never teleports.
            if (phaseDurationSec > 0.01f && _hasContinuousProgression && (inManholeTransit || activelyMoving))
            {
                _continuousPhaseProgression = Mathf.Clamp01(
                    _continuousPhaseProgression + (dt * _progressionRateScale) / phaseDurationSec);
            }

            Vector3 goal = _targetPosition;
            Vector3 desiredHeading = _targetHeading;
            string effectiveMovementState = _movementState;
            float targetVisualSpeed = 0f;
            bool isLadderClimbingNow = false;
            bool isAscendingNow = false;

            if (inManholeTransit)
            {
                int idx = ResolveManholeIndex(_entryManholeId);
                isAscendingNow = string.Equals(_presencePhase, "ascend_manhole", StringComparison.Ordinal);
                EvaluateManholeTransit(
                    EntryManholeSurfacePositions[idx],
                    EntryManholeShaftClimbPositions[idx],
                    EntryManholeLadderFaceHeadings[idx],
                    EntryManholeUndergroundPositions[idx],
                    _continuousPhaseProgression,
                    isAscendingNow,
                    out goal,
                    out desiredHeading,
                    out float lidOpen01,
                    out isLadderClimbingNow,
                    out bool isUndergroundStage);

                ApplyManholeLidOpenAmount(lidOpen01);

                // Occlude across the solid brick vault/asphalt slab so an underground viewer
                // only sees the real ladder climb inside the hollow brick chimney (never
                // ghosting through the vault ceiling), while a street viewer only sees the
                // street manhole cover opening/closing (never a head poking through asphalt).
                bool viewerIsUnderground = Camera.main != null && Camera.main.transform.position.y < -0.5f;
                bool shouldOcclude = viewerIsUnderground != isUndergroundStage;
                if (shouldOcclude != _occludedAcrossVault)
                {
                    _occludedAcrossVault = shouldOcclude;
                    SetPresenceVisible(_isCurrentlyPresent);
                }

                // Snap cleanly across the hidden corbeled shaft handoff (street <-> brick chimney)
                // instead of diagonally lerping through solid masonry.
                bool crossedShaftHandoff = _hasLastTransitStage && (_lastTransitWasUndergroundStage != isUndergroundStage);
                _lastTransitWasUndergroundStage = isUndergroundStage;
                _hasLastTransitStage = true;

                if (crossedShaftHandoff)
                {
                    _lastResyncReason = NpcPositionResyncReason.ManholeShaftHandoff;
                    transform.position = goal;
                }
                else
                {
                    transform.position = Vector3.Lerp(transform.position, goal, Mathf.Clamp01(dt * 16f));
                    if (Vector3.Distance(transform.position, goal) < 0.002f)
                    {
                        transform.position = goal;
                    }
                }
                effectiveMovementState = isLadderClimbingNow ? "moving" : "stationary";
                targetVisualSpeed = isLadderClimbingNow ? 0.65f : 0f;
            }
            else
            {
                if (_occludedAcrossVault)
                {
                    _occludedAcrossVault = false;
                    SetPresenceVisible(_isCurrentlyPresent);
                }
                _hasLastTransitStage = false;
                EnsureManholeLidClosed();

                bool sampledContinuousWalk = false;
                if (activelyMoving &&
                    _hasContinuousProgression &&
                    TrySampleActiveWalkRoute(_continuousPhaseProgression, out Vector3 routePos, out Vector3 routeHeading, out Vector3 routeSegEnd))
                {
                    sampledContinuousWalk = true;
                    goal = routePos;
                    desiredHeading = routeHeading;
                    _activeSegmentEnd = routeSegEnd;
                    _hasActiveSegmentEnd = true;
                }

                goal.y = ResolveGroundedSurfaceY(goal);

                float distXZ = Vector2.Distance(
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(goal.x, goal.z));

                bool isSurfaceWalkPhase = string.Equals(_presencePhase, "surface_entry", StringComparison.OrdinalIgnoreCase) ||
                                          string.Equals(_presencePhase, "surface_departure", StringComparison.OrdinalIgnoreCase);

                if (sampledContinuousWalk)
                {
                    // Smoothly track the continuous polyline position at the authoritative walk pace
                    // bounded strictly by World Core's unified 1.25x recovery policy.
                    float walkBase = _authoritativeSpeedMps > 0.05f ? _authoritativeSpeedMps : WalkSpeedMps;
                    float maxCatchUp = NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(walkBase, _authoritativeMaxCatchUpSpeedMps);
                    float stepSpeed = Mathf.Clamp(
                        walkBase * _progressionRateScale + distXZ * NpcLocomotionRecoveryPolicy.DefaultProportionalGain,
                        walkBase * 0.85f,
                        maxCatchUp);
                    Vector3 nextPos = Vector3.MoveTowards(transform.position, goal, stepSpeed * dt);
                    if (isSurfaceWalkPhase)
                    {
                        float targetY = NpcGroundingUtility.ResolveStepGroundedY(nextPos, desiredHeading, maxStepUp: 0.55f, maxStepDown: 0.90f);
                        nextPos.y = targetY > nextPos.y + 0.015f
                            ? targetY
                            : Mathf.MoveTowards(transform.position.y, targetY, 2.4f * dt);
                    }
                    else
                    {
                        nextPos.y = Mathf.Lerp(transform.position.y, goal.y, Mathf.Clamp01(dt * 14f));
                    }
                    transform.position = nextPos;
                }
                else if (distXZ > 0.002f)
                {
                    float stepSpeed = activelyMoving
                        ? NpcLocomotionRecoveryPolicy.ComputeBoundedStepSpeed(_authoritativeSpeedMps, distXZ, _authoritativeMaxCatchUpSpeedMps)
                        : NpcLocomotionRecoveryPolicy.ComputeStationarySettleSpeed(WalkSpeedMps, distXZ);
                    Vector3 nextPos = Vector3.MoveTowards(transform.position, goal, stepSpeed * dt);
                    if (isSurfaceWalkPhase)
                    {
                        float targetY = NpcGroundingUtility.ResolveStepGroundedY(nextPos, desiredHeading, maxStepUp: 0.55f, maxStepDown: 0.90f);
                        nextPos.y = targetY > nextPos.y + 0.015f
                            ? targetY
                            : Mathf.MoveTowards(transform.position.y, targetY, 2.4f * dt);
                    }
                    else
                    {
                        nextPos.y = Mathf.Lerp(transform.position.y, goal.y, Mathf.Clamp01(dt * 14f));
                    }
                    transform.position = nextPos;
                }
                else
                {
                    transform.position = new Vector3(goal.x, Mathf.Lerp(transform.position.y, goal.y, Mathf.Clamp01(dt * 14f)), goal.z);
                }

                float movedXZ = Vector2.Distance(
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(_lastFramePosition.x, _lastFramePosition.z));
                float instantSpeed = dt > 0.0001f ? (movedXZ / dt) : 0f;
                // Visual gait tracks measured displacement directly (no artificial 92% speed floor).
                targetVisualSpeed = instantSpeed;
            }

            if (desiredHeading.sqrMagnitude > 0.001f)
            {
                Quaternion desiredRot = Quaternion.LookRotation(desiredHeading, Vector3.up);
                float turnRate = inManholeTransit ? 14.0f : 6.0f;
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Mathf.Clamp01(dt * turnRate));
            }

            _visualSpeedMps = Mathf.Lerp(_visualSpeedMps, targetVisualSpeed, Mathf.Clamp01(dt * 10f));
            _lastFramePosition = transform.position;

            UpdateSurfaceEntryStuckRecovery(dt);

            if (animationController != null)
            {
                // One full arm/leg ladder cycle per ~0.58 m (~2 iron rungs, spacing 0.29 m).
                float ladderPhase = transform.position.y * 10.8f;
                animationController.SetLadderClimbing(isLadderClimbingNow, ladderPhase, isAscendingNow);
                animationController.SetPlayerDialogueActive(_isDialogueOpen || _isSuspendedByDialogue);
                animationController.SyncPresentationInputs(
                    effectiveMovementState,
                    effectiveMovementState == "moving" ? "available_in_transit" : "available_normal",
                    effectiveMovementState == "moving" ? "in_transit" : "normal_service",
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

        private void UpdateSurfaceEntryStuckRecovery(float dt)
        {
            bool inSurfaceEntry = string.Equals(_presencePhase, "surface_entry", StringComparison.OrdinalIgnoreCase) &&
                                  _isCurrentlyPresent &&
                                  string.Equals(_movementState, "moving", StringComparison.OrdinalIgnoreCase) &&
                                  _hasActiveSegmentEnd;
            if (!inSurfaceEntry)
            {
                _surfaceEntryStuckElapsed = 0f;
                _lastSurfaceEntryDistToSegmentEnd = -1f;
                return;
            }

            float distToSegmentEnd = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(_activeSegmentEnd.x, _activeSegmentEnd.z));

            if (_lastSurfaceEntryDistToSegmentEnd >= 0f &&
                distToSegmentEnd > _lastSurfaceEntryDistToSegmentEnd - 0.02f)
            {
                _surfaceEntryStuckElapsed += dt;
            }
            else
            {
                _surfaceEntryStuckElapsed = 0f;
            }
            _lastSurfaceEntryDistToSegmentEnd = distToSegmentEnd;

            if (ShouldTriggerSurfaceEntryStuckRecovery(_surfaceEntryStuckElapsed))
            {
                Vector3 recovered = SurfaceEntryRecoveryPosition;
                recovered.y = ResolveGroundedSurfaceY(recovered);
                transform.position = recovered;
                _lastFramePosition = recovered;
                _surfaceEntryStuckElapsed = 0f;
                _lastSurfaceEntryDistToSegmentEnd = -1f;
                _surfaceEntryRecovered = true;
            }
        }

        private void SetPresenceVisible(bool visible)
        {
            bool showVisuals = visible && !_occludedAcrossVault;
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].enabled = showVisuals;
            }
            if (bodyCollider != null)
            {
                bodyCollider.enabled = showVisuals;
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
                legLens[i] = Vector3.Distance(a, b);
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

        private FirstPersonPlayer _cachedBubblePlayer;

        public static bool ShouldRenderLastCallBubble(
            bool isLastCallWindow,
            bool isPresent,
            bool occludedAcrossVault,
            bool isDialogueOpen,
            bool isPlayerInTunnel,
            float cameraWorldY)
        {
            if (!isLastCallWindow || !isPresent || occludedAcrossVault || isDialogueOpen || isPlayerInTunnel)
                return false;
            // La Cisterna is underground (Y = -6.08m); never project through solid asphalt to surface viewers.
            return cameraWorldY < -0.5f;
        }

        private void OnGUI()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            if (!ShouldRenderLastCallBubble(
                    _isLastCallWindow,
                    _isCurrentlyPresent,
                    _occludedAcrossVault,
                    _isDialogueOpen,
                    SewerTunnelDoorController.IsPlayerInTunnel,
                    cam.transform.position.y))
            {
                return;
            }

            if (_cachedBubblePlayer == null)
            {
                _cachedBubblePlayer = FindFirstObjectByType<FirstPersonPlayer>();
            }
            if (_cachedBubblePlayer != null && _cachedBubblePlayer.CurrentUIState != PrimaryUIState.Exploration)
            {
                return;
            }

            Vector3 anchor = transform.position + Vector3.up * 2.05f;
            if (bobbleheadCharacter != null && bobbleheadCharacter.HeadHinge != null)
            {
                anchor = bobbleheadCharacter.HeadHinge.position + Vector3.up * 0.68f;
            }

            if (Mathf.Abs(cam.transform.position.y - anchor.y) > 8.0f) return;
            if (Vector3.Distance(cam.transform.position, anchor) > 22f) return;

            Vector3 sp = cam.WorldToScreenPoint(anchor);
            if (sp.z <= 0.2f) return;

            bool isEs = _cachedBubblePlayer == null || _cachedBubblePlayer.CurrentLanguage != "en";
            string text = isEs
                ? "Me voy en treinta segundos.\nSi vienes, paga ahora."
                : "I'm leaving in thirty seconds.\nIf you're coming, pay now.";

            float bob = Mathf.Sin(Time.unscaledTime * 3.8f) * 2.5f;
            Vector2 guiAnchor = new Vector2(sp.x, Screen.height - sp.y);
            NpcComicBubbleRenderer.DrawWorldSpeechBubble(
                guiAnchor,
                "El Señor de Los Suelos",
                text,
                isNight: true,
                bob);
        }

        private static float ResolveGroundedSurfaceY(Vector3 candidatePos)
        {
            return NpcGroundingUtility.ResolveGroundedSurfaceY(candidatePos, maxStepUp: 0.55f, maxStepDown: 0.90f);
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
