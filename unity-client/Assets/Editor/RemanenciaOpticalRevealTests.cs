using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class RemanenciaOpticalRevealTests
    {
        [Test]
        public void MessageMask_SupportsConfigurablePayloads_PointFiltered()
        {
            Texture2D tex111B = RemanenciaTemporalMessageMask.CreateMessageTexture("111-B");
            Texture2D tex102 = RemanenciaTemporalMessageMask.CreateMessageTexture("102");
            try
            {
                Assert.AreEqual(512, tex111B.width);
                Assert.AreEqual(FilterMode.Point, tex111B.filterMode);
                Assert.Greater(CountLitPixels(tex111B), 1000);
                Assert.Greater(CountLitPixels(tex102), 500);
            }
            finally
            {
                Object.DestroyImmediate(tex111B);
                Object.DestroyImmediate(tex102);
            }
        }

        [Test]
        public void DepthSettings_ClampToValidatedRange_AndLinearMeanMatchesBg()
        {
            GameObject go = new GameObject("TestReveal");
            try
            {
                var reveal = go.AddComponent<RemanenciaTemporalOpticalReveal>();
                Assert.AreEqual("106-B", reveal.MessagePayload);
                Assert.AreEqual(0.174f, reveal.ModulationDepthM, 1e-4f);
                Assert.AreEqual(2, reveal.FramesPerCycleN);
                Assert.IsTrue(reveal.LinearAverage);
                Assert.AreEqual(0f, reveal.NullTrim, 1e-6f);

                reveal.ModulationDepthM = 0.05f;
                Assert.AreEqual(0.150f, reveal.ModulationDepthM, 1e-4f);
                reveal.ModulationDepthM = 0.40f;
                Assert.AreEqual(0.200f, reveal.ModulationDepthM, 1e-4f);

                RemanenciaTemporalOpticalReveal.ComputeValidatedPair(
                    0.50f, 0.174f, 0f, true,
                    out float bgLin, out float lowLin, out float highLin, out _, out _);
                Assert.AreEqual(bgLin, 0.5f * (lowLin + highLin), 1e-4f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Reveal_AcceptsBoth30FpsAnd60Fps_NeverShutsDownOn30FpsDeltas_RunsBeyond60Seconds_AndRestoresMaterial()
        {
            GameObject feedGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Material origMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            MeshRenderer mr = feedGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = origMat;

            var reveal = feedGo.AddComponent<RemanenciaTemporalOpticalReveal>();
            reveal.TargetScreenRenderer = mr;
            reveal.RevealShader = Shader.Find("Remanencia/TemporalOpticalReveal");

            int savedVSync = QualitySettings.vSyncCount;
            int savedTargetFps = Application.targetFrameRate;

            try
            {
                // 30 FPS / VSync=2 profile must start and never trigger pacing shutdown
                QualitySettings.vSyncCount = 2;
                Application.targetFrameRate = 30;
                Assert.IsTrue(reveal.BeginReveal());
                Assert.IsTrue(reveal.IsRevealActive);
                Assert.IsTrue(reveal.HasRuntimeShaderAndMask);
                Assert.AreEqual(2, QualitySettings.vSyncCount, "Must not modify QualitySettings.vSyncCount.");
                Assert.AreEqual(30, Application.targetFrameRate, "Must not modify Application.targetFrameRate.");

                // Simulate > 65 seconds at 30 FPS (2000 frames @ 33.3ms + occasional 50ms spike)
                float prevPolarity = reveal.CurrentPolarity;
                for (int i = 0; i < 2000; i++)
                {
                    float dt = (i % 50 == 0) ? 0.050f : (1f / 30f);
                    reveal.StepFrame(dt);
                    Assert.IsTrue(reveal.IsRevealActive, "Reveal must remain active indefinitely beyond 60s.");
                    Assert.AreEqual(-prevPolarity, reveal.CurrentPolarity, 1e-5f, "Polarity must alternate every rendered frame.");
                    prevPolarity = reveal.CurrentPolarity;
                }

                // 60 FPS / VSync=1 profile also runs unrestricted
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = 60;
                reveal.StepFrame(1f / 60f);
                Assert.IsTrue(reveal.IsRevealActive);
                Assert.AreEqual(1, QualitySettings.vSyncCount);
                Assert.AreEqual(60, Application.targetFrameRate);

                // Cleanup restores original material
                reveal.EndReveal();
                Assert.AreSame(origMat, mr.sharedMaterial);
            }
            finally
            {
                QualitySettings.vSyncCount = savedVSync;
                Application.targetFrameRate = savedTargetFps;
                Object.DestroyImmediate(feedGo);
                Object.DestroyImmediate(origMat);
            }
        }

        [Test]
        public void BackroomsScene_HasCctvRevealWired_AndLaptopAndAuxPhoneDisabled()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/BackroomsLevel1Scene.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            // CCTV target verification
            GameObject cctvRoot = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame");
            GameObject cctvFeed = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed");
            Assert.IsNotNull(cctvRoot);
            Assert.IsNotNull(cctvFeed);

            MeshRenderer feedMr = cctvFeed.GetComponent<MeshRenderer>();
            Assert.IsNotNull(feedMr);

            var cctvReveal = cctvFeed.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(cctvReveal);
            Assert.IsTrue(cctvReveal.enabled);
            Assert.AreSame(feedMr, cctvReveal.TargetScreenRenderer);
            Assert.IsFalse(cctvReveal.AutoStartOnLoad, "Hotel surveillance monitor is progression-gated, not auto-started.");
            // Validated surveillance station optical settings (ghost-pulse tuning):
            // payload "106-B" with depth 0.190 and no horizontal flip.
            Assert.AreEqual("106-B", cctvReveal.MessagePayload);
            Assert.AreEqual(0.190f, cctvReveal.ModulationDepthM, 1e-4f);
            Assert.AreEqual(1.0f, cctvReveal.FrontFaceNormalSign, 1e-4f, "CctvFrame_Feed front face is local +Z.");
            Assert.AreEqual(0.58f / 0.36f, cctvReveal.ScreenAspect, 1e-3f);

            // Laptop & auxiliary phone preserved in hierarchy but disabled for 07.39A
            GameObject workstation = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            Assert.IsNotNull(workstation);
            var seq = workstation.GetComponent<RemanenciaOpticalRevealSequence>();
            Assert.IsNotNull(seq);
            Assert.IsFalse(seq.enabled, "Laptop sequence must be disabled in 07.39A.");

            var laptopReveal = workstation.transform.Find("RealityBridge_Laptop")?.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(laptopReveal);
            Assert.IsFalse(laptopReveal.enabled, "Laptop reveal must be disabled in 07.39A.");

            // The aux phone moved from the laptop workstation to the Housekeeping
            // surveillance console in 0a67866; look it up by its full path there.
            var auxPhone = GameObject.Find("BackroomsLevel1_Root/Backrooms_Architecture/Hotel_NorthWing_M1/NorthWing_HousekeepingCore/Housekeeping_SurveillanceConsole/Hotel_AuxDeskPhone")?.GetComponent<RemanenciaAuxDeskPhone>();
            Assert.IsNotNull(auxPhone);
            Assert.IsTrue(auxPhone.enabled, "Aux desk phone is the active ringing telephone (simplified exit flow).");

            // Protected invariants
            GameObject realityRoot = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects");
            // 4 children since the room-103 payphone terminal was removed.
            Assert.AreEqual(4, realityRoot.transform.childCount);
            Assert.AreEqual(18, Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        }

        [Test]
        public void PushUniforms_UploadsExplicitVectorWithoutDoubleColorSpaceConversion()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var mr = go.GetComponent<MeshRenderer>();
                var reveal = go.AddComponent<RemanenciaTemporalOpticalReveal>();
                reveal.TargetScreenRenderer = mr;
                reveal.RevealShader = Shader.Find("Remanencia/TemporalOpticalReveal");
                reveal.ModulationDepthM = 0.174f;

                Assert.IsTrue(reveal.BeginReveal(), "BeginReveal must succeed.");
                Material mat = mr.sharedMaterial;
                Assert.IsNotNull(mat, "Runtime material must be assigned.");

                RemanenciaTemporalOpticalReveal.ComputeValidatedPair(
                    0.50f, 0.174f, 0.0f, true,
                    out float bgLin, out float lowLin, out float highLin,
                    out float lowSrgb, out float highSrgb);

                Assert.AreEqual(0.214041f, bgLin, 1e-4f);
                Assert.AreEqual(0.176798f, lowLin, 1e-4f);
                Assert.AreEqual(0.251284f, highLin, 1e-4f);
                Assert.AreEqual(0.457509f, lowSrgb, 1e-4f);
                Assert.AreEqual(0.538364f, highSrgb, 1e-4f);

                bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                float expectedBg = isLinear ? bgLin : 0.50f;
                float expectedLow = isLinear ? lowLin : lowSrgb;
                float expectedHigh = isLinear ? highLin : highSrgb;

                Vector4 bgVec = mat.GetVector("_BgColor");
                Vector4 lowVec = mat.GetVector("_LowColor");
                Vector4 highVec = mat.GetVector("_HighColor");

                Assert.AreEqual(expectedBg, bgVec.x, 1e-4f);
                Assert.AreEqual(expectedBg, bgVec.y, 1e-4f);
                Assert.AreEqual(expectedBg, bgVec.z, 1e-4f);
                Assert.AreEqual(expectedLow, lowVec.x, 1e-4f);
                Assert.AreEqual(expectedLow, lowVec.y, 1e-4f);
                Assert.AreEqual(expectedLow, lowVec.z, 1e-4f);
                Assert.AreEqual(expectedHigh, highVec.x, 1e-4f);
                Assert.AreEqual(expectedHigh, highVec.y, 1e-4f);
                Assert.AreEqual(expectedHigh, highVec.z, 1e-4f);

                reveal.EndReveal();
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Diagnostics_RecordsPacingPhaseResidenceAndWritesToPersistentDataPathWithoutAlteringPhase()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            string csvPath = null;
            string summaryPath = null;
            int savedVSync = QualitySettings.vSyncCount;
            int savedTargetFps = Application.targetFrameRate;
            try
            {
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = -1;
                var mr = go.GetComponent<MeshRenderer>();
                var reveal = go.AddComponent<RemanenciaTemporalOpticalReveal>();
                reveal.TargetScreenRenderer = mr;
                reveal.RevealShader = Shader.Find("Remanencia/TemporalOpticalReveal");
                reveal.EnableDiagnosticsLogging = true;

                Assert.IsTrue(reveal.BeginReveal(), "BeginReveal must succeed.");
                Assert.IsNotNull(reveal.Diagnostics, "Diagnostics must initialize on BeginReveal.");
                csvPath = reveal.Diagnostics.CsvPath;
                summaryPath = reveal.Diagnostics.SummaryPath;

                Assert.IsTrue(csvPath.StartsWith(Application.persistentDataPath, System.StringComparison.OrdinalIgnoreCase),
                    "Diagnostics CSV must be written under Application.persistentDataPath.");
                Assert.IsTrue(System.IO.File.Exists(csvPath), "CSV file must exist after startup.");
                Assert.IsTrue(System.IO.File.Exists(summaryPath), "Summary file must exist after startup.");

                float expectedPolarity = -1f;
                for (int i = 0; i < 10; i++)
                {
                    float dt = (i == 5) ? 0.045f : (1f / 60f); // 45 ms spike (> 2x 16.667ms)
                    reveal.StepFrame(dt);
                    Assert.IsTrue(reveal.IsRevealActive, "Diagnostics must never pause or stop the reveal on pacing spikes.");
                    Assert.AreEqual(expectedPolarity, reveal.CurrentPolarity, 1e-4f, "Diagnostics must not alter polarity alternation.");
                    expectedPolarity = -expectedPolarity;
                }

                Assert.AreEqual(10, reveal.Diagnostics.TotalSamples);
                Assert.AreEqual(5, reveal.Diagnostics.PhaseAUpdateCount);
                Assert.AreEqual(5, reveal.Diagnostics.PhaseBUpdateCount);
                Assert.GreaterOrEqual(reveal.Diagnostics.Exceeds1_5xCount, 1);
                Assert.GreaterOrEqual(reveal.Diagnostics.Exceeds2_0xCount, 1);

                reveal.Diagnostics.ComputePercentiles(out float p50, out float p95, out float p99);
                Assert.Greater(p50, 0f);
                Assert.GreaterOrEqual(p99, p95);

                reveal.Diagnostics.RequestDisplayMode(FullScreenMode.Windowed, reveal);
                reveal.Diagnostics.VerifyActualDisplayMode(reveal);
                Assert.AreEqual(FullScreenMode.Windowed, reveal.Diagnostics.LastRequestedMode);
                Assert.IsFalse(string.IsNullOrEmpty(reveal.Diagnostics.LastDisplayModeAudit));

                reveal.EndReveal();
            }
            finally
            {
                QualitySettings.vSyncCount = savedVSync;
                Application.targetFrameRate = savedTargetFps;
                Object.DestroyImmediate(go);
                if (!string.IsNullOrEmpty(csvPath) && System.IO.File.Exists(csvPath)) System.IO.File.Delete(csvPath);
                if (!string.IsNullOrEmpty(summaryPath) && System.IO.File.Exists(summaryPath)) System.IO.File.Delete(summaryPath);
            }
        }

        [Test]
        public void PhasePairScreenRegistration_LocksPhaseBVerticesWithinZeroPixelsAndRestoresOnDisable()
        {
            GameObject camGo = new GameObject("MainCam");
            camGo.tag = "MainCamera";
            Camera mainCam = camGo.AddComponent<Camera>();
            mainCam.transform.position = new Vector3(0f, 0f, 3f);
            mainCam.transform.LookAt(Vector3.zero);

            GameObject otherCamGo = new GameObject("SecondaryCam");
            Camera otherCam = otherCamGo.AddComponent<Camera>();
            otherCam.transform.position = new Vector3(5f, 2f, 3f);

            GameObject feedGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            feedGo.transform.position = Vector3.zero;
            feedGo.transform.localScale = new Vector3(0.58f, 0.36f, 0.006f);

            try
            {
                var mr = feedGo.GetComponent<MeshRenderer>();
                var reveal = feedGo.AddComponent<RemanenciaTemporalOpticalReveal>();
                reveal.TargetScreenRenderer = mr;
                reveal.RevealShader = Shader.Find("Remanencia/TemporalOpticalReveal");

                Assert.IsFalse(reveal.EnablePhasePairScreenRegistration, "Registration must be OFF by default.");
                Assert.IsTrue(reveal.BeginReveal());

                Vector3[] corners =
                {
                    new Vector3(-0.5f, -0.5f, 0.5f),
                    new Vector3( 0.5f, -0.5f, 0.5f),
                    new Vector3( 0.5f,  0.5f, 0.5f),
                    new Vector3(-0.5f,  0.5f, 0.5f)
                };

                reveal.EnablePhasePairScreenRegistration = true;
                // Phase A (frame 0)
                reveal.ProcessCameraPreRender(mainCam);
                Vector2[] phaseAPx = reveal.ProjectLocalVerticesToScreenPixels(mainCam, corners, 1920, 1080);

                // Non-main camera must be ignored
                reveal.ProcessCameraPreRender(otherCam);

                // Move main camera before Phase B (frame 1)
                mainCam.transform.position = new Vector3(0.45f, 0.15f, 2.7f);
                mainCam.transform.Rotate(0f, -6f, 0f);
                reveal.StepFrame(1f / 60f); // Polarity -> -1 (Phase B)
                Assert.AreEqual(-1f, reveal.CurrentPolarity, 1e-4f);
                reveal.ProcessCameraPreRender(mainCam);
                Vector2[] phaseBPx = reveal.ProjectLocalVerticesToScreenPixels(mainCam, corners, 1920, 1080);

                for (int i = 0; i < corners.Length; i++)
                {
                    float err = Vector2.Distance(phaseAPx[i], phaseBPx[i]);
                    Assert.LessOrEqual(err, 0.5f, $"Vertex {i} pixel error exceeded 0.5px: {err}");
                }

                // Next Phase A (frame 2) must capture the new camera projection
                reveal.StepFrame(1f / 60f); // Polarity -> +1 (Phase A)
                Assert.AreEqual(1f, reveal.CurrentPolarity, 1e-4f);
                reveal.ProcessCameraPreRender(mainCam);
                Vector2[] nextPhaseAPx = reveal.ProjectLocalVerticesToScreenPixels(mainCam, corners, 1920, 1080);
                Assert.Greater(Vector2.Distance(phaseAPx[0], nextPhaseAPx[0]), 1.0f, "New pair must capture moved camera.");

                // Disabling registration restores normal projection
                reveal.EnablePhasePairScreenRegistration = false;
                Assert.AreEqual(0f, mr.sharedMaterial.GetFloat("_UseLockedClipMatrix"), 1e-4f);

                reveal.EndReveal();
            }
            finally
            {
                Object.DestroyImmediate(feedGo);
                Object.DestroyImmediate(otherCamGo);
                Object.DestroyImmediate(camGo);
            }
        }

        private static int CountLitPixels(Texture2D tex)
        {
            Color[] px = tex.GetPixels();
            int count = 0;
            for (int i = 0; i < px.Length; i++) if (px[i].r > 0.5f) count++;
            return count;
        }
    }
}
