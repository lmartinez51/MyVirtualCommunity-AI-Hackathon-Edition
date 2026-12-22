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
    public sealed class Remanencia0755PlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";

        private string tempDir;
        private LocalProgressionStorage isolatedStorage;
        private PlayerProgressionService isolatedService;
        private Keyboard testKeyboard;
        private bool addedTestKeyboard;
        private InputSettings.BackgroundBehavior savedBg;
        private InputSettings.UpdateMode savedMode;
        private InputSettings.EditorInputBehaviorInPlayMode savedEditor;

        private IEnumerator SetupHeldAtMonitor()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "MVC_0755_Play_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            isolatedStorage = new LocalProgressionStorage(tempDir);
            isolatedService = new PlayerProgressionService(isolatedStorage);
            PlayerProgressionService.SetSharedForTesting(isolatedService);
            isolatedService.EnsureInitialized();

            isolatedService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
            isolatedService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06);
            isolatedService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannBadge07);
            Assert.IsTrue(isolatedService.TryStartRemanenciaHotelFullCall(out _));
            Assert.IsTrue(isolatedService.TryMarkRemanenciaHotelCallAnswered());
            Assert.IsTrue(isolatedService.TryRecordRemanenciaHotelRetain(isolatedService.GetRemanenciaHotelCallConversationId(), "turn-0001"));
            Assert.IsTrue(isolatedService.TryCommitRemanenciaHotelHeldAtMonitor());

            savedBg = InputSystem.settings.backgroundBehavior;
            savedMode = InputSystem.settings.updateMode;
            savedEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            testKeyboard = InputSystem.AddDevice<Keyboard>("0755_TestKeyboard");
            testKeyboard.MakeCurrent();
            addedTestKeyboard = true;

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

            if (addedTestKeyboard && testKeyboard != null)
            {
                InputSystem.RemoveDevice(testKeyboard);
                testKeyboard = null;
                addedTestKeyboard = false;
            }
            InputSystem.settings.backgroundBehavior = savedBg;
            InputSystem.settings.updateMode = savedMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = savedEditor;
            PlayerProgressionService.ResetSharedForTesting();
            string dir = tempDir;
            tempDir = null;
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
        }

        private IEnumerator PressE()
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
        public IEnumerator Production_0755_PostRetentionDeparture_RawStringBlocked_OriginPermitSingleUse()
        {
            yield return SetupHeldAtMonitor();

            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonPlayer>();
            var phone = UnityEngine.Object.FindFirstObjectByType<RemanenciaAuxDeskPhone>();
            var transition = UnityEngine.Object.FindFirstObjectByType<SecretBackroomsTransitionController>();
            var threshold = UnityEngine.Object.FindFirstObjectByType<RemanenciaThresholdOfTrustTrigger>();
            var coord = HotelNarrativeCoordinator.EnsureOnPhone(phone);

            Assert.AreEqual(HotelNarrativeState.HeldAtMonitor, coord.CurrentState);
            Assert.AreEqual(0, phone.RingTriggerCount, "Restored HELD_AT_MONITOR must NOT ring phone.");
            Assert.IsFalse(threshold.IsThresholdAuthorized);
            Assert.IsFalse(transition.RequestExitRemanencia(RemanenciaThresholdOfTrustTrigger.ExitSourceId),
                "Raw 'threshold-of-trust' string must NEVER bypass the Hotel origin permit.");

            // Physically aim at the existing phone and press E to initiate departure request
            AimPlayerAt(player, phone.transform.position, -phone.transform.right * 0.9f + Vector3.down * 0.38f);
            yield return null;
            yield return null;
            if (player.CurrentAimedAuxPhone == null)
            {
                AimPlayerAt(player, phone.transform.position, phone.transform.right * 0.9f + Vector3.down * 0.38f);
                yield return null;
                yield return null;
            }
            Assert.AreSame(phone, player.CurrentAimedAuxPhone);
            yield return PressE();
            Assert.AreEqual(HotelNarrativeState.DepartureRequestReady, coord.CurrentState);
            Assert.IsTrue(coord.IsCallUiOpen);
            Assert.AreEqual(0, phone.RingTriggerCount, "Player-initiated departure request must not ring.");

            // 1. GRANT_OTHER_REMANENCIA must be rejected safely
            coord.TransportOverrideForTesting = (req, ok, _) =>
            {
                Assert.AreEqual("POST_RETENTION_DEPARTURE_REQUEST", req.interactionPhase);
                ok(new RemanenciaHotelConversationResponseDto
                {
                    contractVersion = "1.0",
                    conversationId = req.conversationId,
                    turnId = req.turnId,
                    reply = new RemanenciaHotelReplyDto { mode = "SPEAK", text = "Other." },
                    decisionProposal = "GRANT_OTHER_REMANENCIA"
                });
            };
            Assert.IsTrue(coord.SubmitPlayerMessage("Take me somewhere else."));
            Assert.AreEqual(HotelNarrativeState.DepartureRequestReady, coord.CurrentState);
            Assert.IsFalse(isolatedService.HasValidUnconsumedOriginExitPermit());

            // 2. RETAIN returns to HeldAtMonitor WITHOUT replaying monitor retention
            coord.TransportOverrideForTesting = (req, ok, _) => ok(new RemanenciaHotelConversationResponseDto
            {
                contractVersion = "1.0",
                conversationId = req.conversationId,
                turnId = req.turnId,
                reply = new RemanenciaHotelReplyDto { mode = "SPEAK", text = "No." },
                decisionProposal = "RETAIN"
            });
            Assert.IsTrue(coord.SubmitPlayerMessage("Let me go."));
            Assert.AreEqual(HotelNarrativeState.HeldAtMonitor, coord.CurrentState);
            Assert.IsFalse(coord.IsRetentionHoldActive);

            // 3. Re-open departure request and receive GRANT_ORIGIN -> unlocks Threshold of Trust
            Assert.IsTrue(coord.TryAnswerPhone());
            coord.TransportOverrideForTesting = (req, ok, _) => ok(new RemanenciaHotelConversationResponseDto
            {
                contractVersion = "1.0",
                conversationId = req.conversationId,
                turnId = req.turnId,
                reply = new RemanenciaHotelReplyDto { mode = "SPEAK", text = "Proceed." },
                decisionProposal = "GRANT_ORIGIN"
            });
            Assert.IsTrue(coord.SubmitPlayerMessage("I ask to return."));
            Assert.AreEqual(HotelNarrativeState.ExitReady, coord.CurrentState);
            Assert.IsTrue(isolatedService.HasValidUnconsumedOriginExitPermit());
            Assert.IsTrue(threshold.IsThresholdAuthorized, "Valid persisted origin permit must unlock Threshold of Trust.");

            // 4. Consume permit via physical crossing helper -> single use only
            Assert.IsTrue(isolatedService.TryConsumeRemanenciaOriginExitPermit(out _));
            Assert.IsFalse(transition.RequestAuthorizedOriginExitFromHotel(), "Consumed permit must not permit a second exit.");
            Assert.IsFalse(isolatedService.HasValidUnconsumedOriginExitPermit());
        }
    }
}
#endif
