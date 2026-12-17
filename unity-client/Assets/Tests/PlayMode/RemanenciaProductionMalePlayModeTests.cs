#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using System.Text.RegularExpressions;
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
        private const string ScavengedFragmentName = "Remanencia_Fauna_ScavengedFragment_01";
        private const string ProtectedRemainsName = "Hotel_Evidence_RiemannRemains";
        private static readonly Vector3 ProtectedRemainsExpectedPos = new Vector3(-10.10f, -50.00f, 22.10f);
        private static readonly Vector3 FarSafeObserverPos = new Vector3(-25.0f, -50.0f, -15.0f);
        private static readonly Vector3 UnfinishedBayInsideTerritoryPlayerPos = new Vector3(-22.50f, -50.0f, 19.20f);
        private static readonly Vector3 ServiceSpineOutsideTerritoryPlayerPos = new Vector3(-20.50f, -50.0f, 23.20f);

        private sealed class ProductionTestContext
        {
            public RemanenciaProductionMaleBootstrap MaleBootstrap;
            public RemanenciaProductionFemaleBootstrap FemaleBootstrap;
            public RemanenciaMaleTerritorialBehavior MaleBehavior;
            public RemanenciaCreatureLocomotionMotor MaleMotor;
            public RemanenciaCreatureAnimationDriver MaleDriver;
            public RemanenciaCreaturePerceptionSensor MaleSensor;
            public RemanenciaFemaleEvasiveBehavior FemaleBehavior;
            public RemanenciaFemaleScavengingBehavior FemaleScavenging;
            public RemanenciaFemaleRemnantCarryBehavior FemaleCarry;
            public RemanenciaCreatureLocomotionMotor FemaleMotor;
            public RemanenciaCreatureAnimationDriver FemaleDriver;
            public RemanenciaCreaturePerceptionSensor FemaleSensor;
            public Transform ObserverRoot;
            public Vector3 SavedObserverPos;
            public Quaternion SavedObserverRot;
        }

        private static IEnumerator LoadProductionComposition(ProductionTestContext ctx)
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

            ctx.MaleBootstrap = maleBootstraps[0];
            ctx.FemaleBootstrap = femaleBootstraps[0];
            Assert.IsTrue(ctx.MaleBootstrap.IsInitialized, "Male bootstrap did not initialize on Start().");
            Assert.IsTrue(ctx.FemaleBootstrap.IsInitialized, "Female bootstrap did not initialize on Start().");

            ctx.MaleBehavior = ctx.MaleBootstrap.MaleTerritorialBehavior;
            ctx.MaleMotor = ctx.MaleBootstrap.MaleLocomotionMotor;
            ctx.MaleDriver = ctx.MaleBootstrap.MaleAnimationDriver;
            ctx.MaleSensor = ctx.MaleBootstrap.MalePerceptionSensor;

            ctx.FemaleBehavior = ctx.FemaleBootstrap.FemaleEvasiveBehavior;
            ctx.FemaleScavenging = ctx.FemaleBootstrap.FemaleScavengingBehavior;
            ctx.FemaleCarry = ctx.FemaleBootstrap.FemaleCarryBehavior;
            ctx.FemaleMotor = ctx.FemaleBehavior.GetComponent<RemanenciaCreatureLocomotionMotor>();
            ctx.FemaleDriver = ctx.FemaleBehavior.GetComponent<RemanenciaCreatureAnimationDriver>();
            ctx.FemaleSensor = ctx.FemaleBootstrap.FemalePerceptionSensor;

            Assert.IsNotNull(ctx.MaleSensor.ResolvedObserverTarget, "Male sensor failed to resolve real production observer.");
            Assert.IsNotNull(ctx.FemaleSensor.ResolvedObserverTarget, "Female sensor failed to resolve real production observer.");

            ctx.ObserverRoot = ctx.MaleSensor.ResolvedObserverTarget.root;
            ctx.SavedObserverPos = ctx.ObserverRoot.position;
            ctx.SavedObserverRot = ctx.ObserverRoot.rotation;
        }

        private static void TeleportObserver(Transform observerRoot, Vector3 position, Quaternion? rotation = null)
        {
            var cc = observerRoot.GetComponent<CharacterController>();
            bool wasEnabled = cc != null && cc.enabled;
            if (wasEnabled) cc.enabled = false;
            observerRoot.SetPositionAndRotation(position, rotation ?? observerRoot.rotation);
            if (wasEnabled) cc.enabled = true;
        }

        private static bool IsWithinBoundsWithTolerance(Bounds bounds, Vector3 point, float tolerance)
        {
            Bounds expanded = bounds;
            expanded.Expand(tolerance * 2f);
            return expanded.Contains(point);
        }

        private static float DistanceXZ(Vector3 a, Vector3 b)
        {
            return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        }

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

        [UnityTest]
        public IEnumerator ProductionMale_CautiousPatrolAndRetreat_RemainsNonConfrontational()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                Assert.IsFalse(ctx.MaleBehavior.IsTerritorialModeEnabled, "Production Male must begin in cautious phase.");
                Vector3 denPos = ctx.MaleBootstrap.BoundAnchors.MaleDenUnfinishedBay.position;
                Assert.LessOrEqual(DistanceXZ(ctx.MaleBehavior.transform.position, denPos), 0.25f,
                    "Production Male must start at MaleDen_UnfinishedBay.");

                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                // Wait bounded for DenResting -> Patrol with Creep gait
                float waitPatrol = 3.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.Patrol && waitPatrol > 0f)
                {
                    Assert.AreNotEqual(RemanenciaMaleBehaviorState.TerritorialConfront, ctx.MaleBehavior.CurrentState);
                    waitPatrol -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, ctx.MaleBehavior.CurrentState,
                    "Cautious Male should transition DenResting -> Patrol.");
                Assert.IsTrue(ctx.MaleMotor.IsMoving);
                Assert.AreEqual(RemanenciaCreatureGait.Creep, ctx.MaleMotor.CurrentGait,
                    "Cautious Patrol should use Creep gait.");
                Assert.AreEqual(0, ctx.MaleBehavior.ConfrontCount);

                // Approach inside close proximity in Unfinished Bay with real FirstPersonPlayer
                Vector3 malePos = ctx.MaleBehavior.transform.position;
                Vector3 closePlayerPos = new Vector3(
                    Mathf.Clamp(malePos.x + 1.2f, -25.8f, -22.5f),
                    -50.0f,
                    Mathf.Clamp(malePos.z, 14.0f, 19.5f));
                TeleportObserver(ctx.ObserverRoot, closePlayerPos);
                ctx.MaleSensor.EvaluateNow();

                float waitRetreat = 3.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && waitRetreat > 0f)
                {
                    Assert.AreNotEqual(RemanenciaMaleBehaviorState.TerritorialConfront, ctx.MaleBehavior.CurrentState);
                    Assert.AreEqual(0, ctx.MaleBehavior.ConfrontCount);
                    waitRetreat -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, ctx.MaleBehavior.CurrentState,
                    "Close real player approach in cautious phase must trigger Alert -> CautiousRetreat.");
                Assert.GreaterOrEqual(ctx.MaleBehavior.StartleCount, 1);
                Assert.AreEqual(0, ctx.MaleBehavior.ConfrontCount);

                // Withdraw threat so Male settles back toward den cleanly
                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                float waitRecovery = 8.0f;
                while ((ctx.MaleBehavior.CurrentState == RemanenciaMaleBehaviorState.CautiousRetreat ||
                        ctx.MaleBehavior.CurrentState == RemanenciaMaleBehaviorState.Alert) &&
                       waitRecovery > 0f)
                {
                    Assert.AreNotEqual(RemanenciaMaleBehaviorState.TerritorialConfront, ctx.MaleBehavior.CurrentState);
                    Assert.AreEqual(0, ctx.MaleBehavior.ConfrontCount);
                    waitRecovery -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(
                    ctx.MaleBehavior.CurrentState == RemanenciaMaleBehaviorState.DenResting ||
                    ctx.MaleBehavior.CurrentState == RemanenciaMaleBehaviorState.Patrol,
                    $"Expected Male to return toward DenResting/Patrol after cautious retreat, got {ctx.MaleBehavior.CurrentState}.");
                Assert.LessOrEqual(DistanceXZ(ctx.MaleBehavior.transform.position, denPos), 1.25f,
                    "Cautious Male should remain near Den after withdrawing.");
                Assert.AreEqual(0, ctx.MaleBehavior.ConfrontCount);
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_TerritorialMode_ConfrontsIntruderInsideTerritory_WithSafeStandoff()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                TeleportObserver(ctx.ObserverRoot, UnfinishedBayInsideTerritoryPlayerPos);
                ctx.MaleBehavior.SetTerritorialMode(true);
                ctx.MaleSensor.EvaluateNow();

                Assert.IsTrue(
                    ctx.MaleBehavior.IsPositionInsideTerritory(ctx.MaleSensor.ResolvedObserverTarget.position),
                    $"Test observer position {ctx.MaleSensor.ResolvedObserverTarget.position} must lie inside Male TerritoryBounds {ctx.MaleBehavior.TerritoryBounds}.");

                // Point Male toward intruder along Unfinished Bay floor and run bounded confrontation wait
                float minStandoffXZ = float.MaxValue;
                bool reachedConfront = false;
                float waitConfront = 4.5f;
                while (waitConfront > 0f)
                {
                    Assert.IsTrue(
                        IsWithinBoundsWithTolerance(ctx.MaleBehavior.TerritoryBounds, ctx.MaleBehavior.transform.position, 0.08f),
                        $"Male drifted outside TerritoryBounds {ctx.MaleBehavior.TerritoryBounds} at {ctx.MaleBehavior.transform.position}.");

                    float dXZ = DistanceXZ(ctx.MaleBehavior.transform.position, ctx.MaleSensor.ResolvedObserverTarget.position);
                    if (dXZ < minStandoffXZ) minStandoffXZ = dXZ;

                    if (ctx.MaleBehavior.CurrentState == RemanenciaMaleBehaviorState.TerritorialConfront)
                    {
                        reachedConfront = true;
                        break;
                    }

                    waitConfront -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(reachedConfront, $"Male failed to enter TerritorialConfront (state={ctx.MaleBehavior.CurrentState}).");
                Assert.AreEqual(1, ctx.MaleBehavior.ConfrontCount);

                // Let Male traverse the ~4.38 m PhysX-validated detour around MidColumn at runSpeed (1.25 m/s, ~4.1 s with turns) and hold standoff.
                // Track per-frame state continuity to distinguish a single uninterrupted confrontation from one that exits and re-enters.
                bool exitedConfrontAfterEntry = false;
                RemanenciaMaleBehaviorState firstNonConfrontState = RemanenciaMaleBehaviorState.TerritorialConfront;
                float firstExitElapsed = -1f;
                float elapsedObserve = 0f;
                float observeSeconds = 4.8f;
                while (observeSeconds > 0f)
                {
                    Assert.IsTrue(
                        IsWithinBoundsWithTolerance(ctx.MaleBehavior.TerritoryBounds, ctx.MaleBehavior.transform.position, 0.08f),
                        $"Male drifted outside TerritoryBounds {ctx.MaleBehavior.TerritoryBounds} during confrontation.");

                    if (!exitedConfrontAfterEntry && ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.TerritorialConfront)
                    {
                        exitedConfrontAfterEntry = true;
                        firstNonConfrontState = ctx.MaleBehavior.CurrentState;
                        firstExitElapsed = elapsedObserve;
                    }

                    float dXZ = DistanceXZ(ctx.MaleBehavior.transform.position, ctx.MaleSensor.ResolvedObserverTarget.position);
                    if (dXZ < minStandoffXZ) minStandoffXZ = dXZ;

                    elapsedObserve += Time.deltaTime;
                    observeSeconds -= Time.deltaTime;
                    yield return null;
                }

                // Assert single continuous TerritorialConfront (never exit into Investigate/Disengage and re-enter)
                Assert.IsFalse(
                    exitedConfrontAfterEntry,
                    $"Male exited TerritorialConfront into {firstNonConfrontState} at t={firstExitElapsed:F2}s (finalState={ctx.MaleBehavior.CurrentState}, ConfrontCount={ctx.MaleBehavior.ConfrontCount}); confrontation must remain a single continuous engagement.");
                Assert.AreEqual(RemanenciaMaleBehaviorState.TerritorialConfront, ctx.MaleBehavior.CurrentState);
                Assert.AreEqual(1, ctx.MaleBehavior.ConfrontCount);

                float expectedStop = ctx.MaleBehavior.ConfrontMinStopDistance;
                Debug.Log($"[07.49B] Recorded standoff minimum distance: {minStandoffXZ:F3} m (ConfrontMinStopDistance={expectedStop:F3} m).");

                Assert.GreaterOrEqual(minStandoffXZ, expectedStop - 0.25f,
                    $"Male violated safe standoff distance: min={minStandoffXZ:F3} m < {expectedStop - 0.25f:F3} m.");
                Assert.LessOrEqual(minStandoffXZ, expectedStop + 0.65f,
                    $"Male failed to close to confrontation standoff: min={minStandoffXZ:F3} m > {expectedStop + 0.65f:F3} m.");
                AssertZeroMaleOverlap(ctx.MaleMotor, "territorial-confront-standoff");
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_TerritorialMode_RefusesConfrontationOutsideTerritory()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                // Place Male at MalePatrol_ServiceSpine facing North (+Z) down the open Service Spine (-transform.forward = +Z)
                Vector3 spinePos = ctx.MaleBootstrap.BoundAnchors.MalePatrolServiceSpine.position;
                ctx.MaleBehavior.transform.SetPositionAndRotation(spinePos, Quaternion.Euler(0f, 180f, 0f));

                // Place real FirstPersonPlayer outside TerritoryBounds along the same unobstructed corridor
                TeleportObserver(ctx.ObserverRoot, ServiceSpineOutsideTerritoryPlayerPos);
                ctx.MaleBehavior.SetTerritorialMode(true);
                ctx.MaleSensor.EvaluateNow();

                Assert.IsFalse(
                    ctx.MaleBehavior.IsPositionInsideTerritory(ctx.MaleSensor.ResolvedObserverTarget.position),
                    $"Observer {ctx.MaleSensor.ResolvedObserverTarget.position} must be outside TerritoryBounds {ctx.MaleBehavior.TerritoryBounds}.");
                Assert.IsTrue(ctx.MaleSensor.CanSeePlayer,
                    "Male sensor should visually observe player down unobstructed Service Spine even outside TerritoryBounds.");

                bool sawNonConfrontEngagement = false;
                float elapsed = 0f;
                const float durationSeconds = 2.5f;
                while (elapsed < durationSeconds)
                {
                    RemanenciaMaleBehaviorState st = ctx.MaleBehavior.CurrentState;
                    Assert.AreNotEqual(RemanenciaMaleBehaviorState.TerritorialConfront, st,
                        "Male must NOT confront an intruder located outside TerritoryBounds.");
                    Assert.AreEqual(0, ctx.MaleBehavior.ConfrontCount);
                    Assert.IsTrue(
                        IsWithinBoundsWithTolerance(ctx.MaleBehavior.TerritoryBounds, ctx.MaleBehavior.transform.position, 0.08f),
                        $"Male exited TerritoryBounds while refusing outside confrontation ({ctx.MaleBehavior.transform.position}).");

                    if (st == RemanenciaMaleBehaviorState.Alert ||
                        st == RemanenciaMaleBehaviorState.Disengage ||
                        st == RemanenciaMaleBehaviorState.ReturnToDen ||
                        st == RemanenciaMaleBehaviorState.Patrol)
                    {
                        sawNonConfrontEngagement = true;
                    }

                    elapsed += Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(sawNonConfrontEngagement);
                Assert.AreEqual(0, ctx.MaleBehavior.ConfrontCount);
                Assert.IsTrue(
                    ctx.MaleBehavior.CurrentState == RemanenciaMaleBehaviorState.Disengage ||
                    ctx.MaleBehavior.CurrentState == RemanenciaMaleBehaviorState.ReturnToDen ||
                    ctx.MaleBehavior.CurrentState == RemanenciaMaleBehaviorState.Patrol,
                    $"Expected Male to disengage/return/patrol when player remains outside territory, got {ctx.MaleBehavior.CurrentState}.");
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_TerritorialMode_DisengagesAndReturnsToPatrol()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                TeleportObserver(ctx.ObserverRoot, UnfinishedBayInsideTerritoryPlayerPos);
                ctx.MaleBehavior.SetTerritorialMode(true);
                ctx.MaleSensor.EvaluateNow();

                float waitConfront = 4.5f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.TerritorialConfront && waitConfront > 0f)
                {
                    waitConfront -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.TerritorialConfront, ctx.MaleBehavior.CurrentState,
                    "Male must enter TerritorialConfront before testing disengagement.");
                Assert.AreEqual(1, ctx.MaleBehavior.ConfrontCount);

                // Allow Male to advance briefly so confrontation locomotion is active before withdrawal
                yield return new WaitForSeconds(0.75f);

                // Move real FirstPersonPlayer completely out of perception range and territory
                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                // Male speeds are 0.20 m/s (Investigate creep) and 0.42 m/s (ReturnToDen walk), so full detour recovery takes ~35-42s
                bool sawReturnStage = false;
                float waitPatrol = 50.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.Patrol && waitPatrol > 0f)
                {
                    RemanenciaMaleBehaviorState st = ctx.MaleBehavior.CurrentState;
                    if (st == RemanenciaMaleBehaviorState.Disengage ||
                        st == RemanenciaMaleBehaviorState.ReturnToDen ||
                        st == RemanenciaMaleBehaviorState.Investigate)
                    {
                        sawReturnStage = true;
                    }
                    waitPatrol -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(sawReturnStage, "Male should transition through Investigate/Disengage/ReturnToDen on withdrawal.");
                Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, ctx.MaleBehavior.CurrentState,
                    $"Male failed to return cleanly to Patrol (final state={ctx.MaleBehavior.CurrentState}).");
                Assert.AreEqual(1, ctx.MaleBehavior.ConfrontCount);
                Assert.IsTrue(
                    ctx.MaleBehavior.IsPositionInsideTerritory(ctx.MaleMotor.CurrentDestination),
                    $"Patrol destination {ctx.MaleMotor.CurrentDestination} must remain strictly inside TerritoryBounds.");
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionFauna_MaleTerritorialResponse_DoesNotInterruptFemaleScavenging()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            GameObject fragment = GameObject.Find(ScavengedFragmentName);
            GameObject remains = GameObject.Find(ProtectedRemainsName);
            Assert.IsNotNull(fragment);
            Assert.IsNotNull(remains);
            RemanenciaScavengingTarget fragMarker = fragment.GetComponent<RemanenciaScavengingTarget>();
            Assert.IsNotNull(fragMarker);
            Assert.IsTrue(fragMarker.IsEligibleForScavenging);
            Transform initialRemainsParent = remains.transform.parent;

            try
            {
                // Component and perception independence
                Assert.AreNotSame(ctx.MaleMotor, ctx.FemaleMotor);
                Assert.AreNotSame(ctx.MaleDriver, ctx.FemaleDriver);
                Assert.AreNotSame(ctx.MaleSensor, ctx.FemaleSensor);

                // Direct player intrusion exclusively into Male territory (far from Female route)
                TeleportObserver(ctx.ObserverRoot, UnfinishedBayInsideTerritoryPlayerPos);
                ctx.MaleBehavior.SetTerritorialMode(true);
                ctx.MaleSensor.EvaluateNow();
                ctx.FemaleSensor.EvaluateNow();

                float waitConfront = 4.5f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.TerritorialConfront && waitConfront > 0f)
                {
                    waitConfront -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.TerritorialConfront, ctx.MaleBehavior.CurrentState,
                    "Male should confront intruder inside Male territory.");

                // Female must remain undisturbed in her own habitat
                Assert.AreEqual(RemanenciaFemaleBehaviorState.DenObserving, ctx.FemaleBehavior.CurrentState);
                Assert.AreNotEqual(RemanenciaFemaleScavengingState.AbortedByThreat, ctx.FemaleScavenging.CurrentState);

                // Allow Female to complete full autonomous scavenging cycle while Male stays active inside its bounds
                Vector3 femaleDenPos = ctx.FemaleBootstrap.BoundAnchors.FemaleDenSupplyStorage.position;
                Vector3 femaleCachePos = ctx.FemaleBootstrap.ProductionDenCachePoint.position;
                Vector3 femaleF1Pos = ctx.FemaleBootstrap.BoundAnchors.FemalePassageF1.position;

                float waitScavDone = 35.0f;
                while (ctx.FemaleScavenging.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && waitScavDone > 0f)
                {
                    Vector3 malePos = ctx.MaleBehavior.transform.position;
                    Assert.IsTrue(
                        IsWithinBoundsWithTolerance(ctx.MaleBehavior.TerritoryBounds, malePos, 0.08f),
                        $"Male entered outside TerritoryBounds {ctx.MaleBehavior.TerritoryBounds} at {malePos}.");
                    Assert.Greater(DistanceXZ(malePos, femaleDenPos), 2.5f, "Male encroached near Female den.");
                    Assert.Greater(DistanceXZ(malePos, femaleCachePos), 2.5f, "Male encroached near Female cache.");
                    Assert.Greater(DistanceXZ(malePos, femaleF1Pos), 2.5f, "Male encroached near Female F1 passage.");
                    Assert.AreNotEqual(RemanenciaFemaleScavengingState.AbortedByThreat, ctx.FemaleScavenging.CurrentState);

                    waitScavDone -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, ctx.FemaleScavenging.CurrentState,
                    $"Female failed to complete autonomous scavenging cycle while Male reacted in territory (state={ctx.FemaleScavenging.CurrentState}).");
                Assert.IsTrue(ctx.FemaleScavenging.HasCompletedCycle);
                Assert.AreEqual(1, ctx.FemaleCarry.PickupAttachCount);
                Assert.AreEqual(1, ctx.FemaleCarry.DropDetachCount);
                Assert.IsFalse(fragMarker.IsEligibleForScavenging);
                Assert.IsTrue(fragMarker.IsDeposited);

                // Protected Riemann remains must remain untouched
                Assert.IsTrue(remains.activeInHierarchy);
                Assert.AreSame(initialRemainsParent, remains.transform.parent);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ProtectedRemainsExpectedPos), 0.01f);
                Assert.IsNull(remains.GetComponent<RemanenciaScavengingTarget>());
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_CautiousPatrol_CompletesOrderedProductionLoop_WithinTerritory()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            GameObject remains = GameObject.Find(ProtectedRemainsName);
            Assert.IsNotNull(remains);
            Transform initialRemainsParent = remains.transform.parent;

            try
            {
                RemanenciaCreatureHabitatAnchors anchors = ctx.MaleBootstrap.BoundAnchors;
                Assert.IsFalse(ctx.MaleBehavior.IsTerritorialModeEnabled, "Production Male must stay in cautious phase.");
                Assert.IsTrue(ctx.MaleBehavior.IsAtDen(), "Production Male must initialize physically at MaleDen_UnfinishedBay.");

                // Temporary accelerated movement profile for bounded loop verification only (not serialized)
                RemanenciaCreatureMovementProfile fastPatrol = RemanenciaCreatureMovementProfile.CreateMaleDefault();
                fastPatrol.creepSpeed = 2.8f;
                fastPatrol.walkSpeed = 3.2f;
                fastPatrol.runSpeed = 4.0f;
                fastPatrol.rotationSpeedDeg = 540f;
                ctx.MaleMotor.ConfigureProfile(fastPatrol);

                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();
                ctx.FemaleSensor.EvaluateNow();

                float waitPatrol = 3.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.Patrol && waitPatrol > 0f)
                {
                    waitPatrol -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, ctx.MaleBehavior.CurrentState,
                    "Male failed to transition DenResting -> Patrol.");

                Transform[] expectedRoute =
                {
                    anchors.MaleTerritoryUnfinishedBay,
                    anchors.MalePatrolServiceSpine,
                    anchors.MalePatrolMaintenanceWorkshop,
                    anchors.MaleDenUnfinishedBay,
                };

                int observedStage = 0;
                bool[] stageObserved = new bool[expectedRoute.Length];
                bool completedDenReturn = false;
                float waitLoop = 20.0f;

                while (waitLoop > 0f)
                {
                    Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, ctx.MaleBehavior.CurrentState,
                        "Male exited Patrol unexpectedly during unobstructed cautious patrol loop.");
                    Assert.AreEqual(0, ctx.MaleBehavior.ConfrontCount);
                    Assert.IsTrue(
                        IsWithinBoundsWithTolerance(ctx.MaleBehavior.TerritoryBounds, ctx.MaleBehavior.transform.position, 0.08f),
                        $"Male moved outside TerritoryBounds {ctx.MaleBehavior.TerritoryBounds} at {ctx.MaleBehavior.transform.position}.");

                    if (ctx.MaleMotor.IsMoving)
                    {
                        Assert.AreEqual(RemanenciaCreatureGait.Creep, ctx.MaleMotor.CurrentGait,
                            "Cautious patrol must use Creep gait.");

                        Vector3 dest = ctx.MaleMotor.CurrentDestination;
                        if (!stageObserved[observedStage] &&
                            DistanceXZ(dest, expectedRoute[observedStage].position) <= 0.12f)
                        {
                            stageObserved[observedStage] = true;
                        }
                        else if (stageObserved[observedStage] &&
                                 observedStage + 1 < expectedRoute.Length &&
                                 DistanceXZ(dest, expectedRoute[observedStage + 1].position) <= 0.12f)
                        {
                            observedStage++;
                            stageObserved[observedStage] = true;
                        }
                        else if (observedStage == expectedRoute.Length - 1 &&
                                 stageObserved[expectedRoute.Length - 1] &&
                                 ctx.MaleBehavior.IsAtDen() &&
                                 DistanceXZ(dest, expectedRoute[0].position) <= 0.12f)
                        {
                            completedDenReturn = true;
                            break;
                        }
                    }
                    else if (observedStage == expectedRoute.Length - 1 &&
                             stageObserved[expectedRoute.Length - 1] &&
                             ctx.MaleBehavior.IsAtDen())
                    {
                        completedDenReturn = true;
                        break;
                    }

                    Assert.AreNotEqual(RemanenciaFemaleScavengingState.AbortedByThreat, ctx.FemaleScavenging.CurrentState);
                    waitLoop -= Time.deltaTime;
                    yield return null;
                }

                for (int i = 0; i < expectedRoute.Length; i++)
                {
                    Assert.IsTrue(stageObserved[i],
                        $"Ordered patrol waypoint #{i + 1} ('{expectedRoute[i].name}') was not reached in sequence.");
                }
                Assert.IsTrue(completedDenReturn,
                    $"Male did not physically return to MaleDen_UnfinishedBay after completing patrol loop (atDen={ctx.MaleBehavior.IsAtDen()}).");

                Assert.IsTrue(remains.activeInHierarchy);
                Assert.AreSame(initialRemainsParent, remains.transform.parent);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ProtectedRemainsExpectedPos), 0.01f);
                Assert.IsNull(remains.GetComponent<RemanenciaScavengingTarget>());
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_CautiousRetreat_RequiresPhysicalDenArrival()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                RemanenciaCreatureMovementProfile fastMale = RemanenciaCreatureMovementProfile.CreateMaleDefault();
                fastMale.creepSpeed = 2.8f;
                fastMale.walkSpeed = 3.2f;
                fastMale.runSpeed = 4.0f;
                fastMale.rotationSpeedDeg = 540f;
                ctx.MaleMotor.ConfigureProfile(fastMale);

                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                // Wait until cautious Male patrols clearly outside Den arrival tolerance
                Vector3 denPos = ctx.MaleBootstrap.BoundAnchors.MaleDenUnfinishedBay.position;
                float waitAway = 5.0f;
                while (DistanceXZ(ctx.MaleBehavior.transform.position, denPos) <= ctx.MaleBehavior.DenArrivalTolerance + 1.0f && waitAway > 0f)
                {
                    waitAway -= Time.deltaTime;
                    yield return null;
                }
                Assert.Greater(DistanceXZ(ctx.MaleBehavior.transform.position, denPos), ctx.MaleBehavior.DenArrivalTolerance + 0.75f,
                    "Male did not move far enough outside Den to test interrupted CautiousRetreat.");

                // Trigger real player approach in Unfinished Bay
                Vector3 mPos = ctx.MaleBehavior.transform.position;
                TeleportObserver(ctx.ObserverRoot, new Vector3(
                    Mathf.Clamp(mPos.x + 1.1f, -25.8f, -22.5f),
                    -50.0f,
                    Mathf.Clamp(mPos.z, 14.0f, 19.5f)));
                ctx.MaleSensor.EvaluateNow();

                float waitRetreat = 3.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && waitRetreat > 0f)
                {
                    waitRetreat -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, ctx.MaleBehavior.CurrentState);
                Assert.IsFalse(ctx.MaleBehavior.IsAtDen(), "Male should still be outside Den when simulating route interruption.");

                // Simulate interrupted/stopped route outside the den using existing locomotion API
                LogAssert.Expect(LogType.Warning, new Regex("CautiousRetreat motor stopped outside MaleDen_UnfinishedBay"));
                ctx.MaleMotor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                float waitFail = 2.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.ReturnToDenFailed && waitFail > 0f)
                {
                    Assert.AreNotEqual(RemanenciaMaleBehaviorState.DenResting, ctx.MaleBehavior.CurrentState,
                        "Male must NOT falsely enter DenResting when stopped outside den.");
                    waitFail -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaMaleBehaviorState.ReturnToDenFailed, ctx.MaleBehavior.CurrentState);
                Assert.IsFalse(ctx.MaleBehavior.IsAtDen());
                Assert.IsFalse(ctx.MaleMotor.IsMoving);

                // Verify failure state stays stable and does not disturb Female even if threat approaches Male
                TeleportObserver(ctx.ObserverRoot, UnfinishedBayInsideTerritoryPlayerPos);
                ctx.MaleSensor.EvaluateNow();
                yield return new WaitForSeconds(1.2f);

                Assert.AreEqual(RemanenciaMaleBehaviorState.ReturnToDenFailed, ctx.MaleBehavior.CurrentState);
                Assert.IsFalse(ctx.MaleMotor.IsMoving);
                Assert.AreEqual(RemanenciaFemaleBehaviorState.DenObserving, ctx.FemaleBehavior.CurrentState);
                Assert.AreNotEqual(RemanenciaFemaleScavengingState.AbortedByThreat, ctx.FemaleScavenging.CurrentState);
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_ReturnToDen_RequiresPhysicalArrivalBeforePatrol()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                RemanenciaCreatureMovementProfile fastMale = RemanenciaCreatureMovementProfile.CreateMaleDefault();
                fastMale.creepSpeed = 2.8f;
                fastMale.walkSpeed = 3.2f;
                fastMale.runSpeed = 4.0f;
                fastMale.rotationSpeedDeg = 540f;
                ctx.MaleMotor.ConfigureProfile(fastMale);

                ctx.MaleBehavior.SetTerritorialMode(true);
                TeleportObserver(ctx.ObserverRoot, UnfinishedBayInsideTerritoryPlayerPos);
                ctx.MaleSensor.EvaluateNow();

                float waitConfront = 4.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.TerritorialConfront && waitConfront > 0f)
                {
                    waitConfront -= Time.deltaTime;
                    yield return null;
                }
                // Assert active TerritorialConfront (never substitute Investigate for active confrontation)
                Assert.AreEqual(RemanenciaMaleBehaviorState.TerritorialConfront, ctx.MaleBehavior.CurrentState);

                // Allow Male to advance outside den tolerance before intruder departs
                Vector3 denPos = ctx.MaleBootstrap.BoundAnchors.MaleDenUnfinishedBay.position;
                float waitMoveAway = 3.0f;
                while (DistanceXZ(ctx.MaleBehavior.transform.position, denPos) <= ctx.MaleBehavior.DenArrivalTolerance + 0.8f && waitMoveAway > 0f)
                {
                    waitMoveAway -= Time.deltaTime;
                    yield return null;
                }
                Assert.Greater(DistanceXZ(ctx.MaleBehavior.transform.position, denPos), ctx.MaleBehavior.DenArrivalTolerance + 0.5f);

                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                float waitReturn = 12.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.ReturnToDen && waitReturn > 0f)
                {
                    waitReturn -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.ReturnToDen, ctx.MaleBehavior.CurrentState);
                Assert.IsFalse(ctx.MaleBehavior.IsAtDen(), "Male should still be outside Den before stopping ReturnToDen.");

                // Simulate interrupted/stopped route outside the den
                LogAssert.Expect(LogType.Warning, new Regex("ReturnToDen motor stopped outside MaleDen_UnfinishedBay"));
                ctx.MaleMotor.Stop(RemanenciaCreatureLocomotionState.IdleRest);

                float waitFail = 2.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.ReturnToDenFailed && waitFail > 0f)
                {
                    Assert.AreNotEqual(RemanenciaMaleBehaviorState.Patrol, ctx.MaleBehavior.CurrentState,
                        "Male must NOT transition from ReturnToDen to Patrol when stopped outside den.");
                    waitFail -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaMaleBehaviorState.ReturnToDenFailed, ctx.MaleBehavior.CurrentState);
                Assert.IsFalse(ctx.MaleMotor.IsMoving);

                yield return new WaitForSeconds(1.0f);
                Assert.AreEqual(RemanenciaMaleBehaviorState.ReturnToDenFailed, ctx.MaleBehavior.CurrentState);
                Assert.IsFalse(ctx.MaleMotor.IsMoving);
                Assert.AreNotEqual(RemanenciaFemaleScavengingState.AbortedByThreat, ctx.FemaleScavenging.CurrentState);
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_ReturnTimeout_EntersStableFailureState()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                // Place Male at Service Spine patrol anchor (> 4.5 m from Den) with slow profile and short bounded timeout
                Vector3 spinePos = ctx.MaleBootstrap.BoundAnchors.MalePatrolServiceSpine.position;
                ctx.MaleBehavior.transform.SetPositionAndRotation(spinePos, Quaternion.identity);

                RemanenciaCreatureMovementProfile slowProfile = RemanenciaCreatureMovementProfile.CreateMaleDefault();
                slowProfile.walkSpeed = 0.15f;
                slowProfile.creepSpeed = 0.15f;
                slowProfile.runSpeed = 0.15f;
                ctx.MaleMotor.ConfigureProfile(slowProfile);
                ctx.MaleBehavior.ReturnToDenTimeoutSeconds = 1.0f;

                // Trigger cautious withdrawal from Service Spine while well outside Den tolerance
                TeleportObserver(ctx.ObserverRoot, new Vector3(spinePos.x, -50.0f, spinePos.z + 1.1f));
                ctx.MaleSensor.EvaluateNow();

                float waitRetreat = 3.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && waitRetreat > 0f)
                {
                    waitRetreat -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, ctx.MaleBehavior.CurrentState);
                Assert.IsTrue(ctx.MaleMotor.IsMoving);

                LogAssert.Expect(LogType.Warning, new Regex("CautiousRetreat timed out after"));

                float waitTimeout = 3.5f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.ReturnToDenFailed && waitTimeout > 0f)
                {
                    Assert.AreNotEqual(RemanenciaMaleBehaviorState.DenResting, ctx.MaleBehavior.CurrentState);
                    waitTimeout -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaMaleBehaviorState.ReturnToDenFailed, ctx.MaleBehavior.CurrentState,
                    "Return timeout must transition cleanly to ReturnToDenFailed.");
                Assert.IsFalse(ctx.MaleBehavior.IsAtDen());
                Assert.IsFalse(ctx.MaleMotor.IsMoving);

                // Verify failure state stays stable and ignores new threats without restarting locomotion
                yield return new WaitForSeconds(1.5f);
                Assert.AreEqual(RemanenciaMaleBehaviorState.ReturnToDenFailed, ctx.MaleBehavior.CurrentState);
                Assert.IsFalse(ctx.MaleMotor.IsMoving);
                Assert.AreEqual(RemanenciaFemaleBehaviorState.DenObserving, ctx.FemaleBehavior.CurrentState);
                Assert.AreNotEqual(RemanenciaFemaleScavengingState.AbortedByThreat, ctx.FemaleScavenging.CurrentState);
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_CautiousPatrol_HoldsAtWaypointBeforeAdvancing()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                RemanenciaCreatureHabitatAnchors anchors = ctx.MaleBootstrap.BoundAnchors;
                Assert.IsFalse(ctx.MaleBehavior.IsTerritorialModeEnabled, "Production Male must remain cautious.");

                // Temporary accelerated movement and deterministic runtime dwell for bounded test validation
                RemanenciaCreatureMovementProfile fastMale = RemanenciaCreatureMovementProfile.CreateMaleDefault();
                fastMale.creepSpeed = 2.8f;
                fastMale.walkSpeed = 3.2f;
                fastMale.runSpeed = 4.0f;
                fastMale.rotationSpeedDeg = 540f;
                ctx.MaleMotor.ConfigureProfile(fastMale);
                ctx.MaleBehavior.WaypointDwellDuration = 0.85f;
                ctx.MaleBehavior.DenPatrolDwellDuration = 1.25f;

                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                float waitDwell = 5.0f;
                while (!ctx.MaleBehavior.IsDwellingAtPatrolWaypoint && waitDwell > 0f)
                {
                    waitDwell -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(ctx.MaleBehavior.IsDwellingAtPatrolWaypoint,
                    $"Male did not enter waypoint dwell after reaching first patrol waypoint (state={ctx.MaleBehavior.CurrentState}).");
                Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, ctx.MaleBehavior.CurrentState);
                Assert.IsFalse(ctx.MaleMotor.IsMoving, "Locomotion motor must stop during waypoint dwell.");
                Assert.AreEqual(RemanenciaCreatureLocomotionState.IdleAlert, ctx.MaleDriver.CurrentLocomotionState,
                    "Intermediate patrol dwell should apply IdleAlert animation state.");
                Assert.LessOrEqual(DistanceXZ(ctx.MaleBehavior.transform.position, anchors.MaleTerritoryUnfinishedBay.position), 0.15f);

                // Hold for 0.50s (< 0.85s dwell) verifying physical stillness and no premature waypoint advance
                Vector3 dwellAnchorPos = ctx.MaleBehavior.transform.position;
                float holdTime = 0.50f;
                while (holdTime > 0f)
                {
                    Assert.IsTrue(ctx.MaleBehavior.IsDwellingAtPatrolWaypoint, "Male exited waypoint dwell prematurely.");
                    Assert.IsFalse(ctx.MaleMotor.IsMoving, "Motor resumed before waypoint dwell expired.");
                    Assert.LessOrEqual(Vector3.Distance(ctx.MaleBehavior.transform.position, dwellAnchorPos), 0.02f,
                        "Male moved physically while dwelling at waypoint.");
                    Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, ctx.MaleBehavior.CurrentState);
                    holdTime -= Time.deltaTime;
                    yield return null;
                }

                // Wait bounded for remaining dwell (~0.35s) to expire and advance cleanly to MalePatrolServiceSpine
                float waitAdvance = 1.2f;
                while ((ctx.MaleBehavior.IsDwellingAtPatrolWaypoint || !ctx.MaleMotor.IsMoving) && waitAdvance > 0f)
                {
                    waitAdvance -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsFalse(ctx.MaleBehavior.IsDwellingAtPatrolWaypoint, "Waypoint dwell failed to clear upon expiry.");
                Assert.IsTrue(ctx.MaleMotor.IsMoving, "Male did not advance to next patrol waypoint after dwell expired.");
                Assert.AreEqual(RemanenciaCreatureGait.Creep, ctx.MaleMotor.CurrentGait,
                    "Cautious patrol must resume using Creep gait.");
                Assert.LessOrEqual(DistanceXZ(ctx.MaleMotor.CurrentDestination, anchors.MalePatrolServiceSpine.position), 0.12f,
                    $"Expected next patrol waypoint MalePatrolServiceSpine, got destination {ctx.MaleMotor.CurrentDestination}.");
                Assert.AreEqual(0, ctx.MaleBehavior.ConfrontCount);
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_CautiousPatrol_ThreatPreemptsWaypointDwell()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                RemanenciaCreatureHabitatAnchors anchors = ctx.MaleBootstrap.BoundAnchors;
                Assert.IsFalse(ctx.MaleBehavior.IsTerritorialModeEnabled);

                RemanenciaCreatureMovementProfile fastMale = RemanenciaCreatureMovementProfile.CreateMaleDefault();
                fastMale.creepSpeed = 2.8f;
                fastMale.walkSpeed = 3.2f;
                fastMale.runSpeed = 4.0f;
                fastMale.rotationSpeedDeg = 540f;
                ctx.MaleMotor.ConfigureProfile(fastMale);

                // Long dwell (4.0s) proves threat response triggers immediately rather than waiting for dwell expiry
                ctx.MaleBehavior.WaypointDwellDuration = 4.0f;

                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                float waitDwell = 5.0f;
                while (!ctx.MaleBehavior.IsDwellingAtPatrolWaypoint && waitDwell > 0f)
                {
                    waitDwell -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(ctx.MaleBehavior.IsDwellingAtPatrolWaypoint);
                Assert.Greater(ctx.MaleBehavior.PatrolDwellRemaining, 3.5f);
                Assert.IsFalse(ctx.MaleMotor.IsMoving);

                // Move real FirstPersonPlayer into close cautious threat range while Male dwells at UnfinishedBay waypoint
                Vector3 wpPos = anchors.MaleTerritoryUnfinishedBay.position;
                TeleportObserver(ctx.ObserverRoot, new Vector3(wpPos.x + 1.0f, -50.0f, wpPos.z));
                ctx.MaleSensor.EvaluateNow();

                // Verify immediate preemption (< 0.75s, long before 3.5s+ dwell would finish)
                float waitPreempt = 0.75f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && waitPreempt > 0f)
                {
                    waitPreempt -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsFalse(ctx.MaleBehavior.IsDwellingAtPatrolWaypoint,
                    "Patrol dwell flag must clear immediately when threat preempts pause.");
                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, ctx.MaleBehavior.CurrentState,
                    $"Threat must immediately preempt patrol dwell into Alert -> CautiousRetreat (state={ctx.MaleBehavior.CurrentState}).");
                Assert.GreaterOrEqual(ctx.MaleBehavior.StartleCount, 1);
                Assert.AreEqual(0, ctx.MaleBehavior.ConfrontCount);
                Assert.AreEqual(RemanenciaFemaleBehaviorState.DenObserving, ctx.FemaleBehavior.CurrentState);
                Assert.AreNotEqual(RemanenciaFemaleScavengingState.AbortedByThreat, ctx.FemaleScavenging.CurrentState);
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_CollisionAwarePatrolAndReturn_ZeroArchitectureOverlap_AndArrivesAtDen()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                RemanenciaCreatureHabitatAnchors anchors = ctx.MaleBootstrap.BoundAnchors;
                Assert.IsNotNull(ctx.MaleBootstrap.MaleRouteGraph, "Production Male bootstrap must inject a route graph.");
                Assert.AreEqual("Production_Male_BackroomsLevel1", ctx.MaleBootstrap.MaleRouteGraph.GraphName);
                Assert.AreSame(ctx.MaleBootstrap.MaleRouteGraph, ctx.MaleBehavior.RouteGraph);

                RemanenciaCreatureMovementProfile fastMale = RemanenciaCreatureMovementProfile.CreateMaleDefault();
                fastMale.creepSpeed = 2.6f;
                fastMale.walkSpeed = 3.0f;
                fastMale.runSpeed = 3.8f;
                fastMale.rotationSpeedDeg = 540f;
                ctx.MaleMotor.ConfigureProfile(fastMale);
                ctx.MaleBehavior.WaypointDwellDuration = 0.25f;

                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                // Patrol to MaleTerritory_UnfinishedBay while asserting zero architecture overlap every frame.
                bool reachedTerritory = false;
                float waitPatrol = 10.0f;
                while (!reachedTerritory && waitPatrol > 0f)
                {
                    AssertZeroMaleOverlap(ctx.MaleMotor, "patrol");
                    if (ctx.MaleBehavior.IsDwellingAtPatrolWaypoint &&
                        Vector2.Distance(
                            new Vector2(ctx.MaleMotor.transform.position.x, ctx.MaleMotor.transform.position.z),
                            new Vector2(anchors.MaleTerritoryUnfinishedBay.position.x, anchors.MaleTerritoryUnfinishedBay.position.z)) <= 0.60f)
                    {
                        reachedTerritory = true;
                    }
                    waitPatrol -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsTrue(reachedTerritory, "Male must reach MaleTerritory_UnfinishedBay along the collision-aware route.");

                // Trigger cautious retreat and verify collision-free return to MaleDen_UnfinishedBay.
                Vector3 wpPos = anchors.MaleTerritoryUnfinishedBay.position;
                TeleportObserver(ctx.ObserverRoot, new Vector3(wpPos.x + 1.0f, -50.0f, wpPos.z));
                ctx.MaleSensor.EvaluateNow();

                float waitRetreat = 1.5f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && waitRetreat > 0f)
                {
                    AssertZeroMaleOverlap(ctx.MaleMotor, "alert-to-retreat");
                    waitRetreat -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, ctx.MaleBehavior.CurrentState);

                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                float waitDen = 12.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.DenResting && waitDen > 0f)
                {
                    AssertZeroMaleOverlap(ctx.MaleMotor, "cautious-retreat");
                    waitDen -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaMaleBehaviorState.DenResting, ctx.MaleBehavior.CurrentState);
                Assert.IsTrue(ctx.MaleBehavior.IsAtDen(), "Male must physically arrive at MaleDen_UnfinishedBay.");
                AssertZeroMaleOverlap(ctx.MaleMotor, "den-resting");

                GameObject remains = GameObject.Find(ProtectedRemainsName);
                Assert.IsNotNull(remains);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ProtectedRemainsExpectedPos), 0.01f);
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_StaticBlocker_HaltsWithBlockedStatic_PreservesDestination_AndSkipsDwell()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            GameObject tempBlocker = null;
            int trackedRequestId = 0;
            bool sawTargetTermination = false;
            RemanenciaMovementTerminationRecord capturedRecord = default;
            bool movingAtTermination = true;
            bool dwellingAtTermination = true;
            Vector3 haltPosAtTermination = Vector3.zero;

            System.Action<RemanenciaMovementTerminationRecord> onTerminated = record =>
            {
                if (trackedRequestId > 0 && record.RequestId == trackedRequestId && !sawTargetTermination)
                {
                    sawTargetTermination = true;
                    capturedRecord = record;
                    movingAtTermination = ctx.MaleMotor.IsMoving;
                    dwellingAtTermination = ctx.MaleBehavior.IsDwellingAtPatrolWaypoint;
                    haltPosAtTermination = ctx.MaleMotor.transform.position;
                }
            };

            ctx.MaleMotor.OnMovementTerminated += onTerminated;
            try
            {
                RemanenciaCreatureMovementProfile fastMale = RemanenciaCreatureMovementProfile.CreateMaleDefault();
                fastMale.walkSpeed = 2.6f;
                fastMale.rotationSpeedDeg = 540f;
                ctx.MaleMotor.ConfigureProfile(fastMale);
                ctx.MaleBehavior.WaypointDwellDuration = 3.0f;

                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                // Wait for patrol movement to begin along a clear planned segment before placing the static blocker.
                float waitPatrolStart = 5.0f;
                while (waitPatrolStart > 0f)
                {
                    if (ctx.MaleBehavior.CurrentState == RemanenciaMaleBehaviorState.Patrol &&
                        ctx.MaleMotor.IsMoving &&
                        ctx.MaleMotor.MovementRequestId > 0 &&
                        DistanceXZ(ctx.MaleMotor.transform.position, ctx.MaleMotor.ActiveSegmentDestination) >= 0.85f)
                    {
                        break;
                    }
                    waitPatrolStart -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaMaleBehaviorState.Patrol, ctx.MaleBehavior.CurrentState,
                    "Male must enter Patrol before placing the active-segment static blocker.");
                Assert.IsTrue(ctx.MaleMotor.IsMoving, "Male motor must be moving on an active patrol leg.");
                trackedRequestId = ctx.MaleMotor.MovementRequestId;
                Assert.Greater(trackedRequestId, 0, "Active patrol movement must carry a positive MovementRequestId.");

                Vector3 requestedFinalDest = ctx.MaleMotor.CurrentDestination;
                Vector3 segStart = ctx.MaleMotor.transform.position;
                Vector3 segEnd = ctx.MaleMotor.ActiveSegmentDestination;
                Vector3 segDeltaXZ = new Vector3(segEnd.x - segStart.x, 0f, segEnd.z - segStart.z);
                float segDistXZ = segDeltaXZ.magnitude;
                Assert.GreaterOrEqual(segDistXZ, 0.85f, "Active patrol segment must have sufficient clearance ahead of creature.");
                Vector3 segDirXZ = segDeltaXZ / segDistXZ;

                // Place temporary static blocker directly across the active planned segment ahead of the Male.
                float blockerOffset = Mathf.Clamp(segDistXZ * 0.55f, 0.60f, Mathf.Max(0.60f, segDistXZ - 0.25f));
                Vector3 blockerPos = new Vector3(
                    segStart.x + segDirXZ.x * blockerOffset,
                    segStart.y + 0.50f,
                    segStart.z + segDirXZ.z * blockerOffset);

                tempBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tempBlocker.name = "TempTestStaticBlocker_MaleActivePatrolSegment";
                tempBlocker.transform.position = blockerPos;
                tempBlocker.transform.rotation = Quaternion.LookRotation(segDirXZ, Vector3.up);
                tempBlocker.transform.localScale = new Vector3(1.60f, 1.00f, 0.30f);
                Collider blockerCol = tempBlocker.GetComponent<Collider>();
                Assert.IsNotNull(blockerCol);
                Physics.SyncTransforms();

                Assert.IsFalse(
                    ctx.MaleMotor.ValidateGroundSegment(
                        segStart,
                        segEnd,
                        ctx.MaleMotor.CurrentSnoutDirXZ,
                        0f,
                        includeCargoSphere: false,
                        ignoreDynamicBlockers: true,
                        out RemanenciaGroundTraversalCheckResult interceptCheck),
                    "Test precondition failed: placed static blocker must intercept the active patrol segment.");
                Assert.AreSame(blockerCol, interceptCheck.BlockingCollider,
                    "Test precondition failed: active patrol segment must be intercepted specifically by the temporary static blocker.");

                float waitBlock = 8.0f;
                while (!sawTargetTermination && waitBlock > 0f)
                {
                    waitBlock -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(sawTargetTermination,
                    $"Male motor must emit OnMovementTerminated for patrol request {trackedRequestId} when blocked by a static obstacle.");
                Assert.AreEqual(trackedRequestId, capturedRecord.RequestId);
                Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedStatic, capturedRecord.Outcome,
                    "Encountering the temporary static blocker must terminate the active patrol request with BlockedStatic.");
                Assert.AreSame(blockerCol, capturedRecord.Blocker,
                    "Termination record must identify the temporary static blocker collider.");
                Assert.IsFalse(movingAtTermination, "Motor must not be moving when BlockedStatic termination is emitted.");
                Assert.IsFalse(dwellingAtTermination, "Static blockage must never trigger patrol arrival dwell.");
                Assert.IsFalse(ctx.MaleBehavior.IsDwellingAtPatrolWaypoint,
                    "Patrol arrival dwell must remain inactive after static blockage.");
                Assert.LessOrEqual(
                    DistanceXZ(requestedFinalDest, capturedRecord.RequestedFinalDestination),
                    0.05f,
                    "Termination record must preserve the originally requested patrol final destination.");
                Assert.Greater(
                    DistanceXZ(haltPosAtTermination, capturedRecord.RequestedFinalDestination),
                    0.50f,
                    "RequestedFinalDestination must remain distinct from the static-block halt position.");
                AssertZeroMaleOverlap(ctx.MaleMotor, "post-static-block");
            }
            finally
            {
                ctx.MaleMotor.OnMovementTerminated -= onTerminated;
                if (tempBlocker != null)
                {
                    Object.DestroyImmediate(tempBlocker);
                    Physics.SyncTransforms();
                }
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        [UnityTest]
        public IEnumerator ProductionMale_DynamicPlayerBlocker_WaitsThenResumes_AndPersistentBlockTriggersReturnToDenFailed()
        {
            var ctx = new ProductionTestContext();
            yield return LoadProductionComposition(ctx);

            try
            {
                RemanenciaCreatureHabitatAnchors anchors = ctx.MaleBootstrap.BoundAnchors;
                RemanenciaCreatureMovementProfile fastMale = RemanenciaCreatureMovementProfile.CreateMaleDefault();
                fastMale.creepSpeed = 2.6f;
                fastMale.walkSpeed = 3.0f;
                fastMale.runSpeed = 3.6f;
                fastMale.rotationSpeedDeg = 540f;
                fastMale.dynamicBlockGraceSeconds = 2.5f;
                ctx.MaleMotor.ConfigureProfile(fastMale);
                ctx.MaleBehavior.WaypointDwellDuration = 3.0f;

                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                // Wait until Male arrives at MaleTerritory_UnfinishedBay.
                float waitPatrol = 10.0f;
                while (!ctx.MaleBehavior.IsDwellingAtPatrolWaypoint && waitPatrol > 0f)
                {
                    waitPatrol -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsTrue(ctx.MaleBehavior.IsDwellingAtPatrolWaypoint);

                // Startle Male into CautiousRetreat, then block its return lane at Unfin_NorthClear with FirstPersonPlayer.
                Vector3 wpPos = anchors.MaleTerritoryUnfinishedBay.position;
                TeleportObserver(ctx.ObserverRoot, new Vector3(wpPos.x + 1.0f, -50.0f, wpPos.z));
                ctx.MaleSensor.EvaluateNow();

                float waitRetreat = 1.5f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && waitRetreat > 0f)
                {
                    waitRetreat -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, ctx.MaleBehavior.CurrentState);

                // Place synthetic dynamic blocker directly across the Unfin_NorthClear return lane without triggering threat perception.
                Vector3 laneBlockPos = new Vector3(-25.80f, -49.50f, 18.30f);
                GameObject dynamicBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dynamicBlocker.name = "ObserverBody";
                dynamicBlocker.transform.position = laneBlockPos;
                dynamicBlocker.transform.localScale = new Vector3(0.70f, 1.00f, 0.70f);
                var dynRb = dynamicBlocker.AddComponent<Rigidbody>();
                dynRb.isKinematic = false;
                dynRb.useGravity = false;
                dynRb.constraints = RigidbodyConstraints.FreezeAll;
                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();

                float waitDynamic = 6.0f;
                while (!ctx.MaleMotor.IsWaitingForDynamicBlocker && waitDynamic > 0f)
                {
                    waitDynamic -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsTrue(ctx.MaleMotor.IsWaitingForDynamicBlocker,
                    $"Expected WaitingForDynamicBlocker when dynamic blocker blocks return lane (outcome={ctx.MaleMotor.MovementOutcome}).");
                Assert.AreEqual(RemanenciaLocomotionOutcome.WaitingForDynamicBlocker, ctx.MaleMotor.MovementOutcome);
                Assert.IsTrue(ctx.MaleMotor.IsMoving, "Motor must keep IsMoving true during bounded dynamic blocker wait.");
                Assert.IsTrue(RemanenciaCreatureLocomotionMotor.IsDynamicBlocker(ctx.MaleMotor.LastBlockingCollider));

                // Clear dynamic blocker before grace timeout -> Male resumes and reaches MaleDen_UnfinishedBay.
                Object.DestroyImmediate(dynamicBlocker);

                float waitResume = 12.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.DenResting && waitResume > 0f)
                {
                    waitResume -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.DenResting, ctx.MaleBehavior.CurrentState);
                Assert.IsTrue(ctx.MaleBehavior.IsAtDen(), "Male must resume and reach den once dynamic blocker clears.");

                // Part B: Persistent player block past dynamicBlockGraceSeconds must trigger BlockedDynamicTimeout -> ReturnToDenFailed.
                fastMale.dynamicBlockGraceSeconds = 0.65f;
                ctx.MaleMotor.ConfigureProfile(fastMale);

                float waitSecondPatrol = 10.0f;
                while (!ctx.MaleBehavior.IsDwellingAtPatrolWaypoint && waitSecondPatrol > 0f)
                {
                    waitSecondPatrol -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsTrue(ctx.MaleBehavior.IsDwellingAtPatrolWaypoint);

                Vector3 mPos2 = ctx.MaleBehavior.transform.position;
                TeleportObserver(ctx.ObserverRoot, new Vector3(mPos2.x + 1.0f, -50.0f, mPos2.z));
                ctx.MaleSensor.EvaluateNow();
                float waitSecondRetreat = 1.5f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.CautiousRetreat && waitSecondRetreat > 0f)
                {
                    waitSecondRetreat -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaMaleBehaviorState.CautiousRetreat, ctx.MaleBehavior.CurrentState);

                GameObject dynamicBlocker2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dynamicBlocker2.name = "ObserverBody";
                dynamicBlocker2.transform.position = laneBlockPos;
                dynamicBlocker2.transform.localScale = new Vector3(0.70f, 1.00f, 0.70f);
                var dynRb2 = dynamicBlocker2.AddComponent<Rigidbody>();
                dynRb2.isKinematic = false;
                dynRb2.useGravity = false;
                dynRb2.constraints = RigidbodyConstraints.FreezeAll;
                TeleportObserver(ctx.ObserverRoot, FarSafeObserverPos);
                ctx.MaleSensor.EvaluateNow();
                try
                {

                float waitTimeout = 8.0f;
                while (ctx.MaleBehavior.CurrentState != RemanenciaMaleBehaviorState.ReturnToDenFailed && waitTimeout > 0f)
                {
                    waitTimeout -= Time.deltaTime;
                    yield return null;
                }

                Assert.AreEqual(RemanenciaMaleBehaviorState.ReturnToDenFailed, ctx.MaleBehavior.CurrentState,
                    "Persistent dynamic blockage past dynamicBlockGraceSeconds must transition to ReturnToDenFailed (07.49C).");
                Assert.AreEqual(RemanenciaLocomotionOutcome.BlockedDynamicTimeout, ctx.MaleMotor.MovementOutcome);
                Assert.IsTrue(ctx.MaleMotor.IsBlocked);
                Assert.IsFalse(ctx.MaleMotor.IsMoving);
                Assert.IsFalse(ctx.MaleBehavior.IsAtDen());
                }
                finally
                {
                    if (dynamicBlocker2 != null) Object.DestroyImmediate(dynamicBlocker2);
                }
            }
            finally
            {
                ctx.MaleBehavior.SetTerritorialMode(false);
                TeleportObserver(ctx.ObserverRoot, ctx.SavedObserverPos, ctx.SavedObserverRot);
            }
        }

        private static void AssertZeroMaleOverlap(RemanenciaCreatureLocomotionMotor motor, string phase)
        {
            Vector3 snoutDir = -motor.transform.forward;
            snoutDir.y = 0f;
            if (snoutDir.sqrMagnitude < 1e-6f) snoutDir = Vector3.back;
            bool overlaps = motor.HasBlockingOverlapAtPose(motor.transform.position, snoutDir.normalized, out Collider col, out Vector3 pt);
            Assert.IsFalse(overlaps,
                $"Male body capsule overlapped '{(col != null ? col.name : "unknown")}' at {pt} during {phase} (pos={motor.transform.position}).");
        }
    }
}
#endif
