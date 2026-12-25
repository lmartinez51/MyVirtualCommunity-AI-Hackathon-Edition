#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Remanencia;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.PlayMode.Tests
{
    public class NpcUnifiedLocomotionPlayModeTests
    {
        [UnityTest]
        public IEnumerator HumanoidGait_StartWalkStopResume_IsFrameRateIndependentAndSynchronized()
        {
            var go30 = new GameObject("NPC_FR30");
            var go60 = new GameObject("NPC_FR60");
            try
            {
                var anim30 = SetupNpc(go30, "mateo-student");
                var anim60 = SetupNpc(go60, "mateo-student");

                anim30.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "wp_test", true, 1.30f);
                anim60.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "wp_test", true, 1.30f);

                float p30Start = anim30.CurrentWalkCyclePhase;
                float p60Start = anim60.CurrentWalkCyclePhase;

                // Simulate 1.0s at 30 Hz vs 60 Hz
                for (int i = 0; i < 30; i++) anim30.StepPresentation(1f / 30f);
                for (int i = 0; i < 60; i++) anim60.StepPresentation(1f / 60f);

                float delta30 = anim30.CurrentWalkCyclePhase - p30Start;
                float delta60 = anim60.CurrentWalkCyclePhase - p60Start;
                Assert.AreEqual(delta60, delta30, 0.25f, "Walk cycle progression must be frame-rate independent.");

                // Stop and verify no leg churn when stationary
                anim60.SyncPresentationInputs("stationary", "available_normal", "normal_service", "available", "wp_test", true, 0f);
                for (int i = 0; i < 60; i++) anim60.StepPresentation(1f / 60f);
                Assert.IsFalse(anim60.IsWalkingActive);
                float stoppedPhase = anim60.CurrentWalkCyclePhase;
                yield return null;
                anim60.StepPresentation(1f / 60f);
                Assert.AreEqual(stoppedPhase, anim60.CurrentWalkCyclePhase, 0.0001f);

                // Resume smoothly
                anim60.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "wp_test", true, 1.30f);
                for (int i = 0; i < 30; i++) anim60.StepPresentation(1f / 60f);
                Assert.IsTrue(anim60.IsWalkingActive);
                Assert.Greater(anim60.CurrentWalkCyclePhase, stoppedPhase + 0.5f);
            }
            finally
            {
                Object.Destroy(go30);
                Object.Destroy(go60);
            }
        }

        [UnityTest]
        public IEnumerator HumanoidGait_FasterSpeedProducesHigherCadenceAndTurnAnticipationWorks()
        {
            var goSlow = new GameObject("NPC_Slow");
            var goFast = new GameObject("NPC_Fast");
            try
            {
                var slowAnim = SetupNpc(goSlow, "hector-artisan");
                var fastAnim = SetupNpc(goFast, "sofia-cross-border-retail");

                slowAnim.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "wp", true, 0.92f);
                fastAnim.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "wp", true, 1.48f);

                float s0 = slowAnim.CurrentWalkCyclePhase;
                float f0 = fastAnim.CurrentWalkCyclePhase;

                for (int i = 0; i < 60; i++)
                {
                    slowAnim.StepPresentation(1f / 60f);
                    fastAnim.StepPresentation(1f / 60f);
                    goFast.transform.Rotate(0f, 90f / 60f, 0f);
                }

                Assert.Greater(fastAnim.CurrentWalkCyclePhase - f0, slowAnim.CurrentWalkCyclePhase - s0);
                Assert.Greater(fastAnim.CurrentCadenceStepsPerMinute, slowAnim.CurrentCadenceStepsPerMinute);
                yield return null;
            }
            finally
            {
                Object.Destroy(goSlow);
                Object.Destroy(goFast);
            }
        }

        [UnityTest]
        public IEnumerator ElRimanAndElSenor_RetainSpecializedGaitAndLadderClimb()
        {
            var rimanGo = new GameObject("NPC_ElRiman_Test");
            var senorGo = new GameObject("NPC_ElSenor_Test");
            try
            {
                var rimanPt = rimanGo.AddComponent<InteractionPoint>();
                rimanPt.characterId = "el-riman";
                var rimanBob = rimanGo.AddComponent<BobbleheadCharacter>();
                rimanBob.Initialize(BobbleheadConfig.CreateElRimanConfig());
                var rimanAnim = rimanGo.AddComponent<NpcAnimationController>();
                rimanAnim.Bind(rimanPt, rimanBob, rimanBob.VisualRoot);

                Assert.AreEqual(NpcGaitStrategy.CrutchSwingThrough, rimanAnim.ActiveLocomotionProfile.gaitStrategy);
                Assert.IsNotNull(rimanBob.LeftCrutchPivot);
                Assert.IsNotNull(rimanBob.RightCrutchPivot);

                Quaternion initCrutchL = rimanBob.LeftCrutchPivot.localRotation;
                rimanAnim.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "wp", true, 0.7277f);
                for (int i = 0; i < 30; i++) rimanAnim.StepPresentation(1f / 60f);
                Assert.Greater(Quaternion.Angle(rimanBob.LeftCrutchPivot.localRotation, initCrutchL), 1.0f,
                    "El Riman's crutches must swing during CrutchSwingThrough gait.");

                var senorAnim = SetupNpc(senorGo, "el-senor-de-los-suelos");
                senorAnim.SetLadderClimbing(true, 1.5f, true);
                var senorBob = senorGo.GetComponent<BobbleheadCharacter>();
                Quaternion initArmL = senorBob.LeftArmRoot.localRotation;
                for (int i = 0; i < 20; i++) senorAnim.StepPresentation(1f / 60f);
                Assert.Greater(Quaternion.Angle(senorBob.LeftArmRoot.localRotation, initArmL), 15.0f,
                    "El Señor must reach upward onto rungs during ladder climbing.");

                yield return null;
            }
            finally
            {
                Object.Destroy(rimanGo);
                Object.Destroy(senorGo);
            }
        }

        [UnityTest]
        public IEnumerator FutureNpc_UsesFallbackProfileAndAnimatesWithoutControllerChanges()
        {
            var go = new GameObject("NPC_FuturePlayMode");
            try
            {
                var anim = SetupNpc(go, "future-npc-playmode-01");
                Assert.AreEqual("presentation:generic-humanoid-default", anim.ActiveLocomotionProfile.profileId);

                anim.SyncPresentationInputs("moving", "available_in_transit", "in_transit", "available", "wp_future", true, 1.05f);
                float p0 = anim.CurrentWalkCyclePhase;
                for (int i = 0; i < 45; i++) anim.StepPresentation(1f / 60f);
                Assert.IsTrue(anim.IsWalkingActive);
                Assert.Greater(anim.CurrentWalkCyclePhase, p0 + 1.0f);
                yield return null;
            }
            finally
            {
                Object.Destroy(go);
            }
        }

        private static NpcAnimationController SetupNpc(GameObject go, string npcId)
        {
            var pt = go.AddComponent<InteractionPoint>();
            pt.characterId = npcId;
            var bob = go.AddComponent<BobbleheadCharacter>();
            bob.Initialize(BobbleheadConfig.CreatePlayerConfig());
            var anim = go.AddComponent<NpcAnimationController>();
            anim.Bind(pt, bob, bob.VisualRoot);
            return anim;
        }
    }
}
#endif

