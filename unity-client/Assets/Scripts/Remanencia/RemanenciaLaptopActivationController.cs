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
        Active = 3,
        ShuttingDown = 4,
        Depleted = 5
    }

    public enum LaptopScreenPresentationState
    {
        Off = 0,
        Booting = 1,
        IdleDesktop = 2,
        TerminalOpen = 3,
        PoweringDown = 4
    }

    /// <summary>
    /// Unified diegetic laptop power and screen lifecycle controller (07.41 / 07.46).
    /// Manages Dormant (off/black), PendingDelay, Booting, Active (wallpaper + critical low-battery
    /// system tray), ShuttingDown (after Camila delivers the missing-leg disclosure + reading/activity
    /// window), and permanently Depleted (off/black, non-interactable, persisted across saves).
    /// Never touches <see cref="RemanenciaOpticalRevealSequence"/> or adds Unity Light components.
    /// </summary>
    public sealed class RemanenciaLaptopActivationController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private MeshRenderer targetScreenRenderer;
        [SerializeField] private RemanenciaNewspaperAttentionDetector newspaperAttentionDetector;
        [SerializeField] private RemanenciaLaptopChatController linkedChatController;

        [Header("Activation Timing & Audio")]
        [SerializeField] private float activationDelaySeconds = 4.0f;
        [SerializeField] private float bootVisualDurationSeconds = 1.6f;
        [SerializeField] private bool waitUntilPlayerLooksAwayFromNewspaper = true;
        [SerializeField] private bool enableProceduralStartupAudio = true;
        [SerializeField] private float startupAudioVolume = 0.28f;
        [SerializeField] private bool autoSaveOnActivation = true;

        [Header("Low-Battery Shutdown Timing (07.46)")]
        [SerializeField] private float minimumPostDisclosureReadingSeconds = 20.0f;
        [SerializeField] private float keyboardInactivityBeforeShutdownSeconds = 8.0f;
        [SerializeField] private float additionalReplyReadingWindowSeconds = 8.0f;
        [SerializeField] private float shutdownTransitionDurationSeconds = 0.8f;

        private LaptopActivationState state = LaptopActivationState.Dormant;
        private float delayElapsedSeconds;
        private float bootElapsed;
        private float pulsePhase;
        private bool hasSynced;
        private bool isTerminalOpen;

        private bool postDisclosureShutdownArmed;
        private float disclosureElapsedSeconds;
        private float inactivityElapsedSeconds;
        private float additionalReadingRemainingSeconds;
        private float shutdownElapsedSeconds;

        private Material runtimeScreenMaterial;
        private Texture originalBaseMap;
        private Texture originalMainTex;
        private Texture originalEmissionMap;
        private bool cachedOriginalTextures;

        private MeshRenderer taskbarOverlayRenderer;
        private Material taskbarOverlayMaterial;

        private AudioSource startupAudioSource;
        private AudioClip proceduralStartupClip;

        public MeshRenderer TargetScreenRenderer
        {
            get => targetScreenRenderer;
            set
            {
                if (targetScreenRenderer != value)
                {
                    targetScreenRenderer = value;
                    cachedOriginalTextures = false;
                }
            }
        }

        public RemanenciaNewspaperAttentionDetector NewspaperAttentionDetector
        {
            get => newspaperAttentionDetector;
            set => newspaperAttentionDetector = value;
        }

        public RemanenciaLaptopChatController LinkedChatController
        {
            get => linkedChatController;
            set => linkedChatController = value;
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

        public float MinimumPostDisclosureReadingSeconds
        {
            get => minimumPostDisclosureReadingSeconds;
            set => minimumPostDisclosureReadingSeconds = Mathf.Max(0f, value);
        }

        public float KeyboardInactivityBeforeShutdownSeconds
        {
            get => keyboardInactivityBeforeShutdownSeconds;
            set => keyboardInactivityBeforeShutdownSeconds = Mathf.Max(0f, value);
        }

        public float AdditionalReplyReadingWindowSeconds
        {
            get => additionalReplyReadingWindowSeconds;
            set => additionalReplyReadingWindowSeconds = Mathf.Max(0f, value);
        }

        public float ShutdownTransitionDurationSeconds
        {
            get => shutdownTransitionDurationSeconds;
            set => shutdownTransitionDurationSeconds = Mathf.Max(0.1f, value);
        }

        public LaptopActivationState State => state;
        public float DelayElapsedSeconds => delayElapsedSeconds;
        public int ActivationTriggerCount { get; private set; }
        public float ShutdownVisualBrightness { get; private set; } = 1f;
        public bool IsPostDisclosureShutdownArmed => postDisclosureShutdownArmed;
        public float DisclosureElapsedSeconds => disclosureElapsedSeconds;
        public float InactivityElapsedSeconds => inactivityElapsedSeconds;
        public float AdditionalReadingRemainingSeconds => additionalReadingRemainingSeconds;
        public bool IsTerminalOpen => isTerminalOpen;

        public bool IsScreenVisuallyIlluminated =>
            state == LaptopActivationState.Activating ||
            state == LaptopActivationState.Active ||
            state == LaptopActivationState.ShuttingDown;

        public LaptopScreenPresentationState ScreenState
        {
            get
            {
                switch (state)
                {
                    case LaptopActivationState.Activating:
                        return LaptopScreenPresentationState.Booting;
                    case LaptopActivationState.Active:
                        return isTerminalOpen
                            ? LaptopScreenPresentationState.TerminalOpen
                            : LaptopScreenPresentationState.IdleDesktop;
                    case LaptopActivationState.ShuttingDown:
                        return LaptopScreenPresentationState.PoweringDown;
                    default:
                        return LaptopScreenPresentationState.Off;
                }
            }
        }

        public Texture CachedWallpaperTexture => originalBaseMap != null ? originalBaseMap : originalMainTex;
        public MeshRenderer TaskbarOverlayRenderer => taskbarOverlayRenderer;
        public Material RuntimeScreenMaterial => runtimeScreenMaterial;

        public event Action OnLaptopActivated;
        public event Action OnLaptopBatteryDepleted;

        private void Awake()
        {
            if (linkedChatController == null)
            {
                linkedChatController = GetComponent<RemanenciaLaptopChatController>();
            }
        }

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
            if (taskbarOverlayMaterial != null)
            {
                if (Application.isPlaying) Destroy(taskbarOverlayMaterial);
                else DestroyImmediate(taskbarOverlayMaterial);
                taskbarOverlayMaterial = null;
            }
            if (taskbarOverlayRenderer != null)
            {
                if (Application.isPlaying) Destroy(taskbarOverlayRenderer.gameObject);
                else DestroyImmediate(taskbarOverlayRenderer.gameObject);
                taskbarOverlayRenderer = null;
            }
            if (proceduralStartupClip != null)
            {
                if (Application.isPlaying) Destroy(proceduralStartupClip);
                else DestroyImmediate(proceduralStartupClip);
                proceduralStartupClip = null;
            }
        }

        public void SetTerminalOpen(bool open)
        {
            isTerminalOpen = open && IsScreenVisuallyIlluminated;
            if (state == LaptopActivationState.Active)
            {
                SetTaskbarOverlayVisible(!isTerminalOpen, ShutdownVisualBrightness);
            }
            else if (state == LaptopActivationState.ShuttingDown)
            {
                SetTaskbarOverlayVisible(!isTerminalOpen && ShutdownVisualBrightness > 0.001f, ShutdownVisualBrightness);
            }
            else
            {
                SetTaskbarOverlayVisible(false, 0f);
            }
        }

        /// <summary>
        /// Arms the post-disclosure low-battery shutdown timer once (idempotent).
        /// Called only after the complete missing-leg disclosure has been appended and marked disclosed,
        /// or when restoring a powered-on save where disclosure already occurred without battery depletion.
        /// </summary>
        public bool NotifyMissingLegDisclosureDelivered()
        {
            if (postDisclosureShutdownArmed ||
                state == LaptopActivationState.ShuttingDown ||
                state == LaptopActivationState.Depleted)
            {
                return false;
            }

            postDisclosureShutdownArmed = true;
            disclosureElapsedSeconds = 0f;
            inactivityElapsedSeconds = 0f;
            additionalReadingRemainingSeconds = 0f;
            return true;
        }

        public void NotifyKeyboardActivity()
        {
            inactivityElapsedSeconds = 0f;
        }

        public void NotifyAssistantReplyDisplayed()
        {
            if (!postDisclosureShutdownArmed) return;
            additionalReadingRemainingSeconds = Mathf.Max(
                additionalReadingRemainingSeconds,
                Mathf.Max(0f, additionalReplyReadingWindowSeconds));
            inactivityElapsedSeconds = 0f;
        }

        /// <summary>
        /// Synchronizes controller state cleanly from local progression data.
        /// Battery depletion takes precedence over prior activation; active saves with
        /// disclosed memory but no depleted flag resume pending shutdown behavior.
        /// </summary>
        public void SyncFromProgression(PlayerProgressionService progression = null)
        {
            hasSynced = true;
            if (linkedChatController == null)
            {
                linkedChatController = GetComponent<RemanenciaLaptopChatController>();
            }

            PlayerProgressionService svc = progression ?? PlayerProgressionService.Shared;
            bootElapsed = 0f;
            delayElapsedSeconds = 0f;
            shutdownElapsedSeconds = 0f;
            postDisclosureShutdownArmed = false;
            disclosureElapsedSeconds = 0f;
            inactivityElapsedSeconds = 0f;
            additionalReadingRemainingSeconds = 0f;

            if (svc != null && svc.HasRemanenciaLaptopBatteryDepleted())
            {
                state = LaptopActivationState.Depleted;
                isTerminalOpen = false;
                ApplyOffVisual();
                return;
            }

            if (svc != null && svc.HasRemanenciaLaptopActivated())
            {
                state = LaptopActivationState.Active;
                pulsePhase = 0f;
                ApplyActiveSteadyVisual(0f);
                if (svc.HasDisclosedRemanenciaLaptopLegMemory())
                {
                    NotifyMissingLegDisclosureDelivered();
                }
                return;
            }

            if (svc != null && svc.HasAttendedRemanenciaNewspaper())
            {
                state = LaptopActivationState.PendingDelay;
                isTerminalOpen = false;
                ApplyOffVisual();
                return;
            }

            state = LaptopActivationState.Dormant;
            isTerminalOpen = false;
            ApplyOffVisual();
        }

        /// <summary>
        /// Advances the laptop power and activation state machine by <paramref name="deltaTime"/> seconds.
        /// Returns true on the single frame that triggers initial wake activation.
        /// </summary>
        public bool StepActivation(
            float deltaTime,
            PlayerProgressionService progression = null,
            bool? overridePlayerAttendingNewspaper = null,
            bool? overrideHasNonEmptyDraft = null,
            bool? overrideRequestInFlight = null)
        {
            float dt = Mathf.Max(0f, deltaTime);
            PlayerProgressionService svc = progression ?? PlayerProgressionService.Shared;

            if (svc != null && svc.HasRemanenciaLaptopBatteryDepleted())
            {
                if (state != LaptopActivationState.Depleted)
                {
                    state = LaptopActivationState.Depleted;
                    isTerminalOpen = false;
                    postDisclosureShutdownArmed = false;
                    ApplyOffVisual();
                    OnLaptopBatteryDepleted?.Invoke();
                }
                return false;
            }

            if (state == LaptopActivationState.Depleted)
            {
                return false;
            }

            if (state == LaptopActivationState.Dormant)
            {
                if (svc != null && svc.HasRemanenciaLaptopActivated())
                {
                    state = LaptopActivationState.Active;
                    pulsePhase = 0f;
                    ApplyActiveSteadyVisual(0f);
                    if (svc.HasDisclosedRemanenciaLaptopLegMemory())
                    {
                        NotifyMissingLegDisclosureDelivered();
                    }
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
                    if (svc.HasDisclosedRemanenciaLaptopLegMemory())
                    {
                        NotifyMissingLegDisclosureDelivered();
                    }
                    return false;
                }

                bool isAttending = overridePlayerAttendingNewspaper ??
                    (newspaperAttentionDetector != null && newspaperAttentionDetector.IsPlayerCurrentlyAttending);

                if (!waitUntilPlayerLooksAwayFromNewspaper || !isAttending)
                {
                    delayElapsedSeconds += dt;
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
                bootElapsed += dt;
                float t = bootVisualDurationSeconds > 0.01f
                    ? Mathf.Clamp01(bootElapsed / bootVisualDurationSeconds)
                    : 1f;
                ApplyBootVisual(t);
                if (t >= 1f)
                {
                    state = LaptopActivationState.Active;
                    pulsePhase = 0f;
                    ApplyActiveSteadyVisual(0f);
                    if (svc != null && svc.HasDisclosedRemanenciaLaptopLegMemory())
                    {
                        NotifyMissingLegDisclosureDelivered();
                    }
                }
                return false;
            }

            if (state == LaptopActivationState.Active)
            {
                pulsePhase += dt * 1.8f;
                ApplyActiveSteadyVisual(pulsePhase);

                if (postDisclosureShutdownArmed)
                {
                    disclosureElapsedSeconds += dt;
                    if (additionalReadingRemainingSeconds > 0f)
                    {
                        additionalReadingRemainingSeconds = Mathf.Max(0f, additionalReadingRemainingSeconds - dt);
                    }

                    bool hasDraft = overrideHasNonEmptyDraft ??
                        (linkedChatController != null && !string.IsNullOrWhiteSpace(linkedChatController.DraftInput));
                    bool inFlight = overrideRequestInFlight ??
                        (linkedChatController != null && linkedChatController.IsRequestInFlight);

                    if (hasDraft || inFlight)
                    {
                        inactivityElapsedSeconds = 0f;
                    }
                    else
                    {
                        inactivityElapsedSeconds += dt;
                    }

                    bool readingWindowElapsed =
                        disclosureElapsedSeconds >= Mathf.Max(0f, minimumPostDisclosureReadingSeconds) &&
                        additionalReadingRemainingSeconds <= 0f;
                    bool inactivityElapsed =
                        inactivityElapsedSeconds >= Mathf.Max(0f, keyboardInactivityBeforeShutdownSeconds);

                    if (readingWindowElapsed && inactivityElapsed && !hasDraft && !inFlight)
                    {
                        state = LaptopActivationState.ShuttingDown;
                        shutdownElapsedSeconds = 0f;
                        ApplyShutdownVisual(0f);
                    }
                }
                return false;
            }

            if (state == LaptopActivationState.ShuttingDown)
            {
                shutdownElapsedSeconds += dt;
                float duration = Mathf.Max(0.1f, shutdownTransitionDurationSeconds);
                float t = Mathf.Clamp01(shutdownElapsedSeconds / duration);
                ApplyShutdownVisual(t);
                if (t >= 1f)
                {
                    state = LaptopActivationState.Depleted;
                    isTerminalOpen = false;
                    postDisclosureShutdownArmed = false;
                    ApplyOffVisual();
                    if (svc != null)
                    {
                        svc.RecordRemanenciaLaptopBatteryDepleted(autoSave: true);
                    }
                    OnLaptopBatteryDepleted?.Invoke();
                }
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
                CacheOriginalTextures(runtimeScreenMaterial);
                targetScreenRenderer.sharedMaterial = runtimeScreenMaterial;
            }
            else if (!cachedOriginalTextures)
            {
                CacheOriginalTextures(runtimeScreenMaterial);
            }
            return runtimeScreenMaterial;
        }

        private void CacheOriginalTextures(Material mat)
        {
            if (mat == null || cachedOriginalTextures) return;
            originalBaseMap = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
            originalMainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
            originalEmissionMap = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;
            cachedOriginalTextures = true;
        }

        private void RestoreOriginalTextures(Material mat)
        {
            if (mat == null || !cachedOriginalTextures) return;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", originalBaseMap);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", originalMainTex);
            if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", originalEmissionMap);
        }

        private void ClearTextures(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", null);
            if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", null);
        }

        private void SetTaskbarOverlayVisible(bool visible, float brightness01)
        {
            if (visible && taskbarOverlayRenderer == null && targetScreenRenderer != null)
            {
                taskbarOverlayRenderer = RemanenciaLaptopTaskbarVisual.EnsureWorldSpaceTaskbarOverlay(
                    targetScreenRenderer,
                    out taskbarOverlayMaterial);
            }

            if (taskbarOverlayRenderer != null)
            {
                taskbarOverlayRenderer.enabled = visible;
                RemanenciaLaptopTaskbarVisual.ApplyOverlayBrightness(taskbarOverlayMaterial, visible ? brightness01 : 0f);
            }
        }

        private void ApplyOffVisual()
        {
            ShutdownVisualBrightness = 0f;
            SetTaskbarOverlayVisible(false, 0f);

            Material mat = EnsureRuntimeScreenMaterial();
            if (mat == null) return;

            ClearTextures(mat);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.black);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.black);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
        }

        private void ApplyBootVisual(float t01)
        {
            float clamped = Mathf.Clamp01(t01);
            ShutdownVisualBrightness = clamped;
            SetTaskbarOverlayVisible(false, 0f);

            Material mat = EnsureRuntimeScreenMaterial();
            if (mat == null) return;

            RestoreOriginalTextures(mat);
            Color baseCol = Color.Lerp(Color.black, Color.white, clamped);
            float ease = Mathf.SmoothStep(0f, 1f, clamped);
            // Brief soft phosphor wake ripple near t=0.22 followed by steady climb
            float wakeSpike = Mathf.Exp(-Mathf.Pow((clamped - 0.22f) / 0.11f, 2f)) * 0.24f;
            float emissionIntensity = Mathf.Lerp(0.0f, 1.25f, ease) + wakeSpike * ease;
            Color emissionCol = new Color(0.90f, 0.95f, 1.00f, 1f) * emissionIntensity;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionCol);
        }

        private void ApplyActiveSteadyVisual(float phase)
        {
            ShutdownVisualBrightness = 1f;
            SetTaskbarOverlayVisible(!isTerminalOpen, 1f);

            Material mat = EnsureRuntimeScreenMaterial();
            if (mat == null) return;

            RestoreOriginalTextures(mat);
            float intensity = 1.18f + 0.08f * Mathf.Sin(phase);
            Color emissionCol = new Color(0.90f, 0.95f, 1.00f, 1f) * intensity;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionCol);
        }

        private void ApplyShutdownVisual(float t01)
        {
            float clamped = Mathf.Clamp01(t01);
            float ramp = 1f - Mathf.SmoothStep(0f, 1f, clamped);
            float microFlickerDip = Mathf.Exp(-Mathf.Pow((clamped - 0.34f) / 0.055f, 2f)) * 0.22f;
            float brightness = clamped >= 0.999f ? 0f : Mathf.Clamp01(ramp - microFlickerDip);
            ShutdownVisualBrightness = brightness;

            SetTaskbarOverlayVisible(!isTerminalOpen && brightness > 0.001f, brightness);

            Material mat = EnsureRuntimeScreenMaterial();
            if (mat == null) return;

            if (brightness <= 0.001f)
            {
                ClearTextures(mat);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.black);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.black);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
                mat.DisableKeyword("_EMISSION");
                return;
            }

            RestoreOriginalTextures(mat);
            Color baseCol = Color.white * brightness;
            Color emissionCol = new Color(0.90f, 0.95f, 1.00f, 1f) * (1.18f * brightness);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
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
