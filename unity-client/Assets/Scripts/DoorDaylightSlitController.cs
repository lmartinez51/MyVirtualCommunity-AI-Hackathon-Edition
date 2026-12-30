using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Modulates the subtle daylight slit and soft floor bounce light beneath a closed
    /// exterior emergency door (e.g., La Esquina de Chihuas EXIT door at 413 C. Ignacio Mariscal)
    /// strictly from the authoritative World Core clock (TimeOfDayEnvironmentController).
    ///
    /// ARCHITECTURAL INVARIANT:
    /// Never reads DateTime.Now / DateTime.UtcNow. Nighttime stays virtually off because
    /// Calle Ignacio Mariscal does not yet have public streetlights.
    /// </summary>
    public class DoorDaylightSlitController : MonoBehaviour
    {
        [Header("Door Slit References")]
        public Renderer slitRenderer;
        public Material baseSlitMaterial;
        public Light slitBounceLight;

        [Header("Daytime (Morning / Midday / Afternoon)")]
        public Color dayEmissionColor = new Color(0.90f, 0.96f, 1.00f, 1f);
        public float dayEmissionIntensity = 0.85f;
        public float dayLightIntensity = 0.24f;

        [Header("Transition (Dawn / Sunset / Dusk)")]
        public Color duskEmissionColor = new Color(1.00f, 0.74f, 0.45f, 1f);
        public float duskEmissionIntensity = 0.28f;
        public float duskLightIntensity = 0.08f;

        [Header("Night (Virtually Off — No Mariscal Streetlights)")]
        public Color nightEmissionColor = new Color(0.12f, 0.16f, 0.26f, 1f);
        public float nightEmissionIntensity = 0.015f;
        public float nightLightIntensity = 0.0f;

        private Material runtimeMaterial;
        private TimeOfDayEnvironmentController timeOfDayController;
        private string previewPhaseOverride = null;
        private bool? previewNightOverride = null;
        private string lastAppliedKey = "";

        private void Awake()
        {
            EnsureResources();
            ApplyFromState(force: true);
        }

        private void OnEnable()
        {
            EnsureResources();
            ApplyFromState(force: true);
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
            ApplyFromState(force: false);
        }

        /// <summary>
        /// Allows Editor batchmode verification to preview specific World Core phases
        /// (pass null, null to clear overrides).
        /// </summary>
        public void SetPreviewOverride(string phase, bool? forceNight)
        {
            previewPhaseOverride = phase;
            previewNightOverride = forceNight;
            EnsureResources();
            ApplyFromState(force: true);
        }

        private void EnsureResources()
        {
            if (runtimeMaterial == null && baseSlitMaterial != null)
            {
                runtimeMaterial = new Material(baseSlitMaterial)
                {
                    name = $"{gameObject.name}_RuntimeDaylightSlitMat"
                };
                runtimeMaterial.EnableKeyword("_EMISSION");
                runtimeMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

                if (slitRenderer != null)
                {
                    slitRenderer.sharedMaterial = runtimeMaterial;
                }
            }
        }

        private void ApplyFromState(bool force)
        {
            string phase = "midday";
            bool isNight = false;

            if (previewNightOverride.HasValue || !string.IsNullOrEmpty(previewPhaseOverride))
            {
                phase = string.IsNullOrEmpty(previewPhaseOverride)
                    ? (previewNightOverride == true ? "night" : "midday")
                    : previewPhaseOverride.ToLowerInvariant();
                isNight = previewNightOverride ?? (phase == "night");
            }
            else
            {
                if (timeOfDayController == null && Application.isPlaying)
                {
                    timeOfDayController = FindAnyObjectByType<TimeOfDayEnvironmentController>();
                }
                if (timeOfDayController != null)
                {
                    phase = (timeOfDayController.CurrentPhase ?? "midday").ToLowerInvariant();
                    isNight = timeOfDayController.IsNight;
                }
                else
                {
                    isNight = RenderSettings.ambientIntensity < 0.55f;
                    phase = isNight ? "night" : "midday";
                }
            }

            string key = $"{phase}|{(isNight ? "N" : "D")}";
            if (!force && key == lastAppliedKey) return;
            lastAppliedKey = key;

            Color targetColor;
            float targetEmission;
            float targetLight;

            if (isNight || phase == "night")
            {
                targetColor = nightEmissionColor;
                targetEmission = nightEmissionIntensity;
                targetLight = nightLightIntensity;
            }
            else if (phase == "dawn" || phase == "sunset" || phase == "dusk" || phase == "sunrise")
            {
                targetColor = duskEmissionColor;
                targetEmission = duskEmissionIntensity;
                targetLight = duskLightIntensity;
            }
            else
            {
                targetColor = dayEmissionColor;
                targetEmission = dayEmissionIntensity;
                targetLight = dayLightIntensity;
            }

            if (runtimeMaterial != null)
            {
                runtimeMaterial.EnableKeyword("_EMISSION");
                runtimeMaterial.SetColor("_EmissionColor", targetColor * targetEmission);
                if (runtimeMaterial.HasProperty("_BaseColor"))
                    runtimeMaterial.SetColor("_BaseColor", targetColor * Mathf.Clamp01(0.25f + targetEmission));
                if (runtimeMaterial.HasProperty("_Color"))
                    runtimeMaterial.SetColor("_Color", targetColor * Mathf.Clamp01(0.25f + targetEmission));
            }

            if (slitBounceLight != null)
            {
                slitBounceLight.color = targetColor;
                slitBounceLight.intensity = targetLight;
                slitBounceLight.enabled = targetLight > 0.005f;
            }
        }
    }
}
