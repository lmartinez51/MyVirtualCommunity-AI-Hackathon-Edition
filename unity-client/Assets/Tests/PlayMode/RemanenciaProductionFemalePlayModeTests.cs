#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVirtualCommunity.PlayModeTests
{
    public sealed class RemanenciaProductionFemalePlayModeTests
    {
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private static readonly Vector3 ProtectedRemainsExpectedPos = new Vector3(-10.10f, -50.00f, 22.10f);

        [UnityTest]
        public IEnumerator ProductionScene_FemaleInitializesCleanly_DormantScavenging_ResolvesObserver_AndProtectsEvidence()
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var bootstraps = Object.FindObjectsByType<RemanenciaProductionFemaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, bootstraps.Length, "Expected exactly one RemanenciaProductionFemaleBootstrap in production scene.");
            RemanenciaProductionFemaleBootstrap bootstrap = bootstraps[0];

            Assert.IsTrue(bootstrap.IsInitialized, "Bootstrap did not initialize Female in Start().");
            Assert.AreEqual(1, bootstrap.InitializationCount, "Bootstrap must initialize exactly once.");
            Assert.IsTrue(bootstrap.InitializeProductionFemale(), "Repeated InitializeProductionFemale() should succeed idempotently.");
            Assert.AreEqual(1, bootstrap.InitializationCount, "Bootstrap must ignore duplicate initialization calls.");

            RemanenciaFemaleEvasiveBehavior evasive = bootstrap.FemaleEvasiveBehavior;
            RemanenciaCreaturePerceptionSensor sensor = bootstrap.FemalePerceptionSensor;
            RemanenciaFemaleRemnantCarryBehavior carry = bootstrap.FemaleCarryBehavior;
            RemanenciaFemaleScavengingBehavior scav = bootstrap.FemaleScavengingBehavior;

            Assert.IsNotNull(evasive);
            Assert.IsNotNull(sensor);
            Assert.IsNotNull(carry);
            Assert.IsNotNull(scav);

            Assert.IsTrue(evasive.IsInitialized);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.DenObserving, evasive.CurrentState);
            Assert.AreEqual(RemanenciaFemaleRefugeStage.SupplyStorageDen, evasive.CurrentRefugeStage);

            Assert.IsTrue(carry.IsInitialized);
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsFalse(carry.IsPickingUp);
            Assert.IsFalse(carry.IsDropping);
            Assert.AreEqual(0, carry.PickupAttachCount);
            Assert.AreEqual(0, carry.DropDetachCount);

            // Mandatory 07.48A scavenging safety boundary invariants
            Assert.IsTrue(scav.IsInitialized);
            Assert.IsFalse(scav.IsAutonomousEnabled);
            Assert.IsNull(scav.TargetRemnant);
            Assert.IsNull(scav.SelectedTargetMarker);
            Assert.AreEqual(0, scav.DiscoverySearchCount);
            Assert.AreEqual(0, scav.ForagingSweepCount);
            Assert.IsFalse(scav.HasCompletedCycle);

            // Verify protected evidence invariant
            GameObject remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(remains);
            Transform initialRemainsParent = remains.transform.parent;
            Vector3 initialRemainsPos = remains.transform.position;
            Assert.LessOrEqual(Vector3.Distance(initialRemainsPos, ProtectedRemainsExpectedPos), 0.02f);
            Assert.IsNull(remains.GetComponent<RemanenciaScavengingTarget>());

            // Verify perception sensor resolves a scene observer (via existing FirstPersonPlayer or Camera.main mechanism)
            GameObject tempObserverCamGo = null;
            try
            {
                if (sensor.ResolvedObserverTarget == null)
                {
                    tempObserverCamGo = new GameObject("TempProductionObserverCamera");
                    tempObserverCamGo.tag = "MainCamera";
                    var cam = tempObserverCamGo.AddComponent<Camera>();
                    cam.enabled = true;
                    // Place camera far outside den flee range so Female stays peacefully observing
                    tempObserverCamGo.transform.position = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -15.0f);

                    float wObs = 1.6f;
                    while (sensor.ResolvedObserverTarget == null && wObs > 0f)
                    {
                        wObs -= Time.deltaTime;
                        yield return null;
                    }
                }

                Assert.IsNotNull(sensor.ResolvedObserverTarget,
                    "Female perception sensor failed to resolve production observer through scene-observer mechanism.");

                yield return new WaitForSeconds(0.35f);

                // Verify dormant scavenging performed zero searches and protected evidence remained untouched
                Assert.AreEqual(0, scav.DiscoverySearchCount);
                Assert.AreEqual(0, scav.ForagingSweepCount);
                Assert.AreEqual(0, carry.PickupAttachCount);
                Assert.IsFalse(carry.IsCarrying);
                Assert.IsTrue(remains.activeInHierarchy);
                Assert.AreSame(initialRemainsParent, remains.transform.parent);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ProtectedRemainsExpectedPos), 0.01f);
            }
            finally
            {
                if (tempObserverCamGo != null)
                {
                    Object.DestroyImmediate(tempObserverCamGo);
                }
            }
        }
    }
}
#endif
