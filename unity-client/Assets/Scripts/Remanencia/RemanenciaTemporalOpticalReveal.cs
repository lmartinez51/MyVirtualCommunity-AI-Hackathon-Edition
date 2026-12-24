using System;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Direct ORE-03 temporal-only Polarity optical reveal component (07.39A).
    /// Starts automatically when the scene loads and runs indefinitely at the user's
    /// selected game performance profile (30 FPS or 60 FPS) with zero FPS/VSync/pacing gating.
    /// Restores the original renderer material cleanly on disable/destroy.
    /// </summary>
    public enum OpticalRevealSurfaceRole
    {
        TemporalOpticalReveal = 0,
        HotelSurveillanceMonitor = 1
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public enum OpticalAbVariant
    {
        Gray015 = 0,
        Gray009 = 1,
        Gray011 = 2,
        Gray013 = 3,
        IsoluminantRG = 4
    }
#endif

    public sealed class RemanenciaTemporalOpticalReveal : MonoBehaviour
    {
        public const float MinValidatedDepthM = 0.150f;
        public const float MaxValidatedDepthM = 0.200f;
        public const float DefaultValidatedDepthM = 0.174f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public const int AbVariantCount = 5;
        public const float AbNeutralGrayLinear = 0.214f;
        public const float AbDefaultRedAmpD = 0.100f;
        public const float AbDefaultGreenCompK = 0.297f;
        public const float AbMaxRedAmpD = 0.214f;
        public const float AbStepCoarse = 0.010f;
        public const float AbStepFine = 0.002f;
        public const float AbRefreshRateToleranceHz = 2.5f;
        public const float AbFpsStabilityTolerance = 5.0f;
        public const int AbLowVramThresholdMb = 2560;
#endif
        public const int ValidatedFramesPerCycleN = 2;
        public const float CctvFeedAspect = 0.58f / 0.36f;
        public const float MovementSuppressionQuietSeconds = 0.750f;
        public const float RevealFadeInDurationSeconds = 0.650f;
        public const float CameraPositionMotionEpsilonSq = 1e-8f;
        public const float CameraRotationAxisDeltaEpsilonSq = 1e-9f; // ~0.0018 deg without float32 acos(1) underflow
        public const float CameraRotationMotionEpsilonDeg = 0.002f;
        public const float StickInputDeadzone = 0.15f;
        public const float MouseDeltaThresholdSq = 1e-4f;
        public const float PacingLossThresholdMultiplier = 1.35f;
        public const float PacingLossRecoverySeconds = 0.300f;
        public const float InterferencePulseDurationSeconds = 0.220f;
        public const float InterferencePulsePeakHoldSeconds = 0.070f;
        public const float LiveCalibrationMinDepthM = 0.050f;
        public const float LiveCalibrationMaxDepthM = 0.250f;
        public const float LiveCalibrationDefaultDepthM = 0.150f;
        public const float LiveCalibrationStepCoarse = 0.005f;
        public const float LiveCalibrationStepFine = 0.001f;
        public const float MaxMonitorSignalDistanceMeters = 2.00f;
        public static bool IsAnySurveillanceMonitorBlocking30Fps { get; private set; }

        [Header("Target Surface")]
        [SerializeField] private MeshRenderer targetScreenRenderer;
        [SerializeField] private Shader revealShader;
        [SerializeField] private float screenAspect = CctvFeedAspect;
        [SerializeField] private float frontFaceNormalSign = 1.0f;
        [SerializeField] private bool flipHorizontalUv = true;

        [Header("Lifecycle & Payload")]
        [SerializeField] private OpticalRevealSurfaceRole surfaceRole = OpticalRevealSurfaceRole.TemporalOpticalReveal;
        [SerializeField] private bool autoStartOnLoad = true;
        [SerializeField] private string messagePayload = "106-B";

        [Header("Progression Gate (Pista 2 -> Pista 3)")]
        [SerializeField] private bool gateOnRequiredEvidence = false;
        [SerializeField] private string requiredEvidenceId = ProgressionIds.ClueRemanenciaHotelRiemannRemains06;

        [Header("ORE-03 Validated Temporal Configuration")]
        [Range(MinValidatedDepthM, MaxValidatedDepthM)]
        [SerializeField] private float modulationDepthM = DefaultValidatedDepthM;
        [SerializeField] private float backgroundLumaSrgb = 0.50f;
        [SerializeField] private bool linearAverage = true;
        [SerializeField] private float nullTrim = 0.0f;
        [SerializeField] private int framesPerCycleN = ValidatedFramesPerCycleN;

        [Header("Diagnostics & Screen-Space Registration (07.39C / 07.39D)")]
        [SerializeField] private bool enableDiagnosticsLogging = false;
        [SerializeField] private bool enablePhasePairScreenRegistration = false;

        [Header("ORE-03 Presentation Parity & Pacing Safety")]
        [SerializeField] private bool enforceExclusiveFullscreenInPlayer = false;
        [SerializeField] private bool disableCameraHdrAndMsaaDuringReveal = true;
        [SerializeField] private bool enablePacingLossSuppression = true;
        [SerializeField] private bool enableClosingPhaseBPairLock = true;
        [SerializeField] private bool enableInterferenceMaskingPulse = true;

        [Header("Temporary Live Calibration (Developer Gate)")]
        [SerializeField] private bool enableTemporaryCalibrationKeys = false;

        private Material originalSharedMaterial;
        private bool hasCapturedOriginalMaterial;
        private Material runtimeMaterial;
        private Material poweredOffStandbyMaterial;
        private Material blankPoweredOnMaterial;
        private bool isBlankPoweredOn;
        private Texture2D runtimeMaskTexture;
        private PlayerProgressionService subscribedProgressionService;
        private bool hasStarted;
        private bool isEvidenceUnlockedActivated;
        private string appliedMessagePayload;

        private bool initialized;
        private bool revealActive;
        private long frameCounter;
        private float currentPolarity;
        private float fpsAccumTime;
        private int fpsFrameCount;
        private float measuredRenderFps;
        private float lastFrameDeltaMs;
        private string statusReason = "Inactive";
        private RemanenciaOpticalDiagnostics diagnostics;
        private bool registrationCallbackHooked;
        private bool hasCapturedPhaseAClip;
        private bool capturePhaseAOnNextRender;
        private Matrix4x4 capturedObjectToClip = Matrix4x4.identity;
        private bool isMovementSuppressed;
        private float stationaryQuietTimerSeconds;
        private bool awaitingFadeInPairStart;
        private float movementFadeInTimerSeconds = RevealFadeInDurationSeconds;
        private float pairLockedFadeGain = 1f;
        private bool hasTrackedCameraPose;
        private Vector3 lastCameraPosition;
        private Quaternion lastCameraRotation = Quaternion.identity;
        private float calibratedDepthM;
        private bool isPacingSuppressed;
        private float pacingQuietTimerSeconds;
        private int pacingSuppressionCount;
        private int consecutiveSlowPacingFrames;
        private const int RequiredConsecutiveSlowPacingFrames = 2;
        private bool showCalibrationHud;
        private float calibrationHudToastUntil;
        private GUIStyle cachedCalibrationHudStyle;
        private Camera overriddenCamera;
        private bool savedCamAllowHdr;
        private bool savedCamAllowMsaa;
        private float lastSteppedPolarity;
        private float lastSteppedEffectiveDepthM;
        private bool isClosingOrphanPhaseA;
        private bool closingFrameConsumed;
        private float closingPairDepthM;
        private int closingPairCount;
        private bool hasSuspendedApiRequests;
        private bool savedSuspendApiRequests;
        private float interferencePulseElapsedSeconds = InterferencePulseDurationSeconds;
        private bool isInterferencePulseActive;
        private float currentInterferenceStrength;
        private float interferenceSeed;
        private int interferencePulseCount;
        private bool developerCalibrationUnlocked;
        private bool hasSavedDisplayAndSync;
        private int savedVSyncCount;
        private int savedTargetFrameRate;
        private bool isPlayerInSurveillanceRoom;
        private bool isWithinMonitorSignalDistance;
        private bool isSurveillanceSignalAllowed;
        private bool hasTemp60Boost;
        private int tempBoostSavedVSync;
        private int tempBoostSavedTargetFps;
        private float focusRecoveryHoldRemainingSeconds;
        private const float FocusRecoveryHoldSeconds = 1.0f;
        private FirstPersonPlayer cachedLocalPlayer;
        public const float GhostPulseCycleSeconds = 4.00f;
        public const float GhostPulseFadeInEnd = 0.40f;
        public const float GhostPulseHoldEnd = 1.80f;
        public const float GhostPulseFadeOutEnd = 2.20f;
        private float ghostPulseCycleTimer;
        private float ghostPulsePairLockedGain;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private int abVariantIndex = (int)OpticalAbVariant.Gray015;
        private float abGrayDepthM = 0.190f;
        private float abRedAmpD = AbDefaultRedAmpD;
        private float abGreenCompK = AbDefaultGreenCompK;
        private bool abHudVisible = true;
        private bool abLowVram60FpsOptIn = false;
        private bool ab60HzWarningActive = false;
        private string abGuardWarningMessage = "";
        private float lastSteppedAbRedAmpD;
        private float closingPairAbRedAmpD;
        private GUIStyle cachedAbHudStyle;
#if UNITY_EDITOR
        private bool playModeExitHooked;
#endif
#endif

        private static readonly int PropMessageTex = Shader.PropertyToID("_MessageTex");
        private static readonly int PropModulationActive = Shader.PropertyToID("_ModulationActive");
        private static readonly int PropPolarity = Shader.PropertyToID("_Polarity");
        private static readonly int PropBgColor = Shader.PropertyToID("_BgColor");
        private static readonly int PropLowColor = Shader.PropertyToID("_LowColor");
        private static readonly int PropHighColor = Shader.PropertyToID("_HighColor");
        private static readonly int PropSurfaceAspect = Shader.PropertyToID("_SurfaceAspect");
        private static readonly int PropFrontFaceNormalSign = Shader.PropertyToID("_FrontFaceNormalSign");
        private static readonly int PropFlipX = Shader.PropertyToID("_FlipX");
        private static readonly int PropUseLockedClipMatrix = Shader.PropertyToID("_UseLockedClipMatrix");
        private static readonly int PropLockedObjectToClip = Shader.PropertyToID("_LockedObjectToClip");
        private static readonly int PropInterferenceStrength = Shader.PropertyToID("_InterferenceStrength");
        private static readonly int PropInterferenceSeed = Shader.PropertyToID("_InterferenceSeed");

        public MeshRenderer TargetScreenRenderer { get => targetScreenRenderer; set => targetScreenRenderer = value; }
        public Shader RevealShader { get => revealShader; set => revealShader = value; }
        public float ScreenAspect { get => screenAspect; set => screenAspect = value; }
        public float FrontFaceNormalSign { get => frontFaceNormalSign; set => frontFaceNormalSign = value >= 0f ? 1f : -1f; }
        public bool FlipHorizontalUv { get => flipHorizontalUv; set => flipHorizontalUv = value; }
        public bool AutoStartOnLoad { get => autoStartOnLoad; set => autoStartOnLoad = value; }
        public OpticalRevealSurfaceRole SurfaceRole { get => surfaceRole; set => surfaceRole = value; }
        public bool IsHotelSurveillanceMonitor => surfaceRole == OpticalRevealSurfaceRole.HotelSurveillanceMonitor;

        public string MessagePayload
        {
            get => messagePayload;
            set
            {
                messagePayload = value ?? string.Empty;
                if (runtimeMaskTexture != null && !string.Equals(appliedMessagePayload, messagePayload, StringComparison.Ordinal))
                {
                    RebuildMaskTexture();
                }
            }
        }

        public float ModulationDepthM
        {
            get => modulationDepthM;
            set
            {
                modulationDepthM = Mathf.Clamp(value, MinValidatedDepthM, MaxValidatedDepthM);
                calibratedDepthM = modulationDepthM;
            }
        }

        public float BackgroundLumaSrgb => backgroundLumaSrgb;
        public bool LinearAverage => linearAverage;
        public float NullTrim => nullTrim;
        public int FramesPerCycleN => framesPerCycleN;

        // Developer-readable diagnostics (observational only; never imposes restrictions)
        public bool IsInitialized => initialized;
        public bool HasRuntimeShaderAndMask => runtimeMaterial != null && runtimeMaskTexture != null;
        public bool IsRevealActive => revealActive;
        public bool IsBlankPoweredOn => isBlankPoweredOn;
        public bool IsEvidenceGated => ShouldEnforceEvidenceGate();
        public bool IsEvidenceUnlockedActivated => isEvidenceUnlockedActivated;
        public bool IsAwaitingRequiredEvidence => ShouldEnforceEvidenceGate() && !IsRequiredEvidenceRecorded();
        public string RequiredEvidenceId => string.IsNullOrEmpty(requiredEvidenceId)
            ? ProgressionIds.ClueRemanenciaHotelRiemannRemains06
            : requiredEvidenceId;
        public bool IsModulationRunning => revealActive;
        public bool IsMovementSuppressed => isMovementSuppressed;
        public bool IsPlayerInSurveillanceRoom => isPlayerInSurveillanceRoom;
        public bool IsWithinMonitorSignalDistance => isWithinMonitorSignalDistance;
        public bool IsSurveillanceSignalAllowed => isSurveillanceSignalAllowed;
        public bool HasTemp60Boost => hasTemp60Boost;
        public float StationaryQuietTimerSeconds => stationaryQuietTimerSeconds;
        public float FadeInGain => (isMovementSuppressed || isPacingSuppressed || !IsSignalGateOpen()) ? 0f : pairLockedFadeGain;
        public bool IsFadingIn => !isMovementSuppressed && !isPacingSuppressed && IsSignalGateOpen() && (awaitingFadeInPairStart || pairLockedFadeGain < 0.9999f);
        private bool IsSignalGateOpen() => !Application.isPlaying || !IsHotelSurveillanceMonitor || isSurveillanceSignalAllowed;
        public float CalibratedDepthM => revealActive ? calibratedDepthM : modulationDepthM;
        public bool IsPacingSuppressed => isPacingSuppressed;
        public int PacingSuppressionCount => pacingSuppressionCount;
        public bool ShowCalibrationHud => showCalibrationHud;
        public bool EnablePacingLossSuppression { get => enablePacingLossSuppression; set => enablePacingLossSuppression = value; }
        public bool EnforceExclusiveFullscreenInPlayer => enforceExclusiveFullscreenInPlayer;
        public bool EnableClosingPhaseBPairLock { get => enableClosingPhaseBPairLock; set => enableClosingPhaseBPairLock = value; }
        public bool EnableInterferenceMaskingPulse { get => enableInterferenceMaskingPulse; set => enableInterferenceMaskingPulse = value; }
        public bool IsClosingOrphanPhaseA => isClosingOrphanPhaseA;
        public int ClosingPairCount => closingPairCount;
        public float InterferenceStrength => currentInterferenceStrength;
        public bool IsInterferencePulseActive => isInterferencePulseActive;
        public int InterferencePulseCount => interferencePulseCount;
        public bool EnableTemporaryCalibrationKeys { get => enableTemporaryCalibrationKeys; set => enableTemporaryCalibrationKeys = value; }
        public bool IsDeveloperCalibrationUnlocked => developerCalibrationUnlocked;
        public bool IsLiveCalibrationEnabled => enableTemporaryCalibrationKeys || developerCalibrationUnlocked;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public OpticalAbVariant ActiveAbVariant => (OpticalAbVariant)Mathf.Clamp(abVariantIndex, 0, AbVariantCount - 1);
        public int ActiveAbVariantIndex => abVariantIndex;
        public float AbRedAmplitudeD => abRedAmpD;
        public float AbGreenCompensationK => abGreenCompK;
        public bool AbHudVisible => abHudVisible;
        public bool AbLowVram60FpsOptIn => abLowVram60FpsOptIn;
        public bool HasSavedDisplayAndSync => hasSavedDisplayAndSync;
        public bool IsAb60HzWarningActive => ab60HzWarningActive;
        public string AbGuardWarningMessage => abGuardWarningMessage;
        public bool IsAbSelectorActive => IsHotelSurveillanceMonitor;
        public bool IsLowVramGpu => SystemInfo.graphicsMemorySize > 0 && SystemInfo.graphicsMemorySize <= AbLowVramThresholdMb;

        public static string GetAbVariantDisplayName(OpticalAbVariant variant)
        {
            switch (variant)
            {
                case OpticalAbVariant.Gray015: return "1. Gray 0.150 (baseline)";
                case OpticalAbVariant.Gray009: return "2. Gray 0.090";
                case OpticalAbVariant.Gray011: return "3. Gray 0.110";
                case OpticalAbVariant.Gray013: return "4. Gray 0.130";
                case OpticalAbVariant.IsoluminantRG: return "5. Isoluminant R/G";
                default: return "Unknown";
            }
        }

        public static float GetAbVariantDepthM(OpticalAbVariant variant)
        {
            switch (variant)
            {
                case OpticalAbVariant.Gray015: return 0.150f;
                case OpticalAbVariant.Gray009: return 0.090f;
                case OpticalAbVariant.Gray011: return 0.110f;
                case OpticalAbVariant.Gray013: return 0.130f;
                default: return 0.150f;
            }
        }

        public static void ComputeIsoluminantPair(
            float grayLin,
            float redAmpD,
            float greenCompK,
            out Vector3 colorA,
            out Vector3 colorB)
        {
            float d = Mathf.Clamp(redAmpD, 0f, grayLin);
            float k = Mathf.Clamp01(greenCompK);
            float gOffset = d * k;
            colorA = new Vector3(
                Mathf.Clamp01(grayLin + d),
                Mathf.Clamp01(grayLin - gOffset),
                Mathf.Clamp01(grayLin));
            colorB = new Vector3(
                Mathf.Clamp01(grayLin - d),
                Mathf.Clamp01(grayLin + gOffset),
                Mathf.Clamp01(grayLin));
        }

        public static bool EvaluateAb60HzGuard(
            float refreshHz,
            float measuredFps,
            bool isLowVram,
            bool lowVramOptIn,
            out string warningMessage)
        {
            if (isLowVram && !lowVramOptIn)
            {
                warningMessage = $"LOW VRAM GPU (<={AbLowVramThresholdMb} MB): 30 FPS thermal limit active. Press Ctrl+Shift+F12 to opt-in 60 FPS for testing.";
                return true;
            }
            if (refreshHz <= 0f || Mathf.Abs(refreshHz - 60f) > AbRefreshRateToleranceHz)
            {
                warningMessage = $"REFRESH RATE {refreshHz:F1} Hz != 60 Hz (60 Hz only in Phase 1). Holding neutral gray.";
                return true;
            }
            if (measuredFps > 0f && Mathf.Abs(measuredFps - 60f) > AbFpsStabilityTolerance)
            {
                warningMessage = $"FPS {measuredFps:F1} unstable near 60 FPS (60 Hz only in Phase 1). Holding neutral gray.";
                return true;
            }
            warningMessage = "";
            return false;
        }

        public void SetAbVariant(OpticalAbVariant variant, bool logChange = true)
        {
            abVariantIndex = Mathf.Clamp((int)variant, 0, AbVariantCount - 1);
            ApplySelectedAbVariant(logChange);
        }

        public void CycleAbVariant(int delta)
        {
            int next = ((abVariantIndex + delta) % AbVariantCount + AbVariantCount) % AbVariantCount;
            abVariantIndex = next;
            ApplySelectedAbVariant(logChange: true);
        }

        public void AdjustAbRedAmpD(float delta)
        {
            abRedAmpD = Mathf.Round(Mathf.Clamp(abRedAmpD + delta, 0f, AbMaxRedAmpD) * 1000f) / 1000f;
            if (revealActive) PushUniforms();
            Debug.Log($"[Remanencia A/B] Variant 5 red amplitude d = {abRedAmpD:F3}");
        }

        public void AdjustAbGreenCompK(float delta)
        {
            abGreenCompK = Mathf.Round(Mathf.Clamp01(abGreenCompK + delta) * 1000f) / 1000f;
            if (revealActive) PushUniforms();
            Debug.Log($"[Remanencia A/B] Variant 5 green compensation k = {abGreenCompK:F3}");
        }

        public void ResetAbTestDefaults()
        {
            abVariantIndex = (int)OpticalAbVariant.Gray015;
            abRedAmpD = AbDefaultRedAmpD;
            abGreenCompK = AbDefaultGreenCompK;
            ApplySelectedAbVariant(logChange: true);
        }

        private void ApplySelectedAbVariant(bool logChange)
        {
            if (!IsAbSelectorActive) return;
            OpticalAbVariant v = ActiveAbVariant;
            if (v == OpticalAbVariant.Gray015)
            {
                calibratedDepthM = Mathf.Clamp(abGrayDepthM, LiveCalibrationMinDepthM, LiveCalibrationMaxDepthM);
            }
            else if (v != OpticalAbVariant.IsoluminantRG)
            {
                calibratedDepthM = Mathf.Clamp(GetAbVariantDepthM(v), LiveCalibrationMinDepthM, LiveCalibrationMaxDepthM);
            }
            if (revealActive)
            {
                PushUniforms();
            }
            if (logChange)
            {
                if (v == OpticalAbVariant.IsoluminantRG)
                    Debug.Log($"[Remanencia A/B] Active: {GetAbVariantDisplayName(v)} (gray={AbNeutralGrayLinear:F3}, d={abRedAmpD:F3}, k={abGreenCompK:F3})");
                else
                    Debug.Log($"[Remanencia A/B] Active: {GetAbVariantDisplayName(v)} (calibratedDepthM={calibratedDepthM:F3})");
            }
        }
#endif
        public float EffectiveModulationDepthM
        {
            get
            {
                if (isPacingSuppressed || !IsSignalGateOpen()) return 0f;
                if (isClosingOrphanPhaseA) return closingPairDepthM;
                if (isMovementSuppressed) return 0f;
                if (Application.isPlaying && IsHotelSurveillanceMonitor)
                {
                    return CalibratedDepthM * pairLockedFadeGain * ghostPulsePairLockedGain;
                }
                return CalibratedDepthM * pairLockedFadeGain;
            }
        }
        public float CurrentPolarity => currentPolarity;
        public long FrameCounter => frameCounter;
        public RemanenciaOpticalDiagnostics Diagnostics => diagnostics;
        public bool EnableDiagnosticsLogging { get => enableDiagnosticsLogging; set => enableDiagnosticsLogging = value; }
        public bool EnablePhasePairScreenRegistration
        {
            get => enablePhasePairScreenRegistration;
            set
            {
                if (enablePhasePairScreenRegistration == value) return;
                enablePhasePairScreenRegistration = value;
                if (!value)
                {
                    ResetRegistrationState();
                }
                else
                {
                    EnsureRegistrationCallbackHooked();
                    capturePhaseAOnNextRender = true;
                }
                Debug.Log($"[Remanencia 07.39D] Phase-Pair Screen Registration: {(enablePhasePairScreenRegistration ? "ON" : "OFF")}");
            }
        }
        public bool HasCapturedPhaseAClip => hasCapturedPhaseAClip;
        public Matrix4x4 CapturedObjectToClip => capturedObjectToClip;
        public float MeasuredRenderFps => measuredRenderFps;
        public float LastFrameDeltaMs => lastFrameDeltaMs;
        public string TargetRendererName => targetScreenRenderer != null ? targetScreenRenderer.name : "(none)";
        public string StatusReason => statusReason;

        public static float SrgbToLinear(float c)
        {
            c = Mathf.Clamp01(c);
            return c <= 0.04045f ? (c / 12.92f) : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
        }

        public static float LinearToSrgb(float l)
        {
            l = Mathf.Clamp01(l);
            return l <= 0.0031308f ? (l * 12.92f) : (1.055f * Mathf.Pow(l, 1.0f / 2.4f) - 0.055f);
        }

        public static void ComputeValidatedPair(
            float bgSrgb,
            float depthM,
            float nullTrimVal,
            bool useLinearAverage,
            out float bgLin,
            out float lowLin,
            out float highLin,
            out float lowSrgb,
            out float highSrgb)
        {
            bgSrgb = Mathf.Clamp(bgSrgb, 0.05f, 0.95f);
            float m = Mathf.Clamp(depthM, 0f, 1f);
            float trim = Mathf.Clamp(nullTrimVal, -0.05f, 0.05f);
            bgLin = SrgbToLinear(bgSrgb);

            if (useLinearAverage)
            {
                float centerLin = Mathf.Clamp(bgLin * (1f + trim), 0.0001f, 0.9999f);
                float maxSafeM = Mathf.Min(centerLin / Mathf.Max(bgLin, 1e-5f), (1f - centerLin) / Mathf.Max(bgLin, 1e-5f));
                float effM = Mathf.Min(m, maxSafeM);
                lowLin = Mathf.Clamp01(bgLin * (1f - effM + trim));
                highLin = Mathf.Clamp01(bgLin * (1f + effM + trim));
                lowSrgb = LinearToSrgb(lowLin);
                highSrgb = LinearToSrgb(highLin);
            }
            else
            {
                lowSrgb = Mathf.Clamp01(bgSrgb * (1f - m + trim));
                highSrgb = Mathf.Clamp01(bgSrgb * (1f + m + trim));
                lowLin = SrgbToLinear(lowSrgb);
                highLin = SrgbToLinear(highSrgb);
            }
        }

        private void Start()
        {
            hasStarted = true;
            // 07.53D: Explicit Hotel surveillance monitor role stays dark before the post-Camila badge read
            // and restores a blank powered-on screen afterwards. It never auto-starts the optical payload
            // and never depends on GameObject.name.
            if (IsHotelSurveillanceMonitor)
            {
                SyncHotelSurveillanceDisplayFromProgression();
                return;
            }

            if (!autoStartOnLoad) return;

            if (ShouldEnforceEvidenceGate())
            {
                SubscribeToProgressionGate();
                EvaluateEvidenceGateAndActivateIfReady();
            }
            else
            {
                BeginReveal();
            }
        }

        private void OnEnable()
        {
            if (IsHotelSurveillanceMonitor)
            {
                if (hasStarted)
                {
                    SyncHotelSurveillanceDisplayFromProgression();
                }
                return;
            }
            if (hasStarted && autoStartOnLoad && ShouldEnforceEvidenceGate())
            {
                SubscribeToProgressionGate();
                EvaluateEvidenceGateAndActivateIfReady();
            }
        }

        /// <summary>
        /// Evaluates persistent progression state for the Hotel surveillance monitor role
        /// without relying on GameObject.name. Stays dark before the post-Camila badge read
        /// and runs the continuous ORE-03 temporal optical reveal once persisted.
        /// </summary>
        public void SyncHotelSurveillanceDisplayFromProgression()
        {
            if (!IsHotelSurveillanceMonitor) return;
            if (Application.isPlaying &&
                PlayerProgressionService.Shared != null &&
                PlayerProgressionService.Shared.HasReadRemanenciaRiemannBadgeAfterCamila())
            {
                if (!revealActive)
                {
                    BeginReveal();
                }
            }
            else
            {
                PowerOffDisplay();
            }
        }

        private bool ShouldEnforceEvidenceGate()
        {
            return gateOnRequiredEvidence;
        }

        /// <summary>
        /// 07.53D: Powers on a blank phosphor-glow monitor display without starting temporal modulation
        /// or displaying any message/payload. Uses a safe runtime material instance.
        /// </summary>
        public void PowerOnBlankDisplay()
        {
            if (targetScreenRenderer == null)
            {
                targetScreenRenderer = GetComponent<MeshRenderer>();
            }
            if (targetScreenRenderer == null) return;
            if (!hasCapturedOriginalMaterial)
            {
                originalSharedMaterial = targetScreenRenderer.sharedMaterial;
                hasCapturedOriginalMaterial = true;
            }

            revealActive = false;
            isBlankPoweredOn = true;
            statusReason = "BlankPoweredOn";

            if (blankPoweredOnMaterial == null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
                blankPoweredOnMaterial = new Material(unlit)
                {
                    name = "Remanencia_Monitor_BlankPoweredOn_Runtime"
                };
                Color glow = new Color(0.16f, 0.24f, 0.21f, 1.0f);
                if (blankPoweredOnMaterial.HasProperty("_BaseColor")) blankPoweredOnMaterial.SetColor("_BaseColor", glow);
                if (blankPoweredOnMaterial.HasProperty("_Color")) blankPoweredOnMaterial.SetColor("_Color", glow);
            }

            targetScreenRenderer.sharedMaterial = blankPoweredOnMaterial;
        }

        /// <summary>
        /// 07.53D: Powers off the monitor to a dark standby screen using a safe runtime material instance.
        /// </summary>
        public void PowerOffDisplay()
        {
            if (targetScreenRenderer == null)
            {
                targetScreenRenderer = GetComponent<MeshRenderer>();
            }
            if (targetScreenRenderer == null) return;
            if (!hasCapturedOriginalMaterial)
            {
                originalSharedMaterial = targetScreenRenderer.sharedMaterial;
                hasCapturedOriginalMaterial = true;
            }

            revealActive = false;
            isBlankPoweredOn = false;
            statusReason = "PoweredOff";

            if (poweredOffStandbyMaterial == null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
                poweredOffStandbyMaterial = new Material(unlit)
                {
                    name = "Remanencia_Monitor_PoweredOff_Runtime"
                };
                Color dark = new Color(0.015f, 0.018f, 0.020f, 1.0f);
                if (poweredOffStandbyMaterial.HasProperty("_BaseColor")) poweredOffStandbyMaterial.SetColor("_BaseColor", dark);
                if (poweredOffStandbyMaterial.HasProperty("_Color")) poweredOffStandbyMaterial.SetColor("_Color", dark);
            }

            targetScreenRenderer.sharedMaterial = poweredOffStandbyMaterial;
            isEvidenceUnlockedActivated = false;
        }

        private bool IsRequiredEvidenceRecorded()
        {
            if (!Application.isPlaying) return false;
            return PlayerProgressionService.Shared.HasDiscoveredEvidence(RequiredEvidenceId);
        }

        private void SubscribeToProgressionGate()
        {
            if (!Application.isPlaying) return;
            PlayerProgressionService service = PlayerProgressionService.Shared;
            if (subscribedProgressionService == service) return;
            UnsubscribeFromProgressionGate();
            subscribedProgressionService = service;
            subscribedProgressionService.OnProgressionChanged += HandleProgressionChanged;
        }

        private void UnsubscribeFromProgressionGate()
        {
            if (subscribedProgressionService != null)
            {
                subscribedProgressionService.OnProgressionChanged -= HandleProgressionChanged;
                subscribedProgressionService = null;
            }
        }

        private void HandleProgressionChanged(ProgressionSaveData _)
        {
            EvaluateEvidenceGateAndActivateIfReady();
        }

        public void EvaluateEvidenceGateAndActivateIfReady()
        {
            if (!isActiveAndEnabled || !ShouldEnforceEvidenceGate()) return;

            if (IsRequiredEvidenceRecorded())
            {
                if (!revealActive)
                {
                    BeginReveal();
                }
                isEvidenceUnlockedActivated = revealActive;
            }
            else
            {
                isEvidenceUnlockedActivated = false;
                if (revealActive)
                {
                    EndReveal();
                }
                ApplyPoweredOffStandbyAppearance();
            }
        }

        public void SetEvidenceUnlockedActivatedForTest(bool activated)
        {
            isEvidenceUnlockedActivated = activated;
        }

        private void ApplyPoweredOffStandbyAppearance()
        {
            if (targetScreenRenderer == null)
            {
                targetScreenRenderer = GetComponent<MeshRenderer>();
            }
            if (targetScreenRenderer == null) return;

            CaptureOriginalMaterialIfNeeded();
            if (poweredOffStandbyMaterial == null)
            {
                // Prefer cloning the scene-referenced original material so the URP shader variant
                // is guaranteed present in standalone builds without relying on Shader.Find.
                if (originalSharedMaterial != null)
                {
                    poweredOffStandbyMaterial = new Material(originalSharedMaterial)
                    {
                        name = "Remanencia_CctvStandbyOff_RuntimeMat"
                    };
                }
                else
                {
                    Shader sh = Shader.Find("Universal Render Pipeline/Lit")
                                ?? Shader.Find("Universal Render Pipeline/Unlit")
                                ?? Shader.Find("Unlit/Color")
                                ?? Shader.Find("Standard");
                    if (sh != null)
                    {
                        poweredOffStandbyMaterial = new Material(sh)
                        {
                            name = "Remanencia_CctvStandbyOff_RuntimeMat"
                        };
                    }
                }

                if (poweredOffStandbyMaterial != null)
                {
                    Color darkScreen = new Color(0.025f, 0.028f, 0.032f, 1f);
                    if (poweredOffStandbyMaterial.HasProperty("_BaseMap"))
                    {
                        poweredOffStandbyMaterial.SetTexture("_BaseMap", null);
                    }
                    if (poweredOffStandbyMaterial.HasProperty("_MainTex"))
                    {
                        poweredOffStandbyMaterial.SetTexture("_MainTex", null);
                    }
                    if (poweredOffStandbyMaterial.HasProperty("_EmissionMap"))
                    {
                        poweredOffStandbyMaterial.SetTexture("_EmissionMap", null);
                    }
                    if (poweredOffStandbyMaterial.HasProperty("_BaseColor"))
                    {
                        poweredOffStandbyMaterial.SetColor("_BaseColor", darkScreen);
                    }
                    if (poweredOffStandbyMaterial.HasProperty("_Color"))
                    {
                        poweredOffStandbyMaterial.SetColor("_Color", darkScreen);
                    }
                    if (poweredOffStandbyMaterial.HasProperty("_EmissionColor"))
                    {
                        poweredOffStandbyMaterial.SetColor("_EmissionColor", Color.black);
                    }
                    if (poweredOffStandbyMaterial.HasProperty("_Smoothness"))
                    {
                        poweredOffStandbyMaterial.SetFloat("_Smoothness", 0.15f);
                    }
                    poweredOffStandbyMaterial.DisableKeyword("_EMISSION");
                }
            }

            if (poweredOffStandbyMaterial != null)
            {
                targetScreenRenderer.sharedMaterial = poweredOffStandbyMaterial;
            }
            statusReason = $"Inactive (awaiting {RequiredEvidenceId})";
        }

        public bool BeginReveal()
        {
            if (targetScreenRenderer == null)
            {
                targetScreenRenderer = GetComponent<MeshRenderer>();
            }
            if (targetScreenRenderer == null)
            {
                statusReason = "Missing targetScreenRenderer.";
                return false;
            }

            CaptureOriginalMaterialIfNeeded();
            EnsureRuntimeResources();
            if (runtimeMaterial == null)
            {
                statusReason = "Shader 'Remanencia/TemporalOpticalReveal' unavailable.";
                return false;
            }

            initialized = true;
            revealActive = true;
            isMovementSuppressed = false;
            stationaryQuietTimerSeconds = 0f;
            awaitingFadeInPairStart = false;
            movementFadeInTimerSeconds = RevealFadeInDurationSeconds;
            pairLockedFadeGain = 1f;
            hasTrackedCameraPose = false;
            isPacingSuppressed = false;
            pacingQuietTimerSeconds = 0f;
            consecutiveSlowPacingFrames = 0;
            pacingSuppressionCount = 0;
            lastSteppedPolarity = 0f;
            lastSteppedEffectiveDepthM = 0f;
            isClosingOrphanPhaseA = false;
            closingFrameConsumed = false;
            closingPairDepthM = 0f;
            closingPairCount = 0;
            isInterferencePulseActive = false;
            interferencePulseElapsedSeconds = InterferencePulseDurationSeconds;
            currentInterferenceStrength = 0f;
            interferenceSeed = 0f;
            interferencePulseCount = 0;
            developerCalibrationUnlocked = false;
            calibratedDepthM = modulationDepthM;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (IsAbSelectorActive)
            {
                ApplySelectedAbVariant(logChange: false);
            }
#endif
            frameCounter = 0;
            currentPolarity = 1f;
            capturePhaseAOnNextRender = true;
            hasCapturedPhaseAClip = false;
            targetScreenRenderer.sharedMaterial = runtimeMaterial;
            if (enablePhasePairScreenRegistration || enableClosingPhaseBPairLock)
            {
                EnsureRegistrationCallbackHooked();
            }
            if (Application.isPlaying && !hasSuspendedApiRequests)
            {
                savedSuspendApiRequests = ApiClient.SuspendBackgroundRequests;
                ApiClient.SuspendBackgroundRequests = true;
                hasSuspendedApiRequests = true;
            }
            if (IsHotelSurveillanceMonitor)
            {
                isPlayerInSurveillanceRoom = false;
                isWithinMonitorSignalDistance = false;
                isSurveillanceSignalAllowed = false;
                ghostPulseCycleTimer = 0f;
                ghostPulsePairLockedGain = 0f;
                IsAnySurveillanceMonitorBlocking30Fps = false;
            }
            else
            {
                ApplyStandalonePresentationParity();
            }
            ApplyCameraOptimizationIfNeeded();
            statusReason = $"Active indefinitely (N={framesPerCycleN}, m={calibratedDepthM:F3}, target={targetScreenRenderer.name})";
            PushUniforms();

            if (enableDiagnosticsLogging)
            {
                if (diagnostics == null)
                {
                    diagnostics = new RemanenciaOpticalDiagnostics();
                }
                diagnostics.StartSession(this);
            }

            Debug.Log(
                $"[Remanencia 07.39A] Temporal reveal active on '{targetScreenRenderer.name}' | " +
                $"msg='{messagePayload}', m={modulationDepthM:F3}, N={framesPerCycleN}, LinearAvg={linearAverage}, " +
                $"FrontSign={frontFaceNormalSign:+0;-0}, Aspect={screenAspect:F4}, " +
                $"vSync={QualitySettings.vSyncCount}, targetFPS={Application.targetFrameRate}.");
            return true;
        }

        public void EndReveal()
        {
            bool wasActive = revealActive;
            if (wasActive && enableDiagnosticsLogging)
            {
                diagnostics?.StopAndFlush(this);
            }
            revealActive = false;
            isMovementSuppressed = false;
            stationaryQuietTimerSeconds = 0f;
            awaitingFadeInPairStart = false;
            movementFadeInTimerSeconds = RevealFadeInDurationSeconds;
            pairLockedFadeGain = 1f;
            hasTrackedCameraPose = false;
            isPacingSuppressed = false;
            pacingQuietTimerSeconds = 0f;
            consecutiveSlowPacingFrames = 0;
            lastSteppedPolarity = 0f;
            lastSteppedEffectiveDepthM = 0f;
            isClosingOrphanPhaseA = false;
            closingFrameConsumed = false;
            closingPairDepthM = 0f;
            isInterferencePulseActive = false;
            interferencePulseElapsedSeconds = InterferencePulseDurationSeconds;
            currentInterferenceStrength = 0f;
            showCalibrationHud = false;
            calibrationHudToastUntil = 0f;
            developerCalibrationUnlocked = false;
            currentPolarity = 0f;
            isPlayerInSurveillanceRoom = false;
            isWithinMonitorSignalDistance = false;
            isSurveillanceSignalAllowed = false;
            ghostPulseCycleTimer = 0f;
            ghostPulsePairLockedGain = 0f;
            if (IsHotelSurveillanceMonitor)
            {
                IsAnySurveillanceMonitorBlocking30Fps = false;
            }
            statusReason = "Inactive";
            RestoreCameraOptimization();
            RestoreSurveillanceRoomFramerateBoost();
            RestoreStandalonePresentationParity();
            if (hasSuspendedApiRequests)
            {
                ApiClient.SuspendBackgroundRequests = savedSuspendApiRequests;
                hasSuspendedApiRequests = false;
            }
            ResetRegistrationState();
            UnhookRegistrationCallback();
            RestoreOriginalMaterial();
            if (wasActive)
            {
                Debug.Log($"[Remanencia 07.39A] Temporal reveal stopped and original material restored on '{TargetRendererName}'.");
            }
        }

        /// <summary>
        /// Advances one rendered frame of N=2 polarity alternation with zero FPS/pacing gating.
        /// </summary>
        public void StepFrame(float unscaledDeltaTime)
        {
            if (!revealActive) return;

            if (isClosingOrphanPhaseA && closingFrameConsumed)
            {
                isClosingOrphanPhaseA = false;
                closingFrameConsumed = false;
                closingPairDepthM = 0f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                closingPairAbRedAmpD = 0f;
#endif
            }

            lastFrameDeltaMs = unscaledDeltaTime * 1000f;
            fpsAccumTime += unscaledDeltaTime;
            fpsFrameCount++;
            if (fpsAccumTime >= 0.5f)
            {
                measuredRenderFps = fpsFrameCount / Mathf.Max(0.001f, fpsAccumTime);
                fpsAccumTime = 0f;
                fpsFrameCount = 0;
            }

            frameCounter++;
            int n = Mathf.Max(2, framesPerCycleN);
            int halfN = Math.Max(1, n / 2);
            int phaseStep = (int)(frameCounter % n);
            currentPolarity = (phaseStep < halfN) ? 1f : -1f;

            if (isClosingOrphanPhaseA)
            {
                currentPolarity = -1f;
                closingFrameConsumed = true;
                AdvanceInterferencePulse(unscaledDeltaTime);
                PushUniforms();
                lastSteppedPolarity = -1f;
                lastSteppedEffectiveDepthM = 0f;
            }
            else
            {
                if (isMovementSuppressed || !IsSignalGateOpen())
                {
                    pairLockedFadeGain = 0f;
                    ghostPulseCycleTimer = 0f;
                    ghostPulsePairLockedGain = 0f;
                }
                else if (awaitingFadeInPairStart)
                {
                    if (phaseStep == 0)
                    {
                        awaitingFadeInPairStart = false;
                        movementFadeInTimerSeconds = Mathf.Min(
                            RevealFadeInDurationSeconds,
                            movementFadeInTimerSeconds + Mathf.Max(0f, unscaledDeltaTime));
                        float t = RevealFadeInDurationSeconds > 1e-5f
                            ? Mathf.Clamp01(movementFadeInTimerSeconds / RevealFadeInDurationSeconds)
                            : 1f;
                        pairLockedFadeGain = Mathf.SmoothStep(0f, 1f, t);
                    }
                    else
                    {
                        pairLockedFadeGain = 0f;
                    }
                }
                else if (pairLockedFadeGain < 1f)
                {
                    movementFadeInTimerSeconds = Mathf.Min(
                        RevealFadeInDurationSeconds,
                        movementFadeInTimerSeconds + Mathf.Max(0f, unscaledDeltaTime));
                    if (phaseStep == 0)
                    {
                        float t = RevealFadeInDurationSeconds > 1e-5f
                            ? Mathf.Clamp01(movementFadeInTimerSeconds / RevealFadeInDurationSeconds)
                            : 1f;
                        pairLockedFadeGain = Mathf.SmoothStep(0f, 1f, t);
                    }
                }

                if (enablePhasePairScreenRegistration && phaseStep == 0)
                {
                    capturePhaseAOnNextRender = true;
                }
                if (Application.isPlaying && IsHotelSurveillanceMonitor)
                {
                    if (isPacingSuppressed || isMovementSuppressed || !IsSignalGateOpen())
                    {
                        ghostPulseCycleTimer = 0f;
                        ghostPulsePairLockedGain = 0f;
                    }
                    else
                    {
                        ghostPulseCycleTimer += Mathf.Max(0f, unscaledDeltaTime);
                        if (ghostPulseCycleTimer >= GhostPulseCycleSeconds)
                        {
                            ghostPulseCycleTimer -= GhostPulseCycleSeconds;
                        }
                        if (phaseStep == 0)
                        {
                            if (ghostPulseCycleTimer < GhostPulseFadeInEnd)
                            {
                                ghostPulsePairLockedGain = Mathf.SmoothStep(0f, 1f, ghostPulseCycleTimer / GhostPulseFadeInEnd);
                            }
                            else if (ghostPulseCycleTimer < GhostPulseHoldEnd)
                            {
                                ghostPulsePairLockedGain = 1f;
                            }
                            else if (ghostPulseCycleTimer < GhostPulseFadeOutEnd)
                            {
                                float u = (ghostPulseCycleTimer - GhostPulseHoldEnd) / (GhostPulseFadeOutEnd - GhostPulseHoldEnd);
                                ghostPulsePairLockedGain = 1f - Mathf.SmoothStep(0f, 1f, u);
                            }
                            else
                            {
                                ghostPulsePairLockedGain = 0f;
                            }
                        }
                    }
                }
                AdvanceInterferencePulse(unscaledDeltaTime);
                PushUniforms();
                lastSteppedPolarity = currentPolarity;
                lastSteppedEffectiveDepthM = EffectiveModulationDepthM;
            }

            if (enableDiagnosticsLogging)
            {
                diagnostics?.RecordFrameSample(unscaledDeltaTime, currentPolarity, this);
            }
        }

        private void Update()
        {
            ApplyCameraOptimizationIfNeeded();
            PollRegistrationShortcut();
            PollTemporaryCalibrationShortcuts();
            if (enableDiagnosticsLogging)
            {
                diagnostics?.PollDisplayModeShortcuts(this);
            }
        }

        private void LateUpdate()
        {
            ApplyCameraOptimizationIfNeeded();
            UpdateSurveillanceRoomStateAndGuards();
            bool hasMotion = SampleCurrentPlayerMoveOrLookInput() || SampleCurrentCameraPoseMotion();
            UpdateMovementSuppression(hasMotion, Time.unscaledDeltaTime);
            UpdatePacingSuppression(Time.unscaledDeltaTime);
            StepFrame(Time.unscaledDeltaTime);
        }

        public static bool IsConfiguredFor30Fps(int vSyncCount, int targetFps)
        {
            return vSyncCount >= 2 || (targetFps > 0 && targetFps <= 30);
        }

        private void UpdateSurveillanceRoomStateAndGuards()
        {
            if (!Application.isPlaying || !revealActive || !IsHotelSurveillanceMonitor) return;
            Camera cam = overriddenCamera != null ? overriddenCamera : Camera.main;
            if (cam == null) return;

            Vector3 camPos = cam.transform.position;
            bool insideNow = RemanenciaThresholdOfTrustTrigger.IsInsideSurveillanceRoom(camPos);

            if (insideNow != isPlayerInSurveillanceRoom)
            {
                isPlayerInSurveillanceRoom = insideNow;
                IsAnySurveillanceMonitorBlocking30Fps = insideNow;
                if (insideNow)
                {
                    // Option A: boost to 60 FPS ONLY if currently configured for 30 FPS.
                    // If already at 60 FPS, do absolutely nothing.
                    if (!hasTemp60Boost && IsConfiguredFor30Fps(QualitySettings.vSyncCount, Application.targetFrameRate))
                    {
                        tempBoostSavedVSync = QualitySettings.vSyncCount;
                        tempBoostSavedTargetFps = Application.targetFrameRate;
                        hasTemp60Boost = true;
#if UNITY_EDITOR
                        if (!playModeExitHooked)
                        {
                            UnityEditor.EditorApplication.playModeStateChanged += HandleEditorPlayModeStateChanged;
                            playModeExitHooked = true;
                        }
#endif
                        QualitySettings.vSyncCount = 1;
                        Application.targetFrameRate = -1;
                        Debug.Log("[Remanencia] Surveillance room entered from 30 FPS: temporary 60 FPS boost enabled (PlayerPrefs untouched).");
                    }
                }
                else
                {
                    RestoreSurveillanceRoomFramerateBoost();
                }
            }
            else if (insideNow)
            {
                IsAnySurveillanceMonitorBlocking30Fps = true;
            }

            Vector3 monitorPos = targetScreenRenderer != null ? targetScreenRenderer.transform.position : transform.position;
            float distSq = (camPos - monitorPos).sqrMagnitude;
            isWithinMonitorSignalDistance = distSq <= (MaxMonitorSignalDistanceMeters * MaxMonitorSignalDistanceMeters);

            if (!Application.isFocused)
            {
                focusRecoveryHoldRemainingSeconds = FocusRecoveryHoldSeconds;
            }
            else if (focusRecoveryHoldRemainingSeconds > 0f)
            {
                focusRecoveryHoldRemainingSeconds = Mathf.Max(0f, focusRecoveryHoldRemainingSeconds - Time.unscaledDeltaTime);
            }

            if (cachedLocalPlayer == null)
            {
                cachedLocalPlayer = cam.GetComponentInParent<FirstPersonPlayer>();
            }
            bool isPauseMenuOpen = cachedLocalPlayer != null && cachedLocalPlayer.IsPauseMenuOpen;

            // Signal allowed strictly inside room, within 2.0m proximity, at 60 FPS, focused,
            // settled for 1.0s after regaining focus, and not in PauseMenu.
            bool allowSignal = insideNow &&
                               isWithinMonitorSignalDistance &&
                               !IsConfiguredFor30Fps(QualitySettings.vSyncCount, Application.targetFrameRate) &&
                               Application.isFocused &&
                               focusRecoveryHoldRemainingSeconds <= 0f &&
                               !isPauseMenuOpen;

            if (allowSignal != isSurveillanceSignalAllowed)
            {
                isSurveillanceSignalAllowed = allowSignal;
                if (allowSignal)
                {
                    awaitingFadeInPairStart = true;
                    movementFadeInTimerSeconds = 0f;
                    pairLockedFadeGain = 0f;
                }
                else
                {
                    isClosingOrphanPhaseA = false;
                    closingFrameConsumed = false;
                    pairLockedFadeGain = 0f;
                }
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!revealActive || !IsHotelSurveillanceMonitor) return;
            // Subtle neutral gray while unfocused or during the 1.0s settle after regaining focus.
            focusRecoveryHoldRemainingSeconds = FocusRecoveryHoldSeconds;
            isSurveillanceSignalAllowed = false;
            isClosingOrphanPhaseA = false;
            closingFrameConsumed = false;
            awaitingFadeInPairStart = true;
            movementFadeInTimerSeconds = 0f;
            pairLockedFadeGain = 0f;
            PushUniforms();
        }

        private void RestoreSurveillanceRoomFramerateBoost()
        {
            if (!hasTemp60Boost) return;
            QualitySettings.vSyncCount = tempBoostSavedVSync;
            Application.targetFrameRate = tempBoostSavedTargetFps;
            hasTemp60Boost = false;
            Debug.Log($"[Remanencia] Surveillance room exited: restored vSync={tempBoostSavedVSync}, targetFPS={tempBoostSavedTargetFps}.");
        }

        /// <summary>
        /// Evaluates keyboard WASD/arrows, controller left/right sticks, and locked mouse look.
        /// Ignores unlocked cursor UI movement and camera smoothing/bob/breathing.
        /// </summary>
        public static bool DetectMoveOrLookInput(
            Vector2 keyboardMove,
            Vector2 controllerMove,
            Vector2 mouseLookDelta,
            bool cursorLockedForLook,
            Vector2 controllerLook)
        {
            float deadzoneSq = StickInputDeadzone * StickInputDeadzone;
            if (keyboardMove.sqrMagnitude > 1e-4f) return true;
            if (controllerMove.sqrMagnitude > deadzoneSq) return true;
            if (cursorLockedForLook && mouseLookDelta.sqrMagnitude > MouseDeltaThresholdSq) return true;
            if (controllerLook.sqrMagnitude > deadzoneSq) return true;
            return false;
        }

        private static bool SampleCurrentPlayerMoveOrLookInput()
        {
#if ENABLE_INPUT_SYSTEM
            Vector2 kbMove = Vector2.zero;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbMove.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbMove.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbMove.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbMove.x -= 1f;
            }

            Vector2 gpMove = Vector2.zero;
            Vector2 gpLook = Vector2.zero;
            Gamepad gp = Gamepad.current;
            if (gp != null)
            {
                gpMove = gp.leftStick.ReadValue();
                gpLook = gp.rightStick.ReadValue();
            }

            Vector2 mouseDelta = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
            bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
            if (DetectMoveOrLookInput(kbMove, gpMove, mouseDelta, cursorLocked, gpLook))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                Vector2 legacyMove = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                bool legacyLocked = Cursor.lockState == CursorLockMode.Locked;
                Vector2 legacyMouse = legacyLocked ? new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) : Vector2.zero;
                if (DetectMoveOrLookInput(legacyMove, Vector2.zero, legacyMouse, legacyLocked, Vector2.zero))
                {
                    return true;
                }
            }
            catch
            {
                // Ignore if Legacy Input Manager is inactive
            }
#endif
            return false;
        }

        public static bool DetectCameraPoseMotion(Vector3 prevPos, Quaternion prevRot, Vector3 currPos, Quaternion currRot)
        {
            if ((currPos - prevPos).sqrMagnitude > CameraPositionMotionEpsilonSq) return true;
            Vector3 prevFwd = prevRot * Vector3.forward;
            Vector3 currFwd = currRot * Vector3.forward;
            if ((currFwd - prevFwd).sqrMagnitude > CameraRotationAxisDeltaEpsilonSq) return true;
            Vector3 prevUp = prevRot * Vector3.up;
            Vector3 currUp = currRot * Vector3.up;
            if ((currUp - prevUp).sqrMagnitude > CameraRotationAxisDeltaEpsilonSq) return true;
            return Quaternion.Angle(prevRot, currRot) > CameraRotationMotionEpsilonDeg;
        }

        private bool SampleCurrentCameraPoseMotion()
        {
            Camera cam = overriddenCamera != null ? overriddenCamera : Camera.main;
            if (cam == null) return false;

            Vector3 pos = cam.transform.position;
            Quaternion rot = cam.transform.rotation;
            if (!hasTrackedCameraPose)
            {
                lastCameraPosition = pos;
                lastCameraRotation = rot;
                hasTrackedCameraPose = true;
                return false;
            }

            bool moved = DetectCameraPoseMotion(lastCameraPosition, lastCameraRotation, pos, rot);
            lastCameraPosition = pos;
            lastCameraRotation = rot;
            return moved;
        }

        /// <summary>
        /// Immediately suppresses optical modulation depth to runtime 0 on move/look input or camera motion,
        /// waits 750 ms of continuous stillness, then schedules a pair-locked smooth fade-in over 650 ms.
        /// </summary>
        public void UpdateMovementSuppression(bool hasMoveOrLookInput, float unscaledDeltaTime)
        {
            if (isClosingOrphanPhaseA && closingFrameConsumed)
            {
                isClosingOrphanPhaseA = false;
                closingFrameConsumed = false;
                closingPairDepthM = 0f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                closingPairAbRedAmpD = 0f;
#endif
            }

            if (hasMoveOrLookInput)
            {
                if (!isMovementSuppressed && !isPacingSuppressed && lastSteppedEffectiveDepthM > 1e-4f)
                {
                    TriggerInterferencePulse();
                }
                if (!isMovementSuppressed &&
                    !isPacingSuppressed &&
                    enableClosingPhaseBPairLock &&
                    !isClosingOrphanPhaseA &&
                    lastSteppedPolarity > 0f &&
                    lastSteppedEffectiveDepthM > 1e-5f)
                {
                    isClosingOrphanPhaseA = true;
                    closingFrameConsumed = false;
                    closingPairDepthM = lastSteppedEffectiveDepthM;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    closingPairAbRedAmpD = lastSteppedAbRedAmpD;
#endif
                    closingPairCount++;
                }
                isMovementSuppressed = true;
                stationaryQuietTimerSeconds = 0f;
                awaitingFadeInPairStart = false;
                movementFadeInTimerSeconds = 0f;
                pairLockedFadeGain = 0f;
            }
            else if (isMovementSuppressed)
            {
                stationaryQuietTimerSeconds += Mathf.Max(0f, unscaledDeltaTime);
                if (stationaryQuietTimerSeconds >= MovementSuppressionQuietSeconds)
                {
                    isMovementSuppressed = false;
                    stationaryQuietTimerSeconds = 0f;
                    awaitingFadeInPairStart = true;
                    movementFadeInTimerSeconds = 0f;
                    pairLockedFadeGain = 0f;
                }
            }
        }

        public void TriggerInterferencePulse()
        {
            if (!enableInterferenceMaskingPulse || !revealActive) return;
            isInterferencePulseActive = true;
            interferencePulseElapsedSeconds = 0f;
            currentInterferenceStrength = 1f;
            interferencePulseCount++;
            interferenceSeed += 1.37f;
        }

        private void AdvanceInterferencePulse(float unscaledDeltaTime)
        {
            if (!isInterferencePulseActive)
            {
                currentInterferenceStrength = 0f;
                return;
            }

            interferenceSeed += 1.0f;
            if (interferencePulseElapsedSeconds <= InterferencePulsePeakHoldSeconds)
            {
                currentInterferenceStrength = 1f;
            }
            else
            {
                float decaySpan = Mathf.Max(0.001f, InterferencePulseDurationSeconds - InterferencePulsePeakHoldSeconds);
                float u = Mathf.Clamp01((interferencePulseElapsedSeconds - InterferencePulsePeakHoldSeconds) / decaySpan);
                currentInterferenceStrength = 1f - Mathf.SmoothStep(0f, 1f, u);
            }

            interferencePulseElapsedSeconds += Mathf.Max(0f, unscaledDeltaTime);
            if (interferencePulseElapsedSeconds >= InterferencePulseDurationSeconds)
            {
                isInterferencePulseActive = false;
                currentInterferenceStrength = 0f;
            }
        }

        /// <summary>
        /// Suppresses optical modulation to neutral gray after 2 consecutive slow frames exceeding
        /// 1.35x expected interval (without firing the movement-only interference glitch), holds
        /// neutral until 300 ms of clean frames elapse, then resumes smoothly with pair-locked fade-in.
        /// </summary>
        public void UpdatePacingSuppression(float unscaledDeltaTime)
        {
            if (!enablePacingLossSuppression)
            {
                isPacingSuppressed = false;
                pacingQuietTimerSeconds = 0f;
                consecutiveSlowPacingFrames = 0;
                return;
            }

            bool is30Profile = QualitySettings.vSyncCount >= 2 || (Application.targetFrameRate > 0 && Application.targetFrameRate <= 30);
            float expectedSec = is30Profile ? (1f / 30f) : (1f / 60f);

            if (unscaledDeltaTime > expectedSec * PacingLossThresholdMultiplier)
            {
                consecutiveSlowPacingFrames++;
                pacingQuietTimerSeconds = 0f;
                if (consecutiveSlowPacingFrames >= RequiredConsecutiveSlowPacingFrames)
                {
                    if (!isPacingSuppressed)
                    {
                        pacingSuppressionCount++;
                    }
                    isPacingSuppressed = true;
                    isClosingOrphanPhaseA = false;
                    closingFrameConsumed = false;
                    awaitingFadeInPairStart = true;
                    movementFadeInTimerSeconds = 0f;
                    pairLockedFadeGain = 0f;
                }
            }
            else
            {
                consecutiveSlowPacingFrames = 0;
                if (isPacingSuppressed)
                {
                    pacingQuietTimerSeconds += Mathf.Max(0f, unscaledDeltaTime);
                    int n = Mathf.Max(2, framesPerCycleN);
                    bool nextIsPhaseA = ((frameCounter + 1) % n) == 0;
                    if (pacingQuietTimerSeconds >= PacingLossRecoverySeconds && nextIsPhaseA)
                    {
                        isPacingSuppressed = false;
                        pacingQuietTimerSeconds = 0f;
                        awaitingFadeInPairStart = true;
                        movementFadeInTimerSeconds = 0f;
                        pairLockedFadeGain = 0f;
                    }
                }
            }
        }

        public void SetCalibrationDepthM(float newDepthM)
        {
            float clamped = Mathf.Clamp(newDepthM, LiveCalibrationMinDepthM, LiveCalibrationMaxDepthM);
            float rounded = Mathf.Round(clamped * 1000f) / 1000f;
            calibratedDepthM = rounded;
            if (revealActive)
            {
                PushUniforms();
                calibrationHudToastUntil = Time.unscaledTime + 3.5f;
            }
            Debug.Log($"[Remanencia Calibration] Depth m = {calibratedDepthM:F3} (Effective={EffectiveModulationDepthM:F3})");
        }

        public void AdjustCalibrationDepthM(float delta)
        {
            SetCalibrationDepthM(CalibratedDepthM + delta);
        }

        public void SetDeveloperCalibrationUnlocked(bool unlocked)
        {
            developerCalibrationUnlocked = unlocked;
            if (unlocked)
            {
                showCalibrationHud = true;
                calibrationHudToastUntil = Time.unscaledTime + 4.0f;
                Debug.Log("[Remanencia Dev] Live optical calibration UNLOCKED (Ctrl+Alt+Shift+O).");
            }
            else
            {
                showCalibrationHud = false;
                calibrationHudToastUntil = 0f;
                Debug.Log("[Remanencia Dev] Live optical calibration LOCKED.");
            }
        }

        private void ApplyStandalonePresentationParity()
        {
#if UNITY_EDITOR
            if (!IsAbSelectorActive)
            {
                return;
            }
            if (!hasSavedDisplayAndSync)
            {
                savedVSyncCount = QualitySettings.vSyncCount;
                savedTargetFrameRate = Application.targetFrameRate;
                hasSavedDisplayAndSync = true;
            }
            if (!playModeExitHooked)
            {
                UnityEditor.EditorApplication.playModeStateChanged += HandleEditorPlayModeStateChanged;
                playModeExitHooked = true;
            }
            if (IsLowVramGpu && !abLowVram60FpsOptIn)
            {
                // Thermal safety: never silently override 30 FPS on <= 2.5 GB VRAM GPUs.
                return;
            }
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
#elif DEVELOPMENT_BUILD
            if (!hasSavedDisplayAndSync)
            {
                savedVSyncCount = QualitySettings.vSyncCount;
                savedTargetFrameRate = Application.targetFrameRate;
                hasSavedDisplayAndSync = true;
            }
            if (IsAbSelectorActive && IsLowVramGpu && !abLowVram60FpsOptIn)
            {
                // Thermal safety: never silently override 30 FPS on <= 2.5 GB VRAM GPUs.
                return;
            }
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
#else
            if (!hasSavedDisplayAndSync)
            {
                savedVSyncCount = QualitySettings.vSyncCount;
                savedTargetFrameRate = Application.targetFrameRate;
                hasSavedDisplayAndSync = true;
            }
            // Keep pure 60 Hz VSync pacing without forcing ExclusiveFullScreen
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
#endif
        }

        private void RestoreStandalonePresentationParity()
        {
#if UNITY_EDITOR
            if (playModeExitHooked)
            {
                UnityEditor.EditorApplication.playModeStateChanged -= HandleEditorPlayModeStateChanged;
                playModeExitHooked = false;
            }
#endif
            if (!hasSavedDisplayAndSync) return;
            QualitySettings.vSyncCount = savedVSyncCount;
            Application.targetFrameRate = savedTargetFrameRate;
            hasSavedDisplayAndSync = false;
        }

#if UNITY_EDITOR
        private void HandleEditorPlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode)
            {
                IsAnySurveillanceMonitorBlocking30Fps = false;
                RestoreSurveillanceRoomFramerateBoost();
                RestoreStandalonePresentationParity();
            }
        }
#endif

        private void ApplyCameraOptimizationIfNeeded()
        {
            if (!Application.isPlaying || !disableCameraHdrAndMsaaDuringReveal || !revealActive || overriddenCamera != null)
            {
                return;
            }
            Camera cam = Camera.main;
            if (cam == null) return;
            overriddenCamera = cam;
            savedCamAllowHdr = cam.allowHDR;
            savedCamAllowMsaa = cam.allowMSAA;
            cam.allowHDR = false;
            cam.allowMSAA = false;
        }

        private void RestoreCameraOptimization()
        {
            if (overriddenCamera == null) return;
            overriddenCamera.allowHDR = savedCamAllowHdr;
            overriddenCamera.allowMSAA = savedCamAllowMsaa;
            overriddenCamera = null;
        }

        private void PollTemporaryCalibrationShortcuts()
        {
            if (!revealActive) return;
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            bool alt = kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
            bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

            if (ctrl && alt && shift && kb.oKey.wasPressedThisFrame)
            {
                SetDeveloperCalibrationUnlocked(!developerCalibrationUnlocked);
                return;
            }

            if (!IsLiveCalibrationEnabled) return;

            float step = shift ? LiveCalibrationStepFine : LiveCalibrationStepCoarse;

            if (kb.f6Key.wasPressedThisFrame || kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame)
            {
                AdjustCalibrationDepthM(-step);
            }
            else if (kb.f7Key.wasPressedThisFrame || kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame)
            {
                AdjustCalibrationDepthM(step);
            }
            else if (kb.f8Key.wasPressedThisFrame)
            {
                SetCalibrationDepthM(LiveCalibrationDefaultDepthM);
            }
            else if (kb.f5Key.wasPressedThisFrame)
            {
                showCalibrationHud = !showCalibrationHud;
            }
#endif
        }

        private void PollAbTestShortcuts()
        {
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && ENABLE_INPUT_SYSTEM
            if (!revealActive || !IsAbSelectorActive) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            float step = shift ? AbStepFine : AbStepCoarse;
            float kStep = shift ? 0.005f : 0.020f;
            bool isIso = ActiveAbVariant == OpticalAbVariant.IsoluminantRG;

            if (kb.f4Key.wasPressedThisFrame)
            {
                if (shift)
                {
                    abVariantIndex = (int)OpticalAbVariant.Gray015;
                    abGrayDepthM = 0.194f;
                    abRedAmpD = AbDefaultRedAmpD;
                    abGreenCompK = AbDefaultGreenCompK;
                    ApplySelectedAbVariant(logChange: true);
                }
                else
                {
                    abHudVisible = !abHudVisible;
                }
            }
            else if (kb.pageUpKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame)
            {
                abVariantIndex = isIso ? (int)OpticalAbVariant.Gray015 : (int)OpticalAbVariant.IsoluminantRG;
                ApplySelectedAbVariant(logChange: true);
            }
            else if (kb.homeKey.wasPressedThisFrame)
            {
                if (isIso) AdjustAbRedAmpD(+step);
                else
                {
                    abGrayDepthM = Mathf.Round(Mathf.Clamp(abGrayDepthM + step, LiveCalibrationMinDepthM, LiveCalibrationMaxDepthM) * 1000f) / 1000f;
                    calibratedDepthM = abGrayDepthM;
                    PushUniforms();
                }
            }
            else if (kb.endKey.wasPressedThisFrame)
            {
                if (isIso) AdjustAbRedAmpD(-step);
                else
                {
                    abGrayDepthM = Mathf.Round(Mathf.Clamp(abGrayDepthM - step, LiveCalibrationMinDepthM, LiveCalibrationMaxDepthM) * 1000f) / 1000f;
                    calibratedDepthM = abGrayDepthM;
                    PushUniforms();
                }
            }
            else if (isIso && kb.insertKey.wasPressedThisFrame)
            {
                AdjustAbGreenCompK(+kStep);
            }
            else if (isIso && kb.deleteKey.wasPressedThisFrame)
            {
                AdjustAbGreenCompK(-kStep);
            }
#endif
        }

        private void OnGUI()
        {
            if (!revealActive || !IsLiveCalibrationEnabled || (!showCalibrationHud && Time.unscaledTime > calibrationHudToastUntil))
            {
                return;
            }

            if (cachedCalibrationHudStyle == null)
            {
                Texture2D bgTex = new Texture2D(1, 1);
                bgTex.SetPixel(0, 0, new Color(0.05f, 0.06f, 0.08f, 0.85f));
                bgTex.Apply();
                cachedCalibrationHudStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(8, 8, 6, 6),
                    normal =
                    {
                        textColor = Color.white,
                        background = bgTex
                    }
                };
            }

            float activeDepth = CalibratedDepthM;
            ComputeValidatedPair(
                backgroundLumaSrgb,
                activeDepth,
                nullTrim,
                linearAverage,
                out _,
                out float lowLin,
                out float highLin,
                out float lowSrgb,
                out float highSrgb);

            string stateStr = isInterferencePulseActive
                ? "MASK-GLITCH"
                : (isClosingOrphanPhaseA
                    ? "CLOSING-B"
                    : (isMovementSuppressed
                        ? "SUPP:MOVE"
                        : (isPacingSuppressed
                            ? "SUPP:PACING"
                            : (IsFadingIn ? $"FADE-IN {Mathf.RoundToInt(pairLockedFadeGain * 100f)}%" : "ACTIVE"))));

            string text =
                $"Calib m: {activeDepth:F3} | State: {stateStr}\n" +
                $"Lin[{lowLin:F4}, {highLin:F4}] 8b[{Mathf.RoundToInt(lowSrgb * 255f)}, {Mathf.RoundToInt(highSrgb * 255f)}] | FPS: {measuredRenderFps:F1}\n" +
                $"Mode: {Screen.fullScreenMode} ({Screen.width}x{Screen.height}) | Drops: {pacingSuppressionCount} | Mask: {interferencePulseCount}\n" +
                $"F6/- (-0.005) | F7/+ (+0.005) | Shift: \u00B10.001 | F8: 0.150 | F5: HUD | Ctrl+Alt+Shift+O: Lock";

            GUI.Box(new Rect(Screen.width - 490f, 44f, 476f, 94f), text, cachedCalibrationHudStyle);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void DrawAbTestHud()
        {
            if (cachedAbHudStyle == null)
            {
                Texture2D bg = new Texture2D(1, 1);
                bg.SetPixel(0, 0, new Color(0.05f, 0.06f, 0.09f, 0.88f));
                bg.Apply();
                cachedAbHudStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(10, 10, 6, 6),
                    normal = { textColor = Color.white, background = bg }
                };
            }

            float refreshHz = (float)Screen.currentResolution.refreshRateRatio.value;
            bool isIso = ActiveAbVariant == OpticalAbVariant.IsoluminantRG;
            string line1;
            string line2;
            if (isIso)
            {
                line1 = $"[B: ROJO/VERDE]  d = {abRedAmpD:F3}  |  k = {abGreenCompK:F3}  |  FPS: {measuredRenderFps:F1}  |  {refreshHz:F0} Hz";
                line2 = "PgUp/PgDn: Ver Gris  |  End/Home: -/+ d  |  Del/Ins: -/+ k (+Shift fino)  |  F4: HUD  |  Shift+F4: Reset";
            }
            else
            {
                line1 = $"[A: GRIS]  m = {CalibratedDepthM:F3}  |  FPS: {measuredRenderFps:F1}  |  {refreshHz:F0} Hz";
                line2 = "PgUp/PgDn: Ver Rojo/Verde  |  End/Home: -/+ m (+Shift fino)  |  F4: HUD  |  Shift+F4: Reset (0.194)";
            }

            // Timer panel occupies y = 12..78 at top-left; place below it cleanly at y = 92.
            GUI.Box(new Rect(16f, 92f, 700f, 48f), $"{line1}\n{line2}", cachedAbHudStyle);
        }
#endif

        private void OnDisable()
        {
            UnsubscribeFromProgressionGate();
            isEvidenceUnlockedActivated = false;
            if (IsHotelSurveillanceMonitor) IsAnySurveillanceMonitorBlocking30Fps = false;
            if (revealActive) EndReveal();
        }

        private void OnApplicationQuit()
        {
            if (IsHotelSurveillanceMonitor) IsAnySurveillanceMonitorBlocking30Fps = false;
            RestoreSurveillanceRoomFramerateBoost();
        }

        private void OnDestroy()
        {
            UnsubscribeFromProgressionGate();
            isEvidenceUnlockedActivated = false;
            if (IsHotelSurveillanceMonitor) IsAnySurveillanceMonitorBlocking30Fps = false;
            EndReveal();
            if (runtimeMaterial != null)
            {
                if (Application.isPlaying) Destroy(runtimeMaterial);
                else DestroyImmediate(runtimeMaterial);
                runtimeMaterial = null;
            }
            if (poweredOffStandbyMaterial != null)
            {
                if (Application.isPlaying) Destroy(poweredOffStandbyMaterial);
                else DestroyImmediate(poweredOffStandbyMaterial);
                poweredOffStandbyMaterial = null;
            }
            if (blankPoweredOnMaterial != null)
            {
                if (Application.isPlaying) Destroy(blankPoweredOnMaterial);
                else DestroyImmediate(blankPoweredOnMaterial);
                blankPoweredOnMaterial = null;
            }
            if (runtimeMaskTexture != null)
            {
                if (Application.isPlaying) Destroy(runtimeMaskTexture);
                else DestroyImmediate(runtimeMaskTexture);
                runtimeMaskTexture = null;
            }
        }

        private void CaptureOriginalMaterialIfNeeded()
        {
            if (!hasCapturedOriginalMaterial && targetScreenRenderer != null)
            {
                originalSharedMaterial = targetScreenRenderer.sharedMaterial;
                hasCapturedOriginalMaterial = true;
            }
        }

        private void RestoreOriginalMaterial()
        {
            if (hasCapturedOriginalMaterial && targetScreenRenderer != null)
            {
                targetScreenRenderer.sharedMaterial = originalSharedMaterial;
            }
        }

        private void EnsureRuntimeResources()
        {
            if (runtimeMaterial == null)
            {
                Shader sh = revealShader != null ? revealShader : Shader.Find("Remanencia/TemporalOpticalReveal");
                if (sh != null)
                {
                    runtimeMaterial = new Material(sh) { name = "Remanencia_CctvReveal_RuntimeMat" };
                }
            }
            if (runtimeMaskTexture == null || !string.Equals(appliedMessagePayload, messagePayload, StringComparison.Ordinal))
            {
                RebuildMaskTexture();
            }
        }

        private void RebuildMaskTexture()
        {
            if (runtimeMaskTexture != null)
            {
                if (Application.isPlaying) Destroy(runtimeMaskTexture);
                else DestroyImmediate(runtimeMaskTexture);
            }
            appliedMessagePayload = messagePayload;
            runtimeMaskTexture = RemanenciaTemporalMessageMask.CreateMessageTexture(messagePayload);
        }

        private void PushUniforms()
        {
            if (runtimeMaterial == null) return;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (IsAbSelectorActive)
            {
                // Baseline-first testing: never blank the surveillance monitor to flat gray.
                ab60HzWarningActive = false;
                abGuardWarningMessage = "";

                if (ActiveAbVariant == OpticalAbVariant.IsoluminantRG)
                {
                    float effD = isPacingSuppressed
                        ? 0f
                        : (isClosingOrphanPhaseA
                            ? closingPairAbRedAmpD
                            : (isMovementSuppressed ? 0f : abRedAmpD * Mathf.Clamp01(pairLockedFadeGain)));
                    lastSteppedAbRedAmpD = isClosingOrphanPhaseA ? 0f : effD;
                    ComputeIsoluminantPair(AbNeutralGrayLinear, effD, abGreenCompK, out Vector3 colA, out Vector3 colB);

                    runtimeMaterial.SetTexture(PropMessageTex, runtimeMaskTexture);
                    runtimeMaterial.SetFloat(PropModulationActive, revealActive ? 1f : 0f);
                    runtimeMaterial.SetFloat(PropPolarity, revealActive ? currentPolarity : 0f);
                    runtimeMaterial.SetVector(PropBgColor, new Vector4(AbNeutralGrayLinear, AbNeutralGrayLinear, AbNeutralGrayLinear, 1f));
                    runtimeMaterial.SetVector(PropLowColor, new Vector4(colB.x, colB.y, colB.z, 1f));
                    runtimeMaterial.SetVector(PropHighColor, new Vector4(colA.x, colA.y, colA.z, 1f));
                    runtimeMaterial.SetFloat(PropSurfaceAspect, screenAspect);
                    runtimeMaterial.SetFloat(PropFrontFaceNormalSign, frontFaceNormalSign);
                    runtimeMaterial.SetFloat(PropFlipX, flipHorizontalUv ? 1f : 0f);
                    runtimeMaterial.SetFloat(PropInterferenceStrength, (revealActive && IsSignalGateOpen()) ? currentInterferenceStrength : 0f);
                    runtimeMaterial.SetFloat(PropInterferenceSeed, interferenceSeed);
                    if (!enablePhasePairScreenRegistration && !isClosingOrphanPhaseA)
                    {
                        runtimeMaterial.SetFloat(PropUseLockedClipMatrix, 0f);
                    }
                    return;
                }
            }
#endif

            ComputeValidatedPair(
                backgroundLumaSrgb,
                EffectiveModulationDepthM,
                nullTrim,
                linearAverage,
                out float bgLin,
                out float lowLin,
                out float highLin,
                out float lowSrgb,
                out float highSrgb);

            bool isLinearSpace = QualitySettings.activeColorSpace == ColorSpace.Linear;
            float bgOut = isLinearSpace ? bgLin : backgroundLumaSrgb;
            float lowOut = isLinearSpace ? lowLin : lowSrgb;
            float highOut = isLinearSpace ? highLin : highSrgb;
            bool signalBlocked = !IsSignalGateOpen();
            if (signalBlocked)
            {
                lowOut = bgOut;
                highOut = bgOut;
            }

            runtimeMaterial.SetTexture(PropMessageTex, runtimeMaskTexture);
            runtimeMaterial.SetFloat(PropModulationActive, (revealActive && !signalBlocked) ? 1f : 0f);
            runtimeMaterial.SetFloat(PropPolarity, (revealActive && !signalBlocked) ? currentPolarity : 0f);
            runtimeMaterial.SetVector(PropBgColor, new Vector4(bgOut, bgOut, bgOut, 1f));
            runtimeMaterial.SetVector(PropLowColor, new Vector4(lowOut, lowOut, lowOut, 1f));
            runtimeMaterial.SetVector(PropHighColor, new Vector4(highOut, highOut, highOut, 1f));
            runtimeMaterial.SetFloat(PropSurfaceAspect, screenAspect);
            runtimeMaterial.SetFloat(PropFrontFaceNormalSign, frontFaceNormalSign);
            runtimeMaterial.SetFloat(PropFlipX, flipHorizontalUv ? 1f : 0f);
            runtimeMaterial.SetFloat(PropInterferenceStrength, (revealActive && !signalBlocked) ? currentInterferenceStrength : 0f);
            runtimeMaterial.SetFloat(PropInterferenceSeed, interferenceSeed);
            if (!enablePhasePairScreenRegistration && !isClosingOrphanPhaseA)
            {
                runtimeMaterial.SetFloat(PropUseLockedClipMatrix, 0f);
            }
        }

        private void PollRegistrationShortcut()
        {
            if (!revealActive) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            bool alt = kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
            if (ctrl && alt && kb.f9Key.wasPressedThisFrame)
            {
                EnablePhasePairScreenRegistration = !EnablePhasePairScreenRegistration;
            }
        }

        private void EnsureRegistrationCallbackHooked()
        {
            if (registrationCallbackHooked) return;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            registrationCallbackHooked = true;
        }

        private void UnhookRegistrationCallback()
        {
            if (!registrationCallbackHooked) return;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            registrationCallbackHooked = false;
        }

        private void ResetRegistrationState()
        {
            hasCapturedPhaseAClip = false;
            capturePhaseAOnNextRender = false;
            capturedObjectToClip = Matrix4x4.identity;
            if (runtimeMaterial != null)
            {
                runtimeMaterial.SetFloat(PropUseLockedClipMatrix, 0f);
            }
        }

        private static bool IsIntendedGameplayCamera(Camera cam)
        {
            if (cam == null) return false;
            Camera mainCam = Camera.main;
            if (mainCam != null) return cam == mainCam;
            return cam.cameraType == CameraType.Game;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            ProcessCameraPreRender(cam);
        }

        /// <summary>
        /// Evaluates Phase-Pair Screen-Space Registration for the intended gameplay camera.
        /// Exposed for deterministic EditMode/PlayMode verification.
        /// </summary>
        public void ProcessCameraPreRender(Camera cam)
        {
            if (!revealActive || runtimeMaterial == null || targetScreenRenderer == null) return;
            if (!IsIntendedGameplayCamera(cam)) return;

            if (enablePhasePairScreenRegistration)
            {
                if (capturePhaseAOnNextRender || !hasCapturedPhaseAClip)
                {
                    Matrix4x4 gpuProj = GL.GetGPUProjectionMatrix(cam.projectionMatrix, false);
                    capturedObjectToClip = gpuProj * cam.worldToCameraMatrix * targetScreenRenderer.transform.localToWorldMatrix;
                    hasCapturedPhaseAClip = true;
                    capturePhaseAOnNextRender = false;
                    runtimeMaterial.SetMatrix(PropLockedObjectToClip, capturedObjectToClip);
                    runtimeMaterial.SetFloat(PropUseLockedClipMatrix, 1f);
                }
                else
                {
                    runtimeMaterial.SetMatrix(PropLockedObjectToClip, capturedObjectToClip);
                    runtimeMaterial.SetFloat(PropUseLockedClipMatrix, 1f);
                }
                return;
            }

            if (enableClosingPhaseBPairLock && isClosingOrphanPhaseA && hasCapturedPhaseAClip)
            {
                runtimeMaterial.SetMatrix(PropLockedObjectToClip, capturedObjectToClip);
                runtimeMaterial.SetFloat(PropUseLockedClipMatrix, 1f);
                return;
            }

            runtimeMaterial.SetFloat(PropUseLockedClipMatrix, 0f);
            if (enableClosingPhaseBPairLock && currentPolarity > 0f && EffectiveModulationDepthM > 1e-5f)
            {
                Matrix4x4 gpuProj = GL.GetGPUProjectionMatrix(cam.projectionMatrix, false);
                capturedObjectToClip = gpuProj * cam.worldToCameraMatrix * targetScreenRenderer.transform.localToWorldMatrix;
                hasCapturedPhaseAClip = true;
            }
        }

        /// <summary>
        /// Projects local mesh vertices into output-screen pixel coordinates using either the locked
        /// Phase-A clip matrix (when registration is active) or the live camera projection.
        /// </summary>
        public Vector2[] ProjectLocalVerticesToScreenPixels(Camera cam, Vector3[] localVertices, int screenWidth, int screenHeight)
        {
            var result = new Vector2[localVertices.Length];
            bool useLocked = (enablePhasePairScreenRegistration || (enableClosingPhaseBPairLock && isClosingOrphanPhaseA)) &&
                             hasCapturedPhaseAClip && runtimeMaterial != null &&
                             runtimeMaterial.GetFloat(PropUseLockedClipMatrix) > 0.5f;
            Matrix4x4 mvp = useLocked
                ? capturedObjectToClip
                : GL.GetGPUProjectionMatrix(cam.projectionMatrix, false) * cam.worldToCameraMatrix * targetScreenRenderer.transform.localToWorldMatrix;

            for (int i = 0; i < localVertices.Length; i++)
            {
                Vector4 clip = mvp * new Vector4(localVertices[i].x, localVertices[i].y, localVertices[i].z, 1f);
                float invW = Mathf.Abs(clip.w) > 1e-6f ? (1f / clip.w) : 1f;
                float ndcX = clip.x * invW;
                float ndcY = clip.y * invW;
                result[i] = new Vector2(
                    (ndcX * 0.5f + 0.5f) * screenWidth,
                    (ndcY * 0.5f + 0.5f) * screenHeight);
            }
            return result;
        }
    }
}
