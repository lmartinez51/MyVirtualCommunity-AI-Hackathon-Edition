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
    public class RemanenciaFaunaHabitatTests
    {
        private const string ScenePath = BackroomsLevel1Builder.ScenePath;

        [Test]
        public void FaunaHorizontalBreaches_AreOrganic_ClearForCreatures_AndBlockPlayerBothDirections()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            Physics.SyncTransforms();

            // 1. M-P1: Unfinished Bay <-> Electrical/Mechanical (along X, Z = 21.00, X = -23.60, Y = -50.00)
            VerifyOrganicBreach(
                groupName: "Fauna_MP1_UnfinishedToElec",
                wallAlongX: true,
                center: new Vector3(-23.60f, -50.00f, 21.00f),
                clearWidth: RemanenciaFaunaHabitatBuilder.MalePassageWidth,
                clearHeight: RemanenciaFaunaHabitatBuilder.MalePassageHeight,
                wallSpanOffset: 0.65f,
                wallTopTestY: -49.00f,
                sideSolidOffset: 1.00f);

            // 2. F-P1: Supply Storage <-> Linen Room (along Z, X = -16.00, Z = 26.75, Y = -50.00)
            VerifyOrganicBreach(
                groupName: "Fauna_FP1_StorageToLinen",
                wallAlongX: false,
                center: new Vector3(-16.00f, -50.00f, 26.75f),
                clearWidth: RemanenciaFaunaHabitatBuilder.FemalePassageWidth,
                clearHeight: RemanenciaFaunaHabitatBuilder.FemalePassageHeight,
                wallSpanOffset: 0.65f,
                wallTopTestY: -49.00f,
                sideSolidOffset: 1.00f);

            // 3. F-P2: Room 201 <-> Room 202 (along X, X = -14.70, Z = 24.19, Y = -46.40)
            VerifyOrganicBreach(
                groupName: "Fauna_FP2_Room201To202",
                wallAlongX: true,
                center: new Vector3(-14.70f, -46.40f, 24.19f),
                clearWidth: RemanenciaFaunaHabitatBuilder.FemalePassageWidth,
                clearHeight: RemanenciaFaunaHabitatBuilder.FemalePassageHeight,
                wallSpanOffset: 0.65f,
                wallTopTestY: -45.40f,
                sideSolidOffset: 1.00f);

            // 4. F-P3: Room 202 <-> Room 203 (along X, X = -14.70, Z = 19.69, Y = -46.40)
            VerifyOrganicBreach(
                groupName: "Fauna_FP3_Room202To203",
                wallAlongX: true,
                center: new Vector3(-14.70f, -46.40f, 19.69f),
                clearWidth: RemanenciaFaunaHabitatBuilder.FemalePassageWidth,
                clearHeight: RemanenciaFaunaHabitatBuilder.FemalePassageHeight,
                wallSpanOffset: 0.65f,
                wallTopTestY: -45.40f,
                sideSolidOffset: 1.00f);
        }

        [Test]
        public void VerticalRoute_FR1_SpansFloorToFloorWithOrganicBreaches_AndBlocksPlayer()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            Physics.SyncTransforms();

            // Original slabs remain preserved (inactive)
            GameObject origLower = FindSceneObjectIncludingInactive("NorthWing_CeilingSlab_West");
            GameObject origUpper = FindSceneObjectIncludingInactive("WestUpper_WestWing_FloorSlab");
            Assert.IsNotNull(origLower, "Original NorthWing_CeilingSlab_West identity must remain preserved.");
            Assert.IsNotNull(origUpper, "Original WestUpper_WestWing_FloorSlab identity must remain preserved.");

            Transform chaseRoot = GameObject.Find("Fauna_FR1_VerticalChase")?.transform;
            Assert.IsNotNull(chaseRoot, "Fauna_FR1_VerticalChase root missing.");

            // No architectural metal collars / doorway trim
            foreach (Transform child in chaseRoot)
            {
                string n = child.name.ToLowerInvariant();
                Assert.IsFalse(n.Contains("collar") || n.Contains("jamb") || n.Contains("header") || n.Contains("frame"),
                    $"Artificial rim/collar object '{child.name}' must not exist on F-R1.");
            }

            // Aligned irregular slab breach patches with matching non-convex MeshColliders
            GameObject lowerBreach = chaseRoot.Find("FR1_LowerCeil_BreachPatch")?.gameObject;
            GameObject upperBreach = chaseRoot.Find("FR1_UpperFloor_BreachPatch")?.gameObject;
            Assert.IsNotNull(lowerBreach);
            Assert.IsNotNull(upperBreach);
            Assert.IsNotNull(lowerBreach.GetComponent<MeshCollider>());
            Assert.IsFalse(lowerBreach.GetComponent<MeshCollider>().convex);
            Assert.IsNotNull(upperBreach.GetComponent<MeshCollider>());
            Assert.IsFalse(upperBreach.GetComponent<MeshCollider>().convex);
            Assert.Less(Vector2.Distance(
                new Vector2(lowerBreach.transform.position.x, lowerBreach.transform.position.z),
                new Vector2(upperBreach.transform.position.x, upperBreach.transform.position.z)), 0.02f,
                "Upper and lower slab breaches must be vertically aligned.");

            // Measure irregular radial contour around upper breach via raycasts to prove non-square / organic boundary
            // Use Y = -46.46f (midpoint of upper fracture wall band, avoiding horizontal vertex seam at -46.50f)
            float[] radii = MeasureHorizontalBreachRadii(upperBreach.GetComponent<MeshCollider>(), new Vector3(RemanenciaFaunaHabitatBuilder.ChaseCenterX, -46.46f, RemanenciaFaunaHabitatBuilder.ChaseCenterZ), 12);
            float minR = radii.Min();
            float maxR = radii.Max();
            Assert.GreaterOrEqual(minR, 0.18f, "F-R1 organic slab breach must stay wide enough for female creature.");
            Assert.LessOrEqual(maxR, 0.27f, "F-R1 organic slab breach must remain small enough to block player CharacterController.");
            Assert.Greater(maxR - minR, 0.015f, "F-R1 breach perimeter must have organic radial irregularity, not a uniform square/circle.");

            // Rough inter-slab plenum liner stays tucked strictly inside plenum (no coplanar cap at -46.400 or -47.148)
            Transform roughShaft = chaseRoot.Find("FR1_InterSlab_RoughShaft");
            Assert.IsNotNull(roughShaft, "FR1_InterSlab_RoughShaft missing.");
            Bounds shaftBounds = roughShaft.GetComponent<Renderer>().bounds;
            Assert.Greater(shaftBounds.min.y, -47.05f, "Inter-slab rough shaft must not overlap lower ceiling face (-47.148).");
            Assert.Less(shaftBounds.max.y, -46.50f, "Inter-slab rough shaft must not overlap Room 201 floor (-46.400).");

            // Complete vertical sightline & clear bore from Room 201 (-45.80) all the way down to Linen Room (-49.85)
            // across both centerline and 4 cardinal 0.11m offsets (not plugged by shaft or footholds).
            Vector3[] sightOffsets =
            {
                Vector3.zero,
                new Vector3( 0.11f, 0f, 0f),
                new Vector3(-0.11f, 0f, 0f),
                new Vector3(0f, 0f,  0.11f),
                new Vector3(0f, 0f, -0.11f),
            };
            foreach (Vector3 off in sightOffsets)
            {
                Vector3 top = new Vector3(RemanenciaFaunaHabitatBuilder.ChaseCenterX, -45.80f, RemanenciaFaunaHabitatBuilder.ChaseCenterZ) + off;
                Vector3 bot = new Vector3(RemanenciaFaunaHabitatBuilder.ChaseCenterX, -49.85f, RemanenciaFaunaHabitatBuilder.ChaseCenterZ) + off;
                bool hitChase = Physics.Linecast(top, bot, out RaycastHit chaseHit, ~0, QueryTriggerInteraction.Ignore);
                Assert.IsFalse(hitChase,
                    $"F-R1 vertical sightline & bore ({off}) must stay clear down to Linen floor (hit: {(hitChase ? chaseHit.collider.name + " @ " + chaseHit.point : "none")}).");
            }

            // Complete Linen-to-Room-201 climbing route: clawed column + 10 colliding footholds spanning full 3.60 m (-50.00 -> -46.40)
            Transform climbCol = chaseRoot.Find("FR1_Linen_ClawedClimbColumn");
            Assert.IsNotNull(climbCol, "Linen clawed climbing column missing.");
            Assert.IsNotNull(climbCol.GetComponent<Collider>(), "Linen clawed climbing column must have physics Collider.");

            var footholdYs = new List<float>();
            for (int i = 0; i < 10; i++)
            {
                Transform fh = chaseRoot.Find($"FR1_ClimbFoothold_{i:D2}");
                Assert.IsNotNull(fh, $"Missing F-R1 climbing foothold FR1_ClimbFoothold_{i:D2}.");
                Collider fhCol = fh.GetComponent<Collider>();
                Assert.IsNotNull(fhCol, $"FR1_ClimbFoothold_{i:D2} must have an active Collider (not visual-only).");
                Assert.IsFalse(fhCol.isTrigger, $"FR1_ClimbFoothold_{i:D2} Collider must be solid.");
                footholdYs.Add(fhCol.bounds.center.y);
            }

            footholdYs.Sort();
            Assert.LessOrEqual(footholdYs[0], -49.55f, "First foothold must begin near Linen Room floor (-50.00).");
            Assert.GreaterOrEqual(footholdYs[0], -49.68f, "First foothold must clear player CharacterController stepOffset (0.30m) from floor -50.00.");
            Assert.GreaterOrEqual(footholdYs[footholdYs.Count - 1], -46.65f, "Top foothold must reach Room 201 breach edge (-46.40).");

            for (int i = 1; i < footholdYs.Count; i++)
            {
                float gap = footholdYs[i] - footholdYs[i - 1];
                Assert.LessOrEqual(gap, 0.42f, $"Excessive vertical gap ({gap:F3}m) between F-R1 footholds {i - 1} and {i}.");
            }
            Assert.LessOrEqual(-46.40f - footholdYs[footholdYs.Count - 1], 0.25f, "Top step to Room 201 floor must remain traversable.");

            // Actual player CharacterController (height=1.80, radius=0.28, skin=0.04, center=(0,0.90,0), stepOffset=0.30)
            // cannot fall through from Room 201 OR climb up from Linen Room.
            var ccTopGo = CreatePlayerCharacterControllerDummy("TempCC_FR1_Top", new Vector3(RemanenciaFaunaHabitatBuilder.ChaseCenterX, -46.36f, RemanenciaFaunaHabitatBuilder.ChaseCenterZ));
            var ccBotGo = CreatePlayerCharacterControllerDummy("TempCC_FR1_Bot", new Vector3(-15.25f, -49.96f, 25.10f));
            try
            {
                var ccTop = ccTopGo.GetComponent<CharacterController>();
                for (int i = 0; i < 12; i++) ccTop.Move(Vector3.down * 0.20f);
                Assert.GreaterOrEqual(ccTopGo.transform.position.y, -46.46f, "Player CharacterController must NOT fall through F-R1.");

                var ccBot = ccBotGo.GetComponent<CharacterController>();
                for (int i = 0; i < 15; i++) ccBot.Move(new Vector3(-0.08f, -0.05f, 0f));
                Assert.Less(ccBotGo.transform.position.y, -49.85f, "Player CharacterController must NOT step/climb up F-R1 from Linen Room floor.");

                ccBotGo.transform.position = new Vector3(RemanenciaFaunaHabitatBuilder.ChaseCenterX, -49.96f, RemanenciaFaunaHabitatBuilder.ChaseCenterZ);
                Physics.SyncTransforms();
                for (int i = 0; i < 25; i++) ccBot.Move(Vector3.up * 0.15f);
                Assert.Less(ccBotGo.transform.position.y, -48.90f, "Player CharacterController must NOT fit upward through F-R1 lower ceiling breach into Room 201.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ccTopGo);
                UnityEngine.Object.DestroyImmediate(ccBotGo);
            }
        }

        [Test]
        public void HabitatAnchors_All13ExistAndAreLightweight()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            Transform anchorsRoot = GameObject.Find(RemanenciaFaunaHabitatBuilder.AnchorsRootName)?.transform;
            Assert.IsNotNull(anchorsRoot, "Remanencia_Fauna_HabitatAnchors root missing.");

            string[] expectedAnchors =
            {
                "Remanencia_Fauna_MaleDen_UnfinishedBay",
                "Remanencia_Fauna_MaleTerritory_UnfinishedBay",
                "Remanencia_Fauna_MalePatrol_ServiceSpine",
                "Remanencia_Fauna_MalePatrol_MaintenanceWorkshop",
                "Remanencia_Fauna_MalePassage_M1",
                "Remanencia_Fauna_FemaleDen_SupplyStorage",
                "Remanencia_Fauna_FemaleHideout_Linen",
                "Remanencia_Fauna_FemaleHideout_Room201",
                "Remanencia_Fauna_FemaleHideout_Room203",
                "Remanencia_Fauna_FemalePassage_F1",
                "Remanencia_Fauna_FemalePassage_F2",
                "Remanencia_Fauna_FemalePassage_F3",
                "Remanencia_Fauna_FemaleVerticalChase",
            };

            foreach (string anchorName in expectedAnchors)
            {
                Transform a = anchorsRoot.Find(anchorName);
                Assert.IsNotNull(a, $"Missing habitat anchor '{anchorName}'.");
                Assert.IsNull(a.GetComponent<Renderer>(), $"Anchor '{anchorName}' must have no Renderer.");
                Assert.IsNull(a.GetComponent<Collider>(), $"Anchor '{anchorName}' must have no Collider.");
                Assert.IsNull(a.GetComponent<Rigidbody>(), $"Anchor '{anchorName}' must have no Rigidbody.");
                Assert.IsNull(a.GetComponent<Animator>(), $"Anchor '{anchorName}' must have no Animator.");
                Assert.IsNull(a.GetComponent<Light>(), $"Anchor '{anchorName}' must have no Light.");
            }
        }

        [Test]
        public void ElRimanDistalRemnant_IsSingleMesh_CalibratedWithoutFemurOrKnee_AndValidGeometry()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject legGo = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(legGo, "Hotel_Evidence_RiemannRemains missing.");
            Assert.AreEqual(0, legGo.transform.childCount, "Distal leg remnant must be a single prop without child clutter.");

            Assert.IsNull(GameObject.Find("Riemann_Cranium"));
            Assert.IsNull(GameObject.Find("Riemann_JawFragment"));
            Assert.IsNull(GameObject.Find("Riemann_RibArc_A"));
            Assert.IsNull(GameObject.Find("Riemann_DamagedBadge"));

            MeshFilter mf = legGo.GetComponent<MeshFilter>();
            MeshRenderer mr = legGo.GetComponent<MeshRenderer>();
            BoxCollider col = legGo.GetComponent<BoxCollider>();
            Assert.IsNotNull(mf);
            Assert.IsNotNull(mr);
            Assert.IsNotNull(col);
            Assert.IsTrue(col.isTrigger);
            Assert.IsNotNull(mf.sharedMesh);

            Mesh mesh = mf.sharedMesh;
            Assert.Greater(mesh.vertexCount, 400, "Distal tibia/fibula/ankle/foot mesh must have substantial anatomical detail.");
            Assert.AreEqual(mesh.vertexCount, mesh.normals.Length);

            foreach (Vector3 v in mesh.vertices)
            {
                Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
                               float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z),
                    "Mesh contains non-finite vertex.");
            }

            bool hasNonZeroNormal = false;
            foreach (Vector3 n in mesh.normals)
            {
                Assert.IsFalse(float.IsNaN(n.x) || float.IsNaN(n.y) || float.IsNaN(n.z), "Mesh contains NaN normal.");
                if (n.sqrMagnitude > 0.5f) hasNonZeroNormal = true;
            }
            Assert.IsTrue(hasNonZeroNormal, "Mesh normals must be populated.");

            // Calibrated dimensions against El Riman NPC geometry (no femur / patella / knee -> compact carryable distal remnant)
            Vector3 size = mesh.bounds.size;
            Assert.Greater(size.z, 0.22f, "Must retain distal tibia/fibula + ankle/calcaneus span.");
            Assert.Less(size.z, 0.38f, "Femur & knee must be absent (must NOT be full ~0.90m leg).");
            Assert.Greater(size.y, 0.14f, "Dorsal foot arch / metatarsals + phalanges must have coherent height.");
            Assert.Less(size.y, 0.24f);
            Assert.Greater(size.x, 0.08f, "Must preserve forefoot width across 5 metatarsals.");
            Assert.Less(size.x, 0.22f);

            // Collider must fit the shortened remnant (not old 1.15m oversized box)
            Assert.Less(col.size.z, 0.48f, "Collider must be fitted to shortened distal remnant.");

            // Verify global preservation invariants in the same open scene
            Assert.AreEqual(18, UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
            Assert.IsNotNull(GameObject.Find("Housekeeping_SurveillanceConsole"));
            Assert.IsNotNull(GameObject.Find("ElRiman_AbandonedLeftShoe"));
            Assert.IsNotNull(GameObject.Find("NorthWing_FutureAnchor_WestFrameTop"));
            Assert.IsNotNull(GameObject.Find("WestAnnex_Unfinished_SealedWestFrame_Header"));
            Assert.IsNotNull(GameObject.Find("WestUpper_FutureRoom205Bay_SealedFrame_Header"));
        }

        [Test]
        public void ElRimanDistalRemnant_DirectExaminationIsIdempotent_PersistsOnReload_AndSurvivesPropRelocation()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject legGo = GameObject.Find("Hotel_Evidence_RiemannRemains");
            Assert.IsNotNull(legGo);
            var interactable = legGo.GetComponent<RemanenciaPrimaryClueInteractable>();
            Assert.IsNotNull(interactable);
            Assert.AreEqual(ProgressionIds.ClueRemanenciaHotelRiemannRemains06, interactable.EvidenceId);

            string tempDir = Path.Combine(Path.GetTempPath(), "mvc_fauna_leg_persist_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            Vector3 origPos = legGo.transform.position;

            try
            {
                var svc = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
                PlayerProgressionService.SetSharedForTesting(svc);

                // Direct leg examination records exact ID idempotently
                interactable.OpenInspection();
                Assert.IsTrue(interactable.CompleteLegExamination(recordToProgression: false));
                Assert.IsTrue(interactable.HasCompletedExamination);
                Assert.IsTrue(svc.RecordEvidenceInspected(interactable.EvidenceId), "First recording must return true.");
                Assert.IsFalse(svc.RecordEvidenceInspected(interactable.EvidenceId), "Repeated recording must be idempotent (false).");

                // Save/load persistence verification
                var reloaded = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
                Assert.IsTrue(reloaded.CurrentData.permanent.discoveredEvidenceIds.Contains(ProgressionIds.ClueRemanenciaHotelRiemannRemains06),
                    "Recorded leg evidence must persist across save/load.");

                // Moving physical leg prop to another hideout must NEVER erase recorded discovery or examination state
                legGo.transform.position = new Vector3(-14.50f, -46.40f, 26.20f);
                Assert.IsTrue(interactable.HasCompletedExamination);
                Assert.IsTrue(reloaded.CurrentData.permanent.discoveredEvidenceIds.Contains(ProgressionIds.ClueRemanenciaHotelRiemannRemains06));
            }
            finally
            {
                legGo.transform.position = origPos;
                PlayerProgressionService.ResetSharedForTesting();
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        private static void VerifyOrganicBreach(
            string groupName,
            bool wallAlongX,
            Vector3 center,
            float clearWidth,
            float clearHeight,
            float wallSpanOffset,
            float wallTopTestY,
            float sideSolidOffset)
        {
            Transform group = GameObject.Find(groupName)?.transform;
            Assert.IsNotNull(group, $"Missing breach group '{groupName}'.");

            // 1. Confirm ZERO architectural doorway frame / jamb / header / collar objects remain
            foreach (Transform child in group)
            {
                string n = child.name.ToLowerInvariant();
                Assert.IsFalse(
                    n.Contains("jamb") || n.Contains("header") || n.Contains("frame") ||
                    n.Contains("trim") || n.Contains("collar") || n.Contains("threshold") ||
                    n.Contains("lintel") || n.Contains("subfloorwall"),
                    $"Architectural doorway or coplanar subfloor object '{child.name}' must not exist on organic breach '{groupName}'.");
            }

            Transform patch = group.Find($"{groupName}_BreachPatch");
            Assert.IsNotNull(patch, $"Missing procedural breach patch '{groupName}_BreachPatch'.");
            MeshFilter patchMf = patch.GetComponent<MeshFilter>();
            Assert.IsNotNull(patchMf?.sharedMesh);
            foreach (Vector3 v in patchMf.sharedMesh.vertices)
            {
                Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z),
                    $"{groupName}_BreachPatch contains NaN vertex.");
            }
            Assert.IsFalse(float.IsNaN(patchMf.sharedMesh.bounds.center.x) || float.IsInfinity(patchMf.sharedMesh.bounds.extents.x),
                $"{groupName}_BreachPatch has invalid mesh bounds.");
            MeshCollider mc = patch.GetComponent<MeshCollider>();
            Assert.IsNotNull(mc, $"{groupName}_BreachPatch must have MeshCollider.");
            Assert.IsFalse(mc.convex, $"{groupName}_BreachPatch MeshCollider must be non-convex to match jagged opening.");

            // 2. Creature clearance through core & asymmetric opening boundary check
            Vector3 dir = wallAlongX ? Vector3.forward : Vector3.right;
            Vector3 tangent = wallAlongX ? Vector3.right : Vector3.forward;
            float crawlY = center.y + clearHeight * 0.42f;

            Vector3 corePt = new Vector3(center.x, crawlY, center.z);
            Assert.IsFalse(Physics.Linecast(corePt - dir * wallSpanOffset, corePt + dir * wallSpanOffset, ~0, QueryTriggerInteraction.Ignore),
                $"{groupName} center must be clear at creature crawl height.");

            // Measure roof height across lateral probes to confirm asymmetrical uneven contour (not flat header)
            float[] heights = new float[5];
            for (int k = 0; k < 5; k++)
            {
                float lat = Mathf.Lerp(-clearWidth * 0.34f, clearWidth * 0.34f, k / 4f);
                Vector3 probeOrigin = new Vector3(center.x, center.y + 0.08f, center.z) + tangent * lat;
                bool hitRoof = Physics.Raycast(probeOrigin, Vector3.up, out RaycastHit roofHit, 1.50f, ~0, QueryTriggerInteraction.Ignore);
                Assert.IsTrue(hitRoof, $"{groupName} probe {k} must hit excavated ceiling above breach.");
                heights[k] = roofHit.point.y - center.y;
                Assert.GreaterOrEqual(heights[k], clearHeight * 0.65f, $"{groupName} lateral probe {k} unexpectedly pinched.");
            }
            Assert.Greater(heights.Max() - heights.Min(), 0.025f,
                $"{groupName} breach ceiling profile must be organic and uneven, not a flat horizontal doorway header.");

            // 3. Solid surrounding wall sections (above + flanking left/right)
            Vector3 topCenter = new Vector3(center.x, wallTopTestY, center.z);
            Assert.IsTrue(Physics.Linecast(topCenter - dir * wallSpanOffset, topCenter + dir * wallSpanOffset, ~0, QueryTriggerInteraction.Ignore),
                $"{groupName} wall above breach must be solid.");

            Vector3 leftPt = new Vector3(center.x, wallTopTestY, center.z) - tangent * sideSolidOffset;
            Vector3 rightPt = new Vector3(center.x, wallTopTestY, center.z) + tangent * sideSolidOffset;
            Assert.IsTrue(Physics.Linecast(leftPt - dir * wallSpanOffset, leftPt + dir * wallSpanOffset, ~0, QueryTriggerInteraction.Ignore),
                $"{groupName} flanking wall (neg side) must be solid.");
            Assert.IsTrue(Physics.Linecast(rightPt - dir * wallSpanOffset, rightPt + dir * wallSpanOffset, ~0, QueryTriggerInteraction.Ignore),
                $"{groupName} flanking wall (pos side) must be solid.");

            // 4. Actual player CharacterController blocked from BOTH directions
            AssertPlayerBlockedThrough(center - dir * 0.85f, center + dir * 0.85f, $"{groupName}_DirA");
            AssertPlayerBlockedThrough(center + dir * 0.85f, center - dir * 0.85f, $"{groupName}_DirB");
        }

        private static float[] MeasureHorizontalBreachRadii(MeshCollider breachCollider, Vector3 origin, int rays)
        {
            var radii = new float[rays];
            for (int i = 0; i < rays; i++)
            {
                float ang = ((i + 0.5f) / rays) * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                bool hit = breachCollider.Raycast(new Ray(origin, d), out RaycastHit info, 1.0f);
                Assert.IsTrue(hit, $"Expected F-R1 breach rim collider along ray {i}.");
                radii[i] = info.distance;
            }
            return radii;
        }

        private static GameObject CreatePlayerCharacterControllerDummy(string name, Vector3 worldPos)
        {
            var dummy = new GameObject(name);
            var cc = dummy.AddComponent<CharacterController>();
            cc.height = 1.80f;
            cc.radius = 0.28f;
            cc.skinWidth = 0.04f;
            cc.center = new Vector3(0f, 0.90f, 0f);
            cc.stepOffset = 0.30f;
            cc.slopeLimit = 45f;
            dummy.transform.position = worldPos;
            Physics.SyncTransforms();
            return dummy;
        }

        private static void AssertPlayerBlockedThrough(Vector3 start, Vector3 target, string label)
        {
            var dummy = CreatePlayerCharacterControllerDummy($"TempCC_{label}", new Vector3(start.x, start.y + 0.04f, start.z));
            var cc = dummy.GetComponent<CharacterController>();

            try
            {
                Vector3 dir = (new Vector3(target.x, 0f, target.z) - new Vector3(start.x, 0f, start.z)).normalized;
                for (int i = 0; i < 18; i++)
                {
                    cc.Move(dir * 0.12f);
                }
                float distToTarget = Vector2.Distance(
                    new Vector2(dummy.transform.position.x, dummy.transform.position.z),
                    new Vector2(target.x, target.z));
                Assert.Greater(distToTarget, 0.45f, $"Player CharacterController must NOT pass through animal-only breach {label}.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dummy);
            }
        }

        private static GameObject FindSceneObjectIncludingInactive(string name)
        {
            foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t.name == name && t.gameObject.scene.IsValid())
                {
                    return t.gameObject;
                }
            }
            return null;
        }
    }
}
