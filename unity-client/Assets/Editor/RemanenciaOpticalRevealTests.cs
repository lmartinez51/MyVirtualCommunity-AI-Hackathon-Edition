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
            Texture2D texGetOut = RemanenciaTemporalMessageMask.CreateMessageTexture("GET OUT");
            try
            {
                Assert.AreEqual(512, tex111B.width);
                Assert.AreEqual(FilterMode.Point, tex111B.filterMode);
                Assert.Greater(CountLitPixels(tex111B), 1000);
                Assert.Greater(CountLitPixels(tex102), 500);
                Assert.Greater(CountLitPixels(texGetOut), 1000);
            }
            finally
            {
                Object.DestroyImmediate(tex111B);
                Object.DestroyImmediate(tex102);
                Object.DestroyImmediate(texGetOut);
            }
        }

        [Test]
        public void DepthSettings_ClampToValidatedRange_AndLinearMeanMatchesBg()
        {
            GameObject go = new GameObject("TestReveal");
            try
            {
                var reveal = go.AddComponent<RemanenciaTemporalOpticalReveal>();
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
                Assert.Greater(lowLin, 0f);
                Assert.Less(highLin, 1f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void DisplayCompatibility_Requires60HzAndVSync1_Rejects30FpsAnd120Hz()
        {
            Assert.IsTrue(RemanenciaTemporalOpticalReveal.EvaluateDisplayCompatibility(60.0, 1, 60, out _));
            Assert.IsFalse(RemanenciaTemporalOpticalReveal.EvaluateDisplayCompatibility(60.0, 2, 30, out string r30));
            StringAssert.Contains("vSyncCount=2", r30);
            Assert.IsFalse(RemanenciaTemporalOpticalReveal.EvaluateDisplayCompatibility(120.0, 1, 120, out string r120));
            StringAssert.Contains("60 Hz", r120);
        }

        [Test]
        public void RevealLifecycle_AlternatesPolarity_PausesOnPacingLoss_AndRestoresOriginalMaterial()
        {
            GameObject screenGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Material origMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            MeshRenderer mr = screenGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = origMat;

            var reveal = screenGo.AddComponent<RemanenciaTemporalOpticalReveal>();
            reveal.TargetScreenRenderer = mr;
            reveal.RevealShader = Shader.Find("Remanencia/TemporalOpticalReveal");

            try
            {
                // Fail-closed on 30 FPS eco mode -> neutral, not running
                bool started30 = reveal.BeginRevealWithDisplayCheck(60.0, 2, 30);
                Assert.IsFalse(started30);
                Assert.IsFalse(reveal.IsModulationRunning);
                Assert.AreEqual(0f, reveal.CurrentPolarity, 1e-6f);

                // Compatible 60 Hz / VSync=1 -> alternates +1 / -1
                bool started60 = reveal.BeginRevealWithDisplayCheck(60.0, 1, 60);
                Assert.IsTrue(started60);
                Assert.IsTrue(reveal.IsModulationRunning);
                Assert.AreNotSame(origMat, mr.sharedMaterial);

                reveal.StepFrame(1f / 60f);
                float p1 = reveal.CurrentPolarity;
                reveal.StepFrame(1f / 60f);
                float p2 = reveal.CurrentPolarity;
                Assert.AreEqual(-p1, p2, 1e-5f);

                // Advance past grace timer then inject pacing loss (> 1.5x expected frame time)
                for (int i = 0; i < 20; i++) reveal.StepFrame(1f / 60f);
                reveal.StepFrame(0.050f);
                Assert.IsFalse(reveal.IsModulationRunning);
                Assert.AreEqual(0f, reveal.CurrentPolarity, 1e-6f);
                StringAssert.Contains("Pacing Loss", reveal.StatusReason);

                // EndReveal restores exact original material
                reveal.EndReveal();
                Assert.AreSame(origMat, mr.sharedMaterial);
            }
            finally
            {
                Object.DestroyImmediate(screenGo);
                Object.DestroyImmediate(origMat);
            }
        }

        [Test]
        public void SequenceController_TriggersOncePerVisit_TimersAdvance_AndResetsCleanly()
        {
            GameObject root = new GameObject("TestWorkstation");
            GameObject screenGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screenGo.transform.SetParent(root.transform, false);

            var reveal = root.AddComponent<RemanenciaTemporalOpticalReveal>();
            reveal.TargetScreenRenderer = screenGo.GetComponent<MeshRenderer>();
            reveal.RevealShader = Shader.Find("Remanencia/TemporalOpticalReveal");

            var phone = root.AddComponent<RemanenciaAuxDeskPhone>();
            var seq = root.AddComponent<RemanenciaOpticalRevealSequence>();
            seq.OpticalReveal = reveal;
            seq.AuxDeskPhone = phone;
            seq.RevealStartDelaySeconds = 2.0f;
            seq.RevealDurationSeconds = 30.0f;

            try
            {
                seq.StepSequence(0.1f, false);
                Assert.AreEqual(RemanenciaOpticalSequencePhase.Idle, seq.Phase);
                Assert.AreEqual(0, phone.RingTriggerCount);

                seq.StepSequence(0.1f, true);
                Assert.AreEqual(RemanenciaOpticalSequencePhase.PhoneRingingDelay, seq.Phase);
                Assert.AreEqual(1, phone.RingTriggerCount);
                Assert.IsFalse(seq.TryTriggerSequence(), "Must trigger at most once per scene visit.");

                seq.StepSequence(2.1f, true);
                Assert.AreEqual(RemanenciaOpticalSequencePhase.RevealActive, seq.Phase);

                seq.StepSequence(30.1f, true);
                Assert.AreEqual(RemanenciaOpticalSequencePhase.Completed, seq.Phase);
                Assert.IsFalse(reveal.IsRevealActive);

                seq.ResetSequenceForTesting();
                Assert.AreEqual(RemanenciaOpticalSequencePhase.Idle, seq.Phase);
                Assert.IsFalse(seq.HasTriggeredThisVisit);
                Assert.AreEqual(0, phone.RingTriggerCount);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void BackroomsScene_Has0739PrototypeWired_AndPreservesProtectedInvariants()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/BackroomsLevel1Scene.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject workstation = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            Assert.IsNotNull(workstation);

            var seq = workstation.GetComponent<RemanenciaOpticalRevealSequence>();
            Assert.IsNotNull(seq, "Workstation must have RemanenciaOpticalRevealSequence.");
            Assert.IsNotNull(seq.OpticalReveal, "Sequence must reference RemanenciaTemporalOpticalReveal.");
            Assert.IsNotNull(seq.AuxDeskPhone, "Sequence must reference Hotel_AuxDeskPhone.");
            Assert.AreEqual("111-B", seq.OpticalReveal.MessagePayload);
            Assert.AreEqual(0.174f, seq.OpticalReveal.ModulationDepthM, 1e-4f);

            // Protected invariants
            GameObject realityRoot = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects");
            Assert.IsNotNull(realityRoot);
            Assert.AreEqual(5, realityRoot.transform.childCount, "Backrooms_RealityBridgeObjects must still have exactly 5 children.");
            Assert.IsNotNull(GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_PayphoneTerminal"));
            Assert.IsNotNull(GameObject.Find("BackroomsLevel1_Root/Backrooms_DispersedArtifacts/Artifact_ServiceIntercom"));
            Assert.AreEqual(18, Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Exact 18-Light budget must be preserved.");
        }

        private static int CountLitPixels(Texture2D tex)
        {
            Color[] px = tex.GetPixels();
            int count = 0;
            for (int i = 0; i < px.Length; i++)
            {
                if (px[i].r > 0.5f) count++;
            }
            return count;
        }
    }
}
