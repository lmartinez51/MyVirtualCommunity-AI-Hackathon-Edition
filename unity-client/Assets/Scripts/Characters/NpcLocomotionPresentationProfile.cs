using System;
using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    public enum NpcGaitStrategy
    {
        StandardBipedal = 0,
        CrutchSwingThrough = 1
    }

    /// <summary>
    /// Presentation-only locomotion parameters for humanoid NPCs.
    /// Does NOT store authoritative speeds in m/s; consumes effective physical speed
    /// supplied by World Core / peripheral controllers so movement and animation stay synchronized.
    /// </summary>
    [Serializable]
    public sealed class NpcLocomotionPresentationProfile
    {
        [Header("Identity & Strategy")]
        public string profileId = "presentation:generic-humanoid";
        public string archetypeCategory = "generic_humanoid";
        public NpcGaitStrategy gaitStrategy = NpcGaitStrategy.StandardBipedal;

        [Header("Stride & Cadence Synchronization")]
        [Tooltip("Length of ONE individual step in meters. Full L+R cycle length = 2 * stepLengthMeters.")]
        [Min(0.20f)] public float stepLengthMeters = 0.56f;
        [Tooltip("Optional subtle individual cadence multiplier (0.85-1.15).")]
        [Range(0.70f, 1.30f)] public float cadenceScale = 1.0f;
        [Tooltip("Stride distance per full crutch swing-through cycle (used when gaitStrategy == CrutchSwingThrough).")]
        [Min(0.25f)] public float crutchStrideLengthMeters = 0.62f;

        [Header("Lower Body Articulation (Degrees)")]
        [Range(8f, 40f)] public float maxHipSwingDegrees = 24f;
        [Range(8f, 50f)] public float maxKneeFlexionDegrees = 28f;
        [Tooltip("Dorsiflexion (negative X) at initial heel strike contact.")]
        [Range(-25f, 0f)] public float heelStrikePitchDegrees = -12f;
        [Tooltip("Plantarflexion (positive X) at late stance / toe-off push.")]
        [Range(0f, 30f)] public float toeOffPitchDegrees = 18f;
        [Tooltip("Slight upward toe clearance angle (negative X) during mid-swing.")]
        [Range(-20f, 0f)] public float swingFootClearanceDegrees = -8f;

        [Header("Upper Body & Contralateral Arms (Degrees)")]
        [Range(4f, 36f)] public float maxArmSwingDegrees = 20f;
        [Range(0f, 30f)] public float elbowFlexionDegrees = 12f;

        [Header("Pelvis, Torso & Head Dynamics")]
        [Range(0f, 0.04f)] public float pelvisBobMeters = 0.014f;
        [Range(0f, 0.025f)] public float pelvisSwayMeters = 0.008f;
        [Range(0f, 10f)] public float pelvisYawDegrees = 3.2f;
        [Range(0f, 8f)] public float pelvisRollDegrees = 2.2f;
        [Range(-4f, 12f)] public float torsoForwardLeanDegrees = 2.5f;
        [Range(0f, 10f)] public float torsoCounterTwistDegrees = 3.0f;
        [Range(0f, 1f)] public float headStabilizationFactor = 0.70f;

        [Header("Turn Anticipation & Transition Smoothing")]
        [Range(0f, 14f)] public float turnAnticipationYawDegrees = 6.0f;
        [Range(0f, 8f)] public float turnAnticipationBankDegrees = 2.4f;
        [Min(1f)] public float startBlendRate = 9.0f;
        [Min(1f)] public float stopBlendRate = 11.0f;
        [Min(1f)] public float speedSmoothingRate = 14.0f;

        /// <summary>
        /// Full bipedal cycle length (left step + right step = two steps) in meters.
        /// </summary>
        public float ComputeFullCycleLengthMeters()
        {
            if (gaitStrategy == NpcGaitStrategy.CrutchSwingThrough)
            {
                return Mathf.Max(0.25f, crutchStrideLengthMeters);
            }
            return 2f * Mathf.Max(0.20f, stepLengthMeters);
        }

        /// <summary>
        /// Exact angular frequency (rad/s) for advancing the walk cycle phase in sync with physical speed.
        /// </summary>
        public float ComputeCyclePhaseRateRadPerSec(float physicalSpeedMps)
        {
            if (physicalSpeedMps <= 0.0001f) return 0f;
            float fullCycleMeters = ComputeFullCycleLengthMeters();
            return (2f * Mathf.PI * physicalSpeedMps / fullCycleMeters) * Mathf.Clamp(cadenceScale, 0.70f, 1.30f);
        }

        /// <summary>
        /// Equivalent cadence in individual steps per minute at the supplied physical speed (m/s).
        /// </summary>
        public float ComputeStepsPerMinute(float physicalSpeedMps)
        {
            if (physicalSpeedMps <= 0.0001f) return 0f;
            float stepLen = gaitStrategy == NpcGaitStrategy.CrutchSwingThrough
                ? Mathf.Max(0.25f, crutchStrideLengthMeters)
                : Mathf.Max(0.20f, stepLengthMeters);
            return (physicalSpeedMps / stepLen) * 60f * Mathf.Clamp(cadenceScale, 0.70f, 1.30f);
        }

        public NpcLocomotionPresentationProfile Clone()
        {
            return new NpcLocomotionPresentationProfile
            {
                profileId = profileId,
                archetypeCategory = archetypeCategory,
                gaitStrategy = gaitStrategy,
                stepLengthMeters = stepLengthMeters,
                cadenceScale = cadenceScale,
                crutchStrideLengthMeters = crutchStrideLengthMeters,
                maxHipSwingDegrees = maxHipSwingDegrees,
                maxKneeFlexionDegrees = maxKneeFlexionDegrees,
                heelStrikePitchDegrees = heelStrikePitchDegrees,
                toeOffPitchDegrees = toeOffPitchDegrees,
                swingFootClearanceDegrees = swingFootClearanceDegrees,
                maxArmSwingDegrees = maxArmSwingDegrees,
                elbowFlexionDegrees = elbowFlexionDegrees,
                pelvisBobMeters = pelvisBobMeters,
                pelvisSwayMeters = pelvisSwayMeters,
                pelvisYawDegrees = pelvisYawDegrees,
                pelvisRollDegrees = pelvisRollDegrees,
                torsoForwardLeanDegrees = torsoForwardLeanDegrees,
                torsoCounterTwistDegrees = torsoCounterTwistDegrees,
                headStabilizationFactor = headStabilizationFactor,
                turnAnticipationYawDegrees = turnAnticipationYawDegrees,
                turnAnticipationBankDegrees = turnAnticipationBankDegrees,
                startBlendRate = startBlendRate,
                stopBlendRate = stopBlendRate,
                speedSmoothingRate = speedSmoothingRate
            };
        }
    }

    /// <summary>
    /// Optional per-instance component allowing any future NPC prefab or GameObject
    /// to override its locomotion presentation profile directly in the Inspector without
    /// touching central code. Its lifecycle is bound strictly to this GameObject instance:
    /// destroying the GameObject discards this override without altering global definitions
    /// stored in <see cref="NpcLocomotionProfileRegistry"/>.
    /// </summary>
    public sealed class NpcLocomotionProfileOverride : MonoBehaviour
    {
        [SerializeField] private NpcLocomotionPresentationProfile profile = new NpcLocomotionPresentationProfile();

        public NpcLocomotionPresentationProfile Profile => profile;

        public void SetProfile(NpcLocomotionPresentationProfile customProfile)
        {
            profile = customProfile != null ? customProfile.Clone() : new NpcLocomotionPresentationProfile();
        }
    }

    /// <summary>
    /// Explicit reason authorizing an instant transform snap instead of bounded 1.25x locomotion.
    /// Distance alone NEVER authorizes a teleport/snap during ordinary movement.
    /// </summary>
    public enum NpcPositionResyncReason
    {
        None = 0,
        InitialPlacement = 1,
        StageTransition = 2,
        ExplicitAuthoritativeResync = 3,
        ManholeShaftHandoff = 4
    }

    /// <summary>
    /// Shared Unity presentation-side recovery ceiling helper.
    /// Contractual parity with World Core `computeMaxCatchUpSpeedMps` (TypeScript):
    ///   maxCatchUpSpeedMps = Round(walkSpeedMps * 1.25, 2, MidpointRounding.AwayFromZero).
    /// Note: <see cref="DefaultStationarySettleMultiplier"/> (1.10x) applies ONLY to near-stationary
    /// arrival settling and is intentionally distinct from active locomotion catch-up (1.25x).
    /// </summary>
    public static class NpcLocomotionRecoveryPolicy
    {
        public const float DefaultCatchUpMultiplier = 1.25f;
        public const float DefaultStationarySettleMultiplier = 1.10f;
        public const float DefaultProportionalGain = 0.45f;

        /// <summary>
        /// Rounds a positive value * 1.25 to 2 decimals away from zero using exact decimal arithmetic,
        /// matching World Core's `computeMaxCatchUpSpeedMps`.
        /// </summary>
        public static float ComputeContractMaxCatchUpSpeed(float authoritativeSpeedMps)
        {
            if (float.IsNaN(authoritativeSpeedMps) || float.IsInfinity(authoritativeSpeedMps) || authoritativeSpeedMps <= 0.0001f)
            {
                return 0f;
            }
            decimal baseDec = (decimal)authoritativeSpeedMps;
            decimal rounded = Math.Round(baseDec * 1.25m, 2, MidpointRounding.AwayFromZero);
            return (float)rounded;
        }

        public static float ComputeMaxCatchUpSpeed(float authoritativeSpeedMps, float authoritativeMaxCatchUpMps = 0f)
        {
            if (float.IsNaN(authoritativeSpeedMps) || float.IsInfinity(authoritativeSpeedMps)) return 0f;
            float baseSpeed = Mathf.Max(0f, authoritativeSpeedMps);
            if (baseSpeed <= 0.0001f) return 0f;
            float policyCeiling = ComputeContractMaxCatchUpSpeed(baseSpeed);
            if (!float.IsNaN(authoritativeMaxCatchUpMps) &&
                !float.IsInfinity(authoritativeMaxCatchUpMps) &&
                authoritativeMaxCatchUpMps > 0.01f)
            {
                return Mathf.Max(baseSpeed, Mathf.Min(policyCeiling, authoritativeMaxCatchUpMps));
            }
            return policyCeiling;
        }

        public static float ComputeBoundedStepSpeed(
            float authoritativeSpeedMps,
            float distXZ,
            float authoritativeMaxCatchUpMps = 0f,
            float proportionalGain = DefaultProportionalGain)
        {
            if (float.IsNaN(authoritativeSpeedMps) || float.IsInfinity(authoritativeSpeedMps)) return 0f;
            float baseSpeed = Mathf.Max(0f, authoritativeSpeedMps);
            if (baseSpeed <= 0.0001f) return 0f;
            float maxCatchUp = ComputeMaxCatchUpSpeed(baseSpeed, authoritativeMaxCatchUpMps);
            float safeDist = (!float.IsNaN(distXZ) && !float.IsInfinity(distXZ)) ? Mathf.Max(0f, distXZ) : 0f;
            float safeGain = (!float.IsNaN(proportionalGain) && !float.IsInfinity(proportionalGain)) ? Mathf.Max(0f, proportionalGain) : 0f;
            float rawTarget = baseSpeed + safeDist * safeGain;
            return Mathf.Clamp(rawTarget, baseSpeed, maxCatchUp);
        }

        /// <summary>
        /// Separate bounded settle speed for bringing a stationary/waiting NPC cleanly onto its exact anchor.
        /// </summary>
        public static float ComputeStationarySettleSpeed(float baseReferenceSpeedMps, float distXZ)
        {
            float refSpeed = (!float.IsNaN(baseReferenceSpeedMps) && !float.IsInfinity(baseReferenceSpeedMps))
                ? Mathf.Max(0.10f, baseReferenceSpeedMps)
                : 1.05f;
            float safeDist = (!float.IsNaN(distXZ) && !float.IsInfinity(distXZ)) ? Mathf.Max(0f, distXZ) : 0f;
            float ceiling = refSpeed * DefaultStationarySettleMultiplier;
            return Mathf.Clamp(safeDist * 1.20f, Mathf.Min(0.35f, ceiling), ceiling);
        }
    }
}

