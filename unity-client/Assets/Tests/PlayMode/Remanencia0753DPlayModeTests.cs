#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVirtualCommunity.PlayModeTests
{
    public sealed class Remanencia0753DPlayModeTests
    {
        private const string HostScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private static readonly Vector3 ExpectedRemainsInDen = new Vector3(-26.42f, -50.00f, 14.68f);

        private static IEnumerator LoadProductionAdditive()
        {
            AsyncOperation hostOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                HostScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!hostOp.isDone) yield return null;
            yield return null;

            AsyncOperation prodOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                ProductionScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!prodOp.isDone) yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Production_0753D_DenPlacement_CamilaGate_PhoneRing_AndBlankMonitor()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "MVC_0753D_Test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            var isolatedStorage = new LocalProgressionStorage(tempDir);
            var isolatedService = new PlayerProgressionService(isolatedStorage);
            PlayerProgressionService.SetSharedForTesting(isolatedService);
            isolatedService.EnsureInitialized();

            try
            {
                yield return LoadProductionAdditive();

                // Prove fixture does NOT use the real production save path
                StringAssert.StartsWith(tempDir, isolatedStorage.PrimaryFilePath);

                // 1. Remains relocated inside male den alongside all original items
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
                Assert.AreSame(stashRoot.transform, remains.transform.parent, "Remains must be parented under Remanencia_MaleTerritorialStash.");
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, ExpectedRemainsInDen), 0.05f);

                var badgeClue = badge.GetComponent<RemanenciaPrimaryClueInteractable>();
                var remainsClue = remains.GetComponent<RemanenciaPrimaryClueInteractable>();
                Assert.IsNotNull(badgeClue);
                Assert.IsNotNull(remainsClue);
                Assert.AreEqual(ProgressionIds.ClueRemanenciaHotelRiemannRemains06, remainsClue.EvidenceId);
                Assert.AreEqual(ProgressionIds.ClueRemanenciaHotelRiemannBadge07, badgeClue.EvidenceId);

                // 2. Monitor starts powered off (dark), optical payload inactive
                var phoneGo = GameObject.Find("Hotel_AuxDeskPhone");
                var feedGo = GameObject.Find("CctvFrame_Feed");
                Assert.IsNotNull(phoneGo);
                Assert.IsNotNull(feedGo);
                var phone = phoneGo.GetComponent<RemanenciaAuxDeskPhone>();
                var reveal = feedGo.GetComponent<RemanenciaTemporalOpticalReveal>();
                Assert.IsNotNull(phone);
                Assert.IsNotNull(reveal);
                Assert.IsFalse(reveal.IsRevealActive, "Optical payload must remain inactive.");
                Assert.IsFalse(reveal.IsBlankPoweredOn, "Monitor must start dark before post-Camila badge read.");

                // 3. Before Camila disclosure, badge is locked even if remains are examined
                Assert.IsFalse(badgeClue.IsActiveGameplayInteractable, "Badge must be locked before Camila disclosure.");
                badgeClue.OpenInspection();
                Assert.IsFalse(badgeClue.IsOpen, "Badge must refuse to open before Camila disclosure.");

                remainsClue.OpenInspection();
                Assert.IsTrue(remainsClue.CompleteLegExamination(recordToProgression: true));
                yield return null;
                Assert.IsFalse(reveal.IsBlankPoweredOn, "Examining remains alone must not power on monitor.");
                Assert.IsFalse(reveal.IsRevealActive, "Examining remains alone must not activate optical payload.");
                Assert.AreEqual(0, phone.RingTriggerCount, "Telephone must not ring before post-Camila badge read.");

                // 4. After Camila disclosure, badge unlocks and first read records both evidence ID and new flag durably
                isolatedService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05, autoSave: true);
                isolatedService.UnlockRemanenciaLaptopLegMemory(autoSave: true);
                isolatedService.MarkRemanenciaLaptopLegMemoryDisclosed(autoSave: true);
                Assert.IsTrue(badgeClue.IsActiveGameplayInteractable, "Badge must unlock after Camila disclosure.");
                Assert.AreEqual("Presiona [E] — Leer gafete de identificación", badgeClue.GetPromptText(isEs: true));
                Assert.AreEqual("Press [E] — Read identification badge", badgeClue.GetPromptText(isEs: false));

                badgeClue.OpenInspection();
                Assert.IsTrue(badgeClue.IsOpen);
                Assert.IsTrue(badgeClue.CompleteRiemannBadgeExamination(out bool firstRead, recordToProgression: true));
                Assert.IsTrue(firstRead, "First post-Camila badge read must return true.");
                Assert.IsTrue(isolatedService.HasReadRemanenciaRiemannBadgeAfterCamila());
                Assert.IsTrue(isolatedService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07));

                // Reopening and completing a second time must return false (one-time cue)
                badgeClue.CancelOrClose();
                badgeClue.OpenInspection();
                Assert.IsTrue(badgeClue.CompleteRiemannBadgeExamination(out bool secondRead, recordToProgression: true));
                Assert.IsFalse(secondRead, "Repeated badge read must not re-trigger one-time cue.");

                // Verify persistence reload from isolated temp storage
                var reloaded = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
                reloaded.EnsureInitialized();
                Assert.IsTrue(reloaded.HasReadRemanenciaRiemannBadgeAfterCamila());
                Assert.IsTrue(reloaded.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07));
            }
            finally
            {
                PlayerProgressionService.ResetSharedForTesting();
                try
                {
                    if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
                }
                catch { }
            }
        }
    }
}
#endif
