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
    public sealed class RemanenciaMaleStashDefensePlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private static readonly Vector3 FarSafeObserverPos = new Vector3(-25.0f, -50.0f, -15.0f);

        [UnityTest]
        public IEnumerator ProductionMale_LocalizedStashDefense_GuardAlertConfrontDisengage_RespectsLeash()
        {
            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;

            var male = Object.FindFirstObjectByType<RemanenciaMaleTerritorialBehavior>();
            var sensor = male != null ? male.GetComponent<RemanenciaCreaturePerceptionSensor>() : null;
            var stashAnchorGo = GameObject.Find("Remanencia_Fauna_MaleStashAnchor");
            Assert.IsNotNull(male, "Expected production MaleTerritorialBehavior.");
            Assert.IsNotNull(sensor, "Expected production PerceptionSensor on male.");
            Assert.IsNotNull(stashAnchorGo, "Expected independent Remanencia_Fauna_MaleStashAnchor.");

            Assert.IsFalse(male.IsTerritorialModeEnabled, "territorialModeEnabled must remain false.");
            Assert.IsTrue(male.IsLocalizedStashDefenseEnabled, "Localized stash defense must be enabled via production bootstrap.");

            Transform observerRoot = sensor.ResolvedObserverRoot != null
                ? sensor.ResolvedObserverRoot
                : (sensor.ResolvedObserverTarget != null ? sensor.ResolvedObserverTarget.root : null);
            Assert.IsNotNull(observerRoot, "Expected real FirstPersonPlayer observer root.");
            Vector3 savedPos = observerRoot.position;
            Quaternion savedRot = observerRoot.rotation;

            void Teleport(Vector3 p)
            {
                var cc = observerRoot.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                observerRoot.position = p;
                if (cc != null) cc.enabled = true;
            }

            float maxDistFromStash = 0f;
            float DistFromStashXZ(Vector3 worldPos)
            {
                Vector3 d = worldPos - stashAnchorGo.transform.position;
                d.y = 0f;
                return d.magnitude;
            }

            try
            {
                // A. Local guard idle with player far away
                Teleport(FarSafeObserverPos);
                float guardWait = 0f;
                while (guardWait < 1.5f)
                {
                    guardWait += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistFromStashXZ(male.transform.position));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashGuardIdle, male.CurrentState);
                Assert.LessOrEqual(maxDistFromStash, male.StashLeashRadius + 0.05f,
                    $"Male exceeded stash leash during guard idle: {maxDistFromStash:F2}m");

                // B. Local intrusion -> StashDefenseAlert
                Vector3 intrudePos = stashAnchorGo.transform.position + new Vector3(1.2f, 0f, 0.2f);
                Teleport(intrudePos);
                float alertWait = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashDefenseAlert && alertWait < 3.0f)
                {
                    alertWait += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistFromStashXZ(male.transform.position));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashDefenseAlert, male.CurrentState,
                    $"Expected StashDefenseAlert on intrusion (seen={sensor.CanSeePlayer}, near={sensor.IsPlayerNear}).");

                // C. Wait past alert duration -> StashDefenseConfront
                float confrontWait = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashDefenseConfront && confrontWait < 3.0f)
                {
                    confrontWait += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistFromStashXZ(male.transform.position));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashDefenseConfront, male.CurrentState);
                Assert.LessOrEqual(maxDistFromStash, male.StashLeashRadius + 0.05f,
                    $"Male exceeded stash leash during confrontation: {maxDistFromStash:F2}m");

                // E. Disengagement -> StashDefenseDisengage -> StashGuardIdle
                Teleport(FarSafeObserverPos);
                float disWait = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashDefenseDisengage && disWait < 2.0f)
                {
                    disWait += Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashDefenseDisengage, male.CurrentState);

                float idleReturnWait = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashGuardIdle && idleReturnWait < 3.5f)
                {
                    idleReturnWait += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistFromStashXZ(male.transform.position));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashGuardIdle, male.CurrentState);
                Assert.LessOrEqual(maxDistFromStash, male.StashLeashRadius + 0.05f);

                // G. Missing stash anchor disables cleanly
                male.ConfigureLocalizedStashDefense(null, enable: true);
                Assert.IsFalse(male.IsLocalizedStashDefenseEnabled);
                Assert.IsFalse(male.IsTerritorialModeEnabled);

                // I. Regression checks
                Assert.IsNotNull(GameObject.Find("ElRiman_AbandonedLeftShoe"));
                Assert.IsNotNull(GameObject.Find("Stash_RiemannBadge"));
                Assert.IsNotNull(GameObject.Find("Stash_JMASBadge"));
                Assert.IsNotNull(GameObject.Find("Hotel_Evidence_RiemannRemains"));
            }
            finally
            {
                Teleport(savedPos);
                observerRoot.rotation = savedRot;
            }
        }

        [UnityTest]
        public IEnumerator ScenarioH_IlluminationWithoutObserverRoot_CannotTriggerStashIntrusion()
        {
            var maleGo = new GameObject("TestMale_ScenarioH");
            var anchorGo = new GameObject("Remanencia_Fauna_MaleStashAnchor");
            try
            {
                anchorGo.transform.position = new Vector3(-26.15f, -50.00f, 14.35f);
                maleGo.transform.position = anchorGo.transform.position + new Vector3(1.0f, 0f, 0f);
                maleGo.AddComponent<RemanenciaCreatureLocomotionMotor>();
                var sensor = maleGo.AddComponent<RemanenciaCreaturePerceptionSensor>();
                var male = maleGo.AddComponent<RemanenciaMaleTerritorialBehavior>();
                male.ConfigureLocalizedStashDefense(anchorGo.transform, enable: true);

                // Clear observer root and assert illumination alone cannot trigger intrusion.
                sensor.SetObserverTarget(null, null);
                yield return null;
                Assert.IsNull(sensor.ResolvedObserverRoot);
                Assert.IsFalse(male.IsPlayerIntrudingStash(), "Illumination without valid observer root must never trigger stash intrusion.");
                Assert.IsFalse(male.IsTerritorialModeEnabled);
            }
            finally
            {
                Object.Destroy(maleGo);
                Object.Destroy(anchorGo);
            }
        }

        [UnityTest]
        public IEnumerator ScenarioI_ProductionFemale_InitializesAndRemainsUnaffected_ByMaleLocalizedDefense()
        {
            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;

            var male = Object.FindFirstObjectByType<RemanenciaMaleTerritorialBehavior>();
            var femaleBootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(male);
            Assert.IsTrue(male.IsLocalizedStashDefenseEnabled);
            Assert.IsFalse(male.IsTerritorialModeEnabled);

            Assert.IsNotNull(femaleBootstrap);
            Assert.IsTrue(femaleBootstrap.IsInitialized);
            Assert.IsNotNull(femaleBootstrap.FemaleNarrativeCarryController);
            Assert.IsTrue(femaleBootstrap.FemaleNarrativeCarryController.IsInitialized);

            // Stash objects must remain non-interactive, with original remains preserved.
            Assert.IsNull(GameObject.Find("Stash_RiemannBadge").GetComponent<RemanenciaPrimaryClueInteractable>());
            Assert.IsNull(GameObject.Find("Stash_JMASBadge").GetComponent<RemanenciaPrimaryClueInteractable>());
            Assert.IsNull(GameObject.Find("ElRiman_AbandonedLeftShoe").GetComponent<RemanenciaPrimaryClueInteractable>());
            Assert.IsNotNull(GameObject.Find("Hotel_Evidence_RiemannRemains").GetComponent<RemanenciaPrimaryClueInteractable>());
        }

        [UnityTest]
        public IEnumerator ScenarioD_PhysicalBlocker_PreventsPassingThrough_AndRespectsLeash()
        {
            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;

            var male = Object.FindFirstObjectByType<RemanenciaMaleTerritorialBehavior>();
            var sensor = male != null ? male.GetComponent<RemanenciaCreaturePerceptionSensor>() : null;
            var stashAnchorGo = GameObject.Find("Remanencia_Fauna_MaleStashAnchor");
            Assert.IsNotNull(male);
            Assert.IsNotNull(sensor);
            Assert.IsNotNull(stashAnchorGo);

            Transform observerRoot = sensor.ResolvedObserverRoot != null
                ? sensor.ResolvedObserverRoot
                : (sensor.ResolvedObserverTarget != null ? sensor.ResolvedObserverTarget.root : null);
            Assert.IsNotNull(observerRoot);
            Vector3 savedPos = observerRoot.position;

            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.name = "Test_ScenarioD_PhysicalBlocker";
            try
            {
                Vector3 anchorPos = stashAnchorGo.transform.position;
                Vector3 playerPos = anchorPos + new Vector3(1.8f, 0f, 0f);
                var cc = observerRoot.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                observerRoot.position = playerPos;
                if (cc != null) cc.enabled = true;

                // Place a solid wall halfway between male and player.
                Vector3 mid = Vector3.Lerp(male.transform.position, playerPos, 0.5f);
                blocker.transform.position = new Vector3(mid.x, anchorPos.y + 1.0f, mid.z);
                blocker.transform.localScale = new Vector3(0.25f, 2.0f, 2.5f);
                float blockerMinX = blocker.GetComponent<Collider>().bounds.min.x;
                float startMaleX = male.transform.position.x;

                float maxDist = 0f;
                float elapsed = 0f;
                while (elapsed < 2.2f)
                {
                    elapsed += Time.deltaTime;
                    Vector3 d = male.transform.position - anchorPos;
                    d.y = 0f;
                    maxDist = Mathf.Max(maxDist, d.magnitude);
                    yield return null;
                }

                Assert.IsFalse(male.IsTerritorialModeEnabled);
                Assert.LessOrEqual(maxDist, male.StashLeashRadius + 0.05f,
                    $"Male exceeded 3.5m stash leash under blocker test: {maxDist:F2}m");
                if (startMaleX < blockerMinX)
                {
                    Assert.LessOrEqual(male.transform.position.x, blockerMinX + 0.35f,
                        "Male must not pass through solid physical blocker.");
                }
            }
            finally
            {
                Object.Destroy(blocker);
                var cc = observerRoot.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                observerRoot.position = savedPos;
                if (cc != null) cc.enabled = true;
            }
        }

        [UnityTest]
        public IEnumerator ScenarioF_OriginalCautiousBehavior_CoexistsWithEnabledLocalizedDefense()
        {
            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;

            var male = Object.FindFirstObjectByType<RemanenciaMaleTerritorialBehavior>();
            var sensor = male != null ? male.GetComponent<RemanenciaCreaturePerceptionSensor>() : null;
            var stashAnchorGo = GameObject.Find("Remanencia_Fauna_MaleStashAnchor");
            Assert.IsNotNull(male);
            Assert.IsNotNull(sensor);
            Assert.IsNotNull(stashAnchorGo);

            // Keep localized stash defense ENABLED and territorialModeEnabled FALSE!
            Assert.IsTrue(male.IsLocalizedStashDefenseEnabled);
            Assert.IsFalse(male.IsTerritorialModeEnabled);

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
            }

            try
            {
                // Place player OUTSIDE the 2.4m stash intrusion radius (2.68m from stash) in open line-of-sight.
                Vector3 outerPos = stashAnchorGo.transform.position + new Vector3(1.2f, 0f, 2.4f);
                Teleport(outerPos);

                float wait = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && wait < 3.0f)
                {
                    wait += Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(male.IsLocalizedStashDefenseEnabled);
                Assert.IsFalse(male.IsTerritorialModeEnabled);
                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, male.CurrentState,
                    $"Expected CautiousRetreat outside 2.4m stash radius (seen={sensor.CanSeePlayer}, near={sensor.IsPlayerNear}).");
                Assert.AreNotEqual(RemanenciaMaleBehaviorState.StashDefenseAlert, male.CurrentState);
                Assert.AreNotEqual(RemanenciaMaleBehaviorState.StashDefenseConfront, male.CurrentState);

                // Withdraw player and verify clean recovery to StashGuardIdle.
                Teleport(FarSafeObserverPos);
                float recWait = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashGuardIdle && recWait < 4.0f)
                {
                    recWait += Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashGuardIdle, male.CurrentState);
            }
            finally
            {
                Teleport(savedPos);
            }
        }
    }
}
#endif
