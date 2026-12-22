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
    public sealed class RemanenciaFemaleNarrativeRelocationPlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private static readonly Vector3 FarSafeObserverPos = new Vector3(-25.0f, -50.0f, -15.0f);

        [UnityTest]
        public IEnumerator ProductionFemale_AutonomousConcealment_AndThreatTriggeredRelocation_SupplyStorageToLinen()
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
            var motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var sensor = bootstrap.FemalePerceptionSensor;
            var remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(navCtrl);
            Assert.IsNotNull(remains);
            var clue = remains.GetComponent<RemanenciaPrimaryClueInteractable>();
            Assert.IsNotNull(clue);

            Transform observerRoot = sensor.ResolvedObserverTarget != null ? sensor.ResolvedObserverTarget.root : null;
            Assert.IsNotNull(observerRoot, "Expected real FirstPersonPlayer observer.");
            Vector3 savedPos = observerRoot.position;
            Quaternion savedRot = observerRoot.rotation;

            void Teleport(Vector3 p)
            {
                var cc = observerRoot.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                observerRoot.position = p;
                if (cc != null) cc.enabled = true;
            }

            var progressService = PlayerProgressionService.Shared;
            bool hadPersistedDiscovery = progressService.CurrentData.permanent.discoveredEvidenceIds.Remove(
                RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId);

            try
            {
                if (navCtrl.IsEvidenceDiscoveredByPlayer)
                {
                    navCtrl.NotifyPlayerDiscoveredEvidence(false);
                }
                // Move player far away for neutral initial acquisition and concealment in Supply Storage
                Teleport(FarSafeObserverPos);
                sensor.EvaluateNow();

                var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
                fastProfile.walkSpeed = 2.8f;
                fastProfile.carrySpeed = 2.4f;
                fastProfile.runSpeed = 3.2f;
                fastProfile.rotationSpeedDeg = 540f;
                motor.ConfigureProfile(fastProfile);

                // Stage 1: Wait for autonomous acquisition & deposit at Supply Storage
                float w1 = 45.0f;
                while (navCtrl.CurrentPhase != RemanenciaNarrativeCarryPhase.ConcealedAtRefuge && w1 > 0f)
                {
                    w1 -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaNarrativeCarryPhase.ConcealedAtRefuge, navCtrl.CurrentPhase);
                Assert.AreEqual(0, navCtrl.ActiveRefugeIndex);
                Assert.AreEqual(1, navCtrl.VisitedRefugeCount);
                Assert.AreEqual(0, navCtrl.RelocationCount);
                Assert.IsTrue(clue.IsActiveGameplayInteractable);

                // Verify stash defense arms cleanly when player remains far away (no loop)
                yield return new WaitForSeconds(0.25f);
                Assert.IsTrue(navCtrl.IsStashDefenseArmed, "Stash defense must arm after threat clears.");
                Assert.AreEqual(RemanenciaNarrativeCarryPhase.ConcealedAtRefuge, navCtrl.CurrentPhase);

                // Stage 2: Threaten Supply Storage stash with real FirstPersonPlayer -> autonomous recovery & relocation to Linen
                Vector3 cachePos = bootstrap.ProductionDenCachePoint.position;
                Teleport(new Vector3(cachePos.x + 0.9f, -50.0f, cachePos.z - 0.5f));
                sensor.EvaluateNow();

                float wRelocStart = 5.0f;
                while (navCtrl.CurrentPhase == RemanenciaNarrativeCarryPhase.ConcealedAtRefuge && wRelocStart > 0f)
                {
                    wRelocStart -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreNotEqual(RemanenciaNarrativeCarryPhase.ConcealedAtRefuge, navCtrl.CurrentPhase,
                    "Threatening active Supply Storage stash must trigger autonomous recovery.");

                // Withdraw player so relocation completes naturally to Linen Hideout
                Teleport(FarSafeObserverPos);
                sensor.EvaluateNow();

                float w2 = 30.0f;
                while (navCtrl.RelocationCount < 1 && w2 > 0f)
                {
                    w2 -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(1, navCtrl.RelocationCount);
                Assert.AreEqual(RemanenciaNarrativeCarryPhase.ConcealedAtRefuge, navCtrl.CurrentPhase);
                Assert.AreEqual(1, navCtrl.ActiveRefugeIndex);
                Assert.AreEqual(2, navCtrl.VisitedRefugeCount);
                Assert.IsTrue(navCtrl.HasNextUnvisitedRefuge, "After Linen Hideout, upper refuges (Room 201 / Room 203) remain available.");
                Assert.IsTrue(clue.IsActiveGameplayInteractable);

                // Verify remains physically relocated near Linen Hideout
                Vector3 linenPos = bootstrap.BoundAnchors.FemaleHideoutLinen.position;
                float distToLinen = Vector2.Distance(
                    new Vector2(remains.transform.position.x, remains.transform.position.z),
                    new Vector2(linenPos.x, linenPos.z));
                Assert.LessOrEqual(distToLinen, 1.25f,
                    $"Relocated remains expected near Linen Hideout {linenPos}, found {remains.transform.position}.");
            }
            finally
            {
                if (hadPersistedDiscovery &&
                    !progressService.CurrentData.permanent.discoveredEvidenceIds.Contains(
                        RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId))
                {
                    progressService.CurrentData.permanent.discoveredEvidenceIds.Add(
                        RemanenciaFemaleNarrativeCarryController.ExpectedEvidenceId);
                }
                Teleport(savedPos);
                observerRoot.rotation = savedRot;
            }
        }
    }
}
#endif
