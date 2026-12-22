#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using MyVirtualCommunity.Client.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVirtualCommunity.PlayModeTests
{
    public sealed class RemanenciaSimplifiedExitFlowPlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";

        private string tempDir;
        private LocalProgressionStorage isolatedStorage;
        private PlayerProgressionService isolatedService;

        private IEnumerator LoadIsolated(Action<PlayerProgressionService> seed = null)
        {
            tempDir = Path.Combine(Path.GetTempPath(), "MVC_SimpleExit_Play_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            isolatedStorage = new LocalProgressionStorage(tempDir);
            isolatedService = new PlayerProgressionService(isolatedStorage);
            PlayerProgressionService.SetSharedForTesting(isolatedService);
            isolatedService.EnsureInitialized();
            seed?.Invoke(isolatedService);

            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;

            var transition = UnityEngine.Object.FindFirstObjectByType<SecretBackroomsTransitionController>();
            if (transition != null) transition.SetWorldTransitionStateForTest(inBackrooms: true, transitioning: false);
            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonPlayer>();
            if (player != null) player.ShowControlsOverlay = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TeardownIsolated()
        {
            if (string.IsNullOrEmpty(tempDir)) yield break;
            Scene prod = SceneManager.GetSceneByPath(ProductionScenePath);
            if (prod.IsValid() && prod.isLoaded)
            {
                var u = SceneManager.UnloadSceneAsync(prod);
                if (u != null) while (!u.isDone) yield return null;
            }
            var h = EditorSceneManager.LoadSceneAsyncInPlayMode(HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (h != null && !h.isDone) yield return null;
            yield return null;
            PlayerProgressionService.ResetSharedForTesting();
            string dir = tempDir;
            tempDir = null;
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
        }

        [UnityTest]
        public IEnumerator SimplifiedFlow_DarkBeforeBadge_SimultaneousRevealAndLoopingRing_RoomStopsRing_ReloadSafe()
        {
            yield return LoadIsolated(svc =>
            {
                // Seed legacy remains evidence + Evidence 1/Camila -> must NOT start monitor or phone
                svc.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
                svc.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06);
                svc.UnlockRemanenciaLaptopLegMemory();
                svc.MarkRemanenciaLaptopLegMemoryDisclosed();
            });

            var phone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
            var feedGo = GameObject.Find("CctvFrame_Feed");
            var reveal = feedGo.GetComponent<RemanenciaTemporalOpticalReveal>();
            var trigger = UnityEngine.Object.FindFirstObjectByType<RemanenciaThresholdOfTrustTrigger>();
            var transition = UnityEngine.Object.FindFirstObjectByType<SecretBackroomsTransitionController>();
            var coord = HotelNarrativeCoordinator.EnsureOnPhone(phone);

            Assert.IsFalse(reveal.IsRevealActive, "Monitor must stay dark before badge read.");
            Assert.IsFalse(reveal.IsBlankPoweredOn, "Monitor must not power on blank.");
            Assert.AreEqual(0, phone.RingTriggerCount);
            Assert.IsFalse(trigger.IsThresholdAuthorized);
            Assert.IsFalse(transition.RequestExitRemanencia(RemanenciaThresholdOfTrustTrigger.ExitSourceId));
            Assert.AreEqual("106-B", reveal.MessagePayload);

            // Simulate persisted badge read -> same-frame BeginReveal() + looping ring
            Assert.IsTrue(isolatedService.RecordRemanenciaRiemannBadgeReadAfterCamila());
            coord.TriggerPostCamilaEarlyCueWithCoalescing();
            Assert.IsTrue(reveal.IsRevealActive);
            Assert.AreEqual(1, phone.RingTriggerCount);
            Assert.IsTrue(phone.GetComponent<AudioSource>().loop);
            Assert.IsFalse(coord.CanAnswerPhone);
            Assert.IsFalse(coord.IsSuspendingPlayerAndTimer);
            Assert.AreEqual(900f, RemanenciaHotelSurvivalTimer.DefaultDurationSeconds);

            // Reload BEFORE reaching surveillance room -> restores reveal AND ring
            Scene prod = SceneManager.GetSceneByPath(ProductionScenePath);
            var unload = SceneManager.UnloadSceneAsync(prod);
            while (unload != null && !unload.isDone) yield return null;
            yield return null;
            var reload = EditorSceneManager.LoadSceneAsyncInPlayMode(ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!reload.isDone) yield return null;
            yield return null;

            var rPhone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
            var rReveal = GameObject.Find("CctvFrame_Feed").GetComponent<RemanenciaTemporalOpticalReveal>();
            var rCoord = HotelNarrativeCoordinator.EnsureOnPhone(rPhone);
            Assert.IsTrue(rReveal.IsRevealActive, "Reload before room arrival must restore active reveal.");
            Assert.IsTrue(rPhone.GetComponent<AudioSource>().loop, "Reload before room arrival must restore looping ring.");

            // Entering Housekeeping Surveillance Room silences ring permanently while keeping reveal active
            rCoord.NotifySurveillanceRoomEntered();
            Assert.IsTrue(isolatedService.HasReachedRemanenciaSurveillanceRoom());
            Assert.IsFalse(rPhone.GetComponent<AudioSource>().loop);
            Assert.IsTrue(rReveal.IsRevealActive);

            // Reload AFTER room arrival -> ring does NOT restart, reveal stays active
            var prod2 = SceneManager.GetSceneByPath(ProductionScenePath);
            var unload2 = SceneManager.UnloadSceneAsync(prod2);
            while (unload2 != null && !unload2.isDone) yield return null;
            yield return null;
            var reload2 = EditorSceneManager.LoadSceneAsyncInPlayMode(ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!reload2.isDone) yield return null;
            yield return null;

            var r2Phone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
            var r2Reveal = GameObject.Find("CctvFrame_Feed").GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsTrue(r2Reveal.IsRevealActive, "Reveal must remain active after room arrival reload.");
            Assert.IsFalse(r2Phone.GetComponent<AudioSource>().loop, "Phone must NOT restart ringing after room arrival reload.");
        }
    }
}
#endif
