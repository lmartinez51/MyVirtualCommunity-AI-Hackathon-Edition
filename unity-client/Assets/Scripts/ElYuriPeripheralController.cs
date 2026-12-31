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
    /// Runtime spawner that instantiates "El Yuri" (`NPC_ElYuri`) cleanly into
    /// BorderCorridorScene without modifying BorderCorridorScene.unity on disk.
    /// </summary>
    public static class ElYuriRuntimeSpawner
    {
        public const string CharacterId = "el-yuri";
        public const string ObjectName = "NPC_ElYuri";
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
                profileId = "presentation:el-yuri-vendor",
                archetypeCategory = "community_artisan",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.54f,
                cadenceScale = 0.96f,
                maxHipSwingDegrees = 23f,
                maxKneeFlexionDegrees = 26f,
                heelStrikePitchDegrees = -11f,
                toeOffPitchDegrees = 17f,
                swingFootClearanceDegrees = -8f,
                maxArmSwingDegrees = 17f,
                elbowFlexionDegrees = 14f,
                pelvisBobMeters = 0.013f,
                pelvisSwayMeters = 0.009f,
                pelvisYawDegrees = 3.2f,
                pelvisRollDegrees = 2.4f,
                torsoForwardLeanDegrees = 2.0f,
                torsoCounterTwistDegrees = 2.6f,
                headStabilizationFactor = 0.72f,
                turnAnticipationYawDegrees = 6.0f,
                turnAnticipationBankDegrees = 2.0f,
                startBlendRate = 8.5f,
                stopBlendRate = 10.5f,
                speedSmoothingRate = 13.5f
            });
        }

        public static ElYuriPeripheralController EnsureSpawned(bool forceEvenOutsideBorderScene = false)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!forceEvenOutsideBorderScene && !IsBorderCorridorScene(activeScene))
            {
                return null;
            }

            EnsureLocomotionProfileRegistered();

            ElYuriPeripheralController existing = UnityEngine.Object.FindFirstObjectByType<ElYuriPeripheralController>();
            if (existing != null)
            {
                return existing;
            }

            GameObject root = new GameObject(ObjectName);
            root.transform.position = ElYuriPeripheralController.EastSouthEntryPosition;
            root.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.85f, 0f);
            capsule.radius = 0.28f;
            capsule.height = 1.70f;

            BobbleheadCharacter bobble = root.AddComponent<BobbleheadCharacter>();
            bobble.Initialize(BobbleheadConfig.CreateElYuriConfig());

            InteractionPoint point = root.AddComponent<InteractionPoint>();
            point.category = InteractionCategory.PeripheralResident;
            point.characterId = CharacterId;
            point.characterName = "El Yuri";
            point.characterRole = "Vendedor de Algodones · Ícono de Av. Juárez";
            point.avatar = "[Yuri]";
            point.actorArchetype = "community_player_proxy";
            point.hasEmploymentSchedule = false;
            point.canEnterOffDuty = true;
            point.isWitness = false;
            point.witnessClassification = "none";
            point.witnessId = "";
            point.landmarkId = "corridor:av-juarez-cotton-candy-route";
            point.title = "El Yuri";
            point.subtitle = "Algodones de azúcar ($30 MXN) · 12:00 PM";
            point.address = "Av. Benito Juárez (Gardenias y Azucenas)";
            point.description = "El mítico vendedor juarense de algodones de azúcar. Llega a mediodía con su melena rubia, bigote grueso y su palo repleto de algodones.";
            point.backendFeatureNotice = "AI Peripheral Vendor · Deterministic 12:00 PM Av. Juárez route with 3D shout audio.";
            point.interactionRadius = 2.60f;
            point.promptText = "Press [E] to talk to El Yuri";
            point.isHiddenUntilAuthoritativeSync = true;
            point.canInteract = false;
            point.activityState = "off_duty";
            point.interactionAvailability = "off_duty";
            point.suggestedPromptsEs = new[]
            {
                "¿A cómo traes los algodones hoy, Yuri?",
                "¿Cómo salió ese gritote de \"¿van a querer o qué?!\"?",
                "Se ve pesado andar cargando ese palo lleno de algodones, carnal.",
                "¿Cómo te ha tratado el día aquí en la Avenida Juárez?"
            };
            point.suggestedPromptsEn = new[]
            {
                "How much are your cotton candies today, Yuri?",
                "Why does everyone in Juárez know your famous shout?",
                "Looks heavy carrying all those candies on that big stick!",
                "How is the day treating you out here on Avenida Juárez?"
            };

            NpcAnimationController animCtrl = root.AddComponent<NpcAnimationController>();
            animCtrl.Bind(point, bobble, bobble.VisualRoot);

            ElYuriPeripheralController controller = root.AddComponent<ElYuriPeripheralController>();
            controller.BindComponents(point, bobble, animCtrl, capsule);
            Debug.Log($"[ElYuri] Spawned {ObjectName} in scene='{activeScene.name}' at {root.transform.position}");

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
    /// Presentation, cotton-candy pole prop, 3D street-cry audio, comic shout bubble,
    /// and deterministic 12:00 PM corridor controller for "El Yuri" (`el-yuri`).
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class ElYuriPeripheralController : MonoBehaviour
    {
        public const int CottonCandyPricePesos = 30;
        public const int MaxPoleStock = 10;
        public const string ShoutText = "¿Van a querer o qué?!";
        public const float CornerShoutDurationSeconds = 15.0f;
        public const float WalkSpeedMps = 1.04f;
        public const float MaxCatchUpSpeedMps = 1.30f; // 1.04 * 1.25

        public static readonly Vector3 EastSouthEntryPosition = new Vector3(9.65f, 0.20f, -108.00f);

        private static readonly Vector3[] EastNorthWaypoints =
        {
            new Vector3(9.65f, 0.20f, -108.00f),
            new Vector3(9.65f, 0.20f, -31.40f),
            new Vector3(9.10f, 0.20f, -10.00f),
            new Vector3(8.90f, 0.20f, 4.00f),
            new Vector3(8.80f, 0.20f, 22.60f)
        };

        private static readonly Vector3[] GardeniasCrossWaypoints =
        {
            new Vector3(8.80f, 0.20f, 22.60f),
            new Vector3(6.70f, 0.02f, 22.50f),
            new Vector3(-2.50f, 0.00f, 22.50f),
            new Vector3(-5.15f, 0.05f, 23.40f),
            new Vector3(-5.60f, 0.20f, 21.60f)
        };

        private static readonly Vector3[] WestSouthWaypoints =
        {
            new Vector3(-5.60f, 0.20f, 21.60f),
            new Vector3(-5.80f, 0.20f, 2.00f),
            new Vector3(-5.80f, 0.20f, -15.60f),
            new Vector3(-7.70f, 0.20f, -28.51f),
            new Vector3(-7.70f, 0.20f, -38.26f),
            new Vector3(-5.55f, 0.20f, -38.30f),
            new Vector3(-4.45f, 0.20f, -39.40f)
        };

        private static readonly Vector3[] SouthExitWaypoints =
        {
            new Vector3(-4.45f, 0.20f, -39.40f),
            new Vector3(-4.20f, 0.20f, -41.50f),
            new Vector3(-4.20f, 0.20f, -108.00f)
        };

        private const float ShoutBubbleDisplaySeconds = 7.5f;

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
        private bool _isShouting = false;
        private string _activeShoutText = "";
        private string _movementState = "stationary";
        private float _currentSpeedMps = 0f;
        private float _maxCatchUpSpeedMps = MaxCatchUpSpeedMps;
        private Vector3 _targetPosition = EastSouthEntryPosition;
        private Vector3 _targetHeading = Vector3.forward;
        private Vector3 _activeSegmentEnd = EastSouthEntryPosition;
        private string _currentWaypointId = "";
        private string _destinationWaypointId = "";
        private string _activeRouteId = "";
        private bool _isDialogueOpen = false;
        private bool _isSuspendedByDialogue = false;
        private float _secondsSinceSnapshot = 0f;
        private float _visualSpeedMps = 0f;
        private Vector3 _lastFramePosition;
        private bool _hasInitialSync = false;

        private int _boughtCount = 0;
        private int _remainingStock = MaxPoleStock;
        private float _phaseEnteredTime = -100f;
        private string _lastShoutPlayedPhase = "";

        private readonly List<GameObject> _cottonCandyItems = new List<GameObject>();
        private readonly List<Material> _propMaterials = new List<Material>();
        private readonly List<Texture2D> _propTextures = new List<Texture2D>();
        private readonly List<Mesh> _propMeshes = new List<Mesh>();
        private GameObject _poleRoot;
        private AudioSource _shoutAudioSource;
        private AudioClip _shoutAudioClip;
        private TimeOfDayEnvironmentController _cachedTimeOfDay;
        private FirstPersonPlayer _cachedPlayer;

        public string CurrentPresencePhase => _presencePhase;
        public bool IsPresentInCorridor => _isPresent;
        public bool IsShouting => _isShouting && _isPresent && !_isDialogueOpen;
        public bool IsShoutBubbleVisible => IsShouting && (Time.unscaledTime - _phaseEnteredTime) <= ShoutBubbleDisplaySeconds;
        public string ActiveShoutText => _activeShoutText;
        public int CottonCandiesRemaining => _remainingStock;
        public int CottonCandiesBoughtByPlayer => _boughtCount;
        public BobbleheadCharacter Character => bobbleheadCharacter;
        public NpcAnimationController AnimationController => animationController;
        /// <summary>Optional target override used by automated PlayMode tests to verify 360° dialogue look-at.</summary>
        public Transform DebugLookTargetOverride { get; set; }

        private bool TryGetPlayerLookWorldPosition(out Vector3 targetWorldPos)
        {
            if (DebugLookTargetOverride != null)
            {
                targetWorldPos = DebugLookTargetOverride.position;
                return true;
            }
            Camera cam = Camera.main;
            if (cam != null)
            {
                targetWorldPos = cam.transform.position;
                return true;
            }
            if (_cachedPlayer == null) _cachedPlayer = FindFirstObjectByType<FirstPersonPlayer>();
            if (_cachedPlayer != null)
            {
                targetWorldPos = _cachedPlayer.transform.position + Vector3.up * 1.60f;
                return true;
            }
            targetWorldPos = Vector3.zero;
            return false;
        }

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
            BuildElYuriSignatureProps();
            EnsureAudioSource();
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
            BuildElYuriSignatureProps();
            EnsureAudioSource();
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
            for (int i = 0; i < _propMaterials.Count; i++)
            {
                if (_propMaterials[i] != null) DestroyImmediate(_propMaterials[i]);
            }
            _propMaterials.Clear();
            for (int i = 0; i < _propTextures.Count; i++)
            {
                if (_propTextures[i] != null) DestroyImmediate(_propTextures[i]);
            }
            _propTextures.Clear();
            for (int i = 0; i < _propMeshes.Count; i++)
            {
                if (_propMeshes[i] != null) DestroyImmediate(_propMeshes[i]);
            }
            _propMeshes.Clear();
        }

        public void NotifyDialogueState(bool isOpen)
        {
            _isDialogueOpen = isOpen;
            if (animationController != null)
            {
                animationController.SetPlayerDialogueActive(isOpen);
            }
            if (interactionPoint != null)
            {
                interactionPoint.isWorldBubbleActive = IsShoutBubbleVisible;
            }
        }

        /// <summary>
        /// Offline-first 30-peso cotton candy purchase: immediately removes one cotton candy
        /// from the wooden pole visually while FirstPersonPlayer syncs POST /buy to World Core.
        /// </summary>
        public bool NotifyLocalCottonCandyPurchased()
        {
            if (_remainingStock <= 0) return false;
            _boughtCount++;
            _remainingStock = Mathf.Max(0, MaxPoleStock - _boughtCount);
            UpdatePoleStockVisibility();
            return true;
        }

        public void ApplyAuthoritativeStock(int boughtByPlayer, int remaining)
        {
            _boughtCount = Mathf.Max(_boughtCount, boughtByPlayer);
            _remainingStock = Mathf.Clamp(Mathf.Min(remaining, MaxPoleStock - _boughtCount), 0, MaxPoleStock);
            UpdatePoleStockVisibility();
        }

        private void EnsureAudioSource()
        {
            if (_shoutAudioSource == null)
            {
                _shoutAudioSource = GetComponent<AudioSource>();
                if (_shoutAudioSource == null) _shoutAudioSource = gameObject.AddComponent<AudioSource>();
            }
            _shoutAudioSource.spatialBlend = 1.0f;
            _shoutAudioSource.minDistance = 4.5f;
            _shoutAudioSource.maxDistance = 48.0f;
            _shoutAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _shoutAudioSource.playOnAwake = false;
            _shoutAudioSource.volume = 0.92f;
            if (_shoutAudioClip == null)
            {
                _shoutAudioClip = Resources.Load<AudioClip>("Audio/el_yuri_grito");
            }
        }

        // -------------------------------------------------------------------
        // SIGNATURE PROPS: SHIRT PRINT + TALL COTTON-CANDY POLE
        // -------------------------------------------------------------------

        private void BuildElYuriSignatureProps()
        {
            if (bobbleheadCharacter == null) return;
            bobbleheadCharacter.EnsureCharacterBuilt();
            Transform torso = bobbleheadCharacter.Torso;
            if (torso == null) return;

            if (torso.Find("ElYuri_ShirtPrint") == null)
            {
                BuildShirtPrintDecal(torso);
            }

            Transform existingPole = torso.Find("Algodones_Pole_Root");
            if (existingPole == null)
            {
                BuildCottonCandyPole(torso);
            }
            else if (_cottonCandyItems.Count == 0)
            {
                _poleRoot = existingPole.gameObject;
                for (int i = 0; i < existingPole.childCount; i++)
                {
                    Transform c = existingPole.GetChild(i);
                    if (c.name.StartsWith("Algodon_", StringComparison.Ordinal))
                    {
                        _cottonCandyItems.Add(c.gameObject);
                    }
                }
            }
            UpdatePoleStockVisibility();
        }

        private Material CreatePropMaterial(string name, Color color, float smoothness, Texture2D tex = null, bool transparent = false)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(sh) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (transparent)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            _propMaterials.Add(mat);
            return mat;
        }

        private void BuildShirtPrintDecal(Transform torso)
        {
            Texture2D printTex = GenerateShirtPrintTexture();
            _propTextures.Add(printTex);

            Mesh curvedMesh = CreateCurvedShirtPrintMesh();
            _propMeshes.Add(curvedMesh);

            GameObject decalObj = new GameObject("ElYuri_ShirtPrint");
            decalObj.transform.SetParent(torso, false);
            decalObj.transform.localPosition = Vector3.zero;
            decalObj.transform.localRotation = Quaternion.identity;
            decalObj.transform.localScale = Vector3.one;

            MeshFilter mf = decalObj.AddComponent<MeshFilter>();
            mf.sharedMesh = curvedMesh;

            MeshRenderer mr = decalObj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = CreatePropMaterial("ElYuri_ShirtPrint_Mat", Color.white, 0.05f, printTex, transparent: true);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        /// <summary>
        /// Builds a torso-conforming curved front chest decal matching BobbleheadGeometry.CreateTorsoMesh
        /// for El Yuri's Masculine silhouette (+0.007m proud clearance, zero sinking or clipping).
        /// </summary>
        private static Mesh CreateCurvedShirtPrintMesh()
        {
            const float torsoRadTop = 0.238f;
            const float torsoRadBot = 0.185f;
            const float rxTop = torsoRadTop * 1.08f;
            const float rzTop = torsoRadTop * 0.76f;
            const float rxBot = torsoRadBot;
            const float rzBot = torsoRadBot * 0.82f;
            const float height = 0.34f;
            const float clearance = 0.007f;

            const float tMin = 0.16f;
            const float tMax = 0.82f;
            const float phiLeftDeg = 46f;   // +X viewer-left when facing +Z front
            const float phiRightDeg = -46f; // -X viewer-right when facing +Z front
            const int cols = 18;
            const int rows = 12;

            Mesh mesh = new Mesh { name = "ElYuri_CurvedShirtPrint_Mesh" };
            var vertices = new List<Vector3>((rows + 1) * (cols + 1));
            var uvs = new List<Vector2>((rows + 1) * (cols + 1));
            var triangles = new List<int>(rows * cols * 6);

            int stride = cols + 1;
            for (int r = 0; r <= rows; r++)
            {
                float v = (float)r / rows;
                float t = Mathf.Lerp(tMin, tMax, v);
                float y = Mathf.Lerp(-height * 0.5f, height * 0.5f, t);

                float profileT = t < 0.86f ? Mathf.Pow(t / 0.86f, 0.85f) : Mathf.Lerp(1.0f, 0.74f, (t - 0.86f) / 0.14f);
                float rx = Mathf.Lerp(rxBot, rxTop, profileT);
                float rz = Mathf.Lerp(rzBot, rzTop, profileT);

                if (t > 0.28f && t < 0.88f)
                {
                    float chestBulge = Mathf.Sin((t - 0.28f) / 0.60f * Mathf.PI) * 0.020f;
                    rz += chestBulge;
                    rx += chestBulge * 0.55f;
                }
                else if (t <= 0.28f)
                {
                    float hemBulge = t < 0.12f ? Mathf.Sin(t / 0.12f * Mathf.PI) * 0.006f : 0f;
                    rx += hemBulge;
                    rz += hemBulge;
                }

                for (int c = 0; c <= cols; c++)
                {
                    float u = (float)c / cols;
                    float phi = Mathf.Lerp(phiLeftDeg, phiRightDeg, u) * Mathf.Deg2Rad;
                    float cosP = Mathf.Cos(phi);
                    float sinP = Mathf.Sin(phi);
                    float frontSeam = (cosP > 0.92f && t < 0.88f) ? 0.004f * ((cosP - 0.92f) / 0.08f) : 0f;

                    float x = sinP * rx;
                    float z = cosP * rz + frontSeam;
                    Vector3 outNorm = new Vector3(sinP / rx, 0f, cosP / rz).normalized;

                    vertices.Add(new Vector3(x, y, z) + outNorm * clearance);
                    uvs.Add(new Vector2(u, v));
                }
            }

            // Outward +Z clockwise winding viewed from +Z: a=(r,c) BL, c1=(r+1,c) TL, b=(r,c+1) BR
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int a = r * stride + c;
                    int b = a + 1;
                    int c1 = (r + 1) * stride + c;
                    int d = c1 + 1;

                    triangles.Add(a);
                    triangles.Add(c1);
                    triangles.Add(b);

                    triangles.Add(b);
                    triangles.Add(c1);
                    triangles.Add(d);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void BuildCottonCandyPole(Transform torso)
        {
            _cottonCandyItems.Clear();

            GameObject root = new GameObject("Algodones_Pole_Root");
            root.transform.SetParent(torso, false);
            // Held cleanly out past his left shoulder so NO cotton candy ever clips his head
            root.transform.localPosition = new Vector3(-0.32f, -0.22f, 0.22f);
            root.transform.localRotation = Quaternion.Euler(-6f, 0f, 12f);
            _poleRoot = root;

            Material barkMat = CreatePropMaterial("ElYuri_PoleWood_Mat", new Color(0.36f, 0.16f, 0.08f), 0.14f);
            Material peeledMat = CreatePropMaterial("ElYuri_PoleGrip_Mat", new Color(0.76f, 0.62f, 0.42f), 0.10f);
            Material stickMat = CreatePropMaterial("ElYuri_CandyStick_Mat", new Color(0.95f, 0.94f, 0.90f), 0.12f);

            // Lower stripped-bark handle grip
            GameObject grip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            grip.name = "Pole_GripHandle";
            DestroyImmediate(grip.GetComponent<Collider>());
            grip.transform.SetParent(root.transform, false);
            grip.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            grip.transform.localScale = new Vector3(0.044f, 0.14f, 0.044f);
            grip.GetComponent<MeshRenderer>().sharedMaterial = peeledMat;

            // Tall rustic reddish-brown wooden shaft extending high above shoulder & head
            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "Pole_WoodShaft";
            DestroyImmediate(shaft.GetComponent<Collider>());
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            shaft.transform.localScale = new Vector3(0.046f, 0.90f, 0.046f);
            shaft.GetComponent<MeshRenderer>().sharedMaterial = barkMat;

            // 10 colorful bagged cotton candies (pink, sky blue, lilac purple) spiraled cleanly above the head
            Color[] candyColors =
            {
                new Color(0.98f, 0.56f, 0.78f, 1f), // Pink
                new Color(0.46f, 0.79f, 0.98f, 1f), // Sky blue
                new Color(0.76f, 0.58f, 0.96f, 1f), // Lilac purple
            };
            Material[] candyMats =
            {
                CreatePropMaterial("ElYuri_Cotton_Pink", candyColors[0], 0.32f),
                CreatePropMaterial("ElYuri_Cotton_Blue", candyColors[1], 0.32f),
                CreatePropMaterial("ElYuri_Cotton_Purple", candyColors[2], 0.32f),
            };
            Material bagMat = CreatePropMaterial("ElYuri_Cotton_Bag", new Color(1f, 1f, 1f, 0.22f), 0.85f, transparent: true);

            for (int i = 0; i < MaxPoleStock; i++)
            {
                float angleDeg = i * 118f + 22f;
                float rad = angleDeg * Mathf.Deg2Rad;
                float yPos = 1.18f + (i / (float)(MaxPoleStock - 1)) * 0.78f;
                float pitchOut = 64f - (i % 2) * 10f;

                GameObject item = new GameObject($"Algodon_{i + 1}");
                item.transform.SetParent(root.transform, false);
                item.transform.localPosition = new Vector3(Mathf.Cos(rad) * 0.02f, yPos, Mathf.Sin(rad) * 0.02f);
                item.transform.localRotation = Quaternion.Euler(0f, -angleDeg + 90f, 0f) * Quaternion.Euler(pitchOut, 0f, 0f);

                // White cone/stick inserted into pole
                GameObject stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stick.name = "Stick";
                DestroyImmediate(stick.GetComponent<Collider>());
                stick.transform.SetParent(item.transform, false);
                stick.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                stick.transform.localScale = new Vector3(0.012f, 0.08f, 0.012f);
                stick.GetComponent<MeshRenderer>().sharedMaterial = stickMat;

                // Fluffy cotton candy puff
                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = "Puff";
                DestroyImmediate(puff.GetComponent<Collider>());
                puff.transform.SetParent(item.transform, false);
                puff.transform.localPosition = new Vector3(0f, 0.24f, 0f);
                puff.transform.localScale = new Vector3(0.20f, 0.30f, 0.20f);
                puff.GetComponent<MeshRenderer>().sharedMaterial = candyMats[i % candyMats.Length];

                // Glossy translucent plastic bag outer shell
                GameObject bag = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bag.name = "BagSheen";
                DestroyImmediate(bag.GetComponent<Collider>());
                bag.transform.SetParent(item.transform, false);
                bag.transform.localPosition = new Vector3(0f, 0.24f, 0f);
                bag.transform.localScale = new Vector3(0.214f, 0.316f, 0.214f);
                MeshRenderer bagMr = bag.GetComponent<MeshRenderer>();
                bagMr.sharedMaterial = bagMat;
                bagMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                _cottonCandyItems.Add(item);
            }
        }

        private void UpdatePoleStockVisibility()
        {
            for (int i = 0; i < _cottonCandyItems.Count; i++)
            {
                if (_cottonCandyItems[i] != null)
                {
                    _cottonCandyItems[i].SetActive(i < _remainingStock);
                }
            }
        }

        private static Texture2D GenerateShirtPrintTexture()
        {
            const int w = 512;
            const int h = 320;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            Color ink = new Color(0.03f, 0.03f, 0.04f, 1.0f);
            const int scale = 9;
            const int glyphH = 7 * scale; // 63 px
            const int lineGap = 10;
            string[] lines = { "¿QUE NO", "VAN A", "QUERER?", "¡O QUE!!!" };

            int totalH = lines.Length * glyphH + (lines.Length - 1) * lineGap;
            int topY = (h + totalH) / 2 - glyphH;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int lineW = MeasureBitmapStringWidth(line, scale) + 2; // +2 for bold horizontal stroke
                int startX = (w - lineW) / 2;
                int startY = topY - i * (glyphH + lineGap);
                DrawBoldBitmapString(pixels, w, h, line, startX, startY, scale, ink);
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static readonly Dictionary<char, string[]> Glyph5x7 = new Dictionary<char, string[]>
        {
            ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
            ['N'] = new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" },
            ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['Q'] = new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
            ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
            ['U'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['V'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." },
            ['?'] = new[] { ".###.", "#...#", "...#.", "..#..", "..#..", ".....", "..#.." },
            ['¿'] = new[] { "..#..", ".....", "..#..", "..#..", ".#...", "#...#", ".###." },
            ['!'] = new[] { "#.", "#.", "#.", "#.", "#.", "..", "#." },
            ['¡'] = new[] { "#.", "..", "#.", "#.", "#.", "#.", "#." },
            [' '] = new[] { "...", "...", "...", "...", "...", "...", "..." }
        };

        private static int MeasureBitmapStringWidth(string text, int scale)
        {
            int width = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                int cols = Glyph5x7.TryGetValue(ch, out string[] rows) ? rows[0].Length : 4;
                width += cols * scale;
                if (i < text.Length - 1) width += scale; // 1-unit gap between glyphs
            }
            return width;
        }

        private static void DrawBoldBitmapString(Color[] pixels, int texW, int texH, string text, int startX, int startY, int scale, Color color)
        {
            int cursorX = startX;
            foreach (char ch in text)
            {
                if (!Glyph5x7.TryGetValue(ch, out string[] rows))
                {
                    cursorX += 5 * scale;
                    continue;
                }
                int glyphCols = rows[0].Length;
                for (int r = 0; r < 7; r++)
                {
                    // Flip vertically so row 0 is at the top in Texture2D UV coordinates
                    string row = rows[r];
                    for (int c = 0; c < glyphCols; c++)
                    {
                        if (row[c] != '#') continue;
                        // Thick double-stroke dilation: +2px horizontal, +1px vertical
                        int basePx = cursorX + c * scale;
                        int basePy = startY + (6 - r) * scale;
                        for (int sy = 0; sy < scale + 1; sy++)
                        {
                            for (int sx = 0; sx < scale + 2; sx++)
                            {
                                int px = basePx + sx;
                                int py = basePy + sy;
                                if (px >= 0 && px < texW && py >= 0 && py < texH)
                                {
                                    pixels[py * texW + px] = color;
                                }
                            }
                        }
                    }
                }
                cursorX += (glyphCols + 1) * scale;
            }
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

                        apiClient.GetElYuriState(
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
                                Debug.LogWarning($"[ElYuri] Poll error: {err}");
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

        public void ApplyAuthoritativeState(ElYuriWorldStateDto dto, bool forceResync, NpcSnapshotAuthority authority)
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
            if (clockRes == SnapshotAcceptResult.DuplicateTimestamp)
            {
                return;
            }

            string prevPhase = _presencePhase;
            bool wasPresent = _isPresent;

            _presencePhase = string.IsNullOrEmpty(dto.presencePhase) ? "off_stage" : dto.presencePhase;
            _isPresent = dto.isPresentInCorridor;
            _isShouting = dto.isShouting;
            _activeShoutText = dto.activeShoutText ?? "";
            _movementState = string.IsNullOrEmpty(dto.movementState) ? "stationary" : dto.movementState;
            _currentSpeedMps = dto.currentSpeedMps;
            _maxCatchUpSpeedMps = NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(
                _currentSpeedMps > 0.05f ? _currentSpeedMps : WalkSpeedMps,
                dto.maxCatchUpSpeedMps);
            _currentWaypointId = dto.currentWaypointId ?? "";
            _destinationWaypointId = dto.destinationWaypointId ?? "";
            _activeRouteId = dto.activeRouteId ?? "";
            _isSuspendedByDialogue = dto.isSuspendedByPlayerInteraction || _isDialogueOpen;
            _secondsSinceSnapshot = 0f;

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
            }
            else
            {
                _activeSegmentEnd = _targetPosition;
            }

            ApplyAuthoritativeStock(dto.cottonCandiesBoughtByPlayer, dto.cottonCandiesRemaining);

            if (prevPhase != _presencePhase)
            {
                _phaseEnteredTime = Time.unscaledTime;
                if (_isShouting && _isPresent && !_isDialogueOpen && _lastShoutPlayedPhase != _presencePhase)
                {
                    _lastShoutPlayedPhase = _presencePhase;
                    TriggerShoutAudio();
                }
                else if (!_isShouting)
                {
                    _lastShoutPlayedPhase = "";
                }
            }

            bool snapNow = forceResync || !_hasInitialSync || (!wasPresent && _isPresent);
            if (snapNow && _isPresent)
            {
                Vector3 grounded = _targetPosition;
                grounded.y = ResolveStepGroundedY(grounded, _targetHeading);
                transform.position = grounded;
                if (_targetHeading.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(_targetHeading, Vector3.up);
                }
                _lastFramePosition = transform.position;
            }

            _hasInitialSync = true;
            SetPresenceVisible(_isPresent);
            SyncInteractionPointMetadata();
            if (prevPhase != _presencePhase || wasPresent != _isPresent || snapNow)
            {
                Debug.Log($"[ElYuri] State applied ({authority}): phase={_presencePhase} present={_isPresent} pos={transform.position} shout={_isShouting}");
            }
        }

        public ElYuriWorldStateDto EvaluateLocalFallback(DateTime utcNow)
        {
            TimeZoneInfo tz = ResolveJuarezTimeZone();
            DateTime localNow = tz != null
                ? TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), tz)
                : utcNow.ToLocalTime();

            double secOfDay = localNow.Hour * 3600.0 + localNow.Minute * 60.0 + localNow.Second + localNow.Millisecond / 1000.0;
            return EvaluateLocalFallbackSecondsOfDay(secOfDay, utcNow.ToString("O"));
        }

        public ElYuriWorldStateDto EvaluateLocalFallbackSecondsOfDay(double secOfDay, string evaluatedAtIso)
        {
            const double entrySec = 12.0 * 3600.0;
            double elapsed = secOfDay - entrySec;

            double eastDur = PolylineLength(EastNorthWaypoints) / WalkSpeedMps;
            double crossDur = PolylineLength(GardeniasCrossWaypoints) / WalkSpeedMps;
            double westDur = PolylineLength(WestSouthWaypoints) / WalkSpeedMps;
            double exitDur = PolylineLength(SouthExitWaypoints) / WalkSpeedMps;

            double t1 = eastDur;
            double t2 = t1 + CornerShoutDurationSeconds;
            double t3 = t2 + crossDur;
            double t4 = t3 + westDur;
            double t5 = t4 + CornerShoutDurationSeconds;
            double t6 = t5 + exitDur;

            var dto = new ElYuriWorldStateDto
            {
                npcId = ElYuriRuntimeSpawner.CharacterId,
                canonicalName = "El Yuri",
                cottonCandyPricePesos = CottonCandyPricePesos,
                cottonCandiesBoughtByPlayer = _boughtCount,
                cottonCandiesRemaining = _remainingStock,
                maxCatchUpSpeedMps = MaxCatchUpSpeedMps,
                evaluatedAt = evaluatedAtIso
            };

            if (elapsed < 0 || elapsed >= t6)
            {
                dto.presencePhase = "off_stage";
                dto.isPresentInCorridor = false;
                dto.canInteract = false;
                dto.movementState = "stationary";
                dto.position = ToDto(EastSouthEntryPosition);
                dto.forwardHeading = new HeadingDto { x = 0f, z = 1f };
                dto.activeSegmentEndPosition = ToDto(EastSouthEntryPosition);
                return dto;
            }

            dto.isPresentInCorridor = true;
            dto.canInteract = true;

            if (elapsed < t1)
            {
                SamplePolyline(EastNorthWaypoints, elapsed / eastDur, out Vector3 p, out Vector3 h, out Vector3 segEnd);
                dto.presencePhase = "northbound_east_walk";
                dto.movementState = "moving";
                dto.currentSpeedMps = WalkSpeedMps;
                dto.position = ToDto(p);
                dto.forwardHeading = new HeadingDto { x = h.x, z = h.z };
                dto.activeSegmentEndPosition = ToDto(segEnd);
            }
            else if (elapsed < t2)
            {
                Vector3 corner = EastNorthWaypoints[EastNorthWaypoints.Length - 1];
                dto.presencePhase = "gardenias_corner_shout";
                dto.movementState = "stationary";
                dto.isShouting = true;
                dto.activeShoutText = ShoutText;
                dto.position = ToDto(corner);
                dto.forwardHeading = new HeadingDto { x = -0.707f, z = 0.707f };
                dto.activeSegmentEndPosition = ToDto(corner);
            }
            else if (elapsed < t3)
            {
                SamplePolyline(GardeniasCrossWaypoints, (elapsed - t2) / crossDur, out Vector3 p, out Vector3 h, out Vector3 segEnd);
                dto.presencePhase = "cross_gardenias_to_west";
                dto.movementState = "moving";
                dto.currentSpeedMps = WalkSpeedMps;
                dto.position = ToDto(p);
                dto.forwardHeading = new HeadingDto { x = h.x, z = h.z };
                dto.activeSegmentEndPosition = ToDto(segEnd);
            }
            else if (elapsed < t4)
            {
                SamplePolyline(WestSouthWaypoints, (elapsed - t3) / westDur, out Vector3 p, out Vector3 h, out Vector3 segEnd);
                dto.presencePhase = "southbound_west_walk";
                dto.movementState = "moving";
                dto.currentSpeedMps = WalkSpeedMps;
                dto.position = ToDto(p);
                dto.forwardHeading = new HeadingDto { x = h.x, z = h.z };
                dto.activeSegmentEndPosition = ToDto(segEnd);
            }
            else if (elapsed < t5)
            {
                Vector3 corner = WestSouthWaypoints[WestSouthWaypoints.Length - 1];
                dto.presencePhase = "azucenas_corner_shout";
                dto.movementState = "stationary";
                dto.isShouting = true;
                dto.activeShoutText = ShoutText;
                dto.position = ToDto(corner);
                dto.forwardHeading = new HeadingDto { x = 0.707f, z = 0.707f };
                dto.activeSegmentEndPosition = ToDto(corner);
            }
            else
            {
                SamplePolyline(SouthExitWaypoints, (elapsed - t5) / exitDur, out Vector3 p, out Vector3 h, out Vector3 segEnd);
                dto.presencePhase = "south_exit_walk";
                dto.movementState = "moving";
                dto.currentSpeedMps = WalkSpeedMps;
                dto.position = ToDto(p);
                dto.forwardHeading = new HeadingDto { x = h.x, z = h.z };
                dto.activeSegmentEndPosition = ToDto(segEnd);
            }

            return dto;
        }

        private void ApplyDeterministicLocalFallback(DateTime utcNow, bool forceResync)
        {
            ElYuriWorldStateDto dto = EvaluateLocalFallback(utcNow);
            ApplyAuthoritativeState(dto, forceResync, NpcSnapshotAuthority.LocalFallback);
        }

        private static float ResolveStepGroundedY(Vector3 pos, Vector3 moveDirXZ)
        {
            float yCenter = NpcGroundingUtility.ResolveGroundedSurfaceY(pos);
            float maxY = yCenter;
            Vector3 flatDir = new Vector3(moveDirXZ.x, 0f, moveDirXZ.z);
            if (flatDir.sqrMagnitude > 0.0001f)
            {
                flatDir.Normalize();
                float yFront = NpcGroundingUtility.ResolveGroundedSurfaceY(pos + flatDir * 0.26f);
                if (yFront > maxY && (yFront - yCenter) <= 0.26f)
                {
                    maxY = yFront;
                }
                float yBack = NpcGroundingUtility.ResolveGroundedSurfaceY(pos - flatDir * 0.16f);
                if (yBack > maxY && (yBack - yCenter) <= 0.26f)
                {
                    maxY = yBack;
                }
            }
            return maxY;
        }

        private void TriggerShoutAudio()
        {
            if (_shoutAudioSource == null || _shoutAudioClip == null) return;
            _shoutAudioSource.PlayOneShot(_shoutAudioClip);
        }

        private void Update()
        {
            if (!_isPresent) return;

            float dt = Time.deltaTime;
            _secondsSinceSnapshot += dt;

            if (_movementState == "moving" && !_isSuspendedByDialogue && !_isDialogueOpen)
            {
                float leadDist = _currentSpeedMps * Mathf.Clamp(_secondsSinceSnapshot, 0f, 1.0f);
                Vector3 goal = Vector3.MoveTowards(_targetPosition, _activeSegmentEnd, leadDist);
                goal.y = NpcGroundingUtility.ResolveGroundedSurfaceY(goal);

                float distXZ = Vector2.Distance(
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(goal.x, goal.z));
                float stepSpeed = NpcLocomotionRecoveryPolicy.ComputeBoundedStepSpeed(
                    _currentSpeedMps > 0.05f ? _currentSpeedMps : WalkSpeedMps,
                    distXZ,
                    _maxCatchUpSpeedMps);

                Vector3 nextPos = Vector3.MoveTowards(transform.position, goal, stepSpeed * dt);
                float targetY = ResolveStepGroundedY(nextPos, _targetHeading);
                nextPos.y = targetY > nextPos.y + 0.02f
                    ? targetY
                    : Mathf.MoveTowards(transform.position.y, targetY, 2.4f * dt);
                transform.position = nextPos;

                if (_targetHeading.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(_targetHeading, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 7.0f * dt);
                }
            }
            else if (_isShouting && !_isDialogueOpen && _targetHeading.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(_targetHeading, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 6.0f * dt);
            }
            else if (_isDialogueOpen || _isSuspendedByDialogue)
            {
                if (TryGetPlayerLookWorldPosition(out Vector3 playerWorldPos))
                {
                    Vector3 toPlayerXZ = new Vector3(
                        playerWorldPos.x - transform.position.x,
                        0f,
                        playerWorldPos.z - transform.position.z);
                    if (toPlayerXZ.sqrMagnitude > 0.0025f)
                    {
                        Quaternion facePlayerRot = Quaternion.LookRotation(toPlayerXZ.normalized, Vector3.up);
                        transform.rotation = Quaternion.Slerp(transform.rotation, facePlayerRot, Mathf.Clamp01(8.5f * dt));
                    }
                }
            }

            if (dt > 0.0001f)
            {
                float dx = transform.position.x - _lastFramePosition.x;
                float dz = transform.position.z - _lastFramePosition.z;
                _visualSpeedMps = Mathf.Sqrt(dx * dx + dz * dz) / dt;
            }
            _lastFramePosition = transform.position;

            SyncInteractionPointMetadata();
            if (animationController != null && interactionPoint != null)
            {
                animationController.SyncPresentationInputs(
                    _isDialogueOpen ? "stationary" : _movementState,
                    interactionPoint.interactionAvailability,
                    interactionPoint.interactionMode,
                    interactionPoint.activityState,
                    _currentWaypointId,
                    interactionPoint.canInteract,
                    _isDialogueOpen ? 0f : _visualSpeedMps,
                    "community_player_proxy");
            }
        }

        private void LateUpdate()
        {
            if (!_isPresent || bobbleheadCharacter == null) return;

            // Left arm always grips the cotton-candy wooden pole handle naturally
            if (bobbleheadCharacter.LeftArmRoot != null)
            {
                bobbleheadCharacter.LeftArmRoot.localRotation = Quaternion.Euler(-24f, 6f, -18f);
            }
            if (bobbleheadCharacter.LeftForearm != null)
            {
                bobbleheadCharacter.LeftForearm.localRotation = Quaternion.Euler(-44f, 8f, 6f);
            }

            // Energetic raised right-arm calling gesture while shouting at corners
            if (IsShouting && bobbleheadCharacter.RightArmRoot != null)
            {
                float pulse = Mathf.Sin(Time.unscaledTime * 5.2f) * 8f;
                bobbleheadCharacter.RightArmRoot.localRotation = Quaternion.Euler(-118f + pulse, -14f, 18f);
                if (bobbleheadCharacter.RightForearm != null)
                {
                    bobbleheadCharacter.RightForearm.localRotation = Quaternion.Euler(-26f, 0f, -10f);
                }
            }

            // Smooth head tracking toward the player from any angle during active conversation
            if ((_isDialogueOpen || _isSuspendedByDialogue) &&
                bobbleheadCharacter.HeadHinge != null &&
                TryGetPlayerLookWorldPosition(out Vector3 eyeTarget))
            {
                Vector3 toEye = eyeTarget - bobbleheadCharacter.HeadHinge.position;
                if (toEye.sqrMagnitude > 0.0025f)
                {
                    Vector3 localDir = transform.InverseTransformDirection(toEye.normalized);
                    float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.05f, localDir.z)) * Mathf.Rad2Deg, -52f, 52f);
                    float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.95f, 0.95f)) * Mathf.Rad2Deg, -18f, 22f);
                    bobbleheadCharacter.HeadHinge.localRotation = Quaternion.Slerp(
                        bobbleheadCharacter.HeadHinge.localRotation,
                        Quaternion.Euler(pitch, yaw, 0f),
                        Mathf.Clamp01(10.0f * Time.deltaTime));
                }
            }
        }

        // -------------------------------------------------------------------
        // WORLD-SPACE COMIC SHOUT BUBBLE ("¿Van a querer o qué?!")
        // -------------------------------------------------------------------

        private void OnGUI()
        {
            if (!IsShoutBubbleVisible) return;

            if (_cachedPlayer == null) _cachedPlayer = FindFirstObjectByType<FirstPersonPlayer>();
            if (_cachedPlayer != null &&
                (_cachedPlayer.CurrentUIState != PrimaryUIState.Exploration || _cachedPlayer.IsUndergroundOrTunnelHud()))
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 anchor = transform.position + Vector3.up * 2.15f;
            if (bobbleheadCharacter != null && bobbleheadCharacter.HeadHinge != null)
            {
                anchor = bobbleheadCharacter.HeadHinge.position + Vector3.up * 0.72f;
            }

            float dist = Vector3.Distance(cam.transform.position, anchor);
            if (dist > 40f) return;

            Vector3 sp = cam.WorldToScreenPoint(anchor);
            if (sp.z <= 0.2f) return;

            if (_cachedTimeOfDay == null) _cachedTimeOfDay = FindFirstObjectByType<TimeOfDayEnvironmentController>();
            bool isNight = _cachedTimeOfDay == null || _cachedTimeOfDay.IsNight;

            float bob = Mathf.Sin(Time.unscaledTime * 4.5f) * 3f;
            Vector2 guiAnchor = new Vector2(sp.x, Screen.height - sp.y);
            NpcComicBubbleRenderer.DrawWorldShoutBurstBubble(
                guiAnchor,
                "El Yuri",
                ShoutText,
                isNight,
                bob);
        }

        private void SetPresenceVisible(bool visible)
        {
            if (bodyCollider != null) bodyCollider.enabled = visible;
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].enabled = visible;
            }
            if (interactionPoint != null)
            {
                interactionPoint.isHiddenUntilAuthoritativeSync = !visible;
                interactionPoint.canInteract = visible;
                if (!visible) interactionPoint.isWorldBubbleActive = false;
            }
        }

        private void SyncInteractionPointMetadata()
        {
            if (interactionPoint == null) return;
            interactionPoint.movementState = _isDialogueOpen ? "stationary" : _movementState;
            interactionPoint.currentWaypointId = _currentWaypointId;
            interactionPoint.destinationWaypointId = _destinationWaypointId;
            interactionPoint.activeRouteId = _activeRouteId;
            interactionPoint.isSuspendedByPlayerInteraction = _isDialogueOpen || _isSuspendedByDialogue;
            interactionPoint.isWorldBubbleActive = IsShoutBubbleVisible;
            interactionPoint.activityState = _isPresent
                ? (_movementState == "moving" ? "available_in_transit" : "available_normal")
                : "off_duty";
            interactionPoint.interactionAvailability = interactionPoint.activityState;
        }

        private static float PolylineLength(Vector3[] pts)
        {
            float sum = 0f;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                sum += Vector2.Distance(new Vector2(pts[i].x, pts[i].z), new Vector2(pts[i + 1].x, pts[i + 1].z));
            }
            return sum;
        }

        private static void SamplePolyline(Vector3[] pts, double progress01, out Vector3 pos, out Vector3 heading, out Vector3 segEnd)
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
                    return;
                }
                acc += len;
            }
            pos = pts[pts.Length - 1];
            heading = Vector3.back;
            segEnd = pos;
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
