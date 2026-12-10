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

            // Stylized Bobblehead: navy polo, short hair, light stubble, gold
            // chain with a "BLC" pendant (no hat, no crutches, both legs).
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
    /// 2. Arrives 23:50:00 Juarez time. First night: walks the surface from
    ///    (3.0, 0.15, -58.50) north up Av. Juárez to Z=28, then east along
    ///    Gardenias to manhole #4 (21.50, 0.15, 28.00) — 105 m at 1.2 m/s
    ///    (87.5 s). Later nights: fades in (3 s) at the entry manhole chosen
    ///    by FNV-1a hash of "YYYY-MM-DD" (manhole_juarez_azucenas excluded).
    /// 3. Descends/ascends the manhole in 12 s, walks underground to El Nudo
    ///    (9.0, -3.20, 28.0), waits 300 s (last call at 270 s). IF this player
    ///    paid for tonight's crossing, he then walks to the steel door, opens
    ///    it for 60 s from (20.0, -3.20, 28.2) facing north, closes it, and
    ///    returns by the same route. If nobody paid, he returns straight
    ///    from El Nudo to the entry manhole and the door never opens
    ///    (payment gating mirrors the server exactly).
    /// 4. He NEVER enters the tunnel. The payment buys ONE crossing, never the
    ///    key: the controller never touches hasTunnelKey.
    /// 5. canInteract is true only in wait_at_nudo, walk_to_door and
    ///    door_open_window.
    /// </summary>
    public class ElSenorPeripheralController : MonoBehaviour
    {
        // TEMPORAL — quitar antes del merge. Test mode: arrival is now + 30 s
        // instead of 23:50:00, so Lorenzo can see the whole night in ~10 min
        // without waiting for midnight. Wait (300 s) and door window (60 s)
        // stay intact, and isFirstNight is forced true (visible surface walk).
        // The server carries the same flag; when it answers, the client uses
        // the server state, so a server anchor and the local anchor may differ
        // by a few seconds — the &gt;10 m snap absorbs the difference.
        public const bool EL_SENOR_TEST_MODE = true;

        public const float WalkSpeedMps = 1.2f;
        public const float DescendAscendSeconds = 12f;
        public const float WaitSeconds = 300f;
        public const float LastCallAtWaitSeconds = 270f;
        public const float DoorWindowSeconds = 60f;
        public const float SurfaceArrivalFadeSeconds = 3f;
        public const float SurfaceDepartureFadeSeconds = 5f;
        public const float TestModeArrivalDelaySeconds = 30f;
        public const int ArrivalHour = 23;
        public const int ArrivalMinute = 50;
        public const int ArrivalSecond = 0;

        // First-night surface walk: (3, -58.5) north to Z=28, east to manhole #4.
        public static readonly Vector3 FirstNightSurfaceEntry = new Vector3(3.0f, 0.15f, -58.50f);
        public static readonly Vector3 FirstNightSurfaceTurn = new Vector3(3.0f, 0.15f, 28.0f);
        public static readonly Vector3[] FirstNightSurfaceRoute = new[]
        {
            FirstNightSurfaceEntry,
            FirstNightSurfaceTurn,
            new Vector3(21.50f, 0.15f, 28.0f)
        };

        public static readonly Vector3 WaitPoint = new Vector3(9.0f, -3.20f, 28.0f);
        public static readonly Vector3 WaitHeading = Vector3.right; // +X, facing east
        public static readonly Vector3 DoorApproachPoint = new Vector3(21.0f, -3.20f, 28.2f);
        public static readonly Vector3 DoorWindowStandPoint = new Vector3(20.0f, -3.20f, 28.2f);
        public static readonly Vector3 NorthHeading = Vector3.forward; // +Z, facing the door

        // Entry manholes in FNV-1a hash order (index = hash % 4).
        // manhole_juarez_azucenas (#1) is EXCLUDED by design (Backrooms shortcut).
        // Surface Y 0.15 / underground Y -3.20 verified against
        // UndergroundSewerBuilder.cs (surfacePos / undergroundPos; the builder's
        // undergroundPos Y is WalkwayY + 0.08, the manhole-cover offset — the NPC
        // walks on the walkway at Y -3.20, same as the door floor).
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

        // Underground routes from each entry manhole to the wait point.
        // Index matches EntryManholeIdsInHashOrder.
        public static readonly Vector3[][] UndergroundRoutesToNudo = new[]
        {
            new[]
            {
                new Vector3(-60.40f, -3.20f, -34.06f),
                new Vector3(-60.40f, -3.20f, -32.91f),
                new Vector3(2.15f, -3.20f, -32.91f),
                new Vector3(2.15f, -3.20f, 28.00f),
                WaitPoint
            },
            new[]
            {
                new Vector3(-60.40f, -3.20f, 29.15f),
                new Vector3(-60.40f, -3.20f, 28.00f),
                WaitPoint
            },
            new[]
            {
                new Vector3(21.15f, -3.20f, 27.02f),
                new Vector3(21.15f, -3.20f, 28.00f),
                WaitPoint
            },
            new[]
            {
                new Vector3(21.15f, -3.20f, -31.93f),
                new Vector3(21.15f, -3.20f, -32.91f),
                new Vector3(2.15f, -3.20f, -32.91f),
                new Vector3(2.15f, -3.20f, 28.00f),
                WaitPoint
            }
        };

        public const string ExcludedManholeId = "manhole_juarez_azucenas";
        public const string FirstNightManholeId = "manhole_gardenias_east";

        // Surface-entry stuck recovery: if he makes no progress toward the
        // next waypoint for longer than this while in surface_entry, he is
        // re-placed at (3.0, 0.15, 28.0) and continues on the east leg only
        // (18.5 m). Local recovery only — the clock timeline keeps running and
        // both routes converge on manhole #4; the >10 m snap / catch-up
        // steering absorbs the offset.
        public const float SurfaceEntryStuckSeconds = 8f;
        public static readonly Vector3 SurfaceEntryRecoveryPosition = new Vector3(3.0f, 0.15f, 28.0f);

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
        private float _secondsSinceTargetUpdate = 0f;
        private bool _isSuspendedByDialogue = false;
        private Vector3 _lastFramePosition = FirstNightSurfaceEntry;
        private float _visualSpeedMps = 0f;

        private string _entryManholeId = FirstNightManholeId;
        private bool _isFirstNight = true;
        private bool _hasPaidSenor = false;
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

        private static readonly RaycastHit[] GroundHitBuffer = new RaycastHit[16];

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
            _hasPaidSenor = true;
            _canPay = false;
        }

        private IEnumerator PollStateRoutine()
        {
            yield return null;
            while (enabled)
            {
                if (apiClient == null)
                {
                    apiClient = FindAnyObjectByType<ApiClient>();
                }

                if (apiClient != null)
                {
                    bool done = false;
                    apiClient.GetElSenorState(
                        "player-1",
                        res =>
                        {
                            if (res != null && res.success && res.state != null)
                            {
                                ApplyAuthoritativeState(res.state);
                                _hasServerSync = true;
                                _secondsSinceLastServerSync = 0f;
                            }
                            done = true;
                        },
                        _ =>
                        {
                            done = true;
                        });

                    float waited = 0f;
                    while (!done && waited < 4.0f)
                    {
                        waited += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }

                // Deterministic local fallback if backend is offline for > 3 seconds
                if (!_hasServerSync || _secondsSinceLastServerSync > 3.5f)
                {
                    ApplyDeterministicLocalClockFallback(DateTime.UtcNow);
                }

                yield return new WaitForSecondsRealtime(Mathf.Max(0.5f, pollIntervalSeconds));
            }
        }

        /// <summary>
        /// Applies an authoritative state snapshot received from
        /// GET /api/world/peripheral-npcs/el-senor-de-los-suelos/state
        /// (or from the local fallback, which fills the same DTO shape).
        /// </summary>
        public void ApplyAuthoritativeState(ElSenorWorldStateDto dto)
        {
            if (dto == null) return;

            bool wasPresent = _isCurrentlyPresent;
            string previousPhase = _presencePhase;
            _presencePhase = string.IsNullOrEmpty(dto.presencePhase) ? "off_stage" : dto.presencePhase;
            _isCurrentlyPresent = dto.isPresentInScene;
            _movementState = string.IsNullOrEmpty(dto.movementState) ? "stationary" : dto.movementState;
            _activityState = string.IsNullOrEmpty(dto.activityState) ? "off_duty" : dto.activityState;
            _currentWaypointId = dto.currentWaypointId ?? "";
            _authoritativeSpeedMps = Mathf.Max(0f, dto.currentSpeedMps);
            _isSuspendedByDialogue = dto.isSuspendedByPlayerInteraction || _isDialogueOpen;
            _secondsSinceTargetUpdate = 0f;

            _entryManholeId = string.IsNullOrEmpty(dto.entryManholeId) ? _entryManholeId : dto.entryManholeId;
            _isFirstNight = dto.isFirstNight;
            _testMode = dto.testMode || EL_SENOR_TEST_MODE;

            // Payment: never let a stale/false DTO wipe a payment recorded
            // locally (JsonUtility cannot tell "false" from "field absent").
            // The local service is the fallback source of truth.
            bool servicePaid = false;
            if (PlayerProgressionService.HasSharedInstance)
            {
                servicePaid = PlayerProgressionService.Shared.HasPaidSenor;
            }
            _hasPaidSenor = dto.hasPaidSenor || servicePaid || _hasPaidSenor;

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

            // Payment reset on despawn: he carried the night's payment state
            // with him; a new night starts unpaid. HasSharedInstance guard so
            // EditMode tests never create the singleton by accident.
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
                    PlayerProgressionService.Shared.ClearSenorPayment();
                }
                _hasPaidSenor = false;
                _canPay = false;
                _doorOpenedByKeyholder = false;
            }

            // Snap cleanly when transitioning off_stage -> on_stage, on first sync, or across large simulated-clock jumps (>10m)
            float jumpDistXZ = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(_targetPosition.x, _targetPosition.z));
            if (_isCurrentlyPresent && (!wasPresent || !_hasSnappedInitialPosition || jumpDistXZ > 10.0f))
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

            int entryIndex = Array.IndexOf(EntryManholeIdsInHashOrder, entryManholeId);
            if (entryIndex < 0) entryIndex = 2; // gardenias_east default, never crash on a bad id
            Vector3 entrySurface = EntryManholeSurfacePositions[entryIndex];
            Vector3 entryUnderground = EntryManholeUndergroundPositions[entryIndex];
            Vector3[] undergroundRoute = UndergroundRoutesToNudo[entryIndex];
            float undergroundRouteLength = PolylineLength(undergroundRoute);
            float walkToNudoSeconds = undergroundRouteLength / WalkSpeedMps;
            float doorWalkSeconds = Vector2.Distance(
                new Vector2(WaitPoint.x, WaitPoint.z),
                new Vector2(DoorApproachPoint.x, DoorApproachPoint.z)) / WalkSpeedMps;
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

            // Phase 2: descend_manhole (12 s, surface -> underground)
            if (elapsed < t + DescendAscendSeconds)
            {
                double inPhase = elapsed - t;
                float p = Mathf.Clamp01((float)(inPhase / DescendAscendSeconds));
                Vector3 pos = Vector3.Lerp(entrySurface, entryUnderground, p);
                FillMovingDto(dto, "descend_manhole", pos, ManholeDeltaHeading(entrySurface, entryUnderground), entryUnderground,
                    p, "wp_senor_descend_manhole", "route_senor_descend",
                    "Bajando a la alcantarilla", "Climbing down the manhole");
                dto.currentSpeedMps = 0f; // Server reports 0 while on the ladder.
                return dto;
            }
            t += DescendAscendSeconds;

            // Phase 3: walk_to_nudo (underground route to El Nudo)
            if (elapsed < t + walkToNudoSeconds)
            {
                double inPhase = elapsed - t;
                SamplePolyline(undergroundRoute, false, (float)(inPhase / walkToNudoSeconds),
                    out Vector3 pos, out Vector3 heading, out Vector3 segEnd);
                FillMovingDto(dto, "walk_to_nudo", pos, heading, segEnd,
                    (float)(inPhase / walkToNudoSeconds), "wp_senor_walk_to_nudo",
                    "route_senor_walk_to_nudo", "Caminando a El Nudo", "Walking to El Nudo");
                return dto;
            }
            t += walkToNudoSeconds;

            // Phase 4: wait_at_nudo (300 s, last call at 270 s)
            if (elapsed < t + WaitSeconds)
            {
                double inPhase = elapsed - t;
                FillStationaryDto(dto, "wait_at_nudo", WaitPoint, WaitHeading,
                    (float)(inPhase / WaitSeconds), "wp_senor_wait_at_nudo", "route_senor_wait_at_nudo",
                    "Esperando en El Nudo — un cruce, un precio", "Waiting at El Nudo — one crossing, one price");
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
            // from El Nudo: nobody paid, the door never opens.
            if (hasPaidSenor)
            {
                // Phase 5: walk_to_door (El Nudo -> steel door)
                if (elapsed < t + doorWalkSeconds)
                {
                    double inPhase = elapsed - t;
                    SamplePolyline(new[] { WaitPoint, DoorApproachPoint }, false, (float)(inPhase / doorWalkSeconds),
                        out Vector3 pos, out Vector3 heading, out Vector3 segEnd);
                    FillMovingDto(dto, "walk_to_door", pos, heading, segEnd,
                        (float)(inPhase / doorWalkSeconds), "wp_senor_walk_to_door",
                        "route_senor_walk_to_door", "Yendo a la puerta", "Heading to the door");
                    dto.canInteract = true;
                    return dto;
                }
                t += doorWalkSeconds;

                // Phase 6: door_open_window (60 s beside the open door)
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

            // Phase 7: door_close_and_return. Paid: from the door side back
            // through El Nudo to the entry manhole. Unpaid: straight from
            // El Nudo back along the underground route.
            float doorReturnLegSeconds = Vector2.Distance(
                new Vector2(DoorWindowStandPoint.x, DoorWindowStandPoint.z),
                new Vector2(WaitPoint.x, WaitPoint.z)) / WalkSpeedMps;
            double returnSeconds = hasPaidSenor
                ? doorReturnLegSeconds + walkToNudoSeconds
                : walkToNudoSeconds;
            if (elapsed < t + returnSeconds)
            {
                double inPhase = elapsed - t;
                Vector3[] returnRoute = BuildDoorReturnRoute(entryIndex, hasPaidSenor);
                SamplePolyline(returnRoute, false, (float)(inPhase / returnSeconds),
                    out Vector3 pos, out Vector3 heading, out Vector3 segEnd);
                FillMovingDto(dto, "door_close_and_return", pos, heading, segEnd,
                    (float)(inPhase / returnSeconds), "wp_senor_door_close_and_return",
                    "route_senor_return", "Cerrando y volviendo", "Closing up and heading back");
                return dto;
            }
            t += returnSeconds;

            // Phase 8: ascend_manhole (12 s, underground -> surface)
            if (elapsed < t + DescendAscendSeconds)
            {
                double inPhase = elapsed - t;
                float p = Mathf.Clamp01((float)(inPhase / DescendAscendSeconds));
                Vector3 pos = Vector3.Lerp(entryUnderground, entrySurface, p);
                FillMovingDto(dto, "ascend_manhole", pos, ManholeDeltaHeading(entryUnderground, entrySurface), entrySurface,
                    p, "wp_senor_ascend_manhole", "route_senor_ascend",
                    "Subiendo de la alcantarilla", "Climbing out of the manhole");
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
        /// Return route: paid — steel door side -&gt; El Nudo -&gt; entry manhole
        /// (the underground route reversed); unpaid — straight from El Nudo
        /// back along the underground route, with no door trip at all (the
        /// server gates walk_to_door / door_open_window on hasPaidSenor, and
        /// the fallback mirrors it: nobody paid, the door never opens).
        /// </summary>
        public static Vector3[] BuildDoorReturnRoute(int entryManholeIndex, bool hasPaidSenor)
        {
            Vector3[] forward = UndergroundRoutesToNudo[entryManholeIndex];
            var route = new List<Vector3>();
            if (hasPaidSenor)
            {
                route.Add(DoorWindowStandPoint);
                route.Add(WaitPoint);
                for (int i = forward.Length - 2; i >= 0; i--)
                {
                    route.Add(forward[i]);
                }
            }
            else
            {
                for (int i = forward.Length - 1; i >= 0; i--)
                {
                    route.Add(forward[i]);
                }
            }
            return route.ToArray();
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
        /// stuck recovery): (3.0, 0.15, 28.0) east to manhole #4, 18.5 m.
        /// Both legs converge on the same manhole.
        /// </summary>
        public static Vector3 SampleSurfaceEntryPosition(float elapsedSeconds, bool shortLegOnly, out Vector3 heading)
        {
            Vector3[] route = shortLegOnly
                ? new[] { FirstNightSurfaceTurn, new Vector3(21.50f, 0.15f, 28.0f) }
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
                total += Vector2.Distance(
                    new Vector2(waypoints[i].x, waypoints[i].z),
                    new Vector2(waypoints[i + 1].x, waypoints[i + 1].z));
            }
            return total;
        }

        /// <summary>
        /// Smooth peripheral fade at the south edge of the corridor during
        /// the first-night surface walk (mirrors El Riman / the server):
        /// 0.02 at Z &lt;= -58.45, ramping to 1 at Z = -55.5. No visual pop-in.
        /// </summary>
        private static float SurfaceEdgeFade(float z)
        {
            if (z <= -58.45f) return 0.02f;
            if (z < -55.5f) return Mathf.Max(0.02f, Mathf.Min(1f, (z + 58.5f) / 3.0f));
            return 1f;
        }

        /// <summary>
        /// Horizontal heading from one manhole end to the other (the ladder
        /// direction), north if the two ends coincide vertically.
        /// </summary>
        private static Vector3 ManholeDeltaHeading(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            delta.y = 0f;
            return delta.sqrMagnitude > 0.000001f ? delta.normalized : NorthHeading;
        }

        /// <summary>
        /// Pure deterministic local evaluation mirroring the server timeline
        /// when running standalone without the Node.js server or during
        /// deterministic EditMode/PlayMode tests.
        /// </summary>
        public void ApplyDeterministicLocalClockFallback(DateTime utcNow)
        {
            TimeZoneInfo juarezTz = ResolveJuarezTimeZone();
            DateTime local = juarezTz != null
                ? TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), juarezTz)
                : utcNow.ToLocalTime();

            bool isFirstNight = EL_SENOR_TEST_MODE
                ? true
                : ResolveIsFirstNight(DeriveNightKey(local), false);
            bool hasPaid = _hasPaidSenor;
            if (PlayerProgressionService.HasSharedInstance)
            {
                hasPaid = PlayerProgressionService.Shared.HasPaidSenor;
            }

            DateTime? anchor = EL_SENOR_TEST_MODE ? _testAnchorLocal : null;
            ElSenorWorldStateDto dto = EvaluateLocalFallback(local, isFirstNight, hasPaid, anchor);
            dto.isSuspendedByPlayerInteraction = _isDialogueOpen;
            ApplyAuthoritativeState(dto);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _secondsSinceLastServerSync += dt;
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

            if (distXZ > 10.0f)
            {
                transform.position = goal;
            }
            else if (distXZ > 0.002f)
            {
                float stepSpeed = activelyMoving
                    ? Mathf.Max(_authoritativeSpeedMps, Mathf.Min(2.4f, _authoritativeSpeedMps + distXZ * 1.4f))
                    : 2.0f;
                Vector3 nextPos = Vector3.MoveTowards(transform.position, goal, stepSpeed * dt);
                nextPos.y = Mathf.Lerp(transform.position.y, goal.y, Mathf.Clamp01(dt * 14f));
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

            UpdateSurfaceEntryStuckRecovery(dt);

            if (animationController != null)
            {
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
            Vector3 rayOrigin = new Vector3(candidatePos.x, candidatePos.y + 1.15f, candidatePos.z);
            int hitCount = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, GroundHitBuffer, 3.5f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            bool found = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = GroundHitBuffer[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;

                Transform hitT = hit.collider.transform;
                if (hitT.GetComponentInParent<BobbleheadCharacter>() != null ||
                    hitT.GetComponentInParent<InteractionPoint>() != null ||
                    hitT.GetComponentInParent<FirstPersonPlayer>() != null ||
                    hit.collider is CharacterController)
                {
                    continue;
                }

                string colName = hit.collider.gameObject.name;
                if (colName.IndexOf("Roof", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    colName.IndexOf("Canopy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    colName.IndexOf("Awning", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    colName.IndexOf("Sign", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                float hitY = hit.point.y;
                if (hitY <= candidatePos.y + 0.90f && hitY >= candidatePos.y - 2.0f && hitY > bestY)
                {
                    bestY = hitY;
                    found = true;
                }
            }

            return found ? bestY : candidatePos.y;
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
