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
            var auxPhone = workstation.transform.Find("Hotel_AuxDeskPhone").GetComponent<RemanenciaAuxDeskPhone>();
            Assert.AreEqual(0, auxPhone.RingTriggerCount, "Aux desk phone must not ring in 07.39A.");
            var laptopReveal = workstation.transform.Find("RealityBridge_Laptop").GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsFalse(laptopReveal.IsRevealActive, "Laptop reveal must remain inactive in 07.39A.");
        }
    }
}
#endif
