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

        private IEnumerator LoadIsolated(Action<PlayerProgressionService> seed = null, bool callBeginVisit = true)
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

            if (callBeginVisit)
            {
                isolatedService.BeginRemanenciaVisit();
            }

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;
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

        /// <summary>
        /// Proves the production scene auto-bootstraps the telephone &amp; monitor WITHOUT calling
        /// EnsureOnPhone(), SyncFromProgression(), or Start() manually, and ignores legacy saved arrival flags.
        /// </summary>
        [UnityTest]
        public IEnumerator ProductionScene_AutoBootstrapsPhoneAndMonitor_IgnoresLegacyArrivalFlag_AndResetsPerVisit()
        {
            yield return LoadIsolated(svc =>
            {
                svc.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
                svc.UnlockRemanenciaLaptopLegMemory();
                svc.MarkRemanenciaLaptopLegMemoryDisclosed();
                Assert.IsTrue(svc.RecordRemanenciaRiemannBadgeReadAfterCamila());
                // Simulate legacy save from the previous implementation where surveillance was marked reached permanently
                svc.CurrentData.evolving.flags.Add(new NarrativeStateEntry
                {
                    key = ProgressionIds.FlagRemanenciaSurveillanceRoomReached,
                    value = "true",
                    updatedAtUtc = ProgressionSaveData.FormatUtc(DateTime.UtcNow)
                });
                svc.SaveNow();
            }, callBeginVisit: true);

            // DO NOT call EnsureOnPhone(), SyncFromProgression(), or Start() manually!
            var phone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
            Assert.IsNotNull(phone);
            Assert.IsTrue(phone.enabled, "Production RemanenciaAuxDeskPhone must be enabled.");

            var coord = phone.GetComponent<HotelNarrativeCoordinator>();
            Assert.IsNotNull(coord, "HotelNarrativeCoordinator must auto-bootstrap on Hotel scene load.");

            var reveal = GameObject.Find("CctvFrame_Feed").GetComponent<RemanenciaTemporalOpticalReveal>();
            var trigger = UnityEngine.Object.FindFirstObjectByType<RemanenciaThresholdOfTrustTrigger>();
            var audio = phone.GetComponent<AudioSource>();

            Assert.IsFalse(isolatedService.HasReachedRemanenciaSurveillanceRoom(), "Legacy saved flag must NOT suppress a new visit.");
            Assert.IsTrue(reveal.IsRevealActive, "Monitor reveal must auto-activate from permanent badge flag.");
            Assert.AreEqual("106-B", reveal.MessagePayload);
            Assert.IsTrue(audio.isPlaying, "Telephone AudioSource must auto-start playing.");
            Assert.IsTrue(audio.loop, "Telephone AudioSource must loop continuously.");
            Assert.AreEqual(1.0f, audio.spatialBlend, 1e-4f, "Telephone audio must remain 3D spatialized.");
            Assert.IsFalse(coord.CanAnswerPhone);
            Assert.IsFalse(trigger.IsThresholdAuthorized);

            // First-floor drop points must ALL be outside surveillance-room bounds (incl. Y check)
            foreach (var zone in SecretBackroomsTransitionController.CeilingDropZones)
            {
                if (zone.FloorY >= -47.0f)
                {
                    Vector3 f1Pos = new Vector3(zone.X, zone.FloorY, zone.Z);
                    Assert.IsFalse(RemanenciaThresholdOfTrustTrigger.IsInsideSurveillanceRoom(f1Pos),
                        $"First-floor zone {zone.ZoneName} must not be inside surveillance bounds.");
                }
            }

            // Simulate entering Housekeeping Surveillance Room -> silences ring for THIS visit only
            coord.NotifySurveillanceRoomEntered();
            Assert.IsTrue(isolatedService.HasReachedRemanenciaSurveillanceRoom());
            Assert.IsFalse(audio.isPlaying);
            Assert.IsFalse(audio.loop);
            Assert.IsTrue(reveal.IsRevealActive);

            // Same-visit sync does NOT restart ringing
            coord.SyncFromProgression(allowAudibleRingOnNewTransition: true);
            Assert.IsFalse(audio.isPlaying);

            // New Hotel visit resets transient arrival and auto-restarts ringing on load
            Scene prod = SceneManager.GetSceneByPath(ProductionScenePath);
            var unload = SceneManager.UnloadSceneAsync(prod);
            while (unload != null && !unload.isDone) yield return null;
            yield return null;

            isolatedService.BeginRemanenciaVisit();
            var reload = EditorSceneManager.LoadSceneAsyncInPlayMode(ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!reload.isDone) yield return null;
            yield return null;
            yield return null;

            var rPhone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
            var rAudio = rPhone.GetComponent<AudioSource>();
            var rReveal = GameObject.Find("CctvFrame_Feed").GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsFalse(isolatedService.HasReachedRemanenciaSurveillanceRoom());
            Assert.IsTrue(rReveal.IsRevealActive);
            Assert.IsTrue(rAudio.isPlaying, "New Hotel visit must restart telephone ringing.");
            Assert.IsTrue(rAudio.loop);
        }

        [UnityTest]
        public IEnumerator AcousticModel_CoversAllGroundFloorDropZones_AndMufflesFirstFloor()
        {
            yield return LoadIsolated(null, callBeginVisit: true);

            var phone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
            Assert.IsNotNull(phone);
            Vector3 phonePos = phone.transform.position;

            // Every ground-floor drop zone must have non-zero distance rolloff gain
            float maxGfDist = 0f;
            float minGfGain = 1f;
            foreach (var zone in SecretBackroomsTransitionController.CeilingDropZones)
            {
                if (zone.FloorY < -48.0f)
                {
                    float d = Vector3.Distance(new Vector3(zone.X, zone.FloorY + 1.6f, zone.Z), phonePos);
                    float gain = RemanenciaAuxDeskPhone.EvaluateDistanceRolloff(d);
                    Assert.Greater(gain, 0.05f, $"Ground-floor zone {zone.ZoneName} (dist={d:F1}m) must remain perceptible.");
                    if (d > maxGfDist) maxGfDist = d;
                    if (gain < minGfGain) minGfGain = gain;
                }
            }

            // Representative first-floor position must be attenuated/muffled compared to a nearby clear ground-floor position
            phone.EvaluateAcousticStateForPosition(phonePos + new Vector3(1.5f, 0.1f, 0f), out float clearOcc, out float clearGain, out float clearVol, out float clearCutoff);
            phone.EvaluateAcousticStateForPosition(new Vector3(-4.20f, -46.40f + 1.6f, 31.30f), out float f1Occ, out float f1Gain, out float f1Vol, out float f1Cutoff);

            Debug.Log($"[ACOUSTIC] maxGfDist={maxGfDist:F2}m minGfGain={minGfGain:F3} | clear(occ={clearOcc:F2}, vol={clearVol:F3}, hz={clearCutoff:F0}) | F1_West(occ={f1Occ:F2}, vol={f1Vol:F3}, hz={f1Cutoff:F0})");
            Assert.Greater(clearVol, f1Vol, "Clear nearby ground-floor ring must be louder than first-floor position.");
            Assert.GreaterOrEqual(clearCutoff, f1Cutoff, "First-floor path must not have a brighter cutoff than clear path.");
        }
    }
}
#endif
