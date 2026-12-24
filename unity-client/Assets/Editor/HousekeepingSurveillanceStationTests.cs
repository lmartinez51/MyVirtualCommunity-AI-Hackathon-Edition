using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class HousekeepingSurveillanceStationTests
    {
        private const string ScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";

        [Test]
        public void HousekeepingStorageSurveillanceRoom_AndRestoredServiceUtilityRoom_MatchRevision40()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "BackroomsLevel1Scene must open cleanly.");
            Physics.SyncTransforms();

            string hkPath = "BackroomsLevel1_Root/Backrooms_Architecture/Hotel_NorthWing_M1/NorthWing_HousekeepingCore";

            // 1. Service / Utility Room restored: incorrect infill removed, original Utility <-> Linen framed passage open
            Assert.IsNull(GameObject.Find($"{hkPath}/SurveillanceRoom_NorthWallInfill"),
                "Utility <-> Linen infill must be removed so the internal passage is restored.");
            Assert.IsNotNull(GameObject.Find($"{hkPath}/NorthWing_Housekeeping_UtilityLinenPass_JambL"));
            Assert.IsNotNull(GameObject.Find($"{hkPath}/NorthWing_Housekeeping_UtilityLinenPass_JambR"));
            Assert.IsNotNull(GameObject.Find($"{hkPath}/NorthWing_Housekeeping_UtilityLinenPass_HeaderTrim"));
            Assert.IsNotNull(GameObject.Find($"{hkPath}/NorthWing_Housekeeping_UtilityLinenPass_Transom"));

            // 2. Monitor relocated to Housekeeping Storage west wall (-15.8475, -48.50, 15.00), facing east (1, 0, 0)
            GameObject cctvRoot = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame");
            Assert.IsNotNull(cctvRoot);
            Assert.AreEqual(-15.8475f, cctvRoot.transform.position.x, 1e-4f);
            Assert.AreEqual(-48.50f, cctvRoot.transform.position.y, 1e-4f);
            Assert.AreEqual(15.00f, cctvRoot.transform.position.z, 1e-4f);
            Assert.AreEqual(1f, cctvRoot.transform.lossyScale.x, 1e-4f);
            Assert.AreEqual(1f, cctvRoot.transform.lossyScale.y, 1e-4f);
            Assert.AreEqual(1f, cctvRoot.transform.lossyScale.z, 1e-4f);

            Transform bezelTr = cctvRoot.transform.Find("CctvFrame_Bezel");
            Transform feedTr = cctvRoot.transform.Find("CctvFrame_Feed");
            Assert.IsNotNull(bezelTr);
            Assert.IsNotNull(feedTr);

            Vector3 screenNormalWorld = feedTr.TransformDirection(Vector3.forward);
            Assert.AreEqual(1f, screenNormalWorld.x, 1e-4f, "Monitor screen normal must face east (+1,0,0).");
            Assert.AreEqual(0f, screenNormalWorld.y, 1e-4f);
            Assert.AreEqual(0f, screenNormalWorld.z, 1e-4f);

            Vector3 bezelBackWorld = bezelTr.TransformPoint(new Vector3(0f, 0f, -0.5f));
            Assert.AreEqual(-15.8700f, bezelBackWorld.x, 1e-4f, "Bezel back must sit flush against west wall face X = -15.8700.");

            // Optical settings & ORE-03 validation defaults
            var reveal = feedTr.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(reveal);
            Assert.IsTrue(reveal.enabled);
            Assert.IsFalse(reveal.AutoStartOnLoad, "Hotel surveillance monitor is progression-gated (surfaceRole), not auto-started.");
            Assert.AreEqual(0.190f, reveal.ModulationDepthM, 1e-4f);
            Assert.AreEqual("106-B", reveal.MessagePayload);
            Assert.IsFalse(reveal.FlipHorizontalUv, "flipHorizontalUv must remain 0.");
            Assert.AreEqual(0.50f, reveal.BackgroundLumaSrgb, 1e-4f);
            Assert.IsTrue(reveal.LinearAverage);
            Assert.AreEqual(0f, reveal.NullTrim, 1e-4f);
            Assert.AreEqual(2, reveal.FramesPerCycleN);
            Assert.IsFalse(reveal.EnablePhasePairScreenRegistration);
            Assert.IsFalse(reveal.EnableDiagnosticsLogging, "Production final build must default diagnostics logging to OFF.");
            Assert.IsFalse(reveal.EnableTemporaryCalibrationKeys, "Calibration keys must be locked for normal players.");
            Assert.IsFalse(reveal.IsDeveloperCalibrationUnlocked);
            Assert.IsFalse(reveal.EnforceExclusiveFullscreenInPlayer, "Scene reveal must never force ExclusiveFullScreen.");

            // 3. Enlarged 2.30m x 0.72m x 0.76m open-frame worktable in Housekeeping Storage
            GameObject tableGo = GameObject.Find($"{hkPath}/Housekeeping_SurveillanceConsole");
            Assert.IsNotNull(tableGo);
            Assert.AreEqual(-15.48f, tableGo.transform.position.x, 1e-4f);
            Assert.AreEqual(-49.62f, tableGo.transform.position.y, 1e-4f);
            Assert.AreEqual(15.00f, tableGo.transform.position.z, 1e-4f);
            Assert.IsNull(tableGo.GetComponent<BoxCollider>());

            BoxCollider topCol = tableGo.transform.Find("Worktable_TopSlab").GetComponent<BoxCollider>();
            Assert.AreEqual(2.30f, topCol.bounds.size.z, 1e-3f);
            Assert.AreEqual(0.72f, topCol.bounds.size.x, 1e-3f);
            Assert.AreEqual(-49.24f, topCol.bounds.max.y, 1e-3f);
            Assert.AreEqual(-15.84f, topCol.bounds.min.x, 1e-3f);

            // Open knee space >= 0.85m W, >= 0.45m D, >= 0.65m H
            BoxCollider southEndCol = tableGo.transform.Find("Worktable_EndFrameS_Collider").GetComponent<BoxCollider>();
            BoxCollider northEndCol = tableGo.transform.Find("Worktable_EndFrameN_Collider").GetComponent<BoxCollider>();
            float kneeWidth = northEndCol.bounds.min.z - southEndCol.bounds.max.z;
            float kneeHeight = topCol.bounds.min.y - southEndCol.bounds.min.y;
            Assert.GreaterOrEqual(kneeWidth, 0.85f);
            Assert.GreaterOrEqual(kneeHeight, 0.65f);

            // Tabletop keyboard, mouse, and analog control unit
            Assert.IsNotNull(tableGo.transform.Find("Worktable_Keyboard"));
            Assert.IsNotNull(tableGo.transform.Find("Worktable_Mouse"));
            Assert.IsNotNull(tableGo.transform.Find("Worktable_AnalogControlUnit"));

            // 4. Reused Hotel_AuxDeskPhone: single instance on tabletop Y = -49.24
            GameObject workstation = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            Assert.IsNotNull(workstation);
            Assert.IsNull(workstation.transform.Find("Hotel_AuxDeskPhone"));

            Transform movedPhone = tableGo.transform.Find("Hotel_AuxDeskPhone");
            Assert.IsNotNull(movedPhone);
            Assert.AreEqual(-49.24f, movedPhone.position.y, 1e-3f);
            Assert.GreaterOrEqual(movedPhone.childCount, 7, "Detailed 1990s desk phone model must keep at least its original parts.");

            var allPhones = Object.FindObjectsByType<RemanenciaAuxDeskPhone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, allPhones.Length, "Exactly one Hotel_AuxDeskPhone instance must exist.");
            Assert.IsTrue(allPhones[0].enabled, "Hotel_AuxDeskPhone is the active ringing telephone (simplified exit flow).");

            // 5. Bilingual sign above Housekeeping Storage entrance (Z = 14.90)
            GameObject signGo = GameObject.Find($"{hkPath}/Hotel_Sign_SurveillanceRoom");
            Assert.IsNotNull(signGo, "Hotel_Sign_SurveillanceRoom must exist above Housekeeping Storage entrance.");
            Assert.AreEqual(14.90f, signGo.transform.position.z, 1e-3f);
            Assert.Greater(signGo.transform.position.y, -47.80f);
            Assert.IsNotNull(signGo.GetComponent<MeshRenderer>().sharedMaterial);

            // 6. Preserved Service / Utility Room environmental elements & invariants
            Assert.IsNotNull(GameObject.Find("Hotel_Evidence_Cobalt60RumorNote"));
            Assert.IsNotNull(GameObject.Find("Faunal_Utility_Traces"));
            Assert.IsNotNull(GameObject.Find($"{hkPath}/NorthWing_FutureAnchor_WestFrameTop"));
            Assert.IsNotNull(GameObject.Find($"{hkPath}/NorthWing_Housekeeping_StorageWallE_Transom"));
            Assert.IsNotNull(GameObject.Find($"{hkPath}/NorthWing_Housekeeping_UtilityWallE_South"));
            // 4 children since the room-103 payphone terminal was removed.
            Assert.AreEqual(4, GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects").transform.childCount);
            Assert.AreEqual(18, Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        }

        [Test]
        public void MovementSuppression_SuppressesImmediatelyAndFadesInPairLockedAfter750msQuietPeriod()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject feed = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed");
            Assert.IsNotNull(feed);
            var reveal = feed.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(reveal);

            bool prevDiag = reveal.EnableDiagnosticsLogging;
            reveal.EnableDiagnosticsLogging = false;
            try
            {
                Assert.IsTrue(reveal.BeginReveal(), "BeginReveal must succeed on CCTV feed.");
                Material mat = feed.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.IsNotNull(mat);

                // 1. Initial stationary state -> m = 0.190, fade gain = 1.0
                Assert.IsFalse(reveal.IsMovementSuppressed);
                Assert.AreEqual(1f, reveal.FadeInGain, 1e-5f);
                Assert.AreEqual(0.190f, reveal.EffectiveModulationDepthM, 1e-4f);
                Vector4 bgVec = mat.GetVector("_BgColor");
                Vector4 lowStat = mat.GetVector("_LowColor");
                Vector4 highStat = mat.GetVector("_HighColor");
                Assert.Greater(Mathf.Abs(highStat.x - lowStat.x), 0.01f, "Stationary optical pair must have non-zero modulation.");

                // 2. Keyboard movement -> immediate runtime m = 0
                Assert.IsTrue(RemanenciaTemporalOpticalReveal.DetectMoveOrLookInput(Vector2.up, Vector2.zero, Vector2.zero, true, Vector2.zero));
                reveal.UpdateMovementSuppression(true, 1f / 60f);
                reveal.StepFrame(1f / 60f);
                Assert.IsTrue(reveal.IsMovementSuppressed);
                Assert.AreEqual(0f, reveal.FadeInGain, 1e-5f);
                Assert.AreEqual(0f, reveal.EffectiveModulationDepthM, 1e-5f);
                Assert.AreEqual(bgVec.x, mat.GetVector("_LowColor").x, 1e-5f);
                Assert.AreEqual(bgVec.x, mat.GetVector("_HighColor").x, 1e-5f);

                // 3. Controller left-stick movement (beyond deadzone 0.15)
                Assert.IsTrue(RemanenciaTemporalOpticalReveal.DetectMoveOrLookInput(Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, true, Vector2.zero));
                Assert.IsFalse(RemanenciaTemporalOpticalReveal.DetectMoveOrLookInput(Vector2.zero, new Vector2(0.05f, 0f), Vector2.zero, true, Vector2.zero));

                // 4. Mouse look (locked cursor only) & real camera pose motion
                Assert.IsTrue(RemanenciaTemporalOpticalReveal.DetectMoveOrLookInput(Vector2.zero, Vector2.zero, new Vector2(2f, 0f), true, Vector2.zero));
                Assert.IsFalse(RemanenciaTemporalOpticalReveal.DetectMoveOrLookInput(Vector2.zero, Vector2.zero, new Vector2(2f, 0f), false, Vector2.zero),
                    "Unlocked UI mouse movement must not trigger suppression.");
                Assert.IsFalse(RemanenciaTemporalOpticalReveal.DetectCameraPoseMotion(Vector3.zero, Quaternion.identity, Vector3.zero, Quaternion.identity));
                Assert.IsTrue(RemanenciaTemporalOpticalReveal.DetectCameraPoseMotion(Vector3.zero, Quaternion.identity, new Vector3(0.001f, 0f, 0f), Quaternion.identity));
                Assert.IsTrue(RemanenciaTemporalOpticalReveal.DetectCameraPoseMotion(Vector3.zero, Quaternion.identity, Vector3.zero, Quaternion.Euler(0f, 0.05f, 0f)));

                // 5. Controller right-stick look
                Assert.IsTrue(RemanenciaTemporalOpticalReveal.DetectMoveOrLookInput(Vector2.zero, Vector2.zero, Vector2.zero, true, new Vector2(0f, 0.4f)));

                // 6. Continuous input keeps display suppressed
                for (int i = 0; i < 10; i++)
                {
                    reveal.UpdateMovementSuppression(true, 0.05f);
                    reveal.StepFrame(0.05f);
                    Assert.IsTrue(reveal.IsMovementSuppressed);
                    Assert.AreEqual(0f, reveal.EffectiveModulationDepthM, 1e-5f);
                }

                // 7. Brief interruption (400 ms < 750 ms) remains suppressed, new input restarts timer, 700 ms still suppressed
                reveal.UpdateMovementSuppression(false, 0.400f);
                Assert.IsTrue(reveal.IsMovementSuppressed, "Must stay suppressed before 750 ms quiet period elapses.");
                reveal.UpdateMovementSuppression(true, 0.016f);
                Assert.AreEqual(0f, reveal.StationaryQuietTimerSeconds, 1e-5f, "New input must restart quiet timer.");
                reveal.UpdateMovementSuppression(false, 0.700f);
                Assert.IsTrue(reveal.IsMovementSuppressed, "Must stay suppressed at 700 ms after timer restart.");

                // Align frameCounter onto Phase A (+1) so next StepFrame is Phase B (-1) and verify fade-in waits for Phase A
                while ((reveal.FrameCounter % 2) != 0)
                {
                    reveal.StepFrame(1f / 60f);
                }

                // 8. Crossing 750 ms schedules pair-locked fade-in starting on Phase A
                reveal.UpdateMovementSuppression(false, 0.060f);
                Assert.IsFalse(reveal.IsMovementSuppressed);
                Assert.IsTrue(reveal.IsFadingIn);

                // Next step hits Phase B (-1): must wait cleanly at 0 depth so there is no orphan half-cycle flash
                reveal.StepFrame(1f / 60f);
                Assert.AreEqual(-1f, reveal.CurrentPolarity, 1e-5f);
                Assert.AreEqual(0f, reveal.EffectiveModulationDepthM, 1e-5f, "Fade-in must wait for a Phase-A start.");

                // 9. Every (Phase A, Phase B) pair during 650 ms ramp shares the exact same amplitude and rises monotonically to 0.150
                float prevPairDepth = 0f;
                for (int pair = 0; pair < 25; pair++)
                {
                    float dt = 1f / 60f;
                    reveal.UpdateMovementSuppression(false, dt);
                    reveal.StepFrame(dt);
                    Assert.AreEqual(1f, reveal.CurrentPolarity, 1e-5f);
                    float depthA = reveal.EffectiveModulationDepthM;

                    reveal.UpdateMovementSuppression(false, dt);
                    reveal.StepFrame(dt);
                    Assert.AreEqual(-1f, reveal.CurrentPolarity, 1e-5f);
                    float depthB = reveal.EffectiveModulationDepthM;

                    Assert.AreEqual(depthA, depthB, 1e-6f, $"Pair {pair}: Phase A and Phase B must share exact fade amplitude.");
                    Assert.GreaterOrEqual(depthA, prevPairDepth - 1e-6f, "Fade-in amplitude must be monotonically non-decreasing.");
                    prevPairDepth = depthA;
                }

                Assert.IsFalse(reveal.IsFadingIn);
                Assert.AreEqual(1f, reveal.FadeInGain, 1e-4f);
                Assert.AreEqual(0.190f, reveal.EffectiveModulationDepthM, 1e-4f);
                Assert.AreEqual(lowStat.x, mat.GetVector("_LowColor").x, 1e-5f);
                Assert.AreEqual(highStat.x, mat.GetVector("_HighColor").x, 1e-5f);

                // 10. Re-triggering movement mid-fade-in suppresses immediately back to 0
                reveal.UpdateMovementSuppression(true, 0.016f);
                reveal.StepFrame(0.016f);
                Assert.IsTrue(reveal.IsMovementSuppressed);
                Assert.AreEqual(0f, reveal.EffectiveModulationDepthM, 1e-5f);
                reveal.UpdateMovementSuppression(false, 0.800f);
                reveal.StepFrame(1f / 60f);
                reveal.StepFrame(1f / 60f);
                if (reveal.CurrentPolarity > 0f)
                {
                    reveal.UpdateMovementSuppression(false, 1f / 60f);
                    reveal.StepFrame(1f / 60f);
                }
                Assert.IsTrue(reveal.IsFadingIn);
                reveal.UpdateMovementSuppression(true, 0.016f);
                Assert.IsTrue(reveal.IsMovementSuppressed);
                Assert.IsFalse(reveal.IsClosingOrphanPhaseA);
                Assert.AreEqual(0f, reveal.FadeInGain, 1e-5f);
                Assert.AreEqual(0f, reveal.EffectiveModulationDepthM, 1e-5f);

                // 11. EndReveal() lifecycle cleanup never leaves display suppressed
                reveal.EndReveal();
                Assert.IsFalse(reveal.IsMovementSuppressed, "EndReveal must clear runtime suppression.");
                Assert.AreEqual(1f, reveal.FadeInGain, 1e-5f, "EndReveal must reset fade gain.");
                Assert.AreEqual(0.190f, reveal.ModulationDepthM, 1e-4f, "Serialized m = 0.190 must remain intact.");
            }
            finally
            {
                reveal.EndReveal();
                reveal.EnableDiagnosticsLogging = prevDiag;
            }
        }

        [Test]
        public void PacingLossSuppression_SuppressesOnSpikeAndRestoresCleanlyOnPhasePairBoundary()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject feed = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed");
            Assert.IsNotNull(feed);
            var reveal = feed.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(reveal);

            int savedVSync = QualitySettings.vSyncCount;
            int savedTargetFps = Application.targetFrameRate;
            bool prevDiag = reveal.EnableDiagnosticsLogging;
            reveal.EnableDiagnosticsLogging = false;

            try
            {
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = -1;

                Assert.IsTrue(reveal.BeginReveal(), "BeginReveal must succeed.");
                Material mat = feed.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.IsNotNull(mat);
                Vector4 bgVec = mat.GetVector("_BgColor");

                Assert.IsFalse(reveal.IsPacingSuppressed);
                Assert.AreEqual(0, reveal.PacingSuppressionCount);
                Assert.AreEqual(0.190f, reveal.EffectiveModulationDepthM, 1e-4f);

                // 1. Single isolated spike must NOT suppress; 2 consecutive slow frames (> 22.5 ms) suppress to neutral
                reveal.UpdatePacingSuppression(0.033f);
                reveal.StepFrame(0.033f);
                Assert.IsFalse(reveal.IsPacingSuppressed, "A single isolated pacing spike must not trigger suppression.");
                Assert.AreEqual(0, reveal.PacingSuppressionCount);

                reveal.UpdatePacingSuppression(0.033f);
                reveal.StepFrame(0.033f);
                Assert.IsTrue(reveal.IsPacingSuppressed);
                Assert.AreEqual(1, reveal.PacingSuppressionCount);
                Assert.AreEqual(0f, reveal.EffectiveModulationDepthM, 1e-5f);
                Assert.AreEqual(bgVec.x, mat.GetVector("_LowColor").x, 1e-5f);
                Assert.AreEqual(bgVec.x, mat.GetVector("_HighColor").x, 1e-5f);

                // 2. Clean frames < 300 ms remain suppressed (~166 ms)
                for (int i = 0; i < 10; i++)
                {
                    reveal.UpdatePacingSuppression(1f / 60f);
                    reveal.StepFrame(1f / 60f);
                    Assert.IsTrue(reveal.IsPacingSuppressed, "Must remain suppressed before 300 ms clean pacing elapses.");
                    Assert.AreEqual(0f, reveal.EffectiveModulationDepthM, 1e-5f);
                }

                // 3. Clean frames past 300 ms restore on next Phase-A boundary with smooth fade-in (not instant 0.190)
                for (int i = 0; i < 12 && reveal.IsPacingSuppressed; i++)
                {
                    reveal.UpdatePacingSuppression(1f / 60f);
                    reveal.StepFrame(1f / 60f);
                }
                Assert.IsFalse(reveal.IsPacingSuppressed, "Clean pacing >= 300 ms must restore reveal.");
                Assert.AreEqual(1f, reveal.CurrentPolarity, 1e-4f, "Pacing recovery must resume cleanly on Phase A (+1).");
                Assert.IsTrue(reveal.IsFadingIn, "Pacing recovery must fade in smoothly instead of jumping to full depth.");
                Assert.Less(reveal.EffectiveModulationDepthM, 0.05f, "First frame after recovery must start near zero depth.");

                // 4. Advance through fade-in to reach full 0.190
                for (int i = 0; i < 45; i++)
                {
                    reveal.UpdatePacingSuppression(1f / 60f);
                    reveal.StepFrame(1f / 60f);
                }
                Assert.IsFalse(reveal.IsFadingIn);
                Assert.AreEqual(0.190f, reveal.EffectiveModulationDepthM, 1e-4f);
            }
            finally
            {
                reveal.EndReveal();
                reveal.EnableDiagnosticsLogging = prevDiag;
                QualitySettings.vSyncCount = savedVSync;
                Application.targetFrameRate = savedTargetFps;
            }
        }

        [Test]
        public void TemporaryCalibrationControls_AdjustClampAndResetCorrectly()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject feed = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed");
            Assert.IsNotNull(feed);
            var reveal = feed.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(reveal);

            bool prevDiag = reveal.EnableDiagnosticsLogging;
            reveal.EnableDiagnosticsLogging = false;

            try
            {
                Assert.IsTrue(reveal.BeginReveal(), "BeginReveal must succeed.");
                Material mat = feed.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.IsNotNull(mat);

                Assert.IsFalse(reveal.IsDeveloperCalibrationUnlocked);
                Assert.IsFalse(reveal.IsLiveCalibrationEnabled, "Calibration must start locked for normal players.");

                reveal.SetDeveloperCalibrationUnlocked(true);
                Assert.IsTrue(reveal.IsDeveloperCalibrationUnlocked);
                Assert.IsTrue(reveal.IsLiveCalibrationEnabled);
                Assert.IsTrue(reveal.ShowCalibrationHud);

                Assert.AreEqual(0.190f, reveal.CalibratedDepthM, 1e-4f);

                reveal.AdjustCalibrationDepthM(0.005f);
                Assert.AreEqual(0.195f, reveal.CalibratedDepthM, 1e-4f);

                reveal.AdjustCalibrationDepthM(-0.001f);
                Assert.AreEqual(0.194f, reveal.CalibratedDepthM, 1e-4f);

                reveal.SetCalibrationDepthM(0.01f);
                Assert.AreEqual(0.050f, reveal.CalibratedDepthM, 1e-4f);

                reveal.SetCalibrationDepthM(0.50f);
                Assert.AreEqual(0.250f, reveal.CalibratedDepthM, 1e-4f);

                RemanenciaTemporalOpticalReveal.ComputeValidatedPair(
                    0.50f, 0.250f, 0f, true,
                    out _, out float low250Lin, out float high250Lin, out _, out _);
                Assert.AreEqual(low250Lin, mat.GetVector("_LowColor").x, 1e-4f);
                Assert.AreEqual(high250Lin, mat.GetVector("_HighColor").x, 1e-4f);

                reveal.SetCalibrationDepthM(RemanenciaTemporalOpticalReveal.LiveCalibrationDefaultDepthM);
                Assert.AreEqual(0.150f, reveal.CalibratedDepthM, 1e-4f);

                reveal.SetDeveloperCalibrationUnlocked(false);
                Assert.IsFalse(reveal.IsDeveloperCalibrationUnlocked);
                Assert.IsFalse(reveal.IsLiveCalibrationEnabled);
                Assert.IsFalse(reveal.ShowCalibrationHud);

                reveal.SetDeveloperCalibrationUnlocked(true);
                Assert.IsTrue(reveal.IsDeveloperCalibrationUnlocked);
                reveal.EndReveal();
                Assert.IsFalse(reveal.IsDeveloperCalibrationUnlocked, "EndReveal must re-lock developer calibration.");
            }
            finally
            {
                reveal.EndReveal();
                reveal.EnableDiagnosticsLogging = prevDiag;
            }
        }

        [Test]
        public void ClosingPhaseBPairLock_CancelsOrphanPhaseAOnSuddenMovement_AndReleasesNextFrame()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject feed = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed");
            Assert.IsNotNull(feed);
            var reveal = feed.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(reveal);

            GameObject camGo = new GameObject("TestMainCamera");
            camGo.tag = "MainCamera";
            Camera mainCam = camGo.AddComponent<Camera>();
            mainCam.transform.position = feed.transform.position + feed.transform.forward * 2.0f;
            mainCam.transform.LookAt(feed.transform.position);

            Vector3[] corners =
            {
                new Vector3(-0.5f, -0.5f, 0.5f),
                new Vector3( 0.5f, -0.5f, 0.5f),
                new Vector3( 0.5f,  0.5f, 0.5f),
                new Vector3(-0.5f,  0.5f, 0.5f)
            };

            bool prevDiag = reveal.EnableDiagnosticsLogging;
            bool prevReg = reveal.EnablePhasePairScreenRegistration;
            reveal.EnableDiagnosticsLogging = false;
            reveal.EnablePhasePairScreenRegistration = false;

            try
            {
                Assert.IsTrue(reveal.BeginReveal(), "BeginReveal must succeed.");
                Material mat = feed.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.IsNotNull(mat);

                // Step cleanly until an emitted Phase A (+1) at full 0.150 depth
                reveal.StepFrame(1f / 60f); // frame 1 -> -1
                reveal.StepFrame(1f / 60f); // frame 2 -> +1
                Assert.AreEqual(1f, reveal.CurrentPolarity, 1e-5f);
                Assert.AreEqual(0.190f, reveal.EffectiveModulationDepthM, 1e-4f);

                // Capture Phase A screen-space projection
                reveal.ProcessCameraPreRender(mainCam);
                Assert.AreEqual(0f, mat.GetFloat("_UseLockedClipMatrix"), 1e-4f);
                Vector2[] phaseAPx = reveal.ProjectLocalVerticesToScreenPixels(mainCam, corners, 1920, 1080);

                // Sudden movement right after orphan Phase A (+1): must emit 1 closing Phase B (-1) at 0.190 locked to Phase-A pixels
                mainCam.transform.position += mainCam.transform.right * 0.25f + mainCam.transform.forward * 0.10f;
                mainCam.transform.Rotate(0f, 4.0f, 0f);
                reveal.UpdateMovementSuppression(true, 1f / 60f);
                reveal.StepFrame(1f / 60f);

                Assert.IsTrue(reveal.IsMovementSuppressed);
                Assert.IsTrue(reveal.IsClosingOrphanPhaseA, "Sudden movement after orphan Phase A must trigger 1-frame Closing Phase B.");
                Assert.AreEqual(1, reveal.ClosingPairCount);
                Assert.AreEqual(-1f, reveal.CurrentPolarity, 1e-5f);
                Assert.AreEqual(0.190f, reveal.EffectiveModulationDepthM, 1e-4f);

                reveal.ProcessCameraPreRender(mainCam);
                Assert.AreEqual(1f, mat.GetFloat("_UseLockedClipMatrix"), 1e-4f, "Closing Phase B must lock screen-space projection to Phase A.");
                Vector2[] closingPhaseBPx = reveal.ProjectLocalVerticesToScreenPixels(mainCam, corners, 1920, 1080);
                for (int i = 0; i < corners.Length; i++)
                {
                    float err = Vector2.Distance(phaseAPx[i], closingPhaseBPx[i]);
                    Assert.LessOrEqual(err, 0.5f, $"Closing Phase B corner {i} drifted from Phase A pixels by {err}px.");
                }

                // Very next frame releases clip lock and drops to neutral gray (m = 0)
                reveal.UpdateMovementSuppression(true, 1f / 60f);
                reveal.StepFrame(1f / 60f);
                reveal.ProcessCameraPreRender(mainCam);
                Assert.IsFalse(reveal.IsClosingOrphanPhaseA);
                Assert.AreEqual(0f, reveal.EffectiveModulationDepthM, 1e-5f);
                Assert.AreEqual(0f, mat.GetFloat("_UseLockedClipMatrix"), 1e-4f);

                // Recover from suppression into Phase A (+1) then complete Phase B (-1), then move suddenly -> NO closing frame needed
                reveal.UpdateMovementSuppression(false, 0.800f);
                for (int i = 0; i < 45; i++)
                {
                    reveal.UpdateMovementSuppression(false, 1f / 60f);
                    reveal.StepFrame(1f / 60f);
                }
                Assert.IsFalse(reveal.IsFadingIn);
                if (reveal.CurrentPolarity > 0f)
                {
                    reveal.StepFrame(1f / 60f); // finish Phase B (-1)
                }
                Assert.AreEqual(-1f, reveal.CurrentPolarity, 1e-5f);

                int prevCloseCount = reveal.ClosingPairCount;
                reveal.UpdateMovementSuppression(true, 1f / 60f);
                reveal.StepFrame(1f / 60f);
                Assert.IsFalse(reveal.IsClosingOrphanPhaseA, "Movement after completed Phase B must suppress directly to neutral.");
                Assert.AreEqual(prevCloseCount, reveal.ClosingPairCount);
                Assert.AreEqual(0f, reveal.EffectiveModulationDepthM, 1e-5f);
            }
            finally
            {
                reveal.EndReveal();
                reveal.EnablePhasePairScreenRegistration = prevReg;
                reveal.EnableDiagnosticsLogging = prevDiag;
                Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void InterferencePulse_TriggersOnSuddenMovementOrPacingSpike_DecaysToZero_AndNeverFiresWhileStationary()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject feed = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed");
            Assert.IsNotNull(feed);
            var reveal = feed.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(reveal);

            int savedVSync = QualitySettings.vSyncCount;
            int savedTargetFps = Application.targetFrameRate;
            bool prevDiag = reveal.EnableDiagnosticsLogging;
            reveal.EnableDiagnosticsLogging = false;

            try
            {
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = -1;

                Assert.IsTrue(reveal.BeginReveal(), "BeginReveal must succeed.");
                Material mat = feed.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.IsNotNull(mat);

                // 1. Stationary baseline -> 0 interference
                reveal.StepFrame(1f / 60f);
                reveal.StepFrame(1f / 60f);
                Assert.IsFalse(reveal.IsInterferencePulseActive);
                Assert.AreEqual(0, reveal.InterferencePulseCount);
                Assert.AreEqual(0f, reveal.InterferenceStrength, 1e-5f);
                Assert.AreEqual(0f, mat.GetFloat("_InterferenceStrength"), 1e-5f);

                // 2. Sudden movement from active stationary reveal -> triggers peak pulse (1.0)
                reveal.UpdateMovementSuppression(true, 1f / 60f);
                reveal.StepFrame(1f / 60f);
                Assert.IsTrue(reveal.IsInterferencePulseActive);
                Assert.AreEqual(1, reveal.InterferencePulseCount);
                Assert.AreEqual(1f, reveal.InterferenceStrength, 1e-4f);
                Assert.AreEqual(1f, mat.GetFloat("_InterferenceStrength"), 1e-4f);

                // 3. Continuing movement does NOT re-trigger pulse
                for (int i = 0; i < 3; i++)
                {
                    reveal.UpdateMovementSuppression(true, 1f / 60f);
                    reveal.StepFrame(1f / 60f);
                    Assert.AreEqual(1, reveal.InterferencePulseCount, "Continuous movement must not re-trigger pulse.");
                }

                // 4. Advance past 220 ms -> decays smoothly back to 0
                for (int i = 0; i < 20; i++)
                {
                    reveal.UpdateMovementSuppression(true, 1f / 60f);
                    reveal.StepFrame(1f / 60f);
                }
                Assert.IsFalse(reveal.IsInterferencePulseActive);
                Assert.AreEqual(0f, reveal.InterferenceStrength, 1e-5f);
                Assert.AreEqual(0f, mat.GetFloat("_InterferenceStrength"), 1e-5f);

                // 5. Return to stationary full depth -> remains 0 throughout stationary viewing
                reveal.UpdateMovementSuppression(false, 0.800f);
                for (int i = 0; i < 45; i++)
                {
                    reveal.UpdateMovementSuppression(false, 1f / 60f);
                    reveal.StepFrame(1f / 60f);
                    Assert.AreEqual(0f, reveal.InterferenceStrength, 1e-5f, "Stationary viewing must stay completely free of interference.");
                    Assert.AreEqual(0f, mat.GetFloat("_InterferenceStrength"), 1e-5f);
                }

                // 6. Even 2 consecutive pacing spikes while stationary must NOT fire the movement-only interference glitch
                reveal.UpdatePacingSuppression(0.033f);
                reveal.StepFrame(0.033f);
                reveal.UpdatePacingSuppression(0.033f);
                reveal.StepFrame(0.033f);
                Assert.IsTrue(reveal.IsPacingSuppressed);
                Assert.IsFalse(reveal.IsInterferencePulseActive, "Pacing spikes without movement must not trigger interference glitch.");
                Assert.AreEqual(1, reveal.InterferencePulseCount);
                Assert.AreEqual(0f, reveal.InterferenceStrength, 1e-5f);
                Assert.AreEqual(0f, mat.GetFloat("_InterferenceStrength"), 1e-5f);

                reveal.EndReveal();
                Assert.IsFalse(reveal.IsInterferencePulseActive);
                Assert.AreEqual(0f, reveal.InterferenceStrength, 1e-5f);
            }
            finally
            {
                reveal.EndReveal();
                reveal.EnableDiagnosticsLogging = prevDiag;
                QualitySettings.vSyncCount = savedVSync;
                Application.targetFrameRate = savedTargetFps;
            }
        }
    }
}
