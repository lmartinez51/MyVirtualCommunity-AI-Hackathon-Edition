using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Runtime spawner that instantiates "El Güero Mustang" (`NPC_ElGueroMustang`) cleanly
    /// into BorderCorridorScene without modifying BorderCorridorScene.unity on disk.
    /// Interaction ([E]) is disabled via EnablePlayerInteraction = false while keeping
    /// the full API/dialogue stack ready for future narrative activation.
    /// </summary>
    public static class ElGueroMustangRuntimeSpawner
    {
        public const string CharacterId = "el-guero-mustang";
        public const string ObjectName = "NPC_ElGueroMustang";
        /// <summary>Flip to true when narrative requirements enable talking with El Güero Mustang.</summary>
        public const bool EnablePlayerInteraction = false;

        private static bool _sceneHookRegistered = false;
        private static bool _profileRegistered = false;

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

        public static void EnsureLocomotionProfileRegistered()
        {
            if (_profileRegistered) return;
            _profileRegistered = true;
            NpcLocomotionProfileRegistry.RegisterProfile(CharacterId, new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:el-guero-mustang",
                archetypeCategory = "community_artisan",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.58f,
                cadenceScale = 1.02f,
                maxHipSwingDegrees = 24f,
                maxKneeFlexionDegrees = 28f,
                heelStrikePitchDegrees = -12f,
                toeOffPitchDegrees = 18f,
                swingFootClearanceDegrees = -8f,
                maxArmSwingDegrees = 0f,
                elbowFlexionDegrees = 0f,
                pelvisBobMeters = 0.015f,
                pelvisSwayMeters = 0.008f,
                pelvisYawDegrees = 3.0f,
                pelvisRollDegrees = 2.0f,
                torsoForwardLeanDegrees = 4.5f,
                torsoCounterTwistDegrees = 1.8f,
                headStabilizationFactor = 0.80f,
                turnAnticipationYawDegrees = 7.5f,
                turnAnticipationBankDegrees = 3.0f,
                startBlendRate = 9.0f,
                stopBlendRate = 10.5f,
                speedSmoothingRate = 14.0f
            });
        }

        public static ElGueroMustangPeripheralController EnsureSpawned(bool forceEvenOutsideBorderScene = false)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!forceEvenOutsideBorderScene && !IsBorderCorridorScene(activeScene))
            {
                return null;
            }

            EnsureLocomotionProfileRegistered();

            ElGueroMustangPeripheralController existing =
                UnityEngine.Object.FindFirstObjectByType<ElGueroMustangPeripheralController>();
            if (existing != null)
            {
                return existing;
            }

            GameObject root = new GameObject(ObjectName);
            root.transform.position = ElGueroMustangPeripheralController.JuarezEntryPosition;
            root.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.86f, 0f);
            capsule.radius = 0.28f;
            capsule.height = 1.72f;

            BobbleheadCharacter bobble = root.AddComponent<BobbleheadCharacter>();
            bobble.Initialize(BobbleheadConfig.CreateElGueroMustangConfig());

            InteractionPoint point = root.AddComponent<InteractionPoint>();
            point.category = InteractionCategory.PeripheralResident;
            point.characterId = CharacterId;
            point.characterName = "El Güero Mustang";
            point.characterRole = "Conductor del Mustang Imaginario · Av. Juárez";
            point.avatar = "[Mustang]";
            point.actorArchetype = "community_player_proxy";
            point.hasEmploymentSchedule = false;
            point.canEnterOffDuty = true;
            point.isWitness = false;
            point.witnessClassification = "none";
            point.witnessId = "";
            point.landmarkId = "corridor:juarez-gardenias-mariscal-mustang-route";
            point.title = "El Güero Mustang";
            point.subtitle = "Mustang V8 Imaginario · 10:00 AM";
            point.address = "Av. Juárez → Gardenias → Calle Mariscal (calle)";
            point.description = "Personaje icónico de Ciudad Juárez que recorre las calles sosteniendo un volante clásico de Ford Mustang.";
            point.backendFeatureNotice = "AI Peripheral Resident · Street-only 10:00 AM route (interaction prepared, currently disabled).";
            point.interactionRadius = 2.60f;
            point.promptText = EnablePlayerInteraction
                ? "Press [E] to talk to El Güero Mustang"
                : "";
            point.isHiddenUntilAuthoritativeSync = true;
            point.interactionTemporarilyDisabled = !EnablePlayerInteraction;
            point.canInteract = false;
            point.activityState = "off_duty";
            point.interactionAvailability = "off_duty";
            point.suggestedPromptsEs = new[]
            {
                "¡Qué onda Güero! ¿Cómo anda jalando ese Mustang?",
                "¡Échale un acelerón para oír rugir ese V8!",
                "¡Tócale al claxon del volante!"
            };
            point.suggestedPromptsEn = new[]
            {
                "Hey Güero, how is that classic Mustang running?",
                "Rev that V8 engine!",
                "Honk the horn on the steering wheel!"
            };

            NpcAnimationController animCtrl = root.AddComponent<NpcAnimationController>();
            animCtrl.Bind(point, bobble, bobble.VisualRoot);

            ElGueroMustangPeripheralController controller = root.AddComponent<ElGueroMustangPeripheralController>();
            controller.BindComponents(point, bobble, animCtrl, capsule);
            Debug.Log($"[ElGueroMustang] Spawned {ObjectName} in scene='{activeScene.name}' at {root.transform.position}");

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
    /// Presentation, classic Ford Mustang 3-spoke wood-rim steering wheel prop,
    /// dusty open-shirt layering, 9-and-3 driving arm/hand steering animation,
    /// and deterministic 10:00 AM street-only corridor controller for "El Güero Mustang".
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class ElGueroMustangPeripheralController : MonoBehaviour
    {
        public const float WalkSpeedMps = 1.12f;
        public const float MaxCatchUpSpeedMps = 1.40f;
        public const float WheelMajorRadius = 0.215f;
        public const float WheelTubeRadius = 0.0175f;
        public const float WheelHornRingRadius = 0.122f;

        public static readonly Vector3 JuarezEntryPosition = new Vector3(-1.60f, 0.00f, -108.00f);

        private static readonly Vector3[] JuarezWaypoints =
        {
            new Vector3(-1.60f, 0.00f, -108.00f),
            new Vector3(-1.60f, 0.00f, -34.11f),
            new Vector3(-1.60f, 0.00f,   0.00f),
            new Vector3(-1.60f, 0.00f,  20.20f)
        };

        private static readonly Vector3[] GardeniasWaypoints =
        {
            new Vector3(-1.60f,  0.00f, 20.20f),
            new Vector3(-1.85f,  0.00f, 21.776f),
            new Vector3(-2.574f, 0.00f, 23.198f),
            new Vector3(-3.702f, 0.00f, 24.326f),
            new Vector3(-5.124f, 0.00f, 25.050f),
            new Vector3(-6.70f,  0.00f, 25.30f),
            new Vector3(-28.00f, 0.00f, 25.30f),
            new Vector3(-51.00f, 0.00f, 25.30f)
        };

        private static readonly Vector3[] MariscalWaypoints =
        {
            new Vector3(-51.00f,  0.00f,  25.30f),
            new Vector3(-52.391f, 0.00f,  25.080f),
            new Vector3(-53.645f, 0.00f,  24.441f),
            new Vector3(-54.641f, 0.00f,  23.445f),
            new Vector3(-55.280f, 0.00f,  22.191f),
            new Vector3(-55.50f,  0.00f,  20.80f),
            new Vector3(-55.50f,  0.00f,  -5.00f),
            new Vector3(-55.50f,  0.00f, -34.11f),
            new Vector3(-55.50f,  0.00f, -108.00f)
        };

        private static readonly Vector3 SteeringPivotBaseLocal = new Vector3(0f, -0.020f, 0.345f);
        private const float SteeringColumnTiltX = -18f;

        [Header("Dependencies")]
        [SerializeField] private ApiClient apiClient;
        [SerializeField] private InteractionPoint interactionPoint;
        [SerializeField] private BobbleheadCharacter bobbleheadCharacter;
        [SerializeField] private NpcAnimationController animationController;
        [SerializeField] private CapsuleCollider bodyCollider;
        [SerializeField] private float pollIntervalSeconds = 1.0f;

        private readonly NpcAuthorityClockCoordinator _clockCoordinator = new NpcAuthorityClockCoordinator();
        private const float WorldCoreUnavailableThresholdSeconds = 3.5f;
        private const float RequestInFlightTimeoutSeconds = 13.0f;

        private Coroutine _pollCoroutine;
        private bool _isRequestInFlight = false;
        private int _requestGeneration = 0;
        private double _requestStartedMonotonicSec = 0.0;
        private double _lastPollAttemptMonotonicSec = 0.0;
        private bool _hasLastPollAttemptMonotonicSec = false;
        private double _pollStartedMonotonicSec = 0.0;
        private bool _hasPollStartedMonotonicSec = false;
        private double _lastFallbackUpdateMonotonicSec = 0.0;
        private bool _hasLastFallbackUpdateMonotonicSec = false;

        private string _presencePhase = "off_stage";
        private bool _isPresent = false;
        private string _engineSoundState = "off";
        private float _targetSteeringAngleDeg = 0f;
        private float _smoothedSteeringAngleDeg = 0f;
        private string _movementState = "stationary";
        private float _currentSpeedMps = 0f;
        private float _maxCatchUpSpeedMps = MaxCatchUpSpeedMps;
        private Vector3 _targetPosition = JuarezEntryPosition;
        private Vector3 _targetHeading = Vector3.forward;
        private Vector3 _activeSegmentEnd = JuarezEntryPosition;
        private string _currentWaypointId = "";
        private string _destinationWaypointId = "";
        private string _activeRouteId = "";
        private bool _isDialogueOpen = false;
        private float _secondsSinceSnapshot = 0f;
        private float _visualSpeedMps = 0f;
        private Vector3 _lastFramePosition;
        private bool _hasInitialSync = false;

        private Transform _steeringWheelPivot;
        private Transform _steeringWheelSpin;
        private Transform _wristSocketL;
        private Transform _wristSocketR;
        private float _armLenUpper = 0f;
        private float _armLenForearm = 0f;
        private AudioSource _engineAudioSource;
        private AudioClip _engineAudioClip;
        private readonly List<Material> _propMaterials = new List<Material>();
        private readonly List<Texture2D> _propTextures = new List<Texture2D>();
        private readonly List<Mesh> _propMeshes = new List<Mesh>();

        public string CurrentPresencePhase => _presencePhase;
        public bool IsPresentInCorridor => _isPresent;
        public float CurrentSteeringAngleDegrees => _smoothedSteeringAngleDeg;
        public Transform SteeringWheelRoot => _steeringWheelPivot;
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
            BuildElGueroMustangSignatureProps();
            EnsureEngineAudioHook();
        }

        private void Awake()
        {
            if (interactionPoint == null) interactionPoint = GetComponent<InteractionPoint>();
            if (bobbleheadCharacter == null) bobbleheadCharacter = GetComponent<BobbleheadCharacter>();
            if (animationController == null) animationController = GetComponent<NpcAnimationController>();
            if (bodyCollider == null) bodyCollider = GetComponent<CapsuleCollider>();
            BuildElGueroMustangSignatureProps();
            EnsureEngineAudioHook();
            _lastFramePosition = transform.position;
            SetPresenceVisible(false);
        }

        private void OnEnable()
        {
            _pollCoroutine = StartCoroutine(PollStateRoutine());
        }

        private void OnDisable()
        {
            if (_pollCoroutine != null)
            {
                StopCoroutine(_pollCoroutine);
                _pollCoroutine = null;
            }
            _requestGeneration++;
            _isRequestInFlight = false;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _propMaterials.Count; i++)
                if (_propMaterials[i] != null) Destroy(_propMaterials[i]);
            for (int i = 0; i < _propTextures.Count; i++)
                if (_propTextures[i] != null) Destroy(_propTextures[i]);
            for (int i = 0; i < _propMeshes.Count; i++)
                if (_propMeshes[i] != null) Destroy(_propMeshes[i]);
        }

        public void NotifyDialogueState(bool isOpen)
        {
            _isDialogueOpen = isOpen;
            if (isOpen && _targetHeading.sqrMagnitude > 0.001f)
            {
                _movementState = "stationary";
            }
        }

        private void EnsureEngineAudioHook()
        {
            if (_engineAudioSource == null)
            {
                _engineAudioSource = gameObject.GetComponent<AudioSource>();
                if (_engineAudioSource == null) _engineAudioSource = gameObject.AddComponent<AudioSource>();
                _engineAudioSource.spatialBlend = 1.0f;
                _engineAudioSource.minDistance = 2.0f;
                _engineAudioSource.maxDistance = 18.0f;
                _engineAudioSource.loop = true;
                _engineAudioSource.playOnAwake = false;
                _engineAudioSource.volume = 0.55f;
            }
            if (_engineAudioClip == null)
            {
                _engineAudioClip = Resources.Load<AudioClip>("Audio/el_guero_mustang_engine");
                if (_engineAudioClip != null) _engineAudioSource.clip = _engineAudioClip;
            }
        }

        // -------------------------------------------------------------------
        // SIGNATURE PROPS: CLASSIC FORD MUSTANG 3-SPOKE WOOD-RIM WHEEL + GRIME
        // -------------------------------------------------------------------

        public void BuildElGueroMustangSignatureProps()
        {
            if (bobbleheadCharacter == null || bobbleheadCharacter.Torso == null) return;
            Transform torso = bobbleheadCharacter.Torso;

            if (torso.Find("ElGueroMustang_MustangSteeringWheel") == null)
            {
                BuildMustangSteeringWheel(torso);
            }
            if (torso.Find("ElGueroMustang_OpenShirtOverlay") == null)
            {
                BuildOpenShirtAndGrimeOverlay(torso);
            }
        }

        private void BuildMustangSteeringWheel(Transform torso)
        {
            GameObject pivotGo = new GameObject("ElGueroMustang_MustangSteeringWheel");
            pivotGo.transform.SetParent(torso, false);
            pivotGo.transform.localPosition = SteeringPivotBaseLocal;
            pivotGo.transform.localRotation = Quaternion.Euler(SteeringColumnTiltX, 0f, 0f);
            _steeringWheelPivot = pivotGo.transform;

            GameObject spinGo = new GameObject("SteeringWheel_Spin");
            spinGo.transform.SetParent(_steeringWheelPivot, false);
            spinGo.transform.localPosition = Vector3.zero;
            spinGo.transform.localRotation = Quaternion.identity;
            _steeringWheelSpin = spinGo.transform;

            // Materials matching reference photo (media_1798410884884_e7d457fc.jpg)
            Material woodMat = CreatePropMaterial(
                "Mustang_WoodRim_Mat",
                new Color(0.47f, 0.17f, 0.09f, 1f),
                metallic: 0.04f,
                smoothness: 0.60f);
            Material woodDarkMat = CreatePropMaterial(
                "Mustang_WoodInlay_Mat",
                new Color(0.28f, 0.10f, 0.05f, 1f),
                metallic: 0.06f,
                smoothness: 0.50f);
            Material chromeMat = CreatePropMaterial(
                "Mustang_Chrome_Mat",
                new Color(0.86f, 0.88f, 0.91f, 1f),
                metallic: 0.90f,
                smoothness: 0.78f);
            Material darkHoleMat = CreatePropMaterial(
                "Mustang_Hole_Mat",
                new Color(0.06f, 0.06f, 0.07f, 1f),
                metallic: 0.10f,
                smoothness: 0.20f);
            Texture2D emblemTex = GenerateMustangEmblemTexture();
            Material emblemMat = CreatePropMaterial(
                "Mustang_Emblem_Mat",
                Color.white,
                metallic: 0.35f,
                smoothness: 0.55f,
                tex: emblemTex);

            // 1. Mahogany wood outer steering rim (continuous smooth torus in XY plane)
            Mesh rimMesh = CreateTorusXY(WheelMajorRadius, WheelTubeRadius, 44, 14);
            _propMeshes.Add(rimMesh);
            AttachMesh("Wheel_WoodRim", _steeringWheelSpin, rimMesh, woodMat, Vector3.zero, Vector3.zero, castShadows: true);

            // Subtle dark inner steel channel ring behind wood rim (classic Mustang riveted band)
            Mesh innerBandMesh = CreateTorusXY(WheelMajorRadius - WheelTubeRadius * 0.88f, 0.0045f, 40, 8);
            _propMeshes.Add(innerBandMesh);
            AttachMesh("Wheel_InnerBand", _steeringWheelSpin, innerBandMesh, woodDarkMat, new Vector3(0f, 0f, 0.002f), Vector3.zero, castShadows: false);

            // Small chrome grip seam collars at top (12 o'clock) & lower edges
            float[] seamAngles = { 90f, -15f, -165f };
            for (int i = 0; i < seamAngles.Length; i++)
            {
                float rad = seamAngles[i] * Mathf.Deg2Rad;
                Vector3 sp = new Vector3(Mathf.Cos(rad) * WheelMajorRadius, Mathf.Sin(rad) * WheelMajorRadius, 0f);
                var collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                collar.name = $"Wheel_RimCollar_{i}";
                DestroyImmediate(collar.GetComponent<Collider>());
                collar.transform.SetParent(_steeringWheelSpin, false);
                collar.transform.localPosition = sp;
                collar.transform.localRotation = Quaternion.Euler(0f, 0f, seamAngles[i]);
                collar.transform.localScale = new Vector3(0.039f, 0.0045f, 0.039f);
                collar.GetComponent<MeshRenderer>().sharedMaterial = chromeMat;
            }

            // 2. Three perforated brushed-chrome Mustang spokes (168° left, 12° right, 270° bottom)
            float[] spokeAngles = { 168f, 12f, 270f };
            for (int s = 0; s < spokeAngles.Length; s++)
            {
                float ang = spokeAngles[s];
                var spokePivot = new GameObject($"Wheel_Spoke_{s}");
                spokePivot.transform.SetParent(_steeringWheelSpin, false);
                spokePivot.transform.localRotation = Quaternion.Euler(0f, 0f, ang);

                // Tapered flat chrome spoke plate from hub (r=0.044) out to rim inner edge (r=0.203)
                Mesh plateMesh = CreateTaperedSpokePlate(0.044f, WheelMajorRadius - 0.010f, 0.034f, 0.056f, 0.007f);
                _propMeshes.Add(plateMesh);
                AttachMesh("Spoke_Plate", spokePivot.transform, plateMesh, chromeMat, new Vector3(0f, 0f, 0.006f), Vector3.zero, castShadows: true);

                // Three graduated circular racing perforations through each spoke (iconic Mustang detail!)
                float[] holeR = { 0.095f, 0.132f, 0.168f };
                float[] holeSize = { 0.0115f, 0.014f, 0.0165f };
                for (int h = 0; h < holeR.Length; h++)
                {
                    var hole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    hole.name = $"Spoke_Hole_{h}";
                    DestroyImmediate(hole.GetComponent<Collider>());
                    hole.transform.SetParent(spokePivot.transform, false);
                    hole.transform.localPosition = new Vector3(holeR[h], 0f, 0.006f);
                    hole.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    hole.transform.localScale = new Vector3(holeSize[h] * 2f, 0.0055f, holeSize[h] * 2f);
                    hole.GetComponent<MeshRenderer>().sharedMaterial = darkHoleMat;
                }
            }

            // 3. Delicate inner chrome horn ring floating slightly toward driver (-Z)
            Mesh hornRingMesh = CreateTorusXY(WheelHornRingRadius, 0.0068f, 36, 10);
            _propMeshes.Add(hornRingMesh);
            AttachMesh("Wheel_ChromeHornRing", _steeringWheelSpin, hornRingMesh, chromeMat, new Vector3(0f, 0f, -0.013f), Vector3.zero, castShadows: false);

            // 3 thin chrome standoffs connecting horn ring to spokes
            for (int s = 0; s < spokeAngles.Length; s++)
            {
                float rad = spokeAngles[s] * Mathf.Deg2Rad;
                Vector3 mp = new Vector3(Mathf.Cos(rad) * WheelHornRingRadius, Mathf.Sin(rad) * WheelHornRingRadius, -0.004f);
                var peg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                peg.name = $"Wheel_HornStandoff_{s}";
                DestroyImmediate(peg.GetComponent<Collider>());
                peg.transform.SetParent(_steeringWheelSpin, false);
                peg.transform.localPosition = mp;
                peg.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                peg.transform.localScale = new Vector3(0.012f, 0.011f, 0.012f);
                peg.GetComponent<MeshRenderer>().sharedMaterial = chromeMat;
            }

            // 4. Deep-dish brushed-chrome central horn boss + dark cap + procedural Mustang tri-bar emblem
            var hubOuter = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hubOuter.name = "Wheel_ChromeHub";
            DestroyImmediate(hubOuter.GetComponent<Collider>());
            hubOuter.transform.SetParent(_steeringWheelSpin, false);
            hubOuter.transform.localPosition = new Vector3(0f, 0f, 0.004f);
            hubOuter.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hubOuter.transform.localScale = new Vector3(0.112f, 0.028f, 0.112f);
            hubOuter.GetComponent<MeshRenderer>().sharedMaterial = chromeMat;

            var hubBezel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hubBezel.name = "Wheel_HubBezel";
            DestroyImmediate(hubBezel.GetComponent<Collider>());
            hubBezel.transform.SetParent(_steeringWheelSpin, false);
            hubBezel.transform.localPosition = new Vector3(0f, 0f, -0.024f);
            hubBezel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hubBezel.transform.localScale = new Vector3(0.088f, 0.008f, 0.088f);
            hubBezel.GetComponent<MeshRenderer>().sharedMaterial = chromeMat;

            var emblemCap = GameObject.CreatePrimitive(PrimitiveType.Quad);
            emblemCap.name = "Wheel_MustangEmblem";
            DestroyImmediate(emblemCap.GetComponent<Collider>());
            emblemCap.transform.SetParent(_steeringWheelSpin, false);
            emblemCap.transform.localPosition = new Vector3(0f, 0f, -0.033f);
            emblemCap.transform.localRotation = Quaternion.identity;
            emblemCap.transform.localScale = new Vector3(0.072f, 0.072f, 1f);
            emblemCap.GetComponent<MeshRenderer>().sharedMaterial = emblemMat;

            // Back side steering column hub boss + machined chrome center cap ring (matches real Mustang wheel back)
            var stub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stub.name = "Wheel_RearHubStub";
            DestroyImmediate(stub.GetComponent<Collider>());
            stub.transform.SetParent(_steeringWheelSpin, false);
            stub.transform.localPosition = new Vector3(0f, 0f, 0.034f);
            stub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            stub.transform.localScale = new Vector3(0.072f, 0.018f, 0.072f);
            stub.GetComponent<MeshRenderer>().sharedMaterial = chromeMat;

            var stubCore = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stubCore.name = "Wheel_RearHubCore";
            DestroyImmediate(stubCore.GetComponent<Collider>());
            stubCore.transform.SetParent(_steeringWheelSpin, false);
            stubCore.transform.localPosition = new Vector3(0f, 0f, 0.044f);
            stubCore.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            stubCore.transform.localScale = new Vector3(0.044f, 0.010f, 0.044f);
            stubCore.GetComponent<MeshRenderer>().sharedMaterial = darkHoleMat;

            // 5. Sculpted gripping hands with 4 curved fingers + opposable thumb wrapping the mahogany rim at 9 & 3!
            HideOriginalFlatHands();
            Material skinMat = CreatePropMaterial(
                "Mustang_GripSkin_Mat",
                new Color(0.75f, 0.54f, 0.41f, 1f),
                metallic: 0.0f,
                smoothness: 0.18f);
            Material knuckleShadeMat = CreatePropMaterial(
                "Mustang_GripFingerShade_Mat",
                new Color(0.66f, 0.46f, 0.34f, 1f),
                metallic: 0.0f,
                smoothness: 0.16f);

            _wristSocketL = BuildDrivingGripHand(_steeringWheelSpin, isLeft: true, skinMat, knuckleShadeMat);
            _wristSocketR = BuildDrivingGripHand(_steeringWheelSpin, isLeft: false, skinMat, knuckleShadeMat);
        }

        private void HideOriginalFlatHands()
        {
            if (bobbleheadCharacter == null) return;
            void HideHand(Transform hand)
            {
                if (hand == null) return;
                Renderer[] rs = hand.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length; i++)
                {
                    if (rs[i] != null) rs[i].enabled = false;
                }
            }
            HideHand(bobbleheadCharacter.LeftHand);
            HideHand(bobbleheadCharacter.RightHand);
        }

        /// <summary>
        /// Builds a sculpted hand physically gripping the vertical mahogany wood rim at 9 o'clock (-X)
        /// or 3 o'clock (+X): palm behind/outside the rim, 4 distinct curved fingers wrapping over
        /// the FRONT (+Z) of the rim, an opposable thumb hooking over the top/inner side, and a
        /// WristSocket child transform used by 2-bone analytical arm IK so cuffs lock flush.
        /// </summary>
        private Transform BuildDrivingGripHand(Transform wheelSpin, bool isLeft, Material skinMat, Material fingerShadeMat)
        {
            float sign = isLeft ? -1f : 1f;
            string sfx = isLeft ? "L" : "R";

            var handRoot = new GameObject($"DrivingGripHand_{sfx}");
            handRoot.transform.SetParent(wheelSpin, false);
            handRoot.transform.localPosition = new Vector3(sign * WheelMajorRadius, 0.008f, 0f);
            handRoot.transform.localRotation = Quaternion.identity;

            // 1. Palm & metacarpal pad hugging the back (-Z) and outer flank (sign * +X) of the wood rim
            var palm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            palm.name = $"GripPalm_{sfx}";
            DestroyImmediate(palm.GetComponent<Collider>());
            palm.transform.SetParent(handRoot.transform, false);
            palm.transform.localPosition = new Vector3(sign * 0.022f, -0.006f, -0.030f);
            palm.transform.localRotation = Quaternion.Euler(14f, 0f, -sign * 8f);
            palm.transform.localScale = new Vector3(0.044f, 0.056f, 0.048f);
            palm.GetComponent<MeshRenderer>().sharedMaterial = skinMat;

            // Knuckle bridge connecting outer flank smoothly into the 4 wrapping fingers
            var knuckles = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            knuckles.name = $"GripKnuckles_{sfx}";
            DestroyImmediate(knuckles.GetComponent<Collider>());
            knuckles.transform.SetParent(handRoot.transform, false);
            knuckles.transform.localPosition = new Vector3(sign * 0.026f, 0.000f, 0.002f);
            knuckles.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            knuckles.transform.localScale = new Vector3(0.028f, 0.052f, 0.032f);
            knuckles.GetComponent<MeshRenderer>().sharedMaterial = fingerShadeMat;

            // 2. Four distinct curved fingers wrapping firmly from outer knuckle -> FRONT (+Z) -> inner rim (-sign * X)
            float r = WheelTubeRadius; // 0.0175m
            float[] fingerYs = { 0.034f, 0.0115f, -0.0115f, -0.034f };
            float[] fingerRad = { 0.0108f, 0.0114f, 0.0108f, 0.0094f };
            for (int f = 0; f < 4; f++)
            {
                float fy = fingerYs[f];
                float fr = fingerRad[f];
                float gripR = r + fr * 0.72f;
                Vector3[] path =
                {
                    new Vector3(sign * 0.028f, fy, -0.018f),                         // knuckle base (outer-rear)
                    new Vector3(sign * (gripR + 0.006f), fy,  0.006f),               // outer wrap
                    new Vector3(sign * (gripR * 0.55f),  fy,  gripR + 0.005f),       // front-outer over wood
                    new Vector3(0f,                      fy,  gripR + 0.006f),       // front center gripping rim
                    new Vector3(-sign * (gripR * 0.85f), fy,  gripR * 0.60f),        // front-inner corner
                    new Vector3(-sign * (gripR + 0.002f), fy, -0.004f)               // fingertip curling inside
                };
                Mesh fMesh = BobbleheadGeometry.CreateTubeAlongPath(path, fr, 10);
                _propMeshes.Add(fMesh);
                AttachMesh($"GripFinger_{sfx}_{f}", handRoot.transform, fMesh,
                    (f % 2 == 1) ? skinMat : fingerShadeMat, Vector3.zero, Vector3.zero, castShadows: false);

                // Rounded fingertip cap
                var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                tip.name = $"GripFingerTip_{sfx}_{f}";
                DestroyImmediate(tip.GetComponent<Collider>());
                tip.transform.SetParent(handRoot.transform, false);
                tip.transform.localPosition = path[path.Length - 1];
                tip.transform.localScale = Vector3.one * (fr * 2.0f);
                tip.GetComponent<MeshRenderer>().sharedMaterial = skinMat;
            }

            // 3. Opposable thumb wrapping up & over the inner top edge of the wood rim (classic 9-and-3 thumb rest!)
            float tr = 0.0120f;
            Vector3[] thumbPath =
            {
                new Vector3(sign * 0.006f, -0.006f, -0.036f),
                new Vector3(-sign * 0.014f, 0.022f, -0.028f),
                new Vector3(-sign * 0.028f, 0.044f, -0.010f),
                new Vector3(-sign * 0.024f, 0.054f,  0.010f),
                new Vector3(-sign * 0.008f, 0.052f,  0.022f)
            };
            Mesh thumbMesh = BobbleheadGeometry.CreateTubeAlongPath(thumbPath, tr, 10);
            _propMeshes.Add(thumbMesh);
            AttachMesh($"GripThumb_{sfx}", handRoot.transform, thumbMesh, skinMat, Vector3.zero, Vector3.zero, castShadows: false);

            var tTip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tTip.name = $"GripThumbTip_{sfx}";
            DestroyImmediate(tTip.GetComponent<Collider>());
            tTip.transform.SetParent(handRoot.transform, false);
            tTip.transform.localPosition = thumbPath[thumbPath.Length - 1];
            tTip.transform.localScale = Vector3.one * (tr * 2.0f);
            tTip.GetComponent<MeshRenderer>().sharedMaterial = skinMat;

            // 4. Wrist socket recessed slightly into palm so sleeve cuff meets wrist cleanly with zero air gap
            var wrist = new GameObject($"WristSocket_{sfx}");
            wrist.transform.SetParent(handRoot.transform, false);
            wrist.transform.localPosition = new Vector3(sign * 0.020f, -0.016f, -0.036f);
            return wrist.transform;
        }

        private void BuildOpenShirtAndGrimeOverlay(Transform torso)
        {
            Texture2D shirtTex = GenerateOpenShirtTexture();
            Material mat = CreateTransparentPropMaterial("ElGueroMustang_ShirtOverlay_Mat", shirtTex, 0.0f, 0.08f);

            GameObject go = new GameObject("ElGueroMustang_OpenShirtOverlay");
            go.transform.SetParent(torso, false);
            go.transform.localPosition = Vector3.zero;

            // Uses exact BobbleheadCharacter masculine torso surface contour + 0.005m offset (zero air gap!)
            Mesh mesh = CreateCurvedChestPatch(0.240f, 0.185f, 0.165f, -0.155f, 16, 12);
            _propMeshes.Add(mesh);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void BuildFaceDustOverlay(Transform head)
        {
            Texture2D dustTex = GenerateFaceDustTexture();
            Material mat = CreateTransparentPropMaterial("ElGueroMustang_FaceDust_Mat", dustTex, 0.0f, 0.05f);

            GameObject go = new GameObject("ElGueroMustang_FaceDustOverlay");
            go.transform.SetParent(head, false);
            go.transform.localPosition = new Vector3(0f, -0.025f, 0.312f);

            var mf = go.AddComponent<MeshFilter>();
            Mesh quad = new Mesh { name = "FaceDust_Patch" };
            quad.vertices = new[]
            {
                new Vector3(-0.22f, -0.14f, -0.032f),
                new Vector3( 0.22f, -0.14f, -0.032f),
                new Vector3( 0.22f,  0.16f, -0.022f),
                new Vector3(-0.22f,  0.16f, -0.022f)
            };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.RecalculateNormals();
            _propMeshes.Add(quad);
            mf.sharedMesh = quad;

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // -------------------------------------------------------------------
        // PROCEDURAL MESH & TEXTURE HELPERS
        // -------------------------------------------------------------------

        private static Mesh CreateTorusXY(float majorR, float minorR, int majSegs, int minSegs)
        {
            var verts = new List<Vector3>((majSegs + 1) * (minSegs + 1));
            var uvs = new List<Vector2>((majSegs + 1) * (minSegs + 1));
            var tris = new List<int>(majSegs * minSegs * 6);

            for (int i = 0; i <= majSegs; i++)
            {
                float u = (float)i / majSegs;
                float theta = u * Mathf.PI * 2f;
                float ct = Mathf.Cos(theta), st = Mathf.Sin(theta);
                for (int j = 0; j <= minSegs; j++)
                {
                    float v = (float)j / minSegs;
                    float phi = v * Mathf.PI * 2f;
                    float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
                    float r = majorR + minorR * cp;
                    verts.Add(new Vector3(r * ct, r * st, minorR * sp));
                    uvs.Add(new Vector2(u, v));
                }
            }
            int stride = minSegs + 1;
            for (int i = 0; i < majSegs; i++)
            {
                for (int j = 0; j < minSegs; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + (j + 1);
                    int d = i * stride + (j + 1);
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            }
            var m = new Mesh { name = "TorusXY" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh CreateTaperedSpokePlate(float r0, float r1, float w0, float w1, float thickness)
        {
            float hz = thickness * 0.5f;
            float hw0 = w0 * 0.5f, hw1 = w1 * 0.5f;
            Vector3[] v =
            {
                new Vector3(r0, -hw0, -hz), new Vector3(r1, -hw1, -hz),
                new Vector3(r1,  hw1, -hz), new Vector3(r0,  hw0, -hz),
                new Vector3(r0, -hw0,  hz), new Vector3(r1, -hw1,  hz),
                new Vector3(r1,  hw1,  hz), new Vector3(r0,  hw0,  hz)
            };
            int[] t =
            {
                0, 2, 1, 0, 3, 2, // front (-Z)
                4, 5, 6, 4, 6, 7, // back (+Z)
                3, 6, 2, 3, 7, 6, // top
                0, 1, 5, 0, 5, 4, // bottom
                0, 4, 7, 0, 7, 3, // inner
                1, 2, 6, 1, 6, 5  // outer
            };
            var m = new Mesh { name = "SpokePlate" };
            m.vertices = v;
            m.triangles = t;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh CreateCurvedChestPatch(float torsoRadTop, float torsoRadBot, float yTop, float yBot, int segX, int segY)
        {
            // Exact match to BobbleheadCharacter.SampleTorsoFrontZ (+0.005m proud) so chest tee hugs torso flush!
            float rxTop = torsoRadTop * 1.08f;
            float rzTop = torsoRadTop * 0.76f;
            float rxBot = torsoRadBot;
            float rzBot = torsoRadBot * 0.82f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            const float maxX = 0.155f;

            for (int iy = 0; iy <= segY; iy++)
            {
                float v = (float)iy / segY;
                float y = Mathf.Lerp(yBot, yTop, v);
                float t = Mathf.Clamp01((y + 0.17f) / 0.34f);
                float profileT = t < 0.86f
                    ? Mathf.Pow(t / 0.86f, 0.85f)
                    : Mathf.Lerp(1.0f, 0.74f, (t - 0.86f) / 0.14f);
                float rx = Mathf.Lerp(rxBot, rxTop, profileT);
                float rz = Mathf.Lerp(rzBot, rzTop, profileT);
                if (t > 0.28f && t < 0.88f)
                {
                    float chestBulge = Mathf.Sin((t - 0.28f) / 0.60f * Mathf.PI) * 0.020f;
                    rz += chestBulge;
                    rx += chestBulge * 0.55f;
                }

                for (int ix = 0; ix <= segX; ix++)
                {
                    float u = (float)ix / segX;
                    float x = Mathf.Lerp(-maxX, maxX, u);
                    float sinP = Mathf.Clamp(x / Mathf.Max(0.05f, rx), -0.92f, 0.92f);
                    float cosP = Mathf.Sqrt(Mathf.Max(0.02f, 1f - sinP * sinP));
                    float frontSeam = (cosP > 0.92f && t < 0.88f) ? 0.004f * ((cosP - 0.92f) / 0.08f) : 0f;
                    float z = cosP * rz + frontSeam + 0.0055f;
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }
            int stride = segX + 1;
            for (int iy = 0; iy < segY; iy++)
            {
                for (int ix = 0; ix < segX; ix++)
                {
                    int a = iy * stride + ix;
                    int b = a + 1;
                    int c = a + stride + 1;
                    int d = a + stride;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                }
            }
            var m = new Mesh { name = "CurvedChestPatch" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private Texture2D GenerateMustangEmblemTexture()
        {
            const int sz = 128;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            Color[] px = new Color[sz * sz];
            Color bg = new Color(0.05f, 0.05f, 0.06f, 1f);
            Color silver = new Color(0.86f, 0.88f, 0.92f, 1f);
            Color triRed = new Color(0.76f, 0.14f, 0.12f, 1f);
            Color triBlue = new Color(0.12f, 0.28f, 0.68f, 1f);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x / (float)(sz - 1)) * 2f - 1f;
                    float ny = (y / (float)(sz - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    Color c = r > 0.98f ? Color.clear : bg;
                    if (r >= 0.84f && r <= 0.96f) c = silver;
                    // Classic tri-bar vertical stripes
                    if (Mathf.Abs(ny) < 0.56f && Mathf.Abs(nx) < 0.28f)
                    {
                        if (nx < -0.09f) c = triRed;
                        else if (nx > 0.09f) c = triBlue;
                        else c = silver;
                    }
                    // Running horse silhouette bar
                    if (Mathf.Abs(ny - 0.04f) < 0.14f && Mathf.Abs(nx) < 0.58f && (Mathf.Abs(ny - 0.06f) < 0.09f || (nx > 0.2f && ny > 0.02f)))
                    {
                        c = silver;
                    }
                    px[y * sz + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            _propTextures.Add(tex);
            return tex;
        }

        private Texture2D GenerateOpenShirtTexture()
        {
            const int w = 256, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            Color[] px = new Color[w * h];
            Color teeBase = new Color(0.62f, 0.57f, 0.50f, 0.96f);
            Color grime = new Color(0.32f, 0.26f, 0.20f, 0.60f);
            Color shirtEdge = new Color(0.14f, 0.15f, 0.13f, 0.94f);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float cx = Mathf.Abs(u - 0.5f);
                    // Open V-front widening slightly toward the waist showing dusty tee underneath
                    float openingHalf = Mathf.Lerp(0.14f, 0.24f, 1f - v);
                    Color c = Color.clear;
                    if (cx < openingHalf)
                    {
                        float noise = Mathf.PerlinNoise(u * 12f + 3.1f, v * 12f + 1.7f);
                        c = Color.Lerp(teeBase, grime, Mathf.Clamp01((noise - 0.42f) * 1.4f));
                    }
                    else if (cx < openingHalf + 0.045f)
                    {
                        // Subtle dark open-shirt placket hem
                        c = shirtEdge;
                    }
                    else
                    {
                        // Subtle dust smudges across outer dark shirt
                        float dust = Mathf.PerlinNoise(u * 9f + 7.4f, v * 9f + 4.2f);
                        if (dust > 0.62f)
                            c = new Color(0.45f, 0.39f, 0.32f, (dust - 0.62f) * 0.95f);
                    }
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            _propTextures.Add(tex);
            return tex;
        }

        private Texture2D GenerateFaceDustTexture()
        {
            const int w = 128, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float dx = (u - 0.5f) * 2f;
                    float dy = (v - 0.5f) * 2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float n = Mathf.PerlinNoise(u * 9f + 2.3f, v * 9f + 5.7f);
                    float cheekMask = Mathf.Exp(-Mathf.Pow((Mathf.Abs(dx) - 0.46f) * 3.0f, 2f) - Mathf.Pow((dy + 0.08f) * 2.8f, 2f));
                    float alpha = Mathf.Clamp01((n - 0.45f) * 0.55f * cheekMask * (1f - Mathf.Clamp01(r - 0.6f)));
                    px[y * w + x] = new Color(0.36f, 0.27f, 0.20f, alpha * 0.42f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            _propTextures.Add(tex);
            return tex;
        }

        private void AttachMesh(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Vector3 localRot, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private Material CreatePropMaterial(string name, Color color, float metallic, float smoothness, Texture2D tex = null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(sh) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            _propMaterials.Add(mat);
            return mat;
        }

        private Material CreateTransparentPropMaterial(string name, Texture2D tex, float metallic, float smoothness)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(sh) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _propMaterials.Add(mat);
            return mat;
        }

        // -------------------------------------------------------------------
        // POLLING & AUTHORITATIVE SYNC + DECOUPLED LOCAL FALLBACK
        // -------------------------------------------------------------------

        private IEnumerator PollStateRoutine()
        {
            yield return null;
            while (enabled)
            {
                double nowMono = NpcAuthorityClockCoordinator.GetMonotonicRuntimeSeconds();
                if (!_hasPollStartedMonotonicSec)
                {
                    _pollStartedMonotonicSec = nowMono;
                    _hasPollStartedMonotonicSec = true;
                }

                if (_isRequestInFlight && (nowMono - _requestStartedMonotonicSec) >= RequestInFlightTimeoutSeconds)
                {
                    _requestGeneration++;
                    _isRequestInFlight = false;
                }

                double pollCadence = Mathf.Max(0.5f, pollIntervalSeconds);
                if (!_isRequestInFlight &&
                    (!_hasLastPollAttemptMonotonicSec || (nowMono - _lastPollAttemptMonotonicSec) >= pollCadence))
                {
                    if (apiClient == null) apiClient = FindAnyObjectByType<ApiClient>();
                    if (apiClient != null)
                    {
                        _isRequestInFlight = true;
                        _requestStartedMonotonicSec = nowMono;
                        _hasLastPollAttemptMonotonicSec = true;
                        _lastPollAttemptMonotonicSec = nowMono;
                        int reqGen = ++_requestGeneration;

                        apiClient.GetElGueroMustangState(
                            "player-1",
                            res =>
                            {
                                if (reqGen != _requestGeneration) return;
                                _isRequestInFlight = false;
                                if (res != null && res.success && res.state != null)
                                {
                                    ApplyAuthoritativeState(res.state, forceResync: !_hasInitialSync, NpcSnapshotAuthority.WorldCore);
                                }
                            },
                            err =>
                            {
                                if (reqGen != _requestGeneration) return;
                                _isRequestInFlight = false;
                                Debug.LogWarning($"[ElGueroMustang] Poll error: {err}");
                            });
                    }
                }

                bool worldCoreAvailable = _clockCoordinator.IsWorldCoreAvailable(nowMono, WorldCoreUnavailableThresholdSeconds);
                if (!worldCoreAvailable && (nowMono - _pollStartedMonotonicSec) >= WorldCoreUnavailableThresholdSeconds)
                {
                    if (!_hasLastFallbackUpdateMonotonicSec || (nowMono - _lastFallbackUpdateMonotonicSec) >= 0.50)
                    {
                        _hasLastFallbackUpdateMonotonicSec = true;
                        _lastFallbackUpdateMonotonicSec = nowMono;
                        ApplyDeterministicLocalFallback(DateTime.UtcNow, !_hasInitialSync);
                    }
                }

                yield return new WaitForSeconds(0.20f);
            }
        }

        public void ApplyAuthoritativeState(ElGueroMustangWorldStateDto dto, bool forceResync, NpcSnapshotAuthority authority)
        {
            if (dto == null) return;

            SnapshotAcceptResult clockRes = _clockCoordinator.EvaluateAndAccept(
                authority,
                dto.evaluatedAt,
                forceResync,
                requireTimestamp: false);
            if (clockRes == SnapshotAcceptResult.RejectedStaleTimestamp ||
                clockRes == SnapshotAcceptResult.RejectedInvalidTimestamp ||
                clockRes == SnapshotAcceptResult.RejectedMissingTimestamp)
            {
                return;
            }
            double nowMono = NpcAuthorityClockCoordinator.GetMonotonicRuntimeSeconds();
            if (authority == NpcSnapshotAuthority.WorldCore &&
                NpcAuthorityClockCoordinator.IsValidServerAvailabilityResponse(clockRes))
            {
                _clockCoordinator.RecordWorldCoreAvailability(clockRes, nowMono);
            }
            if (clockRes == SnapshotAcceptResult.DuplicateTimestamp) return;

            bool wasPresent = _isPresent;
            _presencePhase = string.IsNullOrEmpty(dto.presencePhase) ? "off_stage" : dto.presencePhase;
            _isPresent = dto.isPresentInCorridor;
            _engineSoundState = dto.engineSoundState ?? "off";
            _targetSteeringAngleDeg = dto.steeringAngleDegrees;
            _movementState = string.IsNullOrEmpty(dto.movementState) ? "stationary" : dto.movementState;
            _currentSpeedMps = dto.currentSpeedMps;
            _maxCatchUpSpeedMps = NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(
                _currentSpeedMps > 0.05f ? _currentSpeedMps : WalkSpeedMps,
                dto.maxCatchUpSpeedMps);
            _currentWaypointId = dto.currentWaypointId ?? "";
            _destinationWaypointId = dto.destinationWaypointId ?? "";
            _activeRouteId = dto.activeRouteId ?? "";
            _secondsSinceSnapshot = 0f;

            if (dto.position != null)
                _targetPosition = new Vector3(dto.position.x, 0.00f, dto.position.z);
            if (dto.forwardHeading != null)
            {
                Vector3 h = new Vector3(dto.forwardHeading.x, 0f, dto.forwardHeading.z);
                if (h.sqrMagnitude > 0.0001f) _targetHeading = h.normalized;
            }
            _activeSegmentEnd = dto.activeSegmentEndPosition != null
                ? new Vector3(dto.activeSegmentEndPosition.x, 0.00f, dto.activeSegmentEndPosition.z)
                : _targetPosition;

            if (!_hasInitialSync || forceResync || (!wasPresent && _isPresent))
            {
                Vector3 snapped = _targetPosition;
                snapped.y = ResolveStreetOnlyGroundedY(snapped);
                transform.position = snapped;
                if (_targetHeading.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(_targetHeading, Vector3.up);
                _lastFramePosition = snapped;
                _hasInitialSync = true;
            }

            SetPresenceVisible(_isPresent);
            SyncInteractionPointMetadata();
        }

        public void ApplyDeterministicSecondsOfDay(double secondsOfDay, bool forceResync = true)
        {
            ElGueroMustangWorldStateDto dto = EvaluateLocalFallbackFromSecondsOfDay(
                secondsOfDay,
                DateTime.UtcNow.ToString("o"));
            ApplyAuthoritativeState(dto, forceResync, NpcSnapshotAuthority.LocalFallback);
        }

        public static ElGueroMustangWorldStateDto EvaluateLocalFallback(DateTime utcNow)
        {
            DateTime local = utcNow.AddHours(-7); // America/Ciudad_Juarez fallback offset
            TimeZoneInfo tz = ResolveJuarezTimeZone();
            if (tz != null)
            {
                try { local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), tz); }
                catch { }
            }
            double secOfDay = local.Hour * 3600.0 + local.Minute * 60.0 + local.Second + local.Millisecond / 1000.0;
            return EvaluateLocalFallbackFromSecondsOfDay(secOfDay, utcNow.ToString("o"));
        }

        public static ElGueroMustangWorldStateDto EvaluateLocalFallbackFromSecondsOfDay(double secOfDay, string evaluatedAtIso)
        {
            const double entrySec = 10.0 * 3600.0;
            double elapsed = secOfDay - entrySec;

            float d1 = PolylineLength(JuarezWaypoints) / WalkSpeedMps;
            float d2 = PolylineLength(GardeniasWaypoints) / WalkSpeedMps;
            float d3 = PolylineLength(MariscalWaypoints) / WalkSpeedMps;

            var dto = new ElGueroMustangWorldStateDto
            {
                npcId = ElGueroMustangRuntimeSpawner.CharacterId,
                canonicalName = "El Güero Mustang",
                interactionTemporarilyDisabled = !ElGueroMustangRuntimeSpawner.EnablePlayerInteraction,
                canInteract = false,
                maxCatchUpSpeedMps = MaxCatchUpSpeedMps,
                evaluatedAt = evaluatedAtIso,
                timeZone = "America/Ciudad_Juarez"
            };

            if (elapsed < 0.0 || elapsed >= (d1 + d2 + d3))
            {
                dto.presencePhase = "off_stage";
                dto.isPresentInCorridor = false;
                dto.engineSoundState = "off";
                dto.steeringAngleDegrees = 0f;
                dto.movementState = "stationary";
                dto.currentSpeedMps = 0f;
                dto.position = ToDto(JuarezEntryPosition);
                dto.forwardHeading = new HeadingDto { x = 0f, z = 1f };
                dto.activeSegmentEndPosition = ToDto(JuarezEntryPosition);
                return dto;
            }

            if (elapsed < d1)
            {
                SamplePolyline(JuarezWaypoints, elapsed / d1, out Vector3 p, out Vector3 h, out Vector3 e, out _);
                dto.presencePhase = "juarez_northbound_street";
                dto.isPresentInCorridor = true;
                dto.engineSoundState = "cruising";
                dto.steeringAngleDegrees = 0f;
                dto.movementState = "moving";
                dto.currentSpeedMps = WalkSpeedMps;
                dto.activeRouteId = "route_mustang_juarez_north";
                dto.position = ToDto(p);
                dto.forwardHeading = new HeadingDto { x = h.x, z = h.z };
                dto.activeSegmentEndPosition = ToDto(e);
                return dto;
            }

            if (elapsed < d1 + d2)
            {
                SamplePolyline(GardeniasWaypoints, (elapsed - d1) / d2, out Vector3 p, out Vector3 h, out Vector3 e, out int legIdx);
                bool cornering = legIdx <= 4;
                dto.presencePhase = "gardenias_left_turn_and_westbound";
                dto.isPresentInCorridor = true;
                dto.engineSoundState = cornering ? "cornering" : "cruising";
                dto.steeringAngleDegrees = cornering ? -30f : 0f;
                dto.movementState = "moving";
                dto.currentSpeedMps = WalkSpeedMps;
                dto.activeRouteId = "route_mustang_gardenias_west";
                dto.position = ToDto(p);
                dto.forwardHeading = new HeadingDto { x = h.x, z = h.z };
                dto.activeSegmentEndPosition = ToDto(e);
                return dto;
            }

            SamplePolyline(MariscalWaypoints, (elapsed - d1 - d2) / d3, out Vector3 mp, out Vector3 mh, out Vector3 me, out int mLeg);
            bool mCorner = mLeg <= 4;
            dto.presencePhase = "mariscal_left_turn_and_southbound";
            dto.isPresentInCorridor = true;
            dto.engineSoundState = mCorner ? "cornering" : "cruising";
            dto.steeringAngleDegrees = mCorner ? -30f : 0f;
            dto.movementState = "moving";
            dto.currentSpeedMps = WalkSpeedMps;
            dto.activeRouteId = "route_mustang_mariscal_south";
            dto.position = ToDto(mp);
            dto.forwardHeading = new HeadingDto { x = mh.x, z = mh.z };
            dto.activeSegmentEndPosition = ToDto(me);
            return dto;
        }

        private void ApplyDeterministicLocalFallback(DateTime utcNow, bool forceResync)
        {
            ApplyAuthoritativeState(EvaluateLocalFallback(utcNow), forceResync, NpcSnapshotAuthority.LocalFallback);
        }

        /// <summary>
        /// Keeps El Güero Mustang strictly on street asphalt (Y ≈ 0.00 m), never climbing sidewalks (Y >= 0.16 m).
        /// </summary>
        private static float ResolveStreetOnlyGroundedY(Vector3 pos)
        {
            float y = NpcGroundingUtility.ResolveGroundedSurfaceY(new Vector3(pos.x, 0.02f, pos.z));
            if (y > 0.14f) return 0.00f;
            return Mathf.Clamp(y, -0.04f, 0.06f);
        }

        private void Update()
        {
            if (!_isPresent) return;

            float dt = Time.deltaTime;
            _secondsSinceSnapshot += dt;

            if (_movementState == "moving" && !_isDialogueOpen)
            {
                float leadDist = _currentSpeedMps * Mathf.Clamp(_secondsSinceSnapshot, 0f, 1.0f);
                Vector3 goal = Vector3.MoveTowards(_targetPosition, _activeSegmentEnd, leadDist);
                goal.y = ResolveStreetOnlyGroundedY(goal);

                float distXZ = Vector2.Distance(
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(goal.x, goal.z));
                float stepSpeed = NpcLocomotionRecoveryPolicy.ComputeBoundedStepSpeed(
                    _currentSpeedMps > 0.05f ? _currentSpeedMps : WalkSpeedMps,
                    distXZ,
                    _maxCatchUpSpeedMps);

                Vector3 nextPos = Vector3.MoveTowards(transform.position, goal, stepSpeed * dt);
                nextPos.y = ResolveStreetOnlyGroundedY(nextPos);
                transform.position = nextPos;

                if (_targetHeading.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(_targetHeading, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 6.5f * dt);
                }
            }

            if (dt > 0.0001f)
            {
                float dx = transform.position.x - _lastFramePosition.x;
                float dz = transform.position.z - _lastFramePosition.z;
                _visualSpeedMps = Mathf.Sqrt(dx * dx + dz * dz) / dt;
            }
            _lastFramePosition = transform.position;

            // Smooth steering wheel angle with subtle real-world micro-corrections while cruising straight
            float microSway = Mathf.Sin(Time.unscaledTime * 2.1f) * 4.5f;
            float desiredSteer = _targetSteeringAngleDeg + microSway;
            _smoothedSteeringAngleDeg = Mathf.Lerp(_smoothedSteeringAngleDeg, desiredSteer, Mathf.Clamp01(5.5f * dt));

            SyncInteractionPointMetadata();
            if (animationController != null && interactionPoint != null)
            {
                animationController.SyncPresentationInputs(
                    _movementState,
                    interactionPoint.interactionAvailability,
                    interactionPoint.interactionMode,
                    interactionPoint.activityState,
                    _currentWaypointId,
                    false,
                    _visualSpeedMps,
                    "community_player_proxy");
            }
        }

        private void LateUpdate()
        {
            if (!_isPresent || bobbleheadCharacter == null) return;
            ApplyDrivingPoseImmediate();
        }

        /// <summary>Rotates the Mustang wheel and locks both forearms/cuffs flush onto the 9-and-3 grip hands via 2-bone analytical IK.</summary>
        public void ApplyDrivingPoseImmediate()
        {
            if (bobbleheadCharacter == null) return;

            if (_steeringWheelSpin != null)
            {
                _steeringWheelSpin.localRotation = Quaternion.Euler(0f, 0f, -_smoothedSteeringAngleDeg);
            }

            Transform torso = bobbleheadCharacter.Torso;
            if (torso == null) return;

            // Ensure original flat hands stay hidden (in case BobbleheadCharacter re-enabled renderers)
            HideOriginalFlatHands();

            // Cache exact physical limb lengths once so zero drift accumulates
            if (_armLenUpper < 0.05f && bobbleheadCharacter.LeftArmRoot != null && bobbleheadCharacter.LeftForearm != null)
            {
                _armLenUpper = Mathf.Max(0.14f, Vector3.Distance(bobbleheadCharacter.LeftArmRoot.position, bobbleheadCharacter.LeftForearm.position));
            }
            if (_armLenForearm < 0.05f && bobbleheadCharacter.LeftForearm != null && bobbleheadCharacter.LeftHand != null)
            {
                _armLenForearm = Mathf.Max(0.12f, Vector3.Distance(bobbleheadCharacter.LeftForearm.position, bobbleheadCharacter.LeftHand.position));
            }

            SolveTwoBoneArmIK(bobbleheadCharacter.LeftArmRoot, bobbleheadCharacter.LeftForearm, _wristSocketL,
                torso.TransformDirection(new Vector3(-0.85f, -0.65f, -0.25f)), torso.forward);
            SolveTwoBoneArmIK(bobbleheadCharacter.RightArmRoot, bobbleheadCharacter.RightForearm, _wristSocketR,
                torso.TransformDirection(new Vector3( 0.85f, -0.65f, -0.25f)), torso.forward);
        }

        private void SolveTwoBoneArmIK(Transform armRoot, Transform forearm, Transform targetWrist, Vector3 poleDir, Vector3 torsoFwd)
        {
            if (armRoot == null || forearm == null || targetWrist == null) return;

            float l1 = _armLenUpper > 0.05f ? _armLenUpper : 0.19f;
            float l2 = _armLenForearm > 0.05f ? _armLenForearm : 0.12f;

            Vector3 shoulder = armRoot.position;
            Vector3 target = targetWrist.position;
            Vector3 toTarget = target - shoulder;
            float dist = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(l1 - l2) + 0.01f, l1 + l2 - 0.005f);
            Vector3 dir = toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : torsoFwd;

            // Law of cosines for exact elbow bend angle
            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));

            // Orthonormal bend axis projected along elbow pole vector
            Vector3 bendDir = (poleDir - Vector3.Dot(poleDir, dir) * dir);
            if (bendDir.sqrMagnitude < 1e-6f) bendDir = Vector3.down;
            bendDir.Normalize();

            Vector3 elbow = shoulder + dir * (l1 * cosA) + bendDir * (l1 * sinA);

            // Point armRoot -Y exactly from shoulder -> elbow (using natural forward/outward twist)
            Vector3 upperDown = (elbow - shoulder).normalized;
            Vector3 upperFwd = Vector3.Cross(upperDown, Vector3.Cross(torsoFwd, upperDown));
            if (upperFwd.sqrMagnitude < 1e-5f) upperFwd = torsoFwd;
            armRoot.rotation = Quaternion.LookRotation(upperFwd.normalized, -upperDown);

            // Point forearm -Y exactly from elbow -> wristSocket
            Vector3 foreDown = (target - elbow).normalized;
            Vector3 foreFwd = Vector3.Cross(foreDown, Vector3.Cross(torsoFwd, foreDown));
            if (foreFwd.sqrMagnitude < 1e-5f) foreFwd = torsoFwd;
            forearm.rotation = Quaternion.LookRotation(foreFwd.normalized, -foreDown);
        }

        private void SetPresenceVisible(bool visible)
        {
            if (bodyCollider != null) bodyCollider.enabled = visible;
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].enabled = visible;
            }
            if (visible) HideOriginalFlatHands();
            if (interactionPoint != null)
            {
                interactionPoint.isHiddenUntilAuthoritativeSync = !visible;
                interactionPoint.interactionTemporarilyDisabled = !ElGueroMustangRuntimeSpawner.EnablePlayerInteraction;
                interactionPoint.canInteract = visible && ElGueroMustangRuntimeSpawner.EnablePlayerInteraction;
            }
        }

        private void SyncInteractionPointMetadata()
        {
            if (interactionPoint == null) return;
            interactionPoint.movementState = _movementState;
            interactionPoint.currentWaypointId = _currentWaypointId;
            interactionPoint.destinationWaypointId = _destinationWaypointId;
            interactionPoint.activeRouteId = _activeRouteId;
            interactionPoint.interactionTemporarilyDisabled = !ElGueroMustangRuntimeSpawner.EnablePlayerInteraction;
            interactionPoint.canInteract = _isPresent && ElGueroMustangRuntimeSpawner.EnablePlayerInteraction;
            interactionPoint.activityState = _isPresent ? "available_in_transit" : "off_duty";
            interactionPoint.interactionAvailability = interactionPoint.activityState;
        }

        private static float PolylineLength(Vector3[] pts)
        {
            float sum = 0f;
            for (int i = 0; i < pts.Length - 1; i++)
                sum += Vector2.Distance(new Vector2(pts[i].x, pts[i].z), new Vector2(pts[i + 1].x, pts[i + 1].z));
            return sum;
        }

        private static void SamplePolyline(Vector3[] pts, double progress01, out Vector3 pos, out Vector3 heading, out Vector3 segEnd, out int legIdx)
        {
            float total = PolylineLength(pts);
            float target = Mathf.Clamp01((float)progress01) * total;
            float acc = 0f;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                float len = Vector2.Distance(new Vector2(pts[i].x, pts[i].z), new Vector2(pts[i + 1].x, pts[i + 1].z));
                if (target <= acc + len || i == pts.Length - 2)
                {
                    float t = len > 0.0001f ? Mathf.Clamp01((target - acc) / len) : 0f;
                    pos = Vector3.Lerp(pts[i], pts[i + 1], t);
                    Vector3 d = pts[i + 1] - pts[i];
                    d.y = 0f;
                    heading = d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
                    segEnd = pts[i + 1];
                    legIdx = i;
                    return;
                }
                acc += len;
            }
            pos = pts[pts.Length - 1];
            heading = Vector3.back;
            segEnd = pos;
            legIdx = pts.Length - 2;
        }

        private static Vector3Dto ToDto(Vector3 v) => new Vector3Dto { x = v.x, y = v.y, z = v.z };

        private static TimeZoneInfo ResolveJuarezTimeZone()
        {
            string[] ids = { "Mountain Standard Time (Mexico)", "America/Ciudad_Juarez", "US Mountain Standard Time" };
            for (int i = 0; i < ids.Length; i++)
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(ids[i]); } catch { }
            }
            return null;
        }
    }
}
