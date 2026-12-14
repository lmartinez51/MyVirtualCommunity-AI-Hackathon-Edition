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
            while (driver.IsPlayingOneShot && tTurn > 0f)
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
                while (driver.IsPlayingOneShot) yield return null;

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
            while (carry.IsPickingUp || driver.IsPlayingOneShot) yield return null;
            Assert.IsTrue(carry.IsCarrying);

            motor.FollowWaypoints(new List<RemanenciaCreatureWaypoint>
            {
                RemanenciaCreatureWaypoint.Ground(harness.Anchors.FemaleChaseBottomPosition, RemanenciaCreatureGait.Walk),
                RemanenciaCreatureWaypoint.Climb(harness.Anchors.FemaleChaseTopPosition, harness.Anchors.FemaleChaseWallFacingDirection),
                RemanenciaCreatureWaypoint.Ground(harness.Anchors.FemaleHideoutRoom201.position, RemanenciaCreatureGait.Walk),
            }, RemanenciaCreatureLocomotionState.IdleAlert);

            bool observedCarryClimb = false;
            bool everSelectedPlainClimb = false;
            float prevY = carry.transform.position.y;
            Vector3 prevPos = carry.transform.position;
            float timeout = 12.0f;

            while (motor.IsMoving && timeout > 0f)
            {
                float step = Vector3.Distance(prevPos, carry.transform.position);
                prevPos = carry.transform.position;
                Assert.Less(step, 0.45f, "Carry-climb movement must be continuous without teleportation.");

                if (motor.IsClimbing)
                {
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryClimb, driver.CurrentLocomotionState);
                    if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == RemanenciaCreatureAnimationDriver.CarryClimbLoopHash)
                        observedCarryClimb = true;
                    if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == RemanenciaCreatureAnimationDriver.ClimbUpHash)
                        everSelectedPlainClimb = true;
                    Assert.GreaterOrEqual(carry.transform.position.y, prevY - 0.02f, "Y must not decrease during upward climb.");
                    prevY = Mathf.Max(prevY, carry.transform.position.y);
                }

                Assert.AreEqual(carry.MouthCarrySocket, remnant.transform.parent);
                Assert.Less(Vector3.Distance(remnant.transform.localPosition, carry.CalibratedLocalPosition), 0.002f);

                timeout -= Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(observedCarryClimb, "Animator must play RC_Carry_Climb_Loop during F-R1 carry ascent.");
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
            while (carry.IsPickingUp || driver.IsPlayingOneShot) yield return null;
            Assert.IsTrue(carry.IsCarrying);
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
    }
}
#endif
