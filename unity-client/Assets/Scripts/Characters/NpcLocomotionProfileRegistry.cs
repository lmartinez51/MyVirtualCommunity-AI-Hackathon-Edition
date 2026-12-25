using System;
using System.Collections.Generic;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Central three-tier registry resolving presentation-only locomotion profiles:
    /// 1. Explicit per-object override (<see cref="NpcLocomotionProfileOverride"/>) or globally registered per-NPC profile.
    /// 2. Archetype / category default profile.
    /// 3. Generic humanoid fallback profile (never fails for future NPCs).
    ///
    /// Lifecycle contract:
    /// - Entries registered via <see cref="RegisterProfile"/> are GLOBAL definitions keyed by <c>npcId</c>,
    ///   NOT owned by any single GameObject instance. Destroying or disabling an NPC GameObject does NOT
    ///   remove its global definition; newly spawned instances of the same <c>npcId</c> continue resolving it.
    /// - Per-instance overrides belong on <see cref="NpcLocomotionProfileOverride"/>, which is destroyed
    ///   automatically with its GameObject without affecting global registry entries.
    /// - Call <see cref="UnregisterProfile"/> or <see cref="ClearCustomProfiles"/> explicitly to remove global
    ///   definitions (e.g., on domain teardown or test TearDown).
    ///
    /// Adding new NPCs (including custom gaits) requires only calling RegisterProfile
    /// or attaching NpcLocomotionProfileOverride — zero edits to NpcAnimationController.
    /// </summary>
    public static class NpcLocomotionProfileRegistry
    {
        private static readonly Dictionary<string, NpcLocomotionPresentationProfile> BuiltInByNpcId =
            new Dictionary<string, NpcLocomotionPresentationProfile>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, NpcLocomotionPresentationProfile> CustomByNpcId =
            new Dictionary<string, NpcLocomotionPresentationProfile>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, NpcLocomotionPresentationProfile> ByArchetype =
            new Dictionary<string, NpcLocomotionPresentationProfile>(StringComparer.OrdinalIgnoreCase);

        private static readonly NpcLocomotionPresentationProfile GenericHumanoidDefault =
            new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:generic-humanoid-default",
                archetypeCategory = "generic_humanoid",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.56f,
                cadenceScale = 1.0f,
                maxHipSwingDegrees = 24f,
                maxKneeFlexionDegrees = 28f,
                heelStrikePitchDegrees = -12f,
                toeOffPitchDegrees = 17f,
                swingFootClearanceDegrees = -8f,
                maxArmSwingDegrees = 19f,
                elbowFlexionDegrees = 12f,
                pelvisBobMeters = 0.013f,
                pelvisSwayMeters = 0.008f,
                pelvisYawDegrees = 3.0f,
                pelvisRollDegrees = 2.0f,
                torsoForwardLeanDegrees = 2.2f,
                torsoCounterTwistDegrees = 2.8f,
                headStabilizationFactor = 0.70f,
                turnAnticipationYawDegrees = 6.0f,
                turnAnticipationBankDegrees = 2.2f,
                startBlendRate = 9.0f,
                stopBlendRate = 11.0f,
                speedSmoothingRate = 14.0f
            };

        static NpcLocomotionProfileRegistry()
        {
            RegisterArchetypeDefaults();
            RegisterBuiltInNpcProfiles();
        }

        private static void RegisterArchetypeDefaults()
        {
            ByArchetype["generic_humanoid"] = GenericHumanoidDefault;

            ByArchetype["business_attendant"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:archetype-business-attendant",
                archetypeCategory = "business_attendant",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.55f,
                cadenceScale = 1.0f,
                maxHipSwingDegrees = 22f,
                maxKneeFlexionDegrees = 25f,
                heelStrikePitchDegrees = -11f,
                toeOffPitchDegrees = 16f,
                swingFootClearanceDegrees = -7f,
                maxArmSwingDegrees = 17f,
                elbowFlexionDegrees = 11f,
                pelvisBobMeters = 0.012f,
                pelvisSwayMeters = 0.007f,
                pelvisYawDegrees = 2.6f,
                pelvisRollDegrees = 1.8f,
                torsoForwardLeanDegrees = 1.8f,
                torsoCounterTwistDegrees = 2.4f,
                headStabilizationFactor = 0.74f,
                turnAnticipationYawDegrees = 5.5f,
                turnAnticipationBankDegrees = 2.0f,
                startBlendRate = 9.5f,
                stopBlendRate = 11.5f,
                speedSmoothingRate = 14.0f
            };

            ByArchetype["public_servant"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:archetype-public-servant",
                archetypeCategory = "public_servant",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.54f,
                cadenceScale = 0.98f,
                maxHipSwingDegrees = 21f,
                maxKneeFlexionDegrees = 24f,
                heelStrikePitchDegrees = -11f,
                toeOffPitchDegrees = 16f,
                swingFootClearanceDegrees = -7f,
                maxArmSwingDegrees = 16f,
                elbowFlexionDegrees = 10f,
                pelvisBobMeters = 0.011f,
                pelvisSwayMeters = 0.006f,
                pelvisYawDegrees = 2.4f,
                pelvisRollDegrees = 1.6f,
                torsoForwardLeanDegrees = 1.2f,
                torsoCounterTwistDegrees = 2.2f,
                headStabilizationFactor = 0.78f,
                turnAnticipationYawDegrees = 5.0f,
                turnAnticipationBankDegrees = 1.8f,
                startBlendRate = 9.0f,
                stopBlendRate = 11.0f,
                speedSmoothingRate = 14.0f
            };

            ByArchetype["community_player_proxy"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:archetype-community-commuter",
                archetypeCategory = "community_player_proxy",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.60f,
                cadenceScale = 1.0f,
                maxHipSwingDegrees = 26f,
                maxKneeFlexionDegrees = 30f,
                heelStrikePitchDegrees = -13f,
                toeOffPitchDegrees = 19f,
                swingFootClearanceDegrees = -8.5f,
                maxArmSwingDegrees = 22f,
                elbowFlexionDegrees = 13f,
                pelvisBobMeters = 0.015f,
                pelvisSwayMeters = 0.008f,
                pelvisYawDegrees = 3.4f,
                pelvisRollDegrees = 2.2f,
                torsoForwardLeanDegrees = 2.8f,
                torsoCounterTwistDegrees = 3.2f,
                headStabilizationFactor = 0.68f,
                turnAnticipationYawDegrees = 6.5f,
                turnAnticipationBankDegrees = 2.4f,
                startBlendRate = 9.5f,
                stopBlendRate = 11.0f,
                speedSmoothingRate = 14.5f
            };
        }

        private static void RegisterBuiltInNpcProfiles()
        {
            BuiltInByNpcId["elena-border-concierge"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:elena-border-concierge",
                archetypeCategory = "public_servant",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.54f,
                cadenceScale = 0.99f,
                maxHipSwingDegrees = 21f,
                maxKneeFlexionDegrees = 24f,
                heelStrikePitchDegrees = -11f,
                toeOffPitchDegrees = 16f,
                swingFootClearanceDegrees = -7f,
                maxArmSwingDegrees = 16f,
                elbowFlexionDegrees = 11f,
                pelvisBobMeters = 0.011f,
                pelvisSwayMeters = 0.007f,
                pelvisYawDegrees = 2.6f,
                pelvisRollDegrees = 1.8f,
                torsoForwardLeanDegrees = 1.0f,
                torsoCounterTwistDegrees = 2.4f,
                headStabilizationFactor = 0.80f,
                turnAnticipationYawDegrees = 5.5f,
                turnAnticipationBankDegrees = 1.8f,
                startBlendRate = 9.0f,
                stopBlendRate = 11.5f,
                speedSmoothingRate = 14.0f
            };

            BuiltInByNpcId["carlos-farmacia-attendant"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:carlos-farmacia-attendant",
                archetypeCategory = "business_attendant",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.57f,
                cadenceScale = 1.0f,
                maxHipSwingDegrees = 23f,
                maxKneeFlexionDegrees = 26f,
                heelStrikePitchDegrees = -12f,
                toeOffPitchDegrees = 17f,
                swingFootClearanceDegrees = -7.5f,
                maxArmSwingDegrees = 18f,
                elbowFlexionDegrees = 12f,
                pelvisBobMeters = 0.013f,
                pelvisSwayMeters = 0.007f,
                pelvisYawDegrees = 2.8f,
                pelvisRollDegrees = 1.9f,
                torsoForwardLeanDegrees = 2.0f,
                torsoCounterTwistDegrees = 2.5f,
                headStabilizationFactor = 0.72f,
                turnAnticipationYawDegrees = 5.5f,
                turnAnticipationBankDegrees = 2.0f,
                startBlendRate = 9.5f,
                stopBlendRate = 11.5f,
                speedSmoothingRate = 14.0f
            };

            BuiltInByNpcId["valeria-optica-attendant"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:valeria-optica-attendant",
                archetypeCategory = "business_attendant",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.53f,
                cadenceScale = 1.02f,
                maxHipSwingDegrees = 22f,
                maxKneeFlexionDegrees = 26f,
                heelStrikePitchDegrees = -11f,
                toeOffPitchDegrees = 18f,
                swingFootClearanceDegrees = -8f,
                maxArmSwingDegrees = 17f,
                elbowFlexionDegrees = 13f,
                pelvisBobMeters = 0.012f,
                pelvisSwayMeters = 0.009f,
                pelvisYawDegrees = 3.2f,
                pelvisRollDegrees = 2.3f,
                torsoForwardLeanDegrees = 1.4f,
                torsoCounterTwistDegrees = 2.8f,
                headStabilizationFactor = 0.76f,
                turnAnticipationYawDegrees = 6.0f,
                turnAnticipationBankDegrees = 2.1f,
                startBlendRate = 10.0f,
                stopBlendRate = 12.0f,
                speedSmoothingRate = 14.5f
            };

            BuiltInByNpcId["mateo-student"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:mateo-student",
                archetypeCategory = "community_player_proxy",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.62f,
                cadenceScale = 1.01f,
                maxHipSwingDegrees = 27f,
                maxKneeFlexionDegrees = 31f,
                heelStrikePitchDegrees = -13f,
                toeOffPitchDegrees = 19f,
                swingFootClearanceDegrees = -9f,
                maxArmSwingDegrees = 23f,
                elbowFlexionDegrees = 14f,
                pelvisBobMeters = 0.016f,
                pelvisSwayMeters = 0.008f,
                pelvisYawDegrees = 3.5f,
                pelvisRollDegrees = 2.2f,
                torsoForwardLeanDegrees = 3.0f,
                torsoCounterTwistDegrees = 3.2f,
                headStabilizationFactor = 0.65f,
                turnAnticipationYawDegrees = 7.0f,
                turnAnticipationBankDegrees = 2.5f,
                startBlendRate = 10.0f,
                stopBlendRate = 11.5f,
                speedSmoothingRate = 15.0f
            };

            BuiltInByNpcId["sofia-cross-border-retail"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:sofia-cross-border-retail",
                archetypeCategory = "community_player_proxy",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.61f,
                cadenceScale = 1.06f,
                maxHipSwingDegrees = 28f,
                maxKneeFlexionDegrees = 32f,
                heelStrikePitchDegrees = -14f,
                toeOffPitchDegrees = 21f,
                swingFootClearanceDegrees = -9.5f,
                maxArmSwingDegrees = 25f,
                elbowFlexionDegrees = 16f,
                pelvisBobMeters = 0.016f,
                pelvisSwayMeters = 0.010f,
                pelvisYawDegrees = 4.0f,
                pelvisRollDegrees = 2.6f,
                torsoForwardLeanDegrees = 3.8f,
                torsoCounterTwistDegrees = 3.8f,
                headStabilizationFactor = 0.72f,
                turnAnticipationYawDegrees = 7.5f,
                turnAnticipationBankDegrees = 2.8f,
                startBlendRate = 11.0f,
                stopBlendRate = 12.0f,
                speedSmoothingRate = 16.0f
            };

            BuiltInByNpcId["hector-artisan"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:hector-artisan",
                archetypeCategory = "community_player_proxy",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.50f,
                cadenceScale = 0.94f,
                maxHipSwingDegrees = 19f,
                maxKneeFlexionDegrees = 22f,
                heelStrikePitchDegrees = -9f,
                toeOffPitchDegrees = 14f,
                swingFootClearanceDegrees = -6.5f,
                maxArmSwingDegrees = 15f,
                elbowFlexionDegrees = 10f,
                pelvisBobMeters = 0.010f,
                pelvisSwayMeters = 0.009f,
                pelvisYawDegrees = 2.2f,
                pelvisRollDegrees = 2.5f,
                torsoForwardLeanDegrees = 3.6f,
                torsoCounterTwistDegrees = 2.0f,
                headStabilizationFactor = 0.70f,
                turnAnticipationYawDegrees = 4.5f,
                turnAnticipationBankDegrees = 1.5f,
                startBlendRate = 7.5f,
                stopBlendRate = 9.5f,
                speedSmoothingRate = 12.0f
            };

            BuiltInByNpcId["patricia-citizen-rep"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:patricia-citizen-rep",
                archetypeCategory = "public_servant",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.54f,
                cadenceScale = 1.0f,
                maxHipSwingDegrees = 21f,
                maxKneeFlexionDegrees = 24f,
                heelStrikePitchDegrees = -11f,
                toeOffPitchDegrees = 16f,
                swingFootClearanceDegrees = -7f,
                maxArmSwingDegrees = 16f,
                elbowFlexionDegrees = 12f,
                pelvisBobMeters = 0.011f,
                pelvisSwayMeters = 0.007f,
                pelvisYawDegrees = 2.5f,
                pelvisRollDegrees = 1.8f,
                torsoForwardLeanDegrees = 1.2f,
                torsoCounterTwistDegrees = 2.3f,
                headStabilizationFactor = 0.80f,
                turnAnticipationYawDegrees = 5.0f,
                turnAnticipationBankDegrees = 1.8f,
                startBlendRate = 9.0f,
                stopBlendRate = 11.5f,
                speedSmoothingRate = 14.0f
            };

            BuiltInByNpcId["el-riman"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:el-riman",
                archetypeCategory = "crutch_savant",
                gaitStrategy = NpcGaitStrategy.CrutchSwingThrough,
                stepLengthMeters = 0.62f,
                crutchStrideLengthMeters = 0.62f,
                cadenceScale = 1.0f,
                maxHipSwingDegrees = 22f,
                maxKneeFlexionDegrees = 28f,
                heelStrikePitchDegrees = -10f,
                toeOffPitchDegrees = 16f,
                swingFootClearanceDegrees = -8f,
                maxArmSwingDegrees = 19.5f,
                elbowFlexionDegrees = 16f,
                pelvisBobMeters = 0.024f,
                pelvisSwayMeters = 0.010f,
                pelvisYawDegrees = 2.5f,
                pelvisRollDegrees = 1.5f,
                torsoForwardLeanDegrees = 6.5f,
                torsoCounterTwistDegrees = 2.0f,
                headStabilizationFactor = 0.72f,
                turnAnticipationYawDegrees = 4.0f,
                turnAnticipationBankDegrees = 1.2f,
                startBlendRate = 7.0f,
                stopBlendRate = 9.0f,
                speedSmoothingRate = 12.0f
            };

            BuiltInByNpcId["el-senor-de-los-suelos"] = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:el-senor-de-los-suelos",
                archetypeCategory = "sewer_keeper",
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.60f,
                cadenceScale = 0.98f,
                maxHipSwingDegrees = 25f,
                maxKneeFlexionDegrees = 27f,
                heelStrikePitchDegrees = -12f,
                toeOffPitchDegrees = 17f,
                swingFootClearanceDegrees = -8f,
                maxArmSwingDegrees = 20f,
                elbowFlexionDegrees = 12f,
                pelvisBobMeters = 0.013f,
                pelvisSwayMeters = 0.008f,
                pelvisYawDegrees = 3.2f,
                pelvisRollDegrees = 2.4f,
                torsoForwardLeanDegrees = 2.6f,
                torsoCounterTwistDegrees = 2.8f,
                headStabilizationFactor = 0.76f,
                turnAnticipationYawDegrees = 6.0f,
                turnAnticipationBankDegrees = 2.0f,
                startBlendRate = 9.5f,
                stopBlendRate = 11.5f,
                speedSmoothingRate = 14.0f
            };
        }

        public static void RegisterProfile(string npcId, NpcLocomotionPresentationProfile profile)
        {
            if (string.IsNullOrWhiteSpace(npcId) || profile == null) return;
            CustomByNpcId[npcId.Trim()] = profile.Clone();
        }

        public static bool UnregisterProfile(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId)) return false;
            return CustomByNpcId.Remove(npcId.Trim());
        }

        public static void ClearCustomProfiles()
        {
            CustomByNpcId.Clear();
        }

        public static NpcLocomotionPresentationProfile GetGenericDefault()
        {
            return GenericHumanoidDefault.Clone();
        }

        public static NpcLocomotionPresentationProfile Resolve(
            string npcId,
            string actorArchetype = null,
            NpcLocomotionPresentationProfile explicitOverride = null)
        {
            if (explicitOverride != null)
            {
                return explicitOverride.Clone();
            }

            if (!string.IsNullOrWhiteSpace(npcId))
            {
                string key = npcId.Trim();
                if (CustomByNpcId.TryGetValue(key, out NpcLocomotionPresentationProfile custom))
                {
                    return custom.Clone();
                }
                if (BuiltInByNpcId.TryGetValue(key, out NpcLocomotionPresentationProfile builtIn))
                {
                    return builtIn.Clone();
                }
            }

            if (!string.IsNullOrWhiteSpace(actorArchetype) &&
                ByArchetype.TryGetValue(actorArchetype.Trim(), out NpcLocomotionPresentationProfile byArch))
            {
                return byArch.Clone();
            }

            return GenericHumanoidDefault.Clone();
        }
    }
}

