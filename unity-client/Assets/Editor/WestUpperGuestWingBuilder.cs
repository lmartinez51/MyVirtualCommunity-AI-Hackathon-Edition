using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Dedicated, idempotent Editor builder for Module B — First Upper Floor West Guest Wing &amp;
    /// Reversible Circulation Loop (Implementation: Western Hotel Expansion).
    ///
    /// Connects the Northwest Service Staircase Upper Landing (South portal at Z = +28.80, X in [-11.50, -9.90])
    /// to a 2.00 m clear West Upper Guest Corridor (X in [-11.50, -9.50], Z in [+15.00, +28.69]), serving
    /// four repetitive hotel guest-room shells (Rooms 201–204) with construction-state variations plus one
    /// Support/Linen closet and a reserved future room bay, and continues east via a 2.00 m Transverse
    /// Connector (Z in [+15.00, +17.00]) through a controlled doorway into UpperElevatorApproach_EastCorridor.
    ///
    /// Strictly maintains &gt;= 0.480 m clearance around NorthWing_Lightwell_SkylightCap, +0.008 m clearance
    /// above Planta Baja ceilings, zero Unity Light additions (exact 18-light budget preserved), and
    /// zero runtime MonoBehaviours.
    /// </summary>
    public static class WestUpperGuestWingBuilder
    {
        public const string RootName = BackroomsLevel1Builder.WestUpperGuestWingRootName;

        // Shared upper-floor structural elevation constants (matching 07.15 / 07.17 / 07.23)
        public const float FloorY = NorthUpperGalleryBuilder.GalleryFloorY;                 // -46.400f
        public const float SlabThickness = NorthUpperGalleryBuilder.SlabThickness;        //   0.200f
        public const float SlabBottomY = FloorY - SlabThickness;                          // -46.600f
        public const float CeilingSoffitY = NorthUpperGalleryBuilder.GalleryCeilingSoffitY; // -43.550f
        public const float CeilingTopY = CeilingSoffitY + SlabThickness;                  // -43.350f
        public const float ClearHeight = CeilingSoffitY - FloorY;                         //   2.850f
        public const float WallT = 0.220f;
        public const float OuterWallT = 0.260f;
        public const float SupportPlenumBottomY = UpperElevatorApproachBuilder.SupportPlenumBottomY; // -46.940f

        // Staircase South Portal (Z = 28.80, X in [-11.500, -9.900] -> 1.600 m clear width)
        public const float StairPortalMinX = -11.500f;
        public const float StairPortalMaxX = -9.900f;
        public const float StairPortalClearWidthX = StairPortalMaxX - StairPortalMinX;    //   1.600f
        public const float PortalClearHeightY = 2.240f;
        public const float StairWallCenterZ = NorthwestServiceStaircaseBuilder.EnvelopeMinZ; // +28.800f
        public const float StairWallMinZ = StairWallCenterZ - WallT * 0.5f;               // +28.690f
        public const float StairWallMaxZ = StairWallCenterZ + WallT * 0.5f;               // +28.910f

        // West Upper Main Corridor (clear X in [-11.500, -9.500] = 2.000 m; Z in [+15.000, +28.690])
        public const float CorridorMinX = -11.500f;
        public const float CorridorMaxX = -9.500f;
        public const float CorridorWallWMinX = CorridorMinX - WallT;                      // -11.720f
        public const float CorridorWallEMaxX = CorridorMaxX + WallT;                      //  -9.280f
        public const float CorridorMinZ = 15.000f;
        public const float CorridorMaxZ = StairWallMinZ;                                  // +28.690f
        public const float CorridorOuterMinZ = CorridorMinZ - WallT;                      // +14.780f

        // West-side Guest Rooms 201–203 (X in [-15.870, -11.720]) & East-side Room 204 / Support (X in [-9.280, -6.000])
        public const float WestRoomsInnerMinX = NorthwestServiceStaircaseBuilder.ClearMinX; // -15.870f
        public const float WestRoomsOuterMinX = WestRoomsInnerMinX - OuterWallT;          // -16.130f
        public const float EastRoomsInnerMaxX = -6.000f;
        public const float EastRoomsOuterMaxX = EastRoomsInnerMaxX + WallT;               //  -5.780f (+0.480 m clear West of SkylightCap -5.300)

        // Transverse Connector (Z in [+15.000, +17.000] = 2.000 m clear; X in [-9.500, +5.780])
        public const float ConnectorMinZ = 15.000f;
        public const float ConnectorMaxZ = 17.000f;
        public const float ConnectorOuterMinZ = ConnectorMinZ - WallT;                    // +14.780f
        public const float ConnectorOuterMaxZ = ConnectorMaxZ + WallT;                    // +17.220f (+0.480 m clear South of SkylightCap +17.700)
        public const float ConnectorMaxX = UpperElevatorApproachBuilder.CorridorOuterMinX; // +5.780f
        public const float EastCorrPortalWallMaxX = UpperElevatorApproachBuilder.CorridorMinX; // +6.000f

        [MenuItem("My Virtual Community/Remanencia/Migrate Western Hotel Expansion — Full Expansion (Modules A + B)")]
        public static void MigrateWesternHotelExpansionAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {BackroomsLevel1Builder.ScenePath}.");
            }

            WestServiceAnnexBuilder.MigrateWestServiceAnnexInOpenScene(scene);
            MigrateWestUpperGuestWingInOpenScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, BackroomsLevel1Builder.ScenePath))
            {
                throw new InvalidOperationException($"Failed to save {BackroomsLevel1Builder.ScenePath} after Western Hotel Expansion.");
            }

            Debug.Log("[WestUpperGuestWingBuilder] Western Hotel Expansion (Modules A + B) migrated and saved cleanly.");
        }

        [MenuItem("My Virtual Community/Remanencia/Migrate Western Hotel Expansion — Module B (West Upper Guest Wing)")]
        public static void MigrateWestUpperGuestWingAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {BackroomsLevel1Builder.ScenePath}.");
            }

            MigrateWestUpperGuestWingInOpenScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, BackroomsLevel1Builder.ScenePath))
            {
                throw new InvalidOperationException($"Failed to save {BackroomsLevel1Builder.ScenePath} after Module B migration.");
            }

            Debug.Log("[WestUpperGuestWingBuilder] Module B — West Upper Guest Wing migrated and saved cleanly.");
        }

        public static void MigrateWestUpperGuestWingInOpenScene(Scene scene)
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
            Mesh pipeMesh = RemanenciaHotelExpansionShared.LoadOptionalPipeMesh();

            // 1. Trim existing NW Stair Upper Landing South wall & East Corridor West wall cleanly in-place
            TrimNorthwestLandingSouthWallInPlace(shell);
            TrimEastCorridorWestWallInPlace(shell);

            // 2. Build/update Hotel_WestUpperGuestWing root cleanly
            Transform wingRoot = RemanenciaHotelExpansionShared.EnsureSubgroup(shell, RootName);

            BuildStairPortal(RemanenciaHotelExpansionShared.EnsureSubgroup(wingRoot, "WestUpper_StairPortal"), mats);
            BuildMainCorridorAndShell(RemanenciaHotelExpansionShared.EnsureSubgroup(wingRoot, "WestUpper_MainCorridor"), mats);
            BuildGuestRooms201To204(RemanenciaHotelExpansionShared.EnsureSubgroup(wingRoot, "WestUpper_GuestRooms_201_204"), mats, pipeMesh);
            BuildSupportRoom(RemanenciaHotelExpansionShared.EnsureSubgroup(wingRoot, "WestUpper_SupportRoom"), mats, pipeMesh);
            BuildTransverseConnector(RemanenciaHotelExpansionShared.EnsureSubgroup(wingRoot, "WestUpper_TransverseConnector"), mats);
            BuildEastCorridorPortal(RemanenciaHotelExpansionShared.EnsureSubgroup(wingRoot, "WestUpper_EastCorrPortal"), mats);
            BuildSupportPlenumGirders(RemanenciaHotelExpansionShared.EnsureSubgroup(wingRoot, "WestUpper_SupportStructure"), mats);
            BuildSignage(RemanenciaHotelExpansionShared.EnsureSubgroup(wingRoot, "WestUpper_Signage"));
            BuildAmbientEcology(RemanenciaHotelExpansionShared.EnsureSubgroup(wingRoot, "WestUpper_AmbientEcology"));

            Physics.SyncTransforms();
        }

        public static bool VerifyStructurePresent(Transform architectureShell)
        {
            if (architectureShell == null) return false;
            Transform root = architectureShell.Find(RootName);
            if (root == null) return false;
            return root.Find("WestUpper_StairPortal") != null &&
                   root.Find("WestUpper_MainCorridor") != null &&
                   root.Find("WestUpper_GuestRooms_201_204") != null &&
                   root.Find("WestUpper_SupportRoom") != null &&
                   root.Find("WestUpper_TransverseConnector") != null &&
                   root.Find("WestUpper_EastCorrPortal") != null &&
                   root.Find("WestUpper_SupportStructure") != null &&
                   root.Find("WestUpper_Signage") != null;
        }

        private static void TrimNorthwestLandingSouthWallInPlace(Transform shell)
        {
            Transform stairRoot = shell.Find(BackroomsLevel1Builder.NorthwestServiceStaircaseRootName);
            if (stairRoot == null) throw new InvalidOperationException("Hotel_NorthwestServiceStaircase not found.");
            Transform upperShell = stairRoot.Find("NWStair_UpperLandingShell");
            if (upperShell == null) throw new InvalidOperationException("NWStair_UpperLandingShell not found.");

            Transform wallSouth = upperShell.Find("NWStair_UpperShell_WallSouth");
            if (wallSouth == null) throw new InvalidOperationException("NWStair_UpperShell_WallSouth not found.");

            float wallBotY = BackroomsLevel1Builder.CeilingY;
            float wallH = CeilingSoffitY - wallBotY;
            float wallMidY = wallBotY + wallH * 0.5f;

            // Preserve WallSouth in-place as West segment spanning X in [-16.130, -11.500]
            wallSouth.position = new Vector3(-13.815f, wallMidY, StairWallCenterZ);
            wallSouth.rotation = Quaternion.identity;
            wallSouth.localScale = new Vector3(4.630f, wallH, WallT);

            Transform baseSouth = upperShell.Find("NWStair_UpperShell_BaseboardSouth");
            if (baseSouth != null)
            {
                // Preserve BaseboardSouth cleanly on East pier X in [-9.900, -9.722]
                baseSouth.position = new Vector3(-9.811f, FloorY + 0.061f, NorthwestServiceStaircaseBuilder.ClearMinZ + 0.015f);
                baseSouth.rotation = Quaternion.identity;
                baseSouth.localScale = new Vector3(0.178f, 0.12f, 0.03f);
            }
        }

        private static void TrimEastCorridorWestWallInPlace(Transform shell)
        {
            Transform approachRoot = shell.Find(BackroomsLevel1Builder.UpperElevatorApproachRootName);
            if (approachRoot == null) throw new InvalidOperationException("Hotel_UpperElevatorApproach not found.");
            Transform eastCorr = approachRoot.Find("UpperElevatorApproach_EastCorridor");
            if (eastCorr == null) throw new InvalidOperationException("UpperElevatorApproach_EastCorridor not found.");

            Transform wallWest = eastCorr.Find("UpperElev_EastCorr_WallWest");
            if (wallWest == null) throw new InvalidOperationException("UpperElev_EastCorr_WallWest not found.");

            float wallH = CeilingSoffitY - SlabBottomY;
            float wallMidY = SlabBottomY + wallH * 0.5f;

            // Preserve WallWest in-place North of transverse connector opening (Z in [+17.000, +29.580])
            wallWest.position = new Vector3(UpperElevatorApproachBuilder.CorridorMinX - WallT * 0.5f, wallMidY, 23.290f);
            wallWest.rotation = Quaternion.identity;
            wallWest.localScale = new Vector3(WallT, wallH, 12.580f);

            Transform baseWest = eastCorr.Find("UpperElev_EastCorr_BaseboardW");
            if (baseWest != null)
            {
                baseWest.position = new Vector3(UpperElevatorApproachBuilder.CorridorMinX + 0.012f, FloorY + 0.060f, 23.285f);
                baseWest.rotation = Quaternion.identity;
                baseWest.localScale = new Vector3(0.024f, 0.120f, 12.570f);
            }
        }

        private static void BuildStairPortal(Transform group, ExpansionMaterials mats)
        {
            float botY = SupportPlenumBottomY; // -46.940f (+0.008m clear above NorthWing_CeilingSlab_West Y_top = -46.948f)
            float headerBotY = FloorY + PortalClearHeightY; // -44.160f

            // East pier completing split NWStair_UpperShell_WallSouth (X in [-9.900, -9.710])
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_StairPortal_WallEastPier",
                StairPortalMaxX, NorthwestServiceStaircaseBuilder.ClearMaxX, StairWallMinZ, StairWallMaxZ,
                FloorY, botY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete);

            // Baseboard strip immediately West of portal on Upper Landing South wall (X in [-11.688, -11.500])
            RemanenciaHotelExpansionShared.EnsureBox(
                group, "WestUpper_StairPortal_BaseboardW",
                new Vector3(-11.594f, FloorY + 0.061f, NorthwestServiceStaircaseBuilder.ClearMinZ + 0.015f),
                Quaternion.identity, new Vector3(0.188f, 0.12f, 0.03f), mats.BaseboardConcrete, false);

            // Corridor North shoulder closing the 0.21m step between Stairwell ClearMaxX (-9.71) and East Corridor wall (-9.50..-9.28)
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_StairPortal_ShoulderNE",
                NorthwestServiceStaircaseBuilder.ClearMaxX, CorridorWallEMaxX, StairWallMinZ, StairWallMaxZ,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete);

            // Overhead concrete transom & subfloor sill inside opening X in [-11.500, -9.900]
            float portalCenterX = 0.5f * (StairPortalMinX + StairPortalMaxX);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_StairPortal_Transom",
                new Vector3(portalCenterX, 0.5f * (headerBotY + CeilingSoffitY), StairWallCenterZ), Quaternion.identity,
                new Vector3(StairPortalClearWidthX, CeilingSoffitY - headerBotY, WallT), mats.WallConcrete, keepCollider: true);

            // Walkable concrete floor sill bridging UpperLanding_FloorSlab (Z_min = 28.914) to MainCorridor (Z_max = 28.690)
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_StairPortal_FloorSill",
                new Vector3(portalCenterX, SlabBottomY + SlabThickness * 0.5f, 28.802f), Quaternion.identity,
                new Vector3(StairPortalClearWidthX + 0.20f, SlabThickness, 0.224f), mats.FloorConcrete, keepCollider: true);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_StairPortal_SubfloorKick",
                new Vector3(portalCenterX, 0.5f * (botY + SlabBottomY), StairWallCenterZ), Quaternion.identity,
                new Vector3(StairPortalClearWidthX, SlabBottomY - botY, WallT), mats.WallConcrete, keepCollider: true);

            // Concrete portal reveals & flush metal threshold plate (non-colliding)
            float revealH = PortalClearHeightY - 0.004f;
            float revealMidY = FloorY + 0.002f + revealH * 0.5f;
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_StairPortal_RevealW",
                new Vector3(StairPortalMinX + 0.020f, revealMidY, StairWallCenterZ), Quaternion.identity,
                new Vector3(0.040f, revealH, WallT + 0.040f), mats.ColumnConcrete, false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_StairPortal_RevealE",
                new Vector3(StairPortalMaxX - 0.020f, revealMidY, StairWallCenterZ), Quaternion.identity,
                new Vector3(0.040f, revealH, WallT + 0.040f), mats.ColumnConcrete, false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_StairPortal_RevealTop",
                new Vector3(portalCenterX, headerBotY - 0.022f, StairWallCenterZ), Quaternion.identity,
                new Vector3(StairPortalClearWidthX, 0.044f, WallT + 0.040f), mats.ColumnConcrete, false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_StairPortal_ThresholdPlate",
                new Vector3(portalCenterX, FloorY + 0.002f, StairWallCenterZ), Quaternion.identity,
                new Vector3(StairPortalClearWidthX - 0.02f, 0.004f, WallT + 0.040f), mats.IndustrialMetal, false);
        }

        private static void BuildMainCorridorAndShell(Transform group, ExpansionMaterials mats)
        {
            // West wing unified slab covering Corridor + West Guest Rooms 201–203 (X in [-16.130, -9.280], Z in [+14.780, +28.690])
            float mainSlabWidthX = CorridorWallEMaxX - WestRoomsOuterMinX; // 6.850f
            float mainSlabCenterX = 0.5f * (WestRoomsOuterMinX + CorridorWallEMaxX);
            float mainSlabDepthZ = CorridorMaxZ - CorridorOuterMinZ; // 13.910f
            float mainSlabCenterZ = 0.5f * (CorridorOuterMinZ + CorridorMaxZ);

            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_WestWing_FloorSlab",
                new Vector3(mainSlabCenterX, SlabBottomY + SlabThickness * 0.5f, mainSlabCenterZ), Quaternion.identity,
                new Vector3(mainSlabWidthX, SlabThickness, mainSlabDepthZ), mats.FloorConcrete, keepCollider: true);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_WestWing_CeilingSlab",
                new Vector3(mainSlabCenterX, CeilingSoffitY + SlabThickness * 0.5f, mainSlabCenterZ), Quaternion.identity,
                new Vector3(mainSlabWidthX, SlabThickness, mainSlabDepthZ), mats.CeilingSoffit, keepCollider: true);

            // Sealed South end wall of West Main Corridor (Z in [14.780, 15.000], X in [-16.130, -9.500])
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_MainCorr_WallSouthCap",
                WestRoomsOuterMinX, CorridorMaxX, CorridorOuterMinZ, CorridorMinZ,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true);

            // Deliberate recessed future south continuation frame on Corridor South wall (X in [-11.50, -9.50])
            RemanenciaHotelExpansionShared.EnsureSealedContinuationFrame(
                group, "WestUpper_MainCorr_SouthFutureFrame",
                new Vector3(0.5f * (CorridorMinX + CorridorMaxX), FloorY, CorridorMinZ + 0.025f),
                alongZ: false, openingWidth: 1.40f, height: 2.24f, frameMat: mats.ColumnConcrete);

            // Outer West Wall behind Guest Rooms 201–203 (X in [-16.130, -15.870], Z in [15.000, 28.690])
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_WestOuterWall",
                WestRoomsOuterMinX, WestRoomsInnerMinX, CorridorMinZ, CorridorMaxZ,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardEast: true);

            // Structural corridor pilasters, overhead beams, conduit, seam, and emissive-only strips
            float corrCenterX = 0.5f * (CorridorMinX + CorridorMaxX); // -10.500f
            float[] beamZs = { 28.10f, 24.20f, 19.70f, 15.10f };
            for (int i = 0; i < beamZs.Length; i++)
            {
                float bz = beamZs[i];
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestUpper_MainCorr_Beam_{i}",
                    new Vector3(corrCenterX, CeilingSoffitY - 0.12f, bz), Quaternion.identity,
                    new Vector3(1.996f, 0.24f, 0.24f), mats.ColumnConcrete, keepCollider: false);
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestUpper_MainCorr_PilasterW_{i}",
                    new Vector3(CorridorMinX + 0.035f, FloorY + ClearHeight * 0.5f, bz), Quaternion.identity,
                    new Vector3(0.07f, ClearHeight - 0.004f, 0.24f), mats.ColumnConcrete, keepCollider: false);
                if (i != 3) // Keep junction at Z=15.10 East side clear into Transverse Connector
                {
                    RemanenciaHotelExpansionShared.EnsureBox(group, $"WestUpper_MainCorr_PilasterE_{i}",
                        new Vector3(CorridorMaxX - 0.035f, FloorY + ClearHeight * 0.5f, bz), Quaternion.identity,
                        new Vector3(0.07f, ClearHeight - 0.004f, 0.24f), mats.ColumnConcrete, keepCollider: false);
                }
            }

            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_MainCorr_FloorSeam",
                new Vector3(corrCenterX, FloorY + 0.002f, 0.5f * (CorridorMinZ + CorridorMaxZ)), Quaternion.identity,
                new Vector3(0.024f, 0.004f, 13.30f), mats.BaseboardConcrete, keepCollider: false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_MainCorr_OverheadConduit",
                new Vector3(CorridorMinX + 0.13f, CeilingSoffitY - 0.10f, 0.5f * (CorridorMinZ + CorridorMaxZ)), Quaternion.identity,
                new Vector3(0.036f, 0.036f, 13.20f), mats.IndustrialMetal, keepCollider: false);

            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestUpper_MainCorr_FixtureN",
                new Vector3(corrCenterX, CeilingSoffitY - 0.06f, 26.20f), alignAlongX: false, lit: true, mats);
            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestUpper_MainCorr_FixtureMid",
                new Vector3(corrCenterX, CeilingSoffitY - 0.06f, 21.80f), alignAlongX: false, lit: false, mats);
            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestUpper_MainCorr_FixtureS",
                new Vector3(corrCenterX, CeilingSoffitY - 0.06f, 16.40f), alignAlongX: false, lit: true, mats);
        }

        private static void BuildGuestRooms201To204(Transform group, ExpansionMaterials mats, Mesh pipeMesh)
        {
            // West-side Corridor Wall (X in [-11.720, -11.500]) divided into repetitive hotel room bays 201, 202, 203
            // 1. Room 201 (Z in [+24.300, +28.690], doorway Z in [+26.200, +27.300]) — State 1: partial plaster & framed wet-wall bath alcove
            RemanenciaHotelExpansionShared.EnsureDoorwayWallZ(
                group, "WestUpper_Room201_WallE",
                CorridorWallWMinX, CorridorMinX, 24.300f, CorridorMaxZ, 26.200f, 27.300f,
                FloorY, PortalClearHeightY, FloorY, CeilingSoffitY,
                mats.PlasterWall, mats.BaseboardConcrete, mats.IndustrialMetal,
                baseboardWest: true, baseboardEast: true);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_Room201_DividerS",
                WestRoomsInnerMinX, CorridorWallWMinX, 24.080f, 24.300f,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);
            Transform r201 = RemanenciaHotelExpansionShared.EnsureSubgroup(group, "WestUpper_GuestRoom_201");
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                r201, "Room201_BathWetWallN",
                -13.600f, CorridorWallWMinX, 25.720f, 25.900f,
                FloorY, FloorY, CeilingSoffitY, mats.PlasterWall, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                r201, "Room201_BathSidePier",
                -13.600f, -13.420f, 24.900f, 25.720f,
                FloorY, FloorY, CeilingSoffitY, mats.PlasterWall, mats.BaseboardConcrete,
                baseboardWest: true, baseboardEast: true);
            RemanenciaHotelExpansionShared.EnsureBox(r201, "Room201_BathCeramicStrip",
                new Vector3(-11.735f, FloorY + 0.72f, 25.00f), Quaternion.identity,
                new Vector3(0.022f, 1.05f, 1.30f), mats.AgedCeramicPatch, keepCollider: false);

            // 2. Room 202 (Z in [+19.800, +24.080], doorway Z in [+21.700, +22.800]) — State 2: exposed concrete & half-height wet-wall stub
            RemanenciaHotelExpansionShared.EnsureDoorwayWallZ(
                group, "WestUpper_Room202_WallE",
                CorridorWallWMinX, CorridorMinX, 19.800f, 24.080f, 21.700f, 22.800f,
                FloorY, PortalClearHeightY, FloorY, CeilingSoffitY,
                mats.WallConcrete, mats.BaseboardConcrete, mats.ColumnConcrete,
                baseboardWest: true, baseboardEast: true);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_Room202_DividerS",
                WestRoomsInnerMinX, CorridorWallWMinX, 19.580f, 19.800f,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);
            Transform r202 = RemanenciaHotelExpansionShared.EnsureSubgroup(group, "WestUpper_GuestRoom_202");
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                r202, "Room202_IncompleteWetWallStub",
                -13.500f, CorridorWallWMinX, 21.220f, 21.400f,
                FloorY, FloorY, FloorY + 1.28f, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);
            RemanenciaHotelExpansionShared.EnsureBox(r202, "Room202_FloorSlabJoint",
                new Vector3(-13.80f, FloorY + 0.002f, 21.95f), Quaternion.identity,
                new Vector3(3.80f, 0.004f, 0.025f), mats.BaseboardConcrete, keepCollider: false);

            // 3. Room 203 (Z in [+15.000, +19.580], doorway Z in [+17.200, +18.300]) — State 3: unfinished plumbing & electrical rough-ins
            RemanenciaHotelExpansionShared.EnsureDoorwayWallZ(
                group, "WestUpper_Room203_WallE",
                CorridorWallWMinX, CorridorMinX, CorridorMinZ, 19.580f, 17.200f, 18.300f,
                FloorY, PortalClearHeightY, FloorY, CeilingSoffitY,
                mats.WallConcrete, mats.BaseboardConcrete, mats.IndustrialMetal,
                baseboardWest: true, baseboardEast: true);
            Transform r203 = RemanenciaHotelExpansionShared.EnsureSubgroup(group, "WestUpper_GuestRoom_203");
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                r203, "Room203_WetWallChaseStub",
                -13.500f, CorridorWallWMinX, 16.500f, 16.680f,
                FloorY, FloorY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);
            RemanenciaHotelExpansionShared.EnsurePipeStub(r203, "Room203_BathCopperRiser",
                pipeMesh, mats.PipeCopperRust,
                new Vector3(-12.20f, FloorY + 0.65f, 15.65f),
                new Vector3(0.055f, 1.30f, 0.055f), Quaternion.identity);
            RemanenciaHotelExpansionShared.EnsurePipeStub(r203, "Room203_BathDrainStub",
                pipeMesh, mats.IndustrialMetal,
                new Vector3(-12.70f, FloorY + 0.004f, 15.90f),
                new Vector3(0.16f, 0.008f, 0.16f), Quaternion.identity);
            RemanenciaHotelExpansionShared.EnsureBox(r203, "Room203_WallJunctionBox",
                new Vector3(WestRoomsInnerMinX + 0.035f, FloorY + 1.38f, 17.80f), Quaternion.identity,
                new Vector3(0.06f, 0.24f, 0.18f), mats.IndustrialMetal, keepCollider: false);

            // East-side Floor/Ceiling Slabs for Support Room + Guest Room 204 (X in [-9.280, -5.780], Z in [+20.580, +28.690])
            float eastSpanX = EastRoomsOuterMaxX - CorridorWallEMaxX; // 3.500f
            float eastCenterX = 0.5f * (CorridorWallEMaxX + EastRoomsOuterMaxX);
            float eastSpanZ = CorridorMaxZ - 20.580f; // 8.110f
            float eastCenterZ = 0.5f * (20.580f + CorridorMaxZ);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_EastRooms_FloorSlab",
                new Vector3(eastCenterX, SlabBottomY + SlabThickness * 0.5f, eastCenterZ), Quaternion.identity,
                new Vector3(eastSpanX, SlabThickness, eastSpanZ), mats.FloorConcrete, keepCollider: true);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_EastRooms_CeilingSlab",
                new Vector3(eastCenterX, CeilingSoffitY + SlabThickness * 0.5f, eastCenterZ), Quaternion.identity,
                new Vector3(eastSpanX, SlabThickness, eastSpanZ), mats.CeilingSoffit, keepCollider: true);

            // 4. Room 204 (X in [-9.280, -6.000], Z in [+20.800, +25.100], doorway Z in [+22.400, +23.500]) — State 4: partial bath & unplastered shell
            RemanenciaHotelExpansionShared.EnsureDoorwayWallZ(
                group, "WestUpper_Room204_WallW",
                CorridorMaxX, CorridorWallEMaxX, 20.580f, 25.100f, 22.400f, 23.500f,
                FloorY, PortalClearHeightY, FloorY, CeilingSoffitY,
                mats.WallConcrete, mats.BaseboardConcrete, mats.IndustrialMetal,
                baseboardWest: true, baseboardEast: true);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_Room204_WallS",
                CorridorWallEMaxX, EastRoomsOuterMaxX, 20.580f, 20.800f,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_Room204_WallE",
                EastRoomsInnerMaxX, EastRoomsOuterMaxX, 20.800f, 25.100f,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardWest: true);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_Room204_DividerN",
                CorridorWallEMaxX, EastRoomsOuterMaxX, 25.100f, 25.320f,
                FloorY, SlabBottomY, CeilingSoffitY, mats.PlasterWall, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);

            Transform r204 = RemanenciaHotelExpansionShared.EnsureSubgroup(group, "WestUpper_GuestRoom_204");
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                r204, "Room204_BathPartialPartition",
                -7.600f, EastRoomsInnerMaxX, 21.950f, 22.130f,
                FloorY, FloorY, CeilingSoffitY, mats.PlasterWall, mats.BaseboardConcrete,
                baseboardNorth: true, baseboardSouth: true);
            RemanenciaHotelExpansionShared.EnsureBox(r204, "Room204_ExposedDoorHingeA",
                new Vector3(CorridorWallEMaxX + 0.012f, FloorY + 0.55f, 22.42f), Quaternion.identity,
                new Vector3(0.025f, 0.11f, 0.03f), mats.IndustrialMetal, keepCollider: false);
            RemanenciaHotelExpansionShared.EnsureBox(r204, "Room204_ExposedDoorHingeB",
                new Vector3(CorridorWallEMaxX + 0.012f, FloorY + 1.55f, 22.42f), Quaternion.identity,
                new Vector3(0.025f, 0.11f, 0.03f), mats.IndustrialMetal, keepCollider: false);

            // Sealed Future Room 205 Bay along East corridor wall (Z in [+17.000, +20.580], +0.48 m West of Lightwell)
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_FutureRoom205Bay_WallW",
                CorridorMaxX, CorridorWallEMaxX, ConnectorMaxZ, 20.580f,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardWest: true);
            RemanenciaHotelExpansionShared.EnsureSealedContinuationFrame(
                group, "WestUpper_FutureRoom205Bay_SealedFrame",
                new Vector3(CorridorMaxX - 0.025f, FloorY, 18.80f),
                alongZ: true, openingWidth: 1.10f, height: PortalClearHeightY, frameMat: mats.ColumnConcrete);
        }

        private static void BuildSupportRoom(Transform group, ExpansionMaterials mats, Mesh pipeMesh)
        {
            // Upper Linen / Support Room (X in [-9.280, -6.000], Z in [+25.320, +28.690]; +1.10 m West of Lightwell Overlook)
            RemanenciaHotelExpansionShared.EnsureDoorwayWallZ(
                group, "WestUpper_Support_WallW",
                CorridorMaxX, CorridorWallEMaxX, 25.320f, CorridorMaxZ, 26.400f, 27.500f,
                FloorY, PortalClearHeightY, FloorY, CeilingSoffitY,
                mats.WallConcrete, mats.BaseboardConcrete, mats.IndustrialMetal,
                baseboardWest: true, baseboardEast: true);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_Support_WallE",
                EastRoomsInnerMaxX, EastRoomsOuterMaxX, 25.320f, CorridorMaxZ,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardWest: true);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_Support_WallN",
                CorridorWallEMaxX, EastRoomsOuterMaxX, CorridorMaxZ, StairWallMaxZ,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardSouth: true);

            // Concrete housekeeping curb & riser stubs along East wall
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_Support_CurbE",
                new Vector3(EastRoomsInnerMaxX - 0.24f, FloorY + 0.08f, 27.00f), Quaternion.identity,
                new Vector3(0.46f, 0.16f, 2.20f), mats.ColumnConcrete, keepCollider: true);
            RemanenciaHotelExpansionShared.EnsurePipeStub(group, "WestUpper_Support_GalvRiser",
                pipeMesh, mats.ElevatorDoorMetal,
                new Vector3(EastRoomsInnerMaxX - 0.14f, FloorY + ClearHeight * 0.5f, 25.62f),
                new Vector3(0.06f, ClearHeight, 0.06f), Quaternion.identity);
        }

        private static void BuildTransverseConnector(Transform group, ExpansionMaterials mats)
        {
            // Clear 2.00 m wide connector linking WestUpper_MainCorridor (X = -9.500) east to UpperElev_EastCorridor (X = +5.780)
            // Strict Courtyard Lightwell clearance: North outer face Z = +17.220 (+0.480 m South of SkylightCap Zmin = +17.700)
            float slabMinX = CorridorWallEMaxX; // -9.280f (abuts WestWing slabs seamlessly along X = -9.280)
            float slabMaxX = ConnectorMaxX;     // +5.780f (abuts EastCorr floor/ceiling seamlessly along X = +5.780)
            float slabWidthX = slabMaxX - slabMinX; // 15.060f
            float slabCenterX = 0.5f * (slabMinX + slabMaxX); // -1.750f
            float slabDepthZ = ConnectorOuterMaxZ - ConnectorOuterMinZ; // 2.440f
            float slabCenterZ = 0.5f * (ConnectorOuterMinZ + ConnectorOuterMaxZ); // +16.000f

            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_Transverse_FloorSlab",
                new Vector3(slabCenterX, SlabBottomY + SlabThickness * 0.5f, slabCenterZ), Quaternion.identity,
                new Vector3(slabWidthX, SlabThickness, slabDepthZ), mats.FloorConcrete, keepCollider: true);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_Transverse_CeilingSlab",
                new Vector3(slabCenterX, CeilingSoffitY + SlabThickness * 0.5f, slabCenterZ), Quaternion.identity,
                new Vector3(slabWidthX, SlabThickness, slabDepthZ), mats.CeilingSoffit, keepCollider: true);

            // North & South enclosing sidewalls
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_Transverse_WallNorth",
                CorridorWallEMaxX, ConnectorMaxX, ConnectorMaxZ, ConnectorOuterMaxZ,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardSouth: true);
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_Transverse_WallSouth",
                CorridorMaxX, ConnectorMaxX, ConnectorOuterMinZ, ConnectorMinZ,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardNorth: true);

            // Rhythmic pilasters, cross-beams, conduit & emissive strips
            float[] bayXs = { -7.60f, -3.60f, 0.40f, 4.20f };
            for (int i = 0; i < bayXs.Length; i++)
            {
                float bx = bayXs[i];
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestUpper_Transverse_Beam_{i}",
                    new Vector3(bx, CeilingSoffitY - 0.12f, 16.00f), Quaternion.identity,
                    new Vector3(0.24f, 0.24f, 1.996f), mats.ColumnConcrete, keepCollider: false);
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestUpper_Transverse_PilasterN_{i}",
                    new Vector3(bx, FloorY + ClearHeight * 0.5f, ConnectorMaxZ - 0.035f), Quaternion.identity,
                    new Vector3(0.24f, ClearHeight - 0.004f, 0.07f), mats.ColumnConcrete, keepCollider: false);
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestUpper_Transverse_PilasterS_{i}",
                    new Vector3(bx, FloorY + ClearHeight * 0.5f, ConnectorMinZ + 0.035f), Quaternion.identity,
                    new Vector3(0.24f, ClearHeight - 0.004f, 0.07f), mats.ColumnConcrete, keepCollider: false);
            }

            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_Transverse_FloorSeam",
                new Vector3(-1.80f, FloorY + 0.002f, 16.00f), Quaternion.identity,
                new Vector3(14.80f, 0.004f, 0.024f), mats.BaseboardConcrete, keepCollider: false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_Transverse_OverheadConduit",
                new Vector3(-1.80f, CeilingSoffitY - 0.10f, ConnectorMaxZ - 0.13f), Quaternion.identity,
                new Vector3(14.60f, 0.036f, 0.036f), mats.IndustrialMetal, keepCollider: false);

            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestUpper_Transverse_FixtureW",
                new Vector3(-5.60f, CeilingSoffitY - 0.06f, 16.00f), alignAlongX: true, lit: true, mats);
            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestUpper_Transverse_FixtureM",
                new Vector3(-1.60f, CeilingSoffitY - 0.06f, 16.00f), alignAlongX: true, lit: false, mats);
            RemanenciaHotelExpansionShared.EnsureEmissiveUtilityStrip(
                group, "WestUpper_Transverse_FixtureE",
                new Vector3(2.40f, CeilingSoffitY - 0.06f, 16.00f), alignAlongX: true, lit: true, mats);
        }

        private static void BuildEastCorridorPortal(Transform group, ExpansionMaterials mats)
        {
            float headerBotY = FloorY + PortalClearHeightY;

            // South segment completing split UpperElev_EastCorr_WallWest (Z in [+11.800, +15.000], X in [+5.780, +6.000])
            RemanenciaHotelExpansionShared.EnsureSolidWallRect(
                group, "WestUpper_EastCorrPortal_WallWestSouth",
                ConnectorMaxX, EastCorrPortalWallMaxX, UpperElevatorApproachBuilder.CorridorMinZ, ConnectorMinZ,
                FloorY, SlabBottomY, CeilingSoffitY, mats.WallConcrete, mats.BaseboardConcrete,
                baseboardEast: true);

            // Overhead transom framing 2.00 m x 2.24 m opening into East Corridor (Z in [15.000, 17.000]); UpperElev_EastCorr_FloorSlab already covers X=[5.780, 6.000]
            float portalCenterX = 0.5f * (ConnectorMaxX + EastCorrPortalWallMaxX);
            float portalCenterZ = 0.5f * (ConnectorMinZ + ConnectorMaxZ);
            float portalWidthZ = ConnectorMaxZ - ConnectorMinZ;
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_EastCorrPortal_Transom",
                new Vector3(portalCenterX, 0.5f * (headerBotY + CeilingSoffitY), portalCenterZ), Quaternion.identity,
                new Vector3(WallT, CeilingSoffitY - headerBotY, portalWidthZ), mats.WallConcrete, keepCollider: true);
            Transform staleEastKick = group.Find("WestUpper_EastCorrPortal_SubfloorKick");
            if (staleEastKick != null) UnityEngine.Object.DestroyImmediate(staleEastKick.gameObject);

            // Restrained architectural concrete reveals & flush threshold plate (non-colliding)
            float revealH = PortalClearHeightY - 0.004f;
            float revealMidY = FloorY + 0.002f + revealH * 0.5f;
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_EastCorrPortal_RevealS",
                new Vector3(portalCenterX, revealMidY, ConnectorMinZ + 0.020f), Quaternion.identity,
                new Vector3(WallT + 0.040f, revealH, 0.040f), mats.ColumnConcrete, false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_EastCorrPortal_RevealN",
                new Vector3(portalCenterX, revealMidY, ConnectorMaxZ - 0.020f), Quaternion.identity,
                new Vector3(WallT + 0.040f, revealH, 0.040f), mats.ColumnConcrete, false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_EastCorrPortal_RevealTop",
                new Vector3(portalCenterX, headerBotY - 0.022f, portalCenterZ), Quaternion.identity,
                new Vector3(WallT + 0.040f, 0.044f, portalWidthZ), mats.ColumnConcrete, false);
            RemanenciaHotelExpansionShared.EnsureBox(group, "WestUpper_EastCorrPortal_ThresholdPlate",
                new Vector3(portalCenterX, FloorY + 0.002f, portalCenterZ), Quaternion.identity,
                new Vector3(WallT + 0.040f, 0.004f, portalWidthZ - 0.02f), mats.IndustrialMetal, false);
        }

        private static void BuildSupportPlenumGirders(Transform group, ExpansionMaterials mats)
        {
            float girderH = SlabBottomY - SupportPlenumBottomY; // 0.340 m (bottom at -46.940 -> +0.008 m clear above -46.948 m lower ceilings)
            float girderMidY = SupportPlenumBottomY + girderH * 0.5f;

            // Concrete plenum transfer girders running along X = -10.50 & X = -13.80 under West Guest Wing, and along Z = +16.00 under Transverse Connector
            float[] wingGirderZs = { 28.10f, 24.20f, 19.70f, 15.10f };
            for (int i = 0; i < wingGirderZs.Length; i++)
            {
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestUpper_PlenumGirder_Wing_{i}",
                    new Vector3(-12.70f, girderMidY, wingGirderZs[i]), Quaternion.identity,
                    new Vector3(6.20f, girderH, 0.30f), mats.ColumnConcrete, keepCollider: false);
            }
            float[] transGirderXs = { -7.60f, -3.60f, 0.40f, 4.20f };
            for (int i = 0; i < transGirderXs.Length; i++)
            {
                RemanenciaHotelExpansionShared.EnsureBox(group, $"WestUpper_PlenumGirder_Trans_{i}",
                    new Vector3(transGirderXs[i], girderMidY, 16.00f), Quaternion.identity,
                    new Vector3(0.30f, girderH, 2.20f), mats.ColumnConcrete, keepCollider: false);
            }
        }

        private static void BuildSignage(Transform group)
        {
            float plaqueY = FloorY + 1.58f; // -44.820 m (matches Ground Floor room plaques 101-110)
            float signY = FloorY + 2.50f;   // -43.900 m (matches Hotel signage convention)

            // 1. Upper-floor guest room number plaques (201-204; Future Room 205 Bay intentionally remains unnumbered)
            RemanenciaHotelExpansionShared.EnsureRoomPlaque(
                group, "WestUpper_Room201_RoomPlaque", "201",
                new Vector3(CorridorMinX + 0.012f, plaqueY, 25.92f), Quaternion.Euler(0f, 90f, 0f));
            RemanenciaHotelExpansionShared.EnsureRoomPlaque(
                group, "WestUpper_Room202_RoomPlaque", "202",
                new Vector3(CorridorMinX + 0.012f, plaqueY, 21.42f), Quaternion.Euler(0f, 90f, 0f));
            RemanenciaHotelExpansionShared.EnsureRoomPlaque(
                group, "WestUpper_Room203_RoomPlaque", "203",
                new Vector3(CorridorMinX + 0.012f, plaqueY, 16.92f), Quaternion.Euler(0f, 90f, 0f));
            RemanenciaHotelExpansionShared.EnsureRoomPlaque(
                group, "WestUpper_Room204_RoomPlaque", "204",
                new Vector3(CorridorMaxX - 0.012f, plaqueY, 22.12f), Quaternion.Euler(0f, -90f, 0f));

            // 2. Bilingual wayfinding & functional identification across First Upper Floor
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestUpper_Sign_StairToWestWing", "WestGuestWing",
                "HABITACIONES 201-204", "WEST GUEST WING", darkBronzeStyle: false,
                new Vector3(-10.70f, signY, StairWallMaxZ + 0.015f), Quaternion.identity, widthMeters: 1.52f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestUpper_Sign_StairToNorthGallery", "NorthUpperGallery",
                "GALERÍA NORTE - NIVEL 1", "NORTH UPPER GALLERY", darkBronzeStyle: true,
                new Vector3(NorthwestServiceStaircaseBuilder.ClearMaxX - 0.015f, signY, 31.30f), Quaternion.Euler(0f, -90f, 0f), widthMeters: 1.56f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestUpper_Sign_SupportRoom", "UpperSupportRoom",
                "CUARTO DE BLANCOS - NIVEL 1", "UPPER LINEN & SUPPORT", darkBronzeStyle: false,
                new Vector3(CorridorMaxX - 0.015f, signY, 26.95f), Quaternion.Euler(0f, -90f, 0f), widthMeters: 1.56f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestUpper_Sign_LightwellOverlook", "LightwellOverlook",
                "MIRADOR DEL PATIO DE LUZ", "LIGHTWELL OVERLOOK", darkBronzeStyle: true,
                new Vector3(0.00f, signY, NorthUpperGalleryBuilder.GalleryClearMinZ + 0.012f), Quaternion.identity, widthMeters: 1.56f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestUpper_Sign_NorthGalleryToElevators", "NorthGalleryToElevators",
                "ELEVADORES - NIVEL 1", "UPPER ELEVATORS", darkBronzeStyle: true,
                new Vector3(7.20f, signY, NorthUpperGalleryBuilder.GalleryClearMinZ + 0.012f), Quaternion.identity, widthMeters: 1.48f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestUpper_Sign_TransverseToElevators", "TransverseToElevators",
                "PASILLO TRANSVERSAL - ELEVADORES", "EAST CONNECTOR - ELEVATORS", darkBronzeStyle: false,
                new Vector3(-10.50f, signY, CorridorMinZ + 0.015f), Quaternion.identity, widthMeters: 1.60f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestUpper_Sign_EastCorrToWestWing", "EastCorrToWestWing",
                "ALA OESTE - HABITACIONES 201-204", "WEST WING - ROOMS 201-204", darkBronzeStyle: false,
                new Vector3(UpperElevatorApproachBuilder.CorridorMinX + 0.015f, signY, 16.00f), Quaternion.Euler(0f, 90f, 0f), widthMeters: 1.60f);
            RemanenciaHotelExpansionShared.EnsureBilingualSign(
                group, "WestUpper_Sign_UpperElevatorsHeader", "UpperElevatorsHeader",
                "ELEVADORES - NIVEL 1", "ELEVATORS - FLOOR 1", darkBronzeStyle: true,
                new Vector3(3.445f, FloorY + 2.66f, 6.80f), Quaternion.Euler(0f, 90f, 0f), widthMeters: 1.60f);
        }

        private static void BuildAmbientEcology(Transform group)
        {
            ExpansionEcologyAssets eco = RemanenciaHotelExpansionShared.LoadEcologyAssets();

            // 1. Room 201: 1 wall runoff stain inside bath alcove
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestUpper_Eco_Room201_BathRunoff",
                eco.DecalQuad, eco.DampWallRunoff,
                new Vector3(-11.755f, FloorY + 0.92f, 25.00f), Quaternion.Euler(0f, -90f, 0f), new Vector3(0.70f, 1.15f, 1f));

            // (Room 202 intentionally left clean/dry for contrast)

            // 2. Room 203: 1 floor damp pool at drain stub + small bracket fungi on copper riser
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestUpper_Eco_Room203_FloorPool",
                eco.DecalQuad, eco.DampFloorPool,
                new Vector3(-12.70f, FloorY + 0.003f, 15.90f), Quaternion.Euler(90f, 42f, 0f), new Vector3(0.95f, 0.78f, 1f));
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestUpper_Eco_Room203_FungalBracket",
                eco.FungalBracket, eco.FungalCap,
                new Vector3(-12.20f, FloorY + 0.34f, 15.65f), Quaternion.Euler(0f, -45f, 0f), new Vector3(0.65f, 0.65f, 0.65f));

            // 3. Room 204: 1 restrained vegetal root/leaf tuft in SE corner
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestUpper_Eco_Room204_Root",
                eco.VegetalRoot, eco.VegetalRootMat,
                new Vector3(-6.50f, FloorY + 0.004f, 21.15f), Quaternion.Euler(0f, 125f, 0f), new Vector3(0.60f, 0.60f, 0.60f));
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestUpper_Eco_Room204_Leaf",
                eco.VegetalLeaf, eco.VegetalLeafMat,
                new Vector3(-6.46f, FloorY + 0.004f, 21.12f), Quaternion.Euler(0f, 70f, 0f), new Vector3(0.55f, 0.55f, 0.55f));

            // 4. Upper Support Room: 1 subtle floor seepage near riser
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestUpper_Eco_SupportSeepage",
                eco.DecalQuad, eco.DampSeepage,
                new Vector3(-6.50f, FloorY + 0.003f, 25.65f), Quaternion.Euler(90f, -15f, 0f), new Vector3(0.85f, 0.65f, 1f));

            // 5. Transverse Connector: 1 subtle wall runoff on North wall
            RemanenciaHotelExpansionShared.EnsureEcologyMesh(group, "WestUpper_Eco_TransverseRunoff",
                eco.DecalQuad, eco.DampWallRunoff,
                new Vector3(-1.80f, FloorY + 0.85f, 16.985f), Quaternion.Euler(0f, 180f, 0f), new Vector3(0.80f, 1.10f, 1f));
        }
    }
}
