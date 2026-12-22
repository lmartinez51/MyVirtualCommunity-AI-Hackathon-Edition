#if false // Superseded by simplified Hotel exit and optical monitor flow (RemanenciaSimplifiedExitFlowPlayModeTests)
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using MyVirtualCommunity.Client.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVirtualCommunity.PlayModeTests
{
    public sealed class Remanencia0754PlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";

        private string tempDir;
        private LocalProgressionStorage isolatedStorage;
        private PlayerProgressionService isolatedService;
        private Keyboard testKeyboard;
        private bool addedTestKeyboard;
        private InputSettings.BackgroundBehavior savedBackgroundBehavior;
        private InputSettings.UpdateMode savedUpdateMode;
        private InputSettings.EditorInputBehaviorInPlayMode savedEditorInputBehavior;

        private IEnumerator SetupIsolated(Action<PlayerProgressionService> seedBeforeLoad = null)
        {
            tempDir = Path.Combine(Path.GetTempPath(), "MVC_0754_Play_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            isolatedStorage = new LocalProgressionStorage(tempDir);
            isolatedService = new PlayerProgressionService(isolatedStorage);
            PlayerProgressionService.SetSharedForTesting(isolatedService);
            isolatedService.EnsureInitialized();
            StringAssert.StartsWith(tempDir, isolatedStorage.PrimaryFilePath);

            seedBeforeLoad?.Invoke(isolatedService);

            savedBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            savedUpdateMode = InputSystem.settings.updateMode;
            savedEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            testKeyboard = InputSystem.AddDevice<Keyboard>("0754_TestKeyboard");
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
                var unload = SceneManager.UnloadSceneAsync(prod);
                if (unload != null) while (!unload.isDone) yield return null;
            }
            var host = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (host != null && !host.isDone) yield return null;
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
            string dir = tempDir;
            tempDir = null;
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
        }

        private IEnumerator PressInteractKeyE()
        {
            testKeyboard.MakeCurrent();
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.E));
            InputSystem.Update();
            Assert.IsTrue(testKeyboard.eKey.wasPressedThisFrame);
            yield return null;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
            InputSystem.Update();
            yield return null;
        }

        private static void AimPlayerAt(FirstPersonPlayer player, Vector3 worldTarget, Vector3 offset)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = worldTarget + offset;
            if (cc != null) cc.enabled = true;

            Transform camTf = player.PlayerCameraTransform;
            Vector3 dir = (worldTarget - camTf.position).normalized;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude > 1e-6f) player.transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            float pitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
            var pitchField = typeof(FirstPersonPlayer).GetField("verticalRotation", BindingFlags.NonPublic | BindingFlags.Instance);
            if (pitchField != null) pitchField.SetValue(player, pitch);
            camTf.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator Production_0754_FullCall_Validation_Retain_MonitorHold_Reload_AndNoExit()
        {
            yield return SetupIsolated(svc =>
            {
                svc.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
                svc.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06);
                svc.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannBadge07);
                svc.UnlockRemanenciaLaptopLegMemory();
                svc.MarkRemanenciaLaptopLegMemoryDisclosed();
            });

            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonPlayer>();
            var phone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
            var timer = player.GetComponent<RemanenciaHotelSurvivalTimer>();
            var threshold = UnityEngine.Object.FindFirstObjectByType<RemanenciaThresholdOfTrustTrigger>();
            Assert.IsNotNull(player);
            Assert.IsNotNull(phone);
            Assert.IsNotNull(threshold);
            Assert.IsFalse(threshold.IsThresholdAuthorized, "Threshold of Trust must remain locked in 07.54.");

            var coord = HotelNarrativeCoordinator.EnsureOnPhone(phone);
            Assert.IsNotNull(coord);
            Assert.AreEqual(HotelNarrativeState.CallPending, coord.CurrentState);
            Assert.AreEqual(1, phone.RingTriggerCount, "Newly eligible 07.54 call must ring once.");

            // Aim real FirstPersonPlayer at Hotel_AuxDeskPhone from grounded floor position and press real E to answer
            float floorOffsetY = -50.00f - phone.transform.position.y;
            AimPlayerAt(player, phone.transform.position, -phone.transform.right * 0.9f + new Vector3(0f, floorOffsetY, 0f));
            yield return null;
            yield return null;
            if (player.CurrentAimedAuxPhone == null)
            {
                // Try opposite side of desk if desk geometry blocked one side
                AimPlayerAt(player, phone.transform.position, phone.transform.right * 0.9f + new Vector3(0f, floorOffsetY, 0f));
                yield return null;
                yield return null;
            }
            Assert.AreSame(phone, player.CurrentAimedAuxPhone, "Real FirstPersonPlayer must target Hotel_AuxDeskPhone.");
            // Re-sync camera aim right before E so physics frame delta cannot drift the ray off the phone
            AimPlayerAt(player, phone.transform.position, (player.transform.position - phone.transform.position));
            yield return PressInteractKeyE();

            Assert.AreEqual(HotelNarrativeState.CallAnswered, coord.CurrentState);
            Assert.IsTrue(coord.IsCallUiOpen);
            if (timer != null && timer.IsSessionActive)
            {
                Assert.IsTrue(timer.IsPaused, "Survival timer must pause while 07.54 call UI is open.");
            }

            // 1. Unsupported GRANT_ORIGIN must be rejected without advancing state or unlocking exit
            coord.TransportOverrideForTesting = (req, ok, _) => ok(new RemanenciaHotelConversationResponseDto
            {
                contractVersion = "1.0",
                conversationId = req.conversationId,
                turnId = req.turnId,
                reply = new RemanenciaHotelReplyDto { mode = "SPEAK", text = "May leave." },
                decisionProposal = "GRANT_ORIGIN"
            });
            Assert.IsTrue(coord.SubmitPlayerMessage("Can I leave?"));
            Assert.AreEqual(HotelNarrativeState.CallAnswered, coord.CurrentState);
            Assert.IsFalse(threshold.IsThresholdAuthorized);

            // 2. Markup-bearing reply must be rejected
            coord.TransportOverrideForTesting = (req, ok, _) => ok(new RemanenciaHotelConversationResponseDto
            {
                contractVersion = "1.0",
                conversationId = req.conversationId,
                turnId = req.turnId,
                reply = new RemanenciaHotelReplyDto { mode = "SPEAK", text = "<color=red>bad</color>" },
                decisionProposal = "RETAIN"
            });
            Assert.IsTrue(coord.SubmitPlayerMessage("Test markup"));
            Assert.AreEqual(HotelNarrativeState.CallAnswered, coord.CurrentState);

            // 3. Stale turnId mismatch must be rejected
            coord.TransportOverrideForTesting = (req, ok, _) => ok(new RemanenciaHotelConversationResponseDto
            {
                contractVersion = "1.0",
                conversationId = req.conversationId,
                turnId = "wrong-turn-id",
                reply = new RemanenciaHotelReplyDto { mode = "SPEAK", text = "Stale." },
                decisionProposal = "RETAIN"
            });
            Assert.IsTrue(coord.SubmitPlayerMessage("Test stale"));
            Assert.AreEqual(HotelNarrativeState.CallAnswered, coord.CurrentState);

            // 4. Network error stays safely retryable
            coord.TransportOverrideForTesting = (_, _, err) => err("timeout");
            Assert.IsTrue(coord.SubmitPlayerMessage("Test timeout"));
            Assert.AreEqual(HotelNarrativeState.CallAnswered, coord.CurrentState);

            // 5. Valid UNDECIDED keeps call open and records reply
            coord.TransportOverrideForTesting = (req, ok, _) => ok(new RemanenciaHotelConversationResponseDto
            {
                contractVersion = "1.0",
                conversationId = req.conversationId,
                turnId = req.turnId,
                reply = new RemanenciaHotelReplyDto { mode = "SPEAK", text = "Su presencia ha sido registrada." },
                decisionProposal = "UNDECIDED"
            });
            Assert.IsTrue(coord.SubmitPlayerMessage("Hola, ¿quién habla?"));
            Assert.AreEqual(HotelNarrativeState.CallAnswered, coord.CurrentState);
            Assert.AreEqual("Su presencia ha sido registrada.", coord.LastHotelReplyText);

            // 6. Valid RETAIN closes UI, runs one-shot monitor retention, persists HELD_AT_MONITOR
            coord.TransportOverrideForTesting = (req, ok, _) => ok(new RemanenciaHotelConversationResponseDto
            {
                contractVersion = "1.0",
                conversationId = req.conversationId,
                turnId = req.turnId,
                reply = new RemanenciaHotelReplyDto { mode = "SPEAK", text = "Permanezca donde se encuentra." },
                decisionProposal = "RETAIN"
            });
            Assert.IsTrue(coord.SubmitPlayerMessage("Necesito salir de aquí."));
            Assert.IsFalse(coord.IsCallUiOpen);
            Assert.AreEqual(HotelNarrativeState.RetentionSequence, coord.CurrentState);

            float wait = 0f;
            while (coord.CurrentState == HotelNarrativeState.RetentionSequence && wait < 5f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(HotelNarrativeState.HeldAtMonitor, coord.CurrentState);
            Assert.IsTrue(isolatedService.HasRemanenciaHotelMonitorRetentionCommitted());
            Assert.IsFalse(threshold.IsThresholdAuthorized, "Retention must NEVER unlock Threshold of Trust.");

            // 7. Reload BackroomsLevel1Scene with SAME isolated save -> no replay of ring or retention
            Scene prod = SceneManager.GetSceneByPath(ProductionScenePath);
            var unload = SceneManager.UnloadSceneAsync(prod);
            while (unload != null && !unload.isDone) yield return null;
            yield return null;

            var reload = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!reload.isDone) yield return null;
            yield return null;

            var reloadedPhone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
            var reloadedCoord = HotelNarrativeCoordinator.EnsureOnPhone(reloadedPhone);
            Assert.AreEqual(HotelNarrativeState.HeldAtMonitor, reloadedCoord.CurrentState);
            Assert.AreEqual(0, reloadedPhone.RingTriggerCount, "Reload must NOT replay phone ring.");
            Assert.IsTrue(reloadedCoord.CanAnswerPhone, "07.55: player may return to initiate departure request.");
            Assert.IsTrue(reloadedCoord.IsDeparturePhase, "07.55: phone must be in departure phase after retention.");
        }
    }
}
#endif
