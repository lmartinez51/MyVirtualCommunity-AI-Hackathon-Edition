#if UNITY_INCLUDE_TESTS
using System.Collections;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVirtualCommunity.PlayModeTests
{
    public sealed class RemanenciaCctvOpticalRevealPlayModeTests
    {
        [UnityTest]
        public IEnumerator BackroomsSceneLoad_AutomaticallyActivatesCctvReveal_AndAlternatesPolarity()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("BackroomsLevel1Scene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;

            // Allow Start() and first Update() to run naturally without calling BeginReveal() manually
            yield return null;

            GameObject cctvFeed = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed");
            Assert.IsNotNull(cctvFeed);

            var reveal = cctvFeed.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(reveal);
            Assert.IsTrue(reveal.IsInitialized, "CCTV reveal must initialize automatically on scene load.");
            Assert.IsTrue(reveal.IsRevealActive, "CCTV reveal must start automatically on scene load.");
            Assert.IsTrue(reveal.HasRuntimeShaderAndMask, "Runtime shader and mask must be created automatically.");

            float polarityFrame1 = reveal.CurrentPolarity;
            yield return null;
            float polarityFrame2 = reveal.CurrentPolarity;
            Assert.AreEqual(-polarityFrame1, polarityFrame2, 1e-5f, "Polarity must alternate on successive rendered frames.");

            // Confirm laptop & aux phone did NOT activate
            GameObject workstation = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            // Hotel_AuxDeskPhone moved from RealityBridge_LaptopWorkstation to Housekeeping_SurveillanceConsole in 0a67866
            var auxPhone = GameObject.Find("BackroomsLevel1_Root/Backrooms_Architecture/Hotel_NorthWing_M1/NorthWing_HousekeepingCore/Housekeeping_SurveillanceConsole/Hotel_AuxDeskPhone")?.GetComponent<RemanenciaAuxDeskPhone>();
            Assert.IsNotNull(auxPhone, "Hotel_AuxDeskPhone must exist on Housekeeping_SurveillanceConsole.");
            Assert.AreEqual(0, auxPhone.RingTriggerCount, "Aux desk phone must not ring in 07.39A.");
            var laptopReveal = workstation.transform.Find("RealityBridge_Laptop").GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsFalse(laptopReveal.IsRevealActive, "Laptop reveal must remain inactive in 07.39A.");
        }

        [UnityTest]
        public IEnumerator CctvOpticalReveal_PhasePairRegistration_PreservesProjectedScreenPixelsAcrossCameraMovement()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("BackroomsLevel1Scene", LoadSceneMode.Single);
            while (!loadOp.isDone)
            {
                yield return null;
            }
            yield return null;

            GameObject feed = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed");
            Assert.IsNotNull(feed);
            var reveal = feed.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(reveal);
            Assert.IsTrue(reveal.IsRevealActive);
            Assert.IsFalse(reveal.EnablePhasePairScreenRegistration, "Registration must be OFF by default.");

            Camera mainCam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            GameObject createdCamGo = null;
            if (mainCam == null)
            {
                createdCamGo = new GameObject("TestMainCam");
                createdCamGo.tag = "MainCamera";
                mainCam = createdCamGo.AddComponent<Camera>();
                mainCam.transform.position = feed.transform.position + feed.transform.forward * 2.0f;
                mainCam.transform.LookAt(feed.transform.position);
            }

            Vector3[] corners =
            {
                new Vector3(-0.5f, -0.5f, 0.5f),
                new Vector3( 0.5f, -0.5f, 0.5f),
                new Vector3( 0.5f,  0.5f, 0.5f),
                new Vector3(-0.5f,  0.5f, 0.5f)
            };

            reveal.EnablePhasePairScreenRegistration = true;
            while (reveal.CurrentPolarity < 0f) yield return null;
            reveal.ProcessCameraPreRender(mainCam);
            Vector2[] phaseAPx = reveal.ProjectLocalVerticesToScreenPixels(mainCam, corners, Screen.width > 0 ? Screen.width : 1920, Screen.height > 0 ? Screen.height : 1080);

            mainCam.transform.position += mainCam.transform.right * 0.25f + mainCam.transform.forward * 0.15f;
            mainCam.transform.Rotate(0f, 3.5f, 0f);
            yield return null;

            reveal.ProcessCameraPreRender(mainCam);
            Vector2[] phaseBPx = reveal.ProjectLocalVerticesToScreenPixels(mainCam, corners, Screen.width > 0 ? Screen.width : 1920, Screen.height > 0 ? Screen.height : 1080);

            for (int i = 0; i < corners.Length; i++)
            {
                float err = Vector2.Distance(phaseAPx[i], phaseBPx[i]);
                Assert.LessOrEqual(err, 0.5f, $"PlayMode vertex {i} pixel error exceeded 0.5px: {err}");
            }

            reveal.EnablePhasePairScreenRegistration = false;
            if (createdCamGo != null) Object.Destroy(createdCamGo);
        }
    }
}
#endif
