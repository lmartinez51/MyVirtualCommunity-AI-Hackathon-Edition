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
    public sealed class RemanenciaCreatureRuntimePlayModeTests
    {
        private const string MalePrefabPath = "Assets/Prefabs/Remanencia/Fauna/Remanencia_MaleCreature.prefab";
        private const string FemalePrefabPath = "Assets/Prefabs/Remanencia/Fauna/Remanencia_FemaleCreature.prefab";
        private const string RuntimeLabScenePath = "Assets/Scenes/Dev/RemanenciaCreatureRuntimeLab.unity";

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (string.Equals(root.name, targetName, StringComparison.Ordinal)) return root;
            foreach (Transform ch in root)
            {
                Transform hit = FindChildRecursive(ch, targetName);
                if (hit != null) return hit;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator Variants_AnimationDriver_OneShotReturn_AndIdempotency_WorkInPlayMode()
        {
            foreach (string path in new[] { MalePrefabPath, FemalePrefabPath })
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab);
                GameObject inst = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                try
                {
                    var anim = inst.GetComponent<Animator>();
                    var driver = inst.GetComponent<RemanenciaCreatureAnimationDriver>();
                    Assert.IsNotNull(anim);
                    Assert.IsNotNull(driver);
                    Assert.IsTrue(driver.HasValidAnimator);
                    Assert.IsFalse(anim.applyRootMotion);

                    yield return null;

                    // Test idempotency on Walk state (repeated SetLocomotionState must NOT restart clip)
                    driver.SetLocomotionState(RemanenciaCreatureLocomotionState.Walk, 0.0f);
                    driver.SetPlaybackSpeed(1.5f);
                    yield return new WaitForSeconds(0.25f);
                    float ntBefore = anim.GetCurrentAnimatorStateInfo(0).normalizedTime;
                    driver.SetLocomotionState(RemanenciaCreatureLocomotionState.Walk);
                    yield return null;
                    float ntAfter = anim.GetCurrentAnimatorStateInfo(0).normalizedTime;
                    Assert.GreaterOrEqual(ntAfter, ntBefore, "Repeated Walk command must not restart animation.");

                    // Test one-shot Startle plays RC_Startle_Recoil and returns cleanly to Walk
                    bool started = driver.PlayStartle(1.8f);
                    Assert.IsTrue(started);
                    Assert.IsTrue(driver.IsPlayingOneShot);
                    yield return null;
                    Assert.AreEqual(RemanenciaCreatureAnimationDriver.StartleRecoilHash,
                        anim.GetCurrentAnimatorStateInfo(0).shortNameHash);

                    float timeout = 2.0f;
                    while (driver.IsPlayingOneShot && timeout > 0f)
                    {
                        timeout -= Time.deltaTime;
                        yield return null;
                    }
                    Assert.IsFalse(driver.IsPlayingOneShot, "Startle one-shot timed out.");
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.Walk, driver.CurrentLocomotionState);
                    yield return null;
                    Assert.AreEqual(RemanenciaCreatureAnimationDriver.WalkHash,
                        anim.GetCurrentAnimatorStateInfo(0).shortNameHash,
                        "One-shot Startle must automatically return Animator to previous Walk state.");
                }
                finally
                {
                    Object.DestroyImmediate(inst);
                }
            }
        }

        [UnityTest]
        public IEnumerator Variants_TurnsRotateExactlyOnce_AndInPlaceLoopsHaveZeroRootTranslation()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FemalePrefabPath);
            GameObject inst = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            try
            {
                var anim = inst.GetComponent<Animator>();
                var driver = inst.GetComponent<RemanenciaCreatureAnimationDriver>();
                Transform rootBone = FindChildRecursive(inst.transform, "Root");
                Assert.IsNotNull(rootBone);

                yield return null;

                // 1. Verify 0 unintended root translation during Walk/Run/Climb playback
                foreach (RemanenciaCreatureLocomotionState s in new[]
                {
                    RemanenciaCreatureLocomotionState.IdleRest,
                    RemanenciaCreatureLocomotionState.Walk,
                    RemanenciaCreatureLocomotionState.Creep,
                    RemanenciaCreatureLocomotionState.Run,
                    RemanenciaCreatureLocomotionState.ClimbUp,
                })
                {
                    Vector3 pos0 = inst.transform.position;
                    driver.SetLocomotionState(s, 0f);
                    yield return new WaitForSeconds(0.25f);
                    Assert.Less(Vector3.Distance(pos0, inst.transform.position), 0.002f,
                        $"Unintended root translation occurred during in-place state '{s}'.");
                    Assert.Less(rootBone.localPosition.magnitude, 0.002f,
                        $"Unintended Root bone translation occurred in '{s}'.");
                }

                // 2. Verify TurnLeft90 rotates ~90 deg ONCE (not 180 deg double turn, not 0 deg snapback)
                driver.SetLocomotionState(RemanenciaCreatureLocomotionState.IdleAlert, 0f);
                yield return null;
                Vector3 fwdStart = Vector3.ProjectOnPlane(-inst.transform.forward, Vector3.up).normalized;

                Assert.IsTrue(driver.PlayTurnLeft90(1.5f));
                float tOut = 2.0f;
                while (driver.IsPlayingOneShot && tOut > 0f)
                {
                    tOut -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsFalse(driver.IsPlayingOneShot);
                // Allow a few extra frames to confirm committed rotation holds without resetting
                yield return new WaitForSeconds(0.15f);

                Vector3 fwdAfterLeft = Vector3.ProjectOnPlane(-inst.transform.forward, Vector3.up).normalized;
                float leftYaw = Vector3.SignedAngle(fwdStart, fwdAfterLeft, Vector3.up);
                Assert.AreEqual(90f, Mathf.Abs(leftYaw), 5.0f,
                    $"TurnLeft90 must rotate ~90 deg exactly once, got {leftYaw:F2} deg.");

                // 3. Verify TurnRight90 rotates in the OPPOSITE direction back near start heading
                Assert.IsTrue(driver.PlayTurnRight90(1.5f));
                tOut = 2.0f;
                while (driver.IsPlayingOneShot && tOut > 0f)
                {
                    tOut -= Time.deltaTime;
                    yield return null;
                }
                Assert.IsFalse(driver.IsPlayingOneShot);
                yield return new WaitForSeconds(0.15f);

                Vector3 fwdAfterRight = Vector3.ProjectOnPlane(-inst.transform.forward, Vector3.up).normalized;
                float rightYaw = Vector3.SignedAngle(fwdAfterLeft, fwdAfterRight, Vector3.up);
                Assert.AreEqual(90f, Mathf.Abs(rightYaw), 5.0f,
                    $"TurnRight90 must rotate ~90 deg, got {rightYaw:F2} deg.");
                Assert.Less(leftYaw * rightYaw, 0f,
                    $"TurnLeft ({leftYaw:F1}) and TurnRight ({rightYaw:F1}) must rotate in opposite directions.");
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        [UnityTest]
        public IEnumerator Variants_LocomotionMotor_GroundWaypoints_StopRestart_And360mVerticalClimb_Work()
        {
            foreach (string path in new[] { MalePrefabPath, FemalePrefabPath })
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                GameObject inst = Object.Instantiate(prefab, new Vector3(0f, 0f, 1.0f), Quaternion.identity);
                try
                {
                    var motor = inst.GetComponent<RemanenciaCreatureLocomotionMotor>();
                    var driver = inst.GetComponent<RemanenciaCreatureAnimationDriver>();
                    Assert.IsNotNull(motor);
                    Assert.IsNotNull(driver);
                    // Speed up test execution proportionally while keeping gait math identical
                    var fastProfile = motor.Profile.Clone();
                    fastProfile.walkSpeed *= 4f;
                    fastProfile.creepSpeed *= 4f;
                    fastProfile.runSpeed *= 4f;
                    fastProfile.climbSpeed *= 6f;
                    fastProfile.rotationSpeedDeg *= 3f;
                    motor.ConfigureProfile(fastProfile);

                    yield return null;

                    // Downward climb must be unsupported & refused cleanly
                    Assert.IsFalse(motor.ClimbTo(new Vector3(0f, -1.0f, 0f), Vector3.back),
                        "Downward climbing should be rejected cleanly in 07.46B.");

                    // Ground Walk -> Stop -> Restart -> Climb 3.60 m F-R1 vertical elevation
                    motor.MoveTo(new Vector3(0f, 5.0f, -1.0f), RemanenciaCreatureGait.Walk); // note Y=5 must be ignored by ground mode!
                    yield return new WaitForSeconds(0.15f);
                    Assert.IsTrue(motor.IsMoving);
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.Walk, driver.CurrentLocomotionState);
                    Assert.Less(Mathf.Abs(inst.transform.position.y), 0.005f,
                        "Ground movement must NOT drift vertically toward destination Y.");

                    // Stop and restart cleanly
                    motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    Assert.IsFalse(motor.IsMoving);
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.IdleAlert, driver.CurrentLocomotionState);
                    yield return null;

                    motor.FollowWaypoints(new List<RemanenciaCreatureWaypoint>
                    {
                        RemanenciaCreatureWaypoint.Ground(new Vector3(0f, 0f, -1.0f), RemanenciaCreatureGait.Creep),
                        RemanenciaCreatureWaypoint.Ground(new Vector3(0f, 0f, -2.5f), RemanenciaCreatureGait.Run),
                        RemanenciaCreatureWaypoint.Climb(new Vector3(0f, 3.60f, -2.5f), Vector3.back),
                    }, RemanenciaCreatureLocomotionState.IdleRest);

                    bool sawCreep = false, sawRun = false, sawClimb = false;
                    float timeout = 6.0f;
                    while (motor.IsMoving && timeout > 0f)
                    {
                        if (driver.CurrentLocomotionState == RemanenciaCreatureLocomotionState.Creep) sawCreep = true;
                        if (driver.CurrentLocomotionState == RemanenciaCreatureLocomotionState.Run) sawRun = true;
                        if (driver.CurrentLocomotionState == RemanenciaCreatureLocomotionState.ClimbUp) sawClimb = true;
                        timeout -= Time.deltaTime;
                        yield return null;
                    }

                    Assert.IsFalse(motor.IsMoving, "Waypoint traversal timed out.");
                    Assert.IsTrue(sawCreep, "Creep gait never activated.");
                    Assert.IsTrue(sawRun, "Run gait never activated.");
                    Assert.IsTrue(sawClimb, "ClimbUp state never activated.");
                    Assert.AreEqual(3.60f, inst.transform.position.y, 0.08f, "F-R1 vertical climb did not reach 3.60 m elevation.");
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.IdleRest, driver.CurrentLocomotionState);
                }
                finally
                {
                    Object.DestroyImmediate(inst);
                }
            }
        }

        [UnityTest]
        public IEnumerator RuntimeLab_ShowcasePlayMode_CapturesVisualVerificationSheet()
        {
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(RuntimeLabScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;
            yield return null;

            GameObject maleGo = GameObject.Find("Remanencia_MaleCreature");
            GameObject femaleGo = GameObject.Find("Remanencia_FemaleCreature");
            Camera cam = Camera.main;
            Assert.IsNotNull(maleGo);
            Assert.IsNotNull(femaleGo);
            Assert.IsNotNull(cam);

            var maleMotor = maleGo.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var femaleMotor = femaleGo.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var harness = Object.FindFirstObjectByType<RemanenciaCreatureRuntimeLabHarness>();
            Assert.IsNotNull(maleMotor);
            Assert.IsNotNull(femaleMotor);
            Assert.IsNotNull(harness);

            // Capture key moments across the deterministic RuntimeLab sequence into unity-client/scratch/creature_0746b_verify
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string outDir = Path.Combine(projectRoot, "unity-client", "scratch", "creature_0746b_verify", "playmode_captures");
            Directory.CreateDirectory(outDir);

            string CaptureShot(string fileName, Vector3 camPos, Vector3 lookAt)
            {
                cam.transform.position = camPos;
                cam.transform.rotation = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);
                var rt = new RenderTexture(1280, 800, 24, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                cam.Render();
                var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
                tex.Apply();
                cam.targetTexture = null;
                RenderTexture.active = prev;
                rt.Release();
                Object.DestroyImmediate(rt);
                string path = Path.Combine(outDir, fileName);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                return path;
            }

            var shots = new List<string>();
            // 1. Both resting -> alert idle
            yield return new WaitForSeconds(0.4f);
            shots.Add(CaptureShot("01_pm_idle_rest.png", new Vector3(0.0f, 1.15f, 3.80f), new Vector3(0f, 0.20f, 0.8f)));

            // Wait for harness phase 1 (Alert + Start moving toward M-P1 and F-P1)
            yield return new WaitForSeconds(3.0f);
            shots.Add(CaptureShot("02_pm_breach_approach.png", new Vector3(0.0f, 0.72f, 2.25f), new Vector3(0f, 0.25f, -0.35f)));

            // Focus Male passing M-P1 & Female passing F-P1..F-P2
            yield return new WaitForSeconds(2.0f);
            shots.Add(CaptureShot("03_pm_male_mp1.png", maleGo.transform.position + new Vector3(1.15f, 0.38f, 0.85f), maleGo.transform.position + new Vector3(0f, 0.18f, 0f)));
            shots.Add(CaptureShot("04_pm_female_fp.png", femaleGo.transform.position + new Vector3(-1.15f, 0.38f, 0.85f), femaleGo.transform.position + new Vector3(0f, 0.18f, 0f)));

            // Run segment
            yield return new WaitForSeconds(2.5f);
            shots.Add(CaptureShot("05_pm_run.png", new Vector3(0.0f, 1.35f, -0.20f), new Vector3(0f, 0.25f, -2.9f)));

            // Female vertical F-R1 climb mid-wall and near 3.60m top
            float climbWait = 8.0f;
            while (!femaleMotor.IsClimbing && climbWait > 0f)
            {
                climbWait -= Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(femaleMotor.IsClimbing, "Female creature must reach F-R1 climb segment in RuntimeLab.");
            yield return new WaitForSeconds(2.5f);
            shots.Add(CaptureShot("06_pm_climb_fr1_mid.png", femaleGo.transform.position + new Vector3(-1.45f, 0.35f, 1.30f), femaleGo.transform.position + new Vector3(0f, 0.15f, -0.10f)));

            yield return new WaitForSeconds(4.5f);
            shots.Add(CaptureShot("07_pm_climb_fr1_high.png", new Vector3(0.35f, 3.20f, -1.65f), new Vector3(2.20f, 2.85f, -3.80f)));

            // Exercise crisp Startle and TurnLeft90 directly on Male in RuntimeLab
            maleMotor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
            maleMotor.TriggerStartle(1.0f);
            yield return new WaitForSeconds(0.18f);
            shots.Add(CaptureShot("08_pm_startle_male.png", maleGo.transform.position + new Vector3(0.95f, 0.35f, -0.95f), maleGo.transform.position + new Vector3(0f, 0.20f, 0f)));

            yield return new WaitForSeconds(0.8f);
            maleMotor.TriggerTurnLeft90(1.2f);
            yield return new WaitForSeconds(1.1f);
            shots.Add(CaptureShot("09_pm_turned_male.png", maleGo.transform.position + new Vector3(1.10f, 0.45f, -1.10f), maleGo.transform.position + new Vector3(0f, 0.18f, 0f)));

            Assemble3x3Sheet(shots.ToArray(), Path.Combine(outDir, "contact_sheet_0746b_playmode.png"));
        }

        [UnityTest]
        public IEnumerator SlowStartle_ExceedingFiveSeconds_IsNotInterrupted_AndSetPlaybackSpeedPreservesMultiplier()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MalePrefabPath);
            Assert.IsNotNull(prefab);
            GameObject inst = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            try
            {
                var anim = inst.GetComponent<Animator>();
                var driver = inst.GetComponent<RemanenciaCreatureAnimationDriver>();
                Assert.IsNotNull(anim);
                Assert.IsNotNull(driver);

                float startleClipLen = 0.70f;
                foreach (AnimationClip c in anim.runtimeAnimatorController.animationClips)
                {
                    if (c != null && string.Equals(c.name, "RC_Startle_Recoil", StringComparison.Ordinal))
                    {
                        startleClipLen = c.length;
                        break;
                    }
                }

                int completedCount = 0;
                RemanenciaCreatureOneShotAction completedAction = RemanenciaCreatureOneShotAction.None;
                driver.OnOneShotCompleted += act =>
                {
                    completedCount++;
                    completedAction = act;
                };

                yield return null;
                driver.SetLocomotionState(RemanenciaCreatureLocomotionState.Walk, 0f);
                yield return null;

                // Multiplier 0.12x makes a 0.70s Startle take ~5.83s (> old 5.0s fixed timeout)
                const float mult = 0.12f;
                Assert.IsTrue(driver.PlayStartle(mult));
                Assert.AreEqual(1.0f * mult, anim.speed, 0.001f);

                // Must still be playing past 5.1s (never aborted by old 5s timeout)
                yield return new WaitForSeconds(5.10f);
                Assert.IsTrue(driver.IsPlayingOneShot, "Slow Startle exceeding 5s was interrupted prematurely.");
                Assert.AreEqual(0, completedCount, "OnOneShotCompleted must not fire before clip finishes.");
                Assert.AreEqual(RemanenciaCreatureAnimationDriver.StartleRecoilHash,
                    anim.GetCurrentAnimatorStateInfo(0).shortNameHash);

                // Updating base PlaybackSpeed mid-one-shot must preserve the active multiplier
                driver.SetPlaybackSpeed(2.0f);
                Assert.AreEqual(2.0f, driver.PlaybackSpeed, 0.001f);
                Assert.AreEqual(2.0f * mult, driver.EffectivePlaybackSpeed, 0.001f);
                Assert.AreEqual(2.0f * mult, anim.speed, 0.001f,
                    "Animator.speed must equal base PlaybackSpeed * active one-shot multiplier.");

                float maxWait = (startleClipLen / (2.0f * mult)) + 1.5f;
                while (driver.IsPlayingOneShot && maxWait > 0f)
                {
                    maxWait -= Time.deltaTime;
                    yield return null;
                }

                Assert.IsFalse(driver.IsPlayingOneShot, "Slow Startle did not finish cleanly after speed update.");
                Assert.AreEqual(1, completedCount, "OnOneShotCompleted must fire exactly once.");
                Assert.AreEqual(RemanenciaCreatureOneShotAction.StartleRecoil, completedAction);
                Assert.AreEqual(RemanenciaCreatureLocomotionState.Walk, driver.CurrentLocomotionState);
                yield return null;
                Assert.AreEqual(RemanenciaCreatureAnimationDriver.WalkHash,
                    anim.GetCurrentAnimatorStateInfo(0).shortNameHash);
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        [UnityTest]
        public IEnumerator BothVariants_SlowTurns_CompleteFull90Degrees_InSemanticLeftRightDirections()
        {
            foreach (string path in new[] { MalePrefabPath, FemalePrefabPath })
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab);
                GameObject inst = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                try
                {
                    var anim = inst.GetComponent<Animator>();
                    var driver = inst.GetComponent<RemanenciaCreatureAnimationDriver>();
                    Assert.IsNotNull(anim);
                    Assert.IsNotNull(driver);

                    float leftClipLen = 1.0f;
                    float rightClipLen = 1.0f;
                    foreach (AnimationClip c in anim.runtimeAnimatorController.animationClips)
                    {
                        if (c == null) continue;
                        if (string.Equals(c.name, "RC_Turn_Left_90", StringComparison.Ordinal)) leftClipLen = c.length;
                        if (string.Equals(c.name, "RC_Turn_Right_90", StringComparison.Ordinal)) rightClipLen = c.length;
                    }

                    int completedCount = 0;
                    RemanenciaCreatureOneShotAction lastCompleted = RemanenciaCreatureOneShotAction.None;
                    driver.OnOneShotCompleted += act =>
                    {
                        completedCount++;
                        lastCompleted = act;
                    };

                    yield return null;
                    driver.SetLocomotionState(RemanenciaCreatureLocomotionState.IdleAlert, 0f);
                    yield return null;

                    // Creature snout faces -transform.forward, so creature's world Left is +transform.right
                    Vector3 startFwd = Vector3.ProjectOnPlane(-inst.transform.forward, Vector3.up).normalized;
                    Vector3 startLeft = Vector3.ProjectOnPlane(inst.transform.right, Vector3.up).normalized;

                    // 1. Slow Left turn: 0.45 * 0.40 = 0.18x -> ~5.56s (> 5s)
                    driver.SetPlaybackSpeed(0.45f);
                    Assert.IsTrue(driver.PlayTurnLeft90(0.40f));
                    float waitLeft = (leftClipLen / (0.45f * 0.40f)) + 1.5f;
                    while (driver.IsPlayingOneShot && waitLeft > 0f)
                    {
                        waitLeft -= Time.deltaTime;
                        yield return null;
                    }

                    Assert.IsFalse(driver.IsPlayingOneShot, $"{path} slow TurnLeft90 timed out.");
                    Assert.AreEqual(1, completedCount);
                    Assert.AreEqual(RemanenciaCreatureOneShotAction.TurnLeft90, lastCompleted);
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.IdleAlert, driver.CurrentLocomotionState);
                    yield return null;

                    Vector3 fwdAfterLeft = Vector3.ProjectOnPlane(-inst.transform.forward, Vector3.up).normalized;
                    float leftYaw = Vector3.SignedAngle(startFwd, fwdAfterLeft, Vector3.up);
                    Assert.AreEqual(90f, Mathf.Abs(leftYaw), 5.0f, $"{path} slow TurnLeft90 angle={leftYaw:F2}");
                    Assert.Greater(Vector3.Dot(fwdAfterLeft, startLeft), 0.98f,
                        $"{path} TurnLeft90 must face creature's semantic left (+X at identity).");

                    // 2. Slow Right turn: 0.45 * 0.40 = 0.18x -> rotates back opposite toward startFwd
                    Vector3 rightTurnWorldDir = Vector3.ProjectOnPlane(-inst.transform.right, Vector3.up).normalized;
                    Assert.IsTrue(driver.PlayTurnRight90(0.40f));
                    float waitRight = (rightClipLen / (0.45f * 0.40f)) + 1.5f;
                    while (driver.IsPlayingOneShot && waitRight > 0f)
                    {
                        waitRight -= Time.deltaTime;
                        yield return null;
                    }

                    Assert.IsFalse(driver.IsPlayingOneShot, $"{path} slow TurnRight90 timed out.");
                    Assert.AreEqual(2, completedCount);
                    Assert.AreEqual(RemanenciaCreatureOneShotAction.TurnRight90, lastCompleted);
                    Assert.AreEqual(RemanenciaCreatureLocomotionState.IdleAlert, driver.CurrentLocomotionState);
                    yield return null;

                    Vector3 fwdAfterRight = Vector3.ProjectOnPlane(-inst.transform.forward, Vector3.up).normalized;
                    float rightYaw = Vector3.SignedAngle(fwdAfterLeft, fwdAfterRight, Vector3.up);
                    Assert.AreEqual(90f, Mathf.Abs(rightYaw), 5.0f, $"{path} slow TurnRight90 angle={rightYaw:F2}");
                    Assert.Less(leftYaw * rightYaw, 0f, $"{path} left/right turns must rotate in opposite directions.");
                    Assert.Greater(Vector3.Dot(fwdAfterRight, rightTurnWorldDir), 0.98f,
                        $"{path} TurnRight90 must face creature's semantic right.");
                }
                finally
                {
                    Object.DestroyImmediate(inst);
                }
            }
        }

        [UnityTest]
        public IEnumerator AnimationDriver_FullPathHashDispatch_EntersCarryClimbAndAllControllerStates_WithoutRegression()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FemalePrefabPath);
            Assert.IsNotNull(prefab);
            GameObject inst = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            try
            {
                var anim = inst.GetComponent<Animator>();
                var driver = inst.GetComponent<RemanenciaCreatureAnimationDriver>();
                Assert.IsNotNull(anim);
                Assert.IsNotNull(driver);
                Assert.IsTrue(driver.HasValidAnimator);

                yield return null;

                // 1. Every locomotion and one-shot full-path hash must exist on Base Layer (index 0)
                foreach (RemanenciaCreatureLocomotionState state in Enum.GetValues(typeof(RemanenciaCreatureLocomotionState)))
                {
                    int fullHash = RemanenciaCreatureAnimationDriver.GetStateFullPathHash(state);
                    Assert.IsTrue(
                        anim.HasState(RemanenciaCreatureAnimationDriver.BaseLayerIndex, fullHash),
                        $"Animator must contain locomotion state '{RemanenciaCreatureAnimationDriver.GetStateFullPathName(state)}'.");
                }

                foreach (RemanenciaCreatureOneShotAction action in Enum.GetValues(typeof(RemanenciaCreatureOneShotAction)))
                {
                    if (action == RemanenciaCreatureOneShotAction.None) continue;
                    int fullHash = RemanenciaCreatureAnimationDriver.GetOneShotFullPathHash(action);
                    Assert.IsTrue(
                        anim.HasState(RemanenciaCreatureAnimationDriver.BaseLayerIndex, fullHash),
                        $"Animator must contain one-shot state '{RemanenciaCreatureAnimationDriver.GetOneShotFullPathName(action)}'.");
                }

                // 2. Direct locomotion dispatch enters every state and matches both fullPathHash and shortNameHash
                foreach (RemanenciaCreatureLocomotionState state in Enum.GetValues(typeof(RemanenciaCreatureLocomotionState)))
                {
                    driver.SetLocomotionState(state, 0f);
                    yield return null;

                    AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex);
                    Assert.AreEqual(state, driver.CurrentLocomotionState);
                    Assert.AreEqual(
                        RemanenciaCreatureAnimationDriver.GetStateFullPathHash(state),
                        info.fullPathHash,
                        $"Animator fullPathHash mismatch after commanding '{state}'.");
                    Assert.AreEqual(
                        RemanenciaCreatureAnimationDriver.GetStateHash(state),
                        info.shortNameHash,
                        $"Animator shortNameHash mismatch after commanding '{state}'.");
                }

                // 3. Default cross-fade transition CarryMove -> CarryClimb reaches Base Layer.RC_Carry_Climb_Loop
                driver.SetLocomotionState(RemanenciaCreatureLocomotionState.CarryMove, 0f);
                yield return null;
                Assert.AreEqual(
                    RemanenciaCreatureAnimationDriver.CarryLoopFullPathHash,
                    anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex).fullPathHash);

                driver.SetLocomotionState(RemanenciaCreatureLocomotionState.CarryClimb);
                yield return new WaitForSeconds(0.20f);
                AnimatorStateInfo carryClimbInfo = anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex);
                Assert.AreEqual(RemanenciaCreatureLocomotionState.CarryClimb, driver.CurrentLocomotionState);
                Assert.AreEqual(
                    RemanenciaCreatureAnimationDriver.CarryClimbLoopFullPathHash,
                    carryClimbInfo.fullPathHash,
                    "Cross-fading into CarryClimb must reach Base Layer.RC_Carry_Climb_Loop.");
                Assert.AreEqual(
                    RemanenciaCreatureAnimationDriver.CarryClimbLoopHash,
                    carryClimbInfo.shortNameHash,
                    "CarryClimb shortNameHash must match RC_Carry_Climb_Loop.");
                Assert.AreNotEqual(
                    RemanenciaCreatureAnimationDriver.ClimbUpHash,
                    carryClimbInfo.shortNameHash,
                    "CarryClimb must not resolve to plain RC_Climb_Up_Loop.");

                // 4. One-shot dispatch uses full-path hash and CancelOneShotAndReturn restores CarryClimb via full-path hash
                foreach (RemanenciaCreatureOneShotAction action in new[]
                {
                    RemanenciaCreatureOneShotAction.PickupRemnant,
                    RemanenciaCreatureOneShotAction.DropRemnant,
                    RemanenciaCreatureOneShotAction.StartleRecoil,
                })
                {
                    Assert.IsTrue(driver.PlayOneShot(action, 1.5f), $"PlayOneShot({action}) should start.");
                    AnimatorStateInfo oneShotInfo = anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex);
                    Assert.AreEqual(
                        RemanenciaCreatureAnimationDriver.GetOneShotFullPathHash(action),
                        oneShotInfo.fullPathHash,
                        $"One-shot '{action}' must enter its full-path state immediately.");
                    Assert.AreEqual(
                        RemanenciaCreatureAnimationDriver.GetOneShotHash(action),
                        oneShotInfo.shortNameHash,
                        $"One-shot '{action}' shortNameHash must match its state.");

                    driver.CancelOneShotAndReturn(commitPartialTurnYaw: false);
                    AnimatorStateInfo returnedInfo = anim.GetCurrentAnimatorStateInfo(RemanenciaCreatureAnimationDriver.BaseLayerIndex);
                    Assert.AreEqual(
                        RemanenciaCreatureAnimationDriver.CarryClimbLoopFullPathHash,
                        returnedInfo.fullPathHash,
                        $"CancelOneShotAndReturn after '{action}' must return to Base Layer.RC_Carry_Climb_Loop.");
                    Assert.AreEqual(
                        RemanenciaCreatureAnimationDriver.CarryClimbLoopHash,
                        returnedInfo.shortNameHash);
                }
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        private static void Assemble3x3Sheet(string[] pngPaths, string outPath)
        {
            const int tileW = 640, tileH = 400, cols = 3, rows = 3;
            int w = cols * tileW, h = rows * tileH;
            var sheet = new Texture2D(w, h, TextureFormat.RGB24, false);
            var bg = new Color32[w * h];
            for (int i = 0; i < bg.Length; i++) bg[i] = new Color32(18, 19, 22, 255);
            sheet.SetPixels32(bg);

            for (int idx = 0; idx < Mathf.Min(9, pngPaths.Length); idx++)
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
