using System;
using System.Collections.Generic;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class PrimaryHotelEvidenceTests
    {
        private string tempDir;
        private PlayerProgressionService testService;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "mvc_primary_evidence_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            testService = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            PlayerProgressionService.SetSharedForTesting(testService);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerProgressionService.ResetSharedForTesting();
            if (!string.IsNullOrEmpty(tempDir) && Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void PrimaryEvidenceIds_CanonicalizeStoreIdempotently_AndNotifyOnce()
        {
            Assert.AreEqual("clue:remanencia-hotel-newspaper-qr-05",
                ProgressionIds.CanonicalizeEvidenceId("  clue:remanencia-hotel-newspaper-qr-05  "));
            Assert.AreEqual("clue:remanencia-hotel-riemann-remains-06",
                ProgressionIds.CanonicalizeEvidenceId("  clue:remanencia-hotel-riemann-remains-06  "));

            var notifications = new List<ProgressionDiscoveryNotification>();
            testService.OnNewDiscoveryRecorded += n => notifications.Add(n);

            Assert.IsTrue(testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05));
            Assert.IsFalse(testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05), "Duplicate QR clue must be idempotent.");

            Assert.IsTrue(testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06));
            Assert.IsFalse(testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06), "Duplicate remains clue must be idempotent.");

            Assert.AreEqual(2, notifications.Count, "Each clue must emit exactly one discovery notification.");
            Assert.AreEqual(ProgressionIds.ClueRemanenciaHotelNewspaperQr05, notifications[0].EntryId);
            Assert.AreEqual(ProgressionIds.ClueRemanenciaHotelRiemannRemains06, notifications[1].EntryId);
        }

        [Test]
        public void HasCompletedPrimaryHotelEvidence_RequiresAllThreeInAllSixOrders_AndIgnoresLegacyClues()
        {
            // Existing 4 Hotel clues + 3 sewer clues must NOT satisfy primary evidence
            testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelPlan01);
            testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRegister02);
            testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelMaintenance03);
            testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelCobaltRumor04);
            testService.RecordEvidenceInspected(ProgressionIds.ClueSewerSectorC0);
            testService.RecordEvidenceInspected(ProgressionIds.ClueCisternElNudo);
            testService.RecordEvidenceInspected(ProgressionIds.ClueAbasoloSiphon);
            Assert.IsFalse(testService.HasCompletedPrimaryHotelEvidence());
            Assert.IsFalse(testService.HasCompletedInitialTwoHotelClues());

            string qr = ProgressionIds.ClueRemanenciaHotelNewspaperQr05;
            string rem = ProgressionIds.ClueRemanenciaHotelRiemannRemains06;
            string badge = ProgressionIds.ClueRemanenciaHotelRiemannBadge07;

            string[][] orders =
            {
                new[] { qr, rem, badge },
                new[] { qr, badge, rem },
                new[] { rem, qr, badge },
                new[] { rem, badge, qr },
                new[] { badge, qr, rem },
                new[] { badge, rem, qr }
            };

            for (int o = 0; o < orders.Length; o++)
            {
                string orderDir = Path.Combine(Path.GetTempPath(), $"mvc_primary_order_{o}_" + Guid.NewGuid().ToString("N"));
                try
                {
                    var svc = new PlayerProgressionService(new LocalProgressionStorage(orderDir));
                    svc.RecordEvidenceInspected(orders[o][0]);
                    Assert.IsFalse(svc.HasCompletedPrimaryHotelEvidence(), $"Order {o} step 1 must not satisfy 3-evidence contract.");
                    svc.RecordEvidenceInspected(orders[o][1]);
                    Assert.IsFalse(svc.HasCompletedPrimaryHotelEvidence(), $"Order {o} step 2 must not satisfy 3-evidence contract.");
                    svc.RecordEvidenceInspected(orders[o][2]);
                    Assert.IsTrue(svc.HasCompletedPrimaryHotelEvidence(), $"Order {o} step 3 must satisfy 3-evidence contract.");
                    Assert.IsTrue(svc.HasCompletedInitialTwoHotelClues());

                    var reloaded = new PlayerProgressionService(new LocalProgressionStorage(orderDir));
                    Assert.IsTrue(reloaded.HasCompletedPrimaryHotelEvidence(), $"Order {o} must survive save/load.");
                }
                finally
                {
                    if (Directory.Exists(orderDir)) Directory.Delete(orderDir, true);
                }
            }
        }

        [Test]
        public void RecordRiemannBadgeRead_TransactionalRollback_PreservesMetadata_AndSupportsRetry()
        {
            var storage = testService.Storage;
            StringAssert.StartsWith(tempDir, storage.PrimaryFilePath);

            testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05, autoSave: true);
            testService.UnlockRemanenciaLaptopLegMemory(autoSave: true);
            testService.MarkRemanenciaLaptopLegMemoryDisclosed(autoSave: true);

            // Seed an existing flag entry with a known historical value & timestamp to verify lossless rollback
            const string originalTimestamp = "2020-01-02T03:04:05.000Z";
            testService.CurrentData.evolving.flags.Add(new NarrativeStateEntry
            {
                key = ProgressionIds.FlagRemanenciaRiemannBadgeReadAfterCamila,
                value = "false",
                updatedAtUtc = originalTimestamp
            });

            int notifyCount = 0;
            testService.OnProgressionChanged += _ => notifyCount++;

            // Inject deterministic write failure
            storage.SaveInterceptorForTesting = _ =>
                new ProgressionSaveResult(false, storage.PrimaryFilePath, false, string.Empty, "Injected IO failure");

            Assert.IsFalse(testService.RecordRemanenciaRiemannBadgeReadAfterCamila(autoSave: true),
                "Failed write must return false and not authorize the cue.");
            Assert.IsFalse(testService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07),
                "Newly added badge evidence must be rolled back.");
            Assert.IsFalse(testService.HasReadRemanenciaRiemannBadgeAfterCamila(),
                "Flag must be rolled back to false.");
            Assert.AreEqual(0, notifyCount, "Failed write must not emit OnProgressionChanged.");
            Assert.IsFalse(testService.HasUnsavedChanges, "hasUnsavedChanges must return to pre-mutation value.");

            var restoredEntry = testService.CurrentData.evolving.flags.Find(
                f => f.key == ProgressionIds.FlagRemanenciaRiemannBadgeReadAfterCamila);
            Assert.IsNotNull(restoredEntry);
            Assert.AreEqual("false", restoredEntry.value);
            Assert.AreEqual(originalTimestamp, restoredEntry.updatedAtUtc, "Rollback must restore exact updatedAtUtc.");

            // Clear interceptor and retry -> must succeed once
            storage.SaveInterceptorForTesting = null;
            Assert.IsTrue(testService.RecordRemanenciaRiemannBadgeReadAfterCamila(autoSave: true),
                "Retry after storage recovers must succeed.");
            Assert.IsTrue(testService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07));
            Assert.IsTrue(testService.HasReadRemanenciaRiemannBadgeAfterCamila());
            Assert.AreEqual(1, notifyCount);

            // Idempotent repeated call
            Assert.IsFalse(testService.RecordRemanenciaRiemannBadgeReadAfterCamila(autoSave: true));
            Assert.AreEqual(1, notifyCount);

            // Reload from disk proves durability
            var reloaded = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            Assert.IsTrue(reloaded.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07));
            Assert.IsTrue(reloaded.HasReadRemanenciaRiemannBadgeAfterCamila());
        }

        [Test]
        public void DiscoveryJournal_ExposesLocalizedEntriesOnlyAfterDiscovery()
        {
            var before = DiscoveryJournalPresenter.BuildSnapshot(testService, isEs: true);
            Assert.IsFalse(ContainsEvidenceTitle(before, "El Umbral Fronterizo"));
            Assert.IsFalse(ContainsEvidenceTitle(before, "Restos Humanos"));

            testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
            testService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06);

            var afterEs = DiscoveryJournalPresenter.BuildSnapshot(testService, isEs: true);
            var afterEn = DiscoveryJournalPresenter.BuildSnapshot(testService, isEs: false);
            Assert.IsTrue(ContainsEvidenceTitle(afterEs, "Restos Humanos"));
            Assert.IsTrue(ContainsEvidenceTitle(afterEn, "Human Remains"));
            Assert.IsFalse(ContainsEvidenceText(afterEs, "Credencial"));
            Assert.IsFalse(ContainsEvidenceText(afterEn, "Badge"));
            Assert.IsTrue(ContainsEvidenceText(afterEs, "pierna"));
            Assert.IsTrue(ContainsEvidenceText(afterEn, "leg"));
        }

        [Test]
        public void QrScannerAndRemainsExamination_RequireDeliberateCompletion()
        {
            var go = new GameObject("TestInteractables");
            try
            {
                // 07.41: Physical newspaper no longer uses explicit E/R in-game scanning.
                var retiredNewspaper = go.AddComponent<RemanenciaPrimaryClueInteractable>();
                retiredNewspaper.Configure(PrimaryClueKind.NewspaperQr);
                Assert.IsFalse(retiredNewspaper.IsActiveGameplayInteractable,
                    "NewspaperQr E/R interactable must remain inactive after 07.41 transition to silent visual attention.");

                // Remains: opening inspection alone does not complete; completing badge examination does
                var go2 = new GameObject("TestRemains");
                try
                {
                    var rem = go2.AddComponent<RemanenciaPrimaryClueInteractable>();
                    rem.Configure(PrimaryClueKind.RiemannRemains);
                    Assert.IsTrue(rem.IsActiveGameplayInteractable);
                    rem.OpenInspection();
                    Assert.IsFalse(rem.HasCompletedExamination);
                    rem.CancelOrClose();
                    Assert.IsFalse(rem.HasCompletedExamination);

                    rem.OpenInspection();
                    Assert.IsTrue(rem.CompleteLegExamination(recordToProgression: false));
                    Assert.IsTrue(rem.HasCompletedExamination);
                    StringAssert.Contains("pierna", rem.GetPromptText(true).ToLowerInvariant());
                    StringAssert.Contains("leg", rem.GetPromptText(false).ToLowerInvariant());
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go2);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BackroomsScene_HasPrimaryCluesWired_AndPreservesAbandonedLeftShoe()
        {
            Scene scene = EditorSceneManager.OpenScene(PrimaryHotelEvidenceMigration.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject pedestal = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_UmbralFronterizoPedestal");
            Assert.IsNotNull(pedestal);
            Assert.IsNull(pedestal.GetComponent<RemanenciaPrimaryClueInteractable>(),
                "07.41 retired explicit E/R newspaper interactable must not be present on pedestal.");
            Assert.IsNotNull(pedestal.GetComponent<RemanenciaNewspaperAttentionDetector>(),
                "Pedestal must use silent attention detection (07.41).");

            GameObject laptop = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            Assert.IsNotNull(laptop);
            Assert.IsNotNull(laptop.GetComponent<RemanenciaLaptopActivationController>(),
                "Laptop workstation must have 07.41 delayed diegetic activation controller.");

            GameObject remains = GameObject.Find("BackroomsLevel1_Root/Remanencia_MaleTerritorialStash/Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(remains, "Hotel_Evidence_RiemannRemains must reside under Remanencia_MaleTerritorialStash (07.53D).");
            Assert.LessOrEqual(Vector3.Distance(remains.transform.position, new Vector3(-26.42f, -50.00f, 14.68f)), 0.05f);
            var rem = remains.GetComponent<RemanenciaPrimaryClueInteractable>();
            Assert.IsNotNull(rem);
            Assert.AreEqual(PrimaryClueKind.RiemannRemains, rem.ClueKind);
            Assert.IsTrue(rem.IsActiveGameplayInteractable);
            Assert.IsNotNull(remains.GetComponent<MeshFilter>()?.sharedMesh, "Hotel_Evidence_RiemannRemains must have procedural skeletal leg mesh.");
            var remainsCollider = remains.GetComponent<BoxCollider>();
            Assert.IsNotNull(remainsCollider);
            Assert.Less(remainsCollider.size.z, 0.60f, "Collider must be fitted to shortened distal leg remnant, not full leg.");
            Assert.IsNull(remains.transform.Find("Riemann_DamagedBadge"), "Legacy Riemann_DamagedBadge must be removed.");

            Assert.IsNotNull(GameObject.Find("ElRiman_AbandonedLeftShoe"), "Existing ElRiman_AbandonedLeftShoe must be preserved.");
        }

        private static bool ContainsEvidenceText(DiscoveryJournalSnapshot snapshot, string textSubstring)
        {
            if (snapshot?.EvidenceEntries == null) return false;
            for (int i = 0; i < snapshot.EvidenceEntries.Count; i++)
            {
                var e = snapshot.EvidenceEntries[i];
                if (e == null) continue;
                if ((!string.IsNullOrEmpty(e.Title) && e.Title.IndexOf(textSubstring, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (!string.IsNullOrEmpty(e.Description) && e.Description.IndexOf(textSubstring, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ContainsEvidenceTitle(DiscoveryJournalSnapshot snapshot, string titleSubstring)
        {
            if (snapshot?.EvidenceEntries == null) return false;
            for (int i = 0; i < snapshot.EvidenceEntries.Count; i++)
            {
                var e = snapshot.EvidenceEntries[i];
                if (e != null && !string.IsNullOrEmpty(e.Title) &&
                    e.Title.IndexOf(titleSubstring, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
