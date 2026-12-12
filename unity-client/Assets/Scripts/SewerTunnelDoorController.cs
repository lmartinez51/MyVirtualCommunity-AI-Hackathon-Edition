using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Client.Progression;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Heavy steel door in the north wall of the Gardenias East sewer branch
    /// (Sewer Tunnel, Phase 2). Locked until the player holds the unique key
    /// (El Señor de Los Suelos); opens/closes smoothly with [E] and, once open,
    /// lets the player step through into the hand-dug SewerTunnelScene via an
    /// additive load + fade (see SewerTunnelEntryTrigger).
    ///
    /// Door geometry (game coordinates, 1 unit = 1 m, north +Z, east +X):
    ///   centre (21.0, -3.20, 29.70) on the inner face of Wall_North
    ///   (Z = 28.00 + 1.70 = 29.70). Hinge pivot on the west jamb
    ///   (20.5, -3.20, 29.68); the 1.0 m leaf extends +X from the hinge.
    ///
    /// SWING SIGN (read before changing openYaw): with the leaf extending in +X
    /// from the hinge, a POSITIVE Y rotation swings it toward the south (-Z),
    /// i.e. into the sewer branch, where the player stands. openYaw = +100
    /// leaves it 10 degrees past due south. A NEGATIVE yaw would swing the
    /// leaf north into the solid masonry of Wall_North — never do that.
    /// </summary>
    public class SewerTunnelDoorController : MonoBehaviour
    {
        public const string SewerTunnelSceneName = "SewerTunnelScene";

        // Teleport targets for the additive transition (floor Y = -3.20 both sides).
        public static readonly Vector3 TunnelEntryPosition = new Vector3(25.5f, -3.20f, 28f);
        public const float TunnelEntryYaw = 90f;   // facing east, into the tunnel
        public static readonly Vector3 SewerReturnPosition = new Vector3(21f, -3.20f, 28.2f);
        public const float SewerReturnYaw = 0f;    // facing north, toward the door

        public Transform doorHingePivot;
        public float closedYaw = 0f;
        public float openYaw = 100f;
        public float swingSpeedDegPerSec = 100f;
        public float interactionRadius = 3.0f;

        // True while the player is inside the hand-dug tunnel (SewerTunnelScene
        // loaded additively). Read by UndergroundSewerAtmosphereController so the
        // deep tunnel stays fully dark despite its Z >= 190.5 outflow daylight.
        public static bool IsPlayerInTunnel { get; private set; }

        private bool isOpen = false;
        private bool isTransitioning = false;
        private float currentYaw = 0f;
        private AudioSource audioSource;
        private AudioClip creakClip;
        private AudioClip thunkClip;
        private PlayerProgressionService progressionServiceOverride;

        // Keyholder window (El Señor de Los Suelos): while true the door was
        // opened by him, not by the player, and closes itself after 60 s.
        // Runtime-only — never persisted in progression (see OpenByKeyholder).
        private bool openedByKeyholder = false;
        private float keyholderWindowRemaining = 0f;
        public const float KeyholderWindowSeconds = 60f;

        // Runtime 3D tunnel preview alcove carved through the north sewer wall so opening
        // the metal door reveals a real dimly lit, timber-shored earthen tunnel receding
        // into the dark earth instead of a flat brown/dark panel.
        private GameObject tunnelPreviewAlcove;
        private Light tunnelPreviewLight;
        private bool tunnelPreviewInitialized = false;

        public bool IsOpen => isOpen;

        /// <summary>True while the door stands open because El Señor opened it.</summary>
        public bool IsOpenByKeyholder => openedByKeyholder && isOpen;

        /// <summary>Seconds left of El Señor's 60 s window; 0 when he did not open the door.</summary>
        public float KeyholderWindowRemainingSeconds => openedByKeyholder ? Mathf.Max(0f, keyholderWindowRemaining) : 0f;

        // Locked while the player does not hold the tunnel key. Without a
        // progression service (e.g. EditMode without an injected service) the
        // door stays locked: fail closed, never fail open.
        public bool IsLocked
        {
            get
            {
                PlayerProgressionService service = GetActiveProgressionService();
                return service == null || !service.HasTunnelKey;
            }
        }

        public void SetProgressionServiceForTesting(PlayerProgressionService service)
        {
            progressionServiceOverride = service;
        }

        private PlayerProgressionService GetActiveProgressionService()
        {
            if (progressionServiceOverride != null) return progressionServiceOverride;
            return Application.isPlaying ? PlayerProgressionService.Shared : null;
        }

        public void ApplyProgressionState(PlayerProgressionService progression)
        {
            if (progression == null) return;
            isOpen = progression.IsSewerTunnelDoorOpened;
            // The persisted state is the player's own door state: a keyholder
            // window never survives a (re)load, so it is cleared here.
            openedByKeyholder = false;
            keyholderWindowRemaining = 0f;
            currentYaw = isOpen ? openYaw : closedYaw;
            if (doorHingePivot != null)
            {
                doorHingePivot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
                Physics.SyncTransforms();
            }
            UpdateTunnelPreviewVisibility();
        }

        public void ResetRuntimeStateToDefault()
        {
            isOpen = false;
            isTransitioning = false;
            IsPlayerInTunnel = false;
            openedByKeyholder = false;
            keyholderWindowRemaining = 0f;
            currentYaw = closedYaw;
            if (doorHingePivot != null)
            {
                doorHingePivot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
                Physics.SyncTransforms();
            }
            UpdateTunnelPreviewVisibility();
        }

        private void Awake()
        {
            currentYaw = closedYaw;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0.85f;
            audioSource.volume = 0.65f;
            creakClip = CreateDoorCreakClip();
            thunkClip = CreateLockedThunkClip();
        }

        private void Start()
        {
            ApplyProgressionState(GetActiveProgressionService());
            if (Application.isPlaying)
            {
                EnsureTunnelPreviewAlcoveForRuntime();
            }
        }

        public bool IsPlayerInRange(Vector3 playerPos)
        {
            return Vector3.Distance(playerPos, transform.position) <= interactionRadius;
        }

        public string GetPromptText(bool isSpanish)
        {
            if (isOpen)
                return isSpanish ? "[E] Cerrar puerta metálica" : "[E] Close steel door";
            if (IsLocked)
                return isSpanish ? "[E] Puerta metálica — Necesitas la llave" : "[E] Steel door — You need the key";
            return isSpanish ? "[E] Abrir puerta metálica" : "[E] Open steel door";
        }

        public void ToggleDoor()
        {
            if (isTransitioning) return;
            if (IsLocked)
            {
                // Dull metallic thunk: locked, does NOT open.
                if (thunkClip != null && audioSource != null)
                {
                    audioSource.PlayOneShot(thunkClip, 0.8f);
                }
                return;
            }
            isOpen = !isOpen;
            if (creakClip != null && audioSource != null)
            {
                audioSource.PlayOneShot(creakClip, 0.7f);
            }
            // The player (who holds the key) closing the door ends El Señor's
            // window too: the door is now in the player's own state again.
            if (!isOpen)
            {
                openedByKeyholder = false;
                keyholderWindowRemaining = 0f;
            }
            GetActiveProgressionService()?.RecordSewerTunnelDoorState(isOpen);
            UpdateTunnelPreviewVisibility();
        }

        /// <summary>
        /// Opens the door as El Señor de Los Suelos does on entering the
        /// door_open_window phase. Does NOT consult HasTunnelKey and does NOT
        /// touch the player's key flag: the player never gains the key from
        /// this, and a keyless player still cannot close the door afterwards
        /// (ToggleDoor returns early while IsLocked). The open state is
        /// runtime-only and is NOT recorded in progression, so a reload never
        /// leaves the door open for a keyless player.
        /// </summary>
        public void OpenByKeyholder()
        {
            if (isTransitioning) return;
            if (isOpen && openedByKeyholder) return;
            isOpen = true;
            openedByKeyholder = true;
            keyholderWindowRemaining = KeyholderWindowSeconds;
            if (creakClip != null && audioSource != null)
            {
                audioSource.PlayOneShot(creakClip, 0.7f);
            }
            UpdateTunnelPreviewVisibility();
        }

        /// <summary>
        /// Closes a door opened by El Señor (end of his 60 s window, or his
        /// departure). No-op unless the door is open by the keyholder: it
        /// never closes a door the player opened with the key.
        /// </summary>
        public void CloseByKeyholder()
        {
            if (isTransitioning) return;
            if (!isOpen || !openedByKeyholder) return;
            isOpen = false;
            openedByKeyholder = false;
            keyholderWindowRemaining = 0f;
            if (creakClip != null && audioSource != null)
            {
                audioSource.PlayOneShot(creakClip, 0.7f);
            }
            UpdateTunnelPreviewVisibility();
        }

        /// <summary>
        /// Advances El Señor's 60 s window. Called from Update with
        /// Time.deltaTime; exposed so EditMode tests can drive the countdown
        /// without a running Update loop. At 0 the door closes itself via
        /// CloseByKeyholder. Never fights another close: if the door was
        /// already closed (ReturnToSewer / ToggleDoor) the flag is clear and
        /// this is a no-op.
        /// </summary>
        public void TickKeyholderWindow(float deltaSeconds)
        {
            if (!openedByKeyholder || !isOpen) return;
            keyholderWindowRemaining -= deltaSeconds;
            if (keyholderWindowRemaining <= 0f)
            {
                CloseByKeyholder();
            }
        }

        /// <summary>
        /// Called by SewerTunnelEntryTrigger when the player steps into the volume
        /// in front of the open door. Fades to black, loads SewerTunnelScene
        /// additively and teleports the player to the tunnel entrance.
        /// </summary>
        public void TryEnterTunnel(FirstPersonPlayer player)
        {
            if (!isOpen || isTransitioning || player == null) return;
            StartCoroutine(EnterTunnelRoutine(player));
        }

        private IEnumerator EnterTunnelRoutine(FirstPersonPlayer player)
        {
            isTransitioning = true;

            var atmos = UndergroundSewerAtmosphereController.ActiveInstance;
            if (atmos != null) yield return atmos.FadeScreen(0f, 1f, 0.24f);

            Scene tunnelScene = SceneManager.GetSceneByName(SewerTunnelSceneName);
            if (!tunnelScene.isLoaded)
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(SewerTunnelSceneName, LoadSceneMode.Additive);
                if (load != null)
                {
                    while (!load.isDone) yield return null;
                }
                tunnelScene = SceneManager.GetSceneByName(SewerTunnelSceneName);
            }

            if (!tunnelScene.isLoaded)
            {
                Debug.LogError($"[SewerTunnelDoorController] Failed to load additive scene '{SewerTunnelSceneName}'. Aborting tunnel entry to prevent falling into void.");
                if (atmos != null)
                {
                    yield return atmos.FadeScreen(1f, 0f, 0.28f);
                }
                isTransitioning = false;
                yield break;
            }

            Physics.SyncTransforms();
            Vector3 safeEntryPos = TunnelEntryPosition;
            if (Physics.Raycast(TunnelEntryPosition + Vector3.up * 0.8f, Vector3.down, out RaycastHit floorHit, 2.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                safeEntryPos.y = Mathf.Max(TunnelEntryPosition.y, floorHit.point.y + 0.05f);
            }
            else
            {
                safeEntryPos.y = TunnelEntryPosition.y + 0.05f;
            }

            TeleportPlayer(player, safeEntryPos, TunnelEntryYaw);
            IsPlayerInTunnel = true;
            if (Application.isPlaying)
            {
                PlayerProgressionService.Shared.RecordSewerTunnelEntered();
            }

            if (atmos != null)
            {
                atmos.SnapAtmosphereForCurrentPosition(safeEntryPos);
                yield return atmos.FadeScreen(1f, 0f, 0.28f);
            }

            isTransitioning = false;
        }

        /// <summary>
        /// Called by SewerTunnelReturnTrigger (inside SewerTunnelScene) when the
        /// player walks back west to the tunnel entrance. Fades to black,
        /// teleports the player back to the sewer branch in front of the door,
        /// unloads SewerTunnelScene and closes the door behind them.
        /// </summary>
        public void ReturnToSewer(FirstPersonPlayer player)
        {
            if (isTransitioning || player == null) return;
            StartCoroutine(ReturnToSewerRoutine(player));
        }

        private IEnumerator ReturnToSewerRoutine(FirstPersonPlayer player)
        {
            isTransitioning = true;

            var atmos = UndergroundSewerAtmosphereController.ActiveInstance;
            if (atmos != null) yield return atmos.FadeScreen(0f, 1f, 0.24f);

            TeleportPlayer(player, SewerReturnPosition, SewerReturnYaw);

            Scene tunnelScene = SceneManager.GetSceneByName(SewerTunnelSceneName);
            if (tunnelScene.isLoaded)
            {
                AsyncOperation unload = SceneManager.UnloadSceneAsync(tunnelScene);
                if (unload != null)
                {
                    while (!unload.isDone) yield return null;
                }
            }

            IsPlayerInTunnel = false;

            // Close the door behind the player (it swings shut on its own).
            isOpen = false;
            // Returning from the tunnel also ends El Señor's window, if one
            // was somehow still running: the door is closed, so the countdown
            // must not re-close (or fight) anything afterwards.
            openedByKeyholder = false;
            keyholderWindowRemaining = 0f;
            GetActiveProgressionService()?.RecordSewerTunnelDoorState(false);
            UpdateTunnelPreviewVisibility();

            if (atmos != null)
            {
                atmos.SnapAtmosphereForCurrentPosition(SewerReturnPosition);
                yield return atmos.FadeScreen(1f, 0f, 0.28f);
            }

            isTransitioning = false;
        }

        // Teleport with the CharacterController disabled, mirroring
        // SewerManholeInteractable.TeleportPlayer.
        private static void TeleportPlayer(FirstPersonPlayer player, Vector3 targetPos, float targetYaw)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = targetPos;
            player.transform.rotation = Quaternion.Euler(0f, targetYaw, 0f);
            Physics.SyncTransforms();
            if (cc != null) cc.enabled = true;
        }

        private void Update()
        {
            TickKeyholderWindow(Time.deltaTime);
            if (doorHingePivot == null) return;
            float target = isOpen ? openYaw : closedYaw;
            if (Mathf.Abs(currentYaw - target) > 0.05f)
            {
                currentYaw = Mathf.MoveTowards(currentYaw, target, swingSpeedDegPerSec * Time.deltaTime);
                doorHingePivot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
                Physics.SyncTransforms();
            }
            UpdateTunnelPreviewVisibility();
        }

        /// <summary>
        /// Runtime-only visual upgrade: carves an exact 1.0 x 2.0 m opening through the solid
        /// north sewer wall behind the steel door (without modifying BorderCorridorScene.unity
        /// on disk) and constructs an 8 m deep timber-shored, warmly lit earthen tunnel preview
        /// alcove directly behind the doorframe so players see the real clandestine tunnel when
        /// El Señor or the player swings the metal door open.
        /// </summary>
        public void EnsureTunnelPreviewAlcoveForRuntime()
        {
            if (tunnelPreviewInitialized)
            {
                UpdateTunnelPreviewVisibility();
                return;
            }
            tunnelPreviewInitialized = true;

            // Hide the legacy flat dark DoorRecess box so the real 3D tunnel is visible through the doorway.
            Transform legacyRecess = transform.Find("DoorRecess");
            if (legacyRecess != null)
            {
                legacyRecess.gameObject.SetActive(false);
            }

            // Carve an unobstructed doorway opening through the parent Gardenias East sewer branch wall.
            if (transform.parent != null)
            {
                float openMinX = transform.position.x - 0.50f;
                float openMaxX = transform.position.x + 0.50f;
                float openMinY = transform.position.y;
                float openMaxY = transform.position.y + 2.00f;

                CarveHorizontalBoxAroundOpening(transform.parent, "Wall_North", openMinX, openMaxX, openMinY, openMaxY, keepCollider: true);
                CarveHorizontalBoxAroundOpening(transform.parent, "SludgeSkirt_N", openMinX, openMaxX, openMinY, openMaxY, keepCollider: false);
                CarveHorizontalBoxAroundOpening(transform.parent, "ShaftBay_UpperWall_N", openMinX, openMaxX, openMinY, openMaxY, keepCollider: true);
                CarvePipeAroundOpening(transform.parent, "UtilityPipe_North", openMinX - 0.12f, openMaxX + 0.12f);
            }

            BuildTunnelPreviewAlcove();
            UpdateTunnelPreviewVisibility();
        }

        public void UpdateTunnelPreviewVisibility()
        {
            if (tunnelPreviewAlcove == null) return;
            bool visible = isOpen || Mathf.Abs(currentYaw - closedYaw) > 1.0f;
            if (tunnelPreviewAlcove.activeSelf != visible)
            {
                tunnelPreviewAlcove.SetActive(visible);
            }
            if (tunnelPreviewLight != null)
            {
                tunnelPreviewLight.enabled = visible;
            }
        }

        private static void CarveHorizontalBoxAroundOpening(Transform branch, string childName,
            float holeMinX, float holeMaxX, float holeMinY, float holeMaxY, bool keepCollider)
        {
            Transform orig = branch.Find(childName);
            if (orig == null || !orig.gameObject.activeSelf) return;

            MeshRenderer origMr = orig.GetComponent<MeshRenderer>();
            Material sharedMat = origMr != null ? origMr.sharedMaterial : null;
            Vector3 center = orig.position;
            Vector3 size = orig.lossyScale;

            float minX = center.x - size.x * 0.5f;
            float maxX = center.x + size.x * 0.5f;
            float minY = center.y - size.y * 0.5f;
            float maxY = center.y + size.y * 0.5f;

            // Skip if this box doesn't actually intersect the doorway rectangle
            if (maxX <= holeMinX + 0.01f || minX >= holeMaxX - 0.01f ||
                maxY <= holeMinY + 0.01f || minY >= holeMaxY - 0.01f)
            {
                return;
            }

            void SpawnPiece(string suffix, float x0, float x1, float y0, float y1)
            {
                float w = x1 - x0;
                float h = y1 - y0;
                if (w < 0.02f || h < 0.02f) return;
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = childName + suffix;
                piece.transform.SetParent(branch, false);
                piece.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, center.z);
                piece.transform.rotation = orig.rotation;
                piece.transform.localScale = new Vector3(w, h, size.z);
                var mr = piece.GetComponent<MeshRenderer>();
                if (mr != null && sharedMat != null)
                {
                    mr.sharedMaterial = sharedMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                }
                if (!keepCollider && piece.TryGetComponent<Collider>(out var col))
                {
                    DestroyComponentSafe(col);
                }
            }

            float cutMinX = Mathf.Max(minX, holeMinX);
            float cutMaxX = Mathf.Min(maxX, holeMaxX);

            // West flanking section (full original height)
            SpawnPiece("_SplitW", minX, cutMinX, minY, maxY);
            // East flanking section (full original height)
            SpawnPiece("_SplitE", cutMaxX, maxX, minY, maxY);
            // Upper lintel section above doorway (if original wall extends above door top)
            if (maxY > holeMaxY + 0.02f)
            {
                SpawnPiece("_SplitTop", cutMinX, cutMaxX, holeMaxY, maxY);
            }

            orig.gameObject.SetActive(false);
        }

        private static void CarvePipeAroundOpening(Transform branch, string pipeName, float holeMinX, float holeMaxX)
        {
            Transform orig = branch.Find(pipeName);
            if (orig == null || !orig.gameObject.activeSelf) return;

            MeshRenderer origMr = orig.GetComponent<MeshRenderer>();
            Material sharedMat = origMr != null ? origMr.sharedMaterial : null;
            Vector3 center = orig.position;
            float halfLen = orig.localScale.y; // cylinder rotated 90 deg Z: localScale.y = half world X span
            float diam = orig.localScale.x;
            float minX = center.x - halfLen;
            float maxX = center.x + halfLen;
            if (maxX <= holeMinX || minX >= holeMaxX) return;

            void SpawnPipeHalf(string suffix, float x0, float x1)
            {
                float len = x1 - x0;
                if (len < 0.05f) return;
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                p.name = pipeName + suffix;
                p.transform.SetParent(branch, false);
                p.transform.position = new Vector3((x0 + x1) * 0.5f, center.y, center.z);
                p.transform.rotation = orig.rotation;
                p.transform.localScale = new Vector3(diam, len * 0.5f, diam);
                if (p.TryGetComponent<MeshRenderer>(out var mr) && sharedMat != null) mr.sharedMaterial = sharedMat;
                if (p.TryGetComponent<Collider>(out var col)) DestroyComponentSafe(col);
            }

            SpawnPipeHalf("_SplitW", minX, holeMinX);
            SpawnPipeHalf("_SplitE", holeMaxX, maxX);
            orig.gameObject.SetActive(false);
        }

        private static void DestroyComponentSafe(Component component)
        {
            if (component == null) return;
            if (Application.isPlaying) Destroy(component);
            else DestroyImmediate(component);
        }

        private void BuildTunnelPreviewAlcove()
        {
            if (tunnelPreviewAlcove != null) return;

            tunnelPreviewAlcove = new GameObject("TunnelPreview_Alcove");
            tunnelPreviewAlcove.transform.SetParent(transform, false);
            tunnelPreviewAlcove.transform.localPosition = Vector3.zero;
            tunnelPreviewAlcove.transform.localRotation = Quaternion.identity;

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material earthMat = CreateProceduralPreviewMat(litShader, CreatePreviewEarthTexture(128, 701, isFloor: false),
                new Color(0.88f, 0.82f, 0.75f), 0.08f, new Vector2(2.6f, 1.3f));
            Material floorMat = CreateProceduralPreviewMat(litShader, CreatePreviewEarthTexture(128, 709, isFloor: true),
                new Color(0.76f, 0.68f, 0.58f), 0.10f, new Vector2(1.4f, 4.0f));
            Material timberMat = CreateProceduralPreviewMat(litShader, CreatePreviewTimberTexture(128, 719),
                new Color(0.86f, 0.78f, 0.66f), 0.16f, new Vector2(1.0f, 2.0f));
            Material cableMat = CreateFlatPreviewMat(litShader, new Color(0.06f, 0.06f, 0.07f), 0.15f, false, Color.black);
            Material voidBackMat = CreateFlatPreviewMat(litShader, new Color(0.01f, 0.01f, 0.01f), 0.02f, false, Color.black);
            Material burlapMat = CreateFlatPreviewMat(litShader, new Color(0.46f, 0.37f, 0.25f), 0.06f, false, Color.black);
            Material bulbGlowMat = CreateFlatPreviewMat(litShader, new Color(1.00f, 0.88f, 0.62f), 0.45f, true, new Color(2.35f, 1.55f, 0.68f));

            GameObject MakePart(PrimitiveType type, string partName, Vector3 pos, Vector3 scale, Quaternion rot, Material mat, bool addCol)
            {
                GameObject go = GameObject.CreatePrimitive(type);
                go.name = partName;
                go.transform.SetParent(tunnelPreviewAlcove.transform, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                go.transform.localRotation = rot;
                if (go.TryGetComponent<MeshRenderer>(out var mr))
                {
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if (!addCol && go.TryGetComponent<Collider>(out var col)) DestroyComponentSafe(col);
                return go;
            }

            // 1. Sealed earthen tunnel shell receding North (+Z) directly behind the carved 0.28 m north sewer wall.
            //    Threshold floor fits cleanly inside the 1.00 m wall opening (z = 0.02..0.28) with zero coplanar overlap;
            //    the main 1.52 m wide earthen tunnel shell begins flush behind Wall_North at z = +0.28.
            const float wallBackZ = 0.28f;
            const float depth = 7.94f;
            const float midZ = wallBackZ + depth * 0.5f;
            MakePart(PrimitiveType.Cube, "Preview_ThresholdFloor", new Vector3(0f, -0.06f, 0.15f), new Vector3(1.00f, 0.12f, 0.26f), Quaternion.identity, floorMat, true);
            MakePart(PrimitiveType.Cube, "Preview_Floor", new Vector3(0f, -0.06f, midZ), new Vector3(1.80f, 0.12f, depth), Quaternion.identity, floorMat, true);
            MakePart(PrimitiveType.Cube, "Preview_Ceiling", new Vector3(0f, 2.06f, midZ), new Vector3(1.80f, 0.14f, depth), Quaternion.identity, earthMat, false);
            MakePart(PrimitiveType.Cube, "Preview_WallW", new Vector3(-0.84f, 1.00f, midZ), new Vector3(0.16f, 2.16f, depth), Quaternion.identity, earthMat, true);
            MakePart(PrimitiveType.Cube, "Preview_WallE", new Vector3( 0.84f, 1.00f, midZ), new Vector3(0.16f, 2.16f, depth), Quaternion.identity, earthMat, true);
            // Portal cheeks right behind the carved Wall_North opening sealing the step out to +/-0.76 m earthen walls
            MakePart(PrimitiveType.Cube, "Preview_PortalCheekW", new Vector3(-0.64f, 1.00f, wallBackZ + 0.06f), new Vector3(0.28f, 2.16f, 0.12f), Quaternion.identity, earthMat, false);
            MakePart(PrimitiveType.Cube, "Preview_PortalCheekE", new Vector3( 0.64f, 1.00f, wallBackZ + 0.06f), new Vector3(0.28f, 2.16f, 0.12f), Quaternion.identity, earthMat, false);
            // Angled rough rock ceiling haunches so the cross-section reads like a hand-dug arch instead of a square box
            MakePart(PrimitiveType.Cube, "Preview_HaunchW", new Vector3(-0.68f, 1.88f, midZ), new Vector3(0.32f, 0.24f, depth), Quaternion.Euler(0f, 0f, 38f), earthMat, false);
            MakePart(PrimitiveType.Cube, "Preview_HaunchE", new Vector3( 0.68f, 1.88f, midZ), new Vector3(0.32f, 0.24f, depth), Quaternion.Euler(0f, 0f, -38f), earthMat, false);
            // Deep-shadow far backstop dissolving naturally into subterranean darkness
            MakePart(PrimitiveType.Cube, "Preview_FarDarkCap", new Vector3(0f, 1.00f, wallBackZ + depth + 0.07f), new Vector3(1.84f, 2.20f, 0.14f), Quaternion.identity, voidBackMat, true);

            // Narrow wooden duckboard runner planks along the dirt floor (matches real tunnel floor path)
            MakePart(PrimitiveType.Cube, "Preview_RailL", new Vector3(-0.24f, 0.015f, midZ), new Vector3(0.11f, 0.03f, depth - 0.30f), Quaternion.identity, timberMat, false);
            MakePart(PrimitiveType.Cube, "Preview_RailR", new Vector3( 0.24f, 0.015f, midZ), new Vector3(0.11f, 0.03f, depth - 0.30f), Quaternion.identity, timberMat, false);

            // 2. Four joined trapezoidal timber shoring frames receding into depth for unmistakable 3D parallax
            float[] frameZ = { 0.56f, 2.35f, 4.30f, 6.25f };
            for (int i = 0; i < frameZ.Length; i++)
            {
                float fz = frameZ[i];
                MakePart(PrimitiveType.Cube, $"Preview_PostW_{i}", new Vector3(-0.64f, 0.93f, fz), new Vector3(0.13f, 1.86f, 0.13f), Quaternion.Euler(0f, 0f, -3f), timberMat, false);
                MakePart(PrimitiveType.Cube, $"Preview_PostE_{i}", new Vector3( 0.64f, 0.93f, fz), new Vector3(0.13f, 1.86f, 0.13f), Quaternion.Euler(0f, 0f,  3f), timberMat, false);
                MakePart(PrimitiveType.Cube, $"Preview_Beam_{i}",  new Vector3(0f, 1.90f, fz), new Vector3(1.42f, 0.13f, 0.14f), Quaternion.identity, timberMat, false);
                MakePart(PrimitiveType.Cube, $"Preview_BraceW_{i}", new Vector3(-0.48f, 1.72f, fz), new Vector3(0.08f, 0.36f, 0.08f), Quaternion.Euler(0f, 0f, -44f), timberMat, false);
                MakePart(PrimitiveType.Cube, $"Preview_BraceE_{i}", new Vector3( 0.48f, 1.72f, fz), new Vector3(0.08f, 0.36f, 0.08f), Quaternion.Euler(0f, 0f,  44f), timberMat, false);
            }

            // 3. Embedded subterranean rocks & burlap dirt sacks tucked along the earthen walls
            MakePart(PrimitiveType.Sphere, "Preview_Sack_0", new Vector3(-0.48f, 0.11f, 1.45f), new Vector3(0.42f, 0.22f, 0.56f), Quaternion.Euler(0f, 18f, 0f), burlapMat, false);
            MakePart(PrimitiveType.Sphere, "Preview_Sack_1", new Vector3(-0.44f, 0.25f, 1.62f), new Vector3(0.36f, 0.18f, 0.48f), Quaternion.Euler(6f, -14f, 0f), burlapMat, false);
            MakePart(PrimitiveType.Sphere, "Preview_Rock_0", new Vector3(0.72f, 0.35f, 3.10f), new Vector3(0.32f, 0.28f, 0.46f), Quaternion.Euler(12f, 25f, 0f), earthMat, false);
            MakePart(PrimitiveType.Sphere, "Preview_Rock_1", new Vector3(-0.74f, 0.85f, 5.10f), new Vector3(0.28f, 0.36f, 0.50f), Quaternion.Euler(-8f, 15f, 0f), earthMat, false);

            // 4. Overhead black power cable + 2 warm glowing tungsten work bulbs + 1 real warm PointLight
            MakePart(PrimitiveType.Cylinder, "Preview_Cable", new Vector3(-0.34f, 1.78f, 3.80f), new Vector3(0.022f, 3.60f, 0.022f), Quaternion.Euler(90f, 0f, 0f), cableMat, false);

            float[] bulbZ = { 2.45f, 5.55f };
            for (int b = 0; b < bulbZ.Length; b++)
            {
                MakePart(PrimitiveType.Cylinder, $"Preview_BulbCord_{b}", new Vector3(-0.32f, 1.71f, bulbZ[b]), new Vector3(0.016f, 0.08f, 0.016f), Quaternion.identity, cableMat, false);
                MakePart(PrimitiveType.Sphere, $"Preview_BulbGlass_{b}", new Vector3(-0.32f, 1.61f, bulbZ[b]), new Vector3(0.085f, 0.11f, 0.085f), Quaternion.identity, bulbGlowMat, false);
            }

            GameObject lightGo = new GameObject("Preview_WarmBulbLight");
            lightGo.transform.SetParent(tunnelPreviewAlcove.transform, false);
            lightGo.transform.localPosition = new Vector3(-0.18f, 1.56f, 2.45f);
            tunnelPreviewLight = lightGo.AddComponent<Light>();
            tunnelPreviewLight.type = LightType.Point;
            tunnelPreviewLight.color = new Color(1.00f, 0.72f, 0.36f);
            tunnelPreviewLight.intensity = 5.6f;
            tunnelPreviewLight.range = 9.5f;
            tunnelPreviewLight.shadows = LightShadows.None;
            tunnelPreviewLight.enabled = false;
        }

        private static Material CreateProceduralPreviewMat(Shader shader, Texture2D tex, Color tint, float smoothness, Vector2 tiling)
        {
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", tiling); }
                if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", tex); mat.SetTextureScale("_MainTex", tiling); }
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            return mat;
        }

        private static Material CreateFlatPreviewMat(Shader shader, Color color, float smoothness, bool emissive, Color emission)
        {
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            return mat;
        }

        private static Texture2D CreatePreviewEarthTexture(int size, int seed, bool isFloor)
        {
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float n1 = Mathf.PerlinNoise(u * 6f + seed * 0.13f, v * 6f + seed * 0.27f);
                    float n2 = Mathf.PerlinNoise(u * 18f + seed * 0.31f, v * 18f + seed * 0.19f);
                    float strata = 0.5f + 0.5f * Mathf.Sin((v * 5f + n1 * 1.1f) * Mathf.PI * 2f);
                    float f = isFloor ? (n1 * 0.55f + n2 * 0.45f) : (strata * 0.45f + n1 * 0.35f + n2 * 0.20f);
                    Color c = isFloor
                        ? Color.Lerp(new Color(0.16f, 0.11f, 0.08f), new Color(0.32f, 0.24f, 0.16f), f)
                        : Color.Lerp(new Color(0.18f, 0.13f, 0.09f), new Color(0.42f, 0.31f, 0.20f), f);
                    px[y * size + x] = c;
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }

        private static Texture2D CreatePreviewTimberTexture(int size, int seed)
        {
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float grain = Mathf.PerlinNoise(u * 22f + seed * 0.11f, v * 3.5f + seed * 0.23f);
                    float streak = 0.5f + 0.5f * Mathf.Sin((u * 14f + grain * 1.5f) * Mathf.PI * 2f);
                    Color c = Color.Lerp(new Color(0.24f, 0.15f, 0.09f), new Color(0.46f, 0.31f, 0.19f), grain * 0.6f + streak * 0.4f);
                    px[y * size + x] = c;
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }

        // Long rusty hinge creak, mirroring SewerOutflowGateController.CreateGateCreakClip.
        private static AudioClip CreateDoorCreakClip()
        {
            int sr = 22050;
            float dur = 0.85f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float u = t / dur;
                float env = Mathf.Sin(u * Mathf.PI) * (0.7f + 0.3f * Mathf.Sin(t * 28f));
                float f1 = Mathf.Lerp(180f, 300f, u) + Mathf.Sin(t * 17f) * 16f;
                p1 += 2f * Mathf.PI * f1 / sr;
                p2 += 2f * Mathf.PI * (f1 * 1.51f) / sr;
                data[i] = (Mathf.Sin(p1) * 0.45f + Mathf.Sin(p2) * 0.35f) * env * 0.45f;
            }
            AudioClip clip = AudioClip.Create("TunnelDoorCreak", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Short dull metallic thunk for a locked door: low thud + brief noise burst.
        private static AudioClip CreateLockedThunkClip()
        {
            int sr = 22050;
            float dur = 0.18f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            System.Random rng = new System.Random(7702);
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float u = t / dur;
                float env = Mathf.Exp(-t * 28f);
                float freq = Mathf.Lerp(95f, 62f, u);
                phase += 2f * Mathf.PI * freq / sr;
                float thud = Mathf.Sin(phase) * 0.75f;
                float clank = ((float)rng.NextDouble() * 2f - 1f) * 0.30f * Mathf.Exp(-t * 90f);
                data[i] = (thud + clank) * env * 0.8f;
            }
            AudioClip clip = AudioClip.Create("TunnelDoorLockedThunk", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
