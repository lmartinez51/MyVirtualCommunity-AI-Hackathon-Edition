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
    public sealed class RemanenciaMaleStashDefensePlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private const float LeashToleranceMeters = 0.02f;
        private static readonly Vector3 FarSafeObserverPos = new Vector3(-25.0f, -50.0f, -15.0f);

        private static IEnumerator LoadProductionComposition()
        {
            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;
        }

        private static Transform ResolveObserverRoot(RemanenciaCreaturePerceptionSensor sensor)
        {
            return sensor.ResolvedObserverRoot != null
                ? sensor.ResolvedObserverRoot
                : (sensor.ResolvedObserverTarget != null ? sensor.ResolvedObserverTarget.root : null);
        }

        private static void TeleportObserver(Transform observerRoot, Vector3 worldPos)
        {
            var cc = observerRoot.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            observerRoot.position = worldPos;
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
        }

        private static float DistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        [UnityTest]
        public IEnumerator AcceptanceA_NormalLocalizedDefense_GuardAlertConfrontDisengage_RespectsLeash()
        {
            yield return LoadProductionComposition();

            var male = Object.FindFirstObjectByType<RemanenciaMaleTerritorialBehavior>();
            var motor = male != null ? male.GetComponent<RemanenciaCreatureLocomotionMotor>() : null;
            var sensor = male != null ? male.GetComponent<RemanenciaCreaturePerceptionSensor>() : null;
            var stashAnchorGo = GameObject.Find("Remanencia_Fauna_MaleStashAnchor");
            Assert.IsNotNull(male, "Expected production RemanenciaMaleTerritorialBehavior.");
            Assert.IsNotNull(motor, "Expected production RemanenciaCreatureLocomotionMotor.");
            Assert.IsNotNull(sensor, "Expected production RemanenciaCreaturePerceptionSensor.");
            Assert.IsNotNull(stashAnchorGo, "Expected independent Remanencia_Fauna_MaleStashAnchor.");

            Assert.IsFalse(male.IsTerritorialModeEnabled, "territorialModeEnabled must remain false.");
            Assert.IsTrue(male.IsLocalizedStashDefenseEnabled, "Localized stash defense must be enabled via bootstrap.");

            Transform observerRoot = ResolveObserverRoot(sensor);
            Assert.IsNotNull(observerRoot, "Expected real FirstPersonPlayer observer root.");
            Vector3 savedPos = observerRoot.position;
            Quaternion savedRot = observerRoot.rotation;
            Vector3 anchorPos = stashAnchorGo.transform.position;
            float maxDistFromStash = 0f;

            try
            {
                // Guard idle with player far away
                TeleportObserver(observerRoot, FarSafeObserverPos);
                float guardWait = 0f;
                while (guardWait < 1.5f)
                {
                    guardWait += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashGuardIdle, male.CurrentState);
                Assert.LessOrEqual(maxDistFromStash, male.StashLeashRadius + LeashToleranceMeters,
                    $"Male exceeded stash leash during guard idle: {maxDistFromStash:F3}m");

                // Intrusion inside 2.4m -> StashDefenseAlert -> StashDefenseConfront
                Vector3 intrudePos = anchorPos + new Vector3(1.2f, 0f, 0.2f);
                TeleportObserver(observerRoot, intrudePos);
                float alertWait = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashDefenseAlert && alertWait < 3.0f)
                {
                    alertWait += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashDefenseAlert, male.CurrentState,
                    $"Expected StashDefenseAlert on intrusion (seen={sensor.CanSeePlayer}, near={sensor.IsPlayerNear}).");

                float confrontWait = 0f;
                bool sawNonRunGait = true;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashDefenseConfront && confrontWait < 3.0f)
                {
                    confrontWait += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashDefenseConfront, male.CurrentState);
                if (motor.IsMoving)
                {
                    sawNonRunGait = motor.CurrentGait == RemanenciaCreatureGait.Walk;
                }
                Assert.IsTrue(sawNonRunGait, $"Localized confrontation must use Walk gait, got {motor.CurrentGait}.");
                Assert.LessOrEqual(maxDistFromStash, male.StashLeashRadius + LeashToleranceMeters,
                    $"Male exceeded stash leash during confrontation: {maxDistFromStash:F3}m");

                // Withdraw -> StashDefenseDisengage -> StashGuardIdle
                TeleportObserver(observerRoot, FarSafeObserverPos);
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
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashGuardIdle, male.CurrentState);
                Assert.LessOrEqual(maxDistFromStash, male.StashLeashRadius + LeashToleranceMeters,
                    $"Male exceeded stash leash on disengage recovery: {maxDistFromStash:F3}m");

                Debug.Log($"[07.53B.3][AcceptanceA] PASS maxDistFromStash={maxDistFromStash:F3}m finalState={male.CurrentState}");

                // Missing stash anchor disables localized mode cleanly without enabling territorial mode
                male.ConfigureLocalizedStashDefense(null, enable: true);
                Assert.IsFalse(male.IsLocalizedStashDefenseEnabled);
                Assert.IsFalse(male.IsTerritorialModeEnabled);
            }
            finally
            {
                TeleportObserver(observerRoot, savedPos);
                observerRoot.rotation = savedRot;
            }
        }

        [UnityTest]
        public IEnumerator AcceptanceB_BlockedLocalizedConfrontation_ReportsBlockedStatic_AndRespectsRetryCooldown()
        {
            yield return LoadProductionComposition();

            var male = Object.FindFirstObjectByType<RemanenciaMaleTerritorialBehavior>();
            var motor = male != null ? male.GetComponent<RemanenciaCreatureLocomotionMotor>() : null;
            var sensor = male != null ? male.GetComponent<RemanenciaCreaturePerceptionSensor>() : null;
            var stashAnchorGo = GameObject.Find("Remanencia_Fauna_MaleStashAnchor");
            Assert.IsNotNull(male);
            Assert.IsNotNull(motor);
            Assert.IsNotNull(sensor);
            Assert.IsNotNull(stashAnchorGo);

            Transform observerRoot = ResolveObserverRoot(sensor);
            Assert.IsNotNull(observerRoot);
            Vector3 savedPos = observerRoot.position;
            Quaternion savedRot = observerRoot.rotation;
            Vector3 anchorPos = stashAnchorGo.transform.position;

            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.name = "AcceptanceB_ConfrontBlocker";
            var blockerCol = blocker.GetComponent<Collider>();

            try
            {
                // Clear corridor west of WestAnnex_Unfinished_LowBlockworkStub (X=-24.40) and MidColumn (X=-24.40, Z=17.60).
                // Place male straight north of den at (-25.20, -50.00, 17.10) (2.91m from stash anchor).
                Vector3 maleStartPos = new Vector3(-25.20f, anchorPos.y, 17.10f);
                // Place player inside intrusion radius (0.93m from stash anchor, 2.52m from male: >2.10m move threshold & <2.60m proximity).
                Vector3 playerPos = new Vector3(-25.25f, anchorPos.y, 14.58f);
                Assert.LessOrEqual(DistanceXZ(maleStartPos, anchorPos), male.StashLeashRadius);
                Assert.LessOrEqual(DistanceXZ(playerPos, anchorPos), male.StashIntrusionRadius);
                Assert.Greater(DistanceXZ(maleStartPos, playerPos), 2.10f);

                // Compute exact standoff target matching RemanenciaMaleTerritorialBehavior formula (1.85m).
                Vector3 toCreature = (maleStartPos - playerPos);
                toCreature.y = 0f;
                Vector3 standoffPos = playerPos + toCreature.normalized * 1.85f;
                standoffPos.y = anchorPos.y;
                Assert.LessOrEqual(DistanceXZ(standoffPos, anchorPos), male.StashLeashRadius);

                male.transform.position = maleStartPos;
                male.transform.rotation = Quaternion.LookRotation(toCreature.normalized, Vector3.up);
                motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                TeleportObserver(observerRoot, playerPos);

                // Keep blocker out of sight until StashDefenseAlert triggers on the open sightline,
                // so the test proves LOS perception works AND confrontation movement hits the blocker.
                blocker.SetActive(false);

                int initialRequestId = motor.MovementRequestId;
                Vector3 pathDir = (standoffPos - maleStartPos);
                pathDir.y = 0f;
                Vector3 mid = Vector3.Lerp(maleStartPos, standoffPos, 0.5f);
                float startDot = Vector3.Dot(maleStartPos - mid, pathDir.normalized);
                float maxDistFromStash = DistanceXZ(male.transform.position, anchorPos);

                // Wait for StashDefenseAlert -> StashDefenseConfront on the unobstructed sightline,
                // then drop a low solid barrier (0.90m tall: blocks body capsule sweep, keeps player camera visible above it).
                float waitAlert = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashDefenseAlert && waitAlert < 3.0f)
                {
                    waitAlert += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashDefenseAlert, male.CurrentState,
                    $"Expected StashDefenseAlert (seen={sensor.CanSeePlayer}, near={sensor.IsPlayerNear}).");

                // Low solid barrier (0.65m tall) blocks the creature's horizontal body capsule without breaking eye-height LOS.
                blocker.transform.position = new Vector3(mid.x, anchorPos.y + 0.325f, mid.z);
                blocker.transform.rotation = Quaternion.LookRotation(pathDir.normalized, Vector3.up);
                blocker.transform.localScale = new Vector3(1.60f, 0.65f, 0.25f);
                blocker.SetActive(true);
                Physics.SyncTransforms();

                float waitConfront = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashDefenseConfront && waitConfront < 3.0f)
                {
                    waitConfront += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashDefenseConfront, male.CurrentState);

                // Wait for movement request to be issued and hit BlockedStatic on the intended blocker.
                float waitBlocked = 0f;
                while ((motor.MovementRequestId == initialRequestId ||
                        motor.MovementOutcome != RemanenciaLocomotionOutcome.BlockedStatic) &&
                       waitBlocked < 3.0f)
                {
                    waitBlocked += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }

                int firstBlockedReqId = motor.MovementRequestId;
                Assert.Greater(firstBlockedReqId, initialRequestId, "Male must issue a real confrontation movement request.");
                Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedStatic, motor.MovementOutcome,
                    $"Expected BlockedStatic against AcceptanceB_ConfrontBlocker (got {motor.MovementOutcome}, blocker={(motor.LastBlockingCollider != null ? motor.LastBlockingCollider.name : "null")}).");
                Assert.AreSame(blockerCol, motor.LastBlockingCollider,
                    $"Expected blocker '{blocker.name}', got '{(motor.LastBlockingCollider != null ? motor.LastBlockingCollider.name : "null")}'.");
                Assert.IsFalse(motor.HasReachedDestination, "Blocked confrontation must never report HasReachedDestination.");

                // Observe for 1.35s while obstructed and verify cooldown (0.9s) prevents per-frame spam.
                float obsElapsed = 0f;
                int obsFrames = 0;
                int lastSeenReqId = firstBlockedReqId;
                float lastReqTime = 0f;
                int retriesObserved = 0;
                while (obsElapsed < 1.35f)
                {
                    obsElapsed += Time.deltaTime;
                    obsFrames++;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    if (motor.MovementRequestId != lastSeenReqId)
                    {
                        float gap = obsElapsed - lastReqTime;
                        Assert.GreaterOrEqual(gap, 0.70f,
                            $"Confrontation retry fired too quickly (gap={gap:F3}s, expected ~0.90s cooldown).");
                        lastReqTime = obsElapsed;
                        lastSeenReqId = motor.MovementRequestId;
                        retriesObserved++;
                    }
                    float currentDot = Vector3.Dot(male.transform.position - mid, pathDir.normalized);
                    if (startDot < 0f)
                    {
                        Assert.Less(currentDot, 0.10f, "Male must not cross through the solid blocker.");
                    }
                    yield return null;
                }

                int totalDeltaRequests = motor.MovementRequestId - initialRequestId;
                Assert.LessOrEqual(retriesObserved, 2,
                    $"Too many blocked retries during 1.35s window with 0.90s cooldown (retries={retriesObserved}, frames={obsFrames}).");
                Assert.LessOrEqual(maxDistFromStash, male.StashLeashRadius + LeashToleranceMeters,
                    $"Male exceeded 3.5m stash leash during blocked confrontation: {maxDistFromStash:F3}m");
                Assert.IsFalse(male.IsTerritorialModeEnabled);

                Debug.Log($"[07.53B.3][AcceptanceB] PASS startReqId={initialRequestId} firstBlockedReqId={firstBlockedReqId} " +
                          $"endReqId={motor.MovementRequestId} totalDelta={totalDeltaRequests} retries={retriesObserved} " +
                          $"outcome={motor.MovementOutcome} blocker={blocker.name} maxDistFromStash={maxDistFromStash:F3}m " +
                          $"malePos={male.transform.position} standoffPos={standoffPos}");
            }
            finally
            {
                Object.Destroy(blocker);
                TeleportObserver(observerRoot, savedPos);
                observerRoot.rotation = savedRot;
            }
        }

        [UnityTest]
        public IEnumerator AcceptanceC_SuccessfulCautiousRetreat_ReachesDen_AndFiresStartleOnce()
        {
            yield return LoadProductionComposition();

            var male = Object.FindFirstObjectByType<RemanenciaMaleTerritorialBehavior>();
            var motor = male != null ? male.GetComponent<RemanenciaCreatureLocomotionMotor>() : null;
            var sensor = male != null ? male.GetComponent<RemanenciaCreaturePerceptionSensor>() : null;
            var stashAnchorGo = GameObject.Find("Remanencia_Fauna_MaleStashAnchor");
            var denGo = GameObject.Find("Remanencia_Fauna_MaleDen_UnfinishedBay");
            Assert.IsNotNull(male);
            Assert.IsNotNull(motor);
            Assert.IsNotNull(sensor);
            Assert.IsNotNull(stashAnchorGo);
            Assert.IsNotNull(denGo);

            Assert.IsTrue(male.IsLocalizedStashDefenseEnabled);
            Assert.IsFalse(male.IsTerritorialModeEnabled);

            Transform observerRoot = ResolveObserverRoot(sensor);
            Assert.IsNotNull(observerRoot);
            Vector3 savedPos = observerRoot.position;
            Quaternion savedRot = observerRoot.rotation;
            Vector3 anchorPos = stashAnchorGo.transform.position;
            Vector3 denPos = denGo.transform.position;

            try
            {
                // Clear corridor west of LowBlockworkStub & MidColumn: straight north of den (-25.20, -50.00, 15.20).
                // (-25.30, -50.00, 16.80) is 2.59m from stash anchor (<= 3.5m leash) and 1.60m from den.
                Vector3 displacedPos = new Vector3(-25.30f, anchorPos.y, 16.80f);
                Assert.LessOrEqual(DistanceXZ(displacedPos, anchorPos), male.StashLeashRadius);
                male.transform.position = displacedPos;
                // Snout faces -transform.forward, so LookRotation(Vector3.back) points snout north (+Z) toward player.
                male.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                Physics.SyncTransforms();

                int startReqId = motor.MovementRequestId;
                int startStartleCount = male.StartleCount;
                float maxDistFromStash = DistanceXZ(male.transform.position, anchorPos);

                // Player outside 2.4m stash radius (3.75m from stash, 1.20m north of male) in open LOS triggers CautiousRetreat.
                Vector3 outerPos = new Vector3(-25.30f, anchorPos.y, 18.00f);
                Assert.Greater(DistanceXZ(outerPos, anchorPos), male.StashIntrusionRadius);
                TeleportObserver(observerRoot, outerPos);

                float waitRetreat = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && waitRetreat < 3.0f)
                {
                    waitRetreat += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, male.CurrentState,
                    $"Expected CautiousRetreat outside 2.4m stash radius (seen={sensor.CanSeePlayer}, near={sensor.IsPlayerNear}).");
                Assert.Greater(motor.MovementRequestId, startReqId, "CautiousRetreat must issue a real retreat request to the den.");
                Assert.LessOrEqual(male.StartleCount - startStartleCount, 1, "Startle must fire at most once per cautious response.");

                // Withdraw player and observe retreat completion & recovery to StashGuardIdle.
                TeleportObserver(observerRoot, FarSafeObserverPos);
                float recWait = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashGuardIdle && recWait < 6.0f)
                {
                    recWait += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }

                float finalDenDist = DistanceXZ(male.transform.position, denPos);
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashGuardIdle, male.CurrentState);
                Assert.AreEqual(RemanenciaLocomotionOutcome.ReachedDestination, male.LastLocalizedRetreatOutcome,
                    $"Expected ReachedDestination on unobstructed retreat, got {male.LastLocalizedRetreatOutcome}.");
                Assert.IsTrue(male.LastLocalizedRetreatReachedDen, "Unobstructed retreat must confirm den arrival.");
                Assert.LessOrEqual(finalDenDist, male.DenArrivalTolerance,
                    $"Male must be within denArrivalTolerance ({male.DenArrivalTolerance:F2}m), got {finalDenDist:F3}m.");
                Assert.LessOrEqual(maxDistFromStash, male.StashLeashRadius + LeashToleranceMeters,
                    $"Male exceeded 3.5m stash leash during cautious retreat: {maxDistFromStash:F3}m");
                Assert.IsFalse(male.IsTerritorialModeEnabled);
                Assert.LessOrEqual(male.StartleCount - startStartleCount, 1);

                Debug.Log($"[07.53B.3][AcceptanceC] PASS outcome={male.LastLocalizedRetreatOutcome} reachedDen={male.LastLocalizedRetreatReachedDen} " +
                          $"denDist={finalDenDist:F3}m maxDistFromStash={maxDistFromStash:F3}m startleDelta={male.StartleCount - startStartleCount}");
            }
            finally
            {
                TeleportObserver(observerRoot, savedPos);
                observerRoot.rotation = savedRot;
            }
        }

        [UnityTest]
        public IEnumerator AcceptanceD_BlockedCautiousRetreat_DoesNotClaimDenArrival_AndUsesSafeFallback()
        {
            yield return LoadProductionComposition();

            var male = Object.FindFirstObjectByType<RemanenciaMaleTerritorialBehavior>();
            var motor = male != null ? male.GetComponent<RemanenciaCreatureLocomotionMotor>() : null;
            var sensor = male != null ? male.GetComponent<RemanenciaCreaturePerceptionSensor>() : null;
            var stashAnchorGo = GameObject.Find("Remanencia_Fauna_MaleStashAnchor");
            var denGo = GameObject.Find("Remanencia_Fauna_MaleDen_UnfinishedBay");
            Assert.IsNotNull(male);
            Assert.IsNotNull(motor);
            Assert.IsNotNull(sensor);
            Assert.IsNotNull(stashAnchorGo);
            Assert.IsNotNull(denGo);

            Assert.IsTrue(male.IsLocalizedStashDefenseEnabled);
            Assert.IsFalse(male.IsTerritorialModeEnabled);

            Transform observerRoot = ResolveObserverRoot(sensor);
            Assert.IsNotNull(observerRoot);
            Vector3 savedPos = observerRoot.position;
            Quaternion savedRot = observerRoot.rotation;
            Vector3 anchorPos = stashAnchorGo.transform.position;
            Vector3 denPos = denGo.transform.position;

            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.name = "AcceptanceD_RetreatBlocker";
            var blockerCol = blocker.GetComponent<Collider>();

            try
            {
                // Clear corridor west of LowBlockworkStub & MidColumn; block direct path to MaleDen_UnfinishedBay.
                Vector3 displacedPos = new Vector3(-25.30f, anchorPos.y, 16.80f);
                Assert.LessOrEqual(DistanceXZ(displacedPos, anchorPos), male.StashLeashRadius);
                male.transform.position = displacedPos;
                male.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);

                Vector3 pathDir = (denPos - displacedPos);
                pathDir.y = 0f;
                Vector3 mid = Vector3.Lerp(displacedPos, denPos, 0.5f);
                blocker.transform.position = new Vector3(mid.x, anchorPos.y + 1.0f, mid.z);
                blocker.transform.rotation = Quaternion.LookRotation(pathDir.normalized, Vector3.up);
                blocker.transform.localScale = new Vector3(1.60f, 2.0f, 0.25f);
                Physics.SyncTransforms();

                int startReqId = motor.MovementRequestId;
                float maxDistFromStash = DistanceXZ(male.transform.position, anchorPos);

                // Trigger CautiousRetreat from outside 2.4m stash radius (3.75m from stash, 1.20m north of male).
                Vector3 outerPos = new Vector3(-25.30f, anchorPos.y, 18.00f);
                Assert.Greater(DistanceXZ(outerPos, anchorPos), male.StashIntrusionRadius);
                TeleportObserver(observerRoot, outerPos);

                float waitRetreat = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && waitRetreat < 3.0f)
                {
                    waitRetreat += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, male.CurrentState);

                // Wait for BlockedStatic against the retreat blocker.
                float waitBlock = 0f;
                while ((motor.MovementRequestId == startReqId ||
                        motor.MovementOutcome != RemanenciaLocomotionOutcome.BlockedStatic) &&
                       waitBlock < 3.0f)
                {
                    waitBlock += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedStatic, motor.MovementOutcome,
                    $"Expected BlockedStatic on blocked retreat, got {motor.MovementOutcome}.");
                Assert.AreSame(blockerCol, motor.LastBlockingCollider);
                Assert.IsFalse(motor.HasReachedDestination);

                // Withdraw player and verify safe localized fallback without claiming den arrival.
                TeleportObserver(observerRoot, FarSafeObserverPos);
                float recWait = 0f;
                while (male.CurrentState != RemanenciaMaleBehaviorState.StashGuardIdle && recWait < 4.0f)
                {
                    recWait += Time.deltaTime;
                    maxDistFromStash = Mathf.Max(maxDistFromStash, DistanceXZ(male.transform.position, anchorPos));
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.StashGuardIdle, male.CurrentState);
                Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedStatic, male.LastLocalizedRetreatOutcome);
                Assert.IsFalse(male.LastLocalizedRetreatReachedDen, "Blocked retreat must never claim den arrival.");
                Assert.IsFalse(male.IsTerritorialModeEnabled);
                Assert.LessOrEqual(maxDistFromStash, male.StashLeashRadius + LeashToleranceMeters,
                    $"Male exceeded 3.5m stash leash during blocked retreat: {maxDistFromStash:F3}m");

                Debug.Log($"[07.53B.3][AcceptanceD] PASS outcome={male.LastLocalizedRetreatOutcome} reachedDen={male.LastLocalizedRetreatReachedDen} " +
                          $"blocker={blocker.name} maxDistFromStash={maxDistFromStash:F3}m finalState={male.CurrentState}");
            }
            finally
            {
                Object.Destroy(blocker);
                TeleportObserver(observerRoot, savedPos);
                observerRoot.rotation = savedRot;
            }
        }

        [UnityTest]
        public IEnumerator AcceptanceE_PerceptionIsolation_AndFemaleNarrativeNonRegression()
        {
            // Part 1: Missing observer root cannot trigger stash intrusion
            var maleGo = new GameObject("TestMale_AcceptanceE");
            var anchorGo = new GameObject("Remanencia_Fauna_MaleStashAnchor_Temp");
            try
            {
                anchorGo.transform.position = new Vector3(-26.15f, -50.00f, 14.35f);
                maleGo.transform.position = anchorGo.transform.position + new Vector3(1.0f, 0f, 0f);
                maleGo.AddComponent<RemanenciaCreatureLocomotionMotor>();
                var isolatedSensor = maleGo.AddComponent<RemanenciaCreaturePerceptionSensor>();
                var isolatedMale = maleGo.AddComponent<RemanenciaMaleTerritorialBehavior>();
                isolatedMale.ConfigureLocalizedStashDefense(anchorGo.transform, enable: true);

                isolatedSensor.SetObserverTarget(null, null);
                yield return null;
                Assert.IsNull(isolatedSensor.ResolvedObserverRoot);
                Assert.IsFalse(isolatedMale.IsPlayerIntrudingStash(),
                    "Missing observer root must never trigger localized stash intrusion.");
                Assert.IsFalse(isolatedMale.IsTerritorialModeEnabled);
            }
            finally
            {
                Object.Destroy(maleGo);
                Object.Destroy(anchorGo);
            }

            // Part 2: Production female, stash objects, and narrative evidence remain intact
            yield return LoadProductionComposition();

            var male = Object.FindFirstObjectByType<RemanenciaMaleTerritorialBehavior>();
            var femaleBootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(male);
            Assert.IsTrue(male.IsLocalizedStashDefenseEnabled);
            Assert.IsFalse(male.IsTerritorialModeEnabled);

            Assert.IsNotNull(femaleBootstrap);
            Assert.IsTrue(femaleBootstrap.IsInitialized);
            Assert.IsNotNull(femaleBootstrap.FemaleNarrativeCarryController);
            Assert.IsTrue(femaleBootstrap.FemaleNarrativeCarryController.IsInitialized);

            // 07.53C.1: Stash_RiemannBadge is now the third primary evidence; shoe and JMAS remain non-interactive.
            var badgeGo = GameObject.Find("Stash_RiemannBadge");
            Assert.IsNotNull(badgeGo);
            var badgeClue = badgeGo.GetComponent<RemanenciaPrimaryClueInteractable>();
            Assert.IsNotNull(badgeClue, "Stash_RiemannBadge must be inspectable primary evidence in 07.53C.1.");
            Assert.AreEqual(PrimaryClueKind.RiemannBadge, badgeClue.ClueKind);
            Assert.AreEqual("clue:remanencia-hotel-riemann-badge-07", badgeClue.EvidenceId);
            Assert.IsTrue(badgeClue.IsActiveGameplayInteractable);

            Assert.IsNull(GameObject.Find("Stash_JMASBadge").GetComponent<RemanenciaPrimaryClueInteractable>());
            Assert.IsNull(GameObject.Find("ElRiman_AbandonedLeftShoe").GetComponent<RemanenciaPrimaryClueInteractable>());
            var remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(remains);
            var clue = remains.GetComponent<RemanenciaPrimaryClueInteractable>();
            Assert.IsNotNull(clue);
            Assert.AreEqual("clue:remanencia-hotel-riemann-remains-06", clue.EvidenceId);
        }

        [UnityTest]
        public IEnumerator AcceptanceF_RiemannBadge_RealPlayerInspection_RecordsOnce_AndCompletesThreeEvidenceModel()
        {
            yield return LoadProductionComposition();

            var progressService = PlayerProgressionService.Shared;
            bool hadBadge = progressService.CurrentData.permanent.discoveredEvidenceIds.Remove(
                ProgressionIds.ClueRemanenciaHotelRiemannBadge07);
            try
            {
                var badgeGo = GameObject.Find("Stash_RiemannBadge");
                Assert.IsNotNull(badgeGo);
                var badgeClue = badgeGo.GetComponent<RemanenciaPrimaryClueInteractable>();
                Assert.IsNotNull(badgeClue);
                Assert.AreEqual(PrimaryClueKind.RiemannBadge, badgeClue.ClueKind);
                Assert.AreEqual(ProgressionIds.ClueRemanenciaHotelRiemannBadge07, badgeClue.EvidenceId);

                // AI activity must never record the badge evidence.
                Assert.IsFalse(progressService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07));

                // Real player inspection records badge evidence exactly once.
                badgeClue.OpenInspection();
                Assert.IsTrue(badgeClue.CompleteRiemannBadgeExamination(recordToProgression: true));
                Assert.IsTrue(progressService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07));

                int countBeforeRepeat = progressService.CurrentData.permanent.discoveredEvidenceIds.Count;
                badgeClue.OpenInspection();
                Assert.IsTrue(badgeClue.CompleteRiemannBadgeExamination(recordToProgression: true));
                Assert.AreEqual(countBeforeRepeat, progressService.CurrentData.permanent.discoveredEvidenceIds.Count,
                    "Repeated badge inspection must not duplicate discoveredEvidenceIds.");

                // Three-primary-evidence model recognizes exactly newspaper, remains, and badge.
                Assert.IsTrue(ProgressionIds.IsPrimaryHotelEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
                Assert.IsTrue(ProgressionIds.IsPrimaryHotelEvidence(ProgressionIds.ClueRemanenciaHotelRiemannRemains06));
                Assert.IsTrue(ProgressionIds.IsPrimaryHotelEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07));
                Assert.IsFalse(ProgressionIds.IsPrimaryHotelEvidence(ProgressionIds.ClueRemanenciaHotelPlan01));
                Assert.IsFalse(ProgressionIds.IsPrimaryHotelEvidence("ElRiman_AbandonedLeftShoe"));
                Assert.IsFalse(ProgressionIds.IsPrimaryHotelEvidence("Stash_JMASBadge"));
            }
            finally
            {
                if (hadBadge && !progressService.CurrentData.permanent.discoveredEvidenceIds.Contains(
                        ProgressionIds.ClueRemanenciaHotelRiemannBadge07))
                {
                    progressService.CurrentData.permanent.discoveredEvidenceIds.Add(
                        ProgressionIds.ClueRemanenciaHotelRiemannBadge07);
                }
                else if (!hadBadge)
                {
                    progressService.CurrentData.permanent.discoveredEvidenceIds.Remove(
                        ProgressionIds.ClueRemanenciaHotelRiemannBadge07);
                }
            }
        }
    }
}
#endif
