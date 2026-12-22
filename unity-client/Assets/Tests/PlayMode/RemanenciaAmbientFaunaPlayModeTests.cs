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
        private static readonly Vector3 ProtectedRemainsExpectedPos = new Vector3(-26.42f, -50.00f, 14.68f);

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

        private static IEnumerator MovePlayerAway(
            Transform observerRoot,
            Vector3 targetPos,
            float maxDuration = 4.0f,
            System.Action<bool> onResult = null)
        {
            var cc = observerRoot.GetComponent<CharacterController>();
            float elapsed = 0f;
            bool reached = false;
            while (elapsed < maxDuration)
            {
                Vector3 delta = targetPos - observerRoot.position;
                delta.y = 0f;
                if (delta.magnitude <= 0.40f)
                {
                    reached = true;
                    break;
                }
                Vector3 horizStep = delta.normalized * 6.5f * Time.deltaTime;
                Vector3 move = horizStep + Vector3.down * (2.0f * Time.deltaTime);
                if (cc != null && cc.enabled) cc.Move(move);
                else observerRoot.position += horizStep;
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (!reached)
            {
                Vector3 finalDelta = targetPos - observerRoot.position;
                finalDelta.y = 0f;
                reached = finalDelta.magnitude <= 0.40f;
            }
            Physics.SyncTransforms();
            onResult?.Invoke(reached);
        }

        private static IEnumerator MovePlayerAlongPath(
            Transform observerRoot,
            Vector3[] waypoints,
            float perLegDuration = 4.0f,
            string context = "PlayerClearPath")
        {
            for (int i = 0; i < waypoints.Length; i++)
            {
                Vector3 wp = waypoints[i];
                Vector3 legStart = observerRoot.position;
                bool legReached = false;
                yield return MovePlayerAway(observerRoot, wp, perLegDuration, r => legReached = r);
                Assert.IsTrue(
                    legReached,
                    $"[{context}] Leg {i} failed to reach {wp} from {legStart}; stopped at {observerRoot.position}.");
            }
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
                // 0. Validate node classification invariant across both production graphs
                void AssertGraphPortalAndEvidenceRules(RemanenciaFaunaRouteGraph graph)
                {
                    var portalZoneIds = new HashSet<string>();
                    for (int i = 0; i < graph.Zones.Count; i++)
                    {
                        if (graph.Zones[i].IsPortalThreshold)
                        {
                            portalZoneIds.Add(graph.Zones[i].Id);
                        }
                    }

                    for (int i = 0; i < graph.Nodes.Count; i++)
                    {
                        RemanenciaFaunaRouteNode node = graph.Nodes[i];
                        if (portalZoneIds.Contains(node.ZoneId))
                        {
                            Assert.IsFalse(
                                node.AllowAmbientDestination,
                                $"Portal threshold node '{node.Id}' (zone '{node.ZoneId}') in '{graph.GraphName}' must not allow ambient destination.");
                        }
                        if (node.Id == "MaintCorr_RemainsApproach")
                        {
                            Assert.IsFalse(
                                node.AllowAmbientDestination,
                                $"Protected evidence node '{node.Id}' must not allow ambient destination.");
                        }
                    }
                }

                AssertGraphPortalAndEvidenceRules(maleBoot.MaleRouteGraph);
                AssertGraphPortalAndEvidenceRules(femaleBoot.FemaleRouteGraph);

                // Female obstruction phase (single-exit alcove verified from WestServiceAnnexBuilder.cs)
                Vector3 fSetupPos = new Vector3(-18.20f, -50.00f, 25.20f); // Storage_SouthClear
                Vector3 fBlockPos = new Vector3(-17.95f, -50.00f, 26.15f); // Blocks single route to FemaleDen
                fMotor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                female.transform.position = fSetupPos;
                Physics.SyncTransforms();
                SetPlayerPosition(observerRoot, fBlockPos);
                femaleBoot.FemalePerceptionSensor.EvaluateNow();
                yield return new WaitForSeconds(5.0f);
                Vector3 fBlockedPos = female.transform.position;
                int fRecBefore = female.RecoveryTransitionsCount;
                Debug.Log($"[07.53C.12][Female][Obstruction] state={female.CurrentState} dest='{female.CurrentDestinationNodeId}' retries={female.BlockedRetryCount} outcome={fMotor.MovementOutcome} blocker={fMotor.LastBlockingCollider?.name} pos={fBlockedPos} playerPos={observerRoot.position}");
                Assert.AreEqual(RemanenciaAmbientFaunaState.Evading, female.CurrentState, "Female must be in Evading while blocked.");
                Assert.GreaterOrEqual(female.BlockedRetryCount, 1, "Female must record at least 1 blocked retry.");
                Assert.LessOrEqual(female.BlockedRetryCount, 8, "Female blocked route must not spam retries.");
                Assert.IsFalse(fMotor.HasReachedDestination, "Female must not report arrival while physically blocked.");
                Assert.IsTrue(
                    fMotor.MovementOutcome == RemanenciaLocomotionOutcome.WaitingForDynamicBlocker ||
                    fMotor.MovementOutcome == RemanenciaLocomotionOutcome.BlockedDynamicTimeout,
                    $"Expected dynamic blocker outcome for Female, got {fMotor.MovementOutcome}.");
                Assert.IsNotNull(fMotor.LastBlockingCollider, "Female motor must record blocking collider.");
                Assert.IsTrue(fMotor.LastBlockingCollider.transform.IsChildOf(observerRoot),
                    $"Female blocker '{fMotor.LastBlockingCollider.name}' must belong to player hierarchy.");

                // Physically move player out via Supply Storage doorway and south down Service Spine (> 10.5m XZ recoveryDistance)
                yield return MovePlayerAlongPath(observerRoot, new[]
                {
                    new Vector3(-18.40f, -50.00f, 25.60f),
                    new Vector3(-18.40f, -50.00f, 24.30f),
                    new Vector3(-20.50f, -50.00f, 24.30f),
                    new Vector3(-20.50f, -50.00f, 13.80f),
                }, 4.0f, "FemaleClearPath");
                femaleBoot.FemalePerceptionSensor.EvaluateNow();
                float fClearDistXZ = Vector2.Distance(
                    new Vector2(observerRoot.position.x, observerRoot.position.z),
                    new Vector2(female.transform.position.x, female.transform.position.z));
                bool fSameFloor = RemanenciaFaunaRoutePlanner.IsSameFloor(observerRoot.position, female.transform.position);
                Debug.Log($"[07.53C.12][Female][PlayerCleared] playerPos={observerRoot.position} femalePos={female.transform.position} sameFloor={fSameFloor} distXZ={fClearDistXZ:F2}m req>={female.Profile.recoveryDistance:F1}m");
                Assert.IsTrue(fSameFloor, "Player and Female should remain on the same floor during clearance check.");
                Assert.GreaterOrEqual(fClearDistXZ, female.Profile.recoveryDistance,
                    $"Player must physically clear Female XZ recoveryDistance ({female.Profile.recoveryDistance:F1}m, actual={fClearDistXZ:F2}m).");

                // Phase A: wait for RecoveryTransitionsCount to increment
                float wFRec = 0f;
                while (female.RecoveryTransitionsCount <= fRecBefore && wFRec < 12f)
                {
                    wFRec += Time.deltaTime;
                    yield return null;
                }
                Assert.Greater(female.RecoveryTransitionsCount, fRecBefore, "Female must complete recovery transition after player clears recoveryDistance.");

                // Phase B: snapshot strictly AT recovery completion, then verify resumed Roaming + movement
                Vector3 fPosAfterRecovery = female.transform.position;
                int fDestsAfterRecovery = female.DestinationsReachedCount;
                bool fSawRoaming = female.CurrentState == RemanenciaAmbientFaunaState.Roaming;
                float wFRoam = 0f;
                float fPostRecDispXZ = 0f;
                while (wFRoam < 25f)
                {
                    if (female.CurrentState == RemanenciaAmbientFaunaState.Roaming) fSawRoaming = true;
                    fPostRecDispXZ = Vector2.Distance(
                        new Vector2(fPosAfterRecovery.x, fPosAfterRecovery.z),
                        new Vector2(female.transform.position.x, female.transform.position.z));
                    if (fSawRoaming && (fPostRecDispXZ >= 1.5f || female.DestinationsReachedCount > fDestsAfterRecovery))
                    {
                        break;
                    }
                    wFRoam += Time.deltaTime;
                    yield return null;
                }
                Debug.Log($"[07.53C.12][Female][PostRecovery] posAfterRec={fPosAfterRecovery} finalPos={female.transform.position} postRecDispXZ={fPostRecDispXZ:F2}m sawRoaming={fSawRoaming} recCount={female.RecoveryTransitionsCount} dests={fDestsAfterRecovery}->{female.DestinationsReachedCount} state={female.CurrentState} t={wFRoam:F1}s");
                Assert.IsTrue(fSawRoaming, "Female must re-enter Roaming after completing recovery.");
                Assert.IsTrue(
                    fPostRecDispXZ >= 1.5f || female.DestinationsReachedCount > fDestsAfterRecovery,
                    $"Female must physically move >= 1.5m XZ or reach a destination AFTER recovery (dispXZ={fPostRecDispXZ:F2}m, dests={fDestsAfterRecovery}->{female.DestinationsReachedCount}).");

                // Male obstruction phase (single-exit alcove verified from WestServiceAnnexBuilder.cs)
                Vector3 mSetupPos = new Vector3(-25.20f, -50.00f, 15.20f); // MaleDen
                Vector3 mBlockPos = new Vector3(-25.20f, -50.00f, 16.50f); // Blocks single route MaleDen -> Unfin_WestLane
                mMotor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                male.transform.position = mSetupPos;
                Physics.SyncTransforms();
                SetPlayerPosition(observerRoot, mBlockPos);
                maleBoot.MalePerceptionSensor.EvaluateNow();
                yield return new WaitForSeconds(5.0f);
                Vector3 mBlockedPos = male.transform.position;
                int mRecBefore = male.RecoveryTransitionsCount;
                Debug.Log($"[07.53C.12][Male][Obstruction] state={male.CurrentState} dest='{male.CurrentDestinationNodeId}' retries={male.BlockedRetryCount} outcome={mMotor.MovementOutcome} blocker={mMotor.LastBlockingCollider?.name} pos={mBlockedPos} playerPos={observerRoot.position}");
                Assert.AreEqual(RemanenciaAmbientFaunaState.Evading, male.CurrentState, "Male must be in Evading while blocked.");
                Assert.GreaterOrEqual(male.BlockedRetryCount, 1, "Male must record at least 1 blocked retry.");
                Assert.LessOrEqual(male.BlockedRetryCount, 8, "Male blocked route must not spam retries.");
                Assert.IsFalse(mMotor.HasReachedDestination, "Male must not report arrival while physically blocked.");
                Assert.IsTrue(
                    mMotor.MovementOutcome == RemanenciaLocomotionOutcome.WaitingForDynamicBlocker ||
                    mMotor.MovementOutcome == RemanenciaLocomotionOutcome.BlockedDynamicTimeout,
                    $"Expected dynamic blocker outcome for Male, got {mMotor.MovementOutcome}.");
                Assert.IsNotNull(mMotor.LastBlockingCollider, "Male motor must record blocking collider.");
                Assert.IsTrue(mMotor.LastBlockingCollider.transform.IsChildOf(observerRoot),
                    $"Male blocker '{mMotor.LastBlockingCollider.name}' must belong to player hierarchy.");

                // Physically move player out around MidColumn, through portal into Service Spine, and north (> 11.5m XZ recoveryDistance)
                yield return MovePlayerAlongPath(observerRoot, new[]
                {
                    new Vector3(-25.20f, -50.00f, 18.40f),
                    new Vector3(-23.00f, -50.00f, 18.00f),
                    new Vector3(-20.50f, -50.00f, 17.60f),
                    new Vector3(-20.50f, -50.00f, 27.60f),
                }, 4.0f, "MaleClearPath");
                maleBoot.MalePerceptionSensor.EvaluateNow();
                float mClearDistXZ = Vector2.Distance(
                    new Vector2(observerRoot.position.x, observerRoot.position.z),
                    new Vector2(male.transform.position.x, male.transform.position.z));
                bool mSameFloor = RemanenciaFaunaRoutePlanner.IsSameFloor(observerRoot.position, male.transform.position);
                Debug.Log($"[07.53C.12][Male][PlayerCleared] playerPos={observerRoot.position} malePos={male.transform.position} sameFloor={mSameFloor} distXZ={mClearDistXZ:F2}m req>={male.Profile.recoveryDistance:F1}m");
                Assert.IsTrue(mSameFloor, "Player and Male should remain on the same floor during clearance check.");
                Assert.GreaterOrEqual(mClearDistXZ, male.Profile.recoveryDistance,
                    $"Player must physically clear Male XZ recoveryDistance ({male.Profile.recoveryDistance:F1}m, actual={mClearDistXZ:F2}m).");

                // Phase A: wait for RecoveryTransitionsCount to increment
                float wMRec = 0f;
                while (male.RecoveryTransitionsCount <= mRecBefore && wMRec < 12f)
                {
                    wMRec += Time.deltaTime;
                    yield return null;
                }
                Assert.Greater(male.RecoveryTransitionsCount, mRecBefore, "Male must complete recovery transition after player clears recoveryDistance.");

                // Phase B: snapshot strictly AT recovery completion, then verify resumed Roaming + movement
                Vector3 mPosAfterRecovery = male.transform.position;
                int mDestsAfterRecovery = male.DestinationsReachedCount;
                bool mSawRoaming = male.CurrentState == RemanenciaAmbientFaunaState.Roaming;
                float wMRoam = 0f;
                float mPostRecDispXZ = 0f;
                while (wMRoam < 25f)
                {
                    if (male.CurrentState == RemanenciaAmbientFaunaState.Roaming) mSawRoaming = true;
                    mPostRecDispXZ = Vector2.Distance(
                        new Vector2(mPosAfterRecovery.x, mPosAfterRecovery.z),
                        new Vector2(male.transform.position.x, male.transform.position.z));
                    if (mSawRoaming && (mPostRecDispXZ >= 1.5f || male.DestinationsReachedCount > mDestsAfterRecovery))
                    {
                        break;
                    }
                    wMRoam += Time.deltaTime;
                    yield return null;
                }
                Debug.Log($"[07.53C.12][Male][PostRecovery] posAfterRec={mPosAfterRecovery} finalPos={male.transform.position} postRecDispXZ={mPostRecDispXZ:F2}m sawRoaming={mSawRoaming} recCount={male.RecoveryTransitionsCount} dests={mDestsAfterRecovery}->{male.DestinationsReachedCount} state={male.CurrentState} t={wMRoam:F1}s");
                Assert.IsTrue(mSawRoaming, "Male must re-enter Roaming after completing recovery.");
                Assert.IsTrue(
                    mPostRecDispXZ >= 1.5f || male.DestinationsReachedCount > mDestsAfterRecovery,
                    $"Male must physically move >= 1.5m XZ or reach a destination AFTER recovery (dispXZ={mPostRecDispXZ:F2}m, dests={mDestsAfterRecovery}->{male.DestinationsReachedCount}).");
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
