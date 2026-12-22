#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using MyVirtualCommunity.Client.World;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVirtualCommunity.PlayModeTests
{
    public sealed class Remanencia0753DPlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private static readonly Vector3 ExpectedRemainsInDen = new Vector3(-26.42f, -50.00f, 14.68f);

        private string tempDir;
        private LocalProgressionStorage isolatedStorage;
        private PlayerProgressionService isolatedService;
        private Keyboard testKeyboard;
        private bool addedTestKeyboard;
        private InputSettings.BackgroundBehavior savedBackgroundBehavior;
        private InputSettings.UpdateMode savedUpdateMode;
        private InputSettings.EditorInputBehaviorInPlayMode savedEditorInputBehavior;

        private IEnumerator SetupIsolatedEnvironment()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "MVC_0753D_Test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            isolatedStorage = new LocalProgressionStorage(tempDir);
            isolatedService = new PlayerProgressionService(isolatedStorage);
            PlayerProgressionService.SetSharedForTesting(isolatedService);
            isolatedService.EnsureInitialized();

            // Prove fixture never uses the real production save path
            StringAssert.StartsWith(tempDir, isolatedStorage.PrimaryFilePath);

            savedBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            savedUpdateMode = InputSystem.settings.updateMode;
            savedEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            testKeyboard = InputSystem.AddDevice<Keyboard>("0753D_TestKeyboard");
            testKeyboard.MakeCurrent();
            addedTestKeyboard = true;

            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;

            // Put player into active Remanencia Backrooms world context (matching real gameplay after entry)
            var transition = UnityEngine.Object.FindFirstObjectByType<SecretBackroomsTransitionController>();
            if (transition != null)
            {
                transition.SetWorldTransitionStateForTest(inBackrooms: true, transitioning: false);
            }

            // Dismiss first-launch controls guide so FirstPersonPlayer enters PrimaryUIState.Exploration
            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonPlayer>();
            if (player != null)
            {
                player.ShowControlsOverlay = false;
            }
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TeardownIsolatedEnvironment()
        {
            if (string.IsNullOrEmpty(tempDir)) yield break;

            // Unload production & host scenes WHILE isolated service is still injected
            Scene prod = SceneManager.GetSceneByPath(ProductionScenePath);
            if (prod.IsValid() && prod.isLoaded)
            {
                var unload = SceneManager.UnloadSceneAsync(prod);
                if (unload != null)
                {
                    while (!unload.isDone) yield return null;
                }
            }

            var empty = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (empty != null && !empty.isDone) yield return null;
            yield return null;

            if (addedTestKeyboard && testKeyboard != null)
            {
                InputSystem.RemoveDevice(testKeyboard);
                testKeyboard = null;
                addedTestKeyboard = false;
            }
            InputSystem.settings.backgroundBehavior = savedBackgroundBehavior;
            InputSystem.settings.updateMode = savedUpdateMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorInputBehavior;

            PlayerProgressionService.ResetSharedForTesting();
            string dirToDelete = tempDir;
            tempDir = null;
            try
            {
                if (!string.IsNullOrEmpty(dirToDelete) && Directory.Exists(dirToDelete))
                {
                    Directory.Delete(dirToDelete, recursive: true);
                }
            }
            catch { }
        }

        private IEnumerator PressInteractKeyE()
        {
            Assert.IsNotNull(testKeyboard, "InputSystem Keyboard device must be available.");
            testKeyboard.MakeCurrent();
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.E));
            InputSystem.Update();
            Assert.IsTrue(testKeyboard.eKey.wasPressedThisFrame, "Queued E key event must register as wasPressedThisFrame.");
            yield return null;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
            InputSystem.Update();
            yield return null;
        }

        private static void AimPlayerAt(FirstPersonPlayer player, Vector3 worldTarget, Vector3 playerFeetOffset)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = worldTarget + playerFeetOffset;
            if (cc != null) cc.enabled = true;

            Transform camTf = player.PlayerCameraTransform;
            Assert.IsNotNull(camTf, "FirstPersonPlayer.playerCamera must be assigned.");
            Vector3 dir = (worldTarget - camTf.position).normalized;
            Vector3 flatFwd = new Vector3(dir.x, 0f, dir.z);
            if (flatFwd.sqrMagnitude > 1e-6f)
            {
                player.transform.rotation = Quaternion.LookRotation(flatFwd.normalized, Vector3.up);
            }
            camTf.rotation = Quaternion.LookRotation(dir, Vector3.up);

            // Sync internal look pitch (verticalRotation) so HandleLook doesn't snap camera back to horizon
            var pitchField = typeof(FirstPersonPlayer).GetField("verticalRotation", BindingFlags.NonPublic | BindingFlags.Instance);
            if (pitchField != null)
            {
                float pitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
                pitchField.SetValue(player, pitch);
            }
            camTf.localRotation = Quaternion.Euler(-Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg, 0f, 0f);
            Physics.SyncTransforms();
        }

        private static void CaptureCameraShot(Camera cam, string filePath)
        {
            if (cam == null) return;
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                const int w = 960;
                const int h = 540;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                var prevRt = cam.targetTexture;
                var prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                cam.targetTexture = prevRt;
                RenderTexture.active = prevActive;
                File.WriteAllBytes(filePath, tex.EncodeToPNG());
                UnityEngine.Object.Destroy(tex);
                UnityEngine.Object.Destroy(rt);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[07.53D Screenshot] Could not capture {filePath}: {ex.Message}");
            }
        }

        [UnityTest]
        public IEnumerator Production_0753D_RealCameraTargeting_AndEInput_EndToEnd()
        {
            yield return SetupIsolatedEnvironment();
            string shotDir = Path.Combine(
                @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch",
                "renders_0753d_e2e");

            try
            {
                var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonPlayer>();
                Assert.IsNotNull(player, "Real FirstPersonPlayer must exist in production host scene.");

                // Scene assertions
                GameObject stashRoot = GameObject.Find("Remanencia_MaleTerritorialStash");
                GameObject remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
                GameObject badge = GameObject.Find("Stash_RiemannBadge");
                GameObject shoe = GameObject.Find("ElRiman_AbandonedLeftShoe");
                GameObject jmas = GameObject.Find("Stash_JMASBadge");
                Assert.IsNotNull(stashRoot);
                Assert.IsNotNull(remains);
                Assert.IsNotNull(badge);
                Assert.IsNotNull(shoe);
                Assert.IsNotNull(jmas);
                Assert.AreSame(stashRoot.transform, remains.transform.parent);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ExpectedRemainsInDen), 0.05f);

                var badgeClue = badge.GetComponent<RemanenciaPrimaryClueInteractable>();
                var remainsClue = remains.GetComponent<RemanenciaPrimaryClueInteractable>();
                Assert.IsNotNull(badgeClue);
                Assert.IsNotNull(remainsClue);

                var phones = UnityEngine.Object.FindObjectsByType<RemanenciaAuxDeskPhone>(FindObjectsSortMode.None);
                Assert.AreEqual(1, phones.Length, "Exactly one Hotel_AuxDeskPhone must exist.");
                var phone = phones[0];

                var feedGo = GameObject.Find("CctvFrame_Feed");
                Assert.IsNotNull(feedGo);
                var reveal = feedGo.GetComponent<RemanenciaTemporalOpticalReveal>();
                Assert.IsNotNull(reveal);
                Assert.AreEqual(OpticalRevealSurfaceRole.HotelSurveillanceMonitor, reveal.SurfaceRole);
                Assert.IsFalse(reveal.AutoStartOnLoad);

                // Rename CctvFrame_Feed to prove zero dependency on GameObject.name
                feedGo.name = "Renamed_SurveillanceMonitor_Test";
                reveal.SyncHotelSurveillanceDisplayFromProgression();

                // Monitor starts dark, optical reveal inactive, phone silent
                Assert.IsFalse(reveal.IsBlankPoweredOn, "Monitor must start dark.");
                Assert.IsFalse(reveal.IsRevealActive, "Optical payload must remain inactive.");
                Assert.IsFalse(reveal.IsEvidenceUnlockedActivated);
                Assert.AreEqual(0, phone.RingTriggerCount);

                // Capture monitor BEFORE badge read
                var monitorCam = player.PlayerCameraTransform != null ? player.PlayerCameraTransform.GetComponent<Camera>() : null;
                AimPlayerAt(player, feedGo.transform.position, feedGo.transform.forward * 1.4f + Vector3.down * 1.5f);
                yield return null;
                CaptureCameraShot(monitorCam, Path.Combine(shotDir, "04_monitor_dark_before.png"));

                // Before Camila disclosure: aiming at badge cannot target or open the locked badge
                AimPlayerAt(player, badge.transform.position, new Vector3(0.45f, 0f, 0.55f));
                yield return null;
                yield return null;
                Assert.IsFalse(badgeClue.IsActiveGameplayInteractable);
                Assert.AreNotSame(badgeClue, player.CurrentAimedPrimaryClue, "Locked badge must not be targetable.");
                yield return PressInteractKeyE();
                Assert.AreNotSame(badgeClue, player.ActivePrimaryClueModal, "Locked badge modal must never open before Camila disclosure.");
                if (player.ActivePrimaryClueModal != null)
                {
                    // Nearby unlocked remains may be selected via look-cone assist; close it cleanly via E.
                    yield return PressInteractKeyE(); // complete or advance
                    if (player.ActivePrimaryClueModal != null) yield return PressInteractKeyE(); // close
                }
                Assert.AreEqual(0, phone.RingTriggerCount);
                Assert.IsFalse(reveal.IsBlankPoweredOn);

                // Establish Camila missing-leg disclosure in isolated save
                isolatedService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05, autoSave: true);
                isolatedService.UnlockRemanenciaLaptopLegMemory(autoSave: true);
                isolatedService.MarkRemanenciaLaptopLegMemoryDisclosed(autoSave: true);
                yield return null;

                // Aim real player camera at badge -> assert targeting & ES/EN prompts
                AimPlayerAt(player, badge.transform.position, new Vector3(0.45f, 0f, 0.55f));
                yield return null;
                yield return null;
                Assert.AreSame(badgeClue, player.CurrentAimedPrimaryClue, "Real FirstPersonPlayer must target Stash_RiemannBadge.");
                Assert.AreEqual("Presiona [E] — Leer gafete de identificación", badgeClue.GetPromptText(isEs: true));
                Assert.AreEqual("Press [E] — Read identification badge", badgeClue.GetPromptText(isEs: false));
                CaptureCameraShot(monitorCam, Path.Combine(shotDir, "01_badge_targeted.png"));

                // Press REAL E key -> opens modal, records evidence & flag, triggers phone ONCE and blank monitor
                yield return PressInteractKeyE();
                Assert.AreSame(badgeClue, player.ActivePrimaryClueModal, "Pressing E must open the badge modal.");
                Assert.IsTrue(badgeClue.IsOpen);
                StringAssert.Contains("UACJ", badgeClue.BadgeInstitution.ToUpperInvariant().Replace("UNIVERSIDAD AUTÓNOMA DE CIUDAD JUÁREZ", "UACJ"));
                Assert.AreEqual("IDENTIFICACIÓN INSTITUCIONAL", badgeClue.BadgeDocumentType);
                Assert.AreEqual("INVESTIGADOR", badgeClue.BadgeRole);
                Assert.AreEqual("JORGE BERNARDO RIEMANN", badgeClue.BadgeFullName);
                Assert.AreEqual("1994", badgeClue.BadgeIssueDate);
                Assert.AreEqual("1998", badgeClue.BadgeExpirationDate);
                Assert.IsTrue(isolatedService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07));
                Assert.IsTrue(isolatedService.HasReadRemanenciaRiemannBadgeAfterCamila());
                Assert.AreEqual(1, phone.RingTriggerCount, "First post-Camila badge read must ring phone exactly once.");
                Assert.IsTrue(reveal.IsBlankPoweredOn, "Monitor must switch to blank-powered-on.");
                Assert.IsFalse(reveal.IsRevealActive, "Optical payload must remain inactive.");
                Assert.IsFalse(reveal.IsEvidenceUnlockedActivated);
                Assert.IsNotNull(feedGo.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.AreEqual("Remanencia_Monitor_BlankPoweredOn_Runtime", feedGo.GetComponent<MeshRenderer>().sharedMaterial.name);

                // Press E to close modal
                yield return PressInteractKeyE();
                Assert.IsNull(player.ActivePrimaryClueModal, "Pressing E again must close the badge modal.");

                // Re-aim and press E again -> NO second ring
                AimPlayerAt(player, badge.transform.position, new Vector3(0.45f, 0f, 0.55f));
                yield return null;
                yield return PressInteractKeyE();
                Assert.AreEqual(1, phone.RingTriggerCount, "Repeated badge read must NOT replay phone ring.");
                Assert.IsTrue(reveal.IsBlankPoweredOn);
                yield return PressInteractKeyE(); // close again

                // Capture monitor AFTER badge read
                AimPlayerAt(player, feedGo.transform.position, feedGo.transform.forward * 1.4f + Vector3.down * 1.5f);
                yield return null;
                CaptureCameraShot(monitorCam, Path.Combine(shotDir, "05_monitor_blank_after.png"));

                // Unload & reload BackroomsLevel1Scene with SAME isolated save
                Scene prod = SceneManager.GetSceneByPath(ProductionScenePath);
                var unload = SceneManager.UnloadSceneAsync(prod);
                while (unload != null && !unload.isDone) yield return null;
                yield return null;

                var reloadOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                    ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
                while (!reloadOp.isDone) yield return null;
                yield return null;

                var reloadedPhone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
                var reloadedFeed = GameObject.Find("CctvFrame_Feed");
                var reloadedReveal = reloadedFeed.GetComponent<RemanenciaTemporalOpticalReveal>();
                Assert.IsNotNull(reloadedPhone);
                Assert.IsNotNull(reloadedReveal);
                Assert.AreEqual(0, reloadedPhone.RingTriggerCount, "Reload must NOT replay phone ring.");
                Assert.IsTrue(reloadedReveal.IsBlankPoweredOn, "Reload must restore blank-powered-on monitor.");
                Assert.IsFalse(reloadedReveal.IsRevealActive);
                Assert.AreEqual("Remanencia_Monitor_BlankPoweredOn_Runtime",
                    reloadedFeed.GetComponent<MeshRenderer>().sharedMaterial.name);

                // Capture monitor AFTER reload
                AimPlayerAt(player, reloadedFeed.transform.position, reloadedFeed.transform.forward * 1.4f + Vector3.down * 1.5f);
                yield return null;
                CaptureCameraShot(monitorCam, Path.Combine(shotDir, "06_monitor_blank_reload.png"));
            }
            finally
            {
            }
        }

        [UnityTest]
        public IEnumerator Production_0753D_RemainsTargeting_AndPersistenceFailureRollback_ViaRealEInput()
        {
            yield return SetupIsolatedEnvironment();
            string shotDir = Path.Combine(
                @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch",
                "renders_0753d_e2e");

            try
            {
                var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonPlayer>();
                Assert.IsNotNull(player);

                GameObject remains = GameObject.Find("Hotel_Evidence_RiemannRemains");
                GameObject badge = GameObject.Find("Stash_RiemannBadge");
                var remainsClue = remains.GetComponent<RemanenciaPrimaryClueInteractable>();
                var badgeClue = badge.GetComponent<RemanenciaPrimaryClueInteractable>();
                var phone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
                var feedGo = GameObject.Find("CctvFrame_Feed");
                var reveal = feedGo.GetComponent<RemanenciaTemporalOpticalReveal>();

                // 1. Remains targeting & real E interaction alone does NOT ring phone or power monitor
                AimPlayerAt(player, remains.transform.position, new Vector3(0.45f, 0f, 0.55f));
                yield return null;
                yield return null;
                Assert.AreSame(remainsClue, player.CurrentAimedPrimaryClue, "Real FirstPersonPlayer must target Hotel_Evidence_RiemannRemains.");
                Assert.AreEqual("Presiona [E] — Examinar pierna esquelética", remainsClue.GetPromptText(isEs: true));
                Assert.AreEqual("Press [E] — Examine skeletal leg", remainsClue.GetPromptText(isEs: false));
                CaptureCameraShot(player.PlayerCameraTransform.GetComponent<Camera>(), Path.Combine(shotDir, "02_remains_targeted.png"));

                yield return PressInteractKeyE(); // open remains modal
                Assert.AreSame(remainsClue, player.ActivePrimaryClueModal);
                yield return PressInteractKeyE(); // complete leg exam
                yield return PressInteractKeyE(); // close modal
                Assert.IsTrue(isolatedService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannRemains06));
                Assert.AreEqual(0, phone.RingTriggerCount, "Remains alone must not ring phone.");
                Assert.IsFalse(reveal.IsBlankPoweredOn, "Remains alone must not power on monitor.");

                // 2. Enable Camila disclosure, inject write failure, press REAL E on badge -> NO cue & rolled back
                isolatedService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05, autoSave: true);
                isolatedService.UnlockRemanenciaLaptopLegMemory(autoSave: true);
                isolatedService.MarkRemanenciaLaptopLegMemoryDisclosed(autoSave: true);

                isolatedStorage.SaveInterceptorForTesting = _ =>
                    new ProgressionSaveResult(false, isolatedStorage.PrimaryFilePath, false, string.Empty, "Injected PlayMode failure");

                AimPlayerAt(player, badge.transform.position, new Vector3(0.45f, 0f, 0.55f));
                yield return null;
                yield return null;
                Assert.AreSame(badgeClue, player.CurrentAimedPrimaryClue);
                yield return PressInteractKeyE();

                Assert.IsFalse(isolatedService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07));
                Assert.IsFalse(isolatedService.HasReadRemanenciaRiemannBadgeAfterCamila());
                Assert.AreEqual(0, phone.RingTriggerCount, "Failed save must NOT ring phone.");
                Assert.IsFalse(reveal.IsBlankPoweredOn, "Failed save must NOT power on monitor.");

                // Close modal, restore storage, retry via REAL E -> succeeds ONCE
                yield return PressInteractKeyE();
                isolatedStorage.SaveInterceptorForTesting = null;
                AimPlayerAt(player, badge.transform.position, new Vector3(0.45f, 0f, 0.55f));
                yield return null;
                yield return PressInteractKeyE();

                Assert.IsTrue(isolatedService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07));
                Assert.IsTrue(isolatedService.HasReadRemanenciaRiemannBadgeAfterCamila());
                Assert.AreEqual(1, phone.RingTriggerCount, "Retry after persistence recovery must ring phone once.");
                Assert.IsTrue(reveal.IsBlankPoweredOn, "Retry after persistence recovery must power on monitor.");
            }
            finally
            {
            }
        }
    }
}
#endif
