using System;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEngine;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class Remanencia0754EditModeTests
    {
        private string tempDir;
        private LocalProgressionStorage storage;
        private PlayerProgressionService service;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "mvc_0754_edit_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            storage = new LocalProgressionStorage(tempDir);
            service = new PlayerProgressionService(storage);
            PlayerProgressionService.SetSharedForTesting(service);
            service.EnsureInitialized();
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
        public void FullCallGate_AllSixOrders_StartExactlyOnce_AndPersistAcrossReload()
        {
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
                string dir = Path.Combine(Path.GetTempPath(), $"mvc_0754_order_{o}_" + Guid.NewGuid().ToString("N"));
                try
                {
                    var svc = new PlayerProgressionService(new LocalProgressionStorage(dir));
                    svc.EnsureInitialized();

                    svc.RecordEvidenceInspected(orders[o][0]);
                    Assert.IsFalse(svc.TryStartRemanenciaHotelFullCall(out bool s1));
                    Assert.IsFalse(s1);
                    Assert.AreEqual(ProgressionIds.HotelCallStateNotStarted, svc.GetRemanenciaHotelCallState());

                    svc.RecordEvidenceInspected(orders[o][1]);
                    Assert.IsFalse(svc.TryStartRemanenciaHotelFullCall(out bool s2));
                    Assert.IsFalse(s2);
                    Assert.AreEqual(ProgressionIds.HotelCallStateNotStarted, svc.GetRemanenciaHotelCallState());

                    svc.RecordEvidenceInspected(orders[o][2]);
                    Assert.IsTrue(svc.TryStartRemanenciaHotelFullCall(out bool s3));
                    Assert.IsTrue(s3, $"Order {o} must transition to CALL_PENDING on 3rd evidence.");
                    Assert.AreEqual(ProgressionIds.HotelCallStateCallPending, svc.GetRemanenciaHotelCallState());

                    // Idempotent repeat
                    Assert.IsTrue(svc.TryStartRemanenciaHotelFullCall(out bool s4));
                    Assert.IsFalse(s4, $"Order {o} must not re-transition.");

                    // Reload durability
                    var reloaded = new PlayerProgressionService(new LocalProgressionStorage(dir));
                    reloaded.EnsureInitialized();
                    Assert.AreEqual(ProgressionIds.HotelCallStateCallPending, reloaded.GetRemanenciaHotelCallState());
                    Assert.IsFalse(string.IsNullOrWhiteSpace(reloaded.GetRemanenciaHotelCallConversationId()));
                }
                finally
                {
                    if (Directory.Exists(dir)) Directory.Delete(dir, true);
                }
            }
        }

        [Test]
        public void FullCallTransitions_RollbackLosslesslyOnSaveFailure_AndRecoverOnRetry()
        {
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06);
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannBadge07);

            int notifications = 0;
            service.OnProgressionChanged += _ => notifications++;

            // Inject write failure before starting full call
            storage.SaveInterceptorForTesting = _ =>
                new ProgressionSaveResult(false, storage.PrimaryFilePath, false, string.Empty, "Injected failure");

            Assert.IsFalse(service.TryStartRemanenciaHotelFullCall(out bool started));
            Assert.IsFalse(started);
            Assert.AreEqual(ProgressionIds.HotelCallStateNotStarted, service.GetRemanenciaHotelCallState());
            Assert.AreEqual(0, notifications);
            Assert.IsFalse(service.HasUnsavedChanges);

            // Recover and retry -> succeeds once
            storage.SaveInterceptorForTesting = null;
            Assert.IsTrue(service.TryStartRemanenciaHotelFullCall(out started));
            Assert.IsTrue(started);
            Assert.AreEqual(ProgressionIds.HotelCallStateCallPending, service.GetRemanenciaHotelCallState());
            Assert.AreEqual(1, notifications);

            // Fail on answer -> rolls back cleanly to CALL_PENDING
            storage.SaveInterceptorForTesting = _ =>
                new ProgressionSaveResult(false, storage.PrimaryFilePath, false, string.Empty, "Injected failure 2");
            Assert.IsFalse(service.TryMarkRemanenciaHotelCallAnswered());
            Assert.AreEqual(ProgressionIds.HotelCallStateCallPending, service.GetRemanenciaHotelCallState());

            // Recover and complete full chain
            storage.SaveInterceptorForTesting = null;
            Assert.IsTrue(service.TryMarkRemanenciaHotelCallAnswered());
            string convId = service.GetRemanenciaHotelCallConversationId();
            Assert.IsTrue(service.TryRecordRemanenciaHotelRetain(convId, "turn-0001"));
            Assert.AreEqual(ProgressionIds.HotelCallStateRetentionSequence, service.GetRemanenciaHotelCallState());
            Assert.IsTrue(service.TryCommitRemanenciaHotelHeldAtMonitor());
            Assert.AreEqual(ProgressionIds.HotelCallStateHeldAtMonitor, service.GetRemanenciaHotelCallState());
            Assert.IsTrue(service.HasRemanenciaHotelMonitorRetentionCommitted());

            // Reload preserves HELD_AT_MONITOR
            var reloaded = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            reloaded.EnsureInitialized();
            Assert.AreEqual(ProgressionIds.HotelCallStateHeldAtMonitor, reloaded.GetRemanenciaHotelCallState());
            Assert.IsTrue(reloaded.HasRemanenciaHotelMonitorRetentionCommitted());
        }

        [Test]
        public void BadgeLastOverlap_CoalescesAudioIntoSingleRing_WhilePersistingBothStates()
        {
            // Seed first two clues and Camila disclosure (badge is 3rd clue!)
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06);
            service.UnlockRemanenciaLaptopLegMemory();
            service.MarkRemanenciaLaptopLegMemoryDisclosed();

            var phoneGo = new GameObject("Test_Hotel_AuxDeskPhone");
            try
            {
                var phone = phoneGo.AddComponent<RemanenciaAuxDeskPhone>();
                var coord = phoneGo.AddComponent<HotelNarrativeCoordinator>();

                // Badge read triggers both 07.53D and 07.54 simultaneously
                Assert.IsTrue(service.RecordRemanenciaRiemannBadgeReadAfterCamila());
                coord.TriggerPostCamilaEarlyCueWithCoalescing();

                Assert.IsTrue(service.HasReadRemanenciaRiemannBadgeAfterCamila(), "07.53D flag must be persisted.");
                Assert.AreEqual(ProgressionIds.HotelCallStateCallPending, service.GetRemanenciaHotelCallState(), "07.54 CALL_PENDING must be persisted.");
                Assert.AreEqual(1, phone.RingTriggerCount, "Overlapping 07.53D + 07.54 must coalesce into a single ring event.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(phoneGo);
            }
        }
    }
}
