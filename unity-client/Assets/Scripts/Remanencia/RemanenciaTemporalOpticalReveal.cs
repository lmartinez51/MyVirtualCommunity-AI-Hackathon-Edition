using System;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Presentation-only temporal optical reveal component ported from ORE-03 (07.39).
    /// Applies frame-locked N=2 LinearAverage polarity modulation to Laptop_DisplayScreen's
    /// runtime material instance and restores the original material cleanly when inactive.
    ///
    /// Safety & Accessibility Note:
    /// Low Depth values and naked-eye invisibility do NOT establish photosensitivity safety.
    /// This prototype is opt-in for development/testing and requires a non-temporal accessible
    /// alternative and player-facing controls before commercial release.
    /// </summary>
    public sealed class RemanenciaTemporalOpticalReveal : MonoBehaviour
    {
        public const float MinValidatedDepthM = 0.150f;
        public const float MaxValidatedDepthM = 0.200f;
        public const float DefaultValidatedDepthM = 0.174f;
        public const int ValidatedFramesPerCycleN = 2;
        public const double ExpectedDisplayHz = 60.0;

        [Header("Target Surface")]
        [SerializeField] private MeshRenderer targetScreenRenderer;
        [SerializeField] private Shader revealShader;

        [Header("Prototype Opt-In & Payload")]
        [Tooltip("Opt-in gate for development/testing. Must not be silently enabled as a shipping default.")]
        [SerializeField] private bool developmentOptInEnabled = true;
        [SerializeField] private string messagePayload = "111-B";

        [Header("ORE-03 Validated Temporal Configuration")]
        [Range(MinValidatedDepthM, MaxValidatedDepthM)]
        [SerializeField] private float modulationDepthM = DefaultValidatedDepthM;
        [SerializeField] private float backgroundLumaSrgb = 0.50f;
        [SerializeField] private bool linearAverage = true;
        [SerializeField] private float nullTrim = 0.0f;
        [SerializeField] private int framesPerCycleN = ValidatedFramesPerCycleN;
        [SerializeField] private float screenAspect = 0.33f / 0.205f;
        [SerializeField] private float pacingDeviationThreshold = 1.5f;

        private Material originalSharedMaterial;
        private bool hasCapturedOriginalMaterial;
        private Material runtimeMaterial;
        private Texture2D runtimeMaskTexture;
        private string appliedMessagePayload;

        private bool revealActive;
        private bool modulationRunning;
        private long frameCounter;
        private float currentPolarity;
        private float pacingGraceTimer;
        private string statusReason = "Inactive";

        private static readonly int PropMessageTex = Shader.PropertyToID("_MessageTex");
        private static readonly int PropModulationActive = Shader.PropertyToID("_ModulationActive");
        private static readonly int PropPolarity = Shader.PropertyToID("_Polarity");
        private static readonly int PropBgColor = Shader.PropertyToID("_BgColor");
        private static readonly int PropLowColor = Shader.PropertyToID("_LowColor");
        private static readonly int PropHighColor = Shader.PropertyToID("_HighColor");
        private static readonly int PropSurfaceAspect = Shader.PropertyToID("_SurfaceAspect");

        public MeshRenderer TargetScreenRenderer { get => targetScreenRenderer; set => targetScreenRenderer = value; }
        public Shader RevealShader { get => revealShader; set => revealShader = value; }
        public bool DevelopmentOptInEnabled { get => developmentOptInEnabled; set => developmentOptInEnabled = value; }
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
            set => modulationDepthM = Mathf.Clamp(value, MinValidatedDepthM, MaxValidatedDepthM);
        }
        public bool LinearAverage => linearAverage;
        public float NullTrim => nullTrim;
        public int FramesPerCycleN => framesPerCycleN;
        public bool IsRevealActive => revealActive;
        public bool IsModulationRunning => modulationRunning;
        public float CurrentPolarity => currentPolarity;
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

        /// <summary>
        /// Pure display-mode compatibility check for the validated 60 Hz / 60 FPS ORE-03 profile.
        /// Respects low-VRAM 30 FPS (vSyncCount == 2) without ever mutating global performance settings.
        /// </summary>
        public static bool EvaluateDisplayCompatibility(
            double displayRefreshHz,
            int vSyncCount,
            int targetFrameRate,
            out string reason)
        {
            if (displayRefreshHz < 58.0 || displayRefreshHz > 62.0)
            {
                reason = $"Unsupported display refresh rate ({displayRefreshHz:F1} Hz; prototype requires 60 Hz).";
                return false;
            }
            if (vSyncCount != 1)
            {
                reason = $"Incompatible VSync setting (vSyncCount={vSyncCount}; 30 FPS eco/thermal mode or VSync OFF).";
                return false;
            }
            if (targetFrameRate > 0 && targetFrameRate < 58)
            {
                reason = $"Incompatible targetFrameRate ({targetFrameRate}; requires >= 58 FPS).";
                return false;
            }
            reason = "Compatible 60 Hz / 60 FPS VSync=1 profile.";
            return true;
        }

        public bool BeginReveal()
        {
            return BeginRevealWithDisplayCheck(
                Screen.currentResolution.refreshRateRatio.value,
                QualitySettings.vSyncCount,
                Application.targetFrameRate);
        }

        public bool BeginRevealWithDisplayCheck(double displayHz, int vSyncCount, int targetFrameRate)
        {
            if (!developmentOptInEnabled)
            {
                statusReason = "Disabled: developmentOptInEnabled is false.";
                return false;
            }
            if (targetScreenRenderer == null)
            {
                statusReason = "Missing targetScreenRenderer (Laptop_DisplayScreen).";
                return false;
            }

            CaptureOriginalMaterialIfNeeded();
            EnsureRuntimeResources();
            if (runtimeMaterial == null)
            {
                statusReason = "Shader 'Remanencia/TemporalOpticalReveal' unavailable.";
                return false;
            }

            revealActive = true;
            targetScreenRenderer.sharedMaterial = runtimeMaterial;

            if (!EvaluateDisplayCompatibility(displayHz, vSyncCount, targetFrameRate, out string compatReason))
            {
                // Fail-closed: keep laptop in uniform neutral state without mutating global FPS/VSync
                modulationRunning = false;
                currentPolarity = 0f;
                statusReason = "Neutral (Fail-Closed): " + compatReason;
                PushUniforms();
                return false;
            }

            frameCounter = 0;
            currentPolarity = 0f;
            pacingGraceTimer = 0.25f;
            modulationRunning = true;
            statusReason = "Active: 60 Hz / N=2 (30 Hz cycle)";
            PushUniforms();
            return true;
        }

        public void EndReveal()
        {
            revealActive = false;
            modulationRunning = false;
            currentPolarity = 0f;
            statusReason = "Inactive";
            RestoreOriginalMaterial();
        }

        public void PauseToNeutral(string reason)
        {
            modulationRunning = false;
            currentPolarity = 0f;
            statusReason = string.IsNullOrEmpty(reason) ? "Paused (Neutral)" : reason;
            PushUniforms();
        }

        /// <summary>
        /// Advances one frame of the temporal reveal. Public for deterministic EditMode/PlayMode testing.
        /// </summary>
        public void StepFrame(float unscaledDeltaTime)
        {
            if (!revealActive || !modulationRunning) return;

            if (pacingGraceTimer > 0f)
            {
                pacingGraceTimer -= unscaledDeltaTime;
            }
            else if (unscaledDeltaTime > (1.0f / (float)ExpectedDisplayHz) * pacingDeviationThreshold)
            {
                // Fail-closed on pacing loss: immediately restore uniform neutral screen
                PauseToNeutral($"Paused (Pacing Loss: dt={unscaledDeltaTime * 1000f:F1} ms > 1.5x expected)");
                return;
            }

            frameCounter++;
            int n = Mathf.Max(2, framesPerCycleN);
            int halfN = Mathf.Max(1, n / 2);
            currentPolarity = ((frameCounter % n) < halfN) ? 1f : -1f;
            PushUniforms();
        }

        private void Update()
        {
            StepFrame(Time.unscaledDeltaTime);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && revealActive)
            {
                PauseToNeutral("Paused (Application Paused)");
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && revealActive)
            {
                PauseToNeutral("Paused (Focus Lost)");
            }
        }

        private void OnDisable()
        {
            if (revealActive) EndReveal();
        }

        private void OnDestroy()
        {
            EndReveal();
            if (runtimeMaterial != null)
            {
                if (Application.isPlaying) Destroy(runtimeMaterial);
                else DestroyImmediate(runtimeMaterial);
                runtimeMaterial = null;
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
                    runtimeMaterial = new Material(sh) { name = "Remanencia_LaptopReveal_RuntimeMat" };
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

            ComputeValidatedPair(
                backgroundLumaSrgb,
                modulationDepthM,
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

            runtimeMaterial.SetTexture(PropMessageTex, runtimeMaskTexture);
            runtimeMaterial.SetFloat(PropModulationActive, modulationRunning ? 1f : 0f);
            runtimeMaterial.SetFloat(PropPolarity, modulationRunning ? currentPolarity : 0f);
            runtimeMaterial.SetColor(PropBgColor, new Color(bgOut, bgOut, bgOut, 1f));
            runtimeMaterial.SetColor(PropLowColor, new Color(lowOut, lowOut, lowOut, 1f));
            runtimeMaterial.SetColor(PropHighColor, new Color(highOut, highOut, highOut, 1f));
            runtimeMaterial.SetFloat(PropSurfaceAspect, screenAspect);
        }
    }
}
