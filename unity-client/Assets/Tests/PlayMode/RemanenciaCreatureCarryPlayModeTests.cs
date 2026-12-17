#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MyVirtualCommunity.PlayModeTests
{
    public sealed class RemanenciaCreatureCarryPlayModeTests
    {
        private const string BehaviorLabScenePath = "Assets/Scenes/Dev/RemanenciaCreatureBehaviorLab.unity";

        [UnityTest]
        public IEnumerator CarryEnvelope_Diagnostic_SamplesFullCarryLoopAndFitsSphere()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();
            GameObject remnant = harness.LabRemnant;
            MeshFilter[] meshFilters = remnant.GetComponentsInChildren<MeshFilter>(includeInactive: false);
            RemanenciaCreatureMovementProfile originalProfile = motor.Profile.Clone();

            try
            {
                RemanenciaCreatureMovementProfile sampleProfile = motor.Profile.Clone();
                sampleProfile.carryCargoLocalOffset = new Vector3(0f, 0.240f, -0.336f);
                sampleProfile.carryCargoRadius = 0.180f;
                motor.ConfigureProfile(sampleProfile);

                carry.transform.position = remnant.transform.position + new Vector3(0f, 0f, 0.42f);
                carry.transform.rotation = Quaternion.identity;
                motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                Assert.IsTrue(carry.TryBeginPickup(remnant), "Pickup must begin before sampling the carry envelope.");

                float pickupTimeout = 4.0f;
                while ((carry.IsPickingUp || driver.IsPlayingOneShot) && pickupTimeout > 0f)
                {
                    pickupTimeout -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsTrue(carry.IsCarrying, "The remnant must be attached before sampling CarryLoop.");
                Assert.AreSame(carry.MouthCarrySocket, remnant.transform.parent);
                driver.SetCarrySafeIdlePose();
                Assert.AreEqual(RemanenciaCreatureAnimationDriver.CarryLoopHash,
                    anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex).shortNameHash);
                Assert.AreEqual(0f, anim.speed, 1e-5f);

                const int sampleIntervals = 80;
                var rootLocalPoints = new List<Vector3>(Mathf.Max(1, meshFilters.Length) * 2048 * (sampleIntervals + 1));
                Vector3 min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
                Vector3 max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
                Vector3 snoutDir = -motor.transform.forward;
                snoutDir.y = 0f;
                snoutDir.Normalize();
                Vector3 currentCenterWorld = RemanenciaCreatureLocomotionMotor.ComputeCargoSphereWorld(
                    motor.transform.position, snoutDir, motor.Profile);
                Vector3 currentCenterLocal = motor.transform.InverseTransformPoint(currentCenterWorld);
                float currentCenterMaxDistance = 0f;
                float baseFrameMaxDistance = 0f;
                float maxDistanceTime = 0f;
                Vector3 farthestRootLocal = Vector3.zero;
                int farthestVertexIndex = -1;
                int totalVertexCount = 0;

                for (int sample = 0; sample <= sampleIntervals; sample++)
                {
                    float normalizedTime = sample / (float)sampleIntervals;
                    anim.Play(RemanenciaCreatureAnimationDriver.CarryLoopFullPathHash,
                        RemanenciaCreatureAnimationDriver.BaseLayerIndex, normalizedTime);
                    anim.Update(0f);
                    yield return null;

                    AnimatorStateInfo sampledState = anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex);
                    Assert.AreEqual(RemanenciaCreatureAnimationDriver.CarryLoopHash, sampledState.shortNameHash,
                        $"CarryLoop state was not sampled at normalized time {normalizedTime:F3}.");

                    int sampleVertexIndex = 0;
                    for (int meshIndex = 0; meshIndex < meshFilters.Length; meshIndex++)
                    {
                        MeshFilter meshFilter = meshFilters[meshIndex];
                        if (meshFilter == null || meshFilter.sharedMesh == null || !meshFilter.sharedMesh.isReadable) continue;
                        Vector3[] vertices = meshFilter.sharedMesh.vertices;
                        for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
                        {
                            Vector3 world = meshFilter.transform.TransformPoint(vertices[vertexIndex]);
                            Vector3 rootLocal = motor.transform.InverseTransformPoint(world);
                            rootLocalPoints.Add(rootLocal);
                            min = Vector3.Min(min, rootLocal);
                            max = Vector3.Max(max, rootLocal);

                            float currentDistance = Vector3.Distance(rootLocal, currentCenterLocal);
                            if (currentDistance > currentCenterMaxDistance)
                            {
                                currentCenterMaxDistance = currentDistance;
                                maxDistanceTime = normalizedTime;
                                farthestRootLocal = rootLocal;
                                farthestVertexIndex = sampleVertexIndex;
                            }
                            if (sample == 0) baseFrameMaxDistance = Mathf.Max(baseFrameMaxDistance, currentDistance);
                            sampleVertexIndex++;
                            totalVertexCount++;
                        }
                    }
                }

                Assert.Greater(totalVertexCount, 0, "Expected readable remnant mesh vertices across the carry cycle.");

                Vector3 aabbCenter = (min + max) * 0.5f;
                float aabbRadius = 0f;
                float ritterRadius = 0f;
                Vector3 ritterCenter = ComputeRitterEnclosingSphere(rootLocalPoints, out ritterRadius);
                Vector3 candidateCenter = new Vector3(-0.090f, 0.261f, -0.309f);
                float candidateMaxDistance = 0f;
                foreach (Vector3 point in rootLocalPoints)
                {
                    aabbRadius = Mathf.Max(aabbRadius, Vector3.Distance(point, aabbCenter));
                    candidateMaxDistance = Mathf.Max(candidateMaxDistance, Vector3.Distance(point, candidateCenter));
                }

                TestContext.WriteLine($"CarryLoop samples: {sampleIntervals + 1}; vertices sampled: {totalVertexCount}; unique mesh vertices per frame: {totalVertexCount / (sampleIntervals + 1)}");
                TestContext.WriteLine($"Current profile center in root-local coordinates: {currentCenterLocal:F6}; configured radius: {motor.Profile.carryCargoRadius:F6} m");
                TestContext.WriteLine($"Frozen first frame max distance: {baseFrameMaxDistance:F6} m");
                TestContext.WriteLine($"Full cycle max distance from current center: {currentCenterMaxDistance:F6} m at normalizedTime={maxDistanceTime:F3}; vertexIndex={farthestVertexIndex}; farthestRootLocal={farthestRootLocal:F6}");
                TestContext.WriteLine($"Root-local AABB min={min:F6}; max={max:F6}; AABB center={aabbCenter:F6}; enclosing radius from AABB center={aabbRadius:F6} m");
                TestContext.WriteLine($"Ritter enclosing sphere center={ritterCenter:F6}; radius={ritterRadius:F6} m");
                TestContext.WriteLine($"Candidate fixed center={candidateCenter:F6}; full-cycle max distance={candidateMaxDistance:F6} m; radius=0.180000 m; clearance={0.180f - candidateMaxDistance:F6} m");
                TestContext.WriteLine($"Current center delta from AABB center: {currentCenterLocal - aabbCenter:F6}");

                Assert.Greater(currentCenterMaxDistance, motor.Profile.carryCargoRadius,
                    "Diagnostic did not reproduce the known full-cycle envelope underfit; compare the sampling state and original focused-test failure.");
                Assert.LessOrEqual(candidateMaxDistance, 0.180f,
                    "Candidate root-local cargo sphere must contain every sampled CarryLoop fragment vertex before it is used by the live turn test.");
            }
            finally
            {
                if (carry != null) carry.ResetCarryState();
                if (motor != null && originalProfile != null) motor.ConfigureProfile(originalProfile);
            }
        }

        [UnityTest]
        public IEnumerator CarrySafeIdlePose_RemainsStableDuringLongWait_ResumesMovement_AndKeepsCargoRootAlignedDuringTurn()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();
            GameObject remnant = harness.LabRemnant;
            MeshFilter[] meshFilters = remnant.GetComponentsInChildren<MeshFilter>(includeInactive: false);

            Assert.IsNotNull(carry);
            Assert.IsNotNull(motor);
            Assert.IsNotNull(driver);
            Assert.IsNotNull(anim);
            Assert.IsNotNull(remnant);
            Assert.Greater(meshFilters.Length, 0, "Lab remnant must expose readable mesh geometry for cargo-pose stability checks.");
            RemanenciaCreatureMovementProfile originalProfile = motor.Profile.Clone();

            try
            {
                // Use the fixed root-local center measured by the full CarryLoop envelope diagnostic.
                // This remains test-only until the production collision profile is separately calibrated.
                RemanenciaCreatureMovementProfile carryProfile = motor.Profile.Clone();
                carryProfile.carryCargoLocalOffset = new Vector3(-0.090f, 0.261f, -0.309f);
                carryProfile.carryCargoRadius = 0.180f;
                motor.ConfigureProfile(carryProfile);

                carry.transform.position = remnant.transform.position + new Vector3(0f, 0f, 0.42f);
                carry.transform.rotation = Quaternion.identity;
                motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);

                Assert.IsTrue(carry.TryBeginPickup(remnant), "Pickup must begin before validating the carry-safe idle pose.");
                float pickupTimeout = 4.0f;
                while ((carry.IsPickingUp || driver.IsPlayingOneShot) && pickupTimeout > 0f)
                {
                    pickupTimeout -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsFalse(carry.IsPickingUp, "Pickup one-shot must finish before stationary carry validation.");
                Assert.IsTrue(carry.IsCarrying);
                Assert.AreSame(carry.MouthCarrySocket, remnant.transform.parent);
                Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);
                Assert.AreEqual(RemanenciaCreatureAnimationDriver.CarryLoopHash,
                    anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex).shortNameHash,
                    "Pickup completion must resolve directly to the carry-safe RC_Carry_Loop pose.");
                Assert.AreEqual(0f, anim.speed, 1e-5f,
                    "Animator must be paused while carrying and stationary.");

                AnimatorStateInfo idleStart = anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex);
                float baselineCargoDistance = ComputeCargoSphereMaxVertexDistance(motor, meshFilters);
                Assert.Greater(baselineCargoDistance, 0f);

                // Wait longer than the three-second authored IdleAlert cycle and the motor's
                // dynamic-blocker grace period. The attached fragment must remain on the same
                // stable CarryLoop frame indefinitely rather than entering IdleAlert scanning.
                float stationaryWait = 3.35f;
                int stationarySamples = 0;
                while (stationaryWait > 0f)
                {
                    AnimatorStateInfo current = anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex);
                    Assert.AreEqual(RemanenciaCreatureAnimationDriver.CarryLoopHash, current.shortNameHash,
                        "A stationary carried remnant must never fall back to RC_Idle_Alert_Loop.");
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);
                    Assert.AreEqual(0f, anim.speed, 1e-5f);
                    Assert.AreEqual(idleStart.normalizedTime, current.normalizedTime, 1e-4f,
                        "Carry-safe idle animation time must remain frozen during prolonged waits.");
                    Assert.AreSame(carry.MouthCarrySocket, remnant.transform.parent);
                    Assert.Less(Vector3.Distance(remnant.transform.localPosition, carry.CalibratedLocalPosition), 0.002f);
                    Assert.LessOrEqual(
                        Mathf.Abs(ComputeCargoSphereMaxVertexDistance(motor, meshFilters) - baselineCargoDistance),
                        1e-4f,
                        "Stationary carry geometry must remain unchanged relative to the root-local cargo sphere.");

                    stationarySamples++;
                    stationaryWait -= Time.deltaTime;
                    yield return null;
                }
                Assert.Greater(stationarySamples, 30, "Expected continuous carry-safe stationary samples over the prolonged wait.");

                // A startle/head-recoil one-shot is unsafe while the remnant is attached.
                Assert.IsFalse(motor.TriggerStartle(1.0f));
                Assert.IsFalse(driver.PlayStartle(1.0f));
                Assert.IsFalse(driver.PlayTurnLeft90(1.0f));
                Assert.IsFalse(driver.PlayTurnRight90(1.0f));

                // Reissuing ground movement must resume the existing CarryLoop from the paused pose.
                Vector3 shortDestination = carry.transform.position - carry.transform.forward * 0.65f;
                motor.MoveTo(shortDestination, RemanenciaCreatureGait.Walk);
                Assert.IsTrue(motor.IsMoving);
                Assert.Greater(anim.speed, 0f, "CarryLoop must resume when ground movement is commanded.");
                Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);

                motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                Assert.IsFalse(motor.IsMoving);
                Assert.AreEqual(0f, anim.speed, 1e-5f,
                    "Stopping ground carry must return to the paused carry-safe pose.");
                Assert.AreEqual(RemanenciaCreatureAnimationDriver.CarryLoopHash,
                    anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex).shortNameHash);

                // Carry turns rotate the creature root, not the head-leading turn clip. This keeps
                // the socket, carried mesh, and root-local cargo-sphere center aligned together.
                float turnBaselineDistance = ComputeCargoSphereMaxVertexDistance(motor, meshFilters);
                Vector3 snoutBeforeTurn = -carry.transform.forward;
                Assert.IsTrue(motor.TriggerTurnLeft90(1.0f));
                Assert.IsTrue(motor.IsCarryTurning);
                Assert.IsFalse(driver.IsPlayingOneShot,
                    "A carried turn must not dispatch the head-leading RC_Turn_Left_90 one-shot.");

                float turnTimeout = 3.0f;
                int turnSamples = 0;
                float turnAnimationStart = anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex).normalizedTime;
                float turnAnimationMaxNormalizedTime = turnAnimationStart;
                float turnAnimationMaxDistance = 0f;
                while (motor.IsCarryTurning && turnTimeout > 0f)
                {
                    Assert.Greater(anim.speed, 0f,
                        "Stabilized CarryLoop should keep the paws stepping during a carried root turn.");
                    AnimatorStateInfo turnState = anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex);
                    // The motor deliberately resets CarryLoop to normalizedTime 0 when the root turn
                    // completes and the safe stationary pose is restored. Capture advancement while
                    // the turn is active rather than inspecting the reset state after completion.
                    turnAnimationMaxNormalizedTime = Mathf.Max(turnAnimationMaxNormalizedTime, turnState.normalizedTime);
                    Assert.AreEqual(RemanenciaCreatureAnimationDriver.CarryLoopHash, turnState.shortNameHash);
                    Assert.AreSame(carry.MouthCarrySocket, remnant.transform.parent);
                    Assert.Less(Vector3.Distance(remnant.transform.localPosition, carry.CalibratedLocalPosition), 0.002f);
                    float currentCargoDistance = ComputeCargoSphereMaxVertexDistance(motor, meshFilters);
                    turnAnimationMaxDistance = Mathf.Max(turnAnimationMaxDistance, currentCargoDistance);
                    Assert.LessOrEqual(currentCargoDistance, motor.Profile.carryCargoRadius,
                        "Animated carry vertices must remain inside the physical cargo sphere throughout the root turn.");

                    turnSamples++;
                    turnTimeout -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsFalse(motor.IsCarryTurning, "Carry root turn must finish before timeout.");
                Assert.Greater(turnSamples, 5, "Expected frame-by-frame samples during the carried root turn.");
                float signedTurn = Vector3.SignedAngle(snoutBeforeTurn, -carry.transform.forward, Vector3.up);
                Assert.AreEqual(90f, signedTurn, 1.0f,
                    "Carry-safe root turn must preserve the established left-turn direction and angle.");
                Assert.IsTrue(carry.IsCarrying);
                Assert.Greater(turnAnimationMaxNormalizedTime, turnAnimationStart + 0.001f,
                    "CarryLoop should advance while the body performs its collision-validated root turn, before completion restores the frame-zero safe pose.");
                Assert.Greater(turnAnimationMaxDistance, 0f);
                Assert.LessOrEqual(turnAnimationMaxDistance, motor.Profile.carryCargoRadius,
                    "The maximum animated turn pose must remain within the physical cargo sphere.");
                Assert.AreEqual(0f, anim.speed, 1e-5f,
                    "Carry animation must pause again after the root turn finishes.");
                Assert.AreEqual(0f,
                    anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex).normalizedTime,
                    1e-3f,
                    "After the turn, the stationary carry-safe pose must be restored to its stable first frame.");

                // The same stationary pose must remain stable after rotation as well.
                yield return new WaitForSeconds(0.35f);
                Assert.AreEqual(RemanenciaCreatureAnimationDriver.CarryLoopHash,
                    anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex).shortNameHash);
                Assert.AreEqual(0f, anim.speed, 1e-5f);
                Assert.LessOrEqual(
                    Mathf.Abs(ComputeCargoSphereMaxVertexDistance(motor, meshFilters) - turnBaselineDistance),
                    1e-4f);

                Assert.IsTrue(carry.ReleaseRemnant(), "Drop must remain available after the carry-safe root turn.");
                float dropTimeout = 4.0f;
                while ((carry.IsDropping || driver.IsPlayingOneShot) && dropTimeout > 0f)
                {
                    dropTimeout -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsFalse(carry.IsDropping, "Drop one-shot must finish within timeout.");
                Assert.IsFalse(carry.IsCarrying, "The remnant must detach at the normal drop contact point.");
                Assert.AreEqual(RemanenciaCreatureAnimationDriver.IdleAlertHash,
                    anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex).shortNameHash,
                    "A completed drop must return to neutral IdleAlert, not resume the carry locomotion state.");
            }
            finally
            {
                if (carry != null)
                {
                    carry.ResetCarryState();
                }
                if (motor != null && originalProfile != null)
                {
                    motor.ConfigureProfile(originalProfile);
                }
            }
        }

        private static string GetCaptureDir()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "scratch", "creature_0746d1_verify", "playmode_captures"));
        }

        private IEnumerator LoadLab(Action<RemanenciaCreatureBehaviorLabHarness> onReady)
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                BehaviorLabScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;

            var harness = Object.FindFirstObjectByType<RemanenciaCreatureBehaviorLabHarness>();
            Assert.IsNotNull(harness, "BehaviorLab_Harness missing.");
            Assert.IsTrue(harness.InitializeLab(), "InitializeLab failed.");
            yield return null;
            onReady?.Invoke(harness);
        }

        [UnityTest]
        public IEnumerator Carry_PickupRejections_ContactTiming_AttachOnce_AndPreserveIdentity()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();
            GameObject remnant = harness.LabRemnant;

            Assert.IsNotNull(carry);
            Assert.IsNotNull(remnant);
            Assert.IsTrue(carry.IsInitialized);
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreEqual(0, carry.PickupAttachCount);

            Mesh originalMesh = remnant.GetComponent<MeshFilter>().sharedMesh;
            int originalInstanceId = remnant.GetInstanceID();

            // 1. Safe rejections: null target & out-of-range target
            Assert.IsFalse(carry.TryBeginPickup(null, out string nullReason));
            Assert.IsNotEmpty(nullReason);

            motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
            carry.transform.position = new Vector3(2.50f, 0f, 8.20f); // > 1.45 m away from z=5.55
            Assert.IsFalse(carry.TryBeginPickup(remnant, out string rangeReason));
            Assert.IsNotEmpty(rangeReason);
            Assert.IsFalse(carry.IsCarrying);

            // 2. Approach cleanly to bite stance ~0.42 m north of remnant
            Vector3 stancePos = remnant.transform.position + new Vector3(0f, 0f, 0.42f);
            motor.MoveTo(stancePos, RemanenciaCreatureGait.Walk);
            float moveWait = 8.0f;
            while (motor.IsMoving && moveWait > 0f)
            {
                moveWait -= Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(motor.IsMoving, "Female failed to walk to remnant.");

            // 3. Begin pickup -> verify RC_Pickup_Remnant plays and remnant is NOT attached before contact moment
            Assert.IsTrue(harness.TryPickupLabRemnant(out string startErr), startErr);
            Assert.IsTrue(carry.IsPickingUp);
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreEqual(RemanenciaCreatureOneShotAction.PickupRemnant, driver.ActiveOneShot);

            // Attempt second pickup while already picking up -> must reject safely
            Assert.IsFalse(carry.TryBeginPickup(remnant, out string midReject));
            Assert.IsNotEmpty(midReject);

            bool sawPreContactUnparented = false;
            bool attachedBeforeCompletion = false;
            float pickTimeout = 4.0f;
            while ((carry.IsPickingUp || driver.IsPlayingOneShot) && pickTimeout > 0f)
            {
                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == RemanenciaCreatureAnimationDriver.PickupRemnantHash && info.normalizedTime < 0.42f)
                {
                    Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent,
                        "Remnant must NOT be attached before the defined jaw contact moment.");
                    sawPreContactUnparented = true;
                }
                if (carry.IsCarrying && remnant.transform.parent == carry.MouthCarrySocket)
                {
                    attachedBeforeCompletion = true;
                }
                pickTimeout -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(sawPreContactUnparented, "Expected to observe pre-contact unparented frames during RC_Pickup_Remnant.");
            Assert.IsTrue(attachedBeforeCompletion, "Remnant should attach at contact before clip finishes.");
            Assert.IsFalse(carry.IsPickingUp);
            Assert.IsTrue(carry.IsCarrying);
            Assert.AreEqual(1, carry.PickupAttachCount, "Contact attach must execute exactly once.");
            Assert.AreEqual(remnant, carry.CarriedRemnant);
            Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
            Assert.Less(Vector3.Distance(remnant.transform.localPosition, carry.CalibratedLocalPosition), 0.002f);
            Assert.Less(Quaternion.Angle(remnant.transform.localRotation, Quaternion.Euler(carry.CalibratedLocalEulerAngles)), 0.5f);

            // Colliders disabled & Rigidbody kinematic while held; identity & mesh unchanged
            foreach (Collider c in remnant.GetComponentsInChildren<Collider>(true))
            {
                Assert.IsFalse(c.enabled, "Carried remnant collider must stay disabled so creature does not self-collide.");
            }
            var rb = remnant.GetComponent<Rigidbody>();
            if (rb != null) Assert.IsTrue(rb.isKinematic);
            Assert.AreEqual(originalInstanceId, remnant.GetInstanceID());
            Assert.AreEqual(originalMesh, remnant.GetComponent<MeshFilter>().sharedMesh);

            // Second pickup while carrying must reject safely
            Assert.IsFalse(carry.TryBeginPickup(remnant, out string alreadyCarrying));
            Assert.IsNotEmpty(alreadyCarrying);
            Assert.AreEqual(1, carry.PickupAttachCount);
        }

        [UnityTest]
        public IEnumerator Carry_Locomotion_TurnPreservesGrip_ReleaseRestoresPhysics_Reacquires_AndResetsCleanly()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();
            GameObject remnant = harness.LabRemnant;
            Vector3 initialRemnantPos = remnant.transform.position;

            // Speed up profile within safe limits while keeping full animation playback intact
            var carryProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            carryProfile.carrySpeed = 0.72f;
            carryProfile.walkSpeed = 0.85f;
            carryProfile.runSpeed = 2.20f;
            motor.ConfigureProfile(carryProfile);

            // Position & pick up remnant cleanly
            carry.transform.position = remnant.transform.position + new Vector3(0f, 0f, 0.42f);
            carry.transform.rotation = Quaternion.identity;
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            float tPick = 4.0f;
            while ((carry.IsPickingUp || driver.IsPlayingOneShot) && tPick > 0f)
            {
                tPick -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(carry.IsCarrying);
            Assert.IsTrue(motor.IsCarryGaitEnforced);

            // Command transport across two waypoints even requesting Run -> Motor MUST enforce CarryMove at carrySpeed!
            Vector3 wp1 = new Vector3(1.50f, 0f, 4.30f);
            Vector3 wp2 = new Vector3(-0.30f, 0f, 4.30f);
            motor.FollowWaypoints(new List<RemanenciaCreatureWaypoint>
            {
                RemanenciaCreatureWaypoint.Ground(wp1, RemanenciaCreatureGait.Run),
                RemanenciaCreatureWaypoint.Ground(wp2, RemanenciaCreatureGait.Walk),
            }, RemanenciaCreatureLocomotionState.IdleAlert);

            bool observedCarryAnimState = false;
            Vector3 prevFemalePos = carry.transform.position;
            float tMove = 8.0f;
            while (motor.IsMoving && tMove > 0f)
            {
                float step = Vector3.Distance(prevFemalePos, carry.transform.position);
                prevFemalePos = carry.transform.position;
                Assert.Less(step, 0.40f, "Carrying locomotion must be continuous without teleporting.");

                Assert.AreEqual(RemanenciaCreatureGait.Carry, motor.CurrentGait,
                    "LocomotionMotor must never allow Run gait while carrying the remnant.");
                Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);
                if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == RemanenciaCreatureAnimationDriver.CarryLoopHash)
                {
                    observedCarryAnimState = true;
                }

                // Remnant stays locked cleanly inside MouthCarrySocket with zero drift
                Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
                Assert.Less(Vector3.Distance(remnant.transform.localPosition, carry.CalibratedLocalPosition), 0.002f);

                tMove -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(observedCarryAnimState, "Animator must play RC_Carry_Loop during carrying transport.");
            Assert.Less(Vector3.Distance(carry.transform.position, wp2), 0.15f);

            // Turn 90 degrees while carrying -> grip & alignment must stay intact
            Vector3 fwdBeforeTurn = -carry.transform.forward;
            Assert.IsTrue(motor.TriggerTurnLeft90(1.25f));
            float tTurn = 4.0f;
            while (motor.IsCarryTurning && tTurn > 0f)
            {
                Assert.IsTrue(carry.IsCarrying);
                Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
                Assert.Less(Vector3.Distance(remnant.transform.localPosition, carry.CalibratedLocalPosition), 0.002f);
                tTurn -= Time.deltaTime;
                yield return null;
            }
            Assert.Greater(Mathf.Abs(Vector3.SignedAngle(fwdBeforeTurn, -carry.transform.forward, Vector3.up)), 75f,
                "Female should complete 90-degree turn while holding remnant.");
            Assert.IsTrue(carry.IsCarrying);
            Assert.IsFalse(motor.IsCarryTurning, "Carry root turn must finish before the carried remnant is released.");

            // Release remnant -> detaches once at contact time, preserves world location & restores physics/colliders
            Assert.IsTrue(harness.TryReleaseLabRemnant(out string relErr), relErr);
            Assert.IsTrue(carry.IsDropping);
            bool sawPreReleaseStillAttached = false;
            float tDrop = 4.0f;
            while ((carry.IsDropping || driver.IsPlayingOneShot) && tDrop > 0f)
            {
                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == RemanenciaCreatureAnimationDriver.DropRemnantHash && info.normalizedTime < 0.44f)
                {
                    Assert.IsTrue(carry.IsCarrying, "Remnant must remain held until RC_Drop_Remnant contact release.");
                    sawPreReleaseStillAttached = true;
                }
                tDrop -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(sawPreReleaseStillAttached);
            Assert.IsFalse(carry.IsDropping);
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsFalse(motor.IsCarryGaitEnforced);
            Assert.IsNull(carry.CarriedRemnant);
            Assert.AreEqual(1, carry.DropDetachCount);
            Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);

            // Verify remnant moved physically to new drop zone (> 2.5m from initial spawn) & colliders/Rigidbody restored
            Assert.Greater(Vector3.Distance(remnant.transform.position, initialRemnantPos), 2.5f,
                "Dropped remnant must remain at transported world location.");
            foreach (Collider c in remnant.GetComponentsInChildren<Collider>(true))
            {
                Assert.IsTrue(c.enabled, "Released remnant collider must be re-enabled.");
            }
            var rb = remnant.GetComponent<Rigidbody>();
            if (rb != null)
            {
                Assert.IsFalse(rb.isKinematic, "Released remnant Rigidbody must restore non-kinematic state cleanly.");
            }

            yield return new WaitForSeconds(0.25f);
            Assert.GreaterOrEqual(remnant.transform.position.y, -0.05f);
            Assert.LessOrEqual(remnant.transform.position.y, 0.35f);

            // Verify released remnant can be re-acquired by another pickup cleanly!
            Assert.IsTrue(carry.TryBeginPickup(remnant, out string reacquireErr), reacquireErr);
            float tRe = 4.0f;
            while ((carry.IsPickingUp || driver.IsPlayingOneShot) && tRe > 0f)
            {
                tRe -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(carry.IsCarrying);
            Assert.AreEqual(2, carry.PickupAttachCount);

            // Reset restores clean initial lab configuration
            harness.ResetScenario();
            yield return null;
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsFalse(carry.IsPickingUp);
            Assert.IsFalse(carry.IsDropping);
            Assert.IsFalse(motor.IsCarryGaitEnforced);
            Assert.Less(Vector3.Distance(remnant.transform.position, initialRemnantPos), 0.05f,
                "ResetScenario must restore BehaviorLab_RiemannRemnant to its initial lab location.");
        }

        [UnityTest]
        public IEnumerator Carry_MaleIndependence_AndCapture8VisualMoments()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaMaleTerritorialBehavior male = harness.MaleBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();
            GameObject remnant = harness.LabRemnant;

            string captureDir = GetCaptureDir();
            Directory.CreateDirectory(captureDir);

            Camera cam = harness.LabCamera;
            Assert.IsNotNull(cam);

            // Add a soft subtle camera-attached fill light during capture so jaw teeth & proximal tibia detail read clearly
            var fillLightGo = new GameObject("CarryCapture_FillLight");
            fillLightGo.transform.SetParent(cam.transform, false);
            var fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.intensity = 1.6f;
            fillLight.range = 8f;
            fillLight.shadows = LightShadows.None;

            var capturePaths = new List<string>();
            void CaptureShot(string fileName, Vector3 camPos, Vector3 lookAt)
            {
                cam.transform.position = camPos;
                cam.transform.rotation = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);
                var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                cam.Render();
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                cam.targetTexture = null;
                RenderTexture.active = prev;
                rt.Release();
                Object.DestroyImmediate(rt);
                string full = Path.Combine(captureDir, fileName);
                File.WriteAllBytes(full, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Assert.IsTrue(File.Exists(full));
                capturePaths.Add(full);
            }

            try
            {
                // Verify Male initial independence baseline
                Assert.IsFalse(male.IsTerritorialModeEnabled);
                RemanenciaMaleBehaviorState maleBefore = male.CurrentState;

                // 1. Approaching remnant
                Vector3 approachTarget = remnant.transform.position + new Vector3(0f, 0f, 0.38f);
                motor.MoveTo(approachTarget, RemanenciaCreatureGait.Walk);
                yield return new WaitForSeconds(0.55f);
                CaptureShot("01_female_approaching_remnant.png",
                    new Vector3(1.15f, 0.95f, 5.10f),
                    (carry.transform.position + remnant.transform.position) * 0.5f + Vector3.up * 0.12f);

                float wApp = 6.0f;
                while (motor.IsMoving && wApp > 0f)
                {
                    wApp -= Time.deltaTime;
                    yield return null;
                }

                // 2. Head lowered and jaw opening during pickup (around t ~ 0.30..0.38)
                Assert.IsTrue(carry.TryBeginPickup(remnant));
                while (carry.IsPickingUp)
                {
                    AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                    if (info.shortNameHash == RemanenciaCreatureAnimationDriver.PickupRemnantHash && info.normalizedTime >= 0.30f)
                    {
                        break;
                    }
                    yield return null;
                }
                Vector3 headFocus = carry.MouthCarrySocket.position;
                CaptureShot("02_pickup_jaw_opening.png",
                    headFocus + new Vector3(-0.46f, 0.20f, -0.34f),
                    headFocus + new Vector3(0f, -0.02f, -0.02f));

                // 3. Mouth contact and acquisition right after grip lock (around t ~ 0.52)
                while (carry.IsPickingUp && !carry.IsCarrying)
                {
                    yield return null;
                }
                yield return null;
                headFocus = carry.MouthCarrySocket.position;
                CaptureShot("03_mouth_contact_acquisition.png",
                    headFocus + new Vector3(-0.44f, 0.22f, -0.34f),
                    headFocus + new Vector3(0f, -0.02f, 0f));

                // Wait until pickup completes into neutral IdleAlert hold
                while (carry.IsPickingUp || driver.IsPlayingOneShot)
                {
                    yield return null;
                }
                yield return new WaitForSeconds(0.15f);

                // 4. Female holding remnant in neutral pose (close three-quarter view)
                headFocus = carry.MouthCarrySocket.position;
                CaptureShot("04_female_holding_neutral.png",
                    carry.transform.position + new Vector3(-0.62f, 0.42f, -0.78f),
                    headFocus + new Vector3(0f, -0.02f, 0.04f));

                // Confirm Male was NOT forced into carrying or altered by Female pickup
                Assert.IsNull(male.GetComponent<RemanenciaFemaleRemnantCarryBehavior>());
                Assert.AreNotEqual(RemanenciaCreatureLocomotionState.CarryMove,
                    male.GetComponent<RemanenciaCreatureAnimationDriver>().CurrentLocomotionState);
                Assert.AreNotEqual(maleBefore, RemanenciaMaleBehaviorState.Inactive);

                // 5. Transporting via RC_Carry_Loop across clear West ground lane
                Vector3 carryDest = new Vector3(0.40f, 0f, 4.40f);
                motor.MoveTo(carryDest, RemanenciaCreatureGait.Walk);
                yield return new WaitForSeconds(1.0f);
                CaptureShot("05_female_transporting_carry_loop.png",
                    carry.transform.position + new Vector3(-0.95f, 0.65f, -1.25f),
                    carry.transform.position + Vector3.up * 0.22f);

                float wCarry = 8.0f;
                while (motor.IsMoving && wCarry > 0f)
                {
                    wCarry -= Time.deltaTime;
                    yield return null;
                }

                // 6. Turning while holding remnant (capture mid-turn at ~50% through TriggerTurnLeft90)
                Assert.IsTrue(motor.TriggerTurnLeft90(1.0f));
                yield return new WaitForSeconds(0.45f);
                CaptureShot("06_female_turning_while_carrying.png",
                    carry.transform.position + new Vector3(-0.95f, 0.68f, -1.10f),
                    carry.transform.position + Vector3.up * 0.22f);
                while (motor.IsCarryTurning) yield return null;

                // 7. Releasing remnant (close-up during RC_Drop_Remnant right as jaw opens & detaches t ~ 0.54)
                Assert.IsTrue(carry.ReleaseRemnant());
                while (carry.IsDropping)
                {
                    AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                    if (info.shortNameHash == RemanenciaCreatureAnimationDriver.DropRemnantHash && info.normalizedTime >= 0.54f)
                    {
                        break;
                    }
                    yield return null;
                }
                Vector3 dropFocus = carry.MouthCarrySocket.position;
                CaptureShot("07_female_releasing_remnant.png",
                    dropFocus + new Vector3(-0.55f, 0.28f, -0.50f),
                    dropFocus + new Vector3(0f, -0.05f, 0f));

                while (carry.IsDropping || driver.IsPlayingOneShot) yield return null;
                yield return new WaitForSeconds(0.65f);

                // 8. Remnant resting cleanly at new location after release
                CaptureShot("08_remnant_resting_new_location.png",
                    remnant.transform.position + new Vector3(-0.95f, 0.72f, -1.10f),
                    (remnant.transform.position + carry.transform.position) * 0.5f + Vector3.up * 0.14f);

            Assert.AreEqual(8, capturePaths.Count);
            Assemble4x2ContactSheet(capturePaths.ToArray(), Path.Combine(captureDir, "contact_sheet_0746d_carry.png"));

            // Capture 7 additional 07.46D.1 carry-climb & transaction-safe release moments
            harness.ResetScenario();
            yield return null;
            var climbPaths = new List<string>();
            void CaptureClimbShot(string fileName, Vector3 camPos, Vector3 lookAt)
            {
                CaptureShot(fileName, camPos, lookAt);
                climbPaths.Add(Path.Combine(captureDir, fileName));
            }

            var fFast = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fFast.carrySpeed = 1.15f;
            fFast.carryClimbSpeed = 1.05f;
            fFast.walkSpeed = 1.35f;
            motor.ConfigureProfile(fFast);

            carry.transform.position = remnant.transform.position + new Vector3(0f, 0f, 0.38f);
            carry.transform.rotation = Quaternion.identity;
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            while (carry.IsPickingUp || driver.IsPlayingOneShot) yield return null;

            // 9. Holding before climbing
            CaptureClimbShot("09_female_holding_before_climb.png",
                carry.transform.position + new Vector3(-0.90f, 0.55f, -0.95f),
                carry.transform.position + Vector3.up * 0.20f);

            motor.FollowWaypoints(new List<RemanenciaCreatureWaypoint>
            {
                RemanenciaCreatureWaypoint.Ground(harness.Anchors.FemaleChaseBottomPosition, RemanenciaCreatureGait.Walk),
                RemanenciaCreatureWaypoint.Climb(harness.Anchors.FemaleChaseTopPosition, harness.Anchors.FemaleChaseWallFacingDirection),
                RemanenciaCreatureWaypoint.Ground(harness.Anchors.FemaleHideoutRoom201.position, RemanenciaCreatureGait.Walk),
            }, RemanenciaCreatureLocomotionState.IdleAlert);

            // 10. Transition into RC_Carry_Climb_Loop
            float wEnterClimb = 6.0f;
            while (!motor.IsClimbing && wEnterClimb > 0f)
            {
                wEnterClimb -= Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.15f);
            CaptureClimbShot("10_transition_carry_climb_loop.png",
                new Vector3(6.25f, 0.95f, 4.15f),
                carry.transform.position + Vector3.up * 0.20f);

            // 11. Midway through F-R1 while holding remnant
            float wMidClimb = 5.0f;
            while (carry.transform.position.y < 1.75f && wMidClimb > 0f)
            {
                wMidClimb -= Time.deltaTime;
                yield return null;
            }
            CaptureClimbShot("11_mid_fr1_carry_climb.png",
                new Vector3(6.45f, 2.05f, 4.05f),
                carry.transform.position + Vector3.up * 0.15f);

            // 12. Upper floor arrival with remnant still attached
            float wTop = 8.0f;
            while (motor.IsMoving && wTop > 0f)
            {
                wTop -= Time.deltaTime;
                yield return null;
            }
            CaptureClimbShot("12_upper_floor_carry_arrival.png",
                carry.transform.position + new Vector3(1.10f, 0.75f, -1.20f),
                carry.transform.position + Vector3.up * 0.22f);

            // 13. Protected drop transaction beginning (competing Startle rejected)
            Assert.IsTrue(carry.ReleaseRemnant());
            Assert.IsFalse(driver.PlayStartle(1.0f));
            yield return new WaitForSeconds(0.20f);
            CaptureClimbShot("13_protected_drop_transaction.png",
                carry.MouthCarrySocket.position + new Vector3(0.55f, 0.25f, -0.55f),
                carry.MouthCarrySocket.position);

            // 14. Detaching at contact without vertical snapping
            while (carry.IsCarrying && carry.IsDropping) yield return null;
            CaptureClimbShot("14_remnant_detach_no_snap.png",
                remnant.transform.position + new Vector3(0.55f, 0.25f, -0.55f),
                remnant.transform.position + Vector3.up * 0.05f);

            // 15. Resting naturally on upper floor
            while (carry.IsDropping || driver.IsPlayingOneShot) yield return null;
            yield return new WaitForSeconds(0.50f);
            CaptureClimbShot("15_remnant_resting_on_floor.png",
                remnant.transform.position + new Vector3(0.85f, 0.65f, -0.95f),
                (remnant.transform.position + carry.transform.position) * 0.5f + Vector3.up * 0.10f);

            Assemble4x2ContactSheet(climbPaths.ToArray(), Path.Combine(captureDir, "contact_sheet_0746d1_carry_climb.png"));
            }
            finally
            {
                Object.DestroyImmediate(fillLightGo);
            }
        }

        [UnityTest]
        public IEnumerator Carry_TransactionSafety_PickupAndDropInterruptions_BeforeAndAfterContact()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();
            GameObject remnant = harness.LabRemnant;

            carry.transform.position = remnant.transform.position + new Vector3(0f, 0f, 0.40f);
            carry.transform.rotation = Quaternion.identity;

            // A1. Pickup interruption BEFORE contact: competing one-shots rejected, contact still fires
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            Assert.IsTrue(driver.IsInProtectedTransaction);
            Assert.IsFalse(driver.PlayStartle(1.0f), "Startle must not replace active pickup.");
            Assert.IsFalse(driver.PlayTurnLeft90(1.0f), "TurnLeft90 must not replace active pickup.");
            Assert.IsFalse(driver.PlayTurnRight90(1.0f), "TurnRight90 must not replace active pickup.");
            while (carry.IsPickingUp || driver.IsPlayingOneShot) yield return null;
            Assert.IsTrue(carry.IsCarrying);
            Assert.AreEqual(1, carry.PickupAttachCount);

            // B. Drop interruption BEFORE contact: competing one-shot rejected, explicit cancel keeps remnant attached
            Assert.IsTrue(carry.ReleaseRemnant());
            Assert.IsTrue(driver.IsInProtectedTransaction);
            Assert.IsFalse(driver.PlayStartle(1.0f), "Startle must not replace active drop.");
            Assert.IsTrue(carry.CancelActiveTransaction());
            Assert.IsFalse(carry.IsDropping);
            Assert.IsTrue(carry.IsCarrying, "Cancelling drop before contact must retain remnant.");
            Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
            Assert.AreEqual(0, carry.DropDetachCount);

            // Now complete drop & verify post-contact interruption does NOT reattach or duplicate
            Assert.IsTrue(carry.ReleaseRemnant());
            while (carry.IsCarrying && carry.IsDropping) yield return null;
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreEqual(1, carry.DropDetachCount);
            carry.CancelActiveTransaction();
            Assert.IsFalse(carry.IsDropping);
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);
            Assert.AreEqual(1, carry.DropDetachCount);

            // A2. Explicit pickup cancellation BEFORE contact leaves remnant free and allows re-pickup
            carry.transform.position = remnant.transform.position + new Vector3(0f, 0f, 0.40f);
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsTrue(carry.CancelActiveTransaction());
            Assert.IsFalse(carry.IsPickingUp);
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);

            // Re-acquire after cancellation -> wait until AFTER contact -> cancel -> stays carrying
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            while (!carry.IsCarrying && carry.IsPickingUp) yield return null;
            Assert.IsTrue(carry.IsCarrying);
            carry.CancelActiveTransaction();
            Assert.IsFalse(carry.IsPickingUp);
            Assert.IsTrue(carry.IsCarrying);
            Assert.IsTrue(carry.GetComponent<RemanenciaCreatureLocomotionMotor>().IsCarryGaitEnforced);
            Assert.AreEqual(2, carry.PickupAttachCount);
        }

        [UnityTest]
        public IEnumerator Carry_ClimbFR1_UsesCarryClimbLoop_PreservesGrip_AndReleasePreservesWorldPose()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();
            GameObject remnant = harness.LabRemnant;

            var fFast = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fFast.carrySpeed = 1.25f;
            fFast.carryClimbSpeed = 1.15f;
            fFast.walkSpeed = 1.45f;
            motor.ConfigureProfile(fFast);

            carry.transform.position = remnant.transform.position + new Vector3(0f, 0f, 0.38f);
            carry.transform.rotation = Quaternion.identity;
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            float wPickB = 4.0f;
            while ((carry.IsPickingUp || driver.IsPlayingOneShot) && wPickB > 0f)
            {
                wPickB -= Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(carry.IsPickingUp, "Pickup completion timed out before scenario B evasion.");
            Assert.IsFalse(driver.IsPlayingOneShot, "Pickup one-shot timed out before scenario B evasion.");
            Assert.IsTrue(carry.IsCarrying);

            RemanenciaCreatureWaypoint climbWaypoint = RemanenciaCreatureWaypoint.Climb(
                harness.Anchors.FemaleChaseTopPosition,
                harness.Anchors.FemaleChaseWallFacingDirection);
            Assert.IsTrue(
                RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                    harness.FemaleRouteGraph,
                    carry.transform.position,
                    harness.Anchors.FemaleChaseBottomPosition,
                    RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult approachPlan,
                    requireCarryCompatible: true,
                    collisionValidator: motor,
                    followingClimbWaypoint: climbWaypoint),
                $"Carry climb approach route to F-R1 must be physically valid through F-P1: {approachPlan.DiagnosticMessage}");

            var climbRoute = new List<RemanenciaCreatureWaypoint>(approachPlan.Waypoints);
            climbRoute.Add(climbWaypoint);
            climbRoute.Add(RemanenciaCreatureWaypoint.Ground(harness.Anchors.FemaleHideoutRoom201.position, RemanenciaCreatureGait.Walk));
            motor.FollowWaypoints(climbRoute, RemanenciaCreatureLocomotionState.IdleAlert);

            bool observedCarryClimb = false;
            bool everSelectedPlainClimb = false;
            bool interruptedCarryClimbPose = false;
            float prevY = carry.transform.position.y;
            Vector3 prevPos = carry.transform.position;
            float timeout = 20.0f;

            while (motor.IsMoving && timeout > 0f)
            {
                float step = Vector3.Distance(prevPos, carry.transform.position);
                prevPos = carry.transform.position;
                Assert.Less(step, 0.45f, "Carry-climb movement must be continuous without teleportation.");

                if (motor.IsClimbing)
                {
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryClimb, driver.CurrentLocomotionState);
                    AnimatorStateInfo climbState = anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex);
                    if (climbState.shortNameHash == RemanenciaCreatureAnimationDriver.CarryClimbLoopHash &&
                        climbState.fullPathHash == RemanenciaCreatureAnimationDriver.CarryClimbLoopFullPathHash)
                    {
                        observedCarryClimb = true;
                        if (!interruptedCarryClimbPose)
                        {
                            // Interrupt a live climb once. The motor must freeze the selected
                            // CarryClimb pose, not switch to the ground CarryLoop idle pose.
                            motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                            Assert.IsFalse(motor.IsMoving);
                            Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryClimb, driver.CurrentLocomotionState);
                            Assert.AreEqual(RemanenciaCreatureAnimationDriver.CarryClimbLoopHash,
                                anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex).shortNameHash);
                            Assert.AreEqual(0f, anim.speed, 1e-5f,
                                "An interrupted vertical carry must hold its selected CarryClimb pose.");

                            motor.FollowWaypoints(new List<RemanenciaCreatureWaypoint>
                            {
                                climbWaypoint,
                                RemanenciaCreatureWaypoint.Ground(harness.Anchors.FemaleHideoutRoom201.position, RemanenciaCreatureGait.Walk),
                            }, RemanenciaCreatureLocomotionState.IdleAlert);
                            Assert.IsTrue(motor.IsMoving, "Reissuing the climb route must resume the interrupted CarryClimb pose.");
                            Assert.Greater(anim.speed, 0f, "CarryClimb animation must resume after the interruption is cleared.");
                            interruptedCarryClimbPose = true;
                        }
                    }
                    if (climbState.shortNameHash == RemanenciaCreatureAnimationDriver.ClimbUpHash)
                        everSelectedPlainClimb = true;
                    Assert.GreaterOrEqual(carry.transform.position.y, prevY - 0.02f, "Y must not decrease during upward climb.");
                    prevY = Mathf.Max(prevY, carry.transform.position.y);
                }

                Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
                Assert.Less(Vector3.Distance(remnant.transform.localPosition, carry.CalibratedLocalPosition), 0.002f);

                timeout -= Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(RemanenciaLocomotionOutcome.ReachedDestination, motor.MovementOutcome,
                $"Carry climb route must reach Room201 without blockage (outcome={motor.MovementOutcome}, blocker={motor.LastBlockingCollider?.name}).");
            Assert.IsTrue(observedCarryClimb, "Animator must play RC_Carry_Climb_Loop during F-R1 carry ascent.");
            Assert.IsTrue(interruptedCarryClimbPose, "The test must verify interruption and resumption of the CarryClimb pose.");
            Assert.IsFalse(everSelectedPlainClimb, "Ordinary RC_Climb_Up_Loop must NOT be selected while carrying.");
            Assert.GreaterOrEqual(carry.transform.position.y, 3.45f);
            Assert.IsTrue(carry.IsCarrying);

            // Release on upper floor -> preserves exact world pose at contact (no root-Y snap) & settles physically
            Assert.IsTrue(carry.ReleaseRemnant());
            while (carry.IsCarrying && carry.IsDropping) yield return null;
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);

            var rb = remnant.GetComponent<Rigidbody>();
            Assert.IsNotNull(rb);
            Assert.IsFalse(rb.isKinematic);
            Assert.IsTrue(rb.detectCollisions);
            Assert.Less(rb.linearVelocity.magnitude, 0.25f, "Release must not impart artificial velocity.");

            while (carry.IsDropping || driver.IsPlayingOneShot) yield return null;
            yield return new WaitForSeconds(0.45f);
            Assert.GreaterOrEqual(remnant.transform.position.y, 3.55f);
            Assert.LessOrEqual(remnant.transform.position.y, 3.95f);

            // Re-acquisition still works on upper floor
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            float wPickUpper = 4.0f;
            while ((carry.IsPickingUp || driver.IsPlayingOneShot) && wPickUpper > 0f)
            {
                wPickUpper -= Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(carry.IsPickingUp);
            Assert.IsFalse(driver.IsPlayingOneShot);
            Assert.IsTrue(carry.IsCarrying);
        }

        private static GameObject CreateRuntimeRemnantClone(GameObject template, Vector3 worldPos)
        {
            GameObject clone = Object.Instantiate(template, worldPos, template.transform.rotation);
            clone.name = "TempRuntimeRemnantClone";
            foreach (Collider c in clone.GetComponentsInChildren<Collider>(true))
            {
                if (c != null) c.enabled = true;
            }
            var rb = clone.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.detectCollisions = true;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            return clone;
        }

        [UnityTest]
        public IEnumerator Carry_Lifecycle_DestroyedTarget_PickupBeforeAfterContact_Carried_AndDropBeforeAfterContact()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();

            var runtimeClones = new List<GameObject>();
            try
            {
                // TEST A: Pickup target destroyed BEFORE contact -> cancels cleanly, next valid pickup succeeds
                GameObject cloneA = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(2.50f, 0f, 5.55f));
                runtimeClones.Add(cloneA);
                carry.transform.SetPositionAndRotation(new Vector3(2.50f, 0f, 5.95f), Quaternion.identity);

                Assert.IsTrue(carry.TryBeginPickup(cloneA));
                Assert.IsTrue(carry.IsPickingUp);
                Assert.IsTrue(driver.IsInProtectedTransaction);
                yield return new WaitForSeconds(0.15f);
                Object.Destroy(cloneA);
                yield return null;
                yield return null;

                Assert.IsFalse(carry.IsPickingUp, "IsPickingUp must clear when target is destroyed before contact.");
                Assert.IsFalse(carry.IsCarrying);
                Assert.IsNull(carry.CarriedRemnant);
                Assert.IsFalse(motor.IsCarryGaitEnforced);
                Assert.IsFalse(driver.IsInProtectedTransaction, "Protected transaction lock must release when pickup target is destroyed.");
                Assert.AreEqual(0, carry.PickupAttachCount);

                // Verify a new valid remnant can be acquired immediately
                GameObject cloneB = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(2.50f, 0f, 5.55f));
                runtimeClones.Add(cloneB);
                Assert.IsTrue(carry.TryBeginPickup(cloneB));

                // TEST B: Pickup target destroyed AFTER contact, BEFORE pickup clip completes -> recovers without crash
                float wContact = 3.0f;
                while (!carry.IsCarrying && carry.IsPickingUp && wContact > 0f)
                {
                    wContact -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsTrue(carry.IsCarrying, "Expected cloneB contact attachment.");
                Assert.IsTrue(carry.IsPickingUp, "Expected pickup animation still completing immediately after contact.");
                Object.Destroy(cloneB);
                yield return null;
                yield return null;

                Assert.IsFalse(carry.IsPickingUp);
                Assert.IsFalse(carry.IsCarrying, "Carry state must clear if attached object is destroyed mid-pickup.");
                Assert.IsNull(carry.CarriedRemnant);
                Assert.IsFalse(motor.IsCarryGaitEnforced);
                Assert.IsFalse(driver.IsInProtectedTransaction);

                // TEST C: Carried target destroyed while actively transporting with CarryMove -> stops & exits carry mode
                GameObject cloneC = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(2.50f, 0f, 5.55f));
                runtimeClones.Add(cloneC);
                Assert.IsTrue(carry.TryBeginPickup(cloneC));
                while (carry.IsPickingUp || driver.IsPlayingOneShot) yield return null;
                Assert.IsTrue(carry.IsCarrying);

                motor.MoveTo(new Vector3(0.50f, 0f, 4.30f), RemanenciaCreatureGait.Walk);
                yield return new WaitForSeconds(0.20f);
                Assert.IsTrue(motor.IsMoving);
                Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);

                Object.Destroy(cloneC);
                yield return null;
                yield return null;

                Assert.IsFalse(carry.IsCarrying);
                Assert.IsNull(carry.CarriedRemnant);
                Assert.IsFalse(motor.IsCarryGaitEnforced);
                Assert.IsFalse(motor.IsMoving, "Motor must stop carry locomotion immediately when carried object disappears.");
                Assert.AreNotEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);

                // TEST D: Drop target destroyed BEFORE release contact -> cancels cleanly without incrementing DropDetachCount
                GameObject cloneD = CreateRuntimeRemnantClone(harness.LabRemnant, carry.transform.position + new Vector3(0f, 0f, -0.40f));
                runtimeClones.Add(cloneD);
                Assert.IsTrue(carry.TryBeginPickup(cloneD));
                while (carry.IsPickingUp || driver.IsPlayingOneShot) yield return null;
                Assert.IsTrue(carry.IsCarrying);

                int detachBeforeD = carry.DropDetachCount;
                Assert.IsTrue(carry.ReleaseRemnant());
                Assert.IsTrue(carry.IsDropping);
                Assert.IsTrue(driver.IsInProtectedTransaction);
                yield return new WaitForSeconds(0.12f);
                Object.Destroy(cloneD);
                yield return null;
                yield return null;

                Assert.IsFalse(carry.IsDropping);
                Assert.IsFalse(carry.IsCarrying);
                Assert.IsNull(carry.CarriedRemnant);
                Assert.IsFalse(motor.IsCarryGaitEnforced);
                Assert.IsFalse(driver.IsInProtectedTransaction);
                Assert.AreEqual(detachBeforeD, carry.DropDetachCount, "Destroyed target before drop contact must NOT increment DropDetachCount.");

                // TEST E: Already-detached target destroyed AFTER release contact while drop clip is finishing
                GameObject cloneE = CreateRuntimeRemnantClone(harness.LabRemnant, carry.transform.position + new Vector3(0f, 0f, -0.40f));
                runtimeClones.Add(cloneE);
                Assert.IsTrue(carry.TryBeginPickup(cloneE));
                while (carry.IsPickingUp || driver.IsPlayingOneShot) yield return null;
                Assert.IsTrue(carry.IsCarrying);

                int detachBeforeE = carry.DropDetachCount;
                Assert.IsTrue(carry.ReleaseRemnant());
                float wDropContact = 3.0f;
                while (carry.IsCarrying && carry.IsDropping && wDropContact > 0f)
                {
                    wDropContact -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsFalse(carry.IsCarrying, "Expected cloneE detachment at contact.");
                Assert.IsTrue(carry.IsDropping, "Drop animation should still be finishing after contact.");
                Assert.AreEqual(detachBeforeE + 1, carry.DropDetachCount);

                Object.Destroy(cloneE);
                float wDropEnd = 3.0f;
                while ((carry.IsDropping || driver.IsPlayingOneShot) && wDropEnd > 0f)
                {
                    wDropEnd -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsFalse(carry.IsDropping);
                Assert.IsFalse(carry.IsCarrying);
                Assert.IsFalse(driver.IsInProtectedTransaction);
                Assert.AreEqual(detachBeforeE + 1, carry.DropDetachCount, "Destroying already-detached object must not duplicate DropDetachCount.");
                Assert.AreNotEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);
                Assert.GreaterOrEqual(anim.GetCurrentAnimatorStateInfo(0).shortNameHash != 0 ? 1 : 0, 1);
            }
            finally
            {
                foreach (GameObject c in runtimeClones)
                {
                    if (c != null) Object.DestroyImmediate(c);
                }
            }
        }

        [UnityTest]
        public IEnumerator Carry_Lifecycle_AnimatorControllerRemoved_WatchdogRecovery_ResetDisable_AndCaptures()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();
            RuntimeAnimatorController originalController = anim.runtimeAnimatorController;
            GameObject remnant = harness.LabRemnant;

            string vDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "scratch", "creature_0746d2_verify"));
            Directory.CreateDirectory(vDir);
            Camera cam = harness.LabCamera;

            void CaptureVerifyShot(string fileName, Vector3 camPos, Vector3 lookAt)
            {
                if (cam == null) return;
                cam.transform.position = camPos;
                cam.transform.rotation = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);
                var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                cam.Render();
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                cam.targetTexture = null;
                RenderTexture.active = prev;
                rt.Release();
                Object.DestroyImmediate(rt);
                File.WriteAllBytes(Path.Combine(vDir, fileName), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            try
            {
                carry.transform.SetPositionAndRotation(remnant.transform.position + new Vector3(0f, 0f, 0.38f), Quaternion.identity);

                // TEST F1: Controller removed BEFORE pickup contact -> object free; restore controller -> retry succeeds
                Assert.IsTrue(carry.TryBeginPickup(remnant));
                yield return new WaitForSeconds(0.10f);
                anim.runtimeAnimatorController = null;
                yield return null;
                yield return null;

                Assert.IsFalse(carry.IsPickingUp);
                Assert.IsFalse(carry.IsCarrying);
                Assert.IsFalse(motor.IsCarryGaitEnforced);
                Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);
                Assert.IsFalse(driver.IsInProtectedTransaction);

                anim.runtimeAnimatorController = originalController;
                driver.Initialize();
                yield return null;

                // Retry pickup after controller restore
                Assert.IsTrue(carry.TryBeginPickup(remnant));
                while (carry.IsPickingUp || driver.IsPlayingOneShot) yield return null;
                Assert.IsTrue(carry.IsCarrying);
                CaptureVerifyShot("01_pickup_after_recovery.png",
                    carry.transform.position + new Vector3(-0.85f, 0.55f, -0.95f),
                    carry.transform.position + Vector3.up * 0.20f);

                // TEST F2: Controller removed BEFORE drop contact -> remnant stays attached; restore controller -> drop proceeds
                Assert.IsTrue(carry.ReleaseRemnant());
                yield return new WaitForSeconds(0.08f);
                anim.runtimeAnimatorController = null;
                yield return null;
                yield return null;

                Assert.IsFalse(carry.IsDropping);
                Assert.IsTrue(carry.IsCarrying, "Controller loss before drop contact must retain attached remnant.");
                Assert.IsTrue(motor.IsCarryGaitEnforced);
                Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);

                anim.runtimeAnimatorController = originalController;
                driver.Initialize();
                yield return null;

                // TEST F3: Drop AFTER contact with controller removed -> remains detached cleanly
                int dropsBefore = carry.DropDetachCount;
                Assert.IsTrue(carry.ReleaseRemnant());
                while (carry.IsCarrying && carry.IsDropping) yield return null;
                Assert.IsFalse(carry.IsCarrying);
                Assert.AreEqual(dropsBefore + 1, carry.DropDetachCount);
                Assert.IsTrue(carry.IsDropping);

                anim.runtimeAnimatorController = null;
                yield return null;
                yield return null;
                Assert.IsFalse(carry.IsDropping);
                Assert.IsFalse(carry.IsCarrying);
                Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);
                Assert.AreEqual(dropsBefore + 1, carry.DropDetachCount);

                anim.runtimeAnimatorController = originalController;
                driver.Initialize();
                yield return null;

                // TEST G: Real emergency watchdog BEFORE contact (disable Animator evaluation while driver Update ticks)
                driver.SetPlaybackSpeed(4.0f);
                carry.transform.SetPositionAndRotation(remnant.transform.position + new Vector3(0f, 0f, 0.38f), Quaternion.identity);

                // G1: Pickup watchdog before contact
                int pickupsBeforeG = carry.PickupAttachCount;
                Assert.IsTrue(carry.TryBeginPickup(remnant));
                anim.enabled = false;
                float wg1 = 3.5f;
                while ((carry.IsPickingUp || driver.IsPlayingOneShot) && wg1 > 0f)
                {
                    wg1 -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsFalse(carry.IsPickingUp, "Emergency watchdog must conclude stuck pickup.");
                Assert.IsFalse(carry.IsCarrying, "Watchdog before pickup contact must never attach remnant.");
                Assert.AreEqual(pickupsBeforeG, carry.PickupAttachCount);
                Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);

                anim.enabled = true;
                driver.SetPlaybackSpeed(1.0f);
                yield return null;

                // Retry pickup after watchdog recovery -> succeeds cleanly
                Assert.IsTrue(carry.TryBeginPickup(remnant));
                while (carry.IsPickingUp || driver.IsPlayingOneShot) yield return null;
                Assert.IsTrue(carry.IsCarrying);

                // G2: Drop watchdog before contact -> keeps remnant attached
                driver.SetPlaybackSpeed(4.0f);
                int dropsBeforeG = carry.DropDetachCount;
                Assert.IsTrue(carry.ReleaseRemnant());
                anim.enabled = false;
                float wg2 = 3.5f;
                while ((carry.IsDropping || driver.IsPlayingOneShot) && wg2 > 0f)
                {
                    wg2 -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsFalse(carry.IsDropping, "Emergency watchdog must conclude stuck drop.");
                Assert.IsTrue(carry.IsCarrying, "Watchdog before drop contact must NOT detach remnant.");
                Assert.AreEqual(dropsBeforeG, carry.DropDetachCount);
                Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);

                anim.enabled = true;
                driver.SetPlaybackSpeed(1.0f);
                yield return null;

                // Retry drop after watchdog recovery -> succeeds & settles naturally on floor
                Assert.IsTrue(carry.ReleaseRemnant());
                while (carry.IsDropping || driver.IsPlayingOneShot) yield return null;
                yield return new WaitForSeconds(0.45f);
                Assert.IsFalse(carry.IsCarrying);
                Assert.AreEqual(dropsBeforeG + 1, carry.DropDetachCount);
                CaptureVerifyShot("02_drop_after_watchdog_recovery.png",
                    remnant.transform.position + new Vector3(-0.85f, 0.55f, -0.95f),
                    (remnant.transform.position + carry.transform.position) * 0.5f + Vector3.up * 0.10f);

                // TEST H: Component OnDisable mid-transaction + Harness ResetScenario mid-carry
                carry.transform.SetPositionAndRotation(remnant.transform.position + new Vector3(0f, 0f, 0.38f), Quaternion.identity);
                Assert.IsTrue(carry.TryBeginPickup(remnant));
                yield return new WaitForSeconds(0.10f);
                carry.enabled = false;
                yield return null;

                Assert.IsFalse(carry.IsPickingUp);
                Assert.IsFalse(carry.IsCarrying);
                Assert.IsFalse(motor.IsCarryGaitEnforced);
                Assert.IsFalse(driver.IsInProtectedTransaction);
                foreach (Collider c in remnant.GetComponentsInChildren<Collider>(true)) Assert.IsTrue(c.enabled);
                if (remnant.GetComponent<Rigidbody>() != null) Assert.IsFalse(remnant.GetComponent<Rigidbody>().isKinematic);

                carry.enabled = true;
                carry.Initialize();
                Assert.IsTrue(carry.TryBeginPickup(remnant));
                while (carry.IsPickingUp || driver.IsPlayingOneShot) yield return null;
                Assert.IsTrue(carry.IsCarrying);

                harness.ResetScenario();
                yield return null;
                Assert.IsFalse(carry.IsCarrying);
                Assert.IsFalse(carry.IsPickingUp);
                Assert.IsFalse(carry.IsDropping);
                Assert.IsFalse(motor.IsCarryGaitEnforced);
                Assert.IsFalse(driver.IsInProtectedTransaction);
                foreach (Collider c in remnant.GetComponentsInChildren<Collider>(true)) Assert.IsTrue(c.enabled);
                if (remnant.GetComponent<Rigidbody>() != null) Assert.IsFalse(remnant.GetComponent<Rigidbody>().isKinematic);
                CaptureVerifyShot("03_reset_clean_state.png",
                    new Vector3(1.10f, 0.95f, 4.90f),
                    (carry.transform.position + remnant.transform.position) * 0.5f + Vector3.up * 0.12f);
            }
            finally
            {
                anim.enabled = true;
                anim.runtimeAnimatorController = originalController;
                driver.SetPlaybackSpeed(1.0f);
                harness.ResetScenario();
            }
        }

        [UnityTest]
        public IEnumerator Carry_Lifecycle_AnimatorSpeedRecovery_OnControllerLoss_AndExplicitCancel()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaCreatureAnimationDriver driver = harness.FemaleCarryBehavior.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = driver.GetComponent<Animator>();
            RuntimeAnimatorController originalController = anim.runtimeAnimatorController;

            int cancelCount = 0;
            void OnCancelled(RemanenciaCreatureOneShotAction action, bool committed) => cancelCount++;
            driver.OnOneShotCancelled += OnCancelled;

            try
            {
                // Test A: Controller loss during active one-shot restores baseline speed via Update()
                cancelCount = 0;
                driver.SetPlaybackSpeed(1.25f);
                Assert.IsTrue(driver.PlayPickupRemnant(2.0f));
                Assert.AreEqual(2.5f, anim.speed, 0.01f, "Effective one-shot speed should be 1.25 * 2.0 = 2.5.");

                anim.runtimeAnimatorController = null;
                yield return null;

                Assert.IsFalse(driver.IsPlayingOneShot);
                Assert.AreEqual(RemanenciaCreatureOneShotAction.None, driver.ActiveOneShot);
                Assert.AreEqual(driver.PlaybackSpeed, anim.speed, 0.01f,
                    "Animator.speed must be restored to baseline PlaybackSpeed without calling Initialize().");
                Assert.AreEqual(1, cancelCount, "OnOneShotCancelled must fire exactly once.");

                anim.runtimeAnimatorController = originalController;
                yield return null;
                Assert.AreEqual(driver.PlaybackSpeed, anim.speed, 0.01f);
                driver.SetLocomotionState(RemanenciaCreatureLocomotionState.Walk, 0f);
                Assert.AreEqual(RemanenciaCreatureLocomotionState.Walk, driver.CurrentLocomotionState);

                // Test B: Explicit CancelOneShotAndReturn() while controller is unavailable restores baseline speed
                cancelCount = 0;
                driver.SetPlaybackSpeed(1.20f);
                Assert.IsTrue(driver.PlayPickupRemnant(1.75f));
                Assert.AreEqual(2.10f, anim.speed, 0.01f, "Effective one-shot speed should be 1.20 * 1.75 = 2.10.");

                anim.runtimeAnimatorController = null;
                driver.CancelOneShotAndReturn(commitPartialTurnYaw: false);

                Assert.IsFalse(driver.IsPlayingOneShot);
                Assert.AreEqual(RemanenciaCreatureOneShotAction.None, driver.ActiveOneShot);
                Assert.AreEqual(driver.PlaybackSpeed, anim.speed, 0.01f,
                    "CancelOneShotAndReturn must restore Animator.speed even when controller is unavailable.");
                Assert.AreEqual(1, cancelCount, "OnOneShotCancelled must fire exactly once on explicit cancel.");

                anim.runtimeAnimatorController = originalController;
                yield return null;
                Assert.AreEqual(driver.PlaybackSpeed, anim.speed, 0.01f);
                driver.SetLocomotionState(RemanenciaCreatureLocomotionState.IdleAlert, 0f);
                Assert.AreEqual(RemanenciaCreatureLocomotionState.IdleAlert, driver.CurrentLocomotionState);
            }
            finally
            {
                driver.OnOneShotCancelled -= OnCancelled;
                anim.runtimeAnimatorController = originalController;
                driver.SetPlaybackSpeed(1.0f);
                driver.Initialize();
            }
        }

        [UnityTest]
        public IEnumerator Arbitration_ThreatDuringPickup_BeforeAndAfterContact_PreemptsAndPreservesOutcome()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleEvasiveBehavior evasive = harness.FemaleBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            GameObject remnant = harness.LabRemnant;

            // A. Threat during pickup BEFORE contact -> cancels pickup, remnant stays free, carry gait off, Female flees
            carry.transform.SetPositionAndRotation(remnant.transform.position + new Vector3(0f, 0f, 0.38f), Quaternion.identity);
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            Assert.IsTrue(carry.IsPickingUp);
            Assert.IsFalse(carry.IsCarrying);

            // Trigger qualifying threat in Supply Storage before normalized contact time (t < 0.48)
            harness.SetObserverPose(new Vector3(0.80f, 0f, 6.20f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float tA = 2.0f;
            while (carry.IsPickingUp && tA > 0f)
            {
                tA -= Time.deltaTime;
                yield return null;
            }

            Assert.IsFalse(carry.IsPickingUp, "Qualifying threat must preempt pickup transaction before contact.");
            Assert.IsFalse(carry.IsCarrying, "Interrupted pre-contact pickup must leave remnant free.");
            Assert.AreEqual(0, carry.PickupAttachCount);
            Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);
            Assert.IsFalse(motor.IsCarryGaitEnforced);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.FleeingToRefuge, evasive.CurrentState,
                "Female must transition into evasive FleeingToRefuge after preempting pickup.");

            // B. Threat during pickup AFTER contact -> interrupts pickup clip safely, keeps remnant attached & CarryMove
            harness.ResetScenario();
            yield return null;
            carry.transform.SetPositionAndRotation(remnant.transform.position + new Vector3(0f, 0f, 0.38f), Quaternion.identity);
            Assert.IsTrue(carry.TryBeginPickup(remnant));

            float waitContact = 3.0f;
            while (!carry.IsCarrying && carry.IsPickingUp && waitContact > 0f)
            {
                waitContact -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(carry.IsCarrying, "Expected contact attachment while pickup animation is finishing.");
            Assert.IsTrue(carry.IsPickingUp, "Pickup clip should still be completing immediately after contact.");

            harness.SetObserverPose(new Vector3(0.80f, 0f, 6.20f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float tB = 2.0f;
            while ((carry.IsPickingUp || evasive.CurrentState != RemanenciaFemaleBehaviorState.FleeingToRefuge) && tB > 0f)
            {
                tB -= Time.deltaTime;
                yield return null;
            }

            Assert.IsFalse(carry.IsPickingUp, "Pickup animation should cleanly conclude when preempted after contact.");
            Assert.IsTrue(carry.IsCarrying, "Post-contact preemption must keep remnant attached.");
            Assert.AreEqual(1, carry.PickupAttachCount, "PickupAttachCount must remain exactly 1.");
            Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
            Assert.IsTrue(motor.IsCarryGaitEnforced);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.FleeingToRefuge, evasive.CurrentState);
            Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState,
                "Female escaping with attached remnant must use CarryMove.");
        }

        [UnityTest]
        public IEnumerator Arbitration_ThreatDuringDrop_BeforeAndAfterContact_PreemptsAndPreservesOutcome()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleEvasiveBehavior evasive = harness.FemaleBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            GameObject remnant = harness.LabRemnant;

            // C. Threat during drop BEFORE contact -> cancels drop, keeps remnant attached, escapes with CarryMove
            carry.transform.SetPositionAndRotation(remnant.transform.position + new Vector3(0f, 0f, 0.38f), Quaternion.identity);
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            float wP1 = 4.0f;
            while ((carry.IsPickingUp || driver.IsPlayingOneShot) && wP1 > 0f)
            {
                wP1 -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(carry.IsCarrying);

            int dropsBeforeC = carry.DropDetachCount;
            Assert.IsTrue(carry.ReleaseRemnant());
            Assert.IsTrue(carry.IsDropping);

            harness.SetObserverPose(new Vector3(0.80f, 0f, 6.20f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float tC = 2.0f;
            while (carry.IsDropping && tC > 0f)
            {
                tC -= Time.deltaTime;
                yield return null;
            }

            Assert.IsFalse(carry.IsDropping, "Qualifying threat must preempt drop transaction before contact.");
            Assert.IsTrue(carry.IsCarrying, "Pre-contact drop cancellation must preserve attached remnant.");
            Assert.AreEqual(dropsBeforeC, carry.DropDetachCount, "DropDetachCount must NOT increase on pre-contact preemption.");
            Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
            Assert.IsTrue(motor.IsCarryGaitEnforced);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.FleeingToRefuge, evasive.CurrentState);
            Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);

            // D. Threat during drop AFTER contact -> safely completes/preempts, remnant stays detached, escapes without CarryMove
            harness.ResetScenario();
            yield return null;
            carry.transform.SetPositionAndRotation(remnant.transform.position + new Vector3(0f, 0f, 0.38f), Quaternion.identity);
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            float wP2 = 4.0f;
            while ((carry.IsPickingUp || driver.IsPlayingOneShot) && wP2 > 0f)
            {
                wP2 -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(carry.IsCarrying);

            int dropsBeforeD = carry.DropDetachCount;
            Assert.IsTrue(carry.ReleaseRemnant());
            float wContactD = 3.0f;
            while (carry.IsCarrying && carry.IsDropping && wContactD > 0f)
            {
                wContactD -= Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(carry.IsCarrying, "Expected release contact detachment while drop animation still finishing.");
            Assert.IsTrue(carry.IsDropping);
            Assert.AreEqual(dropsBeforeD + 1, carry.DropDetachCount);

            harness.SetObserverPose(new Vector3(0.80f, 0f, 6.20f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float tD = 2.0f;
            while ((carry.IsDropping || evasive.CurrentState != RemanenciaFemaleBehaviorState.FleeingToRefuge) && tD > 0f)
            {
                tD -= Time.deltaTime;
                yield return null;
            }

            Assert.IsFalse(carry.IsDropping);
            Assert.IsFalse(carry.IsCarrying, "Post-contact drop interruption must keep remnant detached.");
            Assert.AreEqual(dropsBeforeD + 1, carry.DropDetachCount, "DropDetachCount must remain incremented exactly once.");
            Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);
            Assert.IsFalse(motor.IsCarryGaitEnforced);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.FleeingToRefuge, evasive.CurrentState);
            Assert.AreNotEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);
        }

        [UnityTest]
        public IEnumerator Arbitration_NoThreatControl_CarriedRefugeClimb_AndResetRecovery()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleEvasiveBehavior evasive = harness.FemaleBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            Animator anim = carry.GetComponent<Animator>();
            GameObject remnant = harness.LabRemnant;
            Vector3 initialRemnantPos = remnant.transform.position;

            // E. No-threat control (observer visible at safe distance > denFleeDistance 7.5m, not illuminated)
            carry.transform.SetPositionAndRotation(remnant.transform.position + new Vector3(0f, 0f, 0.38f), Quaternion.identity);
            harness.SetObserverPose(new Vector3(2.50f, 0f, -4.00f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(false);

            Assert.IsTrue(carry.TryBeginPickup(remnant));
            float wPick = 4.0f;
            while ((carry.IsPickingUp || driver.IsPlayingOneShot) && wPick > 0f)
            {
                Assert.AreEqual(RemanenciaFemaleBehaviorState.DenObserving, evasive.CurrentState,
                    "Distant visible observer must not preempt or start evasion during pickup.");
                Assert.IsFalse(motor.IsMoving, "Evasive behavior must not issue movement commands during pickup.");
                wPick -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(carry.IsCarrying);

            Assert.IsTrue(carry.ReleaseRemnant());
            float wDrop = 4.0f;
            while ((carry.IsDropping || driver.IsPlayingOneShot) && wDrop > 0f)
            {
                Assert.AreEqual(RemanenciaFemaleBehaviorState.DenObserving, evasive.CurrentState,
                    "Distant visible observer must not preempt or start evasion during drop.");
                Assert.IsFalse(motor.IsMoving, "Evasive behavior must not issue movement commands during drop.");
                wDrop -= Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(carry.IsCarrying);

            // Re-pickup and confirm normal evasion resumes seamlessly afterward WITHOUT calling Initialize()
            yield return new WaitForSeconds(0.25f);
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            float wRe = 4.0f;
            while ((carry.IsPickingUp || driver.IsPlayingOneShot) && wRe > 0f)
            {
                wRe -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(carry.IsCarrying);

            // F. Carried-remnant evasive progression: F-P1 CarryMove -> Linen -> F-R1 upward CarryClimb -> Room 201
            var fastCarryProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastCarryProfile.carrySpeed = 2.0f;
            fastCarryProfile.carryClimbSpeed = 1.8f;
            fastCarryProfile.walkSpeed = 2.0f;
            fastCarryProfile.runSpeed = 2.4f;
            motor.ConfigureProfile(fastCarryProfile);

            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            bool observedCarryGround = false;
            float tLinen = 8.0f;
            while ((evasive.CurrentRefugeStage < RemanenciaFemaleRefugeStage.LinenHideout ||
                    evasive.CurrentState != RemanenciaFemaleBehaviorState.Concealed) && tLinen > 0f)
            {
                if (motor.IsMoving && !motor.IsClimbing)
                {
                    Assert.IsTrue(motor.IsCarryGaitEnforced);
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);
                    observedCarryGround = true;
                }
                Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
                tLinen -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(observedCarryGround, "Carried escape via F-P1 must use CarryMove.");
            Assert.AreEqual(RemanenciaFemaleRefugeStage.LinenHideout, evasive.CurrentRefugeStage);
            Assert.IsTrue(carry.IsCarrying);

            // Breach Linen -> F-R1 upward climb while carrying
            harness.SetObserverPose(new Vector3(4.90f, 0f, 6.10f), carry.transform.position + Vector3.up * 0.25f);
            bool observedCarryClimb = false;
            bool everSelectedPlainClimb = false;
            float prevY = carry.transform.position.y;
            float tClimb = 10.0f;
            while ((evasive.CurrentRefugeStage < RemanenciaFemaleRefugeStage.Room201Upper ||
                    evasive.CurrentState != RemanenciaFemaleBehaviorState.Concealed) && tClimb > 0f)
            {
                if (motor.IsClimbing)
                {
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryClimb, driver.CurrentLocomotionState);
                    if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == RemanenciaCreatureAnimationDriver.CarryClimbLoopHash)
                        observedCarryClimb = true;
                    if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == RemanenciaCreatureAnimationDriver.ClimbUpHash)
                        everSelectedPlainClimb = true;
                }
                Assert.GreaterOrEqual(carry.transform.position.y, prevY - 0.05f, "Female must never climb downward during F-R1 ascent.");
                prevY = Mathf.Max(prevY, carry.transform.position.y);
                Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
                tClimb -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(observedCarryClimb, "Carried F-R1 upward climb must play RC_Carry_Climb_Loop.");
            Assert.IsFalse(everSelectedPlainClimb, "Ordinary RC_Climb_Up_Loop must not be used while carrying.");
            Assert.AreEqual(RemanenciaFemaleRefugeStage.Room201Upper, evasive.CurrentRefugeStage);
            Assert.GreaterOrEqual(carry.transform.position.y, 3.45f);
            Assert.IsTrue(carry.IsCarrying);

            // G. Reset and recovery after carried/interrupted scenario
            harness.ResetScenario();
            yield return null;
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsFalse(carry.IsPickingUp);
            Assert.IsFalse(carry.IsDropping);
            Assert.IsFalse(motor.IsCarryGaitEnforced);
            Assert.IsFalse(driver.IsInProtectedTransaction);
            Assert.AreEqual(RemanenciaFemaleRefugeStage.SupplyStorageDen, evasive.CurrentRefugeStage);
            Assert.Less(Vector3.Distance(remnant.transform.position, initialRemnantPos), 0.05f);
            foreach (Collider c in remnant.GetComponentsInChildren<Collider>(true)) Assert.IsTrue(c.enabled);
            if (remnant.GetComponent<Rigidbody>() != null) Assert.IsFalse(remnant.GetComponent<Rigidbody>().isKinematic);
        }

        [UnityTest]
        public IEnumerator Arbitration_RejectsNewCarryTransactions_DuringActiveEvasiveTraversal_AndClimb()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleEvasiveBehavior evasive = harness.FemaleBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            GameObject remnant = harness.LabRemnant;

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.8f;
            fastProfile.runSpeed = 2.2f;
            fastProfile.carrySpeed = 1.8f;
            fastProfile.climbSpeed = 1.6f;
            fastProfile.carryClimbSpeed = 1.5f;
            motor.ConfigureProfile(fastProfile);

            // A. Pickup request during FleeingToRefuge -> rejected, route & stage intact until arrival at Linen
            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float wFlee = 3.0f;
            while ((evasive.CurrentState != RemanenciaFemaleBehaviorState.FleeingToRefuge || !motor.IsMoving) && wFlee > 0f)
            {
                wFlee -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleBehaviorState.FleeingToRefuge, evasive.CurrentState);
            Assert.IsTrue(motor.IsMoving);
            Assert.IsFalse(evasive.CanStartCarryTransaction);

            Vector3 destBeforeA = motor.CurrentDestination;
            int wpBeforeA = motor.RemainingWaypoints;
            Assert.IsFalse(carry.TryBeginPickup(remnant, out string rejectPickA));
            Assert.IsNotEmpty(rejectPickA);
            Assert.IsFalse(carry.IsPickingUp);
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreEqual(0, carry.PickupAttachCount);
            Assert.IsTrue(motor.IsMoving, "Rejected pickup must not stop active evasive route.");
            Assert.AreEqual(destBeforeA, motor.CurrentDestination);
            Assert.AreEqual(wpBeforeA, motor.RemainingWaypoints);
            Assert.AreEqual(RemanenciaFemaleRefugeStage.SupplyStorageDen, evasive.CurrentRefugeStage);

            // Wait until physical arrival at LinenHideout advances stage
            float wLinen = 8.0f;
            while ((evasive.CurrentRefugeStage < RemanenciaFemaleRefugeStage.LinenHideout ||
                    evasive.CurrentState != RemanenciaFemaleBehaviorState.Concealed) && wLinen > 0f)
            {
                wLinen -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleRefugeStage.LinenHideout, evasive.CurrentRefugeStage);

            // B. Drop request during FleeingToRefuge -> rejected, remnant stays attached & CarryMove continues
            harness.ResetScenario();
            yield return null;
            motor.ConfigureProfile(fastProfile);
            carry.transform.SetPositionAndRotation(remnant.transform.position + new Vector3(0f, 0f, 0.38f), Quaternion.identity);
            Assert.IsTrue(carry.TryBeginPickup(remnant));
            float wPickB = 4.0f;
            while ((carry.IsPickingUp || driver.IsPlayingOneShot) && wPickB > 0f)
            {
                wPickB -= Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(carry.IsPickingUp, "Pickup completion timed out before scenario B evasion.");
            Assert.IsFalse(driver.IsPlayingOneShot, "Pickup one-shot timed out before scenario B evasion.");
            Assert.IsTrue(carry.IsCarrying);

            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);
            float wFleeB = 3.0f;
            while ((evasive.CurrentState != RemanenciaFemaleBehaviorState.FleeingToRefuge || !motor.IsMoving) && wFleeB > 0f)
            {
                wFleeB -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleBehaviorState.FleeingToRefuge, evasive.CurrentState);
            Assert.IsTrue(motor.IsMoving);

            Vector3 destBeforeB = motor.CurrentDestination;
            int wpBeforeB = motor.RemainingWaypoints;
            Assert.IsFalse(carry.ReleaseRemnant(out string rejectDropB));
            Assert.IsNotEmpty(rejectDropB);
            Assert.IsFalse(carry.IsDropping);
            Assert.IsTrue(carry.IsCarrying);
            Assert.AreEqual(0, carry.DropDetachCount);
            Assert.IsTrue(motor.IsCarryGaitEnforced);
            Assert.IsTrue(motor.IsMoving);
            Assert.AreEqual(destBeforeB, motor.CurrentDestination);
            Assert.AreEqual(wpBeforeB, motor.RemainingWaypoints);

            float wLinenB = 8.0f;
            while ((evasive.CurrentRefugeStage < RemanenciaFemaleRefugeStage.LinenHideout ||
                    evasive.CurrentState != RemanenciaFemaleBehaviorState.Concealed) && wLinenB > 0f)
            {
                wLinenB -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleRefugeStage.LinenHideout, evasive.CurrentRefugeStage);
            Assert.IsTrue(carry.IsCarrying);

            // C. Interaction request during AscendingChase (F-R1 upward climb) -> rejected, climb continues to Room 201
            harness.SetObserverPose(new Vector3(4.90f, 0f, 6.10f), carry.transform.position + Vector3.up * 0.25f);
            float wClimbStart = 6.0f;
            while ((evasive.CurrentState != RemanenciaFemaleBehaviorState.AscendingChase || !motor.IsClimbing) && wClimbStart > 0f)
            {
                wClimbStart -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleBehaviorState.AscendingChase, evasive.CurrentState);
            Assert.IsTrue(motor.IsClimbing);
            Assert.IsFalse(evasive.CanStartCarryTransaction);

            Assert.IsFalse(carry.ReleaseRemnant(out string rejectDropClimb));
            Assert.IsNotEmpty(rejectDropClimb);
            Assert.IsTrue(motor.IsClimbing);
            Assert.IsTrue(carry.IsCarrying);

            float wTop = 10.0f;
            while ((evasive.CurrentRefugeStage < RemanenciaFemaleRefugeStage.Room201Upper ||
                    evasive.CurrentState != RemanenciaFemaleBehaviorState.Concealed) && wTop > 0f)
            {
                wTop -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleRefugeStage.Room201Upper, evasive.CurrentRefugeStage);
            Assert.GreaterOrEqual(carry.transform.position.y, 3.45f);
            Assert.IsTrue(carry.IsCarrying);
        }

        [UnityTest]
        public IEnumerator Scavenging_AutonomousAcquisition_ApproachPickupReturnToDen_SingleCycle()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaFemaleEvasiveBehavior evasive = harness.FemaleBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            GameObject remnant = harness.LabRemnant;

            Assert.IsNotNull(scav);
            Assert.IsFalse(scav.IsAutonomousEnabled, "Autonomous scavenging must default to disabled.");
            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);

            // Configure clear Supply Storage position 2.40m (> 1.45m pickupRange) south of Den (+2.50, 0, +6.80)
            remnant.transform.position = new Vector3(2.50f, 0f, 4.40f);
            scav.DecisionDelaySeconds = 0.25f;
            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.8f;
            fastProfile.carrySpeed = 1.6f;
            motor.ConfigureProfile(fastProfile);

            harness.SetAutonomousScavenging(true);
            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState,
                "Female should wait for the configured decision delay before approaching.");

            // Wait through ApproachingRemnant
            float wApproach = 4.0f;
            while (scav.CurrentState == RemanenciaFemaleScavengingState.WaitingAtDen && wApproach > 0f)
            {
                wApproach -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState,
                "Female should autonomously transition into ApproachingRemnant after decision delay.");
            Assert.IsTrue(motor.IsMoving);

            // Verify she stops before starting pickup, picks up once, returns with CarryMove, moves to cache, and deposits once
            bool sawReturnCarry = false;
            bool sawCacheApproach = false;
            bool sawDrop = false;
            float wCycle = 14.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wCycle > 0f)
            {
                if (scav.CurrentState == RemanenciaFemaleScavengingState.StartingPickup)
                {
                    Assert.IsFalse(motor.IsMoving, "Motor must be stationary before StartingPickup calls TryBeginPickup.");
                }
                if (scav.CurrentState == RemanenciaFemaleScavengingState.ReturningToDen)
                {
                    sawReturnCarry = true;
                    Assert.IsTrue(carry.IsCarrying);
                    Assert.IsTrue(motor.IsCarryGaitEnforced);
                    if (motor.IsMoving)
                    {
                        Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);
                    }
                    Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
                }
                if (scav.CurrentState == RemanenciaFemaleScavengingState.ApproachingCache)
                {
                    sawCacheApproach = true;
                }
                if (scav.CurrentState == RemanenciaFemaleScavengingState.DropInProgress)
                {
                    sawDrop = true;
                }
                wCycle -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(sawReturnCarry, "Expected ReturningToDen carrying transport.");
            Assert.IsTrue(sawCacheApproach, "Expected ApproachingCache deposit stance movement.");
            Assert.IsTrue(sawDrop, "Expected DropInProgress release transaction.");
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState,
                "Female did not reach StashedAtDen within timeout.");
            Assert.IsTrue(scav.HasCompletedCycle);
            Assert.AreEqual(1, carry.PickupAttachCount, "Pickup must execute exactly once.");
            Assert.AreEqual(1, carry.DropDetachCount, "Drop must execute exactly once.");
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsFalse(motor.IsMoving);
            Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);
            Assert.LessOrEqual(Vector2.Distance(
                new Vector2(remnant.transform.position.x, remnant.transform.position.z),
                new Vector2(harness.FemaleDenCachePoint.position.x, harness.FemaleDenCachePoint.position.z)),
                scav.CacheDepositTolerance);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.DenObserving, evasive.CurrentState);

            // Confirm no second scavenging cycle starts automatically
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(1, carry.DropDetachCount);
        }

        [UnityTest]
        public IEnumerator Scavenging_ThreatDuringApproach_AndAfterPickupContact_PreemptsCleanly()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaFemaleEvasiveBehavior evasive = harness.FemaleBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            GameObject remnant = harness.LabRemnant;

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.6f;
            fastProfile.carrySpeed = 1.6f;
            fastProfile.runSpeed = 2.2f;
            motor.ConfigureProfile(fastProfile);

            // B. Threat during ApproachingRemnant (before contact) -> preempts scavenging, remnant free, Female flees
            remnant.transform.position = new Vector3(2.50f, 0f, 4.40f);
            scav.DecisionDelaySeconds = 0.20f;
            harness.SetAutonomousScavenging(true);

            float wApp = 4.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ApproachingRemnant && wApp > 0f)
            {
                wApp -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState);

            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float wAbort = 2.0f;
            while ((scav.CurrentState != RemanenciaFemaleScavengingState.AbortedByThreat ||
                    evasive.CurrentState != RemanenciaFemaleBehaviorState.FleeingToRefuge) && wAbort > 0f)
            {
                wAbort -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.AbortedByThreat, scav.CurrentState);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.FleeingToRefuge, evasive.CurrentState);
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreEqual(0, carry.PickupAttachCount);
            Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);

            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(RemanenciaFemaleScavengingState.AbortedByThreat, scav.CurrentState,
                "Scavenging must not resume competing locomotion after threat abort.");

            // C. Threat after pickup contact while ReturningToDen -> keeps attached, escapes with CarryMove
            harness.ResetScenario();
            yield return null;
            motor.ConfigureProfile(fastProfile);
            remnant.transform.position = new Vector3(2.50f, 0f, 4.40f);
            scav.DecisionDelaySeconds = 0.20f;
            harness.SetAutonomousScavenging(true);

            float wRet = 12.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ReturningToDen && wRet > 0f)
            {
                wRet -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ReturningToDen, scav.CurrentState);
            Assert.IsTrue(carry.IsCarrying);

            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float wEsc = 2.0f;
            while ((scav.CurrentState != RemanenciaFemaleScavengingState.AbortedByThreat ||
                    evasive.CurrentState != RemanenciaFemaleBehaviorState.FleeingToRefuge) && wEsc > 0f)
            {
                wEsc -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.AbortedByThreat, scav.CurrentState);
            Assert.AreEqual(RemanenciaFemaleBehaviorState.FleeingToRefuge, evasive.CurrentState);
            Assert.IsTrue(carry.IsCarrying, "Threat after pickup contact must preserve carried remnant.");
            Assert.IsTrue(motor.IsCarryGaitEnforced);
            Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
            Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryMove, driver.CurrentLocomotionState);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(0, carry.DropDetachCount);
        }

        [UnityTest]
        public IEnumerator Scavenging_InvalidTargets_NullInactiveDestroyed_ResetAndRetryWorkCleanly()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();

            // D1. Null target -> TargetUnavailable, no exception
            scav.DecisionDelaySeconds = 0.15f;
            scav.SetTargetRemnant(null);
            harness.SetAutonomousScavenging(true);
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(RemanenciaFemaleScavengingState.TargetUnavailable, scav.CurrentState);
            Assert.IsFalse(motor.IsMoving);
            Assert.AreEqual(0, carry.PickupAttachCount);

            // D2. Inactive target -> TargetUnavailable
            GameObject inactiveClone = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(2.50f, 0f, 4.40f));
            inactiveClone.SetActive(false);
            try
            {
                scav.Initialize(harness.Anchors, inactiveClone, enableAutonomous: true);
                yield return new WaitForSeconds(0.25f);
                Assert.AreEqual(RemanenciaFemaleScavengingState.TargetUnavailable, scav.CurrentState);
                Assert.IsFalse(motor.IsMoving);
                Assert.AreEqual(0, carry.PickupAttachCount);
            }
            finally
            {
                if (inactiveClone != null) Object.DestroyImmediate(inactiveClone);
            }

            // D3. Destroyed target mid-approach -> TargetUnavailable without leaking movement
            GameObject destroyedClone = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(2.50f, 0f, 4.40f));
            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.6f;
            motor.ConfigureProfile(fastProfile);
            scav.Initialize(harness.Anchors, destroyedClone, enableAutonomous: true);

            float wApp = 3.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ApproachingRemnant && wApp > 0f)
            {
                wApp -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState);

            Object.Destroy(destroyedClone);
            yield return null;
            yield return null;

            Assert.AreEqual(RemanenciaFemaleScavengingState.TargetUnavailable, scav.CurrentState);
            Assert.IsFalse(motor.IsMoving);
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreEqual(0, carry.PickupAttachCount);

            // Reset restores clean default state (autonomous OFF) even when called while enabled, and can be re-enabled cleanly
            Assert.IsTrue(harness.IsAutonomousScavengingEnabled);
            harness.ResetScenario();
            yield return null;
            Assert.IsFalse(harness.IsAutonomousScavengingEnabled);
            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);
            Assert.IsFalse(scav.IsAutonomousEnabled);
            Assert.IsFalse(scav.HasCompletedCycle);
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsFalse(motor.IsMoving);

            harness.LabRemnant.transform.position = new Vector3(2.50f, 0f, 4.40f);
            scav.DecisionDelaySeconds = 0.15f;
            harness.SetAutonomousScavenging(true);
            float wPostReset = 3.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ApproachingRemnant && wPostReset > 0f)
            {
                wPostReset -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState);
        }

        [UnityTest]
        public IEnumerator Scavenging_DisabledLongerThanDecisionDelay_StillObservesFullDelayAfterEnable()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaCreatureLocomotionMotor motor = harness.FemaleCarryBehavior.GetComponent<RemanenciaCreatureLocomotionMotor>();

            harness.LabRemnant.transform.position = new Vector3(2.50f, 0f, 4.40f);
            scav.DecisionDelaySeconds = 0.45f;
            harness.SetAutonomousScavenging(false);

            // Stay disabled longer than DecisionDelaySeconds
            float disabledWait = 0f;
            while (disabledWait < 0.70f)
            {
                Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);
                Assert.IsFalse(motor.IsMoving);
                disabledWait += Time.deltaTime;
                yield return null;
            }

            // Enabling afterwards must still observe the full 0.45 s decision delay
            harness.SetAutonomousScavenging(true);
            float enabledElapsed = 0f;
            while (enabledElapsed < 0.25f)
            {
                Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState,
                    "Scavenging started too early after enable; decision timer accumulated while disabled.");
                Assert.IsFalse(motor.IsMoving);
                enabledElapsed += Time.deltaTime;
                yield return null;
            }

            float waitTimeout = 1.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ApproachingRemnant && waitTimeout > 0f)
            {
                enabledElapsed += Time.deltaTime;
                waitTimeout -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState,
                "Female did not enter ApproachingRemnant after full decision delay.");
            Assert.GreaterOrEqual(enabledElapsed, 0.40f);

            // Disabling mid-wait must reset any partially accumulated decision delay
            harness.ResetScenario();
            yield return null;
            harness.LabRemnant.transform.position = new Vector3(2.50f, 0f, 4.40f);
            scav.DecisionDelaySeconds = 0.45f;

            harness.SetAutonomousScavenging(true);
            float firstAttempt = 0f;
            while (firstAttempt < 0.25f)
            {
                firstAttempt += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);

            harness.SetAutonomousScavenging(false);
            yield return new WaitForSeconds(0.25f);
            harness.SetAutonomousScavenging(true);

            float postResetElapsed = 0f;
            while (postResetElapsed < 0.25f)
            {
                Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState,
                    "Disabling mid-wait did not reset the pending decision timer.");
                postResetElapsed += Time.deltaTime;
                yield return null;
            }

            float wSecond = 1.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ApproachingRemnant && wSecond > 0f)
            {
                wSecond -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState);
        }

        [UnityTest]
        public IEnumerator Scavenging_PickupTimeoutAfterContact_StartsReturnToDenAndCompletesCycle()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.6f;
            fastProfile.carrySpeed = 1.6f;
            motor.ConfigureProfile(fastProfile);

            harness.LabRemnant.transform.position = new Vector3(2.50f, 0f, 4.40f);
            scav.DecisionDelaySeconds = 0.08f;
            // Contact occurs around ~0.77s inside 1.60s RC_Pickup_Remnant; timeout at 1.05s catches post-contact watchdog
            scav.PickupTimeoutSeconds = 1.05f;
            harness.SetAutonomousScavenging(true);

            float wPickup = 4.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.PickupInProgress && wPickup > 0f)
            {
                wPickup -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.PickupInProgress, scav.CurrentState);

            float pickupElapsed = 0f;
            bool sawContactDuringPickup = false;
            float wReturn = 2.0f;
            while (scav.CurrentState == RemanenciaFemaleScavengingState.PickupInProgress && wReturn > 0f)
            {
                if (carry.IsCarrying && carry.CarriedRemnant != null)
                {
                    sawContactDuringPickup = true;
                }
                pickupElapsed += Time.deltaTime;
                wReturn -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(sawContactDuringPickup, "Expected pickup contact to commit before pickup timeout.");
            Assert.Less(pickupElapsed, 1.45f, "Expected pickup watchdog to fire before natural 1.60s clip end.");
            Assert.AreEqual(RemanenciaFemaleScavengingState.ReturningToDen, scav.CurrentState,
                "Pickup timeout after committed contact must transition to ReturningToDen.");
            Assert.IsTrue(carry.IsCarrying);
            Assert.AreSame(harness.LabRemnant, carry.CarriedRemnant);
            Assert.IsFalse(carry.IsPickingUp);

            float wDen = 6.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wDen > 0f)
            {
                wDen -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.IsTrue(scav.HasCompletedCycle);
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreEqual(1, carry.DropDetachCount);
            Assert.IsFalse(motor.IsMoving);
        }

        [UnityTest]
        public IEnumerator Scavenging_ReturnTimeout_EntersReturnTimedOutWithoutMarkingComplete()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();

            var slowReturnProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            slowReturnProfile.walkSpeed = 1.6f;
            slowReturnProfile.carrySpeed = 0.06f;
            motor.ConfigureProfile(slowReturnProfile);

            harness.LabRemnant.transform.position = new Vector3(2.50f, 0f, 4.40f);
            scav.DecisionDelaySeconds = 0.08f;
            scav.PickupTimeoutSeconds = 4.0f;
            scav.ReturnTimeoutSeconds = 0.45f;
            harness.SetAutonomousScavenging(true);

            float wReturnStart = 6.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ReturningToDen && wReturnStart > 0f)
            {
                wReturnStart -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ReturningToDen, scav.CurrentState);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("ReturnTimedOut"));

            float wTimedOut = 2.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ReturnTimedOut && wTimedOut > 0f)
            {
                wTimedOut -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ReturnTimedOut, scav.CurrentState);
            Assert.IsFalse(scav.HasCompletedCycle, "HasCompletedCycle must remain false on return timeout.");
            Assert.IsTrue(carry.IsCarrying, "Committed carried remnant must stay attached on return timeout.");
            Assert.AreSame(harness.LabRemnant, carry.CarriedRemnant);
            Assert.IsFalse(motor.IsMoving);

            // Terminal state must neither restart scavenging nor be overwritten by threat
            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(RemanenciaFemaleScavengingState.ReturnTimedOut, scav.CurrentState);
            Assert.IsFalse(scav.HasCompletedCycle);
        }

        [UnityTest]
        public IEnumerator Scavenging_DisableDuringActiveCycle_AllowsSafeCompletionWithoutStartingSecondCycle()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.6f;
            fastProfile.carrySpeed = 1.6f;
            motor.ConfigureProfile(fastProfile);

            harness.LabRemnant.transform.position = new Vector3(2.50f, 0f, 4.40f);
            scav.DecisionDelaySeconds = 0.08f;
            scav.PickupTimeoutSeconds = 4.0f;
            scav.ReturnTimeoutSeconds = 8.0f;
            harness.SetAutonomousScavenging(true);

            float wPickup = 4.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.PickupInProgress && wPickup > 0f)
            {
                wPickup -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.PickupInProgress, scav.CurrentState);

            // Disabling mid-pickup must not interrupt the physical pickup or abandon a committed remnant
            harness.SetAutonomousScavenging(false);

            float wDone = 8.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wDone > 0f)
            {
                wDone -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.IsFalse(scav.IsAutonomousEnabled);
            Assert.IsTrue(scav.HasCompletedCycle);
            Assert.IsFalse(carry.IsCarrying);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(1, carry.DropDetachCount);
        }

        [UnityTest]
        public IEnumerator Scavenging_AutonomousAcquisition_ApproachPickupReturnDeposit_OneCycle()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            GameObject remnant = harness.LabRemnant;

            Assert.IsNotNull(harness.FemaleDenCachePoint);
            Assert.AreSame(harness.FemaleDenCachePoint, scav.CachePoint);
            // Default BehaviorLab remnant position (2.50, 0, 4.40) must already sit > 1.45 m away
            Assert.LessOrEqual(Vector3.Distance(remnant.transform.position, new Vector3(2.50f, 0f, 4.40f)), 0.05f);

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.8f;
            fastProfile.carrySpeed = 1.6f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.12f;

            harness.SetAutonomousScavenging(true);

            bool sawApproach = false;
            bool sawPickup = false;
            bool sawReturn = false;
            bool sawApproachCache = false;
            bool sawDrop = false;
            float wFull = 15.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wFull > 0f)
            {
                switch (scav.CurrentState)
                {
                    case RemanenciaFemaleScavengingState.ApproachingRemnant: sawApproach = true; break;
                    case RemanenciaFemaleScavengingState.PickupInProgress: sawPickup = true; break;
                    case RemanenciaFemaleScavengingState.ReturningToDen: sawReturn = true; break;
                    case RemanenciaFemaleScavengingState.ApproachingCache: sawApproachCache = true; break;
                    case RemanenciaFemaleScavengingState.DropInProgress: sawDrop = true; break;
                }
                wFull -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(sawApproach);
            Assert.IsTrue(sawPickup);
            Assert.IsTrue(sawReturn);
            Assert.IsTrue(sawApproachCache);
            Assert.IsTrue(sawDrop);
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.IsTrue(scav.HasCompletedCycle);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(1, carry.DropDetachCount);
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsFalse(carry.IsDropping);
            Assert.IsFalse(motor.IsCarryGaitEnforced);
            Assert.IsFalse(motor.IsMoving);
            Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);
            foreach (Collider c in remnant.GetComponentsInChildren<Collider>(true)) Assert.IsTrue(c.enabled);
            var rb = remnant.GetComponent<Rigidbody>();
            if (rb != null)
            {
                Assert.IsFalse(rb.isKinematic);
                Assert.IsTrue(rb.useGravity);
            }

            // Wait briefly for Rigidbody drop settlement, then assert within cache tolerance & no second cycle
            yield return new WaitForSeconds(0.5f);
            float xzDist = Vector2.Distance(
                new Vector2(remnant.transform.position.x, remnant.transform.position.z),
                new Vector2(harness.FemaleDenCachePoint.position.x, harness.FemaleDenCachePoint.position.z));
            Assert.LessOrEqual(xzDist, scav.CacheDepositTolerance,
                $"Deposited remnant settled too far ({xzDist:F2} m) from BehaviorLab_FemaleDenCachePoint.");
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(1, carry.DropDetachCount);
        }

        [UnityTest]
        public IEnumerator Scavenging_ThreatDuringDepositBeforeContact_PreservesCarriedRemnant()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaFemaleEvasiveBehavior evasive = harness.FemaleBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.8f;
            fastProfile.carrySpeed = 1.6f;
            fastProfile.runSpeed = 2.2f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            harness.SetAutonomousScavenging(true);

            float wDropStart = 12.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.DropInProgress && wDropStart > 0f)
            {
                wDropStart -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.DropInProgress, scav.CurrentState);
            Assert.IsTrue(carry.IsDropping);
            Assert.IsTrue(carry.IsCarrying);
            Assert.AreEqual(0, carry.DropDetachCount);

            // Trigger immediate threat BEFORE drop contact commits
            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float wPreempt = 2.0f;
            while ((scav.CurrentState != RemanenciaFemaleScavengingState.AbortedByThreat ||
                    carry.IsDropping) && wPreempt > 0f)
            {
                wPreempt -= Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(RemanenciaFemaleScavengingState.AbortedByThreat, scav.CurrentState);
            Assert.IsFalse(scav.HasCompletedCycle);
            Assert.IsFalse(carry.IsDropping);
            Assert.IsTrue(carry.IsCarrying, "Pre-contact threat preemption during DropInProgress must preserve carried remnant.");
            Assert.AreSame(harness.LabRemnant, carry.CarriedRemnant);
            Assert.AreEqual(0, carry.DropDetachCount);
            Assert.AreNotEqual(RemanenciaFemaleBehaviorState.DenObserving, evasive.CurrentState);
        }

        [UnityTest]
        public IEnumerator Scavenging_ThreatDuringDepositAfterContact_PreservesDetachedRemnant()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaFemaleEvasiveBehavior evasive = harness.FemaleBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            GameObject remnant = harness.LabRemnant;

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.8f;
            fastProfile.carrySpeed = 1.6f;
            fastProfile.runSpeed = 2.2f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            harness.SetAutonomousScavenging(true);

            float wDropAfterContact = 14.0f;
            while (!(scav.CurrentState == RemanenciaFemaleScavengingState.DropInProgress &&
                     carry.DropDetachCount == 1 &&
                     !carry.IsCarrying &&
                     carry.IsDropping) && wDropAfterContact > 0f)
            {
                wDropAfterContact -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.DropInProgress, scav.CurrentState);
            Assert.AreEqual(1, carry.DropDetachCount);
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsTrue(carry.IsDropping);

            // Trigger threat AFTER drop contact committed while RC_Drop_Remnant is still finishing
            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), carry.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float wPreempt = 2.0f;
            while ((scav.CurrentState != RemanenciaFemaleScavengingState.AbortedByThreat ||
                    carry.IsDropping) && wPreempt > 0f)
            {
                wPreempt -= Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(RemanenciaFemaleScavengingState.AbortedByThreat, scav.CurrentState);
            Assert.IsFalse(carry.IsDropping);
            Assert.IsFalse(carry.IsCarrying, "Post-contact threat preemption must NOT reattach detached remnant.");
            Assert.AreNotEqual(carry.MouthCarrySocket, remnant.transform.parent);
            Assert.AreEqual(1, carry.DropDetachCount, "Must NOT duplicate release count.");
            Assert.AreNotEqual(RemanenciaFemaleBehaviorState.DenObserving, evasive.CurrentState);
        }

        [UnityTest]
        public IEnumerator Scavenging_DepositTimeout_DoesNotReportFalseSuccess()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();

            // Case A: Deposit timeout expires BEFORE drop contact commits -> preserves attached remnant, DepositTimedOut
            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.8f;
            fastProfile.carrySpeed = 1.6f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            scav.DepositTimeoutSeconds = 0.18f;
            harness.SetAutonomousScavenging(true);

            float wDropA = 12.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.DropInProgress && wDropA > 0f)
            {
                wDropA -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.DropInProgress, scav.CurrentState);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("DepositTimedOut"));

            float wTimedOutA = 2.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.DepositTimedOut && wTimedOutA > 0f)
            {
                wTimedOutA -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.DepositTimedOut, scav.CurrentState);
            Assert.IsFalse(scav.HasCompletedCycle);
            Assert.IsTrue(carry.IsCarrying, "Before-contact deposit timeout must preserve attached remnant.");
            Assert.AreEqual(0, carry.DropDetachCount);
            Assert.IsFalse(motor.IsMoving);

            // Case B: Cache point moved outside tolerance before drop completion -> DepositTimedOut, detached remnant preserved
            Vector3 originalCachePos = harness.FemaleDenCachePoint.position;
            try
            {
                harness.ResetScenario();
                yield return null;
                motor.ConfigureProfile(fastProfile);
                scav.DecisionDelaySeconds = 0.08f;
                scav.DepositTimeoutSeconds = 5.0f;
                harness.SetAutonomousScavenging(true);

                float wDropB = 12.0f;
                while (scav.CurrentState != RemanenciaFemaleScavengingState.DropInProgress && wDropB > 0f)
                {
                    wDropB -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaFemaleScavengingState.DropInProgress, scav.CurrentState);

                // Relocate cache target far away mid-drop so settlement check fails
                harness.FemaleDenCachePoint.position = originalCachePos + new Vector3(-4.0f, 0f, 0f);
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("DepositTimedOut"));

                float wTimedOutB = 3.0f;
                while (scav.CurrentState != RemanenciaFemaleScavengingState.DepositTimedOut && wTimedOutB > 0f)
                {
                    wTimedOutB -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaFemaleScavengingState.DepositTimedOut, scav.CurrentState);
                Assert.IsFalse(scav.HasCompletedCycle);
                Assert.IsFalse(carry.IsCarrying, "Detached remnant must stay detached without silent reattachment.");
                Assert.AreEqual(1, carry.DropDetachCount);
            }
            finally
            {
                harness.FemaleDenCachePoint.position = originalCachePos;
            }
        }

        [UnityTest]
        public IEnumerator Scavenging_ResetAfterDeposit_RestoresInitialLabState()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = carry.GetComponent<RemanenciaCreatureAnimationDriver>();
            GameObject remnant = harness.LabRemnant;

            Vector3 initialRemnantPos = remnant.transform.position;
            Transform initialRemnantParent = remnant.transform.parent;

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.8f;
            fastProfile.carrySpeed = 1.6f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            harness.SetAutonomousScavenging(true);

            float wStashed = 15.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wStashed > 0f)
            {
                wStashed -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.IsTrue(scav.HasCompletedCycle);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(1, carry.DropDetachCount);

            // ResetScenario after completed deposit restores initial pose, parent, physics, counters, and disabled default
            harness.ResetScenario();
            yield return null;

            Assert.IsFalse(harness.IsAutonomousScavengingEnabled);
            Assert.IsFalse(scav.IsAutonomousEnabled);
            Assert.IsFalse(scav.HasCompletedCycle);
            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);
            Assert.AreEqual(0, carry.PickupAttachCount);
            Assert.AreEqual(0, carry.DropDetachCount);
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsFalse(carry.IsPickingUp);
            Assert.IsFalse(carry.IsDropping);
            Assert.IsFalse(motor.IsMoving);
            Assert.IsFalse(driver.IsPlayingOneShot);
            Assert.AreSame(initialRemnantParent, remnant.transform.parent);
            Assert.LessOrEqual(Vector3.Distance(remnant.transform.position, initialRemnantPos), 0.02f);
            Assert.LessOrEqual(Vector3.Distance(carry.transform.position, harness.Anchors.FemaleDenSupplyStorage.position), 0.10f);
            foreach (Collider c in remnant.GetComponentsInChildren<Collider>(true)) Assert.IsTrue(c.enabled);
            var rb = remnant.GetComponent<Rigidbody>();
            if (rb != null)
            {
                Assert.IsFalse(rb.isKinematic);
                Assert.IsTrue(rb.useGravity);
            }
        }

        [UnityTest]
        public IEnumerator Scavenging_Discovery_FindsEligibleTargetWithoutHarnessAssignment()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            GameObject remnant = harness.LabRemnant;
            RemanenciaScavengingTarget marker = remnant.GetComponent<RemanenciaScavengingTarget>();

            Assert.IsNotNull(marker, "BehaviorLab_RiemannRemnant missing RemanenciaScavengingTarget.");
            Assert.IsTrue(marker.IsEligibleForScavenging);
            Assert.IsNull(scav.TargetRemnant, "Harness must NOT inject LabRemnant into scavenging before discovery.");
            Assert.IsNull(scav.SelectedTargetMarker);
            Assert.AreEqual(0, scav.DiscoverySearchCount);

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.8f;
            fastProfile.carrySpeed = 1.6f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            harness.SetAutonomousScavenging(true);

            float wApproach = 3.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ApproachingRemnant && wApproach > 0f)
            {
                wApproach -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState);
            Assert.GreaterOrEqual(scav.DiscoverySearchCount, 1);
            Assert.AreSame(remnant, scav.TargetRemnant);
            Assert.AreSame(marker, scav.SelectedTargetMarker);

            float wStashed = 15.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wStashed > 0f)
            {
                wStashed -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.IsTrue(scav.HasCompletedCycle);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(1, carry.DropDetachCount);
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsTrue(marker.IsDeposited);
            Assert.IsFalse(marker.IsEligibleForScavenging);
        }

        [UnityTest]
        public IEnumerator Scavenging_Discovery_SelectsNearestEligibleTargetDeterministically()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaCreatureLocomotionMotor motor = scav.GetComponent<RemanenciaCreatureLocomotionMotor>();

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.8f;
            fastProfile.carrySpeed = 1.6f;
            motor.ConfigureProfile(fastProfile);

            // A. Nearest target wins (cloneNear at 1.70 m vs BehaviorLab_RiemannRemnant at 2.40 m)
            GameObject cloneNear = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(2.50f, 0f, 5.10f));
            cloneNear.name = "NearEligibleTarget";
            GameObject cloneTieA = null;
            GameObject cloneTieB = null;
            try
            {
                Physics.SyncTransforms();
                scav.SetForagingPoints(null);
                scav.DecisionDelaySeconds = 0.08f;
                harness.SetAutonomousScavenging(true);

                float wNearest = 3.0f;
                while (scav.CurrentState != RemanenciaFemaleScavengingState.ApproachingRemnant && wNearest > 0f)
                {
                    wNearest -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState);
                Assert.AreSame(cloneNear, scav.TargetRemnant, "Discovery should select nearest eligible target.");

                Object.DestroyImmediate(cloneNear);
                cloneNear = null;
                harness.ResetScenario();
                yield return null;

                // B. Equal horizontal distance -> deterministic name tie-breaker (Clone_A < Clone_B)
                motor.ConfigureProfile(fastProfile);
                harness.LabRemnant.transform.position = new Vector3(2.50f, 0f, 4.40f); // 2.40 m from Den
                Vector3 denPos = harness.Anchors.FemaleDenSupplyStorage.position;
                cloneTieB = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(denPos.x + 1.2728f, 0f, denPos.z - 1.2728f));
                cloneTieB.name = "Clone_B_Target";
                cloneTieA = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(denPos.x - 1.2728f, 0f, denPos.z - 1.2728f));
                cloneTieA.name = "Clone_A_Target";
                Physics.SyncTransforms();

                scav.DecisionDelaySeconds = 0.08f;
                harness.SetAutonomousScavenging(true);

                float wTie = 3.0f;
                while (scav.CurrentState != RemanenciaFemaleScavengingState.ApproachingRemnant && wTie > 0f)
                {
                    wTie -= Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState);
                Assert.AreSame(cloneTieA, scav.TargetRemnant,
                    "Equidistant candidates must resolve deterministically by name.");
            }
            finally
            {
                if (cloneNear != null) Object.DestroyImmediate(cloneNear);
                if (cloneTieA != null) Object.DestroyImmediate(cloneTieA);
                if (cloneTieB != null) Object.DestroyImmediate(cloneTieB);
            }
        }

        [UnityTest]
        public IEnumerator Scavenging_Discovery_IgnoresInactiveUnavailableAndOutOfRangeTargets()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();

            harness.LabRemnant.GetComponent<RemanenciaScavengingTarget>().SetAvailable(false);

            GameObject inactiveClone = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(2.50f, 0f, 5.10f));
            inactiveClone.GetComponent<RemanenciaScavengingTarget>().SetAvailable(true);
            inactiveClone.SetActive(false);

            GameObject outOfRangeClone = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(2.50f, 0f, 0.50f));
            outOfRangeClone.GetComponent<RemanenciaScavengingTarget>().SetAvailable(true);

            GameObject highYClone = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(2.50f, 2.50f, 5.10f));
            highYClone.GetComponent<RemanenciaScavengingTarget>().SetAvailable(true);
            var highRb = highYClone.GetComponent<Rigidbody>();
            if (highRb != null)
            {
                highRb.isKinematic = true;
                highRb.useGravity = false;
            }

            GameObject depositedClone = CreateRuntimeRemnantClone(harness.LabRemnant, new Vector3(2.50f, 0f, 5.00f));
            depositedClone.GetComponent<RemanenciaScavengingTarget>().MarkDeposited();

            try
            {
                Physics.SyncTransforms();
                scav.SetForagingPoints(null);
                scav.DecisionDelaySeconds = 0.08f;
                scav.DiscoveryRetryIntervalSeconds = 0.12f;
                harness.SetAutonomousScavenging(true);

                yield return new WaitForSeconds(0.45f);
                Assert.GreaterOrEqual(scav.DiscoverySearchCount, 1);
                Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);
                Assert.IsNull(scav.TargetRemnant);
                Assert.IsFalse(motor.IsMoving);
                Assert.AreEqual(0, carry.PickupAttachCount);
            }
            finally
            {
                if (inactiveClone != null) Object.DestroyImmediate(inactiveClone);
                if (outOfRangeClone != null) Object.DestroyImmediate(outOfRangeClone);
                if (highYClone != null) Object.DestroyImmediate(highYClone);
                if (depositedClone != null) Object.DestroyImmediate(depositedClone);
            }
        }

        [UnityTest]
        public IEnumerator Scavenging_Discovery_NoTargets_RetriesWithoutLeavingDen()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaCreatureLocomotionMotor motor = scav.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaScavengingTarget marker = harness.LabRemnant.GetComponent<RemanenciaScavengingTarget>();

            marker.SetAvailable(false);
            scav.SetForagingPoints(null);
            scav.DecisionDelaySeconds = 0.08f;
            scav.DiscoveryRetryIntervalSeconds = 0.15f;
            harness.SetAutonomousScavenging(true);

            yield return new WaitForSeconds(0.55f);
            Assert.GreaterOrEqual(scav.DiscoverySearchCount, 2, "Expected bounded discovery retries when no target is available.");
            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);
            Assert.IsNull(scav.TargetRemnant);
            Assert.IsFalse(motor.IsMoving);
            Assert.LessOrEqual(Vector3.Distance(scav.transform.position, harness.Anchors.FemaleDenSupplyStorage.position), 0.05f);

            // Make target available -> subsequent bounded retry discovers and starts approach
            marker.SetAvailable(true);
            Physics.SyncTransforms();

            float wRetry = 2.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ApproachingRemnant && wRetry > 0f)
            {
                wRetry -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState);
            Assert.AreSame(harness.LabRemnant, scav.TargetRemnant);
        }

        [UnityTest]
        public IEnumerator Scavenging_DepositedTarget_IsUnavailableUntilScenarioReset()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaScavengingTarget marker = harness.LabRemnant.GetComponent<RemanenciaScavengingTarget>();

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 1.8f;
            fastProfile.carrySpeed = 1.6f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            harness.SetAutonomousScavenging(true);

            float wFirst = 15.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wFirst > 0f)
            {
                wFirst -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.IsTrue(marker.IsDeposited);
            Assert.IsFalse(marker.IsAvailable);
            Assert.IsFalse(marker.IsEligibleForScavenging);

            int searchCountAtStash = scav.DiscoverySearchCount;
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.AreEqual(searchCountAtStash, scav.DiscoverySearchCount, "No new searches after deposit completes.");

            // ResetScenario restores availability, clears selected target, and allows another full test cycle
            harness.ResetScenario();
            yield return null;
            Assert.IsFalse(harness.IsAutonomousScavengingEnabled);
            Assert.IsFalse(scav.IsAutonomousEnabled);
            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);
            Assert.IsNull(scav.TargetRemnant);
            Assert.IsNull(scav.SelectedTargetMarker);
            Assert.AreEqual(0, scav.DiscoverySearchCount);
            Assert.AreEqual(0, carry.PickupAttachCount);
            Assert.AreEqual(0, carry.DropDetachCount);
            Assert.IsFalse(marker.IsDeposited);
            Assert.IsTrue(marker.IsAvailable);
            Assert.IsTrue(marker.IsEligibleForScavenging);

            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            harness.SetAutonomousScavenging(true);

            float wSecond = 15.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wSecond > 0f)
            {
                wSecond -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.IsTrue(scav.HasCompletedCycle);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(1, carry.DropDetachCount);
            Assert.IsTrue(marker.IsDeposited);
        }

        [UnityTest]
        public IEnumerator Scavenging_ForagingSweep_FindsTargetBeyondDenDiscoveryRadius()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            GameObject remnant = harness.LabRemnant;
            RemanenciaScavengingTarget marker = remnant.GetComponent<RemanenciaScavengingTarget>();

            // (-3.60, 0, 5.40) is 6.26 m from Den and 4.74 m from Point_01 (> 4.5 m),
            // but 3.00 m from Point_02 (-0.60, 0, 5.40) -> Den & Point_01 miss, Point_02 discovers it.
            remnant.transform.position = new Vector3(-3.60f, 0f, 5.40f);
            Physics.SyncTransforms();

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 2.0f;
            fastProfile.carrySpeed = 1.8f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            scav.ForagingPointPauseSeconds = 0.08f;
            harness.SetAutonomousScavenging(true);

            bool sawSweepMove = false;
            bool sawSweepSearch = false;
            float wStashed = 22.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wStashed > 0f)
            {
                if (scav.CurrentState == RemanenciaFemaleScavengingState.MovingToForagingPoint) sawSweepMove = true;
                if (scav.CurrentState == RemanenciaFemaleScavengingState.SearchingAtForagingPoint) sawSweepSearch = true;
                wStashed -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(sawSweepMove);
            Assert.IsTrue(sawSweepSearch);
            Assert.GreaterOrEqual(scav.ForagingSweepCount, 1);
            Assert.GreaterOrEqual(scav.ForagingPointsVisitedCount, 2);
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.IsTrue(scav.HasCompletedCycle);
            Assert.AreSame(remnant, scav.TargetRemnant);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(1, carry.DropDetachCount);
            Assert.IsTrue(marker.IsDeposited);
        }

        [UnityTest]
        public IEnumerator Scavenging_ForagingSweep_NoTargets_ReturnsToDenAndRetries()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaCreatureLocomotionMotor motor = scav.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaScavengingTarget marker = harness.LabRemnant.GetComponent<RemanenciaScavengingTarget>();

            marker.SetAvailable(false);

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 2.4f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            scav.ForagingPointPauseSeconds = 0.06f;
            scav.ForagingSweepRetryIntervalSeconds = 0.25f;
            harness.SetAutonomousScavenging(true);

            var visitedOrder = new System.Collections.Generic.List<int>();
            bool sawReturnSweep = false;
            int lastRecordedIdx = -1;
            float wLoop = 18.0f;
            while (wLoop > 0f)
            {
                if (scav.CurrentState == RemanenciaFemaleScavengingState.SearchingAtForagingPoint &&
                    scav.CurrentForagingPointIndex >= 0 &&
                    scav.CurrentForagingPointIndex != lastRecordedIdx)
                {
                    lastRecordedIdx = scav.CurrentForagingPointIndex;
                    visitedOrder.Add(lastRecordedIdx);
                }
                if (scav.CurrentState == RemanenciaFemaleScavengingState.ReturningFromForagingSweep)
                {
                    sawReturnSweep = true;
                }
                if (sawReturnSweep && scav.CurrentState == RemanenciaFemaleScavengingState.WaitingAtDen && !motor.IsMoving)
                {
                    break;
                }
                wLoop -= Time.deltaTime;
                yield return null;
            }

            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, visitedOrder,
                "Foraging sweep must visit configured BehaviorLab foraging points in exact serialized order.");
            Assert.IsTrue(sawReturnSweep);
            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);
            Assert.IsFalse(motor.IsMoving);
            Assert.LessOrEqual(Vector3.Distance(scav.transform.position, harness.Anchors.FemaleDenSupplyStorage.position), 0.35f);
            Assert.IsNull(scav.TargetRemnant);

            // Restore target availability and verify retry discovers it cleanly
            marker.SetAvailable(true);
            Physics.SyncTransforms();

            float wRetry = 3.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ApproachingRemnant && wRetry > 0f)
            {
                wRetry -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ApproachingRemnant, scav.CurrentState);
            Assert.AreSame(harness.LabRemnant, scav.TargetRemnant);
        }

        [UnityTest]
        public IEnumerator Scavenging_ForagingSweep_ThreatDuringMovement_PreemptsAndDoesNotResume()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleEvasiveBehavior evasive = harness.FemaleBehavior;
            RemanenciaCreatureLocomotionMotor motor = scav.GetComponent<RemanenciaCreatureLocomotionMotor>();

            harness.LabRemnant.GetComponent<RemanenciaScavengingTarget>().SetAvailable(false);
            scav.DecisionDelaySeconds = 0.08f;
            harness.SetAutonomousScavenging(true);

            float wMove = 4.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.MovingToForagingPoint && wMove > 0f)
            {
                wMove -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.MovingToForagingPoint, scav.CurrentState);
            Assert.IsTrue(motor.IsMoving);

            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), scav.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float wAbort = 2.0f;
            while ((scav.CurrentState != RemanenciaFemaleScavengingState.AbortedByThreat ||
                    evasive.CurrentState == RemanenciaFemaleBehaviorState.DenObserving) && wAbort > 0f)
            {
                wAbort -= Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(RemanenciaFemaleScavengingState.AbortedByThreat, scav.CurrentState);
            Assert.AreNotEqual(RemanenciaFemaleBehaviorState.DenObserving, evasive.CurrentState);
            Assert.AreEqual(-1, scav.CurrentForagingPointIndex);

            int sweepCountAtAbort = scav.ForagingSweepCount;
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(RemanenciaFemaleScavengingState.AbortedByThreat, scav.CurrentState);
            Assert.AreEqual(sweepCountAtAbort, scav.ForagingSweepCount);
        }

        [UnityTest]
        public IEnumerator Scavenging_ForagingSweep_ThreatDuringSearch_PreemptsCleanly()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleEvasiveBehavior evasive = harness.FemaleBehavior;
            RemanenciaCreatureLocomotionMotor motor = scav.GetComponent<RemanenciaCreatureLocomotionMotor>();

            harness.LabRemnant.GetComponent<RemanenciaScavengingTarget>().SetAvailable(false);
            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 2.2f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            scav.ForagingPointPauseSeconds = 0.35f;
            harness.SetAutonomousScavenging(true);

            float wSearch = 5.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.SearchingAtForagingPoint && wSearch > 0f)
            {
                wSearch -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.SearchingAtForagingPoint, scav.CurrentState);
            Assert.IsFalse(motor.IsMoving);

            harness.SetObserverPose(new Vector3(0.40f, 0f, 6.80f), scav.transform.position + Vector3.up * 0.25f);
            harness.SetSimulatedIllumination(true);

            float wAbort = 2.0f;
            while ((scav.CurrentState != RemanenciaFemaleScavengingState.AbortedByThreat ||
                    evasive.CurrentState == RemanenciaFemaleBehaviorState.DenObserving) && wAbort > 0f)
            {
                wAbort -= Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(RemanenciaFemaleScavengingState.AbortedByThreat, scav.CurrentState);
            Assert.AreNotEqual(RemanenciaFemaleBehaviorState.DenObserving, evasive.CurrentState);
            Assert.AreEqual(-1, scav.CurrentForagingPointIndex);
        }

        [UnityTest]
        public IEnumerator Scavenging_ForagingSweep_ResetDuringActiveRoute_RestoresDenState()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = scav.GetComponent<RemanenciaCreatureLocomotionMotor>();
            RemanenciaCreatureAnimationDriver driver = scav.GetComponent<RemanenciaCreatureAnimationDriver>();

            harness.LabRemnant.GetComponent<RemanenciaScavengingTarget>().SetAvailable(false);
            scav.DecisionDelaySeconds = 0.08f;
            harness.SetAutonomousScavenging(true);

            float wMove = 4.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.MovingToForagingPoint && wMove > 0f)
            {
                wMove -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.MovingToForagingPoint, scav.CurrentState);
            Assert.IsTrue(motor.IsMoving);

            harness.ResetScenario();
            yield return null;

            Assert.IsFalse(harness.IsAutonomousScavengingEnabled);
            Assert.IsFalse(scav.IsAutonomousEnabled);
            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);
            Assert.IsFalse(motor.IsMoving);
            Assert.IsFalse(driver.IsPlayingOneShot);
            Assert.AreEqual(-1, scav.CurrentForagingPointIndex);
            Assert.IsNull(scav.TargetRemnant);
            Assert.IsNull(scav.SelectedTargetMarker);
            Assert.AreEqual(0, scav.DiscoverySearchCount);
            Assert.AreEqual(0, scav.ForagingSweepCount);
            Assert.AreEqual(0, carry.PickupAttachCount);
            Assert.AreEqual(0, carry.DropDetachCount);
            Assert.IsTrue(harness.LabRemnant.GetComponent<RemanenciaScavengingTarget>().IsEligibleForScavenging);
            Assert.LessOrEqual(Vector3.Distance(scav.transform.position, harness.Anchors.FemaleDenSupplyStorage.position), 0.10f);
        }

        [UnityTest]
        public IEnumerator Scavenging_ForagingSweep_ReturnTimeout_DoesNotReportWaitingAtDen()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaCreatureLocomotionMotor motor = scav.GetComponent<RemanenciaCreatureLocomotionMotor>();

            harness.LabRemnant.GetComponent<RemanenciaScavengingTarget>().SetAvailable(false);

            var fastSweepProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastSweepProfile.walkSpeed = 2.4f;
            motor.ConfigureProfile(fastSweepProfile);
            scav.DecisionDelaySeconds = 0.08f;
            scav.ForagingPointPauseSeconds = 0.06f;
            scav.ReturnTimeoutSeconds = 0.35f;
            harness.SetAutonomousScavenging(true);

            float wReturnStart = 12.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ReturningFromForagingSweep && wReturnStart > 0f)
            {
                wReturnStart -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ReturningFromForagingSweep, scav.CurrentState);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("ForagingReturnTimedOut"));

            float wTimedOut = 2.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ForagingReturnTimedOut && wTimedOut > 0f)
            {
                wTimedOut -= Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(RemanenciaFemaleScavengingState.ForagingReturnTimedOut, scav.CurrentState);
            Assert.IsFalse(motor.IsMoving);
            Assert.IsFalse(scav.HasCompletedCycle);
            float distFromDenXZ = Vector2.Distance(
                new Vector2(scav.transform.position.x, scav.transform.position.z),
                new Vector2(harness.Anchors.FemaleDenSupplyStorage.position.x, harness.Anchors.FemaleDenSupplyStorage.position.z));
            Assert.Greater(distFromDenXZ, 0.45f, "Female should not be inside Supply Storage den arrival tolerance.");

            int sweepsAtTimeout = scav.ForagingSweepCount;
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(RemanenciaFemaleScavengingState.ForagingReturnTimedOut, scav.CurrentState);
            Assert.AreEqual(sweepsAtTimeout, scav.ForagingSweepCount, "Failed return must not start additional sweeps.");

            harness.ResetScenario();
            yield return null;
            Assert.IsFalse(harness.IsAutonomousScavengingEnabled);
            Assert.IsFalse(scav.IsAutonomousEnabled);
            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState);
            Assert.IsFalse(motor.IsMoving);
            Assert.AreEqual(-1, scav.CurrentForagingPointIndex);
            Assert.LessOrEqual(Vector3.Distance(scav.transform.position, harness.Anchors.FemaleDenSupplyStorage.position), 0.10f);
        }

        [UnityTest]
        public IEnumerator Scavenging_ForagingSweep_ArrivalAtDenOnTimeoutBoundary_IsAccepted()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaCreatureLocomotionMotor motor = scav.GetComponent<RemanenciaCreatureLocomotionMotor>();

            harness.LabRemnant.GetComponent<RemanenciaScavengingTarget>().SetAvailable(false);

            var fastSweepProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastSweepProfile.walkSpeed = 2.4f;
            motor.ConfigureProfile(fastSweepProfile);
            scav.DecisionDelaySeconds = 0.08f;
            scav.ForagingPointPauseSeconds = 0.06f;
            scav.ReturnTimeoutSeconds = 12.0f;
            harness.SetAutonomousScavenging(true);

            float wReturnStart = 12.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.ReturningFromForagingSweep && wReturnStart > 0f)
            {
                wReturnStart -= Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RemanenciaFemaleScavengingState.ReturningFromForagingSweep, scav.CurrentState);

            // Simulate physical arrival at Supply Storage den and motor stop on the same frame the timeout threshold is crossed
            scav.transform.position = harness.Anchors.FemaleDenSupplyStorage.position;
            motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
            scav.ReturnTimeoutSeconds = 0.10f;
            scav.StepScavenging(0.25f);

            Assert.AreEqual(RemanenciaFemaleScavengingState.WaitingAtDen, scav.CurrentState,
                "Confirmed den arrival must take precedence over return timeout on the same step.");
            Assert.IsFalse(motor.IsMoving);
            Assert.AreEqual(-1, scav.CurrentForagingPointIndex);
            Assert.IsFalse(scav.HasCompletedCycle);
        }

        [UnityTest]
        public IEnumerator Scavenging_EndToEnd_ForagingDiscoveryPickupReturnAndDeposit_CompletesSuccessfully()
        {
            RemanenciaCreatureBehaviorLabHarness harness = null;
            yield return LoadLab(h => harness = h);

            RemanenciaFemaleScavengingBehavior scav = harness.FemaleScavengingBehavior;
            RemanenciaFemaleRemnantCarryBehavior carry = harness.FemaleCarryBehavior;
            RemanenciaCreatureLocomotionMotor motor = carry.GetComponent<RemanenciaCreatureLocomotionMotor>();
            GameObject remnant = harness.LabRemnant;
            RemanenciaScavengingTarget marker = remnant.GetComponent<RemanenciaScavengingTarget>();

            Assert.IsNotNull(scav);
            Assert.IsNotNull(marker);
            Assert.IsTrue(marker.IsEligibleForScavenging);
            Assert.IsNull(scav.TargetRemnant, "Target must not be pre-assigned before runtime discovery.");
            Assert.IsNull(scav.SelectedTargetMarker);
            Assert.GreaterOrEqual(harness.FemaleForagingPoints.Count, 2);

            // Compute test position from actual Den and ForagingPoint_02 transforms:
            // beyond Den's DiscoveryRadius, but well within ForagingPoint_02's DiscoveryRadius.
            Vector3 denPos = harness.Anchors.FemaleDenSupplyStorage.position;
            Vector3 foragePt = harness.FemaleForagingPoints[1].position;
            Vector3 outwardDirXZ = new Vector3(foragePt.x - denPos.x, 0f, foragePt.z - denPos.z).normalized;
            remnant.transform.position = new Vector3(
                foragePt.x + outwardDirXZ.x * 1.80f,
                remnant.transform.position.y,
                foragePt.z + outwardDirXZ.z * 1.80f);
            Physics.SyncTransforms();

            float distFromDen = Vector2.Distance(
                new Vector2(remnant.transform.position.x, remnant.transform.position.z),
                new Vector2(denPos.x, denPos.z));
            float distFromForagePt = Vector2.Distance(
                new Vector2(remnant.transform.position.x, remnant.transform.position.z),
                new Vector2(foragePt.x, foragePt.z));
            Assert.Greater(distFromDen, scav.DiscoveryRadius, "Remnant must sit outside initial Den discovery radius.");
            Assert.Less(distFromForagePt, scav.DiscoveryRadius, "Remnant must sit inside ForagingPoint discovery radius.");

            var fastProfile = RemanenciaCreatureMovementProfile.CreateFemaleDefault();
            fastProfile.walkSpeed = 2.0f;
            fastProfile.carrySpeed = 1.8f;
            motor.ConfigureProfile(fastProfile);
            scav.DecisionDelaySeconds = 0.08f;
            scav.ForagingPointPauseSeconds = 0.08f;

            harness.SetAutonomousScavenging(true);

            bool enteredForagingSweep = false;
            float wDone = 24.0f;
            while (scav.CurrentState != RemanenciaFemaleScavengingState.StashedAtDen && wDone > 0f)
            {
                if (scav.CurrentState == RemanenciaFemaleScavengingState.MovingToForagingPoint ||
                    scav.CurrentState == RemanenciaFemaleScavengingState.SearchingAtForagingPoint)
                {
                    enteredForagingSweep = true;
                }
                wDone -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(enteredForagingSweep, "Initial den search should miss and enter the foraging sweep.");
            Assert.GreaterOrEqual(scav.ForagingSweepCount, 1);
            Assert.GreaterOrEqual(scav.ForagingPointsVisitedCount, 1);
            Assert.GreaterOrEqual(scav.DiscoverySearchCount, 2, "Expected initial den search + sweep discovery search.");
            Assert.AreSame(remnant, scav.TargetRemnant);
            Assert.AreSame(marker, scav.SelectedTargetMarker);

            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.IsTrue(scav.HasCompletedCycle);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(1, carry.DropDetachCount);
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsFalse(motor.IsMoving);
            Assert.IsFalse(marker.IsEligibleForScavenging);
            Assert.IsTrue(marker.IsDeposited);

            float cacheDistXZ = Vector2.Distance(
                new Vector2(remnant.transform.position.x, remnant.transform.position.z),
                new Vector2(harness.FemaleDenCachePoint.position.x, harness.FemaleDenCachePoint.position.z));
            Assert.LessOrEqual(cacheDistXZ, scav.CacheDepositTolerance,
                $"Deposited remnant settled {cacheDistXZ:F2} m from cache point (tolerance {scav.CacheDepositTolerance:F2} m).");

            // Confirm no second scavenging cycle starts after completion
            int sweepsAtCompletion = scav.ForagingSweepCount;
            int searchesAtCompletion = scav.DiscoverySearchCount;
            yield return new WaitForSeconds(0.45f);
            Assert.AreEqual(RemanenciaFemaleScavengingState.StashedAtDen, scav.CurrentState);
            Assert.AreEqual(sweepsAtCompletion, scav.ForagingSweepCount);
            Assert.AreEqual(searchesAtCompletion, scav.DiscoverySearchCount);
            Assert.AreEqual(1, carry.PickupAttachCount);
            Assert.AreEqual(1, carry.DropDetachCount);
        }

        private static void Assemble4x2ContactSheet(string[] pngPaths, string outPath)
        {
            const int tileW = 640, tileH = 360, cols = 4, rows = 2;
            int w = cols * tileW, h = rows * tileH;
            var sheet = new Texture2D(w, h, TextureFormat.RGB24, false);
            var bg = new Color32[w * h];
            for (int i = 0; i < bg.Length; i++) bg[i] = new Color32(18, 19, 22, 255);
            sheet.SetPixels32(bg);

            for (int idx = 0; idx < Mathf.Min(8, pngPaths.Length); idx++)
            {
                if (!File.Exists(pngPaths[idx])) continue;
                var src = new Texture2D(2, 2, TextureFormat.RGB24, false);
                src.LoadImage(File.ReadAllBytes(pngPaths[idx]));
                RenderTexture rt = RenderTexture.GetTemporary(tileW, tileH, 0, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var scaled = new Texture2D(tileW, tileH, TextureFormat.RGB24, false);
                scaled.ReadPixels(new Rect(0, 0, tileW, tileH), 0, 0);
                scaled.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);

                int r = idx / cols, c = idx % cols;
                sheet.SetPixels(c * tileW, (rows - 1 - r) * tileH, tileW, tileH, scaled.GetPixels());
                Object.DestroyImmediate(src);
                Object.DestroyImmediate(scaled);
            }

            sheet.Apply();
            File.WriteAllBytes(outPath, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }

        private static Vector3 ComputeRitterEnclosingSphere(List<Vector3> points, out float radius)
        {
            Assert.IsNotNull(points);
            Assert.Greater(points.Count, 0);

            int minX = 0, maxX = 0, minY = 0, maxY = 0, minZ = 0, maxZ = 0;
            for (int i = 1; i < points.Count; i++)
            {
                if (points[i].x < points[minX].x) minX = i;
                if (points[i].x > points[maxX].x) maxX = i;
                if (points[i].y < points[minY].y) minY = i;
                if (points[i].y > points[maxY].y) maxY = i;
                if (points[i].z < points[minZ].z) minZ = i;
                if (points[i].z > points[maxZ].z) maxZ = i;
            }

            int[] extremes = { minX, maxX, minY, maxY, minZ, maxZ };
            Vector3 pairA = points[extremes[0]];
            Vector3 pairB = points[extremes[1]];
            float farthestPairSqr = (pairB - pairA).sqrMagnitude;
            for (int i = 0; i < extremes.Length; i++)
            {
                for (int j = i + 1; j < extremes.Length; j++)
                {
                    float candidateSqr = (points[extremes[j]] - points[extremes[i]]).sqrMagnitude;
                    if (candidateSqr > farthestPairSqr)
                    {
                        farthestPairSqr = candidateSqr;
                        pairA = points[extremes[i]];
                        pairB = points[extremes[j]];
                    }
                }
            }

            Vector3 center = (pairA + pairB) * 0.5f;
            radius = Mathf.Sqrt(farthestPairSqr) * 0.5f;
            for (int pass = 0; pass < 3; pass++)
            {
                bool reverse = (pass & 1) != 0;
                for (int step = 0; step < points.Count; step++)
                {
                    int index = reverse ? points.Count - 1 - step : step;
                    Vector3 delta = points[index] - center;
                    float distance = delta.magnitude;
                    if (distance <= radius || distance < 1e-7f) continue;
                    float expandedRadius = (radius + distance) * 0.5f;
                    center += delta * ((expandedRadius - radius) / distance);
                    radius = expandedRadius;
                }
            }

            for (int i = 0; i < points.Count; i++)
            {
                radius = Mathf.Max(radius, Vector3.Distance(points[i], center));
            }
            return center;
        }

        private static float ComputeCargoSphereMaxVertexDistance(
            RemanenciaCreatureLocomotionMotor motor,
            MeshFilter[] meshFilters)
        {
            Vector3 snoutDir = -motor.transform.forward;
            snoutDir.y = 0f;
            if (snoutDir.sqrMagnitude < 1e-6f) snoutDir = Vector3.back;
            snoutDir.Normalize();

            Vector3 cargoCenter = RemanenciaCreatureLocomotionMotor.ComputeCargoSphereWorld(
                motor.transform.position,
                snoutDir,
                motor.Profile);

            float maxDistance = 0f;
            int vertexCount = 0;
            for (int i = 0; i < meshFilters.Length; i++)
            {
                MeshFilter mf = meshFilters[i];
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;

                Vector3[] vertices = mf.sharedMesh.vertices;
                for (int v = 0; v < vertices.Length; v++)
                {
                    float distance = Vector3.Distance(mf.transform.TransformPoint(vertices[v]), cargoCenter);
                    if (distance > maxDistance) maxDistance = distance;
                    vertexCount++;
                }
            }

            Assert.Greater(vertexCount, 0, "Expected readable carried-remnant mesh vertices.");
            return maxDistance;
        }
    }
}
#endif
