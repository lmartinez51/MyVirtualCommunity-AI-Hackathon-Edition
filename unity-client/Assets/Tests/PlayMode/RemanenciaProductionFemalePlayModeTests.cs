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
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private static readonly Vector3 ProtectedRemainsExpectedPos = new Vector3(-10.10f, -50.00f, 22.10f);

        [UnityTest]
        public IEnumerator ProductionScene_FemaleInitializesCleanly_EnabledScavenging_ResolvesObserver_AndProtectsEvidence()
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;

            var bootstraps = Object.FindObjectsByType<RemanenciaProductionFemaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, bootstraps.Length, "Expected exactly one RemanenciaProductionFemaleBootstrap in production scene.");
            RemanenciaProductionFemaleBootstrap bootstrap = bootstraps[0];

            Assert.IsTrue(bootstrap.IsInitialized, "Bootstrap did not initialize Female in Start().");
            Assert.AreEqual(1, bootstrap.InitializationCount, "Bootstrap must initialize exactly once.");
            Assert.IsTrue(bootstrap.AutonomousScavengingEnabled);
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

            // Mandatory 07.48C enabled-by-default startup invariants (checked immediately after Start before first decision delay)
            Assert.IsTrue(scav.IsInitialized);
            Assert.IsTrue(scav.IsAutonomousEnabled);
            Assert.IsNull(scav.TargetRemnant);
            Assert.IsNull(scav.SelectedTargetMarker);
            Assert.IsFalse(scav.HasCompletedCycle);
            Assert.AreSame(bootstrap.ProductionDenCachePoint, scav.CachePoint);
            Assert.AreEqual(3, scav.ForagingPoints.Count);
            for (int i = 0; i < scav.ForagingPoints.Count; i++) Assert.IsNotNull(scav.ForagingPoints[i]);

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
                    tempObserverCamGo.transform.position = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);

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

        [UnityTest]
        public IEnumerator ProductionFemale_ScavengingCycle_DiscoversLinenTarget_ReturnsThroughF1_AndDepositsAtDen()
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(bootstrap);
            Assert.IsTrue(bootstrap.IsInitialized);

            RemanenciaFemaleScavengingBehavior scav = bootstrap.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = bootstrap.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreaturePerceptionSensor sensor = bootstrap.FemalePerceptionSensor;

            Assert.IsTrue(bootstrap.AutonomousScavengingEnabled);
            Assert.IsTrue(scav.IsAutonomousEnabled, "07.48C production bootstrap must enable autonomous scavenging automatically.");
            Assert.IsNull(scav.TargetRemnant);

            GameObject fragment = GameObject.Find("Remanencia_Fauna_ScavengedFragment_01");
            GameObject remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(fragment);
            Assert.IsNotNull(remains);
            RemanenciaScavengingTarget fragMarker = fragment.GetComponent<RemanenciaScavengingTarget>();
            Assert.IsNotNull(fragMarker);
            Assert.IsTrue(fragMarker.IsEligibleForScavenging);

            Transform initialRemainsParent = remains.transform.parent;

            // Temporarily isolate any observer outside Female's threat range and restore afterwards
            Transform existingObserver = sensor.ResolvedObserverTarget;
            Transform observerRoot = existingObserver != null ? existingObserver.root : null;
            Vector3 savedObserverPos = observerRoot != null ? observerRoot.position : Vector3.zero;
            Quaternion savedObserverRot = observerRoot != null ? observerRoot.rotation : Quaternion.identity;
            GameObject isolatedCamGo = null;

            try
            {
                if (observerRoot != null)
                {
                    observerRoot.position = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);
                }
                else
                {
                    isolatedCamGo = new GameObject("IsolatedProductionObserverCam");
                    isolatedCamGo.tag = "MainCamera";
                    var cam = isolatedCamGo.AddComponent<Camera>();
                    cam.enabled = true;
                    isolatedCamGo.transform.position = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);
                    sensor.SetObserverTarget(isolatedCamGo.transform, isolatedCamGo.transform);
                }
                sensor.EvaluateNow();

                var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
                fastProfile.walkSpeed = 1.9f;
                fastProfile.carrySpeed = 1.6f;
                motor.ConfigureProfile(fastProfile);
                scav.DecisionDelaySeconds = 0.08f;
                scav.ForagingPointPauseSeconds = 0.08f;

                bool enteredForagingSweep = false;
                bool sawCarryReturn = false;
                float minDistToF1DuringCarryReturn = float.MaxValue;
                Vector3 f1Pos = bootstrap.BoundAnchors.FemalePassageF1.position;

                float wDone = 28.0f;
                while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wDone > 0f)
                {
                    if (scav.CurrentState == RemanenciaFemaleScavengingState.MovingToForagingPoint ||
                        scav.CurrentState == RemanenciaFemaleScavengingState.SearchingAtForagingPoint)
                    {
                        enteredForagingSweep = true;
                    }
                    if (scav.CurrentState == RemanenciaFemaleScavengingState.ReturningToDen)
                    {
                        sawCarryReturn = true;
                        Assert.IsTrue(carry.IsCarrying);
                        float dF1 = Vector2.Distance(
                            new Vector2(carry.transform.position.x, carry.transform.position.z),
                            new Vector2(f1Pos.x, f1Pos.z));
                        if (dF1 < minDistToF1DuringCarryReturn) minDistToF1DuringCarryReturn = dF1;
                    }
                    wDone -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(enteredForagingSweep, "Initial den discovery must miss and enter the production F1->Linen foraging route.");
                Assert.IsTrue(sawCarryReturn, "Expected ReturningToDen state carrying production fragment.");
                Assert.GreaterOrEqual(scav.ForagingSweepCount, 1);
                Assert.GreaterOrEqual(scav.ForagingPointsVisitedCount, 1);
                Assert.AreSame(fragment, scav.TargetRemnant);
                Assert.AreSame(fragMarker, scav.SelectedTargetMarker);
                Assert.LessOrEqual(minDistToF1DuringCarryReturn, 0.35f,
                    $"Female must physically return through F1 while carrying fragment (closest approach={minDistToF1DuringCarryReturn:F2} m).");

                Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
                Assert.IsTrue(scav.HasCompletedCycle);
                Assert.AreEqual(1, carry.PickupAttachCount);
                Assert.AreEqual(1, carry.DropDetachCount);
                Assert.IsFalse(carry.IsCarrying);
                Assert.IsFalse(motor.IsMoving);
                Assert.IsTrue(fragMarker.IsDeposited);
                Assert.IsFalse(fragMarker.IsEligibleForScavenging);

                // Let Rigidbody settle briefly, then confirm deposit within cache tolerance and zero extra cycles
                yield return new WaitForSeconds(0.45f);
                float cacheDistXZ = Vector2.Distance(
                    new Vector2(fragment.transform.position.x, fragment.transform.position.z),
                    new Vector2(bootstrap.ProductionDenCachePoint.position.x, bootstrap.ProductionDenCachePoint.position.z));
                Assert.LessOrEqual(cacheDistXZ, scav.CacheDepositTolerance,
                    $"Production fragment settled {cacheDistXZ:F2} m from Remanencia_FemaleProductionDenCachePoint (tolerance {scav.CacheDepositTolerance:F2} m).");

                int sweepsAtCompletion = scav.ForagingSweepCount;
                yield return new WaitForSeconds(0.35f);
                Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
                Assert.AreEqual(sweepsAtCompletion, scav.ForagingSweepCount);
                Assert.AreEqual(1, carry.PickupAttachCount);
                Assert.AreEqual(1, carry.DropDetachCount);

                // Verify protected narrative evidence remained completely untouched
                Assert.IsTrue(remains.activeInHierarchy);
                Assert.AreSame(initialRemainsParent, remains.transform.parent);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ProtectedRemainsExpectedPos), 0.01f);
                Assert.IsNull(remains.GetComponent<RemanenciaScavengingTarget>());
            }
            finally
            {
                if (observerRoot != null)
                {
                    observerRoot.SetPositionAndRotation(savedObserverPos, savedObserverRot);
                }
                if (isolatedCamGo != null)
                {
                    Object.DestroyImmediate(isolatedCamGo);
                }
            }
        }

        [UnityTest]
        public IEnumerator ProductionFemale_ThreatDuringAutonomousForaging_PreemptsCleanlyAndProtectsEvidence()
        {
            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            while (!op.isDone) yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(bootstrap);
            Assert.IsTrue(bootstrap.IsInitialized);

            RemanenciaFemaleEvasiveBehavior evasive = bootstrap.FemaleEvasiveBehavior;
            RemanenciaFemaleScavengingBehavior scav = bootstrap.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = bootstrap.FemaleCarryBehavior;
            RemanenciaCreaturePerceptionSensor sensor = bootstrap.FemalePerceptionSensor;

            Assert.IsTrue(scav.IsAutonomousEnabled);

            GameObject remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(remains);
            Transform initialRemainsParent = remains.transform.parent;

            Transform existingObserver = sensor.ResolvedObserverTarget;
            Assert.IsNotNull(existingObserver,
                "Production scene must provide a resolved production observer (FirstPersonPlayer or Camera.main) without test-created substitute cameras.");
            Transform observerRoot = existingObserver.root;
            Vector3 savedObserverPos = observerRoot.position;
            Quaternion savedObserverRot = observerRoot.rotation;

            try
            {
                Vector3 farPos = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);
                observerRoot.position = farPos;
                sensor.EvaluateNow();

                // Wait for autonomous route to begin naturally without manual activation
                float wRoute = 4.0f;
                while (scav.CurrentState != RemanenciaFemaleScavengingState.MovingToForagingPoint && wRoute > 0f)
                {
                    wRoute -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaFemaleScavengingState.MovingToForagingPoint, scav.CurrentState,
                    "Female did not begin autonomous foraging route.");

                // Move the actual production observer into qualifying proximity/sight threat range
                Vector3 threatPos = scav.transform.position + new Vector3(-0.65f, 0f, 0f);
                observerRoot.position = threatPos;
                sensor.EvaluateNow();

                float wAbort = 2.0f;
                while ((scav.CurrentState != RemanenciaFemaleScavengingState.AbortedByThreat ||
                        evasive.CurrentState == RemanenciaFemaleBehaviorState.DenObserving) && wAbort > 0f)
                {
                    wAbort -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaFemaleScavengingState.AbortedByThreat, scav.CurrentState);
                Assert.AreNotEqual(RemanenciaFemaleBehaviorState.DenObserving, evasive.CurrentState);
                Assert.IsFalse(scav.IsOwningLocomotion);
                Assert.AreEqual(0, carry.PickupAttachCount);
                Assert.AreEqual(0, carry.DropDetachCount);
                Assert.IsFalse(carry.IsCarrying);

                int sweepsAtAbort = scav.ForagingSweepCount;
                yield return new WaitForSeconds(0.35f);
                Assert.AreEqual(RemanenciaFemaleScavengingState.AbortedByThreat, scav.CurrentState);
                Assert.AreEqual(sweepsAtAbort, scav.ForagingSweepCount);
                Assert.IsTrue(remains.activeInHierarchy);
                Assert.AreSame(initialRemainsParent, remains.transform.parent);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ProtectedRemainsExpectedPos), 0.01f);
            }
            finally
            {
                observerRoot.SetPositionAndRotation(savedObserverPos, savedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionFemale_CollisionAwareScavengingAndCarry_TraversesFP1_AndDepositsAtCache()
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(bootstrap);
            Assert.IsTrue(bootstrap.IsInitialized);
            Assert.IsNotNull(bootstrap.FemaleRouteGraph, "Production Female bootstrap must inject a route graph.");
            Assert.AreEqual("Production_Female_BackroomsLevel1", bootstrap.FemaleRouteGraph.GraphName);

            RemanenciaFemaleScavengingBehavior scav = bootstrap.FemaleScavengingBehavior;
            RemanenciaFemaleEvasiveBehavior evasive = bootstrap.FemaleEvasiveBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = bootstrap.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreaturePerceptionSensor sensor = bootstrap.FemalePerceptionSensor;
            Assert.AreSame(bootstrap.FemaleRouteGraph, scav.RouteGraph);
            Assert.AreSame(bootstrap.FemaleRouteGraph, evasive.RouteGraph);

            GameObject fragment = GameObject.Find("Remanencia_Fauna_ScavengedFragment_01");
            GameObject remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(fragment);
            Assert.IsNotNull(remains);

            Transform existingObserver = sensor.ResolvedObserverTarget;
            Transform observerRoot = existingObserver != null ? existingObserver.root : null;
            Vector3 savedObserverPos = observerRoot != null ? observerRoot.position : Vector3.zero;
            Quaternion savedObserverRot = observerRoot != null ? observerRoot.rotation : Quaternion.identity;
            GameObject isolatedCamGo = null;

            try
            {
                if (observerRoot != null)
                {
                    observerRoot.position = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);
                }
                else
                {
                    isolatedCamGo = new GameObject("IsolatedFemaleCollisionTestCam");
                    isolatedCamGo.tag = "MainCamera";
                    var cam = isolatedCamGo.AddComponent<Camera>();
                    cam.enabled = true;
                    isolatedCamGo.transform.position = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);
                    sensor.SetObserverTarget(isolatedCamGo.transform, isolatedCamGo.transform);
                }
                sensor.EvaluateNow();

                RemanenciaCreatureMovementProfile fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
                fastProfile.walkSpeed = 1.9f;
                fastProfile.carrySpeed = 1.6f;
                motor.ConfigureProfile(fastProfile);
                scav.DecisionDelaySeconds = 0.08f;
                scav.ForagingPointPauseSeconds = 0.08f;

                Renderer[] fragmentRenderers = fragment.GetComponentsInChildren<Renderer>(includeInactive: false);
                Assert.GreaterOrEqual(fragmentRenderers.Length, 1, "Carried ScavengedFragment_01 must have at least one active Renderer.");
                MeshFilter[] fragmentMeshFilters = fragment.GetComponentsInChildren<MeshFilter>(includeInactive: false);

                bool sawCarryReturn = false;
                int cargoEnvelopeSampleCount = 0;
                int fp1CargoEnvelopeSampleCount = 0;
                float minDistToF1WhileCarrying = float.MaxValue;
                Vector3 f1Pos = bootstrap.BoundAnchors.FemalePassageF1.position;

                float wDone = 28.0f;
                while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wDone > 0f)
                {
                    AssertZeroFemaleOverlap(motor, scav.CurrentState.ToString());

                    if (scav.CurrentState == RemanenciaFemaleScavengingState.ReturningToDen)
                    {
                        sawCarryReturn = true;
                        Assert.IsTrue(carry.IsCarrying);
                        Assert.IsTrue(motor.IsCarryGaitEnforced);
                        Assert.IsNull(motor.IgnoredCollisionRoot, "Approach collision ignore must be cleared once carrying.");
                        float dF1 = Vector2.Distance(
                            new Vector2(carry.transform.position.x, carry.transform.position.z),
                            new Vector2(f1Pos.x, f1Pos.z));
                        if (dF1 < minDistToF1WhileCarrying) minDistToF1WhileCarrying = dF1;

                        string phase = dF1 <= 0.45f ? "ReturningToDen-FP1" : "ReturningToDen";
                        AssertCarriedFragmentWithinCargoEnvelope(
                            motor,
                            fragmentMeshFilters,
                            phase);
                        cargoEnvelopeSampleCount++;
                        if (dF1 <= 0.45f) fp1CargoEnvelopeSampleCount++;
                    }

                    wDone -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(sawCarryReturn, "Expected ReturningToDen carrying ScavengedFragment_01 through F-P1.");
                Assert.Greater(cargoEnvelopeSampleCount, 0, "Expected live carried-mesh envelope samples during ReturningToDen.");
                Assert.Greater(fp1CargoEnvelopeSampleCount, 0, "Expected live carried-mesh envelope samples while traversing F-P1.");
                Assert.LessOrEqual(minDistToF1WhileCarrying, 0.35f,
                    $"Female must traverse F-P1 cleanly while carrying fragment (minDist={minDistToF1WhileCarrying:F2} m).");
                Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
                Assert.IsTrue(scav.HasCompletedCycle);
                Assert.IsFalse(carry.IsCarrying);
                Assert.IsFalse(motor.IsMoving);
                AssertZeroFemaleOverlap(motor, "stashed-at-den");

                yield return new WaitForSeconds(0.45f);
                float cacheDistXZ = Vector2.Distance(
                    new Vector2(fragment.transform.position.x, fragment.transform.position.z),
                    new Vector2(bootstrap.ProductionDenCachePoint.position.x, bootstrap.ProductionDenCachePoint.position.z));
                Assert.LessOrEqual(cacheDistXZ, scav.CacheDepositTolerance);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ProtectedRemainsExpectedPos), 0.01f);
            }
            finally
            {
                if (observerRoot != null)
                {
                    observerRoot.SetPositionAndRotation(savedObserverPos, savedObserverRot);
                }
                if (isolatedCamGo != null)
                {
                    Object.DestroyImmediate(isolatedCamGo);
                }
            }
        }

        [UnityTest]
        public IEnumerator ProductionFemale_StaticBlockage_PreservesScavengingAndEvasiveStateIntegrity()
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(bootstrap);
            Assert.IsTrue(bootstrap.IsInitialized);

            RemanenciaFemaleScavengingBehavior scav = bootstrap.FemaleScavengingBehavior;
            RemanenciaFemaleEvasiveBehavior evasive = bootstrap.FemaleEvasiveBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = bootstrap.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreaturePerceptionSensor sensor = bootstrap.FemalePerceptionSensor;

            Transform existingObserver = sensor.ResolvedObserverTarget;
            Transform observerRoot = existingObserver != null ? existingObserver.root : null;
            Vector3 savedObserverPos = observerRoot != null ? observerRoot.position : Vector3.zero;
            Quaternion savedObserverRot = observerRoot != null ? observerRoot.rotation : Quaternion.identity;
            GameObject isolatedCamGo = null;
            GameObject tempFp1Blocker = null;
            GameObject tempApproachBlocker = null;

            try
            {
                Vector3 farPos = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);
                if (observerRoot != null)
                {
                    observerRoot.position = farPos;
                }
                else
                {
                    isolatedCamGo = new GameObject("IsolatedFemaleStaticBlockCam");
                    isolatedCamGo.tag = "MainCamera";
                    var cam = isolatedCamGo.AddComponent<Camera>();
                    cam.enabled = true;
                    isolatedCamGo.transform.position = farPos;
                    sensor.SetObserverTarget(isolatedCamGo.transform, isolatedCamGo.transform);
                }
                sensor.EvaluateNow();

                RemanenciaCreatureMovementProfile fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
                fastProfile.walkSpeed = 2.0f;
                fastProfile.runSpeed = 2.6f;
                motor.ConfigureProfile(fastProfile);
                scav.DecisionDelaySeconds = 0.08f;
                scav.ForagingPointPauseSeconds = 0.08f;

                int trackedForagingRequestId = 0;
                bool sawForagingTermination = false;
                RemanenciaMovementTerminationRecord foragingRecord = default;
                bool movingAtForagingTermination = true;

                System.Action<RemanenciaMovementTerminationRecord> onForagingTerminated = record =>
                {
                    if (trackedForagingRequestId > 0 && record.RequestId == trackedForagingRequestId && !sawForagingTermination)
                    {
                        sawForagingTermination = true;
                        foragingRecord = record;
                        movingAtForagingTermination = motor.IsMoving;
                    }
                };

                motor.OnMovementTerminated += onForagingTerminated;
                try
                {
                    // Sub-check A: Wait for autonomous foraging leg toward F-P1 to start, then block F-P1 with a static collider.
                    // The active movement request must terminate with BlockedStatic, preserve its destination, and never count as visited.
                    float wForageStart = 5.0f;
                    while (wForageStart > 0f)
                    {
                        if (scav.CurrentState == RemanenciaFemaleScavengingState.MovingToForagingPoint &&
                            motor.IsMoving &&
                            motor.MovementRequestId > 0)
                        {
                            break;
                        }
                        wForageStart -= Time.deltaTime;
                        yield return null;
                    }

                    Assert.AreEqual(RemanenciaFemaleScavengingState.MovingToForagingPoint, scav.CurrentState,
                        "Female must begin autonomous foraging movement before placing the F-P1 static blocker.");
                    trackedForagingRequestId = motor.MovementRequestId;
                    Assert.Greater(trackedForagingRequestId, 0);
                    Vector3 expectedForagingDest = motor.CurrentDestination;

                    Vector3 f1Pos = bootstrap.BoundAnchors.FemalePassageF1.position;
                    tempFp1Blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tempFp1Blocker.name = "TempTestStaticBlocker_FP1";
                    tempFp1Blocker.transform.position = new Vector3(f1Pos.x, f1Pos.y + 0.50f, f1Pos.z);
                    tempFp1Blocker.transform.localScale = new Vector3(0.30f, 1.00f, 0.90f);
                    Collider fp1BlockerCol = tempFp1Blocker.GetComponent<Collider>();
                    Assert.IsNotNull(fp1BlockerCol);
                    Physics.SyncTransforms();

                    Assert.IsFalse(
                        RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                            scav.RouteGraph,
                            motor.transform.position,
                            expectedForagingDest,
                            RemanenciaCreatureGait.Walk,
                            out RemanenciaRoutePlanResult blockedPlan,
                            requireCarryCompatible: false,
                            collisionValidator: motor),
                        "Test precondition failed: F-P1 static blocker must physically block the planned foraging route.");
                    Assert.AreEqual(RemanenciaRoutePlanFailureReason.PhysicallyBlocked, blockedPlan.FailureReason);

                    float wForage = 8.0f;
                    while (!sawForagingTermination && wForage > 0f)
                    {
                        wForage -= Time.deltaTime;
                        yield return null;
                    }
                    Assert.IsTrue(sawForagingTermination,
                        $"Static F-P1 blocker must emit OnMovementTerminated for foraging request {trackedForagingRequestId}.");
                    Assert.AreEqual(trackedForagingRequestId, foragingRecord.RequestId);
                    Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedStatic, foragingRecord.Outcome,
                        "Static F-P1 blocker must trigger BlockedStatic during foraging.");
                    Assert.AreSame(fp1BlockerCol, foragingRecord.Blocker,
                        "Termination record must identify TempTestStaticBlocker_FP1.");
                    Assert.IsFalse(movingAtForagingTermination,
                        "Motor must be halted when BlockedStatic termination is emitted.");
                    Assert.LessOrEqual(
                        Vector2.Distance(
                            new Vector2(expectedForagingDest.x, expectedForagingDest.z),
                            new Vector2(foragingRecord.RequestedFinalDestination.x, foragingRecord.RequestedFinalDestination.z)),
                        0.05f,
                        "Termination record must preserve the requested foraging destination.");

                    // Allow Female to finish returning to den after remaining cross-F-P1 foraging points are rejected at plan time.
                    float wSettle = 3.0f;
                    while (motor.IsMoving && wSettle > 0f)
                    {
                        wSettle -= Time.deltaTime;
                        yield return null;
                    }
                    Assert.AreEqual(0, scav.ForagingPointsVisitedCount,
                        "Blocked foraging leg must never increment ForagingPointsVisitedCount.");
                    Assert.IsFalse(motor.IsMoving,
                        "Female motor must settle cleanly after returning from a blocked foraging sweep.");
                }
                finally
                {
                    motor.OnMovementTerminated -= onForagingTerminated;
                }

                // Sub-check B: Evasive flee through blocked F-P1 must reject the blocked route at plan time,
                // preserve SupplyStorageDen stage, and never mark LinenHideout or climb complete.
                int evasionTransitionsBefore = evasive.EvasionTransitionsCount;
                Transform activeObserver = observerRoot != null ? observerRoot : isolatedCamGo.transform;
                activeObserver.position = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(-0.60f, 0f, 0f);
                sensor.EvaluateNow();

                float wFlee = 4.0f;
                while (evasive.EvasionTransitionsCount <= evasionTransitionsBefore && wFlee > 0f)
                {
                    wFlee -= Time.deltaTime;
                    yield return null;
                }
                Assert.Greater(evasive.EvasionTransitionsCount, evasionTransitionsBefore,
                    "Observer threat at SupplyStorageDen must trigger an evasion attempt even when F-P1 is blocked.");
                yield return new WaitForSeconds(0.50f);
                Assert.AreEqual(RemanenciaFemaleRefugeStage.SupplyStorageDen, evasive.CurrentRefugeStage,
                    "Blocked F-P1 flee must not advance CurrentRefugeStage to LinenHideout.");
                Assert.IsFalse(evasive.HasAscendedVerticalChase,
                    "Blocked ground flee must never set HasAscendedVerticalChase.");
                Assert.IsFalse(motor.IsMoving,
                    "Rejected blocked flee route must not leave the Female motor moving into F-P1.");

                // Sub-check C: Restore Female to FemaleDenSupplyStorage so WaitingAtDen legitimately transitions into
                // ApproachingRemnant with a PhysX-accepted movement request, then place a static blocker across the
                // active planned route segment and verify BlockedStatic termination, TargetUnavailable, zero pickup,
                // and cleared IgnoredCollisionRoot.
                Object.DestroyImmediate(tempFp1Blocker);
                tempFp1Blocker = null;
                Physics.SyncTransforms();

                activeObserver.position = farPos;
                sensor.EvaluateNow();

                GameObject fragment = GameObject.Find("Remanencia_Fauna_ScavengedFragment_01");
                Assert.IsNotNull(fragment);

                evasive.Deactivate();
                motor.Stop();
                motor.transform.position = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position;
                Physics.SyncTransforms();
                evasive.Initialize(bootstrap.BoundAnchors, sensor);
                scav.ResetScavengingState();
                Assert.IsTrue(scav.Initialize(
                    bootstrap.BoundAnchors,
                    fragment,
                    enableAutonomous: true,
                    cachePoint: bootstrap.ProductionDenCachePoint));

                int trackedApproachRequestId = 0;
                bool sawApproachTermination = false;
                RemanenciaMovementTerminationRecord approachRecord = default;
                bool movingAtApproachTermination = true;

                System.Action<RemanenciaMovementTerminationRecord> onApproachTerminated = record =>
                {
                    if (trackedApproachRequestId > 0 && record.RequestId == trackedApproachRequestId && !sawApproachTermination)
                    {
                        sawApproachTermination = true;
                        approachRecord = record;
                        movingAtApproachTermination = motor.IsMoving;
                    }
                };

                motor.OnMovementTerminated += onApproachTerminated;
                try
                {
                    float wApproachStart = 5.0f;
                    while (wApproachStart > 0f)
                    {
                        if (scav.CurrentState == RemanenciaFemaleScavengingState.ApproachingRemnant &&
                            motor.IsMoving &&
                            motor.MovementRequestId > 0)
                        {
                            Vector3 curStart = motor.transform.position;
                            Vector3 curEnd = motor.ActiveSegmentDestination;
                            float curSegDist = Vector2.Distance(
                                new Vector2(curStart.x, curStart.z),
                                new Vector2(curEnd.x, curEnd.z));
                            if (curSegDist >= 0.75f)
                            {
                                break;
                            }
                        }
                        wApproachStart -= Time.deltaTime;
                        yield return null;
                    }

                    Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState,
                        $"Female must transition from WaitingAtDen into ApproachingRemnant (actual={scav.CurrentState}).");
                    Assert.IsTrue(motor.IsMoving, "ApproachingRemnant must start an active ground movement request.");
                    trackedApproachRequestId = motor.MovementRequestId;
                    Assert.Greater(trackedApproachRequestId, 0);
                    Assert.AreSame(fragment.transform, motor.IgnoredCollisionRoot,
                        "Active ApproachingRemnant must scope IgnoredCollisionRoot to the target fragment.");

                    Vector3 expectedApproachDest = motor.CurrentDestination;
                    Vector3 segStart = motor.transform.position;
                    Vector3 segEnd = motor.ActiveSegmentDestination;
                    Vector3 segDeltaXZ = new Vector3(segEnd.x - segStart.x, 0f, segEnd.z - segStart.z);
                    float segDistXZ = segDeltaXZ.magnitude;
                    Assert.GreaterOrEqual(segDistXZ, 0.75f, "Active approach segment must provide safe clearance ahead of Female.");
                    Vector3 segDirXZ = segDeltaXZ / segDistXZ;

                    const float approachBlockerDepth = 0.16f;
                    float blockerOffset = Mathf.Clamp(segDistXZ * 0.65f, 0.62f, Mathf.Max(0.62f, segDistXZ - 0.14f));
                    Vector3 blockerPos = new Vector3(
                        segStart.x + segDirXZ.x * blockerOffset,
                        segStart.y + 0.50f,
                        segStart.z + segDirXZ.z * blockerOffset);

                    tempApproachBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tempApproachBlocker.name = "TempTestStaticBlocker_ActiveRemnantApproach";
                    tempApproachBlocker.transform.position = blockerPos;
                    tempApproachBlocker.transform.rotation = Quaternion.LookRotation(segDirXZ, Vector3.up);
                    tempApproachBlocker.transform.localScale = new Vector3(1.40f, 1.00f, approachBlockerDepth);
                    Collider approachBlockerCol = tempApproachBlocker.GetComponent<Collider>();
                    Assert.IsNotNull(approachBlockerCol);
                    Physics.SyncTransforms();

                    Assert.IsFalse(
                        motor.HasBlockingOverlapAtPose(segStart, motor.CurrentSnoutDirXZ, out _, out _),
                        "Test precondition failed: approach blocker must not overlap Female at starting pose.");
                    Assert.IsFalse(
                        motor.ValidateGroundSegment(
                            segStart,
                            segEnd,
                            motor.CurrentSnoutDirXZ,
                            0f,
                            includeCargoSphere: false,
                            ignoreDynamicBlockers: true,
                            out RemanenciaGroundTraversalCheckResult approachIntercept),
                        "Test precondition failed: approach blocker must intersect the active planned route segment.");
                    Assert.AreSame(approachBlockerCol, approachIntercept.BlockingCollider,
                        "Test precondition failed: active approach segment must be intercepted by TempTestStaticBlocker_ActiveRemnantApproach.");

                    float wUnavail = 8.0f;
                    while ((!sawApproachTermination || scav.CurrentState != RemanenciaFemaleScavengingState.TargetUnavailable) && wUnavail > 0f)
                    {
                        wUnavail -= Time.deltaTime;
                        yield return null;
                    }

                    Assert.IsTrue(sawApproachTermination,
                        $"Static approach blocker must emit OnMovementTerminated for request {trackedApproachRequestId}.");
                    Assert.AreEqual(trackedApproachRequestId, approachRecord.RequestId);
                    Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedStatic, approachRecord.Outcome,
                        "Active approach request must terminate with BlockedStatic.");
                    Assert.AreSame(approachBlockerCol, approachRecord.Blocker,
                        "Termination record must identify TempTestStaticBlocker_ActiveRemnantApproach.");
                    Assert.IsFalse(movingAtApproachTermination,
                        "Motor must be halted when BlockedStatic termination is emitted.");
                    Assert.LessOrEqual(
                        Vector2.Distance(
                            new Vector2(expectedApproachDest.x, expectedApproachDest.z),
                            new Vector2(approachRecord.RequestedFinalDestination.x, approachRecord.RequestedFinalDestination.z)),
                        0.05f,
                        "Termination record must preserve the originally requested approach destination.");

                    Assert.AreEqual(RemanenciaFemaleScavengingState.TargetUnavailable, scav.CurrentState,
                        "Blocked approach outside pickup range must enter TargetUnavailable rather than StartingPickup.");
                    Assert.AreEqual(0, carry.PickupAttachCount);
                    Assert.IsNull(motor.IgnoredCollisionRoot,
                        "ApproachingRemnant collision ignore root must auto-clear on leaving ApproachingRemnant.");
                    Assert.IsFalse(motor.IsMoving,
                        "TargetUnavailable must leave the Female motor halted.");
                }
                finally
                {
                    motor.OnMovementTerminated -= onApproachTerminated;
                }
            }
            finally
            {
                if (tempFp1Blocker != null) Object.DestroyImmediate(tempFp1Blocker);
                if (tempApproachBlocker != null) Object.DestroyImmediate(tempApproachBlocker);
                Physics.SyncTransforms();
                if (observerRoot != null)
                {
                    observerRoot.SetPositionAndRotation(savedObserverPos, savedObserverRot);
                }
                if (isolatedCamGo != null)
                {
                    Object.DestroyImmediate(isolatedCamGo);
                }
            }
        }

        [UnityTest]
        public IEnumerator ProductionFemale_DynamicBlockerAtFP1_WaitsThenResumesCarryReturn_AndDepositsCleanly()
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(bootstrap);
            Assert.IsTrue(bootstrap.IsInitialized);

            RemanenciaFemaleScavengingBehavior scav = bootstrap.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = bootstrap.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();
            RemanenciaCreaturePerceptionSensor sensor = bootstrap.FemalePerceptionSensor;

            Transform existingObserver = sensor.ResolvedObserverTarget;
            Transform observerRoot = existingObserver != null ? existingObserver.root : null;
            Vector3 savedObserverPos = observerRoot != null ? observerRoot.position : Vector3.zero;
            Quaternion savedObserverRot = observerRoot != null ? observerRoot.rotation : Quaternion.identity;
            GameObject isolatedCamGo = null;
            GameObject tempDynamicBlocker = null;

            try
            {
                Vector3 farPos = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);
                if (observerRoot != null)
                {
                    observerRoot.position = farPos;
                }
                else
                {
                    isolatedCamGo = new GameObject("IsolatedFemaleDynamicBlockCam");
                    isolatedCamGo.tag = "MainCamera";
                    var cam = isolatedCamGo.AddComponent<Camera>();
                    cam.enabled = true;
                    isolatedCamGo.transform.position = farPos;
                    sensor.SetObserverTarget(isolatedCamGo.transform, isolatedCamGo.transform);
                }
                sensor.EvaluateNow();

                RemanenciaCreatureMovementProfile fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
                fastProfile.walkSpeed = 1.9f;
                fastProfile.carrySpeed = 1.6f;
                fastProfile.dynamicBlockGraceSeconds = 2.5f;
                motor.ConfigureProfile(fastProfile);
                scav.DecisionDelaySeconds = 0.08f;
                scav.ForagingPointPauseSeconds = 0.08f;

                // Wait until Female picks up ScavengedFragment_01 and enters ReturningToDen.
                float wCarry = 20.0f;
                while (scav.CurrentState != RemanenciaFemaleScavengingState.ReturningToDen && wCarry > 0f)
                {
                    wCarry -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaFemaleScavengingState.ReturningToDen, scav.CurrentState);
                Assert.IsTrue(carry.IsCarrying);

                // Spawn a temporary dynamic CharacterController blocker on the east side of F-P1.
                Vector3 f1Pos = bootstrap.BoundAnchors.FemalePassageF1.position;
                tempDynamicBlocker = new GameObject("TempDynamicBlocker_FP1");
                tempDynamicBlocker.transform.position = new Vector3(f1Pos.x + 0.35f, f1Pos.y + 0.80f, f1Pos.z);
                CharacterController cc = tempDynamicBlocker.AddComponent<CharacterController>();
                cc.radius = 0.28f;
                cc.height = 1.60f;

                Physics.SyncTransforms();
                float wWait = 8.0f;
                while (!motor.IsWaitingForDynamicBlocker && wWait > 0f)
                {
                    AssertZeroFemaleOverlap(motor, "carry-return-approach-dynamic-blocker");
                    wWait -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(motor.IsWaitingForDynamicBlocker,
                    $"Female carrying fragment must wait for the FP1 dynamic body blocker (state={scav.CurrentState}, outcome={motor.MovementOutcome}, moving={motor.IsMoving}, remaining={motor.RemainingWaypoints}, lastBlocker={(motor.LastBlockingCollider != null ? motor.LastBlockingCollider.name : "<null>")}).");
                Assert.AreEqual(RemanenciaLocomotionOutcome.WaitingForDynamicBlocker, motor.MovementOutcome);
                Assert.IsTrue(motor.IsMoving);
                Assert.IsTrue(RemanenciaCreatureLocomotionMotor.IsDynamicBlocker(motor.LastBlockingCollider));
                Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState,
                    "A carried Female waiting for a dynamic blocker must use the carry-safe stationary locomotion state.");
                Assert.AreEqual(RemanenciaCreatureAnimationDriver.CarryLoopHash,
                    anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex).shortNameHash,
                    "A dynamic-blocker wait must not fall back to the lateral-scanning IdleAlert animation.");
                Assert.AreEqual(0f, anim.speed, 1e-5f,
                    "The carry-safe stationary pose must remain paused while waiting for a dynamic blocker.");

                // Clear dynamic blocker before timeout -> Female resumes through F-P1 and deposits cleanly at den.
                Object.DestroyImmediate(tempDynamicBlocker);
                tempDynamicBlocker = null;

                float wStash = 15.0f;
                while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wStash > 0f)
                {
                    AssertZeroFemaleOverlap(motor, "carry-return-resumed");
                    wStash -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
                Assert.IsTrue(scav.HasCompletedCycle);
                Assert.IsFalse(carry.IsCarrying);
            }
            finally
            {
                if (tempDynamicBlocker != null) Object.DestroyImmediate(tempDynamicBlocker);
                if (observerRoot != null)
                {
                    observerRoot.SetPositionAndRotation(savedObserverPos, savedObserverRot);
                }
                if (isolatedCamGo != null)
                {
                    Object.DestroyImmediate(isolatedCamGo);
                }
            }
        }

        [UnityTest]
        public IEnumerator ProductionFemale_StaticBlockageDuringCacheApproach_EntersDepositTimedOut_WithoutPrematureRelease()
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(bootstrap);
            Assert.IsTrue(bootstrap.IsInitialized);

            RemanenciaFemaleScavengingBehavior scav = bootstrap.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = bootstrap.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreaturePerceptionSensor sensor = bootstrap.FemalePerceptionSensor;

            GameObject fragment = GameObject.Find("Remanencia_Fauna_ScavengedFragment_01");
            Assert.IsNotNull(fragment);
            RemanenciaScavengingTarget fragMarker = fragment.GetComponent<RemanenciaScavengingTarget>();
            Assert.IsNotNull(fragMarker);

            Transform existingObserver = sensor.ResolvedObserverTarget;
            Transform observerRoot = existingObserver != null ? existingObserver.root : null;
            Vector3 savedObserverPos = observerRoot != null ? observerRoot.position : Vector3.zero;
            Quaternion savedObserverRot = observerRoot != null ? observerRoot.rotation : Quaternion.identity;
            GameObject isolatedCamGo = null;
            GameObject tempCacheBlocker = null;

            try
            {
                Vector3 farPos = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);
                if (observerRoot != null)
                {
                    observerRoot.position = farPos;
                }
                else
                {
                    isolatedCamGo = new GameObject("IsolatedFemaleCacheBlockCam");
                    isolatedCamGo.tag = "MainCamera";
                    var cam = isolatedCamGo.AddComponent<Camera>();
                    cam.enabled = true;
                    isolatedCamGo.transform.position = farPos;
                    sensor.SetObserverTarget(isolatedCamGo.transform, isolatedCamGo.transform);
                }
                sensor.EvaluateNow();

                RemanenciaCreatureMovementProfile fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
                fastProfile.walkSpeed = 1.9f;
                fastProfile.carrySpeed = 0.90f;
                motor.ConfigureProfile(fastProfile);
                scav.DecisionDelaySeconds = 0.08f;
                scav.ForagingPointPauseSeconds = 0.08f;

                int trackedCacheRequestId = 0;
                bool sawCacheTermination = false;
                RemanenciaMovementTerminationRecord cacheRecord = default;
                bool movingAtCacheTermination = true;

                System.Action<RemanenciaMovementTerminationRecord> onCacheTerminated = record =>
                {
                    if (trackedCacheRequestId > 0 && record.RequestId == trackedCacheRequestId && !sawCacheTermination)
                    {
                        sawCacheTermination = true;
                        cacheRecord = record;
                        movingAtCacheTermination = motor.IsMoving;
                    }
                };

                motor.OnMovementTerminated += onCacheTerminated;
                try
                {
                    // Step 1: Allow Female to pick up ScavengedFragment_01, complete the clear return-to-den route
                    // without interference, and establish an active ApproachingCache movement request.
                    float wCarry = 20.0f;
                    while (scav.CurrentState != RemanenciaFemaleScavengingState.ReturningToDen && wCarry > 0f)
                    {
                        wCarry -= Time.deltaTime;
                        yield return null;
                    }
                    Assert.AreEqual(RemanenciaFemaleScavengingState.ReturningToDen, scav.CurrentState);
                    Assert.IsTrue(carry.IsCarrying);

                    int dropDetachCountBefore = carry.DropDetachCount;
                    float wApproachCache = 20.0f;
                    while (wApproachCache > 0f)
                    {
                        if (scav.CurrentState == RemanenciaFemaleScavengingState.ApproachingCache &&
                            motor.IsMoving &&
                            motor.MovementRequestId > 0)
                        {
                            break;
                        }
                        wApproachCache -= Time.deltaTime;
                        yield return null;
                    }

                    Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingCache, scav.CurrentState,
                        $"Female must complete ReturningToDen and enter ApproachingCache before placing the cache blocker (actual={scav.CurrentState}).");
                    Assert.IsTrue(motor.IsMoving, "ApproachingCache must establish an active ground movement request.");
                    trackedCacheRequestId = motor.MovementRequestId;
                    Assert.Greater(trackedCacheRequestId, 0);

                    Vector3 expectedCacheDest = motor.CurrentDestination;
                    Vector3 segStart = motor.transform.position;
                    Vector3 segEnd = motor.ActiveSegmentDestination;
                    Vector3 segDeltaXZ = new Vector3(segEnd.x - segStart.x, 0f, segEnd.z - segStart.z);
                    float segDistXZ = segDeltaXZ.magnitude;
                    Assert.Greater(segDistXZ, 0.20f,
                        $"Active cache-approach segment must still have runway ahead of Female (segDistXZ={segDistXZ:F3}m).");
                    Vector3 segDirXZ = segDeltaXZ / segDistXZ;

                    // Step 2: Place a static blocker across the active cache-approach segment, just
                    // beyond the Female's body-capsule front reach so it does not overlap her start pose.
                    float bodyFrontReach = motor.Profile.capsuleFrontPoleOffset + motor.Profile.capsuleRadius;
                    const float cacheBlockerDepth = 0.14f;
                    float blockerOffset = bodyFrontReach + 0.14f + (cacheBlockerDepth * 0.5f);
                    Vector3 blockerPos = new Vector3(
                        segStart.x + segDirXZ.x * blockerOffset,
                        segStart.y + 0.50f,
                        segStart.z + segDirXZ.z * blockerOffset);

                    tempCacheBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tempCacheBlocker.name = "TempTestStaticBlocker_DenCacheApproach";
                    tempCacheBlocker.transform.position = blockerPos;
                    tempCacheBlocker.transform.rotation = Quaternion.LookRotation(segDirXZ, Vector3.up);
                    tempCacheBlocker.transform.localScale = new Vector3(1.20f, 1.00f, cacheBlockerDepth);
                    Collider cacheBlockerCol = tempCacheBlocker.GetComponent<Collider>();
                    Assert.IsNotNull(cacheBlockerCol);
                    Physics.SyncTransforms();

                    Assert.IsFalse(
                        motor.HasBlockingOverlapAtPose(segStart, motor.CurrentSnoutDirXZ, out _, out _),
                        "Test precondition failed: cache blocker must not overlap Female's body capsule at starting pose.");
                    Assert.IsFalse(
                        motor.ValidateGroundSegment(
                            segStart,
                            segEnd,
                            motor.CurrentSnoutDirXZ,
                            0f,
                            includeCargoSphere: true,
                            ignoreDynamicBlockers: true,
                            out RemanenciaGroundTraversalCheckResult cacheIntercept),
                        "Test precondition failed: cache blocker must intersect the active body-capsule cache-approach segment.");
                    Assert.AreSame(cacheBlockerCol, cacheIntercept.BlockingCollider,
                        "Test precondition failed: active cache-approach segment must be intercepted by TempTestStaticBlocker_DenCacheApproach.");

                    float wDepositFail = 16.0f;
                    while ((!sawCacheTermination || scav.CurrentState != RemanenciaFemaleScavengingState.DepositTimedOut) && wDepositFail > 0f)
                    {
                        wDepositFail -= Time.deltaTime;
                        yield return null;
                    }

                    Assert.IsTrue(sawCacheTermination,
                        $"Cache-approach blocker must emit OnMovementTerminated for request {trackedCacheRequestId}.");
                    Assert.AreEqual(trackedCacheRequestId, cacheRecord.RequestId);
                    Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedStatic, cacheRecord.Outcome,
                        "Active cache-approach request must terminate with BlockedStatic.");
                    Assert.AreSame(cacheBlockerCol, cacheRecord.Blocker,
                        "Termination record must identify TempTestStaticBlocker_DenCacheApproach.");
                    Assert.IsFalse(movingAtCacheTermination,
                        "Motor must be halted when cache-approach BlockedStatic termination is emitted.");
                    Assert.LessOrEqual(
                        Vector2.Distance(
                            new Vector2(expectedCacheDest.x, expectedCacheDest.z),
                            new Vector2(cacheRecord.RequestedFinalDestination.x, cacheRecord.RequestedFinalDestination.z)),
                        0.05f,
                        "Termination record must preserve the requested cache-approach destination.");

                    Assert.AreEqual(RemanenciaFemaleScavengingState.DepositTimedOut, scav.CurrentState,
                        $"Static blockage on cache approach must enter DepositTimedOut (actual={scav.CurrentState}, outcome={motor.MovementOutcome}).");
                    Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedStatic, motor.MovementOutcome,
                        "Motor must preserve BlockedStatic outcome when cache approach is blocked.");
                    Assert.IsTrue(motor.IsBlocked);
                    Assert.IsFalse(motor.HasReachedDestination, "Motor must not falsely report ReachedDestination when blocked before cache stance.");
                    Assert.IsFalse(motor.IsMoving);
                    Assert.AreEqual(dropDetachCountBefore, carry.DropDetachCount, "ReleaseRemnant() must not be called prematurely when cache approach is blocked.");
                    Assert.IsTrue(carry.IsCarrying, "Female must remain carrying the fragment after blocked cache approach.");
                    Assert.AreSame(fragment, carry.CarriedRemnant);
                    Assert.IsFalse(scav.HasCompletedCycle);
                    Assert.IsFalse(fragMarker.IsDeposited);
                }
                finally
                {
                    motor.OnMovementTerminated -= onCacheTerminated;
                }
            }
            finally
            {
                if (tempCacheBlocker != null) Object.DestroyImmediate(tempCacheBlocker);
                Physics.SyncTransforms();
                if (observerRoot != null)
                {
                    observerRoot.SetPositionAndRotation(savedObserverPos, savedObserverRot);
                }
                if (isolatedCamGo != null)
                {
                    Object.DestroyImmediate(isolatedCamGo);
                }
            }
        }

        [UnityTest]
        public IEnumerator ProductionFemale_AscendingChaseBlockedAfterVerticalClimb_BeforeRoom201_KeepsStateConsistent()
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(bootstrap);
            Assert.IsTrue(bootstrap.IsInitialized);

            RemanenciaFemaleEvasiveBehavior evasive = bootstrap.FemaleEvasiveBehavior;
            RemanenciaFemaleScavengingBehavior scav = bootstrap.FemaleScavengingBehavior;
            RemanenciaCreatureLocomotionMotor motor = evasive.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreaturePerceptionSensor sensor = bootstrap.FemalePerceptionSensor;
            RemanenciaCreatureHabitatAnchors anchors = bootstrap.BoundAnchors;

            Transform existingObserver = sensor.ResolvedObserverTarget;
            Transform observerRoot = existingObserver != null ? existingObserver.root : null;
            Vector3 savedObserverPos = observerRoot != null ? observerRoot.position : Vector3.zero;
            Quaternion savedObserverRot = observerRoot != null ? observerRoot.rotation : Quaternion.identity;
            GameObject isolatedCamGo = null;
            GameObject tempUpperBlocker = null;

            try
            {
                Transform activeObserver = observerRoot;
                if (activeObserver == null)
                {
                    isolatedCamGo = new GameObject("IsolatedFemaleClimbBlockCam");
                    isolatedCamGo.tag = "MainCamera";
                    var cam = isolatedCamGo.AddComponent<Camera>();
                    cam.enabled = true;
                    sensor.SetObserverTarget(isolatedCamGo.transform, isolatedCamGo.transform);
                    activeObserver = isolatedCamGo.transform;
                }

                scav.SetAutonomousEnabled(false);

                RemanenciaCreatureMovementProfile fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
                fastProfile.runSpeed = 2.6f;
                fastProfile.climbSpeed = 2.4f;
                motor.ConfigureProfile(fastProfile);

                // Step 1: Threaten Supply Storage so Female flees cleanly through F-P1 to Stage 1 (LinenHideout).
                activeObserver.position = anchors.FemaleDenSupplyStorage.position + new Vector3(-0.65f, 0f, 0f);
                sensor.EvaluateNow();

                float wLinen = 8.0f;
                while ((evasive.CurrentRefugeStage != RemanenciaFemaleRefugeStage.LinenHideout ||
                        evasive.CurrentState != RemanenciaFemaleBehaviorState.Concealed) && wLinen > 0f)
                {
                    wLinen -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaFemaleRefugeStage.LinenHideout, evasive.CurrentRefugeStage);
                Assert.IsFalse(evasive.HasAscendedVerticalChase);

                // Step 2: Place a static BoxCollider wall on the upper floor between ChaseTop and Room201,
                // clear of ChaseTop so the vertical F-R1 climb finishes and the Room201 ground leg blocks.
                Vector3 chaseTop = anchors.FemaleChaseTopPosition;
                Vector3 room201 = anchors.FemaleHideoutRoom201.position;
                Vector3 upperDir = new Vector3(room201.x - chaseTop.x, 0f, room201.z - chaseTop.z).normalized;
                Vector3 upperMid = Vector3.Lerp(chaseTop, room201, 0.55f);
                tempUpperBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tempUpperBlocker.name = "TempTestStaticBlocker_UpperChaseToRoom201";
                tempUpperBlocker.transform.position = new Vector3(upperMid.x, chaseTop.y + 0.50f, upperMid.z);
                tempUpperBlocker.transform.rotation = Quaternion.LookRotation(upperDir, Vector3.up);
                tempUpperBlocker.transform.localScale = new Vector3(2.40f, 1.00f, 0.20f);

                // Step 3: Threaten Linen so Female enters AscendingChase, climbs F-R1, and blocks before Room201.
                activeObserver.position = anchors.FemaleHideoutLinen.position + new Vector3(0.55f, 0f, -0.55f);
                sensor.EvaluateNow();

                bool sawAscendingChase = false;
                float wClimb = 10.0f;
                while (wClimb > 0f)
                {
                    if (evasive.CurrentState == RemanenciaFemaleBehaviorState.AscendingChase)
                    {
                        sawAscendingChase = true;
                    }
                    else if (sawAscendingChase && !motor.IsMoving)
                    {
                        break;
                    }
                    wClimb -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(sawAscendingChase, "Female must enter AscendingChase when threatened at LinenHideout.");
                Assert.GreaterOrEqual(motor.transform.position.y, chaseTop.y - 0.30f,
                    "Vertical climb through F-R1 must reach upper floor elevation before the Room201 ground segment blocks.");
                Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedStatic, motor.MovementOutcome,
                    "Upper Room201 ground segment must halt with BlockedStatic on the temporary upper wall.");
                Assert.IsTrue(motor.IsBlocked);
                Assert.IsFalse(motor.HasReachedDestination);
                Assert.AreEqual(RemanenciaFemaleRefugeStage.LinenHideout, evasive.CurrentRefugeStage,
                    "Blocked upper ground leg must not advance CurrentRefugeStage to Room201Upper.");
                Assert.IsFalse(evasive.HasAscendedVerticalChase,
                    "HasAscendedVerticalChase must remain false when AscendingChase is blocked before completing Room201 arrival.");
                Assert.AreEqual(RemanenciaFemaleBehaviorState.Concealed, evasive.CurrentState);
            }
            finally
            {
                if (tempUpperBlocker != null) Object.DestroyImmediate(tempUpperBlocker);
                if (observerRoot != null)
                {
                    observerRoot.SetPositionAndRotation(savedObserverPos, savedObserverRot);
                }
                if (isolatedCamGo != null)
                {
                    Object.DestroyImmediate(isolatedCamGo);
                }
            }
        }

        [UnityTest]
        public IEnumerator ProductionFemale_UnmodifiedBaselinePrefab_MigratesToFemaleCollisionProfileOnInit_WithoutConfigureProfile()
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(bootstrap, "Missing RemanenciaProductionFemaleBootstrap in BackroomsLevel1Scene.");
            Assert.IsTrue(bootstrap.IsInitialized, "Production Female bootstrap must initialize on scene load.");
            Assert.IsNotNull(bootstrap.FemaleCreatureInstance, "Missing production Female instance.");

            RemanenciaCreatureLocomotionMotor motor = bootstrap.FemaleCreatureInstance.GetComponent<RemanenciaCreatureLocomotionMotor>();
            Assert.IsNotNull(motor, "Production Female prefab missing RemanenciaCreatureLocomotionMotor.");
            Assert.IsNotNull(motor.Profile, "Production Female motor profile must be initialized.");

            // Inspect the live profile migrated directly from the unchanged baseline Remanencia_FemaleCreature.prefab
            // WITHOUT calling ConfigureProfile() or CreateFemaleDefault().
            RemanenciaCreatureMovementProfile profile = motor.Profile;
            Assert.AreEqual(RemanenciaCreatureMovementProfile.CurrentCollisionProfileVersion, profile.collisionProfileVersion,
                "Legacy Female prefab profile must migrate to CurrentCollisionProfileVersion on Awake/initialization.");
            Assert.IsTrue(profile.enableCollisionAvoidance);
            Assert.AreEqual(0.150f, profile.capsuleRadius, 1e-4f,
                "Baseline Female prefab must receive Female capsule radius (0.150 m), not Male default (0.165 m).");
            Assert.AreEqual(0.165f, profile.capsuleCenterY, 1e-4f);
            Assert.AreEqual(0.215f, profile.capsuleFrontPoleOffset, 1e-4f);
            Assert.AreEqual(0.220f, profile.capsuleRearPoleOffset, 1e-4f);
            Assert.AreEqual(0.735f, profile.TotalCapsuleLength, 1e-4f);
            Assert.AreEqual(0.015f, profile.collisionSkinWidth, 1e-4f);
            Assert.IsTrue(profile.useCargoCollisionSphereWhenCarrying,
                "Preserve the legacy serialized cargo-envelope compatibility flag; it no longer controls ground navigation.");
            Assert.AreEqual(0.180f, profile.carryCargoRadius, 1e-4f);
            Assert.AreEqual(-0.090f, profile.carryCargoLocalOffset.x, 1e-4f);
            Assert.AreEqual(0.261f, profile.carryCargoLocalOffset.y, 1e-4f);
            Assert.AreEqual(-0.309f, profile.carryCargoLocalOffset.z, 1e-4f);
            Assert.AreEqual(20f, profile.defaultTranslationHeadingToleranceDeg, 1e-4f);
            Assert.AreEqual(2.0f, profile.rotationSweepStepDeg, 1e-4f);
            Assert.AreEqual(3.0f, profile.dynamicBlockGraceSeconds, 1e-4f);
            Assert.AreEqual(Physics.DefaultRaycastLayers, profile.collisionMask.value);

            // Verify all existing serialized Female prefab movement speeds remain intact.
            Assert.AreEqual(0.48f, profile.walkSpeed, 1e-4f);
            Assert.AreEqual(0.24f, profile.creepSpeed, 1e-4f);
            Assert.AreEqual(1.42f, profile.runSpeed, 1e-4f);
            Assert.AreEqual(0.36f, profile.carrySpeed, 1e-4f);
            Assert.AreEqual(0.40f, profile.climbSpeed, 1e-4f);
            Assert.AreEqual(0.28f, profile.carryClimbSpeed, 1e-4f);
            Assert.AreEqual(270f, profile.rotationSpeedDeg, 1e-4f);
            Assert.AreEqual(0.06f, profile.arrivalTolerance, 1e-4f);
        }

        private static void AssertZeroFemaleOverlap(RemanenciaCreatureLocomotionMotor motor, string phase)
        {
            Vector3 snoutDir = -motor.transform.forward;
            snoutDir.y = 0f;
            if (snoutDir.sqrMagnitude < 1e-6f) snoutDir = Vector3.back;
            bool overlaps = motor.HasBlockingOverlapAtPose(motor.transform.position, snoutDir.normalized, out Collider col, out Vector3 pt);
            if (overlaps && col != null && col.name == "Remanencia_Fauna_ScavengedFragment_01")
            {
                return;
            }
            Assert.IsFalse(overlaps,
                $"Female body capsule overlapped '{(col != null ? col.name : "unknown")}' at {pt} during {phase} (pos={motor.transform.position}, carrying={motor.IsCarryGaitEnforced}).");
        }

        private static void AssertCarriedFragmentWithinCargoEnvelope(
            RemanenciaCreatureLocomotionMotor motor,
            MeshFilter[] fragmentMeshFilters,
            string phase)
        {
            Vector3 snoutDir = -motor.transform.forward;
            snoutDir.y = 0f;
            if (snoutDir.sqrMagnitude < 1e-6f) snoutDir = Vector3.back;
            snoutDir.Normalize();

            RemanenciaCreatureMovementProfile profile = motor.Profile;
            Vector3 cargoCenter = RemanenciaCreatureLocomotionMotor.ComputeCargoSphereWorld(
                motor.transform.position,
                snoutDir,
                profile);
            Vector3 cargoCenterRootLocal = motor.transform.InverseTransformPoint(cargoCenter);

            int readableVertexCount = 0;
            float maxVertexDistance = 0f;
            Vector3 vertexMin = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 vertexMax = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            for (int meshIndex = 0; meshIndex < fragmentMeshFilters.Length; meshIndex++)
            {
                MeshFilter meshFilter = fragmentMeshFilters[meshIndex];
                if (meshFilter == null || meshFilter.sharedMesh == null || !meshFilter.sharedMesh.isReadable) continue;

                Vector3[] vertices = meshFilter.sharedMesh.vertices;
                for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
                {
                    Vector3 worldVertex = meshFilter.transform.TransformPoint(vertices[vertexIndex]);
                    Vector3 rootLocalVertex = motor.transform.InverseTransformPoint(worldVertex);
                    vertexMin = Vector3.Min(vertexMin, rootLocalVertex);
                    vertexMax = Vector3.Max(vertexMax, rootLocalVertex);
                    maxVertexDistance = Mathf.Max(maxVertexDistance, Vector3.Distance(worldVertex, cargoCenter));
                    readableVertexCount++;
                }
            }

            TestContext.WriteLine(
                $"Carried mesh envelope ({phase}): root={motor.transform.position:F6}; yaw={motor.transform.rotation.eulerAngles.y:F3}; cargoCenterRootLocal={cargoCenterRootLocal:F6}; radius={profile.carryCargoRadius:F6}m; vertexCount={readableVertexCount}; rootLocalMin={vertexMin:F6}; rootLocalMax={vertexMax:F6}; maxVertexDistance={maxVertexDistance:F6}m.");

            Assert.Greater(readableVertexCount, 0,
                "Production carried fragment must expose readable mesh vertices for cargo-envelope containment validation.");
            Assert.LessOrEqual(maxVertexDistance, profile.carryCargoRadius + 0.001f,
                $"Animated carried fragment vertex exceeded the calibrated cargo envelope during {phase} ({maxVertexDistance:F4} m > {profile.carryCargoRadius + 0.001f:F4} m).");
        }
    }
}
#endif
