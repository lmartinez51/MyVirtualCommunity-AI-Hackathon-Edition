using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class RemanenciaLaptopConversationTests
    {
        private string tempDir;
        private PlayerProgressionService testService;
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "mvc_0742_laptop_" + Guid.NewGuid().ToString("N"));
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

        private (GameObject root, RemanenciaLaptopActivationController activation, RemanenciaLaptopChatController chat) CreateLaptopRig(bool activateImmediately)
        {
            var workstation = new GameObject("TestLaptopWorkstation");
            workstation.transform.position = Vector3.zero;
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

            var activation = workstation.AddComponent<RemanenciaLaptopActivationController>();
            activation.TargetScreenRenderer = screenMr;
            activation.ActivationDelaySeconds = 1.0f;
            activation.BootVisualDurationSeconds = 0.5f;

            var chat = workstation.AddComponent<RemanenciaLaptopChatController>();
            chat.ActivationController = activation;
            chat.DisplayScreenRenderer = screenMr;

            if (activateImmediately)
            {
                testService.RecordRemanenciaNewspaperAttended(true);
                testService.RecordRemanenciaLaptopActivated(true);
                activation.SyncFromProgression(testService);
            }

            return (workstation, activation, chat);
        }

        // -----------------------------------------------------------------
        // Mandatory Publication Date Addendum Verifier Tests (1..11)
        // -----------------------------------------------------------------

        [Test]
        public void Verifier_01_IsolatedKeywords_AreInsufficient()
        {
            Assert.IsFalse(RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage("Hotel de las Palomas").IsThresholdMet);
            Assert.IsFalse(RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage("PRONAF").IsThresholdMet);
            Assert.IsFalse(RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage("Cobalto-60").IsThresholdMet);
            Assert.IsFalse(RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage("rumor").IsThresholdMet);
            Assert.IsFalse(RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage("2024").IsThresholdMet);
            Assert.IsFalse(RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage("noviembre").IsThresholdMet);
        }

        [Test]
        public void Verifier_02_F1AndF3WithoutDate_IsInsufficient()
        {
            var res = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "El artículo habla del Hotel de las Palomas en la zona PRONAF y dice que lo del cobalto 60 es solo una leyenda urbana sin pruebas.");
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF1HotelPronaf));
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF3CobaltRumor));
            Assert.IsFalse(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactFDatePublication));
            Assert.IsFalse(res.IsThresholdMet);
            Assert.AreEqual("information_insufficient", res.VerificationState);
        }

        [Test]
        public void Verifier_03_FDateAlone_IsInsufficient()
        {
            var res = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage("Se publicó el 10 de noviembre de 2024.");
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactFDatePublication));
            Assert.IsFalse(res.IsThresholdMet);
            Assert.AreEqual("information_insufficient", res.VerificationState);
        }

        [Test]
        public void Verifier_04_F1AndFDateWithoutF3_IsInsufficient()
        {
            var res = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "El Hotel de las Palomas en PRONAF apareció publicado el 10 de noviembre de 2024.");
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF1HotelPronaf));
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactFDatePublication));
            Assert.IsFalse(res.IsThresholdMet);
        }

        [Test]
        public void Verifier_05_F3AndFDateWithoutF1_IsInsufficient()
        {
            var res = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "Un artículo del 10 de noviembre de 2024 dice que el cobalto-60 era un rumor no confirmado.");
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF3CobaltRumor));
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactFDatePublication));
            Assert.IsFalse(res.IsThresholdMet);
        }

        [Test]
        public void Verifier_06_F1_F3_And_FDate_MeetsThreshold()
        {
            var res = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "La nota del 10 de noviembre de 2024 explica que el Hotel de las Palomas en la zona PRONAF tiene un rumor no confirmado de cobalto-60.");
            Assert.IsTrue(res.IsThresholdMet);
            Assert.AreEqual("information_sufficient", res.VerificationState);
        }

        [Test]
        public void Verifier_07_SpanishSlashDate_10_11_2024_AcceptedAsNov102024()
        {
            var res = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "El reporte del 10/11/2024 trata sobre el Hotel de las Palomas en PRONAF y aclara que el cobalto 60 es una leyenda sin pruebas.");
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactFDatePublication));
            Assert.IsTrue(res.IsThresholdMet);
        }

        [Test]
        public void Verifier_08_BilingualParaphrases_SpanishAndEnglish_Match()
        {
            var resEs = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "Decía una nota del 10 noviembre 2024 sobre el hotel de las palomas allá por pronaf, que la fama del cobalto-60 nunca se confirmó.");
            Assert.IsTrue(resEs.IsThresholdMet);

            var resEn = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "An article published November 10, 2024 says the Hotel de las Palomas in the PRONAF area has an unconfirmed urban legend about cobalt-60.");
            Assert.IsTrue(resEn.IsThresholdMet);

            var resEnAlt = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "From 10 November 2024 (2024-11-10): Hotel de las Palomas near PRONAF, where the cobalt 60 story has no official evidence.");
            Assert.IsTrue(resEnAlt.IsThresholdMet);
        }

        [Test]
        public void Verifier_09_WrongAmbiguousOrIncompleteDates_AreRejected()
        {
            string[] badDates =
            {
                "October 11, 2024",
                "11 de octubre de 2024",
                "11/10/2024",
                "10/11/2024 en octubre",
                "10 de noviembre",
                "noviembre de 2024",
                "2024",
                "10 de noviembre de 2023"
            };

            for (int i = 0; i < badDates.Length; i++)
            {
                var res = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                    $"Hotel de las Palomas PRONAF cobalt-60 unconfirmed rumor ({badDates[i]})");
                Assert.IsFalse(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactFDatePublication),
                    $"Date expression '{badDates[i]}' must NOT match F_DATE.");
                Assert.IsFalse(res.IsThresholdMet);
            }
        }

        [Test]
        public void Verifier_10_OptionalFactsAndMetadata_SupportedWithoutBecomingMandatory()
        {
            var res = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "Por Blaire Michel el 2024-11-10 a las 13:17: el Hotel de las Palomas en PRONAF quedó abandonado en los años 90; mencionan el camión hospitalario de 1983 y dicen que se vendió en 2024, aunque el cobalto 60 es solo un mito sin pruebas.");
            Assert.IsTrue(res.IsThresholdMet);
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF2Abandoned90s));
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF4Incident1983));
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF5Sold2024));
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactOptionalTime));
            Assert.IsTrue(res.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactOptionalAuthor));
        }

        [Test]
        public void Verifier_11_MultiTurnAccumulation_And_NeverEvaluatesAssistantMessages()
        {
            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            Assert.IsTrue(chat.OpenChat(false, testService));

            // Turn 1: F1 only -> insufficient
            var t1 = chat.SubmitPlayerMessage(
                "It is about the Hotel de las Palomas near the PRONAF area.",
                isEs: false,
                progression: testService,
                sendToBackend: false);
            Assert.IsNotNull(t1);
            Assert.IsFalse(t1.IsThresholdMet);
            Assert.IsFalse(testService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));

            // Turn 2: F3 only -> still insufficient (F_DATE missing)
            var t2 = chat.SubmitPlayerMessage(
                "They say cobalt-60 was there, though it is an unconfirmed urban legend.",
                isEs: false,
                progression: testService,
                sendToBackend: false);
            Assert.IsNotNull(t2);
            Assert.IsFalse(t2.IsThresholdMet);
            Assert.IsFalse(testService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));

            // Assistant messages added by fallback never unlock F_DATE even if checked explicitly
            var verifiedSoFar = testService.GetRemanenciaLaptopVerifiedFacts();
            CollectionAssert.IsSubsetOf(
                new[] { RemanenciaLaptopArticleVerifier.FactF1HotelPronaf, RemanenciaLaptopArticleVerifier.FactF3CobaltRumor },
                verifiedSoFar);
            Assert.IsFalse(verifiedSoFar.Contains(RemanenciaLaptopArticleVerifier.FactFDatePublication));

            // Turn 3: F_DATE -> F1 + F3 + F_DATE complete!
            var t3 = chat.SubmitPlayerMessage(
                "The report was published on November 10, 2024.",
                isEs: false,
                progression: testService,
                sendToBackend: false);
            Assert.IsNotNull(t3);
            Assert.IsTrue(t3.IsThresholdMet);
            Assert.IsTrue(testService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
            Assert.AreEqual(1, testService.CurrentData.permanent.discoveredEvidenceIds.Count);
        }

        // -----------------------------------------------------------------
        // Unity Interaction, Offline Fallback, Privacy & Persistence Tests
        // -----------------------------------------------------------------

        [Test]
        public void Chat_LockedUntilActivated_AndFocusPoseCloseReopenClean()
        {
            var (_, activation, chat) = CreateLaptopRig(activateImmediately: false);
            Assert.IsFalse(chat.CanInteract, "Chat must remain unavailable before laptop activation.");
            Assert.IsFalse(chat.OpenChat(false, testService));

            // Activate laptop
            testService.RecordRemanenciaNewspaperAttended(true);
            testService.RecordRemanenciaLaptopActivated(true);
            activation.SyncFromProgression(testService);
            Assert.IsTrue(chat.CanInteract);

            Assert.IsTrue(chat.OpenChat(true, testService));
            Assert.IsTrue(chat.IsChatOpen);
            Assert.AreEqual(0, chat.SessionMessages.Count,
                "07.42A: Opening a brand-new conversation must display zero messages until the player sends one.");
            Assert.IsFalse(chat.IsRequestInFlight,
                "07.42A: Opening the laptop chat must not trigger an automatic backend request.");
            Assert.IsFalse(chat.IsOfflineFallbackActive,
                "07.42A: Opening the laptop chat offline must not emit an unsolicited fallback message.");
            Assert.IsTrue(testService.HasStartedRemanenciaLaptopConversation());

            // Focused camera pose sits cleanly in front of 17.8-inch display
            chat.GetFocusedCameraPose(out Vector3 camPos, out Quaternion camRot);
            Vector3 screenCenter = chat.GetScreenWorldCenter();
            Assert.That(Vector3.Distance(camPos, screenCenter), Is.InRange(0.30f, 0.70f));
            Assert.Greater(Vector3.Dot(camRot * Vector3.forward, (screenCenter - camPos).normalized), 0.99f);

            // Closing and reopening before any player message must still be completely empty
            chat.CloseChat();
            Assert.IsFalse(chat.IsChatOpen);
            Assert.IsTrue(chat.OpenChat(true, testService));
            Assert.IsTrue(chat.IsChatOpen);
            Assert.AreEqual(0, chat.SessionMessages.Count,
                "07.42A: Reopening an uninitiated session must remain empty.");
        }

        [Test]
        public void FirstPlayerMessage_InitiatesConversation_PreservesHistoryAcrossReopen_AndNewSessionKeepsFactsIntact()
        {
            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            Assert.IsTrue(chat.OpenChat(true, testService));
            Assert.AreEqual(0, chat.SessionMessages.Count);

            // Player initiates with a simple greeting (offline fallback path verified with zero endpoint call)
            var rGreeting = chat.SubmitPlayerMessage("Hola.", isEs: true, progression: testService, sendToBackend: false);
            Assert.IsNotNull(rGreeting);
            Assert.IsFalse(rGreeting.IsThresholdMet);
            Assert.AreEqual(2, chat.SessionMessages.Count);
            Assert.AreEqual("player", chat.SessionMessages[0].Speaker,
                "07.42A: First message in conversation must belong to the player.");
            Assert.AreEqual("Hola.", chat.SessionMessages[0].Text);
            Assert.AreEqual("assistant", chat.SessionMessages[1].Speaker);

            string replyLower = chat.SessionMessages[1].Text.ToLowerInvariant();
            string[] forbiddenOnGreeting =
            {
                "periódico", "periodico", "qr", "palomas", "cobalto",
                "terminal", "laptop", "hotel", "juego", "game",
                "afuera", "outside", "misión", "pista", "salida"
            };
            for (int i = 0; i < forbiddenOnGreeting.Length; i++)
            {
                Assert.IsFalse(replyLower.Contains(forbiddenOnGreeting[i]),
                    $"07.42B greeting must not mention '{forbiddenOnGreeting[i]}'.");
            }

            // Mentioning a Hotel must never make the AI claim physical presence there
            chat.SubmitPlayerMessage("Estoy dentro de un Hotel extraño.", isEs: true, progression: testService, sendToBackend: false);
            string hotelReply = chat.SessionMessages[chat.SessionMessages.Count - 1].Text.ToLowerInvariant();
            Assert.IsFalse(hotelReply.Contains("estoy en el hotel"));
            Assert.IsFalse(hotelReply.Contains("esta terminal"));

            // Closing and reopening same active session preserves existing turns without injecting any greeting
            chat.CloseChat();
            Assert.IsTrue(chat.OpenChat(true, testService));
            Assert.AreEqual(4, chat.SessionMessages.Count);
            Assert.AreEqual("Hola.", chat.SessionMessages[0].Text);

            // Record partial fact, then start a genuinely new conversation -> empty UI, verified fact intact
            chat.SubmitPlayerMessage("El artículo atribuye el Hotel de las Palomas a PRONAF aunque en realidad no esté ahí.", isEs: true, progression: testService, sendToBackend: false);
            CollectionAssert.Contains(testService.GetRemanenciaLaptopVerifiedFacts(), RemanenciaLaptopArticleVerifier.FactF1HotelPronaf);
            Assert.IsFalse(testService.HasUnlockedRemanenciaLaptopLegMemory(),
                "07.42B: Partial facts alone must never unlock the missing-leg memory fragment.");

            chat.StartNewConversation();
            Assert.IsTrue(chat.OpenChat(true, testService));
            Assert.AreEqual(0, chat.SessionMessages.Count,
                "07.42A: A genuinely new conversation must begin completely empty.");
            CollectionAssert.Contains(testService.GetRemanenciaLaptopVerifiedFacts(), RemanenciaLaptopArticleVerifier.FactF1HotelPronaf,
                "Starting a new conversation must preserve previously verified article facts.");
        }

        [Test]
        public void MemoryFragment_LockedBeforeThreshold_DisclosedStrictlyOnce_AndPersistsCleanly()
        {
            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            Assert.IsFalse(testService.HasUnlockedRemanenciaLaptopLegMemory());
            Assert.IsFalse(testService.HasDisclosedRemanenciaLaptopLegMemory());
            Assert.IsFalse(testService.UnlockRemanenciaLaptopLegMemory(autoSave: false),
                "Memory fragment unlock must refuse calls before F1 && F3 && F_DATE threshold.");

            Assert.IsTrue(chat.OpenChat(true, testService));
            // Partial turn 1 (F1 + F3, no F_DATE) -> fragment still locked
            chat.SubmitPlayerMessage(
                "El artículo sitúa el Hotel de las Palomas en PRONAF y dice que lo del Cobalto-60 es un rumor sin pruebas.",
                isEs: true,
                progression: testService,
                sendToBackend: false);
            Assert.IsFalse(testService.HasUnlockedRemanenciaLaptopLegMemory());

            // Threshold completed (F_DATE) -> unlocks evidence & delivers missing-leg memory fragment once
            chat.SubmitPlayerMessage(
                "Fue publicado el 10 de noviembre de 2024.",
                isEs: true,
                progression: testService,
                sendToBackend: false);
            Assert.IsTrue(testService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
            Assert.IsTrue(testService.HasUnlockedRemanenciaLaptopLegMemory());
            Assert.IsTrue(testService.HasDisclosedRemanenciaLaptopLegMemory());
            Assert.IsFalse(testService.HasPendingRemanenciaLaptopLegMemory());

            string fragmentReply = chat.SessionMessages[chat.SessionMessages.Count - 1].Text.ToLowerInvariant();
            Assert.IsTrue(fragmentReply.Contains("perdido una pierna") || fragmentReply.Contains("lost a leg"));
            Assert.IsFalse(fragmentReply.Contains("el riman"));
            Assert.IsFalse(fragmentReply.Contains("misión"));
            Assert.IsFalse(fragmentReply.Contains("recompensa"));
            Assert.IsFalse(fragmentReply.Contains("salida"));
            Assert.IsFalse(fragmentReply.Contains("esqueleto"));

            // Reload from disk -> unlock & disclosed flags persist; reopening and chatting again never repeats the fragment
            var reloaded = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            Assert.IsTrue(reloaded.HasUnlockedRemanenciaLaptopLegMemory());
            Assert.IsTrue(reloaded.HasDisclosedRemanenciaLaptopLegMemory());
            Assert.IsFalse(reloaded.HasPendingRemanenciaLaptopLegMemory());

            var (_, _, chatReloaded) = CreateLaptopRig(activateImmediately: true);
            Assert.IsTrue(chatReloaded.OpenChat(true, reloaded));
            chatReloaded.SubmitPlayerMessage("Hola de nuevo.", isEs: true, progression: reloaded, sendToBackend: false);
            string followUpLower = chatReloaded.SessionMessages[chatReloaded.SessionMessages.Count - 1].Text.ToLowerInvariant();
            Assert.IsFalse(followUpLower.Contains("perdido una pierna"),
                "07.42B: Missing-leg memory fragment must NEVER repeat after disclosure.");
        }

        [Test]
        public void LeftSidebar_IsInitiallyEmptyLocalized_RestrainedWidth_AndPreservesMainConversation()
        {
            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            Assert.AreEqual("Historial", RemanenciaLaptopChatController.GetSidebarHeaderText(true));
            Assert.AreEqual("History", RemanenciaLaptopChatController.GetSidebarHeaderText(false));
            Assert.AreEqual(0, chat.SidebarEntries.Count, "07.42B: History sidebar must start intentionally empty.");

            var panelInner = new Rect(100f, 80f, 640f, 400f);
            RemanenciaLaptopChatController.ComputeSidebarAndMainRects(
                panelInner,
                out Rect sidebarRect,
                out Rect dividerRect,
                out Rect mainRect);

            float widthFraction = sidebarRect.width / panelInner.width;
            Assert.That(widthFraction, Is.InRange(0.20f, 0.25f));
            Assert.Less(sidebarRect.xMax, dividerRect.x);
            Assert.Less(dividerRect.xMax, mainRect.x);
            Assert.GreaterOrEqual(mainRect.width, 460f);
        }

        [Test]
        public void OfflineFallback_NeverAutoCompletesEvidence_AndPartialFactsPersistWithoutRawTranscript()
        {
            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            Assert.IsTrue(chat.OpenChat(false, testService));

            // Send only F1 in offline mode
            var r1 = chat.SubmitPlayerMessage(
                "Secret sentinel phrase: Hotel de las Palomas in PRONAF.",
                isEs: false,
                progression: testService,
                sendToBackend: false);
            Assert.IsNotNull(r1);
            Assert.IsFalse(r1.IsThresholdMet);
            Assert.IsTrue(chat.IsOfflineFallbackActive);
            Assert.IsFalse(testService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05),
                "Offline fallback must NEVER auto-complete newspaper evidence.");

            // Reload progression from disk and verify schema-v1 persistence + zero raw chat text leakage
            string saveFile = Directory.GetFiles(tempDir, "*.json", SearchOption.AllDirectories)[0];
            string rawJson = File.ReadAllText(saveFile);
            Assert.IsFalse(rawJson.Contains("Secret sentinel phrase"),
                "Raw player chat transcript must NEVER be written into persistent save files.");
            Assert.IsTrue(rawJson.Contains(ProgressionIds.FlagRemanenciaLaptopVerifiedFacts));

            var reloaded = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            CollectionAssert.Contains(reloaded.GetRemanenciaLaptopVerifiedFacts(), RemanenciaLaptopArticleVerifier.FactF1HotelPronaf);
            Assert.IsTrue(reloaded.HasStartedRemanenciaLaptopConversation());
            Assert.IsFalse(reloaded.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));

            // Complete remaining facts (F3 + F_DATE) after reload -> records evidence strictly once
            var (_, _, chatAfterReload) = CreateLaptopRig(activateImmediately: true);
            var r2 = chatAfterReload.SubmitPlayerMessage(
                "From 10/11/2024: cobalt-60 is described as an unconfirmed rumor without proof.",
                isEs: false,
                progression: reloaded,
                sendToBackend: false);
            Assert.IsTrue(r2.IsThresholdMet);
            Assert.IsTrue(reloaded.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
            Assert.AreEqual(1, reloaded.CurrentData.permanent.discoveredEvidenceIds.Count);
        }

        [Test]
        public void BackroomsScene_Has0742ChatControllerWiring_0741ADimensions_And18Lights()
        {
            Scene scene = EditorSceneManager.OpenScene(PrimaryHotelEvidenceMigration.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject workstation = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            Assert.IsNotNull(workstation);

            var activation = workstation.GetComponent<RemanenciaLaptopActivationController>();
            var chat = workstation.GetComponent<RemanenciaLaptopChatController>();
            Assert.IsNotNull(activation);
            Assert.IsNotNull(chat);
            Assert.AreSame(activation, chat.ActivationController);
            Assert.IsNotNull(chat.DisplayScreenRenderer);
            Assert.AreEqual("Laptop_DisplayScreen", chat.DisplayScreenRenderer.name);

            // Preserve 07.41A 17.8-inch display scale
            Vector3 screenScale = chat.DisplayScreenRenderer.transform.localScale;
            Assert.AreEqual(0.384f, screenScale.x, 0.005f);
            Assert.AreEqual(0.240f, screenScale.y, 0.005f);

            // Ensure snug raycast trigger collider exists on RealityBridge_Laptop
            Transform laptopRoot = workstation.transform.Find("RealityBridge_Laptop");
            Assert.IsNotNull(laptopRoot);
            var col = laptopRoot.GetComponent<BoxCollider>();
            Assert.IsNotNull(col);
            Assert.IsTrue(col.isTrigger);

            // Preserve 07.39 disabled optical prototype & exact 18 lights
            var opticalSeq = workstation.GetComponent<RemanenciaOpticalRevealSequence>();
            Assert.IsNotNull(opticalSeq);
            Assert.IsFalse(opticalSeq.enabled);
            Assert.AreEqual(18, UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        }

        [Test]
        public void HotelWorld_SuppressesSurfaceHudAndAerialModes_AndRestoresOnSurface()
        {
            var playerGo = new GameObject("TestPlayer");
            createdObjects.Add(playerGo);
            var player = playerGo.AddComponent<MyVirtualCommunity.Client.World.FirstPersonPlayer>();

            // Inside Hotel world elevation (y = -50) -> surface HUD & Drone/Satellite suppressed
            playerGo.transform.position = new Vector3(0f, -50f, 0f);
            Assert.IsTrue(player.ShouldSuppressSurfaceHudAndAerialModes(),
                "Top-left street HUD and aerial modes must be suppressed inside the Hotel world.");

            player.SetAerialViewMode(MyVirtualCommunity.Client.World.FirstPersonPlayer.AerialViewMode.DroneFreeFlight);
            Assert.AreEqual(MyVirtualCommunity.Client.World.FirstPersonPlayer.AerialViewMode.GroundFirstPerson, player.CurrentAerialMode,
                "3D Drone must not activate inside the Hotel world.");

            player.SetAerialViewMode(MyVirtualCommunity.Client.World.FirstPersonPlayer.AerialViewMode.SatelliteTopDown);
            Assert.AreEqual(MyVirtualCommunity.Client.World.FirstPersonPlayer.AerialViewMode.GroundFirstPerson, player.CurrentAerialMode,
                "Satellite View must not activate inside the Hotel world.");

            // Returning to surface street elevation (y = 0.9) restores normal eligibility
            playerGo.transform.position = new Vector3(0f, 0.9f, 0f);
            Assert.IsFalse(player.ShouldSuppressSurfaceHudAndAerialModes(),
                "Returning to the Juárez street surface must restore street HUD and Drone/Satellite availability.");
        }

        [Test]
        public void CamilaIdentity_DisplayNameLocalized_NameQuestionAnswered_AndNoGameOrEmergencyLeaks()
        {
            Assert.AreEqual("Camila AI", RemanenciaLaptopChatController.GetAssistantDisplayName(isEs: false));
            Assert.AreEqual("Camila IA", RemanenciaLaptopChatController.GetAssistantDisplayName(isEs: true));

            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            Assert.IsTrue(chat.OpenChat(true, testService));

            // Name question -> concise natural Camila answer
            chat.SubmitPlayerMessage("¿Cómo te llamas?", isEs: true, progression: testService, sendToBackend: false);
            Assert.AreEqual("Me llamo Camila.", chat.SessionMessages[chat.SessionMessages.Count - 1].Text);

            chat.SubmitPlayerMessage("What is your name?", isEs: false, progression: testService, sendToBackend: false);
            Assert.AreEqual("My name is Camila.", chat.SessionMessages[chat.SessionMessages.Count - 1].Text);

            // Abandoned hotel & sealed entrance -> empathetic conversation with zero gameplay/emergency/terminal leaks
            chat.SubmitPlayerMessage(
                "Estoy dentro de un hotel abandonado y la puerta por donde entré está sellada.",
                isEs: true,
                progression: testService,
                sendToBackend: false);
            string doorReply = chat.SessionMessages[chat.SessionMessages.Count - 1].Text.ToLowerInvariant();
            string[] forbidden =
            {
                "911", "emergencia", "ubicación", "pausa", "mapa", "controles",
                "videojuego", "juego", "terminal", "laptop", "periódico", "qr",
                "pasillo", "alrededor", "cerca de ti", "dentro de tu historia", "narración"
            };
            for (int i = 0; i < forbidden.Length; i++)
            {
                Assert.IsFalse(doorReply.Contains(forbidden[i]),
                    $"Camila reply must never leak '{forbidden[i]}'.");
            }
        }

        [Test]
        public void TranscriptLogger_WritesJsonlWithAccents_PreservesPrivacy_AndHandlesErrorsGracefully()
        {
            string logDir = Path.Combine(tempDir, "Remanencia", "CamilaLogs");
            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            chat.TranscriptLogger = new CamilaConversationTranscriptLogger(logDir);
            chat.EnableLocalConversationLogging = true;

            // Unsent draft input must never be logged
            chat.DraftInput = "Unsent draft text that should never be logged";
            Assert.IsTrue(chat.OpenChat(true, testService));
            chat.TranscriptLogger.FlushPendingForTesting();
            Assert.IsFalse(Directory.Exists(logDir) && Directory.GetFiles(logDir, "*.jsonl").Length > 0,
                "Opening chat or typing unsent draft input must not create or write transcript files.");

            // Submit Spanish message with accents + Unicode -> logged in chronological order
            chat.SubmitPlayerMessage("¡Hola! ¿Cómo estás? Encontré una señal.", isEs: true, progression: testService, sendToBackend: false);
            chat.TranscriptLogger.FlushPendingForTesting();

            string[] files = Directory.GetFiles(logDir, "*.jsonl");
            Assert.AreEqual(1, files.Length);
            string firstLogFile = files[0];
            string[] lines = File.ReadAllLines(firstLogFile);
            Assert.AreEqual(2, lines.Length);

            var rPlayer = JsonUtility.FromJson<CamilaTranscriptRecord>(lines[0]);
            var rCamila = JsonUtility.FromJson<CamilaTranscriptRecord>(lines[1]);
            Assert.AreEqual("player", rPlayer.speaker);
            Assert.AreEqual("¡Hola! ¿Cómo estás? Encontré una señal.", rPlayer.text);
            Assert.AreEqual("es", rPlayer.language);
            Assert.AreEqual(1, rPlayer.turnNumber);
            Assert.AreEqual("camila", rCamila.speaker);
            Assert.AreEqual("local_fallback", rCamila.source);
            Assert.AreEqual(1, rCamila.turnNumber);

            // Closing and reopening retained session appends without overwriting
            chat.CloseChat();
            Assert.IsTrue(chat.OpenChat(true, testService));
            chat.SubmitPlayerMessage("¿Cómo te llamas?", isEs: true, progression: testService, sendToBackend: false);
            chat.TranscriptLogger.FlushPendingForTesting();
            Assert.AreEqual(4, File.ReadAllLines(firstLogFile).Length);

            // Privacy: no prompts, recollections, verifier facts, or progression flags in JSONL
            string fullLogText = File.ReadAllText(firstLogFile);
            Assert.IsFalse(fullLogText.Contains("CAMILA_DEVELOPER_PROMPT"));
            Assert.IsFalse(fullLogText.Contains("PRIVATE RECOLLECTION"));
            Assert.IsFalse(fullLogText.Contains("remanencia_laptop_verified_facts"));
            Assert.IsFalse(fullLogText.Contains("Unsent draft text"));

            // Starting a genuinely new conversation creates a separate JSONL file
            chat.StartNewConversation();
            Assert.IsTrue(chat.OpenChat(false, testService));
            chat.SubmitPlayerMessage("Hello!", isEs: false, progression: testService, sendToBackend: false);
            chat.TranscriptLogger.FlushPendingForTesting();
            Assert.AreEqual(2, Directory.GetFiles(logDir, "*.jsonl").Length);

            // Disabled logging creates zero files
            string disabledDir = Path.Combine(tempDir, "DisabledLogs");
            var (_, _, chatDisabled) = CreateLaptopRig(activateImmediately: true);
            chatDisabled.TranscriptLogger = new CamilaConversationTranscriptLogger(disabledDir);
            chatDisabled.EnableLocalConversationLogging = false;
            Assert.IsTrue(chatDisabled.OpenChat(true, testService));
            chatDisabled.SubmitPlayerMessage("Hola.", isEs: true, progression: testService, sendToBackend: false);
            chatDisabled.TranscriptLogger.FlushPendingForTesting();
            Assert.IsFalse(Directory.Exists(disabledDir));

            // Invalid/unwritable path never interrupts chat
            string invalidPath = tempDir + "\\bad\0path";
            var (_, _, chatErr) = CreateLaptopRig(activateImmediately: true);
            chatErr.TranscriptLogger = new CamilaConversationTranscriptLogger(invalidPath);
            chatErr.EnableLocalConversationLogging = true;
            Assert.IsTrue(chatErr.OpenChat(true, testService));
            chatErr.SubmitPlayerMessage("Hola.", isEs: true, progression: testService, sendToBackend: false);
            Assert.AreEqual(2, chatErr.SessionMessages.Count);
        }

        [Test]
        public void Verifier_Accumulates_F1_And_F3_Across_Multiple_Turns_And_Preserves_Legacy_Saves()
        {
            // 1. Multi-turn F1: hotel reference in turn 1, PRONAF attribution in turn 2
            var r1 = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "El artículo habla del Hotel de las Palomas.");
            Assert.IsTrue(r1.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF1HotelReference));
            Assert.IsFalse(r1.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF1HotelPronaf));

            var r2 = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "Dice que está ubicado en la zona PRONAF.",
                r1.AccumulatedFacts);
            Assert.IsTrue(r2.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF1PronafAttribution));
            Assert.IsTrue(r2.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF1HotelPronaf));
            Assert.IsFalse(r2.IsThresholdMet);

            // False-positive guard: bare PRONAF without hotel/article context does not satisfy F1_PRONAF_ATTRIBUTION
            var rBarePronaf = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "Fui a caminar por la zona PRONAF ayer.");
            Assert.IsFalse(rBarePronaf.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF1PronafAttribution));

            // 2. Multi-turn F3: cobalt reference in turn 1, unconfirmed framing ("es una leyenda") in turn 2
            var r3 = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "Mencionan cobalto-60 en la zona.",
                r2.AccumulatedFacts);
            Assert.IsTrue(r3.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF3CobaltReference));
            Assert.IsFalse(r3.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF3CobaltRumor));

            var r4 = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "Pero es una leyenda.",
                r3.AccumulatedFacts);
            Assert.IsTrue(r4.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF3UnconfirmedFraming));
            Assert.IsTrue(r4.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF3CobaltRumor));

            // False-positive guard: "fama" alone is rejected, and unrelated legend without cobalt context is rejected
            var rFama = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "Tiene mucha fama en la ciudad.");
            Assert.IsFalse(rFama.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF3UnconfirmedFraming));

            var rUnrelatedLegend = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "Es una leyenda muy vieja del barrio.");
            Assert.IsFalse(rUnrelatedLegend.AccumulatedFacts.Contains(RemanenciaLaptopArticleVerifier.FactF3UnconfirmedFraming));

            // 3. Publication date completes threshold
            var r5 = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "La fecha es 2024-11-10.",
                r4.AccumulatedFacts);
            Assert.IsTrue(r5.IsThresholdMet);
            Assert.AreEqual("information_sufficient", r5.VerificationState);

            // 4. Legacy save compatibility: existing F1 and F3 without sub-components still count
            var rLegacy = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(
                "Publicado el 10 de noviembre de 2024.",
                new[]
                {
                    RemanenciaLaptopArticleVerifier.FactF1HotelPronaf,
                    RemanenciaLaptopArticleVerifier.FactF3CobaltRumor,
                });
            Assert.IsTrue(rLegacy.IsThresholdMet);

            // 5. Persistence across new session / restart
            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            string tempSavePath = Path.Combine(
                Path.GetTempPath(),
                $"remanencia_0742f_save_{Guid.NewGuid():N}.json");
            var svc = new PlayerProgressionService(new LocalProgressionStorage(tempSavePath));
            Assert.IsTrue(chat.OpenChat(true, svc));
            chat.SubmitPlayerMessage("El artículo habla del Hotel de las Palomas.", isEs: true, progression: svc, sendToBackend: false);
            Assert.IsTrue(svc.GetRemanenciaLaptopVerifiedFacts().Contains(RemanenciaLaptopArticleVerifier.FactF1HotelReference));
            Assert.IsFalse(svc.GetRemanenciaLaptopVerifiedFacts().Contains(RemanenciaLaptopArticleVerifier.FactF1HotelPronaf));

            // Simulate new chat session with same progression service
            chat.StartNewConversation();
            Assert.IsTrue(chat.OpenChat(true, svc));
            chat.SubmitPlayerMessage("Dice que está en PRONAF.", isEs: true, progression: svc, sendToBackend: false);
            chat.SubmitPlayerMessage("Habla de cobalto-60.", isEs: true, progression: svc, sendToBackend: false);
            chat.SubmitPlayerMessage("Pero es una leyenda.", isEs: true, progression: svc, sendToBackend: false);
            chat.SubmitPlayerMessage("Fecha 2024-11-10.", isEs: true, progression: svc, sendToBackend: false);
            var finalFacts = svc.GetRemanenciaLaptopVerifiedFacts();
            Assert.IsTrue(finalFacts.Contains(RemanenciaLaptopArticleVerifier.FactF1HotelPronaf));
            Assert.IsTrue(finalFacts.Contains(RemanenciaLaptopArticleVerifier.FactF3CobaltRumor));
            Assert.IsTrue(finalFacts.Contains(RemanenciaLaptopArticleVerifier.FactFDatePublication));

            if (File.Exists(tempSavePath)) File.Delete(tempSavePath);
        }

        [Test]
        public void ShadowSourceEvaluator_Sends_Only_Player_Messages_UpTo12_Ignores_Stale_And_Never_Unlocks_Progression()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"remanencia_shadow_logs_{Guid.NewGuid():N}");
            string tempSavePath = Path.Combine(Path.GetTempPath(), $"remanencia_shadow_save_{Guid.NewGuid():N}.json");
            var svc = new PlayerProgressionService(new LocalProgressionStorage(tempSavePath));

            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            chat.TranscriptLogger = new CamilaConversationTranscriptLogger(tempDir);
            chat.EnableLocalConversationLogging = true;

            var capturedRequests = new List<MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceRequestDto>();
            Action<
                MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceRequestDto,
                Action<MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto>,
                Action<string>> pendingStaleCallback = null;

            chat.ShadowEvaluatorOverride = (req, onSuccess, onError) =>
            {
                capturedRequests.Add(req);
                if (req.playerMessages != null && req.playerMessages.Length == 1 && req.playerMessages[0].Contains("STALE_HOLD"))
                {
                    // Hold callback to simulate late arrival after StartNewConversation()
                    pendingStaleCallback = (_, __, ___) =>
                    {
                        onSuccess(new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                        {
                            contractVersion = "1.0",
                            conversationId = req.conversationId,
                            turnId = req.turnId,
                            sourceId = req.sourceId,
                            status = "source_access_indicated",
                            newlySupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                            accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                        });
                    };
                    return;
                }

                bool hasCobaltNow = req.playerMessages != null &&
                    req.playerMessages.Any(m => m.IndexOf("Cobalto 60", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                m.IndexOf("cobalto-60", StringComparison.OrdinalIgnoreCase) >= 0);
                bool alreadySeenCobalt = capturedRequests.Any(prev =>
                    prev.conversationId == req.conversationId &&
                    prev.playerMessages != null &&
                    prev.playerMessages.Any(m => m.IndexOf("Cobalto 60", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                 m.IndexOf("cobalto-60", StringComparison.OrdinalIgnoreCase) >= 0));

                onSuccess(new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                {
                    contractVersion = "1.0",
                    conversationId = req.conversationId,
                    turnId = req.turnId,
                    sourceId = req.sourceId,
                    status = (hasCobaltNow || alreadySeenCobalt) ? "source_access_indicated" : "not_indicated",
                    evaluatorMode = "mock",
                    newlySupportedConcepts = hasCobaltNow && capturedRequests.Count(prev =>
                        prev.conversationId == req.conversationId &&
                        prev.playerMessages != null &&
                        prev.playerMessages.Any(m => m.IndexOf("Cobalto 60", StringComparison.OrdinalIgnoreCase) >= 0)) == 1
                        ? new[] { "hotel_cobalt60_rumor" }
                        : Array.Empty<string>(),
                    accumulatedSupportedConcepts = (hasCobaltNow || alreadySeenCobalt) ? new[] { "hotel_cobalt60_rumor" } : Array.Empty<string>(),
                    validatedEvidence = hasCobaltNow
                        ? new[]
                        {
                            new MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto
                            {
                                conceptId = "hotel_cobalt60_rumor",
                                evidence = new[]
                                {
                                    new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceExcerptDto
                                    {
                                        messageIndex = req.playerMessages.ToList().FindIndex(m => m.IndexOf("Cobalto 60", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("cobalto-60", StringComparison.OrdinalIgnoreCase) >= 0),
                                        quote = "Cobalto 60",
                                    },
                                },
                            },
                        }
                        : Array.Empty<MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto>(),
                });
            };

            Assert.IsTrue(chat.OpenChat(true, svc));
            // Trigger stale response from conv 1
            chat.SubmitPlayerMessage("Leí el artículo STALE_HOLD sobre cobalto-60.", isEs: true, progression: svc, sendToBackend: false);
            chat.StartNewConversation();
            pendingStaleCallback?.Invoke(null, null, null);
            Assert.IsNull(chat.LastValidatedShadowResponse);
            Assert.AreEqual("not_indicated", chat.AccumulatedShadowStatus);

            // Start fresh conversation
            Assert.IsTrue(chat.OpenChat(true, svc));
            capturedRequests.Clear();
            chat.SubmitPlayerMessage("Hola.", isEs: true, progression: svc, sendToBackend: false);
            Assert.AreEqual(1, capturedRequests.Count, "07.45: Semantic evaluation runs from first player message without lexical trigger.");
            Assert.AreEqual("not_indicated", chat.AccumulatedShadowStatus);

            // Turn 5: QR + abandoned hotel only -> not_indicated
            chat.SubmitPlayerMessage("Si, hay un periodico viejo con un codigo QR que me lleva a un sitio web de una noticia sobre un hotel abandonado.", isEs: true, progression: svc, sendToBackend: false);
            Assert.AreEqual("not_indicated", chat.AccumulatedShadowStatus);

            // Turn 6: single Cobalt-60 claim -> source_access_indicated
            chat.SubmitPlayerMessage("Si, habla de un hotel abandonado que al parecer esta contaminado por Cobalto 60.", isEs: true, progression: svc, sendToBackend: false);
            Assert.AreEqual("source_access_indicated", chat.AccumulatedShadowStatus);

            // Push >12 unrelated messages so Turn 6 drops out of the 12-player window -> monotonic preservation holds
            for (int i = 1; i <= 13; i++)
            {
                chat.SubmitPlayerMessage($"Mensaje adicional {i} sin nuevos datos del artículo.", isEs: true, progression: svc, sendToBackend: false);
            }

            Assert.AreEqual("source_access_indicated", chat.AccumulatedShadowStatus);
            Assert.IsTrue(chat.AccumulatedShadowConcepts.Contains("hotel_cobalt60_rumor"));

            var latestReq = capturedRequests[capturedRequests.Count - 1];
            Assert.LessOrEqual(latestReq.playerMessages.Length, 12);
            foreach (var m in latestReq.playerMessages)
            {
                Assert.IsFalse(m.Contains("Camila"));
            }

            // Shadow results NEVER unlock clues or write into remanencia_laptop_verified_facts without F_DATE
            Assert.AreEqual(0, svc.GetRemanenciaLaptopVerifiedFacts().Count(f => f == "hotel_cobalt60_rumor"));
            Assert.IsFalse(svc.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));

            // Evaluator failure does NOT interrupt Camila AND preserves accumulatedShadowStatus + concepts
            chat.ShadowEvaluatorOverride = (req, _, onError) => onError("503 unavailable");
            int beforeCount = chat.SessionMessages.Count;
            chat.SubmitPlayerMessage("¿Qué opinas?", isEs: true, progression: svc, sendToBackend: false);
            Assert.AreEqual(Math.Min(RemanenciaLaptopChatController.MaxTransientMessages, beforeCount + 2), chat.SessionMessages.Count);
            Assert.AreEqual("evaluator_unavailable", chat.LastShadowFailureCategory);
            Assert.AreEqual("source_access_indicated", chat.AccumulatedShadowStatus);
            Assert.IsTrue(chat.AccumulatedShadowConcepts.Contains("hotel_cobalt60_rumor"));

            // Diagnostic log contains source_evidence_shadow record AND preserved conversationStatus on failure
            chat.TranscriptLogger.FlushPendingForTesting();
            string logText = File.ReadAllText(chat.TranscriptLogger.ActiveFilePath);
            Assert.IsTrue(logText.Contains("source_evidence_shadow"));
            Assert.IsTrue(logText.Contains(RemanenciaLaptopChatController.DefaultShadowSourceId));
            Assert.IsTrue(logText.Contains("\"conversationStatus\":\"source_access_indicated\""));
            Assert.IsTrue(logText.Contains("\"evaluatorMode\":\"mock\""));

            // Starting a new conversation resets monotonic shadow state cleanly
            chat.StartNewConversation();
            Assert.AreEqual("not_indicated", chat.AccumulatedShadowStatus);
            Assert.AreEqual(0, chat.AccumulatedShadowConcepts.Count);

            // Logging can be disabled cleanly
            string disabledDir = Path.Combine(tempDir, "disabled");
            var (_, _, chatDisabled) = CreateLaptopRig(activateImmediately: true);
            chatDisabled.TranscriptLogger = new CamilaConversationTranscriptLogger(disabledDir);
            chatDisabled.EnableLocalConversationLogging = false;
            chatDisabled.ShadowEvaluatorOverride = (req, onSuccess, _) =>
            {
                onSuccess(new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                {
                    contractVersion = "1.0",
                    conversationId = req.conversationId,
                    turnId = req.turnId,
                    sourceId = req.sourceId,
                    status = "source_access_indicated",
                    evaluatorMode = "mock",
                    newlySupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                    accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                });
            };
            Assert.IsTrue(chatDisabled.OpenChat(true, svc));
            chatDisabled.SubmitPlayerMessage("El artículo menciona cobalto-60.", isEs: true, progression: svc, sendToBackend: false);
            chatDisabled.TranscriptLogger.FlushPendingForTesting();
            Assert.IsFalse(Directory.Exists(disabledDir));

            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
            if (File.Exists(tempSavePath)) File.Delete(tempSavePath);
        }

        [Test]
        public void ShadowSourceEvaluator_0743D_Validation_Consistency_OutOfOrder_And_Provenance_Tests()
        {
            var msgs = new List<string>
            {
                "Si, habla de un hotel abandonado que al parecer esta contaminado por Cobalto 60."
            };
            const string conv = "conv-0743d";
            const string turn = "turn-1";
            const string src = RemanenciaLaptopChatController.DefaultShadowSourceId;

            MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto MakeBase(string status = "source_access_indicated")
            {
                return new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                {
                    contractVersion = "1.0",
                    conversationId = conv,
                    turnId = turn,
                    sourceId = src,
                    status = status,
                    evaluatorMode = "live",
                    newlySupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                    accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                    validatedEvidence = new[]
                    {
                        new MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto
                        {
                            conceptId = "hotel_cobalt60_rumor",
                            evidence = new[]
                            {
                                new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceExcerptDto
                                {
                                    messageIndex = 0,
                                    quote = "Cobalto 60",
                                },
                            },
                        },
                    },
                };
            }

            // 1. Valid initial positive response with one allowed concept and valid player quote is accepted
            Assert.IsTrue(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(MakeBase(), conv, turn, src, msgs, hasPriorPositiveState: false));

            // 2. Positive response with null validatedEvidence is rejected on initial transition
            var nullEvidence = MakeBase();
            nullEvidence.validatedEvidence = null;
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(nullEvidence, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 3. Positive response with empty evidence array is rejected
            var emptyConceptEvidence = MakeBase();
            emptyConceptEvidence.validatedEvidence[0].evidence = Array.Empty<MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceExcerptDto>();
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(emptyConceptEvidence, conv, turn, src, msgs, hasPriorPositiveState: false));

            var emptyTopEvidence = MakeBase();
            emptyTopEvidence.validatedEvidence = Array.Empty<MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto>();
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(emptyTopEvidence, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 4. Unknown concept ID rejected
            var unknownConcept = MakeBase();
            unknownConcept.validatedEvidence[0].conceptId = "invented_concept";
            unknownConcept.newlySupportedConcepts = new[] { "invented_concept" };
            unknownConcept.accumulatedSupportedConcepts = new[] { "invented_concept" };
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(unknownConcept, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 5. Invalid messageIndex rejected
            var badIndex = MakeBase();
            badIndex.validatedEvidence[0].evidence[0].messageIndex = 5;
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(badIndex, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 6. Fabricated quote rejected
            var fakeQuote = MakeBase();
            fakeQuote.validatedEvidence[0].evidence[0].quote = "no existe en el mensaje";
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(fakeQuote, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 7. newlySupportedConcepts entry without corresponding validatedEvidence rejected
            var unbackedNew = MakeBase();
            unbackedNew.newlySupportedConcepts = new[] { "hotel_cobalt60_rumor", "lack_of_official_support" };
            unbackedNew.accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor", "lack_of_official_support" };
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(unbackedNew, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 8. accumulatedSupportedConcepts not previously accepted & not supported by current evidence rejected
            var injectedAccumulated = MakeBase();
            injectedAccumulated.accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor", "sold_2024_to_resume_project" };
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(injectedAccumulated, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 9. Later positive response with no new evidence is accepted ONLY when prior positive state exists
            var laterNoEvidence = new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
            {
                contractVersion = "1.0",
                conversationId = conv,
                turnId = turn,
                sourceId = src,
                status = "source_access_indicated",
                evaluatorMode = "live",
                newlySupportedConcepts = Array.Empty<string>(),
                accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                validatedEvidence = Array.Empty<MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto>(),
            };
            Assert.IsTrue(
                RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(
                    laterNoEvidence,
                    conv,
                    turn,
                    src,
                    msgs,
                    hasPriorPositiveState: true,
                    priorAcceptedConcepts: new[] { "hotel_cobalt60_rumor" }));
            // Same payload on fresh state is rejected
            Assert.IsFalse(
                RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(
                    laterNoEvidence,
                    conv,
                    turn,
                    src,
                    msgs,
                    hasPriorPositiveState: false));

            // 13. Out-of-order response from an earlier turn cannot overwrite newer diagnostic state
            string tempDir = Path.Combine(Path.GetTempPath(), $"remanencia_0743d_ooo_{Guid.NewGuid():N}");
            string tempSavePath = Path.Combine(Path.GetTempPath(), $"remanencia_0743d_save_{Guid.NewGuid():N}.json");
            var svc = new PlayerProgressionService(new LocalProgressionStorage(tempSavePath));
            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            chat.TranscriptLogger = new CamilaConversationTranscriptLogger(tempDir);
            chat.EnableLocalConversationLogging = true;

            Action delayedTurn1Callback = null;
            chat.ShadowEvaluatorOverride = (req, onSuccess, _) =>
            {
                if (req.turnId.StartsWith("turn-1-", StringComparison.Ordinal))
                {
                    delayedTurn1Callback = () =>
                    {
                        onSuccess(new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                        {
                            contractVersion = "1.0",
                            conversationId = req.conversationId,
                            turnId = req.turnId,
                            sourceId = req.sourceId,
                            status = "not_indicated",
                            evaluatorMode = "live",
                            newlySupportedConcepts = Array.Empty<string>(),
                            accumulatedSupportedConcepts = Array.Empty<string>(),
                            validatedEvidence = Array.Empty<MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto>(),
                        });
                    };
                    return;
                }

                onSuccess(new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                {
                    contractVersion = "1.0",
                    conversationId = req.conversationId,
                    turnId = req.turnId,
                    sourceId = req.sourceId,
                    status = "source_access_indicated",
                    evaluatorMode = "live",
                    newlySupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                    accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                    validatedEvidence = new[]
                    {
                        new MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto
                        {
                            conceptId = "hotel_cobalt60_rumor",
                            evidence = new[]
                            {
                                new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceExcerptDto
                                {
                                    messageIndex = req.playerMessages.Length - 1,
                                    quote = "Cobalto 60",
                                },
                            },
                        },
                    },
                });
            };

            Assert.IsTrue(chat.OpenChat(true, svc));
            // Turn 1 held in flight (QR only), Turn 2 queued behind Turn 1 -> completing Turn 1 automatically drains Turn 2 (Cobalto 60)
            chat.SubmitPlayerMessage("El periódico tiene un código QR.", isEs: true, progression: svc, sendToBackend: false);
            chat.SubmitPlayerMessage("Habla de un hotel con Cobalto 60.", isEs: true, progression: svc, sendToBackend: false);
            Assert.AreEqual("not_indicated", chat.AccumulatedShadowStatus);

            delayedTurn1Callback?.Invoke();
            Assert.AreEqual("source_access_indicated", chat.AccumulatedShadowStatus);
            Assert.IsTrue(chat.AccumulatedShadowConcepts.Contains("hotel_cobalt60_rumor"));
            Assert.IsTrue(chat.LastValidatedShadowResponse.turnId.StartsWith("turn-2-", StringComparison.Ordinal));

            chat.TranscriptLogger.FlushPendingForTesting();
            string logText = File.ReadAllText(chat.TranscriptLogger.ActiveFilePath);
            Assert.IsTrue(logText.Contains("\"evaluatorMode\":\"live\""));

            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
            if (File.Exists(tempSavePath)) File.Delete(tempSavePath);
        }

        [Test]
        public void ShadowSourceEvaluator_0743D1_NullArrays_EvaluatorMode_And_TerminalFailureWatermark_Tests()
        {
            var msgs = new List<string>
            {
                "Si, habla de un hotel abandonado que al parecer esta contaminado por Cobalto 60."
            };
            const string conv = "conv-0743d1";
            const string turn = "turn-1";
            const string src = RemanenciaLaptopChatController.DefaultShadowSourceId;

            MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto MakeValid()
            {
                return new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                {
                    contractVersion = "1.0",
                    conversationId = conv,
                    turnId = turn,
                    sourceId = src,
                    status = "source_access_indicated",
                    evaluatorMode = "mock",
                    newlySupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                    accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                    validatedEvidence = new[]
                    {
                        new MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto
                        {
                            conceptId = "hotel_cobalt60_rumor",
                            evidence = new[]
                            {
                                new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceExcerptDto
                                {
                                    messageIndex = 0,
                                    quote = "Cobalto 60",
                                },
                            },
                        },
                    },
                };
            }

            // 1. Initial positive response with accumulatedSupportedConcepts = null is rejected
            var nullAcc = MakeValid();
            nullAcc.accumulatedSupportedConcepts = null;
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(nullAcc, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 2. Initial positive response with newlySupportedConcepts = null is rejected
            var nullNew = MakeValid();
            nullNew.newlySupportedConcepts = null;
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(nullNew, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 3. Positive response whose evidence contains a concept omitted from accumulatedSupportedConcepts is rejected
            var omittedFromAcc = MakeValid();
            omittedFromAcc.accumulatedSupportedConcepts = Array.Empty<string>();
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(omittedFromAcc, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 4. Positive response with missing or unknown evaluatorMode is rejected
            var missingMode = MakeValid();
            missingMode.evaluatorMode = "";
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(missingMode, conv, turn, src, msgs, hasPriorPositiveState: false));

            var unknownMode = MakeValid();
            unknownMode.evaluatorMode = "guessed_mode";
            Assert.IsFalse(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(unknownMode, conv, turn, src, msgs, hasPriorPositiveState: false));

            // 5. Valid initial response with explicit mode and complete arrays is accepted
            Assert.IsTrue(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(MakeValid(), conv, turn, src, msgs, hasPriorPositiveState: false));

            // 6. Subsequent positive response with empty evidence and empty newlySupportedConcepts is accepted when prior positive state exists
            var subsequent = new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
            {
                contractVersion = "1.0",
                conversationId = conv,
                turnId = turn,
                sourceId = src,
                status = "source_access_indicated",
                evaluatorMode = "live",
                newlySupportedConcepts = Array.Empty<string>(),
                accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                validatedEvidence = Array.Empty<MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto>(),
            };
            Assert.IsTrue(RemanenciaLaptopChatController.ValidateShadowEvidenceResponse(
                subsequent, conv, turn, src, msgs,
                hasPriorPositiveState: true,
                priorAcceptedConcepts: new[] { "hotel_cobalt60_rumor" }));

            // 7 & 8 & 9. Newer evaluator_unavailable / invalid_shadow_response advances watermark so older positive response cannot overwrite; later valid turn still succeeds
            string tempSavePath = Path.Combine(Path.GetTempPath(), $"remanencia_0743d1_save_{Guid.NewGuid():N}.json");
            var svc = new PlayerProgressionService(new LocalProgressionStorage(tempSavePath));
            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);

            Action delayedTurn1Positive = null;
            Action<string> delayedTurn1Error = null;
            int mode = 0; // 0 = hold turn 1, 1 = fail turn 2, 2 = invalid turn 3, 3 = valid turn 4
            chat.ShadowEvaluatorOverride = (req, onSuccess, onError) =>
            {
                if (mode == 0)
                {
                    delayedTurn1Error = onError;
                    delayedTurn1Positive = () =>
                    {
                        onSuccess(new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                        {
                            contractVersion = "1.0",
                            conversationId = req.conversationId,
                            turnId = req.turnId,
                            sourceId = req.sourceId,
                            status = "source_access_indicated",
                            evaluatorMode = "mock",
                            newlySupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                            accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                            validatedEvidence = new[]
                            {
                                new MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto
                                {
                                    conceptId = "hotel_cobalt60_rumor",
                                    evidence = new[]
                                    {
                                        new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceExcerptDto
                                        {
                                            messageIndex = 0,
                                            quote = "Cobalto 60",
                                        },
                                    },
                                },
                            },
                        });
                    };
                    return;
                }
                if (mode == 1)
                {
                    onError("503 unavailable");
                    return;
                }
                if (mode == 2)
                {
                    onSuccess(new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                    {
                        contractVersion = "1.0",
                        conversationId = req.conversationId,
                        turnId = req.turnId,
                        sourceId = req.sourceId,
                        status = "source_access_indicated",
                        evaluatorMode = "mock",
                        newlySupportedConcepts = null,
                        accumulatedSupportedConcepts = null,
                    });
                    return;
                }

                onSuccess(new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                {
                    contractVersion = "1.0",
                    conversationId = req.conversationId,
                    turnId = req.turnId,
                    sourceId = req.sourceId,
                    status = "source_access_indicated",
                    evaluatorMode = "live",
                    newlySupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                    accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                    validatedEvidence = new[]
                    {
                        new MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto
                        {
                            conceptId = "hotel_cobalt60_rumor",
                            evidence = new[]
                            {
                                new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceExcerptDto
                                {
                                    messageIndex = req.playerMessages.Length - 1,
                                    quote = "Cobalto 60",
                                },
                            },
                        },
                    },
                });
            };

            Assert.IsTrue(chat.OpenChat(true, svc));
            // Turn 1 fails ("503 unavailable") after capturing a delayed positive closure for turn-1 to simulate stale out-of-order arrival
            mode = 0;
            chat.SubmitPlayerMessage("El artículo menciona Cobalto 60.", isEs: true, progression: svc, sendToBackend: false);
            // Complete Turn 2 via queue by finishing Turn 1 with a failure first:
            // Turn 1's onError fires (queued Turn 2 will also fail with mode = 1, advancing watermark to 2)
            mode = 1;
            chat.SubmitPlayerMessage("Segundo mensaje.", isEs: true, progression: svc, sendToBackend: false);
            delayedTurn1Error?.Invoke("503 unavailable");
            Assert.AreEqual("evaluator_unavailable", chat.LastShadowFailureCategory);

            // Delayed Turn 1 positive callback arrives out-of-order after watermark >= 2 -> ignored cleanly
            delayedTurn1Positive?.Invoke();
            Assert.AreEqual("not_indicated", chat.AccumulatedShadowStatus);
            Assert.IsNull(chat.LastValidatedShadowResponse);

            // Turn 3 invalid_shadow_response -> watermark advances to 3
            mode = 2;
            chat.SubmitPlayerMessage("Tercer mensaje.", isEs: true, progression: svc, sendToBackend: false);
            Assert.AreEqual("invalid_shadow_response", chat.LastShadowFailureCategory);
            delayedTurn1Positive?.Invoke();
            Assert.AreEqual("not_indicated", chat.AccumulatedShadowStatus);

            // Turn 4 valid -> still processed normally
            mode = 3;
            chat.SubmitPlayerMessage("Sí, habla de Cobalto 60.", isEs: true, progression: svc, sendToBackend: false);
            Assert.AreEqual("source_access_indicated", chat.AccumulatedShadowStatus);
            Assert.IsTrue(chat.AccumulatedShadowConcepts.Contains("hotel_cobalt60_rumor"));

            if (File.Exists(tempSavePath)) File.Delete(tempSavePath);
        }

        [Test]
        public void EndToEnd_0745_NoLexicalTrigger_Queue_GuaranteedMemoryDisclosure_Language_And_Diagnostics_Tests()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"remanencia_0745_logs_{Guid.NewGuid():N}");
            string savePath = Path.Combine(Path.GetTempPath(), $"remanencia_0745_save_{Guid.NewGuid():N}.json");
            var svc = new PlayerProgressionService(new LocalProgressionStorage(savePath));
            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            chat.TranscriptLogger = new CamilaConversationTranscriptLogger(tempDir);
            chat.EnableLocalConversationLogging = true;

            // 1. First-turn semantic dispatch without lexical triggers + single-in-flight coalescing queue
            Action<MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto> finishTurn1 = null;
            MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceRequestDto turn1Req = null;
            int shadowDispatches = 0;
            chat.ShadowEvaluatorOverride = (req, onSuccess, _onError) =>
            {
                shadowDispatches++;
                if (shadowDispatches == 1)
                {
                    turn1Req = req;
                    finishTurn1 = onSuccess;
                    return;
                }
                if (shadowDispatches == 2)
                {
                    // Coalesced Turn 2 arrives with natural paraphrase without old trigger words -> live unlocks progression
                    onSuccess(new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                    {
                        contractVersion = "1.0",
                        conversationId = req.conversationId,
                        turnId = req.turnId,
                        sourceId = req.sourceId,
                        status = "source_access_indicated",
                        evaluatorMode = "live",
                        newlySupportedConcepts = new[] { "sold_2024_to_resume_project" },
                        accumulatedSupportedConcepts = new[] { "sold_2024_to_resume_project" },
                        validatedEvidence = new[]
                        {
                            new MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto
                            {
                                conceptId = "sold_2024_to_resume_project",
                                evidence = new[]
                                {
                                    new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceExcerptDto
                                    {
                                        messageIndex = req.playerMessages.Length - 1,
                                        quote = "changed hands in 2024",
                                    },
                                },
                            },
                        },
                    });
                    return;
                }
            };

            Assert.IsTrue(chat.OpenChat(false, svc));
            // UI default is EN (isEs=false), player sends Spanish greeting -> language consistency detects "es"
            chat.SubmitPlayerMessage("Hola, buen día.", isEs: false, progression: svc, sendToBackend: false);
            Assert.AreEqual(1, shadowDispatches, "First greeting dispatches immediately without lexical trigger.");

            // While Turn 1 is in flight, Turn 2 arrives with natural paraphrase omitting old trigger words -> queued, not dispatched yet
            chat.SubmitPlayerMessage("The property changed hands in 2024 with the intention of resuming the construction project.", isEs: false, progression: svc, sendToBackend: false);
            Assert.AreEqual(1, shadowDispatches, "Only one request may be in flight per conversation.");

            // Completing Turn 1 as not_indicated triggers dequeuing Turn 2 cleanly -> live progression succeeds
            finishTurn1?.Invoke(new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
            {
                contractVersion = "1.0",
                conversationId = turn1Req.conversationId,
                turnId = turn1Req.turnId,
                sourceId = turn1Req.sourceId,
                status = "not_indicated",
                evaluatorMode = "live",
                newlySupportedConcepts = Array.Empty<string>(),
                accumulatedSupportedConcepts = Array.Empty<string>(),
                validatedEvidence = Array.Empty<MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto>(),
            });
            // Wait: if turnId didn't match, validation failed with evaluation_rejected and STILL drained queue to Turn 2!
            Assert.AreEqual(2, shadowDispatches, "Queued Turn 2 dispatched after Turn 1 finished.");
            Assert.IsTrue(svc.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
            Assert.IsTrue(svc.HasPendingRemanenciaLaptopLegMemory());

            // 2. Clue is now discovered -> Turn 3 does NOT dispatch further semantic evaluations
            chat.SubmitPlayerMessage("Y también mencionan otra cosa.", isEs: false, progression: svc, sendToBackend: false);
            Assert.AreEqual(2, shadowDispatches, "Semantic evaluation retired once QR clue is discovered.");

            // 3. Guaranteed local memory disclosure in Spanish even though UI was EN (isEs = false)
            Assert.IsTrue(svc.HasDisclosedRemanenciaLaptopLegMemory());
            string disclosedMsg = chat.SessionMessages[chat.SessionMessages.Count - 1].Text;
            Assert.IsTrue(disclosedMsg.Contains("registros que conservo") && disclosedMsg.Contains("perdido una pierna"));

            // 4. Failure classification checks
            Assert.AreEqual("http_502", RemanenciaLaptopChatController.ClassifyShadowFailureCategory("HTTP 502 (502) from /api/..."));
            Assert.AreEqual("http_503", RemanenciaLaptopChatController.ClassifyShadowFailureCategory("HTTP 503 (503)"));
            Assert.AreEqual("timeout", RemanenciaLaptopChatController.ClassifyShadowFailureCategory("Request timeout"));
            Assert.AreEqual("connection_error", RemanenciaLaptopChatController.ClassifyShadowFailureCategory("Connection failed to http://localhost"));

            // 5. Observable JSONL diagnostics (dispatched, rejected/completed, progressionOutcome, language consistency, no raw quotes)
            chat.TranscriptLogger.FlushPendingForTesting();
            string logText = File.ReadAllText(chat.TranscriptLogger.ActiveFilePath);
            Assert.IsTrue(logText.Contains("\"eventType\":\"evaluation_dispatched\""));
            Assert.IsTrue(logText.Contains("\"eventType\":\"evaluation_completed\""));
            Assert.IsTrue(logText.Contains("\"progressionOutcome\":\"completed\""));
            Assert.IsTrue(logText.Contains("\"language\":\"es\""));
            var shadowLines = File.ReadAllLines(chat.TranscriptLogger.ActiveFilePath)
                .Where(l => l.Contains("\"speaker\":\"source_evidence_shadow\""))
                .ToList();
            Assert.IsTrue(shadowLines.Count >= 2);
            foreach (var shadowLine in shadowLines)
            {
                Assert.IsFalse(shadowLine.Contains("changed hands in 2024"), "Shadow diagnostic records must never include evidence quotes.");
            }

            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
            if (File.Exists(savePath)) File.Delete(savePath);
        }

        [Test]
        public void ORGate_0744_Deterministic_Semantic_ModeRestrictions_Provenance_And_MemoryDelivery_Tests()
        {
            MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto MakeLiveOrMockResponse(
                MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceRequestDto req,
                string mode,
                string quote = "Cobalto 60",
                bool includeEvidence = true)
            {
                return new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceResponseDto
                {
                    contractVersion = "1.0",
                    conversationId = req.conversationId,
                    turnId = req.turnId,
                    sourceId = req.sourceId,
                    status = "source_access_indicated",
                    evaluatorMode = mode,
                    newlySupportedConcepts = includeEvidence ? new[] { "hotel_cobalt60_rumor" } : Array.Empty<string>(),
                    accumulatedSupportedConcepts = new[] { "hotel_cobalt60_rumor" },
                    validatedEvidence = includeEvidence
                        ? new[]
                        {
                            new MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto
                            {
                                conceptId = "hotel_cobalt60_rumor",
                                evidence = new[]
                                {
                                    new MyVirtualCommunity.Client.Api.RemanenciaSourceEvidenceExcerptDto
                                    {
                                        messageIndex = req.playerMessages.Length - 1,
                                        quote = quote,
                                    },
                                },
                            },
                        }
                        : Array.Empty<MyVirtualCommunity.Client.Api.RemanenciaSupportedConceptDto>(),
                };
            }

            // A. Deterministic route completes without any semantic result
            string saveA = Path.Combine(Path.GetTempPath(), $"remanencia_0744_a_{Guid.NewGuid():N}.json");
            var svcA = new PlayerProgressionService(new LocalProgressionStorage(saveA));
            var (_, _, chatA) = CreateLaptopRig(activateImmediately: true);
            int evalCallsA = 0;
            chatA.ShadowEvaluatorOverride = (req, onSuccess, _) => { evalCallsA++; };
            Assert.IsTrue(chatA.OpenChat(true, svcA));
            chatA.SubmitPlayerMessage(
                "El artículo del 2024-11-10 dice que el Hotel de las Palomas está en PRONAF y habla de una leyenda de cobalto-60.",
                isEs: true, progression: svcA, sendToBackend: false);
            Assert.IsTrue(svcA.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
            Assert.IsTrue(svcA.HasUnlockedRemanenciaLaptopLegMemory());
            Assert.AreEqual(0, evalCallsA, "Already-completed deterministic path retires further semantic evaluation.");
            if (File.Exists(saveA)) File.Delete(saveA);

            // B + F. Validated live semantic response unlocks clue & memory WITHOUT deterministic F1/F3/F_DATE facts,
            // stops further evaluator calls, and delivers one-time memory on the NEXT eligible turn.
            string saveB = Path.Combine(Path.GetTempPath(), $"remanencia_0744_b_{Guid.NewGuid():N}.json");
            var svcB = new PlayerProgressionService(new LocalProgressionStorage(saveB));
            var (_, _, chatB) = CreateLaptopRig(activateImmediately: true);
            int evalCallsB = 0;
            chatB.ShadowEvaluatorOverride = (req, onSuccess, _) =>
            {
                evalCallsB++;
                onSuccess(MakeLiveOrMockResponse(req, "live", "Cobalto 60", includeEvidence: true));
            };
            Assert.IsTrue(chatB.OpenChat(true, svcB));
            // Turn 1 triggers live semantic completion AFTER pendingMemory was evaluated -> unlocks clue + memory for NEXT turn
            chatB.SubmitPlayerMessage("El artículo menciona Cobalto 60 en el hotel.", isEs: true, progression: svcB, sendToBackend: false);
            Assert.AreEqual(1, evalCallsB);
            Assert.IsTrue(chatB.HasValidatedLiveShadowPositive);
            Assert.IsTrue(svcB.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
            Assert.IsTrue(svcB.HasUnlockedRemanenciaLaptopLegMemory());
            Assert.IsTrue(svcB.HasPendingRemanenciaLaptopLegMemory());
            Assert.IsFalse(svcB.HasDisclosedRemanenciaLaptopLegMemory());
            // Zero F1/F3/F_DATE deterministic completion or semantic concept IDs/quotes written by semantic path
            var factsB = svcB.GetRemanenciaLaptopVerifiedFacts();
            Assert.IsFalse(factsB.Contains("F1"));
            Assert.IsFalse(factsB.Contains("F3"));
            Assert.IsFalse(factsB.Contains("F_DATE"));
            Assert.IsFalse(factsB.Contains("hotel_cobalt60_rumor"));
            Assert.IsFalse(factsB.Contains("Cobalto 60"));

            // Pending memory survives StartNewConversation()
            chatB.StartNewConversation();
            Assert.IsFalse(chatB.HasValidatedLiveShadowPositive);
            Assert.IsTrue(chatB.OpenChat(true, svcB));
            Assert.IsTrue(svcB.HasPendingRemanenciaLaptopLegMemory());

            // Next eligible player message stops unnecessary evaluator calls AND delivers one-time reference via offline fallback
            chatB.SubmitPlayerMessage("¿Qué opinas de eso?", isEs: true, progression: svcB, sendToBackend: false);
            Assert.AreEqual(1, evalCallsB, "No additional evaluator calls once QR clue is discovered.");
            Assert.IsTrue(svcB.HasDisclosedRemanenciaLaptopLegMemory());
            Assert.IsFalse(svcB.HasPendingRemanenciaLaptopLegMemory());
            string deliveredReply = chatB.SessionMessages[chatB.SessionMessages.Count - 1].Text;
            Assert.IsTrue(deliveredReply.Contains("Hotel") && deliveredReply.Contains("registros que conservo") && deliveredReply.Contains("pierna"));

            // Subsequent deterministic completion causes no duplicate unlock/disclosure
            chatB.SubmitPlayerMessage(
                "Además dice que está en PRONAF, fecha 2024-11-10, y que no está confirmado.",
                isEs: true, progression: svcB, sendToBackend: false);
            string laterReply = chatB.SessionMessages[chatB.SessionMessages.Count - 1].Text;
            Assert.IsFalse(laterReply.Contains("perdido una pierna"), "Memory must not repeat after disclosure.");
            if (File.Exists(saveB)) File.Delete(saveB);

            // C + E. Mode restrictions & live provenance vs mock-positive rolling window
            string saveC = Path.Combine(Path.GetTempPath(), $"remanencia_0744_c_{Guid.NewGuid():N}.json");
            var svcC = new PlayerProgressionService(new LocalProgressionStorage(saveC));
            var (_, _, chatC) = CreateLaptopRig(activateImmediately: true);
            int phase = 0; // 0 = mock positive, 1 = custom positive, 2 = live with empty evidence after mock
            chatC.ShadowEvaluatorOverride = (req, onSuccess, _) =>
            {
                if (phase == 0) onSuccess(MakeLiveOrMockResponse(req, "mock", "Cobalto 60", includeEvidence: true));
                else if (phase == 1) onSuccess(MakeLiveOrMockResponse(req, "custom", "Cobalto 60", includeEvidence: true));
                else onSuccess(MakeLiveOrMockResponse(req, "live", "", includeEvidence: false));
            };
            Assert.IsTrue(chatC.OpenChat(true, svcC));
            chatC.SubmitPlayerMessage("El artículo menciona Cobalto 60.", isEs: true, progression: svcC, sendToBackend: false);
            Assert.AreEqual("source_access_indicated", chatC.AccumulatedShadowStatus);
            Assert.IsFalse(chatC.HasValidatedLiveShadowPositive);
            Assert.IsFalse(svcC.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));

            phase = 1;
            chatC.SubmitPlayerMessage("Otra nota dice Cobalto 60.", isEs: true, progression: svcC, sendToBackend: false);
            Assert.IsFalse(chatC.HasValidatedLiveShadowPositive);
            Assert.IsFalse(svcC.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));

            // Earlier mock-positive followed by live-positive with empty evidence must NOT authorize progression
            phase = 2;
            chatC.SubmitPlayerMessage("¿Sigues ahí?", isEs: true, progression: svcC, sendToBackend: false);
            Assert.IsFalse(chatC.HasValidatedLiveShadowPositive);
            Assert.IsFalse(svcC.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
            Assert.IsFalse(svcC.HasUnlockedRemanenciaLaptopLegMemory());
            if (File.Exists(saveC)) File.Delete(saveC);

            // Live with invalid quote never unlocks progression
            string saveD = Path.Combine(Path.GetTempPath(), $"remanencia_0744_d_{Guid.NewGuid():N}.json");
            var svcD = new PlayerProgressionService(new LocalProgressionStorage(saveD));
            var (_, _, chatD) = CreateLaptopRig(activateImmediately: true);
            chatD.ShadowEvaluatorOverride = (req, onSuccess, _) =>
            {
                onSuccess(MakeLiveOrMockResponse(req, "live", "texto inventado", includeEvidence: true));
            };
            Assert.IsTrue(chatD.OpenChat(true, svcD));
            chatD.SubmitPlayerMessage("El artículo menciona Cobalto 60.", isEs: true, progression: svcD, sendToBackend: false);
            Assert.IsFalse(svcD.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
            Assert.IsFalse(svcD.HasUnlockedRemanenciaLaptopLegMemory());
            if (File.Exists(saveD)) File.Delete(saveD);
        }

        [Test]
        public void Step2_Refinements_SkipDiagnostic_SufficientContext_And_SubtleExplorationNudge_Tests()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"remanencia_step2_logs_{Guid.NewGuid():N}");
            string savePath = Path.Combine(Path.GetTempPath(), $"remanencia_step2_save_{Guid.NewGuid():N}.json");
            var svc = new PlayerProgressionService(new LocalProgressionStorage(savePath));
            Assert.IsTrue(svc.TryCompleteRemanenciaNewspaperEvidenceFromSemanticSourceAccess(autoSave: true));

            var (_, _, chat) = CreateLaptopRig(activateImmediately: true);
            chat.TranscriptLogger = new CamilaConversationTranscriptLogger(tempDir);
            chat.EnableLocalConversationLogging = true;

            int shadowDispatches = 0;
            chat.ShadowEvaluatorOverride = (_req, _onSuccess, _onError) => { shadowDispatches++; };

            Assert.IsTrue(chat.OpenChat(true, svc));
            chat.SubmitPlayerMessage("Hola, volví a revisar el hotel.", isEs: true, progression: svc, sendToBackend: false);
            Assert.AreEqual(0, shadowDispatches, "Already-completed QR clue must not dispatch semantic evaluation.");

            chat.TranscriptLogger.FlushPendingForTesting();
            string logText = File.ReadAllText(chat.TranscriptLogger.ActiveFilePath);
            Assert.IsTrue(logText.Contains("\"eventType\":\"evaluation_skipped_already_completed\""));
            Assert.IsTrue(logText.Contains("\"progressionOutcome\":\"already_completed\""));
            Assert.IsTrue(logText.Contains("\"status\":\"skipped\""));

            string esDisclosure = RemanenciaLaptopChatController.GetLocalizedMissingLegDisclosure(true);
            string enDisclosure = RemanenciaLaptopChatController.GetLocalizedMissingLegDisclosure(false);
            Assert.IsTrue(esDisclosure.Contains("sigues recorriendo el edificio") && esDisclosure.Contains("perdido una pierna"));
            Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(esDisclosure, @"\bpista\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
            Assert.IsTrue(enDisclosure.Contains("keep looking around the building") && enDisclosure.Contains("lost a leg"));
            Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(enDisclosure, @"\bclue\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase));

            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
            if (File.Exists(savePath)) File.Delete(savePath);
        }
    }
}
