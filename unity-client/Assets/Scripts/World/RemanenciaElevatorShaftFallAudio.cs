using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Procedural, height-scaled falling &amp; landing impact audio for the out-of-service
    /// Bay 2 elevator shaft inside Remanencia Nivel 0 (Hotel de las Palomas).
    ///
    /// Continuously scales wind-rush volume/pitch by downward speed and total drop distance,
    /// and triggers a depth-scaled concrete/metal impact thud on landing. Works automatically
    /// for any future floor height (e.g., 1st floor ~3.6m up to 7th floor ~25m+).
    /// </summary>
    public class RemanenciaElevatorShaftFallAudio : MonoBehaviour
    {
        [Header("Bay 2 Out-of-Service Shaft Bounds (World Space)")]
        public float shaftMinX = 1.15f;
        public float shaftMaxX = 3.45f;
        public float shaftMinZ = 7.05f;
        public float shaftMaxZ = 8.70f;
        public float pitFloorY = -50.00f;

        [Header("Fall Scaling Calibration")]
        [Tooltip("Drop height (meters) that maps to maximum intensity (e.g., ~7 floors at 3.6m/floor).")]
        public float maxScaleHeightMeters = 25.2f;
        [Tooltip("Minimum downward velocity (m/s) before wind-rush audio engages.")]
        public float minFallSpeedMps = 1.8f;
        [Tooltip("Minimum drop distance (meters) required to play the landing impact thud.")]
        public float minImpactHeightMeters = 1.2f;

        private AudioSource windSource;
        private AudioSource impactSource;
        private AudioClip windLoopClip;
        private AudioClip impactClip;

        private CharacterController cachedPlayerCC;
        private Transform cachedPlayerTransform;

        private bool isFallingInShaft = false;
        private float fallStartY = 0f;
        private float lastPlayerY = 0f;
        private bool hasLastPlayerY = false;

        private void Awake()
        {
            EnsureAudioReady();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (cachedPlayerTransform == null)
            {
                cachedPlayerCC = FindFirstObjectByType<CharacterController>();
                if (cachedPlayerCC != null)
                {
                    cachedPlayerTransform = cachedPlayerCC.transform;
                    lastPlayerY = cachedPlayerTransform.position.y;
                    hasLastPlayerY = true;
                }
                return;
            }

            Vector3 pos = cachedPlayerTransform.position;
            float dt = Time.deltaTime;
            if (!hasLastPlayerY || dt <= 0.0001f)
            {
                lastPlayerY = pos.y;
                hasLastPlayerY = true;
                return;
            }

            float vy = (pos.y - lastPlayerY) / dt;
            lastPlayerY = pos.y;

            bool insideShaftXZ = pos.x >= shaftMinX && pos.x <= shaftMaxX &&
                                 pos.z >= shaftMinZ && pos.z <= shaftMaxZ;
            bool insideHotelBand = pos.y >= pitFloorY - 0.5f && pos.y < -2.0f;

            if (!insideShaftXZ || !insideHotelBand)
            {
                if (isFallingInShaft)
                {
                    StopFallLoop();
                }
                return;
            }

            bool isGrounded = cachedPlayerCC != null ? cachedPlayerCC.isGrounded : (Mathf.Abs(pos.y - pitFloorY) < 0.12f);

            if (!isFallingInShaft)
            {
                if (!isGrounded && vy < -minFallSpeedMps)
                {
                    isFallingInShaft = true;
                    fallStartY = pos.y;
                    EnsureAudioReady();
                    if (windSource != null && !windSource.isPlaying)
                    {
                        windSource.volume = 0.06f;
                        windSource.pitch = 0.72f;
                        windSource.Play();
                    }
                }
                return;
            }

            float fallenMeters = Mathf.Max(0f, fallStartY - pos.y);
            if (isGrounded || vy > -0.35f)
            {
                StopFallLoop();
                if (fallenMeters >= minImpactHeightMeters)
                {
                    PlayScaledImpact(fallenMeters);
                }
                return;
            }

            // Actively falling inside Bay 2 shaft: scale wind-rush continuously by speed & height fallen
            float heightFactor = Mathf.Clamp01(fallenMeters / Mathf.Max(1f, maxScaleHeightMeters));
            float speedFactor = Mathf.Clamp01((-vy - minFallSpeedMps) / 18.0f);
            float combined = Mathf.Clamp01(speedFactor * 0.65f + heightFactor * 0.45f);

            if (windSource != null)
            {
                windSource.volume = Mathf.Lerp(0.10f, 0.92f, combined);
                windSource.pitch = Mathf.Lerp(0.72f, 1.48f, combined);
            }
        }

        private void StopFallLoop()
        {
            isFallingInShaft = false;
            if (windSource != null && windSource.isPlaying)
            {
                windSource.Stop();
            }
        }

        private void PlayScaledImpact(float fallHeightMeters)
        {
            EnsureAudioReady();
            if (impactSource == null || impactClip == null) return;

            float heightFactor = Mathf.Clamp01(fallHeightMeters / Mathf.Max(1f, maxScaleHeightMeters));
            float volume = Mathf.Lerp(0.28f, 1.0f, heightFactor);
            float pitch = Mathf.Lerp(1.20f, 0.70f, heightFactor); // Deeper, heavier thud from higher floors

            impactSource.pitch = pitch;
            impactSource.PlayOneShot(impactClip, volume);
        }

        private void EnsureAudioReady()
        {
            if (windSource == null)
            {
                windSource = gameObject.AddComponent<AudioSource>();
                windSource.playOnAwake = false;
                windSource.loop = true;
                windSource.spatialBlend = 0f;
            }
            if (impactSource == null)
            {
                impactSource = gameObject.AddComponent<AudioSource>();
                impactSource.playOnAwake = false;
                impactSource.loop = false;
                impactSource.spatialBlend = 0f;
            }
            if (windLoopClip == null)
            {
                windLoopClip = CreateShaftWindLoopClip();
                windSource.clip = windLoopClip;
            }
            if (impactClip == null)
            {
                impactClip = CreateShaftImpactClip();
            }
        }

        private static AudioClip CreateShaftWindLoopClip()
        {
            const int sr = 22050;
            const int samples = sr * 2;
            float[] data = new float[samples];
            var rng = new System.Random(1062);
            float lp1 = 0f, lp2 = 0f;
            float whistlePhase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float n = (float)rng.NextDouble() * 2f - 1f;
                // Two-pole low-pass filtered rush noise for enclosed concrete shaft airflow
                lp1 = lp1 * 0.90f + n * 0.10f;
                lp2 = lp2 * 0.88f + lp1 * 0.12f;

                whistlePhase += 2f * Mathf.PI * (145f + Mathf.Sin(t * Mathf.PI * 2f) * 18f) / sr;
                float hollow = Mathf.Sin(whistlePhase) * 0.08f;

                // Seamless loop crossfade envelope near boundaries
                float edge = Mathf.Min(i / 800f, (samples - 1 - i) / 800f, 1f);
                data[i] = Mathf.Clamp((lp2 * 2.1f + hollow) * edge, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("ElevatorShaft_WindRush_Loop", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateShaftImpactClip()
        {
            const int sr = 22050;
            const float dur = 0.65f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            var rng = new System.Random(4211);
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float subEnv = Mathf.Exp(-t * 8.5f);
                float noiseEnv = Mathf.Exp(-t * 14.0f);
                float freq = Mathf.Lerp(118f, 32f, Mathf.Clamp01(t / 0.22f));
                phase += 2f * Mathf.PI * freq / sr;

                float n = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.84f + n * 0.16f;
                float metallic = Mathf.Sin(2f * Mathf.PI * 190f * t) * Mathf.Exp(-t * 19.0f) * 0.22f;

                data[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.80f * subEnv) + (lp * 0.72f * noiseEnv) + metallic, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("ElevatorShaft_ImpactThud", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
