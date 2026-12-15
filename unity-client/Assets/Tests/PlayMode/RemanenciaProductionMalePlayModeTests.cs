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
    public sealed class RemanenciaProductionMalePlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private static readonly Vector3 ProtectedRemainsExpectedPos = new Vector3(-10.10f, -50.00f, 22.10f);

        [UnityTest]
        public IEnumerator ProductionScene_MaleAndFemale_InitializeCoexist_ResolveRealObserver_AndRespondToThreatIndependently()
        {
            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;

            var maleBootstraps = Object.FindObjectsByType<RemanenciaProductionMaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var femaleBootstraps = Object.FindObjectsByType<RemanenciaProductionFemaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, maleBootstraps.Length, "Expected exactly one RemanenciaProductionMaleBootstrap.");
            Assert.AreEqual(1, femaleBootstraps.Length, "Expected exactly one RemanenciaProductionFemaleBootstrap.");

            RemanenciaProductionMaleBootstrap maleBootstrap = maleBootstraps[0];
            RemanenciaProductionFemaleBootstrap femaleBootstrap = femaleBootstraps[0];

            Assert.IsTrue(maleBootstrap.IsInitialized, "Male bootstrap did not initialize on Start().");
            Assert.IsTrue(femaleBootstrap.IsInitialized, "Female bootstrap did not initialize on Start().");
            Assert.AreEqual(1, maleBootstrap.InitializationCount);
            Assert.AreEqual(1, femaleBootstrap.InitializationCount);
            Assert.IsTrue(maleBootstrap.InitializeProductionMale());
            Assert.AreEqual(1, maleBootstrap.InitializationCount, "Male bootstrap must remain idempotent.");

            RemanenciaMaleTerritorialBehavior maleBehavior = maleBootstrap.MaleTerritorialBehavior;
            RemanenciaCreatureLocomotionMotor maleMotor = maleBootstrap.MaleLocomotionMotor;
            RemanenciaCreatureAnimationDriver maleDriver = maleBootstrap.MaleAnimationDriver;
            RemanenciaCreaturePerceptionSensor maleSensor = maleBootstrap.MalePerceptionSensor;

            RemanenciaFemaleEvasiveBehavior femaleBehavior = femaleBootstrap.FemaleEvasiveBehavior;
            RemanenciaFemaleScavengingBehavior femaleScavenging = femaleBootstrap.FemaleScavengingBehavior;
            RemanenciaCreatureLocomotionMotor femaleMotor = femaleBehavior.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver femaleDriver = femaleBehavior.GetComponent<RemanenciaCreatureAnimationDriver>();
            RemanenciaCreaturePerceptionSensor femaleSensor = femaleBootstrap.FemalePerceptionSensor;

            Assert.AreNotSame(maleMotor, femaleMotor);
            Assert.AreNotSame(maleDriver, femaleDriver);
            Assert.AreNotSame(maleSensor, femaleSensor);

            // Real production observer resolution (FirstPersonPlayer from BorderCorridorScene)
            Assert.IsNotNull(maleSensor.ResolvedObserverTarget, "Male sensor failed to resolve real production observer.");
            Assert.IsNotNull(femaleSensor.ResolvedObserverTarget, "Female sensor failed to resolve real production observer.");

            Assert.IsTrue(maleBehavior.IsInitialized);
            Assert.IsFalse(maleBehavior.IsTerritorialModeEnabled);
            Assert.IsTrue(
                maleBehavior.CurrentState == RemanenciaMaleBehaviorState.DenResting ||
                maleBehavior.CurrentState == RemanenciaMaleBehaviorState.Patrol,
                $"Unexpected initial Male state: {maleBehavior.CurrentState}");

            Assert.IsTrue(femaleBehavior.IsInitialized);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.DenObserving, femaleBehavior.CurrentState);
            Assert.IsTrue(femaleScavenging.IsInitialized);
            Assert.IsTrue(femaleScavenging.IsAutonomousEnabled);

            GameObject remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(remains);
            Transform initialRemainsParent = remains.transform.parent;

            Transform observerRoot = maleSensor.ResolvedObserverTarget.root;
            Vector3 savedObserverPos = observerRoot.position;
            Quaternion savedObserverRot = observerRoot.rotation;

            try
            {
                // Move real FirstPersonPlayer far outside both creatures' ranges so Female begins autonomous foraging naturally
                observerRoot.position = new Vector3(-25.0f, -48.4f, -15.0f);
                maleSensor.EvaluateNow();
                femaleSensor.EvaluateNow();

                float wFemaleRoute = 3.5f;
                while (femaleScavenging.CurrentState != RemanenciaFemaleScavengingState.MovingToForagingPoint && wFemaleRoute > 0f)
                {
                    wFemaleRoute -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaFemaleScavengingState.MovingToForagingPoint, femaleScavenging.CurrentState,
                    "Female autonomous foraging should progress independently when player is far away.");

                // Now approach ONLY the Male creature with the real FirstPersonPlayer while staying far from Female
                observerRoot.position = maleBehavior.transform.position + new Vector3(1.40f, 0f, 0f);
                maleSensor.EvaluateNow();
                femaleSensor.EvaluateNow();

                float wMaleReact = 2.0f;
                while (maleBehavior.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && wMaleReact > 0f)
                {
                    wMaleReact -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, maleBehavior.CurrentState,
                    "Real player approach should trigger Male Alert -> CautiousRetreat.");
                Assert.GreaterOrEqual(maleBehavior.StartleCount, 1);

                // Verify Female was NOT hijacked by Male reaction and remains undisturbed
                Assert.AreEqual(RemanenciaFemaleBehaviorState.DenObserving, femaleBehavior.CurrentState);
                Assert.AreNotEqual(RemanenciaFemaleScavengingState.AbortedByThreat, femaleScavenging.CurrentState);

                // Verify protected narrative evidence remains completely untouched
                Assert.IsTrue(remains.activeInHierarchy);
                Assert.AreSame(initialRemainsParent, remains.transform.parent);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ProtectedRemainsExpectedPos), 0.01f);
                Assert.IsNull(remains.GetComponent<RemanenciaScavengingTarget>());
            }
            finally
            {
                observerRoot.SetPositionAndRotation(savedObserverPos, savedObserverRot);
            }
        }
    }
}
#endif
