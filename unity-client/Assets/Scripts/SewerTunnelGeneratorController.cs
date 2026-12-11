using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Interactive portable gasoline generator inside the Sewer Tunnel rest chamber
    /// (Phase 3, X ~ 36.9, Z ~ 300, Y = -7.85).
    ///
    /// Powers the tunnel's hanging bulbs (both the 6-8 real PointLights and all
    /// emissive bulb renderers + table work lamp) while consuming fuel over time.
    /// Players can toggle the generator ON/OFF with [E], pick up nearby jerrycans
    /// (SewerTunnelFuelCanInteractable) to refuel it, and hear a spatial 3D
    /// procedural 4-stroke engine loop that attenuates naturally along the tunnel.
    ///
    /// When OFF or out of fuel, the tunnel remains 100% crossable with the [F]
    /// handheld flashlight (zero softlock).
    /// </summary>
    public class SewerTunnelGeneratorController : MonoBehaviour
    {
        public const float DefaultMaxFuel = 100f;
        public const float DefaultInitialFuel = 45f;
        public const float DefaultBurnRatePerSecond = 0.25f;   // 100 units ~= 400 s (~6.7 min), 45 units ~= 3 min
        public const float DefaultFuelCanAmount = 50f;
        public const float LowFuelWarningThreshold = 12f;

        [Header("Fuel & Runtime Parameters")]
        public float maxFuel = DefaultMaxFuel;
        public float currentFuel = DefaultInitialFuel;
        public float burnRatePerSecond = DefaultBurnRatePerSecond;
        public float fuelCanRefillAmount = DefaultFuelCanAmount;
        public float interactionRadius = 2.65f;

        [Header("Powered Tunnel Lighting")]
        public List<Light> poweredLights = new List<Light>();
        public List<float> poweredLightBaseIntensities = new List<float>();
        public List<MeshRenderer> poweredBulbRenderers = new List<MeshRenderer>();
        public Material bulbOffMaterial;
        public Material bulbOnMaterial;

        [Header("Generator Feedback Visuals")]
        public Transform vibratingEngineBlock;
        public MeshRenderer indicatorLedRenderer;
        public Material ledOffMaterial;
        public Material ledOnMaterial;
        public Transform candleFlameTransform;

        private bool isRunning = false;
        private int carriedFuelCans = 0;
        private Vector3 engineBaseLocalPos;
        private bool hasSavedEnginePos = false;
        private Vector3 candleBaseLocalScale;
        private bool hasSavedCandleScale = false;
        private float runtimeClock = 0f;

        private AudioSource engineLoopSource;
        private AudioSource sfxSource;
        private AudioClip engineLoopClip;
        private AudioClip startClip;
        private AudioClip stopClip;
        private AudioClip drySputterClip;
        private AudioClip fuelPourClip;
        private bool audioInitialized = false;

        public bool IsRunning => isRunning;
        public float CurrentFuel => currentFuel;
        public float FuelPercent => maxFuel > 0.001f ? Mathf.Clamp01(currentFuel / maxFuel) * 100f : 0f;
        public bool HasFuel => currentFuel > 0.01f;
        public bool IsLowFuel => HasFuel && currentFuel <= LowFuelWarningThreshold;
        public int CarriedFuelCans => carriedFuelCans;

        private void Awake()
        {
            CacheBaseTransforms();
            InitializeAudioIfNeeded();
            ApplyLightingState(forceMaterialSwap: true);
        }

        private void Start()
        {
            ApplyLightingState(forceMaterialSwap: true);
        }

        private void OnDisable()
        {
            if (engineLoopSource != null && engineLoopSource.isPlaying)
            {
                engineLoopSource.Stop();
            }
        }

        private void CacheBaseTransforms()
        {
            if (vibratingEngineBlock != null && !hasSavedEnginePos)
            {
                engineBaseLocalPos = vibratingEngineBlock.localPosition;
                hasSavedEnginePos = true;
            }
            if (candleFlameTransform != null && !hasSavedCandleScale)
            {
                candleBaseLocalScale = candleFlameTransform.localScale;
                hasSavedCandleScale = true;
            }
        }

        public bool IsPlayerInRange(Vector3 playerPos)
        {
            return Vector3.Distance(playerPos, transform.position) <= interactionRadius;
        }

        public bool CanRefuelFromCarriedCan()
        {
            return carriedFuelCans > 0 && currentFuel < maxFuel - 1f;
        }

        public void AddCarriedFuelCan(int count = 1)
        {
            if (count <= 0) return;
            carriedFuelCans += count;
        }

        public string GetPromptText(bool isSpanish)
        {
            int pct = Mathf.RoundToInt(FuelPercent);
            if (CanRefuelFromCarriedCan())
            {
                return isSpanish
                    ? $"[E] Echar gasolina al generador (Tanque: {pct}% • Bidones: {carriedFuelCans})"
                    : $"[E] Refuel generator (Tank: {pct}% • Cans: {carriedFuelCans})";
            }
            if (isRunning)
            {
                string lowTag = IsLowFuel
                    ? (isSpanish ? " — ¡Poca gasolina!" : " — Low fuel!")
                    : "";
                return isSpanish
                    ? $"[E] Apagar generador (Gasolina: {pct}%{lowTag})"
                    : $"[E] Turn off generator (Fuel: {pct}%{lowTag})";
            }
            if (!HasFuel)
            {
                return isSpanish
                    ? "[E] Generador sin gasolina — Recoge un bidón cercano"
                    : "[E] Generator out of fuel — Grab a nearby fuel can";
            }
            return isSpanish
                ? $"[E] Encender generador (Gasolina: {pct}%)"
                : $"[E] Start generator (Fuel: {pct}%)";
        }

        /// <summary>
        /// Main [E] interaction handler:
        ///   1. If player carries a fuel can and tank is not full -> pours fuel (+50%).
        ///   2. Otherwise toggles the generator ON/OFF (or sputters dry if empty).
        /// </summary>
        public void Interact()
        {
            if (CanRefuelFromCarriedCan())
            {
                carriedFuelCans--;
                Refuel(fuelCanRefillAmount);
                PlayOneShotSafe(fuelPourClip, 0.78f);
                return;
            }

            if (isRunning)
            {
                StopGenerator(playSound: true);
            }
            else
            {
                TryStartGenerator(playSound: true);
            }
        }

        public bool TryStartGenerator(bool playSound = true)
        {
            if (isRunning) return true;
            if (!HasFuel)
            {
                if (playSound) PlayOneShotSafe(drySputterClip, 0.75f);
                ApplyLightingState(forceMaterialSwap: true);
                return false;
            }

            isRunning = true;
            if (playSound)
            {
                PlayOneShotSafe(startClip, 0.72f);
                StartEngineLoopAudio();
            }
            ApplyLightingState(forceMaterialSwap: true);
            return true;
        }

        public void StopGenerator(bool playSound = true)
        {
            bool wasRunning = isRunning;
            isRunning = false;
            if (engineLoopSource != null && engineLoopSource.isPlaying)
            {
                engineLoopSource.Stop();
            }
            if (playSound && wasRunning)
            {
                PlayOneShotSafe(stopClip, 0.68f);
            }
            if (vibratingEngineBlock != null && hasSavedEnginePos)
            {
                vibratingEngineBlock.localPosition = engineBaseLocalPos;
            }
            ApplyLightingState(forceMaterialSwap: true);
        }

        public float Refuel(float amount)
        {
            if (amount <= 0f) return currentFuel;
            currentFuel = Mathf.Clamp(currentFuel + amount, 0f, maxFuel);
            return currentFuel;
        }

        /// <summary>
        /// Advances generator fuel burn, sputtering, lighting intensity, and subtle visual
        /// animations. Public so EditMode tests can drive fuel consumption deterministically
        /// without requiring a running PlayMode Update loop.
        /// </summary>
        public void TickGenerator(float deltaSeconds)
        {
            if (deltaSeconds <= 0f) return;
            runtimeClock += deltaSeconds;

            AnimateCandleFlame();

            if (!isRunning) return;

            currentFuel = Mathf.Max(0f, currentFuel - burnRatePerSecond * deltaSeconds);
            if (currentFuel <= 0.001f)
            {
                currentFuel = 0f;
                StopGenerator(playSound: Application.isPlaying);
                return;
            }

            // Subtle tungsten hum / low-fuel sputter modulation on active lights.
            float flicker = 1f;
            if (IsLowFuel)
            {
                float n = Mathf.PerlinNoise(runtimeClock * 8.5f, 1.37f);
                flicker = n < 0.25f ? 0.35f : (n < 0.42f ? 0.68f : 0.96f);
            }
            else
            {
                flicker = 0.96f + 0.04f * Mathf.Sin(runtimeClock * 23f);
            }

            ApplyLightIntensities(flicker);

            if (vibratingEngineBlock != null && hasSavedEnginePos)
            {
                float vibX = Mathf.Sin(runtimeClock * 88f) * 0.0022f;
                float vibY = Mathf.Cos(runtimeClock * 117f) * 0.0018f;
                vibratingEngineBlock.localPosition = engineBaseLocalPos + new Vector3(vibX, vibY, 0f);
            }

            if (engineLoopSource != null && Application.isPlaying)
            {
                if (!engineLoopSource.isPlaying) engineLoopSource.Play();
                engineLoopSource.pitch = IsLowFuel
                    ? Mathf.Lerp(0.82f, 1.02f, Mathf.PerlinNoise(runtimeClock * 5.2f, 4.1f))
                    : 1.0f;
            }
        }

        private void Update()
        {
            TickGenerator(Time.deltaTime);
        }

        private void AnimateCandleFlame()
        {
            if (candleFlameTransform == null || !hasSavedCandleScale) return;
            float n = Mathf.PerlinNoise(runtimeClock * 6.4f, 0.73f);
            float sy = Mathf.Lerp(0.86f, 1.18f, n);
            float sxz = Mathf.Lerp(0.92f, 1.08f, 1f - n);
            candleFlameTransform.localScale = new Vector3(
                candleBaseLocalScale.x * sxz,
                candleBaseLocalScale.y * sy,
                candleBaseLocalScale.z * sxz);
        }

        public void ApplyLightingState(bool forceMaterialSwap)
        {
            for (int i = 0; i < poweredLights.Count; i++)
            {
                Light l = poweredLights[i];
                if (l == null) continue;
                l.enabled = isRunning;
                if (isRunning && i < poweredLightBaseIntensities.Count)
                {
                    l.intensity = poweredLightBaseIntensities[i];
                }
            }

            if (forceMaterialSwap)
            {
                Material targetBulbMat = isRunning ? bulbOnMaterial : bulbOffMaterial;
                if (targetBulbMat != null)
                {
                    for (int i = 0; i < poweredBulbRenderers.Count; i++)
                    {
                        MeshRenderer mr = poweredBulbRenderers[i];
                        if (mr != null) mr.sharedMaterial = targetBulbMat;
                    }
                }

                if (indicatorLedRenderer != null)
                {
                    Material targetLedMat = isRunning ? ledOnMaterial : ledOffMaterial;
                    if (targetLedMat != null) indicatorLedRenderer.sharedMaterial = targetLedMat;
                }
            }
        }

        private void ApplyLightIntensities(float scale)
        {
            for (int i = 0; i < poweredLights.Count; i++)
            {
                Light l = poweredLights[i];
                if (l == null) continue;
                if (!l.enabled) l.enabled = true;
                float baseIntensity = (i < poweredLightBaseIntensities.Count) ? poweredLightBaseIntensities[i] : 0.70f;
                l.intensity = baseIntensity * scale;
            }
        }

        private void InitializeAudioIfNeeded()
        {
            if (audioInitialized || !Application.isPlaying) return;
            audioInitialized = true;

            engineLoopSource = gameObject.AddComponent<AudioSource>();
            engineLoopSource.playOnAwake = false;
            engineLoopSource.loop = true;
            engineLoopSource.spatialBlend = 1.0f;
            engineLoopSource.rolloffMode = AudioRolloffMode.Logarithmic;
            engineLoopSource.minDistance = 2.5f;
            engineLoopSource.maxDistance = 40.0f;
            engineLoopSource.dopplerLevel = 0f;
            engineLoopSource.volume = 0.42f;
            engineLoopClip = CreateGeneratorLoopClip();
            engineLoopSource.clip = engineLoopClip;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0.90f;
            sfxSource.rolloffMode = AudioRolloffMode.Logarithmic;
            sfxSource.minDistance = 2.0f;
            sfxSource.maxDistance = 26.0f;
            sfxSource.volume = 0.70f;

            startClip = CreateGeneratorStartClip();
            stopClip = CreateGeneratorStopClip();
            drySputterClip = CreateDrySputterClip();
            fuelPourClip = CreateFuelPourClip();
        }

        private void StartEngineLoopAudio()
        {
            InitializeAudioIfNeeded();
            if (engineLoopSource != null && engineLoopClip != null && !engineLoopSource.isPlaying)
            {
                engineLoopSource.Play();
            }
        }

        private void PlayOneShotSafe(AudioClip clip, float volume)
        {
            if (!Application.isPlaying) return;
            InitializeAudioIfNeeded();
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        // Seamless 2.0 s procedural 4-stroke portable generator chug (~26 Hz firing rate,
        // exact integer cycle count for zero-click looping).
        private static AudioClip CreateGeneratorLoopClip()
        {
            int sr = 22050;
            float dur = 2.0f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            System.Random rng = new System.Random(3309);
            float lp = 0f;
            const float firingHz = 26f; // 52 exact cycles in 2.0 s
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * firingHz * t);
                float h1 = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.44f;
                float h2 = Mathf.Sin(2f * Mathf.PI * 104f * t) * 0.24f;
                float h3 = Mathf.Sin(2f * Mathf.PI * 156f * t) * 0.12f;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.80f + white * 0.20f;
                float exhaustRattle = lp * (0.28f + 0.35f * pulse);
                data[i] = Mathf.Clamp((h1 + h2 + h3 + exhaustRattle) * (0.68f + 0.32f * pulse) * 0.62f, -0.95f, 0.95f);
            }
            // Crossfade last 600 samples with start for seamless loop
            int xf = 600;
            for (int i = 0; i < xf; i++)
            {
                float w = i / (float)xf;
                data[samples - xf + i] = Mathf.Lerp(data[samples - xf + i], data[i], w);
            }
            AudioClip clip = AudioClip.Create("SewerGeneratorLoop", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateGeneratorStartClip()
        {
            int sr = 22050;
            float dur = 0.72f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            System.Random rng = new System.Random(3311);
            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float u = t / dur;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.72f + white * 0.28f;
                // Pull-cord zip (0..0.28 s) followed by engine catch (0.28..0.72 s)
                float cordEnv = t < 0.28f ? Mathf.Sin((t / 0.28f) * Mathf.PI) : 0f;
                float catchEnv = t >= 0.24f ? Mathf.Sin(Mathf.Clamp01((t - 0.24f) / 0.48f) * Mathf.PI) : 0f;
                float freq = Mathf.Lerp(28f, 64f, u);
                phase += 2f * Mathf.PI * freq / sr;
                float motor = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.3f) * catchEnv;
                float cord = lp * 0.55f * cordEnv;
                data[i] = Mathf.Clamp((motor + cord) * 0.75f, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create("SewerGeneratorStart", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateGeneratorStopClip()
        {
            int sr = 22050;
            float dur = 0.80f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float u = t / dur;
                float freq = Mathf.Lerp(58f, 16f, u * u);
                phase += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Pow(Mathf.Max(0f, 1f - u), 1.3f);
                data[i] = (Mathf.Sin(phase) * 0.65f + Mathf.Sin(phase * 2.0f) * 0.25f) * env * 0.70f;
            }
            AudioClip clip = AudioClip.Create("SewerGeneratorStop", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateDrySputterClip()
        {
            int sr = 22050;
            float dur = 0.46f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            System.Random rng = new System.Random(3313);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.65f + white * 0.35f;
                float cough = Mathf.Sin(2f * Mathf.PI * 14f * t) > 0f ? 1f : 0.2f;
                float env = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                data[i] = lp * cough * env * 0.65f;
            }
            AudioClip clip = AudioClip.Create("SewerGeneratorDrySputter", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFuelPourClip()
        {
            int sr = 22050;
            float dur = 0.68f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            System.Random rng = new System.Random(3317);
            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float u = t / dur;
                float glugRate = 9.5f;
                float glugEnv = 0.45f + 0.55f * Mathf.Sin(2f * Mathf.PI * glugRate * t);
                float freq = Mathf.Lerp(210f, 340f, u) + 55f * Mathf.Sin(2f * Mathf.PI * glugRate * t);
                phase += 2f * Mathf.PI * freq / sr;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.84f + white * 0.16f;
                float env = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
                data[i] = (Mathf.Sin(phase) * 0.32f * glugEnv + lp * 0.50f) * env * 0.72f;
            }
            AudioClip clip = AudioClip.Create("SewerGeneratorFuelPour", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
