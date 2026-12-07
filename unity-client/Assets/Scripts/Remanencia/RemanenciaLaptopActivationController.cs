using System;
using MyVirtualCommunity.Client.Progression;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum LaptopActivationState
    {
        Dormant = 0,
        PendingDelay = 1,
        Activating = 2,
        Active = 3
    }

    /// <summary>
    /// Delayed, one-time diegetic laptop workstation activation (07.41).
    /// Responds to <see cref="ProgressionIds.FlagRemanenciaNewspaperAttended"/> after a
    /// configurable delay once the player is no longer observing the newspaper, illuminating the
    /// existing laptop display screen via a private runtime material instance and playing a brief
    /// procedural startup chime. Never touches <see cref="RemanenciaOpticalRevealSequence"/> or
    /// <see cref="RemanenciaTemporalOpticalReveal"/> and never adds Unity Light components.
    /// </summary>
    public sealed class RemanenciaLaptopActivationController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private MeshRenderer targetScreenRenderer;
        [SerializeField] private RemanenciaNewspaperAttentionDetector newspaperAttentionDetector;

        [Header("Activation Timing & Audio")]
        [SerializeField] private float activationDelaySeconds = 4.0f;
        [SerializeField] private float bootVisualDurationSeconds = 1.6f;
        [SerializeField] private bool waitUntilPlayerLooksAwayFromNewspaper = true;
        [SerializeField] private bool enableProceduralStartupAudio = true;
        [SerializeField] private float startupAudioVolume = 0.28f;
        [SerializeField] private bool autoSaveOnActivation = true;

        private LaptopActivationState state = LaptopActivationState.Dormant;
        private float delayElapsedSeconds;
        private float bootElapsed;
        private float pulsePhase;
        private bool hasSynced;

        private Material runtimeScreenMaterial;
        private AudioSource startupAudioSource;
        private AudioClip proceduralStartupClip;

        public MeshRenderer TargetScreenRenderer
        {
            get => targetScreenRenderer;
            set => targetScreenRenderer = value;
        }

        public RemanenciaNewspaperAttentionDetector NewspaperAttentionDetector
        {
            get => newspaperAttentionDetector;
            set => newspaperAttentionDetector = value;
        }

        public float ActivationDelaySeconds
        {
            get => activationDelaySeconds;
            set => activationDelaySeconds = value;
        }

        public float BootVisualDurationSeconds
        {
            get => bootVisualDurationSeconds;
            set => bootVisualDurationSeconds = value;
        }

        public bool WaitUntilPlayerLooksAwayFromNewspaper
        {
            get => waitUntilPlayerLooksAwayFromNewspaper;
            set => waitUntilPlayerLooksAwayFromNewspaper = value;
        }

        public bool EnableProceduralStartupAudio
        {
            get => enableProceduralStartupAudio;
            set => enableProceduralStartupAudio = value;
        }

        public bool AutoSaveOnActivation
        {
            get => autoSaveOnActivation;
            set => autoSaveOnActivation = value;
        }

        public LaptopActivationState State => state;
        public float DelayElapsedSeconds => delayElapsedSeconds;
        public int ActivationTriggerCount { get; private set; }
        public bool IsScreenVisuallyIlluminated =>
            state == LaptopActivationState.Activating || state == LaptopActivationState.Active;

        public event Action OnLaptopActivated;

        private void Start()
        {
            if (Application.isPlaying && !hasSynced)
            {
                SyncFromProgression();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (!hasSynced)
            {
                SyncFromProgression();
            }
            StepActivation(Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (runtimeScreenMaterial != null)
            {
                if (Application.isPlaying) Destroy(runtimeScreenMaterial);
                else DestroyImmediate(runtimeScreenMaterial);
                runtimeScreenMaterial = null;
            }
            if (proceduralStartupClip != null)
            {
                if (Application.isPlaying) Destroy(proceduralStartupClip);
                else DestroyImmediate(proceduralStartupClip);
                proceduralStartupClip = null;
            }
        }

        /// <summary>
        /// Synchronizes controller state cleanly from local progression data.
        /// Guarantees save/load between newspaper attention and laptop activation never stalls,
        /// and already-activated saves restore steady screen illumination without replaying startup.
        /// </summary>
        public void SyncFromProgression(PlayerProgressionService progression = null)
        {
            hasSynced = true;
            PlayerProgressionService svc = progression ?? PlayerProgressionService.Shared;
            bootElapsed = 0f;
            delayElapsedSeconds = 0f;

            if (svc != null && svc.HasRemanenciaLaptopActivated())
            {
                state = LaptopActivationState.Active;
                pulsePhase = 0f;
                ApplyActiveSteadyVisual(0f);
                return;
            }

            if (svc != null && svc.HasAttendedRemanenciaNewspaper())
            {
                state = LaptopActivationState.PendingDelay;
                ApplyDormantVisual();
                return;
            }

            state = LaptopActivationState.Dormant;
            ApplyDormantVisual();
        }

        /// <summary>
        /// Advances the laptop activation state machine by <paramref name="deltaTime"/> seconds.
        /// Returns true on the single frame that triggers activation.
        /// </summary>
        public bool StepActivation(
            float deltaTime,
            PlayerProgressionService progression = null,
            bool? overridePlayerAttendingNewspaper = null)
        {
            PlayerProgressionService svc = progression ?? PlayerProgressionService.Shared;

            if (state == LaptopActivationState.Dormant)
            {
                if (svc != null && svc.HasRemanenciaLaptopActivated())
                {
                    state = LaptopActivationState.Active;
                    pulsePhase = 0f;
                    ApplyActiveSteadyVisual(0f);
                    return false;
                }

                if (svc != null && svc.HasAttendedRemanenciaNewspaper())
                {
                    state = LaptopActivationState.PendingDelay;
                    delayElapsedSeconds = 0f;
                }
                else
                {
                    return false;
                }
            }

            if (state == LaptopActivationState.PendingDelay)
            {
                if (svc != null && svc.HasRemanenciaLaptopActivated())
                {
                    state = LaptopActivationState.Active;
                    pulsePhase = 0f;
                    ApplyActiveSteadyVisual(0f);
                    return false;
                }

                bool isAttending = overridePlayerAttendingNewspaper ??
                    (newspaperAttentionDetector != null && newspaperAttentionDetector.IsPlayerCurrentlyAttending);

                if (!waitUntilPlayerLooksAwayFromNewspaper || !isAttending)
                {
                    delayElapsedSeconds += Mathf.Max(0f, deltaTime);
                    if (delayElapsedSeconds >= Mathf.Max(0f, activationDelaySeconds))
                    {
                        state = LaptopActivationState.Activating;
                        bootElapsed = 0f;
                        if (svc != null)
                        {
                            svc.RecordRemanenciaLaptopActivated(autoSaveOnActivation);
                        }
                        ActivationTriggerCount++;
                        if (enableProceduralStartupAudio && Application.isPlaying)
                        {
                            PlayProceduralStartupChime();
                        }
                        ApplyBootVisual(0f);
                        OnLaptopActivated?.Invoke();
                        return true;
                    }
                }
                return false;
            }

            if (state == LaptopActivationState.Activating)
            {
                bootElapsed += Mathf.Max(0f, deltaTime);
                float t = bootVisualDurationSeconds > 0.01f
                    ? Mathf.Clamp01(bootElapsed / bootVisualDurationSeconds)
                    : 1f;
                ApplyBootVisual(t);
                if (t >= 1f)
                {
                    state = LaptopActivationState.Active;
                    pulsePhase = 0f;
                    ApplyActiveSteadyVisual(0f);
                }
                return false;
            }

            if (state == LaptopActivationState.Active)
            {
                pulsePhase += Mathf.Max(0f, deltaTime) * 1.8f;
                ApplyActiveSteadyVisual(pulsePhase);
                return false;
            }

            return false;
        }

        private Material EnsureRuntimeScreenMaterial()
        {
            if (targetScreenRenderer == null) return null;
            if (runtimeScreenMaterial == null)
            {
                Material sourceMat = targetScreenRenderer.sharedMaterial;
                if (sourceMat != null)
                {
                    runtimeScreenMaterial = new Material(sourceMat);
                }
                else
                {
                    Shader fallback = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    runtimeScreenMaterial = new Material(fallback);
                }
                runtimeScreenMaterial.name = "Backrooms_LaptopScreen_RuntimeInstance";
                targetScreenRenderer.sharedMaterial = runtimeScreenMaterial;
            }
            return runtimeScreenMaterial;
        }

        private void ApplyDormantVisual()
        {
            Material mat = EnsureRuntimeScreenMaterial();
            if (mat == null) return;

            Color dormantBase = new Color(0.04f, 0.045f, 0.055f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", dormantBase);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", dormantBase);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
        }

        private void ApplyBootVisual(float t01)
        {
            Material mat = EnsureRuntimeScreenMaterial();
            if (mat == null) return;

            Color dormantBase = new Color(0.04f, 0.045f, 0.055f, 1f);
            Color baseCol = Color.Lerp(dormantBase, Color.white, Mathf.Clamp01(t01));
            float ease = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t01));
            // Brief soft phosphor wake ripple near t=0.22 followed by steady climb
            float wakeSpike = Mathf.Exp(-Mathf.Pow((t01 - 0.22f) / 0.11f, 2f)) * 0.28f;
            float emissionIntensity = Mathf.Lerp(0.15f, 1.25f, ease) + wakeSpike;
            Color emissionCol = new Color(0.90f, 0.95f, 1.00f, 1f) * emissionIntensity;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionCol);
        }

        private void ApplyActiveSteadyVisual(float phase)
        {
            Material mat = EnsureRuntimeScreenMaterial();
            if (mat == null) return;

            float intensity = 1.18f + 0.08f * Mathf.Sin(phase);
            Color emissionCol = new Color(0.90f, 0.95f, 1.00f, 1f) * intensity;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionCol);
        }

        private void PlayProceduralStartupChime()
        {
            if (startupAudioSource == null)
            {
                startupAudioSource = GetComponent<AudioSource>();
                if (startupAudioSource == null)
                {
                    startupAudioSource = gameObject.AddComponent<AudioSource>();
                    startupAudioSource.playOnAwake = false;
                    startupAudioSource.loop = false;
                    startupAudioSource.spatialBlend = 1.0f;
                    startupAudioSource.minDistance = 2.0f;
                    startupAudioSource.maxDistance = 18.0f;
                    startupAudioSource.rolloffMode = AudioRolloffMode.Linear;
                }
            }

            if (proceduralStartupClip == null)
            {
                proceduralStartupClip = CreateProceduralStartupClip();
            }

            startupAudioSource.Stop();
            startupAudioSource.clip = proceduralStartupClip;
            startupAudioSource.volume = Mathf.Clamp01(startupAudioVolume);
            startupAudioSource.Play();
        }

        /// <summary>
        /// Synthesizes a subtle 0.75-second two-note workstation wake chime (C5 -> E5)
        /// using procedural PCM audio so zero external audio assets are required.
        /// </summary>
        private static AudioClip CreateProceduralStartupClip()
        {
            const int sampleRate = 22050;
            const float durationSec = 0.75f;
            int totalSamples = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float s = 0f;
                if (t <= 0.34f)
                {
                    float env = Mathf.Sin(Mathf.Clamp01(t / 0.34f) * Mathf.PI);
                    s += Mathf.Sin(2f * Mathf.PI * 523.25f * t) * env * 0.35f;
                }
                if (t >= 0.20f)
                {
                    float u = (t - 0.20f) / (durationSec - 0.20f);
                    float env = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * (1f - 0.35f * u);
                    s += Mathf.Sin(2f * Mathf.PI * 659.25f * t) * env * 0.38f;
                }
                samples[i] = Mathf.Clamp(s, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("Remanencia_Laptop_WakeChime", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
