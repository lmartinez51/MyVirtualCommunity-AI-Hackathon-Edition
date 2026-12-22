#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVirtualCommunity.PlayModeTests
{
    public sealed class RemanenciaAmbientFaunaPlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private static readonly Vector3 FarSafeObserverPos = new Vector3(-25.0f, -50.0f, -15.0f);
        private static readonly Vector3 ProtectedRemainsExpectedPos = new Vector3(-10.10f, -50.00f, 22.10f);

        private static IEnumerator LoadProductionAdditive()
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

        private static void SetPlayerPosition(Transform observerRoot, Vector3 pos)
        {
            var cc = observerRoot.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            observerRoot.position = pos;
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
        }

        private static IEnumerator MovePlayerAway(Transform observerRoot, Vector3 targetPos, float maxDuration = 4.0f)
        {
            var cc = observerRoot.GetComponent<CharacterController>();
            float elapsed = 0f;
            while (elapsed < maxDuration)
            {
                Vector3 delta = targetPos - observerRoot.position;
                delta.y = 0f;
                if (delta.magnitude < 0.25f) break;
                Vector3 step = delta.normalized * 6.0f * Time.deltaTime;
                if (cc != null && cc.enabled) cc.Move(step);
                else observerRoot.position += step;
                elapsed += Time.deltaTime;
                yield return null;
            }
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator TestA_BothCreatures_ProductionRoaming_Evasion_AndRecovery()
        {
            yield return LoadProductionAdditive();

            var maleBoot = Object.FindFirstObjectByType<RemanenciaProductionMaleBootstrap>();
            var femaleBoot = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(maleBoot);
            Assert.IsNotNull(femaleBoot);
            Assert.IsTrue(maleBoot.IsInitialized);
            Assert.IsTrue(femaleBoot.IsInitialized);

            // Verify retired behaviors remain disabled in production
            Assert.IsFalse(maleBoot.MaleTerritorialBehavior.enabled, "Male territorial behavior must be disabled.");
            Assert.IsFalse(femaleBoot.FemaleEvasiveBehavior.enabled, "Female evasive narrative behavior must be disabled.");
            if (femaleBoot.FemaleScavengingBehavior != null) Assert.IsFalse(femaleBoot.FemaleScavengingBehavior.enabled);
            if (femaleBoot.FemaleNarrativeCarryController != null) Assert.IsFalse(femaleBoot.FemaleNarrativeCarryController.enabled);
            if (femaleBoot.FemaleBehaviorCoordinator != null) Assert.IsFalse(femaleBoot.FemaleBehaviorCoordinator.enabled);

            // Verify preserved narrative evidence and stash composition
            GameObject remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(remains);
            Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ProtectedRemainsExpectedPos), 0.02f);
            Assert.IsNotNull(GameObject.Find("Stash_RiemannBadge"));
            Assert.IsNotNull(GameObject.Find("ElRiman_AbandonedLeftShoe"));
            Assert.IsNotNull(GameObject.Find("Stash_JMASBadge"));

            var male = maleBoot.MaleAmbientFaunaBehavior;
            var female = femaleBoot.FemaleAmbientFaunaBehavior;
            var mMotor = male.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var fMotor = female.GetComponent<RemanenciaCreatureLocomotionMotor>();
            Transform observerRoot = femaleBoot.FemalePerceptionSensor.ResolvedObserverRoot != null
                ? femaleBoot.FemalePerceptionSensor.ResolvedObserverRoot
                : femaleBoot.FemalePerceptionSensor.ResolvedObserverTarget?.root;
            Assert.IsNotNull(observerRoot);
            Vector3 savedPos = observerRoot.position;
            Quaternion savedRot = observerRoot.rotation;

            try
            {
                SetPlayerPosition(observerRoot, FarSafeObserverPos);
                maleBoot.MalePerceptionSensor.EvaluateNow();
                femaleBoot.FemalePerceptionSensor.EvaluateNow();

                // 1. Physical roaming: >= 2 distinct physical destination arrivals per creature with full telemetry
                Vector3 maleStart = male.transform.position;
                Vector3 femaleStart = female.transform.position;
                var maleLog = new List<string>();
                var femaleLog = new List<string>();
                int lastMaleCount = 0;
                int lastFemaleCount = 0;

                float roamElapsed = 0f;
                const float roamTimeout = 110f;
                while ((male.DestinationsReachedCount < 2 || female.DestinationsReachedCount < 2) && roamElapsed < roamTimeout)
                {
                    if (male.DestinationsReachedCount > lastMaleCount)
                    {
                        lastMaleCount = male.DestinationsReachedCount;
                        string rec = $"#{lastMaleCount} id='{male.LastReachedDestinationNodeId}' pos={male.LastReachedPosition} t={roamElapsed:F1}s";
                        maleLog.Add(rec);
                        Debug.Log($"[07.53C.8][Male][Roam] {rec}");
                    }
                    if (female.DestinationsReachedCount > lastFemaleCount)
                    {
                        lastFemaleCount = female.DestinationsReachedCount;
                        string rec = $"#{lastFemaleCount} id='{female.LastReachedDestinationNodeId}' pos={female.LastReachedPosition} t={roamElapsed:F1}s";
                        femaleLog.Add(rec);
                        Debug.Log($"[07.53C.8][Female][Roam] {rec}");
                    }
                    roamElapsed += Time.deltaTime;
                    yield return null;
                }

                Debug.Log($"[07.53C.8][RoamSummary] Male start={maleStart} count={male.DestinationsReachedCount} disp={Vector3.Distance(maleStart, male.transform.position):F2}m | Female start={femaleStart} count={female.DestinationsReachedCount} disp={Vector3.Distance(femaleStart, female.transform.position):F2}m");
                Assert.GreaterOrEqual(male.DestinationsReachedCount, 2, $"Male must reach >= 2 destinations (got {male.DestinationsReachedCount}).");
                Assert.GreaterOrEqual(female.DestinationsReachedCount, 2, $"Female must reach >= 2 destinations (got {female.DestinationsReachedCount}).");

                // 2. 3D floor separation: player directly on opposite floor from Female must NOT trigger evasion
                Vector3 fPos = female.transform.position;
                float oppositeFloorY = fPos.y < -48.0f ? -46.40f : -50.00f;
                SetPlayerPosition(observerRoot, new Vector3(fPos.x, oppositeFloorY, fPos.z));
                femaleBoot.FemalePerceptionSensor.EvaluateNow();
                yield return new WaitForSeconds(0.6f);
                Assert.AreNotEqual(RemanenciaAmbientFaunaState.Evading, female.CurrentState,
                    $"Player on opposite floor (Y={oppositeFloorY:F2}) from Female (Y={fPos.y:F2}) must not trigger evasion.");

                // 3. Female evasion & recovery
                Vector3 fThreatPos = fPos + new Vector3(1.1f, 0f, 0f);
                SetPlayerPosition(observerRoot, fThreatPos);
                femaleBoot.FemalePerceptionSensor.EvaluateNow();
                float fInitDist = Vector3.Distance(fPos, fThreatPos);

                float t = 0f;
                while (female.CurrentState != RemanenciaAmbientFaunaState.Evading && t < 2.5f) { t += Time.deltaTime; yield return null; }
                Assert.AreEqual(RemanenciaAmbientFaunaState.Evading, female.CurrentState, "Female must enter Evading.");
                string fEscDest = female.CurrentDestinationNodeId;
                Vector3 fEscTarget = female.CurrentDestination;
                float fMoveT = 0f;
                while (fMotor.IsMoving && fMoveT < 25f) { fMoveT += Time.deltaTime; yield return null; }
                float fFinalDist = Vector3.Distance(female.transform.position, fThreatPos);
                Debug.Log($"[07.53C.8][Female][Evasion] initPos={fPos} player={fThreatPos} initDist={fInitDist:F2}m det={female.Profile.detectionDistance:F1}m escDest='{fEscDest}' {fEscTarget} finalPos={female.transform.position} finalDist={fFinalDist:F2}m gain={fFinalDist - fInitDist:F2}m outcome={fMotor.MovementOutcome} t={fMoveT:F1}s");
                Assert.Greater(fFinalDist, fInitDist + 1.0f, $"Female evasion must increase separation by >= 1.0m (gain={fFinalDist - fInitDist:F2}m).");

                SetPlayerPosition(observerRoot, FarSafeObserverPos);
                femaleBoot.FemalePerceptionSensor.EvaluateNow();
                int fRec0 = female.RecoveryTransitionsCount;
                int fRoam0 = female.DestinationsReachedCount;
                float fRecT = 0f;
                while ((female.RecoveryTransitionsCount <= fRec0 || female.DestinationsReachedCount <= fRoam0) && fRecT < 45f)
                { fRecT += Time.deltaTime; yield return null; }
                Debug.Log($"[07.53C.8][Female][Recovery] recCount={female.RecoveryTransitionsCount} resumedDest='{female.LastReachedDestinationNodeId}' pos={female.LastReachedPosition} t={fRecT:F1}s");
                Assert.Greater(female.RecoveryTransitionsCount, fRec0, "Female must recover.");
                Assert.Greater(female.DestinationsReachedCount, fRoam0, "Female must resume physical roaming after recovery.");

                // 4. Male evasion & recovery (same-floor)
                Vector3 mPos = male.transform.position;
                Vector3 mThreatPos = mPos + new Vector3(1.1f, 0f, 0f);
                SetPlayerPosition(observerRoot, mThreatPos);
                maleBoot.MalePerceptionSensor.EvaluateNow();
                float mInitDist = Vector3.Distance(mPos, mThreatPos);

                t = 0f;
                while (male.CurrentState != RemanenciaAmbientFaunaState.Evading && t < 2.5f) { t += Time.deltaTime; yield return null; }
                Assert.AreEqual(RemanenciaAmbientFaunaState.Evading, male.CurrentState, "Male must enter Evading.");
                string mEscDest = male.CurrentDestinationNodeId;
                Vector3 mEscTarget = male.CurrentDestination;
                float mMoveT = 0f;
                while (mMotor.IsMoving && mMoveT < 25f) { mMoveT += Time.deltaTime; yield return null; }
                float mFinalDist = Vector3.Distance(male.transform.position, mThreatPos);
                Debug.Log($"[07.53C.8][Male][Evasion] initPos={mPos} player={mThreatPos} initDist={mInitDist:F2}m det={male.Profile.detectionDistance:F1}m escDest='{mEscDest}' {mEscTarget} finalPos={male.transform.position} finalDist={mFinalDist:F2}m gain={mFinalDist - mInitDist:F2}m outcome={mMotor.MovementOutcome} t={mMoveT:F1}s");
                Assert.Greater(mFinalDist, mInitDist + 1.0f, $"Male evasion must increase separation by >= 1.0m (gain={mFinalDist - mInitDist:F2}m).");

                SetPlayerPosition(observerRoot, FarSafeObserverPos);
                maleBoot.MalePerceptionSensor.EvaluateNow();
                int mRec0 = male.RecoveryTransitionsCount;
                int mRoam0 = male.DestinationsReachedCount;
                float mRecT = 0f;
                while ((male.RecoveryTransitionsCount <= mRec0 || male.DestinationsReachedCount <= mRoam0) && mRecT < 45f)
                { mRecT += Time.deltaTime; yield return null; }
                Debug.Log($"[07.53C.8][Male][Recovery] recCount={male.RecoveryTransitionsCount} resumedDest='{male.LastReachedDestinationNodeId}' pos={male.LastReachedPosition} t={mRecT:F1}s");
                Assert.Greater(male.RecoveryTransitionsCount, mRec0, "Male must recover.");
                Assert.Greater(male.DestinationsReachedCount, mRoam0, "Male must resume physical roaming after recovery.");

                // Original remains untouched
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ProtectedRemainsExpectedPos), 0.02f);
            }
            finally
            {
                SetPlayerPosition(observerRoot, savedPos);
                observerRoot.rotation = savedRot;
            }
        }

        [UnityTest]
        public IEnumerator TestB_BothCreatures_DynamicObstruction_UsesBackoff_AndRecoversAfterClearing()
        {
            yield return LoadProductionAdditive();

            var femaleBoot = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            var maleBoot = Object.FindFirstObjectByType<RemanenciaProductionMaleBootstrap>();
            var female = femaleBoot.FemaleAmbientFaunaBehavior;
            var male = maleBoot.MaleAmbientFaunaBehavior;
            var fMotor = female.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var mMotor = male.GetComponent<RemanenciaCreatureLocomotionMotor>();
            Transform observerRoot = femaleBoot.FemalePerceptionSensor.ResolvedObserverRoot != null
                ? femaleBoot.FemalePerceptionSensor.ResolvedObserverRoot
                : femaleBoot.FemalePerceptionSensor.ResolvedObserverTarget?.root;
            Assert.IsNotNull(observerRoot);
            Vector3 savedPos = observerRoot.position;
            Quaternion savedRot = observerRoot.rotation;

            try
            {
                // Female obstruction at F-P1
                Vector3 f1Pos = femaleBoot.BoundAnchors.FemalePassageF1.position;
                SetPlayerPosition(observerRoot, f1Pos);
                femaleBoot.FemalePerceptionSensor.EvaluateNow();
                yield return new WaitForSeconds(5.5f);
                Vector3 fBlockedPos = female.transform.position;
                Debug.Log($"[07.53C.8][Female][Obstruction] state={female.CurrentState} dest='{female.CurrentDestinationNodeId}' retries={female.BlockedRetryCount} outcome={fMotor.MovementOutcome} blocker={fMotor.LastBlockingCollider?.name} pos={fBlockedPos}");
                Assert.LessOrEqual(female.BlockedRetryCount, 8, "Female blocked route must not spam retries.");

                // Move player away using actual movement (CharacterController.Move)
                yield return MovePlayerAway(observerRoot, f1Pos + new Vector3(-4.0f, 0f, -2.0f), 3.0f);
                SetPlayerPosition(observerRoot, FarSafeObserverPos);
                femaleBoot.FemalePerceptionSensor.EvaluateNow();
                float wF = 0f;
                while (Vector3.Distance(female.transform.position, fBlockedPos) < 0.25f && wF < 18f) { wF += Time.deltaTime; yield return null; }
                Debug.Log($"[07.53C.8][Female][ObstructionCleared] newPos={female.transform.position} disp={Vector3.Distance(fBlockedPos, female.transform.position):F2}m state={female.CurrentState} t={wF:F1}s");
                Assert.AreNotEqual(RemanenciaAmbientFaunaState.Inactive, female.CurrentState);

                // Male obstruction near Male passage / den exit
                Vector3 mBlockPos = male.transform.position + new Vector3(1.0f, 0f, 0.2f);
                SetPlayerPosition(observerRoot, mBlockPos);
                maleBoot.MalePerceptionSensor.EvaluateNow();
                yield return new WaitForSeconds(5.0f);
                Vector3 mBlockedPos = male.transform.position;
                Debug.Log($"[07.53C.8][Male][Obstruction] state={male.CurrentState} dest='{male.CurrentDestinationNodeId}' retries={male.BlockedRetryCount} outcome={mMotor.MovementOutcome} blocker={mMotor.LastBlockingCollider?.name} pos={mBlockedPos}");
                Assert.LessOrEqual(male.BlockedRetryCount, 8, "Male blocked route must not spam retries.");

                yield return MovePlayerAway(observerRoot, mBlockPos + new Vector3(-3.0f, 0f, -3.0f), 3.0f);
                SetPlayerPosition(observerRoot, FarSafeObserverPos);
                maleBoot.MalePerceptionSensor.EvaluateNow();
                float wM = 0f;
                while (male.RecoveryTransitionsCount == 0 && wM < 12f) { wM += Time.deltaTime; yield return null; }
                Debug.Log($"[07.53C.8][Male][ObstructionCleared] newPos={male.transform.position} recCount={male.RecoveryTransitionsCount} state={male.CurrentState} t={wM:F1}s");
                Assert.AreNotEqual(RemanenciaAmbientFaunaState.Inactive, male.CurrentState);
            }
            finally
            {
                SetPlayerPosition(observerRoot, savedPos);
                observerRoot.rotation = savedRot;
            }
        }

        [UnityTest]
        public IEnumerator TestC_Female_FR1UpwardTraversal_WithoutCargo_LandsOnUpperFloor()
        {
            yield return LoadProductionAdditive();

            var femaleBoot = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            var female = femaleBoot.FemaleAmbientFaunaBehavior;
            var fMotor = female.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var anchors = femaleBoot.BoundAnchors;
            Transform observerRoot = femaleBoot.FemalePerceptionSensor.ResolvedObserverRoot != null
                ? femaleBoot.FemalePerceptionSensor.ResolvedObserverRoot
                : femaleBoot.FemalePerceptionSensor.ResolvedObserverTarget?.root;
            Assert.IsNotNull(observerRoot);
            Vector3 savedPos = observerRoot.position;
            Quaternion savedRot = observerRoot.rotation;

            try
            {
                SetPlayerPosition(observerRoot, FarSafeObserverPos);
                femaleBoot.FemalePerceptionSensor.EvaluateNow();

                var verticalTransition = new RemanenciaFaunaRoutePlanner.RemanenciaVerticalTransition(
                    anchors.FemaleChaseBottomPosition,
                    anchors.FemaleChaseTopPosition,
                    anchors.FemaleChaseWallFacingDirection);

                bool planned = RemanenciaFaunaRoutePlanner.TryBuildMultiFloorRoute(
                    femaleBoot.FemaleRouteGraph,
                    anchors.FemaleHideoutLinen.position,
                    anchors.FemaleHideoutRoom201.position,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult plan,
                    requireCarryCompatible: false,
                    collisionValidator: null,
                    verticalTransition: verticalTransition);
                Assert.IsTrue(planned, $"F-R1 upward multi-floor route must plan cleanly: {plan.DiagnosticMessage}");
                Assert.GreaterOrEqual(plan.Waypoints.Count, 2);

                female.enabled = false;
                fMotor.IsCarryGaitEnforced = false;
                fMotor.transform.position = anchors.FemaleHideoutLinen.position;
                Physics.SyncTransforms();
                fMotor.FollowWaypoints(plan.Waypoints, RemanenciaCreatureLocomotionState.IdleRest);

                float elapsed = 0f;
                while (fMotor.IsMoving && elapsed < 35f)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                Debug.Log($"[07.53C.8][F-R1] End pos={fMotor.transform.position} outcome={fMotor.MovementOutcome} blocker={fMotor.LastBlockingCollider?.name} t={elapsed:F1}s");
                Assert.IsTrue(fMotor.HasReachedDestination, $"F-R1 upward climb must reach Room 201 (outcome={fMotor.MovementOutcome}, pos={fMotor.transform.position}).");
                Assert.GreaterOrEqual(fMotor.transform.position.y, anchors.FemaleChaseTopPosition.y - 0.35f, "Female must physically land on the upper floor.");
            }
            finally
            {
                female.enabled = true;
                SetPlayerPosition(observerRoot, savedPos);
                observerRoot.rotation = savedRot;
            }
        }
    }
}
#endif
