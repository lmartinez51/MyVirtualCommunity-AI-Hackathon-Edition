using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Dedicated, idempotent Editor builder for Module A — Planta Baja West Service Annex
    /// (Implementation: Western Hotel Expansion).
    ///
    /// Opens the reserved West Expansion Anchor in NorthWing_HousekeepingCore
    /// (X = -16.00, Z in [+19.50, +21.90], preserving NorthWing_FutureAnchor_WestFrameS/N/Top)
    /// and constructs a believable back-of-house service annex extending westward to X = -27.00
    /// (10.87 m interior depth) and Z in [+13.00, +28.40]:
    ///   - E-W Entry Spur + Main N-S Service Circulation Corridor (2.20 m clear)
    ///   - Maintenance Workshop (SE)
    ///   - Supply / Equipment Storage Room (NE)
    ///   - Electrical / Mechanical Support Room (NW)
    ///   - Unfinished Secondary Construction Bay (SW)
    ///
    /// Preserves all existing Housekeeping Utility/Storage/Linen rooms, Surveillance Workstation,
    /// CCTV reveal, pipe risers, fungi/mycelium, West Mechanical reserve (Z &lt;= 4.8), BorderCorridorScene,
    /// and the exact 18-light scene budget (0 Unity Light components added).
    /// </summary>
    public static class WestServiceAnnexBuilder
    {
        public const string RootName = BackroomsLevel1Builder.WestServiceAnnexRootName;

        public const float FloorY = BackroomsLevel1Builder.BaseY;                 // -50.000f
        public const float CeilingY = BackroomsLevel1Builder.CeilingY;            // -47.150f
        public const float ClearHeight = BackroomsLevel1Builder.ClearHeight;      //   2.850f
        public const float WallT = 0.220f;
        public const float OuterWallT = 0.260f;

        // Utility Room portal through X = -16.00 (fits cleanly inside FutureAnchor_WestFrameS/N/Top)
        public const float PortalWallCenterX = -16.000f;
        public const float PortalWallMinX = -16.130f;
        public const float PortalWallMaxX = -15.870f;
        public const float PortalMinZ = 19.500f;
        public const float PortalMaxZ = 21.900f;
        public const float PortalClearWidthZ = PortalMaxZ - PortalMinZ;           // 2.400f
        public const float PortalClearHeightY = 2.360f;                           // -50.000 -> -47.640

        // West Service Annex structural envelope
        public const float AnnexMinX = -27.000f;
        public const float AnnexOuterMinX = AnnexMinX - OuterWallT;               // -27.260f
        public const float AnnexMaxX = PortalWallMinX;                            // -16.130f
        public const float AnnexMinZ = 13.000f;
        public const float AnnexOuterMinZ = AnnexMinZ - OuterWallT;               // +12.740f
        public const float AnnexMaxZ = 28.400f;
        public const float AnnexOuterMaxZ = AnnexMaxZ + OuterWallT;               // +28.660f

        // Corridor & partition coordinates
        public const float EastCorrWallMinX = -19.400f;
        public const float EastCorrWallMaxX = EastCorrWallMinX + WallT;           // -19.180f
        public const float SpineMinX = -21.600f;
        public const float SpineMaxX = EastCorrWallMinX;                          // -19.400f (2.200 m clear)
        public const float WestCorrWallMaxX = SpineMinX;                          // -21.600f
        public const float WestCorrWallMinX = WestCorrWallMaxX - WallT;           // -21.820f
        public const float WestRoomsMidPartitionZ = 21.000f;

        [MenuItem("My Virtual Community/Remanencia/Migrate Western Hotel Expansion — Module A (West Service Annex)")]
        public static void MigrateWestServiceAnnexAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {BackroomsLevel1Builder.ScenePath}.");
            }

            MigrateWestServiceAnnexInOpenScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, BackroomsLevel1Builder.ScenePath))
            {
                throw new InvalidOperationException($"Failed to save {BackroomsLevel1Builder.ScenePath} after Module A migration.");
            }

            Debug.Log("[WestServiceAnnexBuilder] Module A — Ground-Floor West Service Annex migrated and saved cleanly.");
        }

        public static void MigrateWestServiceAnnexInOpenScene(Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, BackroomsLevel1Builder.ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Refusing migration outside {BackroomsLevel1Builder.ScenePath}.");
            }

            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            if (root == null) throw new InvalidOperationException("BackroomsLevel1_Root not found.");
            Transform shell = root.transform.Find("Backrooms_Architecture");
            if (shell == null) throw new InvalidOperationException("Backrooms_Architecture not found.");
            Transform m1Root = shell.Find(BackroomsLevel1Builder.NorthWingM1RootName);
            if (m1Root == null) throw new InvalidOperationException("Hotel_NorthWing_M1 not found.");

            ExpansionMaterials mats = RemanenciaHotelExpansionShared.LoadSharedMaterials();
            Mesh pipeMesh = RemanenciaHotelExpansionShared.LoadOptionalPipeMesh();

            // 1. Trim existing NorthWing_OuterWall_West in-place South of Z = 19.500 (preserving fileID & Storage/Surveillance backing)
            TrimNorthWingOuterWallWestInPlace(m1Root);

            // 2. Build/update Hotel_WestServiceAnnex root cleanly
            Transform annexRoot = RemanenciaHotelExpansionShared.EnsureSubgroup(shell, RootName);

            BuildUtilityPortal(RemanenciaHotelExpansionShared.EnsureSubgroup(annexRoot, "WestAnnex_UtilityPortal"), mats);
            BuildAnnexShellAndPerimeter(RemanenciaHotelExpansionShared.EnsureSubgroup(annexRoot, "WestAnnex_Shell"), mats);
            BuildServiceCorridor(RemanenciaHotelExpansionShared.EnsureSubgroup(annexRoot, "WestAnnex_ServiceCorridor"), mats);
            BuildMaintenanceWorkshop(RemanenciaHotelExpansionShared.EnsureSubgroup(annexRoot, "WestAnnex_MaintenanceWorkshop"), mats, pipeMesh);
            BuildSupplyStorage(RemanenciaHotelExpansionShared.EnsureSubgroup(annexRoot, "WestAnnex_SupplyStorage"), mats);
            BuildElectricalMechanicalRoom(RemanenciaHotelExpansionShared.EnsureSubgroup(annexRoot, "WestAnnex_ElectricalMechanicalRoom"), mats, pipeMesh);
            BuildUnfinishedConstructionBay(RemanenciaHotelExpansionShared.EnsureSubgroup(annexRoot, "WestAnnex_UnfinishedConstructionBay"), mats, pipeMesh);
            BuildSignage(RemanenciaHotelExpansionShared.EnsureSubgroup(annexRoot, "WestAnnex_Signage"));
            BuildAmbientEcology(RemanenciaHotelExpansionShared.EnsureSubgroup(annexRoot, "WestAnnex_AmbientEcology"));

            Physics.SyncTransforms();
        }

        public static bool VerifyStructurePresent(Transform architectureShell)
        {
            if (architectureShell == null) return false;
            Transform root = architectureShell.Find(RootName);
            if (root == null) return false;
            return root.Find("WestAnnex_UtilityPortal") != null &&
                   root.Find("WestAnnex_Shell") != null &&
                   root.Find("WestAnnex_ServiceCorridor") != null &&
                   root.Find("WestAnnex_MaintenanceWorkshop") != null &&
                   root.Find("WestAnnex_SupplyStorage") != null &&
                   root.Find("WestAnnex_ElectricalMechanicalRoom") != null &&
                   root.Find("WestAnnex_UnfinishedConstructionBay") != null &&
                   root.Find("WestAnnex_Signage") != null;
        }

        private static void TrimNorthWingOuterWallWestInPlace(Transform m1Root)
        {
            Transform connLobby = m1Root.Find("NorthWing_Connection_Lobby");
            if (connLobby == null) throw new InvalidOperationException("NorthWing_Connection_Lobby not found.");

            Transform wallWest = connLobby.Find("NorthWing_OuterWall_West");
            if (wallWest == null) throw new InvalidOperationException("NorthWing_OuterWall_West not found.");

            // Match EnsureHotelWallSegment formula: a=(-16, 12.0), b=(-16, 19.435) -> length = 7.435, total Z = 7.565 [11.935, 19.500]
            const float len = 19.435f - 12.000f; // 7.435f
            const float midZ = 0.5f * (12.000f + 19.435f); // 15.7175f

            wallWest.position = new Vector3(PortalWallCenterX, FloorY + ClearHeight * 0.5f, midZ);
            wallWest.rotation = Quaternion.identity;
            wallWest.localScale = new Vector3(OuterWallT, ClearHeight, len + OuterWallT * 0.5f);

            Transform baseWest = connLobby.Find("NorthWing_OuterWall_West_Baseboard");
            if (baseWest != null)
            {
                baseWest.position = new Vector3(PortalWallCenterX, FloorY + 0.06f, midZ);
                baseWest.rotation = Quaternion.identity;
                baseWest.localScale = new Vector3(OuterWallT + 0.025f, 0.12f, len + OuterWallT * 0.52f);
            }
        }

        private static void BuildUtilityPortal(Transform group, ExpansionMaterials mats)
        {
            // North segment of X = -16.00 wall completing Utility, Linen & NW Stairwell West enclosure (Z in [+21.900, +34.065])
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestAnnex_UtilityPortal_WallNorth",
                PortalWallMinX, PortalWallMaxX, PortalMaxZ, 34.065f,
                FloorY, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardEast: true);

            // Structural transom above Utility doorway (Z in [19.500, 21.900], Y in [-47.640, -47.150])
            float portalMidZ = 0.5f * (PortalMinZ + PortalMaxZ);
            float headerBotY = FloorY + PortalClearHeightY;
            float transomH = CeilingY - headerBotY;
            RemanenciaHotelExpansionShared.EnsureBox(
                group, "WestAnnex_UtilityPortal_Transom",
                new Vector3(PortalWallCenterX, headerBotY + transomH * 0.5f, portalMidZ),
                Quaternion.identity,
                new Vector3(OuterWallT, transomH, PortalClearWidthZ),
                mats.WallConcrete, keepCollider: true);

            // Restrained metal reveal & flush threshold seam plate (non-colliding, preserves FutureAnchor frames inside Utility Room)
            float revealH = PortalClearHeightY - 0.004f;
            float revealMidY = FloorY + 0.002f + revealH * 0.5f;
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_UtilityPortal_RevealS",
                new Vector3(PortalWallCenterX, revealMidY, PortalMinZ + 0.022f), Quaternion.identity,
                new Vector3(OuterWallT + 0.03f, revealH, 0.044f), mats.IndustrialMetal, false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_UtilityPortal_RevealN",
                new Vector3(PortalWallCenterX, revealMidY, PortalMaxZ - 0.022f), Quaternion.identity,
                new Vector3(OuterWallT + 0.03f, revealH, 0.044f), mats.IndustrialMetal, false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_UtilityPortal_RevealTop",
                new Vector3(PortalWallCenterX, headerBotY - 0.022f, portalMidZ), Quaternion.identity,
                new Vector3(OuterWallT + 0.03f, 0.044f, PortalClearWidthZ), mats.IndustrialMetal, false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_UtilityPortal_ThresholdPlate",
                new Vector3(PortalWallCenterX, FloorY - 0.001f, portalMidZ), Quaternion.identity,
                new Vector3(OuterWallT + 0.04f, 0.004f, PortalClearWidthZ - 0.02f), mats.IndustrialMetal, false);
        }

        private static void BuildAnnexShellAndPerimeter(Transform group, ExpansionMaterials mats)
        {
            // Slab spans strictly X <= -16.300 (abutting NorthWing_FloorSlab/CeilingSlab edge-to-edge with zero overlap/gap)
            float slabMinX = AnnexOuterMinX;
            float slabMaxX = -16.300f;
            float slabCenterX = 0.5f * (slabMinX + slabMaxX);
            float slabWidthX = slabMaxX - slabMinX;
            float slabCenterZ = 0.5f * (AnnexOuterMinZ + AnnexOuterMaxZ);
            float slabDepthZ = AnnexOuterMaxZ - AnnexOuterMinZ;

            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_FloorSlab",
                new Vector3(slabCenterX, FloorY - 0.155f, slabCenterZ), Quaternion.identity,
                new Vector3(slabWidthX, 0.300f, slabDepthZ), mats.FloorConcrete, keepCollider: true);

            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_CeilingSlab",
                new Vector3(slabCenterX, CeilingY + 0.102f, slabCenterZ), Quaternion.identity,
                new Vector3(slabWidthX, 0.200f, slabDepthZ), mats.CeilingSoffit, keepCollider: true);

            // Solid outer perimeter walls enclosing the entire West Service Annex
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestAnnex_OuterWall_South",
                AnnexOuterMinX, AnnexMaxX, AnnexOuterMinZ, AnnexMinZ,
                FloorY, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true);

            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestAnnex_OuterWall_North",
                AnnexOuterMinX, AnnexMaxX, AnnexMaxZ, AnnexOuterMaxZ,
                FloorY, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardSouth: true);

            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestAnnex_OuterWall_West",
                AnnexOuterMinX, AnnexMinX, AnnexMinZ, AnnexMaxZ,
                FloorY, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardEast: true);
        }

        private static void BuildServiceCorridor(Transform group, ExpansionMaterials mats)
        {
            // E-W Entry Spur side walls framing the direct passage from Utility Room (Z in [19.500, 21.900])
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestAnnex_SpurWall_South",
                EastCorrWallMaxX, AnnexMaxX, PortalMinZ - WallT, PortalMinZ,
                FloorY, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);

            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestAnnex_SpurWall_North",
                EastCorrWallMaxX, AnnexMaxX, PortalMaxZ, PortalMaxZ + WallT,
                FloorY, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);

            // Spine Corridor architectural framing: pilasters, ceiling cross-beams, cable tray, and recessed North chase
            float spineMidX = 0.5f * (SpineMinX + SpineMaxX);
            float spineSpanZ = AnnexMaxZ - AnnexMinZ;
            float[] beamZs = { 15.20f, 18.60f, 22.60f, 26.20f };
            for (int i = 0; i < beamZs.Length; i++)
            {
                float bz = beamZs[i];
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestAnnex_Corr_CeilingBeam_{i}",
                    new Vector3(spineMidX, CeilingY - 0.14f, bz), Quaternion.identity,
                    new Vector3(SpineMaxX - SpineMinX - 0.004f, 0.28f, 0.24f), mats.ColumnConcrete, keepCollider: false);
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestAnnex_Corr_PilasterW_{i}",
                    new Vector3(SpineMinX + 0.035f, FloorY + ClearHeight * 0.5f, bz), Quaternion.identity,
                    new Vector3(0.07f, ClearHeight - 0.004f, 0.24f), mats.ColumnConcrete, keepCollider: false);
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestAnnex_Corr_PilasterE_{i}",
                    new Vector3(SpineMaxX - 0.035f, FloorY + ClearHeight * 0.5f, bz), Quaternion.identity,
                    new Vector3(0.07f, ClearHeight - 0.004f, 0.24f), mats.ColumnConcrete, keepCollider: false);
            }

            // Overhead galvanized cable tray & floor control seam along main N-S corridor
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_Corr_CableTray",
                new Vector3(SpineMaxX - 0.24f, CeilingY - 0.11f, 0.5f * (AnnexMinZ + AnnexMaxZ)), Quaternion.identity,
                new Vector3(0.24f, 0.036f, spineSpanZ - 0.60f), mats.IndustrialMetal, keepCollider: false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_Corr_FloorJointSeam",
                new Vector3(spineMidX, FloorY + 0.002f, 0.5f * (AnnexMinZ + AnnexMaxZ)), Quaternion.identity,
                new Vector3(0.024f, 0.004f, spineSpanZ - 0.30f), mats.IndustrialMetal, keepCollider: false);

            // North terminal wall recessed concrete maintenance chase frame (Z = 28.375)
            RemanenciaHotelExpansionShared.EnsureSealedContinuationFrame(
                group, "WestAnnex_Corr_NorthChaseFrame",
                new Vector3(spineMidX, FloorY, AnnexMaxZ - 0.025f),
                alongZ: false, openingWidth: 1.30f, height: 2.24f, frameMat: mats.ColumnConcrete);

            // Emissive-only ceiling utility strip fixtures (0 Unity Light components)
            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestAnnex_Fixture_EntrySpur",
                new Vector3(-17.80f, CeilingY - 0.06f, 20.70f), alignAlongX: true, lit: true, mats);
            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestAnnex_Fixture_SpineNorth",
                new Vector3(spineMidX, CeilingY - 0.06f, 24.40f), alignAlongX: false, lit: true, mats);
            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestAnnex_Fixture_SpineSouth",
                new Vector3(spineMidX, CeilingY - 0.06f, 16.90f), alignAlongX: false, lit: false, mats);
        }

        private static void BuildMaintenanceWorkshop(Transform group, ExpansionMaterials mats, Mesh pipeMesh)
        {
            // SE Bay: X in [-19.18, -16.13], Z in [+13.00, +19.28]; doorway from Spine Corridor at Z in [+16.20, +17.60]
            RemanenciaHotelExpansionShared.EnsureDoorwayWallZ(
                group, "WestAnnex_WorkshopWallW",
                EastCorrWallMinX, EastCorrWallMaxX, AnnexMinZ, PortalMinZ - WallT, 16.20f, 17.60f,
                FloorY, 2.24f, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete, mats.IndustrialMetal,
                baseboardWest: true, baseboardEast: true);

            // Internal unfinished partition nib dividing dry workbench zone from plumbing corner (keeps >= 1.70 m clear aisle)
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestAnnex_Workshop_PartitionNib",
                -17.60f, AnnexMaxX, 15.10f, 15.30f,
                FloorY, FloorY, CeilingY, mats.PlasterWall, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);

            // Low concrete housekeeping plinth along South wall (X in [-18.90, -16.30], Z in [13.05, 13.70], H=0.22m, walkable-around)
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_Workshop_BenchPlinth",
                new Vector3(-17.60f, FloorY + 0.11f, 13.38f), Quaternion.identity,
                new Vector3(2.50f, 0.22f, 0.64f), mats.ColumnConcrete, keepCollider: true);

            RemanenciaHotelExpansionShared.EnsurePipeStub(group, "WestAnnex_Workshop_CopperRiser",
                pipeMesh, mats.PipeCopperRust,
                new Vector3(-16.28f, FloorY + ClearHeight * 0.5f, 14.30f),
                new Vector3(0.07f, ClearHeight, 0.07f), Quaternion.identity);
            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestAnnex_Workshop_Fixture",
                new Vector3(-17.65f, CeilingY - 0.06f, 16.90f), alignAlongX: false, lit: true, mats);
        }

        private static void BuildSupplyStorage(Transform group, ExpansionMaterials mats)
        {
            // NE Bay: X in [-19.18, -16.13], Z in [+22.12, +28.40]; doorway from Spine Corridor at Z in [+23.60, +25.00]
            RemanenciaHotelExpansionShared.EnsureDoorwayWallZ(
                group, "WestAnnex_StorageWallW",
                EastCorrWallMinX, EastCorrWallMaxX, PortalMaxZ + WallT, AnnexMaxZ, 23.60f, 25.00f,
                FloorY, 2.24f, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete, mats.IndustrialMetal,
                baseboardWest: true, baseboardEast: true);

            // Internal storage bay divider nibs along North-East zone (leaving >= 1.90 m wide central aisle)
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestAnnex_Storage_AlcoveNibE",
                -17.45f, AnnexMaxX, 25.90f, 26.08f,
                FloorY, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);

            // Low concrete material-staging curb along North wall
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_Storage_FloorCurbN",
                new Vector3(-17.75f, FloorY + 0.08f, 28.05f), Quaternion.identity,
                new Vector3(2.60f, 0.16f, 0.56f), mats.ColumnConcrete, keepCollider: true);

            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_Storage_PlasterPatchE",
                new Vector3(AnnexMaxX - 0.015f, FloorY + 1.35f, 23.80f), Quaternion.identity,
                new Vector3(0.02f, 2.20f, 2.80f), mats.PlasterWall, keepCollider: false);
        }

        private static void BuildElectricalMechanicalRoom(Transform group, ExpansionMaterials mats, Mesh pipeMesh)
        {
            // NW Bay: X in [-27.00, -21.82], Z in [+21.11, +28.40]; wide service portal Z in [+23.40, +25.20] (1.80 m clear)
            RemanenciaHotelExpansionShared.EnsureDoorwayWallZ(
                group, "WestAnnex_ElecMechWallE",
                WestCorrWallMinX, WestCorrWallMaxX, WestRoomsMidPartitionZ + WallT * 0.5f, AnnexMaxZ, 23.40f, 25.20f,
                FloorY, 2.28f, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete, mats.IndustrialMetal,
                baseboardWest: true, baseboardEast: true);

            // Dividing partition separating NW Elec/Mech from SW Unfinished Bay at Z = 21.00
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestAnnex_WestBays_DividerZ",
                AnnexMinX, WestCorrWallMinX, WestRoomsMidPartitionZ - WallT * 0.5f, WestRoomsMidPartitionZ + WallT * 0.5f,
                FloorY, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);

            // Concrete housekeeping equipment pad along far West wall + industrial switchgear housings (non-blocking aisle)
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_Elec_EquipmentPadW",
                new Vector3(-26.32f, FloorY + 0.09f, 24.80f), Quaternion.identity,
                new Vector3(1.16f, 0.18f, 5.20f), mats.ColumnConcrete, keepCollider: true);

            for (int c = 0; c < 3; c++)
            {
                float cz = 22.90f + c * 1.65f;
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestAnnex_Elec_SwitchgearCab_{c}",
                    new Vector3(-26.55f, FloorY + 1.18f, cz), Quaternion.identity,
                    new Vector3(0.56f, 2.00f, 1.12f), mats.IndustrialMetal, keepCollider: true);
                RemanenciaHotelExpansionShared.EnsurePipeStub(group, $"WestAnnex_Elec_ConduitRise_{c}",
                    pipeMesh, mats.ElevatorDoorMetal,
                    new Vector3(-26.55f, CeilingY - 0.34f, cz),
                    new Vector3(0.06f, 0.68f, 0.06f), Quaternion.identity);
            }

            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestAnnex_Elec_Fixture",
                new Vector3(-24.20f, CeilingY - 0.06f, 24.60f), alignAlongX: false, lit: true, mats);
        }

        private static void BuildUnfinishedConstructionBay(Transform group, ExpansionMaterials mats, Mesh pipeMesh)
        {
            // SW Bay: X in [-27.00, -21.82], Z in [+13.00, +20.89]; wide portal Z in [+16.60, +18.60] (2.00 m clear)
            RemanenciaHotelExpansionShared.EnsureDoorwayWallZ(
                group, "WestAnnex_UnfinishedBayWallE",
                WestCorrWallMinX, WestCorrWallMaxX, AnnexMinZ, WestRoomsMidPartitionZ - WallT * 0.5f, 16.60f, 18.60f,
                FloorY, 2.28f, FloorY, CeilingY, mats.WallConcrete, mats.BaseboardConcrete, mats.IndustrialMetal,
                baseboardWest: true, baseboardEast: true);

            // Unfinished concrete structural column & partial unplastered partition stub in interior (plenty of clearance around it)
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestAnnex_Unfinished_MidColumn",
                new Vector3(-24.40f, FloorY + ClearHeight * 0.5f, 17.60f), Quaternion.identity,
                new Vector3(0.42f, ClearHeight, 0.42f), mats.ColumnConcrete, keepCollider: true);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestAnnex_Unfinished_LowBlockworkStub",
                -24.49f, -24.31f, 13.00f, 15.60f,
                FloorY, FloorY, FloorY + 1.32f, mats.WallConcrete, mats.BaseboardConcrete);

            // Exposed floor wet-wall drain pipe stub & ceiling conduit drop
            RemanenciaHotelExpansionShared.EnsurePipeStub(group, "WestAnnex_Unfinished_DrainStub",
                pipeMesh, mats.PipeCopperRust,
                new Vector3(-25.80f, FloorY + 0.34f, 14.40f),
                new Vector3(0.065f, 0.68f, 0.065f), Quaternion.identity);

            // Deliberate recessed sealed West continuation frame on far West wall (Z = 17.60)
            RemanenciaHotelExpansionShared.EnsureSealedContinuationFrame(
                group, "WestAnnex_Unfinished_SealedWestFrame",
                new Vector3(AnnexMinX + 0.025f, FloorY, 17.60f),
                alongZ: true, openingWidth: 2.20f, height: 2.30f, frameMat: mats.ColumnConcrete);
        }

        private static void BuildSignage(Transform group)
        {
            float signY = FloorY + 2.50f; // -47.500 m (matches Hotel_Sign_SurveillanceRoom & SWMaintenance)

            // 1. Existing unnamed Ground-Floor functional rooms/sections in North Wing M1
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "Hotel_Sign_BanquetHall", "BanquetHall",
                "SALÓN DE EVENTOS", "BANQUET HALL", darkBronzeStyle: true,
                new Vector3(11.60f, signY, 26.122f), Quaternion.identity, widthMeters: 1.56f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "Hotel_Sign_HousekeepingUtility", "HousekeepingUtility",
                "CUARTO DE SERVICIO", "UTILITY ROOM", darkBronzeStyle: false,
                new Vector3(-11.878f, signY, 20.50f), Quaternion.Euler(0f, 90f, 0f), widthMeters: 1.44f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "Hotel_Sign_HousekeepingLinen", "HousekeepingLinen",
                "ROPERÍA", "LINEN ROOM", darkBronzeStyle: false,
                new Vector3(-11.878f, signY, 26.10f), Quaternion.Euler(0f, 90f, 0f), widthMeters: 1.32f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "Hotel_Sign_NWServiceStaircase", "NWServiceStaircase",
                "ESCALERA DE SERVICIO", "SERVICE STAIRCASE", darkBronzeStyle: false,
                new Vector3(-10.80f, signY, 28.645f), Quaternion.Euler(0f, 180f, 0f), widthMeters: 1.56f);

            // 2. Newly added Module A — West Service Annex portal & 4 functional bays
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestAnnex_Sign_EntryPortal", "WestServiceAnnex",
                "ANEXO DE SERVICIO OESTE", "WEST SERVICE ANNEX", darkBronzeStyle: false,
                new Vector3(-15.855f, FloorY + 2.70f, 20.70f), Quaternion.Euler(0f, 90f, 0f), widthMeters: 1.56f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestAnnex_Sign_MaintenanceWorkshop", "MaintenanceWorkshop",
                "TALLER DE MANTENIMIENTO", "MAINTENANCE WORKSHOP", darkBronzeStyle: false,
                new Vector3(-19.415f, signY, 16.90f), Quaternion.Euler(0f, -90f, 0f), widthMeters: 1.56f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestAnnex_Sign_SupplyStorage", "SupplyStorage",
                "ALMACÉN DE SUMINISTROS", "SUPPLY STORAGE", darkBronzeStyle: false,
                new Vector3(-19.415f, signY, 24.30f), Quaternion.Euler(0f, -90f, 0f), widthMeters: 1.52f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestAnnex_Sign_ElectricalMechanical", "ElectricalMechanical",
                "CUARTO ELÉCTRICO Y MECÁNICO", "ELECTRICAL & MECHANICAL", darkBronzeStyle: false,
                new Vector3(-21.585f, signY, 24.30f), Quaternion.Euler(0f, 90f, 0f), widthMeters: 1.60f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestAnnex_Sign_UnfinishedBay", "UnfinishedBayWest",
                "ÁREA EN OBRA - OESTE", "UNFINISHED BAY - WEST", darkBronzeStyle: false,
                new Vector3(-21.585f, signY, 17.60f), Quaternion.Euler(0f, 90f, 0f), widthMeters: 1.52f);
        }

        private static void BuildAmbientEcology(Transform group)
        {
            ExpansionEcologyAssets eco = RemanenciaHotelExpansionShared.LoadEcologyAssets();
            Quaternion floorRotA = Quaternion.Euler(90f, 22f, 0f);
            Quaternion floorRotB = Quaternion.Euler(90f, -48f, 0f);
            Quaternion floorRotC = Quaternion.Euler(90f, 115f, 0f);

            // 1. Spine Corridor: 1 restrained seepage stain near North chase
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestAnnex_Eco_CorrSeepageN",
                eco.DecalQuad, eco.DampSeepage,
                new Vector3(-20.42f, FloorY + 0.003f, 26.80f), floorRotA, new Vector3(1.15f, 0.85f, 1f));

            // 2. Maintenance Workshop (SE): 1 wall runoff + small mycelium at copper riser base
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestAnnex_Eco_WorkshopWallRunoff",
                eco.DecalQuad, eco.DampWallRunoff,
                new Vector3(-16.145f, FloorY + 1.05f, 14.30f), Quaternion.Euler(0f, -90f, 0f), new Vector3(0.75f, 1.35f, 1f));
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestAnnex_Eco_WorkshopMycelium",
                eco.MyceliumWeb, eco.Mycelium,
                new Vector3(-16.32f, FloorY + 0.008f, 14.30f), Quaternion.Euler(0f, 35f, 0f), new Vector3(0.62f, 0.62f, 0.62f));

            // 3. Supply Storage (NE): 1 floor damp pool in NE corner (no fungi/flora)
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestAnnex_Eco_StorageFloorPool",
                eco.DecalQuad, eco.DampFloorPool,
                new Vector3(-17.05f, FloorY + 0.003f, 27.10f), floorRotB, new Vector3(1.30f, 0.95f, 1f));

            // 4. Electrical / Mechanical (NW): 1 subtle seepage stain in NW corner (kept dry/clean otherwise)
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestAnnex_Eco_ElecSeepageNW",
                eco.DecalQuad, eco.DampSeepage,
                new Vector3(-25.80f, FloorY + 0.003f, 27.55f), floorRotC, new Vector3(0.95f, 0.72f, 1f));

            // 5. Unfinished Construction Bay (SW): small fungi cluster + vegetal root/leaf tuft near drain stub
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestAnnex_Eco_UnfinishedFungi",
                eco.FungalCluster, eco.FungalCap,
                new Vector3(-25.82f, FloorY + 0.002f, 14.38f), Quaternion.Euler(0f, 64f, 0f), new Vector3(0.70f, 0.65f, 0.70f));
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestAnnex_Eco_UnfinishedRoot",
                eco.VegetalRoot, eco.VegetalRootMat,
                new Vector3(-25.65f, FloorY + 0.004f, 14.52f), Quaternion.Euler(0f, -28f, 0f), new Vector3(0.75f, 0.75f, 0.75f));
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestAnnex_Eco_UnfinishedLeaf",
                eco.VegetalLeaf, eco.VegetalLeafMat,
                new Vector3(-25.78f, FloorY + 0.004f, 14.45f), Quaternion.Euler(0f, 18f, 0f), new Vector3(0.68f, 0.68f, 0.68f));
        }
    }
}
