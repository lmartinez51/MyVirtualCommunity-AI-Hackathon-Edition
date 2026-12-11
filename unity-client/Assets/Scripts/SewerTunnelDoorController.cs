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
