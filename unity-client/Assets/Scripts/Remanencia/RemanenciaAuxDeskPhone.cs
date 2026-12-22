using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Auxiliary 1990s-style vintage desk telephone placed on the laptop workstation desk (07.39).
    /// Serves strictly as an environmental discovery cue (brief procedural ring) — NOT the hotel's
    /// eventual exit telephone and completely independent of RealityBridge_PayphoneTerminal.
    /// </summary>
    public sealed class RemanenciaAuxDeskPhone : MonoBehaviour
    {
        public const float MaxAnswerDistance = 2.60f;

        [SerializeField] private AudioSource ringAudioSource;
        [SerializeField] private float ringVolume = 0.42f;

        private AudioClip proceduralRingClip;
        public int RingTriggerCount { get; private set; }
        public bool IsRinging => ringAudioSource != null && ringAudioSource.isPlaying;

        private void Awake()
        {
            EnsureAudioSource();
            EnsureAnswerCollider();
        }

        private void Start()
        {
            if (Application.isPlaying)
            {
                var coord = HotelNarrativeCoordinator.EnsureOnPhone(this);
                if (coord != null)
                {
                    coord.SyncFromProgression(allowAudibleRingOnNewTransition: true);
                }
            }
        }

        public bool IsWithinInteractionRange(Vector3 playerPosition)
        {
            return Vector3.Distance(transform.position, playerPosition) <= MaxAnswerDistance;
        }

        public string GetAnswerPromptText(bool isEs, bool isDepartureRequest = false)
        {
            if (isDepartureRequest)
            {
                return isEs
                    ? "Presiona [E] — Solicitar salida por la línea"
                    : "Press [E] — Request departure on the line";
            }
            return isEs
                ? "Presiona [E] — Contestar el teléfono"
                : "Press [E] — Answer the telephone";
        }

        public void EnsureAnswerCollider()
        {
            if (GetComponent<Collider>() != null) return;
            var box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.08f, 0f);
            box.size = new Vector3(0.32f, 0.24f, 0.30f);
        }

        private void OnDestroy()
        {
            if (proceduralRingClip != null)
            {
                if (Application.isPlaying) Destroy(proceduralRingClip);
                else DestroyImmediate(proceduralRingClip);
                proceduralRingClip = null;
            }
        }

        public void TriggerRingCue()
        {
            StartContinuousRing();
        }

        /// <summary>
        /// Starts a continuous, looping spatialized vintage telephone ring on the existing AudioSource
        /// until StopRing() is called upon entering the Housekeeping Surveillance Room.
        /// </summary>
        public void StartContinuousRing()
        {
            RingTriggerCount++;
            EnsureAudioSource();
            if (ringAudioSource == null) return;

            if (proceduralRingClip == null)
            {
                proceduralRingClip = CreateProceduralVintageRingClip();
            }

            ringAudioSource.Stop();
            ringAudioSource.clip = proceduralRingClip;
            ringAudioSource.volume = ringVolume;
            ringAudioSource.loop = true;
            ringAudioSource.Play();
        }

        public void StopRing()
        {
            if (ringAudioSource != null)
            {
                ringAudioSource.loop = false;
                ringAudioSource.Stop();
            }
        }

        public void ResetCueCountForTesting()
        {
            RingTriggerCount = 0;
            StopRing();
        }

        private void EnsureAudioSource()
        {
            if (ringAudioSource == null)
            {
                ringAudioSource = GetComponent<AudioSource>();
            }
            if (ringAudioSource == null)
            {
                ringAudioSource = gameObject.AddComponent<AudioSource>();
                ringAudioSource.playOnAwake = false;
                ringAudioSource.loop = false;
                ringAudioSource.spatialBlend = 1.0f;
                ringAudioSource.minDistance = 2.0f;
                ringAudioSource.maxDistance = 28.0f;
                ringAudioSource.rolloffMode = AudioRolloffMode.Linear;
            }
            else
            {
                // Ensure existing scene AudioSource remains spatialized and audible along the route.
                ringAudioSource.spatialBlend = 1.0f;
                if (ringAudioSource.minDistance < 2.0f) ringAudioSource.minDistance = 2.0f;
                if (ringAudioSource.maxDistance < 28.0f) ringAudioSource.maxDistance = 28.0f;
            }
        }

        /// <summary>
        /// Synthesizes an original 2.4-second North American vintage dual-tone desk bell ring
        /// (440 Hz + 480 Hz amplitude-modulated at 20 Hz, two brief bursts) with zero external assets.
        /// </summary>
        private static AudioClip CreateProceduralVintageRingClip()
        {
            const int sampleRate = 22050;
            const float durationSec = 2.4f;
            int totalSamples = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                bool inBurst1 = t >= 0.05f && t <= 0.75f;
                bool inBurst2 = t >= 1.25f && t <= 1.95f;
                if (!inBurst1 && !inBurst2) continue;

                float tone = 0.5f * (Mathf.Sin(2f * Mathf.PI * 440f * t) + Mathf.Sin(2f * Mathf.PI * 480f * t));
                float rattle = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 20f * t);
                samples[i] = tone * rattle * 0.45f;
            }

            AudioClip clip = AudioClip.Create("Remanencia_AuxDeskPhone_Ring", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
