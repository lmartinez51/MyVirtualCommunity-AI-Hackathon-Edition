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
    public sealed class RemanenciaFemaleSpatialCorneringPlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private static readonly Vector3 FarSafeObserverPos = new Vector3(-25.0f, -50.0f, -15.0f);

        [UnityTest]
        public IEnumerator ProductionFemale_Cornering_AtF1Chokepoint_AbandonsOnce_AndLocksDiscovery()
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
            var remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
            var anchorsRoot = GameObject.Find("Remanencia_Fauna_HabitatAnchors");
            Assert.IsNotNull(navCtrl);
            Assert.IsNotNull(carry);
            Assert.IsNotNull(sensor);
            Assert.IsNotNull(remains);
            Assert.IsNotNull(anchorsRoot);

            var anchors = new RemanenciaCreatureHabitatAnchors();
            Assert.IsTrue(anchors.BindFromRoot(anchorsRoot.transform));

            var clue = remains.GetComponent<RemanenciaPrimaryClueInteractable>();
            Assert.IsNotNull(clue);
            string originalEvidenceId = clue.EvidenceId;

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

                // 1. Keep player far away so female autonomously acquires and carries the remains.
                Teleport(FarSafeObserverPos);

                float waitCarry = 0f;
                while (navCtrl.CurrentPhase != RemanenciaNarrativeCarryPhase.CarryingToRefuge && waitCarry < 35f)
                {
                    waitCarry += Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(
                    RemanenciaNarrativeCarryPhase.CarryingToRefuge,
                    navCtrl.CurrentPhase,
                    "Female must autonomously reach CarryingToRefuge before cornering test.");
                Assert.IsTrue(carry.IsCarrying);
                Assert.AreEqual(remains, carry.CarriedRemnant);
                Assert.IsFalse(navCtrl.HasAbandonedRemains);

                // 1b. Wait until female has left the maintenance corridor and entered Linen so she can
                // genuinely perceive a player occupying the F1 chokepoint (no opaque east wall in between).
                float waitLinen = 0f;
                while (navCtrl.transform.position.x > -12.8f &&
                       navCtrl.CurrentPhase == RemanenciaNarrativeCarryPhase.CarryingToRefuge &&
                       waitLinen < 20f)
                {
                    waitLinen += Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(
                    RemanenciaNarrativeCarryPhase.CarryingToRefuge,
                    navCtrl.CurrentPhase,
                    "Female must still be carrying remains as she enters Linen.");

                // 2. Test C (partial): place player in F1 chokepoint briefly (< confirm interval), then move away.
                Vector3 f1Pos = anchors.FemalePassageF1.position;
                Teleport(f1Pos);
                float briefWait = 0f;
                while (briefWait < 0.35f)
                {
                    briefWait += Time.deltaTime;
                    yield return null;
                }
                Assert.IsFalse(navCtrl.HasAbandonedRemains, "Brief blockage must not trigger abandonment before confirm interval.");

                Teleport(FarSafeObserverPos);
                yield return null;
                yield return null;
                Assert.AreEqual(0f, navCtrl.CorneredTimer, 0.05f, "Leaving chokepoint must reset cornering confirmation timer.");
                Assert.IsFalse(navCtrl.HasAbandonedRemains);

                // 3. Test B: keep player physically occupying F1 chokepoint until confirmation elapses.
                Teleport(f1Pos);
                float cornerWait = 0f;
                float timeout = navCtrl.CorneringConfirmSeconds + 4.0f;
                while (!navCtrl.HasAbandonedRemains && cornerWait < timeout)
                {
                    cornerWait += Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(navCtrl.HasAbandonedRemains, $"Expected forced abandonment after blocking F1 for {navCtrl.CorneringConfirmSeconds:F2}s (phase={navCtrl.CurrentPhase}, timer={navCtrl.CorneredTimer:F2}, seen={sensor.CanSeePlayer}, near={sensor.IsPlayerNear}).");
                Assert.AreEqual(RemanenciaNarrativeCarryPhase.Abandoned, navCtrl.CurrentPhase);

                // 4. Test E: Wait for the physical RC_Drop_Remnant animation to complete before checking detachment.
                float dropWait = 0f;
                while ((carry.IsDropping || carry.IsCarrying) && dropWait < 6.0f)
                {
                    dropWait += Time.deltaTime;
                    yield return null;
                }
                Assert.IsFalse(carry.IsDropping, "Physical drop animation must finish within timeout.");
                Assert.IsFalse(carry.IsCarrying, "Female must no longer be carrying remains after physical drop completes.");
                Assert.IsFalse(remains.transform.IsChildOf(navCtrl.transform), "Original remains must be detached from female hierarchy.");
                Assert.AreEqual(originalEvidenceId, clue.EvidenceId);
                Assert.IsTrue(clue.IsActiveGameplayInteractable);
                Assert.IsFalse(
                    progressService.HasDiscoveredEvidence(originalEvidenceId),
                    "Forced abandonment must NEVER mark evidence as discovered by player.");

                // Wait a few frames to verify no reacquisition.
                float postWait = 0f;
                while (postWait < 1.0f)
                {
                    postWait += Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaNarrativeCarryPhase.Abandoned, navCtrl.CurrentPhase);
                Assert.IsFalse(carry.IsCarrying);

                // 5. Test G: Canonical player interaction discovery locks controller.
                clue.OpenInspection();
                Assert.IsTrue(clue.CompleteLegExamination(recordToProgression: true));
                Assert.IsTrue(progressService.HasDiscoveredEvidence(originalEvidenceId));
                Assert.IsTrue(navCtrl.IsEvidenceDiscoveredByPlayer);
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
