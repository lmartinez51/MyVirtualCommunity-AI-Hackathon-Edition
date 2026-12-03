using System;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Automated EditMode verification suite for Implementation 07.1 (Remanencia Public Identity Transition).
    /// Verifies player-facing bilingual Remanencia milestone and checkpoint labels, updated BackroomsLevel1Scene
    /// descriptors (Portal_MirrorSurface; the Ipad_Chassis descriptor was removed with the iPad, e957bb0),
    /// removal of Kane Pixels / Found Footage attributions
    /// from cleaned C# files, and strict preservation of all 7 persistent progression IDs.
    /// </summary>
    [TestFixture]
    public class RemanenciaPublicIdentityTests
    {
        private string tempRootDir;

        [SetUp]
        public void SetUp()
        {
            tempRootDir = Path.Combine(Path.GetTempPath(), "MVC_RemanenciaIdentity_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRootDir);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerProgressionService.ResetSharedForTesting();
            try
            {
                if (!string.IsNullOrEmpty(tempRootDir) && Directory.Exists(tempRootDir))
                {
                    Directory.Delete(tempRootDir, recursive: true);
                }
            }
            catch
            {
                // Ignore transient Windows file lock during cleanup
            }
        }

        [Test]
        public void DiscoveryJournalAndCheckpoint_DisplayApprovedRemanenciaBilingualLabels()
        {
            var storage = new LocalProgressionStorage(tempRootDir);
            var service = new PlayerProgressionService(storage);
            service.StartNewGame();
            service.RecordBackroomsEntered(viaAzucenasManhole: false);

            // Checkpoint labels
            Assert.AreEqual("Remanencia — Nivel 0", service.GetLocalizedCheckpointLabel(isEs: true));
            Assert.AreEqual("Remanencia — Level 0", service.GetLocalizedCheckpointLabel(isEs: false));

            // Discovery Journal milestone titles
            DiscoveryJournalSnapshot es = DiscoveryJournalPresenter.BuildSnapshot(service, isEs: true);
            DiscoveryJournalSnapshot en = DiscoveryJournalPresenter.BuildSnapshot(service, isEs: false);

            Assert.AreEqual("Remanencia — Nivel 0", es.CurrentCheckpointLabel);
            Assert.AreEqual("Remanencia — Level 0", en.CurrentCheckpointLabel);

            bool foundEsMilestone = false;
            for (int i = 0; i < es.MilestoneEntries.Count; i++)
            {
                if (es.MilestoneEntries[i].Title == "Ingreso a Remanencia — Nivel 0") foundEsMilestone = true;
                StringAssert.DoesNotContain("Backrooms", es.MilestoneEntries[i].Title);
            }
            Assert.IsTrue(foundEsMilestone, "Expected Spanish Remanencia entry milestone in Discovery Journal.");

            bool foundEnMilestone = false;
            for (int i = 0; i < en.MilestoneEntries.Count; i++)
            {
                if (en.MilestoneEntries[i].Title == "Entered Remanencia — Level 0") foundEnMilestone = true;
                StringAssert.DoesNotContain("Backrooms", en.MilestoneEntries[i].Title);
            }
            Assert.IsTrue(foundEnMilestone, "Expected English Remanencia entry milestone in Discovery Journal.");
        }

        [Test]
        public void SceneDescriptors_UseApprovedRemanenciaAndNeutralPortalTerminology()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "BackroomsLevel1Scene must open cleanly.");

            SecretContainmentArtifactDescriptor ipadDesc = null;
            SecretContainmentArtifactDescriptor portalDesc = null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (var desc in root.GetComponentsInChildren<SecretContainmentArtifactDescriptor>(includeInactive: true))
                {
                    if (desc.artifactId == "reality-bridge:diario-de-juarez-ipad") ipadDesc = desc;
                    if (desc.artifactId == ProgressionIds.PortalUmbralDeLasser) portalDesc = desc;
                }
            }

            // 1. Both Diario iPad and legacy Portal_MirrorSurface have been retired (e957bb0 / 07.35)
            Assert.IsNull(ipadDesc, "The Diario iPad was removed by design (e957bb0); no Ipad_Chassis descriptor must remain in BackroomsLevel1Scene.");
            Assert.IsNull(portalDesc, "Portal_MirrorSurface was retired in 07.35.");
        }

        [Test]
        public void PersistentProgressionIds_RemainUnchangedForSaveCompatibility()
        {
            Assert.AreEqual("safe:backrooms-level1-omega-vault", ProgressionIds.SafeBackroomsOmegaVault);
            Assert.AreEqual("puzzle:safe:backrooms-level1-omega-vault", ProgressionIds.PuzzleOmegaVaultSafe);
            Assert.AreEqual("milestone:backrooms-entered", ProgressionIds.MilestoneBackroomsEntered);
            Assert.AreEqual("milestone:backrooms-entered-via-veil", ProgressionIds.MilestoneBackroomsEnteredViaVeil);
            Assert.AreEqual("milestone:backrooms-entered-via-azucenas-manhole", ProgressionIds.MilestoneBackroomsEnteredViaAzucenas);
            Assert.AreEqual("milestone:returned-to-border-corridor-from-backrooms", ProgressionIds.MilestoneReturnedFromBackrooms);
            Assert.AreEqual("checkpoint:backrooms-entered", ProgressionIds.CheckpointBackroomsEntered);
            Assert.AreEqual("portal:umbral-de-lasser", ProgressionIds.PortalUmbralDeLasser);
        }

        [Test]
        public void CleanedScripts_ContainZeroKanePixelsOrFoundFootageAttributions()
        {
            string assetsRoot = Application.dataPath;
            string[] cleanedFiles =
            {
                Path.Combine(assetsRoot, "Editor", "BackroomsLevel1Builder.cs"),
                Path.Combine(assetsRoot, "Editor", "UndergroundSewerBuilder.cs"),
                Path.Combine(assetsRoot, "Scripts", "SewerManholeInteractable.cs"),
                Path.Combine(assetsRoot, "Scripts", "SecretBackroomsTransitionController.cs")
            };
            string[] forbiddenAttributions = { "Kane Pixels", "Kane Parsons", "Found Footage" };

            foreach (string file in cleanedFiles)
            {
                Assert.IsTrue(File.Exists(file), $"Expected script file at {file}");
                string content = File.ReadAllText(file);
                foreach (string term in forbiddenAttributions)
                {
                    Assert.IsTrue(
                        content.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0,
                        $"Legacy attribution '{term}' must not remain in {Path.GetFileName(file)}.");
                }
            }
        }
    }
}
