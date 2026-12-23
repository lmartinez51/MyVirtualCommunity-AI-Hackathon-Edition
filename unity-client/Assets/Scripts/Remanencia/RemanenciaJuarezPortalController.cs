using MyVirtualCommunity.Client.World;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Drives the Room 106-B "Threshold of Trust" portal showing the real Avenida Benito Juárez
    /// (day/golden-hour/night) synchronized strictly to TimeOfDayEnvironmentController (World Core),
    /// with distance-reactive mist clarity, zero-Light spilled exterior floor glow, and subtle
    /// procedural outdoor breeze ambience active only when the threshold is unlocked & visible.
    /// Never uses DateTime.Now for simulation time. Uses MaterialPropertyBlock exclusively.
    /// </summary>
    [ExecuteAlways]
    public sealed class RemanenciaJuarezPortalController : MonoBehaviour
    {
        private static readonly int DayTexId = Shader.PropertyToID("_DayTex");
        private static readonly int NightTexId = Shader.PropertyToID("_NightTex");
        private static readonly int NightBlendId = Shader.PropertyToID("_NightBlend");
        private static readonly int GoldenHourId = Shader.PropertyToID("_GoldenHour");
        private static readonly int ProximityId = Shader.PropertyToID("_Proximity01");
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private static readonly int MistColorId = Shader.PropertyToID("_MistColor");
        private static readonly int SmokedGlassId = Shader.PropertyToID("_SmokedGlass");
        private static readonly int GlassDirtId = Shader.PropertyToID("_GlassDirt");
        private static readonly int ShimmerAmpId = Shader.PropertyToID("_ShimmerAmp");
        private static readonly int MistDensityId = Shader.PropertyToID("_MistDensity");
        private static readonly int SliceWidthId = Shader.PropertyToID("_HorizontalSliceWidth");

        private static readonly int SpillColorId = Shader.PropertyToID("_SpillColor");
        private static readonly int SpillIntensityId = Shader.PropertyToID("_Intensity");

        private static readonly Color DayMistColor = new Color(0.96f, 0.94f, 0.88f, 1f);
        private static readonly Color GoldenMistColor = new Color(1.00f, 0.72f, 0.42f, 1f);
        private static readonly Color NightMistColor = new Color(0.30f, 0.36f, 0.50f, 1f);

        private static readonly Color DaySpillColor = new Color(0.98f, 0.95f, 0.86f, 1f);
        private static readonly Color GoldenSpillColor = new Color(1.00f, 0.66f, 0.34f, 1f);
        private static readonly Color NightSpillColor = new Color(0.42f, 0.46f, 0.58f, 1f);

        [SerializeField] private Renderer portalRenderer;
        [SerializeField] private Renderer floorSpillRenderer;
        [SerializeField] private Texture2D dayTexture;
        [SerializeField] private Texture2D nightTexture;
        [SerializeField] private bool enableOutdoorAmbientAudio = true;
        [SerializeField] private bool smokedGlassDoorMode = false;

        private MaterialPropertyBlock portalBlock;
        private MaterialPropertyBlock spillBlock;
        private TimeOfDayEnvironmentController cachedTimeCtrl;
        private Transform cachedPlayerTransform;

        private AudioSource ambientSource;
        private AudioLowPassFilter ambientLowPass;
        private AudioClip proceduralBreezeClip;

        private float currentNightBlend;
        private float currentGoldenHour;
        private float currentProximity;
        private bool hasPreviewOverride;
        private float previewNightBlend;
        private float previewGoldenHour;
        private float previewProximity;

        public float CurrentNightBlend => currentNightBlend;
        public float CurrentGoldenHour => currentGoldenHour;
        public float CurrentProximity01 => currentProximity;
        public bool IsAmbientAudioPlaying => ambientSource != null && ambientSource.isPlaying;

        private void OnEnable()
        {
            if (portalRenderer == null) portalRenderer = GetComponent<Renderer>();
            ApplyTextures();
            UpdatePresentation(dt: 1f, snap: true);
        }

        private void OnDisable()
        {
            StopAmbientAudio();
        }

        private void OnDestroy()
        {
            if (proceduralBreezeClip != null)
            {
                if (Application.isPlaying) Destroy(proceduralBreezeClip);
                else DestroyImmediate(proceduralBreezeClip);
                proceduralBreezeClip = null;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            UpdatePresentation(Time.deltaTime, snap: false);
            UpdateAmbientAudio();
        }

        public void ConfigureForSetup(
            Renderer portal,
            Renderer floorSpill,
            Texture2D dayTex,
            Texture2D nightTex)
        {
            portalRenderer = portal;
            floorSpillRenderer = floorSpill;
            dayTexture = dayTex;
            nightTexture = nightTex;
            smokedGlassDoorMode = false;
            enableOutdoorAmbientAudio = true;
            ApplyTextures();
            UpdatePresentation(dt: 1f, snap: true);
        }

        public void ConfigureForSmokedGlassEntrance(
            Renderer glassPane,
            Texture2D dayTex,
            Texture2D nightTex)
        {
            portalRenderer = glassPane;
            floorSpillRenderer = null;
            dayTexture = dayTex;
            nightTexture = nightTex;
            smokedGlassDoorMode = true;
            enableOutdoorAmbientAudio = false;
            StopAmbientAudio();
            ApplyTextures();
            UpdatePresentation(dt: 1f, snap: true);
        }

        public void SetTimeOfDayOverrideForPreview(float nightBlend, float goldenHour, float proximity01)
        {
            hasPreviewOverride = true;
            previewNightBlend = Mathf.Clamp01(nightBlend);
            previewGoldenHour = Mathf.Clamp01(goldenHour);
            previewProximity = Mathf.Clamp01(proximity01);
            UpdatePresentation(dt: 1f, snap: true);
        }

        public void ClearPreviewOverride()
        {
            hasPreviewOverride = false;
            UpdatePresentation(dt: 1f, snap: true);
        }

        private void ApplyTextures()
        {
            if (portalRenderer == null) return;
            if (portalBlock == null) portalBlock = new MaterialPropertyBlock();
            portalRenderer.GetPropertyBlock(portalBlock);
            if (dayTexture != null) portalBlock.SetTexture(DayTexId, dayTexture);
            if (nightTexture != null) portalBlock.SetTexture(NightTexId, nightTexture);
            portalRenderer.SetPropertyBlock(portalBlock);
        }

        private void UpdatePresentation(float dt, bool snap)
        {
            float targetNight;
            float targetGolden;
            float targetProx;

            if (hasPreviewOverride)
            {
                targetNight = previewNightBlend;
                targetGolden = previewGoldenHour;
                targetProx = previewProximity;
            }
            else
            {
                EvaluateWorldCoreTimeOfDay(out targetNight, out targetGolden);
                targetProx = EvaluatePlayerProximity();
            }

            if (snap)
            {
                currentNightBlend = targetNight;
                currentGoldenHour = targetGolden;
                currentProximity = targetProx;
            }
            else
            {
                float k = Mathf.Clamp01(dt * 3.0f);
                currentNightBlend = Mathf.Lerp(currentNightBlend, targetNight, Mathf.Clamp01(dt * 1.5f));
                currentGoldenHour = Mathf.Lerp(currentGoldenHour, targetGolden, Mathf.Clamp01(dt * 1.5f));
                currentProximity = Mathf.Lerp(currentProximity, targetProx, k);
            }

            Color mistCol = Color.Lerp(DayMistColor, NightMistColor, currentNightBlend);
            mistCol = Color.Lerp(mistCol, GoldenMistColor, currentGoldenHour * 0.65f);

            Color spillCol = Color.Lerp(DaySpillColor, NightSpillColor, currentNightBlend);
            spillCol = Color.Lerp(spillCol, GoldenSpillColor, currentGoldenHour * 0.65f);

            float exposure;
            if (smokedGlassDoorMode)
            {
                // Sealed smoked glass stays slightly dimmer/cooler than the luminous open 106-B exit portal
                exposure = Mathf.Lerp(0.78f, 0.72f, currentNightBlend);
                exposure = Mathf.Lerp(exposure, 0.80f, currentGoldenHour * 0.4f);
            }
            else
            {
                exposure = Mathf.Lerp(1.04f, 0.96f, currentNightBlend);
                exposure = Mathf.Lerp(exposure, 1.06f, currentGoldenHour * 0.5f);
            }

            float spillIntensity = Mathf.Lerp(0.36f, 0.14f, currentNightBlend);
            spillIntensity = Mathf.Lerp(spillIntensity, 0.28f, currentGoldenHour * 0.5f);

            if (portalRenderer != null)
            {
                if (portalBlock == null) portalBlock = new MaterialPropertyBlock();
                portalRenderer.GetPropertyBlock(portalBlock);
                if (dayTexture != null) portalBlock.SetTexture(DayTexId, dayTexture);
                if (nightTexture != null) portalBlock.SetTexture(NightTexId, nightTexture);
                portalBlock.SetFloat(NightBlendId, currentNightBlend);
                portalBlock.SetFloat(GoldenHourId, currentGoldenHour);
                portalBlock.SetFloat(ProximityId, smokedGlassDoorMode ? 0.55f : currentProximity);
                portalBlock.SetFloat(ExposureId, exposure);
                portalBlock.SetColor(MistColorId, mistCol);
                portalBlock.SetFloat(SmokedGlassId, smokedGlassDoorMode ? 1.0f : 0.0f);
                portalBlock.SetFloat(GlassDirtId, smokedGlassDoorMode ? 0.55f : 0.0f);
                portalBlock.SetFloat(ShimmerAmpId, smokedGlassDoorMode ? 0.0f : 0.0024f);
                portalBlock.SetFloat(MistDensityId, smokedGlassDoorMode ? 0.12f : 0.44f);
                portalBlock.SetFloat(SliceWidthId, smokedGlassDoorMode ? 0.44f : 0.38f);
                portalRenderer.SetPropertyBlock(portalBlock);
            }

            if (floorSpillRenderer != null)
            {
                if (spillBlock == null) spillBlock = new MaterialPropertyBlock();
                floorSpillRenderer.GetPropertyBlock(spillBlock);
                spillBlock.SetColor(SpillColorId, spillCol);
                spillBlock.SetFloat(SpillIntensityId, spillIntensity);
                floorSpillRenderer.SetPropertyBlock(spillBlock);
            }
        }

        private void EvaluateWorldCoreTimeOfDay(out float nightBlend, out float goldenHour)
        {
            if (cachedTimeCtrl == null)
            {
                cachedTimeCtrl = FindAnyObjectByType<TimeOfDayEnvironmentController>();
            }
            if (cachedTimeCtrl == null)
            {
                // Neutral bright border-day fallback when running isolated without BorderCorridorScene
                nightBlend = 0.0f;
                goldenHour = 0.0f;
                return;
            }

            string phase = (cachedTimeCtrl.CurrentPhase ?? string.Empty).Trim().ToLowerInvariant();
            float p = Mathf.Clamp01(cachedTimeCtrl.PhaseProgress);

            switch (phase)
            {
                case "night":
                case "midnight":
                    nightBlend = 1.0f;
                    goldenHour = 0.0f;
                    break;
                case "dawn":
                case "sunrise":
                    nightBlend = Mathf.Lerp(0.88f, 0.12f, p);
                    goldenHour = Mathf.Sin(p * Mathf.PI) * 0.88f;
                    break;
                case "morning":
                    nightBlend = Mathf.Lerp(0.10f, 0.0f, p);
                    goldenHour = Mathf.Lerp(0.28f, 0.0f, p);
                    break;
                case "midday":
                case "noon":
                    nightBlend = 0.0f;
                    goldenHour = 0.0f;
                    break;
                case "afternoon":
                    nightBlend = 0.0f;
                    goldenHour = Mathf.Lerp(0.0f, 0.25f, p);
                    break;
                case "sunset":
                case "dusk":
                case "evening":
                    nightBlend = Mathf.Lerp(0.12f, 0.94f, p);
                    goldenHour = Mathf.Sin(p * Mathf.PI) * 0.90f;
                    break;
                default:
                    nightBlend = cachedTimeCtrl.IsNight ? 1.0f : 0.0f;
                    goldenHour = 0.0f;
                    break;
            }
        }

        private float EvaluatePlayerProximity()
        {
            if (cachedPlayerTransform == null)
            {
                var fp = FindFirstObjectByType<FirstPersonPlayer>();
                if (fp != null) cachedPlayerTransform = fp.transform;
                else if (Camera.main != null) cachedPlayerTransform = Camera.main.transform;
            }
            if (cachedPlayerTransform == null) return 0.3f;

            float dist = Vector3.Distance(cachedPlayerTransform.position, transform.position);
            return Mathf.InverseLerp(4.8f, 0.95f, dist);
        }

        private void UpdateAmbientAudio()
        {
            bool shouldPlay = enableOutdoorAmbientAudio && portalRenderer != null && portalRenderer.enabled;
            if (!shouldPlay)
            {
                StopAmbientAudio();
                return;
            }

            EnsureAmbientAudio();
            if (ambientSource == null) return;

            if (!ambientSource.isPlaying)
            {
                if (proceduralBreezeClip == null)
                {
                    proceduralBreezeClip = CreateProceduralBorderBreezeClip();
                }
                ambientSource.clip = proceduralBreezeClip;
                ambientSource.loop = true;
                ambientSource.Play();
            }

            ambientSource.volume = Mathf.Lerp(0.02f, 0.20f, currentProximity);
            if (ambientLowPass != null)
            {
                ambientLowPass.cutoffFrequency = Mathf.Lerp(650f, 2400f, currentProximity);
            }
        }

        private void StopAmbientAudio()
        {
            if (ambientSource != null && ambientSource.isPlaying)
            {
                ambientSource.Stop();
            }
        }

        private void EnsureAmbientAudio()
        {
            if (ambientSource == null)
            {
                ambientSource = GetComponent<AudioSource>();
            }
            if (ambientSource == null)
            {
                ambientSource = gameObject.AddComponent<AudioSource>();
                ambientSource.playOnAwake = false;
                ambientSource.loop = true;
            }
            ambientSource.spatialBlend = 1.0f;
            ambientSource.minDistance = 0.8f;
            ambientSource.maxDistance = 4.6f;
            ambientSource.dopplerLevel = 0f;

            if (ambientLowPass == null)
            {
                ambientLowPass = GetComponent<AudioLowPassFilter>();
            }
            if (ambientLowPass == null)
            {
                ambientLowPass = gameObject.AddComponent<AudioLowPassFilter>();
            }
            ambientLowPass.lowpassResonanceQ = 0.9f;
        }

        /// <summary>
        /// Synthesizes a soft 4-second looping warm desert breeze / distant city air bed (brown-filtered noise).
        /// </summary>
        private static AudioClip CreateProceduralBorderBreezeClip()
        {
            const int sampleRate = 22050;
            const float durationSec = 4.0f;
            int totalSamples = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[totalSamples];

            uint rng = 0x39A17E21u;
            float lp = 0f;
            for (int i = 0; i < totalSamples; i++)
            {
                rng ^= rng << 13;
                rng ^= rng >> 17;
                rng ^= rng << 5;
                float white = ((rng & 0xFFFFu) / 32767.5f) - 1f;
                lp += (white - lp) * 0.045f;
                float t = (float)i / totalSamples;
                // Seamless looping swell
                float swell = 0.72f + 0.28f * Mathf.Sin(t * Mathf.PI * 2f);
                samples[i] = Mathf.Clamp(lp * 2.2f * swell, -0.6f, 0.6f);
            }

            AudioClip clip = AudioClip.Create("Remanencia_JuarezPortal_Breeze", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
