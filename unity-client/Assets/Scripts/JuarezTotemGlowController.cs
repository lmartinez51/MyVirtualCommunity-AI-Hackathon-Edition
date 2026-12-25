using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Controls the subtle phosphorescent/backlit cutout-letter glow on the
    /// Av. Benito Juarez directional wooden totem in sync with TimeOfDayEnvironmentController.
    /// Zero per-frame GC allocations.
    /// </summary>
    public sealed class JuarezTotemGlowController : MonoBehaviour
    {
        [SerializeField] private Renderer[] glowingSignRenderers;
        [SerializeField] private Light subtleNightLight;
        [SerializeField] private float dayEmissionMultiplier = 0.45f;
        [SerializeField] private float nightEmissionMultiplier = 1.85f;
        [SerializeField] private float nightLightIntensity = 1.4f;

        private TimeOfDayEnvironmentController timeOfDay;
        private MaterialPropertyBlock mpb;
        private float lastAppliedFactor = -1f;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            mpb = new MaterialPropertyBlock();
            ApplyGlow(dayEmissionMultiplier, force: true);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (timeOfDay == null)
            {
                timeOfDay = FindAnyObjectByType<TimeOfDayEnvironmentController>();
            }

            float targetFactor = dayEmissionMultiplier;
            if (timeOfDay != null)
            {
                targetFactor = timeOfDay.IsNight ? nightEmissionMultiplier : dayEmissionMultiplier;
            }
            else if (RenderSettings.ambientIntensity < 0.55f)
            {
                targetFactor = nightEmissionMultiplier;
            }

            if (Mathf.Abs(targetFactor - lastAppliedFactor) > 0.01f)
            {
                ApplyGlow(targetFactor, force: false);
            }
        }

        private void ApplyGlow(float multiplier, bool force)
        {
            if (!force && Mathf.Abs(multiplier - lastAppliedFactor) <= 0.01f) return;
            lastAppliedFactor = multiplier;

            if (glowingSignRenderers != null)
            {
                if (mpb == null) mpb = new MaterialPropertyBlock();
                Color em = new Color(multiplier, multiplier, multiplier, 1f);
                for (int i = 0; i < glowingSignRenderers.Length; i++)
                {
                    Renderer r = glowingSignRenderers[i];
                    if (r == null) continue;
                    // Submesh 0 is the wood/letter face material
                    r.GetPropertyBlock(mpb, 0);
                    mpb.SetColor(EmissionColorId, em);
                    r.SetPropertyBlock(mpb, 0);
                }
            }

            if (subtleNightLight != null)
            {
                bool nightOn = multiplier > (dayEmissionMultiplier + 0.25f);
                subtleNightLight.enabled = nightOn;
                subtleNightLight.intensity = nightOn ? nightLightIntensity : 0f;
            }
        }

        public void ConfigureRuntimeReferences(Renderer[] renderers, Light nightLight)
        {
            glowingSignRenderers = renderers;
            subtleNightLight = nightLight;
        }
    }
}
