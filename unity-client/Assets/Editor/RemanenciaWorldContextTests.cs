using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Automated EditMode regression suite for World-Scoped Player Presentation Isolation
    /// updated for Implementation 07.35A:
    /// Verifies that the obsolete "El Ojo del Umbral" Astrolabe HUD badge path has been retired
    /// from FirstPersonPlayer, even when loading a legacy schema v1 save that recorded the relic
    /// as carried, while preserving existing save records and Discovery Journal compatibility.
    /// </summary>
    [TestFixture]
    public class RemanenciaWorldContextTests
    {
        private string tempRootDir;
        private GameObject testTransitionGo;
        private SecretBackroomsTransitionController transitionCtrl;

        [SetUp]
        public void SetUp()
        {
            tempRootDir = Path.Combine(Path.GetTempPath(), "MVC_WorldContext_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRootDir);

            testTransitionGo = new GameObject("Test_SecretBackroomsTransitionController");
            transitionCtrl = testTransitionGo.AddComponent<SecretBackroomsTransitionController>();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerProgressionService.ResetSharedForTesting();
            if (testTransitionGo != null) UnityEngine.Object.DestroyImmediate(testTransitionGo);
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

        private PlayerProgressionService CreatePersistedSaveHoldingRelic()
        {
            var storage = new LocalProgressionStorage(tempRootDir);
            var writer = new PlayerProgressionService(storage);
            writer.StartNewGame();
            writer.RecordBackroomsEntered(viaAzucenasManhole: false);
            writer.RecordOjoDelUmbralAcquired();
            Assert.IsTrue(writer.IsHoldingOjoDelUmbral, "Fixture save must record El Ojo del Umbral in inventory.");
            Assert.IsTrue(writer.SaveNow().Success, "Fixture save must persist to disk.");

            var reloaded = new PlayerProgressionService(storage);
            Assert.AreEqual(ProgressionLoadStatus.Loaded, reloaded.EnsureInitialized().Status);
            Assert.IsTrue(reloaded.IsHoldingOjoDelUmbral, "Reloaded progression must retain legacy El Ojo del Umbral state.");
            return reloaded;
        }

        [Test]
        public void AstrolabeHudPresentation_IsRetiredInFirstPersonPlayer_EvenWithLegacyRelicSave()
        {
            PlayerProgressionService progression = CreatePersistedSaveHoldingRelic();
            Assert.AreEqual(1, ProgressionSaveData.CurrentSchemaVersion);

            // Both the obsolete gate and HUD drawer must no longer exist on FirstPersonPlayer
            MethodInfo gateMethod = typeof(FirstPersonPlayer).GetMethod(
                "ShouldShowEquippedOjoDelUmbralBadge",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
            MethodInfo drawMethod = typeof(FirstPersonPlayer).GetMethod(
                "DrawEquippedAstrolabeBadgeHUD",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
            Assert.IsNull(gateMethod, "Obsolete ShouldShowEquippedOjoDelUmbralBadge HUD gate must be removed in 07.35A.");
            Assert.IsNull(drawMethod, "Obsolete DrawEquippedAstrolabeBadgeHUD method must be removed in 07.35A.");

            // World context isolation still functions normally across transitions
            Assert.AreEqual(PlayerWorldContext.SurfaceCorridor, transitionCtrl.CurrentWorldContext);
            transitionCtrl.SetWorldTransitionStateForTest(inBackrooms: true, transitioning: false);
            Assert.AreEqual(PlayerWorldContext.RemanenciaLevel0, transitionCtrl.CurrentWorldContext);
            transitionCtrl.SetWorldTransitionStateForTest(inBackrooms: true, transitioning: true);
            Assert.AreEqual(PlayerWorldContext.SurfaceCorridor, transitionCtrl.CurrentWorldContext);
            Assert.IsTrue(progression.IsHoldingOjoDelUmbral, "Legacy relic save record remains preserved.");
        }

        [Test]
        public void DiscoveryJournal_PreservesPermanentLegacyRelicRecordsInSchemaV1Save()
        {
            PlayerProgressionService progression = CreatePersistedSaveHoldingRelic();
            transitionCtrl.SetWorldTransitionStateForTest(inBackrooms: false, transitioning: false);

            DiscoveryJournalSnapshot es = DiscoveryJournalPresenter.BuildSnapshot(progression, isEs: true);
            DiscoveryJournalSnapshot en = DiscoveryJournalPresenter.BuildSnapshot(progression, isEs: false);

            Assert.IsTrue(progression.HasAcquiredArtifact(ProgressionIds.ArtifactOjoDelUmbral));
            Assert.GreaterOrEqual(es.ArtifactEntries.Count, 1, "Discovery Journal (ES) must still show legacy relic record from v1 save.");
            Assert.GreaterOrEqual(en.ArtifactEntries.Count, 1, "Discovery Journal (EN) must still show legacy relic record from v1 save.");
        }
    }
}
