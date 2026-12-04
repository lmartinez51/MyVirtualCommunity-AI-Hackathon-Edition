using System;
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
    public sealed class RemanenciaTemporalOpticalReveal : MonoBehaviour
    {
        public const float MinValidatedDepthM = 0.150f;
        public const float MaxValidatedDepthM = 0.200f;
        public const float DefaultValidatedDepthM = 0.174f;
        public const int ValidatedFramesPerCycleN = 2;
        public const float CctvFeedAspect = 0.58f / 0.36f;

        [Header("Target Surface")]
        [SerializeField] private MeshRenderer targetScreenRenderer;
        [SerializeField] private Shader revealShader;
        [SerializeField] private float screenAspect = CctvFeedAspect;
        [SerializeField] private float frontFaceNormalSign = 1.0f;
        [SerializeField] private bool flipHorizontalUv = true;

        [Header("Lifecycle & Payload")]
        [SerializeField] private bool autoStartOnLoad = true;
        [SerializeField] private string messagePayload = "111-B";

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

        private Material originalSharedMaterial;
        private bool hasCapturedOriginalMaterial;
        private Material runtimeMaterial;
        private Texture2D runtimeMaskTexture;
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

        public MeshRenderer TargetScreenRenderer { get => targetScreenRenderer; set => targetScreenRenderer = value; }
        public Shader RevealShader { get => revealShader; set => revealShader = value; }
        public float ScreenAspect { get => screenAspect; set => screenAspect = value; }
        public float FrontFaceNormalSign { get => frontFaceNormalSign; set => frontFaceNormalSign = value >= 0f ? 1f : -1f; }
        public bool FlipHorizontalUv { get => flipHorizontalUv; set => flipHorizontalUv = value; }
        public bool AutoStartOnLoad { get => autoStartOnLoad; set => autoStartOnLoad = value; }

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

        public float BackgroundLumaSrgb => backgroundLumaSrgb;
        public bool LinearAverage => linearAverage;
        public float NullTrim => nullTrim;
        public int FramesPerCycleN => framesPerCycleN;

        // Developer-readable diagnostics (observational only; never imposes restrictions)
        public bool IsInitialized => initialized;
        public bool HasRuntimeShaderAndMask => runtimeMaterial != null && runtimeMaskTexture != null;
        public bool IsRevealActive => revealActive;
        public bool IsModulationRunning => revealActive;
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
            if (autoStartOnLoad)
            {
                BeginReveal();
            }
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
            frameCounter = 0;
            currentPolarity = 1f;
            capturePhaseAOnNextRender = true;
            hasCapturedPhaseAClip = false;
            targetScreenRenderer.sharedMaterial = runtimeMaterial;
            if (enablePhasePairScreenRegistration)
            {
                EnsureRegistrationCallbackHooked();
            }
            statusReason = $"Active indefinitely (N={framesPerCycleN}, m={modulationDepthM:F3}, target={targetScreenRenderer.name})";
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
            revealActive = false;
            currentPolarity = 0f;
            statusReason = "Inactive";
            ResetRegistrationState();
            UnhookRegistrationCallback();
            if (enableDiagnosticsLogging)
            {
                diagnostics?.StopAndFlush(this);
            }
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
            if (enablePhasePairScreenRegistration && phaseStep == 0)
            {
                capturePhaseAOnNextRender = true;
            }
            PushUniforms();
            if (enableDiagnosticsLogging)
            {
                diagnostics?.RecordFrameSample(unscaledDeltaTime, currentPolarity, this);
            }
        }

        private void Update()
        {
            PollRegistrationShortcut();
            if (enableDiagnosticsLogging)
            {
                diagnostics?.PollDisplayModeShortcuts(this);
            }
            StepFrame(Time.unscaledDeltaTime);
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
            runtimeMaterial.SetFloat(PropModulationActive, revealActive ? 1f : 0f);
            runtimeMaterial.SetFloat(PropPolarity, revealActive ? currentPolarity : 0f);
            runtimeMaterial.SetVector(PropBgColor, new Vector4(bgOut, bgOut, bgOut, 1f));
            runtimeMaterial.SetVector(PropLowColor, new Vector4(lowOut, lowOut, lowOut, 1f));
            runtimeMaterial.SetVector(PropHighColor, new Vector4(highOut, highOut, highOut, 1f));
            runtimeMaterial.SetFloat(PropSurfaceAspect, screenAspect);
            runtimeMaterial.SetFloat(PropFrontFaceNormalSign, frontFaceNormalSign);
            runtimeMaterial.SetFloat(PropFlipX, flipHorizontalUv ? 1f : 0f);
            if (!enablePhasePairScreenRegistration)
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
            if (!enablePhasePairScreenRegistration)
            {
                runtimeMaterial.SetFloat(PropUseLockedClipMatrix, 0f);
                return;
            }
            if (!IsIntendedGameplayCamera(cam)) return;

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
        }

        /// <summary>
        /// Projects local mesh vertices into output-screen pixel coordinates using either the locked
        /// Phase-A clip matrix (when registration is active) or the live camera projection.
        /// </summary>
        public Vector2[] ProjectLocalVerticesToScreenPixels(Camera cam, Vector3[] localVertices, int screenWidth, int screenHeight)
        {
            var result = new Vector2[localVertices.Length];
            bool useLocked = enablePhasePairScreenRegistration && hasCapturedPhaseAClip && runtimeMaterial != null &&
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
