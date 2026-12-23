using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Auxiliary 1990s-style vintage desk telephone on the surveillance workstation desk.
    /// In the simplified Hotel exit flow, this component is enabled in BackroomsLevel1Scene.unity
    /// so its Start() automatically bootstraps HotelNarrativeCoordinator on every Hotel visit.
    /// Features geometry-aware 3D spatial audio with low-pass slab muffling and smooth interpolation.
    /// </summary>
    public sealed class RemanenciaAuxDeskPhone : MonoBehaviour
    {
        public const float MaxAnswerDistance = 2.60f;
        public const float MinAcousticDistance = 2.0f;
        public const float MaxAcousticDistance = 55.0f;
        public const float ClearLowPassCutoffHz = 22000f;
        public const float OccludedLowPassCutoffHz = 850f;
        public const float MinOccludedVolumeMultiplier = 0.14f;
        public const float FirstFloorSlabYThreshold = -47.20f;
        public const float AttenuationLerpSpeed = 6.0f;

        [SerializeField] private AudioSource ringAudioSource;
        [SerializeField] private float ringVolume = 0.42f;

        [Header("1990s Lower Illuminated Button LEDs (Narrative-Ready)")]
        [SerializeField] private Renderer speakerLedRenderer;
        [SerializeField] private Renderer messageLedRenderer;
        [SerializeField] private Renderer callLedRenderer;

        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorPropId = Shader.PropertyToID("_EmissionColor");

        private static readonly Color SpeakerLedOffColor = new Color(0.10f, 0.16f, 0.12f, 1f);
        private static readonly Color SpeakerLedOnBaseColor = new Color(0.22f, 0.92f, 0.46f, 1f);
        private static readonly Color SpeakerLedOnEmissionColor = new Color(0.18f, 2.20f, 0.80f, 1f);

        private static readonly Color MessageLedOffColor = new Color(0.18f, 0.11f, 0.08f, 1f);
        private static readonly Color MessageLedOnBaseColor = new Color(0.98f, 0.56f, 0.16f, 1f);
        private static readonly Color MessageLedOnEmissionColor = new Color(2.40f, 1.05f, 0.18f, 1f);

        private static readonly Color CallLedOffColor = new Color(0.20f, 0.07f, 0.07f, 1f);
        private static readonly Color CallLedOnBaseColor = new Color(1.00f, 0.24f, 0.14f, 1f);
        private static readonly Color CallLedOnEmissionColor = new Color(2.80f, 0.42f, 0.18f, 1f);

        private AudioLowPassFilter lowPassFilter;
        private AudioClip proceduralRingClip;
        private AudioListener cachedListener;
        private Transform cachedPlayerRoot;
        private MaterialPropertyBlock ledPropertyBlock;
        private float currentOcclusion01;
        private float currentAppliedVolume;
        private float currentAppliedCutoffHz = ClearLowPassCutoffHz;
        private float acousticSampleTimer;
        private float ringStartTime;
        private float currentCallLedIntensity;

        private static readonly Vector3[] PhoneSampleOffsets =
        {
            new Vector3(0f, 0.12f, 0f),
            new Vector3(-0.22f, 0.25f, 0f),
            new Vector3(0.22f, 0.25f, 0f)
        };

        public int RingTriggerCount { get; private set; }
        public bool IsRinging => ringAudioSource != null && ringAudioSource.isPlaying;
        public float BaseRingVolume => ringVolume;
        public float CurrentOcclusion01 => currentOcclusion01;
        public float CurrentAppliedVolume => currentAppliedVolume;
        public float CurrentAppliedCutoffHz => currentAppliedCutoffHz;
        public bool IsSpeakerLedLit { get; private set; }
        public bool IsMessageLedLit { get; private set; }
        public bool IsCallLedLit { get; private set; }

        private void Awake()
        {
            EnsureAudioSource();
            EnsureAnswerCollider();
            ResolveLedRenderers();
            ApplyInitialLedStates();
        }

        private void Start()
        {
            if (Application.isPlaying)
            {
                var coord = HotelNarrativeCoordinator.EnsureOnPhone(this, syncIfNeeded: false);
                if (coord != null)
                {
                    coord.SyncFromProgression(allowAudibleRingOnNewTransition: true);
                }
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || !IsRinging || ringAudioSource == null) return;

            acousticSampleTimer -= Time.unscaledDeltaTime;
            if (acousticSampleTimer <= 0f)
            {
                acousticSampleTimer = 0.08f;
                Vector3 listenerPos = GetActiveListenerPosition();
                EvaluateAcousticStateForPosition(
                    listenerPos,
                    out float targetOcclusion,
                    out _,
                    out _,
                    out _);
                currentOcclusion01 = Mathf.Lerp(currentOcclusion01, targetOcclusion, Mathf.Clamp01(Time.unscaledDeltaTime * AttenuationLerpSpeed + 0.25f));
            }

            float targetVol = ringVolume * Mathf.Lerp(1.0f, MinOccludedVolumeMultiplier, currentOcclusion01);
            float targetCutoff = Mathf.Lerp(ClearLowPassCutoffHz, OccludedLowPassCutoffHz, currentOcclusion01);
            float blend = Mathf.Clamp01(Time.unscaledDeltaTime * AttenuationLerpSpeed);
            currentAppliedVolume = Mathf.Lerp(currentAppliedVolume, targetVol, blend);
            currentAppliedCutoffHz = Mathf.Lerp(currentAppliedCutoffHz, targetCutoff, blend);

            ringAudioSource.volume = currentAppliedVolume;
            if (lowPassFilter != null)
            {
                lowPassFilter.cutoffFrequency = currentAppliedCutoffHz;
            }

            // Pulse the lower CALL indicator in sync with the 2.4 s dual-burst vintage ring cadence.
            float phase = (Time.unscaledTime - ringStartTime) % 2.4f;
            if (phase < 0f) phase += 2.4f;
            bool inBurst = (phase >= 0.05f && phase <= 0.75f) || (phase >= 1.25f && phase <= 1.95f);
            float targetCallIntensity = inBurst ? 1.0f : 0.18f;
            currentCallLedIntensity = Mathf.Lerp(currentCallLedIntensity, targetCallIntensity, Mathf.Clamp01(Time.unscaledDeltaTime * 18f));
            IsCallLedLit = true;
            ApplyLedState(callLedRenderer, true, CallLedOffColor, CallLedOnBaseColor, CallLedOnEmissionColor, currentCallLedIntensity);
        }

        public void SetSpeakerLed(bool lit)
        {
            IsSpeakerLedLit = lit;
            ResolveLedRenderers();
            ApplyLedState(speakerLedRenderer, lit, SpeakerLedOffColor, SpeakerLedOnBaseColor, SpeakerLedOnEmissionColor, lit ? 1.0f : 0f);
        }

        public void SetMessageLed(bool lit)
        {
            IsMessageLedLit = lit;
            ResolveLedRenderers();
            ApplyLedState(messageLedRenderer, lit, MessageLedOffColor, MessageLedOnBaseColor, MessageLedOnEmissionColor, lit ? 1.0f : 0f);
        }

        public void SetCallLed(bool lit)
        {
            IsCallLedLit = lit;
            currentCallLedIntensity = lit ? 1.0f : 0f;
            ResolveLedRenderers();
            ApplyLedState(callLedRenderer, lit, CallLedOffColor, CallLedOnBaseColor, CallLedOnEmissionColor, currentCallLedIntensity);
        }

        public void SetLedRenderers(Renderer speaker, Renderer message, Renderer call)
        {
            speakerLedRenderer = speaker;
            messageLedRenderer = message;
            callLedRenderer = call;
            ApplyInitialLedStates();
        }

        private void ResolveLedRenderers()
        {
            if (speakerLedRenderer == null) speakerLedRenderer = FindChildRenderer("PhoneBtn_Speaker_Led");
            if (messageLedRenderer == null) messageLedRenderer = FindChildRenderer("PhoneBtn_Message_Led");
            if (callLedRenderer == null) callLedRenderer = FindChildRenderer("PhoneBtn_Call_Led");
        }

        private Renderer FindChildRenderer(string childName)
        {
            Transform[] children = GetComponentsInChildren<Transform>(includeInactive: true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != null && string.Equals(children[i].name, childName, System.StringComparison.Ordinal))
                {
                    return children[i].GetComponent<Renderer>();
                }
            }
            return null;
        }

        private void ApplyInitialLedStates()
        {
            ApplyLedState(speakerLedRenderer, IsSpeakerLedLit, SpeakerLedOffColor, SpeakerLedOnBaseColor, SpeakerLedOnEmissionColor, IsSpeakerLedLit ? 1.0f : 0f);
            ApplyLedState(messageLedRenderer, IsMessageLedLit, MessageLedOffColor, MessageLedOnBaseColor, MessageLedOnEmissionColor, IsMessageLedLit ? 1.0f : 0f);
            ApplyLedState(callLedRenderer, IsCallLedLit, CallLedOffColor, CallLedOnBaseColor, CallLedOnEmissionColor, IsCallLedLit ? currentCallLedIntensity : 0f);
        }

        private void ApplyLedState(
            Renderer targetRenderer,
            bool lit,
            Color offColor,
            Color onBaseColor,
            Color onEmissionColor,
            float intensity)
        {
            if (targetRenderer == null) return;
            if (ledPropertyBlock == null) ledPropertyBlock = new MaterialPropertyBlock();

            float k = lit ? Mathf.Clamp01(intensity) : 0f;
            Color baseCol = Color.Lerp(offColor, onBaseColor, k);
            Color emissCol = lit ? onEmissionColor * k : Color.black;

            targetRenderer.GetPropertyBlock(ledPropertyBlock);
            ledPropertyBlock.SetColor(BaseColorPropId, baseCol);
            ledPropertyBlock.SetColor(ColorPropId, baseCol);
            ledPropertyBlock.SetColor(EmissionColorPropId, emissCol);
            targetRenderer.SetPropertyBlock(ledPropertyBlock);
        }

        public bool IsWithinInteractionRange(Vector3 playerPosition)
        {
            return Vector3.Distance(transform.position, playerPosition) <= MaxAnswerDistance;
        }

        public string GetAnswerPromptText(bool isEs, bool isDepartureRequest = false)
        {
            return isEs
                ? "Presiona [E] — Contestar el teléfono"
                : "Press [E] — Answer the telephone";
        }

        public void EnsureAnswerCollider()
        {
            if (GetComponent<Collider>() != null) return;
            var box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.08f, 0f);
            box.size = new Vector3(0.32f, 0.24f, 0.30f);
        }

        private void OnDestroy()
        {
            if (proceduralRingClip != null)
            {
                if (Application.isPlaying) Destroy(proceduralRingClip);
                else DestroyImmediate(proceduralRingClip);
                proceduralRingClip = null;
            }
        }

        public void TriggerRingCue()
        {
            StartContinuousRing();
        }

        /// <summary>
        /// Starts a continuous, looping, geometry-aware spatialized vintage ring.
        /// Restores base volume and filter state before playback.
        /// </summary>
        public void StartContinuousRing()
        {
            EnsureAudioSource();
            if (ringAudioSource == null) return;

            if (ringAudioSource.isPlaying && ringAudioSource.loop)
            {
                return;
            }

            RingTriggerCount++;
            if (proceduralRingClip == null)
            {
                proceduralRingClip = CreateProceduralVintageRingClip();
            }

            ResetAcousticState();
            ringStartTime = Time.unscaledTime;
            ringAudioSource.Stop();
            ringAudioSource.clip = proceduralRingClip;
            ringAudioSource.volume = ringVolume;
            ringAudioSource.loop = true;
            ringAudioSource.Play();
            SetCallLed(true);
        }

        public void StopRing()
        {
            if (ringAudioSource != null)
            {
                ringAudioSource.loop = false;
                ringAudioSource.Stop();
            }
            ResetAcousticState();
            SetCallLed(false);
        }

        public void ResetCueCountForTesting()
        {
            RingTriggerCount = 0;
            StopRing();
        }

        private void ResetAcousticState()
        {
            currentOcclusion01 = 0f;
            currentAppliedVolume = ringVolume;
            currentAppliedCutoffHz = ClearLowPassCutoffHz;
            acousticSampleTimer = 0f;
            if (ringAudioSource != null)
            {
                ringAudioSource.volume = ringVolume;
            }
            if (lowPassFilter != null)
            {
                lowPassFilter.cutoffFrequency = ClearLowPassCutoffHz;
            }
        }

        /// <summary>
        /// Computes distance rolloff gain and geometry occlusion (0 = clear path, 1 = fully occluded/slab)
        /// from a listener world position to the telephone using non-trigger raycasts.
        /// Exposed for deterministic EditMode/PlayMode acoustic verification.
        /// </summary>
        public void EvaluateAcousticStateForPosition(
            Vector3 listenerWorldPos,
            out float occlusion01,
            out float distanceGain,
            out float targetVolume,
            out float targetCutoffHz)
        {
            Vector3 phonePos = transform.position;
            float dist = Vector3.Distance(listenerWorldPos, phonePos);
            distanceGain = EvaluateDistanceRolloff(dist);

            int blockedRays = 0;
            int totalRays = PhoneSampleOffsets.Length;
            for (int i = 0; i < totalRays; i++)
            {
                Vector3 samplePoint = phonePos + PhoneSampleOffsets[i];
                if (IsPathBlockedBySolidGeometry(listenerWorldPos, samplePoint))
                {
                    blockedRays++;
                }
            }

            float rayOcclusion = (float)blockedRays / totalRays;
            // Additional slab penalty when listener is on the first floor (Y >= -47.20m) and rays are obstructed.
            bool listenerUpstairs = listenerWorldPos.y >= FirstFloorSlabYThreshold;
            if (listenerUpstairs && rayOcclusion > 0f)
            {
                rayOcclusion = Mathf.Clamp01(Mathf.Max(rayOcclusion, 0.85f));
            }

            occlusion01 = rayOcclusion;
            float occMultiplier = Mathf.Lerp(1.0f, MinOccludedVolumeMultiplier, occlusion01);
            targetVolume = ringVolume * distanceGain * occMultiplier;
            targetCutoffHz = Mathf.Lerp(ClearLowPassCutoffHz, OccludedLowPassCutoffHz, occlusion01);
        }

        public static float EvaluateDistanceRolloff(float distance)
        {
            if (distance <= MinAcousticDistance) return 1.0f;
            if (distance >= MaxAcousticDistance) return 0.0f;
            float t = Mathf.InverseLerp(MinAcousticDistance, MaxAcousticDistance, distance);
            // Smooth curve staying clearly perceptible across 20m-40m ground-floor spawn distances
            // while still attenuating naturally to silence at 55m.
            return Mathf.Pow(1.0f - t, 1.35f);
        }

        private bool IsPathBlockedBySolidGeometry(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.05f) return false;

            RaycastHit[] hits = Physics.RaycastAll(from, delta / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                Transform t = col.transform;
                if (t == transform || t.IsChildOf(transform)) continue;
                if (cachedPlayerRoot != null && (t == cachedPlayerRoot || t.IsChildOf(cachedPlayerRoot))) continue;
                if (hits[i].distance < 0.10f) continue;
                if (hits[i].distance > dist - 0.12f) continue;
                return true;
            }
            return false;
        }

        private Vector3 GetActiveListenerPosition()
        {
            if (cachedListener == null || !cachedListener.isActiveAndEnabled)
            {
                cachedListener = FindFirstObjectByType<AudioListener>();
            }
            if (cachedPlayerRoot == null)
            {
                var fp = FindFirstObjectByType<World.FirstPersonPlayer>();
                if (fp != null) cachedPlayerRoot = fp.transform;
            }
            if (cachedListener != null)
            {
                return cachedListener.transform.position;
            }
            if (Camera.main != null)
            {
                return Camera.main.transform.position;
            }
            return transform.position;
        }

        private void EnsureAudioSource()
        {
            if (ringAudioSource == null)
            {
                ringAudioSource = GetComponent<AudioSource>();
            }
            if (ringAudioSource == null)
            {
                ringAudioSource = gameObject.AddComponent<AudioSource>();
                ringAudioSource.playOnAwake = false;
                ringAudioSource.loop = false;
            }

            ringAudioSource.spatialBlend = 1.0f;
            ringAudioSource.minDistance = MinAcousticDistance;
            ringAudioSource.maxDistance = MaxAcousticDistance;
            ringAudioSource.rolloffMode = AudioRolloffMode.Custom;
            ringAudioSource.SetCustomCurve(AudioSourceCurveType.CustomRolloff, BuildAcousticRolloffCurve());
            ringAudioSource.dopplerLevel = 0f;

            if (lowPassFilter == null)
            {
                lowPassFilter = GetComponent<AudioLowPassFilter>();
            }
            if (lowPassFilter == null)
            {
                lowPassFilter = gameObject.AddComponent<AudioLowPassFilter>();
            }
            lowPassFilter.cutoffFrequency = currentAppliedCutoffHz;
            lowPassFilter.lowpassResonanceQ = 1.0f;
        }

        private static AnimationCurve BuildAcousticRolloffCurve()
        {
            var keys = new Keyframe[]
            {
                new Keyframe(0.00f, 1.00f),
                new Keyframe(0.04f, 1.00f),
                new Keyframe(0.25f, 0.72f),
                new Keyframe(0.50f, 0.44f),
                new Keyframe(0.75f, 0.21f),
                new Keyframe(0.90f, 0.08f),
                new Keyframe(1.00f, 0.00f)
            };
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < curve.length; i++)
            {
                curve.SmoothTangents(i, 0f);
            }
            return curve;
        }

        /// <summary>
        /// Synthesizes an original 2.4-second North American vintage dual-tone desk bell ring
        /// (440 Hz + 480 Hz amplitude-modulated at 20 Hz, two brief bursts) with zero external assets.
        /// </summary>
        private static AudioClip CreateProceduralVintageRingClip()
        {
            const int sampleRate = 22050;
            const float durationSec = 2.4f;
            int totalSamples = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                bool inBurst1 = t >= 0.05f && t <= 0.75f;
                bool inBurst2 = t >= 1.25f && t <= 1.95f;
                if (!inBurst1 && !inBurst2) continue;

                float tone = 0.5f * (Mathf.Sin(2f * Mathf.PI * 440f * t) + Mathf.Sin(2f * Mathf.PI * 480f * t));
                float rattle = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 20f * t);
                samples[i] = tone * rattle * 0.45f;
            }

            AudioClip clip = AudioClip.Create("Remanencia_AuxDeskPhone_Ring", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
