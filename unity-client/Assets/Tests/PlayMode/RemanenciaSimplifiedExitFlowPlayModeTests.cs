#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using MyVirtualCommunity.Client.Api;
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

        [UnityTest]
        public IEnumerator Cam03LadderFall_AbortsWhenUnwatched_CommitsWhenWatched_AndPersistsOnReload()
        {
            yield return LoadIsolated(null, callBeginVisit: true);

            var leftMonGo = GameObject.Find("Monitor_AuxLeft_LiveCctv");
            Assert.IsNotNull(leftMonGo, "Monitor_AuxLeft_LiveCctv must exist in BackroomsLevel1Scene.");
            var monitor = leftMonGo.GetComponent<RemanenciaLiveCctvMonitor>();
            Assert.IsNotNull(monitor, "RemanenciaLiveCctvMonitor component missing on left monitor.");

            var ladderGo = GameObject.Find("BackroomsProp_StepLadder");
            Assert.IsNotNull(ladderGo, "BackroomsProp_StepLadder must exist in Reception.");
            var ladder = ladderGo.GetComponent<RemanenciaReceptionLadderController>();
            Assert.IsNotNull(ladder, "RemanenciaReceptionLadderController missing on Reception stepladder.");

            var camProp = GameObject.Find("Hotel_SecurityCamera_Cam03");
            Assert.IsNotNull(camProp, "Physical Hotel_SecurityCamera_Cam03 prop must exist in Reception.");

            // 1. Initial state: event pending, ladder standing, flag false, frame A active
            Assert.IsTrue(monitor.IsLadderFallEventPending, "Event must start pending.");
            Assert.IsFalse(monitor.HasLadderFallEventCommitted);
            Assert.IsFalse(ladder.IsFallen);
            Assert.IsFalse(isolatedService.HasRemanenciaCam03LadderFallen());
            Texture2D frameA = monitor.CurrentDisplayedMainTexture;
            Assert.IsNotNull(frameA);

            // Disable player locomotion briefly for deterministic camera aim inside the Surveillance Room
            var fp = UnityEngine.Object.FindFirstObjectByType<FirstPersonPlayer>();
            Assert.IsNotNull(fp);
            fp.enabled = false;
            var cc = fp.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam);
            var screenTr = leftMonGo.transform.Find("Monitor_Screen");
            Assert.IsNotNull(screenTr);

            // 2. Abort path: trigger while player is looking AWAY from CAM 03
            fp.transform.position = new Vector3(-13.60f, -50.00f, 15.00f);
            mainCam.transform.position = new Vector3(-13.60f, -48.40f, 15.00f);
            mainCam.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // Facing East (away from monitors)
            Assert.IsFalse(monitor.EvaluateMonitorVisibilityForTest(mainCam));

            monitor.TriggerLadderFallEventForTesting();
            float waitAbort = 0f;
            while (monitor.IsLadderFallSequenceRunning && waitAbort < 10f)
            {
                waitAbort += Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(monitor.IsLadderFallSequenceRunning, "Abort sequence must finish cleanly.");
            Assert.IsFalse(monitor.HasLadderFallEventCommitted, "Must NOT commit when player never saw CAM 03.");
            Assert.IsTrue(monitor.IsLadderFallEventPending, "Unwatched event must stay pending.");
            Assert.IsFalse(isolatedService.HasRemanenciaCam03LadderFallen());
            Assert.IsFalse(ladder.IsFallen, "3D ladder must revert to standing on unwatched abort.");
            Assert.AreSame(frameA, monitor.CurrentDisplayedMainTexture, "Screen must revert to frame A on abort.");

            // 3. Commit path: aim player camera directly at Monitor_AuxLeft_LiveCctv inside Surveillance Room
            mainCam.transform.position = new Vector3(-14.20f, -48.50f, 14.32f);
            mainCam.transform.LookAt(screenTr.position, Vector3.up);
            Assert.IsTrue(monitor.EvaluateMonitorVisibilityForTest(mainCam), "CAM 03 must be clearly visible from Surveillance Room.");

            monitor.TriggerLadderFallEventForTesting();
            float waitCommit = 0f;
            while (monitor.IsLadderFallSequenceRunning && waitCommit < 12f)
            {
                // Keep camera steadily aimed at CAM 03 regardless of any player input
                mainCam.transform.position = new Vector3(-14.20f, -48.50f, 14.32f);
                mainCam.transform.LookAt(screenTr.position, Vector3.up);
                waitCommit += Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(monitor.IsLadderFallSequenceRunning, "Commit sequence must finish cleanly.");
            Assert.IsTrue(monitor.HasLadderFallEventCommitted, "Watched sequence must commit.");
            Assert.IsFalse(monitor.IsLadderFallEventPending, "Committed event must never replay.");
            Assert.IsTrue(isolatedService.HasRemanenciaCam03LadderFallen(), "Flag must be durably persisted.");
            Assert.IsTrue(ladder.IsFallen, "3D ladder in Reception must now be fallen.");
            Assert.GreaterOrEqual(ladder.ClangPlayCount, 1, "Muffled Reception clang must have played once.");
            Texture2D frameC = monitor.CurrentDisplayedMainTexture;
            Assert.AreNotSame(frameA, frameC, "Monitor must now display fallen ladder frame C.");

            // 4. Reload permanence path: unload & reload BackroomsLevel1Scene with persisted flag set
            Scene prod = SceneManager.GetSceneByPath(ProductionScenePath);
            var unload = SceneManager.UnloadSceneAsync(prod);
            while (unload != null && !unload.isDone) yield return null;
            yield return null;

            var reload = EditorSceneManager.LoadSceneAsyncInPlayMode(ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!reload.isDone) yield return null;
            yield return null;
            yield return null;

            var rMonitor = GameObject.Find("Monitor_AuxLeft_LiveCctv").GetComponent<RemanenciaLiveCctvMonitor>();
            var rLadder = GameObject.Find("BackroomsProp_StepLadder").GetComponent<RemanenciaReceptionLadderController>();
            Assert.IsTrue(rMonitor.HasLadderFallEventCommitted, "Reload must preserve committed state.");
            Assert.IsFalse(rMonitor.IsLadderFallEventPending, "Reload must not re-arm one-time event.");
            Assert.AreSame(frameC, rMonitor.CurrentDisplayedMainTexture, "Reload must start directly on fallen frame C.");
            Assert.IsTrue(rLadder.IsFallen, "Reload must immediately apply fallen pose to 3D Reception ladder.");
        }

        [UnityTest]
        public IEnumerator LinkedBusinessShutter_SnapsOnFirstAuthoritativeStatus_AndAnimatesLater()
        {
            var shutterGo = new GameObject("Test_FarmaciaJuarez_Shutter");
            var curtainGo = new GameObject("Test_Curtain");
            curtainGo.transform.SetParent(shutterGo.transform, false);
            try
            {
                var ctrl = shutterGo.AddComponent<StorefrontShutterController>();
                ctrl.alwaysOpen = false;
                ctrl.linkedBusinessId = "pharmacy:farmacia-juarez";
                ctrl.shutterCurtain = curtainGo.transform;
                ctrl.SetClosedImmediate(false);
                Assert.AreEqual(0f, ctrl.ClosedProgress, 0.001f);

                yield return null;

                // First authoritative status from World Core (closed) must snap immediately (zero rolling animation at startup)
                ctrl.ApplyAuthoritativeBusinessStatus(new BusinessOperationalStatusDto
                {
                    isOpen = false,
                    status = "CLOSED"
                });
                Assert.IsTrue(ctrl.IsClosed);
                Assert.AreEqual(1f, ctrl.ClosedProgress, 0.001f, "First authoritative CLOSED status must snap immediately.");
                Assert.IsTrue(curtainGo.activeSelf);

                // Subsequent schedule change during active gameplay must animate smoothly (not snap instantaneously)
                ctrl.ApplyAuthoritativeBusinessStatus(new BusinessOperationalStatusDto
                {
                    isOpen = true,
                    status = "OPEN"
                });
                Assert.IsFalse(ctrl.IsClosed);
                Assert.AreEqual(1f, ctrl.ClosedProgress, 0.001f, "Subsequent schedule flip must NOT instant-snap.");
                ctrl.StepShutterForVerification(0.1f);
                Assert.Greater(ctrl.ClosedProgress, 0.0f);
                Assert.Less(ctrl.ClosedProgress, 1.0f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(shutterGo);
            }
        }
    }
}
#endif
