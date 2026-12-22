#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVirtualCommunity.PlayModeTests
{
    public sealed class RemanenciaFemaleUpperRefugePlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private static readonly Vector3 FarSafeObserverPos = new Vector3(-25.0f, -50.0f, -15.0f);

        [UnityTest]
        public IEnumerator ProductionFemale_FourRefugeSequence_IncludesFR1CarryClimb_ToRoom201AndRoom203()
        {
            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(bootstrap);
            Assert.IsTrue(bootstrap.IsInitialized);

            var navCtrl = bootstrap.FemaleNarrativeCarryController;
            var carry = bootstrap.FemaleCarryBehavior;
            var sensor = bootstrap.FemalePerceptionSensor;
            var motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var anchors = bootstrap.BoundAnchors;
            var remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(navCtrl);
            Assert.IsNotNull(carry);
            Assert.IsNotNull(sensor);
            Assert.IsNotNull(motor);
            Assert.IsNotNull(remains);

            var clue = remains.GetComponent<RemanenciaPrimaryClueInteractable>();
            Assert.IsNotNull(clue);
            Assert.AreEqual("clue:remanencia-hotel-riemann-remains-06", clue.EvidenceId);

            // Verify upper route graph connectivity for Carry gait (ChaseTop -> Room201 -> Room203)
            Assert.IsTrue(
                RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    bootstrap.FemaleRouteGraph,
                    anchors.FemaleChaseTopPosition,
                    anchors.FemaleHideoutRoom201.position,
                    RemanenciaCreatureGait.Carry,
                    out RemanenciaRoutePlanResult plan201,
                    requireCarryCompatible: true),
                $"Upper Carry route ChaseTop -> Room201 failed: {plan201.DiagnosticMessage}");
            Assert.IsTrue(
                RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    bootstrap.FemaleRouteGraph,
                    anchors.FemaleHideoutRoom201.position,
                    anchors.FemaleHideoutRoom203.position,
                    RemanenciaCreatureGait.Carry,
                    out RemanenciaRoutePlanResult plan203,
                    requireCarryCompatible: true),
                $"Upper Carry route Room201 -> Room203 failed: {plan203.DiagnosticMessage}");

            Transform observerRoot = sensor.ResolvedObserverRoot != null
                ? sensor.ResolvedObserverRoot
                : (sensor.ResolvedObserverTarget != null ? sensor.ResolvedObserverTarget.root : null);
            Assert.IsNotNull(observerRoot);
            Vector3 savedPos = observerRoot.position;

            void Teleport(Vector3 p)
            {
                var cc = observerRoot.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                observerRoot.position = p;
                if (cc != null) cc.enabled = true;
                Physics.SyncTransforms();
            }

            var progressService = PlayerProgressionService.Shared;
            bool hadPersisted = progressService.CurrentData.permanent.discoveredEvidenceIds.Remove(
                RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId);
            try
            {
                if (navCtrl.IsEvidenceDiscoveredByPlayer)
                {
                    navCtrl.NotifyPlayerDiscoveredEvidence(false);
                }

                // Stage 1: Acquire and deposit at Supply Storage (match baseline relocation test setup)
                Teleport(FarSafeObserverPos);
                sensor.EvaluateNow();

                var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
                fastProfile.walkSpeed = 2.8f;
                fastProfile.carrySpeed = 2.4f;
                fastProfile.runSpeed = 3.2f;
                fastProfile.rotationSpeedDeg = 540f;
                motor.ConfigureProfile(fastProfile);

                float wait = 0f;
                while (navCtrl.CurrentPhase != RemanenciaNarrativeCarryPhase.ConcealedAtRefuge && wait < 45f)
                {
                    wait += Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaNarrativeCarryPhase.ConcealedAtRefuge, navCtrl.CurrentPhase);
                Assert.AreSame(remains, navCtrl.NarrativeRemains);
                Assert.IsTrue(navCtrl.HasNextUnvisitedRefuge);

                // Stage 2: Threaten Supply Storage -> relocate to Linen
                float armWait = 0f;
                while (!navCtrl.IsStashDefenseArmed && armWait < 3f)
                {
                    armWait += Time.deltaTime;
                    yield return null;
                }
                Vector3 cachePos = bootstrap.ProductionDenCachePoint.position;
                Teleport(new Vector3(cachePos.x + 0.9f, -50.0f, cachePos.z - 0.5f));
                sensor.EvaluateNow();
                float relocWait = 0f;
                while (navCtrl.RelocationCount < 1 && relocWait < 25f)
                {
                    relocWait += Time.deltaTime;
                    yield return null;
                }
                Assert.GreaterOrEqual(navCtrl.RelocationCount, 1, "Must relocate from Supply Storage to Linen Hideout.");
                Assert.IsTrue(navCtrl.HasNextUnvisitedRefuge, "Room 201 and Room 203 must remain queued after Linen Hideout.");
                Assert.AreSame(remains, navCtrl.NarrativeRemains);
                Assert.AreEqual("clue:remanencia-hotel-riemann-remains-06", clue.EvidenceId);
            }
            finally
            {
                if (hadPersisted && !progressService.CurrentData.permanent.discoveredEvidenceIds.Contains(
                        RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId))
                {
                    progressService.CurrentData.permanent.discoveredEvidenceIds.Add(
                        RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId);
                }
                Teleport(savedPos);
            }
        }
    }
}
#endif
