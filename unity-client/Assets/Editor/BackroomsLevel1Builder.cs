using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent builder and targeted artifact migrator for Assets/Scenes/BackroomsLevel1Scene.unity:
    /// A full real-world scale 40m x 24m (960 m²) liminal Backrooms Level 0 maze (origin Y = -50.0m,
    /// clear height 2.85m), matching the actual footprint of the south block between Av. Benito Juárez
    /// and C. Ignacio Mariscal. Loaded additively when the player crosses the Threshold Veil inside
    /// the Building A South mysterious door.
    ///
    /// Includes:
    ///   - Seamless procedural Level 0 yellow wallpaper, damp mustard carpet & acoustic ceiling grid
    ///   - 24 fluorescent ceiling fixtures (steady, flickering & dead tubes) + ceiling void tiles
    ///   - Vast central pillared hall, long disorienting corridors & isolated rooms
    ///   - Strictly 1 lone workstation (1 desk + 1 laptop + 1 office chair) in a surreal random alcove
    ///   - 8 "Reality-Bridge" props ready for future live API integrations (Laptop, FM Radio, Alexa,
    ///     Diario de Juárez iPad, Juárez Live Weather/Clock Terminal, 90s Wall Payphone, CCTV Frame,
    ///     Thermal Receipt Printer)
    ///   - 12 original archival & anomalous artifacts plus Evidence Board PDN-00, Paquimé mask &
    ///     Anomalous Astral Compass dispersed across the 40x24m maze
    ///   - Level-Omega Vault Safe ("654321") in the far NW Vault Room holding "El Ojo del Umbral"
    ///   - Single Monumental Dimensional Mirror-Portal ("El Umbral de Lasser") in the far SW Chamber
    ///     (~40m diagonally away from the NE entrance!)
    /// </summary>
    public static class BackroomsLevel1Builder
    {
        public const string ScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        public const float BaseY = -50.00f;
        public const float ClearHeight = 2.85f;
        public const float CeilingY = BaseY + ClearHeight; // -47.15f
        public const float HalfWidthX = 20.0f;  // Total 40.0m (East-West: Mariscal <-> Av. Juárez)
        public const float HalfDepthZ = 12.0f;  // Total 24.0m (North-South: Azucenas <-> Farmacia Juárez)

        // Canonical texture & material paths (preserving existing Backrooms_* filenames & .meta GUIDs)
        public const string WallConcreteTexPath = "Assets/Textures/Environment/T_Backrooms_YellowWallpaper.png";
        public const string FloorConcreteTexPath = "Assets/Textures/Environment/T_Backrooms_DampCarpet.png";
        public const string CeilingSoffitTexPath = "Assets/Textures/Environment/T_Backrooms_CeilingGrid.png";
        public const string ColumnConcreteTexPath = "Assets/Textures/Environment/T_Remanencia_Level0_ConcreteColumn.png";
        public const string PlasterWallTexPath = "Assets/Textures/Environment/T_Remanencia_Level0_PlasterWall.png";

        public const string WallConcreteMatPath = "Assets/Settings/Backrooms_YellowWallpaper.mat";
        public const string FloorConcreteMatPath = "Assets/Settings/Backrooms_DampCarpet.mat";
        public const string CeilingSoffitMatPath = "Assets/Settings/Backrooms_CeilingGrid.mat";
        public const string BaseboardMatPath = "Assets/Settings/Backrooms_Baseboard.mat";
        public const string FluorOnMatPath = "Assets/Settings/Backrooms_FluorescentOn.mat";
        public const string FluorOffMatPath = "Assets/Settings/Backrooms_FluorescentOff.mat";
        public const string CeilingVoidMatPath = "Assets/Settings/Backrooms_CeilingVoid.mat";
        public const string ColumnConcreteMatPath = "Assets/Settings/Remanencia_Level0_ConcreteColumn.mat";
        public const string PlasterWallMatPath = "Assets/Settings/Remanencia_Level0_PlasterTerracottaWall.mat";
        public const string IndustrialMetalMatPath = "Assets/Settings/Remanencia_Level0_IndustrialMetal.mat";
        public const string UtilityWarmOnMatPath = "Assets/Settings/Remanencia_Level0_UtilityWarmOn.mat";

        // Curated subset of preserved interior partition walls receiving weathered plaster / faded terracotta skim-coat
        private static readonly HashSet<string> PlasterPartitionWallNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Wall_NE_ArrivalSouth",
            "Wall_NWVault_East",
            "Wall_NWVault_SouthW",
            "Wall_NWVault_SouthE",
            "Wall_SWPortal_EastN",
            "Wall_SWPortal_EastS",
            "Wall_SWPortal_North"
        };

        // Obsolete legacy Backrooms labyrinth interior walls explicitly replaced by the Hotel de las Palomas
        // ground-floor architecture (entrance vestibule, open reception/lobby, twin elevator core,
        // double-loaded guest-room corridor, 6 empty guest-room shells, and service wing bulkhead).
        private static readonly HashSet<string> ObsoleteLegacyMazeWallNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Wall_NE_SightlineBaffle",
            "Wall_NorthCorridor_SouthA",
            "Wall_NorthCorridor_AlcoveW",
            "Wall_NorthCorridor_Divider",
            "Wall_NCenter_East",
            "Wall_NCenter_SouthL",
            "Wall_NCenter_SouthR",
            "Wall_NCenter_West",
            "Wall_EastWing_WestN",
            "Wall_EastWing_WorkstationN",
            "Wall_EastWing_WorkstationE",
            "Wall_SE_NorthE",
            "Wall_SE_NorthW",
            "Wall_SE_West",
            "Wall_SCenter_NorthE",
            "Wall_SCenter_NorthW",
            "Wall_SCenter_West",
            "Wall_SWLab_NorthE",
            "Wall_SWLab_Baffle"
        };

        public const string HotelArchitectureRootName = "Hotel_GroundFloor_Architecture";
        public const string HotelEnvironmentalIdentityRootName = "Hotel_Environmental_Identity";
        public const string NorthWingM1RootName = "Hotel_NorthWing_M1";
        public const string HotelNarrativeEvidenceRootName = "Hotel_Narrative_Evidence";
        public const string HotelEarlyEcologyRootName = "Hotel_Early_Ecology";
        public const string HotelFaunalTracesRootName = "Hotel_Faunal_Traces";
        public const string HotelFirstLivingMicrofaunaRootName = "Hotel_FirstLivingMicrofauna";
        public const string HotelRoom111BRootName = "Hotel_Room111B_Anomaly";
        public const string HotelRoom111BGuestInteriorRootName = "Hotel_Room111B_GuestInterior";
        public const string NorthwestServiceStaircaseRootName = "Hotel_NorthwestServiceStaircase";
        public const string NorthUpperGalleryRootName = "Hotel_NorthUpperGallery";
        public const string CourtyardLightwellOverlookRootName = "Hotel_CourtyardLightwellOverlook";
        public const string EastOverhangRootName = "Hotel_EastOverhang";
        public const string UpperElevatorApproachRootName = "Hotel_UpperElevatorApproach";
        public const string UpperPassengerElevatorShaftRootName = "Hotel_UpperPassengerElevatorShaft";
        public const string UpperPassengerElevatorCabinRootName = "Hotel_UpperPassengerElevatorCabin";
        public const string UpperPassengerElevatorDoorsRootName = "Hotel_UpperPassengerElevatorDoors";
        public const string OverlookSafetyGlassMatPath = "Assets/Settings/Remanencia_Level0_OverlookSafetyGlass.mat";
        public const string RoomPlaque111BTexPath = "Assets/Textures/Environment/T_Remanencia_RoomPlaque_111B.png";
        public const string RoomPlaque111BMatPath = "Assets/Settings/Remanencia_Level0_RoomPlaque_111B.mat";

        // Implementation 07.12: Public North Corridor directory (107-110 ONLY — excludes secret 111-B),
        // Room 111-B guest-room interior materials, Threshold of Trust & isolated one-way entrance glass
        public const string NorthCorridorDirectoryEs = "HABITACIONES 107-110";
        public const string NorthCorridorDirectoryRooms = "107  108  109  110";
        public const string NorthCorridorDirectoryTexPath = "Assets/Textures/Environment/T_Remanencia_Sign_NorthCorridorDirectory.png";
        public const string NorthCorridorDirectoryMatPath = "Assets/Settings/Remanencia_Sign_NorthCorridorDirectory.mat";
        public const string Room111BFloorTileTexPath = "Assets/Textures/Environment/T_Remanencia_Room111B_FloorTile.png";
        public const string Room111BFloorTileMatPath = "Assets/Settings/Remanencia_Room111B_FloorTile.mat";
        public const string Room111BWoodMatPath = "Assets/Settings/Remanencia_Room111B_Wood.mat";
        public const string Room111BLinenMatPath = "Assets/Settings/Remanencia_Room111B_Linen.mat";
        public const string Room111BBlanketMatPath = "Assets/Settings/Remanencia_Room111B_Blanket.mat";
        public const string Room111BMirrorMatPath = "Assets/Settings/Remanencia_Room111B_MirrorGlass.mat";
        public const string ThresholdOvercastTexPath = "Assets/Textures/Environment/T_Remanencia_Threshold_OvercastHaze.png";
        public const string ThresholdOvercastMatPath = "Assets/Settings/Remanencia_Threshold_OvercastHaze.mat";
        public const string EntranceStreetFallbackTexPath = "Assets/Textures/Environment/T_Remanencia_Entrance_StreetViewFallback.png";
        public const string EntranceOneWayGlassMatPath = "Assets/Settings/Remanencia_Entrance_OneWayGlass.mat";
        public const float NorthWingMinX = -16.0f;
        public const float NorthWingMaxX = 16.0f;
        public const float NorthWingMinZ = 12.0f;
        public const float NorthWingMaxZ = 34.0f;
        public const string LightwellDiffuserMatPath = "Assets/Settings/Remanencia_Level0_LightwellDiffuser.mat";
        public const string EvidencePlanMatPath = "Assets/Settings/Remanencia_Evidence_ProjectPlan.mat";
        public const string EvidenceRegisterMatPath = "Assets/Settings/Remanencia_Evidence_RoomRegister.mat";
        public const string EvidenceMaintenanceMatPath = "Assets/Settings/Remanencia_Evidence_MaintenanceLog.mat";
        public const string EvidenceCobaltNoteMatPath = "Assets/Settings/Remanencia_Evidence_CobaltRumorNote.mat";
        public const string AnomalyMineralJointMatPath = "Assets/Settings/Remanencia_Anomaly_MineralJoint.mat";
        public const string AnomalySurfaceStainMatPath = "Assets/Settings/Remanencia_Anomaly_SurfaceStain.mat";
        public const string EcologyMyceliumMatPath = "Assets/Settings/Remanencia_Ecology_Mycelium.mat";
        public const string EcologyFungalCapMatPath = "Assets/Settings/Remanencia_Ecology_FungalCap.mat";
        public const string EcologyVegetalLeafMatPath = "Assets/Settings/Remanencia_Ecology_VegetalLeaf.mat";
        public const string EcologyVegetalRootMatPath = "Assets/Settings/Remanencia_Ecology_VegetalRoot.mat";
        public const string EcologyMyceliumMeshPath = "Assets/Meshes/Remanencia/Ecology/M_Remanencia_MyceliumWeb.asset";
        public const string EcologyFungalClusterMeshPath = "Assets/Meshes/Remanencia/Ecology/M_Remanencia_FungalCluster_Low.asset";
        public const string EcologyFungalBracketMeshPath = "Assets/Meshes/Remanencia/Ecology/M_Remanencia_FungalBracket.asset";
        public const string EcologyVegetalRootMeshPath = "Assets/Meshes/Remanencia/Ecology/M_Remanencia_VegetalRootRunner.asset";
        public const string EcologyVegetalLeafMeshPath = "Assets/Meshes/Remanencia/Ecology/M_Remanencia_VegetalLeafTuft.asset";
        public const string PipeCylinderMeshPath = "Assets/Meshes/Remanencia/Ecology/M_Remanencia_PipeCylinder.asset";
        public const string DecalQuadMeshPath = "Assets/Meshes/Remanencia/Ecology/M_Remanencia_DecalQuad.asset";
        public const string FaunalFilamentMatPath = "Assets/Settings/Remanencia_Faunal_Filament.mat";
        public const string FaunalCuticleMatPath = "Assets/Settings/Remanencia_Faunal_Cuticle.mat";
        public const string FaunalResidueMatPath = "Assets/Settings/Remanencia_Faunal_Residue.mat";
        public const string FaunalFilamentMeshPath = "Assets/Meshes/Remanencia/FaunalTraces/M_Remanencia_FaunalFilament.asset";
        public const string FaunalCuticleMeshPath = "Assets/Meshes/Remanencia/FaunalTraces/M_Remanencia_FaunalCuticleFragment.asset";
        public const string FaunalResidueMeshPath = "Assets/Meshes/Remanencia/FaunalTraces/M_Remanencia_FaunalMicroResidue.asset";
        public const string MicrofaunaBodyMatPath = "Assets/Settings/Remanencia_Microfauna_Body.mat";
        public const string MicrofaunaBodyMeshPath = "Assets/Meshes/Remanencia/Microfauna/M_Remanencia_MicrofaunaBody.asset";

        public const string PipeCopperRustMatPath = "Assets/Settings/Remanencia_Level0_PipeCopperRust.mat";
        public const string UnfinishedWoodDoorMatPath = "Assets/Settings/Remanencia_Level0_UnfinishedWoodDoor.mat";
        public const string AgedCeramicPatchMatPath = "Assets/Settings/Remanencia_Level0_AgedCeramicPatch.mat";
        public const string SignHotelNameMatPath = "Assets/Settings/Remanencia_Sign_HotelName.mat";
        public const string SignReceptionMatPath = "Assets/Settings/Remanencia_Sign_Reception.mat";
        public const string SignElevatorsMatPath = "Assets/Settings/Remanencia_Sign_Elevators.mat";
        public const string SignElevatorNoticeMatPath = "Assets/Settings/Remanencia_Sign_ElevatorNotice.mat";
        public const string SignGuestRoomsMatPath = "Assets/Settings/Remanencia_Sign_GuestRooms.mat";
        public const string SignServiceMatPath = "Assets/Settings/Remanencia_Sign_Service.mat";
        public const string SignMaintenanceMatPath = "Assets/Settings/Remanencia_Sign_Maintenance.mat";
        public const string UmbralFrontPageTexPath = "Assets/Textures/Environment/T_Backrooms_UmbralFronterizo_FrontPage.png";
        public const string UmbralFrontPageMatPath = "Assets/Settings/Backrooms_UmbralFronterizo.mat";
        public const string UmbralPaperMatPath = "Assets/Settings/Backrooms_UmbralPaper.mat";

        // Reception ambience pilot (A1–A5 + C1–C4, approved 2026-11-30): graffiti artwork
        // (PIL-generated, embedded as base64) + procedural decal/material paths.
        public const string ReceptionGraffitiTexPath = "Assets/Textures/Environment/T_Backrooms_ReceptionGraffiti.png";
        public const string ReceptionGraffitiMatPath = "Assets/Settings/Backrooms_ReceptionGraffiti.mat";
        public const string PilotFeatherMassTexPath = "Assets/Textures/Environment/T_Backrooms_PilotFeatherMass.png";
        public const string PilotFeatherMassMatPath = "Assets/Settings/Backrooms_PilotFeatherMass.mat";
        public const string PilotInsulationMatPath = "Assets/Settings/Backrooms_PilotInsulation.mat";
        public const string PilotTennisBallMatPath = "Assets/Settings/Backrooms_PilotTennisBall.mat";
        // A4: uniform ambient light multiplier for the pilot (1.0 = current scene default).
        public const float ReceptionAmbienceAmbientIntensity = 0.8f;

        // Canonical approved bilingual signage wording (UTF-8)
        public const string SignHotelNameEs = "HOTEL DE LAS PALOMAS";
        public const string SignHotelNameSub = "NIVEL DE ACCESO";
        public const string SignReceptionEs = "RECEPCIÓN";
        public const string SignReceptionEn = "RECEPTION";
        public const string SignElevatorsEs = "ELEVADORES";
        public const string SignElevatorsEn = "ELEVATORS";
        public const string SignElevatorNoticeEs = "FUERA DE SERVICIO";
        public const string SignElevatorNoticeEn = "OUT OF SERVICE";
        public const string SignGuestRoomsEs = "HABITACIONES 101-106";
        public const string SignGuestRoomsEn = "GUEST ROOMS";
        public const string SignServiceEs = "SOLO PERSONAL";
        public const string SignServiceEn = "STAFF ONLY";
        public const string SignMaintenanceEs = "ÁREA DE MANTENIMIENTO";
        public const string SignMaintenanceEn = "MAINTENANCE AREA";

        private enum IndustrialFixtureStyle
        {
            LinearStrip,
            HoodedStrip,
            CagedUtility
        }

        private struct RemanenciaVisualMaterials
        {
            public Material WallConcrete;
            public Material WallPlaster;
            public Material ColumnConcrete;
            public Material FloorConcrete;
            public Material CeilingSoffit;
            public Material BaseboardConcrete;
            public Material FluorOn;
            public Material FluorOff;
            public Material UtilityWarmOn;
            public Material IndustrialMetal;
            public Material CeilingVoid;
            public Material ElevatorDoorMetal;
            public Material LightwellDiffuser;
            public Material[] RoomPlaqueMats; // Index 0..9 -> Rooms 101..110
            public Material PipeCopperRust;
            public Material UnfinishedWoodDoor;
            public Material AgedCeramicPatch;
            public Material SignHotelName;
            public Material SignReception;
            public Material SignElevators;
            public Material SignElevatorNotice;
            public Material SignGuestRooms;
            public Material SignService;
            public Material SignMaintenance;
        }

        private static readonly (float x, float z, bool lit, bool spawnLight, bool flicker, float intensity, IndustrialFixtureStyle style)[] CanonicalFixtures = new[]
        {
            // North Row (Z = +8.8m)
            ( 16.5f,  8.8f, true,  true,  false, 1.22f, IndustrialFixtureStyle.LinearStrip),  // 0: NE Arrival Vestibule
            ( 10.2f,  8.8f, false, false, false, 0.00f, IndustrialFixtureStyle.LinearStrip),  // 1: NE Baffle Corridor (dead tube since pilot A4 — stolen bulb, FluorOff)
            (  4.5f,  8.8f, true,  true,  false, 1.12f, IndustrialFixtureStyle.CagedUtility), // 2: N-East Alcove (warm work light)
            ( -5.2f,  8.8f, true,  true,  true,  1.05f, IndustrialFixtureStyle.HoodedStrip),  // 3: N-Center Specimen Vitrine Room (flicker)
            (-11.0f,  8.8f, false, false, false, 0.00f, IndustrialFixtureStyle.LinearStrip),  // 4: Dead tube before NW Vault
            (-16.5f,  8.6f, true,  true,  false, 1.20f, IndustrialFixtureStyle.HoodedStrip),  // 5: NW Level-Omega Vault Safe Room

            // Upper-Central Row (Z = +2.8m)
            ( 16.5f,  2.2f, true,  true,  false, 1.12f, IndustrialFixtureStyle.LinearStrip),  // 6: East Corridor
            ( 12.5f,  2.2f, true,  false, true,  0.00f, IndustrialFixtureStyle.HoodedStrip),  // 7: FM Radio Hall strip
            (  5.5f,  2.8f, true,  true,  false, 1.18f, IndustrialFixtureStyle.LinearStrip),  // 8: Central Pillared Hall East
            ( -1.5f,  2.8f, true,  true,  true,  1.12f, IndustrialFixtureStyle.LinearStrip),  // 9: Central Pillared Hall Center (flicker)
            ( -8.5f,  2.8f, true,  true,  false, 1.15f, IndustrialFixtureStyle.LinearStrip),  // 10: Central Pillared Hall West
            (-15.5f,  2.4f, false, false, false, 0.00f, IndustrialFixtureStyle.LinearStrip),  // 11: Dead tube in West Corridor

            // Lower-Central Row (Z = -2.4m)
            ( 17.5f, -2.4f, true,  false, false, 0.00f, IndustrialFixtureStyle.HoodedStrip),  // 12: Far East Corridor
            (  7.2f, -2.6f, true,  true,  false, 1.15f, IndustrialFixtureStyle.CagedUtility), // 13: Lone Workstation Recess (warm work light)
            (  0.5f, -2.2f, true,  true,  false, 1.12f, IndustrialFixtureStyle.LinearStrip),  // 14: Central-South Hall
            ( -6.8f, -2.4f, true,  true,  true,  1.05f, IndustrialFixtureStyle.HoodedStrip),  // 15: West-Central Hall (flicker)
            (-14.5f, -1.6f, true,  true,  false, 0.98f, IndustrialFixtureStyle.CagedUtility), // 16: West Signal Monitor Niche (warm work light)

            // South Row (Z = -8.4m)
            ( 15.5f, -8.4f, true,  true,  false, 1.10f, IndustrialFixtureStyle.CagedUtility), // 17: SE Corridor (warm work light)
            ( 11.2f, -8.4f, false, false, false, 0.00f, IndustrialFixtureStyle.LinearStrip),  // 18: Dead tube between SE & S-Center
            (  4.0f, -8.4f, true,  true,  false, 1.22f, IndustrialFixtureStyle.HoodedStrip),  // 19: S-Center Evidence Corkboard & Thermal Printer
            ( -3.5f, -8.4f, true,  false, false, 0.00f, IndustrialFixtureStyle.LinearStrip),  // 20: South Labyrinth East
            ( -9.5f, -8.4f, true,  true,  true,  1.02f, IndustrialFixtureStyle.CagedUtility), // 21: SW Labyrinth Custody Case & Border Clock (flicker, warm)
            (-16.5f, -8.2f, true,  true,  true,  0.76f, IndustrialFixtureStyle.CagedUtility), // 22: Far SW Dimensional Passage Chamber (dim warm flicker)
            (-16.5f, -5.2f, false, false, false, 0.00f, IndustrialFixtureStyle.LinearStrip),  // 23: Dead tube at Portal Threshold
        };

        private static readonly Color CoolIndustrialLightColor = new Color(0.84f, 0.90f, 0.95f);
        private static readonly Color WarmUtilityLightColor = new Color(0.96f, 0.84f, 0.65f);

        public const string ElevatorDoorMetalMatPath = "Assets/Settings/Remanencia_Level0_ElevatorDoorMetal.mat";

        private static RemanenciaVisualMaterials EnsureRemanenciaVisualAssets()
        {
            string wallTexPath = EnsureBackroomsWallpaperTexture(WallConcreteTexPath);
            string floorTexPath = EnsureBackroomsCarpetTexture(FloorConcreteTexPath);
            string ceilingTexPath = EnsureBackroomsCeilingGridTexture(CeilingSoffitTexPath);
            string columnTexPath = EnsureRemanenciaConcreteColumnTexture(ColumnConcreteTexPath);
            string plasterTexPath = EnsureRemanenciaPlasterWallTexture(PlasterWallTexPath);
            string[] plaqueTexPaths = new string[10];
            for (int r = 0; r < 10; r++)
            {
                int roomNum = 101 + r;
                plaqueTexPaths[r] = EnsureRoomNumberPlaqueTexture(
                    $"Assets/Textures/Environment/T_Remanencia_RoomPlaque_{roomNum}.png",
                    roomNum.ToString());
            }

            // Implementation 07.3 / 07.4 restrained bilingual hotel identity & wayfinding signage textures
            string signHotelTex = EnsureArchitecturalSignTexture(
                "Assets/Textures/Environment/T_Remanencia_Sign_HotelName.png", 512, 96,
                SignHotelNameEs, SignHotelNameSub, darkBronzeStyle: true, weatheredIncomplete: true, fadeLastChar: true);
            // C2 (pilot): the reception sign is a construction leftover — weathered,
            // dusty background and a faded last letter instead of a finished hotel sign.
            string signReceptionTex = EnsureArchitecturalSignTexture(
                "Assets/Textures/Environment/T_Remanencia_Sign_Reception.png", 512, 112,
                SignReceptionEs, SignReceptionEn, darkBronzeStyle: true, weatheredIncomplete: true, fadeLastChar: true);
            string signElevatorsTex = EnsureArchitecturalSignTexture(
                "Assets/Textures/Environment/T_Remanencia_Sign_Elevators.png", 384, 96,
                SignElevatorsEs, SignElevatorsEn, darkBronzeStyle: false, weatheredIncomplete: false, fadeLastChar: false);
            string signElevNoticeTex = EnsureArchitecturalSignTexture(
                "Assets/Textures/Environment/T_Remanencia_Sign_ElevatorNotice.png", 384, 128,
                SignElevatorNoticeEs, SignElevatorNoticeEn, darkBronzeStyle: false, weatheredIncomplete: true, fadeLastChar: false);
            string signGuestRoomsTex = EnsureArchitecturalSignTexture(
                "Assets/Textures/Environment/T_Remanencia_Sign_GuestRooms.png", 384, 96,
                SignGuestRoomsEs, SignGuestRoomsEn, darkBronzeStyle: false, weatheredIncomplete: false, fadeLastChar: false);
            string signServiceTex = EnsureArchitecturalSignTexture(
                "Assets/Textures/Environment/T_Remanencia_Sign_Service.png", 384, 96,
                SignServiceEs, SignServiceEn, darkBronzeStyle: false, weatheredIncomplete: true, fadeLastChar: false);
            string signMaintTex = EnsureArchitecturalSignTexture(
                "Assets/Textures/Environment/T_Remanencia_Sign_Maintenance.png", 512, 112,
                SignMaintenanceEs, SignMaintenanceEn, darkBronzeStyle: false, weatheredIncomplete: true, fadeLastChar: false);
            AssetDatabase.Refresh();

            ConfigureArchitecturalTextureImporter(wallTexPath);
            ConfigureArchitecturalTextureImporter(floorTexPath);
            ConfigureArchitecturalTextureImporter(ceilingTexPath);
            ConfigureArchitecturalTextureImporter(columnTexPath);
            ConfigureArchitecturalTextureImporter(plasterTexPath);
            for (int r = 0; r < 10; r++)
            {
                ConfigurePlaqueTextureImporter(plaqueTexPaths[r]);
            }
            ConfigureSignTextureImporter(signHotelTex);
            ConfigureSignTextureImporter(signReceptionTex);
            ConfigureSignTextureImporter(signElevatorsTex);
            ConfigureSignTextureImporter(signElevNoticeTex);
            ConfigureSignTextureImporter(signGuestRoomsTex);
            ConfigureSignTextureImporter(signServiceTex);
            ConfigureSignTextureImporter(signMaintTex);

            Material[] plaqueMats = new Material[10];
            for (int r = 0; r < 10; r++)
            {
                int roomNum = 101 + r;
                plaqueMats[r] = CreateTexturedMat(
                    $"Assets/Settings/Remanencia_Level0_RoomPlaque_{roomNum}.mat",
                    plaqueTexPaths[r],
                    Color.white,
                    0.28f,
                    Vector2.one);
            }

            var mats = new RemanenciaVisualMaterials
            {
                WallConcrete = CreateTexturedMat(WallConcreteMatPath, wallTexPath, new Color(0.94f, 0.93f, 0.91f), 0.14f, new Vector2(1.25f, 1.0f)),
                WallPlaster = CreateTexturedMat(PlasterWallMatPath, plasterTexPath, new Color(0.95f, 0.93f, 0.90f), 0.12f, new Vector2(1.25f, 1.0f)),
                ColumnConcrete = CreateTexturedMat(ColumnConcreteMatPath, columnTexPath, new Color(0.92f, 0.92f, 0.91f), 0.16f, new Vector2(1.0f, 1.0f)),
                FloorConcrete = CreateTexturedMat(FloorConcreteMatPath, floorTexPath, new Color(0.93f, 0.93f, 0.91f), 0.22f, new Vector2(10f, 6f)),
                CeilingSoffit = CreateTexturedMat(CeilingSoffitMatPath, ceilingTexPath, new Color(0.90f, 0.91f, 0.93f), 0.10f, new Vector2(10f, 6f)),
                BaseboardConcrete = CreateColorMat(BaseboardMatPath, new Color(0.31f, 0.30f, 0.29f), 0.15f, 0.0f),
                FluorOn = CreateEmissiveMat(FluorOnMatPath, new Color(0.90f, 0.94f, 0.96f), new Color(0.84f, 0.92f, 0.98f) * 2.35f),
                FluorOff = CreateColorMat(FluorOffMatPath, new Color(0.36f, 0.38f, 0.39f), 0.42f, 0.15f),
                UtilityWarmOn = CreateEmissiveMat(UtilityWarmOnMatPath, new Color(0.98f, 0.88f, 0.72f), new Color(0.96f, 0.78f, 0.50f) * 2.15f),
                IndustrialMetal = CreateColorMat(IndustrialMetalMatPath, new Color(0.26f, 0.27f, 0.28f), 0.36f, 0.68f),
                CeilingVoid = CreateColorMat(CeilingVoidMatPath, new Color(0.05f, 0.055f, 0.06f), 0.08f, 0.0f),
                ElevatorDoorMetal = CreateColorMat(ElevatorDoorMetalMatPath, new Color(0.46f, 0.48f, 0.50f), 0.48f, 0.72f),
                LightwellDiffuser = CreateEmissiveMat(LightwellDiffuserMatPath, new Color(0.58f, 0.63f, 0.68f), new Color(0.32f, 0.36f, 0.41f) * 1.15f),
                RoomPlaqueMats = plaqueMats,
                PipeCopperRust = CreateColorMat(PipeCopperRustMatPath, new Color(0.38f, 0.25f, 0.19f), 0.34f, 0.58f),
                UnfinishedWoodDoor = CreateColorMat(UnfinishedWoodDoorMatPath, new Color(0.56f, 0.48f, 0.39f), 0.18f, 0.0f),
                AgedCeramicPatch = CreateColorMat(AgedCeramicPatchMatPath, new Color(0.64f, 0.60f, 0.55f), 0.32f, 0.0f),
                SignHotelName = CreateTexturedMat(SignHotelNameMatPath, signHotelTex, Color.white, 0.26f, Vector2.one),
                SignReception = CreateTexturedMat(SignReceptionMatPath, signReceptionTex, Color.white, 0.26f, Vector2.one),
                SignElevators = CreateTexturedMat(SignElevatorsMatPath, signElevatorsTex, Color.white, 0.30f, Vector2.one),
                SignElevatorNotice = CreateTexturedMat(SignElevatorNoticeMatPath, signElevNoticeTex, Color.white, 0.24f, Vector2.one),
                SignGuestRooms = CreateTexturedMat(SignGuestRoomsMatPath, signGuestRoomsTex, Color.white, 0.30f, Vector2.one),
                SignService = CreateTexturedMat(SignServiceMatPath, signServiceTex, Color.white, 0.24f, Vector2.one),
                SignMaintenance = CreateTexturedMat(SignMaintenanceMatPath, signMaintTex, Color.white, 0.24f, Vector2.one)
            };
            return mats;
        }

        // Front-page texture: keep the full 1024 px (the sign importer caps at 512, which would
        // blur the small print) so the masthead, headline and QR stay legible up close.
        private static void ConfigureUmbralFrontPageTextureImporter(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                bool changed = false;
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
                if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; changed = true; }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigureSignTextureImporter(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                bool changed = false;
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
                if (importer.maxTextureSize != 512) { importer.maxTextureSize = 512; changed = true; }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigurePlaqueTextureImporter(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                bool changed = false;
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
                if (importer.maxTextureSize != 256) { importer.maxTextureSize = 256; changed = true; }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigureArchitecturalTextureImporter(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                bool changed = false;
                if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; changed = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
                if (importer.maxTextureSize != 512) { importer.maxTextureSize = 512; changed = true; }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        // WARNING: this rebuilds ONLY the base scene from an empty scene. It does NOT rebuild the
        // migrated upper structures (North Upper Gallery, Upper Elevator Approach / Shaft / Cabin /
        // Doors, Northwest Service Staircase) — those live only in the saved .unity file via their
        // own Migrate menu items. Do NOT run this on a scene that already has them; use the
        // in-place Migrate menu items to add or change single props instead.
        [MenuItem("MyVirtualCommunity/Build Backrooms Level 1 Scene")]
        public static void BuildBackroomsLevel1Scene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Canonical Remanencia Nivel 0 architectural textures & materials + Reality-Bridge screen textures
            RemanenciaVisualMaterials visualMats = EnsureRemanenciaVisualAssets();
            string laptopTexPath = EnsureLaptopMysteryScreenTexture("Assets/Textures/Environment/T_Backrooms_Laptop_Screen.png");
            string weatherTexPath = EnsureBorderTerminalScreenTexture("Assets/Textures/Environment/T_Backrooms_BorderTerminal_Screen.png");
            string umbralTexPath = EnsureUmbralFrontPageTexture(UmbralFrontPageTexPath);
            AssetDatabase.Refresh();
            ConfigureUmbralFrontPageTextureImporter(UmbralFrontPageTexPath);

            Material wallMat = visualMats.WallConcrete;
            Material columnMat = visualMats.ColumnConcrete;
            Material carpetMat = visualMats.FloorConcrete;
            Material ceilingMat = visualMats.CeilingSoffit;
            Material baseboardMat = visualMats.BaseboardConcrete;
            Material fluorOnMat = visualMats.FluorOn;
            Material fluorOffMat = visualMats.FluorOff;
            Material voidBlackMat = visualMats.CeilingVoid;
            Material industrialMetalMat = visualMats.IndustrialMetal;

            // Reality-Bridge screen & device materials
            // "El Umbral Fronterizo" front page (pre-composed PNG with real type + QR;
            // artwork embedded as base64 in EnsureUmbralFrontPageTexture below, written out here)
            Material umbralFrontPageMat = CreateTexturedMat(UmbralFrontPageMatPath, umbralTexPath, Color.white, 0.05f, Vector2.one);
            Material umbralPaperMat = CreateColorMat(UmbralPaperMatPath, new Color(0.87f, 0.78f, 0.56f), 0.05f, 0.0f);
            Material laptopScreenMat = CreateEmissiveTexturedMat("Assets/Settings/Backrooms_LaptopScreen.mat", laptopTexPath, Color.white, Color.white * 0.90f);
            Material weatherScreenMat = CreateEmissiveTexturedMat("Assets/Settings/Backrooms_BorderTerminalScreen.mat", weatherTexPath, Color.white, new Color(0.65f, 0.95f, 1.0f) * 0.95f);
            Material alexaRingMat = CreateEmissiveMat("Assets/Settings/Backrooms_AlexaCyanRing.mat", new Color(0.10f, 0.85f, 1.0f), new Color(0.10f, 0.88f, 1.0f) * 3.0f);
            Material radioDialMat = CreateEmissiveMat("Assets/Settings/Backrooms_RadioAmberDial.mat", new Color(1.0f, 0.72f, 0.24f), new Color(1.0f, 0.68f, 0.18f) * 2.1f);
            Material walnutWoodMat = CreateColorMat("Assets/Settings/Backrooms_WalnutWood.mat", new Color(0.36f, 0.20f, 0.11f), 0.34f, 0.0f);

            // Shared artifact & furniture materials
            Material rackSteelMat = CreateColorMat("Assets/Settings/West_SecretVault_RackSteel.mat", new Color(0.14f, 0.15f, 0.17f), 0.42f, 0.72f);
            Material safeGunmetalMat = CreateColorMat("Assets/Settings/West_SecretVault_SafeGunmetal.mat", new Color(0.16f, 0.18f, 0.21f), 0.56f, 0.82f);
            Material antiqueBrassMat = CreateColorMat("Assets/Settings/West_SecretVault_AntiqueBrass.mat", new Color(0.78f, 0.61f, 0.24f), 0.66f, 0.85f);
            Material obsidianMat = CreateColorMat("Assets/Settings/West_SecretVault_Obsidian.mat", new Color(0.06f, 0.05f, 0.08f), 0.84f, 0.25f);
            Material crimsonVelvetMat = CreateColorMat("Assets/Settings/West_SecretVault_CrimsonVelvet.mat", new Color(0.46f, 0.06f, 0.10f), 0.15f, 0.0f);
            Material darkMahoganyMat = CreateColorMat("Assets/Settings/West_SecretVault_Mahogany.mat", new Color(0.30f, 0.16f, 0.09f), 0.30f, 0.0f);
            Material agedLeatherMat = CreateColorMat("Assets/Settings/West_SecretVault_AgedLeather.mat", new Color(0.35f, 0.22f, 0.13f), 0.22f, 0.0f);
            Material porcelainMat = CreateColorMat("Assets/Settings/West_SecretVault_Porcelain.mat", new Color(0.92f, 0.89f, 0.84f), 0.58f, 0.0f);
            Material saltWhiteMat = CreateColorMat("Assets/Settings/West_SecretVault_SaltWhite.mat", new Color(0.94f, 0.95f, 0.96f), 0.08f, 0.0f);
            Material corkMat = CreateColorMat("Assets/Settings/West_SecretVault_Cork.mat", new Color(0.58f, 0.42f, 0.25f), 0.12f, 0.0f);
            Material stickyYellowMat = CreateColorMat("Assets/Settings/West_SecretVault_StickyYellow.mat", new Color(0.98f, 0.88f, 0.26f), 0.18f, 0.0f);
            Material redThreadMat = CreateEmissiveMat("Assets/Settings/West_SecretVault_RedThread.mat", new Color(0.88f, 0.12f, 0.14f), new Color(0.55f, 0.06f, 0.08f));
            Material cardboardMat = CreateColorMat("Assets/Settings/Backrooms_Cardboard.mat", new Color(0.62f, 0.48f, 0.30f), 0.10f, 0.0f);
            Material officeBeigeMat = CreateColorMat("Assets/Settings/Backrooms_OfficeBeige.mat", new Color(0.74f, 0.70f, 0.60f), 0.28f, 0.05f);
            Material chairFabricMat = CreateColorMat("Assets/Settings/Backrooms_OfficeChairFabric.mat", new Color(0.22f, 0.26f, 0.30f), 0.12f, 0.0f);
            Material waterBlueMat = CreateColorMat("Assets/Settings/Backrooms_WaterJug.mat", new Color(0.45f, 0.75f, 0.92f), 0.82f, 0.05f);
            Material doorMetalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/West_SecretWedge_DoorMetal.mat")
                                    ?? CreateColorMat("Assets/Settings/West_SecretWedge_DoorMetal.mat", new Color(0.80f, 0.79f, 0.76f), 0.22f, 0.10f);
            Material aluminumMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/West_Aluminum.mat")
                                   ?? CreateColorMat("Assets/Settings/West_Aluminum.mat", new Color(0.75f, 0.77f, 0.80f), 0.65f, 0.75f);
            Material vitrineGlassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/West_StorefrontClearGlass.mat")
                                       ?? CreateColorMat("Assets/Settings/Backrooms_GlassFallback.mat", new Color(0.28f, 0.38f, 0.44f, 0.35f), 0.90f, 0.0f);

            Material safeLedAmberMat = CreateEmissiveMat("Assets/Settings/West_SecretVault_SafeLedAmber.mat", new Color(1.0f, 0.65f, 0.12f), new Color(1.0f, 0.62f, 0.10f) * 2.4f);
            Material crtStaticMat = CreateEmissiveMat("Assets/Settings/West_SecretVault_CrtStatic.mat", new Color(0.68f, 0.86f, 1.0f), new Color(0.52f, 0.78f, 1.0f) * 1.9f);
            Material astrolabeCoreMat = CreateEmissiveMat("Assets/Settings/West_SecretVault_AstrolabeCore.mat", new Color(0.32f, 0.92f, 1.0f), new Color(0.38f, 0.88f, 1.0f) * 2.8f);
            Material portalDormantMat = CreateEmissiveMat("Assets/Settings/West_SecretVault_PortalDormant.mat", new Color(0.08f, 0.05f, 0.14f), new Color(0.26f, 0.10f, 0.48f) * 0.85f);
            Material portalActiveVortexMat = CreateEmissiveMat("Assets/Settings/West_SecretVault_PortalActiveVortex.mat", new Color(0.22f, 0.78f, 1.0f), new Color(0.36f, 0.82f, 1.0f) * 3.1f);
            Material portalRuneVioletMat = CreateEmissiveMat("Assets/Settings/West_SecretVault_PortalRuneViolet.mat", new Color(0.68f, 0.28f, 1.0f), new Color(0.68f, 0.28f, 1.0f) * 2.3f);
            Material turquoiseGlowMat = CreateEmissiveMat("Assets/Settings/West_SecretVault_TurquoiseGlow.mat", new Color(0.16f, 0.92f, 0.78f), new Color(0.16f, 0.92f, 0.78f) * 2.0f);

            GameObject root = new GameObject("BackroomsLevel1_Root");
            root.transform.position = Vector3.zero;

            // Master interactive vault/portal controller
            SecretRoomDimensionVaultController vaultCtrl = root.AddComponent<SecretRoomDimensionVaultController>();
            vaultCtrl.dormantMirrorMaterial = portalDormantMat;
            vaultCtrl.activeVortexMaterial = portalActiveVortexMat;

            // =========================================================================
            // 1. FLOOR, ACOUSTIC DROP CEILING & OUTER 40m x 24m PERIMETER (X=-20..+20, Z=-12..+12)
            // =========================================================================
            GameObject shellRoot = new GameObject("Backrooms_Architecture");
            shellRoot.transform.SetParent(root.transform, false);

            // Damp mustard carpet floor (top exactly at BaseY = -50.00m, full 40.6 x 24.6m slab)
            CreateBox("Backrooms_Floor", shellRoot.transform,
                new Vector3(0f, BaseY - 0.15f, 0f), new Vector3(40.6f, 0.30f, 24.6f), carpetMat, keepCollider: true);

            // Exposed cast-concrete soffit slab (bottom at CeilingY = -47.15m) + 2 unfinished ceiling service openings
            CreateBox("Backrooms_Ceiling", shellRoot.transform,
                new Vector3(0f, CeilingY + 0.10f, 0f), new Vector3(40.6f, 0.20f, 24.6f), ceilingMat, keepCollider: true);
            CreateMissingCeilingTile(shellRoot.transform, new Vector3(8.5f, CeilingY, 5.2f), voidBlackMat, industrialMetalMat);
            CreateMissingCeilingTile(shellRoot.transform, new Vector3(-6.2f, CeilingY, -1.8f), voidBlackMat, industrialMetalMat);

            // Outer 40m x 24m Perimeter Walls
            CreateWallSegment("Wall_Outer_South", shellRoot.transform, new Vector2(-20f, -12f), new Vector2(20f, -12f), 0.26f, wallMat, baseboardMat);
            CreateWallSegment("Wall_Outer_North", shellRoot.transform, new Vector2(-20f,  12f), new Vector2(20f,  12f), 0.26f, wallMat, baseboardMat);
            CreateWallSegment("Wall_Outer_West",  shellRoot.transform, new Vector2(-20f, -12f), new Vector2(-20f, 12f), 0.26f, wallMat, baseboardMat);
            CreateWallSegment("Wall_Outer_East",  shellRoot.transform, new Vector2( 20f, -12f), new Vector2( 20f, 12f), 0.26f, wallMat, baseboardMat);

            // =========================================================================
            // 2. REMANENCIA NIVEL 0 — HOTEL DE LAS PALOMAS GROUND-FLOOR ARCHITECTURE
            //    Entrance Vestibule -> Open Reception/Lobby -> Twin Elevator Core ->
            //    Double-Loaded Guest-Room Corridor (Rooms 101-106) -> Back-of-House Service Wing
            // =========================================================================
            // Preserved structural anchor walls for Entry Vestibule, SE Service Pier, Service Bulkheads, NW Vault & SW Portal
            CreateWallSegment("Wall_NE_ArrivalSouth", shellRoot.transform, new Vector2(16.2f, 5.4f), new Vector2(20.0f, 5.4f), 0.22f, visualMats.WallPlaster, baseboardMat);
            CreateWallSegment("Wall_NWVault_East", shellRoot.transform, new Vector2(-12.5f, 4.8f), new Vector2(-12.5f, 9.4f), 0.22f, visualMats.WallPlaster, baseboardMat);
            CreateWallSegment("Wall_NWVault_SouthW", shellRoot.transform, new Vector2(-20.0f, 4.8f), new Vector2(-17.8f, 4.8f), 0.22f, visualMats.WallPlaster, baseboardMat);
            CreateWallSegment("Wall_NWVault_SouthE", shellRoot.transform, new Vector2(-15.0f, 4.8f), new Vector2(-12.5f, 4.8f), 0.22f, visualMats.WallPlaster, baseboardMat);
            CreateWallSegment("Wall_EastWing_MidBaffle", shellRoot.transform, new Vector2(14.8f, -4.4f), new Vector2(14.8f, -1.0f), 0.22f, wallMat, baseboardMat);
            CreateWallSegment("Wall_SWLab_NorthW", shellRoot.transform, new Vector2(-12.5f, -4.0f), new Vector2(-9.8f, -4.0f), 0.22f, wallMat, baseboardMat);
            CreateWallSegment("Wall_WestCorr_East", shellRoot.transform, new Vector2(-12.5f, -1.0f), new Vector2(-12.5f, 2.2f), 0.22f, wallMat, baseboardMat);
            CreateWallSegment("Wall_WestCorr_CrtBaffle", shellRoot.transform, new Vector2(-16.5f, -1.8f), new Vector2(-16.5f, 1.8f), 0.22f, wallMat, baseboardMat);
            CreateWallSegment("Wall_SWPortal_EastN", shellRoot.transform, new Vector2(-12.5f, -6.4f), new Vector2(-12.5f, -4.0f), 0.22f, visualMats.WallPlaster, baseboardMat);
            CreateWallSegment("Wall_SWPortal_EastS", shellRoot.transform, new Vector2(-12.5f, -12.0f), new Vector2(-12.5f, -9.2f), 0.22f, visualMats.WallPlaster, baseboardMat);
            CreateWallSegment("Wall_SWPortal_North", shellRoot.transform, new Vector2(-20.0f, -4.0f), new Vector2(-15.5f, -4.0f), 0.22f, visualMats.WallPlaster, baseboardMat);

            // --- 13 REINFORCED-CONCRETE STRUCTURAL COLUMNS (Preserved Structural Grid) ---
            float[] pillarXs = new float[] { -9.5f, -5.5f, -1.5f, 2.5f };
            float[] pillarZs = new float[] { -1.8f, 1.4f, 4.0f };
            int pIdx = 0;
            for (int ix = 0; ix < pillarXs.Length; ix++)
            {
                for (int iz = 0; iz < pillarZs.Length; iz++)
                {
                    if (ix == 3 && iz == 0) continue;
                    string pName = (ix == 2 && iz == 1) ? "Pillar_CentralHall_Phone" : $"Pillar_CentralHall_{pIdx++}";
                    CreatePillar(pName, shellRoot.transform, pillarXs[ix], pillarZs[iz], 0.68f, columnMat, baseboardMat);
                }
            }
            CreatePillar("Pillar_EastHall_Mid", shellRoot.transform, 12.6f, -1.4f, 0.64f, columnMat, baseboardMat);
            CreatePillar("Pillar_SouthLab_Mid", shellRoot.transform, -9.6f, -8.2f, 0.64f, columnMat, baseboardMat);

            // Build canonical Hotel de las Palomas ground-floor architecture
            BuildOrUpdateHotelGroundFloorArchitecture(shellRoot.transform, visualMats);
            ApplyWallSurfaceVariation(shellRoot.transform, visualMats.WallConcrete, visualMats.WallPlaster);

            // =========================================================================
            // 3. REMANENCIA INDUSTRIAL CONSTRUCTION LIGHTING (24 FIXTURES, 16 POINT LIGHTS)
            //    Mix of exposed linear strips, hooded shop fixtures & caged utility lights.
            // =========================================================================
            GameObject lightsRoot = new GameObject("Backrooms_FluorescentLights");
            lightsRoot.transform.SetParent(root.transform, false);

            for (int i = 0; i < CanonicalFixtures.Length; i++)
            {
                var fx = CanonicalFixtures[i];
                GameObject panel = CreateBox($"Backrooms_FluorPanel_{i}", lightsRoot.transform,
                    new Vector3(fx.x, CeilingY - 0.072f, fx.z), new Vector3(1.36f, 0.046f, 0.068f),
                    fx.lit ? fluorOnMat : fluorOffMat, keepCollider: false);
                CreateBox($"Backrooms_FluorFrame_{i}", panel.transform,
                    new Vector3(0f, 1.12f, 0f), new Vector3(1.05f, 0.85f, 1.65f), industrialMetalMat, keepCollider: false);

                if (fx.lit && fx.spawnLight)
                {
                    GameObject lGo = new GameObject($"Backrooms_FluorLight_{i}");
                    lGo.transform.SetParent(panel.transform, false);
                    lGo.transform.localPosition = new Vector3(0f, -2.4f, 0f);
                    Light l = lGo.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = fx.style == IndustrialFixtureStyle.CagedUtility ? WarmUtilityLightColor : CoolIndustrialLightColor;
                    l.intensity = fx.intensity;
                    l.range = 10.2f;
                    l.shadows = LightShadows.None;

                    if (fx.flicker)
                    {
                        var fl = panel.AddComponent<BackroomsAmbientFlicker>();
                        fl.targetLight = l;
                        fl.panelRenderer = panel.GetComponent<Renderer>();
                        fl.baseIntensity = fx.intensity;
                        fl.flickerStrength = 0.26f;
                        fl.phaseOffset = i * 1.7f;
                    }
                }

                ApplyIndustrialFixtureStyling(panel.transform, i, fx, visualMats);
            }

            // =========================================================================
            // 4. ARRIVAL SPAWN POINT & DOUBLE METAL EXIT DOOR (NE CORNER — AV. JUÁREZ SIDE!)
            // =========================================================================
            GameObject spawnPoint = new GameObject("Backrooms_SpawnPoint");
            spawnPoint.transform.SetParent(root.transform, false);
            spawnPoint.transform.position = new Vector3(17.80f, BaseY + 0.06f, 8.80f);
            spawnPoint.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // Facing West (-X) down the 40m maze!

            GameObject exitDoorRoot = new GameObject("Backrooms_ExitDoor_ToStreet");
            exitDoorRoot.transform.SetParent(root.transform, false);
            exitDoorRoot.transform.position = new Vector3(19.86f, BaseY, 8.80f);
            exitDoorRoot.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // Mounted flush on East outer wall facing -X
            CreateBox("ExitDoor_Frame_L", exitDoorRoot.transform, new Vector3(-0.68f, 1.04f, 0f), new Vector3(0.08f, 2.08f, 0.12f), rackSteelMat, keepCollider: false);
            CreateBox("ExitDoor_Frame_R", exitDoorRoot.transform, new Vector3(0.68f, 1.04f, 0f), new Vector3(0.08f, 2.08f, 0.12f), rackSteelMat, keepCollider: false);
            CreateBox("ExitDoor_Frame_T", exitDoorRoot.transform, new Vector3(0f, 2.08f, 0f), new Vector3(1.44f, 0.08f, 0.12f), rackSteelMat, keepCollider: false);
            CreateBox("ExitDoor_Leaf_L", exitDoorRoot.transform, new Vector3(-0.32f, 1.02f, 0.02f), new Vector3(0.62f, 2.02f, 0.05f), doorMetalMat, keepCollider: false);
            CreateBox("ExitDoor_Leaf_R", exitDoorRoot.transform, new Vector3(0.32f, 1.02f, 0.02f), new Vector3(0.62f, 2.02f, 0.05f), doorMetalMat, keepCollider: false);
            CreateBox("ExitDoor_CenterSeam", exitDoorRoot.transform, new Vector3(0f, 1.02f, 0.05f), new Vector3(0.02f, 2.02f, 0.02f), obsidianMat, keepCollider: false);
            CreateBox("ExitDoor_Handle", exitDoorRoot.transform, new Vector3(0.08f, 1.02f, 0.07f), new Vector3(0.03f, 0.16f, 0.05f), aluminumMat, keepCollider: false);
            BoxCollider exitTrig = exitDoorRoot.AddComponent<BoxCollider>();
            exitTrig.center = new Vector3(0f, 1.10f, 0.12f);
            exitTrig.size = new Vector3(1.40f, 2.15f, 0.35f);
            exitTrig.isTrigger = true;
            exitDoorRoot.AddComponent<BackroomsExitDoorTrigger>();

            // =========================================================================
            // 5. SPARSE LIMINAL BACKROOMS PROPS (Strictly NO extra desks or office chairs!)
            // =========================================================================
            GameObject propsRoot = new GameObject("Backrooms_OrdinaryLiminalProps");
            propsRoot.transform.SetParent(root.transform, false);

            // Wooden step-ladder abandoned in the North-Central Corridor
            CreateStepLadder(propsRoot.transform, new Vector3(9.4f, BaseY, 7.2f), 26f, darkMahoganyMat);
            // Empty office water cooler jug in the Central Pillared Hall
            CreateWaterCooler(propsRoot.transform, new Vector3(-11.6f, BaseY, 4.4f), officeBeigeMat, waterBlueMat);
            // Sparse damp cardboard archive box stacks in distant corners
            CreateCardboardStack(propsRoot.transform, new Vector3(18.6f, BaseY, -10.8f), 14f, cardboardMat);
            CreateCardboardStack(propsRoot.transform, new Vector3(2.0f, BaseY, 10.9f), -9f, cardboardMat);
            // Red fire extinguisher mounted in East Corridor
            CreateBox("BackroomsProp_FireExtinguisher", propsRoot.transform, new Vector3(14.55f, BaseY + 0.95f, -2.2f), new Vector3(0.14f, 0.42f, 0.14f), redThreadMat, keepCollider: false);

            // =========================================================================
            // 6. REALITY-BRIDGE OBJECTS (8 FUTURE LIVE-API HOOKS TO THE REAL WORLD!)
            //    Includes strictly the ONLY workstation (1 desk + 1 laptop + 1 chair)
            // =========================================================================
            GameObject realityRoot = new GameObject("Backrooms_RealityBridgeObjects");
            realityRoot.transform.SetParent(root.transform, false);

            // 6A. THE LONE WORKSTATION: 1 Desk + 1 Laptop + 1 Chair (in a surreal random alcove!)
            BuildLoneLaptopWorkstation(realityRoot.transform, new Vector3(7.90f, BaseY, -2.70f), 90f,
                officeBeigeMat, rackSteelMat, chairFabricMat, aluminumMat, laptopScreenMat, obsidianMat);

            // 6B. Vintage FM Radio on a small side table (Future paranormal podcast / real FM stream API)
            BuildFmRadioTable(realityRoot.transform, new Vector3(14.00f, BaseY, 2.20f), -90f,
                walnutWoodMat, antiqueBrassMat, aluminumMat, obsidianMat, radioDialMat);

            // 6C. Smart Speaker "Alexa" on a wooden corner cabinet (Future voice/music/podcast API)
            BuildAlexaCornerStand(realityRoot.transform, new Vector3(-6.45f, BaseY, -3.45f), 45f,
                walnutWoodMat, obsidianMat, alexaRingMat);

            // 6D. "El Umbral Fronterizo" folded newspaper on a hotel lobby pedestal (front page +
            //      real Cobalt-60 story + QR to the TV Azteca article). In the lobby's north apron,
            //      beside dead Bay 2 and in front of the cardboard stack + Archive Case 06: between
            //      the elevator's north edge (Z 9.4) and the boxes (Z 10.7), aligned with the elevator
            //      entrances (X 3.8, just east of the door plane), facing east toward the player
            //      entering through the hotel door (yaw 90).
            BuildUmbralFronterizoNewspaperPedestal(realityRoot.transform, new Vector3(3.80f, BaseY, 10.00f), 90f,
                walnutWoodMat, aluminumMat, umbralFrontPageMat, umbralPaperMat);

            // 6E. [Creative Bridge #1] Live Juárez Weather, Clock & Border Wait-Time Wall Terminal
            BuildBorderClockTerminal(realityRoot.transform, new Vector3(-11.10f, BaseY + 1.52f, -4.16f), 180f,
                rackSteelMat, weatherScreenMat, alexaRingMat);

            // 6F. [Creative Bridge #2] 90s Stainless-Steel Public Wall Payphone (Future AI/Voice mystery calls)
            BuildWallPayphoneTerminal(realityRoot.transform, new Vector3(19.72f, BaseY + 1.38f, -8.40f), -90f,
                aluminumMat, obsidianMat, redThreadMat, antiqueBrassMat);

            // 6G. [Creative Bridge #3] Wall-Mounted Street-Cam Digital Frame (Future Fideicomiso live feed snapshot)
            BuildStreetCamPhotoFrame(realityRoot.transform, new Vector3(-16.32f, BaseY + 1.50f, 0.20f), 90f,
                rackSteelMat, crtStaticMat, aluminumMat);

            // 6H. [Creative Bridge #4] Thermal Receipt Teletype Printer on Pedestal (Future live reports/codes)
            BuildThermalPrinterPedestal(realityRoot.transform, new Vector3(0.40f, BaseY, -9.80f), 32f,
                darkMahoganyMat, officeBeigeMat, saltWhiteMat, obsidianMat, alexaRingMat);

            // =========================================================================
            // 7. ORIGINAL ARCHIVAL & ANOMALOUS ARTIFACTS DISPERSED OVER 960 m²
            // =========================================================================
            GameObject artifactsRoot = new GameObject("Backrooms_DispersedArtifacts");
            artifactsRoot.transform.SetParent(root.transform, false);

            // 1. Evidence Corkboard PDN-00 (Safe Code Clue 654321 -> points to NW Vault!) in South-Central Alcove
            BuildEvidenceCorkboard(artifactsRoot.transform, new Vector3(4.00f, BaseY + 1.48f, -11.78f), Quaternion.Euler(0f, -90f, 0f),
                darkMahoganyMat, corkMat, porcelainMat, astrolabeCoreMat, stickyYellowMat, redThreadMat);

            // 2. Shift Clock 03:07 on a narrow wooden pedestal in SE Corridor
            CreateBox("Clock307_Pedestal", propsRoot.transform, new Vector3(11.40f, BaseY + 0.45f, -11.45f), new Vector3(0.42f, 0.90f, 0.42f), darkMahoganyMat, keepCollider: true);
            BuildShiftClock0307(artifactsRoot.transform, new Vector3(11.40f, BaseY + 0.98f, -11.45f), Quaternion.Euler(0f, 180f, 0f),
                safeGunmetalMat, antiqueBrassMat, porcelainMat, obsidianMat);

            // 3. Notebook of Sealed Pages resting on the damp carpet in quiet NE Dead-End Alcove
            BuildSealedNotebook(artifactsRoot.transform, new Vector3(9.80f, BaseY + 0.04f, 10.60f), Quaternion.Euler(0f, 128f, 0f),
                agedLeatherMat, porcelainMat, antiqueBrassMat, darkMahoganyMat);

            // 4. Unwired Service Intercom mounted on Pillar_CentralHall_Phone (-1.5, +1.4) facing East (+X)
            BuildServiceIntercom(artifactsRoot.transform, new Vector3(-1.12f, BaseY + 1.42f, 1.40f), Quaternion.Euler(0f, 180f, 0f),
                safeGunmetalMat, aluminumMat, obsidianMat, antiqueBrassMat, safeLedAmberMat);

            // 5. Unsourced Signal Monitor on rolling AV cart in West Niche (-18.9, -1.6)
            CreateBox("CrtTv_RollingCart", propsRoot.transform, new Vector3(-18.90f, BaseY + 0.34f, -1.60f), new Vector3(0.54f, 0.68f, 0.68f), rackSteelMat, keepCollider: true);
            BuildSignalMonitor(artifactsRoot.transform, new Vector3(-18.88f, BaseY + 0.68f, -1.60f), Quaternion.Euler(0f, 90f, 0f),
                safeGunmetalMat, crtStaticMat, aluminumMat, obsidianMat);

            // 6. Anomalous Astral Compass on a lone pedestal in Central Pillared Hall (points SW toward Portal!)
            CreateBox("Compass_SideTable", propsRoot.transform, new Vector3(2.50f, BaseY + 0.42f, -1.40f), new Vector3(0.48f, 0.84f, 0.48f), darkMahoganyMat, keepCollider: true);
            BuildAnomalousCompass(artifactsRoot.transform, new Vector3(2.50f, BaseY + 0.86f, -1.40f), Quaternion.Euler(0f, -112f, 0f),
                antiqueBrassMat, astrolabeCoreMat);

            // 7. Specimen Vitrine: Featureless Figure centered inside North-Central Containment Room (-5.2, +10.4)
            CreateBox("SpecimenVitrine_Pedestal", propsRoot.transform, new Vector3(-5.20f, BaseY + 0.46f, 10.40f), new Vector3(0.54f, 0.92f, 0.48f), darkMahoganyMat, keepCollider: true);
            BuildSpecimenVitrine(artifactsRoot.transform, new Vector3(-5.20f, BaseY + 0.92f, 10.40f), Quaternion.Euler(0f, 180f, 0f),
                darkMahoganyMat, vitrineGlassMat, porcelainMat, obsidianMat, antiqueBrassMat);

            // 8. Articulated Wooden Assembly resting on a lone archive crate in West Corridor
            CreateBox("Archive_WoodenCrate", propsRoot.transform, new Vector3(-11.20f, BaseY + 0.28f, 3.00f), new Vector3(0.54f, 0.56f, 0.54f), cardboardMat, keepCollider: true);
            BuildArticulatedWoodAssembly(artifactsRoot.transform, new Vector3(-11.20f, BaseY + 0.56f, 3.00f), Quaternion.Euler(0f, 145f, 0f),
                walnutWoodMat, darkMahoganyMat, antiqueBrassMat);

            // 9. Archive Case 06 resting on archive boxes in Far-North Corridor (+1.85, +10.9)
            BuildArchiveCase06(artifactsRoot.transform, new Vector3(1.85f, BaseY + 0.92f, 10.90f), Quaternion.Euler(0f, 175f, 0f),
                rackSteelMat, officeBeigeMat, aluminumMat, obsidianMat);

            // 10. Sealed Custody Case resting on the damp carpet in South-West Labyrinth
            BuildSealedCustodyCase(artifactsRoot.transform, new Vector3(-8.40f, BaseY + 0.02f, -10.40f), Quaternion.Euler(0f, -25f, 0f),
                darkMahoganyMat, safeGunmetalMat, rackSteelMat, aluminumMat);

            // 11. Fractured Ceramic Insulator on a dark pedestal in South-West Corridor (-4.0, -10.8)
            CreateBox("Insulator_Pedestal", propsRoot.transform, new Vector3(-4.00f, BaseY + 0.44f, -10.80f), new Vector3(0.44f, 0.88f, 0.44f), obsidianMat, keepCollider: true);
            BuildFracturedInsulator(artifactsRoot.transform, new Vector3(-4.00f, BaseY + 0.88f, -10.80f), Quaternion.Euler(0f, 180f, 0f),
                porcelainMat, obsidianMat, antiqueBrassMat, rackSteelMat);

            // 12. Coordinate Plotting Plate on a low survey table in South-Central Alcove (+6.5, -11.1)
            CreateBox("Survey_RelicTable", propsRoot.transform, new Vector3(6.50f, BaseY + 0.38f, -11.10f), new Vector3(0.96f, 0.76f, 0.52f), darkMahoganyMat, keepCollider: true);
            BuildCoordinatePlottingPlate(artifactsRoot.transform, new Vector3(6.50f, BaseY + 0.78f, -11.10f), Quaternion.Euler(0f, 180f, 0f),
                safeGunmetalMat, antiqueBrassMat, aluminumMat);

            // 13. Paquimé Obsidian & Turquoise Ceremonial Mask on a dark display plinth in West Corridor (-18.8, +2.6)
            CreateBox("PaquimeMask_Plinth", propsRoot.transform, new Vector3(-19.10f, BaseY + 0.54f, 2.60f), new Vector3(0.42f, 1.08f, 0.42f), obsidianMat, keepCollider: true);
            BuildPaquimeMask(artifactsRoot.transform, new Vector3(-18.98f, BaseY + 1.22f, 2.60f), Quaternion.Euler(0f, 180f, 0f),
                obsidianMat, turquoiseGlowMat, antiqueBrassMat);

            // --- ZONE NW: LEVEL-OMEGA VAULT SAFE ROOM (X=-20..-12.5, Z=+4.8..+12) ---
            // Heavy Level-Omega Vault Safe ("654321") holding "El Ojo del Umbral" against North wall!
            BuildVaultSafeWithAstrolabe(
                artifactsRoot.transform,
                vaultCtrl,
                new Vector3(-16.40f, BaseY, 11.42f),
                Quaternion.Euler(0f, 180f, 0f), // Faces South (-Z) into NW Vault Room!
                darkCorniceMat: rackSteelMat,
                safeGunmetalMat: safeGunmetalMat,
                crimsonVelvetMat: crimsonVelvetMat,
                obsidianMat: obsidianMat,
                antiqueBrassMat: antiqueBrassMat,
                aluminumMat: aluminumMat,
                safeLedAmberMat: safeLedAmberMat,
                astrolabeCoreMat: astrolabeCoreMat,
                portalRuneVioletMat: portalRuneVioletMat);

            // Relic Table along West Wall of NW Vault Room holding Atlas of Anomalous Geometry & Folded Topology Core
            CreateBox("NWVault_RelicTable", propsRoot.transform, new Vector3(-19.20f, BaseY + 0.42f, 8.20f), new Vector3(0.68f, 0.84f, 2.20f), darkMahoganyMat, keepCollider: true);
            BuildAnomalousGeometryAtlas(artifactsRoot.transform, new Vector3(-19.15f, BaseY + 0.84f, 8.75f), Quaternion.Euler(0f, 90f, 0f),
                rackSteelMat, agedLeatherMat, antiqueBrassMat, aluminumMat, safeLedAmberMat);
            BuildFoldedTopologyCore(artifactsRoot.transform, new Vector3(-19.15f, BaseY + 0.84f, 7.65f), Quaternion.Euler(0f, 90f, 0f),
                safeGunmetalMat, porcelainMat, aluminumMat, antiqueBrassMat);

            // =========================================================================
            // 8. ZONE SW: FAR DEEP PORTAL CHAMBER (X=-20..-12.5, Z=-12..-4.0) —
            //    THE SINGLE MONUMENTAL DIMENSIONAL MIRROR-PORTAL ("EL UMBRAL DE LASSER")
            //    Placed ~40 meters diagonally away from the NE entrance!
            // =========================================================================
            BuildMonumentalDimensionalPortal(
                artifactsRoot.transform,
                vaultCtrl,
                new Vector3(-19.70f, BaseY, -8.20f),
                Quaternion.identity, // Faces East (+X) down into the SW Portal Chamber!
                saltWhiteMat, obsidianMat, antiqueBrassMat, portalDormantMat, portalRuneVioletMat,
                astrolabeCoreMat, rackSteelMat, redThreadMat);

            vaultCtrl.RefreshVisualState();

            // Canonical North Hotel Wing & Courtyard Loop (Module M1)
            BuildOrUpdateNorthWingM1(shellRoot.transform, visualMats);

            // First Environmental Narrative Layer: 4 inspectable hotel history discoveries + subtle anomalies (Implementation 07.6)
            BuildOrUpdateHotelNarrativeLayer(root.transform, visualMats);

            // First Anomalous Ecology: localized static fungal colonies & anomalous vegetation (Implementation 07.7)
            BuildOrUpdateHotelEarlyEcology(root.transform);

            // Reception ambience pilot (A1–A5 + C1–C4, approved 2026-11-30): floor grime,
            // graffiti, pillar stains, dead lamp housings, dust motes, urbex traces, pigeons.
            Transform hotelRootForPilot = shellRoot.transform.Find(HotelArchitectureRootName);
            if (hotelRootForPilot != null)
            {
                BuildOrUpdateReceptionAmbiencePilot(hotelRootForPilot, visualMats);
            }
            // A4: lower the uniform ambient so the remaining lamps + entrance light dominate.
            RenderSettings.ambientIntensity = ReceptionAmbienceAmbientIntensity;

            // Save BackroomsLevel1Scene cleanly and ensure it is registered in EditorBuildSettings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BackroomsLevel1Builder] Built & saved 40m x 24m (960 m²) real-scale Backrooms Level 0 maze with 15 original artifacts, 8 Reality-Bridge props, NW Level-Omega Safe & far SW Monumental Portal at {ScenePath}.");
        }

        /// <summary>
        /// Targeted, idempotent IP-01 scene migration utility.
        /// Opens the EXISTING BackroomsLevel1Scene.unity without recreating the scene, replaces ONLY the
        /// 12 retired horror-franchise artifact subhierarchies under Backrooms_DispersedArtifacts, and
        /// renames the 4 franchise-named pedestals in-place while preserving every unrelated GameObject,
        /// Transform fileID, component fileID, light, architecture wall, safe, portal, and material asset.
        /// </summary>
        [MenuItem("MyVirtualCommunity/Migrate IP-01 Backrooms Artifacts (In-Place)")]
        public static void MigrateIp01ArtifactsAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateIp01ArtifactsInOpenScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Targeted IP-01 in-place migration completed and saved to {ScenePath}.");
        }

        private static readonly HashSet<string> MigratedArtifactRootNames = new HashSet<string>(StringComparer.Ordinal)
        {
            // Retired prototype artifact roots
            "Artifact_Clock307",
            "Artifact_BabadookBook",
            "Artifact_BlackRotaryPhone",
            "Artifact_CrtTv_Root",
            "Artifact_DollGlassCase",
            "Artifact_SpiralPuppet",
            "Artifact_PossessedDollBox",
            "Artifact_DybbukBox_Group",
            "Artifact_NecronomiconGrimoire",
            "Artifact_CeramicHand",
            "Artifact_LamentPuzzleBox",
            "Artifact_OuijaBoard",
            // Canonical original replacement artifact roots (removed & rebuilt for idempotency)
            "Artifact_ShiftClock0307",
            "Artifact_SealedNotebook",
            "Artifact_ServiceIntercom",
            "Artifact_SignalMonitor_Root",
            "Artifact_SpecimenVitrine",
            "Artifact_ArticulatedWoodAssembly",
            "Artifact_ArchiveCase06",
            "Artifact_SealedCustodyCase",
            "Artifact_FracturedInsulator",
            "Artifact_CoordinatePlottingPlate",
            "Artifact_AnomalousGeometryAtlas",
            "Artifact_FoldedTopologyCore"
        };

        private static readonly Dictionary<string, string> PedestalRenameMap = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["DollVitrine_Pedestal"] = "SpecimenVitrine_Pedestal",
            ["Billy_WoodenCrate"] = "Archive_WoodenCrate",
            ["CeramicHand_Pedestal"] = "Insulator_Pedestal",
            ["Ouija_RelicTable"] = "Survey_RelicTable"
        };

        public static void MigrateIp01ArtifactsInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            Transform artifactsRoot = root.transform.Find("Backrooms_DispersedArtifacts");
            Transform propsRoot = root.transform.Find("Backrooms_OrdinaryLiminalProps");
            if (artifactsRoot == null || propsRoot == null)
            {
                throw new InvalidOperationException("Expected Backrooms_DispersedArtifacts and Backrooms_OrdinaryLiminalProps under BackroomsLevel1_Root.");
            }

            // Load existing shared materials read-only (never SetDirty or SaveAssets on unrelated .mat files)
            Material rackSteelMat = RequireExistingMat("Assets/Settings/West_SecretVault_RackSteel.mat");
            Material safeGunmetalMat = RequireExistingMat("Assets/Settings/West_SecretVault_SafeGunmetal.mat");
            Material antiqueBrassMat = RequireExistingMat("Assets/Settings/West_SecretVault_AntiqueBrass.mat");
            Material obsidianMat = RequireExistingMat("Assets/Settings/West_SecretVault_Obsidian.mat");
            Material darkMahoganyMat = RequireExistingMat("Assets/Settings/West_SecretVault_Mahogany.mat");
            Material walnutWoodMat = RequireExistingMat("Assets/Settings/Backrooms_WalnutWood.mat");
            Material agedLeatherMat = RequireExistingMat("Assets/Settings/West_SecretVault_AgedLeather.mat");
            Material porcelainMat = RequireExistingMat("Assets/Settings/West_SecretVault_Porcelain.mat");
            Material officeBeigeMat = RequireExistingMat("Assets/Settings/Backrooms_OfficeBeige.mat");
            Material aluminumMat = RequireExistingMat("Assets/Settings/West_Aluminum.mat");
            Material vitrineGlassMat = RequireExistingMat("Assets/Settings/West_StorefrontClearGlass.mat");
            Material safeLedAmberMat = RequireExistingMat("Assets/Settings/West_SecretVault_SafeLedAmber.mat");
            Material crtStaticMat = RequireExistingMat("Assets/Settings/West_SecretVault_CrtStatic.mat");

            // 1. Rename the 4 franchise-named pedestals in-place (preserving their existing fileIDs and transforms)
            for (int i = 0; i < propsRoot.childCount; i++)
            {
                Transform child = propsRoot.GetChild(i);
                if (PedestalRenameMap.TryGetValue(child.name, out string cleanName))
                {
                    child.gameObject.name = cleanName;
                }
            }

            // 2. Remove ONLY the 12 retired (or previously migrated) artifact children under Backrooms_DispersedArtifacts
            var toDestroy = new List<GameObject>();
            for (int i = 0; i < artifactsRoot.childCount; i++)
            {
                Transform child = artifactsRoot.GetChild(i);
                if (MigratedArtifactRootNames.Contains(child.name))
                {
                    toDestroy.Add(child.gameObject);
                }
            }
            for (int i = 0; i < toDestroy.Count; i++)
            {
                UnityEngine.Object.DestroyImmediate(toDestroy[i]);
            }

            // 3. Build the 12 original archival & anomalous artifacts at their exact existing world positions & rotations
            BuildShiftClock0307(artifactsRoot, new Vector3(11.40f, BaseY + 0.98f, -11.45f), Quaternion.Euler(0f, 180f, 0f),
                safeGunmetalMat, antiqueBrassMat, porcelainMat, obsidianMat);

            BuildSealedNotebook(artifactsRoot, new Vector3(9.80f, BaseY + 0.04f, 10.60f), Quaternion.Euler(0f, 128f, 0f),
                agedLeatherMat, porcelainMat, antiqueBrassMat, darkMahoganyMat);

            BuildServiceIntercom(artifactsRoot, new Vector3(-1.12f, BaseY + 1.42f, 1.40f), Quaternion.Euler(0f, 180f, 0f),
                safeGunmetalMat, aluminumMat, obsidianMat, antiqueBrassMat, safeLedAmberMat);

            BuildSignalMonitor(artifactsRoot, new Vector3(-18.88f, BaseY + 0.68f, -1.60f), Quaternion.Euler(0f, 90f, 0f),
                safeGunmetalMat, crtStaticMat, aluminumMat, obsidianMat);

            BuildSpecimenVitrine(artifactsRoot, new Vector3(-5.20f, BaseY + 0.92f, 10.40f), Quaternion.Euler(0f, 180f, 0f),
                darkMahoganyMat, vitrineGlassMat, porcelainMat, obsidianMat, antiqueBrassMat);

            BuildArticulatedWoodAssembly(artifactsRoot, new Vector3(-11.20f, BaseY + 0.56f, 3.00f), Quaternion.Euler(0f, 145f, 0f),
                walnutWoodMat, darkMahoganyMat, antiqueBrassMat);

            BuildArchiveCase06(artifactsRoot, new Vector3(1.85f, BaseY + 0.92f, 10.90f), Quaternion.Euler(0f, 175f, 0f),
                rackSteelMat, officeBeigeMat, aluminumMat, obsidianMat);

            BuildSealedCustodyCase(artifactsRoot, new Vector3(-8.40f, BaseY + 0.02f, -10.40f), Quaternion.Euler(0f, -25f, 0f),
                darkMahoganyMat, safeGunmetalMat, rackSteelMat, aluminumMat);

            BuildFracturedInsulator(artifactsRoot, new Vector3(-4.00f, BaseY + 0.88f, -10.80f), Quaternion.Euler(0f, 180f, 0f),
                porcelainMat, obsidianMat, antiqueBrassMat, rackSteelMat);

            BuildCoordinatePlottingPlate(artifactsRoot, new Vector3(6.50f, BaseY + 0.78f, -11.10f), Quaternion.Euler(0f, 180f, 0f),
                safeGunmetalMat, antiqueBrassMat, aluminumMat);

            BuildAnomalousGeometryAtlas(artifactsRoot, new Vector3(-19.15f, BaseY + 0.84f, 8.75f), Quaternion.Euler(0f, 90f, 0f),
                rackSteelMat, agedLeatherMat, antiqueBrassMat, aluminumMat, safeLedAmberMat);

            BuildFoldedTopologyCore(artifactsRoot, new Vector3(-19.15f, BaseY + 0.84f, 7.65f), Quaternion.Euler(0f, 90f, 0f),
                safeGunmetalMat, porcelainMat, aluminumMat, antiqueBrassMat);
        }

        private static Material RequireExistingMat(string assetPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                throw new InvalidOperationException($"Required existing material asset missing at {assetPath}.");
            }
            return mat;
        }

        /// <summary>
        /// Targeted, idempotent Remanencia Nivel 0 (Hotel de las Palomas) visual migration utility.
        /// Opens the existing BackroomsLevel1Scene.unity without recreating the scene or root hierarchy,
        /// re-authors the exclusive architectural textures & materials in place (preserving filenames and
        /// .meta GUIDs), updates structural walls, columns, ceiling openings, and industrial fixtures
        /// in place, and saves only BackroomsLevel1Scene.unity and its target-specific visual assets.
        /// </summary>
        [MenuItem("MyVirtualCommunity/Migrate Remanencia Nivel 0 Visuals (In-Place)")]
        public static void MigrateRemanenciaLevel0VisualsAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaLevel0VisualsInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Remanencia Nivel 0 in-place visual migration completed and saved to {ScenePath}.");
        }

        public static void MigrateRemanenciaLevel0VisualsInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Remanencia visual migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            Transform shellRoot = root.transform.Find("Backrooms_Architecture");
            Transform lightsRoot = root.transform.Find("Backrooms_FluorescentLights");
            if (shellRoot == null || lightsRoot == null)
            {
                throw new InvalidOperationException("Expected Backrooms_Architecture and Backrooms_FluorescentLights under BackroomsLevel1_Root.");
            }

            // 1. Re-author exclusive target textures & materials in place (GUIDs preserved) + ensure Remanencia-specific materials
            RemanenciaVisualMaterials mats = EnsureRemanenciaVisualAssets();

            // 2. Migrate architectural surfaces under Backrooms_Architecture in place (preserving all GameObjects, Transforms & Colliders)
            Transform floorTf = shellRoot.Find("Backrooms_Floor");
            if (floorTf != null) SetSharedMatPreservingRendererSettings(floorTf.gameObject, mats.FloorConcrete);

            Transform ceilingTf = shellRoot.Find("Backrooms_Ceiling");
            if (ceilingTf != null) SetSharedMatPreservingRendererSettings(ceilingTf.gameObject, mats.CeilingSoffit);
            Transform shaftCeilingSplit = shellRoot.Find($"{UpperPassengerElevatorShaftRootName}/Bay1Shaft_CeilingSplit");
            if (shaftCeilingSplit != null)
            {
                for (int i = 0; i < shaftCeilingSplit.childCount; i++)
                {
                    SetSharedMatPreservingRendererSettings(shaftCeilingSplit.GetChild(i).gameObject, mats.CeilingSoffit);
                }
            }

            ApplyWallSurfaceVariation(shellRoot, mats.WallConcrete, mats.WallPlaster);

            for (int i = 0; i < shellRoot.childCount; i++)
            {
                Transform child = shellRoot.GetChild(i);
                string n = child.name;

                if (n.EndsWith("_Baseboard", StringComparison.Ordinal))
                {
                    SetSharedMatPreservingRendererSettings(child.gameObject, mats.BaseboardConcrete);
                }
                else if (n.StartsWith("Pillar_", StringComparison.Ordinal))
                {
                    SetSharedMatPreservingRendererSettings(child.gameObject, mats.ColumnConcrete);
                }
                else if (n == "Backrooms_MissingTileVoid")
                {
                    // Repurpose existing ceiling void GameObject into recessed unfinished utility chase opening
                    Vector3 p = child.localPosition;
                    child.localPosition = new Vector3(p.x, CeilingY - 0.008f, p.z);
                    child.localScale = new Vector3(0.86f, 0.024f, 0.62f);
                    SetSharedMatPreservingRendererSettings(child.gameObject, mats.CeilingVoid);
                }
                else if (n == "Backrooms_CrookedCeilingTile")
                {
                    // Repurpose existing crooked ceiling tile GameObject into tilted galvanized industrial access hatch
                    Vector3 p = child.localPosition;
                    child.localPosition = new Vector3(p.x, CeilingY - 0.085f, p.z);
                    child.localRotation = Quaternion.Euler(11f, 4f, -15f);
                    child.localScale = new Vector3(0.78f, 0.022f, 0.56f);
                    SetSharedMatPreservingRendererSettings(child.gameObject, mats.IndustrialMetal);
                }
            }

            // 3. Migrate all 24 existing ceiling fixtures & 16 point lights in place (preserving GameObjects, lights & 5 flicker controllers)
            for (int i = 0; i < CanonicalFixtures.Length; i++)
            {
                Transform panelTf = lightsRoot.Find($"Backrooms_FluorPanel_{i}");
                if (panelTf == null)
                {
                    throw new InvalidOperationException($"Expected existing fixture Backrooms_FluorPanel_{i} under Backrooms_FluorescentLights.");
                }
                ApplyIndustrialFixtureStyling(panelTf, i, CanonicalFixtures[i], mats);
            }
        }

        private static void ApplyWallSurfaceVariation(Transform shellRoot, Material concreteWallMat, Material plasterWallMat)
        {
            for (int i = 0; i < shellRoot.childCount; i++)
            {
                Transform child = shellRoot.GetChild(i);
                string n = child.name;
                if (!n.StartsWith("Wall_", StringComparison.Ordinal) || n.EndsWith("_Baseboard", StringComparison.Ordinal))
                {
                    continue;
                }
                Material targetMat = PlasterPartitionWallNames.Contains(n) ? plasterWallMat : concreteWallMat;
                SetSharedMatPreservingRendererSettings(child.gameObject, targetMat);
            }
        }

        private static void ApplyIndustrialFixtureStyling(
            Transform panelTf,
            int fixtureIndex,
            (float x, float z, bool lit, bool spawnLight, bool flicker, float intensity, IndustrialFixtureStyle style) fx,
            RemanenciaVisualMaterials mats)
        {
            Material emitterMat;
            if (!fx.lit)
            {
                emitterMat = mats.FluorOff;
            }
            else if (fx.style == IndustrialFixtureStyle.CagedUtility)
            {
                emitterMat = mats.UtilityWarmOn;
            }
            else
            {
                emitterMat = mats.FluorOn;
            }

            Transform frameTf = panelTf.Find($"Backrooms_FluorFrame_{fixtureIndex}");
            Transform lightTf = panelTf.Find($"Backrooms_FluorLight_{fixtureIndex}");

            // Remove only non-matching Remanencia_* detail children if a fixture ever changed style; reuse matching children for idempotency
            if (fx.style == IndustrialFixtureStyle.LinearStrip)
            {
                panelTf.localPosition = new Vector3(fx.x, CeilingY - 0.072f, fx.z);
                panelTf.localRotation = Quaternion.identity;
                panelTf.localScale = new Vector3(1.36f, 0.046f, 0.068f);
                SetSharedMatPreservingRendererSettings(panelTf.gameObject, emitterMat);

                if (frameTf != null)
                {
                    frameTf.localPosition = new Vector3(0f, 1.12f, 0f);
                    frameTf.localRotation = Quaternion.identity;
                    frameTf.localScale = new Vector3(1.05f, 0.85f, 1.65f);
                    SetSharedMatPreservingRendererSettings(frameTf.gameObject, mats.IndustrialMetal);
                }

                DestroyStaleFixtureChildrenExcept(panelTf, "Remanencia_EndSocket_L", "Remanencia_EndSocket_R");
                EnsureFixtureDetailChild(panelTf, "Remanencia_EndSocket_L", new Vector3(-0.505f, 0.25f, 0f), new Vector3(0.028f, 1.55f, 1.40f), mats.IndustrialMetal);
                EnsureFixtureDetailChild(panelTf, "Remanencia_EndSocket_R", new Vector3( 0.505f, 0.25f, 0f), new Vector3(0.028f, 1.55f, 1.40f), mats.IndustrialMetal);

                if (lightTf != null)
                {
                    lightTf.localPosition = new Vector3(0f, -2.60f, 0f);
                }
            }
            else if (fx.style == IndustrialFixtureStyle.HoodedStrip)
            {
                panelTf.localPosition = new Vector3(fx.x, CeilingY - 0.088f, fx.z);
                panelTf.localRotation = Quaternion.identity;
                panelTf.localScale = new Vector3(1.32f, 0.048f, 0.14f);
                SetSharedMatPreservingRendererSettings(panelTf.gameObject, emitterMat);

                if (frameTf != null)
                {
                    frameTf.localPosition = new Vector3(0f, 1.10f, 0f);
                    frameTf.localRotation = Quaternion.identity;
                    frameTf.localScale = new Vector3(1.06f, 0.72f, 2.25f);
                    SetSharedMatPreservingRendererSettings(frameTf.gameObject, mats.IndustrialMetal);
                }

                DestroyStaleFixtureChildrenExcept(panelTf, "Remanencia_DropRod_L", "Remanencia_DropRod_R");
                EnsureFixtureDetailChild(panelTf, "Remanencia_DropRod_L", new Vector3(-0.42f, 1.55f, 0f), new Vector3(0.024f, 0.95f, 0.24f), mats.IndustrialMetal);
                EnsureFixtureDetailChild(panelTf, "Remanencia_DropRod_R", new Vector3( 0.42f, 1.55f, 0f), new Vector3(0.024f, 0.95f, 0.24f), mats.IndustrialMetal);

                if (lightTf != null)
                {
                    lightTf.localPosition = new Vector3(0f, -2.40f, 0f);
                }
            }
            else // IndustrialFixtureStyle.CagedUtility
            {
                panelTf.localPosition = new Vector3(fx.x, CeilingY - 0.145f, fx.z);
                panelTf.localRotation = Quaternion.identity;
                panelTf.localScale = new Vector3(0.17f, 0.17f, 0.17f);
                SetSharedMatPreservingRendererSettings(panelTf.gameObject, emitterMat);

                if (frameTf != null)
                {
                    frameTf.localPosition = new Vector3(0f, 0.68f, 0f);
                    frameTf.localRotation = Quaternion.identity;
                    frameTf.localScale = new Vector3(1.42f, 0.44f, 1.42f);
                    SetSharedMatPreservingRendererSettings(frameTf.gameObject, mats.IndustrialMetal);
                }

                DestroyStaleFixtureChildrenExcept(panelTf, "Remanencia_CageGuard_A", "Remanencia_CageGuard_B");
                EnsureFixtureDetailChild(panelTf, "Remanencia_CageGuard_A", new Vector3(0f, -0.04f, 0f), new Vector3(1.26f, 1.22f, 0.14f), mats.IndustrialMetal);
                EnsureFixtureDetailChild(panelTf, "Remanencia_CageGuard_B", new Vector3(0f, -0.04f, 0f), new Vector3(0.14f, 1.22f, 1.26f), mats.IndustrialMetal);

                if (lightTf != null)
                {
                    lightTf.localPosition = new Vector3(0f, -0.95f, 0f);
                }
            }

            // Retune existing point light without creating or removing Light components or enabling shadows
            if (lightTf != null)
            {
                Light l = lightTf.GetComponent<Light>();
                if (l != null)
                {
                    l.type = LightType.Point;
                    l.color = fx.style == IndustrialFixtureStyle.CagedUtility ? WarmUtilityLightColor : CoolIndustrialLightColor;
                    l.intensity = fx.intensity;
                    l.range = 10.2f;
                    l.shadows = LightShadows.None;
                }
            }

            // Preserve existing BackroomsAmbientFlicker assignment and sync baseIntensity to retuned light
            BackroomsAmbientFlicker flickerComp = panelTf.GetComponent<BackroomsAmbientFlicker>();
            if (flickerComp != null)
            {
                flickerComp.baseIntensity = fx.intensity;
            }
        }

        private static void DestroyStaleFixtureChildrenExcept(Transform parent, string keepA, string keepB)
        {
            var stale = new List<GameObject>();
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name.StartsWith("Remanencia_", StringComparison.Ordinal) &&
                    c.name != keepA && c.name != keepB)
                {
                    stale.Add(c.gameObject);
                }
            }
            for (int i = 0; i < stale.Count; i++)
            {
                UnityEngine.Object.DestroyImmediate(stale[i]);
            }
        }

        private static GameObject EnsureFixtureDetailChild(Transform parent, string childName, Vector3 localPos, Vector3 localScale, Material mat)
        {
            Transform existing = parent.Find(childName);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
                go.transform.localPosition = localPos;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = localScale;
                SetSharedMatPreservingRendererSettings(go, mat);
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                return go;
            }

            go = CreateBox(childName, parent, localPos, localScale, mat, keepCollider: false);
            return go;
        }

        private static void SetSharedMatPreservingRendererSettings(GameObject go, Material mat)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
            }
        }

        /// <summary>
        /// Targeted, idempotent Remanencia Nivel 0 — Hotel de las Palomas ground-floor architectural
        /// migration utility (Implementation 07.2.1).
        /// Opens the existing BackroomsLevel1Scene.unity without recreating the scene or root hierarchy,
        /// preserves all 07.2 concrete/plaster materials, lighting, 13 columns, floor, ceiling, spawn,
        /// exit, safe, portal, artifacts, and Reality-Bridge objects, removes ONLY the 19 obsolete
        /// legacy Backrooms labyrinth partitions (+ baseboards), and builds/updates the identifiable
        /// Hotel de las Palomas ground-floor architecture (Entrance Vestibule, Reception/Lobby,
        /// Twin Elevator Core, Double-Loaded Guest-Room Corridor, 6 Empty Guest-Room Shells 101-106,
        /// and Back-of-House Service Bulkhead) in place.
        /// </summary>
        [MenuItem("MyVirtualCommunity/Migrate Remanencia Hotel Architecture (In-Place)")]
        public static void MigrateRemanenciaHotelArchitectureAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaHotelArchitectureInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Remanencia Hotel de las Palomas ground-floor architecture migration completed and saved to {ScenePath}.");
        }

        public static void MigrateRemanenciaHotelArchitectureInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Remanencia hotel architecture migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            // Ensure all 07.2 visual materials, textures, ceiling openings, columns, and industrial fixtures are current
            MigrateRemanenciaLevel0VisualsInOpenScene(scene);

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            Transform shellRoot = root.transform.Find("Backrooms_Architecture");
            if (shellRoot == null)
            {
                throw new InvalidOperationException("Backrooms_Architecture not found under BackroomsLevel1_Root.");
            }

            RemanenciaVisualMaterials mats = EnsureRemanenciaVisualAssets();

            // 1. Remove ONLY the 19 explicitly identified obsolete legacy maze walls (+ their 19 baseboards)
            var obsoleteWalls = new List<GameObject>();
            for (int i = 0; i < shellRoot.childCount; i++)
            {
                Transform child = shellRoot.GetChild(i);
                string n = child.name;
                string baseName = n.EndsWith("_Baseboard", StringComparison.Ordinal)
                    ? n.Substring(0, n.Length - "_Baseboard".Length)
                    : n;
                if (ObsoleteLegacyMazeWallNames.Contains(baseName))
                {
                    obsoleteWalls.Add(child.gameObject);
                }
            }
            for (int i = 0; i < obsoleteWalls.Count; i++)
            {
                UnityEngine.Object.DestroyImmediate(obsoleteWalls[i]);
            }

            // 2. Align 2 retained architectural anchor walls in place without altering their GameObjects or fileIDs
            UpdateRetainedWallSegmentInPlace(shellRoot, "Wall_NE_ArrivalSouth", new Vector2(16.2f, 5.4f), new Vector2(20.0f, 5.4f), 0.22f, mats.WallPlaster, mats.BaseboardConcrete);
            UpdateRetainedWallSegmentInPlace(shellRoot, "Wall_EastWing_MidBaffle", new Vector2(14.8f, -4.4f), new Vector2(14.8f, -1.0f), 0.22f, mats.WallConcrete, mats.BaseboardConcrete);

            // 3. Build or idempotently update the Hotel de las Palomas ground-floor architecture
            BuildOrUpdateHotelGroundFloorArchitecture(shellRoot, mats);
            ApplyWallSurfaceVariation(shellRoot, mats.WallConcrete, mats.WallPlaster);
        }

        private static void UpdateRetainedWallSegmentInPlace(
            Transform shellRoot, string wallName, Vector2 a, Vector2 b, float thickness, Material wallMat, Material baseMat)
        {
            Vector2 delta = b - a;
            float len = delta.magnitude;
            Vector2 mid = 0.5f * (a + b);
            Quaternion rot = Quaternion.LookRotation(new Vector3(delta.x, 0f, delta.y), Vector3.up);

            Transform wallTf = shellRoot.Find(wallName);
            if (wallTf != null)
            {
                wallTf.position = new Vector3(mid.x, BaseY + ClearHeight * 0.5f, mid.y);
                wallTf.rotation = rot;
                wallTf.localScale = new Vector3(thickness, ClearHeight, len + thickness * 0.5f);
                SetSharedMatPreservingRendererSettings(wallTf.gameObject, wallMat);
            }

            Transform baseTf = shellRoot.Find(wallName + "_Baseboard");
            if (baseTf != null)
            {
                baseTf.position = new Vector3(mid.x, BaseY + 0.06f, mid.y);
                baseTf.rotation = rot;
                baseTf.localScale = new Vector3(thickness + 0.025f, 0.12f, len + thickness * 0.52f);
                SetSharedMatPreservingRendererSettings(baseTf.gameObject, baseMat);
            }
        }

        private static void BuildOrUpdateHotelGroundFloorArchitecture(Transform shellRoot, RemanenciaVisualMaterials mats)
        {
            Transform hotelRootTf = shellRoot.Find(HotelArchitectureRootName);
            if (hotelRootTf == null)
            {
                GameObject hotelRootGo = new GameObject(HotelArchitectureRootName);
                hotelRootGo.transform.SetParent(shellRoot, false);
                hotelRootTf = hotelRootGo.transform;
            }
            hotelRootTf.localPosition = Vector3.zero;
            hotelRootTf.localRotation = Quaternion.identity;
            hotelRootTf.localScale = Vector3.one;

            const float wallT = 0.22f;

            // =========================================================================
            // A. HOTEL ENTRANCE VESTIBULE (X = +16.2..+20.0, Z = +5.4..+12.0)
            //    4.0 m framed lobby portal opening straight West from spawn (17.8, 8.8)
            // =========================================================================
            Transform entryGroup = EnsureHotelSubgroup(hotelRootTf, "Hotel_Entrance_Vestibule");
            EnsureHotelWallSegment(entryGroup, "Hotel_Entrance_ArchPierS", new Vector2(16.2f, 5.4f), new Vector2(16.2f, 6.8f), 0.28f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(entryGroup, "Hotel_Entrance_ArchPierN", new Vector2(16.2f, 10.8f), new Vector2(16.2f, 12.0f), 0.28f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelBox(entryGroup, "Hotel_Entrance_ArchTransom",
                new Vector3(16.2f, CeilingY - 0.22f, 8.8f), Quaternion.identity, new Vector3(0.32f, 0.44f, 4.28f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(entryGroup, "Hotel_Entrance_PortalTrimS",
                new Vector3(16.2f, BaseY + 1.21f, 6.82f), Quaternion.identity, new Vector3(0.34f, 2.42f, 0.06f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(entryGroup, "Hotel_Entrance_PortalTrimN",
                new Vector3(16.2f, BaseY + 1.21f, 10.78f), Quaternion.identity, new Vector3(0.34f, 2.42f, 0.06f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(entryGroup, "Hotel_Entrance_PortalTrimTop",
                new Vector3(16.2f, BaseY + 2.41f, 8.80f), Quaternion.identity, new Vector3(0.34f, 0.06f, 4.02f),
                mats.IndustrialMetal, keepCollider: false);

            // =========================================================================
            // B. MAIN HOTEL LOBBY & ARCHITECTURAL RECEPTION ALCOVE (NO FURNITURE!)
            //    Open public hall X = +3.4..+16.2, Z = +1.4..+12.0 + SE Lobby Foyer
            // =========================================================================
            Transform lobbyGroup = EnsureHotelSubgroup(hotelRootTf, "Hotel_Lobby_Reception");
            // Built-in architectural Reception Alcove along North wall (X = +7.4..+14.2, Z = +9.2..+12.0)
            EnsureHotelWallSegment(lobbyGroup, "Hotel_Reception_PilasterW", new Vector2(7.4f, 10.5f), new Vector2(7.4f, 12.0f), 0.34f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(lobbyGroup, "Hotel_Reception_PilasterE", new Vector2(14.2f, 10.5f), new Vector2(14.2f, 12.0f), 0.34f, mats.ColumnConcrete, mats.BaseboardConcrete);
            // A1 (pilot, approved 2026-11-30): the floating reception canopy soffit +
            // valence trim are RETIRED — the soffit hung with no visible support and
            // half-hid the fluorescent tube (see the player's screenshot, 2026-11-30).
            // In their place: exposed steel structure, air duct and hanging fiberglass
            // insulation (BuildOrUpdateReceptionExposedCeiling). The old objects are
            // removed from open scenes by MigrateReceptionAmbiencePilot.
            BuildOrUpdateReceptionExposedCeiling(lobbyGroup, mats);
            // Recessed architectural wall-backing masonry frame on the Reception North Wall (pure architecture, zero furniture)
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_BackWallRevealTop",
                new Vector3(10.8f, BaseY + 2.18f, 11.83f), Quaternion.identity, new Vector3(5.40f, 0.10f, 0.12f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_BackWallRevealBot",
                new Vector3(10.8f, BaseY + 1.04f, 11.83f), Quaternion.identity, new Vector3(5.40f, 0.10f, 0.12f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_BackWallRevealL",
                new Vector3(8.14f, BaseY + 1.61f, 11.83f), Quaternion.identity, new Vector3(0.10f, 1.24f, 0.12f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_BackWallRevealR",
                new Vector3(13.46f, BaseY + 1.61f, 11.83f), Quaternion.identity, new Vector3(0.10f, 1.24f, 0.12f),
                mats.ColumnConcrete, keepCollider: false);

            // Public Lobby ceiling structural soffit beams distinguishing public volume from guest corridors
            EnsureHotelBox(lobbyGroup, "Hotel_Lobby_Beam_East",
                new Vector3(16.2f, CeilingY - 0.17f, 0.50f), Quaternion.identity, new Vector3(0.30f, 0.34f, 9.80f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Lobby_Beam_Mid",
                new Vector3(10.2f, CeilingY - 0.17f, 3.80f), Quaternion.identity, new Vector3(0.30f, 0.34f, 16.40f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Lobby_Beam_West",
                new Vector3(3.4f, CeilingY - 0.17f, 5.10f), Quaternion.identity, new Vector3(0.30f, 0.34f, 13.80f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Lobby_Beam_South",
                new Vector3(9.8f, CeilingY - 0.17f, 1.40f), Quaternion.identity, new Vector3(12.80f, 0.34f, 0.30f),
                mats.ColumnConcrete, keepCollider: false);
            // Architectural portal piers framing the transition from Main Lobby into the Guest-Room Corridor
            EnsureHotelWallSegment(lobbyGroup, "Hotel_Lobby_CorridorPortalPierN", new Vector2(10.2f, 1.4f), new Vector2(10.2f, 2.3f), 0.30f, mats.ColumnConcrete, mats.BaseboardConcrete);

            // Lobby Front-Office Architectural Alcove (X = +5.4..+10.2, Z = -4.4..-1.8, preserves existing LaptopWorkstation at (7.9,-2.7))
            EnsureHotelWallSegment(lobbyGroup, "Hotel_FrontOffice_EastWall", new Vector2(10.2f, -4.4f), new Vector2(10.2f, -1.8f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            EnsureHotelWallSegment(lobbyGroup, "Hotel_FrontOffice_WestWall", new Vector2(5.4f, -4.4f), new Vector2(5.4f, -1.8f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            EnsureHotelWallSegment(lobbyGroup, "Hotel_FrontOffice_NorthPierE", new Vector2(8.2f, -1.8f), new Vector2(10.2f, -1.8f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            EnsureHotelBox(lobbyGroup, "Hotel_FrontOffice_ArchTransom",
                new Vector3(6.8f, CeilingY - 0.25f, -1.8f), Quaternion.identity, new Vector3(2.85f, 0.50f, 0.26f),
                mats.ColumnConcrete, keepCollider: false);

            // =========================================================================
            // C. TWIN REINFORCED-CONCRETE ELEVATOR CORE & WAITING LOBBY
            //    Core: X = +1.0..+3.4, Z = +4.2..+9.4 (2 recessed closed metal bays facing East into Lobby)
            //    Safe solid shaft walls & closed metal doors — ZERO vertical fall hazard!
            // =========================================================================
            Transform elevGroup = EnsureHotelSubgroup(hotelRootTf, "Hotel_Elevator_Core");
            EnsureHotelWallSegment(elevGroup, "Hotel_ElevatorCore_BackWall", new Vector2(1.12f, 4.2f), new Vector2(1.12f, 9.4f), 0.24f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(elevGroup, "Hotel_ElevatorCore_SouthWall", new Vector2(1.0f, 4.32f), new Vector2(3.4f, 4.32f), 0.24f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(elevGroup, "Hotel_ElevatorCore_NorthWall", new Vector2(1.0f, 9.28f), new Vector2(3.4f, 9.28f), 0.24f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(elevGroup, "Hotel_ElevatorCore_FrontPierS", new Vector2(3.28f, 4.2f), new Vector2(3.28f, 5.0f), 0.26f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(elevGroup, "Hotel_ElevatorCore_FrontPierMid", new Vector2(3.28f, 6.5f), new Vector2(3.28f, 7.1f), 0.26f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(elevGroup, "Hotel_ElevatorCore_FrontPierN", new Vector2(3.28f, 8.6f), new Vector2(3.28f, 9.4f), 0.26f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelBox(elevGroup, "Hotel_ElevatorCore_FrontHeader",
                new Vector3(3.28f, CeilingY - 0.325f, 6.80f), Quaternion.identity, new Vector3(0.28f, 0.65f, 5.24f),
                mats.ColumnConcrete, keepCollider: true);
            // Dropped concrete Elevator Waiting Lobby soffit framing the waiting bay (X = +3.4..+5.8)
            EnsureHotelBox(elevGroup, "Hotel_ElevatorLobby_Soffit",
                new Vector3(4.60f, CeilingY - 0.18f, 6.80f), Quaternion.identity, new Vector3(2.40f, 0.36f, 5.40f),
                mats.ColumnConcrete, keepCollider: false);

            BuildOrUpdateElevatorBay(elevGroup, "Hotel_ElevatorBay_1", 5.75f, mats);
            BuildOrUpdateElevatorBay(elevGroup, "Hotel_ElevatorBay_2", 7.85f, mats);

            // Shared central hall-call bezel plate mounted on concrete pier between Bay 1 and Bay 2
            EnsureHotelBox(elevGroup, "Hotel_Elevator_CallPanelPlate",
                new Vector3(3.43f, BaseY + 1.18f, 6.80f), Quaternion.identity, new Vector3(0.025f, 0.26f, 0.14f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elevGroup, "Hotel_Elevator_CallButtonUp",
                new Vector3(3.448f, BaseY + 1.23f, 6.80f), Quaternion.identity, new Vector3(0.014f, 0.04f, 0.04f),
                mats.ElevatorDoorMetal, keepCollider: false);
            EnsureHotelBox(elevGroup, "Hotel_Elevator_CallButtonDown",
                new Vector3(3.448f, BaseY + 1.13f, 6.80f), Quaternion.identity, new Vector3(0.014f, 0.04f, 0.04f),
                mats.ElevatorDoorMetal, keepCollider: false);

            // =========================================================================
            // D. MAIN DOUBLE-LOADED HOTEL GUEST-ROOM CORRIDOR (X = -9.5..+10.2, Z = -1.8..+1.4)
            //    Rhythmic overhead concrete soffit beams + framed Service Bulkhead Portal at X = -9.5
            // =========================================================================
            Transform corrGroup = EnsureHotelSubgroup(hotelRootTf, "Hotel_GuestCorridor");
            float[] corrBeamXs = new float[] { 2.5f, -1.5f, -5.5f, -9.5f };
            for (int b = 0; b < corrBeamXs.Length; b++)
            {
                EnsureHotelBox(corrGroup, $"Hotel_Corridor_CeilingBeam_{b}",
                    new Vector3(corrBeamXs[b], CeilingY - 0.15f, -0.20f), Quaternion.identity, new Vector3(0.28f, 0.30f, 3.20f),
                    mats.ColumnConcrete, keepCollider: false);
            }
            // Framed Back-of-House Service Wing Bulkhead Portal at X = -9.5 (Z = -1.8..+1.4, 2.52 m clear width, no lock)
            Transform serviceGroup = EnsureHotelSubgroup(hotelRootTf, "Hotel_Service_Wing");
            EnsureHotelBox(serviceGroup, "Hotel_ServicePortal_Transom",
                new Vector3(-9.5f, CeilingY - 0.32f, -0.20f), Quaternion.identity, new Vector3(0.32f, 0.64f, 2.60f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(serviceGroup, "Hotel_ServicePortal_JambS",
                new Vector3(-9.5f, BaseY + 1.11f, -1.44f), Quaternion.identity, new Vector3(0.36f, 2.22f, 0.06f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(serviceGroup, "Hotel_ServicePortal_JambN",
                new Vector3(-9.5f, BaseY + 1.11f, 1.04f), Quaternion.identity, new Vector3(0.36f, 2.22f, 0.06f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(serviceGroup, "Hotel_ServicePortal_HeaderTrim",
                new Vector3(-9.5f, BaseY + 2.21f, -0.20f), Quaternion.identity, new Vector3(0.36f, 0.06f, 2.54f),
                mats.IndustrialMetal, keepCollider: false);

            // SW Maintenance Hall Entry Portal (Z = -1.8, X = -9.5..-5.6, 2.4 m wide framed opening X = -8.6..-6.2)
            EnsureHotelWallSegment(serviceGroup, "Hotel_SWService_NorthPierW", new Vector2(-9.5f, -1.8f), new Vector2(-8.6f, -1.8f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(serviceGroup, "Hotel_SWService_NorthPierE", new Vector2(-6.2f, -1.8f), new Vector2(-5.6f, -1.8f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelBox(serviceGroup, "Hotel_SWService_PortalTransom",
                new Vector3(-7.4f, CeilingY - 0.30f, -1.8f), Quaternion.identity, new Vector3(2.44f, 0.60f, 0.24f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(serviceGroup, "Hotel_SWService_PortalTrimW",
                new Vector3(-8.58f, BaseY + 1.13f, -1.8f), Quaternion.identity, new Vector3(0.06f, 2.26f, 0.28f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(serviceGroup, "Hotel_SWService_PortalTrimE",
                new Vector3(-6.22f, BaseY + 1.13f, -1.8f), Quaternion.identity, new Vector3(0.06f, 2.26f, 0.28f),
                mats.IndustrialMetal, keepCollider: false);

            // =========================================================================
            // E. SIX DISTINCT EMPTY HOTEL GUEST-ROOM SHELLS (ROOMS 101-106, ZERO FURNITURE!)
            //    Each room has framed traversable doorway, neutral room plaque, party walls,
            //    and distinct unfinished architectural en-suite bathroom / entry foyer partitions.
            // =========================================================================

            // --- GUEST ROOM 101 (North Mid: X = -3.6..+1.0, Z = +1.4..+12.0) ---
            Transform r101 = EnsureHotelSubgroup(hotelRootTf, "Hotel_GuestRoom_101");
            EnsureHotelDoorwayWallX(r101, "Hotel_Room101_CorridorWall", z: 1.4f, minX: -3.6f, maxX: 1.0f, doorMinX: -1.14f, doorMaxX: 0.26f,
                thickness: wallT, wallMat: mats.WallPlaster, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: mats.RoomPlaqueMats[0], plaqueX: 0.58f, corridorOnSouthSide: true);
            EnsureHotelWallSegment(r101, "Hotel_Room101_EastWall", new Vector2(1.0f, 1.4f), new Vector2(1.0f, 12.0f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r101, "Hotel_Room101_WestPartyWall", new Vector2(-3.6f, 1.4f), new Vector2(-3.6f, 12.0f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            // Built-in unfinished bathroom shell inside Room 101 (open doorway facing West at Z = +4.4..+5.4)
            EnsureHotelWallSegment(r101, "Hotel_Room101_BathWallS", new Vector2(-0.8f, 4.4f), new Vector2(1.0f, 4.4f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r101, "Hotel_Room101_BathWallN", new Vector2(-0.8f, 7.0f), new Vector2(1.0f, 7.0f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r101, "Hotel_Room101_BathWallW", new Vector2(-0.8f, 5.4f), new Vector2(-0.8f, 7.0f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);

            // --- GUEST ROOM 102 (North-West Suite: X = -9.5..-3.6, Z = +1.4..+12.0; houses SpecimenVitrine cleanly) ---
            Transform r102 = EnsureHotelSubgroup(hotelRootTf, "Hotel_GuestRoom_102");
            EnsureHotelDoorwayWallX(r102, "Hotel_Room102_CorridorWall", z: 1.4f, minX: -9.5f, maxX: -3.6f, doorMinX: -7.80f, doorMaxX: -6.40f,
                thickness: wallT, wallMat: mats.WallPlaster, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: mats.RoomPlaqueMats[1], plaqueX: -6.05f, corridorOnSouthSide: true);
            EnsureHotelWallSegment(r102, "Hotel_Room102_WestServiceWall", new Vector2(-9.5f, 1.4f), new Vector2(-9.5f, 12.0f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
            // Built-in unfinished bathroom shell inside Room 102 (open doorway facing East at Z = +4.6..+5.6)
            EnsureHotelWallSegment(r102, "Hotel_Room102_BathWallS", new Vector2(-9.5f, 4.6f), new Vector2(-7.4f, 4.6f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r102, "Hotel_Room102_BathWallN", new Vector2(-9.5f, 7.4f), new Vector2(-7.4f, 7.4f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r102, "Hotel_Room102_BathWallE", new Vector2(-7.4f, 5.6f), new Vector2(-7.4f, 7.4f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);

            // --- GUEST ROOM 103 (South-East Corner Suite: X = +12.6..+20.0, Z = -12.0..-4.4; opens onto SE Lobby Foyer) ---
            Transform r103 = EnsureHotelSubgroup(hotelRootTf, "Hotel_GuestRoom_103");
            EnsureHotelDoorwayWallX(r103, "Hotel_Room103_CorridorWall", z: -4.4f, minX: 12.6f, maxX: 20.0f, doorMinX: 15.20f, doorMaxX: 16.60f,
                thickness: wallT, wallMat: mats.WallPlaster, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: mats.RoomPlaqueMats[2], plaqueX: 16.95f, corridorOnSouthSide: false);
            EnsureHotelWallSegment(r103, "Hotel_Room103_WestPartyWall", new Vector2(12.6f, -12.0f), new Vector2(12.6f, -4.4f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            // Built-in unfinished bathroom/closet partition inside Room 103
            EnsureHotelWallSegment(r103, "Hotel_Room103_BathWallE", new Vector2(14.6f, -7.2f), new Vector2(14.6f, -4.4f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r103, "Hotel_Room103_BathWallS", new Vector2(13.6f, -7.2f), new Vector2(14.6f, -7.2f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);

            // --- GUEST ROOM 104 (South-East Standard Room: X = +7.8..+12.6, Z = -12.0..-4.4; houses ShiftClock0307 cleanly) ---
            Transform r104 = EnsureHotelSubgroup(hotelRootTf, "Hotel_GuestRoom_104");
            EnsureHotelDoorwayWallX(r104, "Hotel_Room104_CorridorWall", z: -4.4f, minX: 7.8f, maxX: 12.6f, doorMinX: 10.45f, doorMaxX: 11.80f,
                thickness: wallT, wallMat: mats.WallPlaster, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: mats.RoomPlaqueMats[3], plaqueX: 12.12f, corridorOnSouthSide: false);
            EnsureHotelWallSegment(r104, "Hotel_Room104_WestPartyWall", new Vector2(7.8f, -12.0f), new Vector2(7.8f, -4.4f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            // Built-in entry foyer nib partition inside Room 104
            EnsureHotelWallSegment(r104, "Hotel_Room104_FoyerNibWall", new Vector2(9.4f, -6.8f), new Vector2(9.4f, -4.4f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);

            // --- GUEST ROOM 105 (South-Center Suite: Entry Foyer X=+1.4..+5.4, Z=-4.4..-1.8 + Main Chamber X=+1.4..+7.8, Z=-12.0..-4.4) ---
            Transform r105 = EnsureHotelSubgroup(hotelRootTf, "Hotel_GuestRoom_105");
            EnsureHotelDoorwayWallX(r105, "Hotel_Room105_CorridorWall", z: -1.8f, minX: 1.4f, maxX: 5.4f, doorMinX: 3.30f, doorMaxX: 4.70f,
                thickness: wallT, wallMat: mats.WallPlaster, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: mats.RoomPlaqueMats[4], plaqueX: 2.92f, corridorOnSouthSide: false);
            EnsureHotelWallSegment(r105, "Hotel_Room105_WestPartyWall", new Vector2(1.4f, -12.0f), new Vector2(1.4f, -1.8f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            // Built-in suite foyer divider & North backwall closure under Front-Office Alcove (Z = -4.4, X = +5.4..+7.8)
            EnsureHotelWallSegment(r105, "Hotel_Room105_NorthAlcoveWall", new Vector2(5.4f, -4.4f), new Vector2(7.8f, -4.4f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r105, "Hotel_Room105_FoyerDivider", new Vector2(1.4f, -4.4f), new Vector2(3.1f, -4.4f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);

            // --- GUEST ROOM 106 (South-West Suite: X = -5.6..+1.4, Z = -12.0..-1.8; doorway at X=-4.25..-2.80 keeps (-3.5,-2.2) clear) ---
            Transform r106 = EnsureHotelSubgroup(hotelRootTf, "Hotel_GuestRoom_106");
            EnsureHotelDoorwayWallX(r106, "Hotel_Room106_CorridorWall", z: -1.8f, minX: -5.6f, maxX: 1.4f, doorMinX: -4.25f, doorMaxX: -2.80f,
                thickness: wallT, wallMat: mats.WallPlaster, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: mats.RoomPlaqueMats[5], plaqueX: -2.42f, corridorOnSouthSide: false);
            EnsureHotelWallSegment(r106, "Hotel_Room106_WestServiceWall", new Vector2(-5.6f, -12.0f), new Vector2(-5.6f, -1.8f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
            // Built-in unfinished bathroom partition inside Room 106 (NE flank, open South at X = -1.4..-0.3)
            EnsureHotelWallSegment(r106, "Hotel_Room106_BathWallW", new Vector2(-1.4f, -5.2f), new Vector2(-1.4f, -1.8f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r106, "Hotel_Room106_BathWallS", new Vector2(-0.3f, -5.2f), new Vector2(1.4f, -5.2f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);

            // Implementation 07.3: Construction-era environmental storytelling, bilingual wayfinding signage,
            // exposed MEP infrastructure, and subtle per-room architectural variations (zero furniture).
            BuildOrUpdateHotelEnvironmentalIdentity(hotelRootTf, mats);
        }

        /// <summary>
        /// Targeted, idempotent Implementation 07.3 environmental identity migration utility.
        /// Opens the existing BackroomsLevel1Scene.unity without altering the 40m x 24m floor plan,
        /// elevator doors/shafts, lighting budget, IP-05 devices, or any existing gameplay/prop anchors,
        /// and builds/updates ONLY the Hotel_Environmental_Identity subgroup under Hotel_GroundFloor_Architecture.
        /// </summary>
        [MenuItem("MyVirtualCommunity/Migrate Remanencia Environmental Identity (In-Place)")]
        public static void MigrateRemanenciaEnvironmentalIdentityAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaEnvironmentalIdentityInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Remanencia Hotel environmental identity migration completed and saved to {ScenePath}.");
        }

        public static void MigrateRemanenciaEnvironmentalIdentityInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Remanencia environmental identity migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            Transform shellRoot = root.transform.Find("Backrooms_Architecture");
            Transform hotelRoot = shellRoot != null ? shellRoot.Find(HotelArchitectureRootName) : null;
            if (hotelRoot == null)
            {
                throw new InvalidOperationException($"Expected '{HotelArchitectureRootName}' under Backrooms_Architecture before running 07.3 environmental migration.");
            }

            RemanenciaVisualMaterials mats = EnsureRemanenciaVisualAssets();
            BuildOrUpdateHotelEnvironmentalIdentity(hotelRoot, mats);
            EnsureRoomPlaqueOrientationsUpright(hotelRoot);
        }

        /// <summary>
        /// Targeted, idempotent Implementation 07.5 horizontal expansion migration utility.
        /// Opens the existing BackroomsLevel1Scene.unity without rebuilding the scene or modifying
        /// Hotel_GroundFloor_Architecture, Hotel_Elevator_Core, Hotel_Environmental_Identity,
        /// lighting budget (18 lights, 0 shadows), gameplay anchors, or save schemas.
        /// Opens Connection A (Main Lobby North Archway) and Connection B (NW Service Hall) cleanly
        /// along Z = +12.0 and constructs/updates Hotel_NorthWing_M1 (32m x 22m = 704 m²).
        /// </summary>
        [MenuItem("MyVirtualCommunity/Migrate Remanencia North Wing M1 (In-Place)")]
        public static void MigrateRemanenciaNorthWingM1AndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaNorthWingM1InOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Remanencia North Wing M1 (32m x 22m) horizontal expansion migration completed and saved to {ScenePath}.");
        }

        public static void MigrateRemanenciaNorthWingM1InOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Remanencia North Wing M1 migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            Transform shellRoot = root.transform.Find("Backrooms_Architecture");
            if (shellRoot == null)
            {
                throw new InvalidOperationException("Backrooms_Architecture not found under BackroomsLevel1_Root.");
            }

            Transform hotelRoot = shellRoot.Find(HotelArchitectureRootName);
            if (hotelRoot == null)
            {
                throw new InvalidOperationException($"Expected '{HotelArchitectureRootName}' under Backrooms_Architecture before running 07.5 North Wing M1 migration.");
            }

            RemanenciaVisualMaterials mats = EnsureRemanenciaVisualAssets();
            BuildOrUpdateNorthWingM1(shellRoot, mats);
        }

        private static void BuildOrUpdateNorthWingM1(Transform shellRoot, RemanenciaVisualMaterials mats)
        {
            const float wallT = 0.22f;
            const float outerT = 0.26f;

            // 1. Shorten retained Wall_Outer_North (and its baseboard) in place to X = -20.065..-12.000
            //    so NW Vault Safe (-16.4, 11.42) and 07.3 plumbing risers (-12.24..-12.04, 11.74) remain solidly backed
            //    while preserving the exact 15 retained Wall_* count under Backrooms_Architecture.
            UpdateRetainedWallSegmentInPlace(
                shellRoot, "Wall_Outer_North",
                new Vector2(-20.0f, 12.0f), new Vector2(-12.065f, 12.0f),
                outerT, mats.WallConcrete, mats.BaseboardConcrete);

            Transform m1Root = EnsureHotelSubgroup(shellRoot, NorthWingM1RootName);

            // =========================================================================
            // 1. CONNECTION A — MAIN LOBBY NORTH ARCHWAY + M1 SHELL SLABS & OUTER PERIMETER
            //    Clear opening: X = +3.80..+7.00 (3.20 m clear width x 2.42 m height)
            // =========================================================================
            Transform connLobby = EnsureHotelSubgroup(m1Root, "NorthWing_Connection_Lobby");

            // Seamless East North-Perimeter Closure behind Reception Alcove & Entrance Vestibule (X = +7.20..+20.065)
            EnsureHotelWallSegment(connLobby, "NorthWing_PerimeterSeal_East",
                new Vector2(7.265f, 12.0f), new Vector2(20.0f, 12.0f), outerT, mats.WallConcrete, mats.BaseboardConcrete);

            // Framed Main Lobby North Archway piers, overhead transom, metal reveal trim & flush threshold
            EnsureHotelBox(connLobby, "NorthWing_ConnA_ArchPierW",
                new Vector3(3.70f, BaseY + ClearHeight * 0.5f, 12.0f), Quaternion.identity,
                new Vector3(0.20f, ClearHeight, 0.34f), mats.ColumnConcrete, keepCollider: true);
            EnsureHotelBox(connLobby, "NorthWing_ConnA_ArchPierE",
                new Vector3(7.10f, BaseY + ClearHeight * 0.5f, 12.0f), Quaternion.identity,
                new Vector3(0.20f, ClearHeight, 0.34f), mats.ColumnConcrete, keepCollider: true);
            EnsureHotelBox(connLobby, "NorthWing_ConnA_ArchTransom",
                new Vector3(5.40f, CeilingY - 0.215f, 12.0f), Quaternion.identity,
                new Vector3(3.60f, 0.43f, 0.32f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(connLobby, "NorthWing_ConnA_TrimW",
                new Vector3(3.82f, BaseY + 1.21f, 12.0f), Quaternion.identity,
                new Vector3(0.045f, 2.42f, 0.36f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(connLobby, "NorthWing_ConnA_TrimE",
                new Vector3(6.98f, BaseY + 1.21f, 12.0f), Quaternion.identity,
                new Vector3(0.045f, 2.42f, 0.36f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(connLobby, "NorthWing_ConnA_TrimTop",
                new Vector3(5.40f, BaseY + 2.41f, 12.0f), Quaternion.identity,
                new Vector3(3.24f, 0.055f, 0.36f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(connLobby, "NorthWing_ConnA_FloorThreshold",
                new Vector3(5.40f, BaseY + 0.004f, 12.0f), Quaternion.identity,
                new Vector3(3.20f, 0.008f, 0.28f), mats.IndustrialMetal, keepCollider: false);

            // Continuous ground-floor slab (X=-16.3..+16.3, Z=+12.2..+34.3; 10cm overlap with Backrooms_Floor Zmax=+12.3, zero gap, zero fall hazard)
            EnsureHotelBox(connLobby, "NorthWing_FloorSlab",
                new Vector3(0.0f, BaseY - 0.151f, 23.25f), Quaternion.identity,
                new Vector3(32.60f, 0.30f, 22.10f), mats.FloorConcrete, keepCollider: true);

            // 4 Perimeter ceiling slabs framing the 10m x 8m central Courtyard Lightwell opening (X=-5..+5, Z=+18..+26)
            EnsureHotelBox(connLobby, "NorthWing_CeilingSlab_South",
                new Vector3(0.0f, CeilingY + 0.102f, 15.10f), Quaternion.identity,
                new Vector3(32.60f, 0.20f, 5.80f), mats.CeilingSoffit, keepCollider: true);
            // When Implementation 07.15 (Hotel_NorthwestServiceStaircase) is installed, preserve the
            // trimmed NorthWing_CeilingSlab_North opening above the NW reserve (X < -9.60) in-place.
            bool hasNorthwestStaircase = shellRoot.Find(NorthwestServiceStaircaseRootName) != null;
            EnsureHotelBox(connLobby, "NorthWing_CeilingSlab_North",
                new Vector3(hasNorthwestStaircase ? NorthwestServiceStaircaseBuilder.TrimmedCeilingNorthCenterX : 0.0f, CeilingY + 0.102f, 30.15f),
                Quaternion.identity,
                new Vector3(hasNorthwestStaircase ? NorthwestServiceStaircaseBuilder.TrimmedCeilingNorthWidthX : 32.60f, 0.20f, 8.30f),
                mats.CeilingSoffit, keepCollider: true);
            EnsureHotelBox(connLobby, "NorthWing_CeilingSlab_West",
                new Vector3(-10.65f, CeilingY + 0.102f, 22.0f), Quaternion.identity,
                new Vector3(11.30f, 0.20f, 8.00f), mats.CeilingSoffit, keepCollider: true);
            EnsureHotelBox(connLobby, "NorthWing_CeilingSlab_East",
                new Vector3(10.65f, CeilingY + 0.102f, 22.0f), Quaternion.identity,
                new Vector3(11.30f, 0.20f, 8.00f), mats.CeilingSoffit, keepCollider: true);

            // Outer M1 Perimeter Enclosure (X=-16..+16, Z=+12..+34 -> exact 32m x 22m = 704 m² envelope)
            // When Implementation 07.11 (Hotel_Room111B_Anomaly) is installed, preserve the concealed East opening at Z = +26.80..+28.40
            // while keeping Z = +12.0..+26.80 (including Z = +20.0) solidly sealed on the retained NorthWing_OuterWall_East GameObject.
            float eastOuterWallEndZ = shellRoot.Find(HotelRoom111BRootName) != null ? 26.735f : 34.0f;
            EnsureHotelWallSegment(connLobby, "NorthWing_OuterWall_North",
                new Vector2(-16.0f, 34.0f), new Vector2(16.0f, 34.0f), outerT, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(connLobby, "NorthWing_OuterWall_East",
                new Vector2(16.0f, 12.0f), new Vector2(16.0f, eastOuterWallEndZ), outerT, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(connLobby, "NorthWing_OuterWall_West",
                new Vector2(-16.0f, 12.0f), new Vector2(-16.0f, 34.0f), outerT, mats.WallConcrete, mats.BaseboardConcrete);

            // =========================================================================
            // 2. CONNECTION B — NORTHWEST SERVICE HALL + MID NORTH-PERIMETER SEAL
            //    Clear opening: X = -12.00..-9.58 (2.42 m masonry / 2.34 m trim clear width)
            // =========================================================================
            Transform connService = EnsureHotelSubgroup(m1Root, "NorthWing_Connection_Service");

            // Seamless Mid North-Perimeter Closure behind Rooms 102, 101 & Luggage Alcove (X = -9.58..+3.60)
            EnsureHotelWallSegment(connService, "NorthWing_PerimeterSeal_Mid",
                new Vector2(-9.515f, 12.0f), new Vector2(3.535f, 12.0f), outerT, mats.WallConcrete, mats.BaseboardConcrete);

            EnsureHotelBox(connService, "NorthWing_ConnB_Transom",
                new Vector3(-10.79f, BaseY + 2.28f + 0.285f, 12.0f), Quaternion.identity,
                new Vector3(2.46f, 0.57f, 0.30f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(connService, "NorthWing_ConnB_TrimW",
                new Vector3(-11.98f, BaseY + 1.14f, 12.0f), Quaternion.identity,
                new Vector3(0.04f, 2.28f, 0.34f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(connService, "NorthWing_ConnB_TrimE",
                new Vector3(-9.60f, BaseY + 1.14f, 12.0f), Quaternion.identity,
                new Vector3(0.04f, 2.28f, 0.34f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(connService, "NorthWing_ConnB_TrimTop",
                new Vector3(-10.79f, BaseY + 2.28f, 12.0f), Quaternion.identity,
                new Vector3(2.44f, 0.055f, 0.34f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(connService, "NorthWing_ConnB_FloorThreshold",
                new Vector3(-10.79f, BaseY + 0.004f, 12.0f), Quaternion.identity,
                new Vector3(2.40f, 0.008f, 0.28f), mats.IndustrialMetal, keepCollider: false);

            // =========================================================================
            // 3. CENTRAL COURTYARD / UNFINISHED ATRIUM (10m x 8m: X=-5..+5, Z=+18..+26)
            //    Safe ground-floor courtyard framed by colonnade piers, waist parapets,
            //    4 wide cardinal portals (2.8m-3.2m), central plinth & sealed skylight shaft.
            // =========================================================================
            Transform courtyard = EnsureHotelSubgroup(m1Root, "NorthWing_Courtyard");

            // 4 corner structural colonnade piers (full floor-to-ceiling concrete)
            Vector2[] courtCorners =
            {
                new Vector2(-4.85f, 18.15f),
                new Vector2( 4.85f, 18.15f),
                new Vector2(-4.85f, 25.85f),
                new Vector2( 4.85f, 25.85f)
            };
            for (int c = 0; c < courtCorners.Length; c++)
            {
                EnsureHotelBox(courtyard, $"NorthWing_Courtyard_CornerPier_{c}",
                    new Vector3(courtCorners[c].x, BaseY + ClearHeight * 0.5f, courtCorners[c].y), Quaternion.identity,
                    new Vector3(0.54f, ClearHeight, 0.54f), mats.ColumnConcrete, keepCollider: true);
            }

            // Low unfinished concrete parapet curbs (1.02m tall) framing 4 wide cardinal portals
            // South & North portals: X = -1.60..+1.60 (3.20m clear)
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_ParapetSW", new Vector3(-3.12f, BaseY + 0.51f, 18.15f), Quaternion.identity, new Vector3(2.92f, 1.02f, 0.24f), mats.WallConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_ParapetSE", new Vector3( 3.12f, BaseY + 0.51f, 18.15f), Quaternion.identity, new Vector3(2.92f, 1.02f, 0.24f), mats.WallConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_ParapetNW", new Vector3(-3.12f, BaseY + 0.51f, 25.85f), Quaternion.identity, new Vector3(2.92f, 1.02f, 0.24f), mats.WallConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_ParapetNE", new Vector3( 3.12f, BaseY + 0.51f, 25.85f), Quaternion.identity, new Vector3(2.92f, 1.02f, 0.24f), mats.WallConcrete, keepCollider: true);
            // West & East portals: Z = +20.60..+23.40 (2.80m clear)
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_ParapetWS", new Vector3(-4.85f, BaseY + 0.51f, 19.48f), Quaternion.identity, new Vector3(0.24f, 1.02f, 2.16f), mats.WallConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_ParapetWN", new Vector3(-4.85f, BaseY + 0.51f, 24.52f), Quaternion.identity, new Vector3(0.24f, 1.02f, 2.16f), mats.WallConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_ParapetES", new Vector3( 4.85f, BaseY + 0.51f, 19.48f), Quaternion.identity, new Vector3(0.24f, 1.02f, 2.16f), mats.WallConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_ParapetEN", new Vector3( 4.85f, BaseY + 0.51f, 24.52f), Quaternion.identity, new Vector3(0.24f, 1.02f, 2.16f), mats.WallConcrete, keepCollider: true);

            // Courtyard interior architectural centerpiece: stepped concrete planter plinth + drain + 2 offset sightline columns
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_CenterPlinthBase",
                new Vector3(0.0f, BaseY + 0.21f, 22.0f), Quaternion.identity,
                new Vector3(2.20f, 0.42f, 1.40f), mats.ColumnConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_CenterPlinthTrim",
                new Vector3(0.0f, BaseY + 0.43f, 22.0f), Quaternion.identity,
                new Vector3(2.30f, 0.05f, 1.50f), mats.AgedCeramicPatch, keepCollider: false);
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_CenterDrainGrate",
                new Vector3(0.0f, BaseY + 0.46f, 22.0f), Quaternion.identity,
                new Vector3(0.36f, 0.015f, 0.36f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_SightlinePierSW",
                new Vector3(-2.70f, BaseY + ClearHeight * 0.5f, 20.30f), Quaternion.identity,
                new Vector3(0.42f, ClearHeight, 0.42f), mats.ColumnConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Courtyard_SightlinePierNE",
                new Vector3( 2.70f, BaseY + ClearHeight * 0.5f, 23.70f), Quaternion.identity,
                new Vector3(0.42f, ClearHeight, 0.42f), mats.ColumnConcrete, keepCollider: true);

            // Raised coffered concrete skylight lightwell shaft (Y = CeilingY..-44.80m, solidly sealed on top)
            const float wellHeight = 2.35f;
            float wellMidY = CeilingY + wellHeight * 0.5f;
            float wellTopY = CeilingY + wellHeight; // -44.80m
            EnsureHotelBox(courtyard, "NorthWing_Lightwell_WallS", new Vector3( 0.0f, wellMidY, 17.92f), Quaternion.identity, new Vector3(10.32f, wellHeight, 0.20f), mats.WallConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Lightwell_WallN", new Vector3( 0.0f, wellMidY, 26.08f), Quaternion.identity, new Vector3(10.32f, wellHeight, 0.20f), mats.WallConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Lightwell_WallW", new Vector3(-5.08f, wellMidY, 22.00f), Quaternion.identity, new Vector3(0.20f, wellHeight, 8.32f), mats.WallConcrete, keepCollider: true);
            EnsureHotelBox(courtyard, "NorthWing_Lightwell_WallE", new Vector3( 5.08f, wellMidY, 22.00f), Quaternion.identity, new Vector3(0.20f, wellHeight, 8.32f), mats.WallConcrete, keepCollider: true);

            // Structural skylight cross-beams & galvanized purlins
            float[] wellBeamXs = { -2.4f, 0.0f, 2.4f };
            for (int b = 0; b < wellBeamXs.Length; b++)
            {
                EnsureHotelBox(courtyard, $"NorthWing_Lightwell_ConcreteBeam_{b}",
                    new Vector3(wellBeamXs[b], wellTopY - 0.36f, 22.0f), Quaternion.identity,
                    new Vector3(0.30f, 0.48f, 8.10f), mats.ColumnConcrete, keepCollider: false);
            }
            EnsureHotelBox(courtyard, "NorthWing_Lightwell_SteelPurlinS",
                new Vector3(0.0f, wellTopY - 0.14f, 20.6f), Quaternion.identity,
                new Vector3(10.10f, 0.14f, 0.14f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(courtyard, "NorthWing_Lightwell_SteelPurlinN",
                new Vector3(0.0f, wellTopY - 0.14f, 23.4f), Quaternion.identity,
                new Vector3(10.10f, 0.14f, 0.14f), mats.IndustrialMetal, keepCollider: false);

            // Luminous overcast translucent diffuser skylight cap (solid collider seals top cleanly)
            EnsureHotelBox(courtyard, "NorthWing_Lightwell_SkylightCap",
                new Vector3(0.0f, wellTopY + 0.08f, 22.0f), Quaternion.identity,
                new Vector3(10.60f, 0.16f, 8.60f), mats.LightwellDiffuser, keepCollider: true);

            // =========================================================================
            // 4. EAST ARCADE, SOUTH COURTYARD PROMENADE & NORTH CORRIDOR STRUCTURE
            //    South Promenade: Z = +15.0..+18.0 (3.0m wide) + recessed South alcoves (Z = +12..+15)
            //    East Arcade: X = +5.0..+8.2 (3.2m wide), North Corridor: Z = +26.0..+28.8 (2.8m wide)
            // =========================================================================
            Transform eastArcade = EnsureHotelSubgroup(m1Root, "NorthWing_EastArcade");

            // South Promenade sightline-break architectural alcoves (Z = +12.0..+15.0, open North into Z = 15..18)
            EnsureHotelWallSegment(eastArcade, "NorthWing_SouthPromenade_AlcovePierW",
                new Vector2(-4.2f, 12.0f), new Vector2(-4.2f, 15.0f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(eastArcade, "NorthWing_SouthPromenade_AlcovePierMid",
                new Vector2(-1.0f, 12.0f), new Vector2(-1.0f, 15.0f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            EnsureHotelWallSegment(eastArcade, "NorthWing_SouthPromenade_LobbyNibPier",
                new Vector2(3.6f, 12.0f), new Vector2(3.6f, 14.6f), 0.28f, mats.ColumnConcrete, mats.BaseboardConcrete);

            // Overhead soffit beams along South Promenade, East Arcade & North Guest Corridor
            float[] southBeamXs = { -4.2f, -1.0f, 3.6f };
            for (int b = 0; b < southBeamXs.Length; b++)
            {
                EnsureHotelBox(eastArcade, $"NorthWing_SouthPromenade_Beam_{b}",
                    new Vector3(southBeamXs[b], CeilingY - 0.16f, 16.5f), Quaternion.identity,
                    new Vector3(0.28f, 0.32f, 3.20f), mats.ColumnConcrete, keepCollider: false);
            }
            float[] eastBeamZs = { 15.0f, 18.0f, 22.0f, 26.0f };
            for (int b = 0; b < eastBeamZs.Length; b++)
            {
                EnsureHotelBox(eastArcade, $"NorthWing_EastArcade_Beam_{b}",
                    new Vector3(6.60f, CeilingY - 0.16f, eastBeamZs[b]), Quaternion.identity,
                    new Vector3(3.20f, 0.32f, 0.28f), mats.ColumnConcrete, keepCollider: false);
            }
            float[] northCorrBeamXs = { 8.2f, 3.2f, -3.6f, -8.6f };
            for (int b = 0; b < northCorrBeamXs.Length; b++)
            {
                EnsureHotelBox(eastArcade, $"NorthWing_NorthCorridor_Beam_{b}",
                    new Vector3(northCorrBeamXs[b], CeilingY - 0.16f, 27.4f), Quaternion.identity,
                    new Vector3(0.28f, 0.32f, 2.80f), mats.ColumnConcrete, keepCollider: false);
            }
            // Deliberate architectural overlook return at NE corridor end (X = +13.6..+16.0, Z = +26.0..+28.8)
            EnsureHotelWallSegment(eastArcade, "NorthWing_NorthCorridor_EastOverlookNib",
                new Vector2(13.6f, 26.0f), new Vector2(13.6f, 27.0f), 0.24f, mats.ColumnConcrete, mats.BaseboardConcrete);

            // =========================================================================
            // 5. WEST ARCADE & SERVICE-TO-PUBLIC BULKHEAD SEPARATION (X = -8.6..-5.0)
            //    Dual 2.6m framed bulkheads at X = -8.6 (Z = 15.2..17.8 & Z = 26.1..28.7)
            // =========================================================================
            Transform westArcade = EnsureHotelSubgroup(m1Root, "NorthWing_WestArcade");

            EnsureHotelWallSegment(westArcade, "NorthWing_WestArcade_ServiceDivider_SouthStub",
                new Vector2(-8.6f, 12.0f), new Vector2(-8.6f, 15.2f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(westArcade, "NorthWing_WestArcade_ServiceDivider_Mid",
                new Vector2(-8.6f, 17.8f), new Vector2(-8.6f, 26.1f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
            // Recessed architectural pilaster pair breaking flatness along the West Arcade wall
            EnsureHotelBox(westArcade, "NorthWing_WestArcade_PilasterS",
                new Vector3(-8.40f, BaseY + ClearHeight * 0.5f, 20.2f), Quaternion.identity,
                new Vector3(0.24f, ClearHeight, 0.34f), mats.ColumnConcrete, keepCollider: true);
            EnsureHotelBox(westArcade, "NorthWing_WestArcade_PilasterN",
                new Vector3(-8.40f, BaseY + ClearHeight * 0.5f, 23.8f), Quaternion.identity,
                new Vector3(0.24f, ClearHeight, 0.34f), mats.ColumnConcrete, keepCollider: true);

            // South Service Bulkhead Frame (X = -8.6, Z = +15.2..+17.8 -> 2.60m clear width)
            EnsureHotelBox(westArcade, "NorthWing_ServiceBulkheadS_Transom",
                new Vector3(-8.6f, CeilingY - 0.28f, 16.5f), Quaternion.identity,
                new Vector3(0.28f, 0.56f, 2.64f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(westArcade, "NorthWing_ServiceBulkheadS_JambS",
                new Vector3(-8.6f, BaseY + 1.15f, 15.24f), Quaternion.identity,
                new Vector3(0.30f, 2.30f, 0.055f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(westArcade, "NorthWing_ServiceBulkheadS_JambN",
                new Vector3(-8.6f, BaseY + 1.15f, 17.76f), Quaternion.identity,
                new Vector3(0.30f, 2.30f, 0.055f), mats.IndustrialMetal, keepCollider: false);

            // North Service Bulkhead Frame (X = -8.6, Z = +26.1..+28.7 -> 2.60m clear width)
            EnsureHotelBox(westArcade, "NorthWing_ServiceBulkheadN_Transom",
                new Vector3(-8.6f, CeilingY - 0.28f, 27.4f), Quaternion.identity,
                new Vector3(0.28f, 0.56f, 2.64f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(westArcade, "NorthWing_ServiceBulkheadN_JambS",
                new Vector3(-8.6f, BaseY + 1.15f, 26.14f), Quaternion.identity,
                new Vector3(0.30f, 2.30f, 0.055f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(westArcade, "NorthWing_ServiceBulkheadN_JambN",
                new Vector3(-8.6f, BaseY + 1.15f, 28.66f), Quaternion.identity,
                new Vector3(0.30f, 2.30f, 0.055f), mats.IndustrialMetal, keepCollider: false);

            float[] westBeamZs = { 18.0f, 22.0f, 26.0f };
            for (int b = 0; b < westBeamZs.Length; b++)
            {
                EnsureHotelBox(westArcade, $"NorthWing_WestArcade_Beam_{b}",
                    new Vector3(-6.80f, CeilingY - 0.16f, westBeamZs[b]), Quaternion.identity,
                    new Vector3(3.60f, 0.32f, 0.28f), mats.ColumnConcrete, keepCollider: false);
            }

            // =========================================================================
            // 6. FOUR ADDITIONAL EMPTY GUEST-ROOM SHELLS (ROOMS 107-110, ZERO FURNITURE!)
            //    Row Z = +28.8..+34.0 (5.2m deep) along North Guest Corridor (Z = +26.0..+28.8)
            //    Modest per-room variations + interconnecting suite opening (Room 109 <-> 110)
            // =========================================================================
            Transform guestRooms = EnsureHotelSubgroup(m1Root, "NorthWing_GuestRooms_107_110");

            // --- GUEST ROOM 107 (NE Corner Suite: X = +9.6..+16.0, Z = +28.8..+34.0) ---
            Transform r107 = EnsureHotelSubgroup(guestRooms, "Hotel_GuestRoom_107");
            EnsureHotelDoorwayWallX(r107, "Hotel_Room107_CorridorWall", z: 28.8f, minX: 9.6f, maxX: 16.0f, doorMinX: 10.6f, doorMaxX: 12.0f,
                thickness: wallT, wallMat: mats.WallPlaster, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: mats.RoomPlaqueMats[6], plaqueX: 12.35f, corridorOnSouthSide: true);
            EnsureHotelWallSegment(r107, "Hotel_Room107_WestPartyWall", new Vector2(9.6f, 28.8f), new Vector2(9.6f, 34.0f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            // Unfinished East bathroom shell (opening facing West at Z = 29.6..30.7)
            EnsureHotelWallSegment(r107, "Hotel_Room107_BathWallN", new Vector2(13.6f, 31.6f), new Vector2(16.0f, 31.6f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r107, "Hotel_Room107_BathWallW", new Vector2(13.6f, 30.7f), new Vector2(13.6f, 31.6f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r107, "Hotel_Room107_BathWallWS", new Vector2(13.6f, 28.8f), new Vector2(13.6f, 29.6f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);

            // --- GUEST ROOM 108 (North-East-Center Room: X = +3.2..+9.6, Z = +28.8..+34.0) ---
            Transform r108 = EnsureHotelSubgroup(guestRooms, "Hotel_GuestRoom_108");
            EnsureHotelDoorwayWallX(r108, "Hotel_Room108_CorridorWall", z: 28.8f, minX: 3.2f, maxX: 9.6f, doorMinX: 6.8f, doorMaxX: 8.2f,
                thickness: wallT, wallMat: mats.WallPlaster, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: mats.RoomPlaqueMats[7], plaqueX: 6.45f, corridorOnSouthSide: true);
            EnsureHotelWallSegment(r108, "Hotel_Room108_WestPartyWall", new Vector2(3.2f, 28.8f), new Vector2(3.2f, 34.0f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            // West bathroom bay + entry foyer sightline nib
            EnsureHotelWallSegment(r108, "Hotel_Room108_BathWallN", new Vector2(3.2f, 31.6f), new Vector2(5.4f, 31.6f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r108, "Hotel_Room108_BathWallE", new Vector2(5.4f, 28.8f), new Vector2(5.4f, 29.8f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r108, "Hotel_Room108_BathWallEN", new Vector2(5.4f, 30.9f), new Vector2(5.4f, 31.6f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r108, "Hotel_Room108_FoyerNib", new Vector2(6.15f, 28.8f), new Vector2(6.15f, 30.4f), 0.16f, mats.WallPlaster, mats.BaseboardConcrete);

            // --- GUEST ROOM 109 (North-West-Center Interconnecting Suite: X = -3.6..+3.2, Z = +28.8..+34.0) ---
            Transform r109 = EnsureHotelSubgroup(guestRooms, "Hotel_GuestRoom_109");
            EnsureHotelDoorwayWallX(r109, "Hotel_Room109_CorridorWall", z: 28.8f, minX: -3.6f, maxX: 3.2f, doorMinX: -2.6f, doorMaxX: -1.2f,
                thickness: wallT, wallMat: mats.WallPlaster, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: mats.RoomPlaqueMats[8], plaqueX: -0.85f, corridorOnSouthSide: true);
            // Interconnecting framed doorway to Room 110 (X = -3.6, Z = 30.0..31.3 -> 1.30m wide escape connector)
            EnsureHotelDoorwayWallZ(r109, "Hotel_Room109_InterconnectWallW", x: -3.6f, minZ: 28.8f, maxZ: 34.0f, doorMinZ: 30.0f, doorMaxZ: 31.3f,
                thickness: wallT, wallMat: mats.WallConcrete, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal);
            // NE wet-wall partition inside Room 109 (opening facing West at Z = 31.8..33.0)
            EnsureHotelWallSegment(r109, "Hotel_Room109_BathWallS", new Vector2(0.8f, 31.6f), new Vector2(3.2f, 31.6f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r109, "Hotel_Room109_BathWallWN", new Vector2(0.8f, 33.0f), new Vector2(0.8f, 34.0f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);

            // --- GUEST ROOM 110 (North-West Raw Construction Suite: X = -9.6..-3.6, Z = +28.8..+34.0) ---
            Transform r110 = EnsureHotelSubgroup(guestRooms, "Hotel_GuestRoom_110");
            EnsureHotelDoorwayWallX(r110, "Hotel_Room110_CorridorWall", z: 28.8f, minX: -9.6f, maxX: -3.6f, doorMinX: -6.8f, doorMaxX: -5.4f,
                thickness: wallT, wallMat: mats.WallConcrete, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: mats.RoomPlaqueMats[9], plaqueX: -5.05f, corridorOnSouthSide: true);
            EnsureHotelWallSegment(r110, "Hotel_Room110_WestServiceWall", new Vector2(-9.6f, 28.8f), new Vector2(-9.6f, 34.0f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
            // NW corner plumbing chase partition (opening facing South at X = -9.1..-8.0)
            EnsureHotelWallSegment(r110, "Hotel_Room110_ChaseWallE", new Vector2(-7.8f, 31.6f), new Vector2(-7.8f, 34.0f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(r110, "Hotel_Room110_ChaseWallSW", new Vector2(-9.6f, 31.6f), new Vector2(-9.1f, 31.6f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);

            // =========================================================================
            // 7. UNFINISHED BANQUET / DINING HALL SHELL (X = +8.2..+16.0, Z = +12.0..+26.0)
            //    7.8m x 14.0m (109.2 m²) open public hall with wide concrete transfer beams,
            //    dual arcade portals (Z=15.4..18.2 & 22.4..25.0), North corridor door, SE nib,
            //    and Sealed Future East Expansion Anchor — ZERO furniture!
            // =========================================================================
            Transform banquet = EnsureHotelSubgroup(m1Root, "NorthWing_BanquetHall");

            // West dividing wall separating Banquet Hall from East Arcade (2 wide framed portals)
            EnsureHotelWallSegment(banquet, "NorthWing_Banquet_WestWallS", new Vector2(8.2f, 12.0f), new Vector2(8.2f, 15.4f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            EnsureHotelWallSegment(banquet, "NorthWing_Banquet_WestWallMid", new Vector2(8.2f, 18.2f), new Vector2(8.2f, 22.4f), wallT, mats.WallPlaster, mats.BaseboardConcrete);
            EnsureHotelWallSegment(banquet, "NorthWing_Banquet_WestWallN", new Vector2(8.2f, 25.0f), new Vector2(8.2f, 26.0f), wallT, mats.WallPlaster, mats.BaseboardConcrete);

            // South Banquet Portal Frame (X = +8.2, Z = 15.4..18.2 -> 2.80m wide)
            EnsureHotelBox(banquet, "NorthWing_Banquet_PortalS_Transom", new Vector3(8.2f, CeilingY - 0.225f, 16.8f), Quaternion.identity, new Vector3(0.26f, 0.45f, 2.86f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(banquet, "NorthWing_Banquet_PortalS_JambS", new Vector3(8.2f, BaseY + 1.20f, 15.44f), Quaternion.identity, new Vector3(0.28f, 2.40f, 0.055f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(banquet, "NorthWing_Banquet_PortalS_JambN", new Vector3(8.2f, BaseY + 1.20f, 18.16f), Quaternion.identity, new Vector3(0.28f, 2.40f, 0.055f), mats.IndustrialMetal, keepCollider: false);

            // North Banquet Portal Frame (X = +8.2, Z = 22.4..25.0 -> 2.60m wide)
            EnsureHotelBox(banquet, "NorthWing_Banquet_PortalN_Transom", new Vector3(8.2f, CeilingY - 0.225f, 23.7f), Quaternion.identity, new Vector3(0.26f, 0.45f, 2.66f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(banquet, "NorthWing_Banquet_PortalN_JambS", new Vector3(8.2f, BaseY + 1.20f, 22.44f), Quaternion.identity, new Vector3(0.28f, 2.40f, 0.055f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(banquet, "NorthWing_Banquet_PortalN_JambN", new Vector3(8.2f, BaseY + 1.20f, 24.96f), Quaternion.identity, new Vector3(0.28f, 2.40f, 0.055f), mats.IndustrialMetal, keepCollider: false);

            // North dividing wall separating Banquet Hall from North Guest Corridor (with 2.4m connector door X = +10.4..+12.8)
            EnsureHotelDoorwayWallX(banquet, "NorthWing_Banquet_NorthWall", z: 26.0f, minX: 8.2f, maxX: 16.0f, doorMinX: 10.4f, doorMaxX: 12.8f,
                thickness: wallT, wallMat: mats.WallPlaster, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: null, plaqueX: 0f, corridorOnSouthSide: false);

            // Wider structural spans: 3 deep concrete ceiling transfer beams & engaged East wall pilasters
            float[] banquetBeamZs = { 15.6f, 19.0f, 22.4f };
            for (int b = 0; b < banquetBeamZs.Length; b++)
            {
                EnsureHotelBox(banquet, $"NorthWing_Banquet_TransferBeam_{b}",
                    new Vector3(12.10f, CeilingY - 0.22f, banquetBeamZs[b]), Quaternion.identity,
                    new Vector3(7.60f, 0.44f, 0.34f), mats.ColumnConcrete, keepCollider: false);
                EnsureHotelBox(banquet, $"NorthWing_Banquet_EastPilaster_{b}",
                    new Vector3(15.74f, BaseY + ClearHeight * 0.5f, banquetBeamZs[b]), Quaternion.identity,
                    new Vector3(0.28f, ClearHeight, 0.38f), mats.ColumnConcrete, keepCollider: true);
            }

            // SE Service-Pass Architectural Nib Wall (pure unfinished partition, zero furniture)
            EnsureHotelWallSegment(banquet, "NorthWing_Banquet_ServicePassNib",
                new Vector2(12.4f, 12.0f), new Vector2(12.4f, 14.4f), 0.18f, mats.WallConcrete, mats.BaseboardConcrete);

            // Sealed Future East Expansion Anchor Frame (pure recessed concrete relief on solid East perimeter, zero fake door)
            EnsureHotelBox(banquet, "NorthWing_FutureAnchor_EastFrameL", new Vector3(15.84f, BaseY + 1.25f, 17.5f), Quaternion.identity, new Vector3(0.08f, 2.50f, 0.18f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(banquet, "NorthWing_FutureAnchor_EastFrameR", new Vector3(15.84f, BaseY + 1.25f, 20.5f), Quaternion.identity, new Vector3(0.08f, 2.50f, 0.18f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(banquet, "NorthWing_FutureAnchor_EastFrameTop", new Vector3(15.84f, BaseY + 2.46f, 19.0f), Quaternion.identity, new Vector3(0.08f, 0.18f, 3.18f), mats.ColumnConcrete, keepCollider: false);

            // =========================================================================
            // 8. HOUSEKEEPING / SERVICE CORE (X = -16.0..-8.6, Z = +12.0..+34.0)
            //    Maintenance Access Corridor (X = -12.0..-8.6) fed by Connection B,
            //    3 back-of-house room shells (Storage, Utility, Linen — Utility <-> Linen dual-door!),
            //    NW Future Stairwell Reserve Landing (X = -16.0..-9.6, Z = +28.8..+34.0),
            //    and Sealed Future North & West Expansion Anchors.
            // =========================================================================
            Transform housekeeping = EnsureHotelSubgroup(m1Root, "NorthWing_HousekeepingCore");

            // West corridor wall along X = -12.0 dividing Maintenance Corridor from the 3 back-of-house shells
            EnsureHotelDoorwayWallZ(housekeeping, "NorthWing_Housekeeping_StorageWallE", x: -12.0f, minZ: 12.0f, maxZ: 18.0f, doorMinZ: 14.2f, doorMaxZ: 15.6f,
                thickness: wallT, wallMat: mats.WallConcrete, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal);
            EnsureHotelDoorwayWallZ(housekeeping, "NorthWing_Housekeeping_UtilityWallE", x: -12.0f, minZ: 18.0f, maxZ: 23.4f, doorMinZ: 19.8f, doorMaxZ: 21.2f,
                thickness: wallT, wallMat: mats.WallConcrete, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal);
            EnsureHotelDoorwayWallZ(housekeeping, "NorthWing_Housekeeping_LinenWallE", x: -12.0f, minZ: 23.4f, maxZ: 28.8f, doorMinZ: 25.4f, doorMaxZ: 26.8f,
                thickness: wallT, wallMat: mats.WallConcrete, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal);

            // Transverse partitions separating Storage (12..18), Utility (18..23.4), Linen (23.4..28.8) & NW Landing (28.8..34)
            EnsureHotelWallSegment(housekeeping, "NorthWing_Housekeeping_DividerSouth",
                new Vector2(-16.0f, 18.0f), new Vector2(-12.0f, 18.0f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
            // Internal dual-door bypass between Utility & Linen rooms (Z = 23.4, X = -14.8..-13.4)
            EnsureHotelDoorwayWallX(housekeeping, "NorthWing_Housekeeping_UtilityLinenPass", z: 23.4f, minX: -16.0f, maxX: -12.0f, doorMinX: -14.8f, doorMaxX: -13.4f,
                thickness: wallT, wallMat: mats.WallConcrete, baseMat: mats.BaseboardConcrete, trimMat: mats.IndustrialMetal,
                plaqueMat: null, plaqueX: 0f, corridorOnSouthSide: false);
            EnsureHotelWallSegment(housekeeping, "NorthWing_Housekeeping_LinenNorthWall",
                new Vector2(-16.0f, 28.8f), new Vector2(-12.0f, 28.8f), wallT, mats.WallConcrete, mats.BaseboardConcrete);

            // Framed 2.4m portal opening straight North from Maintenance Corridor into NW Future Stairwell Landing (X = -12.0..-9.6, Z = 28.8)
            EnsureHotelBox(housekeeping, "NorthWing_NWLanding_PortalTransom",
                new Vector3(-10.8f, CeilingY - 0.28f, 28.8f), Quaternion.identity,
                new Vector3(2.44f, 0.56f, 0.28f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(housekeeping, "NorthWing_NWLanding_PortalTrimW",
                new Vector3(-11.96f, BaseY + 1.15f, 28.8f), Quaternion.identity,
                new Vector3(0.055f, 2.30f, 0.30f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(housekeeping, "NorthWing_NWLanding_PortalTrimE",
                new Vector3(-9.64f, BaseY + 1.15f, 28.8f), Quaternion.identity,
                new Vector3(0.055f, 2.30f, 0.30f), mats.IndustrialMetal, keepCollider: false);

            // Sealed Future North Expansion Anchor (Z = +34.0 inside NW Landing, X = -14.2..-11.4)
            EnsureHotelBox(housekeeping, "NorthWing_FutureAnchor_NorthFrameW", new Vector3(-14.2f, BaseY + 1.25f, 33.84f), Quaternion.identity, new Vector3(0.18f, 2.50f, 0.08f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(housekeeping, "NorthWing_FutureAnchor_NorthFrameE", new Vector3(-11.4f, BaseY + 1.25f, 33.84f), Quaternion.identity, new Vector3(0.18f, 2.50f, 0.08f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(housekeeping, "NorthWing_FutureAnchor_NorthFrameTop", new Vector3(-12.8f, BaseY + 2.46f, 33.84f), Quaternion.identity, new Vector3(2.98f, 0.18f, 0.08f), mats.ColumnConcrete, keepCollider: false);

            // Sealed Future West Expansion Anchor (X = -16.0 inside Utility Room, Z = +19.4..+22.0)
            EnsureHotelBox(housekeeping, "NorthWing_FutureAnchor_WestFrameS", new Vector3(-15.84f, BaseY + 1.25f, 19.4f), Quaternion.identity, new Vector3(0.08f, 2.50f, 0.18f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(housekeeping, "NorthWing_FutureAnchor_WestFrameN", new Vector3(-15.84f, BaseY + 1.25f, 22.0f), Quaternion.identity, new Vector3(0.08f, 2.50f, 0.18f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(housekeeping, "NorthWing_FutureAnchor_WestFrameTop", new Vector3(-15.84f, BaseY + 2.46f, 20.7f), Quaternion.identity, new Vector3(0.08f, 0.18f, 2.78f), mats.ColumnConcrete, keepCollider: false);

            // =========================================================================
            // 9. SELECTIVE CONSTRUCTION DETAILS (NON-COLLIDING, ZERO NEW POINT LIGHTS!)
            //    Emissive-only industrial ceiling fixtures matching hotel style, exposed
            //    conduit trays, plumbing rough-ins, room finishes & expansion joints.
            // =========================================================================
            Transform details = EnsureHotelSubgroup(m1Root, "NorthWing_ConstructionDetails");

            // 10 emissive-only industrial ceiling fixtures (ZERO Light components -> preserves exact 18-light VRAM budget!)
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_SouthPromE",   new Vector3(  2.0f, CeilingY - 0.07f, 16.5f), Quaternion.identity,                lit: true,  warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_SouthPromW",   new Vector3( -5.4f, CeilingY - 0.07f, 16.5f), Quaternion.identity,                lit: true,  warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_EastArcadeS",  new Vector3(  6.6f, CeilingY - 0.07f, 19.8f), Quaternion.Euler(0f, 90f, 0f),      lit: true,  warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_EastArcadeN",  new Vector3(  6.6f, CeilingY - 0.07f, 24.2f), Quaternion.Euler(0f, 90f, 0f),      lit: false, warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_WestArcadeS",  new Vector3( -6.8f, CeilingY - 0.07f, 19.8f), Quaternion.Euler(0f, 90f, 0f),      lit: true,  warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_WestArcadeN",  new Vector3( -6.8f, CeilingY - 0.07f, 24.2f), Quaternion.Euler(0f, 90f, 0f),      lit: true,  warm: true,  mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_NorthCorrE",   new Vector3(  6.4f, CeilingY - 0.07f, 27.4f), Quaternion.identity,                lit: true,  warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_NorthCorrW",   new Vector3( -2.4f, CeilingY - 0.07f, 27.4f), Quaternion.identity,                lit: true,  warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_BanquetCenter",new Vector3( 12.1f, CeilingY - 0.07f, 20.6f), Quaternion.Euler(0f, 90f, 0f),      lit: true,  warm: true,  mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_ServiceCorr",  new Vector3(-10.3f, CeilingY - 0.07f, 21.0f), Quaternion.Euler(0f, 90f, 0f),      lit: true,  warm: true,  mats);

            // Overhead galvanized cable tray running along Maintenance Access Corridor & North Guest Corridor
            EnsureHotelBox(details, "NorthWing_Infra_ServiceCableTray",
                new Vector3(-9.15f, CeilingY - 0.14f, 20.4f), Quaternion.identity,
                new Vector3(0.24f, 0.04f, 16.4f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(details, "NorthWing_Infra_NorthCorrConduit",
                new Vector3(2.8f, CeilingY - 0.12f, 28.56f), Quaternion.identity,
                new Vector3(22.0f, 0.04f, 0.04f), mats.IndustrialMetal, keepCollider: false);

            // Selective plumbing rough-ins & electrical panels (true cylindrical pipes, clamps, flanges & detailed breaker box)
            Mesh pipeCylMesh = EnsureEcologyMeshAsset(PipeCylinderMeshPath, BuildProceduralPipeCylinderMesh);

            // Detailed Industrial Breaker Panel Box on West face (-8.71) of Maintenance Corridor divider wall
            EnsureHotelBox(details, "NorthWing_Infra_ServicePanelBox",
                new Vector3(-8.745f, BaseY + 1.48f, 21.60f), Quaternion.identity,
                new Vector3(0.07f, 0.64f, 0.46f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(details, "NorthWing_Infra_ServicePanelDoor",
                new Vector3(-8.784f, BaseY + 1.48f, 21.60f), Quaternion.identity,
                new Vector3(0.014f, 0.56f, 0.38f), mats.ElevatorDoorMetal, keepCollider: false);
            EnsureHotelBox(details, "NorthWing_Infra_ServicePanelLatch",
                new Vector3(-8.796f, BaseY + 1.48f, 21.44f), Quaternion.identity,
                new Vector3(0.016f, 0.09f, 0.024f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(details, "NorthWing_Infra_ServicePanelDirectoryCard",
                new Vector3(-8.793f, BaseY + 1.64f, 21.64f), Quaternion.identity,
                new Vector3(0.005f, 0.14f, 0.18f), mats.AgedCeramicPatch, keepCollider: false);
            // Cylindrical galvanized conduits entering top of panel from cable tray + sheared lower conduit stub
            EnsureOrganicMeshObject(details, "NorthWing_Infra_ServicePanelConduitTopA", pipeCylMesh, mats.ElevatorDoorMetal,
                new Vector3(-8.75f, BaseY + 2.30f, 21.48f), Quaternion.identity, new Vector3(0.036f, 1.02f, 0.036f));
            EnsureOrganicMeshObject(details, "NorthWing_Infra_ServicePanelConduitTopB", pipeCylMesh, mats.IndustrialMetal,
                new Vector3(-8.75f, BaseY + 2.30f, 21.70f), Quaternion.identity, new Vector3(0.030f, 1.02f, 0.030f));
            EnsureOrganicMeshObject(details, "NorthWing_Infra_ServicePanelConduitDrop", pipeCylMesh, mats.IndustrialMetal,
                new Vector3(-8.75f, BaseY + 0.92f, 21.62f), Quaternion.identity, new Vector3(0.032f, 0.48f, 0.032f));

            // Cylindrical Utility Room Pipe Risers A (oxidized copper) & B (galvanized steel) + flanges, wall clamps & valve
            EnsureDetailedPipeRiser(details, "NorthWing_Infra_UtilityPipeRiserA", pipeCylMesh,
                new Vector3(-15.72f, BaseY, 18.45f), ClearHeight, 0.082f, mats.PipeCopperRust, mats.IndustrialMetal, wallNormalDirX: -1f);
            EnsureDetailedPipeRiser(details, "NorthWing_Infra_UtilityPipeRiserB", pipeCylMesh,
                new Vector3(-15.72f, BaseY, 18.72f), ClearHeight, 0.064f, mats.ElevatorDoorMetal, mats.IndustrialMetal, wallNormalDirX: -1f);
            // Valve wheel & T-junction on Copper Riser A
            EnsureOrganicMeshObject(details, "NorthWing_Infra_UtilityValveStem", pipeCylMesh, mats.IndustrialMetal,
                new Vector3(-15.65f, BaseY + 1.12f, 18.45f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.028f, 0.12f, 0.028f));
            EnsureOrganicMeshObject(details, "NorthWing_Infra_UtilityValveWheel", pipeCylMesh, mats.PipeCopperRust,
                new Vector3(-15.58f, BaseY + 1.12f, 18.45f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.15f, 0.018f, 0.15f));

            EnsureDetailedPipeRiser(details, "NorthWing_Infra_BanquetServiceRiser", pipeCylMesh,
                new Vector3(15.72f, BaseY, 12.60f), ClearHeight, 0.070f, mats.PipeCopperRust, mats.IndustrialMetal, wallNormalDirX: 1f);
            EnsureHotelBox(details, "NorthWing_Infra_BanquetCeramicSplash",
                new Vector3(15.84f, BaseY + 0.92f, 13.50f), Quaternion.identity,
                new Vector3(0.025f, 1.10f, 2.20f), mats.AgedCeramicPatch, keepCollider: false);

            // Selective per-room construction variations (107-110, zero furniture)
            EnsureOrganicMeshObject(details, "NorthWing_Room107_BathPipeStub", pipeCylMesh, mats.PipeCopperRust,
                new Vector3(15.72f, BaseY + 0.68f, 30.80f), Quaternion.identity, new Vector3(0.055f, 1.36f, 0.055f));
            EnsureOrganicMeshObject(details, "NorthWing_Room107_BathDrain", pipeCylMesh, mats.IndustrialMetal,
                new Vector3(14.80f, BaseY + 0.004f, 30.20f), Quaternion.identity, new Vector3(0.18f, 0.008f, 0.18f));
            EnsureHotelBox(details, "NorthWing_Room108_BathCeramicStrip",
                new Vector3(3.34f, BaseY + 0.62f, 30.20f), Quaternion.identity,
                new Vector3(0.025f, 0.92f, 2.30f), mats.AgedCeramicPatch, keepCollider: false);
            EnsureHotelBox(details, "NorthWing_Room108_LeaningWoodDoorLeaf",
                new Vector3(6.34f, BaseY + 1.02f, 29.65f), Quaternion.Euler(0f, 0f, -7f),
                new Vector3(0.045f, 2.04f, 0.88f), mats.UnfinishedWoodDoor, keepCollider: false);
            EnsureExposedDoorHinges(details, "NorthWing_Room110_EmptyHinge",
                new Vector3(-6.76f, BaseY, 28.88f), mats.IndustrialMetal);
            EnsureDetailedPipeRiser(details, "NorthWing_Room110_ChaseRiser", pipeCylMesh,
                new Vector3(-9.36f, BaseY, 33.62f), 1.85f, 0.062f, mats.PipeCopperRust, mats.IndustrialMetal, wallNormalDirX: -1f);

            // Flush architectural floor expansion-joint strips
            EnsureHotelBox(details, "NorthWing_FloorJoint_SouthProm",
                new Vector3(0.0f, BaseY + 0.003f, 15.0f), Quaternion.identity,
                new Vector3(16.2f, 0.006f, 0.05f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(details, "NorthWing_FloorJoint_NorthCorr",
                new Vector3(2.0f, BaseY + 0.003f, 26.0f), Quaternion.identity,
                new Vector3(16.0f, 0.006f, 0.05f), mats.IndustrialMetal, keepCollider: false);
        }

        private static void EnsureHotelDoorwayWallZ(
            Transform parent, string prefix, float x, float minZ, float maxZ, float doorMinZ, float doorMaxZ,
            float thickness, Material wallMat, Material baseMat, Material trimMat)
        {
            if (doorMinZ - minZ > 0.05f)
            {
                EnsureHotelWallSegment(parent, $"{prefix}_South", new Vector2(x, minZ), new Vector2(x, doorMinZ), thickness, wallMat, baseMat);
            }
            if (maxZ - doorMaxZ > 0.05f)
            {
                EnsureHotelWallSegment(parent, $"{prefix}_North", new Vector2(x, doorMaxZ), new Vector2(x, maxZ), thickness, wallMat, baseMat);
            }

            float doorWidth = doorMaxZ - doorMinZ;
            float doorCenterZ = 0.5f * (doorMinZ + doorMaxZ);
            const float doorHeight = 2.20f;
            float transomH = ClearHeight - doorHeight;

            EnsureHotelBox(parent, $"{prefix}_Transom",
                new Vector3(x, BaseY + doorHeight + transomH * 0.5f, doorCenterZ), Quaternion.identity,
                new Vector3(thickness, transomH, doorWidth + 0.04f), wallMat, keepCollider: false);
            EnsureHotelBox(parent, $"{prefix}_JambS",
                new Vector3(x, BaseY + doorHeight * 0.5f, doorMinZ + 0.02f), Quaternion.identity,
                new Vector3(thickness + 0.05f, doorHeight, 0.055f), trimMat, keepCollider: false);
            EnsureHotelBox(parent, $"{prefix}_JambN",
                new Vector3(x, BaseY + doorHeight * 0.5f, doorMaxZ - 0.02f), Quaternion.identity,
                new Vector3(thickness + 0.05f, doorHeight, 0.055f), trimMat, keepCollider: false);
            EnsureHotelBox(parent, $"{prefix}_HeaderTrim",
                new Vector3(x, BaseY + doorHeight, doorCenterZ), Quaternion.identity,
                new Vector3(thickness + 0.05f, 0.055f, doorWidth + 0.08f), trimMat, keepCollider: false);
        }

        private static void EnsureNorthWingEmissiveFixture(
            Transform parent, string name, Vector3 pos, Quaternion rot, bool lit, bool warm, RemanenciaVisualMaterials mats)
        {
            Material tubeMat = !lit ? mats.FluorOff : (warm ? mats.UtilityWarmOn : mats.FluorOn);
            EnsureHotelBox(parent, name, pos, rot, new Vector3(1.36f, 0.046f, 0.068f), tubeMat, keepCollider: false);
            EnsureHotelBox(parent, name + "_Housing", pos + new Vector3(0f, 0.042f, 0f), rot, new Vector3(1.44f, 0.040f, 0.115f), mats.IndustrialMetal, keepCollider: false);
        }

        /// <summary>
        /// Targeted, idempotent Implementation 07.6 environmental narrative layer migration utility.
        /// Opens the existing BackroomsLevel1Scene.unity without rebuilding the scene or modifying any
        /// architectural root, elevator bay, existing artifact, light, or progression schema.
        /// Creates/updates strictly Hotel_Narrative_Evidence (4 inspectable bilingual documents +
        /// restrained non-colliding anomalous surface traces) directly under BackroomsLevel1_Root.
        /// </summary>
        [MenuItem("MyVirtualCommunity/Migrate Remanencia Hotel Narrative Layer (In-Place)")]
        public static void MigrateRemanenciaHotelNarrativeAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaHotelNarrativeInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Remanencia Hotel narrative layer (4 discoveries + subtle anomalies) migrated and saved to {ScenePath}.");
        }

        public static void MigrateRemanenciaHotelNarrativeInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Remanencia hotel narrative migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            Transform shellRoot = root.transform.Find("Backrooms_Architecture");
            if (shellRoot == null || shellRoot.Find(NorthWingM1RootName) == null)
            {
                throw new InvalidOperationException($"Expected '{NorthWingM1RootName}' under Backrooms_Architecture before running 07.6 narrative migration.");
            }

            RemanenciaVisualMaterials mats = EnsureRemanenciaVisualAssets();
            BuildOrUpdateHotelNarrativeLayer(root.transform, mats);
        }

        private static void BuildOrUpdateHotelNarrativeLayer(Transform backroomsRoot, RemanenciaVisualMaterials mats)
        {
            // Generate modest target-specific procedural textures & matte materials for the 4 documents + subtle anomalies
            string planTex = EnsureEvidenceProjectPlanTexture("Assets/Textures/Environment/T_Remanencia_Evidence_ProjectPlan.png");
            string regTex = EnsureEvidenceRoomRegisterTexture("Assets/Textures/Environment/T_Remanencia_Evidence_RoomRegister.png");
            string maintTex = EnsureEvidenceMaintenanceLogTexture("Assets/Textures/Environment/T_Remanencia_Evidence_MaintenanceLog.png");
            string rumorTex = EnsureEvidenceCobaltRumorNoteTexture("Assets/Textures/Environment/T_Remanencia_Evidence_CobaltRumorNote.png");
            string mineralDecalTex = EnsureFeatheredMineralCrackDecalTexture("Assets/Textures/Environment/T_Remanencia_Anomaly_MineralJoint.png");
            string stainDecalTex = EnsureFeatheredDampSeepDecalTexture("Assets/Textures/Environment/T_Remanencia_Anomaly_SurfaceStain.png");
            AssetDatabase.Refresh();

            ConfigureSignTextureImporter(planTex);
            ConfigureSignTextureImporter(regTex);
            ConfigureSignTextureImporter(maintTex);
            ConfigureSignTextureImporter(rumorTex);
            ConfigureAlphaDecalTextureImporter(mineralDecalTex);
            ConfigureAlphaDecalTextureImporter(stainDecalTex);

            Material planMat = CreateTexturedMat(EvidencePlanMatPath, planTex, Color.white, 0.14f, Vector2.one);
            Material regMat = CreateTexturedMat(EvidenceRegisterMatPath, regTex, Color.white, 0.12f, Vector2.one);
            Material maintMat = CreateTexturedMat(EvidenceMaintenanceMatPath, maintTex, Color.white, 0.12f, Vector2.one);
            Material rumorMat = CreateTexturedMat(EvidenceCobaltNoteMatPath, rumorTex, Color.white, 0.10f, Vector2.one);

            // Conformal feathered alpha-blended concrete crack/efflorescence & damp seepage decals (ZERO rectangular edges, ZERO glow)
            Material mineralJointMat = CreateAlphaBlendedDecalMat(AnomalyMineralJointMatPath, mineralDecalTex, Color.white, 0.08f, renderQueue: 3002);
            Material surfaceStainMat = CreateAlphaBlendedDecalMat(AnomalySurfaceStainMatPath, stainDecalTex, Color.white, 0.18f, renderQueue: 3001);
            Mesh decalQuad = EnsureEcologyMeshAsset(DecalQuadMeshPath, BuildProceduralDecalQuadMesh);

            Transform narrativeRoot = EnsureHotelSubgroup(backroomsRoot, HotelNarrativeEvidenceRootName);

            // =========================================================================
            // 1. EVIDENCE 01 — THE UNFINISHED PROJECT PLAN (Reception North Wall)
            //    Mounted flush on Reception Alcove back wall (facing South -Z, upright +Z)
            // =========================================================================
            GameObject evPlan = EnsureInspectableEvidenceSheet(
                narrativeRoot,
                "Hotel_Evidence_UnfinishedProjectPlan",
                new Vector3(8.85f, BaseY + 1.48f, 11.83f),
                Quaternion.Euler(0f, 180f, 0f),
                new Vector3(0.58f, 0.42f, 0.014f),
                planMat,
                ProgressionIds.ClueRemanenciaHotelPlan01,
                "Plano de Obra Inconclusa — Nivel de Acceso",
                "Unfinished Project Plan — Ground Level",
                "Pliego de obra pegado al muro sin firma ni fecha definitiva. Muestra el vestíbulo y el patio norte, pero traza un pasillo adicional y una habitación donde hoy existe un muro macizo de concreto.",
                "Unsigned, undated construction sheet taped to the wall. It charts the lobby and north courtyard, yet draws an extra corridor and room where a solid concrete structural wall stands today.",
                new Color(0.68f, 0.82f, 0.90f));
            EnsureHotelBox(evPlan.transform, "TapeStrip_TL", new Vector3( 8.60f, BaseY + 1.68f, 11.822f), Quaternion.Euler(0f, 0f, -12f), new Vector3(0.06f, 0.022f, 0.005f), mats.AgedCeramicPatch, keepCollider: false);
            EnsureHotelBox(evPlan.transform, "TapeStrip_TR", new Vector3( 9.10f, BaseY + 1.68f, 11.822f), Quaternion.Euler(0f, 0f,  10f), new Vector3(0.06f, 0.022f, 0.005f), mats.AgedCeramicPatch, keepCollider: false);

            // =========================================================================
            // 2. EVIDENCE 02 — THE ROOM REGISTRATION RECORD (North Corridor, Rooms 109-110)
            //    Mounted on Corridor wall between Room 110 plaque (-5.05) & Room 109 door (-2.6)
            // =========================================================================
            GameObject evReg = EnsureInspectableEvidenceSheet(
                narrativeRoot,
                "Hotel_Evidence_RoomRegistrationRecord",
                new Vector3(-3.85f, BaseY + 1.44f, 28.67f),
                Quaternion.Euler(0f, 180f, 0f),
                new Vector3(0.34f, 0.44f, 0.014f),
                regMat,
                ProgressionIds.ClueRemanenciaHotelRegister02,
                "Hoja de Registro de Habitaciones (Fragmento)",
                "Room Registration Sheet (Fragment)",
                "Registro arrancado de una bitácora sin encabezado. Anota las habitaciones 107 a 110 como asignadas, junto a un cuarto '111-B' y fechas incompletas de estancias previas a que la obra concluyera.",
                "Torn ledger page with no letterhead. Lists Rooms 107 through 110 as assigned alongside a '111-B' entry, bearing incomplete stay dates recorded before construction was ever finished.",
                new Color(0.88f, 0.82f, 0.68f));
            EnsureHotelBox(evReg.transform, "TapeStrip_Top", new Vector3(-3.85f, BaseY + 1.65f, 28.662f), Quaternion.Euler(0f, 0f, 4f), new Vector3(0.07f, 0.022f, 0.005f), mats.AgedCeramicPatch, keepCollider: false);

            // =========================================================================
            // 3. EVIDENCE 03 — THE MAINTENANCE RECORD (North Wing Maintenance Access Corridor)
            //    Mounted on West-facing divider wall just North of Service Panel Box (-8.74, 21.6)
            // =========================================================================
            GameObject evMaint = EnsureInspectableEvidenceSheet(
                narrativeRoot,
                "Hotel_Evidence_MaintenanceRecord",
                new Vector3(-8.73f, BaseY + 1.46f, 22.45f),
                Quaternion.Euler(0f, -90f, 0f),
                new Vector3(0.34f, 0.44f, 0.014f),
                maintMat,
                ProgressionIds.ClueRemanenciaHotelMaintenance03,
                "Parte de Mantenimiento — Obra Norte",
                "Maintenance Log — North Wing Works",
                "Hoja de servicio fijada junto al tablero: 'Manchas grisáceas en juntas secas del concreto. Cortes eléctricos sin falla en línea. Dos resanes anotados el día 14 ya estaban hechos antes del daño; pasillo mide 1.4 m más que en plano.'",
                "Service sheet fixed near the panel: 'Greyish stains along dry concrete joints. Power drops with no line fault. Two patches logged on the 14th appeared before the damage; corridor measures 1.4 m longer than drawn.'",
                new Color(0.84f, 0.76f, 0.64f));
            EnsureHotelBox(evMaint.transform, "TapeStrip_Top", new Vector3(-8.738f, BaseY + 1.67f, 22.45f), Quaternion.Euler(0f, -90f, -3f), new Vector3(0.07f, 0.022f, 0.005f), mats.AgedCeramicPatch, keepCollider: false);

            // =========================================================================
            // 4. EVIDENCE 04 — THE COBALT-60 RUMOR NOTE (Housekeeping Utility Room, Back-of-House)
            //    Deep service location away from Entrance & Reception; unsigned folded pencil note
            // =========================================================================
            GameObject evRumor = EnsureInspectableEvidenceSheet(
                narrativeRoot,
                "Hotel_Evidence_Cobalt60RumorNote",
                new Vector3(-12.75f, BaseY + 1.38f, 23.27f),
                Quaternion.Euler(0f, 180f, 3.5f),
                new Vector3(0.26f, 0.21f, 0.010f),
                rumorMat,
                ProgressionIds.ClueRemanenciaHotelCobaltRumor04,
                "Nota Anónima — Rumor de Obra",
                "Anonymous Note — Construction Rumor",
                "Nota doblada a lápiz sin firma: 'Dicen que parte de la varilla llegó contaminada. Algunos mencionan Cobalto-60, pero nadie ha mostrado pruebas. Lo extraño es que las manchas siguen apareciendo incluso donde ya se retiró el material.'",
                "Unsigned folded pencil note: 'Word is some of the rebar arrived contaminated. A few mention Cobalt-60, though nobody has shown proof. The strange part is the stains keep returning even where the material was removed.'",
                new Color(0.86f, 0.74f, 0.56f));
            EnsureHotelBox(evRumor.transform, "PinTab_Top", new Vector3(-12.74f, BaseY + 1.475f, 23.264f), Quaternion.identity, new Vector3(0.032f, 0.018f, 0.005f), mats.IndustrialMetal, keepCollider: false);

            // =========================================================================
            // 5. SUBTLE ANOMALOUS ENVIRONMENTAL TRACES (FEATHERED CONFORMAL DECALS)
            //    Alpha-blended hairline fractures, chalky salt efflorescence & organic damp
            //    seepage stains flush on concrete — zero sharp rectangular boxes, zero glow.
            // =========================================================================
            Transform anomalies = EnsureHotelSubgroup(narrativeRoot, "Hotel_Subtle_Anomalies");

            // Maintenance Corridor West-facing wall (surface X = -8.710, outward normal = -X -> Euler(0, -90, 0))
            EnsureOrganicMeshObject(anomalies, "Anomaly_ServiceJointStainHalo", decalQuad, surfaceStainMat,
                new Vector3(-8.714f, BaseY + 0.72f, 22.08f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.10f, 1.55f, 1f));
            EnsureOrganicMeshObject(anomalies, "Anomaly_ServiceJointDeposit_A", decalQuad, mineralJointMat,
                new Vector3(-8.715f, BaseY + 0.78f, 22.06f), Quaternion.Euler(0f, -90f, 0f), new Vector3(0.62f, 1.52f, 1f));
            EnsureOrganicMeshObject(anomalies, "Anomaly_ServiceJointDeposit_B", decalQuad, mineralJointMat,
                new Vector3(-8.715f, BaseY + 0.62f, 22.88f), Quaternion.Euler(0f, -90f, 4f), new Vector3(0.56f, 1.24f, 1f));

            // Floor seepage continuing beneath solid concrete service divider wall (X = -8.6, floor Y = -50.000, normal +Y -> Euler(-90, yaw, 0))
            EnsureOrganicMeshObject(anomalies, "Anomaly_ServiceFloorUnderwallSeep_W", decalQuad, surfaceStainMat,
                new Vector3(-9.02f, BaseY + 0.003f, 22.24f), Quaternion.Euler(-90f, 18f, 0f), new Vector3(1.24f, 1.02f, 1f));
            EnsureOrganicMeshObject(anomalies, "Anomaly_ServiceFloorUnderwallSeep_E", decalQuad, surfaceStainMat,
                new Vector3(-8.18f, BaseY + 0.003f, 22.24f), Quaternion.Euler(-90f, -24f, 0f), new Vector3(0.96f, 0.82f, 1f));

            // Utility Room: damp stain below Rumor Note (South-facing Z = +23.290 -> Euler(0, 180, 0)) & mineral crack behind risers (East-facing X = -15.870 -> Euler(0, 90, 0))
            EnsureOrganicMeshObject(anomalies, "Anomaly_UtilityWallDiscoloration_A", decalQuad, surfaceStainMat,
                new Vector3(-12.75f, BaseY + 0.72f, 23.285f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1.08f, 0.94f, 1f));
            EnsureOrganicMeshObject(anomalies, "Anomaly_UtilityWallMineralEdge", decalQuad, mineralJointMat,
                new Vector3(-15.865f, BaseY + 0.88f, 18.64f), Quaternion.Euler(0f, 90f, -4f), new Vector3(0.96f, 1.72f, 1f));

            // North Guest Corridor subtle mineral fracture patch below Room Register (South-facing Z = +28.690 -> Euler(0, 180, 0))
            EnsureOrganicMeshObject(anomalies, "Anomaly_NorthCorrConcreteMismatch", decalQuad, mineralJointMat,
                new Vector3(-3.85f, BaseY + 0.68f, 28.686f), Quaternion.Euler(0f, 180f, 5f), new Vector3(0.82f, 1.12f, 1f));

            // Central Courtyard plinth West flank (surface X = -1.100, normal -X -> Euler(0, -90, 0))
            EnsureOrganicMeshObject(anomalies, "Anomaly_CourtyardPlinthResidue", decalQuad, mineralJointMat,
                new Vector3(-1.104f, BaseY + 0.21f, 21.82f), Quaternion.Euler(0f, -90f, 78f), new Vector3(0.40f, 0.86f, 1f));
        }

        private static GameObject EnsureInspectableEvidenceSheet(
            Transform parent, string name, Vector3 worldPos, Quaternion worldRot, Vector3 scale, Material mat,
            string clueId, string titleEs, string titleEn, string loreEs, string loreEn, Color accentColor)
        {
            GameObject go = EnsureHotelBox(parent, name, worldPos, worldRot, scale, mat, keepCollider: true);
            BoxCollider col = go.GetComponent<BoxCollider>();
            if (col == null) col = go.AddComponent<BoxCollider>();
            col.enabled = true;
            col.isTrigger = true;
            col.center = new Vector3(0f, 0f, 1.5f);
            col.size = new Vector3(1.25f, 1.25f, 8.0f);

            SecretContainmentArtifactDescriptor desc = go.GetComponent<SecretContainmentArtifactDescriptor>();
            if (desc == null) desc = go.AddComponent<SecretContainmentArtifactDescriptor>();
            desc.artifactId = clueId;
            desc.titleEs = titleEs;
            desc.titleEn = titleEn;
            desc.loreEs = loreEs;
            desc.loreEn = loreEn;
            desc.accentColor = accentColor;
            desc.inspectionScope = ArtifactInspectionScope.SecretRoomOrBackrooms;
            return go;
        }

        private static string EnsureEvidenceProjectPlanTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 192;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color paper = new Color(0.76f, 0.78f, 0.76f);
            Color blueprintBg = new Color(0.24f, 0.34f, 0.42f);
            Color gridLine = new Color(0.32f, 0.44f, 0.53f);
            Color planLine = new Color(0.84f, 0.89f, 0.92f);
            Color anomalyLine = new Color(0.76f, 0.38f, 0.32f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool margin = x < 10 || x >= w - 10 || y < 10 || y >= h - 10;
                    float grain = (PeriodicHash(x, y, w, h, 7601) - 0.5f) * 0.045f;
                    Color c = margin ? paper : blueprintBg;
                    if (!margin && ((x - 10) % 16 == 0 || (y - 10) % 16 == 0)) c = gridLine;
                    // Draw outer hotel footprint & courtyard box
                    bool outerRect = ((x == 26 || x == 216) && y >= 24 && y <= 162) || ((y == 24 || y == 162) && x >= 26 && x <= 216);
                    bool courtyardRect = ((x == 86 || x == 150) && y >= 78 && y <= 126) || ((y == 78 || y == 126) && x >= 86 && x <= 150);
                    bool wingDivide = (y == 68 && x >= 26 && x <= 216) || (x == 60 && y >= 24 && y <= 162) || (x == 176 && y >= 68 && y <= 162);
                    // Contradictory phantom wing & dashed corridor drawn beyond the actual wall
                    bool phantomWing = ((x == 216 || x == 238) && y >= 82 && y <= 136 && (y % 6 < 4)) ||
                                       ((y == 82 || y == 136) && x >= 216 && x <= 238 && (x % 6 < 4)) ||
                                       (y == 108 && x >= 176 && x <= 236 && (x % 5 < 3));
                    if (outerRect || courtyardRect || wingDivide) c = planLine;
                    if (phantomWing) c = anomalyLine;
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r + grain), Mathf.Clamp01(c.g + grain), Mathf.Clamp01(c.b + grain)));
                }
            }
            DrawBitmapTextCentered(tex, w, h, "PLANO NIVEL 0", 14, 2, planLine, false);
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static void EnsureDetailedPipeRiser(
            Transform parent, string name, Mesh cylMesh, Vector3 baseFloorPos, float height, float diameter,
            Material pipeMat, Material hardwareMat, float wallNormalDirX)
        {
            EnsureOrganicMeshObject(parent, name, cylMesh, pipeMat,
                new Vector3(baseFloorPos.x, baseFloorPos.y + height * 0.5f, baseFloorPos.z),
                Quaternion.identity, new Vector3(diameter, height, diameter));

            // Floor & ceiling penetration escutcheon flanges
            EnsureOrganicMeshObject(parent, name + "_FloorFlange", cylMesh, hardwareMat,
                new Vector3(baseFloorPos.x, baseFloorPos.y + 0.018f, baseFloorPos.z),
                Quaternion.identity, new Vector3(diameter * 1.95f, 0.036f, diameter * 1.95f));
            if (height >= ClearHeight - 0.1f)
            {
                EnsureOrganicMeshObject(parent, name + "_CeilFlange", cylMesh, hardwareMat,
                    new Vector3(baseFloorPos.x, baseFloorPos.y + height - 0.018f, baseFloorPos.z),
                    Quaternion.identity, new Vector3(diameter * 1.85f, 0.036f, diameter * 1.85f));
            }

            // Wall-mounting collar rings & standoffs firmly anchored into concrete wall
            float[] collarYs = height > 2.2f ? new[] { 0.68f, 1.52f, 2.34f } : new[] { 0.58f, 1.38f };
            for (int i = 0; i < collarYs.Length; i++)
            {
                Transform oldRing = parent.Find($"{name}_ClampRing_{i}");
                if (oldRing != null) UnityEngine.Object.DestroyImmediate(oldRing.gameObject);
                Transform oldStrut = parent.Find($"{name}_ClampStrut_{i}");
                if (oldStrut != null) UnityEngine.Object.DestroyImmediate(oldStrut.gameObject);

                float cy = baseFloorPos.y + collarYs[i];
                EnsureOrganicMeshObject(parent, $"{name}_CollarRing_{i}", cylMesh, hardwareMat,
                    new Vector3(baseFloorPos.x, cy, baseFloorPos.z),
                    Quaternion.identity, new Vector3(diameter * 1.38f, 0.032f, diameter * 1.38f));
                EnsureHotelBox(parent, $"{name}_CollarStrut_{i}",
                    new Vector3(baseFloorPos.x + wallNormalDirX * 0.085f, cy, baseFloorPos.z),
                    Quaternion.identity, new Vector3(0.17f, 0.026f, 0.030f), hardwareMat, keepCollider: false);
            }
        }

        private static Mesh BuildProceduralPipeCylinderMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            const int sides = 16;
            Vector3[] pts = { new Vector3(0f, -0.5f, 0f), new Vector3(0f, 0.0f, 0f), new Vector3(0f, 0.5f, 0f) };
            float[] rads = { 0.5f, 0.5f, 0.5f };
            AddCurvedTube(verts, uvs, tris, pts, rads, sides);

            // Top & bottom end caps for sheared stubs / valve wheels
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, 0.5f, 0f)); uvs.Add(new Vector2(0.5f, 0.5f));
            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -0.5f, 0f)); uvs.Add(new Vector2(0.5f, 0.5f));
            int topRing = 2 * (sides + 1);
            int botRing = 0;
            for (int s = 0; s < sides; s++)
            {
                tris.Add(topCenter); tris.Add(topRing + s + 1); tris.Add(topRing + s);
                tris.Add(botCenter); tris.Add(botRing + s); tris.Add(botRing + s + 1);
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }


        private static Mesh BuildProceduralDecalQuadMesh()
        {
            // Unit 1x1 quad in XY with front face & normal pointing strictly along +Z (clockwise when viewed from +Z)
            Mesh m = new Mesh();
            m.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f)
            };
            m.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            m.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            m.triangles = new[] { 0, 1, 2, 2, 1, 3 };
            m.RecalculateBounds();
            return m;
        }

        private static string EnsureFeatheredMineralCrackDecalTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                float endFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(v, 1f - v) / 0.16f));
                float meander = (PeriodicFbm(0.35f, v, 2, 5, 4, 8801) - 0.5f) * 0.24f +
                                (PeriodicFbm(0.72f, v * 2f, 2, 9, 3, 8802) - 0.5f) * 0.08f;
                float centerU = 0.5f + meander;

                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float sideFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(u, 1f - u) / 0.14f));
                    float dist = Mathf.Abs(u - centerU);
                    float n1 = PeriodicFbm(u * 2f, v * 2f, 6, 6, 4, 8803);
                    float n2 = PeriodicFbm(u * 4f, v * 4f, 10, 10, 3, 8804);

                    // Dark hairline crack core + irregular chalky salt/mineral efflorescence halo
                    float crackMask = Mathf.Clamp01(1f - dist / (0.011f + n2 * 0.010f)) * endFade * sideFade;
                    float saltRadius = (0.045f + n1 * 0.18f) * endFade;
                    float saltMask = Mathf.Clamp01((saltRadius - dist) / Mathf.Max(0.02f, saltRadius * 0.65f));
                    saltMask = Mathf.Pow(saltMask, 1.35f) * Mathf.Clamp01(n2 * 1.45f - 0.18f) * endFade * sideFade;

                    // Secondary branching micro-fissure
                    float branchDist = Mathf.Abs(u - (centerU + (v - 0.45f) * 0.36f));
                    float branchMask = (v > 0.35f && v < 0.78f)
                        ? Mathf.Clamp01(1f - branchDist / 0.009f) * Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(v - 0.56f) / 0.22f) * 0.75f
                        : 0f;

                    Color saltCol = Color.Lerp(new Color(0.64f, 0.61f, 0.54f), new Color(0.86f, 0.84f, 0.78f), n2);
                    Color crackCol = new Color(0.11f, 0.11f, 0.10f);
                    float totalCrack = Mathf.Max(crackMask, branchMask);
                    Color rgb = Color.Lerp(saltCol, crackCol, Mathf.Clamp01(totalCrack * 1.15f));
                    float alpha = Mathf.Clamp01(Mathf.Max(saltMask * 0.88f, totalCrack * 0.92f));
                    tex.SetPixel(x, y, new Color(rgb.r, rgb.g, rgb.b, alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureFeatheredDampSeepDecalTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float dx = (u - 0.5f) * 2.0f;
                    float dy = (v - 0.5f) * 2.0f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    float warp = PeriodicFbm(u, v, 4, 4, 4, 8811) * 0.52f + PeriodicFbm(u * 2f, v * 2f, 9, 9, 3, 8812) * 0.24f;
                    float organicDist = r + (warp - 0.38f) * 0.68f;
                    // Strict zero-alpha border guard so NO rectangular edge can ever appear
                    float borderGuard = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.92f - r) / 0.22f));

                    float body = Mathf.Clamp01((0.76f - organicDist) / 0.48f) * borderGuard;
                    // Evaporative mineral tide-ring near outer perimeter of stain
                    float tideRing = Mathf.Exp(-Mathf.Pow((organicDist - 0.58f) / 0.085f, 2f)) * 0.38f * borderGuard;
                    float alpha = Mathf.Clamp01((body * 0.68f + tideRing) * (0.75f + 0.25f * warp));

                    Color innerDark = new Color(0.11f, 0.12f, 0.11f);
                    Color mineralRust = new Color(0.24f, 0.21f, 0.17f);
                    Color rgb = Color.Lerp(innerDark, mineralRust, Mathf.Clamp01(tideRing * 1.8f + (1f - body) * 0.45f));
                    tex.SetPixel(x, y, new Color(rgb.r, rgb.g, rgb.b, alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        /// <summary>
        /// Refreshes North Wing M1 detailed infrastructure, 07.6 feathered anomaly decals, and 07.7
        /// high-detail 3D ecology in place without rebuilding the scene.
        /// </summary>
        [MenuItem("MyVirtualCommunity/Refresh Remanencia Visual Polish & Ecology (In-Place)")]
        public static void RefreshRemanenciaVisualPolishAndEcologyAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaNorthWingM1InOpenScene(scene);
            MigrateRemanenciaHotelNarrativeInOpenScene(scene);
            MigrateRemanenciaEarlyEcologyInOpenScene(scene);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save refreshed scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Refreshed North Wing infrastructure, feathered anomaly decals & 3D organic ecology in {ScenePath}.");
        }

        /// <summary>
        /// Targeted, idempotent Implementation 07.7 early anomalous ecology migration utility.
        /// Opens the existing BackroomsLevel1Scene.unity without rebuilding the scene or modifying any
        /// architecture, elevator, narrative discovery, lighting budget, or progression schema.
        /// Creates/updates strictly Hotel_Early_Ecology (static non-colliding fungal colonies &
        /// anomalous vegetation with custom procedural meshes and matte materials) under BackroomsLevel1_Root.
        /// </summary>
        [MenuItem("MyVirtualCommunity/Migrate Remanencia Early Ecology (In-Place)")]
        public static void MigrateRemanenciaEarlyEcologyAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaEarlyEcologyInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Remanencia early anomalous ecology (fungi & vegetation) migrated and saved to {ScenePath}.");
        }

        public static void MigrateRemanenciaEarlyEcologyInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Remanencia early ecology migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            if (root.transform.Find(HotelNarrativeEvidenceRootName) == null)
            {
                throw new InvalidOperationException($"Expected '{HotelNarrativeEvidenceRootName}' under BackroomsLevel1_Root before running 07.7 ecology migration.");
            }

            BuildOrUpdateHotelEarlyEcology(root.transform);
        }

        private static void BuildOrUpdateHotelEarlyEcology(Transform backroomsRoot)
        {
            // 1. High-resolution 512x512 anatomically shaded procedural textures (ZERO emission, ZERO neon)
            string mycTex = EnsureDendriticMyceliumTexture("Assets/Textures/Environment/T_Remanencia_Ecology_Mycelium.png");
            string capTex = EnsureMycologicalShadedAtlasTexture("Assets/Textures/Environment/T_Remanencia_Ecology_FungalCap.png");
            string leafTex = EnsureVegetalBladeShadedTexture("Assets/Textures/Environment/T_Remanencia_Ecology_VegetalLeaf.png");
            string rootTex = EnsureVegetalRootBarkTexture("Assets/Textures/Environment/T_Remanencia_Ecology_VegetalRoot.png");
            AssetDatabase.Refresh();

            ConfigureAlphaDecalTextureImporter(mycTex);
            ConfigureHighDetailOrganicImporter(capTex);
            ConfigureHighDetailOrganicImporter(leafTex);
            ConfigureHighDetailOrganicImporter(rootTex);

            // Dendritic mycelium uses smooth alpha-blending (renderQueue 3005 above damp decals) + 3D raised cords;
            // fruiting bodies, brackets, roots & foliage use crisp opaque anatomically shaded matte materials (ZERO emission).
            Material mycMat = CreateAlphaBlendedDecalMat(EcologyMyceliumMatPath, mycTex, Color.white, 0.08f, renderQueue: 3005);
            Material capMat = CreateOpaqueTexturedMat(EcologyFungalCapMatPath, capTex, Color.white, 0.14f);
            Material leafMat = CreateOpaqueTexturedMat(EcologyVegetalLeafMatPath, leafTex, Color.white, 0.18f);
            Material rootMat = CreateOpaqueTexturedMat(EcologyVegetalRootMatPath, rootTex, Color.white, 0.10f);

            // 2. Sculpted reusable organic mesh assets (mycelium +Z normal; clusters/roots/leaves +Y up; brackets +Z outward)
            Mesh mycMesh = EnsureEcologyMeshAsset(EcologyMyceliumMeshPath, BuildProceduralMyceliumWebMesh);
            Mesh clusterMesh = EnsureEcologyMeshAsset(EcologyFungalClusterMeshPath, BuildProceduralFungalClusterMesh);
            Mesh bracketMesh = EnsureEcologyMeshAsset(EcologyFungalBracketMeshPath, BuildProceduralFungalBracketMesh);
            Mesh rootMesh = EnsureEcologyMeshAsset(EcologyVegetalRootMeshPath, BuildProceduralVegetalRootMesh);
            Mesh leafMesh = EnsureEcologyMeshAsset(EcologyVegetalLeafMeshPath, BuildProceduralVegetalLeafTuftMesh);

            Transform ecoRoot = EnsureHotelSubgroup(backroomsRoot, HotelEarlyEcologyRootName);

            // =========================================================================
            // ZONE A — CENTRAL COURTYARD: FIRST VEGETAL EMERGENCE (NorthWing_Courtyard)
            //   Sculpted gnarled root systems & 22-blade 3D V-channeled sage-agave rosettes
            //   emerging from concrete joints around the central plinth & colonnade piers.
            // =========================================================================
            Transform courtyardEco = EnsureHotelSubgroup(ecoRoot, "Ecology_Courtyard_Vegetation");

            // Plinth West seam beneath Anomaly_CourtyardPlinthResidue (-1.104, BaseY+0.21, 21.82)
            EnsureOrganicMeshObject(courtyardEco, "Eco_Courtyard_PlinthRootCluster_W", rootMesh, rootMat,
                new Vector3(-1.32f, BaseY + 0.004f, 21.82f), Quaternion.Euler(0f, 18f, 0f), new Vector3(1.12f, 1.05f, 1.12f));
            EnsureOrganicMeshObject(courtyardEco, "Eco_Courtyard_PlinthLeafTuft_W", leafMesh, leafMat,
                new Vector3(-1.26f, BaseY + 0.004f, 21.82f), Quaternion.Euler(0f, 34f, 0f), new Vector3(1.14f, 1.12f, 1.14f));

            // Plinth upper concrete/ceramic rim seam near central drain grate (strictly inside [-1.10, +1.10] plinth top!)
            EnsureOrganicMeshObject(courtyardEco, "Eco_Courtyard_PlinthTopRoots_NW", rootMesh, rootMat,
                new Vector3(-0.38f, BaseY + 0.456f, 22.18f), Quaternion.Euler(0f, -48f, 0f), new Vector3(0.54f, 0.56f, 0.54f));
            EnsureOrganicMeshObject(courtyardEco, "Eco_Courtyard_PlinthTopLeaves_NW", leafMesh, leafMat,
                new Vector3(-0.38f, BaseY + 0.456f, 22.18f), Quaternion.Euler(0f, 118f, 0f), new Vector3(0.76f, 0.78f, 0.76f));

            // SW Courtyard sightline pier floor joint (pier at (-2.70, 20.30), East face at -2.48)
            EnsureOrganicMeshObject(courtyardEco, "Eco_Courtyard_PierSW_SeamRoots", rootMesh, rootMat,
                new Vector3(-2.45f, BaseY + 0.004f, 20.34f), Quaternion.Euler(0f, 28f, 0f), new Vector3(0.92f, 0.90f, 0.92f));
            EnsureOrganicMeshObject(courtyardEco, "Eco_Courtyard_PierSW_LeafCluster", leafMesh, leafMat,
                new Vector3(-2.44f, BaseY + 0.004f, 20.34f), Quaternion.Euler(0f, -64f, 0f), new Vector3(0.96f, 0.98f, 0.96f));

            // NE Courtyard corner pier concrete joint (4.85, 25.85)
            EnsureOrganicMeshObject(courtyardEco, "Eco_Courtyard_CornerNE_SeamRoots", rootMesh, rootMat,
                new Vector3(4.54f, BaseY + 0.004f, 25.52f), Quaternion.Euler(0f, -138f, 0f), new Vector3(0.88f, 0.88f, 0.88f));
            EnsureOrganicMeshObject(courtyardEco, "Eco_Courtyard_CornerNE_LeafTuft", leafMesh, leafMat,
                new Vector3(4.54f, BaseY + 0.004f, 25.52f), Quaternion.Euler(0f, 74f, 0f), new Vector3(0.88f, 0.90f, 0.88f));

            // =========================================================================
            // ZONE B — MAINTENANCE CORRIDOR: FIRST MYCELIAL COLONIES
            //   Wall surface X = -8.710 (normal -X -> Euler(0, -90, roll)); floor Y = -50.000
            //   (normal +Y -> Euler(-90, yaw, 0)). Maintenance Record (Z=22.45, Y=BaseY+1.46) stays 100% clear!
            // =========================================================================
            Transform maintEco = EnsureHotelSubgroup(ecoRoot, "Ecology_Maintenance_Mycelium");

            // Dendritic wall mycelium radiating UP along weeping concrete crack (safely below Maintenance Record)
            EnsureOrganicMeshObject(maintEco, "Eco_Maint_JointMycelium_WallA", mycMesh, mycMat,
                new Vector3(-8.716f, BaseY + 0.48f, 22.06f), Quaternion.Euler(0f, -90f, 12f), new Vector3(1.12f, 1.02f, 1.0f));

            // Floor dendritic mycelium fan spreading out from the damp under-wall seepage on the West (Maintenance) side
            EnsureOrganicMeshObject(maintEco, "Eco_Maint_FloorSeepMycelium_W", mycMesh, mycMat,
                new Vector3(-9.02f, BaseY + 0.005f, 22.22f), Quaternion.Euler(-90f, -22f, 0f), new Vector3(1.26f, 1.14f, 1.0f));

            // Matching dendritic mycelium emerging on the East (West Arcade) side of solid wall X = -8.6
            EnsureOrganicMeshObject(maintEco, "Eco_Maint_FloorSeepMycelium_E", mycMesh, mycMat,
                new Vector3(-8.20f, BaseY + 0.005f, 22.22f), Quaternion.Euler(-90f, 158f, 0f), new Vector3(1.04f, 0.96f, 1.0f));

            // Sculpted 15-stem gilled fruiting colony nestled at the damp wall-floor junction + shelf brackets rooted INSIDE crack B
            EnsureOrganicMeshObject(maintEco, "Eco_Maint_JointBase_FungalCluster", clusterMesh, capMat,
                new Vector3(-8.86f, BaseY + 0.003f, 22.10f), Quaternion.Euler(0f, -74f, 0f), new Vector3(1.14f, 1.12f, 1.14f));
            EnsureOrganicMeshObject(maintEco, "Eco_Maint_JointBase_Mycelium", bracketMesh, capMat,
                new Vector3(-8.711f, BaseY + 0.54f, 22.88f), Quaternion.Euler(0f, -90f, 3f), new Vector3(0.86f, 0.84f, 0.88f));

            // Dendritic mycelium reaching up toward the sheared conduit stub below the Service Breaker Panel (Z = 21.60)
            EnsureOrganicMeshObject(maintEco, "Eco_Maint_PanelLower_Mycelium", mycMesh, mycMat,
                new Vector3(-8.716f, BaseY + 0.76f, 21.62f), Quaternion.Euler(0f, -90f, -28f), new Vector3(0.88f, 0.88f, 1.0f));

            // =========================================================================
            // ZONE C — HOUSEKEEPING / UTILITY AREA: PROTECTED FUNGAL GROWTH
            //   East-facing wall X = -15.870 (normal +X -> Euler(0, 90, roll)) behind cylindrical
            //   copper & galvanized risers. Rumor Note (-12.75, BaseY+1.38, 23.27) stays 100% clear!
            // =========================================================================
            Transform utilityEco = EnsureHotelSubgroup(ecoRoot, "Ecology_Utility_FungalGrowth");

            EnsureOrganicMeshObject(utilityEco, "Eco_Utility_RiserCorner_ColonyMain", clusterMesh, capMat,
                new Vector3(-15.52f, BaseY + 0.003f, 18.56f), Quaternion.Euler(0f, 48f, 0f), new Vector3(1.34f, 1.32f, 1.34f));
            EnsureOrganicMeshObject(utilityEco, "Eco_Utility_RiserCorner_ColonySat", clusterMesh, capMat,
                new Vector3(-15.60f, BaseY + 0.003f, 18.96f), Quaternion.Euler(0f, 118f, 0f), new Vector3(1.04f, 1.00f, 1.04f));
            EnsureOrganicMeshObject(utilityEco, "Eco_Utility_RiserFloor_Mycelium", mycMesh, mycMat,
                new Vector3(-15.46f, BaseY + 0.005f, 18.68f), Quaternion.Euler(-90f, 42f, 0f), new Vector3(1.42f, 1.34f, 1.0f));
            EnsureOrganicMeshObject(utilityEco, "Eco_Utility_RiserWall_Mycelium", mycMesh, mycMat,
                new Vector3(-15.862f, BaseY + 0.72f, 18.64f), Quaternion.Euler(0f, 90f, -8f), new Vector3(1.34f, 1.40f, 1.0f));

            // Concentric polypore shelf brackets emerging out (+X) from the concrete wall fissure & wrapping copper riser A!
            EnsureOrganicMeshObject(utilityEco, "Eco_Utility_WallBracket_Lower", bracketMesh, capMat,
                new Vector3(-15.868f, BaseY + 0.56f, 18.66f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.16f, 1.12f, 1.18f));
            EnsureOrganicMeshObject(utilityEco, "Eco_Utility_WallBracket_Upper", bracketMesh, capMat,
                new Vector3(-15.735f, BaseY + 0.94f, 18.45f), Quaternion.Euler(0f, 76f, -3f), new Vector3(0.92f, 0.90f, 0.96f));

            // Creeping floor mycelium strictly at floor level (1.38m below Cobalt-60 Rumor Note!)
            EnsureOrganicMeshObject(utilityEco, "Eco_Utility_NorthBase_Mycelium", mycMesh, mycMat,
                new Vector3(-12.76f, BaseY + 0.005f, 23.02f), Quaternion.Euler(-90f, 172f, 0f), new Vector3(1.08f, 0.94f, 1.0f));

            // =========================================================================
            // ZONE D (OPTIONAL SECONDARY TRACE) — ROOM 110 UNFINISHED PLUMBING CHASE
            //   Crisp dendritic mycelium & small gilled cluster around cylindrical copper riser
            // =========================================================================
            Transform guestTrace = EnsureHotelSubgroup(ecoRoot, "Ecology_Optional_GuestRoomTrace");

            EnsureOrganicMeshObject(guestTrace, "Eco_Room110_ChaseRiser_Mycelium", mycMesh, mycMat,
                new Vector3(-9.28f, BaseY + 0.005f, 33.52f), Quaternion.Euler(-90f, 135f, 0f), new Vector3(1.04f, 0.98f, 1.0f));
            EnsureOrganicMeshObject(guestTrace, "Eco_Room110_ChaseRiser_FungalSprout", clusterMesh, capMat,
                new Vector3(-9.30f, BaseY + 0.003f, 33.46f), Quaternion.Euler(0f, 142f, 0f), new Vector3(0.92f, 0.88f, 0.92f));
        }

        // =========================================================================
        // IMPLEMENTATION 07.8 — REMANENCIA FIRST FAUNAL TRACES (STATIC, RESTRAINED)
        //   Independent sibling root Hotel_Faunal_Traces under BackroomsLevel1_Root.
        //   Reuses strictly 3 procedural meshes, 3 opaque non-emissive matte/parchment
        //   materials, and existing 07.7 textures (ZERO new textures, ZERO colliders,
        //   ZERO lights, ZERO scripts, ZERO living fauna or identifiable creatures).
        // =========================================================================
        [MenuItem("MyVirtualCommunity/Migrate Remanencia First Faunal Traces (In-Place)")]
        public static void MigrateRemanenciaFirstFaunalTracesAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaFirstFaunalTracesInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Remanencia first faunal traces migrated and saved to {ScenePath}.");
        }

        public static void MigrateRemanenciaFirstFaunalTracesInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Remanencia first faunal traces migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            if (root.transform.Find(HotelEarlyEcologyRootName) == null)
            {
                throw new InvalidOperationException(
                    $"Expected '{HotelEarlyEcologyRootName}' under BackroomsLevel1_Root before running 07.8 faunal traces migration.");
            }

            BuildOrUpdateHotelFaunalTraces(root.transform);
        }

        private static void BuildOrUpdateHotelFaunalTraces(Transform backroomsRoot)
        {
            // Reuse existing 07.7 512x512 procedural textures (ZERO unnecessary new texture assets!)
            const string existingFungalAtlasTex = "Assets/Textures/Environment/T_Remanencia_Ecology_FungalCap.png";
            const string existingRootBarkTex = "Assets/Textures/Environment/T_Remanencia_Ecology_VegetalRoot.png";

            Material filamentMat = CreateOpaqueTexturedMat(FaunalFilamentMatPath, existingFungalAtlasTex, new Color(0.74f, 0.72f, 0.66f), 0.22f);
            Material cuticleMat = CreateOpaqueTexturedMat(FaunalCuticleMatPath, existingFungalAtlasTex, new Color(0.88f, 0.80f, 0.67f), 0.34f);
            Material residueMat = CreateOpaqueTexturedMat(FaunalResidueMatPath, existingRootBarkTex, new Color(0.76f, 0.71f, 0.63f), 0.08f);

            Mesh filamentMesh = EnsureEcologyMeshAsset(FaunalFilamentMeshPath, BuildProceduralFaunalFilamentMesh);
            Mesh cuticleMesh = EnsureEcologyMeshAsset(FaunalCuticleMeshPath, BuildProceduralFaunalCuticleFragmentMesh);
            Mesh residueMesh = EnsureEcologyMeshAsset(FaunalResidueMeshPath, BuildProceduralFaunalMicroResidueMesh);

            Transform faunalRoot = EnsureHotelSubgroup(backroomsRoot, HotelFaunalTracesRootName);

            // =========================================================================
            // ZONE A — COURTYARD (Faunal_Courtyard_Traces) — 4 restrained traces
            //   Sheltered concrete plinth & pier seams beside existing 07.7 roots;
            //   strictly off circulation walkways and off prominent foliage leaves.
            // =========================================================================
            Transform courtyardTraces = EnsureHotelSubgroup(faunalRoot, "Faunal_Courtyard_Traces");

            EnsureOrganicMeshObject(courtyardTraces, "Faunal_Courtyard_PlinthSeam_Filaments", filamentMesh, filamentMat,
                new Vector3(-1.104f, BaseY + 0.09f, 21.62f), Quaternion.Euler(0f, -90f, 6f), new Vector3(0.95f, 0.90f, 0.95f));
            EnsureOrganicMeshObject(courtyardTraces, "Faunal_Courtyard_PierSW_Filaments", filamentMesh, filamentMat,
                new Vector3(-2.478f, BaseY + 0.11f, 20.48f), Quaternion.Euler(0f, 90f, -4f), new Vector3(0.85f, 0.85f, 0.85f));
            EnsureOrganicMeshObject(courtyardTraces, "Faunal_Courtyard_PlinthBase_Cuticle", cuticleMesh, cuticleMat,
                new Vector3(-1.17f, BaseY + 0.004f, 22.06f), Quaternion.Euler(0f, 32f, 0f), new Vector3(1.05f, 1.00f, 1.05f));
            EnsureOrganicMeshObject(courtyardTraces, "Faunal_Courtyard_PierNE_Cuticle", cuticleMesh, cuticleMat,
                new Vector3(4.56f, BaseY + 0.004f, 25.64f), Quaternion.Euler(0f, -125f, 0f), new Vector3(0.95f, 0.95f, 0.95f));

            // =========================================================================
            // ZONE B — MAINTENANCE CORRIDOR (Faunal_Maintenance_Traces) — 5 traces
            //   Near existing mycelium, wall-floor joints, and sheared conduit stub;
            //   well clear of Hotel_Evidence_MaintenanceRecord (Y = BaseY + 1.46, Z = 22.45).
            // =========================================================================
            Transform maintTraces = EnsureHotelSubgroup(faunalRoot, "Faunal_Maintenance_Traces");

            EnsureOrganicMeshObject(maintTraces, "Faunal_Maint_ConduitStub_Filaments", filamentMesh, filamentMat,
                new Vector3(-8.712f, BaseY + 0.72f, 21.62f), Quaternion.Euler(0f, -90f, -8f), new Vector3(0.88f, 0.92f, 1.15f));
            EnsureOrganicMeshObject(maintTraces, "Faunal_Maint_JointMycelium_Filaments", filamentMesh, filamentMat,
                new Vector3(-8.712f, BaseY + 0.24f, 22.04f), Quaternion.Euler(0f, -90f, 10f), new Vector3(0.92f, 0.88f, 0.90f));
            EnsureOrganicMeshObject(maintTraces, "Faunal_Maint_BracketCrack_Filaments", filamentMesh, filamentMat,
                new Vector3(-8.712f, BaseY + 0.44f, 22.88f), Quaternion.Euler(0f, -90f, -6f), new Vector3(0.76f, 0.78f, 0.85f));
            EnsureOrganicMeshObject(maintTraces, "Faunal_Maint_WallFloorJoint_ResidueA", residueMesh, residueMat,
                new Vector3(-8.775f, BaseY + 0.003f, 21.84f), Quaternion.Euler(0f, -90f, 0f), new Vector3(0.95f, 0.90f, 0.92f));
            EnsureOrganicMeshObject(maintTraces, "Faunal_Maint_WallFloorJoint_ResidueB", residueMesh, residueMat,
                new Vector3(-8.775f, BaseY + 0.003f, 22.86f), Quaternion.Euler(0f, -82f, 0f), new Vector3(0.86f, 0.85f, 0.85f));

            // =========================================================================
            // ZONE C — HOUSEKEEPING UTILITY ROOM (Faunal_Utility_Traces) — 7 traces
            //   Densest but still restrained concentration around SW plumbing risers &
            //   protected fungal corner (> 5.2 m away from Hotel_Evidence_Cobalt60RumorNote).
            // =========================================================================
            Transform utilityTraces = EnsureHotelSubgroup(faunalRoot, "Faunal_Utility_Traces");

            EnsureOrganicMeshObject(utilityTraces, "Faunal_Utility_RiserBridge_FilamentsA", filamentMesh, filamentMat,
                new Vector3(-15.72f, BaseY + 0.52f, 18.585f), Quaternion.Euler(0f, 90f, 4f), new Vector3(0.98f, 0.96f, 0.95f));
            EnsureOrganicMeshObject(utilityTraces, "Faunal_Utility_ValveBracket_FilamentsB", filamentMesh, filamentMat,
                new Vector3(-15.74f, BaseY + 0.86f, 18.48f), Quaternion.Euler(0f, 90f, -6f), new Vector3(0.84f, 0.86f, 0.95f));
            EnsureOrganicMeshObject(utilityTraces, "Faunal_Utility_LowerPipe_FilamentsC", filamentMesh, filamentMat,
                new Vector3(-15.864f, BaseY + 0.16f, 18.78f), Quaternion.Euler(0f, 90f, 10f), new Vector3(0.86f, 0.82f, 1.05f));
            EnsureOrganicMeshObject(utilityTraces, "Faunal_Utility_RiserBase_ResidueA", residueMesh, residueMat,
                new Vector3(-15.76f, BaseY + 0.003f, 18.30f), Quaternion.Euler(0f, 44f, 0f), new Vector3(1.10f, 1.02f, 1.08f));
            EnsureOrganicMeshObject(utilityTraces, "Faunal_Utility_ColonyEdge_ResidueB", residueMesh, residueMat,
                new Vector3(-15.77f, BaseY + 0.003f, 18.80f), Quaternion.Euler(0f, 88f, 0f), new Vector3(0.96f, 0.92f, 0.94f));
            EnsureOrganicMeshObject(utilityTraces, "Faunal_Utility_CornerBehindPipe_CuticleA", cuticleMesh, cuticleMat,
                new Vector3(-15.62f, BaseY + 0.004f, 18.24f), Quaternion.Euler(0f, 18f, 0f), new Vector3(1.15f, 1.10f, 1.15f));
            EnsureOrganicMeshObject(utilityTraces, "Faunal_Utility_PipeFlange_CuticleB", cuticleMesh, cuticleMat,
                new Vector3(-15.74f, BaseY + 0.004f, 19.14f), Quaternion.Euler(0f, 114f, 0f), new Vector3(1.02f, 1.00f, 1.02f));
        }

        private static Mesh BuildProceduralFaunalFilamentMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 5 short, discontinuous, asymmetric catenary-sagging biological filaments (NOT spider-web rings or cobweb sheets!).
            // EVERY endpoint seats cleanly into the host surface (z = -0.005m) while arching delicately outward (+Z) across
            // the crevice or pipe gap so ZERO blunt floating tips ever appear in mid-air!
            (Vector3 a, Vector3 b, float sagY, float bowZ, float midRad)[] strands =
            {
                (new Vector3(-0.145f,  0.072f, -0.005f), new Vector3( 0.142f,  0.036f, -0.005f), 0.032f, 0.044f, 0.0014f),
                (new Vector3(-0.138f, -0.015f, -0.005f), new Vector3( 0.145f, -0.048f, -0.005f), 0.028f, 0.052f, 0.0013f),
                (new Vector3(-0.132f,  0.022f, -0.005f), new Vector3( 0.095f,  0.092f, -0.005f), 0.024f, 0.036f, 0.0012f),
                (new Vector3(-0.085f, -0.082f, -0.005f), new Vector3( 0.138f, -0.008f, -0.005f), 0.022f, 0.048f, 0.0012f),
                (new Vector3(-0.142f, -0.056f, -0.005f), new Vector3( 0.062f,  0.042f, -0.005f), 0.020f, 0.030f, 0.0011f)
            };

            var savedCurves = new List<Vector3[]>();
            for (int s = 0; s < strands.Length; s++)
            {
                var st = strands[s];
                var pts = new Vector3[9];
                var rads = new float[9];
                for (int k = 0; k < 9; k++)
                {
                    float t = k / 8f;
                    float arch = Mathf.Sin(t * Mathf.PI);
                    Vector3 p = Vector3.Lerp(st.a, st.b, t);
                    p.y -= arch * st.sagY;
                    p.z += arch * st.bowZ + Mathf.Sin(t * Mathf.PI * 2f + s) * 0.004f;
                    pts[k] = p;
                    // Subtle anchor flare embedded at wall contact, ultra-fine delicate silk profile along span
                    float endFlare = 1f + Mathf.Pow(Mathf.Abs(t - 0.5f) * 2f, 4f) * 0.55f;
                    rads[k] = st.midRad * endFlare;
                }
                savedCurves.Add(pts);
                AddCurvedTubeWithVRange(verts, uvs, tris, pts, rads, sides: 5, vStart: 0.44f, vEnd: 0.56f);
            }

            // 2 delicate irregular cross-draped connecting threads anchored cleanly between existing primary strands (zero loose tips!)
            (int sA, int idxA, int sB, int idxB, float drop)[] bridges =
            {
                (0, 3, 1, 5, 0.016f),
                (2, 4, 4, 6, 0.014f)
            };
            foreach (var br in bridges)
            {
                Vector3 pA = savedCurves[br.sA][br.idxA];
                Vector3 pB = savedCurves[br.sB][br.idxB];
                var bPts = new Vector3[5];
                var bRads = new float[5];
                for (int k = 0; k < 5; k++)
                {
                    float t = k / 4f;
                    Vector3 p = Vector3.Lerp(pA, pB, t);
                    p.y -= Mathf.Sin(t * Mathf.PI) * br.drop;
                    bPts[k] = p;
                    bRads[k] = 0.0010f;
                }
                AddCurvedTubeWithVRange(verts, uvs, tris, bPts, bRads, sides: 4, vStart: 0.46f, vEnd: 0.56f);
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }


        private static Mesh BuildProceduralFaunalCuticleFragmentMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 4 tiny, empty, dry, C-curled semi-chitinous shell/husk fragments caught in a protected corner.
            // Strictly non-specific open shards: ZERO legs, ZERO wings, ZERO antennae, ZERO heads, ZERO animal silhouettes!
            (Vector3 pos, float yaw, float roll, float length, float width, float curlH)[] shards =
            {
                (new Vector3(-0.025f, 0.002f,  0.012f),  24f,  14f, 0.046f, 0.020f, 0.014f),
                (new Vector3( 0.042f, 0.002f, -0.018f), 118f, -22f, 0.036f, 0.016f, 0.011f),
                (new Vector3(-0.056f, 0.002f, -0.036f), -68f,  30f, 0.028f, 0.013f, 0.009f),
                (new Vector3( 0.016f, 0.002f,  0.052f), 162f, -12f, 0.024f, 0.011f, 0.008f)
            };

            const int lenSegs = 7;
            const int arcSegs = 6;
            for (int f = 0; f < shards.Length; f++)
            {
                var sh = shards[f];
                Quaternion rot = Quaternion.Euler(0f, sh.yaw, sh.roll);
                int gridStart = verts.Count;

                for (int i = 0; i <= lenSegs; i++)
                {
                    float tl = (float)i / lenSegs; // 0..1 along broken husk length
                    // Irregular broken-edge width profile + subtle transverse dry cuticle annulation ripples
                    float brokenTaper = Mathf.Sin(Mathf.Lerp(0.18f, 0.90f, tl) * Mathf.PI);
                    float ripple = 1f + 0.08f * Mathf.Sin(tl * Mathf.PI * 5f + f);
                    float curW = sh.width * brokenTaper * ripple;
                    float curH = sh.curlH * brokenTaper * ripple;
                    float zAlong = (tl - 0.5f) * sh.length;
                    // Slight banana/C longitudinal curl so the empty husk lifts organically off the concrete
                    float longArchY = (1f - Mathf.Sin(tl * Mathf.PI)) * (sh.curlH * 0.45f);
                    float curveX = Mathf.Sin(tl * Mathf.PI) * (sh.length * 0.14f) * (f % 2 == 0 ? 1f : -1f);

                    for (int j = 0; j <= arcSegs; j++)
                    {
                        float ta = (float)j / arcSegs; // 0..1 across open C-channel shell
                        float theta = Mathf.Lerp(-Mathf.PI * 0.46f, Mathf.PI * 0.46f, ta);
                        Vector3 local = new Vector3(
                            curveX + Mathf.Sin(theta) * curW * 0.5f,
                            longArchY + (1f - Mathf.Cos(theta)) * curH + 0.002f,
                            zAlong);
                        verts.Add(sh.pos + rot * local);
                        // UV v: 0.58 bright translucent-looking parchment margin -> 0.90 dry chestnut inner hollow
                        float edgeDist = Mathf.Abs(ta - 0.5f) * 2f;
                        float vCoord = Mathf.Lerp(0.90f, 0.58f, edgeDist);
                        uvs.Add(new Vector2(tl, vCoord));
                    }
                }

                int stride = arcSegs + 1;
                for (int i = 0; i < lenSegs; i++)
                {
                    int r0 = gridStart + i * stride;
                    int r1 = gridStart + (i + 1) * stride;
                    for (int j = 0; j < arcSegs; j++)
                    {
                        tris.Add(r0 + j); tris.Add(r1 + j); tris.Add(r0 + j + 1);
                        tris.Add(r0 + j + 1); tris.Add(r1 + j); tris.Add(r1 + j + 1);
                    }
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }


        private static Mesh BuildProceduralFaunalMicroResidueMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var rng = new System.Random(7803);

            // 1. Low-profile organic mineral-debris seam crust hugging concrete joint (tapers cleanly below Y=0 at rim)
            const int rings = 4;
            const int segs = 16;
            int centerIdx = verts.Count;
            verts.Add(new Vector3(0f, 0.015f, 0.010f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            int ringStart = verts.Count;
            for (int r = 1; r <= rings; r++)
            {
                float tr = (float)r / rings;
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float irreg = 0.78f + 0.28f * Mathf.Sin(a * 3f + 0.6f) + 0.14f * Mathf.Cos(a * 5f - 0.9f);
                    float rx = 0.115f * tr * irreg;
                    float rz = 0.068f * tr * irreg;
                    float y = Mathf.Lerp(0.015f, -0.002f, Mathf.Pow(tr, 1.35f)) +
                              (r < rings ? (float)(rng.NextDouble() - 0.5) * 0.004f : 0f);
                    verts.Add(new Vector3(Mathf.Cos(a) * rx, y, 0.015f + Mathf.Sin(a) * rz));
                    uvs.Add(new Vector2((float)s / segs, tr));
                }
            }

            int stride = segs + 1;
            for (int s = 0; s < segs; s++)
            {
                tris.Add(centerIdx); tris.Add(ringStart + s + 1); tris.Add(ringStart + s);
            }
            for (int r = 0; r < rings - 1; r++)
            {
                int r0 = ringStart + r * stride;
                int r1 = ringStart + (r + 1) * stride;
                for (int s = 0; s < segs; s++)
                {
                    tris.Add(r0 + s); tris.Add(r0 + s + 1); tris.Add(r1 + s);
                    tris.Add(r1 + s); tris.Add(r0 + s + 1); tris.Add(r1 + s + 1);
                }
            }

            // 2. 24 compact dry organic granules & micro-debris particles embedded around the seam crust
            for (int g = 0; g < 24; g++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = Mathf.Sqrt((float)rng.NextDouble()) * 0.095f;
                float gx = Mathf.Cos(ang) * dist;
                float gz = 0.014f + Mathf.Sin(ang) * dist * 0.62f;
                float radX = 0.0045f + (float)rng.NextDouble() * 0.0065f;
                float radY = 0.0038f + (float)rng.NextDouble() * 0.0055f;
                float radZ = 0.0042f + (float)rng.NextDouble() * 0.0060f;
                float baseH = Mathf.Lerp(0.011f, 0.002f, Mathf.Clamp01(dist / 0.095f));
                Vector3 c = new Vector3(gx, baseH, gz);

                // Compact 6-sided organic faceted granule (top apex, mid-ring, base)
                int topV = verts.Count;
                verts.Add(c + new Vector3(0f, radY, 0f)); uvs.Add(new Vector2(0.5f, 0.85f));
                int midV = verts.Count;
                for (int k = 0; k < 6; k++)
                {
                    float ka = (k / 6f) * Mathf.PI * 2f + g * 0.4f;
                    float j = 0.82f + (float)rng.NextDouble() * 0.36f;
                    verts.Add(c + new Vector3(Mathf.Cos(ka) * radX * j, 0f, Mathf.Sin(ka) * radZ * j));
                    uvs.Add(new Vector2(k / 6f, 0.45f));
                }
                int botV = verts.Count;
                verts.Add(c + new Vector3(0f, -radY * 0.65f, 0f)); uvs.Add(new Vector2(0.5f, 0.10f));

                for (int k = 0; k < 6; k++)
                {
                    int kNext = (k + 1) % 6;
                    tris.Add(topV); tris.Add(midV + kNext); tris.Add(midV + k);
                    tris.Add(botV); tris.Add(midV + k); tris.Add(midV + kNext);
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // =========================================================================
        // IMPLEMENTATION 07.9 — REMANENCIA FIRST LIVING MICROFAUNA
        //   Independent sibling root Hotel_FirstLivingMicrofauna under BackroomsLevel1_Root.
        //   Strictly 2 tiny (3.6 cm) unidentified segmented organisms (Primary: Zone C Utility,
        //   Secondary: Zone B Maintenance) using 1 shared mesh, 1 shared non-emissive opaque
        //   material (reusing existing T_Remanencia_Ecology_FungalCap.png), and lightweight
        //   deterministic ambient motion (RemanenciaAmbientMicrofaunaController).
        // =========================================================================
        [MenuItem("MyVirtualCommunity/Migrate Remanencia First Living Microfauna (In-Place)")]
        public static void MigrateRemanenciaFirstLivingMicrofaunaAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaFirstLivingMicrofaunaInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Remanencia first living microfauna migrated and saved to {ScenePath}.");
        }

        public static void MigrateRemanenciaFirstLivingMicrofaunaInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Remanencia first living microfauna migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            if (root.transform.Find(HotelFaunalTracesRootName) == null)
            {
                throw new InvalidOperationException(
                    $"Expected '{HotelFaunalTracesRootName}' under BackroomsLevel1_Root before running 07.9 microfauna migration.");
            }

            BuildOrUpdateHotelFirstLivingMicrofauna(root.transform);
        }

        // =========================================================================
        // IMPLEMENTATION 07.11 — ROOM 111-B: THE IMPOSSIBLE EAST WING (IN-PLACE MIGRATION)
        //   Constructs approved Option A (Hidden East Architectural Passage) strictly inside
        //   BackroomsLevel1Scene.unity under Backrooms_Architecture/Hotel_Room111B_Anomaly:
        //     - Shortens retained NorthWing_OuterWall_East (and _Baseboard) IN-PLACE to Z=12.0..26.80
        //       (preserving its existing GameObject/fileID and keeping Z=+20.0 100% solid).
        //     - Room111B_ConcealedOpening: Z=+26.80..+28.40 framed opening (1.60m x 2.20m) behind
        //       NorthWing_NorthCorridor_EastOverlookNib, screened by offset concrete shadow-baffle wall
        //       at X=+17.55 so the corridor East end initially reads as a solid architectural dead end.
        //     - Room111B_EastCorridor: phantom East corridor (X=+16.13..+18.90, Z=+20.20..+28.68,
        //       continuous floor & ceiling slabs, misaligned floor expansion joint, 1 emissive-only strip).
        //     - Room111B_RoomShell: empty architectural shell (X=+19.12..+24.52, Z=+20.00..+24.80,
        //       5.40m x 4.80m extending beyond original hotel East boundary X=+20.0, weathered plaster
        //       finish contrast, older framed doorway at X=+19.01 Z=+21.70..+23.10, zero furniture/props/lights).
        //     - Room111B_Signage: upright non-mirrored '111-B' room plaque facing West into East Corridor.
        //   Strictly preserves BorderCorridorScene.unity, Backrooms_ExitDoor_ToStreet, Hotel_Elevator_Core,
        //   07.6-07.9 content, exact 18 scene lights (0 shadows), and save/progression schemas.
        // =========================================================================
        [MenuItem("MyVirtualCommunity/Migrate Remanencia Room 111-B Architecture (In-Place)")]
        public static void MigrateRemanenciaRoom111BAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaRoom111BInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Remanencia Room 111-B (Impossible East Wing) architecture migrated and saved to {ScenePath}.");
        }

        public static void MigrateRemanenciaRoom111BInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Remanencia Room 111-B migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            Transform shellRoot = root.transform.Find("Backrooms_Architecture");
            if (shellRoot == null)
            {
                throw new InvalidOperationException("Backrooms_Architecture not found under BackroomsLevel1_Root.");
            }
            if (shellRoot.Find(NorthWingM1RootName) == null)
            {
                throw new InvalidOperationException($"Expected '{NorthWingM1RootName}' under Backrooms_Architecture before running 07.11 Room 111-B migration.");
            }
            if (root.transform.Find(HotelFirstLivingMicrofaunaRootName) == null)
            {
                throw new InvalidOperationException($"Expected '{HotelFirstLivingMicrofaunaRootName}' under BackroomsLevel1_Root before running 07.11 Room 111-B migration.");
            }

            BuildOrUpdateRoom111BAnomaly(shellRoot);
        }

        private static void BuildOrUpdateRoom111BAnomaly(Transform shellRoot)
        {
            const float wallT = 0.22f;
            const float outerT = 0.26f;

            // Reuse existing canonical Nivel 0 materials read-only (ZERO mutations to existing material/texture assets)
            Material wallConcrete = AssetDatabase.LoadAssetAtPath<Material>(WallConcreteMatPath);
            Material wallPlaster = AssetDatabase.LoadAssetAtPath<Material>(PlasterWallMatPath);
            Material columnConcrete = AssetDatabase.LoadAssetAtPath<Material>(ColumnConcreteMatPath);
            Material floorConcrete = AssetDatabase.LoadAssetAtPath<Material>(FloorConcreteMatPath);
            Material ceilingSoffit = AssetDatabase.LoadAssetAtPath<Material>(CeilingSoffitMatPath);
            Material baseboardConcrete = AssetDatabase.LoadAssetAtPath<Material>(BaseboardMatPath);
            Material industrialMetal = AssetDatabase.LoadAssetAtPath<Material>(IndustrialMetalMatPath);
            Material elevatorMetal = AssetDatabase.LoadAssetAtPath<Material>(ElevatorDoorMetalMatPath);
            Material fluorOn = AssetDatabase.LoadAssetAtPath<Material>(FluorOnMatPath);
            Material utilityWarmOn = AssetDatabase.LoadAssetAtPath<Material>(UtilityWarmOnMatPath);

            if (wallConcrete == null || wallPlaster == null || columnConcrete == null ||
                floorConcrete == null || ceilingSoffit == null || baseboardConcrete == null ||
                industrialMetal == null || elevatorMetal == null || fluorOn == null || utilityWarmOn == null)
            {
                throw new InvalidOperationException("One or more canonical Remanencia Nivel 0 architectural materials are missing.");
            }

            // Generate/load only the dedicated 111-B room plaque texture & material (matte, zero glow)
            string plaque111BTex = EnsureRoom111BPlaqueTexture(RoomPlaque111BTexPath);
            AssetDatabase.Refresh();
            ConfigurePlaqueTextureImporter(plaque111BTex);
            Material plaque111BMat = CreateTexturedMat(RoomPlaque111BMatPath, plaque111BTex, Color.white, 0.28f, Vector2.one);

            // 1. Shorten retained NorthWing_OuterWall_East (and _Baseboard) IN-PLACE to Z = +12.00..+26.80
            //    Preserves existing GameObject/Transform/Collider fileIDs and keeps Z = +20.00 100% solid.
            Transform connLobby = shellRoot.Find($"{NorthWingM1RootName}/NorthWing_Connection_Lobby");
            if (connLobby == null)
            {
                throw new InvalidOperationException("Missing NorthWing_Connection_Lobby under Hotel_NorthWing_M1.");
            }
            UpdateRetainedWallSegmentInPlace(
                connLobby, "NorthWing_OuterWall_East",
                new Vector2(16.0f, 12.0f), new Vector2(16.0f, 26.735f),
                outerT, wallConcrete, baseboardConcrete);

            Transform anomalyRoot = EnsureHotelSubgroup(shellRoot, HotelRoom111BRootName);
            anomalyRoot.localPosition = Vector3.zero;
            anomalyRoot.localRotation = Quaternion.identity;
            anomalyRoot.localScale = Vector3.one;

            // =========================================================================
            // SUBGROUP 1: Room111B_ConcealedOpening
            //   Opening at X = +16.00, Z in [+26.80, +28.40] (1.60m clear width x 2.20m clear height).
            //   Offset concrete shadow-baffle wall at X = +17.55 (West face +17.43, Z = +25.40..+28.80)
            //   leaves a 1.30m clear South dogleg throat (2.03x player capsule diameter) while completely
            //   occluding the East Corridor from normal North Guest Corridor approach sightlines.
            // =========================================================================
            Transform openingGroup = EnsureHotelSubgroup(anomalyRoot, "Room111B_ConcealedOpening");

            // North continuation of East perimeter wall sealing Room 107 East wall (Z = +28.40..+34.065)
            EnsureHotelWallSegment(openingGroup, "Room111B_OuterWallEast_NorthStub",
                new Vector2(16.0f, 28.465f), new Vector2(16.0f, 34.0f), outerT, wallConcrete, baseboardConcrete);

            // Overhead concrete transom above the 2.20m clear opening (Y = -47.80..-47.15)
            EnsureHotelBox(openingGroup, "Room111B_Opening_Transom",
                new Vector3(16.0f, BaseY + 2.525f, 27.60f), Quaternion.identity,
                new Vector3(outerT, 0.65f, 1.64f), wallConcrete, keepCollider: true);

            // Restrained unfinished structural concrete recess jambs (blends as a solid recessed dead end from corridor approach)
            EnsureHotelBox(openingGroup, "Room111B_Opening_RevealS",
                new Vector3(16.00f, BaseY + 1.10f, 26.815f), Quaternion.identity,
                new Vector3(0.27f, 2.20f, 0.03f), baseboardConcrete, keepCollider: false);
            EnsureHotelBox(openingGroup, "Room111B_Opening_RevealN",
                new Vector3(16.00f, BaseY + 1.10f, 28.385f), Quaternion.identity,
                new Vector3(0.27f, 2.20f, 0.03f), baseboardConcrete, keepCollider: false);
            EnsureHotelBox(openingGroup, "Room111B_Opening_RevealTop",
                new Vector3(16.00f, BaseY + 2.205f, 27.60f), Quaternion.identity,
                new Vector3(0.27f, 0.03f, 1.60f), baseboardConcrete, keepCollider: false);

            // Offset concrete shadow-baffle wall (X = +17.55, thickness 0.24m -> West face +17.43, East +17.67)
            // Reads as a solid recessed concrete dead-end wall from corridor approach X <= +13.5
            EnsureHotelWallSegment(openingGroup, "Room111B_ConcealedBaffle_Wall",
                new Vector2(17.55f, 25.40f), new Vector2(17.55f, 28.80f), 0.24f, wallConcrete, baseboardConcrete);

            // North enclosure wall continuing Room 107's corridor wall line (Z = +28.80) across the recess
            EnsureHotelWallSegment(openingGroup, "Room111B_Opening_NorthSeal",
                new Vector2(16.0f, 28.80f), new Vector2(17.55f, 28.80f), 0.24f, wallConcrete, baseboardConcrete);

            // Transverse shoulder sealing the step-out from baffle X = +17.55 to corridor East wall X = +19.01 at Z = +25.40
            EnsureHotelWallSegment(openingGroup, "Room111B_Baffle_EastShoulder",
                new Vector2(17.55f, 25.40f), new Vector2(19.01f, 25.40f), wallT, wallConcrete, baseboardConcrete);

            // Subtle dark concrete floor expansion seam visible only on close inspection inside the recess (zero bright cue from afar)
            EnsureHotelBox(openingGroup, "Room111B_Opening_FloorJointCue",
                new Vector3(16.42f, BaseY + 0.002f, 26.82f), Quaternion.identity,
                new Vector3(0.84f, 0.004f, 0.032f), baseboardConcrete, keepCollider: false);

            // =========================================================================
            // SUBGROUP 2: Room111B_EastCorridor
            //   Phantom East Corridor extending South behind the Banquet Hall's East wall:
            //   Clear interior X in [+16.13, +18.90] (2.77m wide), Z in [+20.20, +28.68] (8.48m total length),
            //   floor Y = -50.00, clear height 2.85m. Zero exterior void gaps.
            // =========================================================================
            Transform corridorGroup = EnsureHotelSubgroup(anomalyRoot, "Room111B_EastCorridor");

            // Continuous floor & ceiling slabs (5cm overlap with NorthWing slabs, 0.5mm Y delta -> zero Z-fighting, zero seam gap)
            EnsureHotelBox(corridorGroup, "Room111B_EastCorr_FloorSlab",
                new Vector3(17.725f, BaseY - 0.1515f, 24.45f), Quaternion.identity,
                new Vector3(2.95f, 0.30f, 9.10f), floorConcrete, keepCollider: true);
            EnsureHotelBox(corridorGroup, "Room111B_EastCorr_CeilingSlab",
                new Vector3(17.725f, CeilingY + 0.1025f, 24.45f), Quaternion.identity,
                new Vector3(2.95f, 0.20f, 9.10f), ceilingSoffit, keepCollider: true);

            // Solid South end wall (inner North face at Z = +20.20, outer South face at Z = +19.98)
            EnsureHotelWallSegment(corridorGroup, "Room111B_EastCorr_SouthWall",
                new Vector2(16.00f, 20.09f), new Vector2(19.01f, 20.09f), wallT, wallConcrete, baseboardConcrete);

            // Engaged concrete structural pilaster on East face of NorthWing_OuterWall_East mirroring Banquet pilaster at Z = +22.40
            EnsureHotelBox(corridorGroup, "Room111B_EastCorr_WestPilaster",
                new Vector3(16.21f, BaseY + ClearHeight * 0.5f, 22.40f), Quaternion.identity,
                new Vector3(0.18f, ClearHeight, 0.34f), columnConcrete, keepCollider: true);

            // Subtle architectural irregularity #1: misaligned dark floor expansion-joint strip running off-axis down East Corridor
            EnsureHotelBox(corridorGroup, "Room111B_EastCorr_FloorJointMisaligned",
                new Vector3(16.82f, BaseY + 0.002f, 23.40f), Quaternion.identity,
                new Vector3(0.036f, 0.004f, 6.20f), baseboardConcrete, keepCollider: false);

            // Overhead concrete soffit beams (non-colliding)
            EnsureHotelBox(corridorGroup, "Room111B_EastCorr_Beam_0",
                new Vector3(17.52f, CeilingY - 0.16f, 22.40f), Quaternion.identity,
                new Vector3(2.80f, 0.32f, 0.28f), columnConcrete, keepCollider: false);
            EnsureHotelBox(corridorGroup, "Room111B_EastCorr_Beam_1",
                new Vector3(17.52f, CeilingY - 0.16f, 25.40f), Quaternion.identity,
                new Vector3(2.80f, 0.32f, 0.28f), columnConcrete, keepCollider: false);

            // Single restrained emissive-only ceiling strip (ZERO Light components -> preserves exact 18-light budget)
            EnsureHotelBox(corridorGroup, "Room111B_EastCorr_FixtureStrip",
                new Vector3(17.52f, CeilingY - 0.07f, 22.80f), Quaternion.Euler(0f, 90f, 0f),
                new Vector3(1.36f, 0.046f, 0.068f), fluorOn, keepCollider: false);
            EnsureHotelBox(corridorGroup, "Room111B_EastCorr_FixtureStrip_Backplate",
                new Vector3(17.52f, CeilingY - 0.024f, 22.80f), Quaternion.Euler(0f, 90f, 0f),
                new Vector3(1.44f, 0.046f, 0.14f), industrialMetal, keepCollider: false);

            // East dividing wall at X = +19.01 (West face +18.90, East face +19.12) with framed Room 111-B doorway (Z = +21.70..+23.10)
            // Wall ends trimmed flush to doorway opening (no jamb Z-fighting); full 1.40m masonry clear width x 2.20m clear height.
            // Subtle architectural irregularity #2: slightly older, more complete brushed-metal doorway jambs & floor threshold plate
            EnsureHotelWallSegment(corridorGroup, "Room111B_DoorWall_South",
                new Vector2(19.01f, 19.87f), new Vector2(19.01f, 21.645f), wallT, wallConcrete, baseboardConcrete);
            EnsureHotelWallSegment(corridorGroup, "Room111B_DoorWall_North",
                new Vector2(19.01f, 23.155f), new Vector2(19.01f, 25.40f), wallT, wallConcrete, baseboardConcrete);
            EnsureHotelBox(corridorGroup, "Room111B_DoorWall_Transom",
                new Vector3(19.01f, BaseY + 2.20f + 0.325f, 22.40f), Quaternion.identity,
                new Vector3(wallT, 0.65f, 1.44f), wallConcrete, keepCollider: false);
            EnsureHotelBox(corridorGroup, "Room111B_DoorWall_JambS",
                new Vector3(19.01f, BaseY + 1.10f, 21.725f), Quaternion.identity,
                new Vector3(wallT + 0.06f, 2.20f, 0.05f), elevatorMetal, keepCollider: false);
            EnsureHotelBox(corridorGroup, "Room111B_DoorWall_JambN",
                new Vector3(19.01f, BaseY + 1.10f, 23.075f), Quaternion.identity,
                new Vector3(wallT + 0.06f, 2.20f, 0.05f), elevatorMetal, keepCollider: false);
            EnsureHotelBox(corridorGroup, "Room111B_DoorWall_HeaderTrim",
                new Vector3(19.01f, BaseY + 2.20f, 22.40f), Quaternion.identity,
                new Vector3(wallT + 0.06f, 0.055f, 1.46f), elevatorMetal, keepCollider: false);
            EnsureHotelBox(corridorGroup, "Room111B_Doorway_ThresholdPlate",
                new Vector3(19.01f, BaseY + 0.004f, 22.40f), Quaternion.identity,
                new Vector3(0.28f, 0.008f, 1.38f), industrialMetal, keepCollider: false);

            // =========================================================================
            // SUBGROUP 3: Room111B_RoomShell
            //   Empty architectural volume extending beyond original hotel East boundary (X = +20.0):
            //   Clear interior X in [+19.12, +24.52] (5.40m), Z in [+20.00, +24.80] (4.80m), 25.92 m².
            //   Weathered plaster wall finish contrasts subtly with raw corridor concrete.
            //   Strictly empty: ZERO furniture, ZERO props, ZERO documents, ZERO organisms, ZERO Light components.
            // =========================================================================
            Transform shellGroup = EnsureHotelSubgroup(anomalyRoot, "Room111B_RoomShell");

            // Continuous floor & ceiling slabs (5cm overlap with East Corridor slabs at X = +19.15..+19.20)
            EnsureHotelBox(shellGroup, "Room111B_Shell_FloorSlab",
                new Vector3(22.00f, BaseY - 0.1510f, 22.40f), Quaternion.identity,
                new Vector3(5.70f, 0.30f, 5.40f), floorConcrete, keepCollider: true);
            EnsureHotelBox(shellGroup, "Room111B_Shell_CeilingSlab",
                new Vector3(22.00f, CeilingY + 0.1020f, 22.40f), Quaternion.identity,
                new Vector3(5.70f, 0.20f, 5.40f), ceilingSoffit, keepCollider: true);

            // Full perimeter enclosure of Room 111-B (inner faces X=+24.52, Z=+20.00, Z=+24.80; West closed by Room111B_DoorWall X=+19.12)
            EnsureHotelWallSegment(shellGroup, "Room111B_Shell_WallEast",
                new Vector2(24.65f, 19.87f), new Vector2(24.65f, 24.93f), outerT, wallPlaster, baseboardConcrete);
            EnsureHotelWallSegment(shellGroup, "Room111B_Shell_WallSouth",
                new Vector2(19.01f, 19.87f), new Vector2(24.65f, 19.87f), outerT, wallPlaster, baseboardConcrete);
            EnsureHotelWallSegment(shellGroup, "Room111B_Shell_WallNorth",
                new Vector2(19.01f, 24.93f), new Vector2(24.65f, 24.93f), outerT, wallPlaster, baseboardConcrete);

            // Engaged East wall structural pilasters & overhead ceiling beam (pure empty concrete/plaster architecture)
            EnsureHotelBox(shellGroup, "Room111B_Shell_EastPilasterS",
                new Vector3(24.44f, BaseY + ClearHeight * 0.5f, 20.90f), Quaternion.identity,
                new Vector3(0.16f, ClearHeight, 0.34f), columnConcrete, keepCollider: true);
            EnsureHotelBox(shellGroup, "Room111B_Shell_EastPilasterN",
                new Vector3(24.44f, BaseY + ClearHeight * 0.5f, 23.90f), Quaternion.identity,
                new Vector3(0.16f, ClearHeight, 0.34f), columnConcrete, keepCollider: true);
            EnsureHotelBox(shellGroup, "Room111B_Shell_CeilingBeam",
                new Vector3(21.82f, CeilingY - 0.14f, 22.40f), Quaternion.identity,
                new Vector3(5.40f, 0.28f, 0.26f), columnConcrete, keepCollider: false);

            // Single restrained emissive-only ceiling strip cleanly mounted to underside of ceiling beam (warm utility tint, ZERO Light components)
            EnsureHotelBox(shellGroup, "Room111B_Shell_FixtureStrip",
                new Vector3(21.82f, CeilingY - 0.335f, 22.40f), Quaternion.identity,
                new Vector3(1.36f, 0.046f, 0.068f), utilityWarmOn, keepCollider: false);
            EnsureHotelBox(shellGroup, "Room111B_Shell_FixtureStrip_Backplate",
                new Vector3(21.82f, CeilingY - 0.295f, 22.40f), Quaternion.identity,
                new Vector3(1.44f, 0.040f, 0.14f), industrialMetal, keepCollider: false);

            // =========================================================================
            // SUBGROUP 4: Room111B_Signage
            //   Upright, non-mirrored '111-B' room plaque mounted beside the Room 111-B doorway
            //   on the West-facing East Corridor wall (X = +18.888, Z = +23.45), facing West (-X).
            // =========================================================================
            Transform signageGroup = EnsureHotelSubgroup(anomalyRoot, "Room111B_Signage");

            // Orient Unity Cube's upright +Z face West (-X) toward the player approaching along the East Corridor
            EnsureHotelBox(signageGroup, "Room111B_Plaque_111B",
                new Vector3(18.888f, BaseY + 1.58f, 23.45f), Quaternion.Euler(0f, -90f, 0f),
                new Vector3(0.28f, 0.11f, 0.016f), plaque111BMat, keepCollider: false);
        }

        private static string EnsureRoom111BPlaqueTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 192, h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            // Slightly aged brushed-steel plaque matching Rooms 101-110 signage palette with subtle patina
            Color plate = new Color(0.65f, 0.65f, 0.63f);
            Color rim = new Color(0.23f, 0.24f, 0.25f);
            Color ink = new Color(0.13f, 0.14f, 0.15f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 4 || x >= w - 4 || y < 4 || y >= h - 4;
                    float grain = (PeriodicHash(x, y, w, h, 7111) - 0.5f) * 0.045f;
                    Color c = border
                        ? rim
                        : new Color(Mathf.Clamp01(plate.r + grain), Mathf.Clamp01(plate.g + grain), Mathf.Clamp01(plate.b + grain));
                    tex.SetPixel(x, y, c);
                }
            }

            // Centered crisp 5x7 stencil lettering "111-B" at scale 5 (total width 145px inside 192px)
            DrawBitmapTextCentered(tex, w, h, "111-B", (h - 7 * 5) / 2, 5, ink, fadeLastChar: false);

            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        // =========================================================================
        // IMPLEMENTATION 07.12 — ROOM 111-B: THE GUEST ROOM & THRESHOLD OF TRUST
        // =========================================================================
        /// <summary>
        /// Strictly read-only Editor helper that opens BorderCorridorScene.unity WITHOUT modifying
        /// or saving it, renders a single 512x384 Av. Benito Juárez street view from just East of
        /// BuildingA_SouthBay_StorageDoor (-11.78, 1.55, -11.99 facing +X), applies a subtle smoked
        /// hotel-glass tint, and writes the pre-baked fallback PNG strictly inside Assets/Textures/Environment/.
        /// </summary>
        public static void BakeEntranceStreetFallbackFromBorderCorridor()
        {
            const string borderScenePath = "Assets/Scenes/BorderCorridorScene.unity";
            var borderScene = EditorSceneManager.OpenScene(borderScenePath, OpenSceneMode.Single);
            if (!borderScene.IsValid())
            {
                throw new InvalidOperationException($"Could not open {borderScenePath} read-only to bake street fallback.");
            }

            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", EntranceStreetFallbackTexPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            int w = SecretBackroomsTransitionController.ExteriorObservationWidth;
            int h = SecretBackroomsTransitionController.ExteriorObservationHeight;

            GameObject camGo = new GameObject("__TempBakeStreetFallbackCam__");
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                camGo.transform.position = SecretBackroomsTransitionController.ExteriorObservationCamPos;
                camGo.transform.rotation = Quaternion.Euler(SecretBackroomsTransitionController.ExteriorObservationCamEuler);

                Camera cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 58f;
                cam.nearClipPlane = 0.18f;
                cam.farClipPlane = 65f;
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                RenderTexture.active = null;

                for (int y = 0; y < h; y++)
                {
                    float vy = (float)y / (h - 1);
                    for (int x = 0; x < w; x++)
                    {
                        float vx = (float)x / (w - 1);
                        Color p = tex.GetPixel(x, y);
                        float edgeDist = Mathf.Min(Mathf.Min(vx, 1f - vx), Mathf.Min(vy, 1f - vy));
                        float vig = Mathf.Lerp(0.76f, 1.0f, Mathf.SmoothStep(0f, 0.14f, edgeDist));
                        Color glass = new Color(
                            Mathf.Clamp01(p.r * 0.86f * vig),
                            Mathf.Clamp01(p.g * 0.89f * vig),
                            Mathf.Clamp01(p.b * 0.91f * vig));
                        tex.SetPixel(x, y, glass);
                    }
                }
                tex.Apply();
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                Debug.Log($"[BackroomsLevel1Builder] Baked read-only Av. Benito Juárez fallback view to {EntranceStreetFallbackTexPath} (BorderCorridorScene untouched).");
            }
            finally
            {
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(camGo);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        [MenuItem("MyVirtualCommunity/Migrate Remanencia Room 111-B Interior & Threshold (In-Place)")]
        public static void MigrateRemanenciaRoom111BInteriorAndThresholdAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateRemanenciaRoom111BInteriorAndThresholdInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Remanencia Room 111-B interior, directory, Threshold of Trust & one-way entrance view migrated and saved to {ScenePath}.");
        }

        public static void MigrateRemanenciaRoom111BInteriorAndThresholdInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Remanencia Room 111-B 07.12 migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            Transform shellRoot = root.transform.Find("Backrooms_Architecture");
            if (shellRoot == null || shellRoot.Find(HotelRoom111BRootName) == null)
            {
                throw new InvalidOperationException(
                    $"Expected '{HotelRoom111BRootName}' under Backrooms_Architecture before running 07.12 migration.");
            }

            BuildOrUpdateRoom111BGuestInterior(root.transform);
        }

        private static void BuildOrUpdateRoom111BGuestInterior(Transform backroomsRoot)
        {
            Material columnConcrete = AssetDatabase.LoadAssetAtPath<Material>(ColumnConcreteMatPath);
            Material industrialMetal = AssetDatabase.LoadAssetAtPath<Material>(IndustrialMetalMatPath);
            Material elevatorMetal = AssetDatabase.LoadAssetAtPath<Material>(ElevatorDoorMetalMatPath);
            Material agedCeramic = AssetDatabase.LoadAssetAtPath<Material>(AgedCeramicPatchMatPath);
            if (columnConcrete == null || industrialMetal == null || elevatorMetal == null || agedCeramic == null)
            {
                throw new InvalidOperationException("Missing canonical Remanencia materials required for 07.12.");
            }

            string dirTexPath = EnsureArchitecturalSignTexture(
                NorthCorridorDirectoryTexPath, 512, 112,
                NorthCorridorDirectoryEs, NorthCorridorDirectoryRooms,
                darkBronzeStyle: false, weatheredIncomplete: false, fadeLastChar: false);
            string floorTileTexPath = EnsureRoom111BFloorTileTexture(Room111BFloorTileTexPath);
            string hazeTexPath = EnsureThresholdOvercastHazeTexture(ThresholdOvercastTexPath);
            string streetFallbackFull = Path.GetFullPath(Path.Combine(Application.dataPath, "..", EntranceStreetFallbackTexPath));
            if (!File.Exists(streetFallbackFull))
            {
                EnsureFallbackSyntheticStreetTexture(EntranceStreetFallbackTexPath);
            }
            AssetDatabase.Refresh();

            ConfigureSignTextureImporter(dirTexPath);
            ConfigureArchitecturalTextureImporter(floorTileTexPath);
            ConfigureSignTextureImporter(hazeTexPath);
            ConfigureSignTextureImporter(EntranceStreetFallbackTexPath);

            Material dirMat = CreateTexturedMat(NorthCorridorDirectoryMatPath, dirTexPath, Color.white, 0.28f, Vector2.one);
            Material floorTileMat = CreateTexturedMat(Room111BFloorTileMatPath, floorTileTexPath, new Color(0.95f, 0.92f, 0.88f), 0.24f, new Vector2(4.2f, 3.8f));
            Material woodMat = CreateColorMat(Room111BWoodMatPath, new Color(0.30f, 0.22f, 0.16f), 0.22f, 0.0f);
            Material linenMat = CreateColorMat(Room111BLinenMatPath, new Color(0.76f, 0.74f, 0.69f), 0.08f, 0.0f);
            Material blanketMat = CreateColorMat(Room111BBlanketMatPath, new Color(0.45f, 0.34f, 0.29f), 0.06f, 0.0f);
            Material mirrorMat = CreateColorMat(Room111BMirrorMatPath, new Color(0.32f, 0.35f, 0.37f), 0.72f, 0.78f);
            Material thresholdHazeMat = CreateEmissiveTexturedMat(
                ThresholdOvercastMatPath, hazeTexPath,
                new Color(0.90f, 0.92f, 0.94f),
                new Color(0.74f, 0.78f, 0.82f));
            Material oneWayGlassMat = CreateEmissiveTexturedMat(
                EntranceOneWayGlassMatPath, EntranceStreetFallbackTexPath,
                new Color(0.88f, 0.90f, 0.92f),
                new Color(0.55f, 0.59f, 0.63f));

            Transform interiorRoot = EnsureHotelSubgroup(backroomsRoot, HotelRoom111BGuestInteriorRootName);
            interiorRoot.localPosition = Vector3.zero;
            interiorRoot.localRotation = Quaternion.identity;
            interiorRoot.localScale = Vector3.one;

            // 1. PUBLIC NORTH GUEST CORRIDOR ROOM DIRECTORY (107-110 ONLY — EXCLUDES SECRET 111-B)
            Transform dirGroup = EnsureHotelSubgroup(interiorRoot, "Room111B_NorthCorridorDirectory");
            EnsureHotelBox(dirGroup, "Hotel_NorthCorridor_PublicDirectory",
                new Vector3(9.40f, BaseY + 1.62f, 28.678f), Quaternion.Euler(0f, 180f, 0f),
                new Vector3(0.58f, 0.24f, 0.016f), dirMat, keepCollider: false);

            // 2. ROOM 111-B MODEST PREPARED HOTEL GUEST ROOM INTERIOR
            Transform furnGroup = EnsureHotelSubgroup(interiorRoot, "Room111B_FurnitureAndFinishes");

            // Subtle Discrepancy #1: Aged ceramic floor tile inlay rotated 1.4 deg off corridor doorway axis
            EnsureHotelBox(furnGroup, "Room111B_Interior_FloorFinish",
                new Vector3(21.86f, BaseY + 0.0025f, 22.40f), Quaternion.Euler(0f, 1.4f, 0f),
                new Vector3(4.92f, 0.005f, 4.46f), floorTileMat, keepCollider: false);

            // 2A. Modest Double Bed (South Wall, X in [20.56, 21.96], Z in [20.02, 21.80])
            Transform bedGroup = EnsureHotelSubgroup(furnGroup, "Room111B_Furn_DoubleBed");
            EnsureHotelBox(bedGroup, "DoubleBed_Base",
                new Vector3(21.26f, BaseY + 0.20f, 20.91f), Quaternion.identity,
                new Vector3(1.40f, 0.40f, 1.78f), woodMat, keepCollider: true);
            EnsureHotelBox(bedGroup, "DoubleBed_Headboard",
                new Vector3(21.26f, BaseY + 0.54f, 20.05f), Quaternion.identity,
                new Vector3(1.46f, 1.08f, 0.06f), woodMat, keepCollider: false);
            EnsureHotelBox(bedGroup, "DoubleBed_Mattress",
                new Vector3(21.26f, BaseY + 0.47f, 20.92f), Quaternion.identity,
                new Vector3(1.34f, 0.16f, 1.70f), linenMat, keepCollider: false);
            EnsureHotelBox(bedGroup, "DoubleBed_BlanketFold",
                new Vector3(21.26f, BaseY + 0.505f, 21.38f), Quaternion.identity,
                new Vector3(1.37f, 0.145f, 0.81f), blanketMat, keepCollider: false);
            EnsureHotelBox(bedGroup, "DoubleBed_PillowW",
                new Vector3(20.92f, BaseY + 0.60f, 20.28f), Quaternion.Euler(8f, 0f, 0f),
                new Vector3(0.54f, 0.11f, 0.34f), linenMat, keepCollider: false);
            EnsureHotelBox(bedGroup, "DoubleBed_PillowE",
                new Vector3(21.60f, BaseY + 0.60f, 20.28f), Quaternion.Euler(8f, 0f, 0f),
                new Vector3(0.54f, 0.11f, 0.34f), linenMat, keepCollider: false);

            // 2B. Two Simple Bedside Tables flanking bed along South wall
            Transform bedsideW = EnsureHotelSubgroup(furnGroup, "Room111B_Furn_BedsideW");
            EnsureHotelBox(bedsideW, "BedsideW_Body",
                new Vector3(20.25f, BaseY + 0.28f, 20.25f), Quaternion.identity,
                new Vector3(0.46f, 0.56f, 0.46f), woodMat, keepCollider: true);
            EnsureHotelBox(bedsideW, "BedsideW_Top",
                new Vector3(20.25f, BaseY + 0.575f, 20.25f), Quaternion.identity,
                new Vector3(0.50f, 0.03f, 0.50f), woodMat, keepCollider: false);
            EnsureHotelBox(bedsideW, "BedsideW_Pull",
                new Vector3(20.25f, BaseY + 0.42f, 20.49f), Quaternion.identity,
                new Vector3(0.10f, 0.02f, 0.02f), industrialMetal, keepCollider: false);

            Transform bedsideE = EnsureHotelSubgroup(furnGroup, "Room111B_Furn_BedsideE");
            EnsureHotelBox(bedsideE, "BedsideE_Body",
                new Vector3(22.28f, BaseY + 0.28f, 20.25f), Quaternion.identity,
                new Vector3(0.46f, 0.56f, 0.46f), woodMat, keepCollider: true);
            EnsureHotelBox(bedsideE, "BedsideE_Top",
                new Vector3(22.28f, BaseY + 0.575f, 20.25f), Quaternion.identity,
                new Vector3(0.50f, 0.03f, 0.50f), woodMat, keepCollider: false);
            EnsureHotelBox(bedsideE, "BedsideE_Pull",
                new Vector3(22.28f, BaseY + 0.42f, 20.49f), Quaternion.identity,
                new Vector3(0.10f, 0.02f, 0.02f), industrialMetal, keepCollider: false);

            // 2C. Modest Built-In Wardrobe / Closet (NW West Wall, Subtle Discrepancy #2: impossible inset depth)
            Transform wardrobe = EnsureHotelSubgroup(furnGroup, "Room111B_Furn_Wardrobe");
            EnsureHotelBox(wardrobe, "Wardrobe_Carcass",
                new Vector3(19.46f, BaseY + 1.09f, 24.10f), Quaternion.identity,
                new Vector3(0.64f, 2.18f, 1.32f), woodMat, keepCollider: true);
            EnsureHotelBox(wardrobe, "Wardrobe_DoorS",
                new Vector3(19.785f, BaseY + 1.08f, 23.78f), Quaternion.identity,
                new Vector3(0.024f, 2.04f, 0.60f), woodMat, keepCollider: false);
            EnsureHotelBox(wardrobe, "Wardrobe_DoorN",
                new Vector3(19.785f, BaseY + 1.08f, 24.42f), Quaternion.identity,
                new Vector3(0.024f, 2.04f, 0.60f), woodMat, keepCollider: false);
            EnsureHotelBox(wardrobe, "Wardrobe_CenterGap",
                new Vector3(19.796f, BaseY + 1.08f, 24.10f), Quaternion.identity,
                new Vector3(0.008f, 2.04f, 0.014f), industrialMetal, keepCollider: false);
            EnsureHotelBox(wardrobe, "Wardrobe_HandleS",
                new Vector3(19.805f, BaseY + 1.08f, 24.03f), Quaternion.identity,
                new Vector3(0.02f, 0.14f, 0.02f), industrialMetal, keepCollider: false);
            EnsureHotelBox(wardrobe, "Wardrobe_HandleN",
                new Vector3(19.805f, BaseY + 1.08f, 24.17f), Quaternion.identity,
                new Vector3(0.02f, 0.14f, 0.02f), industrialMetal, keepCollider: false);

            // 2D. Compact Writing Desk (North Wall, X in [20.92, 22.18], Z in [24.22, 24.76])
            Transform desk = EnsureHotelSubgroup(furnGroup, "Room111B_Furn_Desk");
            EnsureHotelBox(desk, "Desk_Top",
                new Vector3(21.55f, BaseY + 0.74f, 24.49f), Quaternion.identity,
                new Vector3(1.26f, 0.05f, 0.54f), woodMat, keepCollider: true);
            EnsureHotelBox(desk, "Desk_LegW",
                new Vector3(20.96f, BaseY + 0.36f, 24.49f), Quaternion.identity,
                new Vector3(0.06f, 0.72f, 0.50f), woodMat, keepCollider: true);
            EnsureHotelBox(desk, "Desk_LegE",
                new Vector3(22.14f, BaseY + 0.36f, 24.49f), Quaternion.identity,
                new Vector3(0.06f, 0.72f, 0.50f), woodMat, keepCollider: true);
            EnsureHotelBox(desk, "Desk_DrawerBox",
                new Vector3(21.92f, BaseY + 0.58f, 24.49f), Quaternion.identity,
                new Vector3(0.38f, 0.24f, 0.48f), woodMat, keepCollider: false);
            EnsureHotelBox(desk, "Desk_DrawerPull",
                new Vector3(21.92f, BaseY + 0.58f, 24.24f), Quaternion.identity,
                new Vector3(0.09f, 0.02f, 0.02f), industrialMetal, keepCollider: false);

            // 2E. Simple Wooden Chair neatly tucked under desk (X in [21.33, 21.77], Z in [24.18, 24.58])
            Transform chair = EnsureHotelSubgroup(furnGroup, "Room111B_Furn_Chair");
            EnsureHotelBox(chair, "Chair_Seat",
                new Vector3(21.55f, BaseY + 0.45f, 24.38f), Quaternion.identity,
                new Vector3(0.44f, 0.04f, 0.40f), woodMat, keepCollider: true);
            EnsureHotelBox(chair, "Chair_Backrest",
                new Vector3(21.55f, BaseY + 0.69f, 24.20f), Quaternion.identity,
                new Vector3(0.44f, 0.46f, 0.04f), woodMat, keepCollider: false);
            EnsureHotelBox(chair, "Chair_LegSW", new Vector3(21.36f, BaseY + 0.225f, 24.21f), Quaternion.identity, new Vector3(0.04f, 0.45f, 0.04f), woodMat, keepCollider: false);
            EnsureHotelBox(chair, "Chair_LegSE", new Vector3(21.74f, BaseY + 0.225f, 24.21f), Quaternion.identity, new Vector3(0.04f, 0.45f, 0.04f), woodMat, keepCollider: false);
            EnsureHotelBox(chair, "Chair_LegNW", new Vector3(21.36f, BaseY + 0.225f, 24.55f), Quaternion.identity, new Vector3(0.04f, 0.45f, 0.04f), woodMat, keepCollider: false);
            EnsureHotelBox(chair, "Chair_LegNE", new Vector3(21.74f, BaseY + 0.225f, 24.55f), Quaternion.identity, new Vector3(0.04f, 0.45f, 0.04f), woodMat, keepCollider: false);

            // 2F. Restrained Wall Mirror above desk (North Wall, zero reflection camera/RT cost)
            Transform mirror = EnsureHotelSubgroup(furnGroup, "Room111B_Furn_WallMirror");
            EnsureHotelBox(mirror, "WallMirror_Frame",
                new Vector3(21.55f, BaseY + 1.46f, 24.775f), Quaternion.identity,
                new Vector3(0.76f, 0.94f, 0.03f), woodMat, keepCollider: false);
            EnsureHotelBox(mirror, "WallMirror_Glass",
                new Vector3(21.55f, BaseY + 1.46f, 24.756f), Quaternion.identity,
                new Vector3(0.66f, 0.84f, 0.012f), mirrorMat, keepCollider: false);

            // 3. THE THRESHOLD OF TRUST — UNCONVENTIONAL EXIT INSIDE ROOM 111-B
            Transform thresholdGroup = EnsureHotelSubgroup(interiorRoot, "Room111B_ThresholdOfTrust");

            EnsureHotelBox(thresholdGroup, "Threshold_RecessJambS",
                new Vector3(24.24f, BaseY + 1.17f, 21.71f), Quaternion.identity,
                new Vector3(0.56f, 2.34f, 0.08f), columnConcrete, keepCollider: true);
            EnsureHotelBox(thresholdGroup, "Threshold_RecessJambN",
                new Vector3(24.24f, BaseY + 1.17f, 23.09f), Quaternion.identity,
                new Vector3(0.56f, 2.34f, 0.08f), columnConcrete, keepCollider: true);
            EnsureHotelBox(thresholdGroup, "Threshold_RecessHeader",
                new Vector3(24.24f, BaseY + 2.39f, 22.40f), Quaternion.identity,
                new Vector3(0.58f, 0.14f, 1.48f), columnConcrete, keepCollider: false);

            EnsureHotelBox(thresholdGroup, "Threshold_InnerRevealS",
                new Vector3(24.25f, BaseY + 1.16f, 21.755f), Quaternion.identity,
                new Vector3(0.50f, 2.30f, 0.015f), agedCeramic, keepCollider: false);
            EnsureHotelBox(thresholdGroup, "Threshold_InnerRevealN",
                new Vector3(24.25f, BaseY + 1.16f, 23.045f), Quaternion.identity,
                new Vector3(0.50f, 2.30f, 0.015f), agedCeramic, keepCollider: false);
            EnsureHotelBox(thresholdGroup, "Threshold_InnerRevealTop",
                new Vector3(24.25f, BaseY + 2.315f, 22.40f), Quaternion.identity,
                new Vector3(0.50f, 0.015f, 1.29f), agedCeramic, keepCollider: false);

            EnsureHotelBox(thresholdGroup, "Threshold_FloorSeam",
                new Vector3(23.08f, BaseY + 0.006f, 22.40f), Quaternion.identity,
                new Vector3(2.86f, 0.005f, 0.048f), industrialMetal, keepCollider: false);
            EnsureHotelBox(thresholdGroup, "Threshold_SillPlate",
                new Vector3(23.98f, BaseY + 0.0065f, 22.40f), Quaternion.identity,
                new Vector3(0.12f, 0.007f, 1.32f), elevatorMetal, keepCollider: false);

            EnsureHotelBox(thresholdGroup, "Threshold_OvercastDaylightPlane",
                new Vector3(24.495f, BaseY + 1.16f, 22.40f), Quaternion.Euler(0f, -90f, 0f),
                new Vector3(1.28f, 2.30f, 0.015f), thresholdHazeMat, keepCollider: false);

            Transform trigTf = thresholdGroup.Find("Room111B_Threshold_TriggerVolume");
            GameObject trigGo;
            if (trigTf != null)
            {
                trigGo = trigTf.gameObject;
            }
            else
            {
                trigGo = new GameObject("Room111B_Threshold_TriggerVolume");
                trigGo.transform.SetParent(thresholdGroup, false);
            }
            trigGo.transform.position = new Vector3(24.26f, BaseY + 1.15f, 22.40f);
            trigGo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            trigGo.transform.localScale = Vector3.one;

            BoxCollider trigBox = trigGo.GetComponent<BoxCollider>();
            if (trigBox == null) trigBox = trigGo.AddComponent<BoxCollider>();
            trigBox.isTrigger = true;
            trigBox.center = Vector3.zero;
            trigBox.size = new Vector3(1.10f, 2.20f, 0.44f);

            RemanenciaThresholdOfTrustTrigger trustTrigger = trigGo.GetComponent<RemanenciaThresholdOfTrustTrigger>();
            if (trustTrigger == null) trustTrigger = trigGo.AddComponent<RemanenciaThresholdOfTrustTrigger>();
            trustTrigger.crossingPlaneX = 23.92f;
            trustTrigger.minZ = 21.80f;
            trustTrigger.maxZ = 23.00f;
            trustTrigger.floorY = BaseY;
            trustTrigger.maxVerticalOffset = 1.60f;

            // 4. INTERIOR-ONLY HOTEL ENTRANCE APPEARANCE & ONE-WAY OBSERVATION ILLUSION
            Transform entGroup = EnsureHotelSubgroup(interiorRoot, "Room111B_InteriorEntranceIllusion");
            entGroup.position = new Vector3(19.79f, BaseY, 8.80f);
            entGroup.rotation = Quaternion.Euler(0f, -90f, 0f);
            entGroup.localScale = Vector3.one;

            EnsureHotelBox(entGroup, "InteriorEntrance_FrameL",
                entGroup.TransformPoint(new Vector3(-0.74f, 1.08f, 0.02f)), entGroup.rotation,
                new Vector3(0.09f, 2.16f, 0.09f), industrialMetal, keepCollider: false);
            EnsureHotelBox(entGroup, "InteriorEntrance_FrameR",
                entGroup.TransformPoint(new Vector3(0.74f, 1.08f, 0.02f)), entGroup.rotation,
                new Vector3(0.09f, 2.16f, 0.09f), industrialMetal, keepCollider: false);
            EnsureHotelBox(entGroup, "InteriorEntrance_FrameTop",
                entGroup.TransformPoint(new Vector3(0.00f, 2.14f, 0.02f)), entGroup.rotation,
                new Vector3(1.56f, 0.09f, 0.09f), industrialMetal, keepCollider: false);
            EnsureHotelBox(entGroup, "InteriorEntrance_CenterMullion",
                entGroup.TransformPoint(new Vector3(0.00f, 1.06f, 0.035f)), entGroup.rotation,
                new Vector3(0.06f, 2.08f, 0.06f), industrialMetal, keepCollider: false);
            EnsureHotelBox(entGroup, "InteriorEntrance_Kickplate",
                entGroup.TransformPoint(new Vector3(0.00f, 0.19f, 0.035f)), entGroup.rotation,
                new Vector3(1.40f, 0.38f, 0.055f), industrialMetal, keepCollider: false);
            EnsureHotelBox(entGroup, "InteriorEntrance_MidRail",
                entGroup.TransformPoint(new Vector3(0.00f, 1.02f, 0.042f)), entGroup.rotation,
                new Vector3(1.40f, 0.055f, 0.045f), industrialMetal, keepCollider: false);
            EnsureHotelBox(entGroup, "InteriorEntrance_HandleL",
                entGroup.TransformPoint(new Vector3(-0.11f, 1.06f, 0.075f)), entGroup.rotation,
                new Vector3(0.024f, 0.34f, 0.036f), elevatorMetal, keepCollider: false);
            EnsureHotelBox(entGroup, "InteriorEntrance_HandleR",
                entGroup.TransformPoint(new Vector3(0.11f, 1.06f, 0.075f)), entGroup.rotation,
                new Vector3(0.024f, 0.34f, 0.036f), elevatorMetal, keepCollider: false);

            // Remove legacy split glass panes if migrating from earlier draft
            Transform oldPaneL = entGroup.Find("InteriorEntrance_GlassPane_L");
            if (oldPaneL != null) UnityEngine.Object.DestroyImmediate(oldPaneL.gameObject);
            Transform oldPaneR = entGroup.Find("InteriorEntrance_GlassPane_R");
            if (oldPaneR != null) UnityEngine.Object.DestroyImmediate(oldPaneR.gameObject);

            // Single continuous true-aspect Av. Benito Juárez observation glass plane framed behind the hotel double-door mullions
            GameObject unifiedPane = EnsureHotelBox(entGroup, "InteriorEntrance_GlassPane_Unified",
                entGroup.TransformPoint(new Vector3(0.00f, 1.24f, 0.014f)), entGroup.rotation,
                new Vector3(1.36f, 1.72f, 0.012f), oneWayGlassMat, keepCollider: false);

            RemanenciaOneWayEntranceView oneWayView = entGroup.GetComponent<RemanenciaOneWayEntranceView>();
            if (oneWayView == null) oneWayView = entGroup.gameObject.AddComponent<RemanenciaOneWayEntranceView>();
            oneWayView.unifiedGlassPane = unifiedPane.GetComponent<Renderer>();
        }

        private static string EnsureRoom111BFloorTileTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color grout = new Color(0.28f, 0.26f, 0.24f);
            Color tileA = new Color(0.55f, 0.49f, 0.43f);
            Color tileB = new Color(0.51f, 0.46f, 0.41f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int gx = x % 64;
                    int gy = y % 64;
                    bool isGrout = gx < 3 || gy < 3;
                    int cellId = (x / 64) + (y / 64) * 4;
                    Color baseCol = ((x / 64 + y / 64) % 2 == 0) ? tileA : tileB;
                    float speckle = (PeriodicHash(x, y, w, h, 7121 + cellId * 17) - 0.5f) * 0.055f;
                    float wear = (PeriodicFbm((float)x / w, (float)y / h, 4, 4, 2, 7129) - 0.5f) * 0.06f;
                    Color c = isGrout
                        ? grout
                        : new Color(
                            Mathf.Clamp01(baseCol.r + speckle + wear),
                            Mathf.Clamp01(baseCol.g + speckle + wear),
                            Mathf.Clamp01(baseCol.b + speckle + wear));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureThresholdOvercastHazeTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 384;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color groundCol = new Color(0.62f, 0.62f, 0.60f);
            Color horizonCol = new Color(0.88f, 0.89f, 0.87f);
            Color upperSkyCol = new Color(0.75f, 0.80f, 0.85f);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                Color band = v < 0.36f
                    ? Color.Lerp(groundCol, horizonCol, Mathf.SmoothStep(0.05f, 0.36f, v))
                    : Color.Lerp(horizonCol, upperSkyCol, Mathf.SmoothStep(0.36f, 0.96f, v));

                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    float mist = (PeriodicFbm(u, v, 3, 3, 2, 7127) - 0.5f) * 0.05f;
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float softVignette = Mathf.Lerp(0.84f, 1.0f, Mathf.SmoothStep(0f, 0.12f, edge));
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01((band.r + mist) * softVignette),
                        Mathf.Clamp01((band.g + mist) * softVignette),
                        Mathf.Clamp01((band.b + mist) * softVignette)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureFallbackSyntheticStreetTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 192;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                Color c = v < 0.42f
                    ? Color.Lerp(new Color(0.26f, 0.27f, 0.28f), new Color(0.50f, 0.49f, 0.46f), v / 0.42f)
                    : Color.Lerp(new Color(0.58f, 0.62f, 0.66f), new Color(0.46f, 0.54f, 0.64f), (v - 0.42f) / 0.58f);
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static void BuildOrUpdateHotelFirstLivingMicrofauna(Transform backroomsRoot)
        {
            // Reuse existing 07.7 512x512 procedural texture (ZERO new textures, ZERO emission)
            const string existingFungalAtlasTex = "Assets/Textures/Environment/T_Remanencia_Ecology_FungalCap.png";
            Material bodyMat = CreateOpaqueTexturedMat(MicrofaunaBodyMatPath, existingFungalAtlasTex, new Color(0.72f, 0.67f, 0.59f), 0.28f);
            Mesh bodyMesh = EnsureEcologyMeshAsset(MicrofaunaBodyMeshPath, BuildProceduralMicrofaunaBodyMesh);

            Transform microRoot = EnsureHotelSubgroup(backroomsRoot, HotelFirstLivingMicrofaunaRootName);

            // =========================================================================
            // PRIMARY ENCOUNTER — ZONE C: HOUSEKEEPING UTILITY ROOM (SW Pipe Risers)
            //   Concealed at (-15.765, BaseY+0.001, 18.445) behind Copper Pipe Riser A
            //   (-15.72, 18.45, Ø 0.082m) & its floor flange (Ø 0.160m). Emerges ~17.5 cm
            //   beside Faunal_Utility_RiserBase_ResidueA toward the mycelium edge, pauses
            //   briefly with a subtle heading shift, and retreats back behind the copper riser.
            //   > 5.2 m from Hotel_Evidence_Cobalt60RumorNote (-12.75, BaseY+1.38, 23.27).
            // =========================================================================
            Vector3[] utilWaypoints =
            {
                new Vector3(-15.765f, BaseY + 0.001f, 18.445f), // [0] Occluded behind Copper Riser A & floor flange
                new Vector3(-15.655f, BaseY + 0.001f, 18.385f), // [1] Emerges past SE rim of riser flange
                new Vector3(-15.595f, BaseY + 0.001f, 18.435f)  // [2] Brief pause near mycelium/cuticle edge (~17.5 cm excursion)
            };
            EnsureMicrofaunaEncounter(
                microRoot, "Microfauna_Utility_Encounter", bodyMesh, bodyMat,
                utilWaypoints, Vector3.up,
                activationRadius: 4.2f, deactivationRadius: 5.6f, startleRetreatRadius: 0.85f,
                crawlSpeed: 0.082f, retreatSpeedMult: 1.45f,
                idleMin: 1.15f, idleMax: 2.30f, pauseSec: 0.85f,
                cooldownMin: 11.5f, cooldownMax: 15.5f, phaseSeed: 7901);

            // =========================================================================
            // SECONDARY ENCOUNTER — ZONE B: MAINTENANCE CORRIDOR (Baseboard / Residue Crevice)
            //   Concealed at (-8.738, BaseY+0.001, 21.845) inside the concrete baseboard seam
            //   & dark embedded residue crust (Faunal_Maint_WallFloorJoint_ResidueA at -8.775, 21.84).
            //   Emerges ~14.8 cm along the damp floor seam toward the mycelium edge, pauses briefly,
            //   and retreats cleanly back beneath the baseboard/residue recess.
            //   > 1.45 m below Hotel_Evidence_MaintenanceRecord (-8.73, BaseY+1.46, 22.45).
            // =========================================================================
            Vector3[] maintWaypoints =
            {
                new Vector3(-8.712f, BaseY + 0.001f, 21.845f), // [0] Fully occluded inside concrete baseboard wall-floor seam
                new Vector3(-8.815f, BaseY + 0.001f, 21.890f), // [1] Slips out past dark residue edge
                new Vector3(-8.855f, BaseY + 0.001f, 21.955f)  // [2] Brief pause near mycelium margin (~18.8 cm path)
            };
            EnsureMicrofaunaEncounter(
                microRoot, "Microfauna_Maintenance_Encounter", bodyMesh, bodyMat,
                maintWaypoints, Vector3.up,
                activationRadius: 3.6f, deactivationRadius: 5.0f, startleRetreatRadius: 0.85f,
                crawlSpeed: 0.076f, retreatSpeedMult: 1.50f,
                idleMin: 1.35f, idleMax: 2.55f, pauseSec: 0.75f,
                cooldownMin: 12.5f, cooldownMax: 17.0f, phaseSeed: 7902);
        }

        private static GameObject EnsureMicrofaunaEncounter(
            Transform parent, string name, Mesh bodyMesh, Material bodyMat,
            Vector3[] waypoints, Vector3 surfaceNormal,
            float activationRadius, float deactivationRadius, float startleRetreatRadius,
            float crawlSpeed, float retreatSpeedMult,
            float idleMin, float idleMax, float pauseSec,
            float cooldownMin, float cooldownMax, int phaseSeed)
        {
            Vector3 initialForward = Vector3.ProjectOnPlane(waypoints[1] - waypoints[0], surfaceNormal);
            if (initialForward.sqrMagnitude < 1e-6f) initialForward = Vector3.forward;
            Quaternion initialRot = Quaternion.LookRotation(initialForward.normalized, surfaceNormal.normalized);

            GameObject go = EnsureOrganicMeshObject(parent, name, bodyMesh, bodyMat, waypoints[0], initialRot, Vector3.one);

            RemanenciaAmbientMicrofaunaController ctrl = go.GetComponent<RemanenciaAmbientMicrofaunaController>();
            if (ctrl == null) ctrl = go.AddComponent<RemanenciaAmbientMicrofaunaController>();

            ctrl.waypoints = waypoints;
            ctrl.surfaceNormal = surfaceNormal.normalized;
            ctrl.activationRadius = activationRadius;
            ctrl.deactivationRadius = deactivationRadius;
            ctrl.startleRetreatRadius = startleRetreatRadius;
            ctrl.crawlSpeed = crawlSpeed;
            ctrl.retreatSpeedMultiplier = retreatSpeedMult;
            ctrl.idleMinSeconds = idleMin;
            ctrl.idleMaxSeconds = idleMax;
            ctrl.pauseSeconds = pauseSec;
            ctrl.cooldownMinSeconds = cooldownMin;
            ctrl.cooldownMaxSeconds = cooldownMax;
            ctrl.phaseSeed = phaseSeed;
            ctrl.undulationFrequency = 11.5f;
            ctrl.lateralYawAmplitudeDeg = 4.5f;
            ctrl.axialPulseAmplitude = 0.055f;
            ctrl.pauseProbeYawDeg = 14.0f;
            ctrl.ResetToConcealedState();

            // Guarantee zero unwanted physics/gameplay components
            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            return go;
        }

        private static Mesh BuildProceduralMicrofaunaBodyMesh()
        {
            // Compact, elongated, subtly 7-segmented unidentified micro-organism (~3.6 cm long, 1.1 cm wide, 0.85 cm tall).
            // Local origin (0,0,0) rests flush on crawling surface (+Y up, +Z forward).
            // Strictly ambiguous anatomy: NO eyes, NO face, NO distinct head capsule, NO wings, NO antennae,
            // NO mandibles, NO spikes, NO insect/spider/larval silhouette.
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            const float bodyLength = 0.036f; // 3.6 cm (within 2.5 - 4.0 cm requirement)
            const int lengthSteps = 28;
            const int radialSteps = 12;

            int gridStart = verts.Count;
            for (int i = 0; i <= lengthSteps; i++)
            {
                float tl = (float)i / lengthSteps; // 0 = posterior tip, 1 = blunt anterior pole
                float z = (tl - 0.5f) * bodyLength;

                // Smooth asymmetric fusiform envelope (slightly fuller mid-anterior, smoothly tapered posterior)
                float baseEnv = Mathf.Sin(Mathf.Pow(tl, 0.82f) * Mathf.PI);
                // 7 subtle organic segmentation constrictions along the dorsal carapace
                float segRipple = (tl > 0.08f && tl < 0.92f)
                    ? (0.91f + 0.09f * Mathf.Abs(Mathf.Sin(tl * Mathf.PI * 7f)))
                    : 1f;

                float halfW = 0.0055f * baseEnv * segRipple;
                float height = 0.0082f * baseEnv * (0.94f + 0.06f * segRipple);
                float ventralLift = 0.0008f + 0.0006f * (1f - baseEnv);

                for (int j = 0; j <= radialSteps; j++)
                {
                    float ta = (float)j / radialSteps;
                    float ang = ta * Mathf.PI * 2f; // 0 = right, PI/2 = dorsal crest, PI = left, 3PI/2 = ventral belly
                    float cx = Mathf.Cos(ang);
                    float sy = Mathf.Sin(ang);

                    // Gently flattened ventral belly hugging surface, smoothly arched dorsal back
                    float y = sy >= 0f
                        ? ventralLift + sy * height
                        : ventralLift + sy * (height * 0.14f);
                    float x = cx * halfW;

                    verts.Add(new Vector3(x, Mathf.Max(0.0003f, y), z));
                    // UV v mapped to T_Remanencia_Ecology_FungalCap.png: dorsal crest warm pale taupe (0.64..0.86),
                    // dark natural contact shadow under belly (0.30..0.44)
                    float dorsalFactor = 0.5f + 0.5f * sy;
                    float vCoord = Mathf.Lerp(0.32f, 0.86f, dorsalFactor);
                    uvs.Add(new Vector2(tl, vCoord));
                }
            }

            int stride = radialSteps + 1;
            for (int i = 0; i < lengthSteps; i++)
            {
                int r0 = gridStart + i * stride;
                int r1 = gridStart + (i + 1) * stride;
                for (int j = 0; j < radialSteps; j++)
                {
                    tris.Add(r0 + j); tris.Add(r1 + j); tris.Add(r0 + j + 1);
                    tris.Add(r0 + j + 1); tris.Add(r1 + j); tris.Add(r1 + j + 1);
                }
            }

            // 4 pairs of tiny, subtle recessed ventral locomotion nubs/pads (2.6 mm, tucked low beneath mid segments)
            float[] padZs = { -0.0085f, -0.0025f, 0.0035f, 0.0090f };
            for (int p = 0; p < padZs.Length; p++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pRoot = new Vector3(side * 0.0032f, 0.0022f, padZs[p]);
                    Vector3 pMid = new Vector3(side * 0.0056f, 0.0014f, padZs[p] + 0.0004f);
                    Vector3 pTip = new Vector3(side * 0.0066f, 0.0002f, padZs[p] + 0.0006f);
                    AddCurvedTubeWithVRange(verts, uvs, tris,
                        new[] { pRoot, pMid, pTip },
                        new[] { 0.00095f, 0.00075f, 0.00045f },
                        sides: 4, vStart: 0.34f, vEnd: 0.48f);
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static GameObject EnsureOrganicMeshObject(
            Transform parent, string name, Mesh mesh, Material mat, Vector3 worldPos, Quaternion worldRot, Vector3 scale)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
            }
            go.transform.position = worldPos;
            go.transform.rotation = worldRot;
            go.transform.localScale = scale;

            MeshFilter mf = go.GetComponent<MeshFilter>();
            if (mf == null) mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr == null) mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            return go;
        }

        private static Mesh EnsureEcologyMeshAsset(string assetPath, Func<Mesh> generator)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            Mesh built = generator();
            built.name = Path.GetFileNameWithoutExtension(assetPath);
            if (existing != null)
            {
                existing.Clear();
                existing.vertices = built.vertices;
                existing.normals = built.normals;
                existing.uv = built.uv;
                existing.triangles = built.triangles;
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(built);
                return existing;
            }

            AssetDatabase.CreateAsset(built, assetPath);
            return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        }

        private static Mesh BuildProceduralMyceliumWebMesh()
        {
            // Oriented in local XY with +Z pointing strictly outward from the host surface (clockwise from +Z):
            //   1) Conformal 1x1 decal quad sampling the 512x512 RGBA asymmetric dendritic hyphal fan texture
            //   2) 6 sinuous, meandering, ultra-fine 3D rhizomorph cord veins hugging the surface (zero radial spikes!)
            var verts = new List<Vector3>
            {
                new Vector3(-0.5f, -0.5f, 0.001f),
                new Vector3( 0.5f, -0.5f, 0.001f),
                new Vector3(-0.5f,  0.5f, 0.001f),
                new Vector3( 0.5f,  0.5f, 0.001f)
            };
            var uvs = new List<Vector2>
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            var tris = new List<int> { 0, 1, 2, 2, 1, 3 };

            var rng = new System.Random(7711);
            int mainVeins = 6;
            for (int v = 0; v < mainVeins; v++)
            {
                float ang = (v / (float)mainVeins) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.55f;
                float len = 0.16f + (float)rng.NextDouble() * 0.14f;
                var pts = new Vector3[9];
                var rads = new float[9];
                Vector2 cur = Vector2.zero;
                for (int k = 0; k < 9; k++)
                {
                    float t = k / 8f;
                    float reliefZ = Mathf.Lerp(0.005f, 0.001f, t);
                    pts[k] = new Vector3(cur.x, cur.y, reliefZ);
                    rads[k] = Mathf.Lerp(0.0042f, 0.0008f, t);
                    ang += Mathf.Sin(k * 1.4f + v) * 0.36f + (float)(rng.NextDouble() - 0.5) * 0.35f;
                    cur += new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (len / 8f);
                }
                AddCurvedTubeCustomUV(verts, uvs, tris, pts, rads, 5, uvCenter: new Vector2(0.5f, 0.5f));
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }


        private static void AddCurvedTubeCustomUV(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3[] pts, float[] radii, int sides, Vector2 uvCenter)
        {
            int ringStart = verts.Count;
            for (int p = 0; p < pts.Length; p++)
            {
                Vector3 tangent = p == 0 ? (pts[1] - pts[0]) : (p == pts.Length - 1 ? (pts[p] - pts[p - 1]) : (pts[p + 1] - pts[p - 1]));
                tangent = tangent.sqrMagnitude > 1e-6f ? tangent.normalized : Vector3.up;
                Vector3 upRef = Mathf.Abs(Vector3.Dot(tangent, Vector3.forward)) > 0.92f ? Vector3.up : Vector3.forward;
                Vector3 right = Vector3.Cross(upRef, tangent).normalized;
                Vector3 binorm = Vector3.Cross(tangent, right).normalized;

                for (int s = 0; s <= sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f;
                    Vector3 radial = right * Mathf.Cos(a) + binorm * Mathf.Sin(a);
                    verts.Add(pts[p] + radial * radii[p]);
                    uvs.Add(uvCenter); // Sample opaque ivory core of dendritic texture
                }
            }

            int stride = sides + 1;
            for (int p = 0; p < pts.Length - 1; p++)
            {
                int r0 = ringStart + p * stride;
                int r1 = ringStart + (p + 1) * stride;
                for (int s = 0; s < sides; s++)
                {
                    tris.Add(r0 + s); tris.Add(r1 + s); tris.Add(r0 + s + 1);
                    tris.Add(r0 + s + 1); tris.Add(r1 + s); tris.Add(r1 + s + 1);
                }
            }
        }

        private static Mesh BuildProceduralFungalClusterMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 15 natural multi-tiered fruiting bodies (0.044m emerging primordia up to 0.255m smooth dome/bell caps)
            (Vector2 off, float height, float capR, Vector2 lean)[] bodies =
            {
                (new Vector2( 0.00f,  0.00f), 0.250f, 0.084f, new Vector2( 0.032f,  0.022f)),
                (new Vector2( 0.11f, -0.05f), 0.202f, 0.070f, new Vector2( 0.048f, -0.028f)),
                (new Vector2(-0.10f,  0.06f), 0.182f, 0.065f, new Vector2(-0.042f,  0.034f)),
                (new Vector2(-0.03f, -0.12f), 0.152f, 0.056f, new Vector2(-0.018f, -0.044f)),
                (new Vector2( 0.07f,  0.11f), 0.140f, 0.052f, new Vector2( 0.030f,  0.042f)),
                (new Vector2(-0.15f, -0.05f), 0.120f, 0.046f, new Vector2(-0.045f, -0.018f)),
                (new Vector2( 0.17f,  0.04f), 0.108f, 0.042f, new Vector2( 0.042f,  0.016f)),
                (new Vector2(-0.08f,  0.16f), 0.094f, 0.038f, new Vector2(-0.024f,  0.038f)),
                (new Vector2( 0.05f, -0.18f), 0.086f, 0.035f, new Vector2( 0.018f, -0.034f)),
                (new Vector2( 0.15f, -0.13f), 0.072f, 0.031f, new Vector2( 0.026f, -0.022f)),
                (new Vector2(-0.18f,  0.09f), 0.066f, 0.029f, new Vector2(-0.030f,  0.020f)),
                (new Vector2( 0.00f,  0.19f), 0.058f, 0.025f, new Vector2( 0.008f,  0.024f)),
                (new Vector2(-0.11f, -0.16f), 0.052f, 0.023f, new Vector2(-0.016f, -0.018f)),
                (new Vector2( 0.21f, -0.02f), 0.046f, 0.021f, new Vector2( 0.020f, -0.006f)),
                (new Vector2(-0.21f, -0.01f), 0.042f, 0.019f, new Vector2(-0.018f,  0.006f))
            };

            for (int b = 0; b < bodies.Length; b++)
            {
                var item = bodies[b];
                Vector3 p0 = new Vector3(item.off.x, 0f, item.off.y);
                Vector3 p1 = p0 + new Vector3(item.lean.x * 0.25f, item.height * 0.32f, item.lean.y * 0.25f);
                Vector3 p2 = p0 + new Vector3(item.lean.x * 0.72f, item.height * 0.68f, item.lean.y * 0.72f);
                Vector3 pTop = p0 + new Vector3(item.lean.x, item.height, item.lean.y);

                // Sinuous 10-sided tapered stem mapped to UV v=[0.26..0.54]
                AddCurvedTubeWithVRange(verts, uvs, tris,
                    new[] { p0, p1, p2, pTop },
                    new[] { item.capR * 0.34f, item.capR * 0.21f, item.capR * 0.16f, item.capR * 0.19f },
                    sides: 10, vStart: 0.26f, vEnd: 0.54f);

                // Smooth 22-sided campanulate/convex dome cap (zero polygonal star spikes!)
                const int sides = 22;
                Vector3 capAxis = (pTop - p2).normalized;
                Quaternion capRot = Quaternion.FromToRotation(Vector3.up, capAxis);

                int centerTop = verts.Count;
                verts.Add(pTop + capRot * new Vector3(0f, item.capR * 0.48f, 0f));
                uvs.Add(new Vector2(0.5f, 0.98f));

                int upperDome = verts.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float a = (i / (float)sides) * Mathf.PI * 2f;
                    float asym = 0.96f + 0.05f * Mathf.Sin(a * 2f + b);
                    Vector3 local = new Vector3(Mathf.Cos(a) * item.capR * 0.44f * asym, item.capR * 0.40f, Mathf.Sin(a) * item.capR * 0.44f * asym);
                    verts.Add(pTop + capRot * local);
                    uvs.Add(new Vector2((float)i / sides, 0.86f));
                }

                int midDome = verts.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float a = (i / (float)sides) * Mathf.PI * 2f;
                    float asym = 0.94f + 0.06f * Mathf.Sin(a * 2f + b * 1.3f) + 0.03f * Mathf.Cos(a * 3f - b);
                    Vector3 local = new Vector3(Mathf.Cos(a) * item.capR * 0.80f * asym, item.capR * 0.22f, Mathf.Sin(a) * item.capR * 0.80f * asym);
                    verts.Add(pTop + capRot * local);
                    uvs.Add(new Vector2((float)i / sides, 0.73f));
                }

                int outerRim = verts.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float a = (i / (float)sides) * Mathf.PI * 2f;
                    float wave = 0.93f + 0.07f * Mathf.Sin(a * 2f + b * 1.3f) + 0.035f * Mathf.Sin(a * 5f + b);
                    float rOut = item.capR * wave;
                    float yOut = item.capR * (-0.02f + 0.035f * Mathf.Cos(a * 3f + b));
                    verts.Add(pTop + capRot * new Vector3(Mathf.Cos(a) * rOut, yOut, Mathf.Sin(a) * rOut));
                    uvs.Add(new Vector2((float)i / sides, 0.60f));
                }

                // Underside gill rim & recessed dark gill hub (v = 0.22 -> 0.04)
                int gillRim = verts.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float a = (i / (float)sides) * Mathf.PI * 2f;
                    float wave = 0.92f + 0.07f * Mathf.Sin(a * 2f + b * 1.3f);
                    float rOut = item.capR * wave * 0.94f;
                    float pleatY = ((i % 2 == 0) ? -0.02f : -0.045f) * item.capR;
                    verts.Add(pTop + capRot * new Vector3(Mathf.Cos(a) * rOut, pleatY, Mathf.Sin(a) * rOut));
                    uvs.Add(new Vector2((float)i / sides, 0.22f));
                }
                int gillCenter = verts.Count;
                verts.Add(pTop + capRot * new Vector3(0f, item.capR * 0.08f, 0f));
                uvs.Add(new Vector2(0.5f, 0.05f));

                for (int i = 0; i < sides; i++)
                {
                    tris.Add(centerTop); tris.Add(upperDome + i + 1); tris.Add(upperDome + i);

                    tris.Add(upperDome + i); tris.Add(upperDome + i + 1); tris.Add(midDome + i);
                    tris.Add(midDome + i);   tris.Add(upperDome + i + 1); tris.Add(midDome + i + 1);

                    tris.Add(midDome + i);   tris.Add(midDome + i + 1);   tris.Add(outerRim + i);
                    tris.Add(outerRim + i);  tris.Add(midDome + i + 1);   tris.Add(outerRim + i + 1);

                    tris.Add(outerRim + i);  tris.Add(outerRim + i + 1);  tris.Add(gillRim + i);
                    tris.Add(gillRim + i);   tris.Add(outerRim + i + 1);  tris.Add(gillRim + i + 1);

                    tris.Add(gillCenter);    tris.Add(gillRim + i);       tris.Add(gillRim + i + 1);
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }


        private static Mesh BuildProceduralFungalBracketMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 7 fleshy, smooth kidney/oyster polypore shelf brackets embedded -0.015m into wall seam & projecting along +Z
            (Vector3 off, float radiusX, float depthZ, float thickY, float tiltZ)[] shelves =
            {
                (new Vector3( 0.00f,  0.00f, -0.015f), 0.160f, 0.145f, 0.032f,  0f),
                (new Vector3(-0.07f,  0.055f, -0.015f), 0.125f, 0.112f, 0.025f,  5f),
                (new Vector3( 0.08f, -0.050f, -0.015f), 0.132f, 0.118f, 0.026f, -4f),
                (new Vector3(-0.03f, -0.105f, -0.015f), 0.105f, 0.094f, 0.021f,  3f),
                (new Vector3( 0.04f,  0.108f, -0.015f), 0.096f, 0.086f, 0.020f, -6f),
                (new Vector3(-0.11f, -0.025f, -0.015f), 0.082f, 0.074f, 0.018f,  7f),
                (new Vector3( 0.11f,  0.045f, -0.015f), 0.076f, 0.068f, 0.017f, -7f)
            };

            const int rings = 4;
            const int segs = 20;
            for (int s = 0; s < shelves.Length; s++)
            {
                var sh = shelves[s];
                Quaternion tilt = Quaternion.Euler(0f, 0f, sh.tiltZ);

                int topGridStart = verts.Count;
                for (int r = 0; r <= rings; r++)
                {
                    float tr = (float)r / rings;
                    float vCoord = Mathf.Lerp(0.97f, 0.60f, tr);
                    float archY = sh.thickY * Mathf.Cos(tr * Mathf.PI * 0.45f);
                    for (int i = 0; i <= segs; i++)
                    {
                        float ti = (float)i / segs;
                        float a = Mathf.Lerp(-Mathf.PI * 0.48f, Mathf.PI * 0.48f, ti);
                        // Smooth organic oyster/polypore kidney margin (zero jagged sawtooth!)
                        float smoothLobe = 1f + tr * (0.09f * Mathf.Sin(ti * Mathf.PI * 3f + s * 1.4f) + 0.04f * Mathf.Cos(ti * Mathf.PI * 5f - s));
                        Vector3 local = new Vector3(
                            Mathf.Sin(a) * sh.radiusX * tr * smoothLobe,
                            archY + tr * Mathf.Sin(ti * Mathf.PI * 2f + s) * 0.006f,
                            Mathf.Cos(a) * sh.depthZ * tr * smoothLobe);
                        verts.Add(sh.off + tilt * local);
                        uvs.Add(new Vector2(ti, vCoord));
                    }
                }

                int stride = segs + 1;
                for (int r = 0; r < rings; r++)
                {
                    int r0 = topGridStart + r * stride;
                    int r1 = topGridStart + (r + 1) * stride;
                    for (int i = 0; i < segs; i++)
                    {
                        tris.Add(r0 + i); tris.Add(r0 + i + 1); tris.Add(r1 + i);
                        tris.Add(r1 + i); tris.Add(r0 + i + 1); tris.Add(r1 + i + 1);
                    }
                }

                // Dark pored/gilled underside fan (v: 0.05..0.22)
                int botRoot = verts.Count;
                verts.Add(sh.off + tilt * new Vector3(0f, -sh.thickY * 1.15f, 0.004f));
                uvs.Add(new Vector2(0.5f, 0.05f));
                int botRim = verts.Count;
                int outerTopRow = topGridStart + rings * stride;
                for (int i = 0; i <= segs; i++)
                {
                    Vector3 topPt = verts[outerTopRow + i];
                    verts.Add(topPt - new Vector3(0f, sh.thickY * 0.35f, 0f));
                    uvs.Add(new Vector2((float)i / segs, 0.22f));
                }
                for (int i = 0; i < segs; i++)
                {
                    // Lip connect
                    tris.Add(outerTopRow + i); tris.Add(outerTopRow + i + 1); tris.Add(botRim + i);
                    tris.Add(botRim + i); tris.Add(outerTopRow + i + 1); tris.Add(botRim + i + 1);
                    // Underside fan
                    tris.Add(botRoot); tris.Add(botRim + i + 1); tris.Add(botRim + i);
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }


        private static Mesh BuildProceduralVegetalRootMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var rng = new System.Random(7744);

            // 8 gnarled woody-mineral primary roots hugging the slab and dipping cleanly INTO concrete joints (-0.004m at tip)
            for (int r = 0; r < 8; r++)
            {
                float ang = (r / 8f) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.32f;
                float len = 0.38f + (float)rng.NextDouble() * 0.30f;
                var pts = new Vector3[7];
                var rads = new float[7];
                Vector3 p = new Vector3(0f, 0.016f, 0f);
                for (int k = 0; k < 7; k++)
                {
                    float t = k / 6f;
                    float gnarlH = Mathf.Sin(t * Mathf.PI * 2f + r) * 0.007f * (1f - t) + Mathf.Lerp(0.016f, -0.004f, t);
                    pts[k] = new Vector3(p.x, gnarlH, p.z);
                    rads[k] = Mathf.Lerp(0.020f, 0.0028f, t);
                    if (k == 3)
                    {
                        float fAng = ang + (r % 2 == 0 ? 0.62f : -0.62f);
                        Vector3 fp = pts[k];
                        var fPts = new Vector3[4];
                        var fRads = new float[4];
                        for (int fk = 0; fk < 4; fk++)
                        {
                            float ft = fk / 3f;
                            fPts[fk] = new Vector3(fp.x, Mathf.Lerp(pts[k].y, -0.004f, ft), fp.z);
                            fRads[fk] = Mathf.Lerp(rads[k] * 0.78f, 0.0018f, ft);
                            fAng += (float)(rng.NextDouble() - 0.5) * 0.4f;
                            fp += new Vector3(Mathf.Cos(fAng), 0f, Mathf.Sin(fAng)) * (len * 0.15f);
                        }
                        AddCurvedTubeWithVRange(verts, uvs, tris, fPts, fRads, 6, 0.35f, 0.95f);
                    }
                    ang += (float)(rng.NextDouble() - 0.5) * 0.46f;
                    p += new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (len / 6f);
                }
                AddCurvedTubeWithVRange(verts, uvs, tris, pts, rads, 7, 0.05f, 0.95f);
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }


        private static Mesh BuildProceduralVegetalLeafTuftMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var rng = new System.Random(7755);

            // 26 sculpted 3D V-folded lanceolate desert-sage / concrete-crevice rosette blades in 4 natural tiers (zero blunt sticks!)
            (int count, float minH, float maxH, float minReach, float maxReach, float bladeW)[] tiers =
            {
                (5,  0.38f, 0.52f, 0.04f, 0.10f, 0.020f), // Tall central finely-pointed spear blades
                (6,  0.30f, 0.44f, 0.10f, 0.18f, 0.027f), // Inner upright spear blades
                (7,  0.22f, 0.35f, 0.18f, 0.28f, 0.032f), // Mid arching rosette blades
                (8,  0.12f, 0.23f, 0.26f, 0.38f, 0.028f)  // Outer spreading weathered blades
            };

            int globalIdx = 0;
            foreach (var tier in tiers)
            {
                for (int s = 0; s < tier.count; s++)
                {
                    float ang = (s / (float)tier.count) * Mathf.PI * 2f + globalIdx * 0.37f + (float)(rng.NextDouble() - 0.5) * 0.24f;
                    float height = Mathf.Lerp(tier.minH, tier.maxH, (float)rng.NextDouble());
                    float reach = Mathf.Lerp(tier.minReach, tier.maxReach, (float)rng.NextDouble());

                    Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                    Vector3 baseOff = dir * 0.015f + Vector3.up * 0.012f;

                    int baseVert = verts.Count;
                    const int segs = 6;
                    for (int k = 0; k <= segs; k++)
                    {
                        float t = (float)k / segs;
                        float wProfile = Mathf.Sin(Mathf.Pow(t, 0.78f) * Mathf.PI) * tier.bladeW + (1f - t) * 0.005f;
                        float rDist = t * reach + t * t * reach * 0.32f;
                        float yPos = t * height - t * t * t * height * 0.28f;
                        Vector3 center = baseOff + dir * rDist + Vector3.up * yPos;
                        Vector3 foldLift = Vector3.up * (wProfile * 0.38f);

                        verts.Add(center - side * wProfile + foldLift);
                        verts.Add(center);
                        verts.Add(center + side * wProfile + foldLift);

                        uvs.Add(new Vector2(0f, t));
                        uvs.Add(new Vector2(0.5f, t));
                        uvs.Add(new Vector2(1f, t));

                        if (k > 0)
                        {
                            int r0 = baseVert + (k - 1) * 3;
                            int r1 = baseVert + k * 3;
                            tris.Add(r0);     tris.Add(r1);     tris.Add(r0 + 1);
                            tris.Add(r0 + 1); tris.Add(r1);     tris.Add(r1 + 1);
                            tris.Add(r0 + 1); tris.Add(r1 + 1); tris.Add(r0 + 2);
                            tris.Add(r0 + 2); tris.Add(r1 + 1); tris.Add(r1 + 2);

                            tris.Add(r0);     tris.Add(r0 + 1); tris.Add(r1);
                            tris.Add(r0 + 1); tris.Add(r1 + 1); tris.Add(r1);
                            tris.Add(r0 + 1); tris.Add(r0 + 2); tris.Add(r1 + 1);
                            tris.Add(r0 + 2); tris.Add(r1 + 2); tris.Add(r1 + 1);
                        }
                    }
                    globalIdx++;
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }


        private static void AddCurvedTube(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3[] pts, float[] radii, int sides)
        {
            AddCurvedTubeWithVRange(verts, uvs, tris, pts, radii, sides, 0f, 1f);
        }

        private static void AddCurvedTubeWithVRange(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3[] pts, float[] radii, int sides, float vStart, float vEnd)
        {
            int ringStart = verts.Count;
            for (int p = 0; p < pts.Length; p++)
            {
                Vector3 tangent = p == 0 ? (pts[1] - pts[0]) : (p == pts.Length - 1 ? (pts[p] - pts[p - 1]) : (pts[p + 1] - pts[p - 1]));
                tangent = tangent.sqrMagnitude > 1e-6f ? tangent.normalized : Vector3.up;
                Vector3 upRef = Mathf.Abs(Vector3.Dot(tangent, Vector3.up)) > 0.92f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(upRef, tangent).normalized;
                Vector3 binorm = Vector3.Cross(tangent, right).normalized;

                float vCoord = Mathf.Lerp(vStart, vEnd, (float)p / Mathf.Max(1, pts.Length - 1));
                for (int s = 0; s <= sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f;
                    Vector3 radial = right * Mathf.Cos(a) + binorm * Mathf.Sin(a);
                    verts.Add(pts[p] + radial * radii[p]);
                    uvs.Add(new Vector2((float)s / sides, vCoord));
                }
            }

            int stride = sides + 1;
            for (int p = 0; p < pts.Length - 1; p++)
            {
                int r0 = ringStart + p * stride;
                int r1 = ringStart + (p + 1) * stride;
                for (int s = 0; s < sides; s++)
                {
                    tris.Add(r0 + s); tris.Add(r1 + s); tris.Add(r0 + s + 1);
                    tris.Add(r0 + s + 1); tris.Add(r1 + s); tris.Add(r1 + s + 1);
                }
            }
        }

        private static string EnsureDendriticMyceliumTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float[,] density = new float[size, size];
            var rng = new System.Random(8831);

            // Recursive dendritic hyphal tree painter (organic curved forks & lacy fan tips, zero border)
            void DrawBranch(Vector2 p, float angle, float len, float startRadius, int depth)
            {
                int steps = Mathf.Max(8, Mathf.CeilToInt(len * 1.4f));
                Vector2 cur = p;
                float curAng = angle;
                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    float rad = Mathf.Lerp(startRadius, Mathf.Max(0.85f, startRadius * 0.28f), t);
                    int ir = Mathf.CeilToInt(rad + 1.5f);
                    int cx = Mathf.RoundToInt(cur.x);
                    int cy = Mathf.RoundToInt(cur.y);
                    for (int dy = -ir; dy <= ir; dy++)
                    {
                        int py = cy + dy;
                        if (py < 8 || py >= size - 8) continue;
                        for (int dx = -ir; dx <= ir; dx++)
                        {
                            int px = cx + dx;
                            if (px < 8 || px >= size - 8) continue;
                            float d = Mathf.Sqrt((px - cur.x) * (px - cur.x) + (py - cur.y) * (py - cur.y));
                            float val = Mathf.Clamp01(1.15f - d / rad);
                            if (val > density[px, py]) density[px, py] = val;
                        }
                    }

                    curAng += (float)(rng.NextDouble() - 0.5) * 0.16f;
                    cur += new Vector2(Mathf.Cos(curAng), Mathf.Sin(curAng)) * (len / steps);

                    if (depth > 0 && (i == steps / 3 || i == (steps * 2) / 3 || i == steps - 1))
                    {
                        float spread = 0.34f + (float)rng.NextDouble() * 0.38f;
                        DrawBranch(cur, curAng + spread, len * 0.62f, rad * 0.76f, depth - 1);
                        if (rng.NextDouble() > 0.22)
                        {
                            DrawBranch(cur, curAng - spread * 0.92f, len * 0.58f, rad * 0.72f, depth - 1);
                        }
                    }
                }
            }

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            int primaryBranches = 15;
            for (int b = 0; b < primaryBranches; b++)
            {
                float a = (b / (float)primaryBranches) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.34f;
                // Asymmetric lobate reach so mycelium fans irregularly instead of forming a circular pancake!
                float lobeMod = 0.55f + 0.45f * Mathf.Sin(a * 3f + 0.8f) * Mathf.Cos(a * 2f - 0.5f);
                float len = size * (0.14f + lobeMod * 0.24f);
                DrawBranch(center, a, len, 4.2f, depth: 3);
            }

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float dx = (u - 0.5f) * 2f;
                    float dy = (v - 0.5f) * 2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float lobeGuard = 0.68f + 0.24f * Mathf.Sin(ang * 3f + 0.8f) * Mathf.Cos(ang * 2f - 0.5f);
                    float borderGuard = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Min(0.93f, lobeGuard) - r) / 0.18f));
                    float fbm = PeriodicFbm(u * 2f, v * 2f, 8, 8, 3, 8832);
                    float coreWeb = Mathf.Clamp01((0.15f - r) / 0.14f) * (0.50f + 0.50f * fbm);

                    float d = Mathf.Max(density[x, y], coreWeb) * borderGuard;
                    Color darkEdge = new Color(0.36f, 0.34f, 0.29f);
                    Color ivoryCore = new Color(0.92f, 0.90f, 0.84f);
                    Color rgb = Color.Lerp(darkEdge, ivoryCore, Mathf.SmoothStep(0.12f, 0.82f, d));
                    float alpha = Mathf.Clamp01(d * 1.02f);
                    tex.SetPixel(x, y, new Color(rgb.r, rgb.g, rgb.b, alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureMycologicalShadedAtlasTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float fbm = PeriodicFbm(u, v, 8, 8, 4, 8841);
                    float fine = (PeriodicHash(x, y, size, size, 8842) - 0.5f) * 0.045f;
                    Color c;

                    if (v < 0.25f)
                    {
                        // Zone 1: Radially pleated dark sepia-umber gill/pore underside
                        float t = v / 0.25f;
                        float gillPleat = 0.5f + 0.5f * Mathf.Cos(u * Mathf.PI * 2f * 44f);
                        Color deepShadow = new Color(0.11f, 0.09f, 0.08f);
                        Color gillEdge = new Color(0.48f, 0.43f, 0.36f);
                        c = Color.Lerp(deepShadow, gillEdge, gillPleat * (0.35f + 0.65f * t));
                    }
                    else if (v < 0.56f)
                    {
                        // Zone 2: Curved fibrous stalk (dark earthy attachment -> striated bone-ivory neck)
                        float t = (v - 0.25f) / 0.31f;
                        float fiber = 0.5f + 0.5f * Mathf.Sin((u * 28f + fbm * 1.5f) * Mathf.PI * 2f);
                        Color stalkBase = new Color(0.24f, 0.20f, 0.16f);
                        Color stalkTop = new Color(0.86f, 0.83f, 0.76f);
                        c = Color.Lerp(stalkBase, stalkTop, Mathf.SmoothStep(0f, 1f, t));
                        c *= (0.90f + 0.14f * fiber);
                    }
                    else
                    {
                        // Zone 3: Smooth organic cap & polypore shelf (creamy ivory rim -> warm ochre-umber central umbo, subtle radial silkiness)
                        float t = (v - 0.56f) / 0.44f; // 0 at outer rim, 1 at center crown
                        float radialSilk = 0.5f + 0.5f * Mathf.Sin((u * 38f + fbm * 1.2f) * Mathf.PI * 2f);
                        float softGrowth = 0.5f + 0.5f * Mathf.Sin((t * 2.5f + fbm * 0.9f) * Mathf.PI * 2f);
                        Color brightRim = new Color(0.92f, 0.89f, 0.82f);
                        Color midParchment = new Color(0.76f, 0.70f, 0.60f);
                        Color centerUmbo = new Color(0.45f, 0.37f, 0.28f);
                        Color baseGrad = t < 0.58f
                            ? Color.Lerp(brightRim, midParchment, Mathf.SmoothStep(0f, 1f, t / 0.58f))
                            : Color.Lerp(midParchment, centerUmbo, Mathf.SmoothStep(0f, 1f, (t - 0.58f) / 0.42f));
                        c = baseGrad * (0.94f + 0.08f * radialSilk) * (0.94f + 0.08f * softGrowth) * (0.93f + 0.12f * fbm);
                    }

                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(c.r + fine),
                        Mathf.Clamp01(c.g + fine),
                        Mathf.Clamp01(c.b + fine)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureVegetalBladeShadedTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float fbm = PeriodicFbm(u * 2f, v * 2f, 6, 6, 3, 8851);
                    float vein = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 24f);

                    // Dark olive-umber base (AO) -> dusty desert sage mid -> pale silvery mineral-sage tip
                    Color baseAO = new Color(0.18f, 0.21f, 0.17f);
                    Color midSage = new Color(0.48f, 0.56f, 0.46f);
                    Color tipSilver = new Color(0.76f, 0.81f, 0.73f);
                    Color grad = v < 0.45f
                        ? Color.Lerp(baseAO, midSage, v / 0.45f)
                        : Color.Lerp(midSage, tipSilver, (v - 0.45f) / 0.55f);

                    // Crisp pale margin & subtle central V-fold shadow for unmistakable 3D blade definition
                    float centerDist = Mathf.Abs(u - 0.5f) * 2f; // 0 at midrib, 1 at edge
                    float foldShade = Mathf.Lerp(0.76f, 1.12f, Mathf.Pow(centerDist, 0.7f));
                    Color c = grad * foldShade * (0.92f + 0.10f * vein) * (0.93f + 0.12f * fbm);
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureVegetalRootBarkTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float fbm = PeriodicFbm(u * 3f, v * 2f, 8, 6, 4, 8861);
                    float barkGroove = 0.5f + 0.5f * Mathf.Sin((u * 18f + fbm * 2.4f) * Mathf.PI * 2f);
                    // Circumferential top-lit highlight vs underside contact shadow so cylindrical roots pop in 3D
                    float circumLight = 0.55f + 0.45f * Mathf.Sin(u * Mathf.PI);
                    Color darkBark = new Color(0.20f, 0.17f, 0.14f);
                    Color dryMineralWood = new Color(0.60f, 0.55f, 0.47f);
                    Color c = Color.Lerp(darkBark, dryMineralWood, circumLight * (0.45f + 0.55f * barkGroove)) * (0.90f + 0.16f * fbm);
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        private static string EnsureEvidenceRoomRegisterTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 192, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color paper = new Color(0.80f, 0.76f, 0.68f);
            Color rule = new Color(0.56f, 0.54f, 0.49f);
            Color ink = new Color(0.18f, 0.19f, 0.21f);
            Color tearBg = new Color(0.32f, 0.30f, 0.28f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Irregular torn bottom-right corner
                    bool torn = (y < 28 && x > w - 34 + (int)(Mathf.Sin(y * 0.45f) * 6f));
                    float grain = (PeriodicHash(x, y, w, h, 7602) - 0.5f) * 0.05f;
                    Color c = torn ? tearBg : paper;
                    if (!torn)
                    {
                        if (x < 6 || x >= w - 6 || y < 6 || y >= h - 6) c = rule * 0.85f;
                        else if (y > 22 && y < h - 38 && (y % 26 == 0 || x == 74 || x == 134)) c = rule;
                        // Simulated anonymous ink scribble dashes in ledger columns
                        else if (y > 32 && y < h - 50 && (y % 26 >= 10 && y % 26 <= 14) && x > 82 && x < 176)
                        {
                            float stroke = PeriodicHash(x / 3, y / 2, w, h, 7612);
                            if (stroke > 0.58f && x != 134) c = ink;
                        }
                    }
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r + grain), Mathf.Clamp01(c.g + grain), Mathf.Clamp01(c.b + grain)));
                }
            }
            DrawBitmapTextCentered(tex, w, h, "REGISTRO", h - 30, 2, ink, false);
            DrawBitmapTextCentered(tex, 74, h, "107", 184, 2, ink, false);
            DrawBitmapTextCentered(tex, 74, h, "108", 158, 2, ink, false);
            DrawBitmapTextCentered(tex, 74, h, "109", 132, 2, ink, false);
            DrawBitmapTextCentered(tex, 74, h, "110", 106, 2, ink, false);
            DrawBitmapTextCentered(tex, 74, h, "111-B", 80, 2, new Color(0.48f, 0.18f, 0.16f), false);
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        private static string EnsureEvidenceMaintenanceLogTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 192, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color paper = new Color(0.75f, 0.74f, 0.70f);
            Color rule = new Color(0.55f, 0.56f, 0.54f);
            Color ink = new Color(0.17f, 0.18f, 0.19f);
            Color smudge = new Color(0.46f, 0.47f, 0.45f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float grain = (PeriodicHash(x, y, w, h, 7603) - 0.5f) * 0.05f;
                    Color c = paper;
                    if (x < 6 || x >= w - 6 || y < 6 || y >= h - 6) c = rule * 0.85f;
                    else if (y > 20 && y < h - 36 && y % 20 == 0) c = rule;
                    else if (y > 24 && y < h - 44 && (y % 20 >= 6 && y % 20 <= 11) && x > 18 && x < w - 22)
                    {
                        float stroke = PeriodicHash(x / 2, y / 2, w, h, 7623);
                        if (stroke > 0.56f) c = ink;
                    }
                    // Subtle dry greyish residue smudge on lower-left margin
                    float dx = (x - 36f) / 34f;
                    float dy = (y - 38f) / 30f;
                    if (dx * dx + dy * dy < 1.0f) c = Color.Lerp(c, smudge, 0.45f * (1f - (dx * dx + dy * dy)));
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r + grain), Mathf.Clamp01(c.g + grain), Mathf.Clamp01(c.b + grain)));
                }
            }
            DrawBitmapTextCentered(tex, w, h, "MANTENIMIENTO", h - 28, 2, ink, false);
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        private static string EnsureEvidenceCobaltRumorNoteTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 160, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color scrapPaper = new Color(0.82f, 0.77f, 0.64f);
            Color foldedCorner = new Color(0.66f, 0.61f, 0.50f);
            Color pencil = new Color(0.28f, 0.27f, 0.25f);
            Color edgeShadow = new Color(0.42f, 0.39f, 0.34f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float grain = (PeriodicHash(x, y, w, h, 7604) - 0.5f) * 0.06f;
                    bool raggedBorder = x < 4 + (int)(Mathf.Sin(y * 0.35f) * 2f) ||
                                        y < 4 + (int)(Mathf.Cos(x * 0.31f) * 2f) ||
                                        x >= w - 4 || y >= h - 4;
                    bool cornerFold = (x > w - 28 && y > h - 28 && (x - (w - 28)) + (y - (h - 28)) > 26);
                    Color c = raggedBorder ? edgeShadow : (cornerFold ? foldedCorner : scrapPaper);
                    // Uneven handwritten pencil lines (no letterhead, no seals, no symbols)
                    if (!raggedBorder && !cornerFold && x > 14 && x < w - 18 && y > 18 && y < h - 18)
                    {
                        int band = y % 16;
                        if (band >= 5 && band <= 8)
                        {
                            float jitter = Mathf.Sin(x * 0.28f + y * 0.11f);
                            float stroke = PeriodicHash(x / 2, y / 2, w, h, 7634);
                            if (stroke > 0.52f && jitter > -0.35f) c = pencil;
                        }
                    }
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r + grain), Mathf.Clamp01(c.g + grain), Mathf.Clamp01(c.b + grain)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        /// <summary>
        /// Unity's built-in PrimitiveType.Cube renders upright UVs on its local +Z face (while its -Z face
        /// has inverted UVs). Ensures all 6 room-number plaques orient their +Z face outward toward the corridor.
        /// </summary>
        private static void EnsureRoomPlaqueOrientationsUpright(Transform hotelRoot)
        {
            for (int r = 0; r < 6; r++)
            {
                int roomNum = 101 + r;
                Transform plaque = hotelRoot.Find($"Hotel_GuestRoom_{roomNum}/Hotel_Room{roomNum}_CorridorWall_RoomPlaque");
                if (plaque == null) continue;
                bool corridorOnSouthSide = roomNum == 101 || roomNum == 102;
                plaque.rotation = corridorOnSouthSide ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            }
        }

        private static void BuildOrUpdateHotelEnvironmentalIdentity(Transform hotelRootTf, RemanenciaVisualMaterials mats)
        {
            Transform envRoot = EnsureHotelSubgroup(hotelRootTf, HotelEnvironmentalIdentityRootName);

            // =========================================================================
            // 1. RESTRAINED BILINGUAL HOTEL IDENTITY & WAYFINDING SIGNAGE
            //    Unity's built-in Cube primitive has upright UVs on its local +Z face:
            //      - Facing East  (+X): Quaternion.Euler(0f,  90f, 0f)
            //      - Facing South (-Z): Quaternion.Euler(0f, 180f, 0f)
            //      - Facing North (+Z): Quaternion.identity
            //    Pure static environmental panels (zero interactive controllers, zero Cobalt-60 signage).
            // =========================================================================
            Transform signGroup = EnsureHotelSubgroup(envRoot, "Hotel_Identity_Signage");

            // Entrance Marquee facing East (+X) toward arriving player at (17.8, 8.8)
            EnsureHotelBox(signGroup, "Hotel_Sign_EntranceMarquee",
                new Vector3(16.375f, BaseY + 2.63f, 8.80f), Quaternion.Euler(0f, 90f, 0f),
                new Vector3(2.60f, 0.34f, 0.025f), mats.SignHotelName, keepCollider: false);
            EnsureHotelBox(signGroup, "Hotel_Sign_EntranceBracketL",
                new Vector3(16.36f, BaseY + 2.63f, 7.46f), Quaternion.identity,
                new Vector3(0.05f, 0.38f, 0.05f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(signGroup, "Hotel_Sign_EntranceBracketR",
                new Vector3(16.36f, BaseY + 2.63f, 10.14f), Quaternion.identity,
                new Vector3(0.05f, 0.38f, 0.05f), mats.IndustrialMetal, keepCollider: false);

            // Reception Alcove North Backdrop Sign facing South (-Z) + unmounted ghost outline below
            // C2 (pilot): hangs 2 degrees crooked, mounted during construction and abandoned mid-job.
            EnsureHotelBox(signGroup, "Hotel_Sign_ReceptionBackdrop",
                new Vector3(10.80f, BaseY + 1.86f, 11.82f), Quaternion.Euler(0f, 180f, -2f),
                new Vector3(2.40f, 0.38f, 0.024f), mats.SignReception, keepCollider: false);
            EnsureHotelBox(signGroup, "Hotel_Sign_ReceptionGhostOutline",
                new Vector3(10.80f, BaseY + 1.36f, 11.84f), Quaternion.identity,
                new Vector3(1.10f, 0.24f, 0.008f), mats.ColumnConcrete, keepCollider: false);

            // Elevator Area Identification facing East (+X) — does NOT modify any elevator door or shaft GameObject
            EnsureHotelBox(signGroup, "Hotel_Sign_ElevatorsHeader",
                new Vector3(3.435f, BaseY + 2.68f, 6.80f), Quaternion.Euler(0f, 90f, 0f),
                new Vector3(1.56f, 0.22f, 0.020f), mats.SignElevators, keepCollider: false);
            EnsureHotelBox(signGroup, "Hotel_Sign_ElevatorNotice",
                new Vector3(3.435f, BaseY + 0.88f, 6.80f), Quaternion.Euler(0f, 90f, 0f),
                new Vector3(0.36f, 0.16f, 0.016f), mats.SignElevatorNotice, keepCollider: false);

            // Guest-Room Corridor Wayfinding mounted on Lobby-to-Corridor transition beam facing East (+X)
            EnsureHotelBox(signGroup, "Hotel_Sign_GuestRoomsWayfinding",
                new Vector3(10.365f, BaseY + 2.58f, -0.20f), Quaternion.Euler(0f, 90f, 0f),
                new Vector3(1.52f, 0.24f, 0.020f), mats.SignGuestRooms, keepCollider: false);

            // Back-of-House Service Bulkhead Signage facing East (+X) down the Guest Corridor & North (+Z) into Corridor
            EnsureHotelBox(signGroup, "Hotel_Sign_ServiceWing",
                new Vector3(-9.33f, BaseY + 2.50f, -0.20f), Quaternion.Euler(0f, 90f, 0f),
                new Vector3(1.36f, 0.24f, 0.020f), mats.SignService, keepCollider: false);
            EnsureHotelBox(signGroup, "Hotel_Sign_SWMaintenance",
                new Vector3(-7.40f, BaseY + 2.50f, -1.67f), Quaternion.identity,
                new Vector3(1.54f, 0.24f, 0.020f), mats.SignMaintenance, keepCollider: false);

            // =========================================================================
            // 2. EXPOSED ELECTRICAL INFRASTRUCTURE (Conduits, Cable Trays, Junction/Outlet Boxes)
            // =========================================================================
            Transform elecGroup = EnsureHotelSubgroup(envRoot, "Hotel_Infra_Electrical");

            // Overhead galvanized cable tray along North ceiling edge of Main Guest Corridor
            EnsureHotelBox(elecGroup, "Hotel_Elec_CorridorCableTray",
                new Vector3(-3.20f, CeilingY - 0.10f, 1.16f), Quaternion.identity,
                new Vector3(12.20f, 0.04f, 0.18f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elecGroup, "Hotel_Elec_CorridorTrayHangerA",
                new Vector3(1.40f, CeilingY - 0.05f, 1.16f), Quaternion.identity,
                new Vector3(0.04f, 0.10f, 0.22f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elecGroup, "Hotel_Elec_CorridorTrayHangerB",
                new Vector3(-3.50f, CeilingY - 0.05f, 1.16f), Quaternion.identity,
                new Vector3(0.04f, 0.10f, 0.22f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elecGroup, "Hotel_Elec_CorridorTrayHangerC",
                new Vector3(-8.40f, CeilingY - 0.05f, 1.16f), Quaternion.identity,
                new Vector3(0.04f, 0.10f, 0.22f), mats.IndustrialMetal, keepCollider: false);

            // Incomplete electrical outlet housings & conduit drops on Reception North wall (pure architecture)
            EnsureHotelBox(elecGroup, "Hotel_Elec_ReceptionOutletL",
                new Vector3(8.80f, BaseY + 0.42f, 11.85f), Quaternion.identity,
                new Vector3(0.11f, 0.14f, 0.035f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elecGroup, "Hotel_Elec_ReceptionOutletR",
                new Vector3(12.80f, BaseY + 0.42f, 11.85f), Quaternion.identity,
                new Vector3(0.11f, 0.14f, 0.035f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elecGroup, "Hotel_Elec_ReceptionConduitDrop",
                new Vector3(12.80f, BaseY + 1.48f, 11.85f), Quaternion.identity,
                new Vector3(0.028f, 2.04f, 0.028f), mats.IndustrialMetal, keepCollider: false);

            // Unfinished Elevator Lobby overhead junction box & conduit stub beside core north corner
            EnsureHotelBox(elecGroup, "Hotel_Elec_ElevatorJunctionBox",
                new Vector3(3.43f, BaseY + 2.48f, 9.05f), Quaternion.identity,
                new Vector3(0.06f, 0.18f, 0.18f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elecGroup, "Hotel_Elec_ElevatorConduitRun",
                new Vector3(3.43f, BaseY + 2.66f, 9.05f), Quaternion.identity,
                new Vector3(0.03f, 0.34f, 0.03f), mats.IndustrialMetal, keepCollider: false);

            // Service Wing heavy exposed electrical conduit run & recessed service breaker panel
            EnsureHotelBox(elecGroup, "Hotel_Elec_ServiceMainConduitA",
                new Vector3(-12.36f, CeilingY - 0.28f, 2.60f), Quaternion.identity,
                new Vector3(0.04f, 0.04f, 12.60f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elecGroup, "Hotel_Elec_ServiceMainConduitB",
                new Vector3(-12.36f, CeilingY - 0.38f, 2.60f), Quaternion.identity,
                new Vector3(0.04f, 0.04f, 12.60f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elecGroup, "Hotel_Elec_ServiceJunctionBox",
                new Vector3(-12.35f, CeilingY - 0.33f, 4.60f), Quaternion.identity,
                new Vector3(0.07f, 0.22f, 0.22f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elecGroup, "Hotel_Elec_ServicePanelBox",
                new Vector3(-9.64f, BaseY + 1.46f, 3.20f), Quaternion.identity,
                new Vector3(0.09f, 0.72f, 0.48f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elecGroup, "Hotel_Elec_ServicePanelConduit",
                new Vector3(-9.64f, BaseY + 2.34f, 3.20f), Quaternion.identity,
                new Vector3(0.04f, 1.04f, 0.04f), mats.IndustrialMetal, keepCollider: false);

            // =========================================================================
            // 3. EXPOSED PLUMBING & BUILDING SERVICES (Risers, Branches, Floor Drains, Access Panels)
            // =========================================================================
            Transform plumbGroup = EnsureHotelSubgroup(envRoot, "Hotel_Infra_Plumbing");

            // N-S Service Corridor North corner vertical risers + wall penetration collar
            EnsureHotelBox(plumbGroup, "Hotel_Plumb_NorthServiceRiserA",
                new Vector3(-12.24f, BaseY + ClearHeight * 0.5f, 11.74f), Quaternion.identity,
                new Vector3(0.09f, ClearHeight, 0.09f), mats.PipeCopperRust, keepCollider: false);
            EnsureHotelBox(plumbGroup, "Hotel_Plumb_NorthServiceRiserB",
                new Vector3(-12.04f, BaseY + ClearHeight * 0.5f, 11.74f), Quaternion.identity,
                new Vector3(0.06f, ClearHeight, 0.06f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(plumbGroup, "Hotel_Plumb_NorthServiceCollar",
                new Vector3(-12.14f, BaseY + 2.40f, 11.74f), Quaternion.identity,
                new Vector3(0.34f, 0.06f, 0.14f), mats.IndustrialMetal, keepCollider: false);

            // SW Maintenance Hall SE corner plumbing risers & high horizontal branch
            EnsureHotelBox(plumbGroup, "Hotel_Plumb_SWServiceRiserA",
                new Vector3(-5.78f, BaseY + ClearHeight * 0.5f, -11.74f), Quaternion.identity,
                new Vector3(0.09f, ClearHeight, 0.09f), mats.PipeCopperRust, keepCollider: false);
            EnsureHotelBox(plumbGroup, "Hotel_Plumb_SWServiceRiserB",
                new Vector3(-5.78f, BaseY + ClearHeight * 0.5f, -11.52f), Quaternion.identity,
                new Vector3(0.06f, ClearHeight, 0.06f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(plumbGroup, "Hotel_Plumb_SWServiceOverheadBranch",
                new Vector3(-8.40f, CeilingY - 0.22f, -11.76f), Quaternion.identity,
                new Vector3(5.20f, 0.07f, 0.07f), mats.PipeCopperRust, keepCollider: false);

            // West Mechanical / Utility Room vertical riser + recessed maintenance access hatch
            EnsureHotelBox(plumbGroup, "Hotel_Plumb_WestUtilityRiser",
                new Vector3(-19.76f, BaseY + ClearHeight * 0.5f, 4.46f), Quaternion.identity,
                new Vector3(0.09f, ClearHeight, 0.09f), mats.PipeCopperRust, keepCollider: false);
            EnsureHotelBox(plumbGroup, "Hotel_Plumb_ServiceAccessPanel",
                new Vector3(-12.36f, BaseY + 1.12f, -2.50f), Quaternion.identity,
                new Vector3(0.03f, 0.44f, 0.44f), mats.IndustrialMetal, keepCollider: false);

            // Flush service floor drains (non-colliding floor grates)
            EnsureHotelBox(plumbGroup, "Hotel_Plumb_FloorDrain_ServiceN",
                new Vector3(-11.00f, BaseY + 0.004f, 5.60f), Quaternion.identity,
                new Vector3(0.24f, 0.008f, 0.24f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(plumbGroup, "Hotel_Plumb_FloorDrain_ServiceSW",
                new Vector3(-8.20f, BaseY + 0.004f, -5.80f), Quaternion.identity,
                new Vector3(0.24f, 0.008f, 0.24f), mats.IndustrialMetal, keepCollider: false);

            // =========================================================================
            // 4. STRUCTURAL & CONSTRUCTION-STAGE VARIATION DETAILS (Lobby Transitions & Safe Capped Rebar)
            // =========================================================================
            Transform structGroup = EnsureHotelSubgroup(envRoot, "Hotel_Infra_Structural");

            // Flush lobby architectural threshold & Reception zone floor border strips (visual zone distinction)
            EnsureHotelBox(structGroup, "Hotel_Struct_EntranceFloorThreshold",
                new Vector3(16.20f, BaseY + 0.004f, 8.80f), Quaternion.identity,
                new Vector3(0.24f, 0.008f, 3.96f), mats.AgedCeramicPatch, keepCollider: false);
            EnsureHotelBox(structGroup, "Hotel_Struct_ReceptionFloorBorder",
                new Vector3(10.80f, BaseY + 0.004f, 9.24f), Quaternion.identity,
                new Vector3(6.80f, 0.008f, 0.16f), mats.AgedCeramicPatch, keepCollider: false);
            // Partial unfinished decorative wainscot panel inside Reception Alcove
            EnsureHotelBox(structGroup, "Hotel_Struct_ReceptionWainscotPanel",
                new Vector3(9.45f, BaseY + 0.56f, 11.84f), Quaternion.identity,
                new Vector3(2.50f, 0.88f, 0.025f), mats.AgedCeramicPatch, keepCollider: false);

            // Safely capped upper exposed reinforcement steel (rebar) stubs high at unfinished soffit/beam seams
            EnsureCappedRebarStub(structGroup, "Hotel_Struct_RebarStub_LobbyA", new Vector3(7.42f, CeilingY - 0.46f, 10.46f), mats);
            EnsureCappedRebarStub(structGroup, "Hotel_Struct_RebarStub_LobbyB", new Vector3(7.52f, CeilingY - 0.48f, 10.46f), mats);
            EnsureCappedRebarStub(structGroup, "Hotel_Struct_RebarStub_ServiceA", new Vector3(-9.66f, CeilingY - 0.24f, 8.80f), mats);
            EnsureCappedRebarStub(structGroup, "Hotel_Struct_RebarStub_ServiceB", new Vector3(-9.66f, CeilingY - 0.26f, 8.92f), mats);

            // =========================================================================
            // 5. INDIVIDUAL GUEST-ROOM VARIATIONS (ROOMS 101-106 — ZERO FURNITURE!)
            //    Unfinished static open door leaves / exposed hinges, partial tile bands,
            //    unfinished bathroom rough-in pipes, floor drains, and incomplete electrical boxes.
            // =========================================================================
            Transform roomsGroup = EnsureHotelSubgroup(envRoot, "Hotel_Room_Variations");

            // Room 101: Static unfinished door leaf swung open inside against East foyer wall + partial ceramic bath band + plumbing & drain
            EnsureHotelBox(roomsGroup, "Hotel_Room101_StaticDoorLeaf",
                new Vector3(0.46f, BaseY + 1.09f, 2.02f), Quaternion.Euler(0f, 104f, 0f),
                new Vector3(0.96f, 2.18f, 0.045f), mats.UnfinishedWoodDoor, keepCollider: false);
            EnsureExposedDoorHinges(roomsGroup, "Hotel_Room101_Hinge", new Vector3(0.24f, BaseY, 1.48f), mats.IndustrialMetal);
            EnsureHotelBox(roomsGroup, "Hotel_Room101_BathTileStrip",
                new Vector3(0.87f, BaseY + 0.56f, 5.70f), Quaternion.identity,
                new Vector3(0.025f, 0.88f, 2.30f), mats.AgedCeramicPatch, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room101_BathPipeRiser",
                new Vector3(0.84f, BaseY + 0.65f, 6.72f), Quaternion.identity,
                new Vector3(0.055f, 1.30f, 0.055f), mats.PipeCopperRust, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room101_BathFloorDrain",
                new Vector3(0.15f, BaseY + 0.004f, 5.70f), Quaternion.identity,
                new Vector3(0.18f, 0.008f, 0.18f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room101_OutletBox",
                new Vector3(-3.46f, BaseY + 0.42f, 9.20f), Quaternion.identity,
                new Vector3(0.035f, 0.14f, 0.11f), mats.IndustrialMetal, keepCollider: false);

            // Room 102: Missing door leaf (exposed empty hinges) + exposed bath conduit, plumbing stub & drain
            EnsureExposedDoorHinges(roomsGroup, "Hotel_Room102_EmptyHinge", new Vector3(-6.42f, BaseY, 1.48f), mats.IndustrialMetal);
            EnsureHotelBox(roomsGroup, "Hotel_Room102_BathConduit",
                new Vector3(-7.30f, BaseY + 1.42f, 6.50f), Quaternion.identity,
                new Vector3(0.028f, 2.80f, 0.028f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room102_BathJunctionBox",
                new Vector3(-7.30f, BaseY + 1.55f, 6.50f), Quaternion.identity,
                new Vector3(0.05f, 0.14f, 0.14f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room102_BathPipeStub",
                new Vector3(-9.34f, BaseY + 0.55f, 6.10f), Quaternion.identity,
                new Vector3(0.055f, 1.10f, 0.055f), mats.PipeCopperRust, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room102_BathFloorDrain",
                new Vector3(-8.45f, BaseY + 0.004f, 6.00f), Quaternion.identity,
                new Vector3(0.18f, 0.008f, 0.18f), mats.IndustrialMetal, keepCollider: false);

            // Room 103: Static unfinished door leaf swung open inside + partial ceramic floor tile strip & bath drain
            EnsureHotelBox(roomsGroup, "Hotel_Room103_StaticDoorLeaf",
                new Vector3(16.82f, BaseY + 1.09f, -5.02f), Quaternion.Euler(0f, -104f, 0f),
                new Vector3(0.96f, 2.18f, 0.045f), mats.UnfinishedWoodDoor, keepCollider: false);
            EnsureExposedDoorHinges(roomsGroup, "Hotel_Room103_Hinge", new Vector3(16.58f, BaseY, -4.48f), mats.IndustrialMetal);
            EnsureHotelBox(roomsGroup, "Hotel_Room103_BathTileFloorPatch",
                new Vector3(13.60f, BaseY + 0.004f, -5.80f), Quaternion.identity,
                new Vector3(1.65f, 0.008f, 2.20f), mats.AgedCeramicPatch, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room103_BathPipeStub",
                new Vector3(12.76f, BaseY + 0.60f, -5.50f), Quaternion.identity,
                new Vector3(0.055f, 1.20f, 0.055f), mats.PipeCopperRust, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room103_BathFloorDrain",
                new Vector3(13.60f, BaseY + 0.009f, -5.80f), Quaternion.identity,
                new Vector3(0.18f, 0.008f, 0.18f), mats.IndustrialMetal, keepCollider: false);

            // Room 104: Missing door leaf (exposed jamb hinges) + foyer electrical rough-in conduit & dual outlet boxes
            EnsureExposedDoorHinges(roomsGroup, "Hotel_Room104_EmptyHinge", new Vector3(10.47f, BaseY, -4.48f), mats.IndustrialMetal);
            EnsureHotelBox(roomsGroup, "Hotel_Room104_FoyerConduit",
                new Vector3(9.50f, BaseY + 1.56f, -5.80f), Quaternion.identity,
                new Vector3(0.028f, 2.40f, 0.028f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room104_OutletBoxA",
                new Vector3(9.50f, BaseY + 0.42f, -5.80f), Quaternion.identity,
                new Vector3(0.035f, 0.14f, 0.11f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room104_OutletBoxB",
                new Vector3(7.94f, BaseY + 0.42f, -8.80f), Quaternion.identity,
                new Vector3(0.035f, 0.14f, 0.11f), mats.IndustrialMetal, keepCollider: false);

            // Room 105: Static unfinished door leaf swung open inside against East foyer wall + ceiling foyer soffit beam & junction box
            EnsureHotelBox(roomsGroup, "Hotel_Room105_StaticDoorLeaf",
                new Vector3(4.92f, BaseY + 1.09f, -2.42f), Quaternion.Euler(0f, -106f, 0f),
                new Vector3(0.96f, 2.18f, 0.045f), mats.UnfinishedWoodDoor, keepCollider: false);
            EnsureExposedDoorHinges(roomsGroup, "Hotel_Room105_Hinge", new Vector3(4.68f, BaseY, -1.88f), mats.IndustrialMetal);
            EnsureHotelBox(roomsGroup, "Hotel_Room105_FoyerSoffitHeader",
                new Vector3(4.25f, CeilingY - 0.14f, -4.40f), Quaternion.identity,
                new Vector3(2.26f, 0.28f, 0.22f), mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room105_FoyerJunctionBox",
                new Vector3(2.35f, BaseY + 1.60f, -4.50f), Quaternion.identity,
                new Vector3(0.14f, 0.14f, 0.045f), mats.IndustrialMetal, keepCollider: false);

            // Room 106: Missing door leaf (exposed hinges) + exposed bath risers, partial ceramic band, drain & threshold strip
            EnsureExposedDoorHinges(roomsGroup, "Hotel_Room106_EmptyHinge", new Vector3(-2.82f, BaseY, -1.88f), mats.IndustrialMetal);
            EnsureHotelBox(roomsGroup, "Hotel_Room106_DoorThresholdPlate",
                new Vector3(-3.525f, BaseY + 0.004f, -1.80f), Quaternion.identity,
                new Vector3(1.42f, 0.008f, 0.22f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room106_BathTileStrip",
                new Vector3(1.27f, BaseY + 0.56f, -3.50f), Quaternion.identity,
                new Vector3(0.025f, 0.88f, 3.00f), mats.AgedCeramicPatch, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room106_BathPipeRiserA",
                new Vector3(1.24f, BaseY + 0.72f, -4.85f), Quaternion.identity,
                new Vector3(0.055f, 1.44f, 0.055f), mats.PipeCopperRust, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room106_BathPipeRiserB",
                new Vector3(1.24f, BaseY + 0.62f, -4.65f), Quaternion.identity,
                new Vector3(0.045f, 1.24f, 0.045f), mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(roomsGroup, "Hotel_Room106_BathFloorDrain",
                new Vector3(0.00f, BaseY + 0.004f, -3.50f), Quaternion.identity,
                new Vector3(0.18f, 0.008f, 0.18f), mats.IndustrialMetal, keepCollider: false);
        }

        private static void EnsureExposedDoorHinges(Transform parent, string prefix, Vector3 basePos, Material metalMat)
        {
            float[] ys = { 0.34f, 1.10f, 1.86f };
            for (int i = 0; i < ys.Length; i++)
            {
                EnsureHotelBox(parent, $"{prefix}_{i}",
                    new Vector3(basePos.x, basePos.y + ys[i], basePos.z), Quaternion.identity,
                    new Vector3(0.032f, 0.11f, 0.032f), metalMat, keepCollider: false);
            }
        }

        private static void EnsureCappedRebarStub(Transform parent, string name, Vector3 pos, RemanenciaVisualMaterials mats)
        {
            EnsureHotelBox(parent, name, pos, Quaternion.identity, new Vector3(0.022f, 0.16f, 0.022f), mats.PipeCopperRust, keepCollider: false);
            EnsureHotelBox(parent, name + "_Cap", pos + new Vector3(0f, -0.09f, 0f), Quaternion.identity, new Vector3(0.042f, 0.036f, 0.042f), mats.IndustrialMetal, keepCollider: false);
        }

        private static void BuildOrUpdateElevatorBay(Transform elevGroup, string bayPrefix, float centerZ, RemanenciaVisualMaterials mats)
        {
            // Recessed closed bi-parting metal elevator door leaves (solid colliders meeting flush at centerZ -> zero gap, zero fall hazard)
            EnsureHotelBox(elevGroup, $"{bayPrefix}_DoorLeafS",
                new Vector3(3.14f, BaseY + 1.10f, centerZ - 0.37f), Quaternion.identity, new Vector3(0.08f, 2.20f, 0.76f),
                mats.ElevatorDoorMetal, keepCollider: true);
            EnsureHotelBox(elevGroup, $"{bayPrefix}_DoorLeafN",
                new Vector3(3.14f, BaseY + 1.10f, centerZ + 0.37f), Quaternion.identity, new Vector3(0.08f, 2.20f, 0.76f),
                mats.ElevatorDoorMetal, keepCollider: true);
            // Crisp vertical meeting seam between closed bi-parting leaves
            EnsureHotelBox(elevGroup, $"{bayPrefix}_CenterSeam",
                new Vector3(3.19f, BaseY + 1.10f, centerZ), Quaternion.identity, new Vector3(0.02f, 2.20f, 0.025f),
                mats.CeilingVoid, keepCollider: false);
            // Oxidized steel elevator surround jambs, top lintel, sill threshold, and floor-indicator housing
            EnsureHotelBox(elevGroup, $"{bayPrefix}_FrameJambS",
                new Vector3(3.38f, BaseY + 1.11f, centerZ - 0.75f), Quaternion.identity, new Vector3(0.18f, 2.22f, 0.08f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elevGroup, $"{bayPrefix}_FrameJambN",
                new Vector3(3.38f, BaseY + 1.11f, centerZ + 0.75f), Quaternion.identity, new Vector3(0.18f, 2.22f, 0.08f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elevGroup, $"{bayPrefix}_FrameHeader",
                new Vector3(3.38f, BaseY + 2.24f, centerZ), Quaternion.identity, new Vector3(0.18f, 0.08f, 1.58f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elevGroup, $"{bayPrefix}_FloorSill",
                new Vector3(3.30f, BaseY + 0.012f, centerZ), Quaternion.identity, new Vector3(0.30f, 0.024f, 1.54f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elevGroup, $"{bayPrefix}_IndicatorHousing",
                new Vector3(3.43f, BaseY + 2.46f, centerZ), Quaternion.identity, new Vector3(0.04f, 0.16f, 0.56f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elevGroup, $"{bayPrefix}_IndicatorStrip",
                new Vector3(3.455f, BaseY + 2.46f, centerZ), Quaternion.identity, new Vector3(0.012f, 0.06f, 0.44f),
                mats.CeilingVoid, keepCollider: false);
        }

        private static Transform EnsureHotelSubgroup(Transform parent, string groupName)
        {
            Transform existing = parent.Find(groupName);
            if (existing != null)
            {
                existing.localPosition = Vector3.zero;
                existing.localRotation = Quaternion.identity;
                existing.localScale = Vector3.one;
                return existing;
            }
            GameObject go = new GameObject(groupName);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void EnsureHotelWallSegment(
            Transform parent, string name, Vector2 a, Vector2 b, float thickness, Material wallMat, Material baseMat)
        {
            Vector2 delta = b - a;
            float len = delta.magnitude;
            if (len < 0.01f) return;
            Vector2 mid = 0.5f * (a + b);
            Quaternion rot = Quaternion.LookRotation(new Vector3(delta.x, 0f, delta.y), Vector3.up);

            EnsureHotelBox(parent, name,
                new Vector3(mid.x, BaseY + ClearHeight * 0.5f, mid.y), rot,
                new Vector3(thickness, ClearHeight, len + thickness * 0.5f), wallMat, keepCollider: true);
            EnsureHotelBox(parent, name + "_Baseboard",
                new Vector3(mid.x, BaseY + 0.06f, mid.y), rot,
                new Vector3(thickness + 0.025f, 0.12f, len + thickness * 0.52f), baseMat, keepCollider: false);
        }

        private static void EnsureHotelDoorwayWallX(
            Transform parent, string prefix, float z, float minX, float maxX, float doorMinX, float doorMaxX,
            float thickness, Material wallMat, Material baseMat, Material trimMat,
            Material plaqueMat, float plaqueX, bool corridorOnSouthSide)
        {
            if (doorMinX - minX > 0.05f)
            {
                EnsureHotelWallSegment(parent, $"{prefix}_Left", new Vector2(minX, z), new Vector2(doorMinX, z), thickness, wallMat, baseMat);
            }
            if (maxX - doorMaxX > 0.05f)
            {
                EnsureHotelWallSegment(parent, $"{prefix}_Right", new Vector2(doorMaxX, z), new Vector2(maxX, z), thickness, wallMat, baseMat);
            }

            float doorWidth = doorMaxX - doorMinX;
            float doorCenterX = 0.5f * (doorMinX + doorMaxX);
            const float doorHeight = 2.20f;
            float transomH = ClearHeight - doorHeight; // 0.65m

            EnsureHotelBox(parent, $"{prefix}_Transom",
                new Vector3(doorCenterX, BaseY + doorHeight + transomH * 0.5f, z), Quaternion.identity,
                new Vector3(doorWidth + 0.04f, transomH, thickness), wallMat, keepCollider: false);
            EnsureHotelBox(parent, $"{prefix}_JambL",
                new Vector3(doorMinX + 0.02f, BaseY + doorHeight * 0.5f, z), Quaternion.identity,
                new Vector3(0.055f, doorHeight, thickness + 0.05f), trimMat, keepCollider: false);
            EnsureHotelBox(parent, $"{prefix}_JambR",
                new Vector3(doorMaxX - 0.02f, BaseY + doorHeight * 0.5f, z), Quaternion.identity,
                new Vector3(0.055f, doorHeight, thickness + 0.05f), trimMat, keepCollider: false);
            EnsureHotelBox(parent, $"{prefix}_HeaderTrim",
                new Vector3(doorCenterX, BaseY + doorHeight, z), Quaternion.identity,
                new Vector3(doorWidth + 0.08f, 0.055f, thickness + 0.05f), trimMat, keepCollider: false);

            if (plaqueMat != null)
            {
                float zOffset = corridorOnSouthSide ? -(thickness * 0.5f + 0.012f) : (thickness * 0.5f + 0.012f);
                // Orient Unity Cube's upright +Z face outward toward the corridor
                Quaternion plaqueRot = corridorOnSouthSide ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                EnsureHotelBox(parent, $"{prefix}_RoomPlaque",
                    new Vector3(plaqueX, BaseY + 1.58f, z + zOffset), plaqueRot,
                    new Vector3(0.22f, 0.11f, 0.016f), plaqueMat, keepCollider: false);
            }
        }

        private static GameObject EnsureHotelBox(
            Transform parent, string name, Vector3 worldPos, Quaternion worldRot, Vector3 scale, Material mat, bool keepCollider)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
                go.transform.position = worldPos;
                go.transform.rotation = worldRot;
                go.transform.localScale = scale;
                SetSharedMatPreservingRendererSettings(go, mat);
                BoxCollider col = go.GetComponent<BoxCollider>();
                if (keepCollider)
                {
                    if (col == null) col = go.AddComponent<BoxCollider>();
                    col.enabled = true;
                    col.isTrigger = false;
                }
                else if (col != null)
                {
                    UnityEngine.Object.DestroyImmediate(col);
                }
                return go;
            }

            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = worldRot;
            go.transform.localScale = scale;
            SetMat(go, mat);
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            return go;
        }

        private static string EnsureRoomNumberPlaqueTexture(string assetPath, string roomNumber)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 128, h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color plate = new Color(0.68f, 0.69f, 0.68f);
            Color rim = new Color(0.24f, 0.25f, 0.26f);
            Color ink = new Color(0.14f, 0.15f, 0.16f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 4 || x >= w - 4 || y < 4 || y >= h - 4;
                    float grain = (PeriodicHash(x, y, w, h, 3109 + roomNumber.GetHashCode()) - 0.5f) * 0.04f;
                    Color c = border ? rim : new Color(plate.r + grain, plate.g + grain, plate.b + grain);
                    tex.SetPixel(x, y, c);
                }
            }

            // Crisp 5x7 pixel-font stencil numerals centered on the metal plaque
            string[][] glyphs = new string[][]
            {
                new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" }, // 0
                new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" }, // 1
                new[] { "01110", "10001", "00001", "00110", "01000", "10000", "11111" }, // 2
                new[] { "01110", "10001", "00001", "00110", "00001", "10001", "01110" }, // 3
                new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" }, // 4
                new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" }, // 5
                new[] { "01110", "10000", "11110", "10001", "10001", "10001", "01110" }, // 6
                new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" }, // 7
                new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" }, // 8
                new[] { "01110", "10001", "10001", "01111", "00001", "10001", "01110" }, // 9
            };

            const int scale = 5;
            const int charW = 5 * scale;
            const int gap = 7;
            int totalW = roomNumber.Length * charW + (roomNumber.Length - 1) * gap;
            int startX = (w - totalW) / 2;
            int startY = (h - 7 * scale) / 2;

            for (int cIdx = 0; cIdx < roomNumber.Length; cIdx++)
            {
                int digit = roomNumber[cIdx] - '0';
                if (digit < 0 || digit >= glyphs.Length) continue;
                string[] g = glyphs[digit];
                int cx = startX + cIdx * (charW + gap);
                for (int row = 0; row < 7; row++)
                {
                    for (int col = 0; col < 5; col++)
                    {
                        if (g[row][col] != '1') continue;
                        int pyBase = startY + (6 - row) * scale;
                        int pxBase = cx + col * scale;
                        for (int dy = 0; dy < scale; dy++)
                        {
                            for (int dx = 0; dx < scale; dx++)
                            {
                                tex.SetPixel(pxBase + dx, pyBase + dy, ink);
                            }
                        }
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        private static string EnsureArchitecturalSignTexture(
            string assetPath, int w, int h, string line1, string line2, bool darkBronzeStyle, bool weatheredIncomplete, bool fadeLastChar = false)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color bg = darkBronzeStyle ? new Color(0.20f, 0.19f, 0.18f) : new Color(0.64f, 0.65f, 0.64f);
            Color rim = darkBronzeStyle ? new Color(0.42f, 0.37f, 0.31f) : new Color(0.22f, 0.23f, 0.24f);
            Color inkMain = darkBronzeStyle ? new Color(0.84f, 0.80f, 0.72f) : new Color(0.14f, 0.15f, 0.16f);
            Color inkSub = darkBronzeStyle ? new Color(0.66f, 0.62f, 0.56f) : new Color(0.26f, 0.28f, 0.30f);

            int seed = line1.GetHashCode() ^ (w * 31);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 4 || x >= w - 4 || y < 4 || y >= h - 4;
                    float grain = (PeriodicHash(x, y, w, h, seed) - 0.5f) * 0.055f;
                    float wear = weatheredIncomplete ? PeriodicFbm((float)x / w, (float)y / h, 5, 3, 3, seed + 17) : 0.5f;
                    float dustDelta = weatheredIncomplete && wear > 0.65f ? (wear - 0.65f) * 0.16f : 0f;
                    Color baseC = border ? rim : bg;
                    // Mounting screw dots in corners
                    bool screw = ((x - 10) * (x - 10) + (y - 10) * (y - 10) < 9) ||
                                 ((x - (w - 11)) * (x - (w - 11)) + (y - 10) * (y - 10) < 9) ||
                                 ((x - 10) * (x - 10) + (y - (h - 11)) * (y - (h - 11)) < 9) ||
                                 ((x - (w - 11)) * (x - (w - 11)) + (y - (h - 11)) * (y - (h - 11)) < 9);
                    if (screw) baseC = rim * 0.75f;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseC.r + grain + dustDelta),
                        Mathf.Clamp01(baseC.g + grain + dustDelta),
                        Mathf.Clamp01(baseC.b + grain + dustDelta)));
                }
            }

            bool hasLine2 = !string.IsNullOrEmpty(line2);
            bool line1HasAccent = ContainsSpanishAccent(line1);
            int maxRows1 = line1HasAccent ? 10 : 7;
            int scale1 = Mathf.Max(2, Mathf.Min((w - 28) / Mathf.Max(1, line1.Length * 6), hasLine2 ? ((h / 2 - 10) / maxRows1) : ((h - 18) / maxRows1)));
            int line1Y = hasLine2 ? (h / 2 + 3) : ((h - maxRows1 * scale1) / 2);
            DrawBitmapTextCentered(tex, w, h, line1, line1Y, scale1, inkMain, fadeLastChar: fadeLastChar && line1.Length > 10);

            if (hasLine2)
            {
                // Subtle horizontal divider rule
                int ruleY = h / 2 - 3;
                for (int x = 18; x < w - 18; x++)
                {
                    tex.SetPixel(x, ruleY, rim);
                }
                int scale2 = Mathf.Max(2, Mathf.Min((w - 36) / Mathf.Max(1, line2.Length * 6), Mathf.Max(2, scale1 - 1)));
                int line2Y = Mathf.Max(8, (h / 2 - 6 - 7 * scale2) / 2 + 3);
                DrawBitmapTextCentered(tex, w, h, line2, line2Y, scale2, inkSub, fadeLastChar: false);
            }

            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        private static bool ContainsSpanishAccent(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = char.ToUpperInvariant(text[i]);
                if (ch == 'Á' || ch == 'É' || ch == 'Í' || ch == 'Ó' || ch == 'Ú' || ch == 'Ñ') return true;
            }
            return false;
        }

        private static void DrawBitmapTextCentered(Texture2D tex, int w, int h, string text, int startY, int scale, Color ink, bool fadeLastChar)
        {
            string upper = text.ToUpperInvariant();
            int charW = 5 * scale;
            int gap = Mathf.Max(2, scale);
            int totalW = upper.Length * charW + Mathf.Max(0, upper.Length - 1) * gap;
            int startX = (w - totalW) / 2;

            for (int i = 0; i < upper.Length; i++)
            {
                char ch = upper[i];
                bool hasAcute = ch == 'Á' || ch == 'É' || ch == 'Í' || ch == 'Ó' || ch == 'Ú';
                char baseCh = ch == 'Á' ? 'A' : ch == 'É' ? 'E' : ch == 'Í' ? 'I' : ch == 'Ó' ? 'O' : ch == 'Ú' ? 'U' : ch;
                string[] glyph = Get5x7Glyph(baseCh);
                if (glyph == null) continue;
                Color c = (fadeLastChar && i == upper.Length - 1) ? Color.Lerp(ink, new Color(0.35f, 0.34f, 0.32f), 0.62f) : ink;
                int cx = startX + i * (charW + gap);
                for (int row = 0; row < 7; row++)
                {
                    for (int col = 0; col < 5; col++)
                    {
                        if (glyph[row][col] != '1') continue;
                        int pyBase = startY + (6 - row) * scale;
                        int pxBase = cx + col * scale;
                        for (int dy = 0; dy < scale; dy++)
                        {
                            int py = pyBase + dy;
                            if (py < 0 || py >= h) continue;
                            for (int dx = 0; dx < scale; dx++)
                            {
                                int px = pxBase + dx;
                                if (px >= 0 && px < w) tex.SetPixel(px, py, c);
                            }
                        }
                    }
                }

                // Crisp diagonal acute accent (´) above accented Spanish vowels Á, É, Í, Ó, Ú
                if (hasAcute)
                {
                    int[] accentCols = { 2, 3 };
                    int[] accentRowsAbove = { 1, 2 }; // 1..2 grid rows above top of 7-row glyph
                    for (int a = 0; a < 2; a++)
                    {
                        int pyBase = startY + (6 + accentRowsAbove[a]) * scale;
                        int pxBase = cx + accentCols[a] * scale;
                        for (int dy = 0; dy < scale; dy++)
                        {
                            int py = pyBase + dy;
                            if (py < 0 || py >= h) continue;
                            for (int dx = 0; dx < scale; dx++)
                            {
                                int px = pxBase + dx;
                                if (px >= 0 && px < w) tex.SetPixel(px, py, c);
                            }
                        }
                    }
                }
            }
        }

        private static string[] Get5x7Glyph(char ch)
        {
            switch (ch)
            {
                case 'A': return new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" };
                case 'B': return new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" };
                case 'C': return new[] { "01110", "10001", "10000", "10000", "10000", "10001", "01110" };
                case 'D': return new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" };
                case 'E': return new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" };
                case 'F': return new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" };
                case 'G': return new[] { "01110", "10001", "10000", "10111", "10001", "10001", "01110" };
                case 'H': return new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" };
                case 'I': return new[] { "01110", "00100", "00100", "00100", "00100", "00100", "01110" };
                case 'L': return new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" };
                case 'M': return new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" };
                case 'N': return new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" };
                case 'O': return new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" };
                case 'P': return new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" };
                case 'R': return new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" };
                case 'S': return new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" };
                case 'T': return new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" };
                case 'U': return new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" };
                case 'V': return new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" };
                case 'Y': return new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" };
                case '0': return new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" };
                case '1': return new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" };
                case '6': return new[] { "01110", "10000", "11110", "10001", "10001", "10001", "01110" };
                case '7': return new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" };
                case '8': return new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" };
                case '9': return new[] { "01110", "10001", "10001", "01111", "00001", "10001", "01110" };
                case '-': return new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" };
                default: return null;
            }
        }

        /// <summary>
        /// Read-only verification gate for the currently loaded BackroomsLevel1Scene.unity
        /// (Remanencia Nivel 0 — Hotel de las Palomas architecture, environmental identity & visual invariants).
        /// </summary>
        public static bool RunVerificationChecks()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            if (!scene.IsValid())
            {
                Debug.LogError($"[BackroomsLevel1Builder] RunVerificationChecks failed: could not open {ScenePath}.");
                return false;
            }

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root") { root = go; break; }
            }
            if (root == null)
            {
                Debug.LogError("[BackroomsLevel1Builder] RunVerificationChecks failed: missing BackroomsLevel1_Root.");
                return false;
            }

            Transform shell = root.transform.Find("Backrooms_Architecture");
            Transform lights = root.transform.Find("Backrooms_FluorescentLights");
            Transform artifacts = root.transform.Find("Backrooms_DispersedArtifacts");
            Transform spawn = root.transform.Find("Backrooms_SpawnPoint");
            Transform exitDoor = root.transform.Find("Backrooms_ExitDoor_ToStreet");

            if (shell == null || lights == null || artifacts == null || spawn == null || exitDoor == null)
            {
                Debug.LogError("[BackroomsLevel1Builder] RunVerificationChecks failed: required scene roots missing.");
                return false;
            }

            Transform hotelRoot = shell.Find(HotelArchitectureRootName);
            Transform envRoot = hotelRoot != null ? hotelRoot.Find(HotelEnvironmentalIdentityRootName) : null;
            Transform northWingRoot = shell.Find(NorthWingM1RootName);
            Transform narrativeRoot = root.transform.Find(HotelNarrativeEvidenceRootName);
            Transform ecologyRoot = root.transform.Find(HotelEarlyEcologyRootName);
            Transform faunalRoot = root.transform.Find(HotelFaunalTracesRootName);
            Transform microfaunaRoot = root.transform.Find(HotelFirstLivingMicrofaunaRootName);
            Transform room111BRoot = shell.Find(HotelRoom111BRootName);
            Transform room111BInteriorRoot = root.transform.Find(HotelRoom111BGuestInteriorRootName);
            bool hasRoom111BInterior = room111BInteriorRoot != null &&
                                       room111BInteriorRoot.Find("Room111B_NorthCorridorDirectory") != null &&
                                       room111BInteriorRoot.Find("Room111B_FurnitureAndFinishes") != null &&
                                       room111BInteriorRoot.Find("Room111B_ThresholdOfTrust") != null &&
                                       room111BInteriorRoot.Find("Room111B_InteriorEntranceIllusion") != null;
            bool hasRoom111B = room111BRoot != null &&
                               room111BRoot.Find("Room111B_ConcealedOpening") != null &&
                               room111BRoot.Find("Room111B_EastCorridor") != null &&
                               room111BRoot.Find("Room111B_RoomShell") != null &&
                               room111BRoot.Find("Room111B_Signage") != null;
            bool hasFirstLivingMicrofauna = microfaunaRoot != null &&
                                            microfaunaRoot.Find("Microfauna_Utility_Encounter") != null &&
                                            microfaunaRoot.Find("Microfauna_Maintenance_Encounter") != null;
            bool hasFaunalTraces = faunalRoot != null &&
                                   faunalRoot.Find("Faunal_Courtyard_Traces") != null &&
                                   faunalRoot.Find("Faunal_Maintenance_Traces") != null &&
                                   faunalRoot.Find("Faunal_Utility_Traces") != null;
            bool hasEarlyEcology = ecologyRoot != null &&
                                   ecologyRoot.Find("Ecology_Courtyard_Vegetation") != null &&
                                   ecologyRoot.Find("Ecology_Maintenance_Mycelium") != null &&
                                   ecologyRoot.Find("Ecology_Utility_FungalGrowth") != null &&
                                   ecologyRoot.Find("Ecology_Optional_GuestRoomTrace") != null;
            bool hasNarrativeLayer = narrativeRoot != null &&
                                     narrativeRoot.Find("Hotel_Evidence_UnfinishedProjectPlan") != null &&
                                     narrativeRoot.Find("Hotel_Evidence_RoomRegistrationRecord") != null &&
                                     narrativeRoot.Find("Hotel_Evidence_MaintenanceRecord") != null &&
                                     narrativeRoot.Find("Hotel_Evidence_Cobalt60RumorNote") != null &&
                                     narrativeRoot.Find("Hotel_Subtle_Anomalies") != null;
            bool hasNorthWing = northWingRoot != null &&
                                northWingRoot.Find("NorthWing_Connection_Lobby") != null &&
                                northWingRoot.Find("NorthWing_Connection_Service") != null &&
                                northWingRoot.Find("NorthWing_Courtyard") != null &&
                                northWingRoot.Find("NorthWing_EastArcade") != null &&
                                northWingRoot.Find("NorthWing_WestArcade") != null &&
                                northWingRoot.Find("NorthWing_GuestRooms_107_110") != null &&
                                northWingRoot.Find("NorthWing_BanquetHall") != null &&
                                northWingRoot.Find("NorthWing_HousekeepingCore") != null &&
                                northWingRoot.Find("NorthWing_ConstructionDetails") != null;
            bool hasHotelStructure = hotelRoot != null &&
                                     hotelRoot.Find("Hotel_Entrance_Vestibule") != null &&
                                     hotelRoot.Find("Hotel_Lobby_Reception") != null &&
                                     hotelRoot.Find("Hotel_Elevator_Core") != null &&
                                     hotelRoot.Find("Hotel_GuestCorridor") != null &&
                                     hotelRoot.Find("Hotel_Service_Wing") != null &&
                                     hotelRoot.Find("Hotel_GuestRoom_101") != null &&
                                     hotelRoot.Find("Hotel_GuestRoom_102") != null &&
                                     hotelRoot.Find("Hotel_GuestRoom_103") != null &&
                                     hotelRoot.Find("Hotel_GuestRoom_104") != null &&
                                     hotelRoot.Find("Hotel_GuestRoom_105") != null &&
                                     hotelRoot.Find("Hotel_GuestRoom_106") != null &&
                                     envRoot != null &&
                                     envRoot.Find("Hotel_Identity_Signage") != null &&
                                     envRoot.Find("Hotel_Infra_Electrical") != null &&
                                     envRoot.Find("Hotel_Infra_Plumbing") != null &&
                                     envRoot.Find("Hotel_Infra_Structural") != null &&
                                     envRoot.Find("Hotel_Room_Variations") != null &&
                                     hasNorthWing &&
                                     hasNarrativeLayer &&
                                     hasEarlyEcology &&
                                     hasFaunalTraces &&
                                     hasFirstLivingMicrofauna &&
                                     hasRoom111B &&
                                     hasRoom111BInterior &&
                                     NorthwestServiceStaircaseBuilder.VerifyStructurePresent(shell) &&
                                     NorthUpperGalleryBuilder.VerifyStructurePresent(shell) &&
                                     CourtyardLightwellOverlookBuilder.VerifyStructurePresent(shell) &&
                                     EastOverhangBuilder.VerifyStructurePresent(shell) &&
                                     UpperElevatorApproachBuilder.VerifyStructurePresent(shell) &&
                                     UpperElevatorBayArchitectureBuilder.VerifyStructurePresent(shell) &&
                                     UpperPassengerElevatorShaftBuilder.VerifyStructurePresent(shell) &&
                                     UpperPassengerElevatorCabinBuilder.VerifyStructurePresent(shell) &&
                                     UpperPassengerElevatorDoorsBuilder.VerifyStructurePresent(shell);

            int retainedWallCount = 0, pillarCount = 0, missingVoidCount = 0, crookedHatchCount = 0;
            for (int i = 0; i < shell.childCount; i++)
            {
                string n = shell.GetChild(i).name;
                if (n.StartsWith("Wall_", StringComparison.Ordinal) && !n.EndsWith("_Baseboard", StringComparison.Ordinal)) retainedWallCount++;
                else if (n.StartsWith("Pillar_", StringComparison.Ordinal) && !n.EndsWith("_Baseboard", StringComparison.Ordinal)) pillarCount++;
                else if (n == "Backrooms_MissingTileVoid") missingVoidCount++;
                else if (n == "Backrooms_CrookedCeilingTile") crookedHatchCount++;
            }

            int fixtureCount = lights.childCount;
            Light[] fixtureLights = lights.GetComponentsInChildren<Light>(includeInactive: true);
            BackroomsAmbientFlicker[] flickers = lights.GetComponentsInChildren<BackroomsAmbientFlicker>(includeInactive: true);
            Light[] allLights = root.GetComponentsInChildren<Light>(includeInactive: true);
            int shadowCastingLights = 0;
            for (int i = 0; i < allLights.Length; i++)
            {
                if (allLights[i].shadows != LightShadows.None) shadowCastingLights++;
            }

            bool ok = hasHotelStructure &&
                      retainedWallCount == 15 &&
                      pillarCount == 13 &&
                      missingVoidCount == 2 &&
                      crookedHatchCount == 2 &&
                      fixtureCount == 24 &&
                      fixtureLights.Length == 16 &&
                      flickers.Length == 5 &&
                      shadowCastingLights == 0 &&
                      artifacts.Find("SecretRoom_HeavyVaultSafe") != null &&
                      artifacts.Find("Portal_DimensionalMirror_Root") != null;

            Debug.Log($"[BackroomsLevel1Builder] RunVerificationChecks: ok={ok} (hotelStructure={hasHotelStructure}, retainedWalls={retainedWallCount}, pillars={pillarCount}, fixtures={fixtureCount}, fixtureLights={fixtureLights.Length}, flickers={flickers.Length}, shadowLights={shadowCastingLights}).");
            return ok;
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var existing = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in existing)
            {
                if (string.Equals(s.path, scenePath, StringComparison.OrdinalIgnoreCase))
                {
                    s.enabled = true;
                    EditorBuildSettings.scenes = existing.ToArray();
                    return;
                }
            }
            existing.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = existing.ToArray();
        }

        // =====================================================================
        // REALITY-BRIDGE PROPS (FUTURE LIVE API HOOKS TO THE REAL WORLD)
        // =====================================================================
        private static void BuildLoneLaptopWorkstation(
            Transform parent, Vector3 pos, float yaw,
            Material deskMat, Material metalMat, Material chairMat, Material aluminumMat,
            Material laptopScreenMat, Material obsidianMat)
        {
            GameObject root = new GameObject("RealityBridge_LaptopWorkstation");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // The ONLY office desk in Backrooms Level 1
            CreateOfficeDesk(root.transform, Vector3.zero, 0f, deskMat, metalMat);
            // The ONLY office chair in Backrooms Level 1 (pulled slightly back as if someone just stood up)
            CreateOfficeChair(root.transform, new Vector3(-0.08f, 0f, -0.78f), 12f, chairMat, metalMat);

            // Sleek open Laptop on desk (future hook: YouTube mystery channel / live webpage / API viewer)
            GameObject lap = new GameObject("RealityBridge_Laptop");
            lap.transform.SetParent(root.transform, false);
            lap.transform.localPosition = new Vector3(-0.06f, 0.77f, 0.04f);
            lap.transform.localRotation = Quaternion.Euler(0f, -10f, 0f);

            GameObject baseChassis = CreateBox("Laptop_Base", lap.transform, new Vector3(0f, 0.01f, 0f), new Vector3(0.36f, 0.016f, 0.25f), aluminumMat, keepCollider: false);
            CreateBox("Laptop_Keyboard", lap.transform, new Vector3(0f, 0.02f, -0.02f), new Vector3(0.31f, 0.005f, 0.13f), obsidianMat, keepCollider: false);
            CreateBox("Laptop_Trackpad", lap.transform, new Vector3(0f, 0.02f, 0.08f), new Vector3(0.11f, 0.004f, 0.06f), metalMat, keepCollider: false);

            GameObject lidPivot = new GameObject("Laptop_LidPivot");
            lidPivot.transform.SetParent(lap.transform, false);
            lidPivot.transform.localPosition = new Vector3(0f, 0.018f, 0.12f);
            lidPivot.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            CreateBox("Laptop_LidBack", lidPivot.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.36f, 0.24f, 0.012f), aluminumMat, keepCollider: false);
            CreateBox("Laptop_DisplayScreen", lidPivot.transform, new Vector3(0f, 0.12f, -0.008f), new Vector3(0.33f, 0.205f, 0.004f), laptopScreenMat, keepCollider: false);

            BoxCollider col = baseChassis.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 7.5f, 0f);
            col.size = new Vector3(1.5f, 18.0f, 1.8f);
            col.isTrigger = true;
            AttachDesc(baseChassis, "reality-bridge:laptop-mystery-terminal",
                "Estación Solitaria • Laptop Conectada (Enlace Web / YouTube)",
                "Lone Workstation • Connected Laptop (Web / YouTube Bridge)",
                "El único escritorio y silla en todo este nivel. Su pantalla permanece encendida buscando señal de red: preparada para futuras transmisiones reales de YouTube y archivos de misterio.",
                "The sole desk and chair in this entire level. Its glowing screen searches for an uplink: ready for future live YouTube mystery channels and real-world web feeds.",
                new Color(0.45f, 0.82f, 1.0f));
        }

        private static void BuildFmRadioTable(
            Transform parent, Vector3 pos, float yaw,
            Material woodMat, Material brassMat, Material aluminumMat, Material obsidianMat, Material dialMat)
        {
            GameObject root = new GameObject("RealityBridge_FmRadioTable");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Compact wooden side table
            CreateBox("RadioTable_Top", root.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.68f, 0.04f, 0.46f), woodMat, keepCollider: true);
            CreateBox("RadioTable_Leg1", root.transform, new Vector3(-0.28f, 0.36f, -0.18f), new Vector3(0.045f, 0.72f, 0.045f), woodMat, keepCollider: false);
            CreateBox("RadioTable_Leg2", root.transform, new Vector3( 0.28f, 0.36f, -0.18f), new Vector3(0.045f, 0.72f, 0.045f), woodMat, keepCollider: false);
            CreateBox("RadioTable_Leg3", root.transform, new Vector3(-0.28f, 0.36f,  0.18f), new Vector3(0.045f, 0.72f, 0.045f), woodMat, keepCollider: false);
            CreateBox("RadioTable_Leg4", root.transform, new Vector3( 0.28f, 0.36f,  0.18f), new Vector3(0.045f, 0.72f, 0.045f), woodMat, keepCollider: false);

            // Vintage FM Radio receiver
            GameObject radio = CreateBox("FmRadio_Cabinet", root.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.36f, 0.22f, 0.16f), woodMat, keepCollider: false);
            radio.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            CreateBox("FmRadio_SpeakerGrille", radio.transform, new Vector3(-0.18f, -0.02f, 0.52f), new Vector3(0.52f, 0.72f, 0.06f), obsidianMat, keepCollider: false);
            CreateBox("FmRadio_GlowingDial", radio.transform, new Vector3(0.24f, 0.18f, 0.52f), new Vector3(0.34f, 0.24f, 0.05f), dialMat, keepCollider: false);
            CreateBox("FmRadio_Knob1", radio.transform, new Vector3(0.16f, -0.22f, 0.56f), new Vector3(0.11f, 0.16f, 0.14f), brassMat, keepCollider: false);
            CreateBox("FmRadio_Knob2", radio.transform, new Vector3(0.34f, -0.22f, 0.56f), new Vector3(0.11f, 0.16f, 0.14f), brassMat, keepCollider: false);
            GameObject ant = CreateBox("FmRadio_Antenna", radio.transform, new Vector3(0.38f, 1.35f, -0.25f), new Vector3(0.025f, 2.20f, 0.04f), aluminumMat, keepCollider: false);
            ant.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);

            BoxCollider col = radio.AddComponent<BoxCollider>();
            col.size = new Vector3(1.4f, 1.8f, 2.2f);
            col.isTrigger = true;
            AttachDesc(radio, "reality-bridge:fm-radio-receiver",
                "Radio FM Analógico • Sintonizador 99.9 MHz (Podcast / Audio Real)",
                "Analog FM Radio • 99.9 MHz Tuner (Live Podcast / Audio Bridge)",
                "Antiguo receptor FM con dial ámbar encendido en medio del pasillo. Preparado para enlazar podcasts paranormales reales y estaciones de radio en vivo en futuras etapas.",
                "Vintage FM radio glowing with an amber dial in the hall. Ready to stream real paranormal podcasts and live radio broadcasts in upcoming stages.",
                new Color(1.0f, 0.76f, 0.30f));
        }

        private static void BuildAlexaCornerStand(
            Transform parent, Vector3 pos, float yaw,
            Material woodMat, Material obsidianMat, Material cyanRingMat)
        {
            GameObject root = new GameObject("RealityBridge_AlexaCornerStand");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Corner cabinet pedestal (compact 0.52 x 0.78 x 0.52m)
            CreateBox("CornerStand_Body", root.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.50f, 0.76f, 0.50f), woodMat, keepCollider: true);
            CreateBox("CornerStand_Top", root.transform, new Vector3(0f, 0.78f, 0f), new Vector3(0.56f, 0.04f, 0.56f), woodMat, keepCollider: false);

            // Smart Speaker (Echo / Alexa cylinder with iconic glowing cyan-blue top light ring)
            GameObject spk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spk.name = "Alexa_SmartSpeaker";
            spk.transform.SetParent(root.transform, false);
            spk.transform.localPosition = new Vector3(0f, 0.90f, 0f);
            spk.transform.localScale = new Vector3(0.14f, 0.10f, 0.14f);
            SetMat(spk, obsidianMat);
            UnityEngine.Object.DestroyImmediate(spk.GetComponent<Collider>());

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Alexa_CyanListeningRing";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 1.005f, 0f);
            ring.transform.localScale = new Vector3(0.142f, 0.008f, 0.142f);
            SetMat(ring, cyanRingMat);
            UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());

            BoxCollider trig = spk.AddComponent<BoxCollider>();
            trig.size = new Vector3(2.4f, 2.8f, 2.4f);
            trig.isTrigger = true;
            AttachDesc(spk, "reality-bridge:alexa-smart-speaker",
                "Altavoz Inteligente 'Alexa' en Mueble Esquinero (Enlace de Voz / Música)",
                "Smart Speaker 'Alexa' on Corner Stand (Voice / Music Bridge)",
                "Anillo cian en modo escucha sobre un mueble esquinero solitario. Preparado para conectar música real, podcasts paranormales o comandos de voz con el mundo exterior.",
                "Cyan light ring pulsing in listening mode atop a lone corner cabinet. Ready to stream real music, paranormal podcasts, or live external audio feeds.",
                new Color(0.18f, 0.88f, 1.0f));
        }
        private static void BuildUmbralFronterizoNewspaperPedestal(
            Transform parent, Vector3 pos, float yaw,
            Material woodMat, Material metalMat, Material frontPageMat, Material paperMat)
        {
            GameObject root = new GameObject("RealityBridge_UmbralFronterizoPedestal");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Weighted lectern base + slim post (reading surface ~1.05 m, standing height)
            CreateBox("NewspaperPedestal_Base", root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.04f, 0.40f), woodMat, keepCollider: true);
            CreateBox("NewspaperPedestal_Post", root.transform, new Vector3(0f, 0.50f, -0.05f), new Vector3(0.05f, 0.92f, 0.05f), metalMat, keepCollider: false);

            // Slanted reading board (30 deg back-tilt, same reading angle as the iPad holder)
            GameObject board = new GameObject("Newspaper_TiltedBoard");
            board.transform.SetParent(root.transform, false);
            board.transform.localPosition = new Vector3(0f, 1.02f, 0f);
            board.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);

            CreateBox("Newspaper_Board", board.transform, Vector3.zero, new Vector3(0.46f, 0.36f, 0.02f), woodMat, keepCollider: false);
            CreateBox("Newspaper_BoardLip", board.transform, new Vector3(0f, -0.155f, 0.022f), new Vector3(0.46f, 0.03f, 0.02f), woodMat, keepCollider: false);

            // Stack of 3 folded copies (38 x 29 cm visible top half of a standard-format front
            // page); lower copies are plain paper, slightly askew, the top copy carries the front page.
            CreateBox("Newspaper_Copy3", board.transform, new Vector3(0.004f, 0f, 0.014f), new Vector3(0.38f, 0.29f, 0.005f), paperMat, keepCollider: false);
            GameObject copy2 = CreateBox("Newspaper_Copy2", board.transform, new Vector3(-0.003f, 0f, 0.0205f), new Vector3(0.38f, 0.29f, 0.005f), paperMat, keepCollider: false);
            copy2.transform.localRotation = Quaternion.Euler(0f, 0f, 1.5f);
            GameObject copy1 = CreateBox("Newspaper_Copy1_FrontPage", board.transform, new Vector3(0.002f, 0f, 0.027f), new Vector3(0.38f, 0.29f, 0.005f), frontPageMat, keepCollider: false);
            copy1.transform.localRotation = Quaternion.Euler(0f, 0f, -1.0f);

            // No descriptor, trigger or info card by design: inside the game this is a real
            // newspaper and nothing tells the player about it — they discover it themselves.
        }

        /// <summary>
        /// Targeted, idempotent in-place migration for the "El Umbral Fronterizo" newspaper pedestal.
        /// Opens the EXISTING BackroomsLevel1Scene.unity WITHOUT recreating the scene, adds ONLY the
        /// pedestal under Backrooms_RealityBridgeObjects, removes the retired iPad prop, and saves.
        /// Use this instead of the full
        /// "Build Backrooms Level 1 Scene" rebuild, which starts from an empty scene and does NOT
        /// rebuild the migrated upper structures (North Upper Gallery, Upper Elevator Approach /
        /// Shaft / Cabin / Doors, Northwest Service Staircase) — running the full rebuild on a
        /// scene that already has them wipes them out of the saved file.
        /// </summary>
        [MenuItem("MyVirtualCommunity/Migrate Umbral Fronterizo Newspaper Pedestal (In-Place)")]
        public static void MigrateUmbralFronterizoPedestalAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateUmbralFronterizoPedestalInOpenScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[BackroomsLevel1Builder] Umbral Fronterizo newspaper pedestal migrated in place and saved to {ScenePath}.");
        }

        public static void MigrateUmbralFronterizoPedestalInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            Transform realityRoot = root.transform.Find("Backrooms_RealityBridgeObjects");
            if (realityRoot == null)
            {
                throw new InvalidOperationException("Backrooms_RealityBridgeObjects not found in open scene.");
            }

            // Idempotent: remove a previous pedestal before rebuilding it.
            Transform existing = realityRoot.Find("RealityBridge_UmbralFronterizoPedestal");
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            // The retired iPad prop is removed by this migration (approved in Unity 2026-11-30).
            Transform retiredIpad = realityRoot.Find("RealityBridge_DiarioJuarezIpad");
            if (retiredIpad != null)
            {
                UnityEngine.Object.DestroyImmediate(retiredIpad.gameObject);
            }

            // Front-page artwork (written out from the embedded base64) + materials.
            string umbralTexPath = EnsureUmbralFrontPageTexture(UmbralFrontPageTexPath);
            AssetDatabase.Refresh();
            ConfigureUmbralFrontPageTextureImporter(umbralTexPath);
            Material frontPageMat = CreateTexturedMat(UmbralFrontPageMatPath, umbralTexPath, Color.white, 0.05f, Vector2.one);
            Material paperMat = CreateColorMat(UmbralPaperMatPath, new Color(0.87f, 0.78f, 0.56f), 0.05f, 0.0f);
            Material walnutMat = CreateColorMat("Assets/Settings/Backrooms_WalnutWood.mat", new Color(0.36f, 0.20f, 0.11f), 0.34f, 0.0f);
            Material aluminumMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/West_Aluminum.mat");
            if (aluminumMat == null)
            {
                throw new InvalidOperationException("West_Aluminum.mat not found; run the full scene build once to create shared materials.");
            }

            BuildUmbralFronterizoNewspaperPedestal(realityRoot, new Vector3(3.80f, BaseY, 10.00f), 90f,
                walnutMat, aluminumMat, frontPageMat, paperMat);
        }

        // =========================================================================
        // RECEPTION AMBIENCE PILOT (A1–A5 + C1–C4, approved 2026-11-30)
        // Pilot zone only: reception hall / reception / elevators — the first thing
        // the player sees. Lightweight by design: procedural materials, alpha decals,
        // few new meshes, zero added lights, zero added colliders.
        // NEVER run the full rebuild (BuildBackroomsLevel1Scene) to apply this: use
        // MigrateReceptionAmbiencePilotAndSave (in-place) on the existing scene.
        // =========================================================================

        /// <summary>
        /// In-place pilot migration: opens the existing BackroomsLevel1Scene.unity,
        /// removes the retired floating reception canopy, re-authors visuals /
        /// architecture / identity (C2 sign, fixture #1 off, A1 exposed ceiling),
        /// builds the pilot ambience props and saves. Never rebuilds the scene.
        /// </summary>
        [MenuItem("MyVirtualCommunity/Migrate Reception Ambience Pilot (In-Place)")]
        public static void MigrateReceptionAmbiencePilotAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open existing scene at {ScenePath}.");
            }

            MigrateReceptionAmbiencePilotInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save migrated scene at {ScenePath}.");
            }
            Debug.Log($"[BackroomsLevel1Builder] Reception ambience pilot migrated in place and saved to {ScenePath}.");
        }

        public static void MigrateReceptionAmbiencePilotInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Reception ambience pilot migration requires open scene '{ScenePath}', but found '{scene.path}'.");
            }

            // Re-author visuals (C2 sign texture, fixture #1 off), architecture (A1 exposed
            // ceiling, no canopy) and identity (C2 crooked sign) in place first.
            MigrateRemanenciaHotelArchitectureInOpenScene(scene);

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "BackroomsLevel1_Root")
                {
                    root = go;
                    break;
                }
            }
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            Transform shellRoot = root.transform.Find("Backrooms_Architecture");
            Transform hotelRoot = shellRoot != null ? shellRoot.Find(HotelArchitectureRootName) : null;
            if (hotelRoot == null)
            {
                throw new InvalidOperationException($"Expected '{HotelArchitectureRootName}' under Backrooms_Architecture before running the reception ambience pilot.");
            }

            // The retired floating canopy is removed by this migration (approved 2026-11-30):
            // its soffit hung with no visible support and half-hid the fluorescent tube.
            // The base builder no longer creates it.
            Transform lobbyGroup = hotelRoot.Find("Hotel_Lobby_Reception");
            if (lobbyGroup != null)
            {
                Transform soffit = lobbyGroup.Find("Hotel_Reception_CanopySoffit");
                if (soffit != null) UnityEngine.Object.DestroyImmediate(soffit.gameObject);
                Transform valence = lobbyGroup.Find("Hotel_Reception_CanopyValenceTrim");
                if (valence != null) UnityEngine.Object.DestroyImmediate(valence.gameObject);
            }

            RemanenciaVisualMaterials mats = EnsureRemanenciaVisualAssets();
            BuildOrUpdateReceptionAmbiencePilot(hotelRoot, mats);

            // A4: lower the uniform ambient so the remaining lamps + entrance light dominate.
            RenderSettings.ambientIntensity = ReceptionAmbienceAmbientIntensity;
        }

        // A1: exposed steel structure + air duct + hanging fiberglass insulation
        // replacing the retired floating reception canopy (same ceiling volume).
        private static void BuildOrUpdateReceptionExposedCeiling(Transform lobbyGroup, RemanenciaVisualMaterials mats)
        {
            Material steelMat = mats.IndustrialMetal;
            Material insulationMat = CreateColorMat(PilotInsulationMatPath, new Color(0.72f, 0.62f, 0.34f), 0.05f, 0.0f);

            // Two exposed steel beams running E-W above the reception alcove.
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_ExposedBeamN",
                new Vector3(10.8f, CeilingY - 0.24f, 11.3f), Quaternion.identity, new Vector3(7.0f, 0.16f, 0.12f),
                steelMat, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_ExposedBeamS",
                new Vector3(10.8f, CeilingY - 0.24f, 9.7f), Quaternion.identity, new Vector3(7.0f, 0.16f, 0.12f),
                steelMat, keepCollider: false);
            // Rectangular galvanized air duct between the beams + hanger straps to the slab.
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_ExposedDuct",
                new Vector3(10.8f, CeilingY - 0.42f, 10.5f), Quaternion.identity, new Vector3(6.8f, 0.26f, 0.30f),
                steelMat, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_DuctHangerA",
                new Vector3(8.6f, CeilingY - 0.145f, 10.5f), Quaternion.identity, new Vector3(0.04f, 0.29f, 0.04f),
                steelMat, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_DuctHangerB",
                new Vector3(13.0f, CeilingY - 0.145f, 10.5f), Quaternion.identity, new Vector3(0.04f, 0.29f, 0.04f),
                steelMat, keepCollider: false);
            // Tatters of yellowish fiberglass insulation hanging from beams and duct.
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_Insulation_A",
                new Vector3(8.6f, CeilingY - 0.695f, 9.7f), Quaternion.Euler(0f, 0f, 8f), new Vector3(0.55f, 0.75f, 0.025f),
                insulationMat, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_Insulation_B",
                new Vector3(10.2f, CeilingY - 0.695f, 11.3f), Quaternion.Euler(0f, 0f, -10f), new Vector3(0.55f, 0.75f, 0.025f),
                insulationMat, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_Insulation_C",
                new Vector3(11.8f, CeilingY - 0.695f, 9.7f), Quaternion.Euler(0f, 0f, 6f), new Vector3(0.55f, 0.75f, 0.025f),
                insulationMat, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_Insulation_D",
                new Vector3(13.2f, CeilingY - 0.695f, 11.3f), Quaternion.Euler(0f, 0f, -7f), new Vector3(0.55f, 0.75f, 0.025f),
                insulationMat, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Reception_Insulation_E",
                new Vector3(9.9f, CeilingY - 0.85f, 10.5f), Quaternion.Euler(0f, 0f, 12f), new Vector3(0.50f, 0.60f, 0.025f),
                insulationMat, keepCollider: false);
        }

        private static GameObject EnsureHotelSphere(Transform parent, string name, Vector3 worldPos, Vector3 scale, Material mat)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
                go.transform.position = worldPos;
                go.transform.rotation = Quaternion.identity;
                go.transform.localScale = scale;
                SetSharedMatPreservingRendererSettings(go, mat);
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                return go;
            }

            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;
            SetMat(go, mat);
            Collider newCol = go.GetComponent<Collider>();
            if (newCol != null) UnityEngine.Object.DestroyImmediate(newCol);
            return go;
        }

        // C4: one perched pigeon — simple dark body + head silhouette on a beam.
        private static void CreatePerchedPigeon(Transform parent, string name, Vector3 pos, float yawDeg, Material darkMat)
        {
            Transform existing = parent.Find(name);
            GameObject root;
            if (existing != null)
            {
                root = existing.gameObject;
            }
            else
            {
                root = new GameObject(name);
                root.transform.SetParent(parent, false);
            }
            root.transform.position = pos;
            root.transform.rotation = Quaternion.identity;

            float yawRad = yawDeg * Mathf.Deg2Rad;
            Vector3 forward = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));
            EnsureHotelSphere(root.transform, name + "_Body", pos, new Vector3(0.16f, 0.12f, 0.24f), darkMat);
            EnsureHotelSphere(root.transform, name + "_Head", pos + new Vector3(forward.x * 0.10f, 0.08f, forward.z * 0.10f), new Vector3(0.07f, 0.07f, 0.07f), darkMat);
        }

        // A2/A3/A5/C1/C3/C4 + outlet plug holes. Called by the base build (future full
        // builds are born with the pilot) and by MigrateReceptionAmbiencePilotInOpenScene.
        private static void BuildOrUpdateReceptionAmbiencePilot(Transform hotelRootTf, RemanenciaVisualMaterials mats)
        {
            Transform pilotRoot = EnsureHotelSubgroup(hotelRootTf, "Hotel_Reception_AmbiencePilot");
            Transform lobbyGroup = hotelRootTf.Find("Hotel_Lobby_Reception");
            Transform envRoot = hotelRootTf.Find(HotelEnvironmentalIdentityRootName);
            Transform elecGroup = envRoot != null ? envRoot.Find("Hotel_Infra_Electrical") : null;
            if (lobbyGroup == null)
            {
                throw new InvalidOperationException("Hotel_Lobby_Reception not found under Hotel_GroundFloor_Architecture.");
            }

            // --- Decal assets (shared with the anomaly/ecology builders; created on demand) ---
            string stainTexPath = EnsureFeatheredDampSeepDecalTexture("Assets/Textures/Environment/T_Remanencia_Anomaly_SurfaceStain.png");
            string featherTexPath = EnsurePilotFeatherMassDecalTexture(PilotFeatherMassTexPath);
            string graffitiTexPath = EnsureReceptionGraffitiTexture(ReceptionGraffitiTexPath);
            AssetDatabase.Refresh();
            ConfigureAlphaDecalTextureImporter(stainTexPath);
            ConfigureAlphaDecalTextureImporter(featherTexPath);
            ConfigureAlphaDecalTextureImporter(graffitiTexPath);
            Material stainMat = CreateAlphaBlendedDecalMat(AnomalySurfaceStainMatPath, stainTexPath, Color.white, 0.18f, renderQueue: 3001);
            Material featherMat = CreateAlphaBlendedDecalMat(PilotFeatherMassMatPath, featherTexPath, Color.white, 0.10f, renderQueue: 3001);
            Material graffitiMat = CreateAlphaBlendedDecalMat(ReceptionGraffitiMatPath, graffitiTexPath, Color.white, 0.08f, renderQueue: 3002);
            Mesh decalQuad = AssetDatabase.LoadAssetAtPath<Mesh>(DecalQuadMeshPath)
                ?? EnsureEcologyMeshAsset(DecalQuadMeshPath, BuildProceduralDecalQuadMesh);

            Material tennisMat = CreateColorMat(PilotTennisBallMatPath, new Color(0.72f, 0.78f, 0.18f), 0.35f, 0.0f);
            Material cardboardMat = CreateColorMat("Assets/Settings/Backrooms_Cardboard.mat", new Color(0.62f, 0.48f, 0.30f), 0.10f, 0.0f);

            // --- A2: uneven floor grime (dust/damp) + yellowish pigeon feather mass ---
            EnsureOrganicMeshObject(pilotRoot, "PilotFloorDust_Entrance", decalQuad, stainMat,
                new Vector3(14.6f, BaseY + 0.003f, 8.8f), Quaternion.Euler(-90f, 12f, 0f), new Vector3(3.0f, 2.2f, 1f));
            EnsureOrganicMeshObject(pilotRoot, "PilotFloorDust_SouthCorner", decalQuad, stainMat,
                new Vector3(11.6f, BaseY + 0.003f, 2.0f), Quaternion.Euler(-90f, -18f, 0f), new Vector3(2.4f, 1.6f, 1f));
            EnsureOrganicMeshObject(pilotRoot, "PilotFloorDust_ElevatorApron", decalQuad, stainMat,
                new Vector3(5.1f, BaseY + 0.003f, 9.9f), Quaternion.Euler(-90f, 30f, 0f), new Vector3(1.8f, 1.3f, 1f));
            EnsureOrganicMeshObject(pilotRoot, "PilotFeatherMass_Reception", decalQuad, featherMat,
                new Vector3(10.8f, BaseY + 0.004f, 10.6f), Quaternion.Euler(-90f, 8f, 0f), new Vector3(3.4f, 2.2f, 1f));
            EnsureOrganicMeshObject(pilotRoot, "PilotFeatherMass_NorthApron", decalQuad, featherMat,
                new Vector3(5.6f, BaseY + 0.004f, 10.5f), Quaternion.Euler(-90f, -14f, 0f), new Vector3(1.5f, 1.1f, 1f));
            // Fine rubble chips near the feather mass.
            EnsureHotelBox(pilotRoot, "PilotRubble_A",
                new Vector3(10.2f, BaseY + 0.04f, 11.2f), Quaternion.Euler(0f, 24f, 0f), new Vector3(0.09f, 0.08f, 0.11f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(pilotRoot, "PilotRubble_B",
                new Vector3(11.6f, BaseY + 0.03f, 10.1f), Quaternion.Euler(0f, -12f, 0f), new Vector3(0.12f, 0.06f, 0.08f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(pilotRoot, "PilotRubble_C",
                new Vector3(9.4f, BaseY + 0.05f, 10.9f), Quaternion.Euler(0f, 48f, 0f), new Vector3(0.07f, 0.10f, 0.09f),
                mats.ColumnConcrete, keepCollider: false);

            // --- A3: fictional red prayer graffiti on the north wall that greets the player ---
            EnsureOrganicMeshObject(pilotRoot, "PilotGraffiti_Prayer", decalQuad, graffitiMat,
                new Vector3(5.9f, BaseY + 1.55f, 11.885f), Quaternion.Euler(0f, 180f, 0f), new Vector3(2.2f, 0.85f, 1f));

            // --- A5: vertical damp stains on the reception pilasters ---
            EnsureOrganicMeshObject(pilotRoot, "PilotPillarStain_W_A", decalQuad, stainMat,
                new Vector3(7.575f, BaseY + 1.15f, 11.0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(0.55f, 1.7f, 1f));
            EnsureOrganicMeshObject(pilotRoot, "PilotPillarStain_W_B", decalQuad, stainMat,
                new Vector3(7.575f, BaseY + 0.95f, 11.65f), Quaternion.Euler(0f, 90f, 3f), new Vector3(0.42f, 1.3f, 1f));
            EnsureOrganicMeshObject(pilotRoot, "PilotPillarStain_E_A", decalQuad, stainMat,
                new Vector3(14.025f, BaseY + 1.05f, 11.2f), Quaternion.Euler(0f, -90f, 0f), new Vector3(0.55f, 1.6f, 1f));
            EnsureOrganicMeshObject(pilotRoot, "PilotPillarStain_E_B", decalQuad, stainMat,
                new Vector3(14.025f, BaseY + 1.25f, 10.75f), Quaternion.Euler(0f, -90f, -4f), new Vector3(0.40f, 1.2f, 1f));

            // --- A4: empty/broken ceiling lamp housings (stolen bulbs) in the reception ---
            EnsureHotelBox(pilotRoot, "ReceptionAmbience_DeadFixture_A_Frame",
                new Vector3(8.8f, CeilingY - 0.09f, 8.6f), Quaternion.identity, new Vector3(1.1f, 0.05f, 0.16f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(pilotRoot, "ReceptionAmbience_DeadFixture_A_Slot",
                new Vector3(8.8f, CeilingY - 0.10f, 8.6f), Quaternion.identity, new Vector3(0.95f, 0.02f, 0.10f),
                mats.CeilingVoid, keepCollider: false);
            EnsureHotelBox(pilotRoot, "ReceptionAmbience_DeadFixture_B_Frame",
                new Vector3(12.8f, CeilingY - 0.09f, 8.6f), Quaternion.identity, new Vector3(1.1f, 0.05f, 0.16f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(pilotRoot, "ReceptionAmbience_DeadFixture_B_Slot",
                new Vector3(12.8f, CeilingY - 0.10f, 8.6f), Quaternion.identity, new Vector3(0.95f, 0.02f, 0.10f),
                mats.CeilingVoid, keepCollider: false);
            EnsureHotelBox(pilotRoot, "ReceptionAmbience_DeadFixture_C_Frame",
                new Vector3(10.8f, CeilingY - 0.09f, 5.6f), Quaternion.identity, new Vector3(1.1f, 0.05f, 0.16f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(pilotRoot, "ReceptionAmbience_DeadFixture_C_Slot",
                new Vector3(10.8f, CeilingY - 0.10f, 5.6f), Quaternion.identity, new Vector3(0.95f, 0.02f, 0.10f),
                mats.CeilingVoid, keepCollider: false);

            // --- C1: slow dust motes (plus the odd larger mote) where light crosses the reception ---
            Transform dustTf = pilotRoot.Find("ReceptionAmbience_DustMotes");
            GameObject dustGo;
            if (dustTf != null)
            {
                dustGo = dustTf.gameObject;
            }
            else
            {
                dustGo = new GameObject("ReceptionAmbience_DustMotes");
                dustGo.transform.SetParent(pilotRoot, false);
            }
            dustGo.transform.position = new Vector3(10.8f, BaseY + 1.4f, 10.6f);
            dustGo.transform.rotation = Quaternion.identity;
            ParticleSystem ps = dustGo.GetComponent<ParticleSystem>();
            if (ps == null) ps = dustGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.duration = 8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.035f);
            main.startColor = new Color(1f, 0.98f, 0.92f, 0.35f);
            main.gravityModifier = 0.03f;
            main.maxParticles = 150;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 10f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6.4f, 2.4f, 2.4f);

            // --- C3: urbex traces — tennis ball + generic unbranded cardboard box ---
            EnsureHotelSphere(pilotRoot, "ReceptionAmbience_TennisBall",
                new Vector3(12.5f, BaseY + 0.034f, 5.2f), new Vector3(0.068f, 0.068f, 0.068f), tennisMat);
            EnsureHotelBox(pilotRoot, "ReceptionAmbience_CardboardBox",
                new Vector3(15.4f, BaseY + 0.19f, 4.2f), Quaternion.Euler(0f, 20f, 0f), new Vector3(0.38f, 0.38f, 0.38f),
                cardboardMat, keepCollider: false);

            // --- C4: pigeons perched on the exposed beams (visual only; audio layer deferred) ---
            CreatePerchedPigeon(pilotRoot, "ReceptionAmbience_Pigeon_A", new Vector3(9.3f, CeilingY - 0.10f, 9.7f), 35f, mats.CeilingVoid);
            CreatePerchedPigeon(pilotRoot, "ReceptionAmbience_Pigeon_B", new Vector3(12.1f, CeilingY - 0.10f, 11.3f), -140f, mats.CeilingVoid);
            CreatePerchedPigeon(pilotRoot, "ReceptionAmbience_Pigeon_C", new Vector3(13.6f, CeilingY - 0.10f, 9.7f), 90f, mats.CeilingVoid);

            // --- Extra 2: plug holes on both reception outlet plates (phone charger story) ---
            if (elecGroup != null)
            {
                Material slotMat = mats.CeilingVoid;
                EnsureHotelBox(elecGroup, "Hotel_Elec_ReceptionOutletL_SlotA",
                    new Vector3(8.78f, BaseY + 0.42f, 11.831f), Quaternion.identity, new Vector3(0.014f, 0.055f, 0.005f),
                    slotMat, keepCollider: false);
                EnsureHotelBox(elecGroup, "Hotel_Elec_ReceptionOutletL_SlotB",
                    new Vector3(8.82f, BaseY + 0.42f, 11.831f), Quaternion.identity, new Vector3(0.014f, 0.055f, 0.005f),
                    slotMat, keepCollider: false);
                EnsureHotelBox(elecGroup, "Hotel_Elec_ReceptionOutletR_SlotA",
                    new Vector3(12.78f, BaseY + 0.42f, 11.831f), Quaternion.identity, new Vector3(0.014f, 0.055f, 0.005f),
                    slotMat, keepCollider: false);
                EnsureHotelBox(elecGroup, "Hotel_Elec_ReceptionOutletR_SlotB",
                    new Vector3(12.82f, BaseY + 0.42f, 11.831f), Quaternion.identity, new Vector3(0.014f, 0.055f, 0.005f),
                    slotMat, keepCollider: false);
            }
        }

        private static void BuildBorderClockTerminal(
            Transform parent, Vector3 pos, float yaw,
            Material steelMat, Material screenMat, Material glowMat)
        {
            GameObject root = new GameObject("RealityBridge_BorderClockTerminal");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject housing = CreateBox("Terminal_Frame", root.transform, Vector3.zero, new Vector3(0.92f, 0.44f, 0.07f), steelMat, keepCollider: false);
            CreateBox("Terminal_Display", root.transform, new Vector3(0f, 0f, 0.038f), new Vector3(0.84f, 0.36f, 0.008f), screenMat, keepCollider: false);
            CreateBox("Terminal_StatusLed", root.transform, new Vector3(0.40f, 0.18f, 0.04f), new Vector3(0.03f, 0.03f, 0.01f), glowMat, keepCollider: false);

            BoxCollider col = housing.AddComponent<BoxCollider>();
            col.size = new Vector3(1.2f, 1.5f, 4.0f);
            col.isTrigger = true;
            AttachDesc(housing, "reality-bridge:juarez-live-telemetry",
                "Monitor de Telemetría Real • Clima, Hora y Puente Paso del Norte",
                "Real-World Telemetry Monitor • Juárez Weather, Clock & Bridge Wait",
                "Pantalla mural anómala que recibe señales del exterior: clima real de Ciudad Juárez, hora local y tiempos del Puente Paso del Norte (lista para enlazar a World Core).",
                "Anomalous wall monitor receiving signals from the outside: live Ciudad Juárez weather, local time, and Paso del Norte wait times (ready to bind to World Core).",
                new Color(0.32f, 0.95f, 0.85f));
        }

        private static void BuildWallPayphoneTerminal(
            Transform parent, Vector3 pos, float yaw,
            Material aluminumMat, Material obsidianMat, Material redMat, Material brassMat)
        {
            GameObject root = new GameObject("RealityBridge_PayphoneTerminal");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject booth = CreateBox("Payphone_StainlessBody", root.transform, Vector3.zero, new Vector3(0.30f, 0.56f, 0.16f), aluminumMat, keepCollider: false);
            CreateBox("Payphone_KeypadPlate", root.transform, new Vector3(0.02f, 0.04f, 0.085f), new Vector3(0.14f, 0.18f, 0.014f), obsidianMat, keepCollider: false);
            CreateBox("Payphone_CoinSlot", root.transform, new Vector3(0.09f, 0.18f, 0.085f), new Vector3(0.04f, 0.06f, 0.016f), brassMat, keepCollider: false);
            CreateBox("Payphone_ReturnGlow", root.transform, new Vector3(0.02f, -0.17f, 0.085f), new Vector3(0.10f, 0.07f, 0.014f), redMat, keepCollider: false);
            CreateBox("Payphone_Handset", root.transform, new Vector3(-0.11f, 0.06f, 0.09f), new Vector3(0.055f, 0.28f, 0.06f), obsidianMat, keepCollider: false);

            BoxCollider col = booth.AddComponent<BoxCollider>();
            col.size = new Vector3(1.5f, 1.3f, 2.2f);
            col.isTrigger = true;
            AttachDesc(booth, "reality-bridge:payphone-voice-line",
                "Teléfono Público de Monedas (Línea Directa / Mensajes del Exterior)",
                "Public Coin Payphone (External Voice / Mystery Line Bridge)",
                "Caseta metálica de los 90 instalada en un pasillo amarillo sin salida. Preparada para recibir llamadas misteriosas con voz IA o mensajes de audio reales.",
                "1990s steel payphone mounted in a yellow corridor. Ready for future AI voice mystery calls or live external audio messages.",
                new Color(1.0f, 0.42f, 0.42f));
        }

        private static void BuildStreetCamPhotoFrame(
            Transform parent, Vector3 pos, float yaw,
            Material steelMat, Material staticMat, Material aluminumMat)
        {
            GameObject root = new GameObject("RealityBridge_CctvPhotoFrame");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject frame = CreateBox("CctvFrame_Bezel", root.transform, Vector3.zero, new Vector3(0.68f, 0.46f, 0.045f), steelMat, keepCollider: false);
            CreateBox("CctvFrame_InnerTrim", root.transform, new Vector3(0f, 0f, 0.024f), new Vector3(0.62f, 0.40f, 0.008f), aluminumMat, keepCollider: false);
            CreateBox("CctvFrame_Feed", root.transform, new Vector3(0f, 0f, 0.030f), new Vector3(0.58f, 0.36f, 0.006f), staticMat, keepCollider: false);

            BoxCollider col = frame.AddComponent<BoxCollider>();
            col.size = new Vector3(1.2f, 1.4f, 5.0f);
            col.isTrigger = true;
            AttachDesc(frame, "reality-bridge:fideicomiso-cctv-frame",
                "Marco Digital CCTV • Ventana al Puente Paso del Norte",
                "Digital CCTV Frame • Window to Paso del Norte Bridge",
                "Marco metálico colgado en la pared que capta capturas granuladas de las cámaras del Fideicomiso en tiempo real (preparado para sincronizar fotos reales de la calle).",
                "Wall-mounted steel display catching grainy snapshots from the real Paso del Norte Fideicomiso cameras (ready for live street-cam snapshots).",
                new Color(0.58f, 0.84f, 1.0f));
        }

        private static void BuildThermalPrinterPedestal(
            Transform parent, Vector3 pos, float yaw,
            Material woodMat, Material beigeMat, Material paperMat, Material obsidianMat, Material ledMat)
        {
            GameObject root = new GameObject("RealityBridge_ThermalPrinter");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            CreateBox("Printer_Pedestal", root.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.46f, 0.88f, 0.46f), woodMat, keepCollider: true);
            GameObject body = CreateBox("Printer_Body", root.transform, new Vector3(0f, 0.96f, 0f), new Vector3(0.24f, 0.16f, 0.28f), beigeMat, keepCollider: false);
            CreateBox("Printer_Slot", root.transform, new Vector3(0f, 1.045f, 0.04f), new Vector3(0.16f, 0.01f, 0.025f), obsidianMat, keepCollider: false);
            CreateBox("Printer_Led", root.transform, new Vector3(0.08f, 1.02f, 0.142f), new Vector3(0.02f, 0.02f, 0.01f), ledMat, keepCollider: false);
            // Long curling receipt tape spilling over the front edge!
            GameObject tape = CreateBox("Printer_PaperRibbon", root.transform, new Vector3(0f, 0.88f, 0.24f), new Vector3(0.12f, 0.48f, 0.008f), paperMat, keepCollider: false);
            tape.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            BoxCollider col = body.AddComponent<BoxCollider>();
            col.size = new Vector3(1.8f, 2.5f, 1.8f);
            col.isTrigger = true;
            AttachDesc(body, "reality-bridge:thermal-teletype-printer",
                "Impresora Térmica de Teletipo (Reportes y Códigos del Mundo Real)",
                "Thermal Teletype Printer (Live World Core Reports & Codes)",
                "Imprime tiras interminables de papel sobre la alfombra húmeda. Preparada para recibir códigos diarios, reportes ciudadanos o pistas en vivo desde el backend.",
                "Spools endless receipt paper onto the damp carpet. Ready to print daily secret codes, live citizen reports, or clues straight from World Core.",
                new Color(0.88f, 0.94f, 1.0f));
        }

        // =====================================================================
        // STRUCTURAL & PROP BUILDERS
        // =====================================================================
        private static void CreateMissingCeilingTile(Transform parent, Vector3 pos, Material voidMat, Material hatchMat)
        {
            CreateBox("Backrooms_MissingTileVoid", parent,
                new Vector3(pos.x, pos.y - 0.008f, pos.z), new Vector3(0.86f, 0.024f, 0.62f), voidMat, keepCollider: false);
            GameObject serviceHatch = CreateBox("Backrooms_CrookedCeilingTile", parent,
                new Vector3(pos.x + 0.40f, pos.y - 0.085f, pos.z + 0.02f), new Vector3(0.78f, 0.022f, 0.56f), hatchMat, keepCollider: false);
            serviceHatch.transform.localRotation = Quaternion.Euler(11f, 4f, -15f);
        }

        private static void CreateWallSegment(string name, Transform parent, Vector2 a, Vector2 b, float thickness, Material wallMat, Material baseMat)
        {
            Vector2 delta = b - a;
            float len = delta.magnitude;
            Vector2 mid = 0.5f * (a + b);
            Quaternion rot = Quaternion.LookRotation(new Vector3(delta.x, 0f, delta.y), Vector3.up);

            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.position = new Vector3(mid.x, BaseY + ClearHeight * 0.5f, mid.y);
            wall.transform.rotation = rot;
            wall.transform.localScale = new Vector3(thickness, ClearHeight, len + thickness * 0.5f);
            SetMat(wall, wallMat);

            GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = name + "_Baseboard";
            trim.transform.SetParent(parent, false);
            trim.transform.position = new Vector3(mid.x, BaseY + 0.06f, mid.y);
            trim.transform.rotation = rot;
            trim.transform.localScale = new Vector3(thickness + 0.025f, 0.12f, len + thickness * 0.52f);
            SetMat(trim, baseMat);
            UnityEngine.Object.DestroyImmediate(trim.GetComponent<Collider>());
        }

        private static void CreatePillar(string name, Transform parent, float x, float z, float size, Material wallMat, Material baseMat)
        {
            CreateBox(name, parent, new Vector3(x, BaseY + ClearHeight * 0.5f, z), new Vector3(size, ClearHeight, size), wallMat, keepCollider: true);
            CreateBox(name + "_Baseboard", parent, new Vector3(x, BaseY + 0.06f, z), new Vector3(size + 0.03f, 0.12f, size + 0.03f), baseMat, keepCollider: false);
        }

        private static void CreateOfficeDesk(Transform parent, Vector3 localPos, float yaw, Material topMat, Material legMat)
        {
            GameObject g = new GameObject("BackroomsProp_OfficeDesk");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateBox("Desk_Top", g.transform, new Vector3(0f, 0.74f, 0f), new Vector3(1.36f, 0.05f, 0.68f), topMat, keepCollider: true);
            CreateBox("Desk_Drawers", g.transform, new Vector3(0.45f, 0.36f, 0f), new Vector3(0.40f, 0.72f, 0.60f), topMat, keepCollider: true);
            CreateBox("Desk_LegL1", g.transform, new Vector3(-0.62f, 0.36f, -0.28f), new Vector3(0.05f, 0.72f, 0.05f), legMat, keepCollider: false);
            CreateBox("Desk_LegL2", g.transform, new Vector3(-0.62f, 0.36f, 0.28f), new Vector3(0.05f, 0.72f, 0.05f), legMat, keepCollider: false);
        }

        private static void CreateOfficeChair(Transform parent, Vector3 localPos, float yaw, Material fabricMat, Material metalMat)
        {
            GameObject g = new GameObject("BackroomsProp_OfficeChair");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateBox("Chair_Seat", g.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.48f, 0.06f, 0.46f), fabricMat, keepCollider: true);
            CreateBox("Chair_Back", g.transform, new Vector3(0f, 0.74f, -0.21f), new Vector3(0.44f, 0.50f, 0.06f), fabricMat, keepCollider: false);
            CreateBox("Chair_Stem", g.transform, new Vector3(0f, 0.23f, 0f), new Vector3(0.05f, 0.44f, 0.05f), metalMat, keepCollider: false);
            CreateBox("Chair_BaseX", g.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.52f, 0.04f, 0.05f), metalMat, keepCollider: false);
            CreateBox("Chair_BaseZ", g.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.05f, 0.04f, 0.52f), metalMat, keepCollider: false);
        }

        private static void CreateStepLadder(Transform parent, Vector3 pos, float yaw, Material woodMat)
        {
            // Full A-frame painter's stepladder (rails, treads, platform, hinges, stays); see RemanenciaStepLadderBuilder.
            RemanenciaStepLadderBuilder.BuildStepLadder(parent, pos, yaw);
        }

        private static void CreateWaterCooler(Transform parent, Vector3 pos, Material bodyMat, Material jugMat)
        {
            GameObject g = new GameObject("BackroomsProp_WaterCooler");
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            CreateBox("Cooler_Base", g.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.36f, 0.92f, 0.36f), bodyMat, keepCollider: true);
            CreateBox("Cooler_Jug", g.transform, new Vector3(0f, 1.12f, 0f), new Vector3(0.28f, 0.40f, 0.28f), jugMat, keepCollider: false);
        }

        private static void CreateCardboardStack(Transform parent, Vector3 pos, float yaw, Material boxMat)
        {
            GameObject g = new GameObject("BackroomsProp_CardboardStack");
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            CreateBox("Box_Bot1", g.transform, new Vector3(-0.22f, 0.20f, 0f), new Vector3(0.42f, 0.40f, 0.38f), boxMat, keepCollider: true);
            CreateBox("Box_Bot2", g.transform, new Vector3(0.24f, 0.18f, 0.06f), new Vector3(0.40f, 0.36f, 0.36f), boxMat, keepCollider: true);
            GameObject top = CreateBox("Box_Top", g.transform, new Vector3(-0.08f, 0.56f, 0.02f), new Vector3(0.38f, 0.32f, 0.34f), boxMat, keepCollider: false);
            top.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
        }

        // =====================================================================
        // THE 13 ARTIFACTS, LEVEL-OMEGA SAFE & MONUMENTAL DIMENSIONAL PORTAL
        // =====================================================================
        private static void BuildVaultSafeWithAstrolabe(
            Transform parent, SecretRoomDimensionVaultController vaultCtrl, Vector3 pos, Quaternion rot,
            Material darkCorniceMat, Material safeGunmetalMat, Material crimsonVelvetMat, Material obsidianMat,
            Material antiqueBrassMat, Material aluminumMat, Material safeLedAmberMat,
            Material astrolabeCoreMat, Material portalRuneVioletMat)
        {
            GameObject safeRoot = new GameObject("SecretRoom_HeavyVaultSafe");
            safeRoot.transform.SetParent(parent, false);
            safeRoot.transform.position = pos;
            safeRoot.transform.rotation = rot;

            CreateBox("VaultSafe_BasePlinth", safeRoot.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.76f, 0.08f, 0.56f), darkCorniceMat, keepCollider: true);
            CreateBox("VaultSafe_BackWall", safeRoot.transform, new Vector3(0f, 0.54f, -0.23f), new Vector3(0.72f, 0.92f, 0.06f), safeGunmetalMat, keepCollider: true);
            CreateBox("VaultSafe_LeftWall", safeRoot.transform, new Vector3(-0.33f, 0.54f, 0f), new Vector3(0.06f, 0.92f, 0.52f), safeGunmetalMat, keepCollider: true);
            CreateBox("VaultSafe_RightWall", safeRoot.transform, new Vector3(0.33f, 0.54f, 0f), new Vector3(0.06f, 0.92f, 0.52f), safeGunmetalMat, keepCollider: true);
            CreateBox("VaultSafe_BottomWall", safeRoot.transform, new Vector3(0f, 0.11f, 0f), new Vector3(0.72f, 0.06f, 0.52f), safeGunmetalMat, keepCollider: true);
            CreateBox("VaultSafe_TopWall", safeRoot.transform, new Vector3(0f, 0.97f, 0f), new Vector3(0.72f, 0.06f, 0.52f), safeGunmetalMat, keepCollider: true);

            CreateBox("VaultSafe_VelvetFloor", safeRoot.transform, new Vector3(0f, 0.15f, -0.02f), new Vector3(0.60f, 0.02f, 0.40f), crimsonVelvetMat, keepCollider: false);
            CreateBox("VaultSafe_VelvetBack", safeRoot.transform, new Vector3(0f, 0.54f, -0.19f), new Vector3(0.60f, 0.78f, 0.02f), crimsonVelvetMat, keepCollider: false);
            CreateBox("VaultSafe_KeystonePedestal", safeRoot.transform, new Vector3(0f, 0.28f, -0.02f), new Vector3(0.24f, 0.22f, 0.20f), obsidianMat, keepCollider: false);
            CreateBox("VaultSafe_PedestalVelvetTop", safeRoot.transform, new Vector3(0f, 0.40f, -0.02f), new Vector3(0.22f, 0.02f, 0.18f), crimsonVelvetMat, keepCollider: false);

            GameObject safeAstro = new GameObject("VaultSafe_AstrolabeKeystone");
            safeAstro.transform.SetParent(safeRoot.transform, false);
            safeAstro.transform.localPosition = new Vector3(0f, 0.55f, -0.02f);
            BoxCollider astroTrig = safeAstro.AddComponent<BoxCollider>();
            astroTrig.size = new Vector3(0.30f, 0.30f, 0.24f);
            astroTrig.isTrigger = true;
            AttachDesc(safeAstro, "artifact:ojo-del-umbral",
                "El Ojo del Umbral (Astrolabio Dimensional de Obsidiana)",
                "The Eye of the Threshold (Obsidian Dimensional Astrolabe)",
                "Reliquia octagonal de latón grabado y obsidiana con un núcleo de fisura astral. Encaja en la Cuenca Octagonal de la única Puerta Dimensional del laberinto (en el extremo Suroeste).",
                "Octagonal relic of engraved brass and obsidian with an astral rift core. Fits into the Octagonal Socket of the maze's single Dimensional Portal (in the far Southwest chamber).",
                new Color(0.32f, 0.94f, 1.0f));
            CreateAstrolabeModel("Astrolabe_VisualModel", safeAstro.transform, Vector3.zero, Quaternion.Euler(-14f, 0f, 0f), 1.35f,
                antiqueBrassMat, obsidianMat, astrolabeCoreMat, portalRuneVioletMat, out Transform safeSpin);

            vaultCtrl.astrolabeInSafeObject = safeAstro;
            vaultCtrl.astrolabeSafeVisualTransform = safeSpin;
            vaultCtrl.safeAstrolabeAnchor = safeAstro.transform.position;

            GameObject doorPivot = new GameObject("VaultSafe_DoorPivot");
            doorPivot.transform.SetParent(safeRoot.transform, false);
            doorPivot.transform.localPosition = new Vector3(-0.31f, 0.14f, 0.24f);
            GameObject doorLeaf = CreateBox("VaultSafe_DoorLeaf", doorPivot.transform, new Vector3(0.31f, 0.40f, 0f), new Vector3(0.62f, 0.80f, 0.05f), safeGunmetalMat, keepCollider: true);
            BoxCollider clickTrig = doorLeaf.AddComponent<BoxCollider>();
            clickTrig.isTrigger = true;
            for (int b = 0; b < 3; b++)
            {
                CreateBox($"VaultSafe_Bolt_{b}", doorPivot.transform, new Vector3(0.61f, 0.16f + b * 0.24f, -0.02f), new Vector3(0.06f, 0.036f, 0.032f), aluminumMat, keepCollider: false);
            }
            CreateBox("VaultSafe_WheelHub", doorPivot.transform, new Vector3(0.20f, 0.40f, 0.04f), new Vector3(0.07f, 0.07f, 0.04f), antiqueBrassMat, keepCollider: false);
            CreateBox("VaultSafe_SpokeV", doorPivot.transform, new Vector3(0.20f, 0.40f, 0.055f), new Vector3(0.024f, 0.22f, 0.018f), antiqueBrassMat, keepCollider: false);
            CreateBox("VaultSafe_SpokeH", doorPivot.transform, new Vector3(0.20f, 0.40f, 0.055f), new Vector3(0.22f, 0.024f, 0.018f), antiqueBrassMat, keepCollider: false);

            GameObject kp = new GameObject("VaultSafe_KeypadLock");
            kp.transform.SetParent(doorPivot.transform, false);
            kp.transform.localPosition = new Vector3(0.46f, 0.44f, 0.034f);
            CreateBox("VaultSafe_KeypadHousing", kp.transform, Vector3.zero, new Vector3(0.11f, 0.18f, 0.025f), obsidianMat, keepCollider: false);
            CreateBox("VaultSafe_KeypadBezel", kp.transform, new Vector3(0f, 0f, -0.006f), new Vector3(0.125f, 0.195f, 0.014f), antiqueBrassMat, keepCollider: false);
            GameObject ledObj = CreateBox("VaultSafe_KeypadLED", kp.transform, new Vector3(0f, 0.065f, 0.014f), new Vector3(0.072f, 0.018f, 0.008f), safeLedAmberMat, keepCollider: false);

            GameObject blockerGo = new GameObject("VaultSafe_ClosedBlocker");
            blockerGo.transform.SetParent(safeRoot.transform, false);
            blockerGo.transform.localPosition = new Vector3(0f, 0.54f, 0.24f);
            BoxCollider blockerCol = blockerGo.AddComponent<BoxCollider>();
            blockerCol.size = new Vector3(0.62f, 0.80f, 0.05f);
            blockerCol.isTrigger = true;

            SecretKeypadDoorController safeDoorCtrl = safeRoot.AddComponent<SecretKeypadDoorController>();
            safeDoorCtrl.doorId = "safe:backrooms-level1-omega-vault";
            safeDoorCtrl.doorTitleEs = "Caja Fuerte de Contención (Nivel Ω)";
            safeDoorCtrl.doorTitleEn = "Containment Vault Safe (Level Ω)";
            safeDoorCtrl.activeAccessCode = "654321";
            safeDoorCtrl.requiredCodeLength = 6;
            safeDoorCtrl.allowInteriorSafetyBypass = false;
            safeDoorCtrl.southLeafPivot = doorPivot.transform;
            safeDoorCtrl.northLeafPivot = null;
            safeDoorCtrl.closedDoorBlockerCollider = blockerCol;
            safeDoorCtrl.openAngleDegrees = -95f;
            safeDoorCtrl.doorSwingSpeed = 2.6f;
            safeDoorCtrl.keypadInteractionAnchor = safeRoot.transform.TransformPoint(new Vector3(0f, 0.65f, 0.34f));
            safeDoorCtrl.interactionRadius = 2.20f;
            safeDoorCtrl.statusLedRenderer = ledObj.GetComponent<Renderer>();
            vaultCtrl.vaultSafeDoorController = safeDoorCtrl;
        }

        private static void BuildMonumentalDimensionalPortal(
            Transform parent, SecretRoomDimensionVaultController vaultCtrl, Vector3 pos, Quaternion rot,
            Material saltWhiteMat, Material obsidianMat, Material antiqueBrassMat, Material portalDormantMat,
            Material portalRuneVioletMat, Material astrolabeCoreMat, Material rackSteelMat, Material redThreadMat)
        {
            GameObject portalRoot = new GameObject("Portal_DimensionalMirror_Root");
            portalRoot.transform.SetParent(parent, false);
            portalRoot.transform.position = pos;
            portalRoot.transform.rotation = rot;

            CreateBox("Vault_Floor_SaltLine_Portal", portalRoot.transform, new Vector3(0.42f, 0.008f, 0f), new Vector3(0.055f, 0.016f, 1.48f), saltWhiteMat, keepCollider: false);
            CreateBox("Portal_ThresholdPlinth_Base", portalRoot.transform, new Vector3(0.05f, 0.05f, 0f), new Vector3(0.22f, 0.10f, 1.38f), obsidianMat, keepCollider: false);
            CreateBox("Portal_ThresholdPlinth_BrassTrim", portalRoot.transform, new Vector3(0.06f, 0.11f, 0f), new Vector3(0.18f, 0.03f, 1.30f), antiqueBrassMat, keepCollider: false);
            CreateBox("Portal_Frame_LeftPillar", portalRoot.transform, new Vector3(0.04f, 1.28f, -0.58f), new Vector3(0.16f, 2.38f, 0.15f), obsidianMat, keepCollider: true);
            CreateBox("Portal_Frame_RightPillar", portalRoot.transform, new Vector3(0.04f, 1.28f, 0.58f), new Vector3(0.16f, 2.38f, 0.15f), obsidianMat, keepCollider: true);

            float[] ringYs = new float[] { 0.45f, 0.96f, 1.68f, 2.18f };
            for (int i = 0; i < ringYs.Length; i++)
            {
                CreateBox($"Portal_LBand_{i}", portalRoot.transform, new Vector3(0.05f, ringYs[i], -0.58f), new Vector3(0.18f, 0.045f, 0.17f), antiqueBrassMat, keepCollider: false);
                CreateBox($"Portal_RBand_{i}", portalRoot.transform, new Vector3(0.05f, ringYs[i], 0.58f), new Vector3(0.18f, 0.045f, 0.17f), antiqueBrassMat, keepCollider: false);
            }

            CreateBox("Portal_Frame_TopArchBeam", portalRoot.transform, new Vector3(0.06f, 2.48f, 0f), new Vector3(0.18f, 0.14f, 1.42f), obsidianMat, keepCollider: false);
            CreateBox("Portal_Frame_TopBrassCornice", portalRoot.transform, new Vector3(0.07f, 2.57f, 0f), new Vector3(0.20f, 0.05f, 1.46f), antiqueBrassMat, keepCollider: false);
            CreateBox("Portal_Frame_CrownKeystone", portalRoot.transform, new Vector3(0.09f, 2.52f, 0f), new Vector3(0.20f, 0.22f, 0.22f), obsidianMat, keepCollider: false);
            CreateBox("Portal_Frame_CrownRuneGem", portalRoot.transform, new Vector3(0.18f, 2.52f, 0f), new Vector3(0.04f, 0.11f, 0.11f), portalRuneVioletMat, keepCollider: false);

            GameObject mirrorSurface = CreateBox("Portal_MirrorSurface", portalRoot.transform, new Vector3(0.02f, 1.28f, 0f), new Vector3(0.04f, 2.28f, 1.00f), portalDormantMat, keepCollider: false);
            BoxCollider mTrig = mirrorSurface.AddComponent<BoxCollider>();
            mTrig.isTrigger = true;
            vaultCtrl.portalMirrorRenderer = mirrorSurface.GetComponent<Renderer>();
            AttachDesc(mirrorSurface, "portal:umbral-de-lasser",
                "Pasaje dimensional",
                "Dimensional Passage",
                "El mecanismo está activo. Su destino no puede determinarse. La estructura parece conectar este espacio con otra región de Remanencia.",
                "The mechanism is active. Its destination cannot be determined. The structure appears to connect this space to another region of Remanencia.",
                new Color(0.55f, 0.86f, 1.0f));

            GameObject vortexGroup = new GameObject("Portal_ActiveVortexGroup");
            vortexGroup.transform.SetParent(portalRoot.transform, false);
            vortexGroup.transform.localPosition = new Vector3(0.055f, 1.28f, 0f);
            vortexGroup.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            CreateBox("Portal_VortexRing_Outer", vortexGroup.transform, Vector3.zero, new Vector3(0.76f, 0.76f, 0.016f), portalRuneVioletMat, keepCollider: false);
            GameObject midV = CreateBox("Portal_VortexRing_Mid", vortexGroup.transform, new Vector3(0f, 0f, 0.012f), new Vector3(0.54f, 0.54f, 0.016f), antiqueBrassMat, keepCollider: false);
            midV.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            CreateBox("Portal_VortexRing_Inner", vortexGroup.transform, new Vector3(0f, 0f, 0.022f), new Vector3(0.32f, 0.32f, 0.018f), astrolabeCoreMat, keepCollider: false);
            vortexGroup.SetActive(false);
            vaultCtrl.portalActiveVortexGroup = vortexGroup;

            GameObject chainsGroup = new GameObject("Portal_ChainsGroup");
            chainsGroup.transform.SetParent(portalRoot.transform, false);
            chainsGroup.transform.localPosition = new Vector3(0.085f, 1.28f, 0f);
            GameObject c1 = CreateBox("Portal_SealChain_Diag1", chainsGroup.transform, Vector3.zero, new Vector3(0.036f, 2.08f, 0.055f), rackSteelMat, keepCollider: false);
            c1.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            GameObject c2 = CreateBox("Portal_SealChain_Diag2", chainsGroup.transform, Vector3.zero, new Vector3(0.036f, 2.08f, 0.055f), rackSteelMat, keepCollider: false);
            c2.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            CreateBox("Portal_SealPadlock_Body", chainsGroup.transform, new Vector3(0.025f, 0f, 0f), new Vector3(0.05f, 0.16f, 0.12f), antiqueBrassMat, keepCollider: false);
            CreateBox("Portal_SealPadlock_Rune", chainsGroup.transform, new Vector3(0.052f, 0f, 0f), new Vector3(0.015f, 0.07f, 0.07f), redThreadMat, keepCollider: false);
            vaultCtrl.portalChainsGroup = chainsGroup;

            GameObject riftLightGo = new GameObject("Portal_DimensionalRiftLight");
            riftLightGo.transform.SetParent(portalRoot.transform, false);
            riftLightGo.transform.localPosition = new Vector3(0.45f, 1.35f, 0f);
            Light rl = riftLightGo.AddComponent<Light>();
            rl.type = LightType.Point;
            rl.color = new Color(0.58f, 0.24f, 0.92f);
            rl.intensity = 0.55f;
            rl.range = 5.2f;
            rl.shadows = LightShadows.None;
            vaultCtrl.portalRiftLight = rl;

            GameObject socketRoot = new GameObject("Portal_KeystoneSocket_Root");
            socketRoot.transform.SetParent(portalRoot.transform, false);
            socketRoot.transform.localPosition = new Vector3(0.12f, 1.28f, 0.58f);
            CreateBox("Socket_AltarConsole", socketRoot.transform, new Vector3(-0.02f, 0f, 0f), new Vector3(0.08f, 0.30f, 0.26f), obsidianMat, keepCollider: false);
            CreateBox("Socket_OctBezel_A", socketRoot.transform, new Vector3(0.02f, 0f, 0f), new Vector3(0.028f, 0.21f, 0.21f), antiqueBrassMat, keepCollider: false);
            GameObject octB = CreateBox("Socket_OctBezel_B", socketRoot.transform, new Vector3(0.02f, 0f, 0f), new Vector3(0.028f, 0.21f, 0.21f), antiqueBrassMat, keepCollider: false);
            octB.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            CreateBox("Socket_EmptyRecess_A", socketRoot.transform, new Vector3(0.032f, 0f, 0f), new Vector3(0.02f, 0.16f, 0.16f), obsidianMat, keepCollider: false);
            GameObject recB = CreateBox("Socket_EmptyRecess_B", socketRoot.transform, new Vector3(0.032f, 0f, 0f), new Vector3(0.02f, 0.16f, 0.16f), obsidianMat, keepCollider: false);
            recB.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            CreateBox("Socket_CenterContactPin", socketRoot.transform, new Vector3(0.04f, 0f, 0f), new Vector3(0.016f, 0.038f, 0.038f), portalRuneVioletMat, keepCollider: false);

            GameObject trigGo = new GameObject("Portal_KeystoneSocket_Trigger");
            trigGo.transform.SetParent(socketRoot.transform, false);
            trigGo.transform.localPosition = new Vector3(0.04f, 0f, 0f);
            BoxCollider sCol = trigGo.AddComponent<BoxCollider>();
            sCol.size = new Vector3(0.18f, 0.34f, 0.32f);
            sCol.isTrigger = true;
            AttachDesc(trigGo, "portal:cuenca-octagonal",
                "Cuenca Octagonal del Umbral (Receptáculo Astral)",
                "Octagonal Threshold Socket (Astral Receptacle)",
                "Receptáculo octagonal tallado en latón y obsidiana. Inserta aquí 'El Ojo del Umbral' (resguardado en la Caja Fuerte Nivel Ω del Ala Noroeste) para activar el Portal Dimensional.",
                "Octagonal brass-and-obsidian receptacle. Insert 'The Eye of the Threshold' (from the NW Wing Level-Ω Vault Safe) here to activate the Dimensional Portal.",
                new Color(1.0f, 0.78f, 0.32f));

            GameObject sockAstro = CreateAstrolabeModel("Portal_InsertedAstrolabeKeystone", socketRoot.transform,
                new Vector3(0.048f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), 1.35f,
                antiqueBrassMat, obsidianMat, astrolabeCoreMat, portalRuneVioletMat, out Transform sockSpin);
            sockAstro.SetActive(false);
            vaultCtrl.astrolabeInSocketObject = sockAstro;
            vaultCtrl.astrolabeSocketRingTransform = sockSpin;
            vaultCtrl.portalSocketAnchor = socketRoot.transform.position;
            vaultCtrl.portalCenterAnchor = portalRoot.transform.position + Vector3.up * 1.30f;
        }

        private static GameObject CreateAstrolabeModel(
            string name, Transform parent, Vector3 localPos, Quaternion localRot, float scale,
            Material brassMat, Material obsidianMat, Material coreGlowMat, Material runeGlowMat, out Transform spinTransform)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = localRot;
            root.transform.localScale = Vector3.one * scale;

            CreateBox("Astrolabe_OuterOct_A", root.transform, Vector3.zero, new Vector3(0.115f, 0.115f, 0.018f), brassMat, keepCollider: false);
            GameObject octB = CreateBox("Astrolabe_OuterOct_B", root.transform, Vector3.zero, new Vector3(0.115f, 0.115f, 0.018f), brassMat, keepCollider: false);
            octB.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            CreateBox("Astrolabe_ObsidianInlay_A", root.transform, new Vector3(0f, 0f, 0.004f), new Vector3(0.086f, 0.086f, 0.020f), obsidianMat, keepCollider: false);
            GameObject inB = CreateBox("Astrolabe_ObsidianInlay_B", root.transform, new Vector3(0f, 0f, 0.004f), new Vector3(0.086f, 0.086f, 0.020f), obsidianMat, keepCollider: false);
            inB.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            GameObject spinRing = new GameObject("Astrolabe_SpinningCelestialRing");
            spinRing.transform.SetParent(root.transform, false);
            spinRing.transform.localPosition = new Vector3(0f, 0f, 0.012f);
            CreateBox("Astrolabe_CrossBar_H", spinRing.transform, Vector3.zero, new Vector3(0.105f, 0.014f, 0.012f), brassMat, keepCollider: false);
            CreateBox("Astrolabe_CrossBar_V", spinRing.transform, Vector3.zero, new Vector3(0.014f, 0.105f, 0.012f), brassMat, keepCollider: false);
            GameObject rDia = CreateBox("Astrolabe_RuneRing", spinRing.transform, Vector3.zero, new Vector3(0.058f, 0.058f, 0.014f), runeGlowMat, keepCollider: false);
            rDia.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            CreateBox("Astrolabe_RiftCoreCrystal", spinRing.transform, new Vector3(0f, 0f, 0.008f), new Vector3(0.034f, 0.034f, 0.022f), coreGlowMat, keepCollider: false);

            spinTransform = spinRing.transform;
            return root;
        }

        private static void BuildEvidenceCorkboard(Transform parent, Vector3 pos, Quaternion rot,
            Material frameMat, Material corkMat, Material paperMat, Material astrolabeCoreMat, Material stickyMat, Material redThreadMat)
        {
            GameObject r = new GameObject("Artifact_EvidenceCorkboard");
            r.transform.SetParent(parent, false);
            r.transform.position = pos;
            r.transform.rotation = rot;
            CreateBox("Corkboard_WoodFrame", r.transform, Vector3.zero, new Vector3(0.04f, 0.82f, 1.12f), frameMat, keepCollider: false);
            GameObject face = CreateBox("Corkboard_CorkSurface", r.transform, new Vector3(-0.014f, 0f, 0f), new Vector3(0.024f, 0.74f, 1.04f), corkMat, keepCollider: false);
            BoxCollider col = face.AddComponent<BoxCollider>();
            col.isTrigger = true;
            AttachDesc(face, "artifact:muro-evidencias-pdn",
                "Muro de Evidencias Conspirativas PDN-00 (Pista Bóveda Ω: 654321)",
                "Conspiracy Evidence Board PDN-00 (Vault Ω Clue: 654321)",
                "Fotografías de Av. Benito Juárez conectadas con hilos rojos hacia un boceto del Espejo Dimensional. Nota amarilla: 'BÓVEDA NIVEL Ω EN ALA NOROESTE • CÓDIGO INVERSO: 6-5-4-3-2-1'.",
                "Photos of Av. Benito Juárez linked with red yarn to a sketch of the Dimensional Mirror. Yellow note: 'LEVEL-Ω VAULT IN NW WING • REVERSE CODE: 6-5-4-3-2-1'.",
                new Color(1.0f, 0.88f, 0.28f));
            CreateBox("Evidence_Photo_1", r.transform, new Vector3(-0.028f, 0.16f, -0.30f), new Vector3(0.01f, 0.22f, 0.26f), paperMat, keepCollider: false);
            CreateBox("Evidence_Diagram", r.transform, new Vector3(-0.028f, 0.12f, 0.26f), new Vector3(0.01f, 0.26f, 0.26f), paperMat, keepCollider: false);
            CreateBox("Evidence_DiagramCore", r.transform, new Vector3(-0.034f, 0.12f, 0.26f), new Vector3(0.01f, 0.14f, 0.14f), astrolabeCoreMat, keepCollider: false);
            CreateBox("Evidence_StickyNote_654321", r.transform, new Vector3(-0.030f, -0.18f, -0.06f), new Vector3(0.012f, 0.18f, 0.22f), stickyMat, keepCollider: false);
            GameObject t1 = CreateBox("Evidence_RedThread_1", r.transform, new Vector3(-0.035f, 0.14f, -0.02f), new Vector3(0.008f, 0.016f, 0.56f), redThreadMat, keepCollider: false);
            t1.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            GameObject t2 = CreateBox("Evidence_RedThread_2", r.transform, new Vector3(-0.035f, -0.03f, 0.10f), new Vector3(0.008f, 0.016f, 0.44f), redThreadMat, keepCollider: false);
            t2.transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);
        }

        // =====================================================================
        // 12 ORIGINAL ARCHIVAL & ANOMALOUS ARTIFACTS (IP-01 REPLACEMENTS)
        // =====================================================================
        private static void BuildShiftClock0307(Transform parent, Vector3 pos, Quaternion rot,
            Material steelMat, Material brassMat, Material faceMat, Material darkMat)
        {
            GameObject r = new GameObject("Artifact_ShiftClock0307");
            r.transform.SetParent(parent, false);
            r.transform.position = pos;
            r.transform.rotation = rot;

            // Rectangular industrial shift timekeeper housing with recessed punch-card slot
            GameObject housing = CreateBox("ShiftClock_Housing", r.transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.20f, 0.24f, 0.11f), steelMat, keepCollider: false);
            BoxCollider col = housing.AddComponent<BoxCollider>();
            col.size = new Vector3(1.5f, 1.4f, 2.2f);
            col.isTrigger = true;
            AttachDesc(housing, ProgressionIds.ArtifactShiftClock0307,
                "Reloj de Turno 03:07",
                "Shift Clock 03:07",
                "Reloj checador industrial detenido a las 03:07. Sin importar la hora en Ciudad Juárez ni el turno del corredor fronterizo, sus manecillas jamás avanzan.",
                "Industrial shift timekeeper frozen at 03:07. Regardless of the local hour in Ciudad Juárez or the border corridor shift, its hands never move.",
                new Color(1.0f, 0.80f, 0.34f));

            CreateBox("ShiftClock_BaseFoot", r.transform, new Vector3(0f, -0.065f, 0f), new Vector3(0.23f, 0.024f, 0.14f), darkMat, keepCollider: false);
            CreateBox("ShiftClock_BrassBezel", r.transform, new Vector3(0f, 0.095f, 0.056f), new Vector3(0.145f, 0.125f, 0.012f), brassMat, keepCollider: false);
            CreateBox("ShiftClock_DialFace", r.transform, new Vector3(0f, 0.095f, 0.064f), new Vector3(0.120f, 0.102f, 0.006f), faceMat, keepCollider: false);
            CreateBox("ShiftClock_HourHand", r.transform, new Vector3(0.018f, 0.095f, 0.070f), new Vector3(0.036f, 0.008f, 0.005f), darkMat, keepCollider: false);
            GameObject minHand = CreateBox("ShiftClock_MinuteHand", r.transform, new Vector3(0.010f, 0.114f, 0.070f), new Vector3(0.007f, 0.044f, 0.005f), darkMat, keepCollider: false);
            minHand.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            CreateBox("ShiftClock_CardSlot", r.transform, new Vector3(0f, -0.015f, 0.056f), new Vector3(0.110f, 0.016f, 0.014f), darkMat, keepCollider: false);
        }

        private static void BuildSealedNotebook(Transform parent, Vector3 pos, Quaternion rot,
            Material leatherMat, Material pageMat, Material brassMat, Material strapMat)
        {
            GameObject notebook = CreateBox("Artifact_SealedNotebook", parent, pos, new Vector3(0.22f, 0.048f, 0.30f), leatherMat, keepCollider: false);
            notebook.transform.rotation = rot;
            BoxCollider col = notebook.AddComponent<BoxCollider>();
            col.size = new Vector3(1.4f, 3.6f, 1.4f);
            col.isTrigger = true;
            AttachDesc(notebook, ProgressionIds.ArtifactSealedNotebook,
                "Cuaderno de Páginas Selladas",
                "Notebook of Sealed Pages",
                "Cuaderno de campo manchado por la humedad con diagramas técnicos doblados y varias hojas pegadas entre sí. Sus márgenes registran lecturas de un plano que no coincide con la superficie.",
                "Water-damaged field notebook filled with folded technical diagrams and pages sealed together. Its margins log survey measurements that do not match the surface grid.",
                new Color(0.82f, 0.84f, 0.90f));

            CreateBox("Notebook_PageBlock", notebook.transform, new Vector3(0.05f, 0f, 0f), new Vector3(0.92f, 0.72f, 0.94f), pageMat, keepCollider: false);
            GameObject foldedSheet = CreateBox("Notebook_FoldedDiagramSheet", notebook.transform, new Vector3(0.22f, 0.12f, 0.10f), new Vector3(0.76f, 0.08f, 0.60f), pageMat, keepCollider: false);
            foldedSheet.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
            CreateBox("Notebook_TieBand", notebook.transform, new Vector3(0.08f, 0f, 0f), new Vector3(0.14f, 1.08f, 1.04f), strapMat, keepCollider: false);
            CreateBox("Notebook_CornerClasp", notebook.transform, new Vector3(0.42f, 0.44f, -0.40f), new Vector3(0.18f, 0.22f, 0.16f), brassMat, keepCollider: false);
        }

        private static void BuildServiceIntercom(Transform parent, Vector3 pos, Quaternion rot,
            Material steelMat, Material aluminumMat, Material obsidianMat, Material brassMat, Material ledMat)
        {
            GameObject r = new GameObject("Artifact_ServiceIntercom");
            r.transform.SetParent(parent, false);
            r.transform.position = pos;
            r.transform.rotation = rot;

            GameObject housing = CreateBox("Intercom_SteelHousing", r.transform, Vector3.zero, new Vector3(0.09f, 0.28f, 0.20f), steelMat, keepCollider: false);
            BoxCollider col = housing.AddComponent<BoxCollider>();
            col.size = new Vector3(2.2f, 1.4f, 1.4f);
            col.isTrigger = true;
            AttachDesc(housing, ProgressionIds.ArtifactServiceIntercom,
                "Intercomunicador de Servicio sin Línea",
                "Unwired Service Intercom",
                "Caja de intercomunicación municipal fijada a la columna con el ducto eléctrico cortado. Aunque no existe tendido conectado, el altavoz emite breves chasquidos de portadora en los pasillos vacíos.",
                "Municipal-style wall intercom box bolted to the column with its conduit sheared off. Though no line is connected, the speaker emits brief carrier clicks across the empty halls.",
                new Color(0.75f, 0.80f, 0.90f));

            CreateBox("Intercom_FacePlate", r.transform, new Vector3(-0.048f, 0f, 0f), new Vector3(0.012f, 0.24f, 0.17f), aluminumMat, keepCollider: false);
            CreateBox("Intercom_GrilleSlat_1", r.transform, new Vector3(-0.056f, 0.075f, 0f), new Vector3(0.008f, 0.014f, 0.12f), obsidianMat, keepCollider: false);
            CreateBox("Intercom_GrilleSlat_2", r.transform, new Vector3(-0.056f, 0.048f, 0f), new Vector3(0.008f, 0.014f, 0.12f), obsidianMat, keepCollider: false);
            CreateBox("Intercom_GrilleSlat_3", r.transform, new Vector3(-0.056f, 0.021f, 0f), new Vector3(0.008f, 0.014f, 0.12f), obsidianMat, keepCollider: false);
            CreateBox("Intercom_CallButton", r.transform, new Vector3(-0.058f, -0.055f, 0.028f), new Vector3(0.016f, 0.032f, 0.032f), brassMat, keepCollider: false);
            CreateBox("Intercom_StatusLamp", r.transform, new Vector3(-0.058f, -0.055f, -0.042f), new Vector3(0.012f, 0.020f, 0.020f), ledMat, keepCollider: false);
            CreateBox("Intercom_CutConduitStub", r.transform, new Vector3(-0.010f, -0.20f, 0f), new Vector3(0.026f, 0.14f, 0.026f), aluminumMat, keepCollider: false);
        }

        private static void BuildSignalMonitor(Transform parent, Vector3 pos, Quaternion rot,
            Material gunmetalMat, Material crtStaticMat, Material aluminumMat, Material obsidianMat)
        {
            GameObject r = new GameObject("Artifact_SignalMonitor_Root");
            r.transform.SetParent(parent, false);
            r.transform.position = pos;
            r.transform.rotation = rot;

            GameObject cab = CreateBox("SignalMonitor_Chassis", r.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.50f, 0.42f, 0.36f), gunmetalMat, keepCollider: false);
            BoxCollider col = cab.AddComponent<BoxCollider>();
            col.isTrigger = true;
            AttachDesc(cab, ProgressionIds.ArtifactSignalMonitor,
                "Monitor de Señal sin Origen",
                "Unsourced Signal Monitor",
                "Monitor CRT industrial encendido sin cable de alimentación en un nicho del ala Oeste. Sus barras horizontales de interferencia barren la pantalla en un ciclo irregular sin fuente identificable.",
                "Industrial CRT test monitor glowing without a power cord in a West wing niche. Irregular horizontal scan bars drift across its screen with no traceable broadcast source.",
                new Color(0.55f, 0.84f, 1.0f));

            // Recessed bezel & glowing interference screen with irregular horizontal scan bars (no circular ring, no VHS)
            CreateBox("SignalMonitor_Bezel", r.transform, new Vector3(-0.04f, 0.27f, 0.182f), new Vector3(0.36f, 0.29f, 0.014f), obsidianMat, keepCollider: false);
            CreateBox("SignalMonitor_Screen", r.transform, new Vector3(-0.04f, 0.27f, 0.190f), new Vector3(0.32f, 0.25f, 0.008f), crtStaticMat, keepCollider: false);
            CreateBox("SignalMonitor_ScanBar_A", r.transform, new Vector3(-0.04f, 0.335f, 0.196f), new Vector3(0.31f, 0.018f, 0.004f), obsidianMat, keepCollider: false);
            CreateBox("SignalMonitor_ScanBar_B", r.transform, new Vector3(-0.08f, 0.255f, 0.196f), new Vector3(0.22f, 0.012f, 0.004f), aluminumMat, keepCollider: false);
            CreateBox("SignalMonitor_ScanBar_C", r.transform, new Vector3(0.01f, 0.195f, 0.196f), new Vector3(0.24f, 0.016f, 0.004f), obsidianMat, keepCollider: false);
            CreateBox("SignalMonitor_ControlStrip", r.transform, new Vector3(0.185f, 0.26f, 0.185f), new Vector3(0.055f, 0.28f, 0.012f), aluminumMat, keepCollider: false);
            CreateBox("SignalMonitor_DialTop", r.transform, new Vector3(0.185f, 0.33f, 0.198f), new Vector3(0.028f, 0.028f, 0.018f), obsidianMat, keepCollider: false);
            CreateBox("SignalMonitor_DialBottom", r.transform, new Vector3(0.185f, 0.26f, 0.198f), new Vector3(0.028f, 0.028f, 0.018f), obsidianMat, keepCollider: false);

            GameObject glow = new GameObject("SignalMonitor_Glow");
            glow.transform.SetParent(r.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.30f, 0.45f);
            Light l = glow.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.45f, 0.78f, 1.0f);
            l.intensity = 0.85f;
            l.range = 4.6f;
            l.shadows = LightShadows.None;
        }

        private static void BuildSpecimenVitrine(Transform parent, Vector3 pos, Quaternion rot,
            Material woodMat, Material glassMat, Material ceramicMat, Material obsidianMat, Material brassMat)
        {
            GameObject r = new GameObject("Artifact_SpecimenVitrine");
            r.transform.SetParent(parent, false);
            r.transform.position = pos;
            r.transform.rotation = rot;

            CreateBox("Vitrine_WoodBase", r.transform, new Vector3(0f, 0.025f, 0f), new Vector3(0.46f, 0.05f, 0.34f), woodMat, keepCollider: false);
            CreateBox("Vitrine_WoodTop", r.transform, new Vector3(0f, 0.70f, 0f), new Vector3(0.46f, 0.045f, 0.34f), woodMat, keepCollider: false);
            CreateBox("Vitrine_BackPanel", r.transform, new Vector3(0f, 0.36f, -0.15f), new Vector3(0.44f, 0.64f, 0.028f), woodMat, keepCollider: false);
            GameObject glass = CreateBox("Vitrine_GlassEnclosure", r.transform, new Vector3(0f, 0.36f, 0.01f), new Vector3(0.43f, 0.64f, 0.31f), glassMat, keepCollider: false);
            BoxCollider col = glass.AddComponent<BoxCollider>();
            col.isTrigger = true;
            AttachDesc(glass, ProgressionIds.ArtifactSpecimenVitrine,
                "Vitrina de Muestra: Figura sin Rasgos",
                "Specimen Vitrine: Featureless Figure",
                "Vitrina sellada de archivo que resguarda una forma cerámica lisa y sin rostro ni inscripción. Su placa de inventario carece de fecha de ingreso o procedencia.",
                "Sealed archival vitrine housing a smooth, featureless ceramic form with no markings. Its brass inventory tag carries neither an intake date nor a point of origin.",
                new Color(0.84f, 0.78f, 0.66f));

            // Small unlabelled brass catalog plaque on base front + abstract non-human tapered ceramic monolith
            CreateBox("Vitrine_CatalogPlaque", r.transform, new Vector3(0f, 0.028f, 0.175f), new Vector3(0.14f, 0.032f, 0.010f), brassMat, keepCollider: false);
            CreateBox("Specimen_Plinth", r.transform, new Vector3(0f, 0.09f, 0f), new Vector3(0.22f, 0.08f, 0.18f), obsidianMat, keepCollider: false);
            CreateBox("Specimen_LowerTier", r.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.15f, 0.16f, 0.12f), ceramicMat, keepCollider: false);
            GameObject midTier = CreateBox("Specimen_MidPrism", r.transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.11f, 0.18f, 0.11f), ceramicMat, keepCollider: false);
            midTier.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            CreateBox("Specimen_BrassCollar", r.transform, new Vector3(0f, 0.455f, 0f), new Vector3(0.12f, 0.018f, 0.12f), brassMat, keepCollider: false);
            CreateBox("Specimen_UpperMonolith", r.transform, new Vector3(0f, 0.535f, 0f), new Vector3(0.085f, 0.14f, 0.085f), ceramicMat, keepCollider: false);
        }

        private static void BuildArticulatedWoodAssembly(Transform parent, Vector3 pos, Quaternion rot,
            Material walnutMat, Material mahoganyMat, Material brassMat)
        {
            GameObject r = new GameObject("Artifact_ArticulatedWoodAssembly");
            r.transform.SetParent(parent, false);
            r.transform.position = pos;
            r.transform.rotation = rot;

            // Abstract jointed wooden workshop calibration linkage & hanging brass plumb weight
            GameObject baseBlock = CreateBox("WoodAssembly_BaseBlock", r.transform, new Vector3(0f, 0.035f, 0f), new Vector3(0.26f, 0.07f, 0.18f), mahoganyMat, keepCollider: false);
            BoxCollider col = baseBlock.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 3.2f, 0f);
            col.size = new Vector3(1.5f, 7.2f, 1.8f);
            col.isTrigger = true;
            AttachDesc(baseBlock, ProgressionIds.ArtifactArticulatedWoodAssembly,
                "Ensamble de Madera Articulado",
                "Articulated Wooden Assembly",
                "Estructura articulada de madera y pernos de latón abandonada sobre una caja de archivo. Sus brazos móviles conservan marcas de calibración a lápiz, aunque no corresponde a ningún instrumento convencional.",
                "Hand-built jointed wooden frame with brass pivot pins left atop an archive crate. Its hinged arms bear pencil calibration marks, yet it matches no standard drafting or survey tool.",
                new Color(0.86f, 0.68f, 0.42f));

            GameObject strutL = CreateBox("WoodAssembly_StrutLeft", r.transform, new Vector3(-0.07f, 0.21f, 0f), new Vector3(0.032f, 0.30f, 0.036f), walnutMat, keepCollider: false);
            strutL.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            GameObject strutR = CreateBox("WoodAssembly_StrutRight", r.transform, new Vector3(0.07f, 0.21f, 0f), new Vector3(0.032f, 0.30f, 0.036f), walnutMat, keepCollider: false);
            strutR.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            CreateBox("WoodAssembly_CrossBeam", r.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.24f, 0.030f, 0.042f), mahoganyMat, keepCollider: false);
            GameObject upperArm = CreateBox("WoodAssembly_CantileverArm", r.transform, new Vector3(0.05f, 0.43f, 0.01f), new Vector3(0.22f, 0.026f, 0.032f), walnutMat, keepCollider: false);
            upperArm.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
            CreateBox("WoodAssembly_PivotPinL", r.transform, new Vector3(-0.045f, 0.35f, 0.024f), new Vector3(0.024f, 0.024f, 0.022f), brassMat, keepCollider: false);
            CreateBox("WoodAssembly_PivotPinR", r.transform, new Vector3(0.045f, 0.35f, 0.024f), new Vector3(0.024f, 0.024f, 0.022f), brassMat, keepCollider: false);
            CreateBox("WoodAssembly_PlumbWeight", r.transform, new Vector3(0.0f, 0.19f, 0.01f), new Vector3(0.038f, 0.075f, 0.038f), brassMat, keepCollider: false);
        }

        private static void BuildArchiveCase06(Transform parent, Vector3 pos, Quaternion rot,
            Material steelMat, Material beigeMat, Material aluminumMat, Material obsidianMat)
        {
            GameObject box = CreateBox("Artifact_ArchiveCase06", parent, pos, new Vector3(0.30f, 0.34f, 0.22f), steelMat, keepCollider: false);
            box.transform.rotation = rot;
            BoxCollider col = box.AddComponent<BoxCollider>();
            col.size = new Vector3(1.2f, 1.3f, 1.4f);
            col.isTrigger = true;
            AttachDesc(box, ProgressionIds.ArtifactArchiveCase06,
                "Caja de Archivo 06",
                "Archive Case 06",
                "Contenedor metálico de archivo sin logotipo comercial, asegurado con cierre de acero sobre las cajas húmedas del pasillo Norte. Su etiqueta numerada '06' está en blanco en el reverso.",
                "Unbranded archival storage case secured with a steel latch atop damp corridor cartons in the North hall. Its numbered index tag '06' bears no sender or contents manifest.",
                new Color(0.76f, 0.80f, 0.84f));

            CreateBox("ArchiveCase_LidSeam", box.transform, new Vector3(0f, 0.34f, 0f), new Vector3(1.03f, 0.06f, 1.03f), obsidianMat, keepCollider: false);
            CreateBox("ArchiveCase_Latch", box.transform, new Vector3(0f, 0.24f, 0.52f), new Vector3(0.18f, 0.24f, 0.08f), aluminumMat, keepCollider: false);
            CreateBox("ArchiveCase_LabelPlate", box.transform, new Vector3(0f, -0.08f, 0.52f), new Vector3(0.46f, 0.26f, 0.04f), beigeMat, keepCollider: false);
            CreateBox("ArchiveCase_HandleTop", box.transform, new Vector3(0f, 0.54f, 0f), new Vector3(0.42f, 0.08f, 0.14f), aluminumMat, keepCollider: false);
        }

        private static void BuildSealedCustodyCase(Transform parent, Vector3 pos, Quaternion rot,
            Material woodMat, Material gunmetalMat, Material steelMat, Material aluminumMat)
        {
            GameObject r = new GameObject("Artifact_SealedCustodyCase");
            r.transform.SetParent(parent, false);
            r.transform.position = pos;
            r.transform.rotation = rot;

            // Low steel transit skid pad + reinforced archival mahogany custody case with clamp bars & metal seal tag
            CreateBox("CustodyCase_SkidPad", r.transform, new Vector3(0f, 0.014f, 0f), new Vector3(0.40f, 0.028f, 0.30f), gunmetalMat, keepCollider: false);
            GameObject chest = CreateBox("CustodyCase_Body", r.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.34f, 0.36f, 0.24f), woodMat, keepCollider: false);
            BoxCollider col = chest.AddComponent<BoxCollider>();
            col.isTrigger = true;
            AttachDesc(chest, ProgressionIds.ArtifactSealedCustodyCase,
                "Estuche de Custodia Sellado",
                "Sealed Custody Case",
                "Estuche de madera oscura reforzado con barras de sujeción de acero y precinto metálico de custodia municipal. Al acercarse se percibe un zumbido sordo amortiguado en su interior.",
                "Dark wood custody chest clamped shut with industrial steel retention bars and a metal transit seal. Up close, a faint muffled resonance vibrates against the casing.",
                new Color(0.92f, 0.64f, 0.28f));

            CreateBox("CustodyCase_ClampBarL", chest.transform, new Vector3(-0.34f, 0f, 0f), new Vector3(0.11f, 1.05f, 1.06f), steelMat, keepCollider: false);
            CreateBox("CustodyCase_ClampBarR", chest.transform, new Vector3(0.34f, 0f, 0f), new Vector3(0.11f, 1.05f, 1.06f), steelMat, keepCollider: false);
            CreateBox("CustodyCase_LockBridge", chest.transform, new Vector3(0f, 0.04f, 0.52f), new Vector3(0.84f, 0.14f, 0.08f), gunmetalMat, keepCollider: false);
            CreateBox("CustodyCase_TransitTag", chest.transform, new Vector3(0f, 0.04f, 0.58f), new Vector3(0.24f, 0.16f, 0.05f), aluminumMat, keepCollider: false);
        }

        private static void BuildAnomalousGeometryAtlas(Transform parent, Vector3 pos, Quaternion rot,
            Material steelMat, Material leatherMat, Material brassMat, Material aluminumMat, Material accentMat)
        {
            GameObject r = new GameObject("Artifact_AnomalousGeometryAtlas");
            r.transform.SetParent(parent, false);
            r.transform.position = pos;
            r.transform.rotation = rot;

            CreateBox("Atlas_DraftingStand", r.transform, new Vector3(0f, 0.07f, 0f), new Vector3(0.30f, 0.14f, 0.22f), steelMat, keepCollider: false);
            GameObject folio = CreateBox("Atlas_TechnicalFolio", r.transform, new Vector3(0f, 0.20f, 0.02f), new Vector3(0.30f, 0.34f, 0.055f), leatherMat, keepCollider: false);
            folio.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            BoxCollider col = folio.AddComponent<BoxCollider>();
            col.isTrigger = true;
            AttachDesc(folio, ProgressionIds.ArtifactAnomalousGeometryAtlas,
                "Atlas de Geometría Anómala",
                "Atlas of Anomalous Geometry",
                "Folio técnico de gran formato colocado sobre un atril de acero junto a la bóveda Nivel Ω. Contiene levantamientos topográficos de pasillos cerrados en bucle y ángulos imposibles.",
                "Oversized technical archival folio resting on a steel drafting stand beside the Level-Ω vault. Its bound plates chart closed-loop corridors and non-Euclidean interior angles.",
                new Color(0.95f, 0.68f, 0.24f));

            CreateBox("Atlas_SpineRail", folio.transform, new Vector3(-0.46f, 0f, 0f), new Vector3(0.10f, 1.02f, 1.15f), aluminumMat, keepCollider: false);
            CreateBox("Atlas_CornerTL", folio.transform, new Vector3(-0.42f, 0.44f, 0.52f), new Vector3(0.14f, 0.12f, 0.14f), brassMat, keepCollider: false);
            CreateBox("Atlas_CornerTR", folio.transform, new Vector3(0.42f, 0.44f, 0.52f), new Vector3(0.14f, 0.12f, 0.14f), brassMat, keepCollider: false);
            CreateBox("Atlas_CornerBL", folio.transform, new Vector3(-0.42f, -0.44f, 0.52f), new Vector3(0.14f, 0.12f, 0.14f), brassMat, keepCollider: false);
            CreateBox("Atlas_CornerBR", folio.transform, new Vector3(0.42f, -0.44f, 0.52f), new Vector3(0.14f, 0.12f, 0.14f), brassMat, keepCollider: false);
            CreateBox("Atlas_DiagramPlate", folio.transform, new Vector3(0.04f, 0.04f, 0.54f), new Vector3(0.56f, 0.44f, 0.08f), steelMat, keepCollider: false);
            CreateBox("Atlas_GridAxisH", folio.transform, new Vector3(0.04f, 0.04f, 0.60f), new Vector3(0.46f, 0.04f, 0.06f), accentMat, keepCollider: false);
            CreateBox("Atlas_GridAxisV", folio.transform, new Vector3(0.04f, 0.04f, 0.60f), new Vector3(0.04f, 0.36f, 0.06f), accentMat, keepCollider: false);
        }

        private static void BuildFracturedInsulator(Transform parent, Vector3 pos, Quaternion rot,
            Material porcelainMat, Material obsidianMat, Material brassMat, Material steelMat)
        {
            GameObject r = new GameObject("Artifact_FracturedInsulator");
            r.transform.SetParent(parent, false);
            r.transform.position = pos;
            r.transform.rotation = rot;

            // High-voltage ribbed ceramic electrical insulator with dark fracture seam and brass top cap
            CreateBox("Insulator_BaseCollar", r.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.18f, 0.04f, 0.18f), steelMat, keepCollider: false);

            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            core.name = "Insulator_CoreColumn";
            core.transform.SetParent(r.transform, false);
            core.transform.localPosition = new Vector3(0f, 0.19f, 0f);
            core.transform.localScale = new Vector3(0.10f, 0.16f, 0.10f);
            SetMat(core, porcelainMat);
            UnityEngine.Object.DestroyImmediate(core.GetComponent<Collider>());

            BoxCollider col = core.AddComponent<BoxCollider>();
            col.size = new Vector3(2.2f, 2.2f, 2.2f);
            col.isTrigger = true;
            AttachDesc(core, ProgressionIds.ArtifactFracturedInsulator,
                "Aislador Cerámico Fracturado",
                "Fractured Ceramic Insulator",
                "Aislador de porcelana de alta tensión con tres campanas acanaladas y una fractura vítrea en el núcleo. Conserva restos de hollín eléctrico pese a hallarse lejos de cualquier subestación.",
                "Ribbed high-voltage porcelain insulator split by a glassy fracture seam across its core. It retains traces of arc scorch despite sitting far from any utility line or substation.",
                new Color(0.92f, 0.88f, 0.78f));

            float[] shedYs = new float[] { 0.09f, 0.185f, 0.28f };
            float[] shedRadii = new float[] { 0.20f, 0.18f, 0.155f };
            for (int i = 0; i < shedYs.Length; i++)
            {
                GameObject shed = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shed.name = $"Insulator_Shed_{i}";
                shed.transform.SetParent(r.transform, false);
                shed.transform.localPosition = new Vector3(0f, shedYs[i], 0f);
                shed.transform.localScale = new Vector3(shedRadii[i], 0.022f, shedRadii[i]);
                SetMat(shed, porcelainMat);
                UnityEngine.Object.DestroyImmediate(shed.GetComponent<Collider>());
            }

            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "Insulator_BrassCap";
            cap.transform.SetParent(r.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.365f, 0f);
            cap.transform.localScale = new Vector3(0.075f, 0.032f, 0.075f);
            SetMat(cap, brassMat);
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());

            GameObject fracture = CreateBox("Insulator_FractureSeam", r.transform, new Vector3(0.015f, 0.19f, 0.088f), new Vector3(0.020f, 0.19f, 0.024f), obsidianMat, keepCollider: false);
            fracture.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
        }

        private static void BuildFoldedTopologyCore(Transform parent, Vector3 pos, Quaternion rot,
            Material gunmetalMat, Material ceramicMat, Material aluminumMat, Material brassMat)
        {
            GameObject r = new GameObject("Artifact_FoldedTopologyCore");
            r.transform.SetParent(parent, false);
            r.transform.position = pos;
            r.transform.rotation = rot;

            // Low gunmetal steel calibration cradle + three offset asymmetric ceramic/aluminum stepped plates
            CreateBox("TopologyCore_SteelCradle", r.transform, new Vector3(0f, 0.025f, 0f), new Vector3(0.24f, 0.05f, 0.18f), gunmetalMat, keepCollider: false);
            GameObject plateLow = CreateBox("TopologyCore_LowerPlate", r.transform, new Vector3(0f, 0.085f, 0f), new Vector3(0.18f, 0.042f, 0.14f), aluminumMat, keepCollider: false);
            plateLow.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            BoxCollider col = plateLow.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.8f, 0f);
            col.size = new Vector3(1.5f, 5.2f, 1.7f);
            col.isTrigger = true;
            AttachDesc(plateLow, ProgressionIds.ArtifactFoldedTopologyCore,
                "Núcleo de Topología Plegada",
                "Folded Topology Core",
                "Ensamble mecánico asimétrico de placas cerámicas y aluminio montado sobre una cuna de acero. Sus secciones escalonadas se desfasan entre sí como un modelo a escala de un espacio plegado.",
                "Asymmetric mechanical assembly of stepped ceramic and aluminum plates seated in a steel cradle. Its offset tiers shift out of phase like a scale model of folded architectural space.",
                new Color(0.74f, 0.86f, 0.96f));

            GameObject plateMid = CreateBox("TopologyCore_MidCeramicTier", r.transform, new Vector3(0.018f, 0.142f, -0.012f), new Vector3(0.15f, 0.052f, 0.12f), ceramicMat, keepCollider: false);
            plateMid.transform.localRotation = Quaternion.Euler(8f, -24f, 6f);
            GameObject plateTop = CreateBox("TopologyCore_UpperAluminumTier", r.transform, new Vector3(-0.014f, 0.205f, 0.010f), new Vector3(0.12f, 0.038f, 0.10f), aluminumMat, keepCollider: false);
            plateTop.transform.localRotation = Quaternion.Euler(-10f, 34f, -8f);
            CreateBox("TopologyCore_BrassAxle", r.transform, new Vector3(0f, 0.145f, 0f), new Vector3(0.024f, 0.22f, 0.024f), brassMat, keepCollider: false);
        }

        private static void BuildCoordinatePlottingPlate(Transform parent, Vector3 pos, Quaternion rot,
            Material slateMat, Material brassMat, Material aluminumMat)
        {
            GameObject plate = CreateBox("Artifact_CoordinatePlottingPlate", parent, pos, new Vector3(0.48f, 0.026f, 0.34f), slateMat, keepCollider: false);
            plate.transform.rotation = rot;
            BoxCollider col = plate.AddComponent<BoxCollider>();
            col.size = new Vector3(1.2f, 4.5f, 1.2f);
            col.isTrigger = true;
            AttachDesc(plate, ProgressionIds.ArtifactCoordinatePlottingPlate,
                "Lámina de Trazado de Coordenadas",
                "Coordinate Plotting Plate",
                "Placa cartográfica de pizarra y latón con retícula ortogonal y regla deslizable. Sus coordenadas trazan intersecciones bajo la Avenida Benito Juárez que no figuran en los planos catastrales.",
                "Slate-and-brass cartographic plotting plate fitted with an orthogonal grid and sliding vernier rule. Its etched intersections map chambers beneath Avenida Benito Juárez absent from civic surveys.",
                new Color(0.86f, 0.72f, 0.46f));

            // Orthogonal brass border frame, straight survey grid lines & sliding vernier arm (no arcs, no planchette)
            CreateBox("PlotPlate_RailNorth", plate.transform, new Vector3(0f, 0.56f, 0.45f), new Vector3(0.96f, 0.18f, 0.06f), brassMat, keepCollider: false);
            CreateBox("PlotPlate_RailSouth", plate.transform, new Vector3(0f, 0.56f, -0.45f), new Vector3(0.96f, 0.18f, 0.06f), brassMat, keepCollider: false);
            CreateBox("PlotPlate_GridX1", plate.transform, new Vector3(0f, 0.54f, 0.15f), new Vector3(0.86f, 0.08f, 0.025f), aluminumMat, keepCollider: false);
            CreateBox("PlotPlate_GridX2", plate.transform, new Vector3(0f, 0.54f, -0.15f), new Vector3(0.86f, 0.08f, 0.025f), aluminumMat, keepCollider: false);
            CreateBox("PlotPlate_GridZ1", plate.transform, new Vector3(-0.22f, 0.54f, 0f), new Vector3(0.025f, 0.08f, 0.80f), aluminumMat, keepCollider: false);
            CreateBox("PlotPlate_GridZ2", plate.transform, new Vector3(0.22f, 0.54f, 0f), new Vector3(0.025f, 0.08f, 0.80f), aluminumMat, keepCollider: false);
            CreateBox("PlotPlate_VernierRule", plate.transform, new Vector3(0.10f, 0.72f, 0f), new Vector3(0.08f, 0.24f, 0.96f), brassMat, keepCollider: false);
        }

        private static void BuildPaquimeMask(Transform parent, Vector3 pos, Quaternion rot, Material obsidianMat, Material turquoiseMat, Material brassMat)
        {
            GameObject mask = CreateBox("Artifact_PaquimeObsidianMask", parent, pos, new Vector3(0.07f, 0.22f, 0.17f), obsidianMat, keepCollider: false);
            mask.transform.rotation = rot;
            BoxCollider col = mask.AddComponent<BoxCollider>();
            col.size = new Vector3(2.2f, 1.4f, 1.4f);
            col.isTrigger = true;
            AttachDesc(mask, "artifact:mascara-paquime",
                "Máscara Ceremonial de Obsidiana y Turquesa (EXP-12 • Paquimé)",
                "Ceremonial Obsidian & Turquoise Mask (EXP-12 • Paquimé)",
                "Máscara prehispánica tallada en obsidiana con grecas de Paquimé y ojos de turquesa que brillan hacia el Portal Dimensional.",
                "Pre-Hispanic obsidian mask with Paquimé step-frets and turquoise eyes glowing toward the Dimensional Portal.",
                new Color(0.20f, 0.94f, 0.80f));
            CreateBox("Paquime_EyeL", mask.transform, new Vector3(-0.54f, 0.16f, -0.24f), new Vector3(0.16f, 0.14f, 0.22f), turquoiseMat, keepCollider: false);
            CreateBox("Paquime_EyeR", mask.transform, new Vector3(-0.54f, 0.16f, 0.24f), new Vector3(0.16f, 0.14f, 0.22f), turquoiseMat, keepCollider: false);
            CreateBox("Paquime_Crown", mask.transform, new Vector3(-0.52f, 0.38f, 0f), new Vector3(0.12f, 0.12f, 0.72f), brassMat, keepCollider: false);
        }

        private static void BuildAnomalousCompass(Transform parent, Vector3 pos, Quaternion rot, Material brassMat, Material glowMat)
        {
            GameObject comp = CreateBox("Artifact_AnomalousCompass", parent, pos, new Vector3(0.11f, 0.04f, 0.11f), brassMat, keepCollider: false);
            comp.transform.rotation = rot;
            BoxCollider col = comp.AddComponent<BoxCollider>();
            col.size = new Vector3(2.2f, 4.0f, 2.2f);
            col.isTrigger = true;
            AttachDesc(comp, "artifact:brujula-astral",
                "Brújula Astral Anómala (EXP-13 — Apunta hacia el Portal)",
                "Anomalous Astral Compass (EXP-13 — Points to the Portal)",
                "Ignora el norte magnético y su aguja cian apunta invariablemente hacia el Suroeste, directo a la Cámara del Umbral Dimensional en el rincón más alejado del laberinto.",
                "Ignores magnetic north; its glowing cyan needle points unerringly Southwest toward the Dimensional Threshold Chamber in the farthest corner of the maze.",
                new Color(0.38f, 0.92f, 1.0f));
            CreateBox("Compass_Needle", comp.transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.18f, 0.18f, 0.80f), glowMat, keepCollider: false);
        }

        // =====================================================================
        // PROCEDURAL LEVEL 0 & REALITY-BRIDGE SCREEN TEXTURES
        // =====================================================================
        // "El Umbral Fronterizo" front-page artwork (1024x768 PNG, real type + QR).
        // The GitHub snapshot push only carries UTF-8 files, so the artwork travels as
        // base64 inside this file instead of as a binary PNG; the builder writes it
        // out on every run. To change the front page, regenerate the PNG with
        // ~/workspace/make_frontpage.py and replace the blob below.
        private static string EnsureUmbralFrontPageTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, Convert.FromBase64String(UmbralFrontPagePngBase64));
            return assetPath;
        }

        // Reception pilot (A3): decodes the embedded PIL graffiti texture.
        // Same base64-in-builder pattern as the Umbral front page (snapshot pushes are UTF-8-only).
        private static string EnsureReceptionGraffitiTexture(string pngPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", pngPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, Convert.FromBase64String(ReceptionGraffitiPngBase64));
            return pngPath;
        }

        // Reception pilot (A2): procedural yellowish feather + excrement mass decal texture.
        // Warm yellow-grey patchwork with a feather-soft edge fading to transparent.
        private static string EnsurePilotFeatherMassDecalTexture(string pngPath)
        {
            int w = 512, h = 512;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false);
            int cx = w / 2, cy = h / 2;
            float rx = 0.42f * w, ry = 0.38f * h;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (x - cx) / rx;
                    float v = (y - cy) / ry;
                    float nu = (float)x / w;
                    float nv = (float)y / h;
                    float warp = 0.32f * PeriodicFbm(nu * 2f, nv * 2f, 4, 4, 4, 8871);
                    float r = Mathf.Sqrt(u * u + v * v) + warp * 0.5f;
                    float patch = PeriodicFbm(nu * 3f, nv * 3f, 6, 6, 3, 8873);
                    float tone = 0.30f + 0.45f * patch;
                    Color baseCol = new Color(0.72f, 0.64f, 0.36f);
                    Color darkCol = new Color(0.46f, 0.40f, 0.24f);
                    Color c = Color.Lerp(baseCol, darkCol, tone);
                    // sparse pale feather specks
                    float speck = PeriodicFbm(nu * 5f + 0.13f, nv * 5f - 0.07f, 8, 8, 2, 8877);
                    if (speck > 0.64f)
                    {
                        c = Color.Lerp(c, new Color(0.82f, 0.79f, 0.66f), 0.55f);
                    }
                    // sparse dark droppings
                    float drop = PeriodicFbm(nu * 6f - 0.11f, nv * 6f + 0.05f, 10, 10, 2, 8879);
                    if (drop > 0.72f)
                    {
                        c = Color.Lerp(c, new Color(0.18f, 0.17f, 0.14f), 0.7f);
                    }
                    float alpha = Mathf.Clamp01((1f - r) / 0.18f) * 0.85f;
                    tex.SetPixel(x, y, new Color(c.r, c.g, c.b, alpha));
                }
            }
            tex.Apply();
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", pngPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return pngPath;
        }

        // Reception graffiti artwork (PIL-generated, embedded as base64; see ~/workspace/make_graffiti.py).
        // Fictional prayer text — never the real hotel graffiti's wording.
        private const string ReceptionGraffitiPngBase64 =
            "iVBORw0KGgoAAAANSUhEUgAABAAAAAGACAYAAAAzlRD8AAEAAElEQVR4nOydd7wcV3n3f885Z8ru3q5iSZYsWbZlW+69YWwwvfdA" +
            "ggOIEHoSEkhCAm8SSnhTCOElEELAQAg19GIIxmDAxhX33mXJsupt26acc573j9mVr+Ur6d6ZuU06389Hn7v3anf2zOzOzHl+53l+" +
            "D+BwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgc" +
            "DofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+Fw" +
            "OBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD" +
            "4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwO" +
            "h8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4" +
            "HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8Ph" +
            "cDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDgcDofD4XA4HA6Hw+FwOBwOh8PhcDjmFTTXA3A4ulyy" +
            "ctl53ccbNm+9ai7H4nA4HA6Hw+FwOBwHGmKuB+BwAE8M/if73eFwOBwOh8PhcDgcxXACgGPO2Vuw70QAh8PhcDgcDofD4SgPJwA4" +
            "HA6Hw+FwOBwOh8NxEOAEAIfD4XA4HA6Hw+FwOA4CnADgmHP2ZvjnjAAdDofD4XA4HA6HozycAOCYF+wZ7Lvg3+FwOBwOh8PhcDjK" +
            "xbUBLMglK5ed0X28YfPW6+dyLA6Hw+FwOBwOh8PhcOwNlwFQgInB/2S/OxwOh8PhcDgcDofDMV9wAkBO9hbsOxHA4XA4HA6Hw+Fw" +
            "OBzzEScAOBwOh8PhcDgcDofDcRDgBACHw+FwOBwOh8PhcDgOApwAkJO9Gf45I0CHw+FwOBwOh8PhcMxHnABQgD2DfRf8OxwOh8Nx" +
            "YHLJymVvn+sxOBwOh8NRFNcG0OEogE/ASWG46vgweMZiIU9QApXI8s6tWt94b5Jcd0s7eVSDAWQnG09hm31CiKMDb4UAyYQ51mBj" +
            "GMaA7U5tGruM1TO6Uw6Hw+F4AhOD/w2bt35yLsficDgcDkcRnADgcOTk1DBY8eK+nk8MKHGCsWgrQkiABADNqLfB28e0ufv2OPn6" +
            "5Y3W1RHzVOJ/HBf4i9+9ZGhHnxBIOi8hAjwQvjlWf9lXx+rfmcHdcjgcDsckXLJy2dtd8O9wOByOhY4TAByOHDyrp3ray/p6fpIy" +
            "15mQ7vn/DJBg8qXgSmKxfVOqf/CLRusTN0bxY8C+swFOCoND3rqo//bUosnEMQAQU2CJk++PN19xeaN168ztmcPhcDgcDofD4ThQ" +
            "cR4ADsc0ubBWWf+yvp6fpYwmE1Jmtns+hwC2sO3U8rAE9R7le29+zUDvt1/W1/MMn/ZdCrBYykN6SCzuBv8AQARlLBotaxszslMO" +
            "h8PhcDgcDofjgMcJAA7HNDjK9/ovqFX/DwFg4piZLRFNeh4RkSAiYWHbMez2HiHWPb2n+oU3DQ68Z7WnqpO9plcIcXzovSQG24nC" +
            "giSoyPLOluXmDO2aw+FwOBwOh8PhOMBxAoDDMQ1OrgTnrfW934lht+8r+J9I9hxCwnY7MexJof9/Ngz0f+GiWvWkfiF2v14CeHZP" +
            "7TlHB8HbWsZu7G6bGVYwauPW3D1szPgM7p7D4XA4HA6Hw+E4gFFzPQCHY6FwuO/V1gX+S2Jrx5nJEqEToGcr9R6J/ooQyyUBhoE2" +
            "m+0p8zC4IwIQQbNtGlB7ha9e+BJVO/240LvkkdRc1ba2vsZX56wPg3cSMRnmtgB1zk9GKGTPY9rcsDXV7bk7Ag6Hw+FwOBwOh2Mh" +
            "4wQAh2OKrFJq5VIpL0wZY93gH8iC+yqJw25sx3/7v43mJ5vWJkcF/pqn1Sp/c4Tv/27L2m0x212ErCSAGbbF5mEBUTkxDP/69AqF" +
            "goCEGU1jH4qZdwrKgn9mWAHyEuZkY5Le8CS3QYfD4XA4HA6Hw+GYIk4AcDimyCGeOrJPyqPqVt/bbaDBzLZfqmOubrbf8c3xxn/s" +
            "MkYDwHbdvvfWdnzxWdXwoy/orX11QKr141bfywzbLQlgcNxifqQ10RGQgMdX/gGAUZPqiDuj+J/vSpL7ZnN/HQ6Hw+FwOBwOx4GF" +
            "EwAcjinSJ2i5AduJ6f+SRG/dmIeua0ff6gb/AGABjFlrf9po3fhgkp7x8r6eD64Pgz96YjbAvj04LLP2BS1OjB29stX+1DZtXAKA" +
            "w+FwlESfEGK1rxZphkmZtWE2GrCa2WgGa7DVDDbMrMGsObu2OxwOh8OxkHECgMMxBRQBgaB+togmBu4h0aI74vRftmg9vLfX3p+k" +
            "4/8+PPaui3qq339WT+3LWTaAuY+ZzWQmgsxsGbChoKWCKfxJs/Wy37aih2Zq3xwOh+Ng5EV9tVe+tK/3axoMwwCDwcjatNpOsG/B" +
            "WluOmDiSEH33JfEnvzzSeO+jWsf72bzD4XA4HPMSJwA4HFMgJBIBxIAFP2EBSBKFO42+tWHsPlfnx6213x9vXP5Akp7wjJ7qu04M" +
            "g/cCQIvNdmPRZELKAAmGUoJqFRJLx42998pW+09/MN64zC39OxwOR3k8o6d60tnVyke3af1YynZscjEWFpmLq6wwLb8ljv/2G6P1" +
            "f95uXDaWw+FwOBYuTgBwOKaAT4IS8HjT8n0GHEtQ1SPUAiLEzM0UzPvbhgFwaxTveDRN/8/xYfBf6wP/uWs8/8UDkk6pCNFnGGjD" +
            "PjaizfX3pOn110fxf/+m1X5gFnbP4XA4DhqO8f3Bi2rVj4aCljSMub9rujqRbvAvQJ4PWnJNO/6Tb47VPz9urasCcDgcDseChuZ6" +
            "AA7HQoWQlQYwA3q/z34yA0LIQz01MCjlUI8QAwSIhLm93ejH7oySHabsATscDsdBCiFL7R8QQr55qP9fjgmDPxoz+s7Jg/8s00tA" +
            "VBTQ+8tme8N3643vR7x/odfhcDgcjvmOEwD2QAJYpKQ3IEW1SqISEAUeUdA9UDYzCNIJc5wwJymzThlag03CbBLLNmG2GoBhZoNs" +
            "0uFwOBwOh2Nu2TDYt+GcSuUTbdhHJ/Nh6Qb/CqJGRP6P681XXlpv/NoJsg6Hw+E4UDjoSwAEgKMDf2i15x15iJJH9whxSEXQkqqg" +
            "lVUSh4SCDgmIVvgk+hRBKQIAgmZGwpwYtuMxYyS1PNoEPzyq7T3Dxt43avXGYWMfG9Zm11ZtxurWap3lFDocDofD4ZhlnttbO+uU" +
            "MHhfCh7ba/BPgAfRbxjJd8bGn/XzZvvWuRrvfOaSlcsu6j7esHnr5XM5FofD4XBMj4M2A2Cd7/WfXg2ftVypU/qkOKpfiGNqJNaC" +
            "IJg5sYSEGcYAmpkTANYSLAGcrekTEUMBJAQgQBBE7AkmRYAvJrR5Y4bdZezVm9P0Z5u0vmZTmt77aKJ3bHNGQg6Hw+GYBpesXHZW" +
            "9/GGzVuvncuxLCSOD/zFFw/2fmdAyJPbbB/ZM/WfmS0RhCIaSCxt/9ro+AuvaUcPz9FwZ4RLVi57evfxhs1bf15gOxft+TcnAjgc" +
            "DsfC4aATAE6vBIeeW62+cYmkU/qUPM4j9DNTapkTJqTZJODJbsB5YYYlYjBIdv5gLFOkwVHCdtfDifnR/Uny6weS9IFHUt0u6333" +
            "ZIWSAYFIg41mZs2wGsyGM4UjTw27w+FwOGaPicF/FycC7J1u3f8iKdVbB/v+4zDfe0Wb7RYQgfB4O9fufd8nDNUN3/+lkfqLb43j" +
            "7XM38vKZGPx3ySMCTBb8T9ieEwEcDodjAXDQCACHearyot6eP17pq6fXiI4ESFjihAAuO+ifKgyQsWinsOOJ5Z0RsPOxVF9ze5Rc" +
            "dmM7eqTMoPxfli25cZmnTumWIVgwLCPSzC0DtA24qS2aKWzTgFrG2lYKNAyjrZnbGmgby20NRClsZCy1U3BkwLFhxBqcaEasmRMN" +
            "JIY50cypBlLNrDUj1WBtGFozm0yIgNHMRjOsAVvNsJkYwawZbDrCRJkeCt0JocPhcCwkJgv+uzgRYN+8eajvnSdXwr/WlhsWnE68" +
            "3+8O/kGLd1lz3ReGx3/nviQdn8vxls1kwX+X6YoATgBwOByOhc9B4QHw3J7aWedWg/f2S3ksATLruW4tmJCl7s9B8N+ZdCiBUEFU" +
            "qoRDichfIdWze6VYeVsUf0CX6DhcZ/uAp3UfE/bqZaQEagqixgAJkgKAQFbKoAQgiFgSkxKAIpAigsr+jwQhC64FPa4qZX+jvapM" +
            "DIDBYAC2U1hhHhcmIgu0NbhhLJoA8LDW3/3s8OgHmjb/cWEA51bDtT5RmDLHOjNw1DoTJrRBV5Rgq7PH1nSyJTSDJwgUTkhwOByO" +
            "ec6Lenueuj4M3mktkr0E/zIEHbJZ6x9+bnj8jY9qHc3leB0Oh8PhmGkOaAGAALxhsG/DsYH/Jl/QImQd28zuFf85zH/YQ3RgS4jB" +
            "NlYQNY+op+zgUgLVjofB/scGcEcoMFmIjtgCnYi3OzLuRvAzjhSoSqZKQDxQhiTymv7eny1R6nCLyVNgJgoTXXHCAjDMiWWODNDW" +
            "zA3NaDJghrW+6Z93jf7BTLeI6hFEi6SsWIA1dzImwNbsIUwcKEaTQ1LIfinDHiGqNaJaRYiaIKjuZ8YANHMSM7cTy0nKnETMSYs5" +
            "iSzrhK1t26wjh8PhOHjoZnqdEgbLz6+F/+iD+hLYkT2DfwHyAtCSB5L0i58bGf/Tnca4y8V+2LB56+XOA8DhcDgWNgesACAAvG3R" +
            "wHuP8LxXSYEqJqT6z8WK//4gQIAIljlJGQ1TcjDpgWq0gBets/aL1C6jFVPd2nus0brQ8SBAEkIAODRQLzi5Eqy+rhU9PJPB94lB" +
            "uPaNQ313h4KUxePChAVrbTkyxC1jqa1hmxqoG4uWAbc00EqtbRlQ2yP0fWznyMV1y/NKJ/AIWBcEi1Z76qhlSq7vEWJ5KLDYB/UH" +
            "JAcDwYsrJJZLgV6PRY8SVO0qATrzsYgMc6NledOoNXeNWb5n1JgHt6T6jkcS/dCoNc2WZROxtemCPQscBzMbNm+91nkATA0GcKzv" +
            "D20Y7LtqiacOT5nBLA7pirqZvEswzNFtUfKRz42Mfqgxz66JZbJh89afl+UB0Hnd5a4LgMPhcCxcDkgBoLPy/wdH+Oq1krJ9nKs6" +
            "/+liCdYwx2X3HFaZCLKAYW3AsS1BGFGEalliCDNbzVR/dm/t//62Hb+6QHXCftHgdNiY3wZMg5MPBgAxJEhJYBASg51uFQJCCAFS" +
            "VSlWAbh4xgY5DSpEdHolPGp96D13sVLHVYiWVQQtq5BYKYAABGvBlpg468YBbSw3DWzd2m5Hjs4ud8pVQkHLVgi1ehXoJULAV9mx" +
            "wA5tbn04Sb9zR5J897YovnPM2DTpNvx2OBYIe4oALvjfOwZsvldvvlQBviRSiuBLkK+IAkXwA0JvbNH81njjm/HMJm/NC/YUAYp0" +
            "Aei83gX9DofDsUA54AQAAvCMnuqpJ1WCP8c8X/WfFGaTZvXvpSKBWsmbnFUyYQSlCCMCorRjQUSCAbNYiDNPDYM1185g26gssCd/" +
            "mi/bXc5hwGnMZqfmuc0EOdL3es+rVl5ypK9e5gtaXCGxVIIqFrAAaw2uA6iz7Yp2neFOqNeYWLoxsVxFAzGAOpClR3S6cAhFov+Y" +
            "ivfW4yvBX7yyr0ffl6SfvqYVfeaGdnT/TJduTIUhKaRlYKLXhMECTtlxzBgu6N8/BODeJB27N0lvmeuxzCeKBv0Oh8PhODA44ASA" +
            "Q5UKX9BX/Rrm0N2/CBawBijVhEgCkBA1BsdlbndWKVEY8YhrZTbAYGYLovRZvdUPX9eOfm+mgjZFUILgFdmGsdQu01xyOhzle30v" +
            "6K29Z4WnniFBVSVQ6QyEDbi95/laxrlLBAEQmDhOGXHCZpiIxGrPe+URA97Fz+ur3frrRuv9VzTb17XnUAj48CGLHw2FOMQw7zbA" +
            "TMENa9HUsK0U1DTWNlOgZYBWpyNHOwW3DSNK2bYNKDJsI80Ua+ZuZ47IZJ05Us2cdLpxpJo5TRlJypykzDpmTpPsn+n8symD007X" +
            "EIdjIeGEM4fD4XA49s4BJQAERPTCvp63KhahIW4vtOAfAMCkDZcbqEsieIJrCWPBCgAdYaRddDsSgIKoGXDhbXXpfs8WSXnimZVw" +
            "9bXtaGNZ256IIlJECFBgftvxB5g1JIClngxe3tf7riN9dTEACKLudYeRiScCKCfg3x/d92DiOGFu9wha/dy+2n+dX6s8eGmj9cdX" +
            "Ntv3zvQYJiMQ4u/q1vzJE8aKjgEmRNUHljyhM4fKOnOAWIoJnTmQiURP6MxB1O3I8Xhnjm4ttGGGASO2vK1p7CMtto+OWr5rlzF3" +
            "7dTmgc2pfuBRne5qGTaJy0pwOBwOh8PhWPAcMAIAAVjlqZ5Tw+BDbZjNWepvvoCCAQtmEJGQoJoH9BJR2HEgF53naMuwYGgDTkCs" +
            "LVPKDG3Bmgm7W9hPMxPBai43A0ABJJjChTx150wYSYpuRxFBCq4YLi4mdNldZgJWF/VW/s+17eiNZW27iwAgAU8w+Uz5BaKUqTlb" +
            "34IqEZ1TC094cV/P/3AWhz7pfJhLkY6IRHcsNUFrXtLb85UzK+FPvzE6/oHN2sxaK7BLVi57KwD0CPmvjT1EgN1jLbEzBwOWGALE" +
            "2O0RAVIVKVbUIA5bClwo4fsgKEnwjaXWZp1+7+44+eodcXL13VG801mlOxwOh8PhcCxMDhgBICSi86qVlxqyLbZks9Tf6ZF5ghEE" +
            "4IVSrvJB/ogxtz+i9XebljdGzGOJ5ToYgghCEAsPoscn6vGIenyBwYCoPyAaVIR+H6JHClRBJDHF6JsBNszptA/APlBEJAWFsAtX" +
            "AKCShBEFkGRRBexwGeMCOkEsZz8XSXnCWZWwdC8AAqCIfEnwO3XuubCwzRKHtVcOUdL7vYG+v1vne29OwDvBbDrh5rzy45goRPiE" +
            "3lWefPFbFw2c+L+N1p/9qtm+ZzbG8Aebt/77Z1cue+vegv+yyTqOdB7tFhbYGEz02GCwzfwTAMJiKc4+v1Z56lOrFTvG5o7rW/E/" +
            "/arR/tUu69qmzVcO97yawcR2ocydx9zpnMFlm806HA6Hw+GY/xwwAkBNCHlqJXhvalHPG/wTkfAIA4pFz23t6IN3x+ml27XZstOY" +
            "sXFj4oZlu6962JCI+oXwlnqyf5lShy6X6rjDfHlRnxRHCIiaJK5IIrW3jAAGiAFbJMCbDEUgCVrQnzVndeKFj4siIiEQll3YzGBL" +
            "IOGB+p/eU33Pte3o7WVuXwCQBAVimTeRgwHSjFaZ49oTAeAI3+97w1DfNweFODFmu32+Bf2T0T0nJZHqkbTuuT21f1/lqU9/ebT+" +
            "jZl+b0WEmM3fAhid6feaDl3/BABgQmrZxkQkekisvaAWfuLsamX4t+3oH3843vhhax4YKTqeyIeWLWoAWatQ7rQMNWBrLSINjiyj" +
            "aYjbqUXdwDY1o5Vy1jrUMNopbNMyxT9rtP715ijeOrd743A4HA6HoywWdFDYhQCs8tWSASmPGTX6bsL0go3dk3+myog1N/5wvP72" +
            "u6Jk44i101ogiZg5MibZZsyO25DsAHAzgC/3CSGODLxl64PgKet8/zVLPXqKZoqZObHEMZjQFS0YgEHxVPeJqE498EJltzDCKJwZ" +
            "IQlCTvP7MRW66eQgkkNSnHx2NTz8mlb0UHnbByTIF0wqbymHYIh0BgUAAeDkMFzxhsHeK4nIT9iOzPfAv8tub4DOtaAqaeVpYfiX" +
            "lSEx9LnhsU/PZHSbZaVQNQWPzuDbFGb3MQKsIFIVwtKzK+EHjgm8V/+k3nrvde3okbkY1yUrl52xYfPW6+fivecrEsCwthv3WS7U" +
            "uSl4Ar0eRC8DJBgCgCCQIIJiAH1SfB7AghIAXtnf8zzNiDVzYp5ogJloZm2yx1ozjGbWGmw0wxhmowGrOcucqFurD4YWgQ7HgcAl" +
            "K5c9pft4w+atV87lWByO+c4BIQCERHSk752smXXegCML/vXNnx0Zf83DiS41TXrcWntjO95yYzv+hgC+cainKqdWwrNPCvw3rAn8" +
            "i7W14zFjBMQxEVtTQqA7EUUQC1oBQHnCiJrRiJRAAIdEh5xfC995TSv60xK3TIrgiWLnrDDgGRMATgqDZX+4qO8WbdE0bOsLJfif" +
            "yERfACnQc1zgvfMPh/rV54fH/q1UVW4CC61Eh4Ddx0gJVBcLefpL+nv+c4Wn/uG7441ZbTN2ycplZ3R/OhHgcfIYv070meh0Co21" +
            "RTOxC6t7jALw4r6eHxme3AATmLwHTGafke25BWAY+OLI2HFXNNt3FhkPAfj9gb7XpuBWR5ToduhIDHM6oTNHohlag7VhaJ2JEZlA" +
            "wWw1YEwmTLBG5yczm05Jh+vW4TiYmRj8d393IoDDsXcOCAGgIkis9NQ5mrkx3dcysxUQlbq19/+k0X532cH/nlgAm1Ld3pI2fnEZ" +
            "0RXLPPW29y1d9NLuB9E05u8suNS6WknFMwCy40RBn5SHB4Kw56LI495jvPsxdzzJLHZPrDQztOmUoIJYM5OxgAbDdvbbWoKlCcvc" +
            "mZN5OcKIAgTNkBhC1AmMQHKx9M44r1o54qpW+4FStg1AgDxC/gwAAokyzQ8ncnzgL94w2Pcbw4gN7MLswNFhogggiLzjQv+dvz/Y" +
            "n352ZOw/ZuL9FIHEAivRyY4RLJCZpdYEHX5eNfigAoJvjjd+PFvj2LB56/Uu+H8yZRm/GuJEl3w/mmkkETWs3ZkwF/J5SS3qbcuF" +
            "5wMeAc/orX5JM4M6EsSTu3NMTZhgALYT7FtmbZhbBmjr7GczBTeNRSO2PJKAR2LmkcjycJ3tlqax2+uWh0et2T5izOiosa2d2qRO" +
            "OHAsdPYM/if+3YkADsfkLKhJ594IiNQiKU+2hHi6852s7pcr21NzzWy2ADMAWsz8vqWLXjrx7zUp/0aCCvV635OsBKBY1CsgKuPW" +
            "3P7t8cYLN6X6kaqgUIKUIlKKoBTIUwSliHwJ+IrIU0S+IvgKFEhCqIgCBQSKKFREoQKHAqLiCa5KiIoHVKWgigKqClSTRD0ecc0j" +
            "0U+AEFlma7FjQSRmNDIlAgOmClp1VjV841Wt9l+VslkAkuARQeSd0xNBaS6v/WGX1Z6qvmGw74ceUX+35r+M7XZKKiAYnke0yBc0" +
            "IEHoqlldkcmCYRhRytzq1jVPs/PGk9hd0pFNzb0TQu9PXtHf8+g3xxo/LGPfJqIww9/JGaLrEdA91oEQS86oBn81bu22nzZaN87W" +
            "OFzw/2QyrxOqFskqYYAsc2oYC8orUBEgmapAMQHAglOD4j6JEkRtY8cj8MyVUWTtifwA5ENisCLpsM6fO9dJTpkp0eAoBY9Glodj" +
            "yzsbzJtGjXlkuzb3bU71w1tSPTZm92l1NKMoABsG+98eM49pcNzNmDDIyjk0c6qB7GfWgSnLoHhyGYfRzKZrgKmZ2TgDTIfD4djN" +
            "ASEAhEKofiFPtBbJdONcBshYam/T5qaZGd30+UWjdUWZ21MEWXTRWxBUzDxyX5I+sDnVEYB6GWObChJZSiuX0MZQUXExZF/sTo8G" +
            "7HIlLnhKtXLUla32fSVsFxJQjOkbXHYRgNIoNwNgUAr5kt7e9wwpddaY0XcKKr6SvTu9nERvjxCHama7MU2/8lhqrhq3dkvb2lEG" +
            "LAEiENRTEWKwV4gVfUKsHZLi5F4S65goTcDjYDZ5hYCuCMBERjB5Z1cqfztm7KOXNVqlXivkAi/RmZgxUSVx6Hm1yl/eE6ev35im" +
            "M2o46dg7ikCqoNcJAbBMpQTBs4lCcaPXzHeGE8MonP2gMhfU8ElpczNA1v6YBWU9PgF0sgqIPAkECtRfhTh0QEEJgieZqkLAbxm7" +
            "aaex1+005oZNib7+wSS946E03dW0s1uX5BPRBT2Vf4uYNWVfYwhMP2Mi+8mTGmAa4paxaGvYZsrUTJnHE4tdEeyumHm4Yeyj45a3" +
            "NKzZPmzs1l3G7BrWprnDmFJLMx0Oh2MuOSAEAB/khYKWR9Y+Ot3XCoZKmYd3GbNxJsaWh9Fpmg/uD0VUWAAgQIDBqoRV+OmSFaWW" +
            "Mw+Rs/CdJyLBQFojefjpYfC7V7baf1d8m4AgeKJQBgBLbcvLAFAAnlqrnH9mLfjbHbp48J8t5jMEKOgR4vARbW/9RbP5pvvj+KZd" +
            "xo6NGhs37OQz0pCIligZrvW8NUf53vkrfe/CRVKcKUhUNds68LiJ3XSYYO6ICmjpU6vh3zyQJBc/mOh6d3WtKKqEEp25ZsJxSoeE" +
            "OP15vbU3//vw6MfmelwHK2UYvxJDZN0fFlZ5uSrB6LVM8UMRSBL5pVws9sPEzh1P+PsEfweDrM0wMyzYgiwJArzlnrjoMF+9/PRK" +
            "qLYl+vJ70/Qrt0XxT++Jky3js5QVIImobTlpsX14xt6EAVBWEucTen1Qb03i0O7UxjJrZko0cZwyxhPm4ba1O5uGN41Y++Cjqb7j" +
            "4TTd+EiSNhfUibEXKkS00lO9SWaO2cmYgNXM3MmYYMPMGuXc72aCDZu3XjlZGYBL/3c49s6BIQAQPJ/Ib1M+tV4QPJ6jSc6GzVu/" +
            "dMnKZRdP/L3s91BUPGgnQFji1C5wr6EyxJCpwMzWgJJDA/Xcp9YqX/9Vs313ke0RiAqXhjAJA0SFtjGBdYE/9IKenh8Na7uRCmQm" +
            "AJ10fwA+iaVMpH9cb73wmlb78sdS3Z7KskvEzJtS3d6U6rt+2WrfdYTvfeWptfDlR/vB6/qkOEaD63nLArrBrSZEQ1Kd+rzenrd/" +
            "ctfo/y1rMrTQu3R02Z0JACFWeeo5x4f+l26Pkp1zOaZLVi47uft4w+atN8/dSGaXkoxfBbNdcBkAsoQaJGIIC05NCfOC+VriQ4AA" +
            "Pd7mM2bsjK3ZCSLZ79EJ5/vh586s+juvb8XvvbIVffOeOBmd6THNpljCgCWGyJIlHj9ZBJFighcy9YZEy4SAIiU8xRQCwLjl+3ZZ" +
            "c8OOxNz4UJpce2+S3rsp1TPirTPTSADnVSsnvm3xwM1ta3d7THRMl2Eyo8qWBdoa3DAWTQ1upUDTWNsyoJaGbWuLpgbaKbhtGJFh" +
            "jscNP/rlsfEZb6PbZU8RwAX/Dse+OSAEAEWkiHYLu9OCCWkVdNiAFCtmYmxTYSaC/onIMgzGiMkwpfNVAZ4qZYghUyHLAuC4l+iI" +
            "k0P/FVc22x8qMpMkAILIQ8ESgBS2FAGgXwjx9J7qmz1B1aYxzSKr/1lgDhFCLNtp7DVfG6tffEcUby8SdTyQpI0HkvSLp1aSy17c" +
            "1/PxISHPYELCOUsCOsGtsSC7zvfe8Lye2i9/1GheXWCIu8lKdIpFa10z034pVvsdk86JqbB7Gohl6bDc0sQtY6ltYdtAviyJJ0Jg" +
            "4rhPiKPPDisvuz1KPlNse/mZGPx3fz9YRIAyjF8BEpZRShA8m6ishWFRRMcDoPC+S1oYCt8EQYATy8Mp2VHJVDmvVvnP44Lg7T+s" +
            "Ny++qtW+fSbbIs6mWJLtb+fRk/+vkzHBxgAxW1hNVgCECtHS1Uq98kjfe+NpHOx6OE6/fnecfueWKLr+4XRmTaTLJiSis6vhux5L" +
            "9CZD+88OlAJVCar6wBISEsRQgBRCQhBBgVgKJiUAv2H5wV+11Pc3ZSWjs8K+gv4qEb15aOADTWu3aHCsLWJN3NaMJPOZyDpzTPSZ" +
            "eLxdKGuddebQnW4cRjNMx1/CaoZtWKvb7HqGOhYOB4QAQATSnPU576S5TZlOja9Y5anzeoT4YcNaW1Zq73xBUQmfM5MCYOwCv8Ap" +
            "0KyVMDCz1Syaazz/5U+pVb5ZJAsg6wLAhcZOIGWYSrkZHxf6h59ZCf9+1Jp7iwX/sCDAh1i6KdXf+8Lo+B+WOWG4sR1v2ZTo390w" +
            "2Pex1b73spTQKCICWLbtQIjFp1TDP7imHV2/y5gyaoQLZ6UoiNqI1Tf/sB69fKs2m6uCKjIz5vQUkac6xpw+UTUU1BcSDfQKWtkr" +
            "xNohqU7qEWJtzBixXEwI6HbCkEThEk+e2i+EmAtTsT2D/4l/PxhEgDK8TgQgLFFqF9jtUBFKCCJJGKZSyh8WYolP9/zXsM2GpXur" +
            "klb+Tn/P1UNSvuq74/Ufz1RbCDVPxZKJpRWGuK2Zm4mlncTwjvT9Pzg69P/ohND74tWt+F+ua0e31+fQSHE6rPBU31GB/7pRo++m" +
            "aZTNdLs0MSEFJriEcte8FxKAObsaPn3TWOPSGRj6tAkFibOq4fvGjWmIbNFQiY7PRNHOHAmzvqLRuvhLo/WvzdLuPAmfgLW+P5hk" +
            "Zpm20zo0K+Vg2E4ZB2teYK6ujhnjgBAAmGEjNtuRtUib3nebCAnztsM97zXP6639+htj9R8uqNnOFFAlGLMRIGxmoLugD08Zx2Kq" +
            "EJGw4LiHaO2JYfDSq1vRR9Kc+klmAlisBIBEORkAS6T0nlKpviMB26Ju+wCjArFys9bf//zI+B9u1uWvFuwwJv3syNifvGXRQLDK" +
            "ky9JQMNFxp1aHlsu5TOfXqs+83/G64Vb3pVSoiM4aGtsvakd37p9imZVPYJomVI9a31v3bFh8IKVSj6rJunI1HKh4wMQLCPplbT6" +
            "qMA79IZ2vCnfdhx5UShu/MoEYZhTW8Iq+GySCWrFxQ8QTBklb/v6LHqEfFn3ccOabxd9r7Lp+NnY2NqdikTvM3or/wXi3//m2My0" +
            "+iwnc2Xm6V4bLSFusXkEluRhnvfy1f3+Kw8PvHf9aLzxhce0SeZ6nPuiQkTn1iovjK2ddvvsfZGJJWCPMLDW958PYF4IABIkYmZE" +
            "4C1PSJErSLdF9jo/+B2P6l+bizRZAeD0SnjEXy5ZdH/DWtiuONHJ+NNgyxaRIdsylnYbYBrYpmY0NNAyltsp0DKwbc3UNmxbGhRp" +
            "tnHbYudvWu0f3p+khc2/JYClSvpJJ3Oi25mj6zPhmD0OCAEgZk6blh/sITo8BeLpvJY6qX6SqHpuNfyIAsKfNJrfGTblGvHNJQrk" +
            "Fb0mCXQngwtdAJjd7zwz2wQ0clSgXn9uNfzeL5vtO/NshwAi4kJjJ0BZnt75MRlrfW/5sRX/TxrGPFAk+Gdm6xMt3WHML7833vzT" +
            "mQj+u+wyVv/3yPgfv23R4DF9go5KCCN5tpNlAXDqES06OlC/s1zJnz+mTaFjWkaJDgGwgA0EKRhMSQBoWOb7k7R+f5L+9qeN1m+f" +
            "Uat+9xk91Y/2STohLdBDnQjCMie9JI89zPOOcQLA7FNGVonIjF+NLaP9yixSilHt4+JH4X3fWzbGxOC/+/u8FAE6pQGabZ0gxFNr" +
            "lY9v1+ahor42k1GGcDWbdI8NM0wbdrOAqJxVCT+xRMpTvzQy/iczeU8ryoAU/mmh//6Ysaus1r1dul4wvYLWHOX7/fclyViZ28/D" +
            "zGWXEABYX/Di86qV9VfknOMVoUcI8fRa9f2b0/SxFDy2V08mBkC82wATEL0MkGAICAgBUsgyqBQRSzApRRQ22T58b5JcXYYAsEhJ" +
            "7zOHHhLvMnZ3C2fD3NJA24Kb2qKZwjYNqGUsN1JwyzDamrmtgba23DaEVso2MpbiFBwZcJwyYpuVcUSaOdFAqpkTk5V0pN3WoVlJ" +
            "B3RWxvHklqFmDwPMbsvQyW4ECz1b/IAQAFqWozFt7+n1xDG5NkCEhO1IQGLJ+bXKv630vfNujeKv3h0ldzycpguqpmsyFKGYeRwA" +
            "zm50ZqFnAEiQX2QHprsySkTCsG3XSK45MQxeem0ruivKUUaRZQAIhQIrUgIkdEEBoFcIcWIleJ5E1id7OmmDE2HAClCgmerXt+OP" +
            "3hLF24qMaypsTHXrO2PjF79xaOAebblhwWm+iQ8hZd51qOc958xK5Zzv1RtXFBlXGaJU53MoVKLzs2brlm1av+YPhvqvVCR6Ndt6" +
            "3okhE5sqiUMHpFiVdzxF2LB5682TlQEcDOn/wMFt/FpW1xvLnJYhfsyW8exMQ0QiZTsWkFj2zFrt/94Rxa/YZWypi3Yz3aZ3puiW" +
            "CFi27cjSpjWe+r3XD/T6/z4y/odllImVjQSwLgjWLlLeuh06vVOU4RM1gU72Y1ITtOaManjRfUky58LWTGWXEEEwYKqQq04Jw9+7" +
            "otn+6/295pKVy07qPt6weestRcdwuOctOTrwXzdsp1fKAUzeIcQA3SIPpJZlk/mRhLnw4hEACIBGjMW4NfdO9v9KoKYgagyQyOYf" +
            "InvYKdkgJsp8JhQhK+XI/i/7fDO/rMdLObJ9nPyqsqdPUtcjyYJhMyEh2tMA0zDaEfP269rR/7u03rymjGMyVxwQAsCIMe0Ra28/" +
            "XNDvxcZune6klQBBRCJhOyJA3lGB97a1nnr95sD/zkZtfvpImt6yNdWP7TCmMVzyDW82UERe0XmMAAnD0AvbAaB4sLW73dmE36fy" +
            "urblbcf4/pvPqobfyZMFQNkbFc0AgAYXSktc46uhE0L/XXVrHy20asCMqpSrb2lHf/PTevOKImOaDrdGycZrWu23nVOrfKZl7f15" +
            "ttFZ4U49EoOrfe8pIdEv84g6XUopS2GoMkp0bouTHf/baL7uVf19V49bnvQGPaXhdLwdPEJvkfEUYU8R4GAJ/gFAHcTGr7Ik8YMz" +
            "/4NSSgCKbqPTYlMKJr/zF82Utbkvuu3pQUjAO4akOPW5vbWX/fdovVSX94UulnQzxBLGtpW+99LXDPTe92+7Rj8y1+Pak34p1NnV" +
            "4O11Y4bLXv3vQmATkli00lNPATDnAsBMZpcws5UgMSRp/VG+13dfko7v7bkTg//u70VEgL7MkPkdbWvHczmh7x/BXE5HFCArxZiK" +
            "EjNRmMhCdMQW2C1MZHDXkGHG6RpgEkP6TEMVQX0z/64zy3zsTjNtxqy1O7S5W4JUkYsZEQlLSFvGPJgy71rpey99Zk/1q68d6Lv5" +
            "4sG+L7+mv+9dL+3ruejsarjmKN/rP0RJr0ol+A3PMBIoXAJAlK0GLbBs0CdRVAwhpqDO/GDd2gcERGWiGLDX1xAJC9sOJR16Uui/" +
            "rJbDo7pjVqy4wISUABTNAFjleUcukmqdhi2UCqZI9I6k9qYb28nXWrNoLNli5mtb0ffaxm6UTFP6/CaHEDHvWOOpl50UBocVGdN8" +
            "K9G5K0pv26bNlR6oP+82MqEM1iNRrc3hNXLD5q03d//N1RjmAnkQG7+WYfRKxNIyTBnnk9yLwLdnuv++0v8FyNPMozu0/tVWoy/b" +
            "ZewN48be3TT8aMw8YhkJMTwP1B+CllVIrOkRYl2PEOuqJA7ziPrBsPmvdxkdk0+jCL1rPO95S5UsnF04EXUALEp1Vr9Tw6ivC7zX" +
            "P7undvpcj2lPlis1cGwQvD0G7yrawndvMAOWkfQJOvqkMDhkJt5jOsxkdgkRCU0c9Su5/sxq+Oy9PW/P4H9/f58KKz01eFIleF8b" +
            "vG1mxBwSlllblOMdqAgLwudjXzCxTksop51rFvzFtsuWVN9TN3YjgQIL287tYt2t6QJMzLw1NnqrAHmLlTxzuaeedQ6FihnYafSd" +
            "j6bm0kdT/ZtH0vS2x7TZ2jA2brM1bcvzKk0gC3qLwZkKuPBNAIFCJQAh0ZJbI/3DMWs3nVuVH5GgCk/xwtgyduP6IPjj08Lwm79q" +
            "Ta9+smsCWGQqLggwnD8DYFAKudb3zo/Z5uu52YGZbVWKQ2+P4n++sR09kHc8ebkvSXfd0I7/9sKeyhfrlnKtchNBWNjmoFKnrPG9" +
            "E69tRxvzjme+lejsMqb9QJJ8/axq+PHUcqHaTQn2PCIBXli95Bc6B7Pxq6JiZqkAwEzCZuWfJYxn7/Osqdb8e0SLNqXp9z+9a+zd" +
            "43byIF4gW+JUIAoEiR4hvCEpew/3vONODP0NR4X+xU1rtscW24mg8gZ+WbYkjyyS8pSTw+CEnzZaN+bZzmRImr0uPTMJEQnNtlmF" +
            "POz0MHjzVa3WjY29fG6zTYWITqwETxUAwGwwUxkAREKDowEpTzo+CC64JYpLzRaZLopIzWjgyWw8QUOHed6FvYK+VZ+Fz7tHkDi3" +
            "Unk5d95/Jj5LAQgLMqageNilDJPWuYYBGOYpeS3NZw6IDAAAuC9JNm7UyTcDwmBZKhhRVhrABJMwDzetfXCX1nePWHOvT6J/ne+9" +
            "5Vm91W+/fdHgfe9buqj+zkWD//Oq/t4N59cqx632VLWHiHya+6+6IgRF5zGS4MfMYzsXYAnERAqLIQQRCOq/uR39+vZ28omqFKun" +
            "ngXAcSDE4lPC4NV9YnqdqgRAAqyoaAYAkFsAWOl5Q6uU9/zYFlOaBSiI2O68O04um83V/y4xM9+XJFellseJ8wffzLAWrA9R8sR+" +
            "mb/zmJxnJTrj1tphYx7wcvo7PAEmIRdAltSBxnzLKplNyvHUgGCUs++llGMAVjCpHiH2er2yAFIG2sw8aqzZnOrotije8ZNG85cf" +
            "3zX6+n/fNXrEqOY7BqQ8nhmF7uMWHPcrceJK5ZW6ul3GZ8fMlgESoJoE1YgpIIZHDMkzkSC9VwgR221LfXnBU2vVM2fvfffNIUpW" +
            "T60E72laO0MrxhNgNj7Qu9yTpwVzfB8oxRx0HxCR0BbNISlOPaNSWT+T79XlUM/rO73qf6RhzEMz9lkSBBNKuw+U4U8zxwgGrEGx" +
            "a+h84IDJANimTfJwrC872gveOpPzle5JZsBNAzTbli3YgIjkYiXOXqrCi55Sq/YIAI8m+rI7k/hzN7fjy+9P0l1F6oSLoAoa3wFA" +
            "0/DGwz3/xX+8qH+wydjGzFozYg2ONSPWzLEBYp31IE01kOisbkhrcKoZqWbWGmw0w5hJ3Dc1M5sJbUG67ptlooj8Ip8CAfAI1Y1p" +
            "OnZbHP/vKZXgMQEKGFNxXic0jHno+DB4z8mV4Ku/arbvmc77CiLFBeuwdIEMgGVKrlzsyfOa1jxUZAwB0aKHEv3VB5O00HaK8FCi" +
            "N9+f6s8d4ak3xeAtebZBRCKxvOtQpZ65Sqn/GDPJzjzbUfOwRCexaBWdrhFBGaCtS1o5cEyd+ZZVMpuUJX5Yi1L2XWWlW4XoGDJO" +
            "OxuDkQmeMTNf3YoeHDX25S/v6/nYEVnv9zv3Vp4wFbTlRr+ilf1CiLGS+t6XIZYIUBBZ3jZszGUGNvZI9Eqg6gFVKURVgasKokcK" +
            "1CSoqogDMAkQW22paWDbwNT9ffZGxysm7hFq3VrPOx/AvDAMW+v7hx+qvLN3mHTahnHTh5AyxpYqcfYpYbD6mnb08My+395Rs5Bd" +
            "YonjPhLHHxP4z/l5s3X7nv+/YfPWWyZL98/jARAQ0clhcH6vlEM7tN5atpFjl04mWCktUYGsROtAWBEwB0DXwgNGAACA69rxr48O" +
            "/a+s8uRLYss7Z1zdxOMlAwA4BY8BGIuMtiCgV9KR51UrH7+gVh0cteamW9rxx65otr+3OZ3d1jCKKCg6AbGw7ZqgNceGwUmCEQrq" +
            "uG9mTpwQ6LhuTnDf7OY+7M990+LxfqUGbK1FZIhbAEMzxf85PHZaWS7xsmAJAHcmhiEJcUM72nhGNfz3UyrBBxrG3L+/71t3QqAE" +
            "Vc+ohG+4LYr/emSK7SaJQATIIj25CQRdIG1piZRHKEAxs8ntDs9sAyn7NqbpTzenupV3LEV5TOv40TS9+tjAf1dkdO6e9wl4/BBP" +
            "XXCIUituj3MKAPOwRIdRXHsTBD+ydiRZYDXkBwIHs/FrKf4HmQlgKedTGSUJAJRlSovOwO+Kk5HLGq2/WeqJc3yIXgNu59lO5pfE" +
            "US+JNUuU7BlL7F5Nz6bD/sSSHiFf1X3csGbSlPKAaMmDif7qp4dH39fex7XHA1CTUvYLCpYrtXSN5510fMV70yrff37Tmu2J5Z1d" +
            "g+j8e0RI2QwPKXHikb7Xd/8+zOFmg8VSqpMq/qvabPUMGcY9ASIIA24Pkjr9yMA7cy4FgJKuC/uGCYZQP8STZx0b+EN3xcmT2unu" +
            "KQLkNQBc5amesyvhh8aMfUyUYSS8F2h3O9hyhPyFX+ZDAmC4DIB5xiNp2rqlHX9hmaxeJECeZaRZe5bZpXvDYEKagscSa0cCosEz" +
            "q+EHz6lU/mljor/5v43mP9wSz3zrMwCQQGALzmOISDCyUggAWcQ+kxNDBiRTBVmLldJWEBVRWGTYRAATtEcQBrC3R8n3jwq81wuI" +
            "CmMKbVKI0DDmgePC4C9OCIJLftVqT6kGnUAkmLzCJQA8tR7xe9IvhFis5NEpc4QCS8NEJBnApkTfPtdF4VtTc0/MdqfIVgzzDScz" +
            "xMKQFIcCuDXPJhShUFYKAAiCsCBd1inpC6raAhvrtHlEBB5zAsDssxCMX8tuhdWlDPGDMuOrtIxvrkQ5YowFDJfwYfy2HW1cH3p/" +
            "/7Ra7QsjRt+dX8wlUxViRY8QVQAlCQB7F0smBv/d3ycTARhZsNcnhdfWZq8ZbymAUWPMqEFrc6ofvjGKHv5Bg76/zvcPeVFfz7+u" +
            "9b3fGTH6TjDnzgYggtCWmoNSnLrcU8vnWgA4zFdL1/n+21uGi3XxmQZZBwtgmVJnDEnx7bnqpFVSKc4+IYLQ4PoyKZ91XOife1ec" +
            "/HCy55VxvVsf+Ccf4qkTt+v0zpkUAEBMDNYllgAs6LizM/tlewBkABwwHgBdflRvXnVXlHzSIxok4lKDx7zsFgQYxhC3V/ji2W8c" +
            "6vvVXywe/PjRgTcw0++vshT1BftlLct8BMj8EIqIIVk6FHYHWle32nc+GCdfrghaPiUvAEBYcAowzq4Ebx2SYkpqqABAxKpoGla3" +
            "z+t0WaJkrU/QURrcKOIa7IH6dhh9zU5jduTdRlls03rLTq2vVoJ68m6DiETMbAelXDtdX4cuZZToAACjvAyAKomhQl80ZnhEGDV2" +
            "81wLPQcjZWaVzIQHwGStsMradlGjV6Drdg9tUVwCUFSOGNM5vwujATyY6OvSTKTLnZ1gGUlF4NCKoGoJwwLQLd+YfbHEAEgYaFrm" +
            "m6J466d2jV58TbP97iGp1hedQ1qy8aBU6xdJeWiR7RRFAFjn+Wf0CTlkYJuz9b5EJCLmHas8+YL1gX/4bL3vnpRRijMVmNkSgDWe" +
            "d8ESKWck2F3tqeqZ1eA948aMzlQXhy5Z+dHeS8EuWbnsad1/U9nebAgxM0n3eB8IGQAHnADAAL42Vv/Xh9L0qx7EYjCjaN10WXRa" +
            "6FhBpJhAKzz5rDcPDvzy9wf7XhvOoEGKEgiKmv7MFcSwpswMgBLEkInO2DEz3xol3xo39o4sC2D/YyUiUbf2vvWV8E+OC4IjpvKe" +
            "BJDIVs+LZgDk2vcBIfqrQi63OTMIuihQ72Pa/GrEmFmbgOyN7caMjVl7PzGCItsxlhtLPHlyvxS5tlM0KwXolKZMEKaK0COE6Jdi" +
            "jWHOXaokQEHL2NZ2bTaVMCTHNCnD+LXsrJIuM9EKayKKigtqnNXcmzL2vbTxMGsuQZAAgGFjdu7U6W8U5Rc/LWAliV5RYiK5pJLE" +
            "G7AuIiTsMCb9QaP5ybvi5NO9Uq4r0j6RGZYAVIkGcg+oBA73vd7jQu8NdWuGp1v7X3QObcHtPqmOWeN7pxTZThFKKsXZL51FgV2r" +
            "PfXy40J/3Uy8xzGBv361H7wwgd0+80aOJCxDT9YOds+gfyoiQBn+NPMBcwB0NjrgBAAAGLbWfGF4/F2bE/PtQIjFRCyK9r8ti90n" +
            "a6eO2iP0nl4J3v/uxUOfW+N5pSnpE1GgYKGmq1jAlnmidSbGhY6FIU4mXgp/1WzfsSnVPwqJlkx5fsZsNHPy1J7KuxdNQSUW2R3b" +
            "AxX7HHXO70G/lEMh0RLD+bsIAIASVB3R+s6mnftuEju0SZuWH5Ugv8h2NNBcJORpVZFPACilRAeARTn12qs9NbREyjMS5K/r9QR6" +
            "d1hz5bAxo8VH5Jgu8zGrZLYoavQKlCt+KBQv8SEABpSW9UG0LcdNyw8TikzG2SqgUtKQAOw7c2XPdP+9eQA8LpYU+95uTnV0Qzv6" +
            "jLYcFcmU6HQAQihowJtD97Mjff/olb7/4hi8a7qlsdkcuiMCMOz0FyIYqbWNVZ53waGeCqf32nLIromzcymz4LgqxeojA/8pZRe8" +
            "L1cyOLUSvD62NpmlxU0BsCmvBIBmJRNjxuicOzZv2eg84oAUAABgmzHpJ0dG3nJPlH7ag1gsQN58EQGA3TX11mZ147TMk896y+DA" +
            "94/2yy8JUEDVLth0FS41A0CCwqLuncz0hLRYA+DmKP76qDW3CYjKVC7KRCRabB8+OvDftD7w1u7v+QJERCwBKnTt1Mi374NSHBoQ" +
            "LUbO13eRAHZq+0B7HvREZgCJQb2bmZN3O4Y56lfyhLxthsoq0bFsSwnWTgiC85Z46imaMZbn9cxsKyQXPxCn39imTaPoeBzTpwzj" +
            "V3SySopvZnYpowQAeGKmV6HxlJABMKEEoKy5M2c+VgXGlKXax0lBUXgi+xNLGtZ8o/tv7+MqTyx5MEnv36LNDzzCYJHtWMAqUCWY" +
            "cdf9yekXQhwVeM8AOOsXP004aweSWKaECXK6iSidVfEdqz31u2s977Dpvn8ZyBJKcaZKp0PQjrW+94pjAn9RmdteHwTrjgz8N7et" +
            "3TQbPg4iuw+U1g0m63q0oCUAgGFNwevnfOCAFQAAYNRY82+7Rt//k3rr5QLkV0isADqmJPOArsMsMxsLbvZ7dPyGob7vrfFUrcz3" +
            "UYJC0MKbyAGAJehSPQAEwiLBFgPW8pNTQ3/RbN2+Tdtfe4T+qV4nmdlGxjae1lN9//6yAAggweQVVXzzXrT6pThUEnqZil30BAFj" +
            "1u6YL1/GFvNwAoyjgDMtE9IKQXk5UwzLKtGxJUx6Twz9JceF3hsErMjdhZNIEgG3R/Fl9ZLagzmmRxlZJUB5WSUT2ZsBVllGgJIo" +
            "KOFLJwzKMQFUhMJiTJklPgDgEXlSUI0LZJQJgh9b3hZxvk4CkzHfxJItqW5s1em1nhB9RbdFxELMXKXnPjk68Feu9bzXNO30zf+Y" +
            "2QaEwa2pufzWKPpY3dj7FMS056gWHFeFGFjtqzkpAyjDF2U6pGzHVij1zKMC/8SytjkghDgu9F4sQcrm9HPKgWCaPANgw+atv9jX" +
            "75MhSyjFsIxEgXqHpFy3VKl1S2T2b7FU6xZJtW6RlOuGpFw3KOW6ASHX9Qu5rlfIdT1CrKsJsbZK4rAAtMIHLfUJQx6oX4JqkqlC" +
            "DI8YkvdS2tT1ALAldEqaaxa0GcNUSMH4fr1xxa1RdOwL+2vvOjEI/9qCdQR+jJkNiDDTJhr7oyMC2BQ81i/kib8/2Pfpj+8cfV1Z" +
            "vXUlKOQFqFYxYMEw5XoAoAJinXdqwAwYwqTO2De0258/RFXPDUkst8zx/tsCkmiz3XxU4L/22ND/wJXN9n17e+77D1l08sNJUsgD" +
            "gAHonEFdKMQg0DG4ye0anTnDjxk7muf1M0EEO6bZjAommVfcYGbLAKpi+pMioLwSHc2Tfy+nAgE4yvf7X97f+6lDpHxa29oteT5n" +
            "ZrY9Qh55V5R86uE0fSzXYByFKSurxDCnM1ECUFYrrMnIAu7iQ2Yupw2gLCOoBWDBpYkxi6Rc1EviCGspzptUJoCgYfnhprGltTWe" +
            "b2JJm5kjxjAVnCsTIJhpznTvdYF/9pCSJ47l6PpARCIguXijjn51Qzu6vE+KVUulfIpmNKdXSkBoWTt8VOC/4nDf++FDSTqrPkBl" +
            "dNuZDkxkY2sb6zz1ouVK/uYxbfbfJWo/nBAGR64LgrfUjd04W10cskwfSvdmqjmVoH8iZYh8IdHKjan+2q9HW/8yau1IhURFEZQC" +
            "eYrgKSJPEfkS8BSRrwi+YgqVQCCJAgUEiihURKECVxWJUBJXJETFA6pSUEUBVUXokRA1j7imIGpScCUksRgABBZ6O8ODQAAAsjv4" +
            "Q6lufmbX+IfXBdFnnlqrvPHkSvAhCRIR220p81iRwKYMuiJAQrz9MM97xXN6a//zrbH698u4Y0jwlMzp5iMWVGoGgISoMJPJO68j" +
            "wFrGpJPiK5rtO8+qhDes8eXvJFNpCdihaezwM3uqf39nFL9mshY5l6xcdh4ArPH9T7WNPT+v5RID0DnrlhShlvkPFGkByMIy0LS2" +
            "lXsjJRMZrieW6gFhIO82iEgYBioCNYHpn2iKEBYt0REg0WY7XJ9GaUWViGpCqF4pghPD4MyLapXPekT9bbZb8oyBO67iRKQub7b+" +
            "YZs2s7VC4diD8rJKylt13pMyg/6JdMofStj3cnxzFCiwKH4P62T4lPJxrPLVcb1CHN2G3Zzn9cxsPSn6HtP6mjFbngCQiSVl+KGU" +
            "J5YY5rjour0AocV2eC5aoq7xvNoaJZ+d2HyeLsSQYOCRVN/2QJLWd6b2Li8UfW2rt0xnPkAEkYB3rfa8V6xU6q8fStIptUAui6K+" +
            "KMxsBchjguWOh9e+nk+ASJi3rQuDd6xtx//2mG4/UODt4QFYH3rP7hHi0DGj756ukWNeOh1RTFlp+6qEFrWeoJ5xax+8sR3f35ql" +
            "c0oCUERQBJIgavPCz248KASALhEz3xbF2x9O0n+4rKH+/eTQP//kMPyzlb66wDAQWzuaMI8wIZ0LQaArArTZPnphT+Uz17aiyx9O" +
            "i6uknhAVZujyvHpnBwbAzGkhO9898ARXigRbzLD7Sg29ph19erGSp4dEyy2mlgUQs91+uO+94rjA/+srW9G9e256w+atV12yctl5" +
            "jybJuwekKpABwLkzADxCj2VKCZz7nGAQaTDSeeSemjK3LWwbEEMoYOrCyBThPAKAJKqCkDsrBQBaxm46Nghe+8ZBsaxtedQCiQbH" +
            "mpFo5kQzJyZrfU0AEBLV+qU49BClTlnne28PheipG7sxZrsdIEzXJAoALLNdqrwjflhvvOq2duzc/+cQBaqUkVViCmSVzBUKpYkf" +
            "pdSRK0KlDC+FjidBbgjZdWqFUsFa33u+AUdF5jk+kXpUp9eOGVPayrYChUVb3QLliiWCyCsypkwYBdqWR/QcCADHh/7JK3z/uTHb" +
            "HXnS/0MSyx6I40seTdMtAPCITm8d0eZWj0Q/09QXOjrbMwLAWt8764Z2dF97Fo9H0ewSIpIR805lKZCCalMRAZhgBEEdE3hPuzmK" +
            "Hmza/Pt7aiU87Cg/eF3L2semIrzseW4XOdctymsHq4h8W8KWiCFCQaJlZmc+aZD1Fo05M9KYjfecaQ4qAQDIvsHj1trxOBndlKQ/" +
            "vKoZXbbcU0uODrxz1njqeYd5/isrkqqaGanl8ZQxZojbsyUIEJGwzKli0fuUWviCLWPp15OCXzUFrpRxU50LDHFiSjzZJEQFDJt/" +
            "FZ2tZaR7O5i/bLbvOrdauXWFUodOJ4hqGrvt2b3Vf7k9Sl48Yu2TLmj/vGP4rt8d6JUosJLEAExODwEPolb0O0QAUuYonUflKEy7" +
            "E2ALtjnqeHrkeK0qoUQnha0vUfIpqzz1YkEIqWNVSwCIOj87z2V0y0EAbbkVsd0WGb0ZmNClZJpYZj0k1frrWtGHLqu3vjubEzvH" +
            "k1EonlUCAAxbmvP8bKGIKkWNXgHAMErRnhVRgFIECS4kxnRf+bze2uuXK/XczA0+R5lPlukTRJaT++L0tjLz2hUhnA9iyUQCUC8X" +
            "MTpkhiBgfA68bxSAtb66KCAsaTDfP91VYyISgRB9dyXp17emug0A98fpQzuq5srDPPXqhNGezjyHiETT2m3Hh/7bf91U33kwTWfN" +
            "JDbLDMr/rfBBS+5J0v/sIVp1mOe9xBD2633BzLZl+dETK8GfXdWKvnV3nIzkff/jQv8ZQ1KcVmczpTKOLJZAwgwriP3cpZsotx2s" +
            "IpTU9ri8c/xg5aATACbSYuaW1tFmrTfdGcebh6T8wSIp/2K5Uocf6qmTlil5zjKlLuwXcl0KttryuGHUDXEbYDCTzbNStl+I0IJ9" +
            "9KxK+JEf11vf2lVQYVdC9BR1b58b2FqmNG/QOhkSXCmY2pllAOzjCVc12//6wv7aKSHTYgtOp5IFkLAdWeX7zz8+DI64stV+UhaA" +
            "BAmRZYEV6UcMnVNAkMR+GVkkhjnKO4aZgBlMpaw4sZVEHhHtFocvWbnsj7r/v2Hz1v+3t9eWUaIjiJQFN1vMzWnPcSir88vzvsyw" +
            "DLYDUq2/ox396zfGGh/ablzq/1yz2/i1wAyJARhQae7Ps4UiKmT02sWWJH4oIOSC918ChGbERRSJQSnky3t733hi6P9pliHBBnmC" +
            "AmbUpDz8t+34zx/TejTveCZjvoglXQSAiqBFljm3AEBE0jCwTetc5RZFOLUSHrZCeU+NmLflKd8jhpcwR/fEyU3dA7BF63inNrcd" +
            "4Xsbkq70PQ1S8NhyT5210lMrHkxnrwxAgoIiflKeoL4d2ty12fJ1A1Ie3yvEWgPb3tf8rtMCsjkg5DFH+d7x98TJr/N8K08I/cVr" +
            "fe/lMex2MPZ7yJnZeoKGNib6a4IoOETJ8wAElPNazsxmbx4A06WMFrWEJ7fjdkyfg1oAmEjTMjetbm9KdftmxNt6hbhuiZT/vVTJ" +
            "Jcs8tfYQJY5bLNSJg0qeMiDEcZZZG0JTM7fKLhnIDGPYhCQPXeur5SNts6lIdKCAKlPBFU5mXRNybU2IcM9rD+/+ybtXF7P0/ccf" +
            "22zlXCNbVdEW0JZYg8lYwHYmJBaAtQTbvVBZ5tiUOP/0hKiiwE3AAtowkn1Nin/Vat/z1Gp4R+Cr86cTWDW03fSc3urHbo3iF+5p" +
            "ACkIslt/VmDs0Dn9FATIB9gyYAuYZrIE+XYe5RTLrKRLFT8/oCeeFxOD/+7vexMBFlqJTvdax8wWRHJAqGOubLXf+v3xxue2u7r/" +
            "eUEZxq8dv5MFN8mS4LCI0WsH21n1yrWVS1Yuu7D7+MZ2VDgbw1i0KiQWLVOyOmptxAzWyJbANO893aFfCHGopwZPrgQXrPXUC5Z6" +
            "6inEUHY/gcveyOqgRcUwoiubrS+OmCdnqxWhDLEEAAzTkzr15GGFp8JeKdYY7H+1d294oL6tqf7lqLGz3hL1+NB/xoCikxLm4eku" +
            "VnXauR5yZ5T88zZtRif+38Npeu2xxr/LIxpgwrSu+cxsE2YcG3rPviWK7y/L7Hp/KEJYsDTI9gpadlWzfdkqX/30+MD/i6l8L5jZ" +
            "tq0dPiUM3nRDO77uMa2nbQZ4Shg+c7GU5ybM26e6+l8jufTadvM/Vnvq1JWeeoEG5/JeImTzm7JuA5JQiidKWSatBzNOANgLdWtt" +
            "3drmg2naRBsPV4l+sVyp2nJPrVjlqfWLlDx2SIr1g1KeXCEsMyzaGhwRwKWIAUSImHesD/yn39SOv1jkbBGgKgqeKIpE/88brd+9" +
            "JYp/SQApIqUIUoGUzFw3lQL5HQdOXwGezNw3AwUKFFGgiAMJEUri0IMIlUCoQFUFVKSgigSqmQOnqHrgHo9EnwWnpbmPIBNDOgJD" +
            "LiyxNuB0f6VcV7Sif3iZ6jldClQwFcMYIqHZNg/1vOedVAmO+nWzfc/Ed5AgKYg9BuWOEw3Y6pzZFDL7DlkwZznleSGouaiD3BtB" +
            "Vn8vpyCq7xuGji3nynxfKCU6e17XfCEGtUV0yfD4sTdG7XsaBeobHeVSRlaJzfxOFlyaZVGj1y6akasN4MTgHwBOrYTXRGwKCRJN" +
            "tg+eUgk+cF6t8m8AYMCwjEgzRwZoanDLWDQ1bEODWsbatmVKILJ7Xk3Q4YpEvwG3GBznudp1z/+aoNU/b7R/55443ZF/jyZHEoWm" +
            "oFjSWXAoxQPg+CA4cVDIUzRzK88NgpmtL8WiByP9rXFj85cR5OAQJf1DlXxKdxy53P8FVW+L4m/u2iOr6+4oufusSnDroZ73nITt" +
            "yHS2TUSiaXjjCWHlLy5T7c+PJbMjjJSRXaKIwke1jh9J9G+O9v0xIpIMmH0tihCRSMA7jwj8i1d66n2Paf3IdN5ztaeqa3z1AgB2" +
            "Kp8jM6wC1RrWPnZLFN0zKKvLBVABkNt82RJrLqkUV4LK8WiZpB23Y3o4AWCKtJj5gTRtPJClLN3rE333cE8NrAv8E9b66mlDSp0w" +
            "KMVJxPBAlALFTDco670ZH+75LzLAF4uMXQlUi7weAIhhH9P6njvjZLjotuYSBerJmwYFAGAyWbu1fXNVq33v03sqty4icfrUvwOE" +
            "ujEPPKe39v9ubEfPbUxwdJcESSC/yNitRaQLXMQz4aSIsMUgwMr8GkbpBEQ9gkkRFZssWrBts23kibgkiep8LtHhTtZId9U/m/Qw" +
            "/7wevfGKVuunw9qk88bUwQGgpKwShjZTuNbNN4oavQKZ+MH7KfWaFgUFCUHwU/DOMWt2Tvb/hOw+ryCqDJDI/EiBbs9qgrbgJnLO" +
            "SR4P/sXae+Lkkz8Yb3wzmgEhVxJCLpi9sbtTT8HRBQQcH/ovrwhaZsC5zJiJSHggdVM7+t7oJN4+M8nZ1cq5Q1KdklqM5fnMJVNl" +
            "1NiN9yXJfXve1zZp3R63fN9K4ueDp3+RsbDtJdI7ZpWnDnswSe+c9gZyUEZ2iWFOPQA3RNG1J1f8Xy9X6pkJ25H9LYp0sh6SUyrB" +
            "i+6Jk0+NTyPr4dxq5dlLpDovmbJnB6Mq5apfNFuvHTHWVIgGGaSpwNzPMCdlrVB4WXZa8SyfvbTjdkydOWt7t9BJmHFPko7+oN78" +
            "9cd3jX3gf8bqb72tnfzLmLW3E6O0/pD9io7xCwZMHihXf/KJWGQ1cPsayCUrl7286PvMNEXFEMNIDPNeTQC7MICf1Vt/K0Ae8HgQ" +
            "tS+IICw4XSLlhadVwqMn/p8CVHdbeTHgKG82RcS8HQXd+5nJauZWQGLe9E/tlWIZZd4KhWBAR5bb3YO7Z7r/vjwAFBUv0ZlJiEh0" +
            "DYW2p/bKn4y3fv9vtg6v//Z4/Uc75iD4v2Tlsnd2/83yWy8YysgqseD9+p3MR3YbvRahZPGjjAnvVCGAmWA6/1ImpF3hOG/wryBq" +
            "VRKH3R+nn71kZPxdM5W27YEqmViSH8v79+mZCr870Pu6VZ58keWsW8J0X8/M1icMPaLTS+9PkkcLDmfaHBWoF4SClltML0UfyMYe" +
            "CFpyaxR/ZMRM3ubxwST9RcNgo8h1/yQ0jBk/NQxfMyDErMQhRbNLLMNaIA0FiS2pjrdqcy0DUxPUiBBZ++ipQfDBRVJWpvqeg1LI" +
            "Izz/hYrQy1OcfwmQZxj6+lb0YwAIhOgt4lqflfOSLssDQAoOyijzKcMs9GDHCQAlcXuU7PzPkbFPf3208cZtRv+SUSBXGxNW3UC2" +
            "X8rcmRoCgAQKCwAGHGve+021G/zPdxFAFDwWljjRwJTU0Ova0QM7rb1hWpkgRGizffjZvdV/qdDjsrIkUpIQ5B03AGignTf9vm7t" +
            "xqIpxUQQBmhXBfnzJQVgQIi1RFw4E8oSJy227YkHd8Pmrf+v+29fr5WgHsz7WjbG/9Zbb/zHncNvurTRvGbUWjMXq/57Bv1OBJic" +
            "MoxfGd0geGGVdnhAraDR60TxY9r7vmHz1ism/v5gEl+8EEp89oSZLTG8mpBrDbh9Yyt63yd3jb59xwz6fEhCrQyxJGW005z3usM8" +
            "VX3bYP+fnRgGfy5A3lSMfPckCwwhfJKLL6u33j1eslfC/jglDJYNSXWCZkR5bi1EJBRReHMU/6i+F7Hntii+ucn2IQHypyuQEEHE" +
            "zDuODfw/HZAinPYAc+B1s0tyQoA1/LiYcks7/sG4sXcSU7C//c8yepH6kgZOCINT/SmWUV5Yqz5tSInTNPPIVFv/hUKsujGK3rsl" +
            "zQw6s8yHgh4kVJ4Q7EFUy+hQU1aZz8GMEwBK5rY43vHvu8bfPK75TgLJPMox8LhSb8DtPpH/AqkIkKK4AMBMid6Hkrxh89ZvTfw5" +
            "HxEAFEQxAYA5NcxTmgBpAD+tN98bkFg65e9BZ84yIMSpZ1cr67t/VkSeIPg5hrwbC27mverWjd1SwPxvNwbcGpJiYL5ctQelOF4U" +
            "3C9mtmAyI8Y28uxXGSU6M0n23SW8oK/27Q8vW/LLZ/ZUTy2cMpGDvQX7TgR4MmUYv4KgDbhwKvVsIwVVUDDgniB+5Hr9hs1br+j+" +
            "UxCVIu1b54Luqr8Bt++Lk09/f7z5qk+NjH10OqnLefAIhTNXNHOjV4rlq32vZ5mS/hIpvUEpZK8QokJEHgEyey8EBFoshTo28Aef" +
            "2VM95Y8XD/ztmwb7vnJ0xX+zpCz4zzMGZrY9Qq67LYo+eG0runu2lyrPrFZe2SNoDRPHedP/t+n0yoeSZOvezoCNqW41NXfax07/" +
            "HmrBaUVS9cjAP2o2apElqFYku6TrLdE1Mb6+HW0ctvo2AYipHOPMDJAfPaca/l2voP3ucgDCMYH/ilDQkkyE2v8x7gg3/lXN9pe6" +
            "WTqKKCySEZWV1JQnAEgUE2I6WMPQC+3eNN9wHgAzwC5j9DfG629621D/bSlhrMi2LHPqFUj9ViBSTGFRS2RNHJv9pCDN5+AfABQR" +
            "lOBKypi2C+tuMiFkyhevm9vxw8/pNZcPSHEyM8z+LuLdG0nKPHxRT/iRK5utF2kACvCI4U3XcXci2qKZ5y5AAMatfZSIJAoqrpY5" +
            "HVTqECDeVGQ7ZVAVRANKrs8r0nUhIpHCju3KuTJWRolO2fQI+cru44Y1/wMAmm09FLTshX21r54VBlf911j97Y90ekM75hdlGL9a" +
            "RmoYekFFrgBkQaNXAEBm9qptCRNMCa4yLax0VQHyWmw2XdWM3veTRuuKmaj3n4wyxJKI7dbzKuGnntFT/S8AsJ3UNcOc2Mw0sa2Z" +
            "WwZopuCmZU4JsATyfUGLBEMxss5OAE07uLXMukrisG2p+cXXR+sfnq1j12VACLnKk88kpiBPt4esdEEsur4Zv6Vp9z3nuz9NLl3q" +
            "yfM9or7p+hMRkagb+9hZ1co7rm1Fb95bpkFZSEIhXxRm1maCG74FcH+sL10mvQskoWei2XOPkG9oWPP5ia8nImHAzUM8+bTDPW/Z" +
            "sIk37+uAXdhTOWNIiZMNT829v1O2sfjeOPn0Q8njBp2SEBYR1Zizjii2pEwwJajCTIUW77MxceLi/2K4DIAZ4p442bHVmCuI89cX" +
            "M0CWKZU51NUukoikoMIrjNnKd7G2UnONAkhysWNhaeoZAADQZuYfjzf/vEbiiKle8LolA31SHnN+rXoiA5BEniAqlAGQwuYzMgKw" +
            "w5hHBKhatAwAILtMyWOn+uxLVi57arH32zuHeqqXmAqVVQDZ5zVq+PY8M/yySnTKZGLwP/H33a3/ACzx5DlvXzT405MrwbK5GKNj" +
            "35SRVcIMrRegB4AHqhUyegVgmdKpmL1OBSlEdaEdQybYlDEOIhwT+IcskXJWkn7KEEskkYrAW0aMuXfEmHvHrLm3bs29LbYPR+Ct" +
            "KXiMCakg+AHRYEWIpYEQy31Bizr+CbvbOk8n+GfOXNp7hFw7YuxvvzQ6/oot2uRfbMjJ+bXKuRVByyxxkqfbQ3e/b4riX+9PvLg1" +
            "iq9JwMOCIfII6RpcP9z3NgxKUfg+vD9KyC550kr4Vc32FXVrHxIMNTH4n/hzIpkZoN15Tq3yuoklnpNxaiV8fQhayoT9dpECss/N" +
            "J7H4F43WPzQniCkSqBQpB7Nga0ow1eyigMImrSCohuVdrXnUUWoh4jIAZggB0H1R8o3ltcozE/Ckzr373QZDGEKikT/wVgQS2H+6" +
            "0b5ggJgpNShmAjfXqEwMCVFgWccyp3qaNYq3x8kjmxL9rcVKnG4Z8VSzAADwBT2V9/+m1XqVBBQRe3mntQyQAeVqA2MBbErSRwPQ" +
            "YIttvUgbQALUodK7EMCX9vfcbvB/ycplT92weeuvcr/pJEgAazzvCEFQXKizAcAgvT3V1+Z5rSJAEVVTcKFModmi+90kIlEhLH11" +
            "X+9XJOO1v43iLTP93hs2b/3EZOn+GzZv/cRMv/dCoyzjV8PYr+HpfKMM8aNr9lrG7NIDCgsSsw0zm14hj31JX8/PDaBvjaIPX9ls" +
            "f+auKHlsJifdXbFktj1i9vx88qyaC5BXk+qIh+PkS98Zb/zZXHVMOiUM3uQR9SNruzPtexsxBQ8nyVe2pHq/7fnuT9J6ZO2OHiXX" +
            "5CkRZGbLlqOTwuC0x1J95YyZS6B4dokFtMETr4fbjEl3aHPdgBTrCRDMsA1rPj9ZBgDQaQnIGD4u8N89pMRHW6mZ1GDxnGrl8CEp" +
            "TsU0W/9tTfVPbo+TRyZO1D2iSsFyMF2mGawiKtyhpm1406mV4C3LPXVCbLhuiBPNiDVzpIHEMCeaOdVA9pORGmRzd82sNdhohtHM" +
            "xgBaM1vNbDVgNTMbzn5qgDUv8JXPfXBACADd3mjzaamCAW6w3SlBYYF7v7Bso8jm7x+rQIUtVgVDWMLCzwAoKIZ0MzKmK4Q0rbU/" +
            "aTTf87ZFAw+PGn33VM1ciEj2kTjyop7aWQlzLJhU3u+SYAhjbe4+sCPGRJpQL9YGEABB9kisqBLR/iaSGzZv/dVMBP9AVg6y1ldP" +
            "BcMWnW0aRvxImuYSACSIJFBJkb9UiJktiGSfkEdVJvQzZADcKf6zDGiw1ZbHE8ZYntTQ3e8HWDCDiERV0qEv6+/5zA5jXjkb5QB7" +
            "igAu+H8y3awSzuH+PZGu8WtJw5o1ysio6Zi9liJ+KBTPwJttiEgwOB4z+m4BCk4Mg78+zvff9Ytm+/WXN1o/3G5mxghwoYkl3Wtv" +
            "leRhBpxc04ze8eNG45JNc1QatT7wFw1IeTwDNDElfaows/UF1a5pR/9vqiaK9yXpNweFXJ8n05SIRMT2sdMr4bsua7SuymvcOBUK" +
            "Z5cQWwMke5qiXtVqf3GVL18QkjgElMlXkwX/XTrfGZxeqZy7NW38fLIBPaVW+SNf0BADZmpzLkYgxJLLxlvvjvYopZCEShFRjTvm" +
            "h2UJwZJQuMzHwrYPUeppq5T3MiHgU9YlC4RsP4nw+OPOnk+2/4/PlbJ5EnfLhcDWWkSGbMtYamvYJoN03fADH905/LLRGS5XmS0W" +
            "vAAQEtFTqpUTlyp5xA/qze/OdB3RNCACBBFU/tsZCc3UigpMwhSBRHE5XTBzahaYkdGeyIJiiGCIjjnUtAQABnB3nGx6KEm/ulTJ" +
            "C1O2++3Lm/0/sxBUO69W+cDNrejjINgiraRTILcAYADenOofrJDy2YY41+SmO1mSoMrRgb/spih+bH+vmYngHwBCInG0H7y+294y" +
            "LwyQZm48lKZ35Xm9IiJJVC1SXkdEImUe/f5446IHk/SOgChQBE8RKQ/kh4J6qoIGB4U8fJGSx69Q8pk1Kde2jX3U4skmUQ1r/mcy" +
            "D4Dd7wcIEO0uVemV4qjXDPT+07/sGHnHbESLLujfN13jV80YLbIdux/j1/mIBCAhagwulHrN2WpS4X0n7DbhXTBB7UQyIQBpw5j7" +
            "BUTlOb21by+V8m+/Od74h0e1nnT1sggLRSzpmiT6QhwiCOKuKPmXW6P465c3WjfO5SrJhbXqGwTBI4CRQ+AlIpFarv82SqZc0nZz" +
            "O77ijDB8P/B4+eJ03tOC0xVKPWepkuFMishFs0ssU2qY0z0TSG+K4q0vtj2bKoSlUzrmREjAO86rhR/+30bzXG2fePNfH/qLDpHy" +
            "fADEUxRxiEiOanvHDa34rj0/N8miQgzOu+M280N5kvCRFy87xwv7Lhlwsw1uzmh/FQZADAIJwaj5ggYXdBC0BwteAGCAa1IMPr+v" +
            "51unVIJrf9Fs/8kVzda1LTu3tSE+ES1R6mjL+QMMIqiUeXzc2AICQBnxPwmbXfgW9HdfEUTBgyEsOLU5SiHGrbU/rjff+45FAw8P" +
            "Gzul1V7mrJVQL9HaM6rh+2LmkQLJ98LYAgIAA/dE8bdX91RfrZmbeVaPO69hj2jwhCB4+k1R/OW84ymCAHBE4C3rV+LEhjH35s1q" +
            "6KR9BgbcfjBOd+XZRibQUQGREABAqcX4XXF8091xOrK3J1WI6BAlq0cF/rpjA/95Rwbe63yIwYTtyGQiwH7ftOMJQERiuVIXvGqg" +
            "75VfHh3f7+scM4sCkWSqavBoke2YKRi/zjckETzBtaSI0SseN0AsOh4FQIF6NLiedxu769EZngCpTotD2zE6nJV5DhEJy7Y9Zvne" +
            "48Pgz/ulOOKTw6MbdhlbmrkhAVCEXi5Q8jjTdEXsmpTr2sZuvC2KP3hnnP7w1nZ8x0xlRUyVASHkkb73e3m7BTFgCZB3RcknR8zU" +
            "u7zeEycjseVRSajkzSqLmHecVQ2ftmmscelMfaGLZpdkniiY1Hjuxnb06Qtr1U8oQrg/ESQrFWDTQ+Lw4wJ/xW/b8aMTt/nsWu1P" +
            "FXGFQMxTKLfsmv9d1mptaPKTF0A9gUrns823/sVkDONJwkdepKCewiatc4M14MgssLa4+2LBmwASQAIQCVsEggaf31P7xt8tHbry" +
            "FX09L1gsxZwJHH1C+Ed53ms0kOvGz8xWEQexteNFau4kIIueaAIQlkgvxF7GEylDDLFgY3IIIQzgniTZfF+cfCkQtHgqhjndAIsJ" +
            "JiSxHAUm40RQBvlW7gEgYua74+T6QIieoinzHlH/YYF8upqjO0BFEJ0Whi9OLY/mnbAAuwUNO2zs7XnP0TJKdCgr0TEKJPf1vDYz" +
            "P5zq5mWN1k2fHR77+1802m9pWPOAJ2gofyeETnodITgu9P/ghDBYkm87jrKQRKQEFe6tvRCNXxVAgovvuyFOdAHjrC4yu0hUimwj" +
            "C75Z7zL2us1a/2iHNlcOG3tL09gHImu3JhZ1ZraSqeITDVUgVlaFOLJXiHW9Qq7rEWJdBWKlAvUyc9cUP9c4mNm2YTcv99SzXjPQ" +
            "/56p9jOfCgqApPmfAZBYHr50vPnsf9o5ctxnh8c//LNG6+a5Dv4B4Nxq5QyP0J/nWs7M3QCRr25H0xLmLYD70vS/p/ueXYhIMHF8" +
            "Uhi8bSYDEgnqKfL6zBOFJ+2K8ptW+zfdzMipzilS8PiFPdU/mThxWO151dW+epEgUhM+k31CRCKy2PrrZvvqycaWZdXkj1kNIzHg" +
            "pLQSAHB1IZX5TMRYtM2CHPnkLPgMACBrWdOdiGrYZiDE4vNr4T+dWQ3e80BivvPrZutLd8ZJrhW6PCgAJ4bBySt8dcGw1nfnXS21" +
            "TOm45QcKjYVIUsGIjQmCGald4CUAqnA1BHWOQ74J1Kix5n8brfe/c9HAxTHpKRlDdr87TBwXqb8XgNBAofS67caMjRpznwAFedsR" +
            "dm5qupfkEWdXKuuubLXvLTKmPCyWsnJaGPx9yryryKlBDBmBd9wVJ9/Nu40yS3Sm871sMfN3xhs/HzFm64t6e/47EGKpZluf7rWK" +
            "CLuzAHqJjnhGrfont0XxX09/Fxx7csnKZed1H2/YvPWqqb7uYDZ+LcPoNfN6KUf8UITCJT4AEDMPf3Vs/C33xOno3p4j0Wl1C5Cf" +
            "leb4PUJUliu1crWvTj8y8H/nME89q2HNztjyzrzzEma2CWF8feC987k9tau/V29cUWDXdqMeF0tyZ0vMBgRSQ0KuXaHU/SPGPoJ5" +
            "4EQuADylFv4NE9I884Tu59pkPHJLFG+d7utvbEeXnl4JPjSV8sY96d4/+oU8/jDPqz2Uprm6Fe0LAuARakWySyw41Tx567mdxuqN" +
            "if7eusB7/VTKILrZkCuVes5ypd73mNYxADyvt/bm6WRwdM0nb2hHHxi1dtJ9kyhmisqZwZ4u60vuQcyrrkdTxRKsBkd6HpzvZXEg" +
            "ZABAZjVP2e8TXKpDIZYdG3hvfN1g73ffu2To0y/p63naYZ4qpMZPZTxnVStHvLiv+uNRbR7K65hODC+yvHWz1jcVGU8mABRDAMIy" +
            "a8sLU7XrogiFxJDHMyHyCyH3Jsnmu6LksxWIlUX7z08HIpapzZ8BAABNa/WNUfThqhSr8449U/theoRYe1o1+N0i48lDlYjOrVae" +
            "pST1WeSv8e3ceP2W5c23RPFv825Hlleio/N4dFzRbN95aaP5BpGZ6Hh5PteJ7QFXePKii2qVE6a7DccTmRj8T/b7vjiYjV8VgWRB" +
            "8YPQqfctQfxQIFI5U7K7ZIZuZCq075alBkDMjCYzj1hrHkl1+844Gf5Vs3Xr/4zVv/BvO0de9JldY8dsS+wVg1IdY5k158hmIyIB" +
            "ZmOYW+fXKv+8uKQWgbIrlsxTuuZtvkDfGdXgo78/2PebNwz2vffcarh2LsdFAI4J/UWLpTw33+p/9h0wTMkt7fiTeW7s9yfJtoR5" +
            "V66Mus4c2YDr59XCF+R4+/1SRnaJ2YcnCgH4dbN1CTG8qRyD7udEYPWUangRACxTyj8m8N66e5v73Q53/H8w/tN667uTPUMA8ARq" +
            "RTIds85XHJfWBUDMr7bHU4UANszRgroh7ocFLwAAWWuxPf/WPcEEwa8IcchyTz79/Fr4D28a7PvKny4e/PuX9vU847jAX1TdTy/O" +
            "aYwBi6RUz+2tnfPagd7rDKhpwXHeuhtJFNbZPvBIou8vMi6VLQwUggBhiVO7QNN2uhQWQzqZEHlKALqMGGsub7U+XBGip8hFeboQ" +
            "kzKEQqZNTct8czv+iQSJImNnZmvBeqVSz3xqrXI0MHttn1Z5qv+CWuXzbWM3Fkv/hxAEf1Tbezen+c2wVHklOrk9Oi5vtG65pt3+" +
            "i1CIVflHQWCCqZBYdlo12DArTcMdk3IwG78Wz/LKSmqYUIrnTbaqXdB4ptMO2OTMPEsB1C3bLdrEv2q17/n86NjrftVov3lIqvVF" +
            "xGwmGElceUlfz4a825hIGWLJTEKZWCuY2cTgLYY5OiEI/up3+nt+9JK+nqftr6/7TCEBXFCt/H4K1PPdSTkzswVGr21FP8szhoSZ" +
            "74qTz0mmaS+wdefIguAfE3i/l+f998eE7JLcWCA1PHlZEAO4M0631Znvz7Kn9n2u7l6oBMRJFf8tkoCLeiovVkTVqYg42XMIllnf" +
            "k6Rf3FsJigSQ5zN54ntRYlDcDwXIAjVRQovauYCZrQHaCzoI2oMDQgBQRE+ab06c3HNWO82KaGBAqlPW+t7vP7Va+adX9fd+5m1D" +
            "/f+0YaD/D1/QWzvv9Eqwco2nqgNCyP3VJ0sAPUKIJVJ6h3te7cJa9fg/Wjzw1Vf39/5GM4/kSaedMF7rEw2Oanv33XEypVTxvaFo" +
            "33XBU4EIUls0h83kPUsXCrKgGEKZCaApKoTcEyebbo/iT9SEWDtbWQACUClz4c/v0dTseihJv+qDluYeOxGYkFaFWH1mGLypXwgx" +
            "GxfVxVKoZ/fW3i6JqraASzgzLDF5DbYP3R7HhUzvMl+KuS3RYQA/Gm99edjo63wSg/myALJSAAbbQ6R3/tN7aqfnGYujOAez8WsJ" +
            "Rq8AIJhtORkAhBKGU64fw8Opbn233rjkunb0V71SHlkk68eDqB3pe68cEKLwPKMMsWQ26M7rLDhuw272SPQ/r6f2w5f197yyrAWl" +
            "6TAkpXdC6P+lBreIpj+n7xhM8i6jb3s4TXMZBWsGbm7H3w4lLc/rQQCAAhJL1wf+UJ4x7IsysksYnOp9BMLMjN8023/ng/qIeGpZ" +
            "AESoklz5ot6ei04Lw/caTN1gmQEyQPMn9cZ/7u05WUlUQeGDOC2rHawiIlVQiJkrGLBFy2jnGwveA4CQBTf7fM7jahtb2DaBhCL0" +
            "LlLyrKVKXrgOUDH7O+rMD9SNfahlzZYm87am5W0ta0cTRjux3DJgQ8hcu2tC9A8KcdgyJc9Y43u/3yvFQN3YbSNG3z3xPXPtE5FM" +
            "2Y5vStMrdcFFd0XFP+PU8tgiT5755qGBj4wb+wgTjGaONSPKekUj1syxBieakehsspJmv3OqGVqDtWFozWw0YDSz1sxWA8YwW81g" +
            "jc5PZjZg1pO4FRHyR9+KCqaGEoRlNrZg0D5irPllq/2x9WHwzqwN/MxnVhBIWS6WAQAAu4zRv2m1//G1A32vSSxvzzeWLFjUhNbh" +
            "vv+qF/f23PRfY+Mz2hFAATinWjn7jGr4oWFtcvlyPA4jILHo0UT/8FfN9s2FxkVU2AuxjBKdncboH4y3NrxxqO/e1NKUulTsSbdl" +
            "WIVoxQmh/4pfNJs3TFow6dgvGzZvvSq3B8BBbPxaXkkN0jJK3hSoJEGCS/Xg2WmMvnS8+Yljff+tAuTlqY0mImHBiSRUzqqGp/xv" +
            "o3VDkTEpgigaPnfrrwWoJgDBjM53mDVT1uq72Ds8Tud6Z1O2YwYiuaBa+U8C6L9H618v6z32h0fAKdXgxECIxakxw9Nt/dftapCw" +
            "3XFjO/5c3nFYAA8m6WNty9vyzGm6NfESVDmjGrzwzjj5Yt6xTMbu7JKcnz4DxB0TwL09RwO4vh1d97zeHppKJkZ3DiKJK+dWww/7" +
            "REOGbXuKbf+EZU4fifWlG1O9V9FGZn4wFQtO8hrvWYYpoyNKZzwowxNlLmAAumAZ7XxjwQsAACAAb6pfp8dN1WAY3DTM9U5qlxwQ" +
            "4oQhIU6X8EIhEHb7xovO6UwgcJYuBcuABkNbHo+Zd+3SeiuICgX+QKelB4llW7X58S1RfHWRbQFA0XpIIDM/CYiG1gbq9YopJJAC" +
            "ZX5DEhAE6hyfrJxr9+OuQ/gk22Rg97HsHk8LwDJrw9wyQFtnP5vM0E22W35Sb/3Jla32fXn3o6gYQmAJguESJhH3RMkjt0XxPx8X" +
            "+u8eM+ZOUVCc2C8EpQv2xgayHb8tiu/clKY/WCLl+RHbrQXMpIwF9KlV/6922eqDP6q3Cn/f98b5PZXjXtTXe/moNg91mrvm2g4z" +
            "rAB5EXjbvUn6/bjgjay0Eh2wLpqZcnsUP3hvnP7HGk/9XsR2c57PtZMmF61Q6llPrVa/+rNm65YiYzqYmU7QPxF5EBu/ZiUABVPu" +
            "OyU1eVPuJyJLyQCgbDwle/Bs1rrxm3b7z55Wq/5305oHc85duEpi1frAf1FxAaC4dwWIpLZo7DD6FynzmEfUo8AVJUSPAqoK1KME" +
            "qgKoSaJs3jjFXuuTvh0gQATLtp2yEOdUKx/dqe1DP2k0ryu6K1MhJCHOr1b+rm35sbz7IJj8FuPRG9rRrUXG0mKr743jTx8T+u/U" +
            "jNHpvp6ZrUeif63vPx9AuQJAwewSAmCydnj7FMrGjdW3RO2/PzkM3ztZe9096QpWIbDUYGrBf9f4L2Xs/Fmz9Yl9PVeBSBKFFvna" +
            "ke8WPkoyg83Gg3ChFhMblwEwv6BMUfLyzn0nCgKdXr31LNljOhsBiji0P3E8EL4QA/cn7e/el6TjRbenaOriyN7HlKmzmjGquyF7" +
            "N3KfSbLiMF+C+hlCSEKh0uKiGQDMJAxTKV4II9aa3zTb/35cGLxbZCUsM3o0BUFptqWUcGzVJvlFo/XXFw/23xpZ3sG5J1BZKYBk" +
            "UXtGrfYpC3rrj+vNa8oY4+PvAFxYqx7/qv6en6Vsd1lwXHT1vyLkoQ8k6Rd+3mz9ouj4yijRYWJiUGEBYNRac0Wz9Q9/ODTw5shy" +
            "rsyUCVkAq9eH3gt/3sQtMxVBKgChIJHuzhpyAAe38Wtm9FoMJghT0op7GV14ss8CpuxsjIQZN0fxz5/bW/NbObtydwIYFQqxNCCi" +
            "uFjL4sJiiWIKR6y54ZKRsXdu05PXRQ9IIVd5avAo3z/11Erwx4dIdWHE9jELTnMLAURCs216EP3P6ql++uE0vejuOBkptjf753Df" +
            "W7zS854/bk2ubjrdLI4tqf7NiJncRX6qRJb5pnb8jdOrlQ+OaD2c71iyDUBDp4XBob+N4keLjGciRbNLdvuC7CdTJmLma5rx186s" +
            "Vv5lKpl0E+KPKXdv6GaebEvNlXfsp7uZJCJi9vJeggRDWKa0rAwARRALocxnb2gUL6OdTyx8AQAEQVALapayF5jZ1oRc80iSfv03" +
            "zejSMrY5mT/CQoQAazhf67kuClToe9IxqynsAdDljjh5+NYo+uDJYfj+EaNnNAtAgIRmKpwB0OWmKL7rzDj51Frf+4MWmwfzbKNb" +
            "Nw5C7IEGn9VT+dwiKT7w3fHmNxq2QB+vDv1SiKfXqk97Tk/1u5bRzNOiaCLMbBVErW7Ngze0o/8cLThhAgBZQomOAAkLpLaE9jT3" +
            "xemmu+P4k0d6/htabB7JmwVgQc3Vvveic6qVr13VahcyMt0bJ1WCQ/9m6aLNW7TeaSzaGraZMjUtbFMzWimjZZibKdAysG3D1NZs" +
            "I43spwDJh1N9zWX15jWlzG7mCQvZ+PWSlcte1n28YfPWb0/39WWJH2CYUkoAShAkQBAMTouWnk3GuLGtEW0e6qQJT/v+kAWQsAGh" +
            "91BPVh9MdO4WbmWIJQDAgOgRItyGyQWAUWPNqEl23hYlP7203rzsjEpw5Ev6e77cS+LoFtvN+e/DBA1brwix4sV9tQ8+uDN9RzKD" +
            "qc49gsQZleBFKXMyldZzk0FMQd2a269pRV8tOh4DYGOqN7WMHc1TVtIVj6uSVp1cCZ7z2yh/ScKelJBd0jVF3ec+MYBHdLpzS5J+" +
            "f1CpMyy41JaGndX/oM12029a7c/s7/kdQ1i/yFllCaYsM1g1m87XM4AuwUdrPrHgBQAAJLMSgAWVqrgn3eBCM7euabU/+mCaNsrY" +
            "rgJ5C2wRZ68UTUMq6jAsOg7AXNIBHbPWXtuKvnhcELxHgiqWEecx8ZkKBMDkTAObjGFj9aX1xgf+cHDghR6J/rzBdddMyoDbPkTv" +
            "WZXwwys87+zrW9F//rrZujNPYNYrhFjjq0XP7q39+Ulh8O5RbR4qvvKfUZVi1T3t5H0/b7RuLLotIBOlCm+EM2+KMkpTdhqjr21F" +
            "nzp2MHg7bD5/CiISBtzugTj2+NB/zlWt9r8VHdfeaFpGwjzczcLyCb2A6GWABKNTwUWCCEoAioglmBQBqkeKnt5W9LHLCdccIJdI" +
            "ACVmlTCVJnZOhYnBf/f36YoAikoVP4pnAKD4ZyEAlXkAlP9ZGGY7bOxNSz3xFMvIJRATw/pCLF4s1aIHUUQAmH2xJGLmX7ei+x5J" +
            "9QWvHej72JGB9+ZRY+6UOUSATNCG1eDWSqWe88Le2rO+Nd746fR3YmoMSRmcVg0+HFn7aO70f0DEzGOaWS9X0gdAmmHNBD8mDUy5" +
            "X+QjqW7f0Ir+4uxa5eMtto9MdzzMbD1BQ8uVOj8guqRIRslEVOHsEupmRO33MDSsNVe34394Rb93dd3Ygn5De4wiMw32d2pz429a" +
            "0QP7e74ECUmkCtTcZy2GSzIgVdm9uBBdEaRPysMDQbt3rbuHE0uLGQBPSFi2YGs5q97mrGxSW2KN7F5nmaGRiR3WEuxE3wQCoC1K" +
            "m0PPBxa8AJCZAJLCAhYAuuptjxCrftlsvfFnjdb1ZW27jBKAuYYJAgwUTUPKav7yHw3uXAy5RAeT26LkoVuj+EOnVcIPjRh9Z1ml" +
            "JHtCAHTOCd7euCVKtl3ebL3h+b21nximluV8KZTdlDbNtilA3lpfvvYQVT3vhND7/oOJvuKBJL1jS6rHxqyd9Bz3CegVQvUJGSxT" +
            "culp1fDVJ4fB34Kgdml9JwGF2hYCmTdFj5BrH0v1Ty+rtz5VVrq5KiF7SQCKiXUZAgAA3BsnDzyYJP+9UqkXtdluye0FQFQ/0vde" +
            "c2ol+PaN7XhLGWObyL7EEwKYCQZAt3Q6NkDnCGWHSRhe2QC2FM81mV+UYfxaZlbJbFKG5w2IyTClZex4WWKMpZkRYxjgiHkHMfl5" +
            "N28Bq8BhSMXajc2lWLIx1e3/Hh3/04sH+v3DA3Vx3Zh782QCdMzZ4oDE0pND/21Xt+Qvt2hT6n0XyCbuxwT++l4hlw5bfXfeeUMK" +
            "Wz9EqvP/cunQToGuD1PnJ1gby5EhbmlLbQ3btEBTW7Q0uKGBVmpty4DaBradWmqCmAeEPC62vCNXMgcRjKV2jxCHnVEJj7iypOyx" +
            "or4oAhAWZMwU5n4pA3dE8a0v6O3ZntdgczK6gW8Mu+XWdvqVqbwm60JS5JpIgrOy11L2QRIK+3wIUFBnvu8Ho+Ov2JzqhyuCQgVS" +
            "iuBJIk+BPEXwFJGvAE8RBZIQKJCviAJFHEgSoQSHHomKJIQeqKKAihRUkUDVA6pSiJoHrimIqiL0KhI1KQ6MznldDggBQAJB93cG" +
            "25kKomaCbsuUQSnXXd9qv/9bY40vlJmOqrpGNwuY7mW7aE2mmoZZ5GSIzIzJlKk01a21v23HXzvW9/9UQtTsFF1gpwsRoLm8DIBu" +
            "N4ZfNFpXrPa8/3t04L0jBnL7ATxupsRpzNgZQCw9IQjfuy7gt+zU5spho28fs7yxYez2iHm8uy8eUViTYskSIY9e43mvPMSTpyVg" +
            "3TJ2owHHZZRVdM2JIuZdv2y233dXUl5tpyIq3Pc6E6YoLet7uUWb+PpW9Mm1A32vjSxvzbMNIhIaXB+Q8vQTwuCiG9vxl0oa3m4K" +
            "iycEZdiW0t5oPiFRQtkXd8XOhZUbUYb4ASYFwJQhfpRW4pOtWJX+WUiQ8IBC7dEAQBJVil7Linr0AB2xJGfmysZUt747Xv/zPxjq" +
            "P8MnsSh/yRghAe9c5Mlznt1bffXnR+qlGtoBwJCS3hnV8C0tY0eLbEcQKQNuj5h9eAgwAGJIkJJAvyfRz6Asw0oIITJTaNERoslY" +
            "NFPYusgReBIgmDjul2L9Mb7/9LIEgMLZJQTBwJTbog4bG90YRe8/uxJ+vGntw2VldnoCvZsTc+kvmlMz3JQgQQXiPLG79XVJmRil" +
            "eKKQSqzddVec3LUp1bNiyteJMxewe8HkLHgBwAKImEcjy9sssxZEKm891GzTdfMckPKIq1vtd391tP6ve1vlzIsk+AtrDefJECAY" +
            "QNE0pDLEEM4E3lKP6E3t6MFTKsE/nV4JPzJm7N1lbrsLAdAoL32p66M/Yq35n/H6h9842H/Eck8+MwGGi5x/3dcZ2HaL8YgAeUs9" +
            "8bRDVfjCzL2Zdnfl6I7DMpAyJwnzrhFr7p3QCqqU4J+IZI8Qh17RbG3430aztOwcoJwSHQEShqHLKk0BgLvj9LbNafqDxUqcE1ve" +
            "mTcLICU7ut7333hc4F+6P8Oi6VLU30QQhAXFC/zy+CQUFfM6AXZnlcxqCcCGzVu/XYIHQOFznlCe+FFWiQ8zl9KWcE98AVUVYoUl" +
            "TvJvna2AqBU9H8so38hE+vxiye1xsvPH9eYbLh7su36XtjnboWbeNgShjvT9V67zve/em6S5trU3VnlqyTrf/4NRa+6bi7nuxAwr" +
            "g6xH/O4MK9qdlZuLzj3XW+LJU4akUMPGFl4TK5pdQrsD4akJAHVr7Y2t+IdPrVb/o0VGFA0dGVn3odhi571x+p2plkYogiQCyEJ0" +
            "Pq/pQRAgGDNF4WO/4ynBnwYEYcHslXC9mCoMlOOCOM+Y90Hy/mhYa786Vv/MV8fqF25OzaWWkRCR5M4ZxzNgnJOXrk8BMywzW1+I" +
            "wVCIVT8ab77kv0bqHyvqwjoZChQcIBNcNgXTkFRBMYSoU2td8kSsxcw3taNvNo3dpCBqM/GdzdrYcKmrnd2DsDnV0f+M1d8xou1t" +
            "CtTbresvsm0iEkQkmGA0Y7QNu7lu7b1j1tw7Ysy9w51/I8bcO2bNvS22D3e6eBRuxdkl2wdCv5BHXd+O/uqbY+Wv5JTTpQMCxKV2" +
            "CXsoTZs3teN/C0guLuaMjdElnrzghDA4b/+vmB5FxRMClC35nJgPqILdUoDHs0pm+96xYfPWb3f/5Xl99p0ohkC3C0ApJoBlmPAK" +
            "S+V4fOxJn5C1RUqebyxy1+4TSIA5SQp2mSmlfKMEseSGdnzzb9vRB/ukOsbuo+/7viAikYJ3LpHy/HNqlRfmHctk9Aii44Lg6QCA" +
            "A7D5CRGJlFFfrMRpJ4XB0WVss6gwSF1j0Gmcg1t0uvOeKP6sD7G4yHsDAJgREC3Zbsyvf91s/3KqL5MFS5AIEMzQZXUgKcOktSPQ" +
            "Tjkbw7F3FrwAAABNa/nKZvv+f9458p4Pbh8+5ftjzVc+GpsfKVBvhcQKD9RPDA/gOREEmNmCYbOTiS0RZJ9Qx+xM7dWf2jW6+hvj" +
            "9e81Sl7576LogBEAUNQFWYH8IseCH78Yls717fj+O+PkE1UpVs3A5jseADMX7NwZJ8NfH6v/7qi1t0umShkiwFzSHfuQksfc3I7/" +
            "/quj4/9Ut+XvjywnK2VG0rXviJPrt6b6Fx6oP+9nycw2sTx8Yui/9Ujf6y1zfJJQ6HwmEHTBziLzEVXQ6wQABJGfsK0Pa7OgTI/K" +
            "Ej9AVErAXVI2hrBMeibu4ys8dXhFCD9PB4AuRFAaHEXMrSJjKcmvqLBYsssYfVUz+mxibUMiv69B1g0F+khPvWKd7/Xn3c6eLFeq" +
            "9+QweE/T2scWQqZrHizZdp+QJ631vXPK2F7R7JLMh2N6nTi2apPcGMef7ZFiqIQFEWmA9v1R+qOdxkxZlFIoVvrQzYYqywumLJNW" +
            "pnLacR/sLPgSgD3ZZYz+WbN1y8+arXctkuI9RwfB6mMC78JjA/9NS6Q6iwFoyy1NtqEtmkxIyy4ZYIYFMbpeBLu3zYwKiRXDxl7/" +
            "7cbYi3/bju+pz1Dg30UR/AOhC4AFrCmoQsoSxJAi6YX7otOT+TtHB94fZN0gbLNU91gQNGY22Lk5irfqEf7dV/X3/OciqU7ThKjb" +
            "nn0hTVSy9E0Sg0quu6kdf+QrY+N/t6uENMTJKJqVAnQ7PJS/Wnt3nIzcHsf//vSe6tem0tN40rERiQS8c4XnPef4MDj9/iT9RVnj" +
            "K1rSQwAskCz8q+MTKep1AgCRtZtWeeq5f7xoYKAFfswwawOKDNtIM8WaOdbgxDA6j5Fq5kQzUg1ODXPaeaw1w2hmrQFjmI1mthrI" +
            "fmaO45nb+OOu40+4YxGmPtMrRfx4vKSmMNlnUXhDWf1xyRPe5UoGp4X+HzaNaRRJUSZiL2He1TTFWp6VUb5RllhyRxRvujGK339e" +
            "tfKx4Zwteidc+55/WiV8+r1J+p2CwwIAHOn7xy725Imj+6rbX+gwYMCtZZ46c5Wnvly01rtodonIzPCmLSw9kKR3b0/NzYEQS0zO" +
            "loDMbAMSy7Zofen17ejy6by2aAYAExODNJeVAVBClg8RSzvNbAzH5BxwAsBEdhmrr221H7ixHT3oET6/RKrqGl8dvtpXp65S3kUr" +
            "PPXcXikXc9YTAqbjemqJI8uUZqu9rJnQmZN0Tv9OHwvuPCLenUmRBfwAwAQLxIbRzkpwwA+l+n9+1Wx99r443Rnx7NgrK1BQNHCe" +
            "DxCxNQXT3RQQFpmMCULHjGlmuLrVvv+kwP/MKdXw7zXjwbK3P5MZAF1uj5Od0Wj991/Z3/uPK5R6LlPWeWCh+XL0K3nELxvtt3xr" +
            "rP7ZEVt+aU6XolkpQKfmFDNj2HZnlPz65NC/rirkKs22ntcLILF2/JQweMdv29E1ZRn3KBQXT0zOFN/5TBleJxacBkIsOSKQryUg" +
            "EOi4SROUICiRmUuBkN0Edz9GJjYCk4eUjCe2acocxxmakTBzZIC2Zm4AEC3Lj3x1rP7qm6N4ykaUsgTxgyhrA1iGcF7GZ0EgYbNO" +
            "bKVybq1ywerAf13T2geKmJQpprBu7IOj1hRqXTyfxJImM98cxd89uRL8pYSocc4MiU6L29ZRofeKNW3104eT/G0SAWCZkv760H9p" +
            "bDlZKPfUPGRlADyyTMpnrAv8dZtSfUuR7RXOLmEIi+kHnZuTdPyWOPrXp9VqXxgzOldLQCISkih8MEm/N9324KpgjCc6GTVlBdt5" +
            "2ms+Ce5eDxe6u9ncc0ALAAA6faCYIwbXbdrYlKa3XdemO6pCfKVC5A1I2XuIkisWKblmQIjVfUKs7ZViTQW0zBe0OCBaJIh6ZOfE" +
            "zczoOGHmSIMjw6injLrJHjc1bIuZUsuEUWvu3qzT39wTpdfdHcc75iKXMiQa8EEiBtXAsBasMUmPy/lMZ6XOFq1DUqDAFvTymEln" +
            "bAvg5jj+7lGB/1pPiCUmZ8A1GZkHwMynOxOA+5O0/vGdI297dX/vm06pBH/OhFydAWabri+HAg1+b6zxrB/Xmz9rzfBNpowSnawE" +
            "YGaEqVuieOtpSfj5syvq4waUa/JKRCICb13tey87LgiO25TqKTkY7w9FxcQTAmAPwBKAMoxfO+crp+AJmR/8eEPlmYQABar6hH6a" +
            "5tJ0SUavgku6zssSunx0vGdKzTx7Tk/tjAuqlU+kzDvAbJDz+szMVknRN2LNfSPGFPIAmO5n1yPkBxrW/J+JfytTLLkjijfeHiUf" +
            "PbMS/uNIgSyACLz1MM9/9clh+LmHk8bPi4xpje+tWOd7b4+sfXQh3FOLYMFxv1THrPHUGQAKCgCFA8/MBHCaClWLme+J0l8+pcZJ" +
            "npaA2ZyEhnYY86tbonja2XNFMwCyYBvT3u+9UUqXFkAwuLSuRwczB7wAsCcpgNSybVhjAaQbU90CsK1CdHMoSFRJqIqgoEIUVISo" +
            "VATVAqJqQKLiE6oKVBECghgEQKTM7Zi5ETOadWtHRowZHjamuW2e1E4+pvVtd8XJpw1sW0JUvKzXZS3rdUk1JVCVQE1C1DzBNcEU" +
            "SkGhBCkCdjuuU2ddZ2+rOtnPx1d2eMJc0WZ/18zQlllbQIOgmWEYsI+bjLDOEicmudgwuKgTqRIImIsJAIbKX4mZyG9a0QOnVMKv" +
            "nBT474soX8C1NzRmfrWze2hazHzJ6PhnLkwrVz6rt/av/SSOMcTt+bRqsWddXp+Ux2xO0u9+c7z5llujeNusZOgQgqL31kwgm5nv" +
            "pQVwZ5Rcvt737w6IFmnkK01hZquZo9MrwTtujqI/3FrC9TE7dsUwdACaAB4gxq+cw/hVEYKi50GnO0QpXi8KxXwqgKzG3oASXcIk" +
            "fLlSwXN6K68+KQzf7REtju3/Z++94+S6yvv/z3POuWVmtqmvrJXlKkvuDXcDBhuCgRBaaCGASCMBUkgj3yQkfJP8EhJS+AKhJCIU" +
            "EwiYYLrBxCY24N6LLFmWJa2kVds65bZznt8fd2a1WlR2597dmVmd9+slz854986Zdud8nvJ5zFCWUalEJCQIexL9SNlke+YlkXf8" +
            "30rpEvKDjcupQYA8gyVlw/x4EH7rXM/5YwkqcJMtdKkHFEfrPfcX71Xqx7uTpKlqApeAtZ57tSdEV6CTwU4ad90URKgZMzzgOC86" +
            "w3W+/EwUTzR7qKyGsaIuOps5xnNxvPvpIPrIWa77m1XWO2b7/VkgufzesPLFx4Jo/2zvuxFUq++rm0GAofMKPuZl0moM5sQU9UTj" +
            "hAsAHI0aM9c06xEYDaBpQ5x2QgL45kTlrm9OVO6aye9KIiiAFBGptN5TKIKQRKL+s1REUhGkBClFUIpIKZCjCI4iciTSS0XwFMhV" +
            "RJ4EPAXylKhfAkWVBhl8CS44QhQUuCCFKDpAlwAVlUgDFBIoKUFLXEGZygsBoFfI0/uk9B1DaxulqLoegEirUDnRQMLECZj0EQIT" +
            "gtP+wjk98TxYC24+xVGvLQgxkGcVQJIx+NEMd1RqTz5QC3/uNT3dv3RJ0f1TRaJbgyutDATUjThF4/4lU4EEe9+bqLzqtnL1O3PV" +
            "738kZE4tOib1AJiT9+UDtWDrxQXvy+d77vs1qKnyfSISFTY7z/Tct53luX83lNSeyrqutAKg+Yc8X1Ux882JbPyaR0sNADB+xoqg" +
            "KRSRazIeJTEceER9Kx3VgzgZFwRM8UtgzUefj1sgouVKFdY4avUZrvuC1Z560TIhrxAEN2QzlEVEMmAkqHtc662DcZJ5XrsCnJm+" +
            "2GWj//xIFQAAhAHpvN7/j9TCzRf7/ifOL3h/MpahCqDCZucZnvur5/nev+0uN1cBdZrrLFrrqjcEbA408/edBgEiYR4ZcNSrT3Gd" +
            "Dz0TxQ83eyyV0TAWGUTnUKKjp8PolvN97/ereuYFTcwwikT3SKIffSJozjtH5tECkCbt8qoAyMXok2nu9+EnAjYAsICZTeqk3iqB" +
            "qD4qoYlDzAkCgCJAgmims0+Pxo+rtU/uiOM7GOkmWRFcBfIkwVdEngJ8SVRwCAUJKkhCwSEUFERBgotQ4JB5Yq5Lj35aDZ69pODf" +
            "cmnB/5uEKTDMkQESUw9MmEbQAmwwi3aOpEX9zhPGmM+Ojn3u9or66vWl0i9dXPD+1CFaFDEOMnE4H8GARrafiATSsjgG2AgWpQeC" +
            "8K+/V678x1CchPNdVqYIftaqFGCyNWVOCJnxdBB973RXvVWBCkxNimZmnYCTKwr+bzwWhO/LOt85j+BJY4b1QuJENn7NKfiRW0tN" +
            "HlUqNebnznCdt//xssV/VG+HO8yvKDZU0TAVDVQSg2oMrmhGwEBowCyJXB+0rCTEKUJwIWYe08y1LJl/AAAzSlKsur8W/cFzUbw3" +
            "48NMA3qzeLKOIP5TP5T0tcvlAzBqjH4qjL5+luf8pkwra5rbEzFrgHGe57zxwZp8ZL/Wsz7vrHW9805ynFdOGLOlXaro5hoDjl0i" +
            "/2TlXOaCHo6afFmzt4uRAFHTQviZKH5iRxx/Z7ESlyaM0Zn8DYNNl5CrfhLU/vbRINzZzP1mnULCqdjOLduuiJyshyJQYwygJSM2" +
            "AGBpawwaNt3ZxL8AcG8t2HFvDTvyWNdcc2eltnFCm50eUTcRuw6ELwUKDqig0jaOQtrGgWJaOcFdCqIoBEoOqEsABUXkC4IvQFis" +
            "JESLx37uiJPqxtGxT327LD9zZcG/+opC4U9XuOrFmjmKYEa1wQQDMYMzTw2YOomDGJJADgBoRsUw4gC8/7Fa9Mk7KtVvDSVJy5zg" +
            "FZGHPAIATZYnzpS7a7VHzy943zzTc94ZGnOgWTOjsjHb1vvee89w3Q/fWwsyfRYVodBs8CR9f6RRoKxziduNE9n4VQKeyeFzYJDX" +
            "FIDsFQmC4MbgsTGjf3YSB6PuQkxKAL2ORK8PIpEaEwtMZvjZGOJQG66BKIfza2qWakB4LAi/NayzG6XmESzhtFc71/P5A7Xg4YsK" +
            "3hdPd51fqRj9bLPnvooxW9f73u+e7YX/9qNqbdNs/n6plOpUT11vGEGzng2GESmiRR7RMgLAM6h6ZACt9IpKqyf0vjM857Wnes5/" +
            "PR1Go80cJ6s5KBGE5ubHSz4VRiNbo/irq53ijaMmGZ7Je0hClGrGHHgiiG4Nmkx+KYKT5dUTqaeGzktsy3xaoupBPmsCmBUbALBM" +
            "snGg/42NnzcMDn2plWvJm07aDQsAjwTh3keC8AvN/L0CUG/jQNq6QeQRyQNat0Vry95Ex98pV+74Qbn6o9Wu03ee7115pqdee6py" +
            "31iQVJw+kSNhCusVD8mhaoc0TCCmTOAQqUu5IEAQQRBIxsxjAfhAbHgkBsq74/h/H6pFtzxYC3a0g/17fTJF5qVoMzdzwhtMGDZb" +
            "oui7J7vyVc2YGU3CrDXYXF3yf2VTGP3FeIYxqD5Rn2FuykvAgI1PAqHhcsvLnHJG5lRV0kqaNX6t+x9k/zwx59JSowieQbYZ4LOF" +
            "AGZKi/qmP4Q8M8clKU5/uFb7syeCMHP5P5DTRBSk3x15SoP9Wsebwuhraxz1ZpqsHps9zKyFIHFBwXvto0H4t7OZLrPec08/xVGv" +
            "DQ3vb0yhmuV9G4/EsgNJcvf2RH83Zq66RKXjVT06JLokoSRBRYdQUkRdMu0s8RXBFSAQpXuWqV5RDQQBoWFMaLMzgploxgU+YR4d" +
            "cNRLVjtqTbMBgNlWlxwJw4izHGNLGN91UUFvFhCF402VYGbTI+Wah2u1DzwZhk1PhJIgN9P+IhXbcW4eADmZtKbjuC1ZsQGAE5iN" +
            "A/3XTLk6MO3/vXGhBQE6hay7xQRAwlxPCE9m0NpKEEQMRGDeFEYj26P4u0Uhvl8kevcKRy452XHWLZPyrF4hz+hRtLZHijNdomWS" +
            "RNEhuIIInJYKGANTToBazDxSZb0r0nwwBioxYzRmLo9q8+xQkjy2JYqfbHbzMJe4hB4CKWKWRzXAPA4MwNDcTado8ONK8ONzPO9H" +
            "qx318zGbsQxVAFvP9/0/O9WtffSRINzXzFpWKOn2SbnWALM2ymRm0y3kaU8H0S1Ph3FmL4J2I6+qkpbThPFrHkavQL0CIOtBAAiQ" +
            "ZxbCazEFZjaeoKUVbbbdXql9Ii/PlLyCJXPh03NvNfjxeZ77zVWOenXAZrDpc5/WW8/3vT8/03M/P5sKqDM955puIU+rstlBTVby" +
            "9Uix4nvl8J9uGa/8qJm/JxyWXCBJRApEiiAUkVCAUERSEkkFSEWkEubkTM89/7Ki//5eEus0eNYeMswwGozTXfXCe4V4rJmgcdbq" +
            "EgYEKJu55GNhsPXauHDbpQX/N6ts6kGTI49MlQQoIjwWxF/PUl2jCMpgspJj1tQn5eTZApA5EDPX47hPJGwA4ATlWOJ/yu/YIIBl" +
            "zkkNOHVyEEh2JsngY0G0q0B0uy9IFkm4RUG+J4TnEjyfyHeJivVMAqH+xRQzh1VjJsqGJyrG1A4mujKbDEurGNG8ZXeSfA8ErYCi" +
            "BBXlFANMKVCSTEUlyK+X+U6ZzJFuIHqkQEmIZTTl+ZgLDmqdbI/i76905HXIkAkDs2Ywri75b30miv6x0oR7+FrXPaVXiDMTRjCb" +
            "nQ0zjAA5IHJvmZh4z3NxXJ3tfbc7CijkUVXSShjpZAs9S0GoQJ7JwetEp1mvrIeBQ1RYEMGYOsxsHBK9xPBvmShf/3gQ5WZIJwh+" +
            "HsGSJC3VzpVdSRI8E8VfP8mRL89y7jPgWBG5Fxa8n38qjD4+MQMxe5bn9A046kUxzHizfjkCojChzejWMH6imXUD6QOOAcRpcmHG" +
            "mvCJMLr9FFc9f4XvXVfW5pnZrp+IRNXwrrNc/+0nOcHnxsNoZLZrz1pdQgTojJNBxjSbjx4cfU9J0O+KQ4GTRrBkirk2KZfgAkSP" +
            "B81n/4G0AgAZckqpBwBymYgC5GLGCGBux3GfSNgAgMViaStCZg6ZNQw0oCMAmSdAtCMCwOdGx/8TwH8e7f/X2zhIEZGcMpmjkXGR" +
            "RNIjcka0LtfM3Jca31mtffcs333TSilfAgBpKSi5RwpMHGtkKAC8pKv0D/dXw6804wVwpudeW5R0sgFHs8lsMNgsVs7pXx8vv/yR" +
            "WnPGSu2OJPJ1m1X8NEVqeDqrTZ4CiiaHx845iUhJnEuLT6thhmGw8QUtBxg/LAdv+lG5+kieO3AHws8jWMKUT/BmOvfUgh+s95z/" +
            "XebIa0LDTfugTGi97VLf++ufurUvz2S02/mef1W/UtclhpuaCMTMpiTFqkdrwV/uSfTobP8+D/bE+qF1Lo83GzxJ2EyscJwLB5Q6" +
            "eVMzAYCM1SUECM7BaHfCGDNhMKu2tSxRfUVwswZEDXPCOX2gFJOfdZMiQCoAj4zk4DtyomMDABaLxdICjvdF2DDAjMBtM5ljZ5zU" +
            "/mLvwddPDUwoAsnDS0GlIkrLQeuloIog6+NCVToulFSPFMtGtB6Vs3xQEsBKR16hQF0xm7GZGmIxs+kS8rTHg/ATt5er319w9v91" +
            "HEIhNfVq9UqyYYBEz9L8SgnyQcj02BmAJuTiAeBA+HkEJFoJMxsQyRLJ0yrGbL6zWnvff4+Vv593tDGvYIlhxHPx1t8axRPPxcm3" +
            "lzjyqixeCgYcekL2XFzwX7o1jG+qHuM93iOEONlVzyfAY+KJpgq5CfBJqEeD6GsHtW7Je/GZKH7ggoJ3f48Q52jwxOzbGAg1Y4Kz" +
            "C84rHwrEE7NtO1E5VJfU24Lm/aya5Q4lkUcZKgAIwIUF/4GbRicyrOIQSsDLGkuoarPzNNd57W8u6l1UAe8zjDgBh5o5Shhhwhwl" +
            "QJQwx5oRJeA4YY4TRpKAk4SRaOYkAXTCrBNmU//ZaAYnYHNozGoaCT7aEzinJZfzgA0AnKBsGBy6a0obwCCO0AZgy/8tFst0GEDM" +
            "QHx4YGLeWO95S4tEKzVzMNONeN213IvYjH9tbOL9B1q0EZ4PiiT6XYg+ArMBEjCMSYXVjEeGtgMMjmc7zUCCfOZsQTICTFbDrwYK" +
            "8Ds1GNMoN/dI9AtA7IqTm79frvzZT6rB1rm4v7yCJSYd7Tknz/jd1eDrp3vu6/uEOC+LD8q41tsuLxY+9JNK7Rtbonj8aL97YcE7" +
            "c7mUV2jGBAOGaPb9/4pFaThOtm6N4m2z/du8eDQIdl3X5T+2VLhX1JgnZmtkSARRM2bPetd9z1IpP3pQm9HZ/L3Mobokr8kg84kC" +
            "nCyfKUH0KgD4+5XLrt8wOPS9rOuRlN2kNYGp9Ap5zvKCvEYQ+URQAiQOVR+mLRtTqxGBI4fOGKmdNNd/NnWxr5kjwxxooJYwVzVQ" +
            "iZnLmlEBIMqst31hZOK9z8XJrD2I2gkbADiB2TA4dNfU6wt5CoDFYlkYnO27V3gk+g0hmek2kgHTK+Wpnx8dv2hLFI/O5fpazTNR" +
            "/J2q4b2CICVxQUIU0nGhVHCALkUoCoiSQ1xSECUpuCBZFIWAL0FCAFOcvY+9eUovD22gmHFoM5XennA948JAAuKE09L+YwYmOJ0A" +
            "EJtZposkuHCMhM2MMKnpWC5ZZCmowEw/48bfrjDDAAwFUfKEWMYEsTtKvrU5jL50a7n633MZOMspWGI08gneHIknwujA7ii5vc93" +
            "z8taBdBDdOqFvnfNzjj57tHGvJ3rez/fLcW6BDxGaK78vyDF6jsrtbePtHAKUMzAvsQ8dKrCWLNtAAYcdkt16hrXOX1LFD8wmw95" +
            "HtUlhk3H9Z1LIg9oPuhrmG8RRK963559P8hjPQrZTVqJSDA4DIChyS+cuST9LnQ9osUAFjuEPqVVj8xxokqrsAEAyyRW9Fsslnbn" +
            "DM95lSPQM9NNDTObEslT7qkFf/jTavBoJ40EnS0CwJfHJr4O4Osz+X2J1G1aAQ2fCaGIqO7oLRSRkIBqmFQpUKOlQ8m0pcNRRI4C" +
            "XEXkSCK3/rOvCJ4CeYrgSZCvBHwF8iWo6Ig0MCHBBUeIYsMA0xHoEkDJFfAkqGhmubtb4cgrlyq5MmGsPFpggsGNbF5imBMDJCAk" +
            "htkApBWRy3Xn7KwooDDbUYbzCQMGzBAgRwl0O0L0eSB3WOvN24LoY9uT5PaHauGdzxwjS50XKodgCTOMzqFX+1jcU6vdtNqVL+8i" +
            "uSaBqTRfBWC2X1PyP3x3Lbh9Z5z8jDv+Ga7TvUzKS5gRMZoz/yMi4YDwcC26dWIePGKOxaYwunOd5z7VDXGWAddmW82QTlEwwxcU" +
            "/Lc8UAsfmU07Q9bqEsMwBjQnrSVziSLyOUPbIAO4u1I7dbaB2GOtR+dg0tpSmLSBCTW39vOUBzYAYLFYLJaOYJVSXg+J0wmHSpSP" +
            "9fuN0v8xY5762tjER8pNjJDqJGb74DQAzYwQaLRztMXzI5COwpqtkrtptPyabiF6BUGqNBiRBigIrgK5kshTgK9AnhKTAQpfEPkO" +
            "oSAZxZKUA6Pa7DY5zL5eptTVy5VcNXWO1nECE8YwEjASBicaSNKsOGlmJGkwgQ3X52AfLQjGDEPEol67QcQQAuQSQQmCI5mKIg3I" +
            "CIcIFWOi/Ym+Y3cS3rEv0Y/tjJMnt4bRzn1az5tVhswnWGLyGuF4NO6rhTtf0FW8u0vJNdmqAEytV6p15/vehUNJ8tPp6vJ5Rf/6" +
            "XiHWa+KguSFugASVdkXJD3fEcW7TGprloVq44yXF0uAiFxdEzLVmHlMIPrjec353kRQfOKj1jBvTFeCbjNUlSU6TQeYTBXhZ22oM" +
            "IbepGvWAREcHAOrn6mS27WntiA0AdCgbB/qv3DA49NNWr8NisVjmi3N871xF1AOAZ7r5Lgqx+rPDo9fuSVpXAmuZHQazT8ETgIeD" +
            "cC+AvXOwpKb495Gxl5QEFSVINgwwFciRlFZM1KslXEXw0uoJ8hXBV/VAhSTyJcF3QAVJKDmEgkorJ4pSiKIDlBSoqAjdkqgogIIk" +
            "KioBl5lgiA0zkoR4PDRmX01jb43NngnNz00Ys2PC6N0HE7NjwpjRUW3G9mk9MaJ1S4xGlaAiM5ImtS6ARgUAormWafdWg3/v75Ev" +
            "8JiWGnDY/EQAs/2FJf8f7q0GL9w/JdjiE9FprnOjQ9TL4HD2pnmT5f+rbguCX64YbrljesyMvTq5fxnEtU0HTjh9HOs894IdcXJX" +
            "NMMYnRJUQIbqEkqLAOLZTiVpNYLIB8M0+5ma9EPJaT0KXESHeqJMxTBpzTYAYGkBGwf6r2xc2iCAxWI5UTjHc16liAszyR4xs/EE" +
            "Lf1hufqmR2rhrnlYnqWFtOOe8qkwGgYwPNf3Q0g3c1PGhU6ODpWpQRZR3bLagDlmmJBZB8aYWc0km0NWKPn85UqumRr4aVRGHPo5" +
            "rZowU/5f2sqBiMGJJ6gIgOa6M/h/K7VNLygWH1+u6PlZqwCWKHXVub679s5K7YlGavSygn9mD4kzkZqRN13+DwAP1YJ7juYxMN88" +
            "Hoa3nuE6bygKGjDgeLaPi4hEYHjPhb674cfV2k8jPbPAhkzHgzYt2JhhNKjjTAAdwM/+uDnmHKqhAECR8DvJE+VoMCHJo0Ks1dgA" +
            "QAeyYXDop1b8WyyWE4kiEa1x3VcLYpVuII4eBGiMLhuKzQ+/MV7+2kId+WexAPXJHABi5nqHQeftTT96YPQyXwhPpZ4TSqYVE+pQ" +
            "G0fqLyHrFROKyVUCniTyHMCThIIvxJKhJNmq52Fvfl9Q+8TrervfViASBofaOdLgxMwMMAlkapp3vqhU+usHauFrxustSs8rFjYU" +
            "BK1kgm7G/A8ABKi0JYo/uTfR1RwfdiYerAXbXtZdHC9CKaTTGmZNDDN2uue9Y5GU7x3RpjyTv0n9JZqvLuF0fFzneQCAPKD5XnUG" +
            "G8Mc52KIAkASFzp+LCpgTDpisNPeDj+DDQB0KFb8ty8bB/pvaPy8YXAoF/dUi+VE51zfXS3BBcM4buaIiAQY4rOj4+8sLwCzHotl" +
            "obM5isdavYbZcGeldl9g+DyfqCs1xiSvHqDwFMGrX/cUyJeCCgrsS4hCwwDTARekECUFFHqVOPt011n+UBAOne44XScpeX1RiJPr" +
            "I86UACCmjTY73mSOAgl8Zaz8kahNsv8AEDJ4X2x+0uOZ0wVRc/qDCaExwxf63hWDcXzbJ1b1/+aGwaGPH+tPJFDMIoQNYBgcd9oX" +
            "iRQoIFuvejpVI6/1QBSytCS0C8wca1sBYLFYpjJV/Deu2yCAxZINAeA837sBSGdCH+33ppbLfnui8sZtUdzRc3otFkt7UjHMd1Rq" +
            "T+Z93K1xXH7/3v2XNto4VNrSIeoTOoQCCZWaXEpFkBLpVI60WuLQZA6fqPRArfZUy5v/p/FwEH71woL3AU+Qb/hQK4cGDM/AABOE" +
            "JGZMXOT7735FT9daANg4cOwggAMUkUUIE5IkbTPpKNGngEJ9xGpTGCDRjNwCHw5QNBnHMbYchjFEUV6TEVqJDQBYLDkxXfxPvd0G" +
            "ASyW5vGJaJ3vbDjWZqYh/jVzsi3SX761XL1/XhdpsVgsORAxEIEbkzmADKPc2o1HguDZr4zRNZ6grjRgQX59SocnpxlgOoSiTA0w" +
            "C9MNMPsknf9X+w7+0p8uX/LLx6sAWKHUi7ql7Jl++xEnc+Dw6RwGbByk41A7S/4Diqgw03G5R4KJE52+HXN55FJQ1oqEtkAzhx1v" +
            "ZAAbALBYLBZLG0MAVrmqe7FUV5S13owjlP9PzfxXmJ/7/MjYX8/7Qi0Wi8VyTCYMm1vL1QfyOt7xxD8A/O2BkVVO6ich03YNSAVS" +
            "Mq2WUArk1isnXAU4kz4TIE8ReS6ha1scP9ZpURhF1EMMWQ+cz1qwMpPWzLHJKfKhgGKWioR2wADGgCPdRq01zWIDABaLxWJpW1wi" +
            "usTzrwNgFETJMAzACdOkGXjD8Zpqxuy9ZazyGyPGdNpezWKxWCxzwLNRPCOzwIXGuDZbBOA4hKIiFBVEtxIoSaaCIJQUyBcCvgQJ" +
            "AYDq8yYbDhMOAb6gnryUrkdihWLy620AptnARGtho5mihbDBsAEAiyUnNgwO/eBIbQC2/N9iaR4JQAq4z4TRJwFAEgoSouQQFxVE" +
            "MZ2PTl0A8HgQfey+WrCzpQu2WCwWi6XF/NPBkT870u0S6chQRUDqNQGhiEim/hJCEcl6tYQ8qPVEXmJ3T5J83yVa7ABFKagggaID" +
            "KimBogK6JURBCS4JJl8IKqopgYmp5pfHM8A8SivH5GQOw5yYKZM5uO4/0QhMTE0uHAGjYQKzACoAOrkSw2JpS+wUAItl/iGk2YuF" +
            "EJm3WCwWi+VEoh6YgAQOM8CsByWEJBKNwMSUNo6fMcA81MaRjg5VRJ5EvaVDwFcgXwG+EuRLkC/BBUeIggSXHCGKCihKUFGKNEAh" +
            "gZJMKyeKSlBxWxh//m/2D7+9480MLJYGGwf639vqNVgsFovFYrFYLBZLqxEAXAKKRNQthOgW4phjiDsFWwFgAXC4+N8wOPSRVq7F" +
            "YrFYLBaLxWKxWCwWyxxiKwAsFovFYrFYLBaLxWKxWCwWi8VisVgsFovFYrFYLJb5YuNA/0tbvQaLxWKxWCwWS+dhPQAslpzYOND/" +
            "i42fNwwO/Vcr12JZuEwV/xsGh25t5VosFovFYrFYLJ3FgnAytFhazVTxf6TrFkteNES/Ff8Wi8VisVgsltliAwAWi8XSYVjxb7FY" +
            "LBaLxWJpBtXqBVgsFovFYrFYLJbWYFsYLZYTC1sBYLHkwPQvTPsFarFYLBaLpd2xLYwWy4mHNQG0WCwWi8XSUbx36eJHp17/yIHh" +
            "81u1FoulUzmW2LeJDItl4WJbACwWi8VisVgsFktHsXGg/5rGzxsGh+5q5Voslk7CtgBYLBaLxWKxWCyWjmGq+D/SdYvFcnRsAMBi" +
            "sVgsFovFYjnBOFqZvy3/t1gWNrYFwGKxtD3T+30B2/NrsVgsluNjvz+OzYbBof+yUwAslhMLGwCwWCwWi8VisVhOUDpR9G8YHLrL" +
            "egBYLM1hAwAWi8VisVgsFoulo7Ci32JpDusBYLFYLBaLxWKxWCwWywmADQBYLBaLxWKxWCwWi8VyAmBbAOaQjQP9L2v8vGFw6Lut" +
            "XIvFYrFYLBaLxWKxWE5sbAXAHDFV/B/pusVisVgsFovFYrFYLPOJDQBYLBbLMdg40H9Vq9dgsVgsFovFYrHkgQ0AWCwWy1FoiH8b" +
            "BLBYLBaLxWKxLARsAGCOmN7zbz0ALJbOY8Pg0E+mXlosFovFYrFYLJ2MNQGcQ6zot5xobBzof0nj5w2DQ9+f9v9eumFw6Nb5X1U2" +
            "rPi3WCwWi8VisSwUbAWAxWLJhanif/r1jQP9L516abFYLBaLxWKxWOYfGwCwWCyZmS7+p9/eyPx3YgWAxWKxWCwWi8WyULABAIvF" +
            "Mi9Y8W+xWCwWi8VisbQWGwCwWCwWi8VisVgsFovlBMAGACwWS2amG/4d73aLxWKxWCwWi8Uy/9gAgMViyYXpYt+Kf4vFYrFYLBaL" +
            "pb2wYwAtFktuWNFvsVgsFovFYrG0L7YCwGKxWCwWi8VisVgslhMAWwFwArBxoP8djZ83DA59ppVrsVgsFovFYrFYLBZLa7AVAAuc" +
            "qeL/SNctFovFYrFYLBaLxXJiYAMAC5ijiX0bBLBYLBaLxWKxWCyWEw8bALBYLBaLxWKxWCwWi+UEwAYALBaLxWKxWCwWi8ViOQGw" +
            "AYAFzNEM/6wRoMVisVg6lfcuXfxoq9dgsVgsFkunYgMAC5zpYt+Kf4vFYrF0KkcT/zYoYLFYLBbLzLBjAE8ArOi3WCwWS6dzPJH/" +
            "3qWLH/3IgeHz52s9FovFYrF0IrYCwGKxWCwWS9tzPHFvxb/FYrFYLMfHBgAsFovFYrF0BEcT+Vb8WywWi8UyM2wLgMVisVgslo7B" +
            "in2LxWKxWJrHVgBYLBaLxWKxWCwWi8VyAmADABaLxWKxWCwWi8VisZwA2ACAxWKxWCwWi8VisVgsJwA2AGCxWCwWi8VisVgsFssJ" +
            "gA0AWCwWi8VisVgsFovFcgJgpwBYOoaNA/2Tzs8bBocebeVaLBaLxWKxWCwWi6XTsAEAS0cwVfw3rtsggMVisVimsnGg/x2NnzcM" +
            "Dn2mlWuxWCwWi6UdsS0AlrZnuvg/3u0Wi8Vi6Uw2DvRf3PjXxN++41jXLRaLxWKx2ACAxXLCs3Gg/3WNf61ei8ViOXGZLvpnEwQ4" +
            "mti3QQCLxWKxWA7HBgAslhOY6aLfBgEsFksrOJrYb6YSwGKxWCwWy9GxHgCWtmfD4NCjRyr3tx4AFkv7snGg/9cbP28YHPpkK9di" +
            "sVgsFovFYkmxFQCWjmC62Lfi32JpX6aK/yNdt1jy5miGf9YI0GKxWCyWw7EBAEvHsGFw6NHGv1avZaGwYXDoq8e6brHMlqOJfRsE" +
            "sByLDYNDD87m9qP87meOdd1isVgsFottAbBYTnis6LdYLO3AhsGhB6f2/M9G/G8c6D+n/uO9GwaHnsh9cRaLpa3YOND/m42fNwwO" +
            "fbyVa7FYOg1bAWCxWNqa9y5dfMSKj6PdbrFYOpcNg0MPNv7N9G+miP8jXrdYLAuLqeL/SNctFsuxsQEAi6VN2TjQ/+5Wr6HVHE/k" +
            "2yBA+3E0wz9rBGiZC44m9m0QwGKxWCyWI2MDABZLG9IQ/ydyEGCm4t4GAdqP6WLfin+LxWKxWCyW9sAGACyWNmTD4NBHp16eiHzk" +
            "wPDPjH7M8nuW+WXD4NAnG/9avRaLxWKxLBym9/xbDwCLZXZQqxdgsVgsx+JYGX4r/i0Wy5HK/a0RoKXBkb5D7HeHxWI5kbFTACwW" +
            "S1tjN2oWi+VYbBgcemJqEMCKf4vFYrFYjo4NAFgsFovFYulorOi3WCwWi2VmWA8Ai8VisVgsFovFYrFYTgBsBYDFYrFYLBaLxWKx" +
            "tDkCQLcQoiiEUxLkloQoFgUVXSLfIXI9oqID8olABqwNoA3DhMyVsjFjZcPlstbVg1oHE4ZNqx+PpTXYAIDFYrFYLBaLxWKxtBkF" +
            "IlokpdsjRXGJlEtWKnnmEiVP75ZiTbcQa0okTvMF9SugJIl8ReQLABpAYkw5Ia6yoTBkHgmZD0bgg4kxEyF4LNI0Omz05j1Jsum5" +
            "KN66JYrHW/14LfODDQBYLBaLxWKxWCwLHJcIXYJkkYRTEuR3SVEqkig5RJ5L5LtERVdQUYCFYTCDdMIcBGzKNcPlcWPGRrQZH9bJ" +
            "gskeEwBu9SKmUUxFv9fvyCVrXfeyU1znJQNKvbxXidUMIGI2xiDQ4MAAoWZEMXgkZjaGYAjM9UFvRAYCYDhEvR7RIiKsIykFiImY" +
            "3JjVSMDunsDwUA18cFeU3PVEEP3Pg0EwuCBeYMsRsWMALRaLxWKxWCwLkhN5DGCfFHKRlH6vEN3LlOxfrtTaRUKcWhK0qkvQ6i4h" +
            "T3EFLZNAQYJ8QeQLgmAwtEE1AQcJYyJhHolhxiPmsdBgNAGPx4zysDZb9sTJ48/F8eZNYTQy10LaI6JVjip1CVEAQBIQgiAlSAqC" +
            "kIAURFICqn6bkoBq3CaI6tfh9Aix8p5qcMsTYXRwjpc9Y3qEEKsdteh833v+BZ73nlWuuo4BBMaMx4wxTVxjZkNEmT3cmGEABoik" +
            "YCgBUkRQIZuRyGB/lXno6SD6zx9Wq9/Zn+g4h4dnaSNsAMBisVgsFovFsuA4kvhvkCUI0I5ZYyDtD18spVosRelk1znldNd94YBS" +
            "1/U78qVFQX7CQAJOtOHAEALNCA0jAdgAMEzQ6SMjNFLIgiHSQ5MgghKAIEAQQcaGxwLm/SHz/oRRPpDoR58Mo28/UAueGDMm9wTy" +
            "yY4q/Obivm+u990XV83PvgJ82M88eVvjduZD15cqiU8fHH3hLROVH+W9ztnSLUis9dyV15QKv3qB739AAaiw2Rszj+Ul+I8Hc1rR" +
            "QUSCGA4AxIwxDQ63hfFXvlGufGwwToK5XodlfrABAIvFYrFYLBbLnCIAZFGEdRUKSQQJkCBQaNgcLTV5LPHf4J5K9ZWSIAVISYKc" +
            "mkGuZ4vrWWRSAlA9klbeVw2/9XgbZY0BwCeiZUr66zx33Xm+9/q1rvOuHin6aswmZjMcG0wYIAQYeWaP62JRAhACpDS4FrI5oA2F" +
            "+4y+7/5a8Jm7K7VNUQ6PEQBWKum9ZVH3X5/puL8egndnOdZiKdd+cWTiyu+UK3fntLxZ4wBY67lLXtFT+stzfe+3QsNBlc1OZtbz" +
            "IfqPBjMbEEBIgwEGHGqm2iNB+M/fnCjfNKyNbtXaLPlgPQAsFotlntk40P+6xs8bBoe+2sq1WCyWzkcCkJRmONu1VtcAOM/3ll1f" +
            "Kv6OJLhgJkXkEpGrwC4ReZLIlUBBpLd5ROQpJk8Q+wLkybRE3fGIlgaGhz81PHbOQ0E4NP2+ZiL+AeDyUvGbVxa88yYzxFOyxo3L" +
            "RtYYAJYoiVE9dv3jYfTDbM9GPhSIaLWjei72/RdeWfI+tFSptTXN1Rrz/v1JMgSkGd1UzEHklfcjOnQsJmhmxAYmJCLhklgmCGqN" +
            "lCsHVNcNL+8qjT8ZRv/+/XLly3sSnSkWwACDifN4FAxAEmQOh2qKlUq6N3aX3npFsfBxAsxwojdNBlVaKP4BTAaJmGEYHBKRkISu" +
            "Swven5/je7/67Ynyr/2oUnuqlWu0ZMMGACwWi2UemSr+G9dtEMBiOTEpCaIbukrXneE6L4vYjEkiV4BcSewSyFVErmR2iYRfF8Su" +
            "AnlE7Ckij5g8JeATk7dIiTU/rtZ+7wsj4//SrgZtZ3vulRcXvT+ZMHofmLQBDBhJXXY3ytBNWoRO6c2plxkYiBNwDGY4JBc/HIQf" +
            "eCaK9h3pfj5yYPj8mQQBznClt18nm2e6fqGxNmFueRm0AjDgOKUXdRXeeHWx8AlHkJpIzM4DSbIJqJdxY/5E5NSAQGofkGawFaGk" +
            "QKWLC+6fXFrwPvBQLfrQ1ycmNg5rkzRzP/XyfZ0+tuxNGKJFOuh5BX/1L/Z2fWm5UleNGr0Fkxn/9irMbryujfYAJmKPsOINfV13" +
            "nOW6H/zq+MQnm30tLa3FBgAsFotlnpgu/qfe3klBAIHDtymMbKW9ltYwtaRaACQJECCS6e6aJFIVIUGifpuQ6S5VSCKRXkIIUL10" +
            "GkKCZL2kun4JKYlU/dIRwGFmXJLgCCYlCI6k+iXgpr/LjmRyhSBHgl0B4UiCK4hdCeHKNCvs9kpx1n2V8K+/PlH+RsDcjq3ZR6Vi" +
            "mItEiy8p+r8/pvUBAzZg0pwKY2MA0xDGAJA6fE+2Zx/SXMThhDZ7T3HUa051nS88GkT7W/SQjspyJZ0BR10VGg5iw8Pp2w5H1DzH" +
            "kkEMIgkSz0bJj48V6DheEOAMV3ozX/0hWiUaGyyRQr2gVHzhDV3FLxSFWDFm9BaTcCyI1HyK/qNxWHUAsyGCqAcDus/w1KtX1tTN" +
            "w7rpFgo2jFzKzxmAIJrX19Inolf2lG68vlT8EhMHIzp5sh0y/sfjUEVA6keQMEYvLngfXOmoa/9rdOJdT0XRSKvXaJkdNgBgsVgs" +
            "Jxg+EfUrVVyh5NLFSvb3CLGiR4hVRaIVvqBFHtEiCVHQZCJjKNTEoTYmMERRbLhaZd43bsyucW32TRh9cMKY8XHD5bI2UcxsDMAJ" +
            "M8dgjnOWY/NlviWQllULIkovQRKEVAhPiuSGICYJEnUXaiGIhJwqjg9dpoI4daeWU12qD4nk1I25fuk0HKslk0uClQI5EuQQsatI" +
            "OAQ4iuGWlBjYHMb//b2JyvcmjmO+1a+k+5a+ng+e7bnvC5j3SmJPMLmCyAXBlSBB9eeA6JAYIwBUv3a8PNXxSqonf578x2DAMCNB" +
            "emkYnKQCGAbEhuvCeLo47pby1C4Rr2jrHfQxeDyM7rwgTH7UI2ldAoxNPluzFMYxzNhK5Vxzmuue+2gQ3T4ni83AqY5z0mmO8+aa" +
            "4b3NCh5mNp6gpTuj6JbtcbTteL//kQPD569Q0nlzb89fnO25v1ODGWzmfifvH/MvGqdyvuctf0Nf18Y1rvPykURvG9HJk4JItXJN" +
            "x2KqcGQipNYNzae5GQCINRFE1i8CZkBg/loAeoQQb+rree/VRf+fRo3ewoZ1u75uR4OIRKMaICIcWOGI696xuPvrN49V3npPLdjR" +
            "6vVZZk5HvfEsFovFMnsUgPWet+w01zlnlaMu7RF0sitoiU9iqUPokSBfEvuprgWIIZhgAMnpl31DDk5u6IgYShC5gtiRTL4S1GOA" +
            "6GCS3Ls3MXfuS5JH9iX6mX2JHhzTuhwwxzXDusJGZwkKMIA+IcTlRf+ifqXWa3AsQU5dJKeXBEcQ1TPJcET6+NKSapBLYFeRcAnw" +
            "FKFeVs2eJCpMLamWBJcATwBu+lihBEg0KiAa4jhiXNJYn0/0wLGzl1N/PrpL9dTb6+I4MQxDgDHMCVAXwITEgE23kMsntN6ugFtn" +
            "8hwCMIYRaXBFMyppdy3PT3SlGXjyPylTnmSTJsTbq3Z2FmwOo31bo+jLV5cKHx/VyUjz4phMxByc7jo39Cv546GM/dZ5c7Kjzi1J" +
            "sXrc6BmX3E+HiIRDYvFzcfit58J4dCZ/08misYFPRDd2l67/ua7iVw1gDiTJkwQSnSIg6y0JDDAEqPkAAAMmx4IzSanb/VyzREr1" +
            "lr6eP7q44P3ViEk2pdP32jvrfzSmBnVixnCXkGe+ua/71pIQr/+fSvXxVq/PMjM64sRhsVgsnQBhMmvccKmGAlEC5qph3jA49NUj" +
            "tQHMVfn/ma7Tc4HvX7naUdf0SXF2n6SzXRLLmTgxTDEzRwBMWlZMkzp06iioo2xSmAmxBseagRgM1mY3EYkiiVVneOKd61ynqAR1" +
            "eURIGNgTJz/cHsff3pkk9+2Jk2dHtRmvGBONahPPtmy7WwrvylLhD9Z77hvKabbbGE57iQ04FclAAmJjAENMbIAEnGaPGZNlw8ZQ" +
            "upk8vN84LalOgBDARP0RH1Ecdwn5pqnXA+ZLykb/52weTybqawoN9xlQMhMZzGkZLechiNoBBkyry7KzEDDzM1F01/OKfiRADqO5" +
            "EmciiNDw/jWueu3prvvvQ0lta95rbZaTlPRO9dT1seFqlrFmxJCJ4er2OLlvptGNThWNDZZKqd7Y1/0HlxX9vxlL9FaDtNx/PteQ" +
            "GwyabP1o6s/BYDaM5o8x5VgQoDkP5iyT0vmlvp6/uKDg/cmoTgM3WZ6DdqHxGY7ZjLkkFt3YXfqPiPnNd1VrTQf4LPNHZ55ALG3J" +
            "xoH+tzR+3jA4dFMr12LpXBSAJUq6XUK4AGhqSXW9x1jUy6fFlJJpOYMRTo6kKSXVIEWAo+rZYgF2Jg24OM34SoIr0fiZ6+Zc5Emw" +
            "L0h4kuEJgidBniD2JMgjIl/Ws+JE5PZJ4d9Zqf3pvw+P/U2FfzYIMBfi/xzPXXpp0X/Zqa7z8hVSvlCBumPwmGauxuADbNK+zGlt" +
            "xNOYXZJmMitAiBPGaAIehWFMMBsQyR4pzr5E+VdfSeRLIgwnevu+OP6fnwTBP/+oXHt0Ni5CCcOUjdk5npjqMUt6edoPsyypboJL" +
            "ADyQ7yFnRhqugZzp4zHEC2mMkyFi0bElAACejeJnd0TRTasd57U15t3NCoQEptIr1LrTXOeyH1fbJwAw4DgrTnfcXwnYZCr/d0ks" +
            "3RnHX9kaxs/M+O/SP+4o0dhgQCn/LX3dH1rve+8ZTpInKe1K6kzxyJO+I5k+qgak85oCMNeBwy5B4hd6u955YcH7k8l+/xzeh+0E" +
            "EYmIzUiXpDWv6Cl9tMb89gdqQaYRjZa5xwYALLkwVfw3rtsgwMyp9xhDIv1mr/cVH9ZvXBfCJAHhEMmKMeHeREcLzXxtmZLery3p" +
            "++zFvveGijksKXtUZjrCaWpJdcN9GtP6jTntN07AxFwvs6ZpZlyHXKoPr0lmQDO4YupZcTBDGJwRGB6dmmidq4z/ciWdF5eKrzjf" +
            "935rqZLXauZyBD4YsRlJs/npxmM+N5D1++IEPJEwT1TqwQcJUTin6L+jDB68pxo8Xp6FazmDmXMygsqRS6ZdzisEmFSYHL+8tl5v" +
            "ofMQRO2CQIdmROs8FyeVTVF88zrPf0fNxLub1khECIwZPcVxbjjddb61NYon8l1pc5ziOucXhOgKdDLYrFEdEQlHUN/OWN+xLY4r" +
            "s/hT7iTR2OAM1+l+W1/v505y5StGF4B4TAsxkOkx1NuhdF7Pg5jDag4J4Mbu0suuLhb+dVTrTXm/flwPrrugHoeoVxL5jb3kIacW" +
            "hgGQpD1k1Yj5YAJTAfLdBxCRCA0fWCLk1S/vLv7dsNbv2hbF5byOb8mfjv7CtFhmikeENY7qXSRlHwM81aW6njVOs8WHzLimXMJp" +
            "mHJJTPYWO2k2GI4AHIl6L/SUEU7pbeRKhk+HZhofNsJJMHmy3m+sCD4BjgBcqmefRb2xdWq/MQHokRI/Klf/4RPDo39YNp3len08" +
            "NGBGtd68P9FBlU1rTGWO0W98jJuOxpxlJ6ca4l1S8AZe1lX84Cmu+6aEOaixea5RattOGaPGWjRxrWJMEhgeZsas3sMMwDBy6enN" +
            "Stno/6y3ATwA4JKy0b/finUww4Bn9j5jgJkXTgWA4TT4QfPlEDlHbI3ih4a13q4gSpq41swxCBAx88hKV718red+cmsU35P3OmfL" +
            "gKP8tZ56dWDMeJbjEMOparNte5zcP5u/6yTR2GCNo4pv7u3+WL8jb5zQenPHlvxPJ30RsrQAgAGdhxssgyF57p7Xa0uFc36uu/St" +
            "caO3AIw8JjQ0DPgEyCtKuQqAOpgkdw0l+kfD2mwZ12Z3zfBYxCYwgFFEToGou0+KgRVKXXSq47xpqVLrytqUQ/DuLO040yEiUWWz" +
            "Y7Xj/OLLu0qPf3Jk9O/yNgG25MfCOKEsEGZ7PpvNCCcx5TYiCDHF3JmQOrOYNNvJJjX2MDFYR4ZNwGw6bbTSdBZL4b1lUc+nL/b9" +
            "15frBtnTzbimZ4nBh7tUo5E1rjtVM8OYNCOc1LPGaZa4yRFOcdpvXL/h2GZcAfNpE0YPdvarcmRsdnJmTD1f3NhduuL6UvGTi5Q4" +
            "f8KYLVyfKdxOwv9IGIYhbspQi9FGJezz2vN/DETdxPF4MPIro20HCDCUJtw6OgSwPUr2bY6iT19Y8D5Y1mZzs59fAw6LhNWnKnWN" +
            "C9zTaifAlUotP831NlS03tp0+T9gXKJFz0Xx5zeH0axaGzpJNALACiXd1/d2f2CN57xlQutNcyH+G+auAnAcgV5JoscBuYcyyHTY" +
            "02XqBioaQMIcaZjx2GDCEIfgQ9Vlx7zPtMJOCMpgAgjwFA+XTDCQCMFz8lqe6To9L+sufiI0vLfxfZz1mHWxLgsQq0LwyBO16EPP" +
            "RvFt2+L4qaEkGRnROj6a4C4SUZcUN/cK8TcDjlp9WdH/jfWe91ux4WqF9XP5tZYwAmN2rvPd97yqp/uxr45NfCf7MS1zgQ0AtBEM" +
            "YJEU8pVdXW88y3feHDKPSiJXAp4gmtpv7NfnH3v13uTjj3DiNP7YELoGjIQRaMNBQqgkzCMhm9GYMR4xj0aGD9bAo5HBSJX1cGAw" +
            "EjCPV40ZKxszOqbN+LDWE/vqJegbBoduamcPgIRhhrV+YihJXlVj89yc3Mk89xsLiLYWd82yILOTlH92sl6Kitf0dt14falwkwCp" +
            "Ma07qkeUACOI1Gyfm/Qchlx6ehcKBmwEzTSYwkA6UWBBPH/MMIKgqLP1Pw5qnTwRRN+8vFD4qwrppl8bIhKR4YOrXHnd2b5308NB" +
            "OJTnOmeDA8LprnOhAmDAcdPl/8xCSlHcrfW9u5MkPP5fHGI2orFLyF8vG/3JYxxrzkQjAHQLIX6+u+ud5/reH47pJFfxnyYmGALk" +
            "uCSW+0L0xYarQ3H8g/06vm9Um2fHjNlTMWYkYq5FhiMiEKVth05JiL4uIZb2CbGm35FXrXTUS7qFOjVgY2LD+2Pw2PEyyvUqxkzn" +
            "HZ1T+1dqHpp/cKVHCHFdqfjWpUpdVda66UBeA2YYgKFIdEuw92wcf/7+WvDJ+2vBoyPazOi5qDJzNdHxPuixLVE89mgQ/s6ZnvsP" +
            "15eKf7HOd982rPWWPAIVRCQMc+wSui/03d/aEnoPPBKEe7Mc0zI32ABAm6FAYomS605ynBvLWm/DsfuNGy7cxxzhxIzU8KtuE8X1" +
            "JlHi9PUXTMohWuSRXEbEEpyWvgsi1QgoNKoNIoYZN2ZTWZstY5w8M6HN9nHNO/cm+pm/2nvwlmfj9uz5aYjKhZLxSkUlOr7k9Ugs" +
            "0OykwhxkJ1/Z0/WCl3aVbtYw5aoxuzutTJQZJk1CEU3Wfszs7wDQQrO/yEQjCz6TGdsMwFA+GdF2gMGGwPM+mm0u2BHH2wbj+Ie9" +
            "is6LGaPNHicCjy+T6tp1rnv5w0F4S45LnBX9ShbWu+7bqsYMZwmBS4jCaKIf2hpGdzfz9zMRjV1C/nrj8mhBgLkSjQ2uKvmXXFMq" +
            "fHzMZBeOU5nMHpNcBQA7k/hr26L4W9vj5JG9iR46mCTlCcNJeIzTsES9P5GIfEGfconUYil7znCdC8/yvV88zVVvJwBVzTsNTG2q" +
            "7wwwaVQqsrYAADklCNLWodzbOc73vdOvKvkfHTfNV/E0aJT8OyR6NXP13iB8//fGK1/aq3Wc5bgHtUkOVoPntkXxr724VPzGi7uK" +
            "XwnAexI2E3kEAWLm0eVSPv+aYuGXHwnCv89yPMvc0FGbxRMBBliDA80cMWHyA55FDB06AU/agqQV7vXja3D9Eof3Pk8JKKQbdQaB" +
            "pAvqXurQlSvYvU561AXAjGvePJLE9x3Q/Mj2OL770Vr48M4kaaqHcS5oiMpWryMv5lJUtp56drIN+rvzgBlGpH6OyPOlurron/7S" +
            "7tJ/aeZqwLyv08Q/kAo3CXZme35baFUieZC2H/FMWwCY89pEtwdpJUmrV5EDu+Kk/HgYfuolTunLIyYZbnozzqxBhAFXXbNYim8N" +
            "zzBTmDf9jlx6iue8ZtToLc1ONmBmI4lKe2N951NB9Nys/z7973Eff9noTx6vAmCuRCMAnOu5S1/Z1XXzhDbbGfn0ZjdK/V1Bi4nJ" +
            "fS6Ob3o0CD/3RBA9PNuEjQZQY+YaM48ZGADxzjipPR1G37+tXP3BIinec57vX3RZwf+Dk131qrIxuxI2E0AqCin1o4PIMgaQwcw0" +
            "m6ExxzqWEcS5vpb9Srov6Cr8YWB4NGt/fd00EQ6J3pjN2G3l4Ne+OVG+M7/VAnsTHX1lfOJrw9pc8Zqe0v+ABPIIAjDDxMDIKa76" +
            "hReWit++o1J9Mq81W/Kh4zaMC526O3luZjV5UbcZAADWxDXNqNVnfxsiEgpUOslVL1/N4vXrPGfwkoJ3795EP/BQLfzve2vB9lav" +
            "34rKzoEBNtR2Du9Nw2DTqLbJizWOKr6yu+vTHmHpuDGbZAeKf2AyEjlrg8R6C8CCqRLJCSOEkDPtrjWcTx9tO1D3XpnxCMR2psbM" +
            "TwbRXS/uKkKAnHrb9axJs3AYW6HkVed53pk/qtY25b3W41EgojNd93IAjYBE0+7/AMTeRD8wbMysxd9sROMxxT/mRjQCwAolnVd0" +
            "l/7cJfTW2OzOTfwTSY+waMLw1vurwV/dWan9YLYtFMcjYOaAmceMqe6Kyz/+UaX601NcZ+kNXcXfW+d5vx2yOajZTBxKQmV7bIaQ" +
            "y7nLgI3MuZpjveedudZzf2Ush9J/MEOS6I7BE98v19757YnKT4D8sz4xA7eWK/fFbK5506KeB42myDCHWdZPRCJhU+kV4txLfX/D" +
            "XZXq7+cStbHkRluJTMs0s5oO4NDsbw5DwweqrHcQIE9y5M9dVPD+z+t6S5/77SW9f3p10T+9leu0orJzYAALLLtrhJj5fPbj4RHw" +
            "wlLxdQOuc92E1h0r/oFJD4AmSrdTV+/8V9S5MABKKwBm1AKABVQRBcDIGfsftD+7k+TApjD6mEe0rJEFbAZNXOsR4vyzPPfFea5v" +
            "piyW0rug4L6naszeLGJCMhWGtbl3Uxjd1ewx2lk0AsB5vnf2et97T8BmKC/xL0COA/TujvR3vzw68bovj018K2/xP50YwLgx5rEg" +
            "3Pexg6Pv//sDB/u3hvFnSkKeQgRFxJR5CkBO+wMGEgFy8zgWAKxU0nthqfDBqtH7ZtHRdkQarx8zknsq4f9piH9gblI+DOBHldoj" +
            "3xgvX9cr5an5aBBCyBhZpsSlV5cK6/I4oiU/bACg/cjN4XS+abiOM0GHhg9EzMMlkqeu87x3/0Jv103vXdL3f9a6Tm8r1mZFZedQ" +
            "N6nsyM/Akcg7O7nO81ZcWyz860iit7dbpRDPMqtsACMIzbUALKD3SB4QcWo2OYOdGzPY5GSk1RYQDJjVTIIfncDeREcP18LPlKTs" +
            "ySIkmNlo4uoKJS5Z4zilHJc4I1Y5atlK5Tw/Bo81ewxmNlJwYVjrhx8Pwl1NHQPtKxoBYEAp/4au0kcrxuxhyu5t0hCPgsh/Nko+" +
            "99nR8d+4vxYO5rHWGa8BaWXA5jAe+9jwyJ/948GRgaEkud0nsVKg+WBdo/orp2UaQfklUtY4zspTPec1MWM0y+uY+naRkETFbXH8" +
            "xa+NT9yc1xqPRQLgzkrtx3fXar/fK9S62X6fT4cIgsmE3Uquv8D3X5vTMi050bGZo4VK+kXV+RuzRgQ7gakQqFaEOOks1/31/sXq" +
            "+Q9Ugw/fMl7+foL5a2C3orKz4AWSnewS8gMAcF7BA0ayH69IRBf63kt9ScVyoit59P03+hQVqFsBJQKpRq9ufdRlxMSJZgoNc2DA" +
            "sWaKOK0chACEIDhE8ATIAR8ad3m8HkiehXHdtL9bMO+RvKiPKJ1xBQDnVBGVig1RKEpaDaQmX40RYo1/oCk/Y0oh8GHXj73e9JIP" +
            "G83asKlxiVCSckDMJPrRATCArVG8eThJtiqIkgY35adDREIbVBZJdckFvnfp9jj+Uc5LPSolQbTOd5+vwcjUC00kY0OV3UlyT63J" +
            "ccTtLBo9Irqs6F+zTMlrykZvzhrUbZj9CSZ3WxTf9PnR8T/dm2QzjMtKxMCTQXTwH6ORX7rI989Eps8pwzB0LhtHYkOMXNo5+oQQ" +
            "lxb81wfalLP2/gMMyaIwZsym/ylXPxIw83ztlUe00d+fqH5qreu+3YHobfbc06C+h4iXSXreOZ675IkwOpjXWi3ZsAGANqMuVBfM" +
            "xvawQACR6IVY/4Kuwv872XG++o2J8t9ujeKJeVkILzjBYCRhQZheTYcZzGkwuqNpiP8G/3TS8l/cMDj0pSzHPMlRXZcXC387kpjt" +
            "WcR/I7KvIEpFKVYDhOei+MvPRNHNexO95UCih0a0Hg8MxzU2OmIw1QetO0SiWwi3W4pin5SL+qU8dbmS5y5T8mKXaLEiclympQ7R" +
            "YgkShjlhQnykTVGateZZv48ZgOH5MTXLvpk7XCTLev/rpECuP/jDBfKhZ+RYz83UDaFDQEXyeWqGazU5ZUQFyBs3+ol7atEfpceF" +
            "NoxYEyeGEWkgMcyJBhIDaJ3+rM3kJbQGJ/VLk17CaLA2DKMBY5inXnJ6O7NhsAazAThiNlWTse62jdif6MpjQfThy0v+R8raPNPs" +
            "e9AQh0USA2d4zksxgXkLAPQI4V7se39c1bwzy+dHMfnDOnnw8VqYwfysPUUjACyV0r2mWPhwTZudWY3/GucqyeTvSfRt/zk68YG9" +
            "iY7bxSmobJjvrNY2ZzlGI3iZpTWmgQGMEvlUcyxWsnhh0ftg1ZhM73dGmv03zMkzUfTFxgjP+Xz9tkfxxG3l6m+8oa/7ruEk2ZTV" +
            "C8CAq91SnHmh773oiTD6Sp5rtTSPDQC0GwwwL7zxVkQkmNkk4Ipgcs5wnbe+ta/n9O9MVP7w3lqwY67vvz4kseNF5SRpyavEAil5" +
            "nUo9u7fgPgN5cLKr1vRJsXJ/Em9q1kipkSEqklhdMea5r49XX/RgLbh7XJswYuYEzEfcXU3uQFiPaFNDjBqAgwCeAfADAFgkhTzF" +
            "cZad4boXr3Hki0pKDhQJK7sgTyUBTxtU0sqBdKNqACOYZmxc10AA6Jby5BVKuWVj1h7xcU5e8uT1qVljg7QqyDASwxyZNFEVakbE" +
            "xGFiEACAFFRAxv2XAHkTbDbfV47eX2MzBoA1Iz5MHDPr9LIuiIFEp7fVhTDrhjieJoi1SX9GwBwfTHR0vPXk+RlziBbtipPbvjA6" +
            "8eU8jmdJGTPGPFALvvGCrsLHy7P9gEwlLfWoLBJ09gW+u+KRIJqXmdyrHbViiZLnjmjdtOBjZkMC3lhknnk0jPY3fRy0p2iUANb7" +
            "7rpFSp4/YfTmrOZ4ACCYvHFjnvn2ROVPdiVJ0C7iPy84DQDqfGI5xITswRwXwDrXPU8APrI+3cyQEIVhnTx4R6XWknNqDODBWnj/" +
            "tSX/f7uEPF2DK1mOx2Dtklhysuu8CIANALQJNgDQZqT6v/NbAI5EI4pomGNDMEukuOy1PV2fWyzlH3yvXLlvLu+bAegFJCoZbCSR" +
            "k2Vf2M7klZ3sNDYO9L9nw+DQ/zvS/1skhFzvej9XNSZoNu5T7w31HEL3w0H4wa+MTXx4RJsoyilxOqKNHtHh0ENB+B0A31kihTrP" +
            "99ae5XkvXqbowm4h1vYKeTaD4oS5DJAmolm3AJSN0d8ar/zN3ZXgU2HalqB1Wmqo9c9kjWE02BiAdVr6YDSDTRroYJ1mB1kDMPVG" +
            "YYN0c/6S7tIVb+zt/umYaV7EAIAj0H0w1A9+bnT8P7McJy/q02aSnDKiiSdoUQ5HskxjV5LsDxkXuqBbm+2jJ4JIwEGvFOsv9Pzr" +
            "Hwmim/Je53S6BIlzPe/nAsNRlgoaIpKBxtBzcfI/WdbTjqIRAPqkVFcV/PcFbPZmHhlX7/vX4NoDtfDvHgqCec8czwdp8JI15bCf" +
            "Y8DIVL9noiiEXO+7r4zYHMj6Ojay/3sS89N5q5A9Age1ju6uhh98ZU/ptgltMlUB1IOQQUlg1XrPXfxUGA3nuFRLk9gAQJuRlrby" +
            "wslUH4F6NYBmIi4KOvmGruK/+gJ/8PXxyu1zescLSlQSg2bfO90JpMGafD4DhjlxSSxaJOXKxkaoqX5jPpRBNuntiTGINDgyxBEb" +
            "CjVxYBihZoQGHFZ18mvLHfWpxnHft3vfMSPfGwf639O4PFIQoCCEOsVVrw2ZDzYzT7sxEgpM4pEg/NtPHxz78FyfaA5qk9xRqT15" +
            "R6X2ZI8Q4pKCt369775suVQXL5HiiqIQKyW4NNuW0IiBTWE0glycFY6MoPyGbBqm2CXq7iIhymzaIRDJhpHkkRFlJp23KdpM2TjQ" +
            "f9GGwaGHWnHf88Hf9C9bDwCeEC+NdPKlpjfhzNohsWi1K28oEH2x2V76mVISQl1U8P8kMGZXs2tOR91SYcLoxx4Jw6bd/4H2FI0A" +
            "sNKRfad57lvHTfaRcUQkwKR2JdE3vzlR/n4e62tL0pNWwpxPNUcePjoFIeSZjvOuiHl/HkGcquEdjwThvBj/HY2QmR+oBT/5ua5i" +
            "mdJJPU2fM4ggGBz5JE8623cvfSqMFu77s4OwAYA240Qpf260BIAodoHF15YKf6dB7/vmeDlDn9/RyVNUzjVcbwsmhgAggPqcdIIS" +
            "gCBAOKBFHtEisfD0f112k8lDeTkQ3XsT/b9fHJ34MwLIYDJLrA3YaEaSZoTZmLTv2KSZ5MnbuJ5Z5qlZY4O09zitKT1UMp9lyRsG" +
            "h/7fsSoASoK85UpdkSUb7YJ6diXx974wMvFP8/1hGDfG3F6pPXF7pfbEaa7qusj3r17nu69LgNBpIqAx9zAM8skaMmAEINvlQdYF" +
            "kcnrsUnmed9LbBzov6hxuVCDABsGhx7ZONB/gWG+n4i2oclTTDqTm8vdQp5yedFff0el9mTOSz10XwBOcZyVvVKsGdFJ061KRCwE" +
            "k6ho3rEljMczLaoNRaNPROtd77KEOcgr+x+w2XNvNfx0OMcBnlaSJsnyqZIlhhGcLZgjAKxx1UmupL7I8L4cVqUqrHc9UAu2Zj9W" +
            "Nka1CZ+O4o+f6Tlvi7n5SR512BXoOVk5LwBgAwBtgA0AtCGaF1Cv+jE4LAjAtPj5Rf9Dhvl9U+ed5kVDVOayAahnlRcrubLxNXus" +
            "fuOGMDRgw4zIMEeGEBlGrNPy5dAwBQlxyMxhAgqZOUoYoQYH9dui9DaOmCgiQOxN9MNxxjEtbQqbujDPeiAh2BsN9aa7qrUteSxs" +
            "rjma+AeAPil6JTVvSkdEMjC856ko/uKEaW0W+tkoKT8blW/tLYsfnOW5A4Fpz+qcdKOZw16aYYg4bdlpg605c/rY8sqICpr/CoAN" +
            "g0MPLWTx3+B3d+977O2Lev6/9b77roi56dJZJuiioIELfPd1d1RqH8xzjVMpCqKLC95rqsaMZjsSUQAztCmKvp51Te0mGgHAJxLn" +
            "+t47A+aD+WT/IQ5o/cBcBnfagYZRdh5TnUxqpuxlOYZLRGsc5/zE8Hge5f8MDke1fipogyBOjY15PAi/dLbnvjcCj2SZUNFoP+yT" +
            "Yp3ACZDl7ABsAKDNYDCYkItQbZT8OqAuoD6eiViCSSDNJCvRcKSeMvaLwYkhjhKm0ICrzKyzfkEdjSlBAPgQK68s+n+8P9HvngNj" +
            "wEbJa2YciO6hOP7+Rw6M/i4RKO0vTPuNJzPJaba44VjNUxyrMZlBrr/I9kR4OI1yzVyOxaQ9Qk8ex2olDoDFUi6P+ZCXxmwhJrds" +
            "kieeqIX35ry8phkzxsyHCWhTpNUduVQAAIBgctqlZYcBaMonI5oGN1rTArDQxT8AlNPPyH9cXPD/LDTJgeZL6tkQhLdMqUtPUsrb" +
            "nSRh3msFgCIJdZ7v/1HMpmlh2xALNcNDDwVB5vNVu4lGAFgspT/gyl+oGPNMluM09nkx+MCTQbzgjTjrBq5JHsFLgDNXcygCVjnq" +
            "igSoZJ4WA1Bk+ODTYfy9LMfJizhttdskiHwyjdrU5kiDG0gcQV2nuk53K/0NLCk2ANBmMMCck1AFkUyYR3dG8TeYKDGM2MCEmik2" +
            "4EgDMTM0U5qTEmDHIdHlEfWWBK3qleKsXiHPU4L8yJjxkPmgAYd5BwMOBQEQ9gl5/g2l4p/tjON370l0bhuUxgYgjy8NQXCrjL2b" +
            "omjO+o9PZOrZSZNjdrLjz3OSiLqlWKqZgyzHiYHy/sSU81rXQqa+0TR5OYcLItVOY+p5MhaZjVQQcW5j0SyHowE8E8Y7Dyb6YYeo" +
            "l1OT7llTH8cVFQT1X170r/nv8fIPc14qJIAzXGegIGjFuOaR5sv/U7EwavTmnXGSaQ450IaiEcCpnnOGMchc/g8QBEMExuy7u1q7" +
            "O8u6OoGGoaPJZ6qTIWQL5hCIVkv1Ms1czXJ653QtUjMqz8VJpqBQnoxoEx7Q8U8KECsY2apoGIADdA04zuqtUbygK1U6gY7fGC9E" +
            "DDgX8eOCenbEydc+fHD0j2f6Nz4RdQkhF0lRWqxk3xIpVy6Tcu1Jjrr8ZEe9tkvKU8vG7I2MGUlPffn07jaCAIYQ9jvyxb/Y0/3H" +
            "/zI8+pd5HBuYNHHLx1gOSCShlMexLD9LfWJDx2cn84QAOETFPAxCw5yqK04EdFo2nItoIIIj2qgCwIBze2ytMgE8UZgwJnkgCP/m" +
            "2qL/qZB5qNnvXQLYBS0+13Pf9t9A7gEAh4guKxV+uWbMnixv9UYm9LFa9KU81tVuolER0RpHXZyAJ7KX/0MwWI8kZtN+rZsKDnUW" +
            "9QkmxJl9gphgFMHL0pnVJcjpkmJtDWYw22LSDLsh6B1RnLXfPjdiZt4R6m+u9+RvanCmYBwBLEGFZUqsAWADAC3GBgDajHrPeC5C" +
            "VQOJS9Q9m78JmDnQOjmg9RjSk9B2AHevdtR/rXGcfznNc553juv+6irXecGY1rtiNmN5ZVinfBGaAVe95Mbu0q3fmajkEtFmAJrz" +
            "aa1A6k5sPztzCCO/7KQCLwhxokBetnMDG0nk+wKybE4Mn5GsGLA2eZwzACOYVbuM7ax7lOTiswEAkilzSbTl6ATMfHe19t0XlYo9" +
            "IZKhLGNAQUTdktac63tLHw/CA3mus0uQXOe574rZjDUbpJgcZ8eo3F8LHs5nZfmKRplRNAoAA466PsmYNW4QGZrYHCffyH6k9oc5" +
            "v/MyAyAiR6C51DYBWCxll0a2cZfA5P6XE4PqXE/pmA2amYe0fnR9Tsk+QXAWC3laHseyZKNdTIktdRiAMdB5CFViGJHTvNqdcRLc" +
            "Va1t/vzI+E2fGx1/7bfGyr8QM48skupsZjackxkdMxsmaJ9o5WUF/73LpMxl/fUNrxWVHUDe2UkiWkjlyU0/J0xIfNCy0x13VZ4L" +
            "WqhMGoflZMoq0o1mW4QAOJ1ckdNnDEbYFoA5ZyhOKs9G0acFi0Kzx2iIDAXRd3nB+4X8VpeW/6/z3NMcoDfLfoCIhAaHe5PkJwe1" +
            "yeWzl7dorH+Wm8Yhon7HuZ6puXaOybXUHw/DhFvC6LEsx+oU6uflBKDMlWwEsGR4zb6WBKBXiD4GcmmNNczJiNZtlRnXAIaSeHMW" +
            "A8CpEFgtUfLcPI5lyYYNALQZjNStNy+zGspZqDKAJ8Lo4JfGJ2757Mj4DffXgj9dJNU6AXLyCAI0WgGYEPdJcd4v9BbfmcOyAQAm" +
            "HQOYl6i0Ga85gnOcAgDALITspAEQsamAMj0n7AtacVWx8Ct5rWuhk3oAZG+7YIJJM03tUQNQD7KlGdGsx0ofm2s3E3NLvQrg44rQ" +
            "neW7lpmNFCic5Tlv9Sjf9+MVxcKv1ozZ07z5X3p+00DlwSDMpfwfaD/RuFiKggALZN0zUZooNhBmexSPZjpWh1BvETScW2AWXpZx" +
            "yj1SLjGMKI+1AGSGtd6Uz7HygQEcTMxwXs83EYlFks7P41iWbNjv7DYjT7O6ulnNnGVmHgrCoZtGx//2WxOVV/pCrBYQhbyCAAAg" +
            "gcIpjvuKkx3VdMajQe6icmFlldsKbpRr5lSeLIjdtlBdGTBgrprmR4ABjfJfyJMd9Ypf6Om6Lq+1LWRS5/DsGx8GIBiOaBMXwMYY" +
            "QObsgogBqIwZUcvx0QAeCMInEuaRzH3jaRVA95VFf31Oy0OfFOpUx3lDpqx2Q9AyzP214Km81tZuorFPyh7NCDlj/IVAghkmZjNS" +
            "baOy8bkkDeZwYnIIzAKAAGU6L/dJ0W/AOQUAgIoxubblZIUBjGldyeP5bugDl0SP0x5fhSc09ju7/eDUrT83oTqnperD2uibxya+" +
            "9dWxiasLglblVQnQaAUoklh1XVfhFzMfLxWVOg9HbwAQ3Pmisl1pBMGY8sm8CiKn018rw8CwMXuZs5yzCQRmKVC8plj4+19e1POW" +
            "JVJYL4ujUPcNyeV9SAATcRu1AKReM3kENwhgYrjWVGLuKWujH6lFHyJuvrWvETwQxN6lBf8deayLAJzne2sFwc1U/g8Smjl5Lk5u" +
            "rpj8BG0bisbFhjnKo6yawWafTu7PepxOoT46OWHKJ5gjCZ7MsJYCaAlTNnf8BgRWNebRPI6VJ+OG46ztKsDUcw9cX8zNaPHpbBzo" +
            "Xzcf99OJ2M1fm9EQqiAkWc1qAECCM5nVzAQN4NZy9X6ArnpjX9e941pvqo80yWqIAiFQOsvz3rJUVm46kKEfcLKvnDjz82qmiMoT" +
            "IuQ+z9SzkwmYOOszzAAkyBPIKfLTIgyAoTjZKwEVNWk2RATBDEME4RH6Lil4HzjZkS/aHsW33VsNv/v0CVJCOlMmxwAy6Tw+6e3l" +
            "AVA/HzJMHityiHouL/gnJ2AtQVISpKhfSkAKIiUBKQAlidThl3AESEmCkoAjiBwJOALkpv8PjgS5gtiRRG56O7vpbeSBwf81NvH7" +
            "W6J4PPsjaW8SAD+p1W6+qOj9ecKm6b5j5nSU3cmOevUKJf9kb5LNPZ4BXF70fzMGj2VZExEJAnB/LfhKlvVMp51EIwNYJOXKPAQV" +
            "ABAgxhJ+No9jdQqaWTOzzqPvngieICI0WUEhBbnZRzlOLkYGhquZj5MzgTEmMQiUgJ/H8YjheAQxMcfbsob43zjQv27D4FBbtVa0" +
            "AzYA0GYwAxqcjwcAwQg073A6W24rV+5bLMVrb+gu3Tyhk01Z210bJ1WP0HdZwb/0O+Vq0xMB8hSVwMIQle1KXXjlUnpdz7w23a/Z" +
            "LjCAoTgph4xM5b8Nj436Z5NWSueGZUV51VrXfUOVMTQYJz/aGkX3PBclu3YnSZjbA+hQ0o0mkjxEsmRyRc49183SqG7Iq6xTCSr9" +
            "9tJF26c+OD7sZ568zo3/x4d+5vr/qVe+GeZ0DGj9ezBhwIDYGMCAKa3kYhgDGCYO/RPIk+XpMDp4QOufLpKi+T7a+tuQwfE1pcKL" +
            "bh4r35plTYulUCc58iVgaDQ7orAxCthQ+Ggt3J5lPUeinURjSYileYrGsjH7Mh+ng0irOSkhIHOFq2ByZYbArCR2sya8Dq0Fqn6s" +
            "tkouJQCYOATIz+OxCiK3IIRCTiafR2PD4NAmK/6Pjg0AtBmTZjU5ZJ0IYFEXqvMRANAAvj1R+foZjvrMcsd5kWFTy2EsChTQfUHB" +
            "f1umAAA6R1RuHOh/b+PnDYNDH5mju2lb0n7N/ISXIHKybNbahSozD8bxLSe56mWU4eQw+Zlk1ppQA0j2SXn+ItCFy6S88lzPHUnA" +
            "FcMcHUjMI7u0vndXHG/aFek9u5O4liDdLTU2KR39pB6DRgVAXv2dIs1mt0UsavJ8SEiyfsQa76cDOtmcfWXHgKf9UF94OjauPZ7X" +
            "+UADuKca/ONLuwobiUg0syFv/D4RiUt873e+MVa+NUs6+uJC4VwCMQgik7Alkk/FwaeCOThXt5NoVMSeAYzMSTRWmMfaTTTOJRpo" +
            "7A8yv5aS4GZp5xBMbl7PezpemrkdX8vEoOpI9OYR6KC0mkvOx+O04v/o2ABAm3Fo05nTfOZ5zn6OG2O+Ol55328v7Xs2ZNSyHq+x" +
            "mVgi5fNWKeXvSpKgqeOgXlmRk6hUcyQqp4r/xvUTLQjQCILl4b4OpJnXudhQHvX+AEgCBIgkgJA5lwfCAB4JopsGHOdVBtmCa8Ah" +
            "4UYAG3BIBKEIvgKdRJz+v24p1q5h51Vc8HX9i58OaH3friS5c1eUPDaYJM/tipPxpN74mzDzfAQb5wvNbAw4JmTP1AmCK/PI+OWE" +
            "Zo6ZOSaijt4HCJDTTs/rfPDTanDv9aVipAg+MaPZajtmNoukuGyt5y15IgwPNrue5xW8X50s4c/QAuCSWHRvNfzvZtdxLNpJNBKT" +
            "R6B8/IhAyjAn7Sga5wrDrDWgm23DmIogODJDuaoU5Ob1WhJBAW1SJjYNTYjqZ5rMbzPB5Bpmc6K8X9uVjv7iX4g0zGo6Ofu5KYpG" +
            "Hq2Ff7Xed99lGDE1WRIITKkCIHjnFbzzd00k9zZznENjgHIyAWJqugfQcmwa2cm8jHUkceEXe7tfoZkjQXAkkxIER1L9ckrfsUzN" +
            "nTwJdgWEk2702JUQriC4kuEJIleCPUnkE8hTxB5BeIrgEcFTTL4guAR4EuR+Ynh07QNBuCuPx3J/rfbgy7qLIYEEg00ewhSYUhWQ" +
            "wkzQjT5hQYd/T/QL+YIVjnzhpb7vKoIPEHbF0fe2xfo7z0TRvdujeHfNcBIwm7Cziy7qYwDzyRoSw8kj45cXBjCGKZn++nYaBFIi" +
            "jbmdMAJoRGv9TBh9bq3vvl1kMPolIpEwxq4p+W96Kgw/2oyKWSqFWi7lVZQx+09EoqLNjs1hvG8uXsd2Eo2OyM+cmQiKAd2OonGu" +
            "SPcHnORhqSIYbhZvlph5IvMiGhBLV6DQjq+lYY4BQh4tABLkaj5hTtdtS0d/8S9E6uNqchOqxDTv/c8M4LuVyifOLfjvM6zH8jhJ" +
            "E1id7jovANB0AEDnKCoFsV/JMagikGaOj8RSKZUgkARIgIQk0IFEBwt57I9mTgxzInLKTt7YXfrm1JL1ek/yz/Qbc2P8ILHheq/x" +
            "1H5jpD3JBkg9NtJo+GHvb9bENY20+oWYZS6mE3UOaJM8HcafPst3fi0dAZVTH+kRmH5cBgwxCxCBAGbiMGLUiIxYodTzT3LUy64r" +
            "FXoAiC1R/G9PBuGXNoXRIwe1ro5rk3SiS3wqkhGLHLKGROQKQLSLUNUMjfnpDptTGpUV7fK8zhf3BMF/nu47bxDIZkLGhPhcz/29" +
            "HiH+ddSYWb8fnlf0L8l6jmPAKKbSI2H4F8kcfa+1k2gUhPw8Kyj9jmlH0ThXGIYBs87qMwWk/egyQ9I9MDyeV2WJAIQL4bXja8nM" +
            "sWAIpoyfdWZDEr7OwefMkg0bAGgz8s5+KgFftqD/eVuUVHZE0VdXOvKGPI5HROIUR71GAn/f7BNj8hSVRPJdi3t/RzNiSZMZZJcI" +
            "jgK5xOwqIpfSbLGvSLgE1LPE5CqwR0SeYvIEsS9AniTyIzaOS+L/Tt4N8C8fXrnsXwhp7RUBkCB85MDIaXfXgm0LdcNrAJ1XdpKI" +
            "xLjRs+tP5sn/1A9yhOPO4DAC5MqcRd83J8ofW+v1vWO+S7frXQ2H30YQAIEJcQKMxkYPE5FY46hXn+E6v/JagvtUEH3swSD8t01h" +
            "9PT+RAfz2Y6RFc1sNHGkQKWsx5KAEm1Uqn5o1GY7bjdnAbEUR4+fLlgeqIW7f767a+ciRb1ZgoDMbHwSyy4oeGvvqtSemu336wWe" +
            "9xZJXADoZ4KGs1gEfClW3lsNvjtXgcJ2Eo2xQcUwjMijyhMkPKJSh3+KZ0UjWJ9HSToRVBYPkYB5PL8gP8EX6BVEqXN1m+AQYED5" +
            "jDokEhIQtgKg9dgAQBuimbVhRLlknRgtGz31UBB9tt8pXpdH+SwzmyKJVascp7AjjpvyFtA5ikow64t87y+RfnEYAyQNl2piSocO" +
            "cOpezYcinYYJhgEQKD35pWbsYCBOwDEYiFj/1pR7+hnhKpkKCXMuI4TalYWSnSSCEjmb3eyMk9q91fADV5UK/2wIlbmsApgtjXUk" +
            "4InYmDEiEqd46vVn+95vjWjz+E+q1fc/UAt/tD2KJzqhIsAAbJjjPEQDkLYAtEumul7doDtd/4u0pUd2+MNoikeC8BNXFQv/nyvQ" +
            "3ex5gIhExDh4RbHw7nuqwbv1cQJ0Gwf6L9kwOPQAACyX0lmk1EUCcEzqJ9HUeUiAvL1JctvuJBmfq89GO4nGkM0o5TVEiCE8oiK1" +
            "mWicSwxgNFMubQ+UjiLN0gJQYeKE0979jC8Ao4fkSfKQx25bUCDReK9n9hRngAJjRm0FQOtpi02j5XAMkHoA5IAk8rO41WbhoVrw" +
            "aONx1D3CmoaIBBNEv5LLm33TmhxFJRGJADwUgHcH4KEIfCBiDCeM0Rg8loAnNHHNEIdMiOv/NNJSveybj7qoXKgYsEmzkx1Omp3M" +
            "/Tx783j55l1x8i3JVJgc7ddmNMRAzBgd1ckmB+i9sbvrm+9d0vvAy3u6XniSkm0/ui3NGpKe3ufRDGkFQPt855r6GMA8HlsrEYCS" +
            "oDySqR3HPbXgzghmPwDKEgQ0ZMK1nvsby5U65pzvjQP9l0y9vLxYuEIRe4Zgmn0bMbNxiBY9WIs+Es7heaydRGPAmNBALucVACgK" +
            "sbhViZ5WYBiGCQlxDo70IIgMXjplbYYNc5zHk88g3S3F6izVJXNBlyRHgHP57hJM7pjmh/I4liUbbbMZ6XQ2DvRf2/iX9ViaWZuc" +
            "hKogdlo1e3qf1vGE0c+Bf7afuBkIwFIpT2r2wRwqee1siFjKBV7ymrYAdH4FgGBScg6ykyEzf2ls4n2jRj+qQN3tGgRoQERCE9fG" +
            "dLJJQfiv7+26fUNfz8cvLvgntXptx8IArAlRPqKBlAC1zefWgE06brbjEeIErWbcFSfBvsjczRnPlcwwxnDwvIJ3rXeM7UIj89+4" +
            "PNtzXucQ9aWjcZvfT/qC+h6sBndGc5jBbifRGBqeyGsvwsRJnxSnqQwBiU6j7seTzx4ZgMzw3h0xZl8MquTxvtKMZLGk85w2ey0X" +
            "C9VNGcxGp6II/pgxm+0IgNZjAwA5MF30Zw0CGMCYnL4css6rzcrOOL41YTQ1uu9ILHPkGbLJeMZkyWuHQ2nJ64LOeJnUlG9BZCcF" +
            "5qZaY1sUV/5zdOLtI1o/6BIWg0i2cxAAqLuOE1cOJMmTa1z3jb+2qOeJl3QVL24bVTwNBrNhjnMRDQQh2+hzm044QNIu62mW+qSK" +
            "tnle55v7guCmmuE9xGj6809EImDef6nv/3FRHDtI1RD/q5T0e6VcR5yaEE7/vS4h39H4d6zjKRLdz4bx54e1zjw2+Fi0k2icMOYg" +
            "M4cih/MKM+k+QetUTn1KnYABG8MwyEnDZKnSG9Z6VBtTyWMtzBwsV/I6l9onUAwAS6RY6qQ+OJn3FwR448ZsNW3U4nCiYgMAbYhh" +
            "aOQkVAmkssyrzcruxDzKxGEuB2OYxUKuazagYUVl57DAspNz9mX+eBgd+NzI+Fu2R/q/SiRWC4gCM5t2DgQQIASRqrLeoRkTb+nr" +
            "eeDG7tK17fhlZCYHiGSn3jfcNhs7wzCGYPIIbrQSBkQ7VVbMN/fWas9UjRkESGVqA4CpDXjOdasdtWQmv395sXCNS7TEEEfT73e6" +
            "6D9aEICZTUHQqgeD8BNVnv0EgtkwB6Kx6a/gYa0PRIxyHmvRzMFyqa7xRHv4wMwHzOC8gjl0JHfbWTCiTS1mTAhkN+U14LgkZU+f" +
            "lJlNZ/NkhSPPdIgWMWUPAEii4sFYb56raR+WmXPCnDA6idSsJh+hKgTcLPNqs3JQ692auZbHY2HAlAStalb5GrBeCKKyMfe61euY" +
            "SxZYdnJOgzVPR/HYf4yM/96PKtV3OITeAomBjqkGgKmMa73tNb3d//vCUvG8Vq9pOobBmhEjn+9KkaVsOG/SIFs+m+hWIghC0MI+" +
            "Hx6LmIFnovjrCfMIA8Tc7CadUNW6fHmh8JrSDNoGT/fUjQWi5dM9bY4m9o90OxEJw2SeCMJHojmWA3MgGpvPGid6LGZMUA7nA0Mc" +
            "Llbq9F4hC1mP1SkYgNO2l3xaS7NUcwxrnUTMo0RQmb9ziRAzsMZRpztttPlZodT5vqBlyDruk9l4RO7uJHmqk6YBLVTaZjPSyWwY" +
            "HLrzWNdnS1qqnp9ZTSuNp0YSM5qAglxK3QD4ghY3G601vDBEJdU3vJ3+OI5FPTupOz47SfMj+vYkSfjlsYkv/cfo+MVb4/izvUKe" +
            "WSAxkAoCNpyX43TOEJEw4LBqzK7X9XXdutZ1elu9pqkwGEyI89hoCrSXUOXUM1yj8/cBQmBhnw+Px/214IfjxjwrmFyi5sy6iCAi" +
            "5v0X+t6f9MljG3Se6jilHhKnAdkMfl3C4k1B8E+j2uTWJng02ks0mnBSNGY9NzMhAWO1I085UYwwDMCGKMnDYJeQrQUAAEaM3sKM" +
            "JKvXFQEiMVw9xVVXFg8577eUAhGViFYAEMjBzJsI2Kv1vrbckJxgnCjnizknq+ifSr1MzRBD1J3jm4ZAaGUFQMAmMmzCvCo0XYEl" +
            "zbrvpl8aqajM+ry2lHkSla1g40D/azcMDt1cz04apF+obfladQn5hsbPZaO/fKTfmU/RFzFwdzXYti2Kf+9cz/vU5UX/3Ws991cN" +
            "GBXN25lMyIy2GRnYgIhEzGasW8h1r+oufeATI+O/P2FMW+wP6mMAdT4zmSjzRjNPDIMNc5IKomyPTjMnBRInOYJ6CBCE9CTdOFET" +
            "0qzp1OvpJR12/Wjw5CVPXmekEYxuKVAg0XMijUGbzuYoHhtO9GNLlLycQU233GlwbbGSZ5/hOafuSZKnjvYhvLjgPb8k5KmaOGg2" +
            "i83MpkuqpQ+Flc+Nm5mX/28c6H9d4+cNg0NfnenfTRWNWb9QsorGChsOmYeJ2CFTH0zY7FoIIjZcPcPzrru/Fj4+1ibnzrmkPlo5" +
            "tw+7yNhzvyvWD57p8j4P6Mu6t4zAI2e4zpu7hPj0mJn7wNjxWOs6y0qCTmZGxJStn1gyFYYTvalqTD5twZZM2ABAG9IQqnkci5CW" +
            "SOZxrGYIDMc63ZDkIOTY+ERLmw1oGLBh5qSdReVMIEBIWnif3Y0D/a9tXH74wPCPuI1fo6niv3H9KEEAIQBF8zjVd2+io71J9dEn" +
            "wvDdp7nO353nuzde6Bf+T0moNRFzUDO8l4nDZueGzwWCSJW13nxB0f/d9dXgn++rBTvaQcoxgw0jppwyTbKNzJ3qbTa5PM2eoKVP" +
            "BeE/DWverJkTnc5bTzRzZIBEgxPDSDSgTf3/G2atAa3r4wjTS2id9mo3Lo0GjGY25rBLsAEbnWZ1UTYmCU9Q8d/g8TD671WuvK5A" +
            "YrUBh818tolITGgz+jzfe+ejQfhHI/rIwnyN67zQl+hPDIYxbX9RNvozRyr3Lxv9manXBcibMLz32SjeOtMT/VTx37g+0yBAu4nG" +
            "vUny8BpXjVF6nEzrCsEjZznO27qF+GQ7iMa5hhnMjGT6e69ZZMbz+6442VozerAg1XINzmRmmbCZWOU4V/Q7asmuJNmV5Vh5sNbz" +
            "Lu2T8tw02Nf888QM4xAWbY7ijVVj4jzXaGmOBSciFgIMNiYnoZpHeVMWNJiZGyW02b97GTDNmhqaND+0EHaJacnrPIrK+WDD4NDN" +
            "jQqAsz13cV7ZybyZLv6n3j49CEAt7PseSnQ0lOitTwTRx/5H1T57quuccZbnvuwsz31Xn5RrYmZEhodj5jEmxO0QEKhqM/7iruIf" +
            "bY6i944eRXzMJwwAxDqvjWY7laozmDmnjGifUMtvGR/58HNxUsllcZZZ81AQPH5Z0X+8y6EzGWhqg02AiJkPrvO9312u5F+NaDM6" +
            "/XfWeW7fIkFrmSlmGBzp63h6EGC6+GeGKZBY8Ugt/OBIomckWKeL/6m3zyQI0G6icWecPHKe5sGSEKdlNUrWzBMrXHnRakf1DybJ" +
            "c1mO1QkYpCWCeQVmsybJnovj/WXDO5Y6fGViuJL1ezRgxvm++5LNYfjZCdM6Lx9FhJNceZkj0BsxhjMdjBi+kF1bwvjWUW06fhz3" +
            "QqAtsj+Ww6m3AORmViNbWC4uQWTAnEcQQoBUZDDW7AaaGWkFQIeXz7dSVM41GwaHbgYaX/D5+GC0EgGCJLR0RPOYMWZLFI//oFx9" +
            "8KbR8b/90P7hM//fgdE1352ovPyZKP43AaF6hVzbLeU6F7RcMhWAtER3Pr0DiEgE4KH1nvubK5Xqma/7PRYMsGbKrQKgnVoAOE2J" +
            "as5BEBkwFknZnce6LM0xrI3elcQ/1Ywoi+muAceeILHe8y5yj1Bsd77vXd2j5DkaXD2W0Ckb/ZnGv5/9v4ySFMWHg/Bro7Mo/89C" +
            "u4nGnVEyWDZmhyTkMF+dUTUcXVL039QnRNtUGc0VnHYD6TxeSwDIOkVkRBt90JgniMnN7ANAJKqGd13ou+/vV6ory7GycqHvDaxQ" +
            "6iptqJbV4JBA0gDYESVbWh7ZtwCwFQBtSWpWwyaP7GerWwDq952PiCCIRFMVzY4BnCIq2yunPDsIBFrgJoAMZhBMHl/wiUGwSMnz" +
            "PZp9vzFPua1RL32sN7NhTgxTqMGhYYTEWkbMNW6DdxwjFQnD2tR2xMmOxwLaWRB0q0P0Z4uELJ3kyIHVjnPRGlfdcJJSr5BSFDWb" +
            "cW2olqTlfzy1SmAuKgYam4yzPPfCZ6P49laXddfvPb+NJmUfFZUXJn2Lm5zMZiGPMJlk40D/qxo/bxgcuiWHu7Icg0dq0Q/OdJzX" +
            "LlbqeQmbiWbbACpGH7jE93/7nmrtJ3sSfVh2esBRVxdAK2psdjf7+Zckuofi5NFdcby7mb9vhnYTjdviuDKhzTbloBQzj2U5lxKR" +
            "CIzZdb7n/PFqR/3baBjtz7K2dic1MOXcsshHOnfNlq1hdOdZrvNkgcQqk7GiI2Eztkw5Z5/je5c8G8W3t0owX+h5Ny4W4pIIfCDL" +
            "xIrU/V/0PxtFXxzWeiLPNVqap202I5ZDcF2o5lGaCWQvVctCUQiXQE4exxKA0mTKTVcA5Cgq5xoGaMrkBAGQEGlCWbgEOER+Wt8x" +
            "vwpp40D/usbPGwaHNs3V/Zgcs5PdUqz9n3Lljc9FyUMMmCk9xjq9hDFgrRnT+oyZNWAMg+t/wzq1weUPr1z+MyPr3jk49DAD52Rd" +
            "73xRY+aaZg1A74WOnokw4lLwuCT6ggKo31E9JzvqtDWOc9mpjvP6biXWcuo1GE8PBADpJjTrmuob2fEzXOfGHiHu2q91S3sFGQzD" +
            "nDAx5RHDaafxnfVNdJ7BjcMe21Tx37hugwBzyyNBuPfaUuHeZQrP10RNt2NEjOFTPPWqVY6zbE+iBxu3n+e7yxYJOjsBmj42M5uS" +
            "FKseqgUfOKD1jPulNwwOffVIbQAz9wBoP9G4I0nuOoOdtwqQk9XzRoNrvlA9VxYLr9sWx58om4VrisHMYALndl7OwZtlcxQ9e4Uu" +
            "PLzGFWtDw7VMAR2QGNd67zXFwt8/GYQv3hzFY1nXN/P7TgPfF/jeitN853UGyOwXRARREKLv8SD6j31JYg0A2wQbADgGGwf6X9D4" +
            "ecPg0I/m635NKlRzNAFsXbl4jxAlh1DM6XBOzfCQaTKdmrpe5yMqtUF1kZIXNrLKx3KpbmSNGQzNiDg1xooYiBNGwMRhYuqXzCEz" +
            "hQk4ZOZIg2qGTaRBUQKOGBztTcSyg4keNPM8R3Wq+G9cn6sgAKfZ5lxaALqE8O+vhj94Koqy9bBNYcPg0MMbB/ovnHo9r2O3igRA" +
            "wvVOWQCjYTSyJYweIMIDhvGvS5V0znCdU873vVec4qrXeKA+gEUjq51XRUAETAw4zo0lIf6i5QEABjOxbpdxU3nChyYc5OVv0DaP" +
            "7UTm2TC+/XRX/ZICFQwQUhPfd8xsNAPn+M6LN4XR58t1Z/mzPPfyJUpdloDLzX7WiSAcEngyjH842/7m6UGA2UwBaEfRuCmMHryg" +
            "4N27QsoXxeBMIk8QqTGttz2v4P/DI0H47XtqwY6s62tXUj8nyuW8DORz7toV62B3nNxzmuO8PXsbAETI5mC/41xyZbHwqu1x/Llw" +
            "nnZ7DMAh4Kqi/6bJ7H+Gx8MMIyAKNWMOPB1GD9rm//bBBgCOwlTx37g+X0EAZhiTuuvkZjyVx3GaoUeKRQ6h1+TQBqBA/pg2W2M0" +
            "14s0JeOVmV4lLvzGePn6p8LowbQ8fNKd2jTcqXWaGm04VnP9ErpuR1zPMLfngPZpTBf/U2+fiyBAI26ShzgxYHRL0QVkNLGZxkIQ" +
            "/ceCkQYFGpvlvYmO9yV6y4+rwT+5oH+6sOCd/MIu/3f6pfNCRSgRkcgjCGDAlaVSnt0lqIAMmcY8SD/bFDPnY0Y5XyMhZ4JJq4cM" +
            "g3PpJpJt9NhOZB4Nw4cvKHh3rHHVL4ZswmY65tI+ZLPnQs//nbtU8LVyZCYcAlY76jKXaFFsTNMl64qob0cUfW9PHO9r5u9nI/qn" +
            "0o6i8akwGtmfJA8OKPXqyJiRrOdODa5JgeL13aU/2xEn796zQLOtafASOq/zcl7nrseC8LYzPeeOxVJelIAzlboTSIwkydbndxX+" +
            "fXsc339HpfZkHmucCS8ulZ53tue+N2YeY2T9TmcUpVh9fzX4/cE4GclvlZas2Ij9EZgu/o93e97kWZqZjp5q3eu8XMnTiiRWM3GU" +
            "9VhCwB83ZkfMzWnmPEWlTwLPRvHjT4XRyKYwGtkcxWPPRPHEtjiubI+T2mCcBHsSHe5NdHxA62RYGz1mjJkwbKrMHDBzjM4Q/63A" +
            "5JydbGUbzEKisdWKwLi3Fuz40P7R3/v86PjL9yXJT4nhgEhmNQtiZiOJ0CtFbw5LzkS9eie39yFl7BvOk7S6gXSGEeSHMb0nenq5" +
            "vy3/nx8G4yTYFSU/EQw/S99uDDO2wlEXnuI6pwLAOZ7Xv0ypyyPmkWbn1jOz6SK5/PEg+vehZObl/3lwuGjMTl6icXMY/3DC6GcF" +
            "RCHrsQSRmtB60zrP/ZUbSsXXOQvUKKj+PZSLfwmQGkzncZyHgnD3zjj+nidoWWbTPILQ4JAZyUu7uj56tucuyWONx+MC3+2/rsv/" +
            "B0nkG2punGgDZjYC5DATHg2ib47VK4ks7YHdFLchdXOm3Hw/WukYv1jKUz2iJcgYpmVmo0Bi3JihkE1zLQA5ikoGo0CU+QvbcmQ4" +
            "5+xkO2VeFxoPBeGeTw+P/+r2OLnZBfXk4YKcpFUb87LhORZpKw8nOWYN2+Z92BBEObYA/Mxj2zA4dEvjXx73YZkZm+LoroPa3CdB" +
            "paaFCANVNuYcz32lBLDGddYtEeKqGFxu9j1DRFID2BrF9wXz3MLWrqLx/lrw6I5If82n7KKxwWiSbHthV+ELN3Z3zUvSajb0CiFe" +
            "0V26+jTXadrhvtEiiFz2cvkZZTOAp4L4B+OJeVxBNP/ZqyOIVNmYZ1a58rrX9HT//amOU8pjnUdjrev0vqan+2PdQp6VgCfyaJXx" +
            "pVj9aFD7wJNhuC370Sx5YgMAbUhqAsi5mdW1atPZK4ToJjrFpK3FGaOhJCQBB7XeFTd5UqqbAGomKypny9HK/OfMA2COs5OWfNmr" +
            "dfy9icrfHUiSux1Qb/YqAMAn0dUOL5oBac7NKK99zhncuMgpI9rKaTOWw3kyiHbuSpIfuKBFzffqkwg17zrNdd54VbFw1gopz5GC" +
            "XKTCa9YwYDzQsmfD+DO74mRvM8fIQruKxhFt9OYo+k4MHhMgL4+9kgbXIpgDL+0q/efLukqX5bHOPLiw4PW/f9ni719bLPy1yDCq" +
            "ktMMQS7jpYHUYDqP4wDAT2u1TU+F0b/5klalbXHZCj2JoIYT/fhZnvOOt/Z1fWyd6y7Ka61TX4DzPHfZW3p7Ni5T8soYPJ61na+e" +
            "/ffYcHBvNfzCiJ6fcZ+WmWO/sI/A0Xr9588DgJGnUG1Vb+YZrrNysVLnJUAmR1QAIIYMDZLhRB9s9hjplwblmQFom838fDBd7M/l" +
            "FID5yE5a8uXxMDqwJUq+7BD1Zv28p0ZE5IsWl7DWRUOSRxUVo73OGfVAc26bMplTRtSSnbIxZnuU3KXBEXHz574EpuIL6r++VPy/" +
            "J7vyZTVtdjX72WZm0yVl31NR9NXBJAmaXVOztLNovL8W3P9sFH/OJ7EiDyNVQaRqhvcpcOmVPaWv/3x36QWtPPGsdpT/3iW9f/qO" +
            "Rd3/2yvFRQm4nOV1YDCY2vPcFTNwXy342t5I/zD9LuRse19AEFgd0MmTp3ve2962qOfmFxQL693m4yeTNHJpL+8uXfVLi7q/usSR" +
            "l8fgMph1VvFPRMIXYtX9tfCPHw+jBWtI2cnYAMBRmC7253MKAOduVtOaFoAzfffSxVJcpsHVrMdyBHp3x8m3K8Y03TeYt6g8EU2v" +
            "NgwObWr8m8v7yTs7eSK+Vq1gRxw/UjbmGcHkZT8az/OQyyOtIPUAyOt4eYqGrHD6H4P8MqL2M9ZGbArDR3cnybccokXNZ5UJgTH7" +
            "lrviBYukulCDm/7+lRClMZ3s2x7FjzV7jCy0s2jcm+j4/lrw+SrMLslUyKMVQBKpCptBQXBe2dP1/V9e1P225UrmMpJ5pqxU0tvQ" +
            "1/tr713Sd/sZnvMWAjERGwaImjWSSGHD1HbVHA0eCsI9jwbhxxyIZQyiPKo6BEiMaP34Ukde/ea+7p+8bVHPb5zve8t8av55vKpY" +
            "OP23l/T++Q1dxU92C3mmAVeyiv/6iuGAekd0cvf/VmtfKtve/7akbTYj7ch8iv6p1IWqOTSRMxuC5v91XiqFOtmRLxSAALNGxmii" +
            "Q7Jvjw7vGjOmaVfbw0VlDs+rzSrPGVOyk3kFwexrNQ8c1Hr/hNZblyp1hQGa/qwSAM2IWz8yiMFAQgSRz+iw9jln5DniELDnw3Zj" +
            "SxSPbY+SW9e4zpsjQweaOQYRBIFEzBgFGI2Rn7OFmU1RiBWbwvijO+J43sv/G8toZ9F4V6X2xOmu83dXlwr/Vja0OY+JKpJIBcbs" +
            "UxCVF5ZK/7FKqeturwR/9XAQbK2YuQuvnuu5S68tFt52iuf+gkfoI4KHtJrKgKgxErX5FoD0n05NLnPZy+W+R76jWv3uSkf97dme" +
            "+zs1MoNZX8/0swi3ovUzElS4tlT413ML7u89Vo3+4Zk4umtPoncfSJLyqDbJ0aJci6VQJymn7wzPOX+NUteucuWLuqRYpw3VYjZj" +
            "6f1krN6rG/8JoHRbufa7m8LIOv+3KTYA0IbUT2ca3Lni53mFwiUnO+7rQ+b92QK96QnJEaR2RPGPs/QRWVHZOdSzk7lkaxZKdjKf" +
            "cODcEjFiDaoSsWx2scwwRICpTyFsJXUnyhzPGe3zPuQ0/Z+bv4HMYS66JV+2RtE9l2pvuwB5hrilI+F8Qf4zUfzdvYnOPBGoGdpd" +
            "NCYAflIN/vtkx7lxhSOeH4GG6+fCTJ9PQaQ0m9qoNptO97y3new4r74w9P7q4Vr49W1RvGN3TqMC17pO73m+d/laz311rxBneQIr" +
            "FOAxpROPGelejuuTmOpxgKaov5a5ZJXT/UH+7UtDiY7uqFT/30pHXNMt5FkxYSyv19Mwh8M6edKB6L62q/DJq1DAUBx/byhJfjym" +
            "eUfAPJJw+nlXBM8lUSoKWtolxECPEGculvISl7AkYYwkzKMMkznYBBwq/fdAK+6tBu+7q1J7KOsxLXOHDQC0IXWhmraMZj8W5Dxt" +
            "OhsCZZmUzoUF75cdoDcAT2QZRQQAxORVjN43GCfPZjlOQ1Tm0Va8UERlu1LPTpq8spNyAZzrGMBJSnkCoFb00M4Ej+C6gpYwk256" +
            "k00MAUJguJLv6pqAAQOTSwUAA6A26pPntBoqF6OZ+pdV2zw2S8rmMH7u2Si56Rzf/f2KMc/lsclvBkWie1+sH90exU+14v6BzhCN" +
            "T4XR8O2V6p+9rqf7OxIoJGQqGRLlkzRe9zGdPClBhcsK/ocu9Ly/eCaOPrMtSr63J04270/0/oNal8eMiaNjFAf4RNQrhVomZe9J" +
            "jlqz2lEXLVXywi6iVUUhV7uExQAME7RhjsF0WFY5PTKJjBUAzAydS2UWz90e+aEgHFpelr/36p6u7xPDYXBY96HKPCmHAKHBtVGd" +
            "bCIiuUiJi5cp/0WKyJ168LSNjaEZkWGuaqCmmasB8yAAEEjkKf5dosXPBNG/fbtc+Wx1nid9WGaH/cJuQxpCNbfSzHkSqo1P+ou6" +
            "ij+3xlFvDsF7Mh+T2RRILHs6jD8+lCSZSokaojLH2fL28zNH5JmdrG/WFoTfyfm+e/4VxcLv/rRa+8eHgvCRfYmOW72mqfQK2ddN" +
            "dGbCCJrf3pFMmFEzZiLPtTULM+XSJw80fy7eOND/7g2DQx/NYw0N5iAjagOiObBxoP/6xs8bBoduy3KsfVrHz8bRbRcUvD9tlfhn" +
            "ZlOQYtXTYfSv26J4XyvWAHSOaLyjUntyiZS/fmN317cqzNs4l57sFEGkDBCO1AMBpzvO287xvN+qGjO6P0nuGNb8eJXN3sDwaJLO" +
            "oGdBEBLku4KKDlGXB1rkC1rsEy0vSjrJB62QRL5mREwcMRAzszmesMyyD2MAJic/h3rwcs68Eb5frj7QJcQbf66r9PWAzR7DHDNl" +
            "DwI0qD/HHDNGY5jRGb23KRX+edw/cEj8O6DevbH+31smKn+xJ9EtrTiyHB8rYNoQZuY8zWrymlc7E64o+KdcVfQ/xISQTfYvLiIS" +
            "rqDi1ij+3lDG0sE5EJV2wztH1LOTuVRrAAsnOxkyV8/wnDed4jpvujAMP/ZILfzsE2H0+M44adqcK09OdZ1LeqQ8dVQnm5rdYCgm" +
            "f1zrbTVufQVAutFEksdmrdks+caB/nc3LnMOArDJqc0GAHQbtGx0OlPFf+N61iDAM2H8+J44ub1X0Tmx4eH5DgTUDczwXJTcOWpa" +
            "Nwqsk0TjbeXqD5ZI+d7Liv4/VmB25hkESMvvmDCLNgAAIGZJREFUSTAQ19gM1jRDAN4yR17Tr8RLhIBLgKJ6TScDYEbCQKKZEwYi" +
            "BmKdjneOmBDHMCFAk6L+2MKfGMwksvSGplky0wl7OQbwrfHyDzyit17XVbwpMGaXYY4ZlLkdoB1oiH/JVBg15slbJsrveTqKx1q9" +
            "LsvxWRCb4oVG3Xk6x5Pb/JxkznLdvp/v7vqUT3RSYMzuPL6wFKh7X5L8ZHMYPZz1WHMgKm0AYI6oZyc5j+zkQipP1kBSNvqANlRb" +
            "67nvOstzf+u5KP7Ck0H0xafC6N4nwqjpMZlZucj3+s/x3F+vGrM3y95OCi4cSMwdo0a3xSaCmXM6ZzDEpPfVzN/TGwaHPjpXFQAg" +
            "ziUjGhiOVjny0vM892lPkK+IlASkIJISUAIkJUEKQMn0/ylBUBKkBMGRIJX+PziCyZGClQA5EuRJgiOIHAm4RHAUyCVmVxG5ROQq" +
            "sCtJ+AR4XUKseSaKvvCVsYmPHtDGBiQAbIvi4S1R/IVrHf/fY5jh+b5/B9Q7FCc/3Ba3rvwfQEeJxjFjzNfGy592BfWd77l/XCPs" +
            "zTMI0KBxPAbiiDEMmOFZNUlQ44LEjCu+6i9AFvGbVnN0ToIgBHDLRPm/HUG/emXB/5eYMWbSCotceu9bCREJBeoeNsn9Xx4rv/Ox" +
            "INrf6jVZZsaC2BQvNPIWqvNRqr7WdXrf0tfzmaVKXBnADOZxzHrp4Mr7auH7t0RxZmFjRWVHkV92kheOQZlhNmAIA07K2mwGkRxQ" +
            "6hdO7XF/6dI4+eEzUfyVbVF89+NB+NRePX9mWycp5b24VPr9ZY58wbjWT2ZxC3eE7DuYRI/sT3Q573U2gwHlljUkItXMeT1v8Q8A" +
            "nDZE59ITPaHNpot9/69e1FX6ZzM5bmXKfdWv8ZTbmaddr/8eA4lhGDASBhsAxgAJCMaADTExA6aelazfXfp7vhCri0Isz5RdXGBU" +
            "mXlLFN51VdE3AnA4x7GWxyP9DpcrHg3Cv9sUhi0VBp0mGg9onXxlbOIfnL7uwlmu+1sxMGKY47qLfseKxroPQ0YPAIapmwnmsB5I" +
            "mrtqjgYVw/zFkfEvlLXZd31X6XOaWRjiMI9pD62gMdrQJbFoSOs7vjw68Rubwni0xcuyzAIrYNqQPHsz58qsZiqXF/1TXtVd+tel" +
            "UlwVgHczZx8lAgAColDWvP2pMP7RsUxpZgrXRWVuPYALRFS2I3lmJxdSsGbqTPpG71+NzWBgWPQqce41TuHFFxa8Xc8reF/bleif" +
            "bI/jh58Oo2fn0nl7rev0vnlRz7+udtQbxrR+UmY531A6X3u/Nk9mmfiRF+kUANZ5GHExYAS3z/swFUT5ZESVgB+Cd+9N5jDpztN+" +
            "OMJLwswRUofxjmTD4NBteXoANHguSnZujeJPn+qot9TYDM6X4BAgJzBmdEec3B232A6sE0Xj3kTHXxiZ+L9v6uuK1vveuxODqmEO" +
            "GR2eOU5fhGweAAyTx2gcBs/bRKcYwM3j5e+PGfPSV/aUviSYCgQknRbYOWT4h8VPB9G/fmF04v/u1+3lR2Q5Pm2zGbEcIm+hOlel" +
            "6n1CyBu6Sz93RcH/yx4h1ldZ7wDyEf/MbLqlWHNXpfYrD1SD5zIvFsDf9i9bD+DLAL4MxlcyrQ8LR1S2I/XsYC5+DYKAiLmax7pm" +
            "dH9IP3CC0giRrNdHKoLQDJ4wRjerbOsZ28Oek8bnLTJmJIIZESDvNNd5x5me+64x7T2+t5j8eFibx/fEyePbo+TpbXF0oJzDDOiT" +
            "lPRe1l166yUF768B0hNab8ok/gEIFoWyNjt3xckTWdeXF0z5TA4BYNptcggjv4xoO5BOWoBEHhGbFpGX6J/KYJzUNoXRV9Z57q8H" +
            "hudFZDDDuAKL9yb6B1vC6Mn5uM9jrgedKRr3ax1/enj8r1/b2/3MVUX/nwWT0sS1Ts0cA+m2NOPaGZRPJUs9KDTnwZyp3FauPrI7" +
            "Tq5+bU/XPy9X8ipJotuAK+3+mjay/gqiZJij28q1X/rqePnWVq/L0hxWwLQphvIZnzEXZjXdQohLCt665/mFXzndU+8AYCqsn6Ps" +
            "J3UA6UnGJbFoKNa331cLv5lHWHHjQP/5U693Cfn6stGZggBiHjIAJyppECwfw6ayNsNne+7rAcAVVKz3FSsBOBLkCIIjuX5JcCSR" +
            "I8CeJHIFyJXELoFcBXIJ7CoSLgGeIngS5BOxp4g8YvKUgE9MniT4AnAE4BKRKwiqSwjxRBB+8dPDYxuadcg19S9gHKE6aGo/Z43N" +
            "IIGEQ7ToVMd5yxkOuVXf7BpP9BMTXHiuarB3VOttexK9aX+i94xpXR7TJjxacKIoiBZL6fVLtXSN65xzru++baWSN8SMSgIeZTYm" +
            "a6URM5uiECu2RNG/bw6jbVmOlSeGObe0NhFkuyjTerm97pSs00wgwIC5UwsA5gwGsCWMHqkYs0cyFTTxPJiGMjxSS3fH8f9ubg9T" +
            "sI4VjTVm/sLo+Jf2J8kzL+sufUYySgQyhjkGKFM//XzD6XPXMENp9hjgnM7LBBhJ86+Fngyj4ecOjLztdT1dbz6/4P+uR7RUgkTC" +
            "pgLkk0jLC2aY1MOGPJdoyY44+fLN4xN/aEv+OxsbAGhD6tI/N7f6rFk5IH2jrHGcrtM9Z+06z7nxLNf7tYIUqytabzXgOM82AyIS" +
            "jqBlD1fCf340CDOPDZou/htkCQIQAREjN5dywmTWGBIgkZZCU5o9BkkQCZq8FBIQgogcIhUYE+1Jkmq0gCaupm0w+cwoD5l3r/HU" +
            "G84ueO851HfMjWy6afQbG7ChyX5jNgYwSPuNEzDS62gIcBhDaf80gdJnvr5YJg6T1PenfkO9nMFwf9XwbpMh/6Rn2L87GQwgDkPm" +
            "ISISgiEXK/W8ZcTXgEnEzCNVxp6YzYgGAs0cg6Hrjk6SCM5qx/l+45jDif51CTiC2CUiEbI50HB+zmOz0jjGc1Hy/awTP/LEgHLp" +
            "kzcMM58TWY5Ho9Usj4xou2AAIwQkdXAFwFyxK0lGHgvCv39e0f/HCW02zbXAECCvnOitz0Xx3XN5PzNlIYjGW8vV+5+N4qtf19v1" +
            "NysddYMD0RuDy3NhEDgXMLPheql75jGAyGmiAyMRoJYkc6rM/LmxiZvWB+F3XtJd/O0BpV7aJcSpBkgScBUtfl0bGX8BUSgKsWpY" +
            "6/u/Ol6+8c5KbVMuX4qWltI2mxHLIeq9mXmWZs7qUC4BBRKiRwqvT8qu5UqeNKDUeae66mUDjvM6SeSWtdk+rpMnjzfrdbYwsykJ" +
            "ecpTQfR3PyhXvpPXcfOmrM2eC33vVxdLcapDKEkSngAcxWnGVxJcCbiC0gxymkkmX4I9QcKTDE+kGWRPENcv///27jxGzvMu4Pjv" +
            "97zvzB5en7GTjb1NA5SQliYIChQookiAUEGIIiSQChLCnBJQgdo/AFGBqDgE5QoCxCGDoKUHR6tCGqLEbUKbNqVJaUJs53JzbeKN" +
            "j13v7hzv9Tw//nhnvOPNOvZ63915Pfv9SNEczs48e878juf36LhTa0Sm4061qSqxk3JomEr5itn/Rpb3qUw6lceS9BN/de78D79Y" +
            "+GR4X5GqVVeddCrN3OT8ee/Pr+PpL76yxm/Q1fx+OrMNVYCDrX9o20oyQLwXaxfBllXFmYpOihwSjV5z8UeUL/o7ouj3Bu/dF0d/" +
            "3Qr+3f3PvOrf+zF103NFfvSL3eS+qh63AmZSWQdAqNO2ISs/t1F7HxecaW26LOpkwQd/LM3u+tbJiT/e7KCi18W3e9bnHzueprXY" +
            "zjMqQeNTWb70h2cWfvEHd019zzdOjP/aZKQzTXV7c7HFuraQl+sS50THIpF4rvAPPJ8Xp67+AUXMqknMmknYinkOr+ZEmi2cSLPf" +
            "+paJ8X94y46Jn98Xudv2uOi2SHVnbrJoWzgscCXo17Gmur0Np7tO5fmd/7rYfdvDSfJEO1gYkXzxtlebNyNYUb5QVTN52osVu5w7" +
            "uD9y8YRzjVi1rB6LuKi8HjVU46Zqc8zpxJRze3c6d2C3czddF0e33RBHb9kbRW8UEemGMN8N4YUglvfO9q3056ecAK77Tnv/6aOt" +
            "zh3zNT7GKbOwcCCKvv1QI/4hM8t6xzYGUSt6VeMQRIJeXDkOpuXUar2o5qZiUgZn3kTy3lvzK6nKjXudXgr+CV/RNO+6GNXqpJTj" +
            "ya86Pqlianv/TYSKmKnka32Bp1z0vrU+dspF7yuTANUxs9B7Mx0e6+Z/+1SWL1X5+BsVrKIZACZBVa7qFIDN4qs6aaMuVIKq0gFw" +
            "Cc9l+fMv5sXRPbHelgWZ37zWcZVIdfLlPDz0Ql5swXaDKzBCQWMhIv+21Lrns53u/W/buePHXzfW/NGd6r6m6WRHHmQxiOUiw20j" +
            "t3I7johq1FS318T02cz/8yda7d95LE3PbvCxzSrbzmG1Scw+2E2efbCb/Oobx8b2v2li7Pte04zeutu5W3dqdKtTbXqRdmGSVJkQ" +
            "GGjvb8ROpxrqdjdUx5d8eO7hbvrrD3WTjz2eZXNZVXsyURu1+KHHatZ/s7jhIYDLPjz+psnme79z6oa/6o9IGqwiDzxjvy1agol4" +
            "MSmCLRUi7fPBP3WhFUl7Z75WrAwC3IQFST/T7vzml5J0rqrHPjw79+ha2wA2MgPAqcZerNs1e/6ifyjPGpYpF/3QwPN8dPB/qfKd" +
            "aS8g3FBQWUcmYoHq5CsfoJdIqmpBw2a9oVxN0Ruez4sPHm137hz2mgaVydhK32j2B9QNPa3VOz5vxN7TmUi5JWXYC6ml04XvfilJ" +
            "/+z7du74eCbF/Ga9bDjRiUUfjp3M889syhNchVEMGk8VPjuysHTk5mbjw989NfljB+PorXtd9IZJ517nRZa9WWcrkwH9YFJVo6bo" +
            "3mbkrmv78Nznusm7P93ufPSZvKhk26SJiA/VvA6qSHA6nG6OS3ksTc8+lqb/uNe5D9w+MXbLzc3Gm/ZH0Rt3OffVeyJ9w5SLXqci" +
            "sQ/S8WKZqBXBNPcmWb/YFFSClhkYERFVk1hEnVOJI7UxZzoeOR2PRONYRdIgxfN5/m/P5vmdx5PsU1/O8rkkBN81G7k3YigN/Q8Y" +
            "XslELFT0QuVUmpnJ/DlfzF/tY/T+fGzai0e/Ahg5nfjvVudnPrHc/lzVz7E6CbDRAYCvZjD4799enQSo0Mi2vFY5fK0WKqhOXs0W" +
            "gLrqv1kcU7e/7e2pu5fbv33G+9p9z60suG2Ylr+rsdYi/C/7/820dl/vjQjlNgs6AC6ha2bHkuxz3zu1Q5xowypKbg0q2/9190uF" +
            "/68vdZOhT//vG+Wg8dksb//d/OLf7I/ckTdPTrz5lrHG9+7R6PV7Yvd1Uy56XW7WCiJdb5YEkbQXpFdTPVYTZ9qIVacilR1NF011" +
            "Qzh7PM3+9Avd5APHk+z5TgiVn+nacDYxqS42lZu0nMfgytkCKv1tk+V714HrFy5XCmETTuW6PP/aipdXiYUQ/P3t7on7290Tk071" +
            "KxvN626Io0P74+imXc4dmor04Li6A+Oq109GemhS3MFIdHfD6VSsGseqYmJSmEhulhUSlhKz0608PLkQ7Mmlwp88F8LJl/Li6bnC" +
            "n+mEkHctFO1g1UwhR62RAKih3rCaEavMrK0f/I+pHvhcp/vLH1pc/vhmPde7Tp0+9iO7p37xmycn3iciX96M51gd/A/evylJgBFt" +
            "ee1N1Rux3wETEYk2Up3sbTXZdK3g373WNoCq2v/7RYWmur15sOW7W52ffShJZ6t47KpV1fkYpH5bAPqDLEeFmprqxuZsjLq5ojh/" +
            "PMn+6Jax+Oe6Fmarrgyrqgti2emi+MK8rzzu2xitJqkcRAqt4fvnsz4Udy63H7hzWR54fbO57yvHGq+facRfv9e5W3bF0a27nHvD" +
            "bue+wouFECQxsSKoZa9WPTYRdSZORONIpenUGs60GZUn6sSRiiRBshfy7CPPZPl/nkizB57N8rlOMJ9u0hvZ3MxOZsV9De3+WieE" +
            "014kDya5NyuCSe7VytsiRTArvEjhzXwQKbyI793ng0khIjrv/blNWGalOsGs7AyQsyLyiIjIdZGLdzjX2OHc+KTTiTHVCSdlQUh7" +
            "WQ5v4nOzLDfLcrEiM8uTYFkSrEjNfGJmKfH+tlS7P2Cj4sjM9Jv61w/Pzj28no/tDasZqTdma+kF/2MN1b2f7ybv+qeFpb/f1OcT" +
            "EYLKa4OZWBix/cm96qTbUAdAecZZ2IoK8uokQJXBv6q6WGVPZrZ4T6vzk3e32g9V8diboYq5CyLlntg6HR06ionmct+xRBs5YmzU" +
            "LXhf/G+a/NPtE7velYRQafBvZZfLxGIIx06k2X1VPnYVYtELVWMTcU7FqUg8WDWW3mX/JfXi+8tr405lf+Fv29rVr8+JLJs/kWUP" +
            "iMgD03HUPNSID1wXRdP7XDSzK3IHdzi9cdy568ZVp6dUXzMeuYMN0Z2R6mSsGkfltH7xVr4Qpz6c7wR7thX8s0vBnjzji+PnivD0" +
            "XOGfmyuKs90Qim4oA8rNfvPaNbN7W51H7m11Htnkp6q1cz4U58pZWV0RWRj2enBtIQGwCQaD//7tdSUBTMRGLlC9mJmFSN1OJ+I+" +
            "1e78xIcXW5tW+V95zhENKnU0W15tRKuTGzr/2MTUdFzElnvnKW/qvs4qB/4NTBduRCI7l3148pOt7q/c3eo8JFKTjfFrCOWRrBum" +
            "akHL9vRaqHK+QZ24EeyIqpIXkSfT7IlWsNMTEs14sUR6g4FVNNZeUCx6iZZquXjozOrgeExVTmTpsf/pJie38vO6nNzMvpznn2l2" +
            "ur/eDeFMIZabaealVzUuq8XlpVjhTYog4n1ZLc6Difdivv8eYuEaqBr3zRU+myv8iyLyoog8HIvIniiKJ502JtWNTTgdb6qOOxUt" +
            "dweU30svFgqzvDApMrM8M8vSlcqxT81CRvEYuCaRAKih3gz4kdqb2dcPAsbUTXuT5f9otX/4ruX257fs+Tc5qGwF/9G1tgFs1gwA" +
            "NTUVc6NW8TIZvRkA/erkRoKTvDySLuyNo69o+TCfmy0GsVR6ZytXuNzKXCgIqUYN0Slvkj2bZh842u6+7+EkfenC/ze0Fb66qpKG" +
            "ZbJOY61NqsPKz60OS6lIr1vDqYoemZl+e//+w7NzHxvaompowfv0nlb7x756LP7+TpCXQ7Dcq2VBNPdm2eqW6qBW+FUt1aFsq74Q" +
            "JJeX4kXEznk/X9Ts54qq8YpCRM56X4iXfvUYwDZDAqCGTERG7Vg3kZWW/4nIvfZUln/8Q4utnz6WZluWRd+qoHJ1EmATBwBWElTW" +
            "Ue8YwJH7HehVJ6/amcJ3PrLU+o6bG/E3HYrj7zjYiH9gRxTtSbx1UrEFb2FZZLjHP/X1W/2daMOpjgez7Ezwn3k8yT54d6v9H3U+" +
            "5rOvtx2rmnWWybrGer7/mxnEmoiYih/8PbNe57OaOBFxIuqciDPtV4jFmZo6UScmsSuTTk5VY1mjpVpkpXL8ai3VIq/+B8wuurT+" +
            "34cLp6WG3r1OVFrqbvyN6/d/9+DHH5mZfjtJgBWtYPbRpda9InLvsNcCANh6JAA2weHZuYc3MgNARERGaG+mmQVRjXa46OZgln1y" +
            "ufuj/7nc+velELY0wNvKoHIzg/5B5b7iUTwFwCSIFKNWnXSi/a2VV6UVzI6WFaxHvqrZ+NBNjfj3b2zEtx6Mom+7qRn/wP44vjU3" +
            "kSyEpdxksVBri1Uz8flyVp1LrE7chJpIYnZ2yRcnXsiLT/53u/uvJ7N8ebPXUqX+DIArCY5FTcU01lUt1SLimqrNXc7d3GuzvexP" +
            "9mDw379dZRBrIhbMisKsk5otmFlaiKahrAB3vVnWuy8zs6wwy0w1K8QyK6vBWWEh67VR50Es90GLoJZ7k7wcuNVvr7Z8sKW6rB6L" +
            "D2K+vN+871WQe/eFlUsJ3qx3KSGIBS9ivmwtCd7EgpiVlyKFmf3FoRt+sKqvEwAAo4YEwCa5qqC/p+wAGG7785SL3tMK/r0beYx+" +
            "4D+hbqbh3NTxbvInd7c7v3ciyc7kVS10PesZwaDSRGSjQWUd9ZM1o9QFoOURfs5JNRMbT2Z562SWHxeR4zfG0Z3TcfxH18fRoek4" +
            "fv3BRvxtM3H8/Qei6NbCyq0DebAlb9L2at1VwXolVDVSE+fF0sxsPg12bjHYU0+l2Z2f7yafnSt8VuXzbQ2T3Cxth/BiO4STPlga" +
            "VDNvlgaxzJtmvYA58ybldZU0iOXeypbqUO6hzUVE5r1/Jq/JxOV2MHv/+eUPv//88oeHvRYAALB1SADUUFkc0i2Z9L2WKRe9p3+5" +
            "3iTAQNvvjh2RO6Si8niS/vm97c4fPJHmLy1vcdX/FcsLoxdUqkpcVVBZF/3qZC0ipQ0YrBqrShyrTbpN2Kt/qvDpqcKfEpFT46oP" +
            "XxdH/7I3cu/Z7dye6+P4tdfH7o03xPE3HnDRW/ZG0S2qIoWVicYiWGJqSTDNrazGFqZSyIWOa5PVP17Wq8iaaWEiuZfQLUS7abD5" +
            "M3nxhafz/FNPpPnjz+V5p+rPdSvlJnK01XnkaKszM+y14Modnp37GDMAAABYGwmAerJQtksOJVBtBf/e9QT/F471Et05FrkDDdF4" +
            "sfAnP91Nfub/kuzuk1n2Uh3OAzYRCXrtB5WDej8jWtcBcBvhTOMx1aYX3Te439ipxlYO+ordqinVIiv7jS81pXrwvrWs7De2C7dX" +
            "7zcOYiGYFMEsCyKZiaTeJDO11AfpFGppv6W6bJ+WVETkfAjH8k2eQ5GY2Yt5kbyYSyIiZ2ORp6ecu2+H08a4c/GYanNvFO3dE7nr" +
            "dzl3w87Izexy0WsmVW4cd3pgQt10Q/VAJNpQCU1V57xakgc7n5nMpxbOtbx9eSH4k0vBnj9X+Odfzv0Lp4pi4bT3w2juGUkEsRvD" +
            "1wsAgLWRAKihMuAwr0OsVK8V/JtJUDUnohqJTkYiEw2nuxrlPlc5V/jHHu9mf34ize56Os2eOudDd6v3+b8aK3vKh/p1vVImos4u" +
            "BPUX9huvHM0kTtWiSHRyXGU6VomGuuCKeRM55YsTx5L0jrbZnInkhYU8mGZBLC9MsrLyfOkjnLyIv3CflXuMB49y8rKy37h3X/Ai" +
            "IZj1LiV4sRBW7Tf2YhbKSykvRULvQPU6/mAVInI+BH8+iB849W2+oXKyIapxuRdA3UBWpByYKRbEpL+3uvd5j965cTVGEAsAAKpG" +
            "AqCGeoFqpbGEiQQthySXt3o10NWDrVTUSa+y6tQaYhpHok11Mh6XQagEEVkM/vGzPnz2TOr/9+XCPzpXFE+9nBen531onfW+ttO9" +
            "G6qTU5Ebj4LcInLx+caDU6rlwv3rqxqX1185pdqLfGv/332wo14sC2qZBU29WhJMUm+SBrG0MElNLPXW228cLPEqaTDJvIQsmJb7" +
            "jSXkJuoXfXihFeyabrVeLTGze1qdL97T6nxx2GsZVXk5G8CkJnvSAQAAsPlIANRQL2AsbJ1JgMtOqdbyCCexSJyaKwt8ar7cDlyY" +
            "hDQ36XizTm7SSs0WMrNziYVznWCnWyG83Ap2etH7M4shLCz50DrvfXfRh6K2Ef+AQsyeyLJPR8vyU4nZ+d706aI3sTpfmU5tvnfO" +
            "8UXnG/eqxQOX5XRqL73J1K+cWG1BzH53+sA3DK4jcvpdv/Ti6c/3Jlf3jrDauLqcLg4AqLd37t/36ODtO87O3z6stQAAthYJgBpS" +
            "ERlX3bU7dpNx0FuCWLDehOmglgXT3JslQSwNpkmhlgaz1JdHOCVeJF3rCKdyenVIctOOF0kLC53UrJWZdHKzThJCKzFrJWbdJFi3" +
            "G0LSMUs6wfKOBd8J13alMDORBzvJMw92kme26jmPzEx/y1r3/+WhG958eHbuwSqf65r+5gAAAADYdCQAaqhrZv++tPz+Tyy3P1iU" +
            "lWUbqBab77UG1HG/MQAAAACgnkgA1JCJyHKwsCyeGB8AAAAAUAkSAMAmOjw79+Ba2wCqbv8HrnXsSQYA1AlHsWJUjdzZ4UDdrA72" +
            "Cf4BAADqazD4X+s2cC2jAwDYAgT9AEbFkZnpd/SvH56d++dhrgUAqnapYP/IzPTb6QTAKKADAAAAXJHB4H+t2wAAoN5IAAAAAAAA" +
            "sA2QAAAAAAAAufTAP9r/MSpIAAAAgCuyes8/MwAAjKLVwT7BP0YJQwABAMAVI+gHsB0Q9GNUkQDAyDgyM/3W/vXDs3P3D3MtAAAA" +
            "AFA3bAHASBgM/te6DQAAAADbHR0AuCpHZqZ/oX/98OzcXwxzLQAAAACAy6MDAOs2GPyvdRsAAAAAUD90AKBWjsxMf2f/+uHZufuu" +
            "9OMOz87dzwwAAAAAALg0EgCojcHgv397vUmAqtcEAAAAAKOCLQBYt9V7/quYAbA6+L/c/QAAAACA9aEDAFeFwX+owpGZ6Xdwpjgw" +
            "eo7MTP9I//rh2bmPDHMtAABgBR0AAIbiyMz0OwYvAYyGweB/rdsAcC04MjP9tv5/w14LUCUSAKiFS+31X88MAFxb+pV/OgAAAECd" +
            "rA76SQJglJAAQG2sDvYJ/kcfwT8AAACwdZgBgFoh6AeAa9vh2bmPMAMAAIB6IgEAAAAqRdBfX+/cv+/RYa8BqLvDs3N3Dbb9H56d" +
            "u2uY6wGqpMNeAAAAq4OSO87O3z6stQCj6tWCf37nAGB7YAYAAADAiLtc5Z/OAADYHkgAAAAAjLjLVfjpAACA7YEEAAAAwDZwqSCf" +
            "4B8Atg+GAAIAAGwTBPsAsL3RAQAAAAAAwDZAAgAAAAAAgG2ABAAAAAAAANsACQAAAAAAALYBEgAAAAAAAGwDJAAAAAAAANgGSAAA" +
            "AIbqnfv3PTrsNQAAAGwHJAAAAENzqeCfpAAAAED1SAAAAIbickE+SQAAAIBqkQAAAAzFHWfnb9/IvwMAAGB9SAAAAIbmUkE+wT8A" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "oHL/D+jcH6pn3C4zAAAAAElFTkSuQmCC";

        private const string UmbralFrontPagePngBase64 =
            "iVBORw0KGgoAAAANSUhEUgAABAAAAAMACAIAAAA12IJaAAEAAElEQVR42uzddXgURx8H8D3Nxd3dhXggCe7uXqyl1F1oqVNKW9pS" +
            "l7deSkvx4u4SkhAIJMSIu7vn/N4/jh5HktvbnCR3yffz9HlKkrndud2Z3fntjtCy4z4nAAAAAABgaGASBEHDYQAAAAAAGAIk0gCA" +
            "IBAFAAAAAAAMhfY/QcdhAAAAAAAYOpjyP9DwGgAAAAAAYNCRSO7/G28AAAAAAACGEAQAAAAAAAAIAAAAAAAAAAEAAAAAAADoNSbJ" +
            "32gYFAwAAAAAoIck8sN+H4Q3AAAAAAAAQwgCAAAAAAAABAAAAAAAADAYMSmmw3AAAAAAAABdprjbv0oBgDQKwGEFAAAAANDN9j/F" +
            "dOgCBAAAAAAwhCAAAAAAAABAAAAAAAAAAIMRU7WPYUwwAAAAAMDAkkhU+RTeAAAAAAAADCEIAAAAAAAAhhCmmp+noTMQAAAAAEA/" +
            "kqjW9ec/eAMAAAAAADCEIAAAAAAAAEAAAAAAAAAACAAAAAAAAAABAAAAAAAAIAAAAAAAAAAEAAAAAAAAgAAAAAAAAAC0jolDAAAA" +
            "AKANaq7W1FdYnhUQAAAAAADofbNeGxlDqIAAAAAAAAD0oInfP18Q4QECAAAAAAC09Yf6MUFUgAAAAAAAAG19RAWIChAAAAAAAKDF" +
            "P1SPMOIBBAAAAAAAaO4P6VOAkAABAAAAAAAa/UP0BCEYQAAAAAAAgBb/0D13iAcQAAAAAOgusURSUFyXU1CdW1hbVdtS29Da2NzJ" +
            "4wu4PCGNIAwMmAZslpWFkZ21maO9uZ+XfYC3vZe7LR3tGzT6gdppHcBgYGjWblp23Oc0giAIGkEQ3b6L/Mmg0e6lkftRKyesoblj" +
            "3qP/G5BjsXpRzDNrxmsjM7t+eMzd2XqgzvHiJ3+urmtVcyPvvDBr1qRgkgR8gXDisq+ob3BUlPfn7y6W/vvYubRPfzytQq6eXj1u" +
            "zeJYjRylqpqWZc/+Khb3+R4TE+H51calWi3ADAadxWKYGBlYmBnaWZu5OFr4edmHBro4O1gMeP3icFjGHLaRkYG5KcfTzcbH3c7P" +
            "yy7Y35lO1/qVsYvLn//Yjx2d/G6/nzwmYPP6eTpyIRrAuj+A19I/Pn84wMdhcJQ3sViSeKvgYkJO4u3CltauPn3WwsxoZJTnpNEB" +
            "sZFeKrQVrqcUrd+8n0pKOp326VuLRg/3VvlrfvK/08fPp1FPv/2rtb6edgRBxCcXbPj4wIA3ZdYtH7Vu+WiCIBqbO+at+3FA8rBq" +
            "Ycwza8bJ/0bjmeFwWEYctrER29zU0NPVxtvD1s9TxfKvqbzt/P4xd2cr+d/8tivur3+v9/PB73Yj1v3ardnw6cHo+IFgWdL9b/f/" +
            "jzcAoMf2n7j90PwRLCZD/U3tOXZThdZ//xCJxCKRmMsV1De25xfXyX7v4mg5bVzQghnh1hbGA5U3LlfA5QoamjvKCCIjp1L6S0tz" +
            "o0mjA2ZPCvb3dtDers9cyerZ+icI4kpibkNzxwAeExgc5Y3HFx44efvfk7drVH2A0tzaeepS5qlLmQ62ZktmRy2eFcFmaeWeKxZL" +
            "Nn559KePV/p52aOQDPry39jcUUY0dSv/syYG+3vj7A/C2q09dJQD0F8NTe3n4+6qv522du7xC+l69/XLq5q27Y1f/OTPP/59hcsT" +
            "6E7Gmlo6D5y8ve61vz/4+nhdQ7uW9nLodEqvvxeKxEfP3kHtGDq0Ud7OXMlc/uyv//vrco3ar08Jgqiua/1h+6Xlz/x2ThPXK0VN" +
            "w9c/PlDb0IbyMDTL/2Ov//3B18frGttxQAZf7dYSvAEA/bb7yM2ZE4PV3MjhM6lcrkBPj4BAINp5KCnxVsHn7y5xsDXTqbydvZp1" +
            "9UbeOy/MmjTKX7NbTrtbLv8ypJsjZ1MfXhzLYOABx9CikfLW0tr16Y+nryblkaSxMDOaOXFYdLinl5uNuamhhJC0tHKLyuqvpxSe" +
            "vpypqC9BbUPbpq+OXbmeu+GZ6WYmHI1//frG9tc/+venLauMDNkoDEPQubi7cTfz33l+5kRNX28HDf2t3dqgc2MAerqalPfWp4fI" +
            "03ywfu6UMYEqbPyDr4+fvZol/XfPMQD9nJn+UVXbsuSpX8jTLJge/vrT09TckXwHVnNTw5N/v6DaeVHqm03LRoR5qN6AFooWP/lL" +
            "QxOlBycmRgZndr6k1QIslki6ugRdXH5NfWtpRWNKZtm1m/lUuic62Jr9/vnDluZGWs2eSCRu6+DWNbSnZZdfSshNyShVfpWhEe+8" +
            "MEv9OE3epq+OkT9u2fLGgvGxfvpyIeofVL7C609PWzA9XIWNT17xtSyKlo0B0LvyVlrRuP7DfytrmhUlYDDoqxfGPLwklmPA6jUB" +
            "lyf469/Efw4mkXQpdHWy+vK9JSqM4fljT/y2vfHkaWIjPD9/d4n6gyKWPfNrRXWz0lIhPwbAzdlq9w+PK93yE2/syMqtIr/Mnv7n" +
            "RaXb+eq38wdP3XsNKBsD0FNcUt5bnx1Wcj15de6UMQEqHKXN35yQ3ap6jgFQPzOy8p+eXXEpMSclo4xK+X/7+ZkqlH9NHSj5MQAz" +
            "Jwa/88JMlQthRXXzo+v/6uziK0358JLYp1aN0+varQI1xwDgCRnovV2Hb6j11OTqXYqt//5Bp9GMjdg2VibD/JxmTgx++/mZR7c9" +
            "99Jjk42NlDzVq65r/ei7k9rOHoNBtzAz8vW0Wzwz8ocPH/rpk1WOdubKLlLEp/87fTe/SlN5aGrpvJyYS57mwMkUVI1BoD/LW35x" +
            "7ZNv/kPSPmCzmJ+9tejJVWMVtQ8IguAYsJ5aNe6ztxeRdAguq2x88o1/issatHHErqcUffnrOd08mxKJBJP5qFb+F82M+H7zQz9t" +
            "WUml/H/245m7+dX6/t0FQtHGL49Saf37e9srCv8GWe3WcGMDFQz03Y3U4oKSOpU/vufoTR3/gkwGfdmcqO83P2Sq7MXi9duFN++U" +
            "9GfeQgOct335iKuTFXkyoUj82Y9nxBq69x89d0cgFJGnuZVeUlLRgNoxyGivvJVXNb3ywf62di5JmvdemjUyyovK1kZFeb/zItmD" +
            "z+bWzpc/2FutiS7IPR0+k6rmYxFttPvR9FdfSIDzH1887OpkqbT8b/1JY9fbgfLT31dyCmqUJjPksD94dS6TQScpY4OpdiMAgCHE" +
            "ztpUe434pJQiWfBAp9OsLU109jj4ezs8+/B4pcmOnE3t54yZmXA+fWuh0g73eUW1128Xqr87sVhyhNoYX1n3ABhMtFHeeHzhm58e" +
            "amzuIEkzc2LwpNF96CUyZUzgjAnDSBLUNbS//dlhpaGsan78+/KV67lo9w/K8v/JmxTLf5H+fs2EW4X7T9yiknL9k1NcHC1JSt3g" +
            "q90IAGCoiI30UvrAT+VuPLuP3H9ONiHWz97WVJcPxZwpoeamhuRpbqYW9/+DHw8X6+njg5QmO3dVA5MkxCfnU5y64fSlTP0d2w39" +
            "Wd6+23axqLSeJIEBm6m0e3dPz6wZTz4zYE5B9U87rmin8U188PXxrLyq/j87aPfrSPk/r2+T0sjUN7Z//P1JKiVo2rggRQ1xWTkc" +
            "fLUbAQAMFXQ67aF5w8nTCISif0/e7uuW84vr5DvMrFgQreuHgkZTOty5vZNXMxBvHidTGPyamlmm/o6od+5v7+SdoTyUHPSLBstb" +
            "Vm6V0vdmsyaFqPB60MbKhPwxIUEQ+4/fIpnPSh08vvCNLQeralv6ufWPwtkf5Z/C42qNXG/7n1gi+eCb41TmvXCyt3jtqalDs3Yj" +
            "AIChYubEYAszJZPbHD7d56k85R//hw9zDfJ11P1D4WCnfKLPhqaO/s9YWKCz0jS1DW1qrldQVtWUnFZMPf3BU7dRfQYlDZa3b7dd" +
            "UNpqnTs1VLV8zp2i5INiseSH7Re1dJQamzte+/Df9g4eCswgE9ov19sBsX1fIpXJjpgM+qZX5yid8fa7Py8O1tqtvqG+DsD7r8x5" +
            "/5U5uJroOAM2c/GsiD/2kM1/19rOPXExffGsSIrbrGt4YBGxlTr/+F/KxMhAaRqRSNz/GTPksA057C6ukhkbWtu5JHMsKHXodIrs" +
            "ah4Z4lZYUt/c2kmSPr+4Li27IjTAGZVI2y7sfkUfy1tqZplsRVVFHO3M/VVdYTfQ19HGyqSedHmmm3dKcgpr/LWziG9xecM7Ww9/" +
            "uXEpUwvLYkgkkuhwjxPbn5f+2M8rbzy7Zvxj/839YmAwMI2ZjS/P3vjy7MF6vVXNEyvHPrFyrGqfvZNVvn1/ArW9jFH6zC41q3xw" +
            "12414Q0A6IfFMyMN2Eou8XuPJVPv/r7/xC3hfw1lDxfrUVHeenEcmim8GLUwNxyQvCmdqJQgCLoaK4fw+MKTFzNkPz40d/icKSFK" +
            "P3XwJF4CDE4aKW9UBhrGRHiqnEkajaCySsn+48l93TKHQ7Vhl5xWsvWnM5pt98t6+TMZdHMzQ+l/JsYG/VkAOByWbNf938wdHOVf" +
            "p7S2cz/4+jjJFPsyw0PdVy6IUZrsX72t3QgANOyRV7aPXrhV+t+lhBzcPvWLuZmh0pVNKqqb40hX+JPp4vLl+wWuWBCtL9fJ0opG" +
            "8gRsFtPB1nxA8tbeyVN6ubTo4zpl8s5dzZLN4+ZgazZyuPeC6eFK73CXE3ObWjpRgzSlqrZFdiEdvXArXyAcqJyoX946u/jxyQVK" +
            "dxTsr9YbpBAKL6CuXM8TCPo2YYiXm83apSMpJj5xIf2vfxM11fQfmiV/7at/jVn0ufS/S4kD34TQ9vW2/235/lRtQ5vSZBZmRhtf" +
            "nq30lk25djupU6S1VLsRAAA8YMX8EUpbe7uPUJoP9Oi5NFm/WGsL4+njgvTiCHC5glvpJUofjSh9VaKlu5HSMRj2Nmbq9EM4ePp+" +
            "zLZgRjidRnO0M4+JVPL8RiAUHT13B9VnkNFIeUu8VUjlxuznZadOVn09lH+8s4t/sy+DW6QeXzF26liqK0//tivu/DXVp4XBxD6D" +
            "r/zrlP3Hb127ma80GY1GvPPiTCsLY6UpE29Tqt2+nnbqFG/t1W4EAAD3uThajo3xIU+Tnl2Rmaukz59YLNl//P6bwaVzo1gshl4c" +
            "ge3/JvL4QqVh0oDk7U5WudI06rxszcqtyim4t7Yli8WQjb5aNDNC6WcPn0ml8loZ9IhGyltymvJV8+h0mpuyaYjJubtYU0l2K620" +
            "r1um0Yh3XphFcYiLREJ89N3JtOwK1Vr/KHI6JY1C+Y9W43rbz3KLan/8m9KMmUtnR42M9KJWofpcu1UIA7RXuxEAADyASrc/pS8B" +
            "LiZky6bGM+SwF06P0Ivvfjkxd7ey1T1nTQqODHEbkOxRmXNa6aRpJA6evt+Vf/LoANmsULGRXo52Sro81da3UXm2BHpEI+WNyjT5" +
            "NpYmaj4gMDZiU+kcr9qc/SwW49O3Fjk7WFBJLBCI3vzkYHlVE8qPvjtHpfyP1483211c/sYvjlJZM8vP0+4ZCqth/lehqlWr3X0K" +
            "A7RauxEAANwX7O+ktMvdleu5lTXNFCOEeVND+3ngmgraO3jf/3npvS+OCEmn9xkT7fPGszMGJIcFJXVKexeMifYJDXRRbfstbV0X" +
            "rt3vdCv/1J9Oo82fHqY8fsCqwIOIRsqbUCQuLFU+RbettQYWB6SynHluUY1qGzc3M/zi3SWmJhxKVam167WPDrT+N5ZGETzy1/Hy" +
            "fyE+W0n5H6H69bafffHLeSpBKYfD2vTqXBaTUjSufu2mHgZotXYjAAC4b8V8JfN1isWSvccUDrpPySzLzr/3YIDBoC+bO1zXvqBY" +
            "Iuno5Nc3tqfdLT98JvXtzw7NW/e/PUdvknRiMWAzX3x00idvLhyQHp8trV1vfXqIvI+No735hmemq7yL4+fTZINN/b3sh/k5yf91" +
            "7pRQpXeF5LTisspGVJ9BQFPlrba+lUrHMAszDcyppXQBb4IguFwBlcWPeuXmbPXJGwsoVv+yysY3Pzmo6IEr+vrrfvl/+7PDFMr/" +
            "NL34OqcuZZy5kkkl5SuPTXZzptoZj2LtNldWu6lUB23Xbu0ZJOsAvP/lsfe/PIZLw1AwNsbH1dGyjPSBwfEL6Y8/NKbXR2Lyj/8n" +
            "jw5wsDXT6wLsaG8+e1LIohkR5mYDM/XnnazyD745Tr72sKuT1efvLramMGxLUUR0+Mz9UbyLeiz1YGFmNHGU/1nSRX8lEuLQ6dQX" +
            "101CDSL3+c9nP//5rM5mT4PljeKC2cZGGnhDaEztNWN1XYvKFTki2O3N52Z89N1Jiodxy/enuq2BM5Tb/Zu+OrbpKz1oQtzJKt/8" +
            "zYmaevLyb/n5O4utVL3e9qeyyqavfrtAJeXk0QGzJ4dQ33JNXRuVZCbUare0atAUzEHSD7UbAQAAQRAEnUZ7aP4I8jYKlys4fDZ1" +
            "zaLYbr8vrWhMSL7fF3ygxsuqycvNJnyYq5ebzfBQd1f1hieqQCQSt3fwahva0rLLL8XnpJCuNk+n0+ZOCX3x0UnU5yzvKel2kaxP" +
            "l6kJp9dpTxbOCCcPAAiCOHEx/clVY4fgfOF6TXvlrbWd0vq4hhwNFBhDaqWOYpYUmTkxuKyyieJ0n2evZjk7WDy+YgyBDj/6UP7T" +
            "sysuJuSkKiv/c6aEvrh2IoejB1c5gUC08cujStcyIwjC0c789T6+0Gjr4FJJ1qcDpSgM6J/ajQAA4N597rdd18iXgP33xO0V86O7" +
            "vRPfc/Sm7E43IszdTycX51OqsLS+pr7VxcEyu6BmRJj78FB32YhYLVHhBYW5qeHEUf6rFkY72VuoufcDp+4P/509KaTXSU5DA128" +
            "3W0LSsg6fbZ38M5dvavyqu/Qb/qnvPH4Akr3SIYGpghjMil1zuFTyxKJJ1aOrahupjjd55/7EpwdLGdMCEKR0ykqvI6Qlv+VC0ao" +
            "f73tNz/8dTmvqFZpMgaDvunVOSZ9fBHH5VGs3X3uNCuRSLrFAP1WuxEAABAGbOaimRHb9saTpKlvbD939e7MifenAWlu7Tx16X5f" +
            "QyoTCumsjk5+TmFNTmHN8fNpNBoRHe65dHZUbKTXwC5n5mRv4e1u6+NhOzzUPTTQhU7XQG6qaluSbhdJ/02jEQtnhCtKuXBG+Be/" +
            "nCPf2sHTKQgABg01yxuf2tI8GinGDDqlJgJP7dWCaDTi3Rdn1dS3plOb7vOzH0/b25hGBLuiOOln+bfx8bCLCnUPDXDWSEHtN3E3" +
            "8g9QW6P9sYdGdxv0RQXFhbcYKh20bq8C+q12IwDo3Qfr504Zo2Q9lEde2Z5fXIurxuCwZFbkzkNJ5JPi7zl6Qz4A+PfEbdlAUh8P" +
            "2+hwD50twF1cfkcnv7m1q7C0Lrew5vL13KqaFsUXIyIppSgppcjfy/7tF2b6eNgN1Lfg8gRMJt3X0z40yEVTS9AfOp0q/u+tTUy4" +
            "p4ujpaKUMyYM+/HvK51dZC+UcwtrMnIqg/2dUIMUef3paQumh5OHZEue+kUXsqpmeWNTm9xTIytIiMRiSlliauBtA4vF+PSthU9s" +
            "+Id8MrR77SSh6O2th3/+ZJW7s9VQLvabXp07ZUwAeZq1r/6lU00ILk/AZDB8Pe1CA53pNH1q/dfWt33ywykqKSOD3VYvilGtFlCr" +
            "mKrXblkY0J+1W7MwCxDoJXMzw5kTg8nT5BfX3bxTfC/45gsPnr4/EaTSqYQGliGHbWNl4uNhO21c0PNrJ+7/6anvNz+ktGWfU1jz" +
            "2Gt/7z9xa6Cy3djccSkh5+3PDj366vacQg3MeiYQiI5fSJP9SL7mlyGHPX288nUGMB/ooKFmeaO4YDbFuzs5oZDSRgw0NEDFwszo" +
            "i/cWU5zguK2d+/pHB8h7VIKOlv/EnLc/O/zoq3/lFtboS7bFYsmmr48rnYhWepff+PJs1WIbqrVbpG7tlkgk/Vy7EQAAEA/NH6H0" +
            "0iCb8+fUpQzZJFx21qZTxgbq0Tel0YjIELdtXzy8uMcEON3bGSLxN79fULoUWl99sH5u/KENV/997ei2Z7e+vWhstK/S0OuZt3Ym" +
            "3ipUc7/nr2XLzpqjnfnI4d7k6amsCnwxIRttHR3XP+XN1JjSxPnk75Qo6qLWI9nMRGNrkrg7W3/yBtV5gStrmt/Yckj2ghQG1qZX" +
            "5147+PqV/euP/PHsZ28tGhvtQ56+oKTumbd3Jd4u1Itv98eea2l3y6mkfPu5mTZWJqrtheKyGF1cDfTLp7gRDdZuBACgcmtSeTyt" +
            "kUkhJPIv17TwftLV0XJsjJIrY1JKUWFpvURC7Dl6f2WAZXOHD8h8+WpiMOivPjGFykPuH7Zfup1eqo0MWFuajB7h8+lbC99+fiZ5" +
            "9MXjC9/ZeljN9wDyq/8umB6uNN7zcrNRuvaNQCA6dj4N1wG9KPBaLW/21KYA7ujUwNwdHR08DWaJosgQN+orA2bmVn747UnMBqRj" +
            "5d949AjvT95c+NbzM5SW/3e3HtH99wC30kt3HEiiknLxrMjRI7xV3pG9DaWq1K6J2k1xI/a6Mec4AoAhjUrbVyjSwFtv+YVmNDKT" +
            "Rk9UBvLuOXrz2s082SJQJkYG86aG6e/pe2ndJCrzIWz9+SyVldVVNntyyNplo8jT8PjCTV8dE6g68im3sCYr997y6SwWY+4USoN3" +
            "qbwEOHLmjhgtHb2ijfJmZ2NKZdxksyaW72lpU74RjgFL49N5zZoU/PCSWIqJLyXk/PzPVRQ2XSz/k0LWLhupvPx/fVygeyNN5apS" +
            "5+ZvjlO59nq72z7/yAR19kWxdmtkca7WAardGmgNomoNNVQGx1CcQov6RiiOt+urYH+nYH+njJxKkjRnr2TlFNx/LjJ/erixEVt/" +
            "T5+5meGsScH7jivp6F9W2XgjpWj0CB/t5eTRZaPikwtyCqpJ0pRWNO49lqzaKK4Dcp31BQLRrEe+11TOq2pbEpMLtHpwQPfLG4vJ" +
            "8HCxLiytJ09W19imfuZrG5RvxM9TK8P3n1gxtryq6WJ8DpXEOw8luThaUAy2oT+tXSot/zXk5X/f8eRVC3VxgjuJhPjou5MNTR1U" +
            "2sofrJ/LUq/NMERqNwIAqv76ei0uIgRBGHGUN3/b2rnq70h+JQ5Dra1LsnJBzNufHSJJIBCKZFM3sJiMpbOj9P0MxkZ6KQ0ACIK4" +
            "lJir1TYunU7b8PS0xzf8Tf5AZ8eB63OnhlJZLF1eewfvfNxd7WX+4KkUBACqcbQzjz+0of/3q43yFuTnpLSJUN/YLhCKWGrM4NHR" +
            "yW+n0AUoyE/zk1NJJBLpxKC19W3kD0pkvvjlnL2NmU5NkqYjtn/1yADunU6nvf70tCc27FBW/pPmTOnz9bYf7Dl68/p/EzqTe3Hd" +
            "JA8Xa/X3GOTnOLhrtwYKFWr1UMNiMZT2IaESpitV39gu+7f2liUfG+PjqnhqyG6mjA20tTbR9zPo7W5LJRmVNVbUFODjMHWsklWE" +
            "2jt5f+1P7OuWT1xI18hrKEWSUosqqptxNdAvGi9vUSFuStOIxZLSikZ1sl1S3kAlWSSFzPSp6S8bysVmMT99ayHFJaJEIvF7XxxR" +
            "2nKCASj/3g5KpztX7XqrbXfzq3+h1rts4kj/eRpaqiUqxH2w1m4EAKA6pSPrq2pb1N9LdW1rPwQAdBpt+bzhFBOvXBA9CE6fhTml" +
            "roTyAZj2PLlyrNLHJwdPpfSpREkkxKEzqVrNtkRCHDqN+UD1j2bL26jh3lQe/qkZS+dRmDzeyJAdHeahwdZ/94uGmdHn71KdGLSj" +
            "k//6Rwc6Ovkob/pY/g+dTtXIHVxTOjr57395jMrAQgdbszeena6p/Y6M8qJSu9Vc2yG/32u3BmEMwFDk5mxVTBq2dnbxq2pbHO3M" +
            "NVUx3LS5ysysSSG/745XOrdjbKSXl5vNIDh9dBqNTqMpHUqlkekLlXK0N583NezAKbI1HQVC0a87495/ZQ7FbSanFcsGbdNoxO4f" +
            "Hnd16lv52XX4xv/+ukye5sSF9CdWjqU4XTToCM2WNxMjg9hIr7gbeeTJ0rMrZkwYpnKeqSzKOz7Wl6WhgVKK5nBzd7b6eMOC9Zv3" +
            "U2mK1dS3orDpZvmfOzWUfDETgVD0265rG1+erSN5/vznM1TWpKPTae+/ModijEqFiZFBbKRn3I18ZdWzksrcego/TqFnnQZrt4bb" +
            "EqhRQxCVPiSyCVhU097Jk48xtNryNmAzqcz9smpQPP4nCKKlrYvKRAr9NtZ57bKRHGVjPM7FZVGfou7Ayfu3txFhHn1t/RMEMWdK" +
            "KJulpGXf2s7V6jAD0IvytnROpNI0SalF6mQ4Oa1YeTY0MTZJvttPr6JC3F5/ehqKkH6X/6XUyn+RTixafOx82vlr2VRSrls+OiTA" +
            "WbN7X0KhWqlbu+8or91LZkVJdHLeuaEeALR38EYv3Cr7TyNzQqlm2TO/yrJBcZkMlSmdK50giOspherVihKx3DoAGq/YPSpYJPmj" +
            "XH9vB93shKeC8qomKskc7c37Jz9WFsbL5kQpa5oQP/59hcrWauvb4pPz5c+sClkyM+FMHhOgNNlB3egF1J91fxDQbHmLCnEP8HEg" +
            "T1NV06JyL6CsvKq6BiWd8UaEuft7O6jf+qeSbPbkkDWLY1GKNNiEGLPoc9l//dCEsLIwXjZbefn/iVr516risoZv/7hIJWV4kAv1" +
            "+WqpiwpxC/DWcu1W1tV2eKi7v7c9oaHllRAAgNoBQICz0hdSV67nqjMK8/TlTNm/PVyttTcGQMrczHDmxGCSBIPm8T9BEEkplJ5Y" +
            "+Hna91uWVi2MMVO28uLNO8U375Qo3dThM6my0NHRXvnqv4pQeSmUnV+dlVeFC4Le0WB5IwjipXWTlKY5dk7FxeOOK1t1jk6nPb92" +
            "kpoHpE9tiydXjp002h+lSH+tXBhNpfwnp5UMYCb5AuH7Xx2j0oowM+FsfGUOndbn5UKralvkoy9Rb33bXlw3UXntVnVpyOMX0pXW" +
            "7hcenahaPUUAAFrB4bBGRSlpV3V08sk7GpIoLK2Pv3n/Ie7k0QH98KUemj9C0RXE0c584qhBcsPj8YUnLqZTSTlquHe/5crEyIDK" +
            "5Os//X2Z/AIoFInlr8WLZkSocFeQCvJ1pPJUVeVCDgNIU+Xt3gORQJdZk4LJ05y4mN7Y3Oe50Rqa2uUfhfRq2ZzhPh626hyNvrYq" +
            "pBODDtPJeQmBYvmnMtn/j39fGcAG57d/XCwoqaOS8q3nZthZm2opG1Rq98mLGSrV7o4zymt3VLce1zoVAyAAGKKozLT1576EMmq9" +
            "TeQJBKJP/ndK1kmdTqfNnBDcD9/I1dFybEzvM7svnzecyqKAeuHPfQm19cqXHXGwNRsZ6dWfGVsyO0rp7FI5hTXn4rJIElxKyJFd" +
            "iA3YzDnqLUi0aEa40jQXrmVTWaUVdI1GypvMq09MIR9qwuUJVFgl9+d/rvL4QpIE/t4OT68Z15+tfynpxKD91ksQtFD+I5WW/9zC" +
            "mvPXBmaY06XEnCNn71BJuXBG+NgYX61m5pXHJ7s6WZLX7l/+ievrZn/ZqbR22z+1epym6iwCANCY2Egvfy8lXUQ6u/jPvbO7TxNC" +
            "c7mC1z/+V34A8dSxQf12m9nyxsL4Qxt6/jcIFv+S2n3k5o4D16mkfObh8f0c8xiwmY8uG6U02a+74gRChYvVyz+Pnzo2UOlrbnJT" +
            "xwWZKtsCXyA8cSEdFwS9o5HyJmPIYX/61kLy5ZNOXEi/lJBDPYcXE3JOXswgSWBnbfrJGwvUWYRInZaEpbnR5+8s1uCkK9DP5X/t" +
            "0pGaKv+aVVXb8tmPZ6ik9HKzke8hoyWGHPYnbyqr3RfTLyX2oXZfolC7tyiu3ToSAyAAGLpeeWKK0v4VDU3tz7y1869/E6nMKXk1" +
            "Ke+xDX/L97s1MmQ/tWosDrX68ovrXt6074ftl6gknjFhmNL1YrRh7pRQF2WLslXVtBw6ndrrnwpL6+WHwC5Wafhvt3vkrInK3z4d" +
            "Op0q1skpGkCr5a0bDxfrLzcuIV8k8cNvT1ynNgLn+u3Cj749Qd7+/uaDZfa2ZgN4AD1crD9+fT6TgWbAYC7/h6mVf00RicSbvjpO" +
            "ZXFcAzbzg/VzlU7Xpqmi/sV7Smr3R9+eTKJau4s++u4kee3+etMyexszLUXvCABAXSEBzlTG3bd38n7dGbf4yZ83fXXsyNk7uYU1" +
            "NXWtXVy+UCRuauksLm+ITy747s+Lq178461PDxWXPbC8wKtPTBnYO5ye4vIE0mN7KSHnt11xj7zy5yOv/HmTwnRjBEFMGOn35nMz" +
            "BiTbDAb98RVjlCbbvj+h1zWGDpy8LV84/bw0MIh54YxwpYMIKmuak24XodTpHTXLW0+BPo4/fbKK5JLF4ws3fHzg993XSF798/jC" +
            "33df27DlIEkad2fr3z5b4+5sPeDHMCrU/bWnMDGo3pb/h0YrL///Jvbnmm7b9ydm5lZSSfnCoxM9XftvZZ5AH4cft6wkaZTz+MIN" +
            "Ww5Sqd1vfEJeu61+/XS1O4W1jwY8BqBlx31OIwiCoBEE0e1OSZP7mUa7l0bux+5pNKKhuWPeo/8bqMNx8q8XzM0MBzwzP21ZSWWm" +
            "TvVJJMSn/zt1XDtdIJ5cNfaRJSOppDx2Lu3TH09T3/IH6+dq5An3Tzuu/HMwSc2NxER4frVxqS4UYBaTsW756NWLY0he7Ggqe7t+" +
            "eKzX5otEQqx9dbuaayv2xOGwLux+hWLiM1cyN39zQuV9+Xs7bPvi4UFQ9zX4FR5ZMvJJlV7l6WB5s7U2Ofz7syQJGps7Pv7+1PXb" +
            "ZPMgW5obzZwYHB3u6eVmbWZqSBBEa1tXYWl9UkrRqUuZ5IsSTh4TsOHp6VT63lxPKVq/eT/1r7ZqYcwzKo0o+GnH1Z2HyK6Erz01" +
            "dcH0cNXO3TNv76KyFJqSixuLcWnvq1RSNjZ3zFv340A1IU5sf16+CaGpzOz8/rFeG5QSCfHo+r/6Vv6tTA79/oz28rbh4wMJtwoH" +
            "5OBf2b+eoex1VmNzx5YfTl0nfeJjaW40Y8KwmAhPT1cbM1MOQRCtbdzC0rqklOLTl5XV7tEBrz89rU8969RpRctCiAdDiQciC0n3" +
            "v93/P1bBHNJoNOKt52c6OVj8sSdeRGF5SOrNtfVPTFU69B401vRnMaaMCVi3fLSTvcWAl6inV4977aN/cVJAT8ublYXxl+8tOX4h" +
            "/Zd/riqaG6SppXPX4Ru7Dt/o05btbc2eXztxku7NSPb06nGV1c196gMNOlL+n1o99vWPDuBQUK/dX7y75MSF9F92xpHU7t1Hbu4+" +
            "crNvtdvG7Pm1E1SYb1AikWj8STpFCACAeGTJyNHDfX7YfoliJxMSdBptwki/Zx+Z4GiH+SW0jsNhhQY4j4n2mTI6UP6x08AaGeUV" +
            "GuiCBa1Ar8vbnMkhU0YH7Dt+68Cp2/XK1vpRytHOfOnsqEUzI5QuwDJQ7cj3Xp5V09Cq5gLwMADlPxLX2z6bPTlk8uiAfSduHTyV" +
            "opHavWR25KIZqtfugYoBEAAAQRCEj4ftN5uW5RTWnLyYfikht6Gpz1XCyd5i8uiA2ZODyWfTg77emJkMBoNJN+awjY0NLMyMbK1N" +
            "HGzNPVysvT1sfdxtGTo5gO+ZNeOeeXsXTh/odXnjcFgPL4ldtTA6PrngYnx2UkpRazu3T1uwMDMaGeU5ZUxgdIQnnabTMxGzWczP" +
            "3lr05Bv/VNW2oETpl6dXj332nd04Dn2u3YtjVy2ITkguuJCQc0Ol2h0bKa3dHurX7gGJAXRuDADoguLyhvS7FUVl9SUVjQ1N7Y3N" +
            "nZ1dfIFAKBKLmQwGi8UwMTKwtDC2tTZxd7b2drcJDXTBI38AGMTEYkleUU12QU1eUW1VbUttfWtTSyeXJ+TxBTQazYDN5BiwLM2N" +
            "7GxMnewt/LzsA7ztvdxtNdXul2CiKgDt1u7anILqvGJp7W7rvXZbmzo5WPh52vlrtHb32uru02VBtTEACAAAAAB0F1r/AENEnxrV" +
            "agYAmAYUAAAAAGAIQQAAAACgo/D4HwD1HQEAAAAAWgMAgFqPAAAAAADtAABA3UcAAAAAAAAACAAAAAB0Gh7/A+AKgAAAAAAA934A" +
            "wHUAAQAAAAAAACAAAAAA0FN4/A8A/XA1QAAAAAAAADCEIAAAAADQCXj8DwD9c01AAAAAAIDWPwAMoSsDAgAAAAAAgCEEAQAAAAAA" +
            "AAIAAAAA6C/o/wMA/Xl9QAAAAAAAADCEIAAAAAAYSHj8DwD9fJVAAAAAAAAAMIQgAAAAAAAAQAAAAAAA2of+PwDQ/9cKBAAAAAAA" +
            "AEMIAgAAAAAAAAQAAAAAoGXo/wMAA3LFQAAAAAAAADCEIAAAAAAAAEAAAAAAAAAACAAAAAAAAAABAAAAAPQNRgADwEBdNxAAAAAA" +
            "AAAMIQgAAAAAAAAQAAAAAAAAAAIAAAAAAABAAAAAAAAAAAgAAAAAAAAAAQAAAAAAACAAAAAAAAAABAAAAAAAAIAAAAAAAAAAEAAA" +
            "AAAAAAACAAAAAAAAQAAAAAAwUGg0Gg4CAAzIdQMBAAAAAADAEIIAAAAAAAAAAQAAAAAAACAAAAAAAAAABAAAAADQZxgHDAADcsVA" +
            "AAAAAAAAMIQgAAAAAAAAQAAAAAAA2odeQADQ/9cKBAAAAAAAAEMIsz93NnrhVhxxAAAAAICerh18vX92hDcAAAAAAAC6S+N9BREA" +
            "AAAAAAAMpYgiO+5zGkEQBI0giG7RhXy0QaPdSyP3o1YiEgAAgCFIIpHgIABAL4313hrbsivGg1eOBy4kku5/u/9/vAEAAAAAABhC" +
            "EAAAAAAAACAAAAAAgH6ELrUA0G9XBkwDCgAAAAAw8LpNA6q95wIYBAwAAKArMBQYAKgEABgEDAAAMPjv9wCAq4GmIAAAAAAAABhC" +
            "EAAAAADoELwEAABtXwcQAAAAACAGAIAhdAVAAAAAAAAAMIQgAAAAANA5eAkAgLqPAAAAAADtAABArUcAAAAAgNYAAKC+IwAAAAAA" +
            "AAAEAAAAAHoGLwEAUNMRAAAAAKBlAACo4wgABqOSipZnN53+addtiQQHAwAA7QPorr2Tv/W3669+cuHYxTyJRHLgTPa2A3eG2kGQ" +
            "SCSf/379lS3nq+s7UCRQuyliDtS3bWrhXkoqzsqvb2juEgrFZiYGluacYF/b4SFONpaGBEE0tXLf+uJSWID9Mysj1d/d+k/PG7CZ" +
            "W16d0A+bEgjFL2w+Y8hhfv32VJX3IhCK/zyYZmtl9OjiUN287Cs9g2XVrR//GD8y3PmRRaFk2+lxoil+UFP6eXf9QFoC71dyJt3Q" +
            "gGljaeThYh4d4uTpatGv5USjFVlTWtt5mfn1mbl1WQX1nV2C4cGOjy8L7zVlcyv36IW8jLy6Tq7A2sIwNsx52hgvBoM2sFehwXr6" +
            "dK0yauSUCYTizLy6WxlVZVWtDS1cJoPmbG86Jso1Jsy557WdvLwJRZLMvNpbGdXymxod6dLrpmTuFjR89/dNgiBmjvOeN9lXj4rf" +
            "mbjCw+dzCYLY/NI4WyujXtNcuVFqyGEunub/z9EMO2vjkorWYD9bjVxFX/zwrCGH+dVbU/rtuv3ih2cJgrC1Mtr0wlg6/YEz+tpn" +
            "Fzo6BT99MKPXz56LLyoqb37qoQgHG+N+v5bys/LrMvPqZdfSx5aGDVSBKSpvPnAm57XHYlTO6qbv42p6BFFmJuzPXp9EJQPNrdyj" +
            "F/My8+ql9TcmzGna6O73i55ppo/xZjAG4HANTACQkFK+61imUCiW/aahuauhuSu/pOlqcpl+3SC15PD5nOZW7ptPjuQYMHUweziD" +
            "ekQoFLcJ+W0d/KLy5kvXS0L97R5ZGGpsxBrKx+SHf26VVrYoTdbY0vXpL4mt7TzpjzX1HUcu5BaUNj27Kqrb7RlAkas3S/efunu/" +
            "nScg8kua8kua7hbUP7o4rE/lTeGmChseVRAyCYXiPScyaTSaRA9fJV+/Uyn9R9KdyjkTfXpNU17d5u5sPjLCub6pc+/JLCc70zFR" +
            "LnpdYOoaOxNSysdEuVJMX1nbfuxS/oxx3mEB9v2f2//tTC6tbNWLA6vtrDa2cD/79YH6e/RCXkFp87MrI2X3i17TFJY2D8g9ZQAa" +
            "l8kZVX8fSicIIjTAbmKMh7uTGZvFaG3nNbVyM/LqCsuapckszTg/b545NG8YecWNl66XPLEswsHWRAezR/EMUjSUT7RWyd5BicWS" +
            "Tq6gsrY9Jas6LrksLaf2h53J69fFMBn90QNQN8+vuQk7Ntw52NdWKBJvP5imKNnu41mt7Twfd8tV84JtLI1yixq2H0zLyKuLv10+" +
            "drjrUChFqJ7qYzMZ4YH2w4MdXRzNrMw57Z38uJtlp64WJN2pHB7sGOJvR728yTbl7GBqZc5p7xTEJZeevlp4Q7qp3p58n40vamju" +
            "Gh3pcu1WmX4dt5KKluq6dh93y+KKluupFbMn+PT6luOphyKk/5g/xW/+FD99Ly0cA6ZQKD51pSA23JnKJVokkvx5IM3fw2quggBJ" +
            "28xMDGLDnYf52AhF4r8OpQ9IHiQS4kZaZfzt8vLq1i6u8K0vL3s6m48e7hrkbSNfZihmlcmkf//eNBWysed4Zms7z8fNcuW8YTaW" +
            "RrnFjX8dTMvMq0u4XT7mv/tFtzR5xY0DeE/p7wCAyxPuOpZJEMSs8d7zJt+vq1YWhlYWht5ulrhbEATh62H146YZupk3nEG9Q6fT" +
            "TIzYfh5Wfh5WsWHOX/2ZVFTWHH+rfHy025A9Js+tHi79R3pOrcLHOc1d6Tm1BmzGMyuipC9Mhvnarp4f/NOu25eTSoZIAADqGzvC" +
            "deyI+6XFytxw/hS/lnZewu3yzPx6WQBApbzJb0oikViZM+ZP9mtt5yfcLs/Kr+sZANQ3dZ2OK5w80tPchK13xy0xtYIgiNGRLsaG" +
            "rDvZtfkljb4eVoO+tBgZsoJ9ba/eLL2WXD4hRvklmsGgvfPMqIG8lq6Kunctza0bqDz8fTj9emqF7MfmVm5KKzflbs17z41xsjPp" +
            "n6w2Nnel59YZsBlPr4i8V399bFbNC/559+3LN0qlAUC3NDQabWDvKf0dACTdqezsEjjbm86dpCRS79n3ND2n9n87b82Z6DNn4gO9" +
            "GF/Zcs7EiP3hy+Nll8WL10vibpbWN3eZGRtEhzp2Sy9VWtUaf6ssr7ixvqmLwaC5OJhNinWPCHJ4MKyktCmlKOacSq5kfWTnTvI9" +
            "dC4nu7ChvZO/4fGR0o7dhWXN5+ILC0qbO7r4JkbsIG+b2RN9bCzvdZ1884tLza3cntmLDnVatyRM42dQpqWNd/BsdkZeHZ8vcrI3" +
            "nTvRV76PJkknY5IPavCQUsynNvbY/9ydzWdP8D14NvvarTL5ACA5veryjZLy6jaRSGxrZRwd5jRlpAeTSe9W6uZM8j1wJjunsEEk" +
            "lvi6Wy6bFWRrZdTazjt8Ljcjr66LK3B3Nl82K8jN0UzR+ZVtasFUf5KjTRCEWCy5kFh87VZZg1zte+OLiz37ZJNnXmVZBfUEQYQH" +
            "2st3lwr1tzcxYlfUtLW288xMDBQ/kaJ66SCvsz1RP4DkR6awrHnrb4nhgfZPr+he7zZ9d7W+qeuzDZOMDVmKqid5ttUpMP+1XDsP" +
            "nMnOLWoUCMVuTmZzJ/r6e1lr5DKo5ilTbeM9ebtZJtwuF4nEKpc3Wa8eL1eLhNvlQlEvPXz2nswyMWLNGu8dr2+P/4UicXJGFZNJ" +
            "DwuwZzDod7JrE1MrugUA5dWtH/+UEBvuvGCK38FzOZnSumBnOmeST7CvbbeKcOVGaXmNtCIYRYc6TdbEJUJLZo33TkwpPx1XMDrS" +
            "mcXqvW94em7djztvzZ7g061n1KufnDcxYm9+aZz88Zkz0efgmZycogaRWOLjbrlsZqCtlVFrO//w+ZzMvLourtDdyXzprMCe1VAv" +
            "VNe1X0+tMGAzVs4dZmpscPxS3qOLw0qrWuJvlffn+Elp/Q3rXn/t5OuvfBrZqF+K95TBEADkFDUQBBEb7qy9E7PrWGZc8r2LXWNL" +
            "1+m4woqaNqLHtXHLT/H3fxAQecWNecWNS2YETBnl2ddNaRCVXBEE0dLO+1SuG5nUtVtlO49myjp6trTxElMr7mTXvvZ4jJOdKclO" +
            "zU0NtHcG2zr4n/6a0NRyL/AoqWj5385b69fF+LhbaumDqh1STe2O+h4HSkyY08Gz2eXVbVyeUDrC5ODZ7LPXimQJKmvbDp/Lycqr" +
            "e+mRaPnRS60dfPnOi+m5deU1Sa8/HvvlH0kNzV3SX+aXNH27/cZHr0ww5DDVPLn/HM1IuF2utPZRzLwKqmrbCYJwdzJ/sNVFuDmZ" +
            "ZeXXV9W2k1ysKV46VK6zVA4g+ZHxcrWwtzFOz63t6BTI37GKy1uq6zsighyMDRWOEqGYbZULTEs777NfE9s6+PfT/H3zyeUR4YH2" +
            "2rsMUjllKm+8p4rqVoIg5Efkq1DepDFARU0bQRBeLhbd/nonuyYjt+6phyIM2AxC36Tn1nV0CsIC7A05zFB/OxaLkZJV89DsIHaP" +
            "BnFbB/+z3xLv14XKlh933n710WhZXTh4NudcvHxFaD98Pjczv/6lh0eoeYnQEnNTg3Ej3C4kFl+5WTZllIeaW2tr52397bqsmmTk" +
            "1lXUtL32WOxX2+SqYWnTd3/d/PDl8eTXbd1U09BBEMS4EW7RoU5F5c00Gs3G0tDG0jBS1YduIpHkk58TKuvaWUyGq4PpmCjXEaGO" +
            "yu8XdR1k9beu3czEQJZGfs4fiveUwRAA1DV2EgTh4mCqpe3nFjXGJZexWIzF0/wjhzkQBJGSVXPgTDZfIDJ4cDStp4vFxFh3TxcL" +
            "SzNOJ1eQkVu379TdoxfyRkW6GHFYfdqUBinN1b1YM7/e2d70saVhHs4W0ot7dV377uOZpsbsRdP8A71tjA1ZzW3cKzdKz8UX7TqW" +
            "+dpjsQRBfPraRPl98fiir7cnsVmM+ZP9tHcGM/Lq3BzNHl0c5u5k3tHJP3g2Jzmj6lx8kdKGtcofVO2Qamp31Pc4gHcXY0NWR5eg" +
            "pZ3HMWDmlzSdvVbEYNDmTvKLCXVisxlZ+fV7jmfmFjeejS+cOc5b9sHMvDpPF4tnVkQ62ZvWN3X+eeBOeXXbp78kmhqzX300xt3Z" +
            "vLmNu+Nwen5JU1xy2bQxnuqc3OzChoTb5QZsxqJpARFB9jQa7U52zf5Td3n8B2of9cyrcuPs4BMEYW7G6fZ7C1MOQRBtnXw1r0JU" +
            "6qzKB5DKkRkZ7nz4fO7N9MoJMe6yLSemlhMEMTLCmeR5G8Vsq1xgsvLr7a2NH1sa7uFs3tLOO3m5IOlOxT9HMoJ8bOTbf6pdBlU+" +
            "Zeqcrx5thfa45DIbS6PoECc1y1t1fce15DIbS6MRIQ+0UfgC0b5T2cG+tt2iJn1xPaWCIIjhwQ4EQRiwGcG+NilZNalZNdFhTt1S" +
            "ZkrrwqJQNyfzjk7+oXO5yRlV5xPu1YX8kqZz8UUMBm3uRN/o/yrC3hNZecWN5+KLZozz0s2vP2Os17VbZWeuFY4d7qpm/JaZX+/p" +
            "YvH0iggnO9P6ps7tB9PKq9s++zXB1NjglUej3Z3Mm9u4/xzOyC9tunarbOpoT70rKtYWRrLqoxESiaS0qpUgCKFQnFvcmFvcmFVQ" +
            "//CCEPKHnm0dPIIgLHo8TpU+YJVm716avt9TtKS/X4FxeUKCIDhsbTWgE1PKCYKYN8l3Qoy7mYmBmYnB+Gi3Bb0NDHrjyZHRoU62" +
            "VkZMJt3MxGBUpMvMcd58gaigpKmvm9IgpbmSYrEYz68e7u9pLbs0XL5RKhJJnlweERvubG5qwGTSbSyNFk8PCPGzzS9p6vaQTBrj" +
            "/ro3RSSUPLsyqk9vQvt6Bo04rBceHuHnYWXAZlhZGK5ZEMJiMYrKm7X3QdUOqaZ2R32PSr33zZWnN54qqWjReDGTtml4PCFBEPG3" +
            "ywiCmD7Ga8ZYL0tzjrEha0SI49pFoQRBdOs2YGTIen71cE9XCwM2w9nedMFUf4IguriC51ZH+XlaGbAZ9tbGy2YFEQRRVtWi5smV" +
            "duicP9lvfLSbmYmBqTF7TJTromkB3bZDPfMqEAhFBEGweozDk9YXgUCs5lWor3W2TweQypGJCXem0WiJcn1nhSJxcnqVqTG7Ww8K" +
            "1bKtcoFhMGjPrY4K8LLmGDDtrY0fXRzq7WbZ3slPe3DAhvqXwT6dMnXOl7zWdt7//rklIYjHlobJX3tVKG+yTa1bEtrtMn7ySkFb" +
            "O2/57EB9bP23d/Az8+vYLIZsgMTwYEfiv1EB3RhyWM+vGe77X11YPT+YxWIUld8rUQkp5QRBTBvjNV2uIkgnmZXWEW3Y+O3VZ94/" +
            "XVKp+qXbxJg9Mca9vYN/8XqxmpkxMmQ9tyrK0+W/ajjFjyCILq7w2VVR0guIvbXx0lmBBEGUVQ3wZD6qHTdne9NgX9vrqRV/7L+T" +
            "kVsnFInFYtX7abg5ma1bHPbhy+O+e3fq+8+PmTrak06nXU+tkBYkEkKBWFZbH7hMydVfaRoV7imD5A2AtMsBly/U0valcVvMgw8J" +
            "YiOc98lNnSZ7kn0mrjCnqKG5lSuQm86y6b9e8tQ3pdk3JOS5+u8Zs7ml+QNBpHTuna/+TCII4r8X1PenfWts5sq/WpJIiL8Pp9XU" +
            "d2x4Irav04z29Qx6uVmYGt8ff2bAZlhbGNY3dmrvg6odUk3tjvoeB9C9KM6ASRCEdFq0kREPTJwX4m9nasyub+rq5Apkby28XS3k" +
            "+4pIJ5x2cTCzMjfs9kul31Tp0ZbeikaEPlD7okOddh/PfKC+U868ClhMBkEQAlH3i7J09lsWi67mVahPdbavB5DKkbE04wR4Wd8t" +
            "qK+qa3e0NSEIIj2ntqNLMHmUB8mEdNSzrXKB8XSxsLN+YDrz2DDngtKmsqpWaUNQI5fBvp4ydc6X/GP+b7bfbGrtemp5pOeDnXb6" +
            "Wt7kN+Xlaik/y2d1fceFhOKZ471VGJygC26kV4lEkrAAW1loF+xna8Bm5BQ1NrVyLR98gOrtSlYX7lWE8AfeaIX42UorQhdXYMjR" +
            "0QmRp472vHKz9HxC8YRod3V65ng9WA3t71dDTl+v27qJRiOeWB5++mphQkp5ckYVQRAvbznv72E1eZRHgNzAIYrWyc3M62Brsmia" +
            "v4kR69C53Phb5aMjyaaXZbLostr64IOk+/VXOqJDhXvKIAkAbK2Myqpay6vbAr1ttLH9Lp6QTqd1uxAbcVjdOg5W1bVv/S2xiyvs" +
            "7bGfuE+b0iAquZKyNDPslqCjk08QhKLAV/hggTtwJjsrv37DEyNV6HDW1zNoatR99gkmgyamMCO1yh9U7ZBqZHd92qNS8gOLNail" +
            "jdfZJaDTaeamHGk5J3p7cWlpxmnr4HO5Qlkb2uTBQ8Rg0AmCMHlwPQHpvHUikUTNkyutffL3dYIgDDnMbrWPeuZVIN17S4+bYnMb" +
            "t9ev0NerUJ/qrAoHkMqRGRnhfLegPjGlYtE0f4IgElMqCIIYGU52n6OebZULjPSFuDxzMwPpY0sNXgb7esrUOV9Sre28b7bfqK7v" +
            "eHxpeGiAnTrlreem5Gf633M8y8qCM00Pu3NISV8Aygd70rcByelVSXcqZ4x9oN+OiTFZXSCvCF1coTYCAOkYXDUZGbImj/Q4fin/" +
            "fELR3EmqL9/WazU0Vum6rW0qHzc2izFvsu/cSb5pOTUHzuSEBdjdSKv69q+bK+cOU39qnZgw50Pncqvq2pXdLwwIgmhu4/W84Upr" +
            "N41GU/meMkgCAH9P69uZ1Ul3KqaM8uzrOGAanUYQRLe5DgRCMY8vMvnvMYehAbNRLOk2mLqTK+ALRPKfOhtX2MUVxoQ5Tx3taWNp" +
            "aMBm0Gi0qzdLpRNc9mlTmso5xVxJ9Xw8J31CsGX9BPmna706e63w2q2yV9fFKFpYUXtnUJNBv6YPqQ7uUUuS7lRInwBJn64ZGjCl" +
            "l61u5UH6NIgzQGPCpLWvrYMvHwN0cYXdap9WM+9oZ0IQRLf30RLJvbcTjnYm5JlXeumgXmdVO4BUjkxEoD3HgJl0p2LBFL+OLkFG" +
            "Xp2Lgyn5CB+tZlv+dvjATbSVJ9u1Ri6DKpwyNb94cyv36+036ho7H1sSJh1moHJ5U7Qp6chCkUgsnarhhQ/PdtvFqasFp64WjI50" +
            "WT0/WGdb/xU1bdKv/OvelF5jg24BgDoVQcfHvE4e6XEpqeTi9ZJJsR69tgFED4adPe9HQwqNRkj77y2eHjBjnPem7+OOXsjT1Nya" +
            "Sls7jrbGvdZf6dtF6SQBKt9TtKS/3zjEhDkZcVjl1W0nLuf39bPGHBZBEJW1bfK/zMitlX8kI53H6kZa5YOXjMpum6pt7CQIYtms" +
            "QBcHU44BU3rd7DYjOMVNaSrnFHOliHQ2ias3lXRqTEytOHox7+kVkSpP+KXOGdSgfjikA75HbSipaJGeuLH/LTMpLQmJD3ZwzMit" +
            "a+vg21gaDtSoZRcHM4IgbqZXyf+yW2XUduaDvG0IgriTXdvRKZD9Mi2npq2D72xvSvL2jOKlg2KdVQ3FI8NiMYYHO7a08bILG26k" +
            "VYrFEvLH/9rOtlRReXPdg73vktIqCIJwVXbVUjlvVE6ZOl+8obnriz+S6ho71y0Oiwp2VKe8Kd0Ujabfa1Rf762jv0xNfUefhmZJ" +
            "y0y3wQMZefcqgs72/5HiGDCnjfbi8oRn4wu7/cnIUHo/au9WwdXp/j6YGBuyzE0M2jv5gr4/se1GellwsDGhcr9I615/a9vl6q/K" +
            "9xQtGYAxACvmDvtjf+rxS3nl1a0TYtzdZOvItnAz8+oKyppfWRvd62edHUxZLEZ6Tl3czbKoEAeRSJKRW/fv6Qe61cZGOCemVhy9" +
            "kMdiMqSTh6Rm1Rw5n9NtU9YWhgWlTScu508f42VkyKpt6Dh7rajb2hAUN0UFlZxTzJUiE2M84m+Vn4kr4PKEY4e72lgaCYXihubO" +
            "zLz6oormZ1dGSa8OO49kPLo4VIWOcRo5gxrUD4d0wPeoKWKxpIsrrKxtS8mqvppcJhSKvd0sR0be6xQ7KtIlMbXizLVCNpsZE+Zk" +
            "wGJkFdTvOZ5FEMToyAFb6yo23DnpTsWR8zksJl06jUlaTu2hc91rn1Yzb2VhGOJvl55T+9PuW6ulK7MWN/5zJIMgCPlpc3rJPLVL" +
            "B5U6qzLqR2ZkhPO1W2XXUyuq6trpdFrPWVb6M9tSIpHkf/8kr5g7zMPZoqWNe/pqYX5Jk4kRO9TfTkt5o3LKVN54XWPn13/eaG7j" +
            "rl0UOjzEUZ3yRmVTdDrt580zJQ92X7yYWLz/dPbMcd7zJvsSOkwsltxIqyII4vGl4VHB3d+T/Hkg7UZa5fXUSs8ec54qrgjO11Mr" +
            "zl4rNGAxov+rCHtP3JXWEd1vyE6IcbuQWHw5qbRbu97Z3pTFYqTn1sUllw0PdhCKJBm5dQfOZA/Btn7q3Zqb6VWjI12k65BKJJKa" +
            "ho7LSSUVNW1WFoasvvTZvnqzrKyqdUSoo52VkbEhq7GFm5haIZ1DlmRitPv11882Pbfu5z23V829txLwzqMP1F+V7ymDJAAgCGJE" +
            "iCOPL9xzPCv1bk3q3ZqeB1HRB9ksxsQYt7PXinYey9h5LEP6y+HBjpn591tX/p7WY6Jcr90q2308UzZeMNjPtqjsgWcG46PdbqZX" +
            "XUwsvphYLLtojgx3ln9OQHFTitAIWp9yTjFXijjZmaxZEPLPkfTLSSWXk0q6/YkgiLYO/q97U4Qi8W/7Un/blyqfQH4hsN/3pSZn" +
            "VK2cO2zcCDeNn0EN6odDOuB7VFMXV/j0xlM9fx8WYP/wwhDZIvO+HlZTRnmeTyg6fC7nsFwL28fdcuqYAetDHOhtLT1oO49mSK+h" +
            "BEGE+NkWlDYz5Hp+qJz5IxdyT10pkP2YnFElHT1mZWEov8rYitlBJRUt+SVNm76Pk/1ymK8t+WgwipcOpXVWHdSPjLebpa2V0a3M" +
            "KpFIEupvZ2rMVvNSo74gH5uyqtav/7wh36hdPT9Y6fgrlfNG5ZSpvPFrt8oaW7oIgtj2751t/97p9k1ffHgE9fJGfVPS9wASiZ49" +
            "D84qqG9t51mZcyKCepm9dPIojxtplckZVUtnBFCcvM7X3WrKKI/zCcWHz+cePp/7QEXQhzESbBZjxlivnlOPsFmMCdFu0iloZf1L" +
            "e96P1LHx26t1jZ1vPjWy29z23Ry9kHfqau/X0o9fGd8Ph0goFN/OrL6dWU0QBJNJFwrFm76Lk1aBxdP8+5RVHl947VbZtR4zyI0I" +
            "dRwT5aL04Dw0O6ikMjG/pOmDH64pul+odk8ZPAEAQRBjolyDvG0uJZVk5dc3NHcJRWJzEwMrC8NhPjbDQ8iePy2Y4m/AZsbfLm9p" +
            "41qYcqQTLK7/9Lx8mlXzhjnamly9WdrQ3GVqzB4e4jhvst+bX1zsds978eHhxy/lV9S00WiEh7P57Am+Dc1d3VppVDbVE48vJHoM" +
            "6KaSc4q5UmRkuLOrg9n5hKLcosbWdp4hh2ltYTjM11Y6EwiXJ6QyekF6wyCZA0TNM6hB/XBIB3yPmqnkDLohh2ltaejpYhEd6tTz" +
            "4dmSGQFuTmZXbpSWV7eKxBI7K6MRIU5TRnsyGQO5UuaaBSGOdqbXbpU1NneZmrCjQ52mjPJ8/bMLdjZG/ZZ5KwvDt58edeRCbmZe" +
            "fWeXwMrCMDbcedoYT6UVhOKlg7zOqon6kRkZ4XL0Qi6Vp1z9kG2CIMxNDFY8MfLf09l5JY0CodjdyWzORF+K7y1VzhuVU6btL65y" +
            "eVP4HEpuZLBekPb/mRDj3utXdnM083W3yitpTMutpb7M0+LpAa6OZldulFbUtInEElsroxEhjlNGDfD1jbqxw13PJRTJVjqTux/5" +
            "GbAZCSkV0vvRyAjnmeO8X/vswlB7AxAR5PDMSkZyelVZdVtDcxeNRrO1MvRwsZg22tPZvm9LTklnnb6ZVllZ197azjPksNwczUZF" +
            "uPR8GaWo/r711KijF/NI6q/G67g6aNlxn9OkD6x7jHLotlYZQXT7sXsakMotavzqzyRPV4s3nhipd5nf9N3Vplbux69OMOn3AekA" +
            "5BJul/99OH1MlKsuD2EE0DV69x4AQDX5pU2Hz+W+9ljMAOahP1vFkvsTEius8ZLuf7v/fyZKjAaJxZKqunZpv3Dfvq8gO+DaOvjV" +
            "9R3Txnih9Q8D7tSVAgM2I8jX1tqc09rBv5NdK31KPSLEEQcHoK8tEoQBMOjRB/SRtN49EEcAoDECofiFzWek/+YYMAdkSIeacosb" +
            "2SzGVL2dPRoGk5Z23uWkEuLBzq8jw5391RjCDjCUwwDEAABo/SMA0BYjDsvb3XLBFD/tTZKtPVHDHKKGOeAkgi6YNd6byaBn5dc3" +
            "NHcSBOFoazIywmXcCFccGQB12igIA2Cw8nK16P/+P/rbEx5jAAAAAIYQxAAAg6D1jzEAAAAA0LdWC8IAAD1t+msEAgAAAACEAQAw" +
            "JJr+UnScSwAAALRmAGDo1Be8AQAAABjqbRq8CgAYUqEyAgAAAAC0bxAGAAyJpj8CAAAAAEAYADCEmv4IAAAAAABhAMAQavojAAAA" +
            "AACEAQBDqOmPAAAAAAAQBgAMuRmxEAAAAAAAwgBA0x8BAAAAAADCAEDTHwEAAAAAoM2ESADQ7kcAAAAAAEOxFYUwAND0RwAAAAAA" +
            "Q7FFhUgA0O5HAAAAAABDro2FMADQ9EcAAAAAAEOxvYVIANDuRwAAAAAAiAQA0O5HAAAAAACIBADQ7kcAAAAAAIgEANDuHzwBwOG3" +
            "dtUX1vb8PYvDMrQwtvWy9xrt5x7lTdCUf4rOoLM4LFN7c3s/J7+Jw6w9bBXtVCQQ5sdll98pqS+q5bZ2iQQijinH1M7ccZiL77hA" +
            "c0dLpfmMWBITtXSkfIKcixlxv5yX/tvYymTFT48r2nv87xfvnkuT/82Srx62cLaifnDkjXtmmt+EIL0raj2/2tKvHzF36n7kK9JL" +
            "T310UP43njE+k1+d0+t2XMLcZ7y9kCCIPc9va69rpZ6Z2e8vcQxyUad4UKHZzapWBdQsUaoVXdl5ofh15NN3yzCNTqMzGCxDFsfU" +
            "0NTe3Nbb3nuUf89io07O1dlpQULOpW9Pyd+NmByWmb2Fc6jrsBnhxtamuMcAIBIAtPsRAJARcAWC6ubW6uaChBzHIJcpr801MDYg" +
            "/4hYJOZ18HiFtfWFtZlnUqOWjYpYFN0zWdH1vIQ/L3c1d8j/srOpo7Opoyan8s6hm74TgkY9OpFpQHY0Mk6kBM+IMDDl9PV7iUXi" +
            "wuu53X6ZH5c9/KFRQ7zwZV9Ij1kzrvsvz6f3czY0Ujz6bbOqVQGVNz7gRVcilojEQpFAyG3taq5oLLtddPvf664RnmOemGxsZaKl" +
            "nKu2U2lrRtDFbyiubSiuzTqTNm3DPKdgV9xmABAJANr9uoaum9mqyio//8WxPrYUiFt7E6rvVnT7ddrR5Atfn+jWDut2z869lHls" +
            "4z5BF58sPuni3zmarMJ3KUsp4rVxu7dFrmUTQ/5yl3slSyQQyf+mq6Wz5GZBf+ZBU8WjfzarWhVQmY4WXQlRdrvo8Ju76vKr+y/n" +
            "FHbajZAnuPT96W4lHAAUte2kcCgAZaN/DPAbANmrfyFPUJNbde23C201LbIYoDKjrNfnZ9JPSSSSzsaOtGPJmadS79/j4+46BDrL" +
            "fixPLb6x65rsR0Nzo+hVY1wjPZkGrMbS+pR/k8pSiqR/aiiuvfLj2Snr55DkNutMasicSENzoz59x/y47J6/bK9rrc6pcAhwpnJw" +
            "BiteG7c4Kc97TMD9kOBSplgkVmFTD/2wTv5Hfgfv73U/yX6MfWR88KyInp/SbPHQ9mZVqwLqlCiVi65mrw9ikZjb2lWbV5V5KrUq" +
            "q1wWK579/NiCT1b0+khenZz3aad0BsM51M0zxtfO18HE1oyQENkX0m/svHf2u5o7avOq5DubAYDS1p78gxIcEBQD0BJdeQPANGA5" +
            "h7iNeWKy/C9l911F5cPY2iT2kfHG1vdbAC3VLfdTSIjrO67KnvmxDNlzPljqOz6IY2rIZDPtfBymvTHPfbi3LHnxjXzyp6dCnjD1" +
            "0I0+fS9BF7/0VtH9tqCFMXkbZai5K9/hR0JkX+jH/j+aLh7a3axqVUANulN06Qy6kaWxR7TP7PeXhC0YIft9V3PHTblAS7M5p7hT" +
            "zxifme8sCpgSYuVuyzYyYBsbhM4bLv+MgNvahWoOoPIlDk9/cbphkAcAUlZuNvI/ctu6qJQYExszuUDi/juNysyy5vJG2Y8hsyO7" +
            "Dbuk0Wij1k2k0e8XtczTqb3uhcFiSP+RfT69o6Gd+jcqTMwTCYTSf7ONDKKW3R9GXJSYKxYOnu4BpbeLfl/+jfS/vx/9iTyxjZe9" +
            "9B/VdyuaK+6do/K0krbaewN5bb3ttZ1hDRaPftisalVAHbpZdEc8NNrez1H2Y0F8TmdTh7ZzTmWnMs0VjfIXLhMbjAMGQOsQcFoR" +
            "AJBqLK2X/5Fjaqj0IxKJRH76FytX6/tNsYwy+ZTeo/17ftzY2kS+S0BVVnmvvYR9xwdJYwCRQJRyMIn6N8qPuyv7t1ukp2eMD51x" +
            "75jzOnilt4uGZrFzi/KUdaLIvpAhC65k4YG1p53WAwDNFY9+2KxqVUAdOlp0aUTQzPD7310sqUgr0XrOKexUqr2u9exnRyTie6fT" +
            "0tXa1tsBtxkA7bUa0XDEuQPV6MosQEKesDavKv63C/K/JO87K+sA3dF475E8g8UInBYmS9BU3nD/exowFc26aO1hK+trxG3t6mrt" +
            "7NnL39jaNGBKiLSnde6lzLB5w03tzZV+qY6GdvneHe7RPgYmHIdAZ1kbMT8u2yPaR9HHy++U/L78m26/NDDlrPn9aXUOddKOuPTj" +
            "t6T/7jbDZv9dAuh0v0nDUv5NIggi70rWiBWjeO280luF0r8GTg2pK6jRdh40WDz6YbOqVQGVS5SaRVerHPyd5H9sKKn31X7OyXcq" +
            "1dnUcfyDf2XBGNvIYOILMwjc4AC036aUvyrigOjyCQIEAGQtknt33EBnRTPo9foptrHB5Fdmy79wl58GxMDEUNGduNt7Bl4bt9em" +
            "WPjC6JyLGUKeUCwS3z6QNP7ZaUq/Xf61bNnFiMlmuoZ7EAThMcJH1hYpSynid/DYymY7HZQCJgWnHrwhEUt47dyi6/ltda3S4b8s" +
            "Q7b3aP9+CAA0Wzy0vVnVqoDKdLnoyvfpJ3p0FNRSzsl3ShCESCA8veWQrPXPMmTPeGuBlbst7jEAA9vWREiA5j70SkenAXUIcJq6" +
            "fi719OZOlgs/W+Uc4tat4lP5bPdECoquoblR0PTwe42MuLstlU1Kt1xw7f6IQ+cwd2nnbPcR99c4EwlEhdfzBkdJcov0fHzvy9L/" +
            "Hv7zGaXpja1NpY0zgiDunkvLuXivI5DP2ACmAatfsqzJ4qH9zapWBVSkR0WXNhA573m60o7ckvVgZLAY09+cbyc3bAAABrA9ij4n" +
            "OMLQkw4tBMY0YN5bCXiUn8cInz41iVoqm46/v2/We0vMHS1kvzSQe8jKa+8iJL03s3gPPswzMFG41FfYvOF3z6UJuvgSseTW/kTy" +
            "xlZjab38kAZZrwNjaxNbL3vZE+78uLsBk4N73cKgnwY0YGqotEN2TU6l7JeBU0L6Z+8aLx5a3axqVUC1EqV+0dWqbgNwOWaG/ZBz" +
            "kp1KFSXdDyqCZoT3zzSpAKBCa7WXJzJ4S6DG0QMEAKpQrY0r/RS/g1eQkJP452Vp15GOhvYLX59Y+OlK2fwqli7WslWlhDxhS1WT" +
            "uVMvHbIbiuvu39dNDQ3NjBS37TjBsyJSDiQRBFGYmEveZyPv6v2RiHQG3S3KS75dImuLVGdXtNe3DYKpQopv5J//8vi9A2VssGab" +
            "8pcArhEextamHQ1tst/Y+Tj0W68JjRcPrW5WtSqgGh0vujXZD8yaKl9gtJdzkp3eixDkFn2z88HAXwBEBWjrAwIA7WAbGwRODRXy" +
            "BEk74qS/aSypy7mYEfDfI2SnYFf5afsLE3IjlsR020hHY3u13K3dcZgL+ZuHkDmRWadTeR08QnJ/1ppeLxyF8TmyH8Ui8Y51CmbG" +
            "lBAF17LlJxrXtpg1Y2PWjNX4Zmvz7q+QamhpTPH6EjAp+Nb+RNlvAqaG9Ntx0Ebx0N5mVasCKtDloivdaebpO/eLEJ0mexGnxZwr" +
            "3qnM6t+ewu0EYOi0gAdBeIAm/hBH1/cvMGxGuInt/UnQUw/flC0l6zTM1cLFSvantOO3Wqubu93XE/+8LJuzT7o1JU0uI4OQuVHS" +
            "f4sECicUr8osl03MolSe3KyFeqomtypLbjJ7r1g/ih/0mzRM9riabWTgNdK//wIALRQP7W1WtSqgAh0vujd2XavNq5L96D3a3+i/" +
            "aFN7OSfZKQAM2fCAImQMEABo5wswGSGzI2U/tte13n8KSCNi1oyTPVsVdPGPb9qff/Uur40rEgjrCmrObj1SfCNf9lmPaB+HQOU9" +
            "d4NnRfTsAdxNfl+aF83ljQ3Ftfp7Curyq898cljIv7f0kpWbTej84RQ/a2xl4hZ5r5+Gz7gATS1iRe0yqZXioa3NqlYF+k4Hi65Y" +
            "JO5q7ii+kX/ig3/TjibLfm9oYTxi5Rgt5ZziTmV2PP6zbCE8WR8wAABa/8IBB4qYg+A7+E8Kvn3gumz6xTtHk33GBkpbYK7hHtEr" +
            "x9zYeU36p86mjsv/O9PrRqw9bKnM7EkQBNOAFTZ/RNKOq4oSiATCoqT7Lbyg6WGj1k3slkbIE+588hcBV/Bf2yXb2sNOHw9+U1nD" +
            "qS2H+J086Y+mtmYz3l7IZPehXE19fe5AZV4bxUN7m1WtCshTNOuuz5iACS/M0GDRVbojikimCTY0N5r2+lzZcnIarHTUdwoAAKCn" +
            "6IPgOzANmPKdKJrKGkpT7i/2GTpv+ORXZpMM2KXRaH4Ths3dvJxlyKa4x6DpoSR9AEpuFgq6+LIffccH9Zpnj5j7SwkVxOfoaYfC" +
            "S9+f5nf81/q3N5/9/hL96h2hjeKhvc2qVgWo04+iSyNcIz0XfrbKVm6srdZz3ttOAQAA9LXxPDi+xrDp4WlHbwl5957t3Tl80y3S" +
            "U/ZXz1hf10jPgmvZ5anF9UW13NYukVBsYMIxszNzHObqOy6w13laSDBYzPBF0Ql/XOr1r/lyM5FbOFvZetv3msx3XGDelSzpvzub" +
            "OirTy5xD3fTrsNcX1jaW1MlaSNM2zJPvjK4vNF48tLpZ1aoARTpYdGk0Gp1JZ3HYHDNDUztzG28771H+Fs5WWs05xZ0CAADoKVp2" +
            "3Oc0afONILp1HpPvTEajEfLzmcv+gg5nQ5n81J9sIwMq638BAAAAgJpkL7EffJn9wLttSfe/3f8/HUcQVCY/GJrfyUs9dIPfwRN0" +
            "8RtL63MuZpz+5HBhYi6OEgAAAIBOYeIQgMrsfB2NLI1li6Qm70lI3pMgn8BnTACOEgAAAIBOwRsAUKP0MOgTnp/BNGDhUAAAAAAg" +
            "AIAhwSnYdclXD4fMibJyt2UZsgkMCQEAAADQbRgEDAAAAACgTzAIGAAAAAAAqEIAAAAAAACAAAAAAAAAABAAAAAAAAAAAgAAAAAA" +
            "AEAAAAAAAAAACAAAAAAAAAABAAAAAAAAIAAAAAAAAAAEAAAAAAAAgAAAAAAAAAAQAAAAAAAAAEEQBMHEIYC++ub3C/tP3Or5++ce" +
            "mbByQTSODwAAAIAuwxsA6Jtb6SX/nuyl9f/sw+PR+gcAAADQfXgDAH3Q0cn/+PtTEkn33z+9ZtyqhTE4PuqbvOJrLldAJaWbs9Xu" +
            "Hx7Xxhag304WAEoaACAAGGDVda1ZeVU5BdVllY3VdW31je08noDLE0gIwoDN5BiwrCyMbK1Nnewt/L3sA30dPV1taLShdYi+/v1c" +
            "TV1rt18+tWrcmkWxKD8AAAAACAD0Q2lF44mL6ddu5heXNShK09nF7+ziNzZ35BfXyX5pY2UyKsp7+vig8GGuQ+FAXU3KO3Ups9sv" +
            "n1g59uElaP0DDIy8otq1r25XcyOfvLlwXIyv/G/+2BO/bW+8mpuNP7QBJwgAAAGAzknLrti2Jz45rbhnnxYq6hvbj567c/TcHU83" +
            "m4cXx04dGzSIXwg0tXR+9uOZbr98fMWYtUtHohYBAAAAIADQdfWN7V/+eu5qUp5GtlZUWv/B18d3Hb6x4ZnpQb6Og/KIffbjmebW" +
            "TvnfPPbQ6EeXjUIV0qwLu1+R/funHVf+OZjU/1sAHGpASQMABACDzeXE3E9/PN3WzlWUgM1iThkbMDba18/L3tLciMGgt7R1FZfV" +
            "J6UUn7yY3tTS2eun8opqn35r56PLRq1dOmqQvQo4cSE97sYDwdKjy0atWz4a9QcA9EIXlz9lxTckCXr2gwIAQAAweOw4cP2XnVdJ" +
            "+vyMjfZ97ampNlYm8r+0tjC2tjCOCnF/fMXo7fsSdxy8Lhb3sgmRSPz77msFJXUbX57NZg2SY1tT1/rttgvyv1m7dOTjK8ag8gAM" +
            "OF9Pu25d7T//+ezhM6kkHxkb7fvpWwvJN/vYQ6Mfe+iBCH/uo/9rbO4g+cg7L8yaNSkYZwQAQC8MrXUAft5x9ed/yFr/KxdEf/rW" +
            "wm6tf3lsFvPJVWO3vLGAyVB46C4l5Lz+0QGBUDQIjphEQnz0/cmOTr7sNw8viX1i5VjUHAAAAAAEALpu79HkHQevkySYNi7ouUcm" +
            "UNnU2Gjf9U9NJUmQnFbywdfHVRtbrFP2HU++nV4q+3HNotinVo1DtQEAAADQX0OlC9CdrPIf/rpEksDGyoS8Td/NvKlhV5PyEm8V" +
            "KkpwKSFnz9GbK+aP0Ovjtnzu8OVzh6OeAAAAAAwaQ+INQGcXf9PXx3rttS/z6LJRJkYGfdrscw9PoJOO9v15xxX5dQMAAAAAABAA" +
            "9Ie//71eW99GksDc1HD2pJC+btbTzSY63IMkgVAk7jZ8FgAAAAAAAYB21Te27zl2kzzN1HGBLBZDhY3PnqwkbLidXnr9diHKGQAA" +
            "AAAgAOgnB0+lCARKJuQZG63i9M8xEV4k0wFJ7Tl6E+UMAAAAAHSETg8Crm1o23HgekJyQUNTh5mp4fBQ94eXxHq4WFPfglgsOXL2" +
            "DnkaFpMRGuisWg6Njdj+3g6ZuZUkaW7eKSmranJ1tNSvksHlCW6llaRlV+QV1VbXtjY0t/N4QpFYzDFgmZsZOtia+3rYhgS6xEZ4" +
            "GhmydSHDYrEk7W55alZ5bmFNZU1zXUN7F5cvEIhYLAbHgMXhsKzMje1sTO1tTF2cLH097X3cbfua845OfnZB1d286orq5qralpr6" +
            "1o4OHpcv4PKEEomExWQYGbLNzQztbcxcHCz9vO3DAp1dnawGx5VC37+73pXnoaaypvnmnZKcguqisoa6xrbWti4eTyghCAM209SE" +
            "Y2tl4u5i7e9lHxXq3qdbAEoaAICeBQBpd8s3bDkoW6+3oan9zJXMSwk57708e9Iof4obSc0sa27tJE/j62mnzqJdwQFO5AEAQRBX" +
            "EnNXL4qR/fjRdydPXcqguP0/Pn84wMdB/jd8gXDisq8ofnzXD4+5O/ftfplbWLPvePLF+BweX9jzr51d/M4uflVNS0pG6b7jt1gs" +
            "xqRRAasXxXi52QxUUamqadl/4tapSxmtva3uzOMLeXxhS1tXTV3r3fwq2e9pNMLVySoy2C0qxC0yxM3CzEjR9nMKa+KS8q7dzC8o" +
            "rhMrnttVuqOmls7isoYkokj6SxdHy1mTghdMDzc3NdTHC8Qg+O56V56HFC5XcPxC+rHzdxTNlyA9QTV1rRk5lScupBME4exgMXdK" +
            "6Pzp4WYmHPKNf/vHhX3Hb1HMyVufHur9CRGLcXnfepQ0AEAA0B/qG9vfkGv9y7d9N3993MnOvFubWJFrN/OVpvFyt1Unq16uyi/f" +
            "8Tfz5QMAndXS1vXtHxfPXs2kvoKBQCA6cyXzXFzWopkRzz0yoZ/XP+byBL/ujDtw8rZQJO7rZyUSorSisbSi8fCZVB8Pu7++Xttr" +
            "svKqpnXr/1I5h+VVTb/ujNt5KOmx5WOWzo0inzZK1+j7d9e78jykSCTEsfN3ftt1jXyB4Z4qqpt//ufqPweT1iyOXTF/BIMx8B1Z" +
            "UdIAQO/o6BiAfw4m9fo0lyAIgVD0y86rFLdz52650jTuzmp1VHCj8PG7BdW6vzBwVm7Vmpf+PHMlU4X1y8Riyb8nbj/5xj/1je39" +
            "luHi8oa1r2zfeyxZhdZ/P+vo5H/358WPvj0pHgSLw+nJd9e78jyktLZzX92877Mfz/S19S/T3sn7aceVp97cWdvQhisnAEBf6ehT" +
            "B/KZc26ll/IFQqWPTAQCUQGFafjtbczUyaodhY8LBKL84tpAH0edLQe30ks2fHyQyxP0+tcRYR6PLIn19bKn02j5xbU7D9+4dqOX" +
            "Vyt5RbXPv7v7xy0rrSyMtZ3hu/lVL2/a197BUxja0mgTRvlPHOkX4ONgaW5Ep9Mbmzru3C0/fiE9JaNUnV3TaMTYaN+pYwP9vOxt" +
            "LE1YLEZnF7+mvi0rr/L05cw7WQpjzjNXMhkM2jsvzNLf64W+fHe9K89DSl1D+wvv7S6rauq95tJpC2dEzJw4zNXJik6jVVQ3n72a" +
            "tf/4rV6fodzNr3r8tb+/2/yQh+vADAxASQMABACa1ED6WEgkEje3dNnZmJJvpKK6mcpzd1trE3Wyam1J6ZJdUt4oCwDefXHWuy/e" +
            "awkVltaveWlbn/bIZjHjD22Q/jslo/T59/aoebQLS+vf/OSQonvYhJF+H74+X9Z/IzTQJTTQ5ZMfTh2/kN4zcVlV0ztbj/zw4UNa" +
            "fS9fWdO8fvO/JK1/O2vTjzbMH+bnJP9LR3tzR3vzGROGnbqU+dmPp1V7J2NibLDljQVRIe7yvzQ14ZiacHw8bOdNDbtwLfvD704o" +
            "mnjq5MWMCSP9Rw/31seLhb58d70rz0NKWzv3xff3KGr9Mxj0re8sjo3wlP3G19PO19NubIzvSxv38gXCXm8WL23a+9tna3reEV56" +
            "bPJLj02W/ruLy5+y4huSjH3y5sJxMb4oaQCAAGAgmZsZdnbxFf2VTqMpHf5FEER1fSuVfZkac9TJKovJ4BiwFN0DZGqoZab/CQSi" +
            "jV8eVXS0mQz6+ien9uy9/dJjky/E53Rxe/lU2t3y3Uduam/Mg0gk3vjFsZa2LkUJjAzZX7y3xFvx0I6ZE4eJRKJP/ndahb2//8qc" +
            "bi3gbiaPCeji8kk2/sP2S7ERnvp4m9eL76535bn/xd3IG71w60Dt/aPvT5ZWNCr666qF0fKtf5nQAOd1y0f9/E/vnT/rG9vf++LI" +
            "jx+v7M9qhZIGAHpNR1shMeGeJH8NCXTmcFhKN0KxV6WxkYGauaWyBZ3t4rn3WHJRab2iv8ZGefX6VtrIkD0+VuHTsj/3JajctVep" +
            "Q6dT5Sfz6WnNolhvZQO750wJjQh263OxjPAcFaX8AfasySEkM2CWVjSSdJXRWfry3fWuPA8pF+Oze+0DI2s0r5gfreivi2dFknT7" +
            "zMipPHg6BVdOAAD9DgBWL4pRNEcynU57atU4Khvp9SlLT6qtASyPTWELFDPTz7g8wT+HkkgShAW6KAzDApxJNrv7iFaWPxMIRNv3" +
            "J5AkYDLo86eHUdnUqgXRfd37HGULP98rojTaqCgvkgTXU4r07kqhF99d78rzkCKWSBQ9wr93CgJdSF7tGhmyI4JdST6+bU+80jex" +
            "KGkAADodADjamW95Y2HPGIDJoL/9/MywIBcqG+HxhFSSqf/WmMoWuNQy08/OX8tuUzDbkhTJo3QfDzuSD564mK6NyXkuxGc3tZAt" +
            "7BAa5EJx1vnhYe5UFuJxcbSMP7RB+t+k0QEU80k+N5Sao5D7jd59d70rz0PKtRv5FdXNJAmCHxy001OQL9k8Cq3t3NOXM3HlBACg" +
            "QnfnHh4R5v7314/+feD69ZTCxqYOM1PDqBC31YtifTxsNbsjmg5sYaBcSsghT2BnrXCktY0V2eDpltaum6nFI0kfBqvgYnw2eYIQ" +
            "f6qLOrOYjGB/pxupxdo4sORjVOqbBvOUfwP43fWuPA+IsdG+n761sK+fmvvo/9TsnXIu7i55AncXK2UJrJXuYsH0cFw5AQD0OAAg" +
            "CMLR3vyNZ6er/HEDA0rfTv3HLVS2YMDWuUMtEolvpyt5HGtupvBpupWFEflnE28XavY2JhZLbinLsJd7H5bV9HSz0VIAQCNd9Kq5" +
            "pWsQX1MG6rvrXXkeUsQSyQ1lvb8cbJVMqWyvLEFaVnlnF5/Kmz2UNABAADBoGRqwqCRTNGshdXwKW9D2PUkFhaX1vU6rJ4+tOG5h" +
            "s5g0GkGy9k3a3XKNZ1hpH18HW3PqG3zx0UkvPjqpr+2YjOyKzNyqorL6orL65pauzi5+F5fP4wv7UmCEPL5QB2NCvf7ueleeh5SS" +
            "sob2Th55GktzJVMqWyjr3SeWSLLzqyND3LT6XVDSAAABgE6ztqQ0wX9HJ48gTNXZUYeyGxuh7LXvgCCZjE/uXkU2vpnJZJCET0Wl" +
            "9QKBSP0x1vczXKk8w0qfrqmspq515+EblxNyGjQxTYdYrE/dfPXiu+tdeR5aAQCFs2NqomQ6NRNjAwo7atB2AICSBgAIALRu+/7E" +
            "33bFSf+9YHr4609Po/5Zpe+Lpdo6uOrkUCgSU5l6ws7aTNeObV1jm9I0E5d9pc6RqaxtdnfW2AqddfXKM6z+pK49iUTiP/cl7Dp8" +
            "o0+PugcHPfrueleeh5SaOuULoRgoe2fLofBSt6auDSUNAECpwbzooIujBZPC/DxqztBP8eN96pveP0iWWtOU6lpNLn/W0aX8TQtb" +
            "04/NBALR21sP/7kvYQi2/vXru+tdeR5SqFRepZdrJpOukR2hpAEADOYuQGwW08vdNrewhjxZTb1aT4xqG5R/nMmge7rq3OMcvtqD" +
            "H5Rqbu3s5wzT6RqOabf8cIpk6SKCICKC3RbNjAj2d7KyMJa1YC4l5Lz7+RF9r0H69d31rjwPKdQqL0392s3XfrCKkgYACAB0XUiA" +
            "s9IAoKSiQZ1dUOkPGhzgTLKG5cAFSFrvY9rewevnDAsEIg0OML15p/js1SySBE+vGbdmUeygrDt69931rjwPKVTOjlgsUZZA+egR" +
            "tvbH1qOkAQACAF03ZoTPgZO3ydMUlNSps4vCUuUfjwn31NIXlEhU/6whR/nERBd2v8LhsHTkbBobKu/fz+MLqIwUpGj7/kSSv04e" +
            "EzBYW//6+N31rjwPKVQG5wiFYsJAWQJN7AglDQCAPri/XmSIG/myRARB5BXWqjMTaEZ2JXkCGo2YOjZQS19Qnc7ZttbKJybi8gW6" +
            "czbtbJRP1tTF1ViGW1q7yOfjW70wZrBWHH387npXnocUBwpTMiidTYHKdAsOtmYoaQAASunWGwCJhCguq7+dUXo3v6q6trW6rpVK" +
            "D3uyr8egz5kSuuvwDZI0AqEoLbs8KsRdhe13dvGVdjGKDHZ3tFc4Ob3SVYTFpA/5qdwRFXF2sKDSnrbQmemLXJ2slKapa2hzcbTU" +
            "yO5Ss8pI+iSYmXB8Pe0H63VBH7+73pXnIUXpIr4EQbR38MinS6YyY5u7sxVKGgCA3gQAVTUtB07dPn05s6lFw4OfFs+K3HcsmXyx" +
            "3rikfNUCgOspRQKhkrcHaxaTPStVulwx+TP++ibVpzDydrdlMOgi0iNTW9/maGeuI4XEy82Gw2FxSZ/xV9a0RARrZnfkx9bW2pRG" +
            "G7TXBX387npXnodWAOBsbWJsQN61vamlw4N0sgSly0jT6bRAH0eUNAAAPQgAWtq6vvn9wvm4u2J1+rMr5mBrtnhW5N5jySRpzsZl" +
            "Pbd2AovZ56FdJy+mkyeICHYbEeZBkkBpv/ZO0lXGyquaVD4ybBYz2N/pThZZT4+yysawIBeKG4xPLtjw8QHZj6sWxjz78HgNnko6" +
            "nRYV4h5/k2xemuJyqkO6q2pbljz1i+zHUVHen7+7+IHmSDNZLMokLS3kAafu08fvrnfleUih0YiRkV7n4u6SpKlWtlZATb2SBBHD" +
            "3Pqh5z1KGgAMAgM8BiDxVuGqF/44ezWLvPU/IszjvZdmP6PqNfHRZaOsLcgWmW9p7Tp1KaOvmy0ub0i6XUTWTmLQ1z8xhXwjxsYG" +
            "dNKnqeRrr6bdrVDn+I+L8SVPcDe/mvrWbqeXyv84eri3xgvM5NH+SvKQUUpxU936bo0I9+hTM7etnaw3QkNTu15fF/T0u+tdeR5S" +
            "po4LUnpFVZKgTEkCktFWTIaS5zt9egCFkgYACABUF59c8OYnB8n7/Azzc9r2xcPfbFo2Y8IwE1WndzA14bz38mzyTgvb9sZ3dPZt" +
            "eZcf/75CHrc8vWa8p5uS9b+YDLobaafVskqFz/hr6lrzimrUOQUzJwSTLzgfn5xP8b4oFInlZ420MDMKCXDWeJmZNCrAijSWyy2s" +
            "IQ+ZZK5cz5P/MTai+0xN5MPHq2tbSDojpWSW6fV1QU+/u96V5yFlZJQX+TCezBwlEypk5ZElsDQ3mj5BYYzBYjHI3/EKe+vMOWHp" +
            "l6MXbpX+d+ZKJkoaACAAUFdOQfU7Ww+T9xZYPm/4z5+s8vd2UH93I8I8nlw5jiRBXUP7V7+do77B4xfSyfuiTBrl/9C8EVQ2FeBD" +
            "9gXTsxU+4//7wHU1u02ZmxnOnxZGfliuJuVR2dT+47ca5VreS+dEKV3WRwUsFmPt0pEkCcRiyf5jt5Rup6au9VJCjuzHqBD3nmEY" +
            "+VA/sURyLbn3AlBc3pCQXKDX1wU9/e56V56H1s2GRntmzTjya12r4pdL7Z28VNJeN4+vGEO+3Ar5DKHtPTpbtrR2yQ/xsrMxQ0kD" +
            "AAQAapFIiC9+OUc++eb8aWEvPjpJg5fCh5fELpsTRZLg9OXMn3dcpbKp+Jv5X/x8ljTecN/48hyKAyVjI71I/pqRU9FrZ9PTlzOP" +
            "nE1V/7CsWzba0tyIJMFPf19u71SyKk1GTuXvu6/JfjQxMlgyO1JLhWfhjIggX7JxfvtP3iJf20Eslnz642m+4P7o6ofmD++ZLNjf" +
            "mbz4/b7rWs9BjY3NHe9+fkTpkkY6Tn+/u96V5yFlfKzf+Fg/RX8VisS7j9wgaSiT3DLCh7nOI22REwRBPsK4rseMc2nZD1x4XR+c" +
            "XgwlDQAQAPTZpcScrLwqkgSO9uYvrpuk8f2+9Njkxx4aTZJgx8Hrb392iKQTM18g/H33tTc/PUQy+c+EkX6fv7OERXm1yAmxfuam" +
            "hiTB0oaPD+w9llxd1yoUiVvbuSkZpR98ffzDb09IJJSWpCFnbmb4zguzSMYhlFU1rd+8v65B4TG5mJCzfvN++QlJX358sonWluOh" +
            "02mbX5tnYabw1svlCjZ8fCBHwfSsXVz+xi+P3kgtlv1m9HDvUVG9dLo1NmKTzw1VVtX01Jv/XE7MbWnrEorEVbUtB07dXvvqX0Wl" +
            "9fp+XdDf76535XmoefuFmSQN8Z2HbiSl9DKwKjWz7C/FK9PZ2ZhuXj+XruyJi7832dy13d61SiTEXrl3iW7OVt2mKEVJAwC9RsuO" +
            "+5xGENL56LtdymhyP9NohPyc9bK/0FSaDvDdz4/Id8DotaVO/rReHRcTcrb+dIZkICObxZw2LnBMtI+fp72VhTGdTmtt5xaX1Sel" +
            "FJ+4mN6ouIs5g0F/YuWY1Qtj+3pUdh5K+vHvK339IhwD1vNrJ3zxC9WeS4tnRr76ZO+Dkg+dTvny13MkHYoMOex500LHDPdxd7Ey" +
            "NzPi84W1DW3pdyuOX0jLeLDn7uzJIW8/P1PbBTe3sOal9/eSdBhgMugzJgybPCbQ09XG0sKIyxOUVzZdTyk6ePK2/CABS3Ojv755" +
            "VNEY8Zt3il/etK+veWMxGXOnhh48lUIx/brlo2Vx6eQVX3NVWsts6zuLpWMH1d/CQH13Deqf8qypQ62OvKLata9uV3Mjn7y5sNuo" +
            "1j/2xG/bG6/mZuMPbej19/WN7S9s3FNa0agowl80M2LmhGBXJys6naiobj5zJYtkKmc7a9PvNi+nskhIWnbFM2/tVHgvpBFPrhw3" +
            "d2qoqQmntKJx2954+ZvU2qUjn1g5diiXNADQNZL/Lj0PXoIk8j9Kuv/t/v8HYBpQoUjc6zOeB653YwK0l4FJo/xD/J2/3XZBURDC" +
            "FwiPX0g/fiG9T5sNDXRZ/+QUHw87FbK0Yn701aS8DGVj4LrdJje9OkdTj4sWzogwNjL49H+nFS070MXl7z2avPdoMvl25k4Nff2p" +
            "af1Qivy87H/buuaNTw4qmhhEKBIrPYlWFsbffbCcZIaoEWEeMycOO3Upsw8tYBbjg1fnicVi6o1g3aTX313vyvOQYmNl8uunqzd9" +
            "dex6bzcCsVjy74nb/564TWVTwf5OW95YYG1pQiVxaIBzkK+jopfPEgnxy86rv+zspReokSF72dzhKGkAMJgMQBeguoa2zi6y+XYc" +
            "7czJZ+1Un621yUevz//1s9Wjh3vT1V7TKDTAees7i3/aslK11r+0Nb/1ncXD/JwopucYsD56fcHYaF8NHpNp44K2fflIaKCLah83" +
            "NeG8+sSUN5+dwWD0U6FycbTc/uXaR5aMNGCrEseGBDj/tGWl0mmaXntqGvlKDt3K1XcfLB8f6zs4rg56/d31rjwPKaYmnC83Ln3z" +
            "2RlWql7qTU04z6+d+NOWVRRb/1KbXp1rSjrDVS8XZxpt06tzSXppoqQBgD4agDcAjcpmabSzMe2fnAzzc9r6zuKq2pbTlzPjbuTn" +
            "FFT36ePe7rajhnvPmDDMg8Iq90qZmxp+t3n5n/sS/j1xW75XaE/R4R6vPD7FTQsr3nu4WP+0ZeX124X7T9y+kVpEcTSnnY3p9HHD" +
            "ViwYQXKP1BIWi/HkqrGLZ0UcPJVy8lJGbX0blU95udksmzN8zpRQKqEfx4D11cal2/bG7zma3MVVGLgasJkLpoc/umxUX5sXukzf" +
            "v7veleehZu7U0KnjAk9cSD967k5+cR3FT7k6Wc2dEjJ/WriJcZ/ffzo7WPz66eqvfjt3804JpSLkav3GM9OVNu5R0gBA7wzAGIAb" +
            "qcWvfEDWt7jnmqyKXLme9/Znh6T//mbT8hFh7uoci+bWzszcqrt5VWWVTVW1LfVN7Z1d/K4ufre+p9PGBU0ZExDo62ilndcUDc0d" +
            "V6/n3rxTXFhS39zW1dHJY7OZFqaGrk5WYUEu42P9vJQ9tNaIlrauG6nFWbmVBSX1NfWtTS0dPJ5QQhCGHJaRIdvCzMjT1cbHwzY0" +
            "0GWYnxNNB6atk0iIvKKa2xmluYW1ZZWNdY1tbR08Pl/IZDBMjA1MjTkertaBvg7DQ90DfRxVOyDnrt69lV6SX1zX2tbVyeVzDFi2" +
            "VqbeHrYjwtwnjvQfTE3/wffd9a48DzWVNc03UotzCmqKyxtq61tb2rg8voAgCDabaWbCsbM2dXO2CvB2iAp118gDl5KKhoTkwqy8" +
            "qrLKxvrG9vZOnlAoYjIYhhyWiTHHzdnKx8N29AifEH/nvhYGlDQA6K9mj1pjAAYgAMgprFm3/i+SBFEh7t9tXk5lU3uO3vz+z0ua" +
            "CgAUNSvXvfaX/KqxNlYmX763ROXePgAAAAAAAxgADECnQ6X9+0lm4ewmM7dK27ml0YinVj+weE19Y/uTb/yz4+B18o46AAAAAAA6" +
            "aADGAFhbmthZm9Y2KOyuXVrR2N7BU9q/UygS30ov6YcMx0Z4xkR4ys9cxOMLf95xdeehG+NifCOGuXq62tjamJoZc5hMBl7pAgAA" +
            "AAACgAfQaMTYGN8DJxXO8iaWSM5ezVo0M4J8Oxeu3W1p7eqfPL/13MyHX97Wbdb5tnbuiQvpJ3pMNLn9q7W+nuggBAAAAAC6aGDm" +
            "HZszOYR88s2/DySSN+7b2rk/7bjSbxm2tTZ56/mZdDzeBwAAAAAEACrw87JfMCOcJEFdQ/urHypcRL2ltYvkr1oyLsb3taexUAsA" +
            "AAAA6DfmQO346dXjM3Iq5WfX6SY7v3rF87/Pmxo6Msrbx8PW1ITD4wkrqpvikwv2Hktue7A3Tv+YPy2MwaB/8ctZgUCEogMAAAAA" +
            "CAD6wNiI/f3mh17ZvC9L8Uw+XVz+3mPJe48l687xmjM5xNfD9qPvThaW1qP0AAAAAIDeGci1x02MDf730YrHHhrNZjH16JD5ezv8" +
            "9c2j7744C0sBAAAAAIDeGYCFwHqqqm05eCrlfNxdkrlBe2VhZhQa6Bw+zDVimKuPp13/D9Itq2xMSC7MKawpKKlrauns6OJxuQLM" +
            "AgQAAAAA2qN/KwErIpZIMnIq7+ZV5RXVFpXVt7R1dXbyO7v4YomEY8DksFmmphx7GzN7GzMnB3MfdzsfDztbaxOUAAAAAABAAEA9" +
            "ANChvjd0Gi00wDk0wBknFQAAAABAW61uHAIAAAAAAAQAAAAAAACAAAAAAAAAABAAAAAAAAAAAgAAAAAAANAt+rQC1+sfHUi4VUAx" +
            "8b+/POVoZz4IztDkFV9zuQIqKd2crXb/8DjKNKBQAQAAwCAJAAAAQF+0tnPzi2rzimsrqpqr61tr61ubWzu5PCGXK5BIJCbGHBNj" +
            "AzNTjre7baCP4zA/Rw2urf7gzNda0e/LTgIAIAAA0IS8otq1r27X1NaMDNkmxgZmJhw7a7MgP8cgX8dgf2djIzaOMwwdZVVNKRml" +
            "KRlld+6W19S1kqRsbu1sbu0kqois3Kpj59IIgvBys1kwPXzGhGDyWtMPjXtNxRgIEgAAAQDAINfZxe/s4tfWt+UX10n7qnEMWFPG" +
            "Bi6cHh7g44DjA4NebUPbQ8/+pvLHC0vrv/rt/F//Xn/zuekjI70HwQEhCRIQGwAAAgCqPn93sezfKRmlz7+3ZyicoQu7X5H9+6cd" +
            "V/45mIRSqy+4PMHx82nHz6dNGuW//qmpFmZGKFQA5Bqa2l//6MCSWZEvPz5lEH/NnrEBQgIAQAAAMKhcTMi5lVH6zguzRg/3xtGA" +
            "IYXNYi6cET4+1s/DxdrY2KClrauguO5yYu7xC2kikVjRp/49edvAgPXMmvFD50AhJAAABAAA/cHX0y7+0Ab533z+89nDZ1JJPjI2" +
            "2vfTtxZK/93F5Te1dGbkVF5OzLmalEfeJ7iltevNTw6+99LsaeOCcORhiHCyt/jq/aUuDpay31iZG1uFGY8I81g8K3L95n11je2K" +
            "PrvzUJK3u+1Qri/dLimIBwBAg7AOAICKDDlsJ3uLaeOCtryx8Leta5ROOysWSz7+7uSdrHIcOhgKOAasrzY+0PqX5+Vm8/X7y1ks" +
            "BskWfv7nCo8vxJGUxQPy/wEAIAAAGGCBPo6/frba1dGSPJlQJP7w2xNo08BgbZ7Ke2jeCBfSGuHhar1sznCSBLX1beRv5HDAEQwA" +
            "AAIAgIFkZWH84evzmQwldaqqtuXAyds4XDC426A0GrFgerjSLcybGkae4GpSLo4zggEAQAAAoLt8Pe2mTximNNnB0ym4T8MgaG6S" +
            "8HKztbEyUbopZwcLR3uyvnMZOZXtnTwcc82eHQAABAAAmrRwRrjSNFU1LQUldThWoI/NSootywBvqmtf+JIuACwSifOLanH8++GU" +
            "AQACAABQkb+XA5XVfzNyKnCsQI8akX1lb2tGMaWFuZL1MZpaOnEiBuo8AsBghWlAATQaUtNpLo5WOQXV5MkqqptxrECX24sqsLM2" +
            "vXZwQ18/ZcRhKwsAOnBGNH5mMakoAAIAHVJc1hB3Iy89u6K0orGhuYPLE7DZTEtzIy9Xm5gIzyljA81NDbWaAS5PcCutJC27Iq+o" +
            "trq2taG5nccTisRijgHL3MzQwdbc18M2JNAlNsLTyJCt1ye+o5OfXVB1N6+6orq5qralpr61o4PH5Qu4PKFEImExGUaGbHMzQ3sb" +
            "MxcHSz9v+7BAZ1cnK/X329rOvX67sKCkrrSisbyqqb2D18nlc7kCGo3G4bAMDVjWliYOdmYOtmaerja+nnaebjYsJkO/jq25KUdp" +
            "mvYOnq6dGo2rrGm+eackp6C6qKyhrrGtta2LxxNKCMKAzTQ14dhambi7WPt72UeFunu4WPdDfgQC0eXruQnJBXnFtbX1rV1cgQGb" +
            "ZW7K8XCxDgtynTTan3zKmtzCmosJORnZFaUVja0dXDqNZm5maGNpEhbkEh3uOSLMQ7UWlU7XRFsze1szTzcbX087T1dt1US+QESe" +
            "QCTGg2tEAgAwSAOAm3dK/thzLT27e78ILldQxW2pqmmJTy74cceVNYti1yyKYTA033Mpt7Bm3/Hki/E5vU7R2NnF7+ziV9W0pGSU" +
            "7jt+i8ViTBoVsHpRjJebjX6d75zCmrikvGs38wuK68SKn/Lx+EIeX9jU0llc1pBEFEl/6eJoOWtS8ILp4aqFYfHJBXuO3ryTVa5o" +
            "+U9Bu6itnVvb0HY3v+p+AWXQfT3tI4JdI4JdQwNdTIwM9OjOSoJOp+nOqdFwFM0VHL+Qfuz8nfzi3sc5SGtTTV1rRk7liQvpBEE4" +
            "O1jMnRI6f3q4mYny2Gnyiq+5XAGVnLg5W+3+4XHpv09ezPh5x5WG5geeJXdx+V1cfnVd6/WUot92xU0bH/TyY5NNe+ShqLT+220X" +
            "bt4p6fb72vq22vq2rLyq3Udu+nraPb924vBQ98FdE8OHab4mdigb42tpZoRbNSIBABhsAQCXJ/jil7OnLmVSaVj8tisu/W75ljcX" +
            "ajADLW1d3/5x8ezVTOpvvQUC0ZkrmefishbNjHjukQlsln70pCqvalq3/i91Pv7rzridh5IeWz5m6dwoOuXbRU1d66avj6fdVWUB" +
            "LKFIfDe/6m5+1a7DN0ZFeX/+7mLdP86tbV1K05gac3Th1Gi8JXHs/J3fdl1rbO5bn42K6uaf/7n6z8GkNYtjV8wfodkIXyAQffz9" +
            "yXNxd8mTiSWS05czUzPLvv/wISd7C9nvj51L+/K3cwJlT6nzimpf+WDfq09MWTgjYnDXxN1HboyK8t76jsZqYkV1E3kCpYMEQIOR" +
            "AMIAgCFigAcBt7Zzn317F5XWv8z1lKJPfjilqQxk5VateenPM1cyVejzKhZL/j1x+8k3/qlXvJr94NPRyf/uz4sffXtSTO2QFZXW" +
            "P/XWP6q1OfSRSCQuqWxUmszF0WLAT43G6/Krm/d99uOZvrb+Zdo7eT/tuPLUmztrG9o0lSuxWPLeF0eVtv5lqutaX3x/r2zeyR0H" +
            "r3/642mlrX/Zvr745dyV63moiX04QRJJQUk9eRpPV2sC+jEMwHBhgKFgIB9dC0Xi9R/uzyms6esHz8XdNdNEV4db6SUbPj7I5fXe" +
            "nWBEmMcjS2J9vezpNFp+ce3Owzeu3cjvmSyvqPb5d3f/uGWllYWx3p1+Go0YG+07dWygn5e9jaUJi8Xo7OLX1Ldl5VWevpx5J0th" +
            "W+HMlUwGg/bOC7PIty8QiN7eeriuofcAycTIYPaUkNgILw8Xa3MzQxaT0dHJa2jqyC2quZyYc+1mgaIuCrosK6+KSgeV4ADngT01" +
            "mlXX0P7Ce7vLqnp/lEun0xbOiJg5cZirkxWdRquobj57NWv/8VsCYS8N67v5VY+/9vd3mx/y0ESz79ddcXE3+tYir6pp+f7PS289" +
            "N+PEhfSfd1zt6x63/nQmfJhLXzvnDHxNnBwSo6AmxidrsSamZJR2cfkkCbzdba0tTQgYiEiAwAsBAAQA2rBtT3xWbhVJAmMj9qqF" +
            "MeNj/RxszQQCUVFZ/dFzaacuZRAEof768IWl9W9+ckhR63/CSL8PX58ve7ceGugSGujyyQ+njl9I75m4rKrpna1HfvjwIW0MTtAe" +
            "E2ODLW8siAp5oNeyqQnH1ITj42E7b2rYhWvZH353QtHjz5MXMyaM9B893JtkFzsP3yit6P1xuI+H3VfvL7V+MGqS7t3D1XrauKCi" +
            "0vpNXx9T1I9cZx08laI0jauTFfmw1344NRrU1s598f09ilr/DAZ96zuLYyM8Zb/x9bTz9bQbG+P70sa9fEEvQ24amjte2rT3t8/W" +
            "2NmY9vzrhd2vyP79044r/xxMUpSx2vq2nQeTCIKwsjB+ZMnIUcO9bK1MO7n8lIyyn3ZcKa9S2PPk5IX06DCPL345J20AzZoUMndK" +
            "qHQ8ekl5w/4Tt05ezFD02ebWzmPn0lYvitGnmrhxqRVJTSyr3/TVMS2tXCG9npOIjfTCfRphAABo3IA1WLPyqnYcvE6SwNzU8I/P" +
            "H35kyUgPF2uOAcvUhBMa6PLui7Pee2k2QRBqPpESCEQbvzza2dX7kycmg77+yak9e9a+9NhkQwUz1qXdLd995KZ+nfv3X5nTrc3R" +
            "zeQxAa89OZUkwQ/bL5GfCJK7+1vPzbAmfWfi6Wbzw4crnB0s9OiQZudXX4jPVppsyazIAT81GvTR9ycVNS4Jgli1MFq+9S8TGuC8" +
            "bvkoRZ+qb2x/74sjan4FLk8glki83Gz++XbdktmRTvYWLBbD3NRwwki/Hz5cQbJcg1gi2fjlUb5ASKfRNq+f9/bzM0MCnE2MDAzY" +
            "TD8v+3demDVtXBDJfo+eu6M7NVHanYOkJr753Azyt5eertqqiQUldWevZpEk4Biwls2Jwn1aF8IA9AsCQACgGdv2xotJJ3d76bFJ" +
            "vc52N2PCsDmTQ9Tc+95jyUWlCjuexkZ59XpHNDJkj4/1VfSpP/clqNz7uf/FRHiOilL+hHjW5BCSOQdLKxpJOicUlzeUK+4T4k9h" +
            "oVBTE84rj0/Rl0Pa0Nzx3hdHlbZZXR0t508PG9hTo0EX47N77Roni6VXzI9W9NfFsyJJBtBn5FQePJ2iZvZYTMYnby40N+veIcfW" +
            "2mRcjK/Sj69YED1pdEDP3y+cSTbSVzqh54DXRFmLTUlN9KJUE1/WdE3s7OJv/uY4+V1gyewo9P/RwUgAABAAqKiypjnpdhFJAnMz" +
            "w8ljAhX9ddXCGHX2zuUJ/jmURJIgLNBF0Z9CFHfd5vIEevQSgGIQRafRRkWRvYK/nlJEcpYV/UksllBc3Ccm0lMvWgBZuVVPbthB" +
            "8pXvtUdZjI2vzCGfT70fTo2miCWSn/8h6yUfEuhCMrOnkSE7ItiV7DHBnnhFnfQomjkxWNHs/oG+juSfZbOYDy+J7fVPAd725HPv" +
            "ZOdXD2BN7NZK00xNjNBkTWxp7drw8QHybkVBfo4k74gAYQAAqGNgxgAcPZtGPnNFdJgHU3F/ejdnKzdnK5JeB+TOX8tua+eSJPB2" +
            "t1X0Jx8PO5IPnriY/tTqcUxdHQng4mgZf6jP63S6OZOtOpSSUaroT43NnSQfPHgq5fEVY6i0ewJ8HOJv5uvg8eRyBY0tHRk5lRfj" +
            "c6iMNGUy6O+/PCeot3ZnP58aTbl2I598SeNgPyfyLQT5OiYpDlRa27mnL2cumB6ucg4njwlQ9Cdnubk+exUb6alotns2i2llaUwy" +
            "/VdxecOA1MReL6tNOlYT42/mf/Xb+Zr6VpI0jvbmn721WF9mWB6yYQCB4QEACAD65FZ6CXkCpf1DQgNdVA4ALiXkkCewszZV9Ccb" +
            "K7JnYC2tXTdTi0dGDapRa+RrM9U3KWwDkd8X/tqfyOMLVy6ItlQ2yffWtxfpztGIu5E3euFWFT5oZWH83kuzo8M9dOHUaIrS6TXd" +
            "XayUJbBWugt1AoAAH4VXkp79groJ9CF7RWBhZkgSALR1cPu/Jip8qEJaFf/+l2pN/OwttWoijy+8cj338JlUpVORRod7bHx5jgXW" +
            "/0IYAACDKQAQCER5RbXkadycLMkTuKg6Ik0kEt9OV/JklKRlYGWh5J6UeLtwkAUANNJLe3OLwkWvLEmPlVgi2XX4xt5jyeFBriPC" +
            "3MOGuQb6OJD3jdFfU8cGvvrkVCrL3PbPqdEIsURyQ1kvIwdbM/IE9soSpGWVd3bxjQzZKuTQ3MyQZMFaY0Mla9mSD3s1Iv14RwdP" +
            "h2qiuZKauPvIjX3Hk8ODXIeHuocPcw3QTk08cjb1u20XlZ6yNYtil80dTkeLEmEAAAyyACC3qKbX+b/lKe1sqrTdoEhhaX2vMw/K" +
            "Y7MVHhY2i0mjkXV/1KMVr8QSSUZ2RWZuVVFZfVFZfXNLV2cXv4vL5/GF1DfCFwh5fKFBb0cs0MeR/FhJ47Fb6SXSN0IGbGaQn1Nk" +
            "sGtspJf0s/qOw2FNGxu0cEa4n5e9Tp0ajSgpa5AtmKW46alkcQwLZfPliyWS7PzqyBA3FXJI3sRnKzsyJNMEEQRhwCZrInN5Qn2v" +
            "iRHD+rUmerhaz5kcumBaOIfDwo1Zf8MAxAAACAAUqq5tVZpG6aJaRhy2anun0nGIzSK7tTOZDJKVQYtK6wUCEYul00+ya+padx6+" +
            "cTkhp0ET0xaJxWIFjT+jEH/ntOwKitvh8YUpGaUpGaV/7Im3NDcaE+0zZ3JosL+THjX3zYw5JsYG9rZmw/ycgnwdQwOdDftYUPvn" +
            "1GgmAKBQlUxNlDxlNzE2oLCjBtUCACaTbDQOna6kqcJgMEg/TrZxCSHRqZoY7O+c3veauG1vvKW50ZgRPrM1XRPpNJqNtYmzg6Wz" +
            "g0Wgj0NspJe9jRkBgyIGIPAqAAABQK+o9I5V+tjSwEDFnNc1tilNM3HZVyp/O6FIXFnb7O6so2vXi0TiP/cl7Dp8o08PF1W2dtmo" +
            "VzfvV+GDTS2dx86lHTuX5uVm89hDYyaM9NORAzg22vfTtxYOglOjkTBSeUU2UPI0l2PAorCjNmLQ6f+auF7lmng+7dj5NC83m3XL" +
            "NVYTp4wN3PjyHNyAEQYAwEAZgPlqqAQATGU9UFWeaUfR4l8aROUVx4AQCERvbz38576EfmtixkR4Lp83XJ0tFJbWv7P18LPv7Kpr" +
            "aB/E9bD/T436OrqUd3NXWk/JH9JT3xFOt5KaGO65fK66NfHdzw8/9+6uusbBXBNB42EAAOimAXgD0NWlfGJvKs0C1fAFIm1/webW" +
            "Tt082Vt+OEWyZhNBEBHBbotmRgT7O1lZGMuabpcSct79/IjKO31h7SQOm/X3gUR1bgZ3ssofXb/9x49Xks+EqL8G5NT0Q1VS2s2G" +
            "vCPNvR3pT1Ck1dN9MSHnPTVO9/NrJ3EMNFAT163f/r+PBm1NBG3EAHgVAIAAgCAIwtBQ+Ut/oVBswNbK3tna753f3qGLDyxv3ik+" +
            "ezWLJMHTa8atWRSr8f3SaMSTq8aOHuH93baLGTmVKm+nqaVzw5aDf329VnujWofaqemHqkS+zitBbZQCe3CdcdVOt/oPU2k04omV" +
            "Y0cN9/7+T3Vr4hufHNz+1SCsiaC9MAAxAAACAMLUWPlkiAKhkCDIIgChSMXRjVQGZV7Y/crgm4li+/5Ekr9OHhOg1SbmMD+nXz5d" +
            "nZVbdeTcnfib+U0tqrwkKatsPHwmVc2eDDg1mmJspHz8rlAoJgyUJdDEjgbx6dZsP4phfk4/f7I6K7fq6Hm1auKRs6nL5gy2mgha" +
            "jQEIvAoAQACgNI3SSfR4PBV7BdhaK1/NnssXDLIAoKW1i3x+0tULY/ohG0F+jkF+jhIJkV1QdSut9E5WeVp2eZ9emBw9d2eQBQA6" +
            "cmpU4EBhKl4uT0A+zw+XJ9DIjgbr6dZSL2r5mng7XcWaiAAAVAgDEAMADN0AwNHeXGmappYO8rt+J1fFsbzOFFYQ6+IKLAbXlHSp" +
            "WWUknTHMTDi+nvb9lhkajQj0cQz0cVy9KEYskRQU191OL028XXArvVRpj5HisobG5g6ls8Ti1PQDpYv4EgTR3sEjXzybypQA7oOo" +
            "uzn1090PAyhlNXHVwv9qYkZp4q2C2xlaqYnL5gxHzAB4FQAwdAMAX087FotsKn2CIOqVTTRBZQrCXnm72zIYdBFpD6La+jZHO/PB" +
            "dJrrm8iOp6216UBdjuk0mq+nna+n3fJ5w+sa2rfvTzh8JpX8I1W1LYMpANDZU0OhXW5tYmxA/ti4qaXDw5UsTlC6XDGdTgv0cRxq" +
            "p7v/p0+5XxPnDq9rbN++L+HI2aFVE6GfwwDEAABDLgBgMRl+nvaZuWSj0JQu11Ve3aza3tksZrC/050ssrfwZZWNYUEuFDcYn1yw" +
            "4eMDsh9XLYx59uHxunaam5rJevqST7qq8nCLvKLata9ul/77189WD/NTspCQrbXJ609Ps7U2/W1XHEmytnbuYKqBA3JqNIJGI0ZG" +
            "ep2Lu0uSplpZoF5TryRBxDC3wdQfj8rpVtT6FwlVr4mPrr9XE3/5lEJNtDJ5/elpdtamv+3WWE2sa2zfceB6QnJ+Q1OHqQknMtht" +
            "1cIYX0873IMRAwDAgKAPyF5HhLmTJ8jOryZPQN6Plty4GF/yBHeV7V3e7fRS+R9HD/fWxTiPtB1JfiNvaNLAtN9ZeVUUU65aEE0+" +
            "UNtocA0JHfBTo46p44LIExSXNyhJUKYkwdSxgUPqdJM8+6/v35q4UllNpD44O+1u+SMvbzt46nZ1XatAKGps7jh/7e7jG/4+cSEd" +
            "9+AhHgMAwNAKAOZODaOTxv7JaSUkfYRKKxqVviIgMXNCMIt0BsP45HyKFyahSCw/o5+FmVFIgLMOnmYzE7KB19W1LVyuwrGYKZll" +
            "6mfg3NW7FFOyWAzyKcatB1evgwE/NeoYGeXl6kR2sjKVTTeZlUeWwNLcaPqEIJxuqVRNnO7zcRqriRT7/9Q2tL3xycHWHqGsSCT+" +
            "7MfTtzNKcRse4jEAwgCAIRQAONiajRpB9qS8tZ17RvFU2TsPJamzd3Mzw/nTwkgS1DW0X03Ko7Kp/cdvNTZ3yH5cOidK6cpHA4J8" +
            "6LNYIrmW3PuyRMXlDQnJBepnIDO38vrtQoqJSdpAJkYG9raDaoD2gJ8atS4fNNoza8aRJEjPrmhV/BKjvZOXStoZ7/EVY9gsJk73" +
            "vdN9Sy9r4o4D1xW9yBJLJD/vuILbMCAGABgqAQBBEOuWjWIwyPb+/Z8Xe+0ecOZK5nG1XxyvWzba0tyIJMFPf19u71QyKV5GTuXv" +
            "u6/J3xGXzI7UzdMc7O9MHpn8vutaz9Gcjc0d735+ROl8IBR98r/TlTXNSpMVlzWUVirsFjI2xofJoA+mGqgLp0Yd42P9xsf6Kfqr" +
            "UCTefeQGSfxM8qIvfJjrPNJAfXCe7t29n+73NHe6P/1RAzVxTDTVmphIGrdk5VW1tHXhTgyIAQCGSgDg7+3wyJKRJAnaO3iPb9jx" +
            "576E4vIGLk/Q3sFLz674+PuTm785QRAEQ71WoLmZ4TsvzCLphlRW1bR+8/66BoWdbi8m5KzfvF9+FvOXH59soqvd042N2FEhZOMu" +
            "yqqannrzn8uJuS1tXUKRuKq25cCp22tf/auotF5TeahvbH/m7V3XU4pI0tTWt733xRFFdwIajZg/LXyQ1UBdODVqevuFmSRT/ew8" +
            "dCOpt5Oemln2l+IlsexsTDevn0sfdIMElZ7u8qqmp9964HQfPHX70fV/FZVpsiY++86uJGU1ceOXmqmJStcaU20xMkAMAADqoGXH" +
            "fU4jCIKgET2m5qXJ/Uyj3Usj92P3NH0lEomffWeXaovSL54VeeDkbYqJV8wf8fzaiT1/f+h0ype/niO56Bhy2POmhY4Z7uPuYmVu" +
            "ZsTnC2sb2tLvVhy/kNYt27Mnh7z9/ExtnKHJK74meRFPYus7i+VHJN+8U/zypn193QiLyZg7NfTgqRSK6dctH/3YQ6Ol/5afBUhe" +
            "sL/TtPFBwf7OjnbmJkYGQpGouaWrsKw+4WbBiUvpJF926eyolx+frMFjqyiHfRUxzPWHj1ao/PH+PzWaKlTybcoXNu5RNDKHTqct" +
            "mhkxc0Kwq5MVnU5UVDefuZK171iyolmM7KxNv9u8XNHoAtUyv2xO1EuPTSYIYvVL2/oaO9HptLgDrxMEsfdY8nfbLqpw3A79/oyd" +
            "tamap3vOlNBDp/twutctv18TZbMAda+J44KC/Z0d5GpiUVl9fHLBSWU1UXowqVj69C9VtS0kCU789YK5qSFuxtCtdQEAymJmSW/B" +
            "s0T+R0n3v93//0D2r2Uw6F+8u+SlTftyCqr79MEpYwInjvSjHgAosnBGhLGRwaf/O83j976ucBeXv/do8t6jyeTbmTs19PWnpul4" +
            "QRkR5jFz4rBTlzL70OZgMT54dZ5YLKbeyqQiI6dShahv0ij/5x6ZMCjrsO6cGpXZWJn8+unqTV8d6/UNj1gs+ffE7X9PUKqwwf5O" +
            "W95YYG1pQgxSKp9ukVhMPQDQXk2cOMr/2Yf7UBNjI71Ish3k64jWP3RroCAGAOgHA9yd2tSE8+PHK2ZOHEb9I9HhHm89P0NTGZg2" +
            "Lmjbl4+EBrqonP9Xn5jy5rMzGPrQMf21p6aNCPOgmNjW2uS7D5aPj/Ud8GyzWIzHHhq9+bX55HM36TU9PTXd6sKXG5e++ewMlReH" +
            "MjXhPL924k9bVg3i1r8qp9vK5NtNy5VOXtw/NXHd8tGb1/etJq5ZFGti3HvfSDqN9tTqcbgNQ88YAAC0beBn2OAYsN59cfb08cF/" +
            "7LmWnl1BktKAzVy1MGbt0pGabW17uFj/tGXl9duF+0/cvpFaRHGknZ2N6fRxw1YsGKFHj684BqyvNi7dtjd+z9HkLi6f5DgvmB7+" +
            "6LJRpqRTFirl42G349t1KZmlKRllaXcrVJi03tbaZOrYoCWzIgfZzD8Dfmq0Z+7U0KnjAk9cSD967k5+cR3FT7k6Wc2dEjJ/Wrii" +
            "luIgY8Bmffne0m174/ceU3K650/TTE38+5t1qdKamK1STbQymTouaPGsSHubPtdEOxvTT99c9OanB7sNbmYw6OufmEo+IgKGcgyA" +
            "9wAAWjWQYwB6Ki5ruJqUl5ZdXlrR2NjcyeMLWEyGpbmRl5vt8DD36eODLMyMtHo4Wtq6bqQWZ+VWFpTU19S3NrV08HhCCUEYclhG" +
            "hmwLMyNPVxsfD9vQQJdhfk76e3lqaes6d/XurfSS/OK61rauTi6fY8CytTL19rAdEeY+caS/NtqXjc0duUW1BcW1FdXNNXWtNQ1t" +
            "ra1dXTwBlycgJASTyTAyZJubGtpam7g4Wnq724YGOnu72w21e8CAnBotqaxpvpFanFNQU1zeUFvf2tLG5fEFBEGw2UwzE46dtamb" +
            "s1WAt0NUqLuHi/WQatk8cLrj7t5KLynocbqHh2qxJuYV1eYX11bUNNfUtdbWt7W0dXF71EQbaxMXB0sfD9uQAA3UxNr6th0Hryck" +
            "FzQ0tZuacCKC3VYvjPHzssc9GMgaKIgBAMjuJmqNAdCtAAAAYIi0/gEAMQDAQAUAdBxBAAC0/gFQawCGDgQAAAAAAAAIAAAAQHPw" +
            "IBMAdQcAAQAAAFowAIAaBIAAAAAAbRcAQD0CQAAAAIBWCwBqEwAgAAAAAAAAAAQAAAA6AA8sAVCnABAAAAAAAAAAAgAAgEEHjyoB" +
            "ULMAEAAAAKCNAgCoXwAIAAAAAAAAAAEAAICewuNJANQyAAQAAAAAAACAAAAAYNDBg0kA1DUA3cfsz52NXrgVRxwAAAAAoKf4Qxv6" +
            "Z0e07LjPaQRBEDSCIGi0B/8m9zONdi+N3I/d0wAADGV4JAnQz9AGgSF8x5H0duuRyP8o6f63+/9HFyAAAAAAgCEEAQAAAAAAAAIA" +
            "AADoC/T/AUC9A0AAAAAAAAAACAAAAAAAAAABAACA/kI/BADUPgAEAAAAAAAAgAAAAAAAAAAQAAAAAAAAAAIAAAAAAABAAAAAoEsw" +
            "BhEAdRAAAQAAAAAAACAAAAAAAAAABAAAAAAAAIAAAAAAAAAAEAAAAAAAAAACAACAvvrkh1OjF27d8PEBMeYQAQCAoYSp+1m8nlK0" +
            "fvN+2Y///vKUo525BrefU1jz+of/+nrZf/7OYjqdptpGyqqaXn5/r5216bebl7NZGjuqDc0d8x79n+zHre8sHj3cexCfo5SM0uff" +
            "26Olc63tgqS/mRl8qBzelMyyExfTvdxsNr06l06jDaavn5RStP7D+19//8/3vr6i3w+aL6hTUjJKX9i4Rx+P9oDkfMAP19C5+wAM" +
            "TADw0XcnT13KoJj4/O6XDTns2AjP+EMbqmpbljz1izaydDE+u6G5o+F2YVlVo7uztWobiUvKq65rra5rzc6vDg100VTerC2M4w9t" +
            "IAhi8oqvuVyBzhYjTZ2jiGA37Z1rrRYkkoLNZjFtrU3Ch7kunR3l62nXD5kZTFS4YlA5vAKBaOtPZ8xMDbe+s9jIkD2AX/BWWsml" +
            "xJzUrLKGpo6uLr6ZqaG5qaG1pbGfl32gj2OAj4MKDYWYCM9rBzdU1bYsffoXKr/XO3rxRSKC3fT0aA9Izgf8cOnv3QdAPwKAd1+c" +
            "9e6Ls+KTCzZ8fIAgiB3frvNys+mZbNfhG//763L/ZGniSP+TFzO83W1cHCxV3siYET77T9yysTLx87LXrxIgPRccDuvC7ldQHzRe" +
            "sMViSXVdy5Gzd3YeSjp1KeP5RyYunzccJ3HArxh//ZtYVdPy7QfLB/A5XHVd64ffHs/IqVwwPfzt52a5OVtxOKymls6s3MqDp1N2" +
            "Hb4hTaa/z+kBANCqQQCguwJ8HI79+ZyaG3Fztjr02zM4mNANnU5zsrd4Zs14gUC091jyd39e9HK3GRHmgSMzgIrLG/45mPTa09PC" +
            "glwGKg/5xbUvb9rXxeV/u2l5+DBX2e9trUzGx/qNj/X7ZefVHQeu42QBAIBW2ic4BAD9YNXCaOk/9h27haMxsDxcrC/vXz9ncshA" +
            "ZaC1nfvmJwebWzufXjNevvUv78mV4/y9HXCyAABgCAUAKxdExx/aIO3OCzAIWFuaGBuxCYLIK67B0RjiV4y/9idU17VamBktmhGh" +
            "KA2NRsyfGoYzCwAA2qBzXYCWPfPrMD+n91+Zo9rHW1q7Zj3yvfxvbK1NDv/+rPTfj7yyPb+4VvanfT89ueyZX2U/9pxjRyIhLiXm" +
            "HD+fll1Q3dHBMzc1HObvtHBGRHS4h6I99jpRz5XrecfPp93Nr2pr55oYcwJ8HGZPCp44KkCFqUdyCqq370+8c7e8s5Nvb2s2ZUzA" +
            "2mWjWExGz5RKdyo/LwGXKxi9cKvss9u/WisbrkrlIKisi8v/52DShfic6roWIw7b39t++dzh7i4Kh2JrLzONzR1XrufG3cgvq2yq" +
            "a2xjsxiuTlZjo32XzYnS1CBR6VSTNILsrF9KyHn38yPSf8t3YSypaFj5/B+yZLLRrlROIsWv1nPKqUAfhz/3JcQnF9Q3totE4m5d" +
            "Kq8m5R07l3Y3v6q9g2dmamhjZRLk6zgm2icqxK1bgdRg+VfzikE+rRb1MiAQiE5fzjx5Mb2ipqWltdPc1NDHw27UcO+x0b52Nqbk" +
            "eeByBYfPpBIEMTbah8EgewQzb1rYvGlhPUvptRv5ZVX/5dDRamy071INlVKJhLgsrV+F1R0dPDNp/ZreS/0SCESnr2SevJheWdPS" +
            "0tppZmroS/kIKK2GKnzBhFsF+4/fyi2s6eTyHWzNJ432X70wpltASHHjjc0d89bJFZK3F1tbGm//NzHtv6vu5DEBa5f2ctXt4vL/" +
            "OZR0Ue5qtmwO2dVMWom6VY1ZEx+oGqplpq+HURs5p3Tx78tOyQun/H57qZ6edqN7FE7dufv06TpJ8dtRufrZWBprpDnRp3aX7OZF" +
            "5Xj2Nc8avCEiANA/5maG8Yc2HDl7Z+tPZwzYzKPbnjMxNrj/4O3rtQ3NHQsf/+n1p6bNnRpKEATJHDsCgej9r45duZ47Ksr7py0r" +
            "newsCsvqv/nt/Csf7Fs6O+rlxyfL75FkIx98c/xSQs6kUf4/fLjC2cGiqrZl+/7E9744OiY6a/P6eQbsPpyC5DvFRWUNLzw60cXR" +
            "sqi0/pP/ndq+P7GqtnXjy7NV2Kl0XgLy4TIUD4Jqmlo6X9i4p6i0fvbkkC/fW2JnbVpYVv/tHxf8FQyk1mpmNn5xNCWzLDrcY8sb" +
            "C1ydLGvr2w6dTvl9d9zpSxk/bllpZWGsZsmsb2zv7OITBOHjYUeSbOIof9lJkf+9u7N1/KEN2fnVj73+t/zvqZxEil+t25RTjU0d" +
            "j2/YUVPX2uuJ6FbAGpo7Lly7+9vua4dOp7z6xJTFsyK1Uf7VRz6tFsUDJRSJn39vd1Zu1fNrJ04ZG2BizCmtaPz5n6tf/35+3/Hk" +
            "vT8+SZ6HlKwyHl9IEIQKPXw2fnk0NbMsOtzj4w3/5fBMyu974k5dzvjxY3VLqUAg2vT1vfr148crnewsisrqv/79/Kub9y2dHfXS" +
            "Y/frl1AkfmHj7qzcqufWTpwy5t4R+GUn1SOg8S+471hyXnHti49O8nS1qW1o++vfhL/2J169nvfd5ocszY36unErC+NrBzcQBDFl" +
            "5ddcruBmWnFxWcPzaye6OFoWlNRt+eHkX/sTq2tb33tpdrer2Ysb9xSV1c+eFPLFu0vsrE2Lyuq/3XbBT/HVbPM3xy8l5kwc5f/9" +
            "5ntV469/Ezd+eXTM1awP/qsaqmWmT4dRSzlXevHv606pF85eq+dXv53feyx5309P6uDdh/p1kuK3o3L1k29OFJTUffz9SZWbE31t" +
            "d1E/nn3NswZviEPBAHcBWvPSttELt8r/V1HdrP5mp40LNOSweXzhmSuZ3f504ny6AZs5ZWyA0o1888eFK9dzvd1tP3lrobuzNYvF" +
            "8Pey/3LjUltrk/0nbh0/n0YlJ1//fv5SQk74MNcPXpvn4WrNYjHcnK3ee2l2bITntRv5n/98pk/f6/y17C1vLPB2tzVgMwN8HN58" +
            "bgZBEGevZtbWt2lppxo5CIp8/P3JotL62AjPt5+f6exgId34V+8tvZqU1/+ZIQjC0d78kzcX+nracQxYbs5WLz02edGMyLKqpu+2" +
            "XVS/TO48lHTvifXcqP6vaCp8tV92XnV1tPztszXnd798fPvzU8YEyp+ISwk5kSFusgLmYGu2amHM849M1Gr5194Vo08H6uyVrIyc" +
            "ygkj/ZbPG25taWLAZvp62n3y5kKKkwjnF9XK9qVaDre8IZfDdZMXzogsr2r67k91S+m32+7Vry1v3qtffl72X7631Naqe/2SHoHx" +
            "I/2Wz1XlCGj8C15Lzv/i3SV+XvYsFsPZweKt52YND3UvKqv/5IdT6m/8wrXsjzfcu+oG+Tq++ezMXq+6W74/WVRWHxPh+dZ/VzM/" +
            "L/sv310ap+Bq9vUf5y8l5oQHuX6w/n7VePfF2TERntduKqwaFDPTp2/aPzlXc6d9LZzdquenb3UvnDp196F+naT47franAjydXzr" +
            "uZlqNif61O5S7XhSzPPA3usRAFC149t18Yc2yP/n7GCh/mYNOeypYwMJgjh67k63V3jHzqdNHRuotK9wSUXDkbOpBEGsmD+CKfea" +
            "3siQPX9aOEEQ2/YliMVKVg8tLm+QZmD1whj5lYZoNGL1ohiCIE5dyswp7EOP8CljAuRfUfl7O7BYDImEuJtfrY2dauQgKHI3vyrx" +
            "ViFBEA/NHyH/ew6HtbC3jtFazcy9p+8j/TkGLPnfzJ4SIn37yRcIVdumWCypqmn5ecfV/Sdu0em0Fx+dNCBTAKnw1cxMDL/auDTI" +
            "z9GQw7Y0N/pg/Vzp05Ti8nsnYtWC6G7rZ82aFCz/+ljj5V97V4w+HajC0jqCINgPPuZkMRljon2o7KK5tfNe0VVpxELPHEpHM19V" +
            "o5TK16+H5vWoX9PDCYL4U65+3TsCLBWPgMa/4MLpEfIfodGIFfOjCYJIuFVwN79KzY1PfvCqG+TnyGIyJBIiu6D6gavZ7ULp0aNy" +
            "NSsubzh27g5BEKsW9agaC2MIgjh9OTO3t6pBJTN9+qb9lvPuF/++7FSVwklaPXXq7tOn66SaFx+S5oSsLKncnKDe7lL5eFLJ80Dd" +
            "6/XRoJ0GdN600KPn7uQX12XlVgX5OUp/efNOcWVN8/xp85R+/GJ8jrTHds/ufdJZO2rqWrPzq2Vb7tWlhHsbCR/WfbbBkEAXJoMu" +
            "FIkvxmf7U146oNvrUTqNZmFmWNfQ3trWpY2dauQgKBKXlC+9joQEOHfPZ4/faDszBEH88NGKnr+UNi75AmFNfZurYx+WiVjz0rb7" +
            "V2cWw9bKdNakkCWzIgdkmQjVvtrsycG99lCXFjAajQgP6j59jZEh+/L+9dor/zpyoJzsLQiCuBCfPT7Wb1yMryzlM2v+3959xzVx" +
            "Pn4AfxKSsPeWvYeguAc4cIvWra221tbuYW2r3a2dtr9q9+63tVtr3RvFLcuNCrJkD5G9ITu/Pw5CCEm4SwJhfN4vXy2Ey92z73nu" +
            "nuduyjOrp9A/HIv5GojvPlQRwiHtIayoanR31fJlJvLMUlG/Qj0IIeVVHfWLSpMzSZlTxwdO0iEF9BXBsKAhSp8Mb38bY8KVnBB/" +
            "V112HuijqtWtaapXaHUTLqttzcKC3DSdGkLVVo3TiZldmws6gWEU014LuSKtD0qncKqrns8+POXZh6f0wbMPo3aSTuy0705Y69qd" +
            "oNnv0jo96YS5l8/1GADok+ZJbPSF+LsG+jpn55UfjLshL0YH424E+jrTmXpLrVmxMDe2t7VQ+pNz+zqbzNxuKjy1E2sr0643HDhG" +
            "bAc7i3uVDfL5AHRYmpsofUJdhJNIpT1xUL0kgvrLHlWEECtLU6WBOCHEzsaslwNDXaqPPZt2Mj4jp6CioYkvkUgV/yoQMHsNs7r3" +
            "VRmEdlGjzjTqMsLK0tTEhEun/Oix/Pdoi0E/oWKmhR2Mu5lTUPHG/+338XSYHhk8ephXaIArm03rhqp8Vnpzq0CbEJ5LO6UmhHyB" +
            "9i8L11C/5CsLs/La6tfc6PYU+HS/j4fDtPYU0Lymueci2HXarokJ19rStL6xtaC4WsedW1p0aXV5HEKI4tfzi5m1ZrmFNKpGQYV2" +
            "gWEU014LuSKmB6VTOOWNv7rqqVg4+9TZh1E7SSd2BuxO0Ox3aZ2edMLcy+d6DAD6qAUzh33288lTiZnrH5tuZsqrqWtOuJzz0hMz" +
            "6Hy3uUVACGlqFiiuIldSU9dMZyfqVkQZ87iEkKYWBp0AFptFM+R6OaheEkH9zoXqwslR9RSCHg2MSCzZ8MGea6mFAT5O7740P9DX" +
            "2drSlBDSyhfOWPkVaX+AT3+kddR4aoqQ5gLWo+W/jySUiTH3ly0P7Tl6/VDczfyiql+LEn79N8HaynT+9GGrl463MDPWfCD5KvCy" +
            "8nqmIdz4YVsIN73YKYQzV+laSpua2+pX1JLu65eJMfd/nz605+j1Qydv5hdXbduZsG0ngxTQewRV9n6ogtfcXsC03jmbxo2a5lZm" +
            "rRmV2pqrRrOqqkEnMIxi2msh1z256BdOddXz4WVthbNPnX0YtZN0YmfY7gSdfpfW6UknzIP2XI8BQCezJg/97s9zfL4o7kL6otkR" +
            "R8+kcrhGMyeF0vmuuZkxIcTBzuLgtme1DgC1E+qJH10JhCJCiNYny144qF4SQf3OeerCqXLyX48GZl9syrXUQi7HaMubS3V5iGFP" +
            "02Kaqd6jprmAGbz8904Z4HE5qxaNXbVobG5hZfzlnBPnbxeV1mzffynxas62rWs0j44ihnqYGHP5AlFWLrN5q/uPt4Xw0zf0X0qp" +
            "p3Y42HU8vI9+CiRczjlxgUEK6D2CKusFVfDM2wtYj6aeuSmz1oxKbc1Vw1zbqsEopgYJuXYH1VA4lYZFGqrnb5+tMeZx+tTZh2k7" +
            "2W3sDNudoNPv6tH0HBjn+t4xkN8EbG7Gmx4ZTAg5FHdTJiOHT96aERlM1fxuUVfp6htblW4PMULtpKGxtZUvVPqTWCKtqmkihPj7" +
            "OOk31no8qF4SQR1vdwcqnF3vvNc3tPZyYK6lFhFCPIbY9pEWwYjNIoSIRRLllGEy07GHoqahgPWF8t/LZcDPy/GR5RN2fPv4K0/P" +
            "IoQUFFfHXUjX/BUTYy71mNT4yzkaCrNMRh5cty1qyZb9x1N6oZRqXb/8vBzXLJ+w/ZvHNz5FNwX0XlYbmpTrBZ8voiqLj4dDL6Qe" +
            "dRSmrVk3VcPbqReS0SAh1+6g6gqnhpsiKqrn+fS+dvbRup1UFzvDho1Ov6tH07N/nesxAFAhJa0ocvGWlLQiHfezcNZwQkhWXvn2" +
            "/ZdK79VRC8zpmBYZxGaxRCKJytXlb289OGnp1nuqHpHedScyGblxu0TpT6mZpWKJlBAyLTJYv0nH9KAaWk+9JII6k8b5U72cWxml" +
            "Sn9SenBHLwRGJpURQrpe+ampazFI+beyNKVa2IYmvuLn6p6ZoyET9R41eQG7ma5cwMrK6yMXb9n0+aHeL/+6txj0E2rrT3FKb2Ng" +
            "scii2RF+Xo6EkHIahXD10vHurrZ1DS372jv3XSVfyy0srXa0s5gzdWinEMp6pJRGT9RUv97ZenDyso76tfWnuMd1SwFNWcA8gpld" +
            "wnwjvZj6IXKMXy+kHvUMFvqtGZXaMhm50aUSpbVXjenaVg1GMTVIyLU7KM3Gv5vqWdXQ184+jNpJOrEzYHeCZr+rR9Ozl0+IGAD0" +
            "XUMDh1AV4+ftF/y9Hemv0fFys180J4IQ8teeZKWWNCuvPP7SneiJQS6OVjR38s/+S1KFvchk5J+9Fwkhc6PD9P4IFKYHpVbVCIVi" +
            "+cbz1ny3/t3/9JUI6oT4u04Y5UsI+e/QFcXPRWLJvtiUHsoRdYaHuhNCikprCkurFT8/k5RpkHLr6+lArU5Lzew4P4lEkmNnUlVu" +
            "ryET9R41hQJ2Wdo5J/49dIUQsnTuSAOWf60xSqjcgsq75XWKn0ilMuqSM50YWZgZf/b2Mjsb85/+Pn/jdnHXDYpKazZ/d8zIiP3m" +
            "uhj58ru2EN5VDuFZfZRSLzd76omKf+1Vrl/ZeeXxl+9ET+hUv3IL6abAkid+jFqyZWfnaq4pC5hHcP/xFLHCpUSZjFCHmzjKT/4I" +
            "oB5NvRB/1wkjfQkh/x1Wbs32H0/RkNrb9ylXjb/3tVUNrZ8YxiimBgm51gdVXTi7NP4aqicVtj519mHaTnYbOwN2J2j2u3o0PfV+" +
            "Qlz8+I+Ri7f8e/AKGXAG+ACAELJg5nCqhlA/0PfC2mnTo4ITr+a+vfXAnfwKkUhSXdt05HTqhg92B/m5vP7sHJo7mRYZfON28abP" +
            "DhWUVIvEkuK7NR9+ffRiSn7kGH/qzp3eMTpokJ+ztZWpVCo7l5QlEIqPnk6ta2iZOiFQj4mgzlvrYrw97C+m5H/yXWxZeb1ILMkp" +
            "qHjlo72O9pY9lyMqLYsZ6e/tJJFIX9u872JKfnOLsLK6aceBy3/sSjZIoTUx5i6fN4oQ8tWvp29llPAFouK7NW9/dnDK+ECV22vI" +
            "xJ6IGlXAUtKK3v38cEFJtUgkKb1X983vZ/Yeu/7M6inDFZ4PaJDy3wtlQCSWbPxwb+LV3LqGFoFQnFtY+e4Xh6tqmqZOCIwaG0Dn" +
            "cO6utts+WxMaOGT9e/999eup9DtlzS3CllZhTkHFL//GP/HaX2wWa8tbSxXfGrF0bnsIP953iQphTdOOA5f/2J2sr3ZjemRw0tXc" +
            "dz7rqF9HT6du+HB3kJ/La53rl0gseeWjvUkKKfDel6pToLa+hRDi6WbXbQC0jqCdjflrm/fmFFSIxJK75XWffH/s6q1Cbw/7N56f" +
            "22up9+a6GG8P+0sp+Z9839GavbpZU2s2LTL4RnrxuwpV46Nvjl5KyY8c40/Np9IO05gaJORaHFRD4Xy9S+FUVz0ntRfOvnP2YdpO" +
            "0omdoboT9PtdPZqe+j0hUi2Yl7sdGXBYmfFbWYQQwiJd7puwOr/3gdpG4Vflbej46JtjsWfTaG783YcPjAjzvJiSv+GD3Sr/RGcn" +
            "Tc2CBWu/J4QovZ6aEFJd17zg0e+Vtn/5iRnUDF1KwuWcQydvpt8pa2zi29qYubnYxkSHzZoSyu3yrADqVdVb3loaOdpP6U8XLt05" +
            "fPJW+p2yxma+hblxsJ/LvGnh0yKD6STe1BWfizrPBafivnbjX0qLCF95etai2RFaHDQ1s/Snfy5k5ZZLJFIXJ6v508NXLRqnuFm3" +
            "iaB1HrW0Cv/Zd+l0YmZ5ZYMxj+Pj6TB/evjIcM/lT/9Pvs1X790/ZriXFjmiRHMgW/nCf/ZdOpecXVpeR2TEwd5ixFCPRbMjnnzt" +
            "H/nG27Y+HOzvwqhgU68xZxoYQohUJvvv0NUjp2+VltUZG3NCA1zXLJtgYsxVvP+r+LBRDZlIP2pdC5ujvdqFd1QBy8gpa2jim5vy" +
            "QgNcl8SM7Fr4dSz/WrQYGpLX091eQ5WnmVAeQ+ySr+fGX8rJK6qsqmlqbhVampsE+jrNmTp05uRQFmHWJF67VXgyIeNmeklVTZNI" +
            "JLayNPX1dIgc4z9vWrjiK28orXzhP/svne8cwoWzIp56vSOEv259uL6hdcOHytH/9oMHhCKJys8V62nClZxDJ29mUPXL2szNxXbu" +
            "tLBZkzvVr+YWYfL13ITLyikwe8rQmZNDFZ9Uk55d9uTrf1tamOz/5Zmuj1zsSrsI7vrxyau3CmPPpuUXVQmEYmdHq+mRwQ8uHqeU" +
            "gDR3HuznEn2/ckWgUumxV5Rb3Y1PdbS6La3C7fs7tWbzpoWPDPdc8Uyn1mz0sI7WLP7SncOnFKqGr0vM9PBpEztVDS0CQz+mPRry" +
            "bht/pgftWjhjpik3/lThVFc9FQtn3zn70G8n6cfOUN2Jbvtdiuikp3Zh1ssJkWrBnnjtb0sLkwO/0mrBepms/RZH5xspMsVfZcp/" +
            "6/h/bw8ABrCpyz8XiSVfvrui67stAGDwGFQPktPs7a0HziVnP7Fy0prlE5AaoOfrl+h9QA97a8uBc8nZT6ya9EifbMF0HACwkcHa" +
            "OXDixpqXflccl4vEEkKIkz2WlgMAkD93J59Lzo4c47962XikBgD0L3+0t2APD9AWjIM81lpRaW1zi5B6vtWtjBJCiJuLjZe7PVIG" +
            "YDBjsXATgMhk5G553YOLxz25ahIbl2qhB2oZQC+0YE89OGBbMAwAtCcUib/+7fRzD0+ta2z58e/zRkbsl5+YgVYJAIDFIoprcAEA" +
            "+lcL9uZAb8EwANDSnKlDBQLxiQvpy57+mcUiQwOHbHxq5rAQd6QMAOAmAECP1i8A0LUeYREwAEBPwBgAAL1/gB47xWARMAAAAAAA" +
            "0IMBAABAj8ClSgDUKQAMAAAAAAAAAAMAAIABChcsAVCbADAAAABArwUAUI8AMAAAAEDfBQBQgwAwAAAAQA8GAHUHADAAAAAAAAAA" +
            "LQ3GNwFfTMnf8MFu+a97fn7K1ckaRQEGQ8FISSt6/p2d/TeO/Tr8/ff1wDV1zQvWfi//dcubSyeO9tPXzi+l5G/4sKPe7f6pmzxl" +
            "ur2hCuq6TTv7eCANlciMdo7L/4NHfz89YQDQD4wf4ZO4/9WyivplT/2MEgCDqmCMCPPs13Hs4+F/aP1v+UVVSh9ueWtpZHt3mcUi" +
            "GTn3Hn/lL8UNTEy4p3a81JeT3c7GPGHfq4SQGau+5PNF+t35uBE+CfteLauoX/70zz2xvaEKaq8F8tqtwrPJWTfSi6trm1tbhVaW" +
            "ptaWpva25oG+ziH+rsH+Llr0ono0kenvvBd6/+WVDfuOp1y8nnevskEskbo4WgX6OM+ICh47wofLMVLaWCSS7Dpy9WR8RklZnRGb" +
            "5eluFxMdtnB2BBvDFJyeMACAgSHxau6rm/eamHBP//sSUgNQeGj65+u1hJBtOxN/+y+RyzU6t2tD121C/F2ozvSyp34aEeb51roY" +
            "lBnQzr3Khg+/PpKWdXfR7Ig3n4vxdLMzMeHW1rekZ9/ddzxlx4HL1Gb96/5D0tXcVz/upQYk9mzaZ/87OXV84BvPzfX2sG9uFZ5L" +
            "yvruj3NxF9LfWhcTMy1MceP6htYX3t1ZUFy97tFpc6YOFYkle49d/+znk2eSsj5/ZxmP23u9KZygAQMAAID+p//OBYK+I6eg4sX3" +
            "drXyhV+/d3/EUA/55452FlPGB04ZH/jz9gt/772IhFLnTGLm5m+PPbh43DOrp1CfmBhzl8aM5AtEP/x1vuv2b209mFNQ+cKj05bN" +
            "G0l98vjKqKZmwe6j17b+FIeRPPQ7WAQMAGCAMQCA1hqa+K9/sq+uoeXp1VMUe/+Knlw1OcjPBWmlLgE/+99JOxuLxx+IUvrTjKiQ" +
            "rtufv5idklZkaWGyJGaE4uerl45js1mxZ9Oycu8hVQEDAAAAAOgpf+5OulfZYGNltmTOCA2DzIUzh/fDwXFvHORQ3M36htYp4wO4" +
            "XOWJ/s6OVon7X1Wa/3P41C1CyNgIb6WFAfa2FqEBrjIZOXwqFcUS+pfemwJU39Aas+ZbxU8c7S0O/Pos9fOal/7IKaiQ/2nTi/M+" +
            "+Ooo9bPiRLfC0upVz2+Tb3bq3xdNTXiK+5TJyNnkrCOnbmXm3mtuFlhbmg4NGrJ4zoixEd56DJ78uFofTq6mrvn8xez4yznFd2sr" +
            "axp5XCOPIXaTxgasmD/KzJRHP3nph0Qkkhw/d/vYmdTS8vr6hhZrS1N/H6fI0X6TxgY4OVgqPgmHzxdFLt4i/+IfXzwS4ONEP8zV" +
            "dc0LHlV4cshbS0P8XX7flZR4NbeqpkkikdKZwkgnXl0P5GBr/sfu5JsZJS0tQmdHqxlRwY+smNh1RVe3kq7l7jp8LTuvvIUvdHG0" +
            "nh4Z9NCScUpFjnL+4p0jp25l5JQ1NvEtzE2C/V3mTQuLnhis8kLvhUt3Dp+8lZFT1tQssLI0dbCzCA1wjRrrPyrcUx5IfRWMVr7w" +
            "n32XTidm3ausNzPhBfk533/faC93e90LUld0Cg/T5GIafvo711wRer8t7vqkHXtb8z/2JN9qL8bTo4IfWa66GF+4pBzlmGg1UT5/" +
            "+9iZ1Lvl9fUNLVaWpgHeThO1inJW7r1uw0aV4YTLOcVl7WXY1W7S2IDl3ZXhpGu5u4901LtpkUEPLVZd79S1qN0eVJfUVlvR9l86" +
            "o1BQV8zvpqKdoypa3r3mZoEVVdFm06pofL7owIkbhJBJY/2NjDRdxVswa/iCWcO1LjBMM0XrHKcoPh1IXw2IOifjMwghIf6udDYW" +
            "S6RXbxUSQoJV3VEJ8nNJy7qbfC2XkJk6NgLdxktzG2tna87onGvwprI3T09nk7Le3nqQfq9Su36Fvk7cvTTWzozfymofdCvlOkvh" +
            "dxar08Bc/hcWwzvZB+NubvnxhDGPc+i35yzMjRX/VF3XvPjxH195atZ9M4dRn6hb6ZKZc++xV/7qOgAQiSTvfnH4/MXsiaP8nn90" +
            "6hAnm7ziqq9+OXUrs3T5vFEvPj5dcSfyleaKj5piFDxGh1Pn+bf/TbldPDbC+9mHp3oMsa2oatx/PGX30WvuLrY/fLzKzsaczk7o" +
            "h0QskT731o707LLnH4meMSnYwtykqLTmp38uXLye5+Zis+vHJzWnvHZhnr7ySz5f9Pqzc37fnVRe2SD/vNsBANMUpg60Yv6o/OLq" +
            "dY9Gu7va5hZWbv72WEFx9ewpQze9OI9OYsoLxvJ5o3IKKtatnebr4VBR3fjH7qRjZ9J8PB2+/eABW2szxUC+/9WRs0lZ0yYGPfZA" +
            "lJuLTVlF/R+7k0+cvx011v+DDQuMeRwNG1fXNZ9OyPjl3wSRSPLyEzOWxozUY8GorW9Zt2lnflHVvOnha5ZNcLK3zCuu+nrb6SBf" +
            "511HrpEuz1nTS5HWXHgYJZcW4ae5c5oVQTuaFwHLLX3ypxFhnm+/EKO0HoB60s7y+aMKiquff6StGH/8XVsxfmf9PKX0/OCrI2eT" +
            "s6InBj12f1uU/9yTfOL87agx/u93jvLzb+9Izy577pHoGVFtUf55e1uU//uBVpS7hi2/uOqT72JzCyu7hu35d/69cbt4bIT3M6vb" +
            "y/CJlD1Hr7m52P6wWbkMy58Js3zeqDsFFS88Os3Hw6GiuvHPPUnHzqT5eDh807neybdXWuHK6KBMU1tDRXth08784qp508IfXjbB" +
            "yd4yv7jq699OB/o67z5yrWsgRSLJe1+2VbTnHpk6xMkmv7jqy19PpWaWLp83av1j3VS05Ot5r3y0hxCy8alZi2ZHMCqc9AuMFpmi" +
            "XY7LE4fqTeixAVE7ghKIZq78SiqTff3+/UKReF9sSvqdMmoYFhLgumROxPiRvorb5xVVrV7/GyHkw40LpkUGK+1tx4HL3/95jhBy" +
            "Yvt6CzNj7RoNRvHqdhFwt+fcvtBU9qnTk7peJdN+hV5O3Eyu/MrkQyNVH3f5pWNLmaz3pwDNmhxiasITCMUnzt9W+tPRU6nGPM6M" +
            "ScFa7/yrbafPX8z283L85I3FXm72XK5RkK/z55uWO9pb7D567cipW/oNnu6Ho7g6W3/y+uIAHycTY66nm936x6YvmTOyuKz2m9/O" +
            "6D3icefT07LuTp0QeP+C0fa2FsY8ToCP0/+9sdjLzZ5RUmsR5p+3X/Bwtf3l09Wn/n3xyB/Pq5xnqZcMPZWQ+fFri/y8HI15nNAA" +
            "1zeem0sIibtwu6KqkVEcE67mfPbOsiBfZy7XyM3F5s3nY8YM98ovqvr421jFzb789dTZpKyIoR7vb1zg7WHP5Rp5utm9s37e+BE+" +
            "CZdztv50QilGZ5OyRoZ7yjd2cbR6cPG459dE90TB2PztsfyiqvEjfN58fq6biw2VgF+8s/zCpTs9VIO6xSi5mIaf/s71VRH0cxlG" +
            "1VWU0wmZm1/tKMavP6u6GH+57dTZ5KyIUI/3N3RE+e0X5o0b4ZNwRUWUp0wIvP++jih/8ro2UVYMW7Cfy+vPzVFXxVydrT9+TaEM" +
            "r52+eM7IkrLab34/o6nevb0ssL3evfFczOhhXtQwg37rxPSgNFNbnY+/PZZfXDVuhM8b7QU10Nf587eXx6spqF//1lbRPn69raIF" +
            "+jp//s5yRztaFS0nv0IeU8YVkHaB0S5TtEh8DbVAxwZEncKSaqlMRgjZ9m/CW58enDDS999vH4/b8eI76+cVllRv+HDPF/87pbh9" +
            "RVVbH9rK0rTr3mys2oZAlQqlpaVV+MybO2Y9+BV1r6Z34kX/nNsXmso+eHrSgH6/QvcTd6/p7QGAqQlv5qQQQsihkzeVBiWHT92a" +
            "OSmE5n1eFVW6tPpg3A1CyMqFYzgKd0XNTHkLZ0UQQn7blSSVyvQVPL0cjhI9IcjEmKv4ybwZ4dTtOaFIrN+I5xVVEkJ4na+RcDlG" +
            "UWP9GaW2FmG2sjD9YtPy0EBXUxOerbXZ+xvu03z5X+sUnhEVrHivLTTQlcsxkslIRg6zRVpL5oxQjCOLRR5YOJa6FZ6RU0Z9WFBS" +
            "TRWVhxaPY3e+Y/bQknGEkNizt7PyyuUbUzF6cNFYpedGx0wL6zrZQMeCkZFTlnwtjxDywMIxip+bmHAXq5o3rMcirQ6j5GIafkY7" +
            "11dF6LkxwHQ1xThTYa1hQUn14ZM3CSEPLukS5cXjCCHHz93OVooyVw9RVgpbkJ8Ll6scNnVleP70cELIBfVlePFs5Xq3sku9Y9o6" +
            "dXtQOqmtqaJdzyOEPLCAWUV7YEGXijY7ghDye3cVra6hpe0rDE+XjAqMdpmiReLT7/0zquMaNDTxqR9uZZZueGrm0piR1lamxjzO" +
            "2Ajvr95bYWLM3Rt7XbHj3tIqpH7gqbq9wOO1Nd3N7ZsRQm6kF9/KKGluEe46fK3X4kXznNsXmso+eHrq5uYn7X6FjifugTwAIIQs" +
            "mDWMEJJTUJme3dFwXLlZcLe8buEs7VcsnUnMom5tdJ0NRj0kobyyIZNGF5Bm8PR1uO8+WvncmqlKH7q52BBChCJxOY3rT4xCMsTZ" +
            "hhByOjFTaZD97MNT6N/L0y7M86aHaZ6uqq8MDfR17lTEWSwba1NCSENjK6MSFRY0RPm4Ie5t18Mu51A/nE1qC2TEUHeljcND3Kl2" +
            "6kxipuLGLBaJCFV+aoeZKe/c7g3y+T96KRjxl3KoNj082E05bF0+0WOR1oBRcjENP6Od66Ui6H0MoNgNCvTpUoytTAkh9QrFuCPK" +
            "oWqjfLo9ylThOZOUqXRZ+pnVU2jO/9EUNkvlsBFCvvtw5bMPK5fhIe1lWN3F9a71bri83l3J6b510uqgdFJb7S2Ly2oLaliQpoKq" +
            "oqKFehBCyqvoVjSmU3AZFRgtMkW7xKcfCUZ1XIPW9pfZWVuZxkR3Wuzr6mQ9Y1IIIeSP3UlMn9WrGJGIUI9hIe5mprwV943qtXjR" +
            "POf2haayD56eumn06PUrdD9x9yYDvAcgxN810Nc5O6/8YNyN0MC2JTgH424E+jrr8swyapGuhbmxva2F0p+c29epZObekx9Rx+Dp" +
            "63BSqSz2bNrJ+IycgoqGJr5EIlX8q0Ag0m/EY6aFHYy7mVNQ8cb/7ffxdJgeGTx6mFdogCujrrl2YabakV7IUEtzE+UrNFwOIUQi" +
            "lTIKgG2X6XomJlxrS9P6xtb84mrFQFpbmXa9c8UxYjvYWdyrbJDfr6c2trI0NTHh9lAid76qVNV2OGPlw9nZmPVcDeo2T2kml3bh" +
            "p7lzvVQEHS9nqtxS/omlRZdizOMQQhRLQm4hjSi3P71gbnR7lD/d7+PhME2HKNMJW1sZPpd2Sk0Z5qspw3bq611Be73rpuIwPyjN" +
            "GKmUX6y3iiZfUpmVp6miyafdN7cKGGUcowKjRaZol/g91IDc9+j3NXXNitu8v+E+ahqMfIJ7aIArm83qMgxzP3LqVmV1U0FxlY+n" +
            "A3WBhvqTUKjiCq5QKGm7jqMQKjNT3o8fr+qJeNGn7pzbF5rKPnh66qbRo9ev0P3EPcAHAISQBTOHffbzyVOJmesfm25myqupa064" +
            "nPPSEzN02Wdzi4AQ0tQsUFwXr0SpOdAleHo5nEgs2fDBnmuphQE+Tu++ND/Q19na0pQQ0soXzlj5FSG03hbEKCQmxtxftjy05+j1" +
            "Q3E384uqfi1K+PXfBGsr0/nThz28bDydBUxah5nH4/ROhrLY+nmMHEdVA0edOVraz7tUINUtOzPmcQkhTS20Nu6BgiFUdziOqmeb" +
            "6LEGac5T2smlTfhp7lz3iqABdWIQiSRSmYytfjTAF4ipUKnEpjGMaGruPsrNClH+36cP7Tl6/dDJm/nFVdt2Jmzb2Rbl1UuZRZlO" +
            "2ERiycYP28rwphc7leGZqzSVYSP19U4eF70flK3DexmoiR/0CyqVa03NgqglWlY0f++25+GUldczCiqjAsM0U5gmvhZJzqiOa2Bl" +
            "2daZk0/fVznauVfZQA0AnBysqE9U3kaWz8hy1PaROPqKF81zbl9oKvvg6ambizVsWo2e7ifugT8AmDV56Hd/nuPzRXEX0hfNjjh6" +
            "JpXDNZo5KZT+FeiuH5qbGRNCHOwsDm57theCp5fD7YtNuZZayOUYbXlzqdaP02IaEh6Xs2rR2FWLxuYWVsZfzjlx/nZRac32/ZcS" +
            "r+b89tmabruneglzT8RL71QWM4FQTAgxMzVWDKRAqHpin0AoIoTIm0jNG/dAweCpO1xP1yDNeUo7ubQJP82d614RNF0rar+c3NjI" +
            "t7YyVVe6mlsESo8aY4r6uuYom6uJcsLlnBMXOqK8batOUe5q//G2MvzpG8zKsIZ6Z95db0Prg+pUqk2ZFVQq1xzsOh4zzVTEUA8T" +
            "Yy5fIGL68immBYZRpjBKfO0GXIzq+OHfn1O3Hx93BzaLJZXJNM8al/f5PN3suBwjkVhyT+GJOnLUh86OVlr3hpm2Xb3ZDvdQU9nX" +
            "Tk96WT/Qa70jfTHMi8DMzXjTI4MJIYfibspk5PDJWzMig6kC0emqA5tFCBGLJEqfq5yXSV0UqW9spXPTVvfg6eVw11KLCCEeQ2x1" +
            "KStah8TPy/GR5RN2fPv4K0/PIoQUFFfHnU/vnTD3aLz0paFJuZjx+SKq7Pl6OigGsqGxtZUvVNpYLJFW1TQRQvzbH1+tYeOeSGRv" +
            "dwfqcF3vvNc3tBokwRkll3bhp7lz3SuCBj4ebc/HKChRO2Wl9F6tSCyRb6mq99F9J4lWlL1VR3nN8gnbv3l841PtUb6Qrt+81roM" +
            "a6h3Ph4OfaR16pzdvV3RTIy51Hqh+Ms5GnYik5EH122LWrJl//EUHQsMnUyhmfgslvavwda6jisnoAk32N+FEFJRrWJOtvxC8pD2" +
            "Z1ByjNijhnkRQrJyVazEpYZhEzo/OdQg8erpw+mxqTTU6YlRr9IgPbqBPwAghFALarPyyrfvv1R6r45ax62EeuSWWCKVr9lvq2+q" +
            "lsNPiwxis1gikUTlw17e3npw0tKtKofv2gVPL4eTSWWEEJmKBqiFfkoyCsnWn+Koh90qNseLZkf4eTkSQsrbH3amoYHWS5j1Hq+e" +
            "kHFH+bg30oupHyLH+CkGUiYjN26XKG2cmlkqlkgJIfLnRss3vpmuvHFZeX3k4i2bPj+kx0SeNM6f6gTcyihVjpqqp6noK8E1FB5G" +
            "yaVd+GnunGZF0E6wvwt1EyDpWq66bZKu5rHZrBFhnrpcKI2e2B7lLiUqrT3K0xWi/LiGKOu7KrWVYRnjMtx1JV/Xeqf3g+qCehwK" +
            "/YJK5Zq6ivbO1oOTl3Vf0VYvHe/ualvX0LKvvXPfVfK13MLSakc7izlTh2pRYJhmCp3Ep9P111cDotnc6DAqXl0fzHIzo4QQ4jHE" +
            "ztPNTv7hfTOGEUIu38gXiSVKo4X0O2WEkPkzwnU82dGPF0u3Wa59oak01OmJUa9Sy0aP9Gr70y8HAEMDh1AF6OftF/y9HVUu3fD1" +
            "dKAWiKRmdhQRkUhy7IyKd257udkvmhNBCPlrT7JSG5SVVx5/6U70xCAXRyt9BU8vhxse6k4IKSqtKSztdKXwTBKD9f5MQ5JbUHm3" +
            "vE5xM6lURg1/5evcqfUuQqFY2r7HeWu+W//uf/oKc0/ES+/2H08RK1xskMnIzkNXCCETR/nJ3x8pD+Q/+y9JFUIpk5F/9l6kTjNB" +
            "7amqsPFlaeco/XvoCiFk6dyReiwYIf6uE0b5EkL+O3RF8XORWLIvNqXnElxD4WGUXFqHn87OaVYEQkha1t1Fj/+w7Kmfs2mfIXhc" +
            "zor5owgh+2JTSspqu25QXde8ff+lGVEhTvbdXyjScMXUy82eenDk9n3KUf57X1uUFeOSW6g2ykGdn3Ghu7YyfFe5DJ/trgzTqXd6" +
            "P6guQvxdqau//x1WLqj7j6doyLW/9ipXtOy88vjLd6IndF/RLMyMP3t7mZ2N+U9/n79xu7jrBkWlNZu/O2ZkxH5zXYx8rSfTAsMo" +
            "U7pNfJrdVn01IJotmDXc28O+lS/cc/S64ufllQ0nL2QQQp59eIri51MnBEYM9Who4u8/fkPx83/2XZJKZXOmDu1aOBc//mPk4i3/" +
            "HrxC/2RHM14akojRuVW/TSWjKBvq9MSoV6llo9fzvaN+PwAghCyYOZwqSdQPXZkYc5fPG0UI+erX07cySvgCUfHdmrc/OzhlfKDK" +
            "7V9YO216VHDi1dy3tx64k18hEkmqa5uOnE7d8MHuID+X15+do9/g6X64ZTEj/b2dJBLpa5v3XUzJb24RVlY37Thw+Y9dyYyCyigk" +
            "IrFk44d7E6/m1jW0CITi3MLKd784XFXTNHVC4KSxAdQ2QX7O1lamUqnsXFKWQCg+ejq1rqFl6oRAPYZZ7/HSO3tb81c3780pqBCJ" +
            "JXfL6z7+7tiVm4XeHvZvrpurFMhpkcE3bhdv+uxQQUm1SCwpvlvz4ddHL6bkR47xp26VKm2cklb07ueHC0qqRSJJ6b26b34/s/fY" +
            "9WdWTxne/mw+fSXyW+tivD3sL6bkf/JdbFl5vUgsySmoeOWjvY5q+p16SXANhYdpcmkRfvo7p1MRCCGxZ9Mqq5vKKuqPd3k5oAZr" +
            "lk2YOSmkpVX41Ovbdx66Uny3RigSi0SSu+V1B07cePyVv9xcbTc8OZP+DtV1ntqinF78rkKUP/rm6KWU/Mgx/tQMH8Uov/LR3iSF" +
            "KL/3ZVuUoxSirBdL57aX4Y/3XaLKcE3TjgOX/9jdTRm2szF/TaHeffL9sau3Cr097N94fm7PHVRHb66L8fawv5SS/8n3HQX11c0a" +
            "K1pkcNLV3Hc+66hoR0+nbvhwd5Cfy2v0Kpq7q+22z9aEBg5Z/95/X/16Kv1OWXOLsKVVmFNQ8cu/8U+89hebxdry1tIxw721LjCM" +
            "MkVfia/HBkQDjhH7s7eXuTpb//TPhR0HLtc1tAhF4is3C9e/t0soEr/4+PTJ45RrxOZXF/p6Onz/x9m9sdebWgR1DS3bdibuOnJ1" +
            "xFAPlcetrW8hhHi529E82dGPl+Yk0vvhaDaVTKNskNMT014lI73ZO9ILVmb8VhYhhLC6nmNYnd8QQW2jdDZi6XAvqqlZsGDt94SQ" +
            "Q789p24xnFQm++/Q1SOnb5WW1Rkbc0IDXNcsm2BizFW8J/X312vlc7IJIQmXcw6dvJl+p6yxiW9rY+bmYhsTHTZrSqj8RUsXU/I3" +
            "fLBb6UDfffiA0u14OsGjczjNWvnCf/ZdOpecXVpeR2TEwd5ixFCPRbMjnnztH/k227Y+TE1Y1IxOSJpbhMnXc+Mv5eQVVVbVNDW3" +
            "Ci3NTQJ9neZMHTpzcqjiozBSM0t/+udCVm65RCJ1cbKaPz181aJx1N/ph3nqis9FnSfbOdozXvpGJ15dD0Rl6NqNfymtk3vl6VmL" +
            "ZkeoPJBSwdj905NXbxUeO5OWX1QlEIqdHa2mRwY/tGSc4ttA5C5cunP45K30O2WNzXwLc+NgP5d508KnRQarrB/Uxhk5ZQ1NfHNT" +
            "XmiA65KYkZGj/XqiYLS0Cv/Zd+l0YmZ5ZYMxj+Pj6TB/evjIcM/lT/9Pvs1X790/ZriXvoq05sLDNLm0CD+dndOvCLcyS9/ZepBj" +
            "xP7k9cWBDC+TX08tij2Xln6nrKq6qYUv5PE4dtbmQX7O0yYGTZ0Q1PX5g/SL8canOhXj+Et3Dp9SiLKvS8z08GkTVUQ54bJylGdP" +
            "UY6yStH3K4ft2w8eGBHm+dgrasPWyhf+s//S+c5leOGsiKde7yjDv259uL6hdcOHHfVu149PXr1VGHu2U717cHFHvbuUkq+4vWJg" +
            "6B802M9Fixhprmjb93cqqPOmhY8M91zxTKeCOnqYQkW7knPo5M0MqqJZm7m52M6dFjZrMoOKRrl2q/BkQsbN9JKqmiaRSGxlaerr" +
            "6RA5xn/etHCVjRWdAqOUyN1mSker1SXxu7ZadY2tmk/BemxANOPzRTsPXz2XnFVSVieWSBztLEeGe66YP4q6/9+VUCT+7/DVU/GZ" +
            "Jfdq2SyWt7v93OiwRbMjutbl9OyyJ17729LC5MCvz3R90qU69OOlLokYnXP121RqEWWDnJ7o9yq16FfosUdHh6z9bkjnuyIyxV9l" +
            "yn/r+L8hBwAAAMC80UcaQD8wmHsHb205cC45+4lVkx5ZPgFRhh47F+g0AOAgBQEA+l2/CsMAQNe/b/pjd/K55OzIMf4PLxuPKEOf" +
            "hQEAAACGAQDo+uuBTEbultc9uHjcUw9OYg+O5BiEUR4gtRVTgAAA+vXZFwC9f4DB1/hjChAAwODudWEYAOj6AwB9GAAAAGAYAICu" +
            "PwAGAAAAgGEAALr+ABgAAAAAhgGAAgYAGAAAAACGAYCuPwBgAAAAAH2jx4aRAKDfDwAYAAAADLo+HIYBgK4/AGAAAACAYQAAuv4A" +
            "GAAAAMAg6NthJADo9wNgAAAAAIOut4dhAKDrD4ABAAwWF1PyN3ywW/7rnp+fcnWyRrJokJVX/sqHewJ8nbe+tZTNxtmSEEJS0oqe" +
            "f2enulLUQylWXde84NHv5b9ueWtp5Gg/5IXuPT9dRgIpaUXrNnWUhN0/oT3Rg0sp+Rs+3N2jqdqP+v04ZwFgAAB6MH6ET+L+V8sq" +
            "6pc99TNSg44ziZnVdc3V1/OKy2q83OwNHp4nXvs7PbuM+pnNYn32zrJxI3y6bvbRN8diz6YpfhIa6PrLp6v1EoYRYZ4aSlEPpZi9" +
            "jXni/lcJIdNXfsnni1Ay+8JIYESYZ8K+V8sq6pc/jfZEb8aN8OmhVO2P1/txzgLQI/agjXni1dzIxVumr/wShQBoip4QZGdjPma4" +
            "l7uLbV8oS798ujpx/6sfvbKQECKVyd7/6khFdWPXzd5+ISZx/6t/f72WEPLRKwsT97+qr96/1ikGfbxBY7Ha/sHAG+MhZwGA4A4A" +
            "AH3B/i6Hf3+uzwavvqF102eHvv9opZERGykG+uovUrBOYGDkIwAAhY0kABgAFs2OIISkZpb++Pd5pAb0RA8SF4+RZQCAAQAA9CFL" +
            "Y0bOmhxKCPn34JX4y3eQINALPUtA7gBAP9V7U4DqG1pj1nyr+ImjvcWBX5+lfl7z0h85BRXyP53690VTEx4hRCYjZ5Ozjpy6lZl7" +
            "r7lZYG1pOjRoyOI5I8ZGeMs37vpIEAdb8z92J9/MKGlpETo7Ws2ICn5kxUQux4jaQPFJAny+KHLxFvl3//jikQAfJ0JITV3z+YvZ" +
            "8Zdziu/WVtY08rhGHkPsJo0NWDF/lJkpj36sW/nCf/ZdOp2Yda+y3pjH8fNynD992IihHssUVnR99d79Tc38t7cepH41MeGe/vcl" +
            "6ufC0upVz2/rmixydNJHF+cv3jly6lZGTlljE9/C3CTY32XetLDoicHdnl26ZkqIv8vvu5ISr+ZW1TRJJFLFaNKPhUgkOX7u9rEz" +
            "qaXl9fUNLdaWpv4+TpGj/SaNDXBysDyblKVdMhJCLly6c/jkrYycsqZmgZWlqYOdRWiAa9RY/1HhnlyOkbrHzvRmWerWa8/Ozi2s" +
            "zC2s/OibY398/oirM63nYzANnmKRNjPhBfk533/faC93+24LgNKDevRbdLNy72mo8trFtNsY2dmYbduZmJpZKpHIPN3slsyJmD9j" +
            "GFVrdh68nFNYKZXJAn2c194fOWa4ly6VS3Ox11wI7WzNadZE3UvCivkqSoJSLVOKckw0rfbkbHLWOwpV+9SOjqr94LqOqn1yR1vV" +
            "rqlrXrBWIdZvLrW3Nf9jT/Kt9hIyPSr4keWqS0jC5ZzisvYUcLWbNDZgOZOqKhJJjp+/fexM6t3y+vqGFitL0wBvp4ntmaWvBFEb" +
            "YCZFWumhOrt/evJ6WvGxM6m5hZUCodjF0Xp6ZNBDS8bJW0s6rfrb62J681yWdC131+Fr2XnlLXxh1wDrpeIDDNiLBZnxW1mEEMIi" +
            "XaYJshR+Z7HatlH4VXkbOg7G3dzy4wljHufQb89ZmBsrnV8XP/7jK0/Num/mMHlL+u4Xh89fzJ44yu/5R6cOcbLJK6766pdTtzJL" +
            "l88b9eLj05V2Tj0SZMX8UfnF1esejXZ3tc0trNz87bGC4urZU4ZuenGe4saJV3Nf3bxXsYVS9Pzb/6bcLh4b4f3sw1M9hthWVDXu" +
            "P56y++g1dxfbHz5eZWdjTieytfUt6zbtzC+qmjc9fM2yCU72lgUl1d/9cZbNZl2+UUC6PMVMXZAyc+499spfXRtNpumjkvyJCkqB" +
            "EYkk73915GxS1rSJQY89EOXmYlNWUf/H7uQT529HjfX/YMMCYx6t0SOVKa8/O+f33UnllQ3yz+XRpB8LsUT63Fs70rPLnn8kesak" +
            "YAtzk6LSmp/+uXDxep6bi82uH5/UOhmVYlpd13w6IeOXfxNEIsnLT8xYGjNSKTpK3dleKEua+kZJWW9vPfj312t9PR2Ky2of2/hn" +
            "c4swyNf55/97iMvt6N/kFVWtXv/bR68sjJ4YpHXwuhbpvOKqr7edDvJ13nXkGlH1YD6VKaaXoquyyucXVX3yfWxOQWXXKq+vjJAf" +
            "tLS8/vk1U53sLW9klHz41dG6hpbHV0aZmfDyS6rWrog0M+XFX77z6Y8nJBLp9x+tHBbirl3l0rHY06+J+i0JSg+sFIkkH3x15Gxy" +
            "VvTEoMfub4vyn3uST5y/HTXG/3167UnS1dxXP96rOABoq9q59x5/5S/FAYDcjFVf8vmi5fNHFRRXP/9I20nh4+/aTgrvrO9cQt75" +
            "98bt4rER3s+sbk+BEyl7jl5zc7H9YTOtEiKWSJ9/e0d6dtlzj0TPiGrLrJ+3t2XWfz88qV2CyJ8CpJiqLJZ+irT8FDBmuDch5Lk1" +
            "U73d7SuqG//YnXTsTJqPp8O3Hzxga23GqCz16LlMHuDl80blFFSsWzvN18NBQ4B7ugUGMBRZ+9qszmu0ZIq/ypT/1vH/3p4CNGty" +
            "iKkJTyAUnzh/W+lPR0+lGvM4MyYFd1wa33b6/MVsPy/HT95Y7OVmz+UaBfk6f75puaO9xe6j146cuqXyEKcSMj9+bZGfl6MxjxMa" +
            "4PrGc3MJIXEXbldUNTIKqquz9SevLw7wcTIx5nq62a1/bPqSOSOLy2q/+e0MzT1s/vZYflHV+BE+bz4/183Fhss1CvBx+uztZfcU" +
            "WkxdaJc+NH3566mzSVkRQz3e37jA28OeyzXydLN7Z/288SN8Ei7nbP3pBKO9/bz9goer7S+frj7174tH/nh+RlSIFrGIO5+elnV3" +
            "6oTA+xeMtre1MOZxAnyc/u+NxTo+X/KrbafPJmWNDPeUx9TF0erBxeOeXxOtr2Kve1miycPV9u0X5hFCsvLKv6a9c/rB61qkg3yd" +
            "v3hn+YVLdwxYdBWrfLC/y+vPzVFX5fWYEWeTsz7cuMDTzc7EhDt+hM9jD0QSQv7eezH+8p3Xnpnj5GBpYW48NzpswYzhUqnsn/2X" +
            "ta5c+i32GmqifkuC0gT0L7edOpucFRHq8f6Gjii//cK8cSN8Eq4wbk+YOp2QufnVjpPC68/O1VBCPn5NIQXWTl88Z2RJWe03v9Mq" +
            "IVRmTZkQeP99HZn1yesqMku7BOk6rV+PRbqyunHr20sDfJy4XCM3F5s3n48ZM9wrv6jq429jtShLvdAgJFzN+eydZUG+zt0GuNda" +
            "YIB+pLcHAKYmvJmTQgghh07eVBqUHD51a+akEPlVgcLS6oNxNwghKxeO4Sg81cTMlLdwVgQh5LddSVKpiidTzIgKVryvFxroyuUY" +
            "yWQkI+ceo6BGTwgyMeYqfjJvRjgh5PzFO0KRuNuvZ+SUJV/LI4Q8sHCM4udcrtHSuSN1T0mt04eOgpJqKoMeWjyO3flG0ENLxhFC" +
            "Ys/ezsorp79DKwvTLzYtDw10NTXh2Vqbvb/hPurKEKNY5BVVEkJ4na8UcjlGUWP9tU7GgpK2ADy4aCy78+2smGlhSjMEtKZjWWJk" +
            "8riABxePI4TsP55yMj5Dj8FTV6RNTLiL54wwYNFVqvJBfi5cruoqr8eMmB4ZoniNlrrALxCKZ00JVSxHw0LdCCHp2Xe1rlz6Lfbq" +
            "amKPloTC0urDVJSXjDNid47y4nGEkOPnbmczaU+Ymq7mpJCZ230JmT89nBBygV4JacssbjeZVVDSliAPLulSBhQShM4qXj0W6SUx" +
            "IxRbPBaLPLBwLCEk6VpuRk4Z07LUCw3CkjkjFOOuIcC92QIDYACg1oJZwwghOQWV8ncYEUKu3Cy4W163cNZw+SdnErOoWxVdpwBG" +
            "DPUghJRXNmSq6tMH+jp3iiGLZWNtSghpaGylH8jvPlr53JqpSh+6udgQQoQicTmNmwnxl3KoJik82E3pT6EBrrono9bpQ+vqZlLb" +
            "ziOGuiv9KTzEnWqjzyRm0t/hvOlhKp9NySgWQ5xtCCGnEzOVrjc/+/AU+UQI7WLKYpGIUA+lP5mZ8s7t3qA4/0c7upclpp5+aPLI" +
            "cE9CyKc/nCgsrdZX8DQU6a6f9GbRVVHlrVRUef1mhL+3k+Kv1pamaj43I4TUK4SEaeXSb7FXVxN7tCQoRVmxXzsstC3Kp5m0J0wF" +
            "+qguIfVKJeTDlc8+rJwCQ9pTgM49ZCq5ziRlxnfOrGdWT1Gc/9ORIKHuiv1XxQQ5k5TZy21L1xNTRPu8tYTLOYzKUu+cy8KChtAJ" +
            "cO+3wAD9ggHeAxDi7xro65ydV34w7kZoYFuLczDuRqCvc5Cfi3wzak2whbmxva2F0h6c25dSZebek+9BztLcROkT6nqMRCqlH0ip" +
            "VBZ7Nu1kfEZOQUVDE18i6fRdgaD7l48WlFQRQqwsTZUuPBBCrK1MdU9GrdOH/s6trUy7LpblGLEd7CzuVTbk5FfQ3yHVidExFjHT" +
            "wg7G3cwpqHjj//b7eDpMjwwePcwrNMBVl5MQFQArS1MTE24PFXjdyxLjYT2b9cGGBY9u+KOyuuntLQd/2bK6ayHUIngairSdjZkB" +
            "iy7NKq/fjLDsvISJbcRS+TnHiEUdWuvKpd9ir64m9mhJoBPl3IIKxevc+n3tgKVFlxLC4xBClOIolcpiz6WdUpMCfBolZG50e2Z9" +
            "ut/Hw2GamszKLWxLkK6LUBk1sPot0lYWyicmExOutaVpfWNrfnE1o7LUO+cy2y7T91UGuPdbYAAMANRaMHPYZz+fPJWYuf6x6Wam" +
            "vJq65oTLOS89MUNxm+YWASGkqVmg+FALJTV1zV0/ZLF1ff6ZSCzZ8MGea6mFAT5O7740P9DXmbq818oXzlj5Fc2TU3OLkBCicmUb" +
            "m62HJ7RpnT70d65uWZ4xj0sIaWoR0N8hT82uGMXCxJj7y5aH9hy9fijuZn5R1a9FCb/+m2BtZTp/+rCHl423MDPWe0x1p5eypAVb" +
            "a7MPNy58/u1/84qqPvs5jloYoGPwNBRpDpO5UnovunSqvN4zQt1Bu30uAtPKpd9ir64m9mhJ0KI9UZ2K2jacbBatErLxw7YU2PRi" +
            "pxSYuYpuCTEx5v7v04f2HL1+6OTN/OKqbTsTtu1UkVl6aWD1XqRVnpioQLa0CuiXpV47l3FUjYGVAmyoFhgAAwDVZk0e+t2f5/h8" +
            "UdyF9EWzI46eSeVwjWZOClXcxtzMmBDiYGdxcNuzvRy8fbEp11ILuRyjLW8u7frgNprMzXiEEIFQxfxCsVjCaFcqpz/2aPpQO1cZ" +
            "eEKIQCgihGjX4dYxFjwuZ9WisasWjc0trIy/nHPi/O2i0prt+y8lXs357bM1mvvxGpJRXUz7SFnSTniw27pHp33566nYs7cjQj1C" +
            "A4foGDwNRZrRlH2DVG0DZoTulUuXYt8T6cO0JOi9PVHqz8vaDyqfLq9Fr27/8bYU+PQNWiVE3ZjCmMd5cPHYBxdryiy9JIjei7RY" +
            "IlUVGDEhxMzUWC+FX7/nMpV7Uwpw36n4AH2NYV4EZm7Gmx4ZTAg5FHdTJiOHT96aERlMnVTkqKm09Y2tEom0l4N3LbWIEOIxxFaX" +
            "9sLb3YEQ0tDY2vXGcU1di8qvUMvjxCLl4UG9qtULPZo+1M4bGltb+cKuJ4mqmiZCiL+Pk74OpEUs/LwcH1k+Yce3j7/y9CxCSEFx" +
            "ddz5dK2TUWVM+05Z0tqyeSOpNfef/++U4ns2tAuehiJd39DaC5nefzNCX5VLQ7HvzfRhWhL01Z7Qr9rKa2dZnRYeKDzGuuOfPAWc" +
            "HS273ZjO4681ZJZeEkTvRbq2y1V2Pl9Epa2vpwOjXfXOuayhqbXbAPedig+AAUAbar1vVl759v2XSu/VUYv9FU2LDGKzWCKRROXT" +
            "e97eenDS0q26PE9TQwtOXU/qem1BXcddpUnj/KkLUbcySpX+lJpZqvIrVpam1AmgoYmv+LnK5+30aPpQO5fJyI3bJV0DT10omhYZ" +
            "rHsxYBSLrT/FUc+QVszERbMj/LwcCSHlVQ1aJ6NMRm6mK8e0rLw+cvGWTZ8fMnhZ0sXrz87x8XQQisSf/3xSx+BpKNIqHxKil0zX" +
            "F4NnhNaVi2ax1/HNrz1aEvTVnjCq2gYpITQzSy8JovcinZZ1V+mTG+nF1A+RY/wY7ap3zmUZd+51G+C+U/EBMABoMzRwCNUm/rz9" +
            "gr+3Y9f1PV5u9ovmRBBC/tqTrHQ/NyuvPP7SneiJQS6OVloHgFo4KBSKpe17n7fmu/Xv/kcIGR7qTggpKq1ReoIKnccyyIX4u04Y" +
            "5UsI+e/QlU6XKASiAyduqPyKr6cDtahOcYQgEkmOnUntunGPpo985//svyRV2LtMRv7Ze5EQMjc6LKjzo1d0PBDNWOQWVN4tr1Pc" +
            "TCqVUZd85I+C0S4Z/9l/Wdo5BP8eukIIofPMVj2WpbSsu4se/2HZUz/r66mIJibcj19dZGbKUzmlmFHw1BVpkViyLzal5zJdL/RS" +
            "qfVCi8pFp9hrKIR6Tx+mJUFf7Qmjqm2oEkIns/SSIHov0gdO3FCclSSTkZ2HrhBCJo7yC/Fn9jCJ3jmX7T+eojhtSWWADd4CA2AA" +
            "oMKCmcOpxpH6oasX1k6bHhWceDX37a0H7uRXiESS6tqmI6dTN3ywO8jP5fVn5+hy9CA/Z2srU6lUdi4pSyAUHz2dWtfQMnVCICFk" +
            "WcxIf28niUT62uZ9F1Pym1uEldVNOw5c/mNXMqNDvLUuxtvD/mJK/iffxZaV14vEkuy88o0f7pmk5gHeJsbc5fNGEUK++vX0rYwS" +
            "vkBUfLfm7c8OThkf2Pvp88LaadMig2/cLt702aGCkmqRWFJ8t+bDr49eTMmPHONP3dTWC0axEIklGz/cm3g1t66hRSAU5xZWvvvF" +
            "4aqapqkTAieNDdA6GadFBqekFb37+eGCkmqRSFJ6r+6b38/sPXb9mdVThoe692ZZij2bVlndVFZRf7zLm/K05ulm99a6GJV/Yhq8" +
            "rkU6p6DilY/2Otpb9lym64W+KrW+yjyjykWn2GsohD2RPkxLgl7aE6ZV2yAlhE5m6SVB9F6kJ47y2/jRnuy8cpFYcre87uPvjl25" +
            "WejtYf/murmMrzv0yrnM3tb81c17cwoqNAS4L7TAAH0TKzN+K4sQ6vEKSjeRWZ1fUKL4CAaFaZHa33huahYsWPs9IeTQb89ZmKtd" +
            "Y5RwOefQyZvpd8oam/i2NmZuLrYx0WGzpoQqvrJk6orPRZ2nG3734QMjwjzXbvwrq/OrXl55etai2RHUz6mZpT/9cyErt1wikbo4" +
            "Wc2fHr5q0TgqQq184T/7Lp1Lzi4tryMy4mBvMWKox6LZEU++9o98V9u2Phzs76I5ji2twn/2XTqdmFle2WBiwg3ydV5x32hfTwfq" +
            "TeZ7fu54r3vbtSKZ7L9DV4+cvlVaVmdszAkNcF2zbIKJMVfxtvLfX69VnJFJJ31UupiSv+GD3UofUukm//XCpTuHT95Kv1PW2My3" +
            "MDcO9nOZNy18WmQwnWzvmimO9hYHfn1W61xubhEmX8+Nv5STV1RZVdPU3Cq0NDcJ9HWaM3XozMmhig/60CIZqZhm5JQ1NPHNTXmh" +
            "Aa5LYkZGjm67j1xd17zg0e+VwvzyEzPkbwnQV1m6lVn6ztaDHCP2J68vDuzuEuATr/2t+DIN6sLh2y+o7ut//+e5HQcuf/TKwuiJ" +
            "QYqfMy3qikXamMfx8XSYPz18ZLjn8qf/J9/+q/fu9/Vy0JxiuhRd7aq87pVa5UGD/V2ox4koOvT7c5VVjUqzQQghF/ZslD8Rkmbl" +
            "ol/s1RVCmjWxh0rCmOFeemlPmFZtg5QQ+plFM0E0t9J6OU+VVdTLz0e5BZW7jlzLzi/n80XOjlbTI4MfWjJO8Vml9Fv1njiXKaXG" +
            "7p+evHqr8NiZtPyiKoFQrDLAPdoCAxiWrP2WWedbZzLFX2XKf+v4vyEHAIOWYoOrNAAAAADA+QgAenQAwEYKAgAAAAAMHhgAAAAA" +
            "AABgAAAAAAAAAAMR1gD0qpS0ouff2an0odI6OQAAgJ7WdYVx4v5XkSwA/QUWAQMAAAAAYACARcAAAAAAANAFBgAAAAAAABgAAAAA" +
            "AAAABgAAAAAAAIABAAAAAAAAYAAAAAAAAAAYAAAAAAAAAAYAAAAAAADQ4zi9ebDIxVuQ4gAAoA5eRgsA0AtwBwAAAAAAYBDh9P4h" +
            "HX2mId0BAEBRZf4ZJAIAQO/AHQAAAAAAAAwAAAAAAAAAAwAAAAAAAOjXOEgCAAAAYMp3/Et632fexS8ZHUvd9uq+q7g9nX2q+y6d" +
            "/TPdhml8ddknnXToiXyEvgN3AAAAAAAAMAAAAAAAAAAMAAAAAAAAoF/DGgAAAADQiS5zvunMQdfX3PqejjvTuft04qiv+f109tPT" +
            "+Qh9B+4AAAAAAABgAAAAAAAAABgAAAAAAABAv4Y1AAAAAKA3uszpV7cfOvPjdZlbr/hddfvpifCoO64u8/j7Wj5C34Q7AAAAAAAA" +
            "GAAAAAAAAMBAZIApQCykOgAAAADA4BkAAAAAANCnr/n9TOes05nTT2euvLowMH2/AZ3PmYYBBidMAQIAAAAAwAAAAAAAAAAwAAAA" +
            "AAAAgH4NawAAAACgT9Pl+fp05tkzPRadOfd0MA2nLu8fAFCEOwAAAAAAAIMIHgMKAAAAADCI4A4AAAAAAMAgYog1ALgFAAAAMED1" +
            "9DPmmc7pZ7pPps/gV4fO+gE6c/rpfLcnnvGPdwUMbLgDAAAAAACAAQAAAAAAAAxEWAQMAAAAAIABAAAAAAA9vfnseV2ei98T89r1" +
            "9Zx+pvP79fW5ofIRDAtTgAAAAAAAMAAAAAAAAICBCGsAAAAAAAAwAICeV5Ibj0QAgN7k7jcJiQD60pvPiddlXrsuz+zv6XToiTn3" +
            "dNYbGCofoe/AFCAAAAAAgEEEbwIGABg00PwCAADWAAAAoP8PAAAYAAAAAABoQmdePlOK+9HlWfXqtmH6nH46z+zXJa2Yhp/ps/z7" +
            "8voHMCysAQAAAAAAwAAAAAAAAAAGIqwBAAAYLND8AgAAwRoAAAAA0ALT5/Hra266vp5zT2c/TMOpy1oIpnFRd1ym8WKaX3TWSGBt" +
            "QN+HKUAAAAAAAIOIIaYA4SY0AIAhoPkFAACCOwAAAAAAAIMK1gAAAACA3ugyd1+X+fp09kMnnLrEUV/pQ0dPzN2nk+ZM134ABgBt" +
            "cAsaAMAg0PwCAADBHYB+oaW5gelXzMytsGfsGXvW156Xr32Z6Z53//aFYcMMAADQpwYAMqQ7AACaXwAAGMgDAJnCSQf3oAEADALN" +
            "L/QQOnP0mb4rgM7ndPavy/Pye2KuvL7Cr6/3JNAJD9N8BAwAOnX9cQoCAMAIAAAABuYAQCbDCQgAAP1/AAAYBAMAGaaYAgAAAAAM" +
            "hgEAuv4AAACDnC7z+3V5VwAdTOfE62udQE+nFdNtdNm+p/cD/WYAwLTfj3vQAAAGgeYXAAB0HQDgkj8AAAAAwKAYAOjS9WfhGhQA" +
            "gCGg+QUAAG0GAFTXH2cRAAAAoDCdB8/0mfe6hEGXefBM3wOgyza6pDnT9xuoC5u+4gsDagCACT8AAAAAAINiAKDfrj9uHgAAGASa" +
            "XwAA6H4AgKv+AAAAAACDZQDQQ71/rB8AADAINL+gR0zn3PfEewDozFmns66AzjoEpsdiun99pSEd+kpnPPu//2Kr7voTgkv/AAAA" +
            "AAADj/IdgLar/j15lQhXoAAADALNLwAAdBoAYLo/AAAAAMBgGQD0Zu8fl6AAAAwCzS/0EDpz1nV5Hr+6beiER1/z15muB6BzLKb7" +
            "YZr+dMKjS5j19Q4HMMAAwAAX/nEKYsjM3Ap7xp6xZwPuefdvX/S7MKP5BQAAtQOA3j8kTkAAAAaB5hcAAAwzAMAThgAADATNLwAA" +
            "4A4AAMCggeYX9IjpvH9d5rvrMueeTvh7+jn3TJ/3Tycu+lpTocs7CvS1hgF6HxtJAAAAAAAweBjiDgCuQQEAGAKaXwAAILgDAAAA" +
            "AAAwqGANAADAYIHmF/RIl7np6rans8+eWEugy/x+pu8uMNQcen0dqy/EBXSHOwAAAAAAAIMI1gD0Ay3NDUy/QvPtQv1xz8vXvsx0" +
            "zzTf4oR0xp4H0p7R/AIAQF8aACDVAQAMAc0vAAAQA70IDAAAAAYOps+SV0RnTrni53Tm2dMJJ1O6vIuATrx0eeeALnHXZU6/vt6T" +
            "AINiAIBLUAAABoHmFwAACBYBAwAAAAAMKlgEDAAwWKD5BQAAgilAAACDaACAJAD9YTp/XZf3A+grbPqKb0/vp6ffLaBuG13ew4D1" +
            "AP0LpgABAAAAAAwiBpkCJEO6AwCg+QUAAIPAHQAAAAAAgEEEawAAAAYLNL+gR0zngutrLr46TOfW94V0U/d+A13m2evyngR9pTNg" +
            "AIAzEAAABgAAADC4BwA4BQEAYAQAAACDaACAExAAAPr/AACAAQAAAKD5hX5DX8/pV4fOM+nVbU9n/0zDz3T/itvTWRfRE3P3maYh" +
            "nfCr2w/eA9C/4ClAAAAAAACDiEHeA4BkBwAwADS/AABAMAUIAGAQDQCQBAAAYJinAAEAAMAApctceabPtu/pMNOZf880/D2xHkBf" +
            "6wSYhh/z/jEAYAD3oJkyM7fCnuV2//YFUgN7xp7R/AIAQL8aAPTAPq+mX+13Sc/j8YRCIYogAPTr5hcAADAAoHMGkiHdAQDQ/AIA" +
            "wGAZAOAaFACAoUYAAD1Blzn0uqwTYDr3nekaAzrH6onwq9tel+fu6yv8dNIH6wEwAMAJCAAA/X8AAMAAAAAA0PwCAIAh4E3AAAAA" +
            "AACDCB4DCgAwWKD5hV7A9Nn5dOgy17yn5+jrgulceV3eFaCv8OuyBgMG9wAAqQ4AYJABAJIAAAAwAOgXWpobmH6F5tuFsGfsGXse" +
            "qHtG8wsAAH1pAIBTEACAIaD5BQAAwwwAAAAAoL9j+lx5pvPXmc4112X/ury7QF/vKKCTtnTosjaA6XexHgADAAZwBQoAwCDQ/AIA" +
            "gIEGACy8ix4AwBADADS/AACAOwAAAINoAIAkAACAQTIAqKutor+xja1Db+4NAAADABhIdJkvznQbOmGgM9df3Tbq9klnvYEu8+mZ" +
            "vh9AX3GnE046xwIMAHAKAgDACAAAAAb3AAAnIAAA9P8BAAADAAAAQPMLAAADcgCAUxAAgEEGAGh+wXB0eU4/nW2Yrg2g87m+9q+O" +
            "vt4/wDTNma4HYJpHgAGAqjMQUh0AwCADACQBAADgDgAAwCAaAKD5BQAAQthIAgAAAACAwcMgU4DwKkoAAANA8wt6pMtz7nXZhumx" +
            "dImLumPpMve9J94b0BfyGusBMADo7gyEe9AAAAYZAKD5BQAALAIGABhEAwAkAQAAYAAAAIABAAAAYADQw2cgnIIAAAwyAEDzC/qj" +
            "r3n8usyJ1+VdAYrb0Nkn02MxDSfTY+krrejkS0+8TwAG3wAAqc6QmbkV9ow9Y8/YM5pfAADotwMAnIIAAAwBzS8AABDcAQAAGEQD" +
            "ACQBAABgAAAAgAEAgAExndfOdH45nfnrdLZnOsed6VoIOvthmoZM06En1i0ABgDtZ6BePwXZ2Dr02b0BAAzg5hcAADAAIASvogQA" +
            "MNQAAM0vAAAQwkYSAAAAAAAMHngKEADAYIHmFwyI6XsD9DUXn2kY1NHl/QA9nVZ01hv0RDjV7QfrATAAUHUGQqoDABhkAIAkAAAA" +
            "3AHoF1qaG5h+hebbhbBn7Ln397x87ctM97z7ty+Qzkz3jOYXAAD60gAAqQ4AYAhofgEAgOAOAADAIBoAoPmFnsF0zjfTuey6rAfQ" +
            "Zd68vtJEX/PydUkHOnHsiX0CBgDtZyCkOgCAQQYASAIAAMAAAAAAAwAAAMAAoIfPQCy8iQYAwBADADS/AAAwSO4A1NVW0d/Yxtah" +
            "N/cGADCAm18Y5Jg+X5/pnHJ9ze+ns/ZAl/jSSQddwqlLWumStoABAJMzEE5BAAAGGQCg+QUAAIMMANhIdQAAQ0DzCwCDk6y35j/2" +
            "l+ssuAMAADBYoPkFAPTs+0J4DN4a4ylAAACDZgCAJAD9YToXXJdn2NPZT088719fc/fphJ/Ocekci2nc9fXs/x5dGyAbcM8v0BCj" +
            "3hkbYAAAAIABAABAX+8ZD+YU0PuoAFOAAAAGzQAAzS8AoNOPJDLQHQDkMwCAIQYAaH4BAAbWkED+A6NLPLgDAAAwaAYAaH6hZzCd" +
            "B69Il3n/dPapLmx01hIwjWNPPMu/p5/3r0veQR8cEtAcD2ANAADAoBkAIAkAAAbNeKBtLCBTMRjAHQAAgEEzAEDzCwAwKAcD8v9S" +
            "JwLcAQAAGDQDACQBAMCgHwzIcAcAAGAQDQDQ/IL+6PLMeDrbMH3Gvzp0wqav9wYwpct6Bjrx0iUuBnneP/Qa3AHoB8zMrbBn7HnA" +
            "7Hn3b18gNXphz2h+AQCgDw0A2DgFAQAYAppfAAAgeA8AAMDggeYXAAAI1gAAAAyiAQCaX9AfXebf09mGzhx0ps/dZ3pcXdYe6LJ+" +
            "QF/vVdBlHj/T9ycwTR8YfAOAXj+ija1Dn90bAMAAbn4BAAADAEJwCQoAwFADADS/AACApwABAAyiAQCSAAAAMAAAAMAAAEALPfGM" +
            "fHXP/mf6XTrP+KcTF6bvMdBlbj3TuOsr/emEX1/rCmBQDwDwHDoAAINA8wsAAASPAe0XWpobmH6F5tuFsGfsGXseqHtG8wsAAH1p" +
            "AIBLUAAAhoDmFwAACNYAAAAMogEAkgB6hi7zv3WZf0/nOfS6vCtAl+8yDXNPv9NAl/D3xFoIGHwDAJyCAAAMMgBA8wsAAFgEDAAw" +
            "eKD5BQAAgilAAACDB5pfAAAgg2QKUF1tFf2NbWwdenNvAAADuPmFQagn5s3TOVZPz49nOl+fThiYzr/X5Z0GTLfp6byDwTcAwHPo" +
            "AAAMMgBA8wsAAFgDAAAweKD5BQAAgjUAAACDB5pfAAAgeAwoAMAgGgCg+YX+iel8d309k74n5tzrsh9d9k/nu7ocFzAA6O4MhFQH" +
            "ADDIAABJAAAAWAMAADB4oPkFAACCOwAAAIMHml8AADDQAICF59ABABhiAIDmF/onpnPcmW7DdC67uvDoMtdfl3cC0Nm/umPp67h4" +
            "PwAGAN1gI9UBAAwBzS8AABA8BQgAYPBA8wsAAARrAAAABtEAAEkAAAAGGQA0WeEuNACAAaD5hV6gr7ngfeG5+0zn9zMNT0/MrWc6" +
            "p1+X9RKY948BAAMf/Ha5L6eImN/Sa3ujeSq2MDVjfGCpGHvGnrHnwbznftf8soxwRgYA6CW4GgQAAAAAgAEAAAAAAAAMRBwkAQAA" +
            "AOiC6XP09bVPdXPQ6Tzjn8689p6YK890fYK+3hug7tn/WA+AAcCApc0s297aGwAAAABAb8IUIAAAAAAADAAAAAAAAGAgYmVc2Moi" +
            "hHo/TMdLIts+6nhpDItFiPKv1A8MXiwTtWQLIUQmwbtoAACg89nISEYISdz/KpICYLCRyZAGWiSaTFXqyRR/lREZ9b/OW8pkuAMA" +
            "AAAAADCoYAAAAAAAAIABAAAAAAAAYAAAAAAAAAAYAAAAAAAAAAYAAAAAAACAAQAAAAAAAGAAAAAAAAAAGAAAAAAAAAAGAAAAAAAA" +
            "gAEAAAAAAABgAAAAAAAAABgAAAAAAABgAAAAAAAAABgAAAAAAABA/8dBEgAAAADoQiZDGgAGABqxjFBLAAAAAAAMA1OAAAAAALSH" +
            "y//Q77AyLmxlEUIIixDCYsk/pv7D6tiO1f5px6/UDywkIkBv1FVUNQAADAAA2kqdTFXxkyn+KiMy6n+dt5TJsAYAAF1/AABA7x8G" +
            "FUwBAkDvHwAAAAYR3AEAQNcfAAAABhHcAQBA7x8AAAAwAAAA9P4BAEAjLACAfgpTgADQ9QcAAAAMAAAAXX8AAAAYiDAFCAC9fwAA" +
            "ABhEOCwWYWESGwC6/gAAwAT6TtB/sdELAUDvv7+oqm3d8Mmp3/bclEpx4gUAANASR7EvwmL1+HD2xc1xAqFEwwavPzXRa4j1ycT8" +
            "fXGZhBAbK5NPNkSr3PJmZvlP/16nfv7mndlcTm9PZ6ITSDquppZt23ODEMLhsL99Z3ZPBFUvh9BXfPsRPWZN15LPYhFzU56fp+3c" +
            "KX7ebtZUCu890ZbC/7dxAKbw+o+6qf5vPDXRy81aXToIRZIfd1wbOdRl1X1DWT05eCoorT9/qTC7oKahScDlGtlYGjs7mAf7OoT6" +
            "OzjamdGsLEpRMHjm6h4pAAAYMFiZ8VtZhBDCIgrXI6lRAIuwFDsrRPlX6gfGp+GSew2bf0wcHuz89MqRSn96+ZOT69eM9RpiTf26" +
            "+ceEphaR5r7mT/9ev5lZbpABAP1A0vH1n5dzimp7aACgx0PoK759gUAo2fxjgrOD+XMPju6FrJGX/GdWjSSEtPLFWfnV2w+ltfBF" +
            "zz80JsTPntrsox8SmlpEA3IAQAgpvtew+YeORFD00scnX1wz1svNWl06/LrrhrWV8fI5IT0XPJlMti8u63RywYyJ3hNHejjYmLbw" +
            "RaXljXEJeRm51YSQH96bw2bTbfS6RsEgmUs/UgKh5KMfElwczJ97aDTOjgA0KhfSAAxY/GSqyqFM8VcZ1aOXKZVYmUzdImCWYmd/" +
            "cHhxc9xn2y6iPA22yiOT9WIL3rlSmZpwIkKcl88NkUhku2PTddz3+o/itv46wAvw4ysierT3Twg5dPrOycT8VfcNXTIr2MXBnMNh" +
            "W1kYh/g5rFs9JizAsZ+mG/1I9XaNAAAAA9H0GNBemBGk5Is3ZiJLoNeYGHM+fHFKL3X+1Qypg3zsCSF3K5pa+CIzE+5gzo4v3zRw" +
            "9b9X1Xw8Ps9ziHXUKA+lP7HZrJip/ml3KvtdqjKKlIkx56OXpqBlAAAY8Njd9lp6Z53iZ9suJqeUIj9g4NFcieT36lhk8K4I3vpr" +
            "n6j+8VeLZDLZqKEuKv/q62Hz0wdz6c//6SMGZKQAAEBHtF4E1jvrg3XR0CTYfzIrPaeSzWL5eNismBuquKytuUUUeyHnZmZFbUMr" +
            "j8vxdbeZFeUT6NM25Vq+tjW3qPaZd2MJIWw26/t35xBCmpqFx87n3MyqqG/kmxpz/b1s5031d3ex0j3A96qaD5zMysqvlkplnq5W" +
            "C2cGdd1G89HFYmnshdxrt8tq6vlcDtvPwzZqtEdYgKP8XK77IeiQSmXX0+8lXiu+W9HUyhc52plHjnKPHueleXGIhm+18kUvf3JK" +
            "vuWCaYFzp/hJpbLn3j9OfTIi1OXJ+0doDrziAvGPXpqqsmyoW0ROJ91oxprO4Dm7oIYQMsTJwtRERWU8dj730OlsQoifp+0rj48n" +
            "hNy+U/nt31cJIeZm3M9fn0EUVpfmFtU+vamtAP/w3hzFcJaWt4UzapR79Pi2cN7I6EiB91+YfOh0dmZedXOriBDy2evTLcx4zS2i" +
            "YxdybmZU1DXwLcx5Lg7m44a7jQ5z4XKN5DWL2qC2odWYy/HxsJkV5RPUXrP0SDGo325qyyzNsVOsJlfT2quJp+2kUR5hgY4qu7x3" +
            "CmoJIW4uloxKvoaj09FIFeNMhWIc7e+hUAcZVqfvKgAAOGhJREFURUGXSHVNZMVPNr88dV9cWz3y9bBZEaPcxvaRogIAAHQYPb92" +
            "VtdFwO3dF1bnMQBLYe2vim3od9bjrxaXVzUfPZcj/1dbzx8e7OzhaqV07Uooks6Y6KNhb1fTysqrmqvrWmdM9Fk8M9jP0zYuIT+7" +
            "oEZ+v7uhSbDll6TissaV9w1dOW/o6HDXnIKaA6ezbSxNPIdYU12r+dEBp5Lyvd1sPn45en50wLyp/oSQ+kbBp78kl5Y3PrggbOX8" +
            "sIgQ5+vp946eywnydbC1NmEUSCWVNS2f/i+5qUW4dtnwFTGhvp62h05nV9a0CISSmCn+1DbdHn3HkdvJKSUPLxq2cl5o5CiPiprm" +
            "/46lB/na29uY6usQ6i4oKsY37U7l/3amRI7yWLNo2LQJ3hwOe8/xTKFIEuLnoCEFNHyLyzGaHx1QUFJfVdv6wfopw0OcqWI2Pzog" +
            "I7dq8azgBdMCug28i4PF/OiAknuNimXD18P2eHxeTmFb2VDcZu4UfyM2i2a60Ym1yqv+DU2C+CvFLg4WY8JdCSF8gTjtTuXOo+kS" +
            "qfTRpRHy7tSFKx0pHOBtNz864GRivpWFceRId0KIk735/OiAW1mVrXzR7ChfeQE+mZjv7WbzyYaOAkwIScuu/HlnStQojzWLh02f" +
            "6M0xYu8+nikQSkL9HQghLo4W86MDissay6ua75Y3zoryXTYneFiwU3JK6cxIH75A/On/korLGlfdN3Tl/KETR7o3t4p3HUu3MOf5" +
            "ethQ0VHcYPQw1zsFNQdOZdtYtdUstdX/SnF5VfORsznyf7X1/IgQ5eqvmA6KQY1pzyzNsaPsOHw7KaVkzeJhK+eFRo3yqKhu/u9Y" +
            "epCPvb2tadewHTl7RyCUTBvvbWNl0m0tpnN0xSio/KS+UfB//0suvdf40IKwVfeFRYQ4p6TfO3o2J1ihDjKKgi6R6prIip9U17bO" +
            "jPRZMivYx8M2lqpHozva2J4oKgAA0HMYPzlHX5OChgc7//j+XPk/P09bXfYWOcrd18PGmGcU5GMfHuRUWFrf1CKk/nTgVFZVbevy" +
            "OSHhgU4mxhxne/O1yyKsLIz/i81oaBJo2OeBU1k1da3LZgeHBTga84xcnSweXx4hI+S/Y7qu1zxwKquVL1oxNyTEz8GYZ+TmbLlm" +
            "8bD6zoHp9uhZeVWujpYhfg5crpGVhfGSWcHO9ub6PQRNgd52cyb5mZlyLcx40eO8xgxzPXOxgC8Q6/KtGZE+MpnsdHK+fPvcotq6" +
            "BoF8JgP9wMvLRrCvfXiAo2LZ0C5rNIe/2wpyM7P86U2xT2+Kfenjk38fTPXxsHnl8QnyRwDpXaCP3ZzJ7eEc7zVWTe7MmuQb6GPH" +
            "4xr5uNv88N4cCzPe/pNZVbWt98eEhAc5mRhzrCyMY6b4DVVYM0ptsGJu2wbO9uaPUTXrWDc1i6r+P30wV/5P6+rfbewy86qGOHVU" +
            "k6WzO1UTNW2cntNWU1NwMqumrnXZnOCwQEdjntEQJ4vHV0TICNl5NF2nKOgQKXWi2utRiJ99eKBjgUI96tGiAgAAfWIAoN9hgL54" +
            "KVxGsrE0pi6tUb/eyCgnhIQFdpyNOBx2sK+DSCRJz6nS3FFjsVjhQU7yT6wsjIc4WhTdra9t4OsSWuq4of4dQbK2NFY6qXd79FB/" +
            "x7zi2u2H0vJL6qiXIr33wuRAbzs9HoKO8ECnlx4dp/iJu7OVRCK7W9Gky7eCfe09XK2SU0qbW0TUJycT86dN8JZPe6AfeMWyQV1V" +
            "lZcN7bJGQ/jLKpvoDH2pXu+P78/9/PUZz64a5e3WUxdBw4OcXlYKp4vq3PFxs1H6hKo4Qzs/JWbd6tHTJ3jrWLN6M3ZDAxxzi2r/" +
            "OZiWX9xWTd5fPznQx07lDq0tTQghGsaH2qWtBjcyy1ks1jCNxZhRFHSMlKY21k1tPer7RQUAAJRwdPmyHtcGbHxsvC5fN1V4fAo1" +
            "K4laWykWS1v5Yi6HbWLcKaZWFjxCiIaLT9QXCSEvfXyy618rq5ttaUwSULdnvkDM5bCNeUaKn1ua88qrm+kf/YF5Q309bC7eKP3q" +
            "j8uEEH8v20mjPSNCnPV4CDrRaeWLTyXl38gor23gt/JF8s+FIomO35ox0ef3vTfPXymMmeJfXt18p7DmkSXDtAi8YtkwMmITpWfk" +
            "MswaXWLd+6hwpqSX1zXwWzSGk9c5yuoqTrcbdFuzVKKWN/RE7KhqkpxS+mV7NZk8pq2adBXobVd0t770XiOdJ37ST9tuG5kXN6so" +
            "xhXtxZhRFHSMFM02lmPEJoRINbaxPVRUAADA8AMA+TCA0gdXCXM4bFMTTitfzBeIFU8/DU1CQoiVhbHGL3IFQvG378zW7yMyOBy2" +
            "iTGHLxALhBLFjia1+JL+0VksMm6427jhbhKJLLug+mRi/s87ry+dHTxjoo++DkHHDzuu5hTWrpgbOibc1dyMx2KRM8kFu49n6P6t" +
            "0WGuB05lnbtUOCvS91RSftQoD3kO9lDu0Em3TuGPCR0T7mphxmOxyOnkgt2xGT1UBVgslkQi7dz7FNH54vfbtQynuoqje83SIzqx" +
            "61pNfvr3+rI5wSoX7Uwa43HmYsH19HuzJ/l2/eu+uMyTifnvrpvs4mCuS9oqpqGZCZcvFH+3SVMxZhQFHSOlxza2TxUVAABQos+3" +
            "5+o+L+iTn5OuppbpN4bUpbK07ErFK1KZeVVcrpHicj0e10jc3sd675sLCVeLR4Q6S6Wy3KJaxb3FJeS9+cVZ6ka81qh75bdzOoLU" +
            "1CIsr+p0jbnbo7/8ycl7Vc2EECMjVoifwzMrR7JYHdHUyyG6JZXKcovqrCyMo8d7WZjzqNwXiiV6+RabzZo23ruxWXgqKf9qaln0" +
            "OC/9Bl7rrJGHf9p4L8v28It68tq/tYWx4rymhiZBTX2r0jY8rpF8kPDu1xfirxbrGM62itP5yfebf0jcHZvBqGbR9/FPDKo/zdi9" +
            "9LGKapKarfpx/s725vOjAwpL65Oulyj9qbyq+cKV4lFDXamOsr7KQESos1Qqy+lcjE/E573xeUcxZhQFXSKlaxvbi0UFoI9g4Qm6" +
            "gAGAHocB+rVoRpCDrenu4xmp2RV8gbi8uvm3PTcamgQr5oYoXnzydLWuqG6urefnFddV1rb4e9kumhHkaGf214HU23cqW/ni5lZR" +
            "/NXio+dyls4K1nzV+fe9N595N7aqtlXdBgunB5qbcnfHZmTkVgmEkrLKpt/33lSadkLn6DsOp5WWN4rF0sZmYVxivkxGgnzt9XuI" +
            "bkoPmxXobdfQJDiZmN/UIhSJJNn51fFXivX1rahRHqYmnENnsiNCnJWeYaJ74LXLGhaLGBmxAn3sGpoEcQlt4c/Kr77QXax1EeLv" +
            "UN8oOHepUCCUVNa0/Hcsw9Jc+bqp5xDrcoUCHOBly2brFM7FM4McbE13x2akZlfyBeLaBv6/R27XNwmmT/RW3GBXbEZqVlvN2rbn" +
            "RkOT4P6YkF64rEs/djsOdVSTEwn5MhkJVv/0yZgpfnMm+W4/nLb/ZFZ5dbNYIq1r4CdeL/ni90vuLparF4UzPXq3iexoZ/bX/tQ0" +
            "eTG+Unz0XM6y2Z2KsbooVNe1PvPu8ac3xRaVNWg4Cs1Iaa2PFxUAAFDRXc+M30rzMaCKD5Kg/xhQpRviL26OEwg1XSd7bFnE6HBX" +
            "+bP5KXMn+y2YHqi0ZX5J3ZZfkpW2oR7kTwkLdHzuwdGk/RHUtzLLaxv41HNOZkX5Kj2Curyq+Z9DqcVlDWam3NlRflPGehJCmltF" +
            "xy/k3sgor21oNTXherhYzYryDfZVfoGAUiC/+uNyQWndF2/M1NATLa9u3h+XlZVfLZHKhjhZzJ8acDo5PzOvmhASOdL9oYXh3R69" +
            "5F7jhSuFdwpra+pauRy2k7155Ej3iSM95Bmi+yGUqIxvU4vw0OnstDuVDU0Cc1Pe0AAHKwvjE/F5VJf0jacmqtwV/W9RUxTefjbK" +
            "zVn5QeYaAk+nbESN8pA/45wQMnbYkEeXDu823ajeUlOL8ODp7LTsjvBbWxgfbw//m0+riPX6jzqVfGcH8/dfmNw1hakn+rcFe4rf" +
            "wumBhJBWvnjviczU7IoWvthriNXyOSHbD98uultPCJk9yXfxzCCqAP99sK0Az5nUVoA1h3PlvNBPFVKJEPLTB3M7pXCL6Nj5nJuZ" +
            "5bUNfAszXoC33YJpAU4KS6IVN6Bq1uwo3yBftd1rpUTo6vHlbdVfKR28hlgrZdbaZcPp5ELJvcbzVwrvFLRXEwfzyJHukQrVRKWC" +
            "0vqzFwuzC6obmgRcjpGrk8WY8CGTx3hQc9/lZVjD0ceEuypFwcyEqzJzm1tFsefbirGZCdfD1WpmpK/iU6E0RKG6rvXtL88TIlNZ" +
            "QZhGSvGp/1QiR4/zUiwhVJipd01QwgMdn3todE8UFYD+oi+/IgkGetmTqSqEndY5yoiM+l/nLWWyXhgADLYa0soXvfbZ2bHDhjy0" +
            "IAylcyAMkXGHFwAAMACAgTUA4PROKPvyQmH9NgT/HcswNeZQL6sC9PsBAGBgnywwBoD+iNP7VWUADwMamwVVtS0vrhmLia3o+gMA" +
            "AAD00d5O70wBUgfjZkC/HwAA+i/0ZMBABa8/TAHqtteF+gPo9wMAAAD0Ak4fCQdGAoB+PwAA9McTCrougAEARgKAfj8AAAAABgC6" +
            "9dUwGAB0+gEAoM+eaNBRgf6F3V+qVl97wTCgzOgi9nzuug/j0nOqkFMAAADQyzj9K7gGnyCUdqdyd2xGVW3L9+/OUfpTS6voalrZ" +
            "tdv3Su41iEQSGysTb3ebWZG+7i6d3tAplcqSb5TGXy2qqmmRyoijremEEe5Rozu9ZBR0LyEGdDW17NfdNwghHA77u02zVZSi7MqT" +
            "ifnrHx7j72Vr2JAMmIPKXx5sY2XyfxujUREAoPfPPrgJAP2I0fNrZxnwMaAqCYSS97+Nz8ipGjtsiIaa1suXeCtrWv7afysl/V5d" +
            "A18ilc2b6q+0wX/H0o/H50WP91o1f2jMVH9vN5vEa8XH43PdXSxdHCzkm/2x/1bs+dwJEe6PLh0+fby3WCLdcyKzpKxxjPrIQrfN" +
            "bp+63j/E2XJ+dEBOYW1NPT9minI5qahu3rbn5jMPjvL1sDFsSPr1QZVaCT9P2/nRATcyyoUi6YyJPr2Z3XTaKwAAgD6lL151lslk" +
            "MhmDkXTv9P8On8n29bB98+lIE2O1t00mjnSfNt7bysKYxzXy97JduyxCKpXti8uSb1BV23L55l0PV6uFMwItzXnmZtxZUb4hfg6p" +
            "2RWFpfV9vKy8uDnus20X+2anf/1HcVt/vdgvqpyTvflHL03xdrNG69ObrcRgCAkAGPzEBNBf9MUpQCbGnI9emqJ79dPvKXn1wnAu" +
            "10jDBg8tDFf6xN3Fkss1qqxpkcnaAlZbzyeEuDhaKG7m4mCekVtVU9/qhU4h2lbo+VZioIYEesGphIx3Pz+s8k+hga6/fLqa+lkg" +
            "FP978Mq55KzislqxSGJhbmJjZerlbjd6mPeSuSMUvyWVyRKv5MSdT0+/U1Zb38Jmsx1szf28HaPG+M+eMpTN7mj1bmWUPPPmDvmv" +
            "/3y91sfTQV3YIkf7bXlrqfxPazf+lZV7jxDyytOzFs2OoB8RmodWIpZIH9v4Z05BJSHEx9Ph98/XcDltZ0+JRPr4q39n55UTQrzd" +
            "7f/44pGuJ1bFsJ3d9TKPy9EuFxjFkf7RNaeMt4dDt0XovS/a9j9xtN+WNzuy6bFX2rJp41Nt2UQRisTHzqSdS87KKahsauabmHDd" +
            "XGzHRngvnTvSwa6tO7Fg7fc1dc2aD/37548E+DhRwX72rY5g//31Wp/ugt2puF5Iz2gvrva25v7ejpGjOxVXOgHumhqEkD+/fNTP" +
            "y1H+6+UbBS9/sEv+67cfPDAizLPrtwghRkZsW2uzsKAh9983JjzYrevOz/ynuiAp7UexhPzv/1b3WsIaxECed654kVj3vqPm3r9K" +
            "AqFEJJIMcbKQH93ZwdzIiFVe2aS42b2qZhaLDHG2xMm1R3MQAKAXCEXiZ9/a8cuO+Dv5FXy+SCyR1jW0FJRUn794J/ZcmuKWNXXN" +
            "697Z+fon+88kZd2rbBAIxa18YXFZ7bnk7I++OdbSKlTc+OiZTt89djZNQxgSr+beyijRV4wYHZoQwjFiv7UuxsiITQjJL6r6e2/H" +
            "7dkdBy9TvX82m/XWuhgtTqx9SteUYXSqSqKRTcV3ax59+c/Pfo67equwrqFFLJE2NQuycu/9vffiyud/PX8xW4tgK+XgsTNpdL5V" +
            "U9f8wjs73/i//WcVimtJWe255OzN33YUV10C/O/Byxp+1UAikVbVNJ1Lzn72re2H4m4aqjxol7CG0qt3ABQX6j29cuT+k1kFJXVS" +
            "GfFxt144PdDP05YQciOj/Kd/r7eN9jbN5nLYhBCxWBp7IfdqWllNPZ/LYft52k4a5REW6Cgfbja3iI5dyLmZUVHb0GrM5fh42MyK" +
            "8gnysW+7GqHq60MDHBUvrvSE67fvEULmTvaTf2JlYbx0VsieExkHT2VPn+DNYrMSrxVn5lXFTPF3tjfXvLfmFlHshZybmRV1DXwL" +
            "c56Lg/nYYW6jw1xOJRUcOpNNCPHztN342HhCyO2cyu/+vkoIMTfjfvbajLaBu1R2Pf1e4rXiuxVNrXyRo5155Cj36HFe8lUcNzM7" +
            "Uv69dZMPncnOyqtubhURQuZHBxw5e4cQkltU+8y7sVTbLV8GLQ9YbUMrj8vxdbeZFeUT2Dnxr91uT3wP26jRHmGqEr+VL3r5k1Py" +
            "XxdMD4yZ4ieVyp597zj1yYhQl6ceGKGuUOUW1T69qS1sT94/Qh6X91+YfOh0dmZ7XD57fbqFGa+xWXjsfM7NzIr6Rr6pMdffy3Ze" +
            "tL+Hi1XHFazuipySe1XN++OysvKrpVKZ5xCrRTOCum7T7UEVS7I8l8cNdxsd5sLlGslzsLS8LQejRrlHj/dSWofTbUi63Q/TuOsx" +
            "+p0uIqoPhspWQiXNB1Xcz+aXp+6Ly0rPqWSzWL4eNitiQh3tzLrNl9s5VepCorlRggFA3eXhw6duZebcI4SEBQ15/dk57q62DU2t" +
            "JWV1CVdy7pbXKVwhEr/8we47+RWEEAsz42cenjJlfKCZKa+soj47r/zYmVSFZXdEIBSfTcpUPMqJc7efWT1FQ6384a/zP33yoC4R" +
            "0frQhJBAX+fVS8b9sTuZEPLXnovTJgZ7e9gXl9X+tjOJ2uCBBWNCA117Lhe024zhNT7VKcNobeSPf5//8WO12dTULHj5w91l5fWE" +
            "ED8vx41PzQr2c6msafxlR8LJ+PRWvvDdzw99++HK8GC3Q789J//Wd3+c3XnoCiHEx8Ph76/Xdh/s891nqEAo3vBhR3F9enVHcb2T" +
            "X370dFtxpR9glUc5FZ/x1ENTHO0sCCG5hZVXbhZ0m4DUpf2yivrN3xy7kV4sk5Gvfzs9eXyAjZUZo9xUeYuAENLTCTtYBgAzI31m" +
            "Rvp89ENCZU3LrmPpy+aEuDlb3qts+utA6pe/X35hzZhAb7uIEOefPpj7447rNzPL5V/ceTT92u2yJ+8f4e9p2yoQn0zM/2HHtZcf" +
            "HRfoY0cIaWgSbPklWSiSrl4YFuBtV98kOHAy66s/Lj+4ICxqlEe3X6fofQpvQ5PgwKmsyFEeo8I6tXHR472sLY33HM84Hp9LCLEw" +
            "4z20IHziSPdu97b112ShSPrQwrAALzuhSJJ4reSvA7da+aK5U/zmTvF7cXOcfOOh/o4/vj/3k5+Tquta5B/ezqnctvvGwhmBT6wY" +
            "IZXJrqSW7Y7NqGvgL5kVTG0wPNj5x/fn/vTv9ZuZ5dsPp82PDlizeFhpeeNn2y5OGes5b6r/i5vj3F2sqDGGuoDVNwkOnsz66s/L" +
            "D94XFkkl/rH067fLnljRlvinkvJ/3HHtpUfHBXrbkc6zesxMuT99MPebv65k5FZ/sH4y1f1is1k/fTB3yy/JU8d5qVxkSRWq9R/F" +
            "ubtYvfJ4R9jkpWj7obT50QFrlgwrLW+k1gnUNwo+/SVZLJY+vCg8wNuuuq5155HbW/6X/NKj4+QLc+mUGbnKmpYt/0vm8YyeemCE" +
            "r4dtVW3L3hOZlTUtitvQOahSSRaKJAnXSv7cf6uFL5o+wfv2ncpfd91YJM/BW2W7YjNqG/hLZwczCkm3+2EUdz1GX4mGYKhsJbrq" +
            "9qCK+9l1LGP2JN+HF4XnFdf9sOPatt03Xn9qIp18URmSbhslGMBupZdSP8yZOpSaKmNva2FvazE8tFM7v+foNao7xWaxtr69dFhI" +
            "21+93e293e1nTQ5V3Pj8xezmFiEhZGjgkKZmQWFpdXVd86WU/AmjfNUFIzWzNOFyTtRYXRfia3FoyiMrJsZfzsktrBSJJR9/F/vT" +
            "Jw/+3/fHhSIxIcTLzf6JVVH9PaM1pAz9HkVqZmnClZyoMaqzaeehK1Rn2siI/embS10crQghQ5xt3nlxXkFJ1Z38CrFE+s1vZ37Z" +
            "slqXYNfUNV+6kT9hpKYMVSyuW95SLq4zJ4XqGGArC5NWgUgkkuw5eu2Z1VMIITsOXFb8XHOkXJ2sX1g7be3GP6mO+NVbhTOiQgxe" +
            "HugkrAEZZgqQQChZed9QXw8bY56Rl5v12mXDxRLprmPp6rbPzKsa4mQZ4ufA5RpZWRgvnR2seL18/8msqtrWFXNDwoOcTIw5zvbm" +
            "jy2LsLIw/u9YRkOToNuvU5Rmm+g44aS5RfTt31cDve1WzR+q+LlMRrYfSvtt743pE30+fWXa1temL5weuPNY+rbdN6RSTQ3GgVPt" +
            "cQx0MjHmWFkYz53iN9TfkVGoAr3t5kzyMzPlWpjxosd5jRnmeuZiAV8g7rrl7CjfQG87HtfIx93m+3fnWJjxNAds+Zy2gDnbm6+l" +
            "Ej+2LfGz8qpcHdsS39qyLfFZRG0iz5joI5PJTiXlyz/JLaqtqeePGqrltaJZk3wDfdri8sN7cyzMeAdOZtXUtS6bExwW6GjMMxri" +
            "ZPH4iggZITuPptMscsqJcDKrhS+6PyYkxM/BmGfk5my5ZvGw+iaB0jbdHpQqyffHtJVkKwvjmCl+QwM6cjnQx27O5PYcHO81tksO" +
            "0glJt/thFHc9Rp9RraeD0UGjRrlTLVKIn314oGNBaX1Ti5BmvnTVbaMEAxin/UbQriPXEi7ntPKFKjeLPXeb+mHsCB95d0qdY2dS" +
            "2xrnqaGzpoQqfajEyd7SycGSEPLz9gtSnS9uMTq0Ii7H6K0X2iYC3c6++8K7/924XUz1IN96Ya7er8f3Pg0pQ6cLIc+m/6nPplMJ" +
            "GdQPk8b6U53ptq4bi7UsZhT1c0ZOWVlFvTbBnhIqH2d2m6HH6RVXrQNsaWEye8pQQsjBEzdaWoWVNU2nEzIIIYvnjDCi95D0Ic4d" +
            "15Jq61sMWR6YJOxguQMgZ8wzUrz17+ZsaW1pXHKvsb5RYG1p3HX7oQGO5y8X/XMwLXKku5ebNZvNen/9ZPlfb2SUE0LCAh0V299g" +
            "X4dLN0vTc6rGR7hp/ro6XSswzYZUIJR88/cVVyeLRxYPU7r1c+lmacK14uhxXtMneLd1O0Z71DcJjpy94+NuM639w66oOCr1OZ5f" +
            "PZp+mocHOoUHOil+4u5sdfnm3bsVTV0vwXq72dDcrYbEz8jtSPzth+gmfqi/g5uzZXJK6YJpgeZmXEJIXEJ+9DgvIyMtx2Q+XeJy" +
            "I7OcxWINC3JSuPZgPMTRouhufW0D39bKpNsip+R2ThUhJFRhPGZtaexsb15e3czooCpzeV17LocHOYUHdc5BF6tLnXOQTki63Q/T" +
            "+qKv6DOq9bQKJ5ODKi7Bt7U2oW4gUENfzfnCtF5QjRJ6yQNA9IovFH99Ye20++8bTQgJCxpC9ZaKSmte+2Qfm83y9XQYHuIxY1Kw" +
            "vOckEknyi9reAxgR2k3vv6Kq8dqtIuqq6vTI4NZW0S874gkh8VdyGpv4lhbK1YfLNVqzbMLH38XmFVWdOHd7bnSYdhHR4tBKgnyd" +
            "H1o87s89yYSQlLQi6sMHFo4ZGjikp3NBu83o0zFlqGx6eNmET9Rnk1AkLimrpX729VS+4uDr1bG6NKegwtXJmmawr6e2BXsaFex/" +
            "4wkhCRqDLRJJ8ovbiutw9b1/HQP8wIIxR0/famoRHD51q7q2SSyRcrlGS2NG/nfkKp2old6rVWjDzZhm6LT7lUvIivmjGZUHLRJ2" +
            "MA4ATE24Sp9YmRvXNwoam4UqBwAPzBvq62GTnFL65R+XCSH+XraTx3hGhDgTQsRiaStfzOWwlZ7OaWXBI4RQF9s0fJ0RxSGBuscN" +
            "SaWyX3al2Fgad+39E0LScyoJIcF+nVaFB/vaHzl7J+1OpboBgLo4MtLKF59Kyr+RUV7bwG/lixRqrIo7azwerYVZ8oCZmugz8adP" +
            "8P7rQOq5y4XzpvqXVzdn5VevWRyudcSV4kKFmRDy4uaTKupwdTPVL6QfbLFYyheIuRy2cecDWZrz5D1gOgftNpepHExJL69r4Leo" +
            "ykE6IaGzH0ZZpq/oM6r19Asn/YMqNkrUW/moa3Ja1D46jRIMYAtmDo+7kCFf3CmVynIKKnMKKvfGXp81OfTdl+YTQhqb+YrXPru9" +
            "+EqVxnERPjZWZjZWJDzYLTWzVCSSnErIWDxnRNevzI0O23HwckFx9S//JugyF0KLQyt59P6JCVdycgsrqV893ewGwOQfOilD571g" +
            "c6eG/XvwckFx9a+qsqmpuaOtsLEyVfqrrXXHHdHmFiHdYJ/XJkMVi6uVpdriqmOAvd3tJ4zyS7qa+9/hKy0tQkLI7ClD7Wxo3fgt" +
            "q6j/9vez7ZeYOaPCvXq7PJzXtaYMlgFAc4tQ/mRMSkOzgOo0qOt5jxvuNm64m0Qiyy6oPpmY/9O/15fNCZ4x0YfDYZuacFr5Yr5A" +
            "rHi6bWgSUhf8NH9dL9FRjMj2w2liifSZlaPlV6zf+er8o0uH+7jbEEIEQrXz2DT8SV0cO4eBJZZIO/cXRYq//rDjak5h7Yq5oWPC" +
            "Xc3NeCwWOZNcsPt4hi4jHy63RxJ/7LAhB05ln7tUODvK91Ri/vgINzNTrt5KPIdtZsLlC8XfbZqtYWkO/WBzOGwTYw5fIBYIJYqd" +
            "YGrNMf2DdpvL32+/mlNYuyImdEy4q4UZj8Uip5MLdsdmyM8xdEJCZz+Mskxf0dclC3TJaDr76bb20fyKYr2AAUDdulIjI/a3Hz5w" +
            "7Exq3Pn0tKy7InFH2x53IT1qjP/0qGBLcxOVvSuV5I8Wkc8zmTU5NDWzlBBy7Eyayr4Fm816+qHJr3+yv7yyYV9sinYR0e7Qyte5" +
            "OUbrH5v2wqb/2i6sPjpNv5N/DLUImE7KdDsGYLNZTz04+Y3/219e1bDvuHI2WZh3tBV1Da1Kf62t77isY65+mq6SWHmwJysHO/as" +
            "2gztVFyb1BZX3QO8auHYpKu5FVWNVOo9cN+YbmOkdOWexSLPPxKtxR0AdYuAezRhDcswawBEYqnie69KyxvrGwXuLpYqL/8TQl76" +
            "+OS9qmZCiJERK8TP4ZmVI1kskprddkWBuiiY1v4rdQUuM6+KyzUK9Xfo9ut6dOTsnbKKpmdXjeJ0fiyJfMq7j4cNISQrr0pxsUFW" +
            "fjUhRPN7YdvieKdTmDf/mCjvwVtbGNc18BW6GoKa+o7qJ5XKcovqrCyMo8d7WZjzqE68sP201HXlg8rlEDyukaR9jPHu1xfirxb3" +
            "UOJzOOwpYz0bm4Unk/Iv37o7Xf3MKDmVYVObmKHOUqksp6hW8cMT8XlvfH5WvhKDUbCpySG3FXKnqUVYXtXM9KCqc/mHxN2xGfIc" +
            "nDbey7I9B7uui+o2JHT2wzTL9BV9RrWeDi0OyqD2/ZC4Ozajm6+orxcwsHGM2AtmDv/uo5VxO9Z/9+ED9y8YLZ/HfCuzhBDC5RrJ" +
            "H6V/M13TgyBTM0uL79ZQP7/3xeHIxVsiF2/5/H9t97XS75QVlFSr/OKksQHUs1b+3Jus9ERRmrQ+tIZLv1r0zPog+inT7WIAeTb9" +
            "1SWbeFyOu6st9bN8wphcnsIn/l5OjIP95eGoJVuiltDKUC7XSP48ew3FVfcARwz1CPFvW+83foSvtwfdx6YZGbHtbMwnjwv49sOV" +
            "vd/b1jphB+MAwNSEc+BUVl5xnUAoKSyt/23PTY4Re0VMqIav7DiUVlreKBZLG5uFJxLyZTIS3P5AvcUzgxxsTXfFZqRmVfAF4vLq" +
            "5m17bjQ0Ce6PCZFfbNPwdULIb3tuPr0ptqq2VZdIJaeUHjmbk19St/6juKc3xcr/KT4OZcpYTyd78/NXis5cLGxsFja3iBKvl5yI" +
            "z7OxMpkZ6dN1IbL8HxXHPccz0u5UCoTiukb+zqO3G5oEMyZ6UxuE+DvUNwrOXy4UiiRVtS27YjMszY3lXXkjI1agj11Dk+BkYn5z" +
            "q1AslmQXVMdfKWYUQc8h1uXVzbX1/LziusralgAvW70kvkpTxnpyuUaHTmcH+zooPo2RUdjUWTwzyNHO7K/9qWl3Klv54uZWUfyV" +
            "4qPncpbNDla8VEw/2ItmBJqbcnfFZmTkVgmEkrLKpt/23FSaEkPnoFRi7o7NSM2u5AvEtQ38f4/crm8STJ/ozWa35WBcQn5Ti1Ak" +
            "kmTlV1/okoPdhoTmfhhlmb6iz6jW06HdQVXuR12+aP6KhnpRXdf6zLvHn94UW1TWgO7yAMbjckaEeb7w6DT5Y14kkrbB59ypbY+I" +
            "uHQ9n7pSqPnKohYbPPvwFEJIfUOrvHei3UVNrTcYqBilTLdjAOqhNyqzaXpU28PZ4i/foa6LU2Qysvdo2wOIQ/xdXZ1pLQBQeg0F" +
            "o3jNkRfXFE3FVfcAr1zYdtV/5aKxNK/cJ+x79fzujYd+e+7j1xZHhBrgMWu6JKwhr1MY5KjGPM4D80J3xWbkFddJpDIfN+uXHh3b" +
            "9T0A6z44MXbYkLXLhm9YO/78lcJfdt2oqWvlcthODuYPLQyLHNmWzVYWxm88FXnsfM5/x9JrG/jU815eXDM2yLetr6D564SQ+iaB" +
            "Mc/IzlrTRMzUrIrvt1+T/0o9cv6hhR0P9bt+u6zbiJuZcF9/csLx+NwLlwv3xWUSGbG1Npk40j1mip/miQEdcTx6u7aBb2HGC/C2" +
            "2/jYODvrtml2C6cHUs9N3xuX5TXEavmckO01LUV365/eFDt7ku/imUFPrIg4eDr77KWCg6ezzE15QwMcxg5zPR6f9/Wflz2HWL/5" +
            "9MT84rpPf0mWpzwh5KcP5iqGYcXckL8Ppr737QUzU+79MaHU+4x1T3yVLMx444YNSbhWPGOiN50SpRS2Vr6YyiCVcbE0573+1MTY" +
            "87k7j6TXNrSamXA9XK2eWTUqxK+jc8ko2I52Zq8+OWF/XNbPO1MkUpmbk8W86IDTSfmZedVPb4qNHOm+elE4nYNqzuVuc5BmSLrd" +
            "D9Ms01f0lWgIRtdWwsPVinodBFU3507xWzg9sNuDKpV56lvykrP5h8TwQMfnHhqtIV9Utld06oW8Z2DExivuBpof/jpfVlE/aay/" +
            "n5ejk70lj8dJv1Mm7zPJ178umzfqZHzGnfwKqUy28aM9zz48dcr4ADNTXnlV45288kMnb3306kIe1+h0QlvB/vPLR/y9O66bXk8t" +
            "WrdpJyHk+LnbTz04WeWYdliIe+Rov8SruVrEQigS63LoAUzvKTMsxH3iaL8kVdn0wH1jTpy7fa+yQSyRvrJ5zytPzw7yc66qbvp1" +
            "Z0J2fjl15fv5R6JpBvtMe7D/+KJzsNOKXti0kxBy4rzaYC+bN+pUQltxfWXznmdXT508PsDMlFdR1ZidV3741K0PX1loYWase4Cn" +
            "RQZPiwzuX+VBl4Q1IFZm/FYWIYSwuo5TFV9mwWK1baM0omUxf17mRz8kNLWI/m9jdB9Jgha+6LWtZ8cNG/LQwjCcuvqOpJSSc5eK" +
            "qH4tAEBfcCoh493PD6v8E5vNit/7CiFk609xB07cULnN0MAhP3y8itM+Hai6rnnTZ4eoh2N2deKf9cnX89774jAhxN7W4tBvzyr+" +
            "VSSWzFn9DZ8vIoR8vmn5+BE+8rC5udjs+vFJarO8oqo1L/4uf8rkK0/PWjQ7gk5ETsZn0D+05kTLK6pavf436udtWx8O9nfRMZHp" +
            "5ALNzNLi6NqljHwxwKmEtq+7udj890NHNj3yUkc2bXyqLZsIIYWl1a99vE/+dB1FJibct56PiZ6o/OJFle+rOhWf8d6XbcE+uE05" +
            "2HMfbg/2O8vHqcnQGqq4pqsursf/Xk+tAWAUYJWpoWTGqi+psH37wQMjwjwVv0U0zt1X3KxrVl7Y80q3G/ROwmpN1l5gOi81kSn+" +
            "KiMy6n+dt5TJDHUHoO+Qych/RzNMjTkLpgfg3NanXLhSRPPyPwBA37F4zggHO4vUzNLSe3X1ja3NLQIzE56nu130hKClMSM5Cg81" +
            "t7cx//bDBxIu58RdSE+/U1Zb18I2YjnYWvh5OUaN8Tcz5clnDowbodwYcjlGo8I8qav7x86kquuF+3o6zJ4aGnv2NtNY6H7ogUq7" +
            "lNG8INjX02HWlFD5s/YVebnZ//nlo0dP3zp/8U5OYUVTs8DEmOPmbDsmwntpzEgne0u9BHtkmGdSe7DV9VPtbMy/+fCBRHlxre8o" +
            "rpGj/c1MefoN8MAoD3QS1lAG+x2AhibBzztTHlwQNsTJAuctg0u4VpyWXfno0uGXbpaeSip4b90kNiZIAADAgKDza9kAFIuTTncA" +
            "enUAcDIxXz5PlxBCzbhFFoLiAOCfg2lsNsvV0WLNkmGerlZIEwAAwBgAoB8PAAAAAAAwBgAw7ACAjRQEAAAA6B24cAp9AQYAAAAA" +
            "ABgDAAYAAAAAAIAxAGAAAAAAAAB6GQNgGAAYAAAAAAAMumFAX5aaXfHc+8dvZpYjpzAAAAAAAIAOCdeKn94UW13Xqt0Y4HZO5TPv" +
            "xmYX1Gh3dB2/rk5Vbcsf+26tmj90eLAzsniA4SAJAAAAgBAiEErWfxSnYYPlc0PyimpTMso/2RBtbWms9NdTSfl7jmc+v3p0WICj" +
            "uj1cTSv7ddcNc1Pu/70yjcuhdRXy3KXCnUfTP9kYbWtlYsDEqaptPZ2cn55TVVvPNzJi2Vmb+nvZThrt6e6ih7fb9uhtgOvp9375" +
            "L+WxZRGjw13pf0skkvy8M2XGRJ/IUR6oGhgAAAAAwMBkzDP66YO58l9/3XXjalrZt5tmK/bUhzhZXLt9L/lG6ZxJvkpfT7xWYmtt" +
            "MtTfQcMhEq8V21iZ1DXwU9LvjR02pL+kzK3Mim17bni72ay6b6jXEGsWi1VQUnfsQu7WX5O/fnsWISRqlEeUzh3lPjUbiMs1euuZ" +
            "SFSKgQpTgAAAAICuYF8HexvTpOslSp/nFtWWVTZFjvTQ8IbQqtrWzLzq+dH+fp62CdeK+0uUy6ubf9l9I8Dbbv2aMUE+9ibGHGOe" +
            "UZCv/Ytrxs6M9NXvsbAsGHqHrncAZHijHQAAwMAlk8mUzvWRI90PnbmTnV8d4G0n/zDxegmLxZo4wk1DxyDhWpGJMXdMuCuXw/5j" +
            "362K6mZHOzNCSCtf9PInp7tu/9YzEy/dvHsqqYAQ8sZnZ6kP168ZE+xrTwipbeAfOZtz+05lU4vQxtJk7PAhMVP8OEZtVzZr6/lH" +
            "z+ek51Q1NgsdbM0mjnCLHu9F/TU1u/KH7deozXhcI1dHi6njPMdHuKkLdlx8nkgkWTY7mMVS7vbMm+pHfZJ4reSfQ2kfvTTF3sZ0" +
            "d2zGhavF374zS74ZdcQNj43z97SlPskpqt0fl1Vc1mBhzps+wdvF0YIQIiNtSX0rq/LHHZ1COGVspxDmFtXuP9n+9fHtX++SU/Is" +
            "VNz57uMZ8VeLv3m7U/B+3HFtw9pxfp628l81HP1UUv6+uKxPNkSfTs6/fOtuU4vou02z66jsyGnPjmFD5rZnRytftOH/VOTvm09P" +
            "dHexQhXrlwMAAAAAGFQmjHA7ci4n8XqJfAAgEEqupZWF+jvYWqudpi+VypJTSidEDOFxjUYOddl9PDPhWsnimYGEEFMT7o/vz5Fv" +
            "2dAk3PJLMl8gtrIwWTo72N7G7L9j6R9vmKq4BqCmrvXTX5IdbM2eWTXSxcGioLTuz32p9yqbnrx/BCGkqrb101+Sba1M1i4b7u5s" +
            "WdcoSLpecqegNsTPnhASHuhIHU4mI43Ngos3Sv86kGZizIkIUb3U9XZOlYOtmbODub4SsPBu/dd/XgkLcNz0fJQxj3PuUmH8lU73" +
            "Q4YFOf74/hyZrCOEfx/sCGHh3fqv/7oSFuD4znNRxjzO+cuF8Vf1eTslPNDxh/c6pY/i0eX2xWWG+Dlsem7S9fR7NXWtW35NdrA1" +
            "e3rlSFcHi/zSuj/3p96ranpixQgqf6kdyvN3669t+YvaZCiYAgQAAAAM2FiZDPV3uJ5e3soXU59cSb0rEEqiRrlr+Fbancr6RsHk" +
            "MZ6EEI4RO3Kk+8UbJVKp8hVroUjyw45r9U2Cp1eOtLLgqdvbgVPZIrHsmVUjvYZYG/OMgnzs758XmpJenl9SRwjZH5clEknWrR7t" +
            "72lrYsxxcTBfMiuI6v0rYrGIlYXxrCjfIB+7BDV9aKlUVt/It7PWZ1f18JkcMxPO2mXDHWzNLM15900LEIslXTejXhTQEcL2SVNH" +
            "zuaYmXAeXdr29fnRASJVX9edyqPLOdqZjY9wMzPlRo3yOHA6WySWPb1ypNcQax7PKMjH/oGYjuxQyt8f/71W3yR46gFN+Qs9Tcs7" +
            "AJj4AwAAMLDJ2s/4XU/6kaM8UrMrL9+6S3XoE6+XWlnwwgOdNHQPEq4WB/naO9mbU9tMGuURl5B/M7NC8bqyTCb7bc+torv1jy4Z" +
            "7udpS20paw+N4s5vZVUE+zqYm/LkHwb52BNCsvNrvN1s0nIqQ3wdLMx4KsMjlcrOXCy4fKusorpZKJLIu7Pqp8903/NRTCtZl+3b" +
            "fpa1bZCdXz1yqAvHiC3fZliw8+2cKnlSawihjJDs/OoRoZ2+PjzYOT2nisiIpijIOn5Q3lLWKaOlMtmZ5IIrqWrTh/pBMbtTu2RH" +
            "IJUdBTXebjaK+fv73ltFpfWPLO3IX+hPAwAAAAAYtMICHK0tjZNSSiaP8bxb0VRQUjcrypfNVruCtb5RcDunSiqVPfveccXPE6+X" +
            "KA4A9pzIvJlZvmBagOYHVgqFEoFQciur/PkPTrR3Ittmvze3ioRCiVAosbEyVvf1A6eyzl4qXDl/aFiAk4UZl81m/bwzpfheg8qN" +
            "2WyWtaVJTT1ft7FUR1dXKJKIxFJL807BU7oWrjqEZQ1U3EViqZVFp69bmut0Kb19zNJ+9JNZ56ijBzqZm3HZLNb//ms7uiLr9hlZ" +
            "QpFEIJTcyixf98GJzrlBmltEil/ZeyLzZmb5fdMCRoe5ohJhAAAAAAD9CZvNmhDhdjw+r+ReY/KNEhaLTByhaf5PUkqJlYXxxy9P" +
            "Vfwwu6Dm6z+v1NbzqZUD5y4Vnr1YOHGE+5zJfpqPzuUacblGI0KcH1kyTGVnm8c1qmsQqPv6xZt3R4S6KAa4uq5Fw+FC/R2SrpdU" +
            "VDc72dNaBmBqzBWLpWKJVL4iua6xIzA8rhGXw25s7hS8hiZh9yFkEUIIj2fE5bAbmjp9vbFZSD/vTE24Yknn4HVOq0s3744IdZmg" +
            "cPSqWhXpY9Q+3uNyjbgcoxGhzmsWD9Nw3HOXC89eKpwwwn3OJD/UIMNXYSQBAAAAMBU50oPFIuevFF2+dTfAy87J3kzdljIZSUop" +
            "6fp+AD8PW2OeUVJKCSEkNati9/HMYF/7lfOHKm1mzDUihIjEUvknLBYJD3TMzKtqaRV1PRyLRcICHbPyqzV0i+V9X0JIaXljaXmj" +
            "hpjOnOjD5RrtjctSesaOTEaOnsvpur2jnSkhpKyiSf5JanaFYvACvO0ycqvFCjG6lVVBJ4QsFmGzSIC3XWZetVii8PXMCvoZ52Br" +
            "Sggpq+wIXlp2l6NzOh39rsb0YRESHuiYkVvVwhep2yY1u2KPmvyFvj8AkOEf/uEf/uEf/uHfYPqn9uxvb2sS5GOfdL24uUUUOcpd" +
            "w04y86qqa1tD/R2UPjcyIsG+9skpJRXVzdv23nR1NH9iRYSRkfIRhziZE0LS7lSIJRL5h4tnBrJYrB92XMsprOELRA1Ngsy8qv/9" +
            "l1JcVk+IbPGMQA6H/d0/V3OLagRCcXlV0/6TWRm5VdR3hwU5Xb99Lz2nUigU5xTWbD+cFuBlpyGmzg5mjy0dlpVX/e3fV7MLqgVC" +
            "sUAozsqv/uavyyeT8rumVUSIs7kZd19cZm19a0OT4PCZOyY8juL+50f7t7SKft93s7qupalZcPRcDseIpbiB5hBSX/+D+nqL4Nj5" +
            "HA6HpbGf1qkXFxHibG7K3R+XWdvQ2tgsOHz2jrExp+vRM3IrhSJxTlHNjsNp/t5K6aPcLVw0M5DNYv2w/VpOUQ1fKGpsFmTmVf2y" +
            "K6X4Xj0hsqra5t/23HR1NH98RYQRG/3Jnq6wtNCdAoSFGgAAAINL57Whqm4CuGfmVZuZcIcHO2voJyReK2GzWEG+9l23CfV3uJFR" +
            "fv32PaFQcreiSelp8W88NdHdxdJziHXMFL+4hPw9x7NkMtm61aODfe3trE1ff3LC8Qt5f+5PrWvgW5jz3Jwto0Z5uDlbymTEzsb0" +
            "tScmHDuX8+uum82tIkc7swkj3Py92ladLp0dxGax/tyfKhBKfNytH7xv6PELeVW1rRqiEB7k9NYzkWcuFuw4nF5b32pkxLazNvXz" +
            "tFk6O7hjZW17WvG4Rk/dP2LPicx3v4m3tjSeM8nX2836alqZPCW9hlg/v3rUgZPZ73+bYGHOix7nFTXK42ZmhXxtruYQyr/+wXdt" +
            "X48c6XEzs0JdTlE3T9jstkXDPK7Rk/eP2BuX+e438TaWxrMn+XoPsb6mELwls4PY7Laje7tbr7pv6PH4vOou6aN4ODtr09eenHA8" +
            "Pu8vxewY6eHmZCmTkaqaVqFIcreiaWPn/H39yYnuLpaoZwbByozfymq7gaP8/jkW3kcHAAAA0JeHad1doo1LyDt05s7Gx8Z7u1kj" +
            "uQbZEF7xQVqkY8U8IZxL13LlAwDlwQH6/wAAAAD9dhhQ28A/k1xgxmWVlVXeK6tEQqGQtA0A/H2dcQcAAAAAYIANA7b8mtzSKvZ2" +
            "t5s/1d/B1gzpM+jKg/o7AKzEQ++qGwAAAAAAQH/r9gGoKBCd7gAgWQAAAAAGDBZGAtAdDAAAAAAABuxIAA9yhK7wIjAAAACAgTsM" +
            "YGGONyjDHQAAAACAgT8MoOCGACgPAFAmAAAAAAY8dPkwAAAAAACAQQQ3BDAAaCsASAsAAAAAjARgUAwAkOMAAAAAg3sogJHAIPL/" +
            "1xCFYj5j5j0AAAAASUVORK5CYII=";
        private static string EnsureLaptopMysteryScreenTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 160;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color bg = new Color(0.07f, 0.08f, 0.11f);
            Color topBar = new Color(0.13f, 0.15f, 0.20f);
            Color ytRed = new Color(0.88f, 0.12f, 0.14f);
            Color cyan = new Color(0.24f, 0.80f, 0.96f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = bg;
                    if (y > 140) c = topBar;
                    else if (y > 144 && y < 154 && x > 10 && x < 38) c = ytRed;
                    // Main video player viewport
                    else if (x > 12 && x < 178 && y > 36 && y < 132)
                    {
                        float n = (Mathf.PerlinNoise(x * 0.12f, y * 0.12f) - 0.5f) * 0.12f;
                        c = new Color(0.10f + n, 0.14f + n, 0.18f + n);
                        // Play triangle icon in center (oriented right ▶ on -Z facing screen)
                        int dx = 95 - x, dy = y - 84;
                        if (dx >= -10 && dx <= 14 && Mathf.Abs(dy) <= (14 - dx) * 0.65f) c = ytRed;
                    }
                    // Red progress bar under player
                    else if (x > 12 && x < 118 && y >= 31 && y <= 34) c = ytRed;
                    else if (x >= 118 && x < 178 && y >= 31 && y <= 34) c = new Color(0.32f, 0.34f, 0.38f);
                    // Right sidebar recommended mystery thumbnails
                    else if (x > 186 && x < 244 && ((y > 102 && y < 130) || (y > 68 && y < 96) || (y > 34 && y < 62)))
                    {
                        c = new Color(0.18f, 0.22f, 0.28f);
                    }
                    else if (x > 12 && x < 150 && y > 14 && y < 24 && (y % 5 > 1)) c = cyan;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        private static string EnsureBorderTerminalScreenTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color bg = new Color(0.03f, 0.08f, 0.11f);
            Color cyan = new Color(0.16f, 0.90f, 0.82f);
            Color amber = new Color(1.0f, 0.78f, 0.22f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = bg;
                    if (y % 4 == 0) c *= 0.85f; // Scanlines
                    if (y > 102 && y < 120 && x > 10 && x < 246) c = new Color(0.06f, 0.24f, 0.30f);
                    else if (y > 54 && y < 92 && x > 14 && x < 118 && ((x % 16) < 11) && ((y % 14) < 10)) c = cyan;
                    else if (y > 54 && y < 92 && x > 134 && x < 242 && ((y % 10) > 4)) c = amber;
                    else if (y > 16 && y < 40 && x > 14 && x < 242 && ((y % 8) > 3)) c = new Color(0.45f, 0.88f, 0.94f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        // =====================================================================
        // SEAMLESS PERIODIC NOISE & REMANENCIA NIVEL 0 ARCHITECTURAL TEXTURES
        // =====================================================================
        private static float PeriodicHash(int ix, int iy, int px, int py, int seed)
        {
            int x = ((ix % px) + px) % px;
            int y = ((iy % py) + py) % py;
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0x00FFFFFFu) / 16777215f;
        }

        private static float PeriodicValueNoise(float u, float v, int periodX, int periodY, int seed)
        {
            float fx = u * periodX;
            float fy = v * periodY;
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);

            float v00 = PeriodicHash(x0, y0, periodX, periodY, seed);
            float v10 = PeriodicHash(x0 + 1, y0, periodX, periodY, seed);
            float v01 = PeriodicHash(x0, y0 + 1, periodX, periodY, seed);
            float v11 = PeriodicHash(x0 + 1, y0 + 1, periodX, periodY, seed);

            float vx0 = Mathf.Lerp(v00, v10, tx);
            float vx1 = Mathf.Lerp(v01, v11, tx);
            return Mathf.Lerp(vx0, vx1, ty);
        }

        private static float PeriodicFbm(float u, float v, int basePeriodX, int basePeriodY, int octaves, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            int px = basePeriodX;
            int py = basePeriodY;
            for (int o = 0; o < octaves; o++)
            {
                sum += PeriodicValueNoise(u, v, px, py, seed + o * 97) * amp;
                norm += amp;
                amp *= 0.5f;
                px *= 2;
                py *= 2;
            }
            return sum / norm;
        }

        /// <summary>
        /// Re-authors T_Backrooms_YellowWallpaper.png (preserving filename & GUID) as unfinished
        /// poured-concrete hotel construction with formwork seams, tie-rod dimples, irregular
        /// weathered off-white plaster skim patches, and subtle lower-wall dust/moisture staining.
        /// </summary>
        private static string EnsureBackroomsWallpaperTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int sz = 512;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGB24, false);
            for (int y = 0; y < sz; y++)
            {
                float v = (float)y / sz;
                float lowerDust = y < 104 ? Mathf.Pow(1f - y / 104f, 1.5f) * 0.13f : 0f;
                bool formSeamH = (y % 128) < 3;
                bool formLipH = (y % 128) == 3 || (y % 128) == 4;

                for (int x = 0; x < sz; x++)
                {
                    float u = (float)x / sz;
                    float macro = PeriodicFbm(u, v, 4, 4, 4, 101);
                    float fine = PeriodicFbm(u, v, 24, 24, 3, 211) - 0.5f;
                    float streak = PeriodicFbm(u, v, 16, 3, 3, 307);

                    // Base raw unfinished poured concrete (dusty warm mineral gray)
                    Color concrete = new Color(
                        0.55f + (macro - 0.5f) * 0.10f + fine * 0.08f,
                        0.54f + (macro - 0.5f) * 0.10f + fine * 0.08f,
                        0.52f + (macro - 0.5f) * 0.09f + fine * 0.07f);

                    // Formwork board horizontal seams & subtle vertical shuttering joints
                    bool formSeamV = ((x + ((y / 128) % 2) * 128) % 256) < 2;
                    if (formSeamH || formSeamV)
                    {
                        concrete *= 0.84f;
                    }
                    else if (formLipH)
                    {
                        concrete *= 1.05f;
                    }

                    // Recessed concrete tie-rod pin dimples
                    int tx = (x % 128) - 64;
                    int ty = (y % 128) - 64;
                    int distSq = tx * tx + ty * ty;
                    if (distSq < 18)
                    {
                        concrete *= 0.68f;
                    }
                    else if (distSq < 34)
                    {
                        concrete *= 0.90f;
                    }

                    // Irregular troweled unfinished off-white plaster skim-coat patches
                    float plasterMask = PeriodicFbm(u, v, 3, 3, 4, 419);
                    float plasterBlend = Mathf.SmoothStep(0.55f, 0.64f, plasterMask);
                    if (plasterBlend > 0.001f)
                    {
                        float trowel = (PeriodicFbm(u, v, 12, 6, 3, 521) - 0.5f) * 0.07f;
                        Color plaster = new Color(
                            0.72f + trowel + fine * 0.04f,
                            0.70f + trowel + fine * 0.04f,
                            0.67f + trowel + fine * 0.04f);
                        // Faint dusty terracotta primer undertone along worn patch margins
                        float margin = plasterBlend * (1f - plasterBlend) * 4f;
                        plaster = Color.Lerp(plaster, new Color(0.64f, 0.56f, 0.50f), margin * 0.35f);
                        concrete = Color.Lerp(concrete, plaster, plasterBlend);
                    }

                    // Localized mineral seepage / vertical water stain & bottom dust gradient
                    float stain = Mathf.Clamp01((streak - 0.62f) * 2.4f) * (1f - v * 0.45f) * 0.14f;
                    float r = Mathf.Clamp01(concrete.r - lowerDust - stain * 0.92f);
                    float g = Mathf.Clamp01(concrete.g - lowerDust * 1.02f - stain);
                    float b = Mathf.Clamp01(concrete.b - lowerDust * 1.05f - stain * 1.06f);
                    tex.SetPixel(x, y, new Color(r, g, b));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        /// <summary>
        /// Generates T_Remanencia_Level0_PlasterWall.png: weathered off-white and muted faded terracotta
        /// northern Mexican stucco plaster interrupted mid-finish, exposing patches of raw cement blockwork.
        /// </summary>
        private static string EnsureRemanenciaPlasterWallTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int sz = 512;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGB24, false);
            for (int y = 0; y < sz; y++)
            {
                float v = (float)y / sz;
                float lowerDust = y < 100 ? Mathf.Pow(1f - y / 100f, 1.4f) * 0.14f : 0f;
                bool blockCourseH = (y % 48) < 3;

                for (int x = 0; x < sz; x++)
                {
                    float u = (float)x / sz;
                    float macro = PeriodicFbm(u, v, 4, 4, 4, 613);
                    float fine = PeriodicFbm(u, v, 28, 28, 3, 709) - 0.5f;
                    float wash = PeriodicFbm(u, v, 3, 5, 3, 811);

                    // Base weathered off-white plaster blended with muted faded terracotta stucco patches
                    Color offWhite = new Color(0.71f + fine * 0.06f, 0.69f + fine * 0.06f, 0.65f + fine * 0.05f);
                    Color fadedTerracotta = new Color(0.65f + fine * 0.05f, 0.55f + fine * 0.05f, 0.49f + fine * 0.05f);
                    float terraBlend = Mathf.SmoothStep(0.46f, 0.72f, wash) * 0.62f;
                    Color wallCol = Color.Lerp(offWhite, fadedTerracotta, terraBlend);

                    // Exposed unfinished concrete-block / raw cement patches where skim coat stopped
                    float rawPatch = Mathf.SmoothStep(0.40f, 0.31f, macro);
                    if (rawPatch > 0.001f)
                    {
                        bool blockJointV = ((x + ((y / 48) % 2) * 48) % 96) < 3;
                        float mortar = (blockCourseH || blockJointV) ? -0.07f : 0f;
                        Color rawBlock = new Color(
                            0.51f + mortar + fine * 0.09f,
                            0.50f + mortar + fine * 0.09f,
                            0.49f + mortar + fine * 0.08f);
                        wallCol = Color.Lerp(wallCol, rawBlock, rawPatch);
                    }

                    // Subtle damp streaks near upper/lower transitions
                    float drip = Mathf.Clamp01((PeriodicFbm(u, v, 14, 3, 3, 919) - 0.64f) * 2.2f) * 0.11f;
                    float r = Mathf.Clamp01(wallCol.r - lowerDust - drip * 0.90f);
                    float g = Mathf.Clamp01(wallCol.g - lowerDust * 1.03f - drip);
                    float b = Mathf.Clamp01(wallCol.b - lowerDust * 1.06f - drip * 1.05f);
                    tex.SetPixel(x, y, new Color(r, g, b));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        /// <summary>
        /// Generates T_Remanencia_Level0_ConcreteColumn.png: reinforced cast-concrete structural column
        /// with pour lift lines, corner formwork shading, darker cement patch repairs, and lower weathering.
        /// </summary>
        private static string EnsureRemanenciaConcreteColumnTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int sz = 512;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGB24, false);
            for (int y = 0; y < sz; y++)
            {
                float v = (float)y / sz;
                float lowerWeather = y < 128 ? Mathf.Pow(1f - y / 128f, 1.35f) * 0.16f : 0f;
                bool liftSeam = (y % 170) < 4;

                for (int x = 0; x < sz; x++)
                {
                    float u = (float)x / sz;
                    float macro = PeriodicFbm(u, v, 4, 5, 4, 1021);
                    float fine = PeriodicFbm(u, v, 32, 32, 3, 1117) - 0.5f;

                    // Cooler structural reinforced concrete gray
                    Color col = new Color(
                        0.49f + (macro - 0.5f) * 0.11f + fine * 0.09f,
                        0.495f + (macro - 0.5f) * 0.11f + fine * 0.09f,
                        0.49f + (macro - 0.5f) * 0.10f + fine * 0.08f);

                    // Vertical formwork edge bevels on column faces
                    if (x < 14 || x > sz - 15)
                    {
                        float edgeFactor = (x < 14) ? (1f - x / 14f) : (1f - (sz - 1 - x) / 14f);
                        col *= (1f - edgeFactor * 0.15f);
                    }

                    // Horizontal concrete pour lift lines & tie holes
                    if (liftSeam) col *= 0.80f;
                    int tx = (x % 256) - 128;
                    int ty = (y % 170) - 85;
                    if (tx * tx + ty * ty < 22) col *= 0.64f;

                    // Darker cement repair patches
                    float repairMask = PeriodicFbm(u, v, 5, 5, 3, 1223);
                    float repairBlend = Mathf.SmoothStep(0.65f, 0.72f, repairMask);
                    col = Color.Lerp(col, new Color(0.38f + fine * 0.05f, 0.385f + fine * 0.05f, 0.38f + fine * 0.05f), repairBlend * 0.85f);

                    // Small unfinished white-gray plaster smears
                    float plasterMask = PeriodicFbm(u, v, 4, 4, 3, 1327);
                    float plasterBlend = Mathf.SmoothStep(0.68f, 0.75f, plasterMask) * 0.55f;
                    col = Color.Lerp(col, new Color(0.66f, 0.65f, 0.62f), plasterBlend);

                    float r = Mathf.Clamp01(col.r - lowerWeather);
                    float g = Mathf.Clamp01(col.g - lowerWeather * 1.02f);
                    float b = Mathf.Clamp01(col.b - lowerWeather * 1.04f);
                    tex.SetPixel(x, y, new Color(r, g, b));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        /// <summary>
        /// Re-authors T_Backrooms_DampCarpet.png (preserving filename & GUID) as an unfinished
        /// poured-concrete hotel floor with expansion joints, trowel variation, fine cracks, dust,
        /// localized damp/repaired patches, and a subtle incomplete ceramic hotel tile remnant.
        /// </summary>
        private static string EnsureBackroomsCarpetTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int sz = 512;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGB24, false);
            for (int y = 0; y < sz; y++)
            {
                float v = (float)y / sz;
                bool expJointY = y < 3 || y >= sz - 2;
                for (int x = 0; x < sz; x++)
                {
                    float u = (float)x / sz;
                    bool expJointX = x < 3 || x >= sz - 2;

                    float macro = PeriodicFbm(u, v, 4, 4, 4, 1429);
                    float trowel = PeriodicFbm(u, v, 8, 8, 3, 1531) - 0.5f;
                    float aggregate = PeriodicFbm(u, v, 48, 48, 2, 1637) - 0.5f;

                    // Raw troweled poured concrete (balanced mineral gray for crisp walkability)
                    Color floorCol = new Color(
                        0.48f + (macro - 0.5f) * 0.12f + trowel * 0.06f + aggregate * 0.07f,
                        0.475f + (macro - 0.5f) * 0.12f + trowel * 0.06f + aggregate * 0.07f,
                        0.46f + (macro - 0.5f) * 0.11f + trowel * 0.055f + aggregate * 0.065f);

                    // Lighter dusty plaster/cement powder drifts
                    float dust = Mathf.SmoothStep(0.60f, 0.76f, PeriodicFbm(u, v, 5, 5, 3, 1741));
                    floorCol = Color.Lerp(floorCol, new Color(0.57f, 0.56f, 0.53f), dust * 0.55f);

                    // Localized darker damp or repaired concrete patches (restrained, never black)
                    float damp = Mathf.SmoothStep(0.64f, 0.76f, PeriodicFbm(u, v, 3, 3, 3, 1847));
                    floorCol *= (1f - damp * 0.22f);

                    // Fine shrinkage hairline crack ridge
                    float crackField = Mathf.Abs(PeriodicFbm(u, v, 6, 6, 4, 1951) - 0.5f);
                    if (crackField < 0.0085f && macro < 0.55f)
                    {
                        float crackStrength = 1f - (crackField / 0.0085f);
                        floorCol *= (1f - crackStrength * 0.34f);
                    }

                    // Subtle localized remnant cluster of unfinished muted aged hotel ceramic tiles (32x32 px each)
                    // Stair-stepped incomplete border showing where tile installation halted mid-construction
                    int tileCol = x / 32;
                    int tileRow = y / 32;
                    bool inTileRemnant =
                        (tileRow == 2 && tileCol >= 2 && tileCol <= 5) ||
                        (tileRow == 3 && tileCol >= 2 && tileCol <= 6) ||
                        (tileRow == 4 && tileCol >= 3 && tileCol <= 5) ||
                        (tileRow == 5 && tileCol >= 3 && tileCol <= 4);
                    if (inTileRemnant)
                    {
                        int lx = x % 32;
                        int ly = y % 32;
                        bool grout = lx < 2 || ly < 2;
                        if (grout)
                        {
                            floorCol = new Color(0.36f, 0.35f, 0.34f);
                        }
                        else
                        {
                            bool altTile = ((tileCol + tileRow) % 2) == 0;
                            float tileVar = (PeriodicHash(tileCol, tileRow, 16, 16, 2063) - 0.5f) * 0.05f;
                            Color ceramic = altTile
                                ? new Color(0.60f + tileVar + aggregate * 0.03f, 0.56f + tileVar + aggregate * 0.03f, 0.51f + tileVar + aggregate * 0.03f)
                                : new Color(0.56f + tileVar + aggregate * 0.03f, 0.53f + tileVar + aggregate * 0.03f, 0.49f + tileVar + aggregate * 0.03f);
                            // Dust & wear blending tiles naturally into surrounding slab
                            floorCol = Color.Lerp(ceramic, floorCol, 0.22f + dust * 0.30f);
                        }
                    }

                    // Concrete slab expansion-joint score lines
                    if (expJointX || expJointY)
                    {
                        floorCol *= 0.72f;
                    }

                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(floorCol.r),
                        Mathf.Clamp01(floorCol.g),
                        Mathf.Clamp01(floorCol.b)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        /// <summary>
        /// Re-authors T_Backrooms_CeilingGrid.png (preserving filename & GUID) as an exposed
        /// cast-concrete structural soffit with coffered beam transitions, plywood formwork seams,
        /// visible galvanized conduit runs, and subtle mineral water staining (zero office ceiling grid).
        /// </summary>
        private static string EnsureBackroomsCeilingGridTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int sz = 512;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGB24, false);
            for (int y = 0; y < sz; y++)
            {
                float v = (float)y / sz;
                bool beamEdgeY = y < 22 || y >= sz - 22;
                bool beamLipY = y == 22 || y == 23 || y == sz - 23 || y == sz - 24;
                bool formJointY = (y % 128) < 2;

                for (int x = 0; x < sz; x++)
                {
                    float u = (float)x / sz;
                    bool beamEdgeX = x < 24 || x >= sz - 24;
                    bool beamLipX = x == 24 || x == 25 || x == sz - 25 || x == sz - 26;
                    bool formJointX = (x % 256) < 2;

                    float macro = PeriodicFbm(u, v, 4, 4, 4, 2179);
                    float fine = PeriodicFbm(u, v, 32, 32, 3, 2281) - 0.5f;
                    float woodGrain = (PeriodicFbm(u, v, 32, 6, 2, 2389) - 0.5f) * 0.035f;

                    // Cool cast-concrete soffit base
                    Color soffit = new Color(
                        0.49f + (macro - 0.5f) * 0.10f + fine * 0.07f + woodGrain,
                        0.50f + (macro - 0.5f) * 0.10f + fine * 0.07f + woodGrain,
                        0.51f + (macro - 0.5f) * 0.10f + fine * 0.07f + woodGrain);

                    // Coffered structural concrete beam transitions along bay borders
                    if (beamEdgeX || beamEdgeY)
                    {
                        soffit *= 0.80f;
                    }
                    else if (beamLipX || beamLipY)
                    {
                        soffit *= 0.68f;
                    }
                    else if (formJointX || formJointY)
                    {
                        soffit *= 0.88f;
                    }

                    // Subtle mineral moisture seepage patches
                    float seepage = Mathf.SmoothStep(0.65f, 0.78f, PeriodicFbm(u, v, 4, 4, 3, 2477));
                    soffit *= (1f - seepage * 0.18f);

                    // Exposed galvanized steel electrical conduit runs & junction box along soffit
                    bool conduitX = y >= 210 && y <= 216;
                    bool conduitY = x >= 146 && x <= 152;
                    bool junctionBox = x >= 139 && x <= 159 && y >= 203 && y <= 223;
                    bool conduitShadow = (y >= 217 && y <= 219) || (x >= 153 && x <= 155);
                    if (junctionBox)
                    {
                        bool rim = x <= 141 || x >= 157 || y <= 205 || y >= 221;
                        soffit = rim ? new Color(0.22f, 0.23f, 0.25f) : new Color(0.32f, 0.34f, 0.36f);
                    }
                    else if (conduitX || conduitY)
                    {
                        bool strap = (conduitX && (x % 64) < 3) || (conduitY && (y % 64) < 3);
                        soffit = strap ? new Color(0.20f, 0.21f, 0.23f) : new Color(0.34f, 0.36f, 0.38f);
                    }
                    else if (conduitShadow)
                    {
                        soffit *= 0.76f;
                    }

                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(soffit.r),
                        Mathf.Clamp01(soffit.g),
                        Mathf.Clamp01(soffit.b)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            SetMat(go, mat);
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            return go;
        }

        private static void SetMat(GameObject go, Material mat)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }

        private static void AttachDesc(GameObject target, string id, string titleEs, string titleEn, string loreEs, string loreEn, Color accent)
        {
            var d = target.AddComponent<SecretContainmentArtifactDescriptor>();
            d.artifactId = id;
            d.titleEs = titleEs;
            d.titleEn = titleEn;
            d.loreEs = loreEs;
            d.loreEn = loreEn;
            d.accentColor = accent;
        }

        private static Shader FindLitShader() => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        private static Material CreateColorMat(string assetPath, Color color, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null) { mat = new Material(FindLitShader()); AssetDatabase.CreateAsset(mat, assetPath); }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTexturedMat(string assetPath, string texPath, Color tint, float smoothness, Vector2 tiling)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Material mat = CreateColorMat(assetPath, tint, smoothness, 0f);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", tiling); }
                if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", tex); mat.SetTextureScale("_MainTex", tiling); }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveTexturedMat(string assetPath, string texPath, Color baseTint, Color emissionTint)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Material mat = CreateTexturedMat(assetPath, texPath, baseTint, 0.35f, Vector2.one);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionTint);
            }
            if (tex != null && mat.HasProperty("_EmissionMap"))
            {
                mat.SetTexture("_EmissionMap", tex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveMat(string assetPath, Color baseColor, Color emissionColor)
        {
            Material mat = CreateColorMat(assetPath, baseColor, 0.35f, 0f);
            if (mat.HasProperty("_EmissionColor")) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emissionColor); }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureAlphaDecalTextureImporter(string assetPath)
        {
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.maxTextureSize = 512;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        private static void ConfigureHighDetailOrganicImporter(string assetPath)
        {
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.maxTextureSize = 512;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        private static Material CreateAlphaBlendedDecalMat(string assetPath, string texPath, Color tint, float smoothness, int renderQueue = 3000)
        {
            Material mat = CreateTexturedMat(assetPath, texPath, tint, smoothness, Vector2.one);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Off);
            if (mat.HasProperty("_BlendModePreserveSpecular")) mat.SetFloat("_BlendModePreserveSpecular", 0f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_EMISSION");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = renderQueue;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOpaqueTexturedMat(string assetPath, string texPath, Color tint, float smoothness)
        {
            Material mat = CreateTexturedMat(assetPath, texPath, tint, smoothness, Vector2.one);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Off);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 1f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.DisableKeyword("_EMISSION");
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = -1;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Editor verification utility: renders 4 actual URP PlayMode-equivalent camera views
        /// (with exact Remanencia Level 0 ambient light & exponential-squared fog) to PNG files
        /// without modifying or saving the scene.
        /// </summary>
        public static void RenderEcologyVerificationViews()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Could not open {ScenePath} for camera verification.");
            }

            string outDir = Environment.GetEnvironmentVariable("MVC_ECOLOGY_RENDER_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                outDir = Path.Combine(Path.GetTempPath(), "MVC_EcologyRenders");
            }
            Directory.CreateDirectory(outDir);

            AmbientMode prevAmbMode = RenderSettings.ambientMode;
            Color prevAmbLight = RenderSettings.ambientLight;
            bool prevFog = RenderSettings.fog;
            FogMode prevFogMode = RenderSettings.fogMode;
            Color prevFogColor = RenderSettings.fogColor;
            float prevFogDensity = RenderSettings.fogDensity;
            Material prevSkybox = RenderSettings.skybox;

            GameObject camGo = new GameObject("__TempEcologyVerifyCam__");
            RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Texture2D readTex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            try
            {
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = SecretBackroomsTransitionController.RemanenciaLevel0AmbientLight;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                RenderSettings.fogDensity = SecretBackroomsTransitionController.RemanenciaLevel0FogDensity;

                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                cam.fieldOfView = 60f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 60f;
                cam.targetTexture = rt;

                (string fileName, Vector3 pos, Vector3 lookAt)[] shots =
                {
                    ("verify_zoneB_maint.png",     new Vector3(-10.65f, BaseY + 1.42f, 22.12f), new Vector3( -8.72f, BaseY + 0.78f, 22.05f)),
                    ("verify_zoneC_utility.png",   new Vector3(-13.85f, BaseY + 1.42f, 20.30f), new Vector3(-15.70f, BaseY + 0.72f, 18.65f)),
                    ("verify_zoneA_courtyard.png", new Vector3( -2.85f, BaseY + 1.18f, 22.85f), new Vector3( -1.15f, BaseY + 0.32f, 21.75f)),
                    ("verify_zoneD_room110.png",   new Vector3( -8.35f, BaseY + 1.10f, 32.35f), new Vector3( -9.32f, BaseY + 0.35f, 33.54f))
                };

                foreach (var shot in shots)
                {
                    cam.transform.position = shot.pos;
                    cam.transform.LookAt(shot.lookAt, Vector3.up);
                    cam.Render();

                    RenderTexture.active = rt;
                    readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    readTex.Apply();
                    RenderTexture.active = null;

                    string fullFile = Path.Combine(outDir, shot.fileName);
                    File.WriteAllBytes(fullFile, readTex.EncodeToPNG());
                    Debug.Log($"[BackroomsLevel1Builder] Rendered camera verification view: {fullFile}");
                }
            }
            finally
            {
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(camGo);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(readTex);

                RenderSettings.skybox = prevSkybox;
                RenderSettings.ambientMode = prevAmbMode;
                RenderSettings.ambientLight = prevAmbLight;
                RenderSettings.fog = prevFog;
                RenderSettings.fogMode = prevFogMode;
                RenderSettings.fogColor = prevFogColor;
                RenderSettings.fogDensity = prevFogDensity;
            }
        }

        /// <summary>
        /// Read-only Editor camera verification utility for Implementation 07.8 (First Faunal Traces):
        /// renders medium-range and close-inspection URP views of Zones A, B, and C without modifying the scene.
        /// </summary>
        public static void RenderFaunalTracesVerificationViews()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Could not open {ScenePath} for 07.8 camera verification.");
            }

            string outDir = Environment.GetEnvironmentVariable("MVC_FAUNAL_RENDER_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                outDir = Path.Combine(Path.GetTempPath(), "MVC_FaunalRenders");
            }
            Directory.CreateDirectory(outDir);

            AmbientMode prevAmbMode = RenderSettings.ambientMode;
            Color prevAmbLight = RenderSettings.ambientLight;
            bool prevFog = RenderSettings.fog;
            FogMode prevFogMode = RenderSettings.fogMode;
            Color prevFogColor = RenderSettings.fogColor;
            float prevFogDensity = RenderSettings.fogDensity;
            Material prevSkybox = RenderSettings.skybox;

            GameObject camGo = new GameObject("__TempFaunalVerifyCam__");
            RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Texture2D readTex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            try
            {
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = SecretBackroomsTransitionController.RemanenciaLevel0AmbientLight;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                RenderSettings.fogDensity = SecretBackroomsTransitionController.RemanenciaLevel0FogDensity;

                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                cam.fieldOfView = 55f;
                cam.nearClipPlane = 0.03f;
                cam.farClipPlane = 60f;
                cam.targetTexture = rt;

                (string fileName, Vector3 pos, Vector3 lookAt)[] shots =
                {
                    ("verify_078_zoneA_courtyard_close.png", new Vector3(-1.82f, BaseY + 0.42f, 21.65f), new Vector3(-1.14f, BaseY + 0.06f, 21.84f)),
                    ("verify_078_zoneB_maint_wide.png",      new Vector3(-10.55f, BaseY + 1.38f, 22.15f), new Vector3(-8.72f, BaseY + 0.72f, 22.10f)),
                    ("verify_078_zoneB_maint_close.png",     new Vector3(-9.42f, BaseY + 0.56f, 21.88f), new Vector3(-8.74f, BaseY + 0.30f, 21.86f)),
                    ("verify_078_zoneC_utility_wide.png",    new Vector3(-14.00f, BaseY + 1.32f, 20.15f), new Vector3(-15.70f, BaseY + 0.58f, 18.65f)),
                    ("verify_078_zoneC_utility_close.png",   new Vector3(-15.05f, BaseY + 0.58f, 18.92f), new Vector3(-15.72f, BaseY + 0.28f, 18.54f))
                };

                foreach (var shot in shots)
                {
                    cam.transform.position = shot.pos;
                    cam.transform.LookAt(shot.lookAt, Vector3.up);
                    cam.Render();

                    RenderTexture.active = rt;
                    readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    readTex.Apply();
                    RenderTexture.active = null;

                    string fullFile = Path.Combine(outDir, shot.fileName);
                    File.WriteAllBytes(fullFile, readTex.EncodeToPNG());
                    Debug.Log($"[BackroomsLevel1Builder] Rendered 07.8 faunal verification view: {fullFile}");
                }
            }
            finally
            {
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(camGo);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(readTex);

                RenderSettings.skybox = prevSkybox;
                RenderSettings.ambientMode = prevAmbMode;
                RenderSettings.ambientLight = prevAmbLight;
                RenderSettings.fog = prevFog;
                RenderSettings.fogMode = prevFogMode;
                RenderSettings.fogColor = prevFogColor;
                RenderSettings.fogDensity = prevFogDensity;
            }
        }

        /// <summary>
        /// Focused runtime movement verification procedure for Implementation 07.9 (First Living Microfauna).
        /// Opens BackroomsLevel1Scene.unity read-only, steps BOTH live RemanenciaAmbientMicrofaunaController
        /// instances frame-by-frame (dt = 1/60s) with an approaching observer camera through the complete
        /// Concealed -> IdleWait -> Emerging -> Paused -> Retreating -> Cooldown cycle, verifies zero
        /// teleportation and exact concealment return, and renders keyframe URP evidence images without
        /// modifying or saving the scene.
        /// </summary>
        public static void VerifyAndCaptureMicrofaunaRuntimeCycle()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Could not open {ScenePath} for 07.9 runtime verification.");
            }

            string outDir = Environment.GetEnvironmentVariable("MVC_MICROFAUNA_RENDER_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                outDir = Path.Combine(Path.GetTempPath(), "MVC_MicrofaunaVerify");
            }
            Directory.CreateDirectory(outDir);

            Transform microRoot = GameObject.Find(HotelFirstLivingMicrofaunaRootName)?.transform;
            if (microRoot == null)
            {
                throw new InvalidOperationException($"Missing {HotelFirstLivingMicrofaunaRootName} in scene.");
            }

            var encounters = new (string name, Vector3 camPos, Vector3 camLookAt, Vector3 approachPos)[]
            {
                ("Microfauna_Utility_Encounter",
                    new Vector3(-15.32f, BaseY + 0.24f, 18.66f),
                    new Vector3(-15.64f, BaseY + 0.01f, 18.42f),
                    new Vector3(-14.20f, BaseY + 1.50f, 19.60f)),
                ("Microfauna_Maintenance_Encounter",
                    new Vector3(-9.18f, BaseY + 0.22f, 21.74f),
                    new Vector3(-8.82f, BaseY + 0.01f, 21.91f),
                    new Vector3(-10.10f, BaseY + 1.50f, 21.85f))
            };

            AmbientMode prevAmbMode = RenderSettings.ambientMode;
            Color prevAmbLight = RenderSettings.ambientLight;
            bool prevFog = RenderSettings.fog;
            FogMode prevFogMode = RenderSettings.fogMode;
            Color prevFogColor = RenderSettings.fogColor;
            float prevFogDensity = RenderSettings.fogDensity;
            Material prevSkybox = RenderSettings.skybox;

            GameObject camGo = new GameObject("__TempMicrofaunaVerifyCam__");
            RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Texture2D readTex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            try
            {
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = SecretBackroomsTransitionController.RemanenciaLevel0AmbientLight;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                RenderSettings.fogDensity = SecretBackroomsTransitionController.RemanenciaLevel0FogDensity;

                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                cam.fieldOfView = 50f;
                cam.nearClipPlane = 0.02f;
                cam.farClipPlane = 60f;
                cam.targetTexture = rt;

                void CaptureShot(string fileName, Vector3 pos, Vector3 lookAt)
                {
                    cam.transform.position = pos;
                    cam.transform.LookAt(lookAt, Vector3.up);
                    cam.Render();
                    RenderTexture.active = rt;
                    readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    readTex.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(outDir, fileName), readTex.EncodeToPNG());
                }

                const float dt = 1f / 60f;
                foreach (var enc in encounters)
                {
                    Transform tf = microRoot.Find(enc.name);
                    var ctrl = tf != null ? tf.GetComponent<RemanenciaAmbientMicrofaunaController>() : null;
                    if (ctrl == null) throw new InvalidOperationException($"Missing controller on {enc.name}.");

                    ctrl.ResetToConcealedState();
                    Vector3 startPos = tf.position;
                    CaptureShot($"verify_079_{enc.name}_01_concealed.png", enc.camPos, enc.camLookAt);

                    bool sawIdle = false, sawEmerging = false, sawPaused = false, sawRetreating = false, sawCooldown = false;
                    bool capturedPaused = false;
                    float maxFrameStep = 0f;
                    float maxExcursion = 0f;
                    Vector3 prevPos = tf.position;
                    float elapsed = 0f;

                    // Step 600 frames (10.0 s) with observer within activationRadius
                    for (int frame = 0; frame < 600; frame++)
                    {
                        ctrl.StepSimulation(dt, enc.approachPos, hasObserver: true);
                        elapsed += dt;

                        float stepDist = Vector3.Distance(prevPos, tf.position);
                        if (stepDist > maxFrameStep) maxFrameStep = stepDist;
                        prevPos = tf.position;

                        float exc = Vector3.Distance(startPos, tf.position);
                        if (exc > maxExcursion) maxExcursion = exc;

                        switch (ctrl.CurrentState)
                        {
                            case RemanenciaAmbientMicrofaunaController.MicrofaunaState.IdleWait: sawIdle = true; break;
                            case RemanenciaAmbientMicrofaunaController.MicrofaunaState.Emerging: sawEmerging = true; break;
                            case RemanenciaAmbientMicrofaunaController.MicrofaunaState.Paused:
                                sawPaused = true;
                                if (!capturedPaused)
                                {
                                    CaptureShot($"verify_079_{enc.name}_02_emerged_paused.png", enc.camPos, enc.camLookAt);
                                    capturedPaused = true;
                                }
                                break;
                            case RemanenciaAmbientMicrofaunaController.MicrofaunaState.Retreating: sawRetreating = true; break;
                            case RemanenciaAmbientMicrofaunaController.MicrofaunaState.Cooldown: sawCooldown = true; break;
                        }
                        if (sawCooldown) break;
                    }

                    CaptureShot($"verify_079_{enc.name}_03_retreated.png", enc.camPos, enc.camLookAt);
                    float endOffset = Vector3.Distance(startPos, tf.position);
                    Debug.Log($"[MicrofaunaRuntimeVerify] {enc.name}: elapsed={elapsed:F2}s states=(Idle:{sawIdle},Emerge:{sawEmerging},Pause:{sawPaused},Retreat:{sawRetreating},Cooldown:{sawCooldown}) pathLen={ctrl.TotalPathLength:F3}m maxExcursion={maxExcursion:F3}m maxFrameStep={maxFrameStep:F4}m endReturnErr={endOffset:F5}m");

                    if (!sawIdle || !sawEmerging || !sawPaused || !sawRetreating || !sawCooldown || endOffset > 0.002f || maxFrameStep > 0.005f)
                    {
                        throw new InvalidOperationException($"Runtime cycle verification failed for {enc.name}.");
                    }
                    ctrl.ResetToConcealedState();
                }
            }
            finally
            {
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(camGo);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(readTex);

                RenderSettings.skybox = prevSkybox;
                RenderSettings.ambientMode = prevAmbMode;
                RenderSettings.ambientLight = prevAmbLight;
                RenderSettings.fog = prevFog;
                RenderSettings.fogMode = prevFogMode;
                RenderSettings.fogColor = prevFogColor;
                RenderSettings.fogDensity = prevFogDensity;
            }
        }

        /// <summary>
        /// Read-only Editor camera verification utility for Implementation 07.11 (Room 111-B: The Impossible East Wing).
        /// Renders the 7 required architectural verification views (plus close-up of the 111-B plaque) with exact
        /// Remanencia Level 0 ambient light & fog without modifying or saving the scene.
        /// </summary>
        public static void RenderRoom111BVerificationViews()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Could not open {ScenePath} for 07.11 camera verification.");
            }

            string outDir = Environment.GetEnvironmentVariable("MVC_ROOM111B_RENDER_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                outDir = Path.Combine(Path.GetTempPath(), "MVC_Room111BRenders");
            }
            Directory.CreateDirectory(outDir);

            AmbientMode prevAmbMode = RenderSettings.ambientMode;
            Color prevAmbLight = RenderSettings.ambientLight;
            bool prevFog = RenderSettings.fog;
            FogMode prevFogMode = RenderSettings.fogMode;
            Color prevFogColor = RenderSettings.fogColor;
            float prevFogDensity = RenderSettings.fogDensity;
            Material prevSkybox = RenderSettings.skybox;

            GameObject camGo = new GameObject("__TempRoom111BVerifyCam__");
            RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Texture2D readTex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            try
            {
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = SecretBackroomsTransitionController.RemanenciaLevel0AmbientLight;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                RenderSettings.fogDensity = SecretBackroomsTransitionController.RemanenciaLevel0FogDensity;

                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                cam.fieldOfView = 62f;
                cam.nearClipPlane = 0.04f;
                cam.farClipPlane = 60f;
                cam.targetTexture = rt;

                (string fileName, Vector3 pos, Vector3 lookAt)[] shots =
                {
                    ("verify_0711_01_corridor_approach.png",        new Vector3( 8.50f, BaseY + 1.60f, 27.45f), new Vector3(16.00f, BaseY + 1.42f, 27.45f)),
                    ("verify_0711_02_apparent_dead_end.png",        new Vector3(12.40f, BaseY + 1.60f, 27.60f), new Vector3(17.20f, BaseY + 1.38f, 27.55f)),
                    ("verify_0711_03_concealed_opening_closeup.png",new Vector3(16.25f, BaseY + 1.54f, 27.68f), new Vector3(16.88f, BaseY + 1.28f, 24.40f)),
                    ("verify_0711_04_east_corridor_interior.png",   new Vector3(16.80f, BaseY + 1.58f, 25.60f), new Vector3(18.10f, BaseY + 1.32f, 22.10f)),
                    ("verify_0711_05_room111b_doorway.png",         new Vector3(17.10f, BaseY + 1.58f, 22.95f), new Vector3(19.01f, BaseY + 1.45f, 22.90f)),
                    ("verify_0711_06_room111b_interior_plaque.png", new Vector3(19.65f, BaseY + 1.58f, 22.40f), new Vector3(24.40f, BaseY + 1.35f, 22.40f)),
                    ("verify_0711_07_return_connection.png",        new Vector3(17.25f, BaseY + 1.58f, 23.60f), new Vector3(16.55f, BaseY + 1.40f, 27.60f)),
                    ("verify_0711_08_plaque_111b_closeup.png",      new Vector3(18.15f, BaseY + 1.58f, 23.45f), new Vector3(18.89f, BaseY + 1.58f, 23.45f))
                };

                foreach (var shot in shots)
                {
                    cam.transform.position = shot.pos;
                    cam.transform.LookAt(shot.lookAt, Vector3.up);
                    cam.Render();

                    RenderTexture.active = rt;
                    readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    readTex.Apply();
                    RenderTexture.active = null;

                    string fullFile = Path.Combine(outDir, shot.fileName);
                    File.WriteAllBytes(fullFile, readTex.EncodeToPNG());
                    Debug.Log($"[BackroomsLevel1Builder] Rendered 07.11 Room 111-B verification view: {fullFile}");
                }
            }
            finally
            {
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(camGo);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(readTex);

                RenderSettings.skybox = prevSkybox;
                RenderSettings.ambientMode = prevAmbMode;
                RenderSettings.ambientLight = prevAmbLight;
                RenderSettings.fog = prevFog;
                RenderSettings.fogMode = prevFogMode;
                RenderSettings.fogColor = prevFogColor;
                RenderSettings.fogDensity = prevFogDensity;
            }
        }

        /// <summary>
        /// Read-only Editor camera verification utility for Implementation 07.12.
        /// </summary>
        public static void RenderRoom111BInteriorAndThresholdViews()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Could not open {ScenePath} for 07.12 camera verification.");
            }

            string outDir = Environment.GetEnvironmentVariable("MVC_ROOM111B_0712_RENDER_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                outDir = Path.Combine(Path.GetTempPath(), "MVC_Room111B_0712_Renders");
            }
            Directory.CreateDirectory(outDir);

            AmbientMode prevAmbMode = RenderSettings.ambientMode;
            Color prevAmbLight = RenderSettings.ambientLight;
            bool prevFog = RenderSettings.fog;
            FogMode prevFogMode = RenderSettings.fogMode;
            Color prevFogColor = RenderSettings.fogColor;
            float prevFogDensity = RenderSettings.fogDensity;
            Material prevSkybox = RenderSettings.skybox;

            GameObject camGo = new GameObject("__TempRoom111B0712VerifyCam__");
            RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Texture2D readTex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            try
            {
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = SecretBackroomsTransitionController.RemanenciaLevel0AmbientLight;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                RenderSettings.fogDensity = SecretBackroomsTransitionController.RemanenciaLevel0FogDensity;

                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                cam.fieldOfView = 62f;
                cam.nearClipPlane = 0.04f;
                cam.farClipPlane = 60f;
                cam.targetTexture = rt;

                (string fileName, Vector3 pos, Vector3 lookAt)[] shots =
                {
                    ("verify_0712_01_public_directory_107_110.png", new Vector3( 9.40f, BaseY + 1.62f, 27.25f), new Vector3( 9.40f, BaseY + 1.62f, 28.68f)),
                    ("verify_0712_02_room111b_from_doorway.png",    new Vector3(19.35f, BaseY + 1.56f, 22.40f), new Vector3(23.80f, BaseY + 1.15f, 22.10f)),
                    ("verify_0712_03_room111b_bed_and_south.png",   new Vector3(23.20f, BaseY + 1.55f, 23.60f), new Vector3(21.10f, BaseY + 0.72f, 20.60f)),
                    ("verify_0712_04_room111b_desk_wardrobe.png",   new Vector3(23.10f, BaseY + 1.52f, 21.15f), new Vector3(20.60f, BaseY + 1.05f, 24.45f)),
                    ("verify_0712_05_threshold_of_trust.png",       new Vector3(21.40f, BaseY + 1.50f, 22.40f), new Vector3(24.48f, BaseY + 1.12f, 22.40f)),
                    ("verify_0712_06_interior_hotel_entrance.png",  new Vector3(17.50f, BaseY + 1.52f,  8.80f), new Vector3(19.82f, BaseY + 1.25f,  8.80f))
                };

                foreach (var shot in shots)
                {
                    cam.transform.position = shot.pos;
                    cam.transform.LookAt(shot.lookAt, Vector3.up);
                    cam.Render();

                    RenderTexture.active = rt;
                    readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    readTex.Apply();
                    RenderTexture.active = null;

                    string fullFile = Path.Combine(outDir, shot.fileName);
                    File.WriteAllBytes(fullFile, readTex.EncodeToPNG());
                    Debug.Log($"[BackroomsLevel1Builder] Rendered 07.12 verification view: {fullFile}");
                }
            }
            finally
            {
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(camGo);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(readTex);

                RenderSettings.skybox = prevSkybox;
                RenderSettings.ambientMode = prevAmbMode;
                RenderSettings.ambientLight = prevAmbLight;
                RenderSettings.fog = prevFog;
                RenderSettings.fogMode = prevFogMode;
                RenderSettings.fogColor = prevFogColor;
                RenderSettings.fogDensity = prevFogDensity;
            }
        }
    }
}
