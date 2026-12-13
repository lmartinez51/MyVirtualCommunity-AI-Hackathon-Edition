using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent Editor builder for Implementation 07.43A (Revised):
    ///   - 4 organic, asymmetrical gnawed/clawed horizontal breaches (M-P1, F-P1, F-P2, F-P3)
    ///     replacing miniature architectural doorways, with matching non-convex MeshColliders.
    ///   - F-R1 Complete Vertical Female Service Route spanning all 3.60 m from Linen Room
    ///     (Y = -50.000) to Room 201 (Y = -46.400) via irregular organic slab breaches, a rough
    ///     inter-slab shaft liner, a clawed Linen wall climbing column, and 10 staggered footholds.
    ///   - 13 lightweight habitat &amp; route Transform anchors under Remanencia_Fauna_HabitatAnchors.
    ///   - Invokes PrimaryHotelEvidenceMigration.MigrateInOpenScene for El Riman's partial distal leg remnant.
    /// </summary>
    public static class RemanenciaFaunaHabitatBuilder
    {
        public const string HabitatInfraRootName = "Remanencia_Fauna_HabitatInfra";
        public const string AnchorsRootName = "Remanencia_Fauna_HabitatAnchors";

        // Centralized, editable animal-only passage clearance targets (too small for player CC radius 0.28m / height 1.80m)
        public const float MalePassageWidth = 0.60f;
        public const float MalePassageHeight = 0.46f;
        public const float FemalePassageWidth = 0.46f;
        public const float FemalePassageHeight = 0.36f;

        // Horizontal patch padding around the clear bore so jagged concrete spall merges cleanly into solid walls
        private const float BreachPatchSidePad = 0.24f;
        private const float BreachPatchTopPad = 0.24f;

        // F-R1 Vertical Chase alignment
        public const float ChaseCenterX = -15.30f;
        public const float ChaseCenterZ = 25.10f;
        public const float ChaseClearRadius = 0.205f; // ~0.41-0.46 m organic bore: clears female, keeps sightline open, blocks 0.56-0.64 m player CC
        public const float ChaseSlabPatchHalfSize = 0.40f; // 0.80 x 0.80 m split opening filled by organic slab breach mesh

        [MenuItem("My Virtual Community/Remanencia/Migrate 07.43A Fauna Habitat & Skeletal Leg Evidence")]
        public static void MigrateFaunaHabitatAndLegEvidenceAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {BackroomsLevel1Builder.ScenePath}.");
            }

            MigrateInOpenScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, BackroomsLevel1Builder.ScenePath))
            {
                throw new InvalidOperationException($"Failed to save {BackroomsLevel1Builder.ScenePath}.");
            }

            CriticalEmissiveMaterialsHardening.EnsureCriticalEmissiveMaterials();
            Debug.Log("[RemanenciaFaunaHabitatBuilder] 07.43A (Revised) Organic Fauna Breaches, F-R1 Route & Distal Skeletal Remnant migrated and saved cleanly.");
        }

        public static void MigrateInOpenScene(Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, BackroomsLevel1Builder.ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Refusing migration outside {BackroomsLevel1Builder.ScenePath}.");
            }

            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            if (root == null) throw new InvalidOperationException("BackroomsLevel1_Root not found.");
            Transform shell = root.transform.Find("Backrooms_Architecture");
            if (shell == null) throw new InvalidOperationException("Backrooms_Architecture not found.");

            ExpansionMaterials mats = RemanenciaHotelExpansionShared.LoadSharedMaterials();
            Material fracturedMat = RemanenciaFaunaBreachMeshGenerator.GetOrCreateFracturedConcreteMaterial();
            Transform infraRoot = RemanenciaHotelExpansionShared.EnsureSubgroup(shell, HabitatInfraRootName);

            // 1. M-P1: Unfinished Bay <-> Electrical/Mechanical Room (WestAnnex_WestBays_DividerZ at Z = 21.00, X = -23.60)
            BuildOrganicBreachX(
                shell, infraRoot,
                wallParentPath: $"{WestServiceAnnexBuilder.RootName}/WestAnnex_ElectricalMechanicalRoom",
                targetWallName: "WestAnnex_WestBays_DividerZ",
                prefix: "Fauna_MP1_UnfinishedToElec",
                minX: WestServiceAnnexBuilder.AnnexMinX,
                maxX: WestServiceAnnexBuilder.WestCorrWallMinX,
                minZ: WestServiceAnnexBuilder.WestRoomsMidPartitionZ - WestServiceAnnexBuilder.WallT * 0.5f,
                maxZ: WestServiceAnnexBuilder.WestRoomsMidPartitionZ + WestServiceAnnexBuilder.WallT * 0.5f,
                breachCenterX: -23.60f,
                clearWidth: MalePassageWidth,
                clearHeight: MalePassageHeight,
                floorY: WestServiceAnnexBuilder.FloorY,
                botY: WestServiceAnnexBuilder.FloorY,
                topY: WestServiceAnnexBuilder.CeilingY,
                seed: 101,
                mats: mats,
                fracturedMat: fracturedMat);

            // 2. F-P1: Supply Storage <-> Housekeeping Linen Room (WestAnnex_UtilityPortal_WallNorth at X = -16.00, Z = +26.75; clears Supply Storage divider nib at Z=25.90..26.08)
            BuildOrganicBreachZ(
                shell, infraRoot,
                wallParentPath: $"{WestServiceAnnexBuilder.RootName}/WestAnnex_UtilityPortal",
                targetWallName: "WestAnnex_UtilityPortal_WallNorth",
                prefix: "Fauna_FP1_StorageToLinen",
                minX: WestServiceAnnexBuilder.PortalWallMinX,
                maxX: WestServiceAnnexBuilder.PortalWallMaxX,
                minZ: WestServiceAnnexBuilder.PortalMaxZ,
                maxZ: 34.065f,
                breachCenterZ: 26.75f,
                clearWidth: FemalePassageWidth,
                clearHeight: FemalePassageHeight,
                floorY: WestServiceAnnexBuilder.FloorY,
                botY: WestServiceAnnexBuilder.FloorY,
                topY: WestServiceAnnexBuilder.CeilingY,
                seed: 202,
                baseboardWest: false,
                baseboardEast: true,
                mats: mats,
                fracturedMat: fracturedMat);

            // 3. F-P2: Room 201 <-> Room 202 (WestUpper_Room201_DividerS at Z = 24.08..24.30, X = -14.70)
            BuildOrganicBreachX(
                shell, infraRoot,
                wallParentPath: $"{WestUpperGuestWingBuilder.RootName}/WestUpper_GuestRooms_201_204",
                targetWallName: "WestUpper_Room201_DividerS",
                prefix: "Fauna_FP2_Room201To202",
                minX: WestUpperGuestWingBuilder.WestRoomsInnerMinX,
                maxX: WestUpperGuestWingBuilder.CorridorWallWMinX,
                minZ: 24.080f,
                maxZ: 24.300f,
                breachCenterX: -14.70f,
                clearWidth: FemalePassageWidth,
                clearHeight: FemalePassageHeight,
                floorY: WestUpperGuestWingBuilder.FloorY,
                botY: WestUpperGuestWingBuilder.SlabBottomY,
                topY: WestUpperGuestWingBuilder.CeilingSoffitY,
                seed: 303,
                mats: mats,
                fracturedMat: fracturedMat);

            // 4. F-P3: Room 202 <-> Room 203 (WestUpper_Room202_DividerS at Z = 19.58..19.80, X = -14.70)
            BuildOrganicBreachX(
                shell, infraRoot,
                wallParentPath: $"{WestUpperGuestWingBuilder.RootName}/WestUpper_GuestRooms_201_204",
                targetWallName: "WestUpper_Room202_DividerS",
                prefix: "Fauna_FP3_Room202To203",
                minX: WestUpperGuestWingBuilder.WestRoomsInnerMinX,
                maxX: WestUpperGuestWingBuilder.CorridorWallWMinX,
                minZ: 19.580f,
                maxZ: 19.800f,
                breachCenterX: -14.70f,
                clearWidth: FemalePassageWidth,
                clearHeight: FemalePassageHeight,
                floorY: WestUpperGuestWingBuilder.FloorY,
                botY: WestUpperGuestWingBuilder.SlabBottomY,
                topY: WestUpperGuestWingBuilder.CeilingSoffitY,
                seed: 404,
                mats: mats,
                fracturedMat: fracturedMat);

            // 5. F-R1: Complete Vertical Female Route (Linen floor -50.000 <-> Room 201 floor -46.400)
            BuildVerticalFemaleChase(shell, RemanenciaHotelExpansionShared.EnsureSubgroup(infraRoot, "Fauna_FR1_VerticalChase"), mats, fracturedMat);

            // 6. 13 lightweight habitat & route anchors
            BuildHabitatAnchors(RemanenciaHotelExpansionShared.EnsureSubgroup(root.transform, AnchorsRootName));

            // 7. Replace El Riman's remains prop with partial distal skeletal left leg remnant
            PrimaryHotelEvidenceMigration.MigrateInOpenScene(scene);

            Physics.SyncTransforms();
        }

        private static void BuildOrganicBreachX(
            Transform shell,
            Transform infraRoot,
            string wallParentPath,
            string targetWallName,
            string prefix,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float breachCenterX,
            float clearWidth,
            float clearHeight,
            float floorY,
            float botY,
            float topY,
            int seed,
            ExpansionMaterials mats,
            Material fracturedMat)
        {
            Transform wallParent = shell.Find(wallParentPath);
            if (wallParent != null)
            {
                DisableWallAndBaseboards(wallParent, targetWallName);
            }

            Transform group = RemanenciaHotelExpansionShared.EnsureSubgroup(infraRoot, prefix);
            ClearAllChildren(group);

            float patchHalfW = clearWidth * 0.5f + BreachPatchSidePad;
            float patchMinX = breachCenterX - patchHalfW;
            float patchMaxX = breachCenterX + patchHalfW;
            float patchHeightY = clearHeight + BreachPatchTopPad;
            float patchTopY = floorY + patchHeightY;
            float wallT = maxZ - minZ;
            float cz = (minZ + maxZ) * 0.5f;
            float renderBotY = Mathf.Max(botY, floorY);
            Vector3 origMin = new Vector3(minX, botY, minZ);
            Vector3 origSize = new Vector3(maxX - minX, topY - botY, maxZ - minZ);

            // Flanking solid wall segments (UV-matched to intact wall; renderBotY avoids floor slab overlap;
            // baseboards stop cleanly 0.12 m shy of breach edge — no frame/jamb)
            if (patchMinX - minX > 0.02f)
            {
                AttachUvMatchedWallBox(
                    group, $"{prefix}_WallWest",
                    minX, patchMinX, renderBotY, topY, minZ, maxZ,
                    origMin, origSize, mats.WallConcrete);
                PlacePartialBaseboardsX(group, $"{prefix}_BaseW", minX, Mathf.Max(minX, patchMinX - 0.12f), minZ, maxZ, floorY, mats.BaseboardConcrete);
            }

            if (maxX - patchMaxX > 0.02f)
            {
                AttachUvMatchedWallBox(
                    group, $"{prefix}_WallEast",
                    patchMaxX, maxX, renderBotY, topY, minZ, maxZ,
                    origMin, origSize, mats.WallConcrete);
                PlacePartialBaseboardsX(group, $"{prefix}_BaseE", Mathf.Min(maxX, patchMaxX + 0.12f), maxX, minZ, maxZ, floorY, mats.BaseboardConcrete);
            }

            if (topY - patchTopY > 0.02f)
            {
                AttachUvMatchedWallBox(
                    group, $"{prefix}_WallAbove",
                    patchMinX, patchMaxX, patchTopY, topY, minZ, maxZ,
                    origMin, origSize, mats.WallConcrete);
            }

            // Procedural irregular breach mesh + matching non-convex MeshCollider (UV-matched to intact wall)
            Mesh breachMesh = RemanenciaFaunaBreachMeshGenerator.GetOrCreateHorizontalWallBreachMesh(
                $"M_Remanencia_{prefix}_Breach",
                wallAlongX: true,
                patchWidthU: patchHalfW * 2f,
                patchHeightY: patchHeightY,
                wallThickness: wallT,
                clearWidth: clearWidth,
                clearHeight: clearHeight,
                seed: seed,
                patchOriginU: breachCenterX,
                patchOriginY: floorY,
                origMinU: minX,
                origLenU: maxX - minX,
                origMinY: botY,
                origLenY: topY - botY);

            AttachBreachMeshObject(
                group, $"{prefix}_BreachPatch",
                new Vector3(breachCenterX, floorY, cz),
                breachMesh,
                new[] { mats.WallConcrete, fracturedMat });

            // Restrained small fractured rubble chips outside crawl centerline
            PlaceBreachRubbleX(group, prefix, breachCenterX, floorY, cz, clearWidth, wallT, seed, fracturedMat);
        }

        private static void BuildOrganicBreachZ(
            Transform shell,
            Transform infraRoot,
            string wallParentPath,
            string targetWallName,
            string prefix,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float breachCenterZ,
            float clearWidth,
            float clearHeight,
            float floorY,
            float botY,
            float topY,
            int seed,
            bool baseboardWest,
            bool baseboardEast,
            ExpansionMaterials mats,
            Material fracturedMat)
        {
            Transform wallParent = shell.Find(wallParentPath);
            if (wallParent != null)
            {
                DisableWallAndBaseboards(wallParent, targetWallName);
            }

            Transform group = RemanenciaHotelExpansionShared.EnsureSubgroup(infraRoot, prefix);
            ClearAllChildren(group);

            float patchHalfW = clearWidth * 0.5f + BreachPatchSidePad;
            float patchMinZ = breachCenterZ - patchHalfW;
            float patchMaxZ = breachCenterZ + patchHalfW;
            float patchHeightY = clearHeight + BreachPatchTopPad;
            float patchTopY = floorY + patchHeightY;
            float wallT = maxX - minX;
            float cx = (minX + maxX) * 0.5f;
            float renderBotY = Mathf.Max(botY, floorY);
            Vector3 origMin = new Vector3(minX, botY, minZ);
            Vector3 origSize = new Vector3(maxX - minX, topY - botY, maxZ - minZ);

            if (patchMinZ - minZ > 0.02f)
            {
                AttachUvMatchedWallBox(
                    group, $"{prefix}_WallSouth",
                    minX, maxX, renderBotY, topY, minZ, patchMinZ,
                    origMin, origSize, mats.WallConcrete);
                PlacePartialBaseboardsZ(group, $"{prefix}_BaseS", minX, maxX, minZ, Mathf.Max(minZ, patchMinZ - 0.12f), floorY, mats.BaseboardConcrete, baseboardWest, baseboardEast);
            }

            if (maxZ - patchMaxZ > 0.02f)
            {
                AttachUvMatchedWallBox(
                    group, $"{prefix}_WallNorth",
                    minX, maxX, renderBotY, topY, patchMaxZ, maxZ,
                    origMin, origSize, mats.WallConcrete);
                PlacePartialBaseboardsZ(group, $"{prefix}_BaseN", minX, maxX, Mathf.Min(maxZ, patchMaxZ + 0.12f), maxZ, floorY, mats.BaseboardConcrete, baseboardWest, baseboardEast);
            }

            if (topY - patchTopY > 0.02f)
            {
                AttachUvMatchedWallBox(
                    group, $"{prefix}_WallAbove",
                    minX, maxX, patchTopY, topY, patchMinZ, patchMaxZ,
                    origMin, origSize, mats.WallConcrete);
            }

            Mesh breachMesh = RemanenciaFaunaBreachMeshGenerator.GetOrCreateHorizontalWallBreachMesh(
                $"M_Remanencia_{prefix}_Breach",
                wallAlongX: false,
                patchWidthU: patchHalfW * 2f,
                patchHeightY: patchHeightY,
                wallThickness: wallT,
                clearWidth: clearWidth,
                clearHeight: clearHeight,
                seed: seed,
                patchOriginU: breachCenterZ,
                patchOriginY: floorY,
                origMinU: minZ,
                origLenU: maxZ - minZ,
                origMinY: botY,
                origLenY: topY - botY);

            AttachBreachMeshObject(
                group, $"{prefix}_BreachPatch",
                new Vector3(cx, floorY, breachCenterZ),
                breachMesh,
                new[] { mats.WallConcrete, fracturedMat });

            PlaceBreachRubbleZ(group, prefix, cx, floorY, breachCenterZ, clearWidth, wallT, seed, fracturedMat);
        }

        private static void BuildVerticalFemaleChase(
            Transform shell,
            Transform group,
            ExpansionMaterials mats,
            Material fracturedMat)
        {
            ClearAllChildren(group);

            float holeMinX = ChaseCenterX - ChaseSlabPatchHalfSize; // -15.70f
            float holeMaxX = ChaseCenterX + ChaseSlabPatchHalfSize; // -14.90f
            float holeMinZ = ChaseCenterZ - ChaseSlabPatchHalfSize; // +24.70f
            float holeMaxZ = ChaseCenterZ + ChaseSlabPatchHalfSize; // +25.50f

            // 1. Split NorthWing_CeilingSlab_West (search including inactive on idempotent reruns) + fill with UV-matched organic breach mesh
            GameObject lowerCeil = FindSceneObjectIncludingInactive("NorthWing_CeilingSlab_West");
            if (lowerCeil != null)
            {
                Vector3 lcPos = lowerCeil.transform.position;
                Vector3 lcScale = lowerCeil.transform.localScale;
                SplitSlabAroundHole(lowerCeil, group, "FR1_LowerCeil", holeMinX, holeMaxX, holeMinZ, holeMaxZ, mats.CeilingSoffit);
                Mesh lowerBreachMesh = RemanenciaFaunaBreachMeshGenerator.GetOrCreateSlabBreachMesh(
                    "M_Remanencia_FR1_LowerCeilBreach",
                    ChaseSlabPatchHalfSize * 2f,
                    ChaseSlabPatchHalfSize * 2f,
                    lcScale.y,
                    ChaseClearRadius,
                    seed: 505,
                    patchCenterX: ChaseCenterX,
                    patchCenterZ: ChaseCenterZ,
                    origMinX: lcPos.x - lcScale.x * 0.5f,
                    origLenX: lcScale.x,
                    origMinZ: lcPos.z - lcScale.z * 0.5f,
                    origLenZ: lcScale.z);
                AttachBreachMeshObject(
                    group, "FR1_LowerCeil_BreachPatch",
                    new Vector3(ChaseCenterX, lcPos.y, ChaseCenterZ),
                    lowerBreachMesh,
                    new[] { mats.CeilingSoffit, fracturedMat });
            }

            // 2. Split WestUpper_WestWing_FloorSlab around the aligned 0.80 x 0.80 m patch + UV-matched organic breach mesh (NO metal collar!)
            Transform upperCorr = shell.Find($"{WestUpperGuestWingBuilder.RootName}/WestUpper_MainCorridor");
            if (upperCorr != null)
            {
                Transform upperFloor = upperCorr.Find("WestUpper_WestWing_FloorSlab");
                if (upperFloor != null)
                {
                    Vector3 ufPos = upperFloor.position;
                    Vector3 ufScale = upperFloor.localScale;
                    SplitSlabAroundHole(upperFloor.gameObject, group, "FR1_UpperFloor", holeMinX, holeMaxX, holeMinZ, holeMaxZ, mats.FloorConcrete);
                    Mesh upperBreachMesh = RemanenciaFaunaBreachMeshGenerator.GetOrCreateSlabBreachMesh(
                        "M_Remanencia_FR1_UpperFloorBreach",
                        ChaseSlabPatchHalfSize * 2f,
                        ChaseSlabPatchHalfSize * 2f,
                        ufScale.y,
                        ChaseClearRadius,
                        seed: 506,
                        patchCenterX: ChaseCenterX,
                        patchCenterZ: ChaseCenterZ,
                        origMinX: ufPos.x - ufScale.x * 0.5f,
                        origLenX: ufScale.x,
                        origMinZ: ufPos.z - ufScale.z * 0.5f,
                        origLenZ: ufScale.z);
                    AttachBreachMeshObject(
                        group, "FR1_UpperFloor_BreachPatch",
                        new Vector3(ChaseCenterX, ufPos.y, ChaseCenterZ),
                        upperBreachMesh,
                        new[] { mats.FloorConcrete, fracturedMat });
                }
            }

            // 3. Wide hollowed inter-slab plenum cavity liner tucked 8 mm inside the slabs (-46.956 .. -46.592)
            //    so Room 201 floor (-46.400) & Linen ceiling (-47.148) have zero Z-fighting and open straight through below.
            float shaftBotY = -46.956f;
            float shaftTopY = -46.592f;
            Mesh shaftMesh = RemanenciaFaunaBreachMeshGenerator.GetOrCreateRoughShaftMesh(
                "M_Remanencia_FR1_InterSlabShaft",
                heightY: shaftTopY - shaftBotY,
                innerClearRadius: 0.295f,
                outerRadius: 0.365f,
                seed: 507);
            AttachBreachMeshObject(
                group, "FR1_InterSlab_RoughShaft",
                new Vector3(ChaseCenterX, shaftBotY, ChaseCenterZ),
                shaftMesh,
                new[] { fracturedMat });

            // 4. Lower climbing route inside Linen Room spanning Floor (-50.000) to Lower Ceiling (-47.148)
            // Anchored against Linen Room West wall (inner face X = -15.870) at Z = 25.10, keeping F-P1 (Z=26.75) & room clear.
            float linenWallInnerX = WestUpperGuestWingBuilder.WestRoomsInnerMinX; // -15.870f
            float lowerFloorY = BackroomsLevel1Builder.BaseY; // -50.000f
            Mesh climbColMesh = RemanenciaFaunaBreachMeshGenerator.GetOrCreateClawedClimbColumnMesh(
                "M_Remanencia_FR1_LinenClimbColumn",
                heightY: -47.148f - lowerFloorY,
                widthZ: 0.64f,
                depthX: 0.21f,
                seed: 508);
            AttachBreachMeshObject(
                group, "FR1_Linen_ClawedClimbColumn",
                new Vector3(linenWallInnerX, lowerFloorY, ChaseCenterZ),
                climbColMesh,
                new[] { fracturedMat });

            // 5. 10 staggered fractured-concrete climbing footholds with active physics Colliders spanning all 3.60 m.
            //    Upper 3 footholds are recessed into the wider plenum cavity (radius ~0.235-0.240m) so the vertical
            //    sightline between Room 201 and Linen Room stays completely open.
            var footholds = new (Vector3 pos, Vector3 size, int seed)[]
            {
                // Lower wall / Linen crevice ascent (7 projections)
                (new Vector3(-15.67f, -49.65f, 24.92f), new Vector3(0.15f, 0.065f, 0.19f), 601),
                (new Vector3(-15.65f, -49.30f, 25.27f), new Vector3(0.15f, 0.065f, 0.18f), 602),
                (new Vector3(-15.66f, -48.94f, 24.91f), new Vector3(0.16f, 0.070f, 0.19f), 603),
                (new Vector3(-15.64f, -48.58f, 25.26f), new Vector3(0.15f, 0.065f, 0.18f), 604),
                (new Vector3(-15.63f, -48.22f, 24.93f), new Vector3(0.16f, 0.068f, 0.19f), 605),
                (new Vector3(-15.58f, -47.86f, 25.25f), new Vector3(0.15f, 0.065f, 0.18f), 606),
                (new Vector3(-15.52f, -47.50f, 24.96f), new Vector3(0.15f, 0.065f, 0.19f), 607),
                // Inter-slab recessed plenum pockets (stay well outside clear R=0.18m sightline)
                (new Vector3(ChaseCenterX + 0.235f, -47.16f, ChaseCenterZ + 0.05f),  new Vector3(0.075f, 0.048f, 0.12f), 608),
                (new Vector3(ChaseCenterX - 0.240f, -46.87f, ChaseCenterZ - 0.04f),  new Vector3(0.075f, 0.048f, 0.12f), 609),
                (new Vector3(ChaseCenterX + 0.04f,  -46.61f, ChaseCenterZ - 0.235f), new Vector3(0.12f,  0.048f, 0.075f), 610),
            };

            for (int i = 0; i < footholds.Length; i++)
            {
                var fh = footholds[i];
                Mesh fhMesh = RemanenciaFaunaBreachMeshGenerator.GetOrCreateOrganicFootholdMesh(
                    $"M_Remanencia_FR1_Foothold_{i:D2}",
                    fh.size.x, fh.size.y, fh.size.z, fh.seed);

                var go = new GameObject($"FR1_ClimbFoothold_{i:D2}");
                go.transform.SetParent(group, false);
                go.transform.position = fh.pos;
                go.transform.rotation = Quaternion.identity;

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = fhMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = fracturedMat;
                var col = go.AddComponent<MeshCollider>();
                col.sharedMesh = fhMesh;
                col.convex = true;
                col.isTrigger = false;
            }

            // 6. Subtle non-colliding concrete chips below Linen climb base & beside Room 201 breach rim
            for (int d = 0; d < 4; d++)
            {
                float sz = 0.045f + 0.025f * ((d % 3) * 0.5f);
                Mesh chipMesh = RemanenciaFaunaBreachMeshGenerator.GetOrCreateRubbleChunkMesh($"M_Remanencia_FR1_Chip_{d}", sz, 700 + d);
                AttachVisualProp(
                    group, $"FR1_Linen_Debris_{d}",
                    new Vector3(-15.72f + d * 0.09f, lowerFloorY + sz * 0.22f, 24.84f + (d % 2) * 0.46f),
                    Quaternion.Euler(0f, d * 67f, 0f),
                    chipMesh, fracturedMat);
            }

            Vector3[] upperChips =
            {
                new Vector3(ChaseCenterX - 0.28f, shaftTopY + 0.012f, ChaseCenterZ + 0.21f),
                new Vector3(ChaseCenterX + 0.26f, shaftTopY + 0.010f, ChaseCenterZ - 0.22f),
                new Vector3(ChaseCenterX + 0.22f, shaftTopY + 0.014f, ChaseCenterZ + 0.27f),
            };
            for (int d = 0; d < upperChips.Length; d++)
            {
                Mesh chipMesh = RemanenciaFaunaBreachMeshGenerator.GetOrCreateRubbleChunkMesh($"M_Remanencia_FR1_UpperChip_{d}", 0.045f, 750 + d);
                AttachVisualProp(
                    group, $"FR1_Upper_Debris_{d}",
                    upperChips[d],
                    Quaternion.Euler(0f, d * 105f, 0f),
                    chipMesh, fracturedMat);
            }
        }

        private static void PlacePartialBaseboardsX(Transform group, string namePrefix, float minX, float maxX, float minZ, float maxZ, float floorY, Material baseMat)
        {
            float sx = maxX - minX;
            if (sx < 0.04f || baseMat == null) return;
            float baseY = floorY + 0.060f;
            float cx = (minX + maxX) * 0.5f;
            RemanenciaHotelExpansionShared.EnsureBox(group, $"{namePrefix}_N", new Vector3(cx, baseY, maxZ + 0.012f), Quaternion.identity, new Vector3(sx, 0.12f, 0.024f), baseMat, false);
            RemanenciaHotelExpansionShared.EnsureBox(group, $"{namePrefix}_S", new Vector3(cx, baseY, minZ - 0.012f), Quaternion.identity, new Vector3(sx, 0.12f, 0.024f), baseMat, false);
        }

        private static void PlacePartialBaseboardsZ(Transform group, string namePrefix, float minX, float maxX, float minZ, float maxZ, float floorY, Material baseMat, bool west, bool east)
        {
            float sz = maxZ - minZ;
            if (sz < 0.04f || baseMat == null) return;
            float baseY = floorY + 0.060f;
            float cz = (minZ + maxZ) * 0.5f;
            if (west) RemanenciaHotelExpansionShared.EnsureBox(group, $"{namePrefix}_W", new Vector3(minX - 0.012f, baseY, cz), Quaternion.identity, new Vector3(0.024f, 0.12f, sz), baseMat, false);
            if (east) RemanenciaHotelExpansionShared.EnsureBox(group, $"{namePrefix}_E", new Vector3(maxX + 0.012f, baseY, cz), Quaternion.identity, new Vector3(0.024f, 0.12f, sz), baseMat, false);
        }

        private static void PlaceBreachRubbleX(Transform group, string prefix, float cx, float floorY, float cz, float clearWidth, float wallT, int seed, Material mat)
        {
            float sideOff = clearWidth * 0.5f + 0.10f;
            Vector3[] offsets =
            {
                new Vector3(-sideOff, 0f, -wallT * 0.5f - 0.09f),
                new Vector3(sideOff * 0.9f, 0f, -wallT * 0.5f - 0.12f),
                new Vector3(-sideOff * 0.85f, 0f, wallT * 0.5f + 0.10f),
                new Vector3(sideOff, 0f, wallT * 0.5f + 0.08f),
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                float sz = 0.045f + (i % 2) * 0.018f;
                Mesh m = RemanenciaFaunaBreachMeshGenerator.GetOrCreateRubbleChunkMesh($"M_Remanencia_{prefix}_Chip_{i}", sz, seed + 800 + i);
                AttachVisualProp(group, $"{prefix}_Rubble_{i}",
                    new Vector3(cx + offsets[i].x, floorY + sz * 0.22f, cz + offsets[i].z),
                    Quaternion.Euler(0f, (seed + i) * 53f, 0f), m, mat);
            }
        }

        private static void PlaceBreachRubbleZ(Transform group, string prefix, float cx, float floorY, float cz, float clearWidth, float wallT, int seed, Material mat)
        {
            float sideOff = clearWidth * 0.5f + 0.10f;
            Vector3[] offsets =
            {
                new Vector3(-wallT * 0.5f - 0.09f, 0f, -sideOff),
                new Vector3(-wallT * 0.5f - 0.12f, 0f, sideOff * 0.9f),
                new Vector3(wallT * 0.5f + 0.10f, 0f, -sideOff * 0.85f),
                new Vector3(wallT * 0.5f + 0.08f, 0f, sideOff),
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                float sz = 0.045f + (i % 2) * 0.018f;
                Mesh m = RemanenciaFaunaBreachMeshGenerator.GetOrCreateRubbleChunkMesh($"M_Remanencia_{prefix}_Chip_{i}", sz, seed + 800 + i);
                AttachVisualProp(group, $"{prefix}_Rubble_{i}",
                    new Vector3(cx + offsets[i].x, floorY + sz * 0.22f, cz + offsets[i].z),
                    Quaternion.Euler(0f, (seed + i) * 53f, 0f), m, mat);
            }
        }

        private static void AttachUvMatchedWallBox(
            Transform parent,
            string name,
            float minX,
            float maxX,
            float minY,
            float maxY,
            float minZ,
            float maxZ,
            Vector3 origWorldMin,
            Vector3 origWorldSize,
            Material mat)
        {
            Vector3 boxSize = new Vector3(maxX - minX, maxY - minY, maxZ - minZ);
            if (boxSize.x < 0.01f || boxSize.y < 0.01f || boxSize.z < 0.01f) return;

            Vector3 boxWorldMin = new Vector3(minX, minY, minZ);
            Mesh mesh = RemanenciaFaunaBreachMeshGenerator.GetOrCreateUvMatchedBoxMesh(
                $"M_Remanencia_{name}",
                boxSize,
                boxWorldMin,
                origWorldMin,
                origWorldSize);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = boxWorldMin + boxSize * 0.5f;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var col = go.AddComponent<BoxCollider>();
            col.size = boxSize;
            col.isTrigger = false;
        }

        private static GameObject AttachBreachMeshObject(Transform parent, string name, Vector3 worldPos, Mesh mesh, Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
            col.convex = false;
            col.isTrigger = false;
            return go;
        }

        private static void AttachVisualProp(Transform parent, string name, Vector3 worldPos, Quaternion rot, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = rot;
            go.transform.localScale = Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void ClearAllChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }

        private static void DisableWallAndBaseboards(Transform parent, string wallName)
        {
            string[] suffixes = { "", "_BaseN", "_BaseS", "_BaseW", "_BaseE" };
            foreach (string s in suffixes)
            {
                Transform t = parent.Find(wallName + s);
                if (t != null) t.gameObject.SetActive(false);
            }
        }

        private static void SplitSlabAroundHole(
            GameObject origSlab,
            Transform group,
            string prefix,
            float holeMinX,
            float holeMaxX,
            float holeMinZ,
            float holeMaxZ,
            Material mat)
        {
            // Keep original slab inactive so its identity/fileID is preserved without deleting it
            Vector3 pos = origSlab.transform.position;
            Vector3 scale = origSlab.transform.localScale;
            float minX = pos.x - scale.x * 0.5f;
            float maxX = pos.x + scale.x * 0.5f;
            float minY = pos.y - scale.y * 0.5f;
            float maxY = pos.y + scale.y * 0.5f;
            float minZ = pos.z - scale.z * 0.5f;
            float maxZ = pos.z + scale.z * 0.5f;
            Vector3 origMin = new Vector3(minX, minY, minZ);
            origSlab.SetActive(false);

            // West strip [minX, holeMinX] x [minZ, maxZ] (UV-matched to intact slab)
            if (holeMinX - minX > 0.01f)
            {
                AttachUvMatchedWallBox(group, $"{prefix}_W",
                    minX, holeMinX, minY, maxY, minZ, maxZ, origMin, scale, mat);
            }
            // East strip [holeMaxX, maxX] x [minZ, maxZ]
            if (maxX - holeMaxX > 0.01f)
            {
                AttachUvMatchedWallBox(group, $"{prefix}_E",
                    holeMaxX, maxX, minY, maxY, minZ, maxZ, origMin, scale, mat);
            }
            // South strip [holeMinX, holeMaxX] x [minZ, holeMinZ]
            if (holeMinZ - minZ > 0.01f)
            {
                AttachUvMatchedWallBox(group, $"{prefix}_S",
                    holeMinX, holeMaxX, minY, maxY, minZ, holeMinZ, origMin, scale, mat);
            }
            // North strip [holeMinX, holeMaxX] x [holeMaxZ, maxZ]
            if (maxZ - holeMaxZ > 0.01f)
            {
                AttachUvMatchedWallBox(group, $"{prefix}_N",
                    holeMinX, holeMaxX, minY, maxY, holeMaxZ, maxZ, origMin, scale, mat);
            }
        }

        private static void BuildHabitatAnchors(Transform anchorsRoot)
        {
            var anchors = new (string name, Vector3 pos)[]
            {
                // Male territory & patrol (Unfinished Bay, southern Service Spine, Maintenance Workshop)
                ("Remanencia_Fauna_MaleDen_UnfinishedBay", new Vector3(-25.20f, -50.00f, 15.20f)),
                ("Remanencia_Fauna_MaleTerritory_UnfinishedBay", new Vector3(-24.20f, -50.00f, 18.20f)),
                ("Remanencia_Fauna_MalePatrol_ServiceSpine", new Vector3(-20.50f, -50.00f, 18.50f)),
                ("Remanencia_Fauna_MalePatrol_MaintenanceWorkshop", new Vector3(-17.60f, -50.00f, 16.50f)),
                ("Remanencia_Fauna_MalePassage_M1", new Vector3(-23.60f, -50.00f, 21.00f)),

                // Female den, hideouts & vertical/horizontal routes
                ("Remanencia_Fauna_FemaleDen_SupplyStorage", new Vector3(-17.50f, -50.00f, 26.80f)),
                ("Remanencia_Fauna_FemaleHideout_Linen", new Vector3(-14.50f, -50.00f, 26.10f)),
                ("Remanencia_Fauna_FemaleHideout_Room201", new Vector3(-14.50f, -46.40f, 26.20f)),
                ("Remanencia_Fauna_FemaleHideout_Room203", new Vector3(-14.50f, -46.40f, 17.50f)),
                ("Remanencia_Fauna_FemalePassage_F1", new Vector3(-16.00f, -50.00f, 26.75f)),
                ("Remanencia_Fauna_FemalePassage_F2", new Vector3(-14.70f, -46.40f, 24.19f)),
                ("Remanencia_Fauna_FemalePassage_F3", new Vector3(-14.70f, -46.40f, 19.69f)),
                ("Remanencia_Fauna_FemaleVerticalChase", new Vector3(ChaseCenterX, -48.20f, ChaseCenterZ)),
            };

            foreach (var a in anchors)
            {
                Transform existing = anchorsRoot.Find(a.name);
                GameObject go = existing != null ? existing.gameObject : new GameObject(a.name);
                if (existing == null) go.transform.SetParent(anchorsRoot, false);
                go.transform.position = a.pos;
                go.transform.rotation = Quaternion.identity;
            }
        }

        public static void Capture0743AVisuals()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "scratch", "fauna_0743a_verify"));
            Directory.CreateDirectory(outDir);

            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new InvalidOperationException("Failed to open scene.");

            var camGo = new GameObject("Temp0743AVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.04f;
            cam.farClipPlane = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.03f, 0.035f, 1f);

            var light = camGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = 2.6f;
            light.range = 14f;
            light.shadows = LightShadows.None;

            try
            {
                // 1. M-P1 from both sides (Unfinished Bay South side & Electrical North side)
                RenderLook(cam, outDir, new Vector3(-23.60f, -49.25f, 19.30f), new Vector3(-23.60f, -49.75f, 21.00f), "01a_mp1_south_unfinished_bay.png");
                RenderLook(cam, outDir, new Vector3(-23.60f, -49.25f, 22.60f), new Vector3(-23.60f, -49.75f, 21.00f), "01b_mp1_north_elec_room.png");

                // 2. F-P1 from both sides (Supply Storage West side & Linen Room East side, clear of AlcoveNibE at Z<=26.08)
                RenderLook(cam, outDir, new Vector3(-17.40f, -49.28f, 26.75f), new Vector3(-16.00f, -49.80f, 26.75f), "02a_fp1_west_storage.png");
                RenderLook(cam, outDir, new Vector3(-14.40f, -49.28f, 26.75f), new Vector3(-16.00f, -49.80f, 26.75f), "02b_fp1_east_linen.png");

                // 3. F-P2 and F-P3
                RenderLook(cam, outDir, new Vector3(-14.70f, -45.65f, 22.55f), new Vector3(-14.70f, -46.20f, 24.19f), "03a_fp2_room201_202.png");
                RenderLook(cam, outDir, new Vector3(-14.70f, -45.65f, 18.10f), new Vector3(-14.70f, -46.20f, 19.69f), "03b_fp3_room202_203.png");

                // 4 & 5. F-R1 from Linen looking upward (full climbing column + ceiling breach) & Room 201 looking downward + steep through-hole checks
                RenderLook(cam, outDir, new Vector3(-13.85f, -49.15f, 25.10f), new Vector3(-15.55f, -47.90f, ChaseCenterZ), "04a_fr1_linen_looking_up.png");
                RenderLook(cam, outDir, new Vector3(-14.20f, -45.15f, 26.20f), new Vector3(ChaseCenterX, -46.42f, ChaseCenterZ), "04b_fr1_room201_looking_down.png");
                RenderLook(cam, outDir, new Vector3(-14.95f, -44.75f, 25.40f), new Vector3(ChaseCenterX, -49.60f, ChaseCenterZ), "04c_fr1_room201_steep_lookdown.png");
                RenderLook(cam, outDir, new Vector3(-15.05f, -49.10f, 25.35f), new Vector3(ChaseCenterX, -45.50f, ChaseCenterZ), "04d_fr1_linen_straight_up.png");

                // 6 & 7. Partial tibia/fibula remnant at gameplay scale + close-ups (moderate light to preserve fracture contrast)
                GameObject legGo = GameObject.Find("Hotel_Evidence_RiemannRemains");
                Vector3 legCenter = legGo != null ? legGo.GetComponent<Renderer>().bounds.center : new Vector3(-10.10f, -49.94f, 22.10f);
                light.intensity = 1.45f;
                RenderLook(cam, outDir, legCenter + new Vector3(0.65f, 0.72f, -0.55f), legCenter, "05a_leg_gameplay_scale.png");
                cam.fieldOfView = 34f;
                light.intensity = 0.85f;
                RenderLook(cam, outDir, legCenter + new Vector3(0.42f, 0.50f, -0.38f), legCenter + new Vector3(0f, 0.02f, -0.04f), "05b_leg_closeup_fractures.png");
                RenderLook(cam, outDir, legCenter + new Vector3(0.44f, 0.40f, 0.42f), legCenter + new Vector3(0f, 0.02f, 0.06f), "05c_leg_closeup_ankle_foot.png");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
                EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
                foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
                {
                    if (EditorUtility.IsDirty(m)) EditorUtility.ClearDirty(m);
                }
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

        private static void RenderLook(Camera cam, string dir, Vector3 pos, Vector3 target, string fileName)
        {
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((target - pos).normalized, Vector3.up);
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            cam.targetTexture = rt;
            RenderTexture.active = rt;
            cam.Render();
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = prev;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            File.WriteAllBytes(Path.Combine(dir, fileName), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
