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
        private float ResolveDoorLocalCenterX()
        {
            return doorHingePivot != null ? doorHingePivot.localPosition.x + 0.50f : 0f;
        }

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

            // Carve an unobstructed doorway opening centered on the actual door pivot/leaf through the parent Gardenias East branch wall.
            if (transform.parent != null)
            {
                float openCenterX = transform.position.x + ResolveDoorLocalCenterX();
                float openMinX = openCenterX - 0.50f;
                float openMaxX = openCenterX + 0.50f;
                float openMinY = transform.position.y;
                float openMaxY = transform.position.y + 2.00f;

                CarveHorizontalBoxAroundOpening(transform.parent, "Wall_North", openMinX, openMaxX, openMinY, openMaxY, keepCollider: true);
                CarveHorizontalBoxAroundOpening(transform.parent, "SludgeSkirt_N", openMinX, openMaxX, openMinY, openMaxY, keepCollider: false);
                CarveHorizontalBoxAroundOpening(transform.parent, "ShaftBay_UpperWall_N", openMinX, openMaxX, openMinY, openMaxY, keepCollider: true);
                CarvePipeAroundOpening(transform.parent, "UtilityPipe_North", openMinX - 0.13f, openMaxX + 0.13f);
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

        // Static cached runtime PBR textures (Albedo + Normal) matching SewerTunnelCavernMeshGenerator
        // so opening the door reveals an alcove virtually indistinguishable from SewerTunnelScene's East entry.
        private static Texture2D s_previewEarthAlb, s_previewEarthNrm;
        private static Texture2D s_previewFloorAlb, s_previewFloorNrm;
        private static Texture2D s_previewTimberAlb, s_previewTimberNrm;
        private static Texture2D s_previewBoulderAlb, s_previewBoulderNrm;

        private void BuildTunnelPreviewAlcove()
        {
            if (tunnelPreviewAlcove != null) return;

            tunnelPreviewAlcove = new GameObject("TunnelPreview_Alcove");
            tunnelPreviewAlcove.transform.SetParent(transform, false);
            tunnelPreviewAlcove.transform.localPosition = new Vector3(ResolveDoorLocalCenterX(), 0f, 0f);
            tunnelPreviewAlcove.transform.localRotation = Quaternion.identity;

            EnsurePreviewTexturePairs();

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material earthMat = CreateProceduralPreviewMat(litShader, s_previewEarthAlb, s_previewEarthNrm,
                new Color(1.00f, 0.96f, 0.91f), 1.50f, 0.08f, Vector2.one);
            Material floorMat = CreateProceduralPreviewMat(litShader, s_previewFloorAlb, s_previewFloorNrm,
                new Color(0.96f, 0.93f, 0.89f), 1.35f, 0.10f, Vector2.one);
            Material timberMat = CreateProceduralPreviewMat(litShader, s_previewTimberAlb, s_previewTimberNrm,
                new Color(0.96f, 0.92f, 0.86f), 1.15f, 0.16f, new Vector2(1.0f, 1.8f));
            Material boulderMat = CreateProceduralPreviewMat(litShader, s_previewBoulderAlb, s_previewBoulderNrm,
                new Color(0.95f, 0.94f, 0.92f), 1.65f, 0.14f, Vector2.one);
            Material toolWoodMat = CreateProceduralPreviewMat(litShader, s_previewTimberAlb, s_previewTimberNrm,
                new Color(0.76f, 0.58f, 0.40f), 0.75f, 0.28f, new Vector2(0.45f, 1.15f));
            Material darkMetalMat = CreateFlatPreviewMat(litShader, new Color(0.18f, 0.19f, 0.21f), 0.34f, 0.55f, false, Color.black);
            Material toolSteelMat = CreateFlatPreviewMat(litShader, new Color(0.26f, 0.27f, 0.29f), 0.46f, 0.80f, false, Color.black);
            Material cableMat = CreateFlatPreviewMat(litShader, new Color(0.08f, 0.08f, 0.09f), 0.14f, 0.05f, false, Color.black);
            Material bulbGlowMat = CreateFlatPreviewMat(litShader, new Color(1.00f, 0.88f, 0.62f), 0.45f, 0.0f, true, new Color(2.35f, 1.55f, 0.68f));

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

            GameObject MakeMeshPart(string partName, Mesh mesh, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
            {
                GameObject go = new GameObject(partName);
                go.transform.SetParent(tunnelPreviewAlcove.transform, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                go.transform.localRotation = rot;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return go;
            }

            // 1. Sculpted organic arched earthen cavern matching SewerTunnelScene's East Entry leg
            //    (width 1.62 m, arch height 2.02 m, full 16.2 m depth terminating at a rocky earthen corner wall).
            const float wallBackZ = 0.28f;
            const float tunnelLen = 16.20f;
            const float farZ = wallBackZ + tunnelLen;

            // Dark steel inner doorway jamb liner hiding the pale carved Wall_North concrete edges (z = 0.01..0.28)
            MakePart(PrimitiveType.Cube, "Preview_JambLinerW", new Vector3(-0.492f, 1.00f, 0.145f), new Vector3(0.022f, 2.00f, 0.27f), Quaternion.identity, darkMetalMat, false);
            MakePart(PrimitiveType.Cube, "Preview_JambLinerE", new Vector3( 0.492f, 1.00f, 0.145f), new Vector3(0.022f, 2.00f, 0.27f), Quaternion.identity, darkMetalMat, false);
            MakePart(PrimitiveType.Cube, "Preview_JambLinerTop", new Vector3(0f, 1.992f, 0.145f), new Vector3(1.00f, 0.022f, 0.27f), Quaternion.identity, darkMetalMat, false);

            // Organic sculpted 3D arched earthen shell + bumpy gravelled floor + rocky far corner wall
            MakeMeshPart("Preview_CavernShell", BuildPreviewCavernShellMesh(1.62f, 2.02f, wallBackZ, farZ, 1101),
                Vector3.zero, Vector3.one, Quaternion.identity, earthMat);
            MakeMeshPart("Preview_Floor", BuildPreviewCavernFloorMesh(1.66f, 0.02f, farZ, 1109),
                Vector3.zero, Vector3.one, Quaternion.identity, floorMat);
            MakeMeshPart("Preview_FarCavernWall", BuildPreviewFarWallMesh(1.74f, 2.12f, farZ - 0.05f, 1117),
                Vector3.zero, Vector3.one, Quaternion.identity, earthMat);

            // Earthen mouth cheeks flush behind Wall_North sealing the transition from 1.00 m doorway to 1.62 m cavern
            MakePart(PrimitiveType.Cube, "Preview_PortalCheekW", new Vector3(-0.65f, 1.00f, wallBackZ + 0.04f), new Vector3(0.32f, 2.10f, 0.08f), Quaternion.identity, earthMat, false);
            MakePart(PrimitiveType.Cube, "Preview_PortalCheekE", new Vector3( 0.65f, 1.00f, wallBackZ + 0.04f), new Vector3(0.32f, 2.10f, 0.08f), Quaternion.identity, earthMat, false);

            // Invisible solid floor & far-wall colliders for safe footing up to the entry trigger
            GameObject floorColGo = new GameObject("Preview_FloorCollider");
            floorColGo.transform.SetParent(tunnelPreviewAlcove.transform, false);
            var fCol = floorColGo.AddComponent<BoxCollider>();
            fCol.center = new Vector3(0f, -0.06f, (0.02f + farZ) * 0.5f);
            fCol.size = new Vector3(1.70f, 0.12f, farZ);

            // 2. Real East-Leg shoring choreography: ~3.9 m of raw earthen entry throat first (no frame right at door),
            //    followed by joined timber shoring sets every 4.0 m (z = 4.20, 8.20, 12.20, 15.50 m) with iron corner straps!
            float[] frameZ = { 4.20f, 8.20f, 12.20f, 15.50f };
            for (int i = 0; i < frameZ.Length; i++)
            {
                float fz = frameZ[i];
                MakePart(PrimitiveType.Cube, $"Preview_PostW_{i}", new Vector3(-0.64f, 0.91f, fz), new Vector3(0.13f, 1.82f, 0.13f), Quaternion.identity, timberMat, false);
                MakePart(PrimitiveType.Cube, $"Preview_PostE_{i}", new Vector3( 0.64f, 0.91f, fz), new Vector3(0.13f, 1.82f, 0.13f), Quaternion.identity, timberMat, false);
                MakePart(PrimitiveType.Cube, $"Preview_Beam_{i}",  new Vector3(0f, 1.84f, fz), new Vector3(0.13f, 1.42f, 0.13f), Quaternion.Euler(0f, 0f, 90f), timberMat, false);
                MakePart(PrimitiveType.Cube, $"Preview_BraceW_{i}", new Vector3(-0.48f, 1.66f, fz), new Vector3(0.085f, 0.34f, 0.085f), Quaternion.Euler(0f, 0f, -45f), timberMat, false);
                MakePart(PrimitiveType.Cube, $"Preview_BraceE_{i}", new Vector3( 0.48f, 1.66f, fz), new Vector3(0.085f, 0.34f, 0.085f), Quaternion.Euler(0f, 0f,  45f), timberMat, false);
                MakePart(PrimitiveType.Cube, $"Preview_TieW_{i}", new Vector3(-0.64f, 1.80f, fz - 0.070f), new Vector3(0.145f, 0.055f, 0.016f), Quaternion.identity, darkMetalMat, false);
                MakePart(PrimitiveType.Cube, $"Preview_TieE_{i}", new Vector3( 0.64f, 1.80f, fz - 0.070f), new Vector3(0.145f, 0.055f, 0.016f), Quaternion.identity, darkMetalMat, false);
            }

            // 3. Leaning excavation shovel on the left earthen wall right before the first shoring post
            //    (mirroring Prop_Shovel_E00 visible on the left wall of the real Gardenias East entrance!).
            GameObject shovel = new GameObject("Preview_Shovel");
            shovel.transform.SetParent(tunnelPreviewAlcove.transform, false);
            shovel.transform.localPosition = new Vector3(-0.52f, 0.01f, 3.62f);
            shovel.transform.localRotation = Quaternion.Euler(0f, 0f, 11f);
            void AddShovelPart(PrimitiveType pt, string sName, Vector3 lp, Vector3 ls, Quaternion lr, Material mat)
            {
                GameObject sp = GameObject.CreatePrimitive(pt);
                sp.name = sName;
                sp.transform.SetParent(shovel.transform, false);
                sp.transform.localPosition = lp;
                sp.transform.localScale = ls;
                sp.transform.localRotation = lr;
                if (sp.TryGetComponent<MeshRenderer>(out var smr))
                {
                    smr.sharedMaterial = mat;
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if (sp.TryGetComponent<Collider>(out var scol)) DestroyComponentSafe(scol);
            }
            AddShovelPart(PrimitiveType.Cube, "Blade", new Vector3(0.004f, 0.14f, 0f), new Vector3(0.014f, 0.27f, 0.21f), Quaternion.identity, toolSteelMat);
            AddShovelPart(PrimitiveType.Cylinder, "Ferrule", new Vector3(-0.004f, 0.31f, 0f), new Vector3(0.044f, 0.11f, 0.044f), Quaternion.identity, toolSteelMat);
            AddShovelPart(PrimitiveType.Cylinder, "Shaft", new Vector3(-0.008f, 0.68f, 0f), new Vector3(0.032f, 0.39f, 0.032f), Quaternion.identity, toolWoodMat);
            AddShovelPart(PrimitiveType.Cylinder, "GripCollar", new Vector3(-0.008f, 1.06f, 0f), new Vector3(0.042f, 0.030f, 0.042f), Quaternion.identity, toolSteelMat);
            AddShovelPart(PrimitiveType.Cylinder, "GripBar", new Vector3(-0.008f, 1.15f, 0f), new Vector3(0.026f, 0.065f, 0.026f), Quaternion.Euler(90f, 0f, 0f), toolWoodMat);

            // 4. Angular dark subterranean boulders half-embedded along the lower floor edges (matching real East leg)
            Mesh rockMesh = BuildPreviewBoulderMesh(509);
            MakeMeshPart("Preview_Rock_0", rockMesh, new Vector3(-0.68f, 0.08f, 7.25f), new Vector3(0.32f, 0.24f, 0.42f), Quaternion.Euler(8f, 24f, 0f), boulderMat);
            MakeMeshPart("Preview_Rock_1", rockMesh, new Vector3( 0.66f, 0.10f, 9.45f), new Vector3(0.30f, 0.34f, 0.38f), Quaternion.Euler(-6f, -35f, 0f), boulderMat);
            MakeMeshPart("Preview_Rock_2", rockMesh, new Vector3(-0.66f, 0.09f, 11.40f), new Vector3(0.28f, 0.26f, 0.36f), Quaternion.Euler(14f, 52f, 0f), boulderMat);

            // 5. Overhead black power cable along upper-left ceiling + first hanging warm tungsten bulb right behind
            //    the first shoring frame (exact match to real s = 6.0 hanging bulb & golden wall wash!).
            MakePart(PrimitiveType.Cylinder, "Preview_Cable", new Vector3(-0.40f, 1.78f, 8.20f), new Vector3(0.022f, 7.80f, 0.022f), Quaternion.Euler(90f, 0f, 0f), cableMat, false);
            MakePart(PrimitiveType.Cylinder, "Preview_BulbCord_0", new Vector3(-0.40f, 1.69f, 4.55f), new Vector3(0.015f, 0.09f, 0.015f), Quaternion.identity, cableMat, false);
            MakePart(PrimitiveType.Cylinder, "Preview_BulbSocket_0", new Vector3(-0.40f, 1.60f, 4.55f), new Vector3(0.046f, 0.025f, 0.046f), Quaternion.identity, darkMetalMat, false);
            MakePart(PrimitiveType.Sphere, "Preview_BulbGlass_0", new Vector3(-0.40f, 1.54f, 4.55f), new Vector3(0.085f, 0.105f, 0.085f), Quaternion.identity, bulbGlowMat, false);

            GameObject lightGo = new GameObject("Preview_WarmBulbLight");
            lightGo.transform.SetParent(tunnelPreviewAlcove.transform, false);
            lightGo.transform.localPosition = new Vector3(-0.24f, 1.50f, 4.55f);
            tunnelPreviewLight = lightGo.AddComponent<Light>();
            tunnelPreviewLight.type = LightType.Point;
            tunnelPreviewLight.color = new Color(1.00f, 0.76f, 0.42f);
            tunnelPreviewLight.intensity = 7.8f;
            tunnelPreviewLight.range = 12.5f;
            tunnelPreviewLight.shadows = LightShadows.None;
            tunnelPreviewLight.enabled = false;
        }

        private static Mesh BuildPreviewCavernShellMesh(float width, float height, float zStart, float zEnd, int seed)
        {
            const int rings = 36;
            const int profSteps = 24;
            int ringVerts = profSteps + 1;
            Vector3[] verts = new Vector3[(rings + 1) * ringVerts];
            Vector2[] uvs = new Vector2[(rings + 1) * ringVerts];
            int[] tris = new int[rings * profSteps * 6];

            // Canonical superellipse hand-dug arch matching SewerTunnelCavernMeshGenerator.BuildCavernShellMesh
            Vector2[] canonPos = new Vector2[ringVerts];
            Vector2[] canonInward = new Vector2[ringVerts];
            float[] arcU = new float[ringVerts];
            float wallHalfX = 0.486f;
            float shoulderY = 0.68f;
            float crownY = 0.985f;
            float archRy = crownY - shoulderY;

            for (int p = 0; p <= profSteps; p++)
            {
                float u = p / (float)profSteps;
                float x, y;
                if (u < 0.28f)
                {
                    x = -wallHalfX;
                    y = Mathf.Lerp(-0.04f, shoulderY, u / 0.28f);
                }
                else if (u <= 0.72f)
                {
                    float ang = Mathf.Lerp(Mathf.PI, 0f, (u - 0.28f) / 0.44f);
                    float c = Mathf.Cos(ang);
                    float s = Mathf.Sin(ang);
                    x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.82f) * wallHalfX;
                    y = shoulderY + Mathf.Pow(Mathf.Max(0f, s), 0.78f) * archRy;
                }
                else
                {
                    x = wallHalfX;
                    y = Mathf.Lerp(shoulderY, -0.04f, (u - 0.72f) / 0.28f);
                }
                canonPos[p] = new Vector2(x, y);
            }

            float accumArc = 0f;
            for (int p = 0; p <= profSteps; p++)
            {
                if (p > 0)
                {
                    Vector2 d = canonPos[p] - canonPos[p - 1];
                    accumArc += new Vector2(d.x * width, d.y * height).magnitude;
                }
                arcU[p] = accumArc * 0.52f;
                Vector2 prev = canonPos[Mathf.Max(0, p - 1)];
                Vector2 next = canonPos[Mathf.Min(profSteps, p + 1)];
                Vector2 tang = (next - prev).normalized;
                canonInward[p] = new Vector2(tang.y, -tang.x).normalized;
            }

            for (int r = 0; r <= rings; r++)
            {
                float tz = r / (float)rings;
                float z = Mathf.Lerp(zStart, zEnd, tz);
                float vCoord = (z - zStart) * 0.52f;
                // Taper displacement right at zStart so cavern meets the portal mouth seamlessly
                float endTaper = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((z - zStart) * 1.4f));

                for (int p = 0; p <= profSteps; p++)
                {
                    Vector2 baseP = canonPos[p];
                    Vector2 inN = canonInward[p];
                    float nBig = PreviewFbm(arcU[p] * 1.35f + 2.1f, vCoord * 1.15f + 4.3f, seed);
                    float nMed = PreviewFbm(arcU[p] * 3.20f + 7.7f, vCoord * 2.80f + 1.9f, seed + 29);
                    float disp = ((nBig - 0.5f) * 0.085f + (nMed - 0.5f) * 0.036f) * endTaper;
                    float x = (baseP.x + inN.x * disp) * width;
                    float y = (baseP.y + inN.y * disp) * height;
                    int idx = r * ringVerts + p;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(arcU[p], vCoord);
                }
            }

            int ti = 0;
            for (int r = 0; r < rings; r++)
            {
                int a0 = r * ringVerts;
                int b0 = (r + 1) * ringVerts;
                for (int p = 0; p < profSteps; p++)
                {
                    // Inward-facing normals all around West wall -> Ceiling arch -> East wall
                    tris[ti++] = a0 + p; tris[ti++] = a0 + p + 1; tris[ti++] = b0 + p + 1;
                    tris[ti++] = a0 + p; tris[ti++] = b0 + p + 1; tris[ti++] = b0 + p;
                }
            }

            Mesh m = new Mesh { name = "M_Preview_CavernShell" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildPreviewCavernFloorMesh(float width, float zStart, float zEnd, int seed)
        {
            const int nx = 10;
            const int nz = 32;
            int stride = nx + 1;
            Vector3[] verts = new Vector3[(nx + 1) * (nz + 1)];
            Vector2[] uvs = new Vector2[(nx + 1) * (nz + 1)];
            int[] tris = new int[nx * nz * 6];

            for (int iz = 0; iz <= nz; iz++)
            {
                float vz = iz / (float)nz;
                float z = Mathf.Lerp(zStart, zEnd, vz);
                float endTaper = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((z - zStart) * 2.0f));
                for (int ix = 0; ix <= nx; ix++)
                {
                    float ux = ix / (float)nx;
                    float x = (ux - 0.5f) * width;
                    float edgeRise = Mathf.Pow(Mathf.Abs(ux * 2f - 1f), 2.4f) * 0.032f;
                    float bump = (PreviewFbm(x * 1.9f + 1.3f, z * 1.5f + 2.7f, seed) - 0.5f) * 0.028f;
                    float y = (edgeRise + bump) * endTaper;
                    int idx = iz * stride + ix;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(x * 0.62f + 0.5f, z * 0.52f);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < nz; iz++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    int a = iz * stride + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            Mesh m = new Mesh { name = "M_Preview_CavernFloor" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildPreviewFarWallMesh(float width, float height, float zPlane, int seed)
        {
            const int nx = 8;
            const int ny = 8;
            int stride = nx + 1;
            Vector3[] verts = new Vector3[(nx + 1) * (ny + 1)];
            Vector2[] uvs = new Vector2[(nx + 1) * (ny + 1)];
            int[] tris = new int[nx * ny * 6];

            for (int iy = 0; iy <= ny; iy++)
            {
                float vy = iy / (float)ny;
                float y = Mathf.Lerp(-0.08f, height, vy);
                for (int ix = 0; ix <= nx; ix++)
                {
                    float ux = ix / (float)nx;
                    float x = (ux - 0.5f) * width;
                    float relief = (PreviewFbm(x * 1.8f + 3.1f, y * 1.8f + 5.7f, seed) - 0.5f) * 0.16f;
                    int idx = iy * stride + ix;
                    verts[idx] = new Vector3(x, y, zPlane + relief);
                    uvs[idx] = new Vector2(x * 0.52f + 0.5f, y * 0.52f);
                }
            }

            int ti = 0;
            for (int iy = 0; iy < ny; iy++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    int a = iy * stride + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Facing -Z (back toward doorway viewer)
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            Mesh m = new Mesh { name = "M_Preview_FarCavernWall" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildPreviewBoulderMesh(int seed)
        {
            const int lat = 7;
            const int lon = 10;
            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            for (int r = 0; r <= lat; r++)
            {
                float v = r / (float)lat;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= lon; s++)
                {
                    float u = s / (float)lon;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    float n = PreviewFbm(dir.x * 2.2f + 3.1f, dir.z * 2.2f + dir.y * 1.9f + 5.3f, seed);
                    float rad = 0.50f * (0.76f + n * 0.44f);
                    verts.Add(dir * rad);
                    uvs.Add(new Vector2(u * 2f, v * 2f));
                }
            }

            int stride = lon + 1;
            for (int r = 0; r < lat; r++)
            {
                for (int s = 0; s < lon; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            }

            Mesh m = new Mesh { name = "M_Preview_Boulder" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        private static float PreviewHash(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0x00FFFFFFu) / 16777216f;
        }

        private static float PreviewPeriodicNoise(float u, float v, int periodX, int periodY, int seed)
        {
            float fx = u * periodX;
            float fy = v * periodY;
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            int ix0 = ((x0 % periodX) + periodX) % periodX;
            int iy0 = ((y0 % periodY) + periodY) % periodY;
            int ix1 = (ix0 + 1) % periodX;
            int iy1 = (iy0 + 1) % periodY;
            float a = PreviewHash(ix0, iy0, seed);
            float b = PreviewHash(ix1, iy0, seed);
            float c = PreviewHash(ix0, iy1, seed);
            float d = PreviewHash(ix1, iy1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        private static float PreviewFbm(float x, float y, int seed)
        {
            float sum = 0f, amp = 0.5f, freq = 1f;
            for (int o = 0; o < 3; o++)
            {
                float fx = x * freq, fy = y * freq;
                int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
                float tx = fx - x0, ty = fy - y0;
                tx = tx * tx * (3f - 2f * tx);
                ty = ty * ty * (3f - 2f * ty);
                float a = PreviewHash(x0, y0, seed + o * 31);
                float b = PreviewHash(x0 + 1, y0, seed + o * 31);
                float c = PreviewHash(x0, y0 + 1, seed + o * 31);
                float d = PreviewHash(x0 + 1, y0 + 1, seed + o * 31);
                sum += Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty) * amp;
                amp *= 0.5f;
                freq *= 2.03f;
            }
            return sum;
        }

        private static void PreviewVoronoi(float u, float v, int cells, int seed, out float d1, out float edge)
        {
            float fx = u * cells;
            float fy = v * cells;
            int cx = Mathf.FloorToInt(fx);
            int cy = Mathf.FloorToInt(fy);
            d1 = 10f;
            float d2 = 10f;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = cx + dx;
                    int ny = cy + dy;
                    int wx = ((nx % cells) + cells) % cells;
                    int wy = ((ny % cells) + cells) % cells;
                    float px = nx + 0.15f + 0.70f * PreviewHash(wx, wy, seed);
                    float py = ny + 0.15f + 0.70f * PreviewHash(wx, wy, seed + 53);
                    float dist = Mathf.Sqrt((fx - px) * (fx - px) + (fy - py) * (fy - py));
                    if (dist < d1) { d2 = d1; d1 = dist; }
                    else if (dist < d2) { d2 = dist; }
                }
            }
            edge = d2 - d1;
        }

        private static void EnsurePreviewTexturePairs()
        {
            if (s_previewEarthAlb == null || s_previewEarthNrm == null)
                CreatePreviewPbrPair(256, 1001, 0, out s_previewEarthAlb, out s_previewEarthNrm);
            if (s_previewFloorAlb == null || s_previewFloorNrm == null)
                CreatePreviewPbrPair(256, 4004, 1, out s_previewFloorAlb, out s_previewFloorNrm);
            if (s_previewTimberAlb == null || s_previewTimberNrm == null)
                CreatePreviewPbrPair(256, 5005, 2, out s_previewTimberAlb, out s_previewTimberNrm);
            if (s_previewBoulderAlb == null || s_previewBoulderNrm == null)
                CreatePreviewPbrPair(128, 6006, 3, out s_previewBoulderAlb, out s_previewBoulderNrm);
        }

        // kind: 0 = DryEarth, 1 = FloorEarth, 2 = TimberRough, 3 = BoulderStone
        private static void CreatePreviewPbrPair(int size, int seed, int kind, out Texture2D albedoTex, out Texture2D normalTex)
        {
            Color32[] albPx = new Color32[size * size];
            float[] hMap = new float[size * size];
            float normalStrength = kind == 0 ? 2.6f : (kind == 1 ? 2.2f : (kind == 2 ? 1.9f : 3.0f));

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float f1 = PreviewPeriodicNoise(u, v, 4, 4, seed + 11);
                    float f2 = PreviewPeriodicNoise(u, v, 8, 8, seed + 23);
                    float f3 = PreviewPeriodicNoise(u, v, 16, 16, seed + 37);
                    float f4 = PreviewPeriodicNoise(u, v, 32, 32, seed + 47);
                    float f5 = PreviewPeriodicNoise(u, v, 64, 64, seed + 61);
                    float fbm = f1 * 0.44f + f2 * 0.28f + f3 * 0.16f + f4 * 0.08f + f5 * 0.04f;

                    Color col;
                    float h;
                    if (kind == 0) // DryEarth (exact match to SewerTunnelCavernMeshGenerator)
                    {
                        float strata = 0.5f + 0.5f * Mathf.Sin((u * 5f + f1 * 1.15f + f2 * 0.45f) * Mathf.PI * 2f);
                        PreviewVoronoi(u, v, 10, seed + 71, out float d1, out float edge);
                        float pebble = Mathf.Clamp01(1f - d1 * 2.4f);
                        float crack = 1f - Mathf.SmoothStep(0.02f, 0.14f, edge);
                        float pick = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(((u * 6f + v * 4f) + f2 * 0.6f) * Mathf.PI * 2f), 4f) * f3;
                        col = Color.Lerp(new Color(0.28f, 0.20f, 0.13f), new Color(0.42f, 0.31f, 0.20f), Mathf.Clamp01(strata * 0.65f + fbm * 0.35f));
                        col = Color.Lerp(col, new Color(0.50f, 0.43f, 0.34f), pebble * 0.45f * Mathf.SmoothStep(0.55f, 0.85f, f3));
                        col = Color.Lerp(col, new Color(0.13f, 0.09f, 0.06f), Mathf.Clamp01(crack * 0.45f + pick * 0.35f));
                        float grain = (f5 - 0.5f) * 0.09f;
                        col = new Color(Mathf.Clamp01(col.r + grain), Mathf.Clamp01(col.g + grain), Mathf.Clamp01(col.b + grain));
                        h = fbm * 0.55f + strata * 0.18f + pebble * 0.28f - crack * 0.25f - pick * 0.22f;
                    }
                    else if (kind == 1) // FloorEarth
                    {
                        PreviewVoronoi(u, v, 18, seed + 149, out float d1, out float _);
                        float gravel = Mathf.Clamp01(1f - d1 * 2.8f) * Mathf.SmoothStep(0.45f, 0.75f, f3);
                        float centerWear = 1f - Mathf.Abs(u - 0.5f) * 1.6f;
                        col = Color.Lerp(new Color(0.25f, 0.19f, 0.13f), new Color(0.18f, 0.13f, 0.09f), Mathf.Clamp01(centerWear * 0.45f + (1f - fbm) * 0.25f));
                        col = Color.Lerp(col, new Color(0.42f, 0.38f, 0.33f), gravel * 0.60f);
                        float grit = (f5 - 0.5f) * 0.08f;
                        col = new Color(Mathf.Clamp01(col.r + grit), Mathf.Clamp01(col.g + grit), Mathf.Clamp01(col.b + grit));
                        h = fbm * 0.45f + gravel * 0.42f + f4 * 0.15f;
                    }
                    else if (kind == 2) // TimberRough
                    {
                        float fiber = PreviewPeriodicNoise(u, v, 32, 4, seed + 163);
                        float ring = 0.5f + 0.5f * Mathf.Sin((u * 14f + f1 * 1.6f) * Mathf.PI * 2f);
                        float grime = f2 * 0.5f + f3 * 0.5f;
                        col = Color.Lerp(new Color(0.20f, 0.14f, 0.09f), new Color(0.39f, 0.29f, 0.19f), Mathf.Clamp01(ring * 0.55f + fiber * 0.45f));
                        col = Color.Lerp(col, new Color(0.12f, 0.09f, 0.06f), Mathf.SmoothStep(0.55f, 0.90f, grime) * 0.45f);
                        h = ring * 0.35f + fiber * 0.50f + f4 * 0.15f;
                    }
                    else // BoulderStone
                    {
                        PreviewVoronoi(u, v, 9, seed + 181, out float d1, out float edge);
                        float crack = 1f - Mathf.SmoothStep(0.02f, 0.12f, edge);
                        col = Color.Lerp(new Color(0.22f, 0.21f, 0.20f), new Color(0.36f, 0.34f, 0.31f), Mathf.Clamp01(fbm * 0.75f + (1f - d1) * 0.25f));
                        col = Color.Lerp(col, new Color(0.34f, 0.24f, 0.17f), Mathf.SmoothStep(0.62f, 0.92f, f2) * 0.35f);
                        col = Color.Lerp(col, new Color(0.08f, 0.08f, 0.08f), crack * 0.55f);
                        h = fbm * 0.50f + (1f - d1) * 0.35f - crack * 0.35f;
                    }

                    albPx[y * size + x] = col;
                    hMap[y * size + x] = h;
                }
            }

            Color32[] nrmPx = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (hMap[y * size + xp] - hMap[y * size + xm]) * normalStrength;
                    float dy = (hMap[yp * size + x] - hMap[ym * size + x]) * normalStrength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    nrmPx[y * size + x] = new Color32(
                        (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f),
                        255);
                }
            }

            albedoTex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            albedoTex.wrapMode = TextureWrapMode.Repeat;
            albedoTex.SetPixels32(albPx);
            albedoTex.Apply(true, false);

            normalTex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            normalTex.wrapMode = TextureWrapMode.Repeat;
            normalTex.SetPixels32(nrmPx);
            normalTex.Apply(true, false);
        }

        private static Material CreateProceduralPreviewMat(Shader shader, Texture2D albTex, Texture2D nrmTex,
            Color tint, float bumpScale, float smoothness, Vector2 tiling)
        {
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            if (albTex != null)
            {
                if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", albTex); mat.SetTextureScale("_BaseMap", tiling); }
                if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", albTex); mat.SetTextureScale("_MainTex", tiling); }
            }
            if (nrmTex != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", nrmTex);
                mat.SetTextureScale("_BumpMap", tiling);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            return mat;
        }

        private static Material CreateFlatPreviewMat(Shader shader, Color color, float smoothness, float metallic, bool emissive, Color emission)
        {
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            return mat;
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
