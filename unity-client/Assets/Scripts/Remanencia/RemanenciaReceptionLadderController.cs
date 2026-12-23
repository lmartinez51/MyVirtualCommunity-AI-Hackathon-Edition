using MyVirtualCommunity.Client.Progression;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Controls the physical 3D painter's step-ladder (BackroomsProp_StepLadder) in Reception
    /// for the one-time CAM 03 live CCTV strobe fall event.
    /// Keeps the ladder standing inside the saved scene asset so EditMode architectural invariants
    /// stay intact, and switches it cleanly to the fallen pose matching Recepcion_escalera_caida_2048x1152.jpg
    /// only at runtime (during the blackout or on reload when remanencia_cam03_ladder_fallen is committed).
    /// Also synthesizes a muffled 3D metallic/wooden ladder impact clang heard from Reception through walls.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RemanenciaReceptionLadderController : MonoBehaviour
    {
        public const float ReceptionFloorY = -50.00f;

        // Calibrated fallen pose matching Recepcion_escalera_caida_2048x1152.jpg (Frame C):
        // Lying on its side just North-West of the standing spot, right of the twin elevators from CAM 03,
        // top platform pointing toward North (+Z) near the white floor line, climbing treads facing East (+X) toward CAM 03.
        public static readonly Vector3 FallenTargetAnchorXZ = new Vector3(8.85f, -49.70f, 8.15f);
        public static readonly Vector3 FallenFrontDir = new Vector3(0.985f, 0f, -0.174f);
        public static readonly Vector3 FallenApexDir = new Vector3(0.174f, 0f, 0.985f);

        private Vector3 standingPosition;
        private Quaternion standingRotation;
        private Vector3 standingColliderCenter;
        private Vector3 standingColliderSize;
        private bool standingCaptured;

        private BoxCollider cachedCollider;
        private AudioSource clangSource;
        private AudioLowPassFilter clangLowPass;
        private AudioClip proceduralClangClip;

        public bool IsFallen { get; private set; }
        public int ClangPlayCount { get; private set; }

        private void Awake()
        {
            CaptureStandingPose();
            EnsureClangAudio();
        }

        private void Start()
        {
            if (Application.isPlaying &&
                PlayerProgressionService.Shared != null &&
                PlayerProgressionService.Shared.HasRemanenciaCam03LadderFallen())
            {
                ApplyFallenPose();
            }
        }

        private void OnDestroy()
        {
            if (proceduralClangClip != null)
            {
                if (Application.isPlaying) Destroy(proceduralClangClip);
                else DestroyImmediate(proceduralClangClip);
                proceduralClangClip = null;
            }
        }

        public void CaptureStandingPose()
        {
            if (standingCaptured) return;
            standingPosition = transform.position;
            standingRotation = transform.rotation;
            cachedCollider = GetComponent<BoxCollider>();
            if (cachedCollider != null)
            {
                standingColliderCenter = cachedCollider.center;
                standingColliderSize = cachedCollider.size;
            }
            standingCaptured = true;
        }

        /// <summary>
        /// Moves the 3D ladder to its fallen pose resting flush on ReceptionFloorY (-50.00 m),
        /// well clear of the twin elevator doors (X = 3.41). Idempotent.
        /// </summary>
        public void ApplyFallenPose()
        {
            CaptureStandingPose();

            Quaternion fallenRot = Quaternion.LookRotation(FallenFrontDir.normalized, FallenApexDir.normalized);
            transform.rotation = fallenRot;
            transform.position = FallenTargetAnchorXZ;

            // Seat lowest visual point flush on ReceptionFloorY (-50.00 m) with zero float or floor penetration.
            Renderer[] rends = GetComponentsInChildren<Renderer>(includeInactive: true);
            if (rends != null && rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++)
                {
                    if (rends[i] != null) b.Encapsulate(rends[i].bounds);
                }
                float deltaY = ReceptionFloorY - b.min.y;
                transform.position += new Vector3(0f, deltaY, 0f);
            }

            if (cachedCollider == null) cachedCollider = GetComponent<BoxCollider>();
            if (cachedCollider != null)
            {
                // Slightly slimmed envelope matching fallen side profile so elevators stay unobstructed
                cachedCollider.center = new Vector3(0f, 0.74f, 0.01f);
                cachedCollider.size = new Vector3(0.56f, 1.48f, 1.06f);
            }

            Physics.SyncTransforms();
            IsFallen = true;
        }

        public void RestoreStandingPose()
        {
            if (!standingCaptured) return;
            transform.position = standingPosition;
            transform.rotation = standingRotation;
            if (cachedCollider == null) cachedCollider = GetComponent<BoxCollider>();
            if (cachedCollider != null)
            {
                cachedCollider.center = standingColliderCenter;
                cachedCollider.size = standingColliderSize;
            }
            Physics.SyncTransforms();
            IsFallen = false;
        }

        /// <summary>
        /// Plays a muffled, multi-bounce metallic/wooden ladder impact from Reception's 3D coordinates,
        /// designed to travel through hotel walls to the Surveillance Room (~25.5 m away).
        /// </summary>
        public void PlayMuffledFallClang()
        {
            EnsureClangAudio();
            if (clangSource == null) return;
            if (proceduralClangClip == null)
            {
                proceduralClangClip = CreateProceduralLadderFallClip();
            }

            ClangPlayCount++;
            clangSource.Stop();
            clangSource.clip = proceduralClangClip;
            clangSource.volume = 0.85f;
            clangSource.Play();
        }

        private void EnsureClangAudio()
        {
            if (clangSource == null)
            {
                clangSource = GetComponent<AudioSource>();
            }
            if (clangSource == null)
            {
                clangSource = gameObject.AddComponent<AudioSource>();
                clangSource.playOnAwake = false;
                clangSource.loop = false;
            }

            clangSource.spatialBlend = 1.0f;
            clangSource.minDistance = 2.0f;
            clangSource.maxDistance = 55.0f;
            clangSource.dopplerLevel = 0f;
            clangSource.rolloffMode = AudioRolloffMode.Custom;
            clangSource.SetCustomCurve(AudioSourceCurveType.CustomRolloff, BuildRolloffCurve());

            if (clangLowPass == null)
            {
                clangLowPass = GetComponent<AudioLowPassFilter>();
            }
            if (clangLowPass == null)
            {
                clangLowPass = gameObject.AddComponent<AudioLowPassFilter>();
            }
            // Heavily muffled low-pass so it sounds like a heavy impact travelling through concrete hotel walls.
            clangLowPass.cutoffFrequency = 540f;
            clangLowPass.lowpassResonanceQ = 1.15f;
        }

        private static AnimationCurve BuildRolloffCurve()
        {
            var keys = new Keyframe[]
            {
                new Keyframe(0.00f, 1.00f),
                new Keyframe(0.06f, 0.96f),
                new Keyframe(0.35f, 0.62f),
                new Keyframe(0.55f, 0.42f), // ~25.5 m distance to Surveillance Room remains unmistakably audible
                new Keyframe(0.80f, 0.16f),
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
        /// Synthesizes a 1.35 s wooden + galvanized-hinge stepladder impact with secondary bounce and floor rattle.
        /// Zero external audio asset dependencies.
        /// </summary>
        private static AudioClip CreateProceduralLadderFallClip()
        {
            const int sampleRate = 22050;
            const float durationSec = 1.35f;
            int totalSamples = Mathf.RoundToInt(sampleRate * durationSec);
            float[] samples = new float[totalSamples];

            uint rng = 0x5A17C9E1u;
            float NextNoise()
            {
                rng ^= rng << 13;
                rng ^= rng >> 17;
                rng ^= rng << 5;
                return ((rng & 0xFFFFu) / 32767.5f) - 1f;
            }

            float AddImpact(float t, float t0, float gain, float thumpHz, float ringHz)
            {
                float dt = t - t0;
                if (dt < 0f) return 0f;
                float thump = Mathf.Sin(2f * Mathf.PI * thumpHz * dt) * Mathf.Exp(-dt * 14f);
                float body = Mathf.Sin(2f * Mathf.PI * (thumpHz * 1.95f) * dt) * Mathf.Exp(-dt * 20f) * 0.55f;
                float metal = (Mathf.Sin(2f * Mathf.PI * ringHz * dt) * 0.45f
                             + Mathf.Sin(2f * Mathf.PI * (ringHz * 1.47f) * dt) * 0.30f) * Mathf.Exp(-dt * 6.5f);
                float slap = NextNoise() * Mathf.Exp(-dt * 34f) * 0.50f;
                return gain * (thump + body + metal + slap);
            }

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float s = 0f;
                s += AddImpact(t, 0.02f, 0.72f, 92f, 340f);  // Primary side slam
                s += AddImpact(t, 0.24f, 0.38f, 118f, 410f); // First rebound bounce
                s += AddImpact(t, 0.41f, 0.18f, 134f, 480f); // Spreader stay / foot rattle
                s += AddImpact(t, 0.53f, 0.09f, 150f, 520f); // Final settle tap
                samples[i] = Mathf.Clamp(s, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("Remanencia_LadderFall_MuffledClang", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
