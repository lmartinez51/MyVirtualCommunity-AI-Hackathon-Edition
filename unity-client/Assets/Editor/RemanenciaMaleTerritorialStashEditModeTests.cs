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
    public sealed class RemanenciaMaleTerritorialStashEditModeTests
    {
        private const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";

        [Test]
        public void BuildMaleTerritorialStash_IsIdempotent_AndSatisfiesAllOwnershipAndCompositionRules()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "mvc_stash_editmode_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            var isolatedStorage = new LocalProgressionStorage(tempDir);
            var isolatedService = new PlayerProgressionService(isolatedStorage);
            PlayerProgressionService.SetSharedForTesting(isolatedService);
            isolatedService.EnsureInitialized();

            Scene scene = EditorSceneManager.OpenScene(ProductionScenePath, OpenSceneMode.Single);
            try
            {
                StringAssert.StartsWith(tempDir, isolatedStorage.PrimaryFilePath);

                // Run builder twice and migration in both orders to prove determinism & idempotency
                RemanenciaMaleTerritorialStashBuilder.BuildIntoActiveScene();
                RemanenciaMaleTerritorialStashBuilder.BuildIntoActiveScene();
                PrimaryHotelEvidenceMigration.MigrateInOpenScene(scene);
                RemanenciaMaleTerritorialStashBuilder.BuildIntoActiveScene();

                // A. Single independent stash root and anchor (NOT under Remanencia_Fauna_MaleRuntime)
                var stashRoots = FindAllByName(RemanenciaMaleTerritorialStashBuilder.StashRootName);
                Assert.AreEqual(1, stashRoots.Length, "Expected exactly one Remanencia_MaleTerritorialStash.");
                GameObject stashRoot = stashRoots[0];
                GameObject maleRuntime = GameObject.Find("Remanencia_Fauna_MaleRuntime");
                if (maleRuntime != null)
                {
                    Assert.IsFalse(stashRoot.transform.IsChildOf(maleRuntime.transform),
                        "Stash root must be independent of Remanencia_Fauna_MaleRuntime.");
                }

                var anchors = FindAllByName(RemanenciaMaleTerritorialStashBuilder.StashAnchorName);
                Assert.AreEqual(1, anchors.Length, "Expected exactly one Remanencia_Fauna_MaleStashAnchor.");
                Assert.IsTrue(anchors[0].transform.IsChildOf(stashRoot.transform));

                // B. Riemann badge (07.53D: Camila-gated, single fitted BoxCollider)
                var riemannBadges = FindAllByName(RemanenciaMaleTerritorialStashBuilder.RiemannBadgeName);
                Assert.AreEqual(1, riemannBadges.Length);
                Assert.IsTrue(riemannBadges[0].transform.IsChildOf(stashRoot.transform));
                var badgeClue = riemannBadges[0].GetComponent<RemanenciaPrimaryClueInteractable>();
                Assert.IsNotNull(badgeClue, "Stash_RiemannBadge must carry RemanenciaPrimaryClueInteractable.");
                Assert.AreEqual(PrimaryClueKind.RiemannBadge, badgeClue.ClueKind);
                Assert.AreEqual("clue:remanencia-hotel-riemann-badge-07", badgeClue.EvidenceId);
                Assert.IsFalse(badgeClue.IsActiveGameplayInteractable, "Badge must be locked before Camila disclosure.");

                isolatedService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05, autoSave: true);
                isolatedService.UnlockRemanenciaLaptopLegMemory(autoSave: true);
                isolatedService.MarkRemanenciaLaptopLegMemoryDisclosed(autoSave: true);
                Assert.IsTrue(badgeClue.IsActiveGameplayInteractable, "Badge must unlock after Camila disclosure.");

                var badgeColliders = riemannBadges[0].GetComponents<Collider>();
                Assert.AreEqual(1, badgeColliders.Length, "Badge must have exactly one Collider.");
                var badgeBox = badgeColliders[0] as BoxCollider;
                Assert.IsNotNull(badgeBox, "Badge collider must be a BoxCollider.");
                Assert.IsTrue(badgeBox.enabled);
                Assert.IsTrue(badgeBox.isTrigger);
                Assert.AreEqual(Vector3.zero, badgeBox.center);
                Assert.AreEqual(1.0f, badgeBox.size.x, 1e-4f);
                Assert.AreEqual(1.0f, badgeBox.size.y, 1e-4f);
                Assert.AreEqual(0.06f, badgeBox.size.z, 1e-4f);

                // C. Exact original shoe relocated without duplication
                var shoes = FindAllByName(RemanenciaMaleTerritorialStashBuilder.ShoeName);
                Assert.AreEqual(1, shoes.Length, "Expected exactly one ElRiman_AbandonedLeftShoe (no duplicate).");
                Assert.IsTrue(shoes[0].transform.IsChildOf(stashRoot.transform));
                Assert.IsNull(shoes[0].GetComponent<RemanenciaPrimaryClueInteractable>());

                GameObject room111Dir = GameObject.Find("Room111B_NorthCorridorDirectory");
                if (room111Dir != null)
                {
                    Assert.IsNull(room111Dir.transform.Find(RemanenciaMaleTerritorialStashBuilder.ShoeName),
                        "Original shoe must no longer remain under Room111B_NorthCorridorDirectory.");
                }

                // D. JMAS badge (non-interactive, no EvidenceId)
                var jmasBadges = FindAllByName(RemanenciaMaleTerritorialStashBuilder.JmasBadgeName);
                Assert.AreEqual(1, jmasBadges.Length);
                Assert.IsTrue(jmasBadges[0].transform.IsChildOf(stashRoot.transform));
                Assert.IsNull(jmasBadges[0].GetComponent<RemanenciaPrimaryClueInteractable>());
                Assert.IsNull(jmasBadges[0].GetComponent<Collider>());

                // E. Positioned inside Unfinished Construction Bay floor pocket
                Vector3 pos = stashRoot.transform.position;
                Assert.GreaterOrEqual(pos.x, -27.00f);
                Assert.LessOrEqual(pos.x, -21.82f);
                Assert.GreaterOrEqual(pos.z, 13.00f);
                Assert.LessOrEqual(pos.z, 20.89f);
                Assert.AreEqual(-50.00f, pos.y, 0.05f);

                // F. Male habitat anchor & territorial mode preserved
                GameObject maleDen = GameObject.Find("Remanencia_Fauna_MaleDen_UnfinishedBay");
                Assert.IsNotNull(maleDen);
                Assert.AreEqual(-25.20f, maleDen.transform.position.x, 0.05f);
                Assert.AreEqual(15.20f, maleDen.transform.position.z, 0.05f);

                var maleBehavior = UnityEngine.Object.FindFirstObjectByType<RemanenciaMaleTerritorialBehavior>();
                if (maleBehavior != null)
                {
                    Assert.IsFalse(maleBehavior.IsTerritorialModeEnabled,
                        "Male territorial mode must remain disabled.");
                }

                // H. Original Riemann remains relocated into the den (exactly one instance)
                var remains = FindAllByName("Hotel_Evidence_RiemannRemains");
                Assert.AreEqual(1, remains.Length);
                Assert.IsTrue(remains[0].transform.IsChildOf(stashRoot.transform), "Remains must be child of stash root.");
                Assert.LessOrEqual(Vector3.Distance(remains[0].transform.position, new Vector3(-26.42f, -50.00f, 14.68f)), 0.05f);
                var clue = remains[0].GetComponent<RemanenciaPrimaryClueInteractable>();
                Assert.IsNotNull(clue);
                Assert.AreEqual("clue:remanencia-hotel-riemann-remains-06", clue.EvidenceId);

                // I. CctvFrame_Feed has explicit HotelSurveillanceMonitor role and autoStartOnLoad == false
                GameObject feedGo = GameObject.Find("CctvFrame_Feed");
                Assert.IsNotNull(feedGo);
                var reveal = feedGo.GetComponent<RemanenciaTemporalOpticalReveal>();
                Assert.IsNotNull(reveal);
                Assert.AreEqual(OpticalRevealSurfaceRole.HotelSurveillanceMonitor, reveal.SurfaceRole);
                Assert.IsFalse(reveal.AutoStartOnLoad);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                PlayerProgressionService.ResetSharedForTesting();
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        private static GameObject[] FindAllByName(string targetName)
        {
            var list = new System.Collections.Generic.List<GameObject>();
            Scene active = SceneManager.GetActiveScene();
            foreach (GameObject root in active.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(includeInactive: true))
                {
                    if (t.name == targetName) list.Add(t.gameObject);
                }
            }
            return list.ToArray();
        }
    }
}
