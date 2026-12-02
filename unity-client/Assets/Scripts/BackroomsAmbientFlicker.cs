using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Drives abandoned-hotel electrical fixture behavior without modifying shared materials:
    /// - BallastDip: subtle periodic voltage sag on aging tubes.
    /// - UnstableBallast: irregular multi-frequency ballast stutter (45-70% drops).
    /// - ShortCircuit: intermittent blackout (0%) followed by staccato ignition sparks,
    ///   brief unstable catch, and sudden cut-out.
    /// Supports both Point-Light-backed fixtures and emissive-only ceiling strips.
    /// </summary>
    public class BackroomsAmbientFlicker : MonoBehaviour
    {
        public enum FlickerMode
        {
            BallastDip = 0,
            UnstableBallast = 1,
            ShortCircuit = 2
        }

        public Light targetLight;
        public Renderer panelRenderer;
        public float baseIntensity = 0.90f;
        public float flickerStrength = 0.45f;
        public float phaseOffset = 0f;
        public FlickerMode mode = FlickerMode.UnstableBallast;
        public float cycleDuration = 7.5f;

        private Material runtimePanelMat;
        private Color baseEmissionColor = new Color(0.84f, 0.92f, 0.98f) * 2.2f;
        private Color baseAlbedoColor = Color.white;
        private static readonly Color DeadTubeAlbedo = new Color(0.22f, 0.24f, 0.25f, 1f);

        private void Start()
        {
            // Only auto-bind a child Light when this component lives directly on a fixture panel
            // (proxy controllers under Backrooms_UpperAndNorthAtmosphereLights set targetLight explicitly).
            if (targetLight == null && panelRenderer != null && panelRenderer.gameObject == gameObject)
            {
                targetLight = GetComponentInChildren<Light>();
            }

            if (panelRenderer != null && Application.isPlaying && panelRenderer.sharedMaterial != null)
            {
                runtimePanelMat = new Material(panelRenderer.sharedMaterial);
                panelRenderer.sharedMaterial = runtimePanelMat;
                if (runtimePanelMat.HasProperty("_EmissionColor"))
                {
                    baseEmissionColor = runtimePanelMat.GetColor("_EmissionColor");
                }
                if (runtimePanelMat.HasProperty("_BaseColor"))
                {
                    baseAlbedoColor = runtimePanelMat.GetColor("_BaseColor");
                }
                else if (runtimePanelMat.HasProperty("_Color"))
                {
                    baseAlbedoColor = runtimePanelMat.GetColor("_Color");
                }
            }
        }

        private void Update()
        {
            float factor = EvaluateBrightnessFactor(Time.time);

            if (targetLight != null)
            {
                targetLight.intensity = baseIntensity * factor;
            }

            if (runtimePanelMat != null)
            {
                if (runtimePanelMat.HasProperty("_EmissionColor"))
                {
                    runtimePanelMat.SetColor("_EmissionColor", baseEmissionColor * factor);
                }

                // Darken the tube body during full blackouts so unlit diffuse does not glow artificially
                Color tint = Color.Lerp(DeadTubeAlbedo, baseAlbedoColor, Mathf.Clamp01(factor * 1.4f));
                if (runtimePanelMat.HasProperty("_BaseColor"))
                {
                    runtimePanelMat.SetColor("_BaseColor", tint);
                }
                else if (runtimePanelMat.HasProperty("_Color"))
                {
                    runtimePanelMat.SetColor("_Color", tint);
                }
            }
        }

        private float EvaluateBrightnessFactor(float time)
        {
            float t = time + phaseOffset;

            if (mode == FlickerMode.BallastDip)
            {
                float wave = Mathf.Sin(t * 2.3f) * Mathf.Sin(t * 7.9f);
                return wave > 0.80f ? Mathf.Clamp01(1f - flickerStrength * Mathf.Abs(Mathf.Sin(t * 47f))) : 1f;
            }

            if (mode == FlickerMode.UnstableBallast)
            {
                // Irregular multi-harmonic fluorescent hum with frequent nervous stutter dips
                float gate = Mathf.Sin(t * 1.37f) * 0.5f + Mathf.Sin(t * 3.11f + 1.2f) * 0.5f;
                if (gate > 0.35f)
                {
                    float buzz = Mathf.Abs(Mathf.Sin(t * 39.7f) * Mathf.Cos(t * 19.3f));
                    float drop = Mathf.Clamp01(flickerStrength) * (0.45f + 0.55f * buzz);
                    return Mathf.Clamp01(1f - drop);
                }
                // Occasional sharp single-frame micro-dip
                float micro = Mathf.Sin(t * 11.3f) * Mathf.Sin(t * 27.9f);
                return micro > 0.94f ? 0.35f : 1f;
            }

            // FlickerMode.ShortCircuit: organic blackout -> staccato spark bursts -> brief catch -> cut-out
            float dur = Mathf.Max(3.5f, cycleDuration);
            int cycleIdx = Mathf.FloorToInt(t / dur);
            float u = (t - cycleIdx * dur) / dur; // [0..1)
            // Deterministic per-cycle jitter so consecutive cycles never feel mechanically identical
            float h = Hash01(cycleIdx + Mathf.RoundToInt(phaseOffset * 13f));
            float blackoutEnd = 0.36f + h * 0.16f;   // 36%..52% completely dark
            float sparkEnd = blackoutEnd + 0.22f;    // 22% staccato arc-strike attempts
            float catchEnd = sparkEnd + 0.24f;       // 24% brief unstable burn

            if (u < blackoutEnd)
            {
                // Occasional single stray micro-spark during blackout
                float stray = Hash01(Mathf.FloorToInt(t * 18f) + cycleIdx * 31);
                return stray > 0.975f ? 0.45f : 0.0f;
            }

            if (u < sparkEnd)
            {
                float local = (u - blackoutEnd) / (sparkEnd - blackoutEnd);
                float pulse = Mathf.Sin(local * Mathf.PI * (5f + Mathf.Floor(h * 4f)));
                if (pulse > 0.52f)
                {
                    return 0.72f + 0.38f * Hash01(Mathf.FloorToInt(t * 28f));
                }
                return 0.0f;
            }

            if (u < catchEnd)
            {
                // Briefly catches on with subtle unstable ballast hum
                float hum = Mathf.Abs(Mathf.Sin(t * 43f));
                return 0.80f + 0.20f * (1f - 0.35f * hum);
            }

            // Cut-out sputter back into darkness
            float tail = (u - catchEnd) / Mathf.Max(0.01f, 1f - catchEnd);
            float sputter = Mathf.Sin(tail * Mathf.PI * 6f);
            return (tail < 0.55f && sputter > 0.35f) ? 0.55f : 0.0f;
        }

        private static float Hash01(int n)
        {
            unchecked
            {
                uint x = (uint)n;
                x = (x ^ 61u) ^ (x >> 16);
                x *= 9u;
                x ^= x >> 4;
                x *= 0x27d4eb2du;
                x ^= x >> 15;
                return (x & 0x00FFFFFFu) / 16777216f;
            }
        }

        private void OnDestroy()
        {
            if (runtimePanelMat != null)
            {
                Destroy(runtimePanelMat);
                runtimePanelMat = null;
            }
        }
    }
}
