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
    }
}
#endif

