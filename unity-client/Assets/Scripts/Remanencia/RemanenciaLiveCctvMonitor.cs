using System;
using System.Collections;
using MyVirtualCommunity.Client.Progression;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    [Serializable]
    public sealed class CctvChannelConfig
    {
        public string channelLabel = "CAM 03";
        public Texture2D mainTexture;
        public Texture2D lightMask;
        [Tooltip("Optional second subtly altered frame for brief 'impossible detail' flashes during flicker recovery.")]
        public Texture2D anomalyTexture;
        [Range(0f, 1f)]
        public float baseGray = 0.86f;
    }

    /// <summary>
    /// Native URP 17 live CCTV surveillance monitor controller.
    /// Drives fluorescent tube flicker, CCD auto-exposure gain, channel sequencing,
    /// subtle timecode anomalies (brief 10/11/1996 desync during rare recovery bursts),
    /// optional anomaly-frame flashes, and a zero-GC procedural 1990s bitmap OSD
    /// (channel label + real-time clock) composited inside Remanencia/LiveCctvScreen.
    /// Uses MaterialPropertyBlock exclusively (zero material cloning).
    /// </summary>
    [ExecuteAlways]
    public sealed class RemanenciaLiveCctvMonitor : MonoBehaviour
    {
        private const int OsdWidth = 320;
        private const int OsdHeight = 180;

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int LightMaskId = Shader.PropertyToID("_LightMask");
        private static readonly int AnomalyTexId = Shader.PropertyToID("_AnomalyTex");
        private static readonly int OsdTexId = Shader.PropertyToID("_OsdTex");
        private static readonly int PowerId = Shader.PropertyToID("_Power");
        private static readonly int LampId = Shader.PropertyToID("_Lamp");
        private static readonly int GainId = Shader.PropertyToID("_Gain");
        private static readonly int GrayId = Shader.PropertyToID("_Gray");
        private static readonly int AnomalyBlendId = Shader.PropertyToID("_AnomalyBlend");
        private static readonly int StaticBurstId = Shader.PropertyToID("_StaticBurst");

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static readonly Color LedOnBase = new Color(0.20f, 0.90f, 0.42f, 1f);
        private static readonly Color LedOnEmission = new Color(0.16f, 1.90f, 0.65f, 1f);
        private static readonly Color LedStandbyBase = new Color(0.68f, 0.42f, 0.14f, 1f);
        private static readonly Color LedStandbyEmission = new Color(0.55f, 0.26f, 0.06f, 1f);

        private static readonly Color32 OsdClear = new Color32(0, 0, 0, 0);
        private static readonly Color32 OsdShadow = new Color32(10, 12, 10, 215);
        private static readonly Color32 OsdText = new Color32(236, 240, 232, 235);

        [SerializeField] private Renderer screenRenderer;
        [SerializeField] private Renderer statusLedRenderer;
        [SerializeField] private bool isPoweredOn = true;
        [SerializeField] private CctvChannelConfig[] channels = Array.Empty<CctvChannelConfig>();
        [SerializeField] private int activeChannelIndex = 0;
        [SerializeField] private bool autoSequenceChannels = true;
        [SerializeField] private float channelDwellSeconds = 11f;
        [SerializeField] private bool enableSubtleTemporalGlitch = true;

        [Header("One-Time CAM 03 Strobe Ladder-Fall Event")]
        [SerializeField] private bool enableLadderFallEvent = false;
        [SerializeField] private Texture2D ladderFallFrameB1;
        [SerializeField] private Texture2D ladderFallFrameB2;
        [SerializeField] private Texture2D ladderFallFrameFallenC;
        [SerializeField] private float triggerDwellSeconds = 3.0f;
        [SerializeField] private float triggerMaxDistance = 3.6f;
        [SerializeField] private float minWatchedSecondsToCommit = 0.55f;

        // Surveillance Room interior bounds (Housekeeping Storage X=-16..-12, Z=12..18, Ground Floor Y=-50..-47.15)
        private const float SurvMinX = -16.05f;
        private const float SurvMaxX = -11.95f;
        private const float SurvMinZ = 11.95f;
        private const float SurvMaxZ = 18.05f;
        private const float SurvMinY = -50.50f;
        private const float SurvMaxY = -47.00f;

        private MaterialPropertyBlock screenBlock;
        private MaterialPropertyBlock ledBlock;
        private Texture2D osdTexture;
        private Color32[] osdPixels;
        private int lastSecond = -1;
        private int lastChannelDrawn = -1;
        private bool lastGlitchDateState;

        private float lamp = 1f;
        private float gain = 1f;
        private bool nightMode;
        private float anomalyBlend;
        private float staticBurst;
        private bool showingGlitchDate;
        private float sequenceTimer;
        private Coroutine flickerRoutine;
        private Coroutine ladderFallRoutine;

        private bool hasLadderFallCommitted;
        private bool isLadderFallSequenceRunning;
        private float watchDwellTimer;
        private Texture2D originalFrameA;
        private Texture2D activeMainTexOverride;
        private RemanenciaReceptionLadderController cachedLadderCtrl;
        private Camera cachedPlayerCamera;
        private Transform cachedPlayerRoot;

        public bool IsPoweredOn => isPoweredOn;
        public int ActiveChannelIndex => activeChannelIndex;
        public int ChannelCount => channels != null ? channels.Length : 0;
        public bool IsLadderFallEventPending => enableLadderFallEvent && !hasLadderFallCommitted && !isLadderFallSequenceRunning;
        public bool IsLadderFallSequenceRunning => isLadderFallSequenceRunning;
        public bool HasLadderFallEventCommitted => hasLadderFallCommitted;
        public Texture2D CurrentDisplayedMainTexture =>
            activeMainTexOverride != null ? activeMainTexOverride : (GetActiveChannel()?.mainTexture);

        private void OnEnable()
        {
            EnsureOsdTexture();
            ResolveRenderersIfNeeded();
            lamp = 1f;
            gain = 1f;
            nightMode = false;
            anomalyBlend = 0f;
            staticBurst = 0f;
            showingGlitchDate = false;
            sequenceTimer = 0f;
            lastSecond = -1;
            activeMainTexOverride = null;
            isLadderFallSequenceRunning = false;
            hasLadderFallCommitted = false;
            watchDwellTimer = 0f;

            if (channels != null && channels.Length > 0 && channels[0] != null && originalFrameA == null)
            {
                originalFrameA = channels[0].mainTexture;
            }

            if (Application.isPlaying && enableLadderFallEvent)
            {
                ApplyPersistedLadderFallStateIfCommitted();
            }

            ApplyChannelTextures();
            UpdateOsdIfNeeded(force: true);
            ApplyShaderProperties();
            ApplyStatusLed();

            if (Application.isPlaying && isPoweredOn)
            {
                RestartFlickerRoutine();
            }
        }

        private void Start()
        {
            if (Application.isPlaying && enableLadderFallEvent)
            {
                ApplyPersistedLadderFallStateIfCommitted();
            }
        }

        private void OnDisable()
        {
            if (flickerRoutine != null)
            {
                StopCoroutine(flickerRoutine);
                flickerRoutine = null;
            }
            if (ladderFallRoutine != null)
            {
                StopCoroutine(ladderFallRoutine);
                ladderFallRoutine = null;
                isLadderFallSequenceRunning = false;
            }
        }

        private void OnDestroy()
        {
            if (osdTexture != null)
            {
                if (Application.isPlaying) Destroy(osdTexture);
                else DestroyImmediate(osdTexture);
                osdTexture = null;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (!isPoweredOn)
            {
                return;
            }

            float dt = Time.deltaTime;
            // Smooth CCD auto-exposure compensation when the fluorescent tube dims
            float targetGain = 1f + 0.22f * (1f - lamp);
            gain = Mathf.Lerp(gain, targetGain, 1f - Mathf.Exp(-2.2f * dt));

            if (staticBurst > 0f)
            {
                staticBurst = Mathf.Max(0f, staticBurst - dt * 4.5f);
            }

            if (autoSequenceChannels && channels != null && channels.Length > 1 && !isLadderFallSequenceRunning)
            {
                sequenceTimer += dt;
                if (sequenceTimer >= Mathf.Max(2f, channelDwellSeconds))
                {
                    sequenceTimer = 0f;
                    NextChannel();
                }
            }

            if (enableLadderFallEvent && !hasLadderFallCommitted && !isLadderFallSequenceRunning && ladderFallFrameFallenC != null)
            {
                if (IsPlayerWatchingMonitorInSurveillanceRoom(out _))
                {
                    watchDwellTimer += dt;
                    if (watchDwellTimer >= triggerDwellSeconds)
                    {
                        StartLadderFallSequence();
                    }
                }
                else
                {
                    watchDwellTimer = Mathf.Max(0f, watchDwellTimer - dt * 0.5f);
                }
            }

            UpdateOsdIfNeeded(force: false);
            ApplyShaderProperties();
        }

        public void ConfigureLadderFallEvent(bool enabled, Texture2D frameB1, Texture2D frameB2, Texture2D frameFallenC)
        {
            enableLadderFallEvent = enabled;
            ladderFallFrameB1 = frameB1;
            ladderFallFrameB2 = frameB2;
            ladderFallFrameFallenC = frameFallenC;
            if (channels != null && channels.Length > 0 && channels[0] != null)
            {
                originalFrameA = channels[0].mainTexture;
            }
        }

        public void TriggerLadderFallEventForTesting()
        {
            if (!Application.isPlaying || !enableLadderFallEvent || hasLadderFallCommitted || isLadderFallSequenceRunning)
            {
                return;
            }
            StartLadderFallSequence();
        }

        public bool EvaluateMonitorVisibilityForTest(Camera cam)
        {
            return IsMonitorVisibleToCamera(cam);
        }

        private void ApplyPersistedLadderFallStateIfCommitted()
        {
            var svc = PlayerProgressionService.Shared;
            if (svc == null || !svc.HasRemanenciaCam03LadderFallen()) return;

            hasLadderFallCommitted = true;
            if (channels != null && channels.Length > 0 && channels[0] != null && ladderFallFrameFallenC != null)
            {
                channels[0].mainTexture = ladderFallFrameFallenC;
            }
            activeMainTexOverride = null;
            ApplyChannelTextures();

            var ladder = ResolveReceptionLadder();
            if (ladder != null)
            {
                ladder.ApplyFallenPose();
            }
        }

        private void StartLadderFallSequence()
        {
            if (isLadderFallSequenceRunning || hasLadderFallCommitted || ladderFallFrameFallenC == null) return;
            if (flickerRoutine != null)
            {
                StopCoroutine(flickerRoutine);
                flickerRoutine = null;
            }
            ladderFallRoutine = StartCoroutine(LadderFallStrobeRoutine());
        }

        private IEnumerator LadderFallStrobeRoutine()
        {
            isLadderFallSequenceRunning = true;
            float watchedDuringSequence = 0f;
            RemanenciaReceptionLadderController ladderCtrl = ResolveReceptionLadder();

            Texture2D frameA = originalFrameA != null ? originalFrameA : GetActiveChannel()?.mainTexture;

            // Helper that waits while tracking actual unobstructed frustum visibility of CAM 03.
            IEnumerator WaitAndTrack(float duration)
            {
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    if (IsPlayerWatchingMonitorInSurveillanceRoom(out _))
                    {
                        watchedDuringSequence += Time.deltaTime;
                    }
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }

            // 1. Pre-stutter on standing frame A
            lamp = 0.06f; yield return WaitAndTrack(0.08f);
            lamp = 0.95f; yield return WaitAndTrack(0.11f);
            lamp = 0.04f; yield return WaitAndTrack(0.08f);

            // 2. Frame B1 (ladder begins tipping with elongated organic shadow)
            if (ladderFallFrameB1 != null)
            {
                SetMainTexOverride(ladderFallFrameB1);
                lamp = 0.78f;
                staticBurst = 0.10f;
                yield return WaitAndTrack(0.13f);
                lamp = 0.04f;
                yield return WaitAndTrack(0.085f);
            }

            // 3. Frame B2 (clearer eerie shadow + mid-fall ladder just before blackout)
            if (ladderFallFrameB2 != null)
            {
                SetMainTexOverride(ladderFallFrameB2);
                lamp = 0.68f;
                staticBurst = 0.16f;
                yield return WaitAndTrack(0.11f);
            }

            // 4. Blackout (1.75 s total) using existing night-mode auto-exposure & grain
            lamp = 0f;
            nightMode = true;
            staticBurst = 0.18f;

            float clangDelay = UnityEngine.Random.Range(0.32f, 0.50f);
            yield return WaitAndTrack(clangDelay);

            // Delayed muffled clang from Reception + swap to C + snap 3D ladder to fallen pose during darkness
            if (ladderCtrl != null)
            {
                ladderCtrl.PlayMuffledFallClang();
                ladderCtrl.ApplyFallenPose();
            }
            SetMainTexOverride(ladderFallFrameFallenC);

            yield return WaitAndTrack(Mathf.Max(0.8f, 1.75f - clangDelay));

            // 5. Recovery stutter revealing fallen ladder C (clock, grain, scanlines & CRT overlay untouched)
            yield return Stutter(6);
            nightMode = false;
            lamp = 1f;

            // Brief post-recovery visibility window so a player looking over from the center monitor still commits cleanly
            yield return WaitAndTrack(1.35f);

            // 6. Commit permanently only if the player actually saw the sequence; otherwise abort & keep pending
            bool committed = false;
            if (watchedDuringSequence >= minWatchedSecondsToCommit)
            {
                if (channels != null && channels.Length > 0 && channels[0] != null)
                {
                    channels[0].mainTexture = ladderFallFrameFallenC;
                }
                activeMainTexOverride = null;
                hasLadderFallCommitted = true;
                ApplyChannelTextures();
                committed = true;

                var svc = PlayerProgressionService.Shared;
                if (svc != null)
                {
                    svc.RecordRemanenciaCam03LadderFallen(autoSave: true);
                }
            }

            if (!committed)
            {
                if (channels != null && channels.Length > 0 && channels[0] != null && frameA != null)
                {
                    channels[0].mainTexture = frameA;
                }
                activeMainTexOverride = null;
                ApplyChannelTextures();
                if (ladderCtrl != null)
                {
                    ladderCtrl.RestoreStandingPose();
                }
                watchDwellTimer = 0f;
            }

            isLadderFallSequenceRunning = false;
            ladderFallRoutine = null;
            if (isPoweredOn)
            {
                RestartFlickerRoutine();
            }
        }

        private void SetMainTexOverride(Texture2D tex)
        {
            activeMainTexOverride = tex;
            if (screenRenderer == null || tex == null) return;
            if (screenBlock == null) screenBlock = new MaterialPropertyBlock();
            screenRenderer.GetPropertyBlock(screenBlock);
            screenBlock.SetTexture(MainTexId, tex);
            screenRenderer.SetPropertyBlock(screenBlock);
        }

        private RemanenciaReceptionLadderController ResolveReceptionLadder()
        {
            if (cachedLadderCtrl != null) return cachedLadderCtrl;
            cachedLadderCtrl = FindFirstObjectByType<RemanenciaReceptionLadderController>();
            if (cachedLadderCtrl == null)
            {
                GameObject ladderGo = GameObject.Find("BackroomsProp_StepLadder");
                if (ladderGo != null)
                {
                    cachedLadderCtrl = ladderGo.GetComponent<RemanenciaReceptionLadderController>();
                }
            }
            return cachedLadderCtrl;
        }

        private bool IsPlayerWatchingMonitorInSurveillanceRoom(out Camera activeCam)
        {
            activeCam = null;
            if (screenRenderer == null) return false;

            if (cachedPlayerRoot == null)
            {
                var fp = FindFirstObjectByType<World.FirstPersonPlayer>();
                if (fp != null) cachedPlayerRoot = fp.transform;
            }
            if (cachedPlayerCamera == null || !cachedPlayerCamera.isActiveAndEnabled)
            {
                cachedPlayerCamera = Camera.main;
            }
            if (cachedPlayerCamera == null || !cachedPlayerCamera.isActiveAndEnabled)
            {
                return false;
            }
            activeCam = cachedPlayerCamera;

            Vector3 pPos = cachedPlayerRoot != null ? cachedPlayerRoot.position : activeCam.transform.position;
            bool inRoom = pPos.x >= SurvMinX && pPos.x <= SurvMaxX
                       && pPos.z >= SurvMinZ && pPos.z <= SurvMaxZ
                       && pPos.y >= SurvMinY && pPos.y <= SurvMaxY;
            if (!inRoom) return false;

            float dist = Vector3.Distance(activeCam.transform.position, screenRenderer.transform.position);
            if (dist > triggerMaxDistance) return false;

            return IsMonitorVisibleToCamera(activeCam);
        }

        private bool IsMonitorVisibleToCamera(Camera cam)
        {
            if (cam == null || screenRenderer == null) return false;
            Vector3 target = screenRenderer.transform.position;
            Vector3 vp = cam.WorldToViewportPoint(target);
            if (vp.z <= 0.1f || vp.x < 0.02f || vp.x > 0.98f || vp.y < 0.02f || vp.y > 0.98f)
            {
                return false;
            }

            Vector3 camPos = cam.transform.position;
            Vector3 dir = target - camPos;
            float dist = dir.magnitude;
            if (dist < 0.08f) return true;

            RaycastHit[] hits = Physics.RaycastAll(camPos, dir / dist, dist - 0.08f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                Transform t = col.transform;
                if (t == transform || t.IsChildOf(transform)) continue;
                if (cachedPlayerRoot != null && (t == cachedPlayerRoot || t.IsChildOf(cachedPlayerRoot))) continue;
                if (hits[i].distance < 0.10f) continue;
                return false;
            }
            return true;
        }

        public void ConfigureForSetup(
            Renderer screen,
            Renderer statusLed,
            bool poweredOn,
            CctvChannelConfig[] channelConfigs,
            bool autoSequence = true,
            float dwellSeconds = 11f,
            bool temporalGlitch = true)
        {
            screenRenderer = screen;
            statusLedRenderer = statusLed;
            isPoweredOn = poweredOn;
            channels = channelConfigs ?? Array.Empty<CctvChannelConfig>();
            activeChannelIndex = 0;
            autoSequenceChannels = autoSequence;
            channelDwellSeconds = dwellSeconds;
            enableSubtleTemporalGlitch = temporalGlitch;

            EnsureOsdTexture();
            ApplyChannelTextures();
            UpdateOsdIfNeeded(force: true);
            ApplyShaderProperties();
            ApplyStatusLed();
        }

        public void SetPoweredOn(bool poweredOn)
        {
            isPoweredOn = poweredOn;
            if (!isPoweredOn)
            {
                if (flickerRoutine != null)
                {
                    StopCoroutine(flickerRoutine);
                    flickerRoutine = null;
                }
                lamp = 1f;
                gain = 1f;
                nightMode = false;
                anomalyBlend = 0f;
                staticBurst = 0f;
                showingGlitchDate = false;
            }
            else
            {
                staticBurst = 0.65f;
                ApplyChannelTextures();
                UpdateOsdIfNeeded(force: true);
                if (Application.isPlaying) RestartFlickerRoutine();
            }

            ApplyShaderProperties();
            ApplyStatusLed();
        }

        public void SelectChannel(int index, bool withStaticBurst = true)
        {
            if (channels == null || channels.Length == 0) return;
            int clamped = ((index % channels.Length) + channels.Length) % channels.Length;
            activeChannelIndex = clamped;
            sequenceTimer = 0f;
            anomalyBlend = 0f;
            if (withStaticBurst) staticBurst = 0.85f;
            ApplyChannelTextures();
            UpdateOsdIfNeeded(force: true);
            ApplyShaderProperties();
        }

        public void NextChannel()
        {
            SelectChannel(activeChannelIndex + 1, withStaticBurst: true);
        }

        public void RefreshPreviewNow()
        {
            EnsureOsdTexture();
            ResolveRenderersIfNeeded();
            ApplyChannelTextures();
            UpdateOsdIfNeeded(force: true);
            ApplyShaderProperties();
            ApplyStatusLed();
        }

        private void RestartFlickerRoutine()
        {
            if (flickerRoutine != null) StopCoroutine(flickerRoutine);
            flickerRoutine = StartCoroutine(FlickerLoop());
        }

        private IEnumerator FlickerLoop()
        {
            while (isPoweredOn)
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(4.5f, 15.0f));
                bool blackout = UnityEngine.Random.value < 0.08f;
                yield return Stutter(UnityEngine.Random.Range(2, 9));

                if (blackout)
                {
                    lamp = 0f;
                    nightMode = true;
                    yield return new WaitForSeconds(UnityEngine.Random.Range(3.0f, 5.0f));

                    // Subtle, plausible 90s VCR timecode glitch right on power recovery (never pauses the clock seconds)
                    CctvChannelConfig active = GetActiveChannel();
                    bool doDateGlitch = enableSubtleTemporalGlitch && UnityEngine.Random.value < 0.25f;
                    bool doAnomalyFlash = active != null && active.anomalyTexture != null && UnityEngine.Random.value < 0.35f;

                    if (doDateGlitch)
                    {
                        showingGlitchDate = true;
                        staticBurst = 0.55f;
                        UpdateOsdIfNeeded(force: true);
                    }
                    if (doAnomalyFlash)
                    {
                        anomalyBlend = 1f;
                    }

                    yield return Stutter(7);
                    nightMode = false;

                    if (doDateGlitch || doAnomalyFlash)
                    {
                        yield return new WaitForSeconds(UnityEngine.Random.Range(0.75f, 1.15f));
                        showingGlitchDate = false;
                        anomalyBlend = 0f;
                        staticBurst = 0.35f;
                        UpdateOsdIfNeeded(force: true);
                    }
                }
                else
                {
                    // Rare subtle anomaly flash during ordinary stutter if an anomaly frame is configured
                    CctvChannelConfig active = GetActiveChannel();
                    if (active != null && active.anomalyTexture != null && UnityEngine.Random.value < 0.12f)
                    {
                        anomalyBlend = 1f;
                        yield return new WaitForSeconds(UnityEngine.Random.Range(0.55f, 0.95f));
                        anomalyBlend = 0f;
                    }
                }

                lamp = 1f;
            }
        }

        private IEnumerator Stutter(int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                lamp = UnityEngine.Random.value < 0.5f ? UnityEngine.Random.Range(0f, 0.45f) : 1f;
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.05f, 0.14f));
            }
        }

        private CctvChannelConfig GetActiveChannel()
        {
            if (channels == null || channels.Length == 0) return null;
            int idx = Mathf.Clamp(activeChannelIndex, 0, channels.Length - 1);
            return channels[idx];
        }

        private void ResolveRenderersIfNeeded()
        {
            if (screenRenderer == null)
            {
                Transform s = transform.Find("Monitor_Screen");
                if (s != null) screenRenderer = s.GetComponent<Renderer>();
            }
            if (statusLedRenderer == null)
            {
                Transform led = transform.Find("Monitor_StatusLed");
                if (led != null) statusLedRenderer = led.GetComponent<Renderer>();
            }
        }

        private void ApplyChannelTextures()
        {
            if (screenRenderer == null) return;
            if (screenBlock == null) screenBlock = new MaterialPropertyBlock();

            screenRenderer.GetPropertyBlock(screenBlock);
            CctvChannelConfig active = GetActiveChannel();
            if (active != null)
            {
                Texture2D mainToUse = activeMainTexOverride != null ? activeMainTexOverride : active.mainTexture;
                if (mainToUse != null) screenBlock.SetTexture(MainTexId, mainToUse);
                if (active.lightMask != null) screenBlock.SetTexture(LightMaskId, active.lightMask);
                if (active.anomalyTexture != null) screenBlock.SetTexture(AnomalyTexId, active.anomalyTexture);
            }
            if (osdTexture != null)
            {
                screenBlock.SetTexture(OsdTexId, osdTexture);
            }
            screenRenderer.SetPropertyBlock(screenBlock);
        }

        private void ApplyShaderProperties()
        {
            if (screenRenderer == null) return;
            if (screenBlock == null) screenBlock = new MaterialPropertyBlock();

            CctvChannelConfig active = GetActiveChannel();
            float baseGray = active != null ? active.baseGray : 0.86f;

            screenRenderer.GetPropertyBlock(screenBlock);
            screenBlock.SetFloat(PowerId, isPoweredOn ? 1f : 0f);
            screenBlock.SetFloat(LampId, lamp);
            screenBlock.SetFloat(GainId, gain);
            screenBlock.SetFloat(GrayId, nightMode ? 1f : baseGray);
            screenBlock.SetFloat(AnomalyBlendId, anomalyBlend);
            screenBlock.SetFloat(StaticBurstId, staticBurst);
            if (osdTexture != null)
            {
                screenBlock.SetTexture(OsdTexId, osdTexture);
            }
            screenRenderer.SetPropertyBlock(screenBlock);
        }

        private void ApplyStatusLed()
        {
            if (statusLedRenderer == null) return;
            if (ledBlock == null) ledBlock = new MaterialPropertyBlock();

            Color b = isPoweredOn ? LedOnBase : LedStandbyBase;
            Color e = isPoweredOn ? LedOnEmission : LedStandbyEmission;

            statusLedRenderer.GetPropertyBlock(ledBlock);
            ledBlock.SetColor(BaseColorId, b);
            ledBlock.SetColor(ColorId, b);
            ledBlock.SetColor(EmissionColorId, e);
            statusLedRenderer.SetPropertyBlock(ledBlock);
        }

        private void EnsureOsdTexture()
        {
            if (osdTexture != null && osdPixels != null) return;

            osdTexture = new Texture2D(OsdWidth, OsdHeight, TextureFormat.RGBA32, mipChain: false, linear: false)
            {
                name = "Runtime_LiveCctv_OSD",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            osdPixels = new Color32[OsdWidth * OsdHeight];
        }

        private void UpdateOsdIfNeeded(bool force)
        {
            if (!isPoweredOn || osdTexture == null) return;

            DateTime now = DateTime.Now;
            if (!force && now.Second == lastSecond && activeChannelIndex == lastChannelDrawn && showingGlitchDate == lastGlitchDateState)
            {
                return;
            }

            lastSecond = now.Second;
            lastChannelDrawn = activeChannelIndex;
            lastGlitchDateState = showingGlitchDate;

            Array.Fill(osdPixels, OsdClear);

            CctvChannelConfig active = GetActiveChannel();
            string camLabel = active != null && !string.IsNullOrEmpty(active.channelLabel) ? active.channelLabel : "CAM 03";
            DrawStringWithShadow(camLabel, 10, OsdHeight - 19, 1);

            string datePart = showingGlitchDate ? "10/11/1996" : now.ToString("dd'/'MM'/'yyyy");
            string stamp = datePart + "  " + now.ToString("HH':'mm':'ss");
            int stampWidth = stamp.Length * 6 - 1;
            DrawStringWithShadow(stamp, OsdWidth - stampWidth - 10, 10, 1);

            osdTexture.SetPixels32(osdPixels);
            osdTexture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        }

        private void DrawStringWithShadow(string text, int startX, int startY, int scale)
        {
            DrawString(text, startX + 1, startY - 1, scale, OsdShadow);
            DrawString(text, startX, startY, scale, OsdText);
        }

        private void DrawString(string text, int startX, int startY, int scale, Color32 color)
        {
            int cx = startX;
            for (int i = 0; i < text.Length; i++)
            {
                string[] g = Glyph5x7(text[i]);
                for (int row = 0; row < 7; row++)
                {
                    string line = g[row];
                    for (int bx = 0; bx < 5; bx++)
                    {
                        if (line[bx] != '#') continue;
                        for (int sy = 0; sy < scale; sy++)
                        {
                            int py = startY + (6 - row) * scale + sy;
                            if (py < 0 || py >= OsdHeight) continue;
                            int rowOffset = py * OsdWidth;
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int px = cx + bx * scale + sx;
                                if (px >= 0 && px < OsdWidth)
                                {
                                    osdPixels[rowOffset + px] = color;
                                }
                            }
                        }
                    }
                }
                cx += 6 * scale;
            }
        }

        private static string[] Glyph5x7(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'A': return new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" };
                case 'B': return new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." };
                case 'C': return new[] { ".####", "#....", "#....", "#....", "#....", "#....", ".####" };
                case 'D': return new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." };
                case 'E': return new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" };
                case 'F': return new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." };
                case 'G': return new[] { ".####", "#....", "#....", "#.###", "#...#", "#...#", ".###." };
                case 'H': return new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" };
                case 'I': return new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." };
                case 'L': return new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" };
                case 'M': return new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" };
                case 'N': return new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" };
                case 'O': return new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." };
                case 'P': return new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." };
                case 'R': return new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" };
                case 'S': return new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." };
                case 'T': return new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." };
                case 'V': return new[] { "#...#", "#...#", "#...#", "#...#", ".#.#.", ".#.#.", "..#.." };
                case '0': return new[] { ".###.", "#..##", "#.#.#", "#.#.#", "##..#", "#...#", ".###." };
                case '1': return new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." };
                case '2': return new[] { ".###.", "#...#", "....#", "..##.", ".#...", "#....", "#####" };
                case '3': return new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." };
                case '4': return new[] { "#...#", "#...#", "#...#", "#####", "....#", "....#", "....#" };
                case '5': return new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." };
                case '6': return new[] { ".###.", "#....", "####.", "#...#", "#...#", "#...#", ".###." };
                case '7': return new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." };
                case '8': return new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." };
                case '9': return new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." };
                case '/': return new[] { "....#", "....#", "...#.", "..#..", ".#...", "#....", "#...." };
                case ':': return new[] { ".....", "..#..", "..#..", ".....", "..#..", "..#..", "....." };
                case '-': return new[] { ".....", ".....", ".....", ".###.", ".....", ".....", "....." };
                default:  return new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." };
            }
        }
    }
}
