using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Strict one-way camouflaged security exit door separating the North end of the
    /// hand-dug clandestine tunnel (South side, -Z) from the El Paso municipal storm-drain
    /// junction beneath E 6th Ave (North side, +Z).
    ///
    /// - Tunnel side (-Z): heavy steel door with a mechanical waist-height horizontal
    ///   push-bar / crash-bar. Pressing [E] depresses the bar, unlatches, and swings the
    ///   door outward into the El Paso storm drain so the player can exit.
    /// - Automatic one-way re-latch: as soon as the player steps clear into the El Paso
    ///   chamber (or after a short failsafe window), the door swings shut and deadbolts.
    /// - El Paso side (+Z): completely flush riveted utility panel with NO handle.
    ///   Cannot be opened from the El Paso side; attempting [E] plays a muffled metallic
    ///   knock and explains that it is sealed from inside.
    /// </summary>
    public class SewerTunnelOneWayExitDoor : MonoBehaviour
    {
        [Header("Door Rig References")]
        public Transform doorPivot;
        public BoxCollider doorBlockingCollider;
        public Transform pushBarRail;

        [Header("One-Way Geometry & Timing")]
        public float interactionRadius = 2.45f;
        public float maxLateralOffset = 1.45f;
        public float openAngleY = -98f;
        public float swingSpeedDegPerSec = 155f;
        public float autoCloseClearanceNorthZ = 1.05f;
        public float autoCloseFailsafeSeconds = 5.5f;

        private bool isOpen = false;
        private bool hasPassedToElPaso = false;
        private float currentAngleY = 0f;
        private float openElapsed = 0f;
        private float pushBarAnimTimer = 0f;
        private Vector3 pushBarBaseLocalPos;
        private bool savedPushBarBase = false;
        private Transform cachedPlayerTransform;

        private AudioSource sfxSource;
        private AudioClip pushBarOpenClip;
        private AudioClip latchCloseClip;
        private AudioClip lockedKnockClip;
        private bool audioInitialized = false;

        public bool IsOpen => isOpen;
        public float CurrentAngleY => currentAngleY;
        public bool HasClosedBehindPlayer => hasPassedToElPaso && !isOpen;

        private void Awake()
        {
            CachePushBarBase();
            ApplyDoorTransformAndCollider();
        }

        private void CachePushBarBase()
        {
            if (pushBarRail != null && !savedPushBarBase)
            {
                pushBarBaseLocalPos = pushBarRail.localPosition;
                savedPushBarBase = true;
            }
        }

        public bool IsPlayerOnTunnelSide(Vector3 playerPos)
        {
            Vector3 d = playerPos - transform.position;
            if (Mathf.Abs(d.x) > maxLateralOffset) return false;
            if (Mathf.Abs(d.y) > 2.2f) return false;
            return d.z <= -0.05f && d.z >= -interactionRadius;
        }

        public bool IsPlayerOnElPasoSide(Vector3 playerPos)
        {
            Vector3 d = playerPos - transform.position;
            if (Mathf.Abs(d.x) > maxLateralOffset) return false;
            if (Mathf.Abs(d.y) > 2.2f) return false;
            return d.z > -0.05f && d.z <= interactionRadius;
        }

        public bool IsPlayerInRange(Vector3 playerPos)
        {
            return IsPlayerOnTunnelSide(playerPos) || IsPlayerOnElPasoSide(playerPos);
        }

        public string GetPromptText(Vector3 playerPos, bool isSpanish)
        {
            if (IsPlayerOnTunnelSide(playerPos))
            {
                if (isOpen)
                {
                    return isSpanish
                        ? "Compuerta abierta — Cruza hacia el drenaje pluvial de El Paso (se cierra detrás de ti)"
                        : "Hatch open — Step into El Paso storm drain (latches shut behind you)";
                }
                return isSpanish
                    ? "[E] Empujar barra metálica — Salir al drenaje de El Paso (solo salida)"
                    : "[E] Push crash bar — Exit into El Paso storm drain (one-way)";
            }

            if (IsPlayerOnElPasoSide(playerPos))
            {
                if (isOpen)
                {
                    return isSpanish
                        ? "Compuerta cerrándose..."
                        : "Hatch closing...";
                }
                return isSpanish
                    ? "[E] Panel metálico remachado sin picaporte (sellado desde el otro lado)"
                    : "[E] Flush riveted steel panel — no handle (sealed from the other side)";
            }

            return string.Empty;
        }

        /// <summary>
        /// Attempts to interact with the door from playerPos.
        /// Returns true ONLY when unlatched from the tunnel (South) side; returns false from the
        /// El Paso (North) side so the door remains strictly one-way.
        /// </summary>
        public bool TryInteractFromPosition(Vector3 playerPos, bool playSound = true)
        {
            if (IsPlayerOnTunnelSide(playerPos))
            {
                if (!isOpen)
                {
                    isOpen = true;
                    openElapsed = 0f;
                    pushBarAnimTimer = 0.42f;
                    if (playSound) PlayOneShotSafe(pushBarOpenClip, 0.78f);
                    ApplyDoorTransformAndCollider();
                }
                return true;
            }

            if (IsPlayerOnElPasoSide(playerPos))
            {
                if (playSound && !isOpen)
                {
                    PlayOneShotSafe(lockedKnockClip, 0.72f);
                }
                return false;
            }

            return false;
        }

        /// <summary>
        /// Deterministic per-frame update (public so EditMode tests can step the door cleanly).
        /// </summary>
        public void TickDoor(float deltaSeconds, Vector3? playerPosOverride = null)
        {
            if (deltaSeconds <= 0f) return;

            CachePushBarBase();

            Vector3? playerPos = playerPosOverride;
            if (!playerPos.HasValue && Application.isPlaying)
            {
                if (cachedPlayerTransform == null)
                {
                    var fp = FindFirstObjectByType<FirstPersonPlayer>();
                    if (fp != null) cachedPlayerTransform = fp.transform;
                }
                if (cachedPlayerTransform != null) playerPos = cachedPlayerTransform.position;
            }

            // Animate waist-height mechanical push-bar depressing inward when triggered
            if (pushBarAnimTimer > 0f)
            {
                pushBarAnimTimer = Mathf.Max(0f, pushBarAnimTimer - deltaSeconds);
                if (pushBarRail != null && savedPushBarBase)
                {
                    float press = Mathf.Sin(Mathf.Clamp01(pushBarAnimTimer / 0.42f) * Mathf.PI);
                    pushBarRail.localPosition = pushBarBaseLocalPos + new Vector3(0f, 0f, 0.042f * press);
                }
            }
            else if (pushBarRail != null && savedPushBarBase && pushBarRail.localPosition != pushBarBaseLocalPos)
            {
                pushBarRail.localPosition = pushBarBaseLocalPos;
            }

            if (isOpen)
            {
                openElapsed += deltaSeconds;

                bool playerClearedNorth = playerPos.HasValue &&
                    playerPos.Value.z >= transform.position.z + autoCloseClearanceNorthZ;
                if (playerClearedNorth)
                {
                    hasPassedToElPaso = true;
                }

                // Auto-close as soon as the player steps cleanly into the El Paso storm drain,
                // or after the failsafe window if they stayed back (avoiding clipping if standing inside doorway).
                bool standingInThreshold = playerPos.HasValue &&
                    Mathf.Abs(playerPos.Value.x - transform.position.x) < 0.95f &&
                    Mathf.Abs(playerPos.Value.z - transform.position.z) < 0.75f;

                if (playerClearedNorth || (openElapsed >= autoCloseFailsafeSeconds && !standingInThreshold))
                {
                    isOpen = false;
                }
            }

            float targetAngle = isOpen ? openAngleY : 0f;
            float prevAngle = currentAngleY;
            currentAngleY = Mathf.MoveTowards(currentAngleY, targetAngle, swingSpeedDegPerSec * deltaSeconds);

            if (!isOpen && Mathf.Abs(prevAngle) > 2f && Mathf.Abs(currentAngleY) <= 0.1f)
            {
                PlayOneShotSafe(latchCloseClip, 0.80f);
            }

            ApplyDoorTransformAndCollider();
        }

        private void Update()
        {
            TickDoor(Time.deltaTime);
        }

        private void ApplyDoorTransformAndCollider()
        {
            if (doorPivot != null)
            {
                doorPivot.localRotation = Quaternion.Euler(0f, currentAngleY, 0f);
            }
            if (doorBlockingCollider != null)
            {
                // Disable blocking collider while swung clear so player walks through seamlessly
                bool blockPath = !isOpen && Mathf.Abs(currentAngleY) < 25f;
                if (doorBlockingCollider.enabled != blockPath)
                {
                    doorBlockingCollider.enabled = blockPath;
                }
            }
        }

        private void InitializeAudioIfNeeded()
        {
            if (audioInitialized || !Application.isPlaying) return;
            audioInitialized = true;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0.92f;
            sfxSource.rolloffMode = AudioRolloffMode.Logarithmic;
            sfxSource.minDistance = 2.0f;
            sfxSource.maxDistance = 18.0f;

            pushBarOpenClip = CreatePushBarOpenClip();
            latchCloseClip = CreateLatchCloseClip();
            lockedKnockClip = CreateLockedKnockClip();
        }

        private void PlayOneShotSafe(AudioClip clip, float volume)
        {
            if (!Application.isPlaying) return;
            InitializeAudioIfNeeded();
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        private static AudioClip CreatePushBarOpenClip()
        {
            int sr = 22050;
            float dur = 0.55f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            var rng = new System.Random(5651);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float clack = (t < 0.08f) ? Mathf.Exp(-t * 48f) * (Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.6f + ((float)rng.NextDouble() * 2f - 1f) * 0.4f) : 0f;
                float creak = (t >= 0.08f) ? Mathf.Exp(-(t - 0.08f) * 4.5f) * Mathf.Sin(2f * Mathf.PI * (190f + 70f * Mathf.Sin(t * 22f)) * t) * 0.25f : 0f;
                data[i] = Mathf.Clamp((clack + creak) * 0.72f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("ElPasoOneWayDoor_Open", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateLatchCloseClip()
        {
            int sr = 22050;
            float dur = 0.36f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            var rng = new System.Random(5652);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float thud = Mathf.Exp(-t * 26f) * Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.75f;
                float bolt = (t > 0.04f && t < 0.14f) ? Mathf.Exp(-(t - 0.04f) * 42f) * (((float)rng.NextDouble() * 2f - 1f) * 0.45f + Mathf.Sin(2f * Mathf.PI * 840f * t) * 0.35f) : 0f;
                data[i] = Mathf.Clamp((thud + bolt) * 0.80f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("ElPasoOneWayDoor_Latch", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateLockedKnockClip()
        {
            int sr = 22050;
            float dur = 0.28f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float k1 = Mathf.Exp(-t * 40f) * Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.65f;
                float k2 = (t > 0.12f) ? Mathf.Exp(-(t - 0.12f) * 42f) * Mathf.Sin(2f * Mathf.PI * 155f * (t - 0.12f)) * 0.55f : 0f;
                data[i] = Mathf.Clamp((k1 + k2) * 0.70f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("ElPasoOneWayDoor_Locked", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
