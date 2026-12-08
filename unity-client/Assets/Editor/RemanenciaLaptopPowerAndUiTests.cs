using System;
using System.Collections.Generic;
using System.IO;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class RemanenciaLaptopPowerAndUiTests
    {
        private string tempDir;
        private PlayerProgressionService testService;
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "mvc_0746_power_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            testService = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            PlayerProgressionService.SetSharedForTesting(testService);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            PlayerProgressionService.ResetSharedForTesting();
            if (!string.IsNullOrEmpty(tempDir) && Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }

        private (
            GameObject workstation,
            MeshRenderer screenMr,
            Texture2D wallpaperTex,
            RemanenciaNewspaperAttentionDetector detector,
            RemanenciaLaptopActivationController activation,
            RemanenciaLaptopChatController chat) CreateFullLaptopRig()
        {
            var pedestal = new GameObject("TestNewspaperPedestal");
            createdObjects.Add(pedestal);
            var target = new GameObject("TestFrontPage");
            target.transform.SetParent(pedestal.transform, false);
            var detector = pedestal.AddComponent<RemanenciaNewspaperAttentionDetector>();
            detector.AttentionTarget = target.transform;

            var workstation = new GameObject("TestLaptopWorkstation_0746");
            createdObjects.Add(workstation);

            var lidPivot = new GameObject("Laptop_LidPivot");
            lidPivot.transform.SetParent(workstation.transform, false);

            var screenGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screenGo.name = "Laptop_DisplayScreen";
            screenGo.transform.SetParent(lidPivot.transform, false);
            screenGo.transform.localPosition = new Vector3(0f, 0.143f, -0.0068f);
            screenGo.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            screenGo.transform.localScale = new Vector3(0.384f, 0.240f, 0.003f);
            var screenMr = screenGo.GetComponent<MeshRenderer>();

            var wallpaperTex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            wallpaperTex.SetPixel(0, 0, new Color(0.2f, 0.4f, 0.6f, 1f));
            wallpaperTex.Apply();
            createdObjects.Add(wallpaperTex);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var screenMat = new Material(lit);
            if (screenMat.HasProperty("_BaseMap")) screenMat.SetTexture("_BaseMap", wallpaperTex);
            if (screenMat.HasProperty("_MainTex")) screenMat.SetTexture("_MainTex", wallpaperTex);
            if (screenMat.HasProperty("_EmissionMap")) screenMat.SetTexture("_EmissionMap", wallpaperTex);
            createdObjects.Add(screenMat);
            screenMr.sharedMaterial = screenMat;

            var activation = workstation.AddComponent<RemanenciaLaptopActivationController>();
            activation.TargetScreenRenderer = screenMr;
            activation.NewspaperAttentionDetector = detector;
            activation.ActivationDelaySeconds = 4.0f;
            activation.BootVisualDurationSeconds = 1.6f;
            activation.WaitUntilPlayerLooksAwayFromNewspaper = false;
            activation.EnableProceduralStartupAudio = false;
            activation.MinimumPostDisclosureReadingSeconds = 20.0f;
            activation.KeyboardInactivityBeforeShutdownSeconds = 8.0f;
            activation.AdditionalReplyReadingWindowSeconds = 8.0f;
            activation.ShutdownTransitionDurationSeconds = 0.8f;

            var chat = workstation.AddComponent<RemanenciaLaptopChatController>();
            chat.ActivationController = activation;
            chat.DisplayScreenRenderer = screenMr;
            activation.LinkedChatController = chat;

            return (workstation, screenMr, wallpaperTex, detector, activation, chat);
        }

        [Test]
        public void ScreenLifecycle_DormantBlack_BootPreservesWallpaper_IdleTray_TerminalToggle_AndDepletedBlack()
        {
            var (_, screenMr, wallpaperTex, _, activation, chat) = CreateFullLaptopRig();

            // 1. State A: Dormant before newspaper attention -> completely black, no texture/emission, no tray, no interact
            activation.SyncFromProgression(testService);
            Assert.AreEqual(LaptopActivationState.Dormant, activation.State);
            Assert.AreEqual(LaptopScreenPresentationState.Off, activation.ScreenState);
            Assert.IsFalse(activation.IsScreenVisuallyIlluminated);
            Assert.IsFalse(chat.CanInteract);
            Assert.IsFalse(chat.OpenChat(true, testService));

            Material runtimeMat = screenMr.sharedMaterial;
            Assert.IsNotNull(runtimeMat);
            Assert.AreEqual(Color.black, runtimeMat.GetColor("_BaseColor"));
            Assert.IsNull(runtimeMat.GetTexture("_BaseMap"), "Dormant black screen must unbind wallpaper texture.");
            if (runtimeMat.HasProperty("_EmissionColor"))
            {
                Assert.AreEqual(Color.black, runtimeMat.GetColor("_EmissionColor"));
            }
            Assert.IsTrue(activation.TaskbarOverlayRenderer == null || !activation.TaskbarOverlayRenderer.enabled);

            // 2. Newspaper attention triggers ~4s delay -> Boot restores original wallpaper without replacing texture
            testService.RecordRemanenciaNewspaperAttended(true);
            Assert.IsFalse(activation.StepActivation(2.0f, testService));
            Assert.AreEqual(LaptopActivationState.PendingDelay, activation.State);
            Assert.AreEqual(LaptopScreenPresentationState.Off, activation.ScreenState);

            Assert.IsTrue(activation.StepActivation(2.1f, testService));
            Assert.AreEqual(LaptopActivationState.Activating, activation.State);
            Assert.AreEqual(LaptopScreenPresentationState.Booting, activation.ScreenState);
            Assert.AreSame(wallpaperTex, runtimeMat.GetTexture("_BaseMap"));
            Assert.IsFalse(activation.TaskbarOverlayRenderer != null && activation.TaskbarOverlayRenderer.enabled,
                "Taskbar stays hidden until boot finishes.");

            // 3. State C: Active Idle -> original wallpaper + OS taskbar with critical red 5% battery
            Assert.IsFalse(activation.StepActivation(2.0f, testService));
            Assert.AreEqual(LaptopActivationState.Active, activation.State);
            Assert.AreEqual(LaptopScreenPresentationState.IdleDesktop, activation.ScreenState);
            Assert.AreSame(wallpaperTex, runtimeMat.GetTexture("_BaseMap"));
            Assert.AreEqual(Color.white, runtimeMat.GetColor("_BaseColor"));
            Assert.IsNotNull(activation.TaskbarOverlayRenderer);
            Assert.IsTrue(activation.TaskbarOverlayRenderer.enabled);
            Assert.IsTrue(chat.CanInteract);

            Texture2D trayTex = RemanenciaLaptopTaskbarVisual.GetOrCreateTaskbarTexture();
            Assert.IsNotNull(trayTex);
            Color32[] pixels = trayTex.GetPixels32();
            bool hasRedBatteryPixel = false;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].r > 200 && pixels[i].g < 90 && pixels[i].b < 90)
                {
                    hasRedBatteryPixel = true;
                    break;
                }
            }
            Assert.IsTrue(hasRedBatteryPixel, "Taskbar texture must render critical red low-battery indicator.");

            // 4. State D: Open terminal hides world-space taskbar overlay (IMGUI takes over) -> Close restores IdleDesktop + tray
            Assert.IsTrue(chat.OpenChat(true, testService));
            Assert.AreEqual(LaptopScreenPresentationState.TerminalOpen, activation.ScreenState);
            Assert.IsFalse(activation.TaskbarOverlayRenderer.enabled);

            chat.CloseChat();
            Assert.AreEqual(LaptopActivationState.Active, activation.State);
            Assert.AreEqual(LaptopScreenPresentationState.IdleDesktop, activation.ScreenState);
            Assert.IsTrue(activation.TaskbarOverlayRenderer.enabled);
            Assert.IsTrue(chat.CanInteract, "Manual close must NOT power off the laptop.");
        }

        [Test]
        public void ProgressionPersistence_DepletedOverridesActivated_DisclosedWithoutDepletedResumes_AndSchemaV1Compatible()
        {
            // Schema-v1 save without depleted flag loads safely
            string legacyJson = @"{
                ""schemaVersion"": 1,
                ""saveId"": ""legacy-0745"",
                ""permanent"": { ""discoveredEvidenceIds"": [""clue:remanencia-hotel-newspaper-qr-05""] },
                ""evolving"": {
                    ""flags"": [
                        { ""key"": ""remanencia_newspaper_attended"", ""value"": ""true"" },
                        { ""key"": ""remanencia_laptop_activated"", ""value"": ""true"" },
                        { ""key"": ""remanencia_laptop_memory_leg_unlocked"", ""value"": ""true"" },
                        { ""key"": ""remanencia_laptop_memory_leg_disclosed"", ""value"": ""true"" }
                    ]
                }
            }";
            File.WriteAllText(Path.Combine(tempDir, "progression_save.json"), legacyJson);

            var legacySvc = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            Assert.IsTrue(legacySvc.HasRemanenciaLaptopActivated());
            Assert.IsTrue(legacySvc.HasDisclosedRemanenciaLaptopLegMemory());
            Assert.IsFalse(legacySvc.HasRemanenciaLaptopBatteryDepleted(),
                "Missing depleted flag in older schema-v1 save must safely evaluate to false.");

            // Disclosed memory without depleted flag resumes pending shutdown countdown on reload
            var (_, _, _, _, activation1, _) = CreateFullLaptopRig();
            activation1.SyncFromProgression(legacySvc);
            Assert.AreEqual(LaptopActivationState.Active, activation1.State);
            Assert.IsTrue(activation1.IsPostDisclosureShutdownArmed,
                "Already-disclosed save without depleted flag must resume shutdown timer on reload.");

            activation1.StepActivation(19.0f, legacySvc, overrideHasNonEmptyDraft: false, overrideRequestInFlight: false);
            Assert.AreEqual(LaptopActivationState.Active, activation1.State);
            activation1.StepActivation(2.0f, legacySvc, overrideHasNonEmptyDraft: false, overrideRequestInFlight: false);
            Assert.AreEqual(LaptopActivationState.ShuttingDown, activation1.State);
            activation1.StepActivation(1.0f, legacySvc);
            Assert.AreEqual(LaptopActivationState.Depleted, activation1.State);
            Assert.IsTrue(legacySvc.HasRemanenciaLaptopBatteryDepleted());

            // Depleted save survives reload and overrides FlagRemanenciaLaptopActivated
            var reloadedAfterDepletion = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            Assert.IsTrue(reloadedAfterDepletion.HasRemanenciaLaptopActivated());
            Assert.IsTrue(reloadedAfterDepletion.HasRemanenciaLaptopBatteryDepleted());

            var (_, screenMr2, _, _, activation2, chat2) = CreateFullLaptopRig();
            activation2.SyncFromProgression(reloadedAfterDepletion);
            Assert.AreEqual(LaptopActivationState.Depleted, activation2.State);
            Assert.AreEqual(LaptopScreenPresentationState.Off, activation2.ScreenState);
            Assert.IsFalse(activation2.IsScreenVisuallyIlluminated);
            Assert.IsFalse(chat2.CanInteract);
            Assert.AreEqual(Color.black, screenMr2.sharedMaterial.GetColor("_BaseColor"));
            Assert.IsNull(screenMr2.sharedMaterial.GetTexture("_BaseMap"));
        }

        [Test]
        public void ShutdownTrigger_RequiresCompleteDisclosureDelivery_AcrossAllResponsePaths_Idempotently()
        {
            // Scenario A: Completing QR clue / unlocking memory alone does NOT start shutdown
            {
                var (_, _, _, _, activation, chat) = CreateFullLaptopRig();
                testService.RecordRemanenciaNewspaperAttended(true);
                testService.RecordRemanenciaLaptopActivated(true);
                activation.SyncFromProgression(testService);

                int deliveryEvents = 0;
                chat.OnMissingLegDisclosureDelivered += () => deliveryEvents++;

                Assert.IsTrue(testService.TryCompleteRemanenciaNewspaperEvidenceFromSemanticSourceAccess(autoSave: true));
                Assert.IsTrue(testService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
                Assert.IsTrue(testService.HasPendingRemanenciaLaptopLegMemory());
                Assert.IsFalse(activation.IsPostDisclosureShutdownArmed);
                Assert.AreEqual(0, deliveryEvents);
            }

            // Scenario B: All 6 delivery paths arm shutdown once after visible disclosure
            void AssertPathArmsOnce(string name, Action<RemanenciaLaptopChatController, PlayerProgressionService> runTurn, bool expectLiveCheck = false)
            {
                string saveDir = Path.Combine(tempDir, name);
                Directory.CreateDirectory(saveDir);
                var svc = new PlayerProgressionService(new LocalProgressionStorage(saveDir));
                svc.RecordRemanenciaNewspaperAttended(true);
                svc.RecordRemanenciaLaptopActivated(true);
                svc.TryCompleteRemanenciaNewspaperEvidenceFromSemanticSourceAccess(autoSave: true);

                var (_, _, _, _, activation, chat) = CreateFullLaptopRig();
                activation.SyncFromProgression(svc);
                Assert.IsTrue(chat.OpenChat(true, svc));

                int delivered = 0;
                chat.OnMissingLegDisclosureDelivered += () => delivered++;

                runTurn(chat, svc);

                Assert.AreEqual(1, delivered, $"Path {name} must fire disclosure event once.");
                Assert.IsTrue(activation.IsPostDisclosureShutdownArmed, $"Path {name} must arm shutdown.");
                Assert.IsTrue(svc.HasDisclosedRemanenciaLaptopLegMemory(), $"Path {name} must mark disclosed.");
                string lastMsg = chat.SessionMessages[chat.SessionMessages.Count - 1].Text;
                Assert.IsTrue(lastMsg.Contains("perdido una pierna"), $"Path {name} must show full disclosure text.");

                if (expectLiveCheck)
                {
                    // Idempotence guard: subsequent turns never re-arm or repeat event
                    chat.SubmitPlayerMessage("Entiendo.", true, svc, sendToBackend: false);
                    Assert.AreEqual(1, delivered);
                }
            }

            AssertPathArmsOnce("offline", (c, s) =>
                c.SubmitPlayerMessage("Hola", true, s, sendToBackend: false));

            AssertPathArmsOnce("noclient", (c, s) =>
                c.SubmitPlayerMessage("Hola", true, s, apiClientOverride: null, sendToBackend: true));

            AssertPathArmsOnce("live_disclosed", (c, s) =>
            {
                c.LaptopChatTransportOverride = (req, onOk, _onErr) =>
                {
                    Assert.IsFalse(c.ActivationController.IsPostDisclosureShutdownArmed,
                        "Shutdown must NOT arm before response completes.");
                    onOk(new RemanenciaLaptopConversationResponseDto
                    {
                        contractVersion = "1.0",
                        conversationId = req.conversationId,
                        turnId = req.turnId,
                        reply = new RemanenciaLaptopReplyDto
                        {
                            text = "Veo.\n\n" + RemanenciaLaptopChatController.GetLocalizedMissingLegDisclosure(true)
                        },
                        memoryFragmentDisclosed = true
                    });
                };
                c.SubmitPlayerMessage("Hola", true, s, sendToBackend: true);
            }, expectLiveCheck: true);

            AssertPathArmsOnce("live_unity_append", (c, s) =>
            {
                c.LaptopChatTransportOverride = (req, onOk, _onErr) =>
                {
                    onOk(new RemanenciaLaptopConversationResponseDto
                    {
                        contractVersion = "1.0",
                        conversationId = req.conversationId,
                        turnId = req.turnId,
                        reply = new RemanenciaLaptopReplyDto { text = "Entendido." },
                        memoryFragmentDisclosed = false
                    });
                };
                c.SubmitPlayerMessage("Hola", true, s, sendToBackend: true);
            });

            AssertPathArmsOnce("live_empty_fallback", (c, s) =>
            {
                c.LaptopChatTransportOverride = (req, onOk, _onErr) =>
                {
                    onOk(new RemanenciaLaptopConversationResponseDto
                    {
                        contractVersion = "1.0",
                        conversationId = req.conversationId,
                        turnId = req.turnId,
                        reply = new RemanenciaLaptopReplyDto { text = "" },
                        memoryFragmentDisclosed = false
                    });
                };
                c.SubmitPlayerMessage("Hola", true, s, sendToBackend: true);
            });

            AssertPathArmsOnce("live_error_fallback", (c, s) =>
            {
                c.LaptopChatTransportOverride = (_req, _onOk, onErr) => onErr("HTTP 503 Unavailable");
                c.SubmitPlayerMessage("Hola", true, s, sendToBackend: true);
            });
        }

        [Test]
        public void ShutdownTiming_Respects20sReading_TypingReset_DraftBlock_InFlightBlock_ReplyBonus_AndFinalDepletion()
        {
            var (_, _, _, _, activation, chat) = CreateFullLaptopRig();
            testService.RecordRemanenciaNewspaperAttended(true);
            testService.RecordRemanenciaLaptopActivated(true);
            testService.TryCompleteRemanenciaNewspaperEvidenceFromSemanticSourceAccess(autoSave: true);
            activation.SyncFromProgression(testService);

            Assert.IsTrue(chat.OpenChat(true, testService));
            chat.SubmitPlayerMessage("Cuéntame.", true, testService, sendToBackend: false);
            Assert.IsTrue(activation.IsPostDisclosureShutdownArmed);

            // 1. Cannot shut down before 20s minimum reading window even with zero activity
            activation.StepActivation(19.0f, testService, overrideHasNonEmptyDraft: false, overrideRequestInFlight: false);
            Assert.AreEqual(LaptopActivationState.Active, activation.State);

            // Cross 20s mark while inactive -> wait, inactivity elapsed is already 19s?
            // Let's test typing reset cleanly right at 19s:
            activation.NotifyKeyboardActivity();
            activation.StepActivation(5.0f, testService, overrideHasNonEmptyDraft: false, overrideRequestInFlight: false);
            Assert.AreEqual(LaptopActivationState.Active, activation.State,
                "Must wait for full 8s keyboard inactivity after typing reset (only 5s elapsed).");

            // 2. Non-empty draft blocks shutdown indefinitely even well past 20s + 8s
            chat.DraftInput = "todavia escribo";
            activation.StepActivation(30.0f, testService);
            Assert.AreEqual(LaptopActivationState.Active, activation.State, "Non-empty draft must block shutdown.");
            Assert.AreEqual(0f, activation.InactivityElapsedSeconds, 1e-4f);

            // Clear draft, but keep a backend request in flight -> still blocked
            chat.DraftInput = string.Empty;
            activation.StepActivation(30.0f, testService, overrideHasNonEmptyDraft: false, overrideRequestInFlight: true);
            Assert.AreEqual(LaptopActivationState.Active, activation.State, "In-flight request must block shutdown.");

            // 3. Subsequent Camila reply grants additional 8s reading window
            activation.NotifyAssistantReplyDisplayed();
            Assert.GreaterOrEqual(activation.AdditionalReadingRemainingSeconds, 7.99f);
            activation.StepActivation(7.5f, testService, overrideHasNonEmptyDraft: false, overrideRequestInFlight: false);
            Assert.AreEqual(LaptopActivationState.Active, activation.State, "Must preserve 8s additional reply reading window.");

            // 4. Manual close while armed continues countdown while showing IdleDesktop
            chat.CloseChat();
            Assert.AreEqual(LaptopScreenPresentationState.IdleDesktop, activation.ScreenState);
            Assert.IsTrue(activation.TaskbarOverlayRenderer.enabled);

            // Reopen to confirm final depletion closes terminal & fires OnLaptopBatteryDepleted
            Assert.IsTrue(chat.OpenChat(true, testService));
            int depletedCount = 0;
            activation.OnLaptopBatteryDepleted += () => depletedCount++;

            // Finish additional 0.5s + full 8s inactivity -> ShuttingDown
            activation.StepActivation(9.0f, testService, overrideHasNonEmptyDraft: false, overrideRequestInFlight: false);
            Assert.AreEqual(LaptopActivationState.ShuttingDown, activation.State);
            Assert.AreEqual(LaptopScreenPresentationState.PoweringDown, activation.ScreenState);
            Assert.IsTrue(chat.CanInteract, "Interactable until final depleted frame.");

            // Complete ~0.8s fade -> Depleted
            activation.StepActivation(1.0f, testService);
            Assert.AreEqual(LaptopActivationState.Depleted, activation.State);
            Assert.AreEqual(LaptopScreenPresentationState.Off, activation.ScreenState);
            Assert.AreEqual(1, depletedCount);
            Assert.IsFalse(chat.IsChatOpen, "Terminal must close on depletion.");
            Assert.IsFalse(chat.CanInteract);
            Assert.IsTrue(testService.HasRemanenciaLaptopBatteryDepleted());
        }

        [Test]
        public void TerminalUI_LeftTopAlignment_NonOverlappingRects_AndBoundsClamping()
        {
            RemanenciaLaptopChatController.ConfigureInputAndPlaceholderStyles(
                new GUIStyle { alignment = TextAnchor.MiddleCenter },
                new GUIStyle { alignment = TextAnchor.LowerRight },
                13,
                null,
                null,
                out GUIStyle inputStyle,
                out GUIStyle placeholderStyle);

            Assert.AreEqual(TextAnchor.UpperLeft, inputStyle.alignment, "Input text and caret MUST align UpperLeft.");
            Assert.AreEqual(TextAnchor.UpperLeft, placeholderStyle.alignment, "Placeholder MUST align UpperLeft.");
            Assert.AreEqual(inputStyle.padding.left, placeholderStyle.padding.left);
            Assert.AreEqual(inputStyle.padding.top, placeholderStyle.padding.top);
            Assert.AreEqual(inputStyle.fontSize, placeholderStyle.fontSize);
            Assert.IsTrue(inputStyle.wordWrap);

            Rect[] testPanels =
            {
                new Rect(120f, 90f, 760f, 475f),   // 16:10 standard desktop overlay
                new Rect(20f, 20f, 1200f, 675f),   // 16:9 large
                new Rect(12f, 12f, 440f, 275f)     // Compact window
            };

            foreach (Rect panel in testPanels)
            {
                LaptopTerminalLayoutRects layout = RemanenciaLaptopChatController.ComputeTerminalLayout(panel);

                Assert.GreaterOrEqual(layout.SidebarRect.x, panel.x);
                Assert.GreaterOrEqual(layout.SidebarRect.y, panel.y);
                Assert.Less(layout.SidebarRect.xMax, layout.DividerRect.x);
                Assert.Less(layout.DividerRect.xMax, layout.MainRect.x);
                Assert.LessOrEqual(layout.MainRect.xMax, panel.xMax);
                Assert.LessOrEqual(layout.SidebarRect.yMax, layout.TaskbarRect.y);
                Assert.LessOrEqual(layout.MainRect.yMax, layout.TaskbarRect.y);

                Assert.GreaterOrEqual(layout.HeaderRect.x, layout.MainRect.x);
                Assert.GreaterOrEqual(layout.HeaderRect.y, layout.MainRect.y);
                Assert.LessOrEqual(layout.HeaderRect.xMax, layout.MainRect.xMax);

                Assert.GreaterOrEqual(layout.MessagesRect.y, layout.HeaderRect.yMax, "Header and Messages must not overlap.");
                Assert.GreaterOrEqual(layout.ComposerRect.y, layout.MessagesRect.yMax, "Messages and Composer must not overlap.");
                Assert.LessOrEqual(layout.ComposerRect.yMax, layout.MainRect.yMax);
                Assert.GreaterOrEqual(layout.TaskbarRect.y, layout.ComposerRect.yMax, "Composer and Taskbar must not overlap.");

                Assert.AreEqual(panel.x, layout.TaskbarRect.x, 0.01f);
                Assert.AreEqual(panel.width, layout.TaskbarRect.width, 0.01f);
                Assert.AreEqual(panel.yMax, layout.TaskbarRect.yMax, 0.01f);
                Assert.Less(layout.InputRect.xMax, layout.SendButtonRect.x, "Input field and Send button must not overlap.");
                Assert.GreaterOrEqual(layout.InputRect.width, layout.ComposerRect.width * 0.70f,
                    "Input field must reclaim majority of composer width.");
            }
        }

        [Test]
        public void TerminalUI_0746A_HistorySidebar_Restored_LocalizedEmptyState_AndIsolation_Tests()
        {
            Assert.AreEqual("Historial", RemanenciaLaptopChatController.GetSidebarHeaderText(true));
            Assert.AreEqual("History", RemanenciaLaptopChatController.GetSidebarHeaderText(false));
            Assert.AreEqual("Sin conversaciones anteriores", RemanenciaLaptopChatController.GetSidebarEmptyStateText(true));
            Assert.AreEqual("No previous conversations", RemanenciaLaptopChatController.GetSidebarEmptyStateText(false));

            var panel = new Rect(100f, 80f, 760f, 475f);
            LaptopTerminalLayoutRects layout = RemanenciaLaptopChatController.ComputeTerminalLayout(panel);
            float innerW = layout.MainRect.xMax - layout.SidebarRect.x;
            float sidebarRatio = layout.SidebarRect.width / innerW;
            Assert.That(sidebarRatio, Is.InRange(0.20f, 0.24f),
                "Sidebar must reserve ~20-22% of inner width while remaining visible when empty.");
            Assert.GreaterOrEqual(layout.MainRect.width, 500f);

            var (_, _, _, _, activation, chat) = CreateFullLaptopRig();
            testService.RecordRemanenciaNewspaperAttended(true);
            testService.RecordRemanenciaLaptopActivated(true);
            activation.SyncFromProgression(testService);

            Assert.IsTrue(chat.OpenChat(true, testService));
            Assert.AreEqual(0, chat.SidebarEntries.Count);

            // Submitting live/offline messages puts entries ONLY in SessionMessages, never populating SidebarEntries with fake history
            chat.SubmitPlayerMessage("Hola.", true, testService, sendToBackend: false);
            Assert.AreEqual(2, chat.SessionMessages.Count);
            Assert.AreEqual(0, chat.SidebarEntries.Count, "Active session messages must stay in main panel, not sidebar.");
        }

        [Test]
        public void BackroomsScene_HasCombinedKeyboardKeycaps_NoExtraColliders_PreservesTransformsAnd18Lights()
        {
            Scene scene = EditorSceneManager.OpenScene(PrimaryHotelEvidenceMigration.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject workstation = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            Assert.IsNotNull(workstation);
            Transform laptop = workstation.transform.Find("RealityBridge_Laptop");
            Assert.IsNotNull(laptop);

            // Laptop transform and display screen orientation preserved
            Assert.AreEqual(new Vector3(-0.12f, 0.765f, 0.03f), laptop.localPosition);
            Transform screen = laptop.Find("Laptop_LidPivot/Laptop_DisplayScreen");
            Assert.IsNotNull(screen);
            Assert.AreEqual(new Vector3(0.384f, 0.240f, 0.003f), screen.localScale);

            // Physical combined keyboard keycaps exist cleanly without extra colliders
            Transform keycaps = laptop.Find("Laptop_KeyboardKeys");
            Assert.IsNotNull(keycaps, "Laptop_KeyboardKeys combined mesh must exist.");
            Assert.IsNull(keycaps.GetComponent<Collider>(), "Keycaps must remain purely visual with no collider.");
            var mf = keycaps.GetComponent<MeshFilter>();
            var mr = keycaps.GetComponent<MeshRenderer>();
            Assert.IsNotNull(mf);
            Assert.IsNotNull(mf.sharedMesh);
            Assert.Greater(mf.sharedMesh.vertexCount, 500);
            Assert.IsNotNull(mr);
            Assert.IsNotNull(mr.sharedMaterial);

            Assert.AreEqual(18, UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        }
    }
}
