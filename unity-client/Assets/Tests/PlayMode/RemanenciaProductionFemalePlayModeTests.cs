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
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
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
            Transform observerRoot = existingObserver != null ? existingObserver.root : null;
            Vector3 savedObserverPos = observerRoot != null ? observerRoot.position : Vector3.zero;
            Quaternion savedObserverRot = observerRoot != null ? observerRoot.rotation : Quaternion.identity;
            GameObject isolatedCamGo = null;

            try
            {
                Vector3 farPos = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);
                Transform activeObserverTransform;
                if (observerRoot != null)
                {
                    observerRoot.position = farPos;
                    activeObserverTransform = existingObserver;
                }
                else
                {
                    isolatedCamGo = new GameObject("TempProductionThreatObserverCam");
                    isolatedCamGo.tag = "MainCamera";
                    var cam = isolatedCamGo.AddComponent<Camera>();
                    cam.enabled = true;
                    isolatedCamGo.transform.position = farPos;
                    sensor.SetObserverTarget(isolatedCamGo.transform, isolatedCamGo.transform);
                    activeObserverTransform = isolatedCamGo.transform;
                }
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

                // Trigger qualifying observer threat along Supply Storage aisle
                Vector3 threatPos = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(-0.30f, 1.4f, 0f);
                if (observerRoot != null) observerRoot.position = threatPos;
                else activeObserverTransform.position = threatPos;
                sensor.NotifyIlluminated(true, threatPos);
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
                sensor.ClearExternalIllumination();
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
        public IEnumerator ProductionFemale_VisualValidation_CapturesAndLogsFullCycle()
        {
            string capDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\0748d_captures";
            System.IO.Directory.CreateDirectory(capDir);

            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>();
            Assert.IsNotNull(bootstrap);
            RemanenciaFemaleScavengingBehavior scav = bootstrap.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = bootstrap.FemaleCarryBehavior;
            RemanenciaFemaleEvasiveBehavior evasive = bootstrap.FemaleEvasiveBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreaturePerceptionSensor sensor = bootstrap.FemalePerceptionSensor;
            GameObject fragment = GameObject.Find("Remanencia_Fauna_ScavengedFragment_01");

            var camGo = new GameObject("ValidationCaptureCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;
            cam.enabled = false;

            var obsGo = new GameObject("ValidationIsolatedObserver");
            obsGo.tag = "MainCamera";
            var obsCam = obsGo.AddComponent<Camera>();
            obsCam.enabled = true;
            obsGo.transform.position = bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(0f, 1.6f, -35.0f);
            sensor.SetObserverTarget(obsGo.transform, obsGo.transform);
            sensor.EvaluateNow();

            try
            {
                // 1. Capture at Supply Storage Den
                CaptureProductionShot(cam, System.IO.Path.Combine(capDir, "01_supply_storage_den.png"),
                    bootstrap.BoundAnchors.FemaleDenSupplyStorage.position + new Vector3(-0.85f, 0.75f, -1.15f),
                    carry.transform.position + Vector3.up * 0.15f);

                bool capF1 = false;
                bool capCarry = false;
                RemanenciaFemaleScavengingState lastState = scav.CurrentState;
                Debug.Log($"[07.48D] Initial State={lastState}, Evasive={evasive.CurrentState}");

                float wDone = 40.0f;
                while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wDone > 0f)
                {
                    if (scav.CurrentState != lastState)
                    {
                        lastState = scav.CurrentState;
                        Debug.Log($"[07.48D] State->{lastState} | Evasive={evasive.CurrentState} | Sweeps={scav.ForagingSweepCount} | Visited={scav.ForagingPointsVisitedCount} | Searches={scav.DiscoverySearchCount} | Pickups={carry.PickupAttachCount} | Drops={carry.DropDetachCount} | Carrying={carry.IsCarrying} | OwningLoco={scav.IsOwningLocomotion}");
                    }

                    if (!capF1 && scav.CurrentState == RemanenciaFemaleScavengingState.MovingToForagingPoint &&
                        Vector2.Distance(
                            new Vector2(carry.transform.position.x, carry.transform.position.z),
                            new Vector2(bootstrap.BoundAnchors.FemalePassageF1.position.x, bootstrap.BoundAnchors.FemalePassageF1.position.z)) <= 0.45f)
                    {
                        capF1 = true;
                        CaptureProductionShot(cam, System.IO.Path.Combine(capDir, "02_f1_passage_traversal.png"),
                            bootstrap.BoundAnchors.FemalePassageF1.position + new Vector3(-1.10f, 0.65f, -0.85f),
                            carry.transform.position + Vector3.up * 0.15f);
                    }

                    if (!capCarry && scav.CurrentState == RemanenciaFemaleScavengingState.ReturningToDen && carry.IsCarrying)
                    {
                        capCarry = true;
                        CaptureProductionShot(cam, System.IO.Path.Combine(capDir, "03_carrying_fragment.png"),
                            carry.transform.position + new Vector3(0.65f, 0.55f, -0.85f),
                            carry.transform.position + Vector3.up * 0.12f);
                    }

                    wDone -= Time.deltaTime;
                    yield return null;
                }

                yield return new WaitForSeconds(0.45f);
                CaptureProductionShot(cam, System.IO.Path.Combine(capDir, "04_deposited_at_cache.png"),
                    bootstrap.ProductionDenCachePoint.position + new Vector3(0.85f, 0.70f, -0.95f),
                    fragment.transform.position + Vector3.up * 0.05f);

                Debug.Log($"[07.48D] Final State={scav.CurrentState} | Evasive={evasive.CurrentState} | Sweeps={scav.ForagingSweepCount} | Visited={scav.ForagingPointsVisitedCount} | Searches={scav.DiscoverySearchCount} | Pickups={carry.PickupAttachCount} | Drops={carry.DropDetachCount} | Completed={scav.HasCompletedCycle} | Carrying={carry.IsCarrying} | OwningLoco={scav.IsOwningLocomotion}");
                Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
                Assert.IsTrue(scav.HasCompletedCycle);
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(obsGo);
            }
        }

        private static void CaptureProductionShot(Camera cam, string filePath, Vector3 camPos, Vector3 lookAt)
        {
            const int w = 960;
            const int h = 540;
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            RenderTexture prev = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            System.IO.File.WriteAllBytes(filePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
#endif
