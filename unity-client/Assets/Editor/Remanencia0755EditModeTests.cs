using System;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class Remanencia0755EditModeTests
    {
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private string tempDir;
        private LocalProgressionStorage storage;
        private PlayerProgressionService service;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "mvc_0755_edit_" + Guid.NewGuid().ToString("N"));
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
        public void CctvFrameFeed_SerializedPayload_Is108B_WithAcceptedOre03Config()
        {
            EditorSceneManager.OpenScene(ProductionScenePath, OpenSceneMode.Single);
            try
            {
                GameObject feedGo = GameObject.Find("CctvFrame_Feed");
                Assert.IsNotNull(feedGo, "CctvFrame_Feed must exist in BackroomsLevel1Scene.");
                var reveal = feedGo.GetComponent<RemanenciaTemporalOpticalReveal>();
                Assert.IsNotNull(reveal);
                Assert.AreEqual(OpticalRevealSurfaceRole.HotelSurveillanceMonitor, reveal.SurfaceRole);
                Assert.IsFalse(reveal.AutoStartOnLoad);
                Assert.AreEqual("108-B", reveal.MessagePayload, "Accepted monitor optical payload must be 108-B.");
                Assert.AreEqual(0.15f, reveal.ModulationDepthM, 1e-4f);
                Assert.IsFalse(reveal.FlipHorizontalUv);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void DestinationRegistry_RegistersOnlyOrigin()
        {
            Assert.IsTrue(RemanenciaHotelDestinationRegistry.IsExecutableDestination("origin"));
            Assert.IsFalse(RemanenciaHotelDestinationRegistry.IsExecutableDestination("other-remanencia"));
            Assert.IsTrue(RemanenciaHotelDestinationRegistry.TryResolveProposalToDestination("GRANT_ORIGIN", out string dest));
            Assert.AreEqual("origin", dest);
            Assert.IsFalse(RemanenciaHotelDestinationRegistry.TryResolveProposalToDestination("GRANT_OTHER_REMANENCIA", out _));
            Assert.IsFalse(RemanenciaHotelDestinationRegistry.TryResolveProposalToDestination("RETAIN", out _));
        }

        [Test]
        public void DeparturePhase_RequiresHeldAtMonitor_IssuesSingleUsePermit_AndRollsBackMetadataOnFailure()
        {
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06);
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannBadge07);

            // Cannot enter departure before HELD_AT_MONITOR
            Assert.IsFalse(service.TryBeginRemanenciaHotelDepartureRequest(out _));

            Assert.IsTrue(service.TryStartRemanenciaHotelFullCall(out _));
            Assert.IsTrue(service.TryMarkRemanenciaHotelCallAnswered());
            string initialConvId = service.GetRemanenciaHotelCallConversationId();
            Assert.IsFalse(service.TryBeginRemanenciaHotelDepartureRequest(out _));

            Assert.IsTrue(service.TryRecordRemanenciaHotelRetain(initialConvId, "turn-init-1"));
            Assert.IsTrue(service.TryCommitRemanenciaHotelHeldAtMonitor());

            // Enter departure phase -> distinct conversation ID
            Assert.IsTrue(service.TryBeginRemanenciaHotelDepartureRequest(out string depConvId));
            Assert.AreNotEqual(initialConvId, depConvId);
            Assert.AreEqual(ProgressionIds.HotelCallStateDepartureReady, service.GetRemanenciaHotelCallState());

            // Save failure during permit issuance must roll back flags + saveSequence + updatedAtUtc
            int seqBeforeFail = service.CurrentData.saveSequence;
            string updatedBeforeFail = service.CurrentData.updatedAtUtc;
            storage.SaveInterceptorForTesting = _ =>
                new ProgressionSaveResult(false, storage.PrimaryFilePath, false, string.Empty, "Injected failure");
            Assert.IsFalse(service.TryIssueRemanenciaOriginExitPermit(depConvId, "turn-dep-1", out _));
            Assert.AreEqual(ProgressionIds.HotelCallStateDepartureReady, service.GetRemanenciaHotelCallState());
            Assert.IsFalse(service.HasValidUnconsumedOriginExitPermit());
            Assert.AreEqual(seqBeforeFail, service.CurrentData.saveSequence);
            Assert.AreEqual(updatedBeforeFail, service.CurrentData.updatedAtUtc);

            // Recover and issue permit
            storage.SaveInterceptorForTesting = null;
            Assert.IsTrue(service.TryIssueRemanenciaOriginExitPermit(depConvId, "turn-dep-1", out string permitId));
            Assert.IsFalse(string.IsNullOrWhiteSpace(permitId));
            Assert.IsTrue(service.HasValidUnconsumedOriginExitPermit());

            // Consume once atomically
            Assert.IsTrue(service.TryConsumeRemanenciaOriginExitPermit(out string consumedId));
            Assert.AreEqual(permitId, consumedId);
            Assert.IsFalse(service.HasValidUnconsumedOriginExitPermit());
            Assert.IsFalse(service.TryConsumeRemanenciaOriginExitPermit(out _), "Permit must be single-use.");

            // Reload confirms permit stays consumed
            var reloaded = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            reloaded.EnsureInitialized();
            Assert.IsFalse(reloaded.HasValidUnconsumedOriginExitPermit());
            Assert.IsTrue(reloaded.IsRemanenciaHotelExitPermitConsumed());
            Assert.IsTrue(reloaded.TryCompleteRemanenciaOriginReturn());
            Assert.AreEqual(ProgressionIds.HotelCallStateCompleted, reloaded.GetRemanenciaHotelCallState());
        }
    }
}
