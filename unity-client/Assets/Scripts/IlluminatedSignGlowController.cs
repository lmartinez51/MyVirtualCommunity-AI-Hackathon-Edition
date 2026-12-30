using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Controls day/night HDR illumination and localized night glow lights for
    /// 3D illuminated storefront channel-letter signs (e.g., Farmalivio).
    /// Uses a serialized URP/Lit _EMISSION material template so Unity never strips
    /// the _EMISSION shader variant from standalone builds.
    /// </summary>
    public class IlluminatedSignGlowController : MonoBehaviour
    {
        [Header("Emissive Faces & Night Glow Lights")]
        public Renderer[] emissiveRenderers;
        public Renderer[] haloFadeRenderers;
        public Material baseEmissiveMaterial;
        public Light[] nightGlowLights;

        [Header("Day / Night Illumination Settings")]
        public Color emissionTint = Color.white;
        public float dayEmissionIntensity = 0.45f;
        public float nightEmissionIntensity = 3.8f;
        public Color nightLightColor = new Color(0.10f, 0.90f, 0.75f, 1.0f);
        public float nightLightIntensity = 1.65f;
        public float nightLightRange = 4.2f;
        public Color haloBaseColor = new Color(1.0f, 0.78f, 0.24f, 1.0f);
        [Range(0f, 2f)] public float dayHaloIntensity = 0.85f;
        [Range(0f, 3f)] public float nightHaloIntensity = 1.35f;

        private Material runtimeMaterial;
        private MaterialPropertyBlock haloPropBlock;
        private TimeOfDayEnvironmentController timeOfDayController;
        private bool? nightOverrideForPreview = null;
        private float businessOpenMultiplier = 1.0f;
        private bool lastAppliedNight = false;
        private float lastAppliedMultiplier = -1f;
        private bool initialized = false;

        private void Awake()
        {
            EnsureResources();
            ApplyIllumination(IsNightModeActive());
        }

        private void OnEnable()
        {
            EnsureResources();
            ApplyIllumination(IsNightModeActive());
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null)
            {
                if (Application.isPlaying) Destroy(runtimeMaterial);
                else DestroyImmediate(runtimeMaterial);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            bool isNight = IsNightModeActive();
            if (!initialized || isNight != lastAppliedNight || !Mathf.Approximately(businessOpenMultiplier, lastAppliedMultiplier))
            {
                ApplyIllumination(isNight);
            }
        }

        public void SetNightPreviewOverride(bool? forceNight)
        {
            nightOverrideForPreview = forceNight;
            EnsureResources();
            ApplyIllumination(IsNightModeActive());
        }

        public void SetBusinessOpenMultiplier(float multiplier)
        {
            businessOpenMultiplier = Mathf.Clamp01(multiplier);
            EnsureResources();
            ApplyIllumination(IsNightModeActive());
        }

        private bool IsNightModeActive()
        {
            if (nightOverrideForPreview.HasValue)
            {
                return nightOverrideForPreview.Value;
            }
            if (timeOfDayController == null && Application.isPlaying)
            {
                timeOfDayController = FindAnyObjectByType<TimeOfDayEnvironmentController>();
            }
            if (timeOfDayController != null)
            {
                return timeOfDayController.IsNight;
            }
            return RenderSettings.ambientIntensity < 0.55f;
        }

        private void EnsureResources()
        {
            if (runtimeMaterial == null && baseEmissiveMaterial != null)
            {
                runtimeMaterial = new Material(baseEmissiveMaterial)
                {
                    name = $"{gameObject.name}_RuntimeGlowMat"
                };
                runtimeMaterial.EnableKeyword("_EMISSION");
                runtimeMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

                if (emissiveRenderers != null)
                {
                    for (int i = 0; i < emissiveRenderers.Length; i++)
                    {
                        if (emissiveRenderers[i] != null)
                        {
                            emissiveRenderers[i].sharedMaterial = runtimeMaterial;
                        }
                    }
                }
            }
        }

        private void ApplyIllumination(bool isNight)
        {
            initialized = true;
            lastAppliedNight = isNight;
            lastAppliedMultiplier = businessOpenMultiplier;

            float intensity = (isNight ? nightEmissionIntensity : dayEmissionIntensity) * businessOpenMultiplier;
            if (runtimeMaterial != null)
            {
                runtimeMaterial.EnableKeyword("_EMISSION");
                runtimeMaterial.SetColor("_EmissionColor", new Color(
                    emissionTint.r * intensity,
                    emissionTint.g * intensity,
                    emissionTint.b * intensity,
                    1.0f));
            }

            if (haloFadeRenderers != null && haloFadeRenderers.Length > 0)
            {
                float haloInt = (isNight ? nightHaloIntensity : dayHaloIntensity) * businessOpenMultiplier;
                Color hc = new Color(
                    haloBaseColor.r * haloInt,
                    haloBaseColor.g * haloInt,
                    haloBaseColor.b * haloInt,
                    haloBaseColor.a * businessOpenMultiplier);
                if (haloPropBlock == null) haloPropBlock = new MaterialPropertyBlock();
                for (int i = 0; i < haloFadeRenderers.Length; i++)
                {
                    Renderer hr = haloFadeRenderers[i];
                    if (hr == null) continue;
                    haloPropBlock.Clear();
                    haloPropBlock.SetColor("_BaseColor", hc);
                    haloPropBlock.SetColor("_Color", hc);
                    hr.SetPropertyBlock(haloPropBlock);
                }
            }

            if (nightGlowLights != null)
            {
                float effLightIntensity = nightLightIntensity * businessOpenMultiplier;
                bool enableLight = isNight && effLightIntensity > 0.01f;
                for (int i = 0; i < nightGlowLights.Length; i++)
                {
                    if (nightGlowLights[i] == null) continue;
                    nightGlowLights[i].enabled = enableLight;
                    nightGlowLights[i].color = nightLightColor;
                    nightGlowLights[i].intensity = isNight ? effLightIntensity : 0.0f;
                    nightGlowLights[i].range = nightLightRange;
                }
            }
        }
    }
}
