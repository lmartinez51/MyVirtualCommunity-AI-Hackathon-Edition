using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Controls the functional one-way emergency exit door at 175 Azucenas (Salón 2 South wall).
    /// - Only opens from INSIDE Salón 2 (Z > -28.80) via [E] push bar.
    /// - Swings outward (0° -> 88°) toward Calle Azucenas.
    /// - Anti-pinch threshold protection: auto-closes after 3.5s ONLY when the player is outside
    ///   the threshold safety zone; re-opens immediately and disables its leaf collider if the
    ///   player steps back into the doorway while it is closing.
    /// - Procedural panic-bar open & hydraulic-latch close SFX.
    /// </summary>
    public class ChihuasEmergencyExitDoorController : MonoBehaviour
    {
        [Header("Door Geometry")]
        public Collider doorLeafCollider;
        public float closedLocalYaw = 0f;
        public float openLocalYaw = 88f; // Swings outward South (-Z) onto 175 Azucenas sidewalk
        public float swingSpeedDegPerSec = 160f;
        public float autoCloseDelaySeconds = 3.5f;

        [Header("Interaction & Anti-Pinch Safety Zone")]
        public Vector3 doorCenterWorld = new Vector3(-42.75f, 1.20f, -28.85f);
        public float insideInteractRadius = 2.15f;
        public float insideWallPlaneZ = -28.80f;
        public Vector3 thresholdBoxCenter = new Vector3(-42.75f, 1.20f, -28.85f);
        public Vector3 thresholdBoxSize = new Vector3(1.80f, 3.00f, 1.80f);

        [Header("Runtime Inspection")]
        [SerializeField] private bool isOpenTarget = false;
        [SerializeField] private float currentLocalYaw = 0f;
        [SerializeField] private float closeCountdown = 0f;
        [SerializeField] private bool playerInThreshold = false;

        private FirstPersonPlayer cachedPlayer;
        private AudioSource sfxSource;
        private AudioClip pushBarClip;
        private AudioClip latchCloseClip;
        private bool wasClosed = true;

        public bool IsOpen => isOpenTarget || currentLocalYaw > 12f;
        public float CurrentLocalYaw => currentLocalYaw;
        public bool IsPlayerInThresholdNow => playerInThreshold;

        private void Awake()
        {
            ResolveColliderIfMissing();
            SetupProceduralSfx();
            currentLocalYaw = NormalizeYaw(transform.localEulerAngles.y);
            wasClosed = Mathf.Abs(currentLocalYaw - closedLocalYaw) < 2f;
        }

        private void ResolveColliderIfMissing()
        {
            if (doorLeafCollider == null)
            {
                doorLeafCollider = GetComponentInChildren<Collider>();
            }
        }

        private void SetupProceduralSfx()
        {
            if (sfxSource != null) return;
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0.9f;
            sfxSource.rolloffMode = AudioRolloffMode.Linear;
            sfxSource.minDistance = 1.5f;
            sfxSource.maxDistance = 12f;
            sfxSource.volume = 0.45f;

            pushBarClip = BuildClickClip("Chihuas_PanicBarPush", 0.22f, 240f, 110f);
            latchCloseClip = BuildClickClip("Chihuas_DoorLatchClose", 0.26f, 160f, 75f);
        }

        private static AudioClip BuildClickClip(string name, float dur, float fStart, float fEnd)
        {
            const int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(dur * sr));
            float[] data = new float[n];
            float phase = 0f;
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float u = t / dur;
                float f = Mathf.Lerp(fStart, fEnd, u);
                phase += Mathf.PI * 2f * f / sr;
                float env = Mathf.Exp(-t * 18f);
                float thump = Mathf.Sin(phase) * env;
                float metallic = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 48f) * 0.45f;
                data[i] = Mathf.Clamp(thump * 0.7f + metallic, -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        public bool IsPlayerInInsideRange(Vector3 playerPos)
        {
            if (isOpenTarget) return false;
            // Strictly interior-only: player must be North of the exterior wall plane (inside Salón 2)
            if (playerPos.z <= insideWallPlaneZ) return false;
            float dist = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(doorCenterWorld.x, doorCenterWorld.z));
            return dist <= insideInteractRadius;
        }

        public string GetPromptText(bool isEs)
        {
            return isEs
                ? "[E] Empujar salida de emergencia (175 Azucenas)"
                : "[E] Push emergency exit (175 Azucenas)";
        }

        public bool TryOpenFromInside(Vector3 playerPos)
        {
            if (!IsPlayerInInsideRange(playerPos)) return false;
            isOpenTarget = true;
            closeCountdown = autoCloseDelaySeconds;
            if (sfxSource != null && pushBarClip != null)
            {
                sfxSource.PlayOneShot(pushBarClip);
            }
            return true;
        }

        public void SetOpenImmediateForVerification(bool open)
        {
            ResolveColliderIfMissing();
            isOpenTarget = open;
            currentLocalYaw = open ? openLocalYaw : closedLocalYaw;
            closeCountdown = open ? autoCloseDelaySeconds : 0f;
            transform.localRotation = Quaternion.Euler(0f, currentLocalYaw, 0f);
            if (doorLeafCollider != null) doorLeafCollider.enabled = !open;
            Physics.SyncTransforms();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayer>();

            Bounds thresholdBounds = new Bounds(thresholdBoxCenter, thresholdBoxSize);
            playerInThreshold = cachedPlayer != null && thresholdBounds.Contains(cachedPlayer.transform.position + Vector3.up * 0.9f);

            // Anti-pinch: if player stands in threshold while open or closing, hold/re-open immediately!
            if (playerInThreshold && (isOpenTarget || currentLocalYaw > 1f))
            {
                isOpenTarget = true;
                closeCountdown = autoCloseDelaySeconds;
            }
            else if (isOpenTarget && !playerInThreshold)
            {
                closeCountdown -= dt;
                if (closeCountdown <= 0f)
                {
                    isOpenTarget = false;
                }
            }

            float goalYaw = isOpenTarget ? openLocalYaw : closedLocalYaw;
            if (!Mathf.Approximately(currentLocalYaw, goalYaw))
            {
                currentLocalYaw = Mathf.MoveTowards(currentLocalYaw, goalYaw, swingSpeedDegPerSec * dt);
                transform.localRotation = Quaternion.Euler(0f, currentLocalYaw, 0f);
                Physics.SyncTransforms();
            }

            bool isNowClosed = Mathf.Abs(currentLocalYaw - closedLocalYaw) < 1.5f;
            if (!wasClosed && isNowClosed && sfxSource != null && latchCloseClip != null)
            {
                sfxSource.PlayOneShot(latchCloseClip);
            }
            wasClosed = isNowClosed;

            // Keep leaf collider disabled whenever open or player occupies threshold so it never pushes/traps!
            if (doorLeafCollider != null)
            {
                doorLeafCollider.enabled = isNowClosed && !playerInThreshold;
            }
        }

        private static float NormalizeYaw(float y)
        {
            y %= 360f;
            if (y > 180f) y -= 360f;
            return y;
        }
    }
}
