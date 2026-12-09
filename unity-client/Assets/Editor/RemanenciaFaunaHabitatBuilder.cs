using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent Editor builder for Implementation 07.43A:
    ///   - 4 horizontal animal-only passages (M-P1, F-P1, F-P2, F-P3)
    ///   - F-R1 Vertical Female Service Chase connecting Linen Room (Ground) &lt;-&gt; Room 201 (Upper)
    ///   - 13 lightweight habitat &amp; route Transform anchors under Remanencia_Fauna_HabitatAnchors
    ///   - Invokes PrimaryHotelEvidenceMigration.MigrateInOpenScene for El Riman's skeletal left leg.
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

        // F-R1 Vertical Chase alignment
        public const float ChaseCenterX = -15.30f;
        public const float ChaseCenterZ = 25.10f;
        public const float ChaseHalfSize = 0.23f; // 0.46 m x 0.46 m cross-section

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

            Debug.Log("[RemanenciaFaunaHabitatBuilder] 07.43A Fauna Habitat Infrastructure & El Riman Skeletal Leg migrated and saved cleanly.");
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
            Transform infraRoot = RemanenciaHotelExpansionShared.EnsureSubgroup(shell, HabitatInfraRootName);

            // 1. M-P1: Unfinished Bay <-> Electrical/Mechanical Room (WestAnnex_WestBays_DividerZ at Z = 21.00, X = -23.60)
            BuildHorizontalPassageX(
                shell, infraRoot,
                wallParentPath: $"{WestServiceAnnexBuilder.RootName}/WestAnnex_ElectricalMechanicalRoom",
                targetWallName: "WestAnnex_WestBays_DividerZ",
                prefix: "Fauna_MP1_UnfinishedToElec",
                minX: WestServiceAnnexBuilder.AnnexMinX,
                maxX: WestServiceAnnexBuilder.WestCorrWallMinX,
                minZ: WestServiceAnnexBuilder.WestRoomsMidPartitionZ - WestServiceAnnexBuilder.WallT * 0.5f,
                maxZ: WestServiceAnnexBuilder.WestRoomsMidPartitionZ + WestServiceAnnexBuilder.WallT * 0.5f,
                doorCenterX: -23.60f,
                doorWidth: MalePassageWidth,
                doorHeight: MalePassageHeight,
                floorY: WestServiceAnnexBuilder.FloorY,
                botY: WestServiceAnnexBuilder.FloorY,
                topY: WestServiceAnnexBuilder.CeilingY,
                mats: mats);

            // 2. F-P1: Supply Storage <-> Housekeeping Linen Room (WestAnnex_UtilityPortal_WallNorth at X = -16.00, Z = +26.10)
            BuildHorizontalPassageZ(
                shell, infraRoot,
                wallParentPath: $"{WestServiceAnnexBuilder.RootName}/WestAnnex_UtilityPortal",
                targetWallName: "WestAnnex_UtilityPortal_WallNorth",
                prefix: "Fauna_FP1_StorageToLinen",
                minX: WestServiceAnnexBuilder.PortalWallMinX,
                maxX: WestServiceAnnexBuilder.PortalWallMaxX,
                minZ: WestServiceAnnexBuilder.PortalMaxZ,
                maxZ: 34.065f,
                doorCenterZ: 26.10f,
                doorWidth: FemalePassageWidth,
                doorHeight: FemalePassageHeight,
                floorY: WestServiceAnnexBuilder.FloorY,
                botY: WestServiceAnnexBuilder.FloorY,
                topY: WestServiceAnnexBuilder.CeilingY,
                mats: mats);

            // 3. F-P2: Room 201 <-> Room 202 (WestUpper_Room201_DividerS at Z = 24.08..24.30, X = -14.70)
            BuildHorizontalPassageX(
                shell, infraRoot,
                wallParentPath: $"{WestUpperGuestWingBuilder.RootName}/WestUpper_GuestRooms_201_204",
                targetWallName: "WestUpper_Room201_DividerS",
                prefix: "Fauna_FP2_Room201To202",
                minX: WestUpperGuestWingBuilder.WestRoomsInnerMinX,
                maxX: WestUpperGuestWingBuilder.CorridorWallWMinX,
                minZ: 24.080f,
                maxZ: 24.300f,
                doorCenterX: -14.70f,
                doorWidth: FemalePassageWidth,
                doorHeight: FemalePassageHeight,
                floorY: WestUpperGuestWingBuilder.FloorY,
                botY: WestUpperGuestWingBuilder.SlabBottomY,
                topY: WestUpperGuestWingBuilder.CeilingSoffitY,
                mats: mats);

            // 4. F-P3: Room 202 <-> Room 203 (WestUpper_Room202_DividerS at Z = 19.58..19.80, X = -14.70)
            BuildHorizontalPassageX(
                shell, infraRoot,
                wallParentPath: $"{WestUpperGuestWingBuilder.RootName}/WestUpper_GuestRooms_201_204",
                targetWallName: "WestUpper_Room202_DividerS",
                prefix: "Fauna_FP3_Room202To203",
                minX: WestUpperGuestWingBuilder.WestRoomsInnerMinX,
                maxX: WestUpperGuestWingBuilder.CorridorWallWMinX,
                minZ: 19.580f,
                maxZ: 19.800f,
                doorCenterX: -14.70f,
                doorWidth: FemalePassageWidth,
                doorHeight: FemalePassageHeight,
                floorY: WestUpperGuestWingBuilder.FloorY,
                botY: WestUpperGuestWingBuilder.SlabBottomY,
                topY: WestUpperGuestWingBuilder.CeilingSoffitY,
                mats: mats);

            // 5. F-R1: Vertical Female Service Chase (Linen Room <-> Room 201 at X = -15.30, Z = +25.10)
            BuildVerticalFemaleChase(shell, RemanenciaHotelExpansionShared.EnsureSubgroup(infraRoot, "Fauna_FR1_VerticalChase"), mats);

            // 6. 13 lightweight habitat & route anchors
            BuildHabitatAnchors(RemanenciaHotelExpansionShared.EnsureSubgroup(root.transform, AnchorsRootName));

            // 7. Replace El Riman's legacy remains pile with single procedural skeletal left leg
            PrimaryHotelEvidenceMigration.MigrateInOpenScene(scene);

            Physics.SyncTransforms();
        }

        private static void BuildHorizontalPassageX(
            Transform shell,
            Transform infraRoot,
            string wallParentPath,
            string targetWallName,
            string prefix,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float doorCenterX,
            float doorWidth,
            float doorHeight,
            float floorY,
            float botY,
            float topY,
            ExpansionMaterials mats)
        {
            Transform wallParent = shell.Find(wallParentPath);
            if (wallParent != null)
            {
                DisableWallAndBaseboards(wallParent, targetWallName);
            }

            Transform group = RemanenciaHotelExpansionShared.EnsureSubgroup(infraRoot, prefix);
            float doorMinX = doorCenterX - doorWidth * 0.5f;
            float doorMaxX = doorCenterX + doorWidth * 0.5f;

            RemanenciaHotelExpansionShared.EnsureDoorwayWallX(
                group, prefix, minX, maxX, minZ, maxZ, doorMinX, doorMaxX,
                floorY, doorHeight, botY, topY,
                mats.WallConcrete, mats.BaseboardConcrete, mats.ColumnConcrete,
                baseboardNorth: true, baseboardSouth: true);
        }

        private static void BuildHorizontalPassageZ(
            Transform shell,
            Transform infraRoot,
            string wallParentPath,
            string targetWallName,
            string prefix,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float doorCenterZ,
            float doorWidth,
            float doorHeight,
            float floorY,
            float botY,
            float topY,
            ExpansionMaterials mats)
        {
            Transform wallParent = shell.Find(wallParentPath);
            if (wallParent != null)
            {
                DisableWallAndBaseboards(wallParent, targetWallName);
            }

            Transform group = RemanenciaHotelExpansionShared.EnsureSubgroup(infraRoot, prefix);
            float doorMinZ = doorCenterZ - doorWidth * 0.5f;
            float doorMaxZ = doorCenterZ + doorWidth * 0.5f;

            RemanenciaHotelExpansionShared.EnsureDoorwayWallZ(
                group, prefix, minX, maxX, minZ, maxZ, doorMinZ, doorMaxZ,
                floorY, doorHeight, botY, topY,
                mats.WallConcrete, mats.BaseboardConcrete, mats.ColumnConcrete,
                baseboardWest: true, baseboardEast: true);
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

        private static void BuildVerticalFemaleChase(Transform shell, Transform group, ExpansionMaterials mats)
        {
            float holeMinX = ChaseCenterX - ChaseHalfSize; // -15.53f
            float holeMaxX = ChaseCenterX + ChaseHalfSize; // -15.07f
            float holeMinZ = ChaseCenterZ - ChaseHalfSize; // +24.87f
            float holeMaxZ = ChaseCenterZ + ChaseHalfSize; // +25.33f

            // 1. Split NorthWing_CeilingSlab_West around the 0.46 x 0.46 m chase cutout
            GameObject lowerCeil = GameObject.Find("NorthWing_CeilingSlab_West");
            if (lowerCeil != null)
            {
                SplitSlabAroundHole(lowerCeil, group, "FR1_LowerCeil", holeMinX, holeMaxX, holeMinZ, holeMaxZ, mats.CeilingSoffit);
            }

            // 2. Split WestUpper_WestWing_FloorSlab around the exact same 0.46 x 0.46 m chase cutout
            Transform upperCorr = shell.Find($"{WestUpperGuestWingBuilder.RootName}/WestUpper_MainCorridor");
            if (upperCorr != null)
            {
                Transform upperFloor = upperCorr.Find("WestUpper_WestWing_FloorSlab");
                if (upperFloor != null)
                {
                    SplitSlabAroundHole(upperFloor.gameObject, group, "FR1_UpperFloor", holeMinX, holeMaxX, holeMinZ, holeMaxZ, mats.FloorConcrete);
                }
            }

            // 3. Vertical service chase shaft walls between lower ceiling (-47.148) and upper floor (-46.400)
            float shaftBotY = -47.148f;
            float shaftTopY = -46.400f;
            float wallT = 0.06f;

            RemanenciaHotelExpansionShared.EnsureSolidWallRect(group, "FR1_ShaftWallW",
                holeMinX - wallT, holeMinX, holeMinZ - wallT, holeMaxZ + wallT,
                shaftBotY, shaftBotY, shaftTopY, mats.WallConcrete, null);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(group, "FR1_ShaftWallE",
                holeMaxX, holeMaxX + wallT, holeMinZ - wallT, holeMaxZ + wallT,
                shaftBotY, shaftBotY, shaftTopY, mats.WallConcrete, null);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(group, "FR1_ShaftWallS",
                holeMinX, holeMaxX, holeMinZ - wallT, holeMinZ,
                shaftBotY, shaftBotY, shaftTopY, mats.WallConcrete, null);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(group, "FR1_ShaftWallN",
                holeMinX, holeMaxX, holeMaxZ, holeMaxZ + wallT,
                shaftBotY, shaftBotY, shaftTopY, mats.WallConcrete, null);

            // 4. Alternating internal climbing ledges inside the 0.46 x 0.46 m shaft (non-blocking)
            RemanenciaHotelExpansionShared.EnsureBox(group, "FR1_ClimbLedge_0",
                new Vector3(holeMinX + 0.06f, -47.00f, ChaseCenterZ), Quaternion.identity,
                new Vector3(0.11f, 0.035f, 0.36f), mats.ColumnConcrete, keepCollider: false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "FR1_ClimbLedge_1",
                new Vector3(holeMaxX - 0.06f, -46.80f, ChaseCenterZ), Quaternion.identity,
                new Vector3(0.11f, 0.035f, 0.36f), mats.ColumnConcrete, keepCollider: false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "FR1_ClimbLedge_2",
                new Vector3(ChaseCenterX, -46.60f, holeMinZ + 0.06f), Quaternion.identity,
                new Vector3(0.36f, 0.035f, 0.11f), mats.ColumnConcrete, keepCollider: false);

            // 5. Concealed low-profile collar rim in Room 201 (0.04m high) so player cannot step/fall into 0.46m hole
            RemanenciaHotelExpansionShared.EnsureBox(group, "FR1_UpperRimCollarW",
                new Vector3(holeMinX - 0.03f, shaftTopY + 0.02f, ChaseCenterZ), Quaternion.identity,
                new Vector3(0.06f, 0.04f, 0.58f), mats.IndustrialMetal, keepCollider: true);
            RemanenciaHotelExpansionShared.EnsureBox(group, "FR1_UpperRimCollarE",
                new Vector3(holeMaxX + 0.03f, shaftTopY + 0.02f, ChaseCenterZ), Quaternion.identity,
                new Vector3(0.06f, 0.04f, 0.58f), mats.IndustrialMetal, keepCollider: true);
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
            float minZ = pos.z - scale.z * 0.5f;
            float maxZ = pos.z + scale.z * 0.5f;
            origSlab.SetActive(false);

            // West strip [minX, holeMinX] x [minZ, maxZ]
            if (holeMinX - minX > 0.01f)
            {
                RemanenciaHotelExpansionShared.EnsureBox(group, $"{prefix}_W",
                    new Vector3(0.5f * (minX + holeMinX), pos.y, pos.z), Quaternion.identity,
                    new Vector3(holeMinX - minX, scale.y, scale.z), mat, keepCollider: true);
            }
            // East strip [holeMaxX, maxX] x [minZ, maxZ]
            if (maxX - holeMaxX > 0.01f)
            {
                RemanenciaHotelExpansionShared.EnsureBox(group, $"{prefix}_E",
                    new Vector3(0.5f * (holeMaxX + maxX), pos.y, pos.z), Quaternion.identity,
                    new Vector3(maxX - holeMaxX, scale.y, scale.z), mat, keepCollider: true);
            }
            // South strip [holeMinX, holeMaxX] x [minZ, holeMinZ]
            if (holeMinZ - minZ > 0.01f)
            {
                RemanenciaHotelExpansionShared.EnsureBox(group, $"{prefix}_S",
                    new Vector3(0.5f * (holeMinX + holeMaxX), pos.y, 0.5f * (minZ + holeMinZ)), Quaternion.identity,
                    new Vector3(holeMaxX - holeMinX, scale.y, holeMinZ - minZ), mat, keepCollider: true);
            }
            // North strip [holeMinX, holeMaxX] x [holeMaxZ, maxZ]
            if (maxZ - holeMaxZ > 0.01f)
            {
                RemanenciaHotelExpansionShared.EnsureBox(group, $"{prefix}_N",
                    new Vector3(0.5f * (holeMinX + holeMaxX), pos.y, 0.5f * (holeMaxZ + maxZ)), Quaternion.identity,
                    new Vector3(holeMaxX - holeMinX, scale.y, maxZ - holeMaxZ), mat, keepCollider: true);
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
                ("Remanencia_Fauna_FemalePassage_F1", new Vector3(-16.00f, -50.00f, 26.10f)),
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
            light.intensity = 2.2f;
            light.range = 14f;
            light.shadows = LightShadows.None;

            try
            {
                RenderLook(cam, outDir, new Vector3(-23.60f, -49.10f, 18.80f), new Vector3(-23.60f, -49.77f, 21.00f), "01_mp1_male_passage_and_den.png");
                RenderLook(cam, outDir, new Vector3(-17.80f, -49.10f, 26.10f), new Vector3(-16.00f, -49.82f, 26.10f), "02_fp1_female_storage_passage.png");
                RenderLook(cam, outDir, new Vector3(-14.70f, -45.50f, 22.30f), new Vector3(-14.70f, -46.22f, 24.19f), "03_fp2_room201_202_passage.png");
                RenderLook(cam, outDir, new Vector3(-14.20f, -48.60f, 24.10f), new Vector3(ChaseCenterX, -47.00f, ChaseCenterZ), "04a_fr1_lower_linen.png");
                RenderLook(cam, outDir, new Vector3(-14.20f, -45.10f, 24.10f), new Vector3(ChaseCenterX, -46.45f, ChaseCenterZ), "04b_fr1_upper_room201.png");
                RenderLook(cam, outDir, new Vector3(-9.35f, -49.15f, 21.55f), new Vector3(-10.10f, -49.95f, 22.15f), "05a_leg_gameplay_angle.png");
                RenderLook(cam, outDir, new Vector3(-9.95f, -49.25f, 22.05f), new Vector3(-10.10f, -49.94f, 22.14f), "05b_leg_closeup_top.png");
                RenderLook(cam, outDir, new Vector3(-9.65f, -49.70f, 22.55f), new Vector3(-10.05f, -49.92f, 22.25f), "05c_leg_closeup_foot_and_knee.png");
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
