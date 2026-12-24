#if UNITY_EDITOR
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEngine;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class RemanenciaOpticalAbSelectorTests
    {
        [Test]
        public void IsoluminantPair_MatchesExpectedLinearRgbValues()
        {
            RemanenciaTemporalOpticalReveal.ComputeIsoluminantPair(
                RemanenciaTemporalOpticalReveal.AbNeutralGrayLinear,
                0.100f,
                0.297f,
                out Vector3 colA,
                out Vector3 colB);

            Assert.AreEqual(0.314f, colA.x, 1e-3f);
            Assert.AreEqual(0.184f, colA.y, 1e-3f);
            Assert.AreEqual(0.214f, colA.z, 1e-3f);

            Assert.AreEqual(0.114f, colB.x, 1e-3f);
            Assert.AreEqual(0.244f, colB.y, 1e-3f);
            Assert.AreEqual(0.214f, colB.z, 1e-3f);

            // Exact neutral midpoint across counter-phase pair
            Vector3 avg = 0.5f * (colA + colB);
            Assert.AreEqual(0.214f, avg.x, 1e-4f);
            Assert.AreEqual(0.214f, avg.y, 1e-4f);
            Assert.AreEqual(0.214f, avg.z, 1e-4f);
        }

        [Test]
        public void Variants2To4_DriveCalibratedDepthBelow015_WithoutChangingMinValidatedDepthM()
        {
            Assert.AreEqual(0.150f, RemanenciaTemporalOpticalReveal.MinValidatedDepthM, 1e-5f);

            var go = new GameObject("Test_AbMonitor");
            try
            {
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>();
                var reveal = go.AddComponent<RemanenciaTemporalOpticalReveal>();
                reveal.SurfaceRole = OpticalRevealSurfaceRole.HotelSurveillanceMonitor;
                reveal.AutoStartOnLoad = false;

                Assert.IsTrue(reveal.BeginReveal());
                reveal.SetAbVariant(OpticalAbVariant.Gray009);
                Assert.AreEqual(0.090f, reveal.CalibratedDepthM, 1e-4f);

                reveal.SetAbVariant(OpticalAbVariant.Gray011);
                Assert.AreEqual(0.110f, reveal.CalibratedDepthM, 1e-4f);

                reveal.SetAbVariant(OpticalAbVariant.Gray013);
                Assert.AreEqual(0.130f, reveal.CalibratedDepthM, 1e-4f);

                // Selected variant must persist & reapply when reveal restarts
                reveal.EndReveal();
                Assert.IsTrue(reveal.BeginReveal());
                Assert.AreEqual(OpticalAbVariant.Gray013, reveal.ActiveAbVariant);
                Assert.AreEqual(0.130f, reveal.CalibratedDepthM, 1e-4f);

                // Shipping default property clamp remains intact
                reveal.ModulationDepthM = 0.05f;
                Assert.AreEqual(0.150f, reveal.ModulationDepthM, 1e-4f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Guard60Hz_BlocksNon60Hz_UnstableFps_AndLowVramWithoutOptIn()
        {
            Assert.IsTrue(RemanenciaTemporalOpticalReveal.EvaluateAb60HzGuard(144f, 60f, false, false, out string w1));
            StringAssert.Contains("144.0", w1);

            Assert.IsTrue(RemanenciaTemporalOpticalReveal.EvaluateAb60HzGuard(60f, 45f, false, false, out string w2));
            StringAssert.Contains("45.0", w2);

            Assert.IsTrue(RemanenciaTemporalOpticalReveal.EvaluateAb60HzGuard(60f, 60f, true, false, out string w3));
            StringAssert.Contains("LOW VRAM", w3);

            Assert.IsFalse(RemanenciaTemporalOpticalReveal.EvaluateAb60HzGuard(60f, 60f, true, true, out _));
            Assert.IsFalse(RemanenciaTemporalOpticalReveal.EvaluateAb60HzGuard(60f, 59.8f, false, false, out _));
            Assert.IsFalse(RemanenciaTemporalOpticalReveal.EvaluateAb60HzGuard(59.94f, 0f, false, false, out _));
        }

        [Test]
        public void RevealLifecycle_RestoresVSyncAndTargetFps_WithoutTouchingPlayerPrefs()
        {
            int prevVSync = QualitySettings.vSyncCount;
            int prevTargetFps = Application.targetFrameRate;
            bool hadPref = PlayerPrefs.HasKey("mvc_target_fps");
            int savedPref = hadPref ? PlayerPrefs.GetInt("mvc_target_fps") : -999;

            QualitySettings.vSyncCount = 2;
            Application.targetFrameRate = 30;

            var go = new GameObject("Test_AbRestore");
            try
            {
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>();
                var reveal = go.AddComponent<RemanenciaTemporalOpticalReveal>();
                reveal.SurfaceRole = OpticalRevealSurfaceRole.HotelSurveillanceMonitor;
                reveal.AutoStartOnLoad = false;

                Assert.IsTrue(reveal.BeginReveal());
                reveal.EndReveal();
                Assert.AreEqual(2, QualitySettings.vSyncCount);
                Assert.AreEqual(30, Application.targetFrameRate);

                // Also verify restore on destroy without explicit EndReveal
                Assert.IsTrue(reveal.BeginReveal());
                Object.DestroyImmediate(go);
                go = null;
                Assert.AreEqual(2, QualitySettings.vSyncCount);
                Assert.AreEqual(30, Application.targetFrameRate);

                Assert.AreEqual(hadPref, PlayerPrefs.HasKey("mvc_target_fps"));
                if (hadPref) Assert.AreEqual(savedPref, PlayerPrefs.GetInt("mvc_target_fps"));
            }
            finally
            {
                if (go != null) Object.DestroyImmediate(go);
                QualitySettings.vSyncCount = prevVSync;
                Application.targetFrameRate = prevTargetFps;
            }
        }
    }
}
#endif
