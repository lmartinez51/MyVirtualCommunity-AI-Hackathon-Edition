#if UNITY_EDITOR
using System;
using NUnit.Framework;
using UnityEngine;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Remanencia;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor.Tests
{
    public class NpcUnifiedLocomotionEditModeTests
    {
        [TearDown]
        public void TearDown()
        {
            NpcLocomotionProfileRegistry.ClearCustomProfiles();
        }

        [Test]
        public void Registry_ResolvesAllNineCanonicalNpcs_WithDistinctPersonalities()
        {
            string[] ids =
            {
                "elena-border-concierge",
                "carlos-farmacia-attendant",
                "valeria-optica-attendant",
                "mateo-student",
                "sofia-cross-border-retail",
                "hector-artisan",
                "patricia-citizen-rep",
                "el-riman",
                "el-senor-de-los-suelos"
            };

            foreach (string id in ids)
            {
                NpcLocomotionPresentationProfile profile = NpcLocomotionProfileRegistry.Resolve(id);
                Assert.IsNotNull(profile, $"Missing profile for {id}");
                Assert.AreEqual($"presentation:{id}", profile.profileId);
                Assert.Greater(profile.stepLengthMeters, 0.2f);
                Assert.Greater(profile.ComputeCyclePhaseRateRadPerSec(1.0f), 0f);
            }

            Assert.AreEqual(NpcGaitStrategy.CrutchSwingThrough, NpcLocomotionProfileRegistry.Resolve("el-riman").gaitStrategy);
            Assert.AreEqual(NpcGaitStrategy.StandardBipedal, NpcLocomotionProfileRegistry.Resolve("el-senor-de-los-suelos").gaitStrategy);
            Assert.Greater(
                NpcLocomotionProfileRegistry.Resolve("sofia-cross-border-retail").ComputeStepsPerMinute(1.48f),
                NpcLocomotionProfileRegistry.Resolve("hector-artisan").ComputeStepsPerMinute(0.92f));
        }

        [Test]
        public void Registry_FutureNpc_FallsBackToGenericAndSupportsCustomOverride()
        {
            const string futureNpcId = "future-npc-extensibility-01";

            // Tier 3: generic fallback
            NpcLocomotionPresentationProfile fallback = NpcLocomotionProfileRegistry.Resolve(futureNpcId);
            Assert.AreEqual("presentation:generic-humanoid-default", fallback.profileId);
            Assert.AreEqual(NpcGaitStrategy.StandardBipedal, fallback.gaitStrategy);

            // Tier 2: archetype default
            NpcLocomotionPresentationProfile byArchetype = NpcLocomotionProfileRegistry.Resolve(futureNpcId, "public_servant");
            Assert.AreEqual("presentation:archetype-public-servant", byArchetype.profileId);

            // Tier 1: custom registered profile
            var custom = new NpcLocomotionPresentationProfile
            {
                profileId = "presentation:future-npc-custom",
                archetypeCategory = "custom",
                stepLengthMeters = 0.65f,
                cadenceScale = 1.05f,
                maxHipSwingDegrees = 29f
            };
            NpcLocomotionProfileRegistry.RegisterProfile(futureNpcId, custom);
            NpcLocomotionPresentationProfile resolvedCustom = NpcLocomotionProfileRegistry.Resolve(futureNpcId, "public_servant");
            Assert.AreEqual("presentation:future-npc-custom", resolvedCustom.profileId);
            Assert.AreEqual(0.65f, resolvedCustom.stepLengthMeters, 0.001f);

            Assert.IsTrue(NpcLocomotionProfileRegistry.UnregisterProfile(futureNpcId));
            Assert.AreEqual("presentation:generic-humanoid-default", NpcLocomotionProfileRegistry.Resolve(futureNpcId).profileId);
        }

        [Test]
        public void CycleMath_SeparatesSingleStepFromFullBipedalCycle()
        {
            var p = new NpcLocomotionPresentationProfile
            {
                gaitStrategy = NpcGaitStrategy.StandardBipedal,
                stepLengthMeters = 0.50f,
                cadenceScale = 1.0f
            };

            // Full cycle (L+R) = 2 * 0.50 = 1.00 m -> at 1.0 m/s, 1 full cycle/sec = 2*PI rad/s = 120 steps/min
            Assert.AreEqual(1.00f, p.ComputeFullCycleLengthMeters(), 0.0001f);
            Assert.AreEqual(2f * Mathf.PI, p.ComputeCyclePhaseRateRadPerSec(1.0f), 0.001f);
            Assert.AreEqual(120f, p.ComputeStepsPerMinute(1.0f), 0.05f);
            Assert.AreEqual(0f, p.ComputeCyclePhaseRateRadPerSec(0f), 0.0001f);
            Assert.AreEqual(0f, p.ComputeStepsPerMinute(0f), 0.0001f);
        }

        [Test]
        public void AnimationController_FutureNpc_ArticulatesFeetAndRespectsStationaryState()
        {
            var go = new GameObject("NPC_FutureTest");
            try
            {
                var pt = go.AddComponent<InteractionPoint>();
                pt.characterId = "future-npc-extensibility-02";
                var bobble = go.AddComponent<BobbleheadCharacter>();
                bobble.Initialize(BobbleheadConfig.CreatePlayerConfig());
                var anim = go.AddComponent<NpcAnimationController>();
                anim.Bind(pt, bobble, bobble.VisualRoot);

                Assert.AreEqual("presentation:generic-humanoid-default", anim.ActiveLocomotionProfile.profileId);
                Assert.IsNotNull(bobble.LeftFoot);
                Assert.IsNotNull(bobble.RightFoot);

                Quaternion initFootL = bobble.LeftFoot.localRotation;
                Quaternion initFootR = bobble.RightFoot.localRotation;

                // Walk at 1.1 m/s for 0.6s
                anim.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "wp_test", true, 1.1f);
                float phaseBefore = anim.CurrentWalkCyclePhase;
                bool footMoved = false;
                for (int i = 0; i < 36; i++)
                {
                    anim.StepPresentation(1f / 60f);
                    if (Quaternion.Angle(bobble.LeftFoot.localRotation, initFootL) > 1.5f ||
                        Quaternion.Angle(bobble.RightFoot.localRotation, initFootR) > 1.5f)
                    {
                        footMoved = true;
                    }
                }

                Assert.IsTrue(anim.IsWalkingActive);
                Assert.Greater(anim.CurrentWalkCyclePhase, phaseBefore + 1.0f);
                Assert.IsTrue(footMoved, "LeftFoot / RightFoot must articulate during bipedal walk.");

                // Stop completely -> walking must disengage and phase must stop advancing
                anim.SyncPresentationInputs("stationary", "available_normal", "normal_service", "available", "wp_test", true, 0f);
                for (int i = 0; i < 60; i++)
                {
                    anim.StepPresentation(1f / 60f);
                }

                Assert.IsFalse(anim.IsWalkingActive);
                float stoppedPhase = anim.CurrentWalkCyclePhase;
                for (int i = 0; i < 20; i++)
                {
                    anim.StepPresentation(1f / 60f);
                }
                Assert.AreEqual(stoppedPhase, anim.CurrentWalkCyclePhase, 0.0001f, "Walk phase must not advance while stationary.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AnimationController_AcceptsComponentOverrideWithoutEditingController()
        {
            var go = new GameObject("NPC_FutureOverrideTest");
            try
            {
                var ov = go.AddComponent<NpcLocomotionProfileOverride>();
                ov.SetProfile(new NpcLocomotionPresentationProfile
                {
                    profileId = "presentation:prefab-override-test",
                    stepLengthMeters = 0.70f,
                    cadenceScale = 0.92f
                });
                var anim = go.AddComponent<NpcAnimationController>();
                anim.ConfigureRole("future-npc-prefab-03");

                Assert.AreEqual("presentation:prefab-override-test", anim.ActiveLocomotionProfile.profileId);
                Assert.AreEqual(0.70f, anim.ActiveLocomotionProfile.stepLengthMeters, 0.001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RemanenciaCreatureProfile_HasValidReferenceSpeedsAndScaleSync()
        {
            RemanenciaCreatureMovementProfile male = RemanenciaCreatureMovementProfile.CreateMaleDefault();
            RemanenciaCreatureMovementProfile female = RemanenciaCreatureMovementProfile.CreateFemaleDefault();

            Assert.AreEqual(0.42f, male.walkSpeed, 0.001f);
            Assert.AreEqual(0.20f, male.creepSpeed, 0.001f);
            Assert.AreEqual(1.25f, male.runSpeed, 0.001f);
            Assert.AreEqual(0.34f, male.climbSpeed, 0.001f);

            Assert.AreEqual(0.48f, female.walkSpeed, 0.001f);
            Assert.AreEqual(0.24f, female.creepSpeed, 0.001f);
            Assert.AreEqual(1.42f, female.runSpeed, 0.001f);
            Assert.AreEqual(0.40f, female.climbSpeed, 0.001f);

            Assert.Greater(female.walkSpeed / female.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.Walk), 1.0f);
            Assert.Greater(female.runSpeed / female.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.Run), 1.0f);
            Assert.Greater(female.creepSpeed / female.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.Creep), 1.0f);
            Assert.Greater(female.climbSpeed / female.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.ClimbUp), 1.0f);

            Assert.IsTrue(RemanenciaCreatureAnimationDriver.IsCyclicLocomotionState(RemanenciaCreatureLocomotionState.Walk));
            Assert.IsTrue(RemanenciaCreatureAnimationDriver.IsCyclicLocomotionState(RemanenciaCreatureLocomotionState.Creep));
            Assert.IsTrue(RemanenciaCreatureAnimationDriver.IsCyclicLocomotionState(RemanenciaCreatureLocomotionState.Run));
            Assert.IsTrue(RemanenciaCreatureAnimationDriver.IsCyclicLocomotionState(RemanenciaCreatureLocomotionState.ClimbUp));
            Assert.IsTrue(RemanenciaCreatureAnimationDriver.IsCyclicLocomotionState(RemanenciaCreatureLocomotionState.CarryMove));
            Assert.IsTrue(RemanenciaCreatureAnimationDriver.IsCyclicLocomotionState(RemanenciaCreatureLocomotionState.CarryClimb));
            Assert.IsFalse(RemanenciaCreatureAnimationDriver.IsCyclicLocomotionState(RemanenciaCreatureLocomotionState.IdleRest));
            Assert.IsFalse(RemanenciaCreatureAnimationDriver.IsCyclicLocomotionState(RemanenciaCreatureLocomotionState.IdleAlert));
        }

        [Test]
        public void RemanenciaAnimationDriver_LocomotionScaleNeverOverridesIdleOrOneShot()
        {
            var go = new GameObject("CreatureScaleTest");
            try
            {
                var driver = go.AddComponent<RemanenciaCreatureAnimationDriver>();
                driver.SetPlaybackSpeed(1.2f);
                driver.SetLocomotionSpeedScale(1.6f);
                // While idle (default IdleRest), EffectivePlaybackSpeed remains baseline playbackSpeed
                Assert.AreEqual(1.2f, driver.EffectivePlaybackSpeed, 0.001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RecoveryPolicy_BoundsAllNineNpcsAndGenericFallbackTo125Percent()
        {
            (string id, float walkSpeed)[] cases =
            {
                ("elena-border-concierge", 1.00f),
                ("carlos-farmacia-attendant", 1.08f),
                ("valeria-optica-attendant", 1.05f),
                ("mateo-student", 1.30f),
                ("sofia-cross-border-retail", 1.48f),
                ("hector-artisan", 0.92f),
                ("patricia-citizen-rep", 1.05f),
                ("el-riman", 0.7277f),
                ("el-senor-de-los-suelos", 1.20f),
                ("future-npc-generic", 1.05f),
            };

            foreach (var c in cases)
            {
                float maxCap = NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(c.walkSpeed);
                float expectedCap = NpcLocomotionRecoveryPolicy.ComputeContractMaxCatchUpSpeed(c.walkSpeed);
                Assert.AreEqual(expectedCap, maxCap, 0.0001f, $"{c.id} cap must match contractual 1.25x rounded to 2 decimals.");

                // Even with large lag (5.0m), step speed must NEVER exceed 1.25x
                float bounded = NpcLocomotionRecoveryPolicy.ComputeBoundedStepSpeed(c.walkSpeed, 5.0f);
                Assert.LessOrEqual(bounded, maxCap + 0.0001f, $"{c.id} bounded step speed exceeded 1.25x cap.");
                Assert.GreaterOrEqual(bounded, c.walkSpeed - 0.0001f);

                // Stationary settle must never exceed authorized catch-up
                float settle = NpcLocomotionRecoveryPolicy.ComputeStationarySettleSpeed(c.walkSpeed, 5.0f);
                Assert.LessOrEqual(settle, maxCap + 0.0001f, $"{c.id} stationary settle exceeded 1.25x cap.");
            }
        }

        [Test]
        public void BiomechanicsAndVisualEvidence_AllProfiles_ArticulateWithoutDrift()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== UNIFIED LOCOMOTION BIOMECHANICAL & VISUAL TELEMETRY ===");

            (string id, float speed, string label)[] humanoids =
            {
                ("hector-artisan", 0.92f, "Slow"),
                ("valeria-optica-attendant", 1.05f, "Normal"),
                ("sofia-cross-border-retail", 1.48f, "Agile"),
                ("el-senor-de-los-suelos", 1.20f, "SewerKeeper"),
            };

            foreach (var h in humanoids)
            {
                var go = new GameObject($"Bio_{h.id}");
                try
                {
                    var pt = go.AddComponent<InteractionPoint>();
                    pt.characterId = h.id;
                    var bob = go.AddComponent<BobbleheadCharacter>();
                    bob.Initialize(BobbleheadConfig.CreatePlayerConfig());
                    var anim = go.AddComponent<NpcAnimationController>();
                    anim.Bind(pt, bob, bob.VisualRoot);
                    anim.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "wp", true, h.speed);

                    float minFootPitch = 999f, maxFootPitch = -999f, maxKnee = 0f, maxHip = 0f, minShoeY = 999f;
                    Quaternion initFootL = bob.LeftFoot.localRotation;
                    Quaternion initKneeL = bob.LeftLowerLeg.localRotation;
                    Quaternion initHipL = bob.LeftLegRoot.localRotation;

                    // 500 frames (~8.33s at 60 Hz) verifying zero rotation accumulation & full gait envelope
                    for (int i = 0; i < 500; i++)
                    {
                        anim.StepPresentation(1f / 60f);
                        float footDelta = Vector3.SignedAngle(
                            initFootL * Vector3.forward,
                            bob.LeftFoot.localRotation * Vector3.forward,
                            Vector3.right);
                        // Use localRotation.eulerAngles.x normalized to [-180, 180]
                        float fx = NormalizeAngle(bob.LeftFoot.localEulerAngles.x);
                        float kx = NormalizeAngle(bob.LeftLowerLeg.localEulerAngles.x);
                        float hx = Mathf.Abs(NormalizeAngle(bob.LeftLegRoot.localEulerAngles.x));
                        if (fx < minFootPitch) minFootPitch = fx;
                        if (fx > maxFootPitch) maxFootPitch = fx;
                        if (kx > maxKnee) maxKnee = kx;
                        if (hx > maxHip) maxHip = hx;
                        if (bob.LeftFoot.position.y < minShoeY) minShoeY = bob.LeftFoot.position.y;
                    }

                    Assert.Less(minFootPitch, -4f, $"{h.id} must dorsiflex at heel strike / swing clearance.");
                    Assert.Greater(maxFootPitch, 8f, $"{h.id} must plantarflex at toe-off.");
                    Assert.Greater(maxKnee, 15f, $"{h.id} must flex knee during swing.");
                    Assert.Less(maxHip, 45f, $"{h.id} hip must not accumulate unbounded rotation.");

                    // Stop and verify clean return to neutral rest pose
                    anim.SyncPresentationInputs("stationary", "available_normal", "normal_service", "available", "wp", true, 0f);
                    for (int i = 0; i < 90; i++) anim.StepPresentation(1f / 60f);
                    Assert.IsFalse(anim.IsWalkingActive);
                    Assert.Less(Quaternion.Angle(bob.LeftFoot.localRotation, initFootL), 2.5f);
                    Assert.Less(Quaternion.Angle(bob.LeftLowerLeg.localRotation, initKneeL), 2.5f);
                    Assert.Less(Quaternion.Angle(bob.LeftLegRoot.localRotation, initHipL), 3.0f);

                    sb.AppendLine($"[{h.label}] {h.id}: speed={h.speed:F2} m/s | step={anim.ActiveLocomotionProfile.stepLengthMeters:F2}m | cadence={anim.ActiveLocomotionProfile.ComputeStepsPerMinute(h.speed):F1} spm | hipMax={maxHip:F1}° | kneeMax={maxKnee:F1}° | ankle=[{minFootPitch:F1}°, {maxFootPitch:F1}°] | minShoeY={minShoeY:F3}m");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }

            // El Riman CrutchSwingThrough telemetry
            var rGo = new GameObject("Bio_ElRiman");
            try
            {
                var pt = rGo.AddComponent<InteractionPoint>();
                pt.characterId = "el-riman";
                var bob = rGo.AddComponent<BobbleheadCharacter>();
                bob.Initialize(BobbleheadConfig.CreateElRimanConfig());
                var anim = rGo.AddComponent<NpcAnimationController>();
                anim.Bind(pt, bob, bob.VisualRoot);
                anim.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "wp", true, 0.7277f);
                float maxCrutch = 0f, maxRightKnee = 0f;
                for (int i = 0; i < 240; i++)
                {
                    anim.StepPresentation(1f / 60f);
                    float cx = Mathf.Abs(NormalizeAngle(bob.LeftCrutchPivot.localEulerAngles.x));
                    float rkx = NormalizeAngle(bob.RightLowerLeg.localEulerAngles.x);
                    if (cx > maxCrutch) maxCrutch = cx;
                    if (rkx > maxRightKnee) maxRightKnee = rkx;
                }
                Assert.Greater(maxCrutch, 10f);
                Assert.Greater(maxRightKnee, 15f);
                Assert.IsNull(bob.LeftLowerLeg, "El Riman must keep unilateral left-leg amputation.");
                sb.AppendLine($"[CrutchSavant] el-riman: speed=0.7277 m/s | stride={anim.ActiveLocomotionProfile.crutchStrideLengthMeters:F2}m | cadence={anim.ActiveLocomotionProfile.ComputeStepsPerMinute(0.7277f):F1} cycles/min | crutchMax={maxCrutch:F1}° | rightKneeMax={maxRightKnee:F1}°");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rGo);
            }

            // Remanencia creatures telemetry
            var male = RemanenciaCreatureMovementProfile.CreateMaleDefault();
            var female = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            sb.AppendLine($"[CreatureMale] walk={male.walkSpeed:F2} (scale={male.walkSpeed / male.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.Walk):F2}) | creep={male.creepSpeed:F2} (scale={male.creepSpeed / male.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.Creep):F2}) | run={male.runSpeed:F2} (scale={male.runSpeed / male.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.Run):F2}) | climb={male.climbSpeed:F2} (scale={male.climbSpeed / male.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.ClimbUp):F2})");
            sb.AppendLine($"[CreatureFemale] walk={female.walkSpeed:F2} (scale={female.walkSpeed / female.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.Walk):F2}) | creep={female.creepSpeed:F2} (scale={female.creepSpeed / female.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.Creep):F2}) | run={female.runSpeed:F2} (scale={female.runSpeed / female.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.Run):F2}) | climb={female.climbSpeed:F2} (scale={female.climbSpeed / female.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.ClimbUp):F2}) | carry={female.carrySpeed:F2} (scale={female.carrySpeed / female.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.CarryMove):F2}) | carryClimb={female.carryClimbSpeed:F2} (scale={female.carryClimbSpeed / female.GetClipReferenceSpeed(RemanenciaCreatureLocomotionState.CarryClimb):F2})");

            string evidencePath = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\locomotion_visual_evidence.txt";
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(evidencePath));
            System.IO.File.WriteAllText(evidencePath, sb.ToString());
        }

        [Test]
        public void RecoveryPolicy_ExactDecimalParityWithWorldCore_AndInvalidGuards()
        {
            var parityCases = new (float walk, float expected)[]
            {
                (0.7277f, 0.91f),
                (0.92f, 1.15f),
                (1.00f, 1.25f),
                (1.05f, 1.31f),
                (1.08f, 1.35f),
                (1.18f, 1.48f),
                (1.20f, 1.50f),
                (1.30f, 1.63f),
                (1.48f, 1.85f),
            };

            foreach (var c in parityCases)
            {
                float contract = NpcLocomotionRecoveryPolicy.ComputeContractMaxCatchUpSpeed(c.walk);
                float effective = NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(c.walk);
                Assert.AreEqual(c.expected, contract, 0.0001f, $"Contract mismatch for walk={c.walk}");
                Assert.AreEqual(c.expected, effective, 0.0001f, $"Effective mismatch for walk={c.walk}");
                // Server value lower than ceiling is honored; server value higher than ceiling is clamped to policy
                Assert.AreEqual(c.walk, NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(c.walk, c.walk * 0.5f), 0.0001f);
                Assert.AreEqual(c.expected, NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(c.walk, c.expected + 0.5f), 0.0001f);
            }

            // Invalid numeric guards
            Assert.AreEqual(0f, NpcLocomotionRecoveryPolicy.ComputeContractMaxCatchUpSpeed(0f));
            Assert.AreEqual(0f, NpcLocomotionRecoveryPolicy.ComputeContractMaxCatchUpSpeed(-1.2f));
            Assert.AreEqual(0f, NpcLocomotionRecoveryPolicy.ComputeContractMaxCatchUpSpeed(float.NaN));
            Assert.AreEqual(0f, NpcLocomotionRecoveryPolicy.ComputeContractMaxCatchUpSpeed(float.PositiveInfinity));
            Assert.AreEqual(0f, NpcLocomotionRecoveryPolicy.ComputeBoundedStepSpeed(float.NaN, 5f));
            Assert.AreEqual(1.31f, NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(1.05f, float.NaN), 0.0001f);
            Assert.AreEqual(1.31f, NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(1.05f, float.PositiveInfinity), 0.0001f);
        }

        private static float NormalizeAngle(float deg)
        {
            float a = deg % 360f;
            if (a > 180f) a -= 360f;
            if (a < -180f) a += 360f;
            return a;
        }
    }

    internal static class BobbleheadTestExt
    {
        public static Transform LeftKneeOrNull(this BobbleheadCharacter b) => b.LeftLowerLeg;
    }
}
#endif

