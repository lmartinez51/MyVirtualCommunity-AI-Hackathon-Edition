using System;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using MyVirtualCommunity.Client.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class RemanenciaSimplifiedExitFlowEditModeTests
    {
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private string tempDir;
        private LocalProgressionStorage storage;
        private PlayerProgressionService service;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "mvc_simple_exit_edit_" + Guid.NewGuid().ToString("N"));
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
        public void RemainsInteractionDisabled_AndBadgeRequiresOnlyCamilaDisclosure()
        {
            var goRem = new GameObject("Test_Remains");
            var goBadge = new GameObject("Test_Badge");
            try
            {
                var rem = goRem.AddComponent<RemanenciaPrimaryClueInteractable>();
                rem.Configure(PrimaryClueKind.RiemannRemains);
                Assert.IsFalse(rem.IsActiveGameplayInteractable, "Remains must not be interactable.");
                rem.OpenInspection();
                Assert.IsFalse(rem.IsOpen);
                Assert.IsFalse(rem.CompleteLegExamination(recordToProgression: true));
                Assert.IsFalse(service.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannRemains06));

                var badge = goBadge.AddComponent<RemanenciaPrimaryClueInteractable>();
                badge.Configure(PrimaryClueKind.RiemannBadge);
                Assert.IsFalse(badge.IsActiveGameplayInteractable, "Badge must stay locked before Camila disclosure.");
                badge.OpenInspection();
                Assert.IsFalse(badge.IsOpen);

                service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
                service.UnlockRemanenciaLaptopLegMemory();
                service.MarkRemanenciaLaptopLegMemoryDisclosed();
                Assert.IsTrue(badge.IsActiveGameplayInteractable, "Badge must unlock after Camila disclosure without remains.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(goRem);
                UnityEngine.Object.DestroyImmediate(goBadge);
            }
        }

        [Test]
        public void CctvFrameFeed_Is106B_WithPreservedOre03Config_AndSuppressionWorks()
        {
            EditorSceneManager.OpenScene(ProductionScenePath, OpenSceneMode.Single);
            try
            {
                GameObject feedGo = GameObject.Find("CctvFrame_Feed");
                Assert.IsNotNull(feedGo);
                var reveal = feedGo.GetComponent<RemanenciaTemporalOpticalReveal>();
                Assert.IsNotNull(reveal);
                Assert.AreEqual(OpticalRevealSurfaceRole.HotelSurveillanceMonitor, reveal.SurfaceRole);
                Assert.IsFalse(reveal.AutoStartOnLoad);
                Assert.AreEqual("106-B", reveal.MessagePayload);
                Assert.AreEqual(0.15f, reveal.ModulationDepthM, 1e-4f);
                Assert.IsFalse(reveal.FlipHorizontalUv);
                Assert.AreEqual(1.611111f, reveal.ScreenAspect, 1e-4f);
                Assert.AreEqual(1.0f, reveal.FrontFaceNormalSign, 1e-4f);
                Assert.AreEqual(0.5f, reveal.BackgroundLumaSrgb, 1e-4f);
                Assert.IsTrue(reveal.LinearAverage);
                Assert.AreEqual(0.0f, reveal.NullTrim, 1e-4f);
                Assert.AreEqual(2, reveal.FramesPerCycleN);
                Assert.IsTrue(reveal.EnablePacingLossSuppression);
                Assert.IsTrue(reveal.EnableClosingPhaseBPairLock);
                Assert.IsTrue(reveal.EnableInterferenceMaskingPulse);

                // Exercise real ORE-03 movement suppression, 750 ms quiet period, and 650 ms fade-in
                Assert.IsTrue(reveal.BeginReveal());
                Assert.IsTrue(reveal.IsRevealActive);
                reveal.StepFrame(1f / 60f);
                Assert.Greater(reveal.EffectiveModulationDepthM, 0.10f);

                reveal.UpdateMovementSuppression(hasMoveOrLookInput: true, unscaledDeltaTime: 1f / 60f);
                Assert.IsTrue(reveal.IsMovementSuppressed);
                Assert.AreEqual(0f, reveal.EffectiveModulationDepthM, 1e-5f);

                // Below 750 ms quiet period remains suppressed
                reveal.UpdateMovementSuppression(hasMoveOrLookInput: false, unscaledDeltaTime: 0.40f);
                Assert.IsTrue(reveal.IsMovementSuppressed);

                // After 750 ms quiet period, begins pair-locked fade-in
                reveal.UpdateMovementSuppression(hasMoveOrLookInput: false, unscaledDeltaTime: 0.40f);
                Assert.IsFalse(reveal.IsMovementSuppressed);
                Assert.IsTrue(reveal.IsFadingIn);

                reveal.EndReveal();
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void DwellGate_RespectsExactRoomBounds_Pause_PreserveOnLeave_AndIgnoresLegacyPermits()
        {
            // Seed a legacy 07.55 GRANT_ORIGIN permit to verify it stays inert
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06);
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannBadge07);
            service.TryStartRemanenciaHotelFullCall(out _);
            service.TryMarkRemanenciaHotelCallAnswered();
            service.TryRecordRemanenciaHotelRetain(service.GetRemanenciaHotelCallConversationId(), "turn-1");
            service.TryCommitRemanenciaHotelHeldAtMonitor();
            service.TryBeginRemanenciaHotelDepartureRequest(out string depId);
            service.TryIssueRemanenciaOriginExitPermit(depId, "turn-dep-1", out _);
            Assert.IsTrue(service.HasValidUnconsumedOriginExitPermit());

            var go = new GameObject("Test_ThresholdTrigger");
            try
            {
                var trigger = go.AddComponent<RemanenciaThresholdOfTrustTrigger>();
                trigger.SyncAuthorizationFromProgression();
                Assert.IsFalse(trigger.IsThresholdAuthorized, "Legacy 07.55 permit must NOT authorize threshold.");

                Vector3 inside = new Vector3(-13.80f, -50.00f, 15.00f);
                Vector3 outsideCorridor = new Vector3(-11.00f, -50.00f, 15.00f);
                Vector3 outsideUtility = new Vector3(-13.80f, -50.00f, 19.00f);
                Vector3 outsideUpperFloor = new Vector3(-13.80f, -46.40f, 15.00f);

                // Outside bounds / paused / inactive reveal never advance dwell
                Assert.IsFalse(trigger.AdvanceSurveillanceDwell(inside, false, false, 10f));
                Assert.IsFalse(trigger.AdvanceSurveillanceDwell(inside, true, true, 10f));
                Assert.IsFalse(trigger.AdvanceSurveillanceDwell(outsideCorridor, true, false, 10f));
                Assert.IsFalse(trigger.AdvanceSurveillanceDwell(outsideUtility, true, false, 10f));
                Assert.IsFalse(trigger.AdvanceSurveillanceDwell(outsideUpperFloor, true, false, 10f));
                Assert.AreEqual(0f, trigger.AccumulatedSurveillanceDwellSeconds, 1e-4f);

                // Partial dwell preserved across leave/return
                Assert.IsFalse(trigger.AdvanceSurveillanceDwell(inside, true, false, 12f));
                Assert.IsFalse(trigger.IsThresholdAuthorized);
                Assert.AreEqual(12f, trigger.AccumulatedSurveillanceDwellSeconds, 1e-4f);

                Assert.IsFalse(trigger.AdvanceSurveillanceDwell(outsideCorridor, true, false, 10f));
                Assert.AreEqual(12f, trigger.AccumulatedSurveillanceDwellSeconds, 1e-4f);

                // Remaining 8 s completes 20 s gate
                Assert.IsTrue(trigger.AdvanceSurveillanceDwell(inside, true, false, 8f));
                Assert.IsTrue(trigger.IsThresholdAuthorized);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BadgeEvent_SaveFailureBlocksAttraction_SuccessStartsRevealAndLoopingRing()
        {
            service.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
            service.UnlockRemanenciaLaptopLegMemory();
            service.MarkRemanenciaLaptopLegMemoryDisclosed();

            var phoneGo = new GameObject("Test_Hotel_AuxDeskPhone");
            var feedGo = new GameObject("Test_CctvFrame_Feed");
            try
            {
                feedGo.AddComponent<MeshFilter>();
                feedGo.AddComponent<MeshRenderer>();
                var reveal = feedGo.AddComponent<RemanenciaTemporalOpticalReveal>();
                reveal.SurfaceRole = OpticalRevealSurfaceRole.HotelSurveillanceMonitor;
                reveal.AutoStartOnLoad = false;
                reveal.MessagePayload = "106-B";

                var phone = phoneGo.AddComponent<RemanenciaAuxDeskPhone>();
                var coord = phoneGo.AddComponent<HotelNarrativeCoordinator>();

                // Failed badge persistence must NOT trigger phone or monitor
                storage.SaveInterceptorForTesting = _ =>
                    new ProgressionSaveResult(false, storage.PrimaryFilePath, false, string.Empty, "Injected failure");
                Assert.IsFalse(service.RecordRemanenciaRiemannBadgeReadAfterCamila());
                coord.TriggerPostCamilaEarlyCueWithCoalescing();
                Assert.AreEqual(0, phone.RingTriggerCount);
                Assert.IsFalse(reveal.IsRevealActive);

                // Recover and succeed -> both start together in same event
                storage.SaveInterceptorForTesting = null;
                Assert.IsTrue(service.RecordRemanenciaRiemannBadgeReadAfterCamila());
                coord.TriggerPostCamilaEarlyCueWithCoalescing();
                Assert.AreEqual(1, phone.RingTriggerCount);
                Assert.IsTrue(reveal.IsRevealActive);
                Assert.IsTrue(phoneGetAudioSource(phone).loop, "Phone AudioSource must loop continuously.");
                Assert.IsFalse(coord.CanAnswerPhone);
                Assert.IsFalse(coord.IsSuspendingPlayerAndTimer);

                // Entering surveillance room stops ring permanently while keeping reveal active
                coord.NotifySurveillanceRoomEntered();
                Assert.IsTrue(service.HasReachedRemanenciaSurveillanceRoom());
                Assert.IsFalse(phoneGetAudioSource(phone).loop);
                Assert.IsTrue(reveal.IsRevealActive);

                // Reload sync keeps ring silent and reveal active
                phone.ResetCueCountForTesting();
                coord.SyncFromProgression(allowAudibleRingOnNewTransition: true);
                Assert.AreEqual(0, phone.RingTriggerCount);
                Assert.IsTrue(reveal.IsRevealActive);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(phoneGo);
                UnityEngine.Object.DestroyImmediate(feedGo);
            }
        }

        private static AudioSource phoneGetAudioSource(RemanenciaAuxDeskPhone phone)
        {
            return phone.GetComponent<AudioSource>();
        }
    }
}
