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
        public const string ElevatorDoorBrushedTexPath = "Assets/Textures/Environment/T_Remanencia_ElevatorDoor_BrushedSteel.png";
        public const string ElevatorIndicatorActiveTexPath = "Assets/Textures/Environment/T_Remanencia_ElevatorIndicator_Bay1_PB.png";
        public const string ElevatorIndicatorActiveMatPath = "Assets/Settings/Remanencia_ElevatorIndicator_Active.mat";
        public const string ElevatorIndicatorSinServicioTexPath = "Assets/Textures/Environment/T_Remanencia_ElevatorIndicator_SinServicio.png";
        public const string ElevatorIndicatorSinServicioMatPath = "Assets/Settings/Remanencia_ElevatorIndicator_SinServicio.mat";
        public const string ElevatorIndicatorNoServiceTexPath = "Assets/Textures/Environment/T_Remanencia_ElevatorIndicator_NoService.png";
        public const string ElevatorIndicatorNoServiceMatPath = "Assets/Settings/Remanencia_ElevatorIndicator_NoService.mat";
        public const string ElevatorCallButtonLitMatPath = "Assets/Settings/Remanencia_ElevatorCallButton_Lit.mat";
        public const string ElevatorHazardStripeTexPath = "Assets/Textures/Environment/T_Remanencia_ElevatorHazardStripe.png";
        public const string ElevatorHazardStripeMatPath = "Assets/Settings/Remanencia_ElevatorHazardStripe.mat";
        public const string ElevatorPitStainTexPath = "Assets/Textures/Environment/T_Remanencia_ElevatorPitStain.png";
        public const string ElevatorPitStainMatPath = "Assets/Settings/Remanencia_ElevatorPitStain.mat";
        public const string FireExtinguisherSignTexPath = "Assets/Textures/Environment/T_Backrooms_FireExtinguisherSign.png";
        public const string FireExtinguisherSignMatPath = "Assets/Settings/Backrooms_FireExtinguisherSign.mat";
        public const string DampStainFloorPoolTexPath = "Assets/Textures/Environment/T_Remanencia_DampStain_FloorPool.png";
        public const string DampStainFloorPoolMatPath = "Assets/Settings/Remanencia_DampStain_FloorPool.mat";
        public const string DampStainWallRunoffTexPath = "Assets/Textures/Environment/T_Remanencia_DampStain_WallRunoff.png";
        public const string DampStainWallRunoffMatPath = "Assets/Settings/Remanencia_DampStain_WallRunoff.mat";
        public const string DampStainSeepageTexPath = "Assets/Textures/Environment/T_Remanencia_DampStain_Seepage.png";
        public const string DampStainSeepageMatPath = "Assets/Settings/Remanencia_DampStain_Seepage.mat";
        public const string SignGuestRoomsMatPath = "Assets/Settings/Remanencia_Sign_GuestRooms.mat";
        public const string SignGuestRoomsFacesMatPath = "Assets/Settings/Remanencia_Sign_GuestRoomsFaces.mat";
        public const string SignServiceMatPath = "Assets/Settings/Remanencia_Sign_Service.mat";
        public const string SignMaintenanceMatPath = "Assets/Settings/Remanencia_Sign_Maintenance.mat";
        public const string UmbralFrontPageTexPath = "Assets/Textures/Environment/T_Backrooms_UmbralFronterizo_FrontPage.png";
        public const string UmbralFrontPageMatPath = "Assets/Settings/Backrooms_UmbralFronterizo.mat";
        public const string UmbralPaperMatPath = "Assets/Settings/Backrooms_UmbralPaper.mat";

        // Reception ambience pilot (A1–A5 + C1–C4, approved 2026-11-30): graffiti artwork
        // (PIL-generated, embedded as base64) + procedural decal/material paths.
        public const string ReceptionGraffitiTexPath = "Assets/Textures/Environment/T_Backrooms_ReceptionGraffiti.png";
        public const string ReceptionGraffitiMatPath = "Assets/Settings/Backrooms_ReceptionGraffiti.mat";
        // Error audit (2026-11-30): the old extinguisher was a floating red prism —
        // rebuilt as a real extinguisher (cylinder, hose, handle, gauge, label).
        public const string ExtinguisherLabelTexPath = "Assets/Textures/Environment/T_Backrooms_FireExtinguisherLabel.png";
        public const string ExtinguisherLabelMatPath = "Assets/Settings/Backrooms_FireExtinguisherLabel.mat";
        public const string FireExtinguisherRedMatPath = "Assets/Settings/Backrooms_FireExtinguisherRed.mat";
        public const string FireExtinguisherHoseMatPath = "Assets/Settings/Backrooms_FireExtinguisherHose.mat";
        public const string FireExtinguisherSteelMatPath = "Assets/Settings/Backrooms_FireExtinguisherSteel.mat";
        public const string FireExtinguisherBrassMatPath = "Assets/Settings/Backrooms_FireExtinguisherBrass.mat";
        public const string FireExtinguisherGaugeMatPath = "Assets/Settings/Backrooms_FireExtinguisherGauge.mat";
        public const string PilotFeatherMassTexPath = "Assets/Textures/Environment/T_Backrooms_PilotFeatherMass.png";
        public const string PilotFeatherMassMatPath = "Assets/Settings/Backrooms_PilotFeatherMass.mat";
        public const string PilotInsulationMatPath = "Assets/Settings/Backrooms_PilotInsulation.mat";
        public const string PilotTennisBallMatPath = "Assets/Settings/Backrooms_PilotTennisBall.mat";
        // C1 (corrected 2026-11-30): procedural soft dust-dot texture + explicit particle material.
        public const string PilotDustDotTexPath = "Assets/Textures/Environment/T_Backrooms_PilotDustDot.png";
        public const string PilotDustMatPath = "Assets/Settings/Backrooms_PilotDust.mat";
        // A4: uniform ambient light multiplier for the pilot (1.0 = current scene default).
        public const float ReceptionAmbienceAmbientIntensity = 0.8f;
        // C1 (corrected 2026-11-30): dust falls in small bursts every few seconds, never a continuous stream.
        public const float PilotDustBurstInterval = 4.5f;
        public const int PilotDustMaxParticles = 12;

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

        private enum FixtureCondition
        {
            Steady,
            BallastFlicker,
            ShortCircuit,
            DeadTube,
            EmptyHolder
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
            public Material SignGuestRoomsFaces;
            public Material SignService;
            public Material SignMaintenance;
            public Material ElevatorIndicatorActive;
            public Material[] ElevatorFloorIndicators; // Index 0..4 -> PB, 1, 2, 3, 4 (5 total floors)
            public Material ElevatorIndicatorSinServicio;
            public Material ElevatorIndicatorNoService;
            public Material ElevatorCallButtonLit;
            public Material ElevatorHazardStripe;
            public Material ElevatorPitStain;
        }

        // Abandoned-hotel lighting redesign (2026-12-01):
        // 4 coherent fixture states (Steady, BallastFlicker, ShortCircuit, DeadTube, EmptyHolder),
        // localized Point Light ranges (6.8..7.8m) & ~35% overall dimming, freeing 4 Point Lights
        // (#6, #10, #17, #21) to illuminate North Wing Maintenance, NW Staircase, 1st-Floor Gallery & Upper Elevators
        // while maintaining the exact 16-fixture-light / 18-total-light (0 shadow) VRAM budget.
        private static readonly (float x, float z, FixtureCondition condition, bool spawnLight, float intensity, float range, IndustrialFixtureStyle style)[] CanonicalFixtures = new[]
        {
            // North Row (Z = +8.8m)
            ( 16.5f,  8.8f, FixtureCondition.Steady,         true,  0.96f, 7.8f, IndustrialFixtureStyle.LinearStrip),  // 0: NE Arrival Vestibule (wayfinding anchor)
            ( 10.2f,  8.8f, FixtureCondition.DeadTube,       false, 0.00f, 0.0f, IndustrialFixtureStyle.LinearStrip),  // 1: NE Baffle Corridor (dead tube since pilot A4 — FluorOff)
            (  4.65f, 6.80f, FixtureCondition.Steady,        true,  1.04f, 7.6f, IndustrialFixtureStyle.CagedUtility), // 2: Elevator Waiting Lobby (warm work light on Bay 1 & Bay 2)
            ( -5.2f,  8.8f, FixtureCondition.ShortCircuit,   true,  0.88f, 7.2f, IndustrialFixtureStyle.HoodedStrip),  // 3: N-Center Room (intermittent short-circuiting tube)
            (-11.0f,  8.8f, FixtureCondition.DeadTube,       false, 0.00f, 0.0f, IndustrialFixtureStyle.LinearStrip),  // 4: Dead tube before NW Vault
            (-16.5f,  8.6f, FixtureCondition.BallastFlicker, true,  0.92f, 7.4f, IndustrialFixtureStyle.HoodedStrip),  // 5: NW Level-Omega Vault Safe Room (unstable ballast)

            // Upper-Central Row (Z = +2.8m)
            ( 16.5f,  2.2f, FixtureCondition.EmptyHolder,    false, 0.00f, 0.0f, IndustrialFixtureStyle.LinearStrip),  // 6: East Corridor (stripped empty lamp holder; light reassigned)
            ( 12.5f,  2.2f, FixtureCondition.BallastFlicker, false, 0.00f, 0.0f, IndustrialFixtureStyle.HoodedStrip),  // 7: FM Radio Hall strip (emissive-only ballast flicker)
            (  5.5f,  2.8f, FixtureCondition.Steady,         true,  0.94f, 7.6f, IndustrialFixtureStyle.LinearStrip),  // 8: Central Pillared Hall East (reception/corridor anchor)
            ( -1.5f,  2.8f, FixtureCondition.ShortCircuit,   true,  0.90f, 7.4f, IndustrialFixtureStyle.LinearStrip),  // 9: Central Pillared Hall Center (intermittent short-circuit)
            ( -8.5f,  2.8f, FixtureCondition.DeadTube,       false, 0.00f, 0.0f, IndustrialFixtureStyle.LinearStrip),  // 10: Central Pillared Hall West (dead tube; light reassigned)
            (-15.5f,  2.4f, FixtureCondition.EmptyHolder,    false, 0.00f, 0.0f, IndustrialFixtureStyle.LinearStrip),  // 11: West Corridor (stripped empty lamp holder)

            // Lower-Central Row (Z = -2.4m)
            ( 17.5f, -2.4f, FixtureCondition.DeadTube,       false, 0.00f, 0.0f, IndustrialFixtureStyle.HoodedStrip),  // 12: Far East Corridor (dead tube)
            (  7.2f, -2.6f, FixtureCondition.Steady,         true,  0.92f, 7.2f, IndustrialFixtureStyle.CagedUtility), // 13: Lone Workstation Recess (warm work light)
            (  0.5f, -2.2f, FixtureCondition.Steady,         true,  0.88f, 7.2f, IndustrialFixtureStyle.LinearStrip),  // 14: Central-South Hall (wayfinding pool)
            ( -6.8f, -2.4f, FixtureCondition.BallastFlicker, true,  0.86f, 7.2f, IndustrialFixtureStyle.HoodedStrip),  // 15: West-Central Hall (unstable ballast)
            (-14.5f, -1.6f, FixtureCondition.Steady,         true,  0.80f, 6.8f, IndustrialFixtureStyle.CagedUtility), // 16: West Signal Monitor Niche (dim warm work light)

            // South Row (Z = -8.4m)
            ( 15.5f, -8.4f, FixtureCondition.EmptyHolder,    false, 0.00f, 0.0f, IndustrialFixtureStyle.CagedUtility), // 17: SE Corridor (empty wire cage & socket, missing bulb; light reassigned)
            ( 11.2f, -8.4f, FixtureCondition.DeadTube,       false, 0.00f, 0.0f, IndustrialFixtureStyle.LinearStrip),  // 18: Dead tube between SE & S-Center
            (  4.0f, -8.4f, FixtureCondition.Steady,         true,  0.98f, 7.6f, IndustrialFixtureStyle.HoodedStrip),  // 19: S-Center Evidence Corkboard (readable anchor)
            ( -3.5f, -8.4f, FixtureCondition.EmptyHolder,    false, 0.00f, 0.0f, IndustrialFixtureStyle.LinearStrip),  // 20: South Labyrinth East (stripped empty lamp holder)
            ( -9.5f, -8.4f, FixtureCondition.DeadTube,       false, 0.00f, 0.0f, IndustrialFixtureStyle.CagedUtility), // 21: SW Labyrinth (dead caged bulb; light reassigned)
            (-16.5f, -8.2f, FixtureCondition.ShortCircuit,   true,  0.68f, 6.8f, IndustrialFixtureStyle.CagedUtility), // 22: Far SW Dimensional Passage Chamber (eerie short-circuiting warm bulb)
            (-16.5f, -5.2f, FixtureCondition.EmptyHolder,    false, 0.00f, 0.0f, IndustrialFixtureStyle.LinearStrip),  // 23: Portal Threshold (stripped empty lamp holder)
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
                SignElevatorsEs, SignElevatorsEn, darkBronzeStyle: true, weatheredIncomplete: true, fadeLastChar: false);
            string signElevNoticeTex = EnsureElevatorOutOfServiceSignTexture(
                "Assets/Textures/Environment/T_Remanencia_Sign_ElevatorNotice.png", 384, 144,
                SignElevatorNoticeEs, SignElevatorNoticeEn);
            string elevatorDoorTex = EnsureBrushedElevatorSteelTexture(ElevatorDoorBrushedTexPath);
            string[] floorLabels = { "PB", "1", "2", "3", "4" };
            string[] floorIndTexPaths = new string[floorLabels.Length];
            for (int f = 0; f < floorLabels.Length; f++)
            {
                string texPath = f == 0
                    ? ElevatorIndicatorActiveTexPath
                    : $"Assets/Textures/Environment/T_Remanencia_ElevatorIndicator_Floor_{floorLabels[f]}.png";
                floorIndTexPaths[f] = EnsureElevatorIndicatorTextTexture(texPath, floorLabels[f], redAlertStyle: false);
            }
            string sinServicioTex = EnsureElevatorIndicatorTextTexture(ElevatorIndicatorSinServicioTexPath, "SIN SERVICIO", redAlertStyle: true);
            string noServiceTex = EnsureElevatorIndicatorTextTexture(ElevatorIndicatorNoServiceTexPath, "NO SERVICE", redAlertStyle: true);
            string elevHazardTex = EnsureElevatorHazardStripeTexture(ElevatorHazardStripeTexPath);
            string elevPitStainTex = EnsureElevatorPitStainTexture(ElevatorPitStainTexPath);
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
            ConfigureSignTextureImporter(elevatorDoorTex);
            for (int f = 0; f < floorIndTexPaths.Length; f++)
            {
                ConfigureSignTextureImporter(floorIndTexPaths[f]);
            }
            ConfigureSignTextureImporter(sinServicioTex);
            ConfigureSignTextureImporter(noServiceTex);
            ConfigureArchitecturalTextureImporter(elevHazardTex);
            if (AssetImporter.GetAtPath(elevPitStainTex) is TextureImporter pitImp)
            {
                bool pitChanged = false;
                if (pitImp.wrapMode != TextureWrapMode.Clamp) { pitImp.wrapMode = TextureWrapMode.Clamp; pitChanged = true; }
                if (!pitImp.alphaIsTransparency) { pitImp.alphaIsTransparency = true; pitChanged = true; }
                if (pitImp.maxTextureSize != 256) { pitImp.maxTextureSize = 256; pitChanged = true; }
                if (pitChanged) pitImp.SaveAndReimport();
            }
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

            Material elevatorDoorMetalMat = CreateTexturedMat(
                ElevatorDoorMetalMatPath, elevatorDoorTex, new Color(0.76f, 0.78f, 0.80f), 0.34f, Vector2.one);
            if (elevatorDoorMetalMat.HasProperty("_Metallic")) elevatorDoorMetalMat.SetFloat("_Metallic", 0.44f);
            EditorUtility.SetDirty(elevatorDoorMetalMat);

            Material[] floorIndicatorMats = new Material[floorLabels.Length];
            for (int f = 0; f < floorLabels.Length; f++)
            {
                string matPath = f == 0
                    ? ElevatorIndicatorActiveMatPath
                    : $"Assets/Settings/Remanencia_ElevatorIndicator_Floor_{floorLabels[f]}.mat";
                floorIndicatorMats[f] = CreateEmissiveTexturedMat(
                    matPath, floorIndTexPaths[f], Color.white, new Color(0.96f, 0.64f, 0.24f) * 1.45f);
            }
            Material sinServicioMat = CreateEmissiveTexturedMat(
                ElevatorIndicatorSinServicioMatPath, sinServicioTex, Color.white, new Color(0.95f, 0.24f, 0.16f) * 1.40f);
            Material noServiceMat = CreateEmissiveTexturedMat(
                ElevatorIndicatorNoServiceMatPath, noServiceTex, Color.white, new Color(0.95f, 0.24f, 0.16f) * 1.40f);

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
                IndustrialMetal = CreateColorMat(IndustrialMetalMatPath, new Color(0.26f, 0.27f, 0.28f), 0.24f, 0.48f),
                CeilingVoid = CreateColorMat(CeilingVoidMatPath, new Color(0.05f, 0.055f, 0.06f), 0.08f, 0.0f),
                ElevatorDoorMetal = elevatorDoorMetalMat,
                LightwellDiffuser = CreateEmissiveMat(LightwellDiffuserMatPath, new Color(0.58f, 0.63f, 0.68f), new Color(0.32f, 0.36f, 0.41f) * 1.15f),
                RoomPlaqueMats = plaqueMats,
                PipeCopperRust = CreateColorMat(PipeCopperRustMatPath, new Color(0.38f, 0.25f, 0.19f), 0.34f, 0.58f),
                UnfinishedWoodDoor = CreateColorMat(UnfinishedWoodDoorMatPath, new Color(0.56f, 0.48f, 0.39f), 0.18f, 0.0f),
                AgedCeramicPatch = CreateColorMat(AgedCeramicPatchMatPath, new Color(0.64f, 0.60f, 0.55f), 0.32f, 0.0f),
                SignHotelName = CreateTexturedMat(SignHotelNameMatPath, signHotelTex, Color.white, 0.26f, Vector2.one),
                SignReception = CreateTexturedMat(SignReceptionMatPath, signReceptionTex, Color.white, 0.26f, Vector2.one),
                SignElevators = CreateTexturedMat(SignElevatorsMatPath, signElevatorsTex, Color.white, 0.26f, Vector2.one),
                SignElevatorNotice = CreateTexturedMat(SignElevatorNoticeMatPath, signElevNoticeTex, Color.white, 0.24f, Vector2.one),
                SignGuestRooms = CreateTexturedMat(SignGuestRoomsMatPath, signGuestRoomsTex, Color.white, 0.30f, Vector2.one),
                SignGuestRoomsFaces = CreateTexturedMat(SignGuestRoomsFacesMatPath, signGuestRoomsTex, Color.white, 0.30f, Vector2.one),
                SignService = CreateTexturedMat(SignServiceMatPath, signServiceTex, Color.white, 0.24f, Vector2.one),
                SignMaintenance = CreateTexturedMat(SignMaintenanceMatPath, signMaintTex, Color.white, 0.24f, Vector2.one),
                ElevatorIndicatorActive = floorIndicatorMats[0],
                ElevatorFloorIndicators = floorIndicatorMats,
                ElevatorIndicatorSinServicio = sinServicioMat,
                ElevatorIndicatorNoService = noServiceMat,
                ElevatorCallButtonLit = CreateEmissiveMat(
                    ElevatorCallButtonLitMatPath, new Color(0.95f, 0.72f, 0.34f), new Color(0.96f, 0.62f, 0.20f) * 1.35f),
                ElevatorHazardStripe = CreateTexturedMat(ElevatorHazardStripeMatPath, elevHazardTex, Color.white, 0.18f, new Vector2(1f, 3f)),
                ElevatorPitStain = CreateAlphaBlendedDecalMat(ElevatorPitStainMatPath, elevPitStainTex, Color.white, 0.16f, 3001)
            };
            // MIRROR FIX (2026-12-01, second visual error): the HABITACIONES sign
            // quads read BACKWARDS in-game even though the cube reads fine. Diagnosis:
            // the quads use the shared procedural decal quad (BuildProceduralDecalQuadMesh),
            // whose UVs run U with local +X — mirrored relative to a Unity cube face,
            // whose +Z-face UVs run U the other way. At yaw +-90 deg the quad presents
            // its texture mirrored to the viewer on BOTH sides (same mechanism as the
            // graffiti at yaw 180, fixed 2026-11-30 by pre-flipping the texture).
            // So this DEDICATED material for the two quads pre-flips the texture
            // horizontally (scale.x -1 + offset.x 1), which cancels the yaw mirror
            // on both faces at once (they are rotated 180 deg relative to each other).
            // The shared SignGuestRooms material is NOT touched: the cube's faces read
            // correctly from the lobby and must stay as they are. CreateTexturedMat
            // resets the scale to (1,1) on every run, so the flip is re-applied here,
            // every run — idempotent. Do NOT "fix" this by regenerating the PNG.
            // Cull Off is belt-and-braces: the quads render even if the procedural
            // quad's rendered front were -Z rather than +Z (the cube occludes the
            // quads' backs, so no mirrored back face can ever show).
            if (mats.SignGuestRoomsFaces.HasProperty("_BaseMap")) { mats.SignGuestRoomsFaces.SetTextureScale("_BaseMap", new Vector2(-1f, 1f)); mats.SignGuestRoomsFaces.SetTextureOffset("_BaseMap", new Vector2(1f, 0f)); }
            if (mats.SignGuestRoomsFaces.HasProperty("_MainTex")) { mats.SignGuestRoomsFaces.SetTextureScale("_MainTex", new Vector2(-1f, 1f)); mats.SignGuestRoomsFaces.SetTextureOffset("_MainTex", new Vector2(1f, 0f)); }
            if (mats.SignGuestRoomsFaces.HasProperty("_Cull")) { mats.SignGuestRoomsFaces.SetInt("_Cull", 0); }
            EditorUtility.SetDirty(mats.SignGuestRoomsFaces);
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

            // Exposed cast-concrete soffit slab (bottom at CeilingY = -47.15m).
            // The two "missing tile" ceiling holes + crooked panels were removed
            // 2026-11-30 (Lorenzo's review): the ceiling is restored as if the
            // holes never existed; the slab underneath was always continuous.
            CreateBox("Backrooms_Ceiling", shellRoot.transform,
                new Vector3(0f, CeilingY + 0.10f, 0f), new Vector3(40.6f, 0.20f, 24.6f), ceilingMat, keepCollider: true);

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
                bool isLit = fx.condition == FixtureCondition.Steady ||
                             fx.condition == FixtureCondition.BallastFlicker ||
                             fx.condition == FixtureCondition.ShortCircuit;
                GameObject panel = CreateBox($"Backrooms_FluorPanel_{i}", lightsRoot.transform,
                    new Vector3(fx.x, CeilingY - 0.072f, fx.z), new Vector3(1.36f, 0.046f, 0.068f),
                    isLit ? fluorOnMat : fluorOffMat, keepCollider: false);
                CreateBox($"Backrooms_FluorFrame_{i}", panel.transform,
                    new Vector3(0f, 1.12f, 0f), new Vector3(1.05f, 0.85f, 1.65f), industrialMetalMat, keepCollider: false);

                ApplyIndustrialFixtureStyling(panel.transform, i, fx, visualMats);
            }
            BuildOrUpdateUpperAndNorthAtmosphereLighting(root.transform, lightsRoot.transform, visualMats);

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
            // Water cooler removed per user visual review (2026-12-01).
            // Sparse damp cardboard archive box stack in far SE corner (the North stack at (2.0, 10.9) that
            // supported Archive Case 06 was removed alongside Artifact #9 per user review 2026-12-01).
            CreateCardboardStack(propsRoot.transform, new Vector3(18.6f, BaseY, -10.8f), 14f, cardboardMat);
            // Real fire extinguisher mounted on the Room 103 corridor wall (error audit 2026-11-30:
            // the old red prism floated in mid-air with no wall behind it).
            BuildFireExtinguisher(propsRoot.transform);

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

            // 2. Notebook of Sealed Pages resting on the damp carpet in quiet NE Dead-End Alcove
            BuildSealedNotebook(artifactsRoot.transform, new Vector3(9.80f, BaseY + 0.04f, 10.60f), Quaternion.Euler(0f, 128f, 0f),
                agedLeatherMat, porcelainMat, antiqueBrassMat, darkMahoganyMat);

            // 3. Unwired Service Intercom mounted on Pillar_CentralHall_Phone (-1.5, +1.4) facing East (+X)
            BuildServiceIntercom(artifactsRoot.transform, new Vector3(-1.12f, BaseY + 1.42f, 1.40f), Quaternion.Euler(0f, 180f, 0f),
                safeGunmetalMat, aluminumMat, obsidianMat, antiqueBrassMat, safeLedAmberMat);

            // 4. Unsourced Signal Monitor on rolling AV cart in West Niche (-18.9, -1.6)
            CreateBox("CrtTv_RollingCart", propsRoot.transform, new Vector3(-18.90f, BaseY + 0.34f, -1.60f), new Vector3(0.54f, 0.68f, 0.68f), rackSteelMat, keepCollider: true);
            BuildSignalMonitor(artifactsRoot.transform, new Vector3(-18.88f, BaseY + 0.68f, -1.60f), Quaternion.Euler(0f, 90f, 0f),
                safeGunmetalMat, crtStaticMat, aluminumMat, obsidianMat);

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
                BuildOrUpdateExpandedDampStains(hotelRootForPilot);
            }
            // A4: lower the uniform ambient so the remaining lamps + entrance light dominate.
            RenderSettings.ambientIntensity = ReceptionAmbienceAmbientIntensity;
            // Suppress outdoor skybox IBL reflections inside the enclosed hotel scene as well.
            RenderSettings.reflectionIntensity = SecretBackroomsTransitionController.RemanenciaLevel0ReflectionIntensity;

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
            "Artifact_AnomalousCompass",
            "Artifact_SpecimenVitrine",
            "Artifact_ArticulatedWoodAssembly",
            "Artifact_ArchiveCase06",
            "Artifact_SealedCustodyCase",
            "Artifact_FracturedInsulator",
            "Artifact_CoordinatePlottingPlate",
            "Artifact_PaquimeObsidianMask",
            "Artifact_AnomalousGeometryAtlas",
            "Artifact_FoldedTopologyCore"
        };

        // Dedicated pedestals/crates/props for retired artifacts + WaterCooler (2026-12-01 user curation)
        private static readonly HashSet<string> RetiredArtifactSupportPropNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Clock307_Pedestal",
            "Compass_SideTable",
            "SpecimenVitrine_Pedestal",
            "DollVitrine_Pedestal",
            "Archive_WoodenCrate",
            "Billy_WoodenCrate",
            "Insulator_Pedestal",
            "CeramicHand_Pedestal",
            "Survey_RelicTable",
            "Ouija_RelicTable",
            "PaquimeMask_Plinth",
            "NWVault_RelicTable",
            "BackroomsProp_WaterCooler"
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

            // 1. Rename retained pedestals & remove dedicated supports for the 8 retired artifacts (#2,#6,#7,#8,#9,#12,#13,#14)
            var retiredProps = new List<GameObject>();
            for (int i = 0; i < propsRoot.childCount; i++)
            {
                Transform child = propsRoot.GetChild(i);
                if (PedestalRenameMap.TryGetValue(child.name, out string cleanName))
                {
                    child.gameObject.name = cleanName;
                }
                if (RetiredArtifactSupportPropNames.Contains(child.name))
                {
                    retiredProps.Add(child.gameObject);
                }
                else if (child.name == "BackroomsProp_CardboardStack" &&
                         Vector2.Distance(new Vector2(child.position.x, child.position.z), new Vector2(2.0f, 10.9f)) < 1.5f)
                {
                    // Remove the North corridor cardboard stack that supported Archive Case 06 (#9)
                    retiredProps.Add(child.gameObject);
                }
            }
            for (int i = 0; i < retiredProps.Count; i++)
            {
                UnityEngine.Object.DestroyImmediate(retiredProps[i]);
            }

            // 2. Remove all retired & previously migrated artifact children under Backrooms_DispersedArtifacts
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

            // 3. Rebuild only the 3 active IP-01 artifacts (plus Evidence Corkboard & Vault Astrolabe = 5 total artifacts)
            BuildSealedNotebook(artifactsRoot, new Vector3(9.80f, BaseY + 0.04f, 10.60f), Quaternion.Euler(0f, 128f, 0f),
                agedLeatherMat, porcelainMat, antiqueBrassMat, darkMahoganyMat);

            BuildServiceIntercom(artifactsRoot, new Vector3(-1.12f, BaseY + 1.42f, 1.40f), Quaternion.Euler(0f, 180f, 0f),
                safeGunmetalMat, aluminumMat, obsidianMat, antiqueBrassMat, safeLedAmberMat);

            BuildSignalMonitor(artifactsRoot, new Vector3(-18.88f, BaseY + 0.68f, -1.60f), Quaternion.Euler(0f, 90f, 0f),
                safeGunmetalMat, crtStaticMat, aluminumMat, obsidianMat);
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

            // 3. Migrate all 24 existing ground-floor ceiling fixtures + 4 reassigned upper/North Point Lights & flicker proxies
            for (int i = 0; i < CanonicalFixtures.Length; i++)
            {
                Transform panelTf = lightsRoot.Find($"Backrooms_FluorPanel_{i}");
                if (panelTf == null)
                {
                    throw new InvalidOperationException($"Expected existing fixture Backrooms_FluorPanel_{i} under Backrooms_FluorescentLights.");
                }
                ApplyIndustrialFixtureStyling(panelTf, i, CanonicalFixtures[i], mats);
            }
            BuildOrUpdateUpperAndNorthAtmosphereLighting(root.transform, lightsRoot, mats);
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
            (float x, float z, FixtureCondition condition, bool spawnLight, float intensity, float range, IndustrialFixtureStyle style) fx,
            RemanenciaVisualMaterials mats)
        {
            bool isLit = fx.condition == FixtureCondition.Steady ||
                         fx.condition == FixtureCondition.BallastFlicker ||
                         fx.condition == FixtureCondition.ShortCircuit;
            bool isEmptyHolder = fx.condition == FixtureCondition.EmptyHolder;

            Material emitterMat;
            if (!isLit)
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
                MeshRenderer tubeRen = panelTf.GetComponent<MeshRenderer>();
                if (tubeRen != null) tubeRen.enabled = !isEmptyHolder;

                if (frameTf != null)
                {
                    frameTf.localPosition = new Vector3(0f, 1.12f, 0f);
                    frameTf.localRotation = Quaternion.identity;
                    frameTf.localScale = new Vector3(1.05f, 0.85f, 1.65f);
                    SetSharedMatPreservingRendererSettings(frameTf.gameObject, mats.IndustrialMetal);
                }

                if (isEmptyHolder)
                {
                    DestroyStaleFixtureChildrenExcept(panelTf, "Remanencia_EndSocket_L", "Remanencia_EndSocket_R", "Remanencia_EmptyWireStub");
                    EnsureFixtureDetailChild(panelTf, "Remanencia_EndSocket_L", new Vector3(-0.485f, 0.25f, 0f), new Vector3(0.032f, 1.65f, 1.45f), mats.IndustrialMetal);
                    EnsureFixtureDetailChild(panelTf, "Remanencia_EndSocket_R", new Vector3( 0.485f, 0.25f, 0f), new Vector3(0.032f, 1.65f, 1.45f), mats.IndustrialMetal);
                    EnsureFixtureDetailChild(panelTf, "Remanencia_EmptyWireStub", new Vector3(0.18f, 0.35f, 0.15f), new Vector3(0.14f, 0.24f, 0.22f), mats.BaseboardConcrete);
                }
                else
                {
                    DestroyStaleFixtureChildrenExcept(panelTf, "Remanencia_EndSocket_L", "Remanencia_EndSocket_R");
                    EnsureFixtureDetailChild(panelTf, "Remanencia_EndSocket_L", new Vector3(-0.505f, 0.25f, 0f), new Vector3(0.028f, 1.55f, 1.40f), mats.IndustrialMetal);
                    EnsureFixtureDetailChild(panelTf, "Remanencia_EndSocket_R", new Vector3( 0.505f, 0.25f, 0f), new Vector3(0.028f, 1.55f, 1.40f), mats.IndustrialMetal);
                }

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
                MeshRenderer tubeRen = panelTf.GetComponent<MeshRenderer>();
                if (tubeRen != null) tubeRen.enabled = !isEmptyHolder;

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
                MeshRenderer bulbRen = panelTf.GetComponent<MeshRenderer>();
                if (bulbRen != null) bulbRen.enabled = !isEmptyHolder;

                if (frameTf != null)
                {
                    frameTf.localPosition = new Vector3(0f, 0.68f, 0f);
                    frameTf.localRotation = Quaternion.identity;
                    frameTf.localScale = new Vector3(1.42f, 0.44f, 1.42f);
                    SetSharedMatPreservingRendererSettings(frameTf.gameObject, mats.IndustrialMetal);
                }

                if (isEmptyHolder)
                {
                    DestroyStaleFixtureChildrenExcept(panelTf, "Remanencia_CageGuard_A", "Remanencia_CageGuard_B", "Remanencia_EmptyBulbSocket");
                    EnsureFixtureDetailChild(panelTf, "Remanencia_CageGuard_A", new Vector3(0f, -0.04f, 0f), new Vector3(1.26f, 1.22f, 0.14f), mats.IndustrialMetal);
                    EnsureFixtureDetailChild(panelTf, "Remanencia_CageGuard_B", new Vector3(0f, -0.04f, 0f), new Vector3(0.14f, 1.22f, 1.26f), mats.IndustrialMetal);
                    EnsureFixtureDetailChild(panelTf, "Remanencia_EmptyBulbSocket", new Vector3(0f, 0.36f, 0f), new Vector3(0.42f, 0.36f, 0.42f), mats.BaseboardConcrete);
                }
                else
                {
                    DestroyStaleFixtureChildrenExcept(panelTf, "Remanencia_CageGuard_A", "Remanencia_CageGuard_B");
                    EnsureFixtureDetailChild(panelTf, "Remanencia_CageGuard_A", new Vector3(0f, -0.04f, 0f), new Vector3(1.26f, 1.22f, 0.14f), mats.IndustrialMetal);
                    EnsureFixtureDetailChild(panelTf, "Remanencia_CageGuard_B", new Vector3(0f, -0.04f, 0f), new Vector3(0.14f, 1.22f, 1.26f), mats.IndustrialMetal);
                }

                if (lightTf != null)
                {
                    lightTf.localPosition = new Vector3(0f, -0.95f, 0f);
                }
            }

            // Synchronize Point Light presence & localized abandoned-hotel tuning (zero shadows)
            Light activeLight = null;
            if (isLit && fx.spawnLight)
            {
                if (lightTf == null)
                {
                    GameObject lGo = new GameObject($"Backrooms_FluorLight_{fixtureIndex}");
                    lGo.transform.SetParent(panelTf, false);
                    lGo.transform.localPosition = fx.style == IndustrialFixtureStyle.CagedUtility
                        ? new Vector3(0f, -0.95f, 0f)
                        : (fx.style == IndustrialFixtureStyle.HoodedStrip ? new Vector3(0f, -2.40f, 0f) : new Vector3(0f, -2.60f, 0f));
                    lightTf = lGo.transform;
                }
                activeLight = lightTf.GetComponent<Light>();
                if (activeLight == null) activeLight = lightTf.gameObject.AddComponent<Light>();
                activeLight.type = LightType.Point;
                activeLight.color = fx.style == IndustrialFixtureStyle.CagedUtility ? WarmUtilityLightColor : CoolIndustrialLightColor;
                activeLight.intensity = fx.intensity;
                activeLight.range = fx.range > 0.1f ? fx.range : 7.4f;
                activeLight.shadows = LightShadows.None;
            }
            else if (lightTf != null)
            {
                // Freed ground-floor Point Lights (#6, #10, #17, #21) are reassigned to North Wing & 1st Floor
                UnityEngine.Object.DestroyImmediate(lightTf.gameObject);
            }

            // Synchronize BackroomsAmbientFlicker mode (UnstableBallast / ShortCircuit) or remove if steady/off
            BackroomsAmbientFlicker flickerComp = panelTf.GetComponent<BackroomsAmbientFlicker>();
            if (fx.condition == FixtureCondition.BallastFlicker || fx.condition == FixtureCondition.ShortCircuit)
            {
                if (flickerComp == null) flickerComp = panelTf.gameObject.AddComponent<BackroomsAmbientFlicker>();
                flickerComp.targetLight = activeLight;
                flickerComp.panelRenderer = panelTf.GetComponent<Renderer>();
                flickerComp.baseIntensity = fx.intensity;
                flickerComp.phaseOffset = fixtureIndex * 1.93f;
                if (fx.condition == FixtureCondition.ShortCircuit)
                {
                    flickerComp.mode = BackroomsAmbientFlicker.FlickerMode.ShortCircuit;
                    flickerComp.flickerStrength = 0.85f;
                    flickerComp.cycleDuration = 6.8f + (fixtureIndex % 3) * 1.4f;
                }
                else
                {
                    flickerComp.mode = BackroomsAmbientFlicker.FlickerMode.UnstableBallast;
                    flickerComp.flickerStrength = 0.58f;
                    flickerComp.cycleDuration = 7.5f;
                }
            }
            else if (flickerComp != null)
            {
                UnityEngine.Object.DestroyImmediate(flickerComp);
            }
        }

        private static void BuildOrUpdateUpperAndNorthAtmosphereLighting(
            Transform root,
            Transform lightsRoot,
            RemanenciaVisualMaterials mats)
        {
            Transform sub = lightsRoot.Find("Backrooms_UpperAndNorthAtmosphereLights");
            if (sub == null)
            {
                GameObject go = new GameObject("Backrooms_UpperAndNorthAtmosphereLights");
                go.transform.SetParent(lightsRoot, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                sub = go.transform;
            }
            else
            {
                for (int i = sub.childCount - 1; i >= 0; i--)
                {
                    UnityEngine.Object.DestroyImmediate(sub.GetChild(i).gameObject);
                }
            }

            Transform shellRoot = root.Find("Backrooms_Architecture");

            // Resolve strip tube renderers across North Wing, Room 111-B, NW Staircase & 1st Floor
            Renderer FindRenderer(string relativeUnderShell)
            {
                Transform t = shellRoot != null ? shellRoot.Find(relativeUnderShell) : null;
                return t != null ? t.GetComponent<Renderer>() : null;
            }

            // Apply 4-state visual dressing to North Wing M1, Upper Gallery & East Overhang strips in-place
            // (matches NorthWingM1, NorthUpperGalleryBuilder & EastOverhangBuilder for strict idempotency)
            if (shellRoot != null)
            {
                Transform nwDetails = shellRoot.Find($"{NorthWingM1RootName}/NorthWing_ConstructionDetails");
                if (nwDetails != null)
                {
                    BuildOrUpdateNorthWingFixtures(nwDetails, mats);
                }

                Transform galDetails = shellRoot.Find($"{NorthUpperGalleryRootName}/NUGallery_Details");
                if (galDetails != null)
                {
                    ApplyStripEmptyHolderInPlace(galDetails, "NUGallery_StripTube_0", isNS: false, mats.IndustrialMetal);
                    Transform tube2 = galDetails.Find("NUGallery_StripTube_2");
                    if (tube2 != null)
                    {
                        SetSharedMatPreservingRendererSettings(tube2.gameObject, mats.FluorOff);
                        MeshRenderer mr2 = tube2.GetComponent<MeshRenderer>();
                        if (mr2 != null) mr2.enabled = true;
                    }
                }

                Transform overhangDetails = shellRoot.Find($"{EastOverhangRootName}/EastOverhang_InteriorDetails");
                if (overhangDetails != null)
                {
                    ApplyStripEmptyHolderInPlace(overhangDetails, "EastOverhang_StripTube", isNS: true, mats.IndustrialMetal);
                }
            }

            // --- 4 Reassigned Real Point Lights (keeps exact 16 fixture lights / 18 total scene lights, 0 shadows!) ---
            // 1. North Wing Maintenance Corridor (short-circuiting warm strip near mycelium & maintenance log)
            CreateReassignedAtmosphereLight(sub, "Backrooms_ReassignedLight_NorthMaintCorr",
                new Vector3(-10.30f, CeilingY - 0.35f, 21.00f), WarmUtilityLightColor, 0.88f, 7.8f,
                panelRen: FindRenderer($"{NorthWingM1RootName}/NorthWing_ConstructionDetails/NorthWing_FixtureStrip_ServiceCorr"),
                flickerMode: BackroomsAmbientFlicker.FlickerMode.ShortCircuit,
                flickerStrength: 0.88f, cycleDuration: 7.4f, phaseOffset: 2.3f);

            // 2. Northwest Service Staircase Upper Landing (steady warm anchor illuminating stairwell & upper landing)
            CreateReassignedAtmosphereLight(sub, "Backrooms_ReassignedLight_NWStairUpper",
                new Vector3(-10.70f, -43.82f, 31.39f), WarmUtilityLightColor, 0.86f, 7.8f,
                panelRen: null, flickerMode: null, flickerStrength: 0f, cycleDuration: 0f, phaseOffset: 0f);

            // 3. 1st Floor North Upper Gallery (short-circuiting warm strip casting dynamic flashes along the corridor!)
            CreateReassignedAtmosphereLight(sub, "Backrooms_ReassignedLight_UpperGalleryShort",
                new Vector3(-1.80f, -43.82f, 31.30f), WarmUtilityLightColor, 0.90f, 8.4f,
                panelRen: FindRenderer($"{NorthUpperGalleryRootName}/NUGallery_Details/NUGallery_StripTube_1"),
                flickerMode: BackroomsAmbientFlicker.FlickerMode.ShortCircuit,
                flickerStrength: 0.90f, cycleDuration: 8.2f, phaseOffset: 4.1f);

            // 4. 1st Floor Upper Elevator Waiting Lobby (steady warm anchor over 1st-floor elevators & extinguisher)
            CreateReassignedAtmosphereLight(sub, "Backrooms_ReassignedLight_UpperElevLobby",
                new Vector3(4.65f, -43.82f, 6.80f), WarmUtilityLightColor, 0.90f, 7.8f,
                panelRen: null, flickerMode: null, flickerStrength: 0f, cycleDuration: 0f, phaseOffset: 0f);

            // --- 4 Emissive-Only Flicker Proxies (ZERO Unity Lights, keeps upper/North roots MonoBehaviour-free!) ---
            CreateEmissiveFlickerProxy(sub, "Backrooms_FlickerProxy_NorthWestArcadeN",
                FindRenderer($"{NorthWingM1RootName}/NorthWing_ConstructionDetails/NorthWing_FixtureStrip_WestArcadeN"),
                BackroomsAmbientFlicker.FlickerMode.UnstableBallast, 0.62f, 7.0f, 1.1f);

            CreateEmissiveFlickerProxy(sub, "Backrooms_FlickerProxy_Room111BEastCorr",
                FindRenderer($"{HotelRoom111BRootName}/Room111B_EastCorridor/Room111B_EastCorr_FixtureStrip"),
                BackroomsAmbientFlicker.FlickerMode.BallastDip, 0.42f, 6.5f, 3.7f);

            CreateEmissiveFlickerProxy(sub, "Backrooms_FlickerProxy_NWStairShaft",
                FindRenderer($"{NorthwestServiceStaircaseRootName}/NWStair_UpperLandingShell/NWStair_ShaftWall_StripTube"),
                BackroomsAmbientFlicker.FlickerMode.UnstableBallast, 0.55f, 7.2f, 5.4f);

            CreateEmissiveFlickerProxy(sub, "Backrooms_FlickerProxy_UpperElevVestibule",
                FindRenderer($"{UpperElevatorApproachRootName}/UpperElevatorApproach_LightingDetails/UpperElev_Vestibule_Strip_Tube"),
                BackroomsAmbientFlicker.FlickerMode.UnstableBallast, 0.60f, 6.8f, 6.9f);
        }

        private static void ApplyStripEmptyHolderInPlace(Transform group, string tubeName, bool isNS, Material metalMat)
        {
            Transform tube = group.Find(tubeName);
            if (tube == null) return;
            MeshRenderer mr = tube.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
            Vector3 p = tube.position + new Vector3(0f, 0.010f, 0f);
            Vector3 offset = isNS ? new Vector3(0f, 0f, 0.65f) : new Vector3(0.65f, 0f, 0f);
            Vector3 sockScale = isNS ? new Vector3(0.085f, 0.055f, 0.040f) : new Vector3(0.040f, 0.055f, 0.085f);
            EnsureHotelBox(group, $"{tubeName}_SocketA", p - offset, Quaternion.identity, sockScale, metalMat, keepCollider: false);
            EnsureHotelBox(group, $"{tubeName}_SocketB", p + offset, Quaternion.identity, sockScale, metalMat, keepCollider: false);
        }

        private static void CreateReassignedAtmosphereLight(
            Transform parent,
            string name,
            Vector3 worldPos,
            Color color,
            float intensity,
            float range,
            Renderer panelRen,
            BackroomsAmbientFlicker.FlickerMode? flickerMode,
            float flickerStrength,
            float cycleDuration,
            float phaseOffset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;

            if (flickerMode.HasValue && panelRen != null)
            {
                BackroomsAmbientFlicker fl = go.AddComponent<BackroomsAmbientFlicker>();
                fl.targetLight = l;
                fl.panelRenderer = panelRen;
                fl.baseIntensity = intensity;
                fl.mode = flickerMode.Value;
                fl.flickerStrength = flickerStrength;
                fl.cycleDuration = cycleDuration;
                fl.phaseOffset = phaseOffset;
            }
        }

        private static void CreateEmissiveFlickerProxy(
            Transform parent,
            string name,
            Renderer panelRen,
            BackroomsAmbientFlicker.FlickerMode mode,
            float flickerStrength,
            float cycleDuration,
            float phaseOffset)
        {
            if (panelRen == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = panelRen.transform.position;
            BackroomsAmbientFlicker fl = go.AddComponent<BackroomsAmbientFlicker>();
            fl.targetLight = null;
            fl.panelRenderer = panelRen;
            fl.baseIntensity = 0f;
            fl.mode = mode;
            fl.flickerStrength = flickerStrength;
            fl.cycleDuration = cycleDuration;
            fl.phaseOffset = phaseOffset;
        }

        private static void DestroyStaleFixtureChildrenExcept(Transform parent, string keepA, string keepB, string keepC = null)
        {
            var stale = new List<GameObject>();
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name.StartsWith("Remanencia_", StringComparison.Ordinal) &&
                    c.name != keepA && c.name != keepB && (keepC == null || c.name != keepC))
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
        /// and Back-of-House Service Bulkhead) in place. It also brings the North Wing M1 (07.5)
        /// and Room 111-B anomaly (07.11) up to date — their geometry is part of the same hotel
        /// architecture, and rebuilding only the ground floor left it stale (the 2026-11-30
        /// z-fighting offsets were written in those builders but no migrate ever re-ran them).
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
            RenderSettings.reflectionIntensity = SecretBackroomsTransitionController.RemanenciaLevel0ReflectionIntensity;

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

            // 4. Bring the North Wing M1 (07.5) and Room 111-B anomaly (07.11)
            //    up to date as well. They are part of the same hotel architecture,
            //    but this migrate used to rebuild ONLY the ground floor — so
            //    geometry declared in BuildOrUpdateNorthWingM1 and
            //    BuildOrUpdateRoom111BAnomaly never reached the scene: the
            //    2026-11-30 z-fighting offsets (5 mm slab separations, beam and
            //    transom shifts) stayed at their old values (e.g. the NorthWing
            //    floor slab at BaseY-0.151 instead of BaseY-0.155) while the
            //    tests asserted the new ones. Both builders are Ensure-based
            //    (find-or-create, no added/removed objects, zero Light
            //    components), so re-running them here is idempotent and
            //    preserves the exact 18-light budget. Order mirrors the base
            //    builder: ground floor, then North Wing M1, then Room 111-B
            //    (which requires the North Wing connection lobby to exist).
            BuildOrUpdateNorthWingM1(shellRoot, mats);
            BuildOrUpdateRoom111BAnomaly(shellRoot);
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
            // White-line fix (2026-12-01): piers trimmed flush to the arch opening
            // (0.28 * 0.25 = 0.07) so no near-white ColumnConcrete (0.92) protrudes
            // past the dark PortalTrim into the opening — same overhang as the
            // room doorways (see EnsureHotelDoorwayWallX).
            EnsureHotelWallSegment(entryGroup, "Hotel_Entrance_ArchPierS", new Vector2(16.2f, 5.4f), new Vector2(16.2f, 6.8f - 0.28f * 0.25f), 0.28f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(entryGroup, "Hotel_Entrance_ArchPierN", new Vector2(16.2f, 10.8f + 0.28f * 0.25f), new Vector2(16.2f, 12.0f), 0.28f, mats.ColumnConcrete, mats.BaseboardConcrete);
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
                new Vector3(10.2f, CeilingY - 0.17f, 3.80f), Quaternion.identity, new Vector3(0.29f, 0.34f, 16.40f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Lobby_Beam_West",
                new Vector3(3.4f, CeilingY - 0.17f, 5.10f), Quaternion.identity, new Vector3(0.30f, 0.34f, 13.80f),
                mats.ColumnConcrete, keepCollider: false);
            EnsureHotelBox(lobbyGroup, "Hotel_Lobby_Beam_South",
                new Vector3(9.8f, CeilingY - 0.175f, 1.40f), Quaternion.identity, new Vector3(12.80f, 0.34f, 0.30f),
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
            // White-line fix (2026-12-01): trim elevator front piers flush to the two
            // bay openings (0.26 * 0.25 = 0.065) so near-white ColumnConcrete (0.92)
            // does not protrude 25 mm past the dark metal FrameJambS/N surrounds.
            EnsureHotelWallSegment(elevGroup, "Hotel_ElevatorCore_FrontPierS", new Vector2(3.28f, 4.2f), new Vector2(3.28f, 5.0f - 0.26f * 0.25f), 0.26f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(elevGroup, "Hotel_ElevatorCore_FrontPierMid", new Vector2(3.28f, 6.5f + 0.26f * 0.25f), new Vector2(3.28f, 7.1f - 0.26f * 0.25f), 0.26f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(elevGroup, "Hotel_ElevatorCore_FrontPierN", new Vector2(3.28f, 8.6f + 0.26f * 0.25f), new Vector2(3.28f, 9.4f), 0.26f, mats.ColumnConcrete, mats.BaseboardConcrete);
            EnsureHotelBox(elevGroup, "Hotel_ElevatorCore_FrontHeader",
                new Vector3(3.28f, CeilingY - 0.325f, 6.80f), Quaternion.identity, new Vector3(0.28f, 0.65f, 5.24f),
                mats.ColumnConcrete, keepCollider: true);
            // Elevator Waiting Lobby front structural ceiling header beam (X = +5.35, Z = +4.2..+9.4).
            // Replaces the old 2.40 m cantilevered floating slab that buried Hotel_Sign_ElevatorsHeader,
            // clipped both IndicatorHousings, and swallowed half of Hotel_Elec_ElevatorJunctionBox.
            // Keeps the exact GameObject under Hotel_Elevator_Core (preserving the 35-child invariant)
            // while Hotel_ElevatorLobby_Details adds exposed unfinished steel framing overhead (matching Reception A1).
            EnsureHotelBox(elevGroup, "Hotel_ElevatorLobby_Soffit",
                new Vector3(5.35f, CeilingY - 0.12f, 6.80f), Quaternion.identity, new Vector3(0.26f, 0.24f, 5.20f),
                mats.ColumnConcrete, keepCollider: false);

            BuildOrUpdateElevatorBay(elevGroup, "Hotel_ElevatorBay_1", 5.75f, mats, isOperationalBay: true);
            BuildOrUpdateElevatorBay(elevGroup, "Hotel_ElevatorBay_2", 7.85f, mats, isOperationalBay: false);

            // Shared central hall-call bezel plate mounted on concrete pier between Bay 1 and Bay 2
            // Up button glows warm amber to cue the operational Bay 1 elevator ([E] interactable).
            EnsureHotelBox(elevGroup, "Hotel_Elevator_CallPanelPlate",
                new Vector3(3.43f, BaseY + 1.18f, 6.80f), Quaternion.identity, new Vector3(0.025f, 0.26f, 0.14f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(elevGroup, "Hotel_Elevator_CallButtonUp",
                new Vector3(3.448f, BaseY + 1.23f, 6.80f), Quaternion.identity, new Vector3(0.014f, 0.042f, 0.042f),
                mats.ElevatorCallButtonLit, keepCollider: false);
            EnsureHotelBox(elevGroup, "Hotel_Elevator_CallButtonDown",
                new Vector3(3.448f, BaseY + 1.13f, 6.80f), Quaternion.identity, new Vector3(0.014f, 0.04f, 0.04f),
                mats.ElevatorDoorMetal, keepCollider: false);

            // Exposed unfinished elevator-lobby ceiling framing + Bay 2 abandoned-shaft storytelling
            // (placed in sibling subgroup Hotel_ElevatorLobby_Details so Hotel_Elevator_Core keeps 35 children)
            BuildOrUpdateElevatorLobbyDetails(hotelRootTf, mats);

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
            // White-line fix (2026-12-01): piers trimmed flush to the portal opening
            // (wallT * 0.25 = 0.055) so no near-white WallConcrete (0.94) protrudes
            // past the dark PortalTrim — same overhang as the room doorways.
            EnsureHotelWallSegment(serviceGroup, "Hotel_SWService_NorthPierW", new Vector2(-9.5f, -1.8f), new Vector2(-8.6f - wallT * 0.25f, -1.8f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
            EnsureHotelWallSegment(serviceGroup, "Hotel_SWService_NorthPierE", new Vector2(-6.2f + wallT * 0.25f, -1.8f), new Vector2(-5.6f, -1.8f), wallT, mats.WallConcrete, mats.BaseboardConcrete);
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
                new Vector3(3.59f, 0.43f, 0.32f), mats.ColumnConcrete, keepCollider: false);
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
                new Vector3(0.0f, BaseY - 0.155f, 23.25f), Quaternion.identity,
                new Vector3(32.60f, 0.30f, 22.10f), mats.FloorConcrete, keepCollider: true);

            // 4 Perimeter ceiling slabs framing the 10m x 8m central Courtyard Lightwell opening (X=-5..+5, Z=+18..+26)
            EnsureHotelBox(connLobby, "NorthWing_CeilingSlab_South",
                new Vector3(0.0f, CeilingY + 0.105f, 15.10f), Quaternion.identity,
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
                    new Vector3(northCorrBeamXs[b], CeilingY - 0.165f, 27.4f), Quaternion.identity,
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
                new Vector3(0.27f, 0.56f, 2.64f), mats.ColumnConcrete, keepCollider: false);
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
            EnsureHotelWallSegment(r108, "Hotel_Room108_BathWallN", new Vector2(3.28f, 31.6f), new Vector2(5.4f, 31.6f), 0.16f, mats.WallConcrete, mats.BaseboardConcrete);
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

            // Retired per user review (2026-12-01): old NW FutureAnchor_NorthFrameW/E/Top intersected
            // Flight 1 of the Northwest Service Staircase and caused wall Z-fighting — ensure removed.
            foreach (string retiredNorthFrame in new[]
            {
                "NorthWing_FutureAnchor_NorthFrameW",
                "NorthWing_FutureAnchor_NorthFrameE",
                "NorthWing_FutureAnchor_NorthFrameTop"
            })
            {
                Transform staleFrame = housekeeping.Find(retiredNorthFrame);
                if (staleFrame != null) UnityEngine.Object.DestroyImmediate(staleFrame.gameObject);
            }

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

            // 10 industrial ceiling fixtures across North Wing M1 (4-state abandoned-hotel distribution)
            BuildOrUpdateNorthWingFixtures(details, mats);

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
            // Removed per user review (2026-12-01): hotel guest rooms must have zero door leaves.
            Transform retiredRoom108Door = details.Find("NorthWing_Room108_LeaningWoodDoorLeaf");
            if (retiredRoom108Door != null) UnityEngine.Object.DestroyImmediate(retiredRoom108Door.gameObject);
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
            // White-line fix (2026-12-01): same flush trim as EnsureHotelDoorwayWallX —
            // the side walls end exactly at the door opening (shortened by
            // thickness*0.25 at the door end) so no near-white wall shows past the
            // dark jambs and the wall collider does not intrude into the doorway.
            if (doorMinZ - minZ > 0.05f)
            {
                EnsureHotelWallSegment(parent, $"{prefix}_South", new Vector2(x, minZ), new Vector2(x, doorMinZ - thickness * 0.25f), thickness, wallMat, baseMat);
            }
            if (maxZ - doorMaxZ > 0.05f)
            {
                EnsureHotelWallSegment(parent, $"{prefix}_North", new Vector2(x, doorMaxZ + thickness * 0.25f), new Vector2(x, maxZ), thickness, wallMat, baseMat);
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

        private static void BuildOrUpdateNorthWingFixtures(Transform details, RemanenciaVisualMaterials mats)
        {
            // 10 industrial ceiling fixtures across North Wing M1 (4-state abandoned-hotel distribution:
            // 3 steady, 2 flickering/short-circuit via Backrooms_UpperAndNorthAtmosphereLights, 2 dead tubes, 3 empty holders)
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_SouthPromE",   new Vector3(  2.0f, CeilingY - 0.07f, 16.5f), Quaternion.identity,           FixtureCondition.EmptyHolder,    warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_SouthPromW",   new Vector3( -5.4f, CeilingY - 0.07f, 16.5f), Quaternion.identity,           FixtureCondition.Steady,         warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_EastArcadeS",  new Vector3(  6.6f, CeilingY - 0.07f, 19.8f), Quaternion.Euler(0f, 90f, 0f), FixtureCondition.Steady,         warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_EastArcadeN",  new Vector3(  6.6f, CeilingY - 0.07f, 24.2f), Quaternion.Euler(0f, 90f, 0f), FixtureCondition.DeadTube,       warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_WestArcadeS",  new Vector3( -6.8f, CeilingY - 0.07f, 19.8f), Quaternion.Euler(0f, 90f, 0f), FixtureCondition.EmptyHolder,    warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_WestArcadeN",  new Vector3( -6.8f, CeilingY - 0.07f, 24.2f), Quaternion.Euler(0f, 90f, 0f), FixtureCondition.BallastFlicker, warm: true,  mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_NorthCorrE",   new Vector3(  6.4f, CeilingY - 0.07f, 27.4f), Quaternion.identity,           FixtureCondition.Steady,         warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_NorthCorrW",   new Vector3( -2.4f, CeilingY - 0.07f, 27.4f), Quaternion.identity,           FixtureCondition.DeadTube,       warm: false, mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_BanquetCenter",new Vector3( 12.1f, CeilingY - 0.07f, 20.6f), Quaternion.Euler(0f, 90f, 0f), FixtureCondition.EmptyHolder,    warm: true,  mats);
            EnsureNorthWingEmissiveFixture(details, "NorthWing_FixtureStrip_ServiceCorr",  new Vector3(-10.3f, CeilingY - 0.07f, 21.0f), Quaternion.Euler(0f, 90f, 0f), FixtureCondition.ShortCircuit,   warm: true,  mats);
        }

        private static void EnsureNorthWingEmissiveFixture(
            Transform parent, string name, Vector3 pos, Quaternion rot, FixtureCondition condition, bool warm, RemanenciaVisualMaterials mats)
        {
            bool isLit = condition == FixtureCondition.Steady ||
                         condition == FixtureCondition.BallastFlicker ||
                         condition == FixtureCondition.ShortCircuit;
            bool isEmpty = condition == FixtureCondition.EmptyHolder;
            Material tubeMat = !isLit ? mats.FluorOff : (warm ? mats.UtilityWarmOn : mats.FluorOn);

            GameObject tube = EnsureHotelBox(parent, name, pos, rot, new Vector3(1.36f, 0.046f, 0.068f), tubeMat, keepCollider: false);
            MeshRenderer mr = tube.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = !isEmpty;

            EnsureHotelBox(parent, name + "_Housing", pos + new Vector3(0f, 0.042f, 0f), rot, new Vector3(1.44f, 0.040f, 0.115f), mats.IndustrialMetal, keepCollider: false);

            if (isEmpty)
            {
                Vector3 axis = rot * Vector3.right;
                EnsureHotelBox(parent, name + "_SocketL", pos - axis * 0.66f + new Vector3(0f, 0.012f, 0f), rot, new Vector3(0.042f, 0.056f, 0.088f), mats.IndustrialMetal, keepCollider: false);
                EnsureHotelBox(parent, name + "_SocketR", pos + axis * 0.66f + new Vector3(0f, 0.012f, 0f), rot, new Vector3(0.042f, 0.056f, 0.088f), mats.IndustrialMetal, keepCollider: false);
                EnsureHotelBox(parent, name + "_LooseWire", pos + axis * 0.22f + new Vector3(0f, 0.016f, 0f), rot, new Vector3(0.18f, 0.012f, 0.014f), mats.BaseboardConcrete, keepCollider: false);
            }
            else
            {
                foreach (string suffix in new[] { "_SocketL", "_SocketR", "_LooseWire" })
                {
                    Transform stale = parent.Find(name + suffix);
                    if (stale != null) UnityEngine.Object.DestroyImmediate(stale.gameObject);
                }
            }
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
            if (col == null)
            {
                // Creation-time initial state only (method change 2026-11-30):
                // an existing collider keeps the state it already has.
                col = go.AddComponent<BoxCollider>();
                col.enabled = true;
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
                new Vector3(17.725f, BaseY - 0.160f, 24.45f), Quaternion.identity,
                new Vector3(2.95f, 0.30f, 9.10f), floorConcrete, keepCollider: true);
            EnsureHotelBox(corridorGroup, "Room111B_EastCorr_CeilingSlab",
                new Vector3(17.725f, CeilingY + 0.107f, 24.45f), Quaternion.identity,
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
                new Vector3(17.525f, CeilingY - 0.16f, 22.40f), Quaternion.identity,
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            // Now 100% uncovered above both bays after retiring the cantilevered soffit slab.
            EnsureHotelBox(signGroup, "Hotel_Sign_ElevatorsHeader",
                new Vector3(3.435f, BaseY + 2.66f, 6.80f), Quaternion.Euler(0f, 90f, 0f),
                new Vector3(1.68f, 0.24f, 0.024f), mats.SignElevators, keepCollider: false);
            // Retired per user visual review (2026-12-01): Bay 2's status is now communicated directly
            // by its straightened overhead alternating LED display ("SIN SERVICIO" / "NO SERVICE").
            Transform retiredNotice = signGroup.Find("Hotel_Sign_ElevatorNotice");
            if (retiredNotice != null) UnityEngine.Object.DestroyImmediate(retiredNotice.gameObject);

            // Guest-Room Corridor Wayfinding mounted on Lobby-to-Corridor transition beam facing East (+X)
            EnsureHotelBox(signGroup, "Hotel_Sign_GuestRoomsWayfinding",
                new Vector3(10.365f, BaseY + 2.58f, -0.20f), Quaternion.Euler(0f, 90f, 0f),
                new Vector3(1.52f, 0.24f, 0.020f), mats.SignGuestRooms, keepCollider: false);
            // Error audit (2026-11-30): a Unity cube shows its texture correctly
            // only on its local +Z face — the -Z face reads MIRRORED. This sign's
            // cube reads correctly from the lobby (east) but backwards from the
            // corridor (west). Two thin quads, one per side, each presenting the
            // texture's readable +Z face toward its viewer (5 mm proud of the
            // cube faces, like a mounted panel). The cube stays as the core.
            // Second visual error (2026-12-01): the quads STILL read mirrored from
            // both sides, because the shared procedural decal quad's UVs run U with
            // local +X — mirrored relative to a cube face. The quads therefore use
            // a DEDICATED pre-flipped material (mats.SignGuestRoomsFaces, scale -1,1
            // + offset 1,0; same fix as the graffiti), which cancels the yaw mirror
            // on both faces at once. The shared SignGuestRooms material is untouched.
            Mesh signQuad = EnsureEcologyMeshAsset(DecalQuadMeshPath, BuildProceduralDecalQuadMesh);
            EnsureOrganicMeshObject(signGroup, "Hotel_Sign_GuestRoomsWayfinding_EastFace", signQuad, mats.SignGuestRoomsFaces,
                new Vector3(10.380f, BaseY + 2.58f, -0.20f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.52f, 0.24f, 1f));
            EnsureOrganicMeshObject(signGroup, "Hotel_Sign_GuestRoomsWayfinding_WestFace", signQuad, mats.SignGuestRoomsFaces,
                new Vector3(10.350f, BaseY + 2.58f, -0.20f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.52f, 0.24f, 1f));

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
            // Removed per user visual review (2026-12-01): floated in mid-air at (-12.36, -2.50) with no wall behind it.
            Transform retiredAccessPanel = plumbGroup.Find("Hotel_Plumb_ServiceAccessPanel");
            if (retiredAccessPanel != null) UnityEngine.Object.DestroyImmediate(retiredAccessPanel.gameObject);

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

            // Room 101: Room door leaf removed per user review (2026-12-01); keep exposed hinges, ceramic bath band, plumbing & drain
            Transform retiredRoom101Door = roomsGroup.Find("Hotel_Room101_StaticDoorLeaf");
            if (retiredRoom101Door != null) UnityEngine.Object.DestroyImmediate(retiredRoom101Door.gameObject);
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

            // Room 103: Room door leaf removed per user review (2026-12-01); keep exposed hinges, ceramic floor tile strip & bath drain
            Transform retiredRoom103Door = roomsGroup.Find("Hotel_Room103_StaticDoorLeaf");
            if (retiredRoom103Door != null) UnityEngine.Object.DestroyImmediate(retiredRoom103Door.gameObject);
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

            // Room 105: Room door leaf removed per user review (2026-12-01); keep exposed hinges, ceiling soffit beam & junction box
            Transform retiredRoom105Door = roomsGroup.Find("Hotel_Room105_StaticDoorLeaf");
            if (retiredRoom105Door != null) UnityEngine.Object.DestroyImmediate(retiredRoom105Door.gameObject);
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

        private static void BuildOrUpdateElevatorBay(
            Transform elevGroup, string bayPrefix, float centerZ, RemanenciaVisualMaterials mats, bool isOperationalBay)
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
            // Both indicator housings are straight and level; Bay 1 displays live cabin floor ("PB", "1".."4"),
            // while Bay 2 displays alternating "SIN SERVICIO" / "NO SERVICE" LED alerts.
            EnsureHotelBox(elevGroup, $"{bayPrefix}_IndicatorHousing",
                new Vector3(3.43f, BaseY + 2.45f, centerZ), Quaternion.identity, new Vector3(0.04f, 0.16f, 0.56f),
                mats.IndustrialMetal, keepCollider: false);

            // Orient cube +Z face toward +X (East lobby) so the LED textures render upright & non-mirrored.
            Material initialStripMat = isOperationalBay ? mats.ElevatorIndicatorActive : mats.ElevatorIndicatorSinServicio;
            GameObject stripGo = EnsureHotelBox(elevGroup, $"{bayPrefix}_IndicatorStrip",
                new Vector3(3.455f, BaseY + 2.45f, centerZ), Quaternion.Euler(0f, 90f, 0f), new Vector3(0.44f, 0.07f, 0.012f),
                initialStripMat, keepCollider: false);

            RemanenciaElevatorIndicatorController indCtrl = stripGo.GetComponent<RemanenciaElevatorIndicatorController>();
            if (indCtrl == null) indCtrl = stripGo.AddComponent<RemanenciaElevatorIndicatorController>();
            indCtrl.targetRenderer = stripGo.GetComponent<Renderer>();
            if (isOperationalBay)
            {
                indCtrl.mode = ElevatorIndicatorMode.LiveFloorTracking;
                indCtrl.cabinRootSearchName = UpperPassengerElevatorCabinRootName;
                Transform archRoot = elevGroup.parent != null ? elevGroup.parent.parent : null;
                indCtrl.trackedCabinRoot = archRoot != null ? archRoot.Find(UpperPassengerElevatorCabinRootName) : null;
                indCtrl.floorElevationsY = new float[] { -50.000f, -46.440f, -42.880f, -39.320f, -35.760f };
                indCtrl.floorMaterials = mats.ElevatorFloorIndicators;
                indCtrl.sinServicioMaterial = null;
                indCtrl.noServiceMaterial = null;
            }
            else
            {
                indCtrl.mode = ElevatorIndicatorMode.OutOfServiceAlternating;
                indCtrl.trackedCabinRoot = null;
                indCtrl.floorMaterials = null;
                indCtrl.sinServicioMaterial = mats.ElevatorIndicatorSinServicio;
                indCtrl.noServiceMaterial = mats.ElevatorIndicatorNoService;
                indCtrl.alternateIntervalSeconds = 3.0f;
            }
            indCtrl.ApplyImmediate();
        }

        // Visual-only architectural framing & storytelling for the Elevator Waiting Lobby and abandoned Bay 2 shaft.
        // Lives in sibling subgroup Hotel_ElevatorLobby_Details under Hotel_GroundFloor_Architecture so
        // Hotel_Elevator_Core preserves its exact 35-child invariant and Bay 2 stays 100% collider-free.
        private static void BuildOrUpdateElevatorLobbyDetails(Transform hotelRootTf, RemanenciaVisualMaterials mats)
        {
            Transform grp = EnsureHotelSubgroup(hotelRootTf, "Hotel_ElevatorLobby_Details");

            // 1. Exposed unfinished steel ceiling structure bridging the front header beam (X=5.35) to the core (X=3.40),
            //    matching Reception A1's exposed-construction aesthetic while staying strictly clear of Fixture #2 (X=4.65, Z=6.80),
            //    Hotel_Sign_ElevatorsHeader (X=3.435, Y=2.66), and Hotel_Elec_ElevatorJunctionBox (Z=9.05).
            EnsureHotelBox(grp, "ElevatorLobby_SteelJoist_West",
                new Vector3(4.02f, CeilingY - 0.09f, 6.80f), Quaternion.identity, new Vector3(0.09f, 0.14f, 5.16f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(grp, "ElevatorLobby_SteelJoist_East",
                new Vector3(5.05f, CeilingY - 0.09f, 6.80f), Quaternion.identity, new Vector3(0.09f, 0.14f, 5.16f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(grp, "ElevatorLobby_TieBeam_South",
                new Vector3(4.36f, CeilingY - 0.09f, 4.30f), Quaternion.identity, new Vector3(1.92f, 0.14f, 0.10f),
                mats.IndustrialMetal, keepCollider: false);
            EnsureHotelBox(grp, "ElevatorLobby_TieBeam_North",
                new Vector3(4.36f, CeilingY - 0.09f, 9.30f), Quaternion.identity, new Vector3(1.92f, 0.14f, 0.10f),
                mats.IndustrialMetal, keepCollider: false);
            // Galvanized ceiling conduit tray running N-S between the west joist and the hanging utility lamp
            EnsureHotelBox(grp, "ElevatorLobby_CeilingCableTray",
                new Vector3(4.24f, CeilingY - 0.15f, 6.80f), Quaternion.identity, new Vector3(0.18f, 0.035f, 4.86f),
                mats.IndustrialMetal, keepCollider: false);
            float[] hangerZs = { 4.80f, 6.80f, 8.80f };
            for (int i = 0; i < hangerZs.Length; i++)
            {
                EnsureHotelBox(grp, $"ElevatorLobby_TrayHanger_{i}",
                    new Vector3(4.24f, CeilingY - 0.075f, hangerZs[i]), Quaternion.identity, new Vector3(0.03f, 0.15f, 0.03f),
                    mats.IndustrialMetal, keepCollider: false);
            }

            // 2. Brushed-metal bezel trim framing the central hall-call plate + machined sill track grooves
            EnsureHotelBox(grp, "ElevatorLobby_CallPanelBezel",
                new Vector3(3.426f, BaseY + 1.18f, 6.80f), Quaternion.identity, new Vector3(0.014f, 0.29f, 0.17f),
                mats.ElevatorDoorMetal, keepCollider: false);
            EnsureHotelBox(grp, "ElevatorBay1_SillTrackGrooveA",
                new Vector3(3.26f, BaseY + 0.025f, 5.75f), Quaternion.identity, new Vector3(0.016f, 0.003f, 1.46f),
                mats.CeilingVoid, keepCollider: false);
            EnsureHotelBox(grp, "ElevatorBay1_SillTrackGrooveB",
                new Vector3(3.33f, BaseY + 0.025f, 5.75f), Quaternion.identity, new Vector3(0.016f, 0.003f, 1.46f),
                mats.CeilingVoid, keepCollider: false);
            EnsureHotelBox(grp, "ElevatorBay2_SillTrackGroove",
                new Vector3(3.24f, BaseY + 0.025f, 7.85f), Quaternion.identity, new Vector3(0.022f, 0.003f, 1.44f),
                mats.CeilingVoid, keepCollider: false);

            // 3. Bay 2 abandoned unfinished shaft storytelling (100% visual, keepCollider: false, zero traversal obstruction)
            // Weathered black/ochre hazard strip along the open Bay 2 threshold sill
            EnsureHotelBox(grp, "ElevatorBay2_ThresholdHazardStrip",
                new Vector3(3.36f, BaseY + 0.026f, 7.85f), Quaternion.identity, new Vector3(0.14f, 0.003f, 1.42f),
                mats.ElevatorHazardStripe, keepCollider: false);

            // Oil/grease & construction-dust decal on Bay 2 pit floor
            Mesh decalQuad = EnsureEcologyMeshAsset(DecalQuadMeshPath, BuildProceduralDecalQuadMesh);
            EnsureOrganicMeshObject(grp, "ElevatorBay2_PitGreaseStain", decalQuad, mats.ElevatorPitStain,
                new Vector3(2.14f, BaseY + 0.004f, 7.98f), Quaternion.Euler(90f, 14f, 0f), new Vector3(1.55f, 1.65f, 1f));

            // Twin hydraulic pit buffers tucked flush against Bay 2's west rear wall (X=1.42, clear of primary shaft zone)
            Mesh pipeCylMesh = EnsureEcologyMeshAsset(PipeCylinderMeshPath, BuildProceduralPipeCylinderMesh);
            float[] bufferZs = { 7.42f, 8.28f };
            for (int i = 0; i < bufferZs.Length; i++)
            {
                float bz = bufferZs[i];
                EnsureHotelBox(grp, $"ElevatorBay2_PitBufferBase_{i}",
                    new Vector3(1.42f, BaseY + 0.018f, bz), Quaternion.identity, new Vector3(0.24f, 0.036f, 0.24f),
                    mats.IndustrialMetal, keepCollider: false);
                EnsureOrganicMeshObject(grp, $"ElevatorBay2_PitBufferSpring_{i}", pipeCylMesh, mats.PipeCopperRust,
                    new Vector3(1.42f, BaseY + 0.16f, bz), Quaternion.identity, new Vector3(0.095f, 0.26f, 0.095f));
                EnsureOrganicMeshObject(grp, $"ElevatorBay2_PitBufferCap_{i}", pipeCylMesh, mats.CeilingVoid,
                    new Vector3(1.42f, BaseY + 0.30f, bz), Quaternion.identity, new Vector3(0.115f, 0.045f, 0.115f));
            }

            // Retired per user visual review (2026-12-01): remove torn caution tape from Bay 2 frame.
            Transform retiredTape = grp.Find("ElevatorBay2_TornCautionTapeN");
            if (retiredTape != null) UnityEngine.Object.DestroyImmediate(retiredTape.gameObject);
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
            // White-line fix (2026-12-01, second visual error): EnsureHotelWallSegment
            // makes each wall box len + thickness*0.5 long, so a side wall given the
            // door edge as its endpoint extends thickness*0.25 (55 mm) INTO the
            // opening, past the dark metal jamb (which only covers 47.5 mm of it).
            // The exposed 7.5 mm strip of near-white plaster/concrete (WallPlaster
            // 0.95, WallConcrete 0.94) at the inner edge of every jamb — plus the
            // wall's white cut face — reads as a thin bright white line on every
            // door frame, and the solid wall collider intrudes 55 mm into the
            // doorway. So the side walls are shortened here by thickness*0.25 at
            // the door end only, ending exactly flush at the opening (same pattern
            // Room 111-B already uses: "Wall ends trimmed flush to doorway opening").
            // The far ends keep their overlap (corners stay sealed); the jamb and
            // transom still overlap the wall end, so no gap opens.
            if (doorMinX - minX > 0.05f)
            {
                EnsureHotelWallSegment(parent, $"{prefix}_Left", new Vector2(minX, z), new Vector2(doorMinX - thickness * 0.25f, z), thickness, wallMat, baseMat);
            }
            if (maxX - doorMaxX > 0.05f)
            {
                EnsureHotelWallSegment(parent, $"{prefix}_Right", new Vector2(doorMaxX + thickness * 0.25f, z), new Vector2(maxX, z), thickness, wallMat, baseMat);
            }

            float doorWidth = doorMaxX - doorMinX;
            float doorCenterX = 0.5f * (doorMinX + doorMaxX);
            const float doorHeight = 2.20f;
            float transomH = ClearHeight - doorHeight; // 0.65m

            EnsureHotelBox(parent, $"{prefix}_Transom",
                new Vector3(doorCenterX, BaseY + doorHeight + transomH * 0.5f, z), Quaternion.identity,
                new Vector3(doorWidth + 0.04f, transomH, thickness - 0.01f), wallMat, keepCollider: false);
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
                    if (col == null)
                    {
                        // Creation-time initial state only (method change
                        // 2026-11-30): a new collider starts enabled and
                        // solid. An EXISTING collider keeps the state it
                        // already has — another system may have disabled it
                        // on purpose, and forcing enabled = true here would
                        // undo that (the 2026-11-30 elevator regression:
                        // the 07.29-disabled static door leaves came back
                        // as invisible but solid walls).
                        col = go.AddComponent<BoxCollider>();
                        col.enabled = true;
                    }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }


        private static string EnsureBrushedElevatorSteelTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 512;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                // Subtle chest-height hand-wear & lower kick-scuff gradients
                float chestWear = Mathf.Exp(-Mathf.Pow((ny - 0.52f) / 0.14f, 2f)) * 0.035f;
                float kickDark = ny < 0.14f ? (0.14f - ny) * 0.42f : 0f;

                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    // Vertical brushed stainless steel grain
                    float streak = (PeriodicHash(x, y / 10, w, h / 10 + 1, 7103) - 0.5f) * 0.07f;
                    float fine = (PeriodicHash(x, y, w, h, 7127) - 0.5f) * 0.025f;
                    float smudge = (PeriodicFbm(nx, ny, 4, 4, 3, 7151) - 0.5f) * 0.07f;

                    float v = 0.56f + streak + fine + smudge - chestWear - kickDark;

                    // Crisp dark rubber astragal / bevel edges along left & right leaf borders so telescopic leaves read clearly
                    bool outerAstragal = x < 7 || x >= w - 7;
                    bool innerBevel = (x >= 7 && x < 11) || (x >= w - 11 && x < w - 7);
                    bool topBotTrim = y < 6 || y >= h - 6;
                    if (outerAstragal) v = 0.14f + fine;
                    else if (innerBevel) v += 0.06f;
                    else if (topBotTrim) v *= 0.65f;

                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(v * 0.96f),
                        Mathf.Clamp01(v * 0.99f),
                        Mathf.Clamp01(v * 1.03f)));
                }
            }

            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureElevatorOutOfServiceSignTexture(string assetPath, int w, int h, string line1, string line2)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color bg = new Color(0.15f, 0.155f, 0.165f);
            Color borderCol = new Color(0.42f, 0.43f, 0.44f);
            Color warnBand = new Color(0.56f, 0.21f, 0.14f); // weathered industrial rust-red warning band
            Color inkMain = new Color(0.92f, 0.90f, 0.84f);
            Color inkSub = new Color(0.76f, 0.75f, 0.72f);
            Color arrowCol = new Color(0.88f, 0.56f, 0.20f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 5 || x >= w - 5 || y < 5 || y >= h - 5;
                    bool topWarn = !border && (y >= h - 22 || y < 18);
                    float grain = (PeriodicHash(x, y, w, h, 8317) - 0.5f) * 0.055f;
                    float wear = PeriodicFbm((float)x / w, (float)y / h, 5, 3, 3, 8353);
                    float dust = wear > 0.64f ? (wear - 0.64f) * 0.18f : 0f;

                    Color c = border ? borderCol : (topWarn ? warnBand : bg);
                    // Diagonal hazard scuffs on top/bottom warning bars
                    if (topWarn && ((x + y) / 14) % 2 == 0)
                    {
                        c = Color.Lerp(c, new Color(0.16f, 0.14f, 0.13f), 0.55f);
                    }
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(c.r + grain + dust),
                        Mathf.Clamp01(c.g + grain + dust),
                        Mathf.Clamp01(c.b + grain + dust)));
                }
            }

            // Text block slightly left-shifted to make room for a bold right-pointing arrow toward Bay 2
            int textRegionW = w - 62;
            DrawBitmapTextCentered(tex, textRegionW, h, line1, h / 2 + 8, 3, inkMain, fadeLastChar: false);
            DrawBitmapTextCentered(tex, textRegionW, h, line2, h / 2 - 22, 2, inkSub, fadeLastChar: false);

            // Crisp right-pointing directional arrow ("->") on the right side pointing directly toward Bay 2
            int ax0 = w - 54;
            int axTip = w - 16;
            int ayMid = h / 2;
            for (int y = ayMid - 22; y <= ayMid + 22; y++)
            {
                for (int x = ax0; x <= axTip; x++)
                {
                    bool shaft = x < axTip - 16 && Mathf.Abs(y - ayMid) <= 5;
                    int dxFromTip = axTip - x;
                    bool head = x >= axTip - 20 && Mathf.Abs(y - ayMid) <= dxFromTip;
                    if (shaft || head)
                    {
                        tex.SetPixel(x, y, arrowCol);
                    }
                }
            }

            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureElevatorIndicatorTextTexture(string assetPath, string text, bool redAlertStyle)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 320, h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color glassBg = new Color(0.05f, 0.042f, 0.04f);
            Color ledOffGrid = redAlertStyle ? new Color(0.11f, 0.055f, 0.05f) : new Color(0.09f, 0.075f, 0.055f);
            Color ledColor = redAlertStyle ? new Color(1.00f, 0.30f, 0.20f) : new Color(1.00f, 0.72f, 0.28f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool dotGrid = (x % 6 == 2) && (y % 6 == 2) && x > 10 && x < w - 10 && y > 6 && y < h - 6;
                    tex.SetPixel(x, y, dotGrid ? ledOffGrid : glassBg);
                }
            }

            // Auto-scale crisp 5x7 dot-matrix LED text to fit comfortably with generous margins
            int charCount = Mathf.Max(1, text.Length);
            int scale = Mathf.Clamp((w - 28) / (charCount * 6), 2, 5);
            int startY = (h - 7 * scale) / 2;
            DrawBitmapTextCentered(tex, w, h, text, startY, scale, ledColor, fadeLastChar: false);

            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureElevatorHazardStripeTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color ochre = new Color(0.58f, 0.44f, 0.14f); // dusty muted construction yellow-ochre
            Color dark = new Color(0.11f, 0.11f, 0.12f);
            Color dustCol = new Color(0.32f, 0.31f, 0.29f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool yellowStripe = (((x + y * 2) / 32) % 2) == 0;
                    float grime = PeriodicFbm((float)x / w, (float)y / h, 6, 3, 3, 9109);
                    float grain = (PeriodicHash(x, y, w, h, 9133) - 0.5f) * 0.06f;
                    Color c = yellowStripe ? ochre : dark;
                    if (grime > 0.56f) c = Color.Lerp(c, dustCol, (grime - 0.56f) * 1.45f);
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(c.r + grain),
                        Mathf.Clamp01(c.g + grain),
                        Mathf.Clamp01(c.b + grain)));
                }
            }

            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureElevatorPitStainTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                float ny = ((float)y / h - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float nx = ((float)x / w - 0.5f) * 2f;
                    float dist = Mathf.Sqrt(nx * nx * 1.1f + ny * ny * 0.9f);
                    float n = PeriodicFbm((float)x / w, (float)y / h, 5, 5, 4, 9419);
                    float mask = Mathf.Clamp01((0.92f - dist + (n - 0.5f) * 0.55f) * 1.4f);
                    float oilCore = Mathf.Clamp01((0.48f - dist + (n - 0.5f) * 0.35f) * 2.0f);
                    float alpha = Mathf.Clamp01(mask * 0.52f + oilCore * 0.26f);
                    Color c = Color.Lerp(new Color(0.18f, 0.17f, 0.15f, alpha), new Color(0.06f, 0.06f, 0.065f, alpha), oilCore);
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
                case 'W': return new[] { "10001", "10001", "10001", "10101", "10101", "11011", "10001" };
                case 'X': return new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" };
                case 'Y': return new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" };
                case 'Z': return new[] { "11111", "00001", "00010", "00100", "01000", "10000", "11111" };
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

            int fixtureCount = 0;
            for (int i = 0; i < lights.childCount; i++)
            {
                if (lights.GetChild(i).name.StartsWith("Backrooms_FluorPanel_", StringComparison.Ordinal))
                {
                    fixtureCount++;
                }
            }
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
                      missingVoidCount == 0 &&
                      crookedHatchCount == 0 &&
                      fixtureCount == 24 &&
                      fixtureLights.Length == 16 &&
                      flickers.Length >= 5 &&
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

            // Elevator regression fix (2026-11-30): the architecture migrate
            // above used to re-enable the legacy static Bay 1/Bay 2 door
            // leaves' colliders via EnsureHotelBox (keepCollider: true
            // forced col.enabled = true), undoing the 07.29 DoorsBuilder
            // disable — the leaves became invisible walls across the doorway
            // and the player could no longer enter Bay 1 (nor the open Bay 2
            // shaft). EnsureHotelBox no longer forces enabled on existing
            // objects (method change 2026-11-30: helpers preserve state),
            // but the disable is still re-applied here as a safety net, in
            // case any other migrate path ever re-enables them.
            ReapplyElevatorStaticDoorDisable(shellRoot, hotelRoot);

            // Ceiling holes (2026-11-30): seal the two "missing tile" black
            // voids + crooked falling panels — Lorenzo wants the ceiling
            // restored as if the holes never existed. The continuous
            // Backrooms_Ceiling slab underneath is intact, so destroying the
            // void and the tilted panel restores the ceiling. Destroy ALL
            // matches (the names are duplicated: two voids, two tiles).
            DestroyAllNamedChildren(shellRoot, "Backrooms_MissingTileVoid");
            DestroyAllNamedChildren(shellRoot, "Backrooms_CrookedCeilingTile");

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

            // Corrections (2026-11-30, after Lorenzo's Unity review): the pilot objects
            // being re-authored are removed first so the corrected versions are rebuilt
            // fresh — the old dust system (magenta, too dense) and the old floating
            // graffiti plane. (The retired insulation strips are removed by
            // BuildOrUpdateReceptionExposedCeiling, above, via the architecture migrate.)
            Transform pilotRootOld = hotelRoot.Find("Hotel_Reception_AmbiencePilot");
            if (pilotRootOld != null)
            {
                Transform oldDust = pilotRootOld.Find("ReceptionAmbience_DustMotes");
                if (oldDust != null) UnityEngine.Object.DestroyImmediate(oldDust.gameObject);
                Transform oldGraffiti = pilotRootOld.Find("PilotGraffiti_Prayer");
                if (oldGraffiti != null) UnityEngine.Object.DestroyImmediate(oldGraffiti.gameObject);
                // Second-round corrections (2026-11-30): the removed pillar stains
                // (W_B, E_A, and the old E_B, replaced by the single small east
                // stain) — otherwise they would linger in the saved scene forever,
                // since the base builder no longer creates them.
                foreach (string retiredStain in new[] { "PilotPillarStain_W_B", "PilotPillarStain_E_A", "PilotPillarStain_E_B" })
                {
                    Transform oldStain = pilotRootOld.Find(retiredStain);
                    if (oldStain != null) UnityEngine.Object.DestroyImmediate(oldStain.gameObject);
                }
            }

            // Rebuild both upgraded fire extinguishers (ground floor elevator-core south wall +
            // 1st-floor elevator waiting lobby east wall). Destroy + rebuild keeps migrate idempotent.
            Transform propsRoot = root.transform.Find("Backrooms_OrdinaryLiminalProps");
            if (propsRoot != null)
            {
                Transform oldExtinguisher = propsRoot.Find("BackroomsProp_FireExtinguisher");
                if (oldExtinguisher != null) UnityEngine.Object.DestroyImmediate(oldExtinguisher.gameObject);
                Transform oldUpperExt = propsRoot.Find("BackroomsProp_FireExtinguisher_UpperFloor");
                if (oldUpperExt != null) UnityEngine.Object.DestroyImmediate(oldUpperExt.gameObject);
                BuildFireExtinguisher(propsRoot);
            }

            RemanenciaVisualMaterials mats = EnsureRemanenciaVisualAssets();
            BuildOrUpdateReceptionAmbiencePilot(hotelRoot, mats);
            BuildOrUpdateExpandedDampStains(hotelRoot);

            // A4: lower the uniform ambient so the remaining lamps + entrance light dominate.
            RenderSettings.ambientIntensity = ReceptionAmbienceAmbientIntensity;
            // Suppress outdoor skybox IBL reflections inside the enclosed hotel scene as well.
            RenderSettings.reflectionIntensity = SecretBackroomsTransitionController.RemanenciaLevel0ReflectionIntensity;
        }

        // Re-applies the 07.29 DoorsBuilder disable of the legacy static
        // elevator door leaves (see MigrateReceptionAmbiencePilotInOpenScene).
        // Safety net: EnsureHotelBox no longer re-enables existing colliders
        // (method change 2026-11-30), but this guarantees the leaves stay
        // off after any migrate run. Gated on the working 07.29 doors
        // existing: without them the static leaves are the only thing
        // keeping the player out of the shaft, so they must stay solid.
        private static void ReapplyElevatorStaticDoorDisable(Transform shellRoot, Transform hotelRoot)
        {
            Transform doorsRoot = shellRoot.Find(UpperPassengerElevatorDoorsRootName);
            if (doorsRoot == null || doorsRoot.Find("Bay1Doors_LowerLanding") == null) return;
            Transform elevGroup = hotelRoot.Find("Hotel_Elevator_Core");
            if (elevGroup == null) return;
            DisableElevatorStaticLeaf(elevGroup.Find("Hotel_ElevatorBay_1_DoorLeafS"), disableCollider: true);
            DisableElevatorStaticLeaf(elevGroup.Find("Hotel_ElevatorBay_1_DoorLeafN"), disableCollider: true);
            DisableElevatorStaticLeaf(elevGroup.Find("Hotel_ElevatorBay_1_CenterSeam"), disableCollider: false);
            DisableElevatorStaticLeaf(elevGroup.Find("Hotel_ElevatorBay_2_DoorLeafS"), disableCollider: true);
            DisableElevatorStaticLeaf(elevGroup.Find("Hotel_ElevatorBay_2_DoorLeafN"), disableCollider: true);
            DisableElevatorStaticLeaf(elevGroup.Find("Hotel_ElevatorBay_2_CenterSeam"), disableCollider: false);
        }

        private static void DisableElevatorStaticLeaf(Transform target, bool disableCollider)
        {
            if (target == null) return;
            MeshRenderer mr = target.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
            if (disableCollider)
            {
                Collider col = target.GetComponent<Collider>();
                if (col != null) col.enabled = false;
            }
        }

        private static void DestroyAllNamedChildren(Transform parent, string name)
        {
            if (parent == null) return;
            var doomed = new List<Transform>();
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (string.Equals(child.name, name, StringComparison.Ordinal)) doomed.Add(child);
            }
            foreach (Transform t in doomed) UnityEngine.Object.DestroyImmediate(t.gameObject);
        }

        // A1: exposed steel structure + air duct + hanging fiberglass insulation
        // replacing the retired floating reception canopy (same ceiling volume).
        private static void BuildOrUpdateReceptionExposedCeiling(Transform lobbyGroup, RemanenciaVisualMaterials mats)
        {
            Material steelMat = mats.IndustrialMetal;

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
            // REMOVED 2026-11-30 (after Lorenzo's Unity review): the yellowish
            // fiberglass insulation strips are gone — he never liked them, they
            // always read as yellow squares falling from the ceiling and blocked
            // the view of other elements. The beams and duct above stay; the
            // strips hung below the ceiling slab, so removing them leaves no hole.
            // All retired strips are destroyed here (this runs through the migrate).
            foreach (string retired in new[] { "Hotel_Reception_Insulation_A", "Hotel_Reception_Insulation_A_Fray", "Hotel_Reception_Insulation_B", "Hotel_Reception_Insulation_B_Fray", "Hotel_Reception_Insulation_C", "Hotel_Reception_Insulation_D", "Hotel_Reception_Insulation_E" })
            {
                Transform old = lobbyGroup.Find(retired);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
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
            string dustDotTexPath = EnsurePilotDustDotTexture(PilotDustDotTexPath);
            AssetDatabase.Refresh();
            ConfigureAlphaDecalTextureImporter(stainTexPath);
            ConfigureAlphaDecalTextureImporter(featherTexPath);
            ConfigureAlphaDecalTextureImporter(graffitiTexPath);
            ConfigureAlphaDecalTextureImporter(dustDotTexPath);
            Material stainMat = CreateAlphaBlendedDecalMat(AnomalySurfaceStainMatPath, stainTexPath, Color.white, 0.18f, renderQueue: 3001);
            Material featherMat = CreateAlphaBlendedDecalMat(PilotFeatherMassMatPath, featherTexPath, Color.white, 0.10f, renderQueue: 3001);
            Material graffitiMat = CreateAlphaBlendedDecalMat(ReceptionGraffitiMatPath, graffitiTexPath, Color.white, 0.08f, renderQueue: 3002);
            // MIRROR FIX (2026-11-30, second round, after Lorenzo's Unity review):
            // the graffiti read BACKWARDS in-game. Diagnosis, verified against the
            // real code and Lorenzo's screenshot: the PNG itself reads correctly,
            // and the RECEPCION sign on a Unity cube at the same yaw (180 deg) reads
            // correctly — but this decal uses the shared procedural quad, whose
            // textured face, yawed 180 deg so it faces the player south of the
            // north wall, presents its texture horizontally mirrored to that
            // observer (a 180 deg yaw flips the texture's u-axis relative to the
            // viewer; a physical printed sheet turned 180 deg about the vertical
            // shows its print mirrored). No rotation alone fixes the quad:
            // identity shows the double-sided back face (also mirrored), and
            // pitch 180 would read left-to-right but upside down. So the sampled
            // texture is pre-flipped horizontally here: scale.x -1 + offset.x 1
            // cancels the yaw mirror and the text reads correctly.
            // CreateTexturedMat resets the scale to (1,1) on every run, so this
            // flip is re-applied right after it, every run — idempotent. Do NOT
            // "fix" this by regenerating the PNG: the PNG is correct as-is.
            if (graffitiMat.HasProperty("_BaseMap")) { graffitiMat.SetTextureScale("_BaseMap", new Vector2(-1f, 1f)); graffitiMat.SetTextureOffset("_BaseMap", new Vector2(1f, 0f)); }
            if (graffitiMat.HasProperty("_MainTex")) { graffitiMat.SetTextureScale("_MainTex", new Vector2(-1f, 1f)); graffitiMat.SetTextureOffset("_MainTex", new Vector2(1f, 0f)); }
            EditorUtility.SetDirty(graffitiMat);
            Material dustMat = CreatePilotDustParticleMaterial(PilotDustMatPath, dustDotTexPath);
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
            // Removed per user visual review (2026-12-01): remove yellowish floor mass beside the elevator damp stain
            // while keeping the adjacent damp stain (PilotFloorDust_ElevatorApron) untouched.
            Transform retiredNorthFeather = pilotRoot.Find("PilotFeatherMass_NorthApron");
            if (retiredNorthFeather != null) UnityEngine.Object.DestroyImmediate(retiredNorthFeather.gameObject);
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

            // --- A3 (corrected 2026-11-30): fictional red prayer graffiti as a decal directly
            // on the north wall, just below the RECEPCIÓN sign — same Z plane as the sign
            // (11.82), flush on the wall, no floating plane, no glass. The sign's bottom
            // edge is BaseY+1.67; the decal sits in the band between the sign and the
            // reveal frame below it. Texture is hand-sprayed letter by letter (see
            // make_graffiti.py): irregular sizes, tilted letters, nothing straight.
            // MIRROR FIX (second round, 2026-11-30): same yaw 180 deg as the sign, but
            // the decal's texture is pre-flipped horizontally on its material (see
            // above) — without it the text reads backwards from the player's side.
            EnsureOrganicMeshObject(pilotRoot, "PilotGraffiti_Prayer", decalQuad, graffitiMat,
                new Vector3(10.8f, BaseY + 1.375f, 11.82f), Quaternion.Euler(0f, 180f, 0f), new Vector3(2.2f, 0.55f, 1f));

            // --- A5 (corrected 2026-11-30, second round): exactly TWO vertical damp
            // stains on the reception walls — one big, one small, in asymmetric,
            // accidental spots. Never a mirrored pair: the big one sits high on
            // the west pilaster, the small one sits low near the floor on the east
            // pilaster, at a different height and Z and about a third of the size.
            // Lorenzo's rule for this kind of ambience: no evident symmetry, nothing
            // repetitive, and less is more in a small area like the reception.
            // (W_B and E_A were removed; the old E_B is removed by the migrate.)
            EnsureOrganicMeshObject(pilotRoot, "PilotPillarStain_W_A", decalQuad, stainMat,
                new Vector3(7.575f, BaseY + 1.15f, 11.0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(0.55f, 1.7f, 1f));
            EnsureOrganicMeshObject(pilotRoot, "PilotPillarStain_E_Small", decalQuad, stainMat,
                new Vector3(14.025f, BaseY + 0.55f, 11.55f), Quaternion.Euler(0f, -90f, -6f), new Vector3(0.34f, 0.85f, 1f));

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

            // --- C1 (corrected 2026-11-30): a few light-grey dust motes falling slowly in
            // small bursts every few seconds — never a continuous magenta stream. The old
            // system had no renderer material assigned, so Unity painted the missing
            // material magenta/pink; the renderer now gets an explicit light-grey
            // particle material (dustMat), and the burst cadence keeps only a couple
            // of motes on screen at a time.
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
            main.duration = 30f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.005f, 0.02f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.02f);
            main.startColor = new Color(0.82f, 0.82f, 0.80f, 0.45f);
            main.gravityModifier = 0.02f;
            main.maxParticles = PilotDustMaxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var dustBurst = new ParticleSystem.Burst(0f, 2);
            dustBurst.cycleCount = 0;
            dustBurst.repeatInterval = PilotDustBurstInterval;
            emission.SetBursts(new ParticleSystem.Burst[] { dustBurst });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6.4f, 2.4f, 2.4f);
            ParticleSystemRenderer dustRenderer = dustGo.GetComponent<ParticleSystemRenderer>();
            if (dustRenderer != null) dustRenderer.sharedMaterial = dustMat;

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

        private static GameObject CreatePrimitivePart(Transform parent, string name, PrimitiveType type,
            Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            SetMat(go, mat);
            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            return go;
        }

        // Error audit (2026-11-30): the old extinguisher was a single floating red
        // prism — it did not read as an extinguisher at all. Rebuilt as a real one:
        // red steel cylinder body, domed top, brass valve, handle + lever, black
        // hose with nozzle, pressure gauge, printed label, wall bracket. Mounted on
        // the south face of the Room 103 corridor wall (Z = -4.4, face at -4.29),
        // in the solid stretch X 12.6..15.20 (door at 15.20..16.60), facing the
        // lobby to the south. All parts are visual only (no colliders).
        // Mirror note: the label box keeps identity rotation — a Unity cube reads
        // correctly on its local +Z face, and +Z here points south toward the
        // player (unlike the RECEPCIÓN sign, which sits on a north wall and needs
        // yaw 180 deg to face the same player). No pre-flip on the label texture.
        private static void BuildFireExtinguisher(Transform parent)
        {
            Material redMat = CreateColorMat(FireExtinguisherRedMatPath, new Color(0.68f, 0.08f, 0.08f), 0.42f, 0.22f);
            Material hoseMat = CreateColorMat(FireExtinguisherHoseMatPath, new Color(0.06f, 0.06f, 0.07f), 0.35f, 0.0f);
            Material steelMat = CreateColorMat(FireExtinguisherSteelMatPath, new Color(0.28f, 0.29f, 0.31f), 0.40f, 0.55f);
            Material brassMat = CreateColorMat(FireExtinguisherBrassMatPath, new Color(0.78f, 0.61f, 0.24f), 0.44f, 0.68f);
            Material gaugeMat = CreateColorMat(FireExtinguisherGaugeMatPath, new Color(0.94f, 0.94f, 0.94f), 0.30f, 0.0f);
            string labelTexPath = EnsureExtinguisherLabelTexture(ExtinguisherLabelTexPath);
            string signTexPath = EnsureExtinguisherWallSignTexture(FireExtinguisherSignTexPath);
            AssetDatabase.Refresh();
            ConfigureSignTextureImporter(signTexPath);
            Material labelMat = CreateTexturedMat(ExtinguisherLabelMatPath, labelTexPath, Color.white, 0.35f, Vector2.one);
            Material signMat = CreateTexturedMat(FireExtinguisherSignMatPath, signTexPath, Color.white, 0.24f, Vector2.one);

            // 1. Ground-floor fire extinguisher: relocated out of the cramped Room 103 corner onto the
            //    prominent South concrete wall of Hotel_ElevatorCore_SouthWall (face at Z=+4.200),
            //    facing South (-Z) directly toward the lobby / guest-corridor junction.
            BuildFireExtinguisherInstance(
                parent, "BackroomsProp_FireExtinguisher",
                new Vector3(2.65f, BaseY + 1.05f, 4.09f), Quaternion.Euler(0f, 180f, 0f),
                redMat, hoseMat, steelMat, brassMat, gaugeMat, labelMat, signMat);

            // 2. First-floor fire extinguisher: mounted on the East wall of UpperElevatorApproach_WaitingArea
            //    (inner face X=+6.200) directly opposite the elevators at Z=+6.800, facing West (-X).
            BuildFireExtinguisherInstance(
                parent, "BackroomsProp_FireExtinguisher_UpperFloor",
                new Vector3(6.09f, -45.35f, 6.80f), Quaternion.Euler(0f, -90f, 0f),
                redMat, hoseMat, steelMat, brassMat, gaugeMat, labelMat, signMat);
        }

        private static void BuildFireExtinguisherInstance(
            Transform parent, string rootName, Vector3 worldPos, Quaternion worldRot,
            Material redMat, Material hoseMat, Material steelMat, Material brassMat,
            Material gaugeMat, Material labelMat, Material signMat)
        {
            GameObject g = new GameObject(rootName);
            g.transform.SetParent(parent, false);
            g.transform.position = worldPos;
            g.transform.rotation = worldRot;

            // Red/white safety sign mounted flush on the wall directly above the extinguisher (local Z = -0.106)
            CreateBox("FireExtinguisher_WallSign", g.transform, new Vector3(0f, 0.45f, -0.105f), new Vector3(0.20f, 0.14f, 0.010f), signMat, keepCollider: false);

            // Heavy steel wall bracket backplate + bottom support shelf + retention collar strap wrapping cylinder
            CreateBox("FireExtinguisher_Bracket", g.transform, new Vector3(0f, -0.02f, -0.098f), new Vector3(0.075f, 0.36f, 0.024f), steelMat, keepCollider: false);
            CreateBox("FireExtinguisher_BracketShelf", g.transform, new Vector3(0f, -0.225f, -0.045f), new Vector3(0.11f, 0.016f, 0.11f), steelMat, keepCollider: false);
            CreatePrimitivePart(g.transform, "FireExtinguisher_StrapClamp", PrimitiveType.Cylinder,
                new Vector3(0f, 0.04f, -0.005f), new Vector3(0.156f, 0.014f, 0.156f), Quaternion.identity, steelMat);

            // Protective black rubber bottom skirt + glossy red main steel cylinder + smooth domed shoulder
            CreatePrimitivePart(g.transform, "FireExtinguisher_BaseSkirt", PrimitiveType.Cylinder,
                new Vector3(0f, -0.205f, 0f), new Vector3(0.150f, 0.020f, 0.150f), Quaternion.identity, hoseMat);
            CreatePrimitivePart(g.transform, "FireExtinguisher_Body", PrimitiveType.Cylinder,
                new Vector3(0f, 0f, 0f), new Vector3(0.146f, 0.205f, 0.146f), Quaternion.identity, redMat);
            CreatePrimitivePart(g.transform, "FireExtinguisher_Dome", PrimitiveType.Sphere,
                new Vector3(0f, 0.205f, 0f), new Vector3(0.146f, 0.088f, 0.146f), Quaternion.identity, redMat);

            // Threaded steel collar + machined brass valve block + safety pin with pull-ring
            CreatePrimitivePart(g.transform, "FireExtinguisher_Neck", PrimitiveType.Cylinder,
                new Vector3(0f, 0.248f, 0f), new Vector3(0.046f, 0.024f, 0.046f), Quaternion.identity, steelMat);
            CreateBox("FireExtinguisher_Valve", g.transform, new Vector3(0f, 0.278f, 0f), new Vector3(0.058f, 0.044f, 0.056f), brassMat, keepCollider: false);
            CreatePrimitivePart(g.transform, "FireExtinguisher_SafetyPinRing", PrimitiveType.Cylinder,
                new Vector3(-0.042f, 0.285f, 0.012f), new Vector3(0.026f, 0.004f, 0.026f), Quaternion.Euler(90f, 0f, 0f), brassMat);

            // Ergonomic carry handle + angled squeeze trigger lever
            CreateBox("FireExtinguisher_Handle", g.transform, new Vector3(-0.048f, 0.284f, 0f), new Vector3(0.115f, 0.014f, 0.028f), steelMat, keepCollider: false);
            GameObject lever = CreateBox("FireExtinguisher_Lever", g.transform, new Vector3(-0.044f, 0.314f, 0f), new Vector3(0.125f, 0.013f, 0.024f), steelMat, keepCollider: false);
            lever.transform.localRotation = Quaternion.Euler(0f, 0f, -19f);

            // Articulated black discharge hose from brass valve -> elbow -> side drop -> retaining clip -> flared nozzle horn
            CreatePrimitivePart(g.transform, "FireExtinguisher_HoseConnector", PrimitiveType.Cylinder,
                new Vector3(0.046f, 0.272f, 0f), new Vector3(0.024f, 0.028f, 0.024f), Quaternion.Euler(0f, 0f, 90f), brassMat);
            CreatePrimitivePart(g.transform, "FireExtinguisher_HoseBendTop", PrimitiveType.Cylinder,
                new Vector3(0.076f, 0.238f, 0.004f), new Vector3(0.022f, 0.048f, 0.022f), Quaternion.Euler(0f, 0f, 28f), hoseMat);
            CreatePrimitivePart(g.transform, "FireExtinguisher_Hose", PrimitiveType.Cylinder,
                new Vector3(0.088f, 0.045f, 0.008f), new Vector3(0.022f, 0.165f, 0.022f), Quaternion.Euler(0f, 0f, 2f), hoseMat);
            CreateBox("FireExtinguisher_HoseClip", g.transform, new Vector3(0.082f, -0.08f, 0.006f), new Vector3(0.032f, 0.022f, 0.034f), steelMat, keepCollider: false);
            CreatePrimitivePart(g.transform, "FireExtinguisher_Nozzle", PrimitiveType.Cylinder,
                new Vector3(0.086f, -0.145f, 0.012f), new Vector3(0.028f, 0.040f, 0.028f), Quaternion.Euler(8f, 0f, 0f), hoseMat);
            CreatePrimitivePart(g.transform, "FireExtinguisher_NozzleHorn", PrimitiveType.Cylinder,
                new Vector3(0.086f, -0.195f, 0.018f), new Vector3(0.044f, 0.028f, 0.044f), Quaternion.Euler(8f, 0f, 0f), hoseMat);

            // Recessed pressure gauge on valve front (steel bezel + white dial + red needle)
            CreatePrimitivePart(g.transform, "FireExtinguisher_GaugeBezel", PrimitiveType.Cylinder,
                new Vector3(0f, 0.278f, 0.030f), new Vector3(0.046f, 0.008f, 0.046f), Quaternion.Euler(90f, 0f, 0f), steelMat);
            CreatePrimitivePart(g.transform, "FireExtinguisher_Gauge", PrimitiveType.Cylinder,
                new Vector3(0f, 0.278f, 0.034f), new Vector3(0.038f, 0.005f, 0.038f), Quaternion.Euler(90f, 0f, 0f), gaugeMat);
            CreateBox("FireExtinguisher_GaugeNeedle", g.transform, new Vector3(0.005f, 0.281f, 0.038f), new Vector3(0.003f, 0.016f, 0.002f), redMat, keepCollider: false);

            // Printed front safety/inspection label (local +Z faces outward toward the player)
            CreateBox("FireExtinguisher_Label", g.transform, new Vector3(0f, -0.01f, 0.074f), new Vector3(0.105f, 0.175f, 0.006f), labelMat, keepCollider: false);
        }

        private static string EnsureExtinguisherWallSignTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 192;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color redBg = new Color(0.66f, 0.09f, 0.09f);
            Color whiteCol = new Color(0.92f, 0.91f, 0.88f);
            Color grimeCol = new Color(0.26f, 0.22f, 0.20f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool outerBorder = x < 8 || x >= w - 8 || y < 8 || y >= h - 8;
                    bool innerFrame = !outerBorder && (x < 14 || x >= w - 14 || y < 14 || y >= h - 14);
                    bool bottomBand = !outerBorder && !innerFrame && y < 62;
                    Color c = outerBorder ? redBg : (innerFrame ? whiteCol : (bottomBand ? whiteCol : redBg));
                    float n = PeriodicFbm((float)x / w, (float)y / h, 4, 4, 3, 6211);
                    float grain = (PeriodicHash(x, y, w, h, 6229) - 0.5f) * 0.04f;
                    if (n > 0.66f) c = Color.Lerp(c, grimeCol, (n - 0.66f) * 0.75f);
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(c.r + grain),
                        Mathf.Clamp01(c.g + grain),
                        Mathf.Clamp01(c.b + grain)));
                }
            }

            // Crisp fire extinguisher pictogram in the upper red zone (rounded shoulder, valve/levers, curved hose & flared horn)
            for (int y = 74; y < 164; y++)
            {
                for (int x = 96; x < 166; x++)
                {
                    bool bodyRect = x >= 112 && x < 140 && y >= 76 && y < 124;
                    float dx = (x - 125.5f) / 14.0f;
                    float dy = (y - 123.5f) / 11.0f;
                    bool dome = y >= 123 && (dx * dx + dy * dy) <= 1.0f;
                    bool neck = x >= 121 && x < 131 && y >= 133 && y < 144;
                    bool upperLever = x >= 125 && x < 149 && y >= 145 && y < 151;
                    bool carryHandle = x >= 125 && x < 146 && y >= 139 && y < 143;
                    bool valveBlock = x >= 118 && x < 132 && y >= 141 && y < 150;
                    // Hose arcing from left of valve down to flared diffuser horn
                    bool hoseTop = x >= 104 && x < 120 && y >= 142 && y < 147;
                    bool hoseDrop = x >= 102 && x < 107 && y >= 112 && y < 145;
                    bool hoseHorn = y >= 98 && y < 114 && Mathf.Abs(x - 104.5f) <= (2.5f + (114 - y) * 0.25f);
                    // Subtle right-side pressure band cutout on body for crisp readability
                    bool bodyLabelCut = x >= 117 && x < 135 && y >= 96 && y < 114;
                    if (((bodyRect || dome) && !bodyLabelCut) || neck || upperLever || carryHandle || valveBlock || hoseTop || hoseDrop || hoseHorn)
                    {
                        tex.SetPixel(x, y, whiteCol);
                    }
                }
            }

            DrawBitmapTextCentered(tex, w, h, "EXTINTOR", 26, 3, redBg, fadeLastChar: false);

            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        // Expanded coherent damp stains across the entire hotel (ground-floor rooms/corridors/service,
        // North Wing M1 near vegetation & fungi without obstructing them, and 1st-floor gallery & elevator lobby).
        private static void BuildOrUpdateExpandedDampStains(Transform hotelRoot)
        {
            string poolTex = EnsureDampStainFloorPoolTexture(DampStainFloorPoolTexPath);
            string runoffTex = EnsureDampStainWallRunoffTexture(DampStainWallRunoffTexPath);
            string seepageTex = EnsureDampStainSeepageTexture(DampStainSeepageTexPath);
            AssetDatabase.Refresh();
            ConfigureAlphaDecalTextureImporter(poolTex);
            ConfigureAlphaDecalTextureImporter(runoffTex);
            ConfigureAlphaDecalTextureImporter(seepageTex);

            Material poolMat = CreateAlphaBlendedDecalMat(DampStainFloorPoolMatPath, poolTex, Color.white, 0.24f, renderQueue: 3001);
            Material runoffMat = CreateAlphaBlendedDecalMat(DampStainWallRunoffMatPath, runoffTex, Color.white, 0.16f, renderQueue: 3001);
            Material seepageMat = CreateAlphaBlendedDecalMat(DampStainSeepageMatPath, seepageTex, Color.white, 0.14f, renderQueue: 3001);

            Mesh decalQuad = AssetDatabase.LoadAssetAtPath<Mesh>(DecalQuadMeshPath)
                ?? EnsureEcologyMeshAsset(DecalQuadMeshPath, BuildProceduralDecalQuadMesh);

            Transform stainRoot = EnsureHotelSubgroup(hotelRoot, "Hotel_DampStains_Expanded");

            // --- A. Ground-floor guest rooms & main corridor (near bath pipes & drains) ---
            // 1. Room 101 bath east wall runoff right behind Hotel_Room101_BathPipeRiser (X=0.84, Z=6.72)
            EnsureOrganicMeshObject(stainRoot, "DampStain_01_Room101_BathPipeWall", decalQuad, runoffMat,
                new Vector3(0.886f, BaseY + 1.38f, 6.72f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.15f, 2.10f, 1f));
            // 2. Room 102 bath floor pool around Hotel_Room102_BathFloorDrain (-8.45, 6.00)
            EnsureOrganicMeshObject(stainRoot, "DampStain_02_Room102_BathDrainFloor", decalQuad, poolMat,
                new Vector3(-8.42f, BaseY + 0.003f, 6.08f), Quaternion.Euler(-90f, 22f, 0f), new Vector3(1.75f, 1.45f, 1f));
            // 3. Room 103 bath west wall seepage beside Hotel_Room103_BathPipeStub (12.76, -5.50)
            EnsureOrganicMeshObject(stainRoot, "DampStain_03_Room103_BathPipeWall", decalQuad, seepageMat,
                new Vector3(12.715f, BaseY + 0.68f, -5.45f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.50f, 1.25f, 1f));
            // 4. Room 106 bath floor seepage near Hotel_Room106_BathPipeRiserA (1.24, -4.85)
            EnsureOrganicMeshObject(stainRoot, "DampStain_04_Room106_BathFloor", decalQuad, poolMat,
                new Vector3(0.52f, BaseY + 0.003f, -4.65f), Quaternion.Euler(-90f, -35f, 0f), new Vector3(1.60f, 1.25f, 1f));
            // 5. Main guest-room corridor floor leak stain near midpoint
            EnsureOrganicMeshObject(stainRoot, "DampStain_05_GuestCorridor_MidFloor", decalQuad, poolMat,
                new Vector3(-2.40f, BaseY + 0.003f, -0.35f), Quaternion.Euler(-90f, 14f, 0f), new Vector3(2.05f, 1.35f, 1f));

            // --- B. Ground-floor service wing (near risers & floor drain) ---
            // 6. North service corridor wall runoff behind Hotel_Plumb_NorthServiceRiserA/B (-12.14, 11.74)
            EnsureOrganicMeshObject(stainRoot, "DampStain_06_ServiceNorth_RiserWall", decalQuad, runoffMat,
                new Vector3(-12.14f, BaseY + 1.48f, 11.84f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1.30f, 2.25f, 1f));
            // 7. SW service hall floor pool near Hotel_Plumb_FloorDrain_ServiceSW (-8.20, -5.80)
            EnsureOrganicMeshObject(stainRoot, "DampStain_07_ServiceSW_DrainFloor", decalQuad, poolMat,
                new Vector3(-7.85f, BaseY + 0.003f, -6.10f), Quaternion.Euler(-90f, 48f, 0f), new Vector3(2.15f, 1.55f, 1f));

            // --- C. North Wing M1 (near courtyard vegetation, maintenance mycelium, utility fungi & Room 107) ---
            // 8. Courtyard floor rainwater seepage beside SW pier & plinth vegetation (does not cover roots/leaves)
            EnsureOrganicMeshObject(stainRoot, "DampStain_08_Courtyard_VegetationPool", decalQuad, poolMat,
                new Vector3(-2.10f, BaseY + 0.003f, 21.15f), Quaternion.Euler(-90f, -18f, 0f), new Vector3(2.25f, 1.75f, 1f));
            // 9. Maintenance corridor wall runoff above the mycelial colony (X=-8.714, Z=21.65, well clear of Z=22.45 doc)
            EnsureOrganicMeshObject(stainRoot, "DampStain_09_MaintCorridor_MyceliumWall", decalQuad, runoffMat,
                new Vector3(-8.714f, BaseY + 1.72f, 21.65f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.25f, 1.95f, 1f));
            // 10. Utility room floor moisture patch adjacent to fungal colonies (offset East so fungi stay 100% clear)
            EnsureOrganicMeshObject(stainRoot, "DampStain_10_UtilityRoom_FungiFloor", decalQuad, seepageMat,
                new Vector3(-14.35f, BaseY + 0.003f, 18.85f), Quaternion.Euler(-90f, 36f, 0f), new Vector3(1.90f, 1.50f, 1f));
            // 11. Room 107 bath floor pool near NorthWing_Room107_BathDrain (14.80, 30.20)
            EnsureOrganicMeshObject(stainRoot, "DampStain_11_Room107_BathFloor", decalQuad, poolMat,
                new Vector3(14.95f, BaseY + 0.003f, 30.55f), Quaternion.Euler(-90f, -28f, 0f), new Vector3(1.65f, 1.35f, 1f));

            // --- D. First Floor (NorthUpperGallery & UpperElevatorApproach, Y = -46.400) ---
            const float upperFloorY = -46.400f;
            // 12. North Upper Gallery floor roof-leak pool
            EnsureOrganicMeshObject(stainRoot, "DampStain_12_UpperGallery_FloorSeep", decalQuad, poolMat,
                new Vector3(2.40f, upperFloorY + 0.004f, 31.10f), Quaternion.Euler(-90f, 19f, 0f), new Vector3(2.10f, 1.45f, 1f));
            // 13. North Upper Gallery north wall vertical roof-seepage runoff (inner face Z = +32.800)
            EnsureOrganicMeshObject(stainRoot, "DampStain_13_UpperGallery_NorthWallRunoff", decalQuad, runoffMat,
                new Vector3(-2.80f, upperFloorY + 1.52f, 32.794f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1.45f, 2.20f, 1f));
            // 14. First-floor elevator waiting lobby south wall rising-damp seepage (inner face Z = +4.200)
            EnsureOrganicMeshObject(stainRoot, "DampStain_14_UpperElevLobby_SouthWall", decalQuad, seepageMat,
                new Vector3(4.65f, upperFloorY + 0.82f, 4.206f), Quaternion.Euler(0f, 0f, 0f), new Vector3(1.80f, 1.40f, 1f));
        }

        private static string EnsureDampStainFloorPoolTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                float ny = ((float)y / h - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float nx = ((float)x / w - 0.5f) * 2f;
                    float dist = Mathf.Sqrt(nx * nx * 0.92f + ny * ny * 1.15f);
                    float fbm = PeriodicFbm((float)x / w, (float)y / h, 5, 5, 4, 4111);
                    float fine = PeriodicFbm((float)x / w, (float)y / h, 11, 11, 3, 4157);
                    float warpedDist = dist - (fbm - 0.5f) * 0.58f - (fine - 0.5f) * 0.16f;

                    float outerMask = Mathf.Clamp01((0.88f - warpedDist) * 2.2f);
                    float darkCore = Mathf.Clamp01((0.52f - warpedDist) * 2.4f);
                    // Subtle pale mineral / efflorescence tide-ring around the dried pool perimeter
                    float tideRing = Mathf.Exp(-Mathf.Pow((warpedDist - 0.72f) / 0.085f, 2f)) * outerMask;

                    Color dampDark = new Color(0.085f, 0.090f, 0.088f);
                    Color dampMid = new Color(0.16f, 0.165f, 0.155f);
                    Color mineralRim = new Color(0.40f, 0.39f, 0.36f);

                    Color c = Color.Lerp(dampMid, dampDark, darkCore);
                    c = Color.Lerp(c, mineralRim, tideRing * 0.42f);
                    float alpha = Mathf.Clamp01(outerMask * 0.46f + darkCore * 0.28f + tideRing * 0.14f);
                    tex.SetPixel(x, y, new Color(c.r, c.g, c.b, alpha));
                }
            }

            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureDampStainWallRunoffTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h; // 1 = top (ceiling/pipe), 0 = bottom
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float dx = Mathf.Abs(u - 0.5f) * 2f;
                    // Vertical drip streaks stretched along Y
                    float streak = PeriodicFbm(u * 1.4f, v * 0.25f, 8, 3, 4, 4327);
                    float blotch = PeriodicFbm(u, v, 5, 5, 4, 4391);

                    // Wider soak near top (v -> 1), tapering into irregular vertical fingers downward
                    float halfWidth = Mathf.Lerp(0.18f, 0.78f, Mathf.Pow(v, 0.75f)) + (streak - 0.5f) * 0.36f;
                    float horizMask = Mathf.Clamp01((halfWidth - dx) * 3.0f);
                    float topFade = Mathf.Clamp01((1.0f - v) * 8.0f);
                    float botFade = Mathf.Clamp01((v - 0.06f + (streak - 0.5f) * 0.28f) * 3.2f);
                    float finger = Mathf.Clamp01((streak - 0.38f) * 2.5f);

                    float density = horizMask * topFade * botFade * (0.55f + 0.45f * finger + (blotch - 0.5f) * 0.3f);
                    float alpha = Mathf.Clamp01(density * 0.62f);

                    Color c = Color.Lerp(new Color(0.17f, 0.165f, 0.15f), new Color(0.08f, 0.085f, 0.08f), Mathf.Clamp01(density * 1.3f));
                    tex.SetPixel(x, y, new Color(c.r, c.g, c.b, alpha));
                }
            }

            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static string EnsureDampStainSeepageTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                float ny = (v - 0.42f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float nx = (u - 0.5f) * 2f;
                    float n1 = PeriodicFbm(u, v, 4, 4, 4, 4621);
                    float n2 = PeriodicFbm(u, v, 9, 9, 3, 4663);

                    float dist = Mathf.Sqrt(nx * nx * 0.85f + ny * ny * 1.25f) - (n1 - 0.5f) * 0.62f;
                    float mask = Mathf.Clamp01((0.84f - dist) * 2.1f);
                    float mottle = Mathf.Clamp01(0.55f + (n2 - 0.5f) * 0.9f);
                    float alpha = Mathf.Clamp01(mask * mottle * 0.62f);

                    // Subtle olive-grey / damp concrete tint for capillary moisture near fungi & baseboards
                    Color c = Color.Lerp(new Color(0.15f, 0.16f, 0.14f), new Color(0.08f, 0.09f, 0.08f), Mathf.Clamp01(mask * 1.2f));
                    tex.SetPixel(x, y, new Color(c.r, c.g, c.b, alpha));
                }
            }

            tex.Apply();
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return assetPath;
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

        // Error audit (2026-11-30): label artwork for the rebuilt fire extinguisher
        // (PIL-generated, embedded as base64 — same pattern as the graffiti).
        private static string EnsureExtinguisherLabelTexture(string pngPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", pngPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, Convert.FromBase64String(ExtinguisherLabelPngBase64));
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

        // Reception pilot (C1, corrected 2026-11-30): procedural soft round light-grey
        // dust dot — a radial gradient fading to transparent. The builder creates it,
        // so the ParticleSystem never depends on Unity's default particle material
        // (missing = magenta). Same procedural pattern as the feather-mass decal.
        private static string EnsurePilotDustDotTexture(string pngPath)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
            float center = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float falloff = Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f);
                    // Light grey dust; alpha carries the soft round shape.
                    tex.SetPixel(x, y, new Color(0.82f, 0.82f, 0.80f, falloff * 0.85f));
                }
            }
            tex.Apply();
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", pngPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return pngPath;
        }

        // Reception pilot (C1, corrected 2026-11-30): explicit light-grey particle
        // material, assigned to the dust ParticleSystemRenderer. A ParticleSystem with
        // no renderer material assigned renders Unity's missing-material magenta — this
        // material is created and assigned explicitly, never the default.
        private static Material CreatePilotDustParticleMaterial(string assetPath, string texPath)
        {
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? FindLitShader();
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(particleShader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (mat.shader != particleShader)
            {
                mat.shader = particleShader;
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            Color dustGrey = new Color(0.82f, 0.82f, 0.80f, 0.55f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", dustGrey);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", dustGrey);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Reception graffiti artwork (PIL-generated, embedded as base64; see ~/workspace/make_graffiti.py).
        // Fictional prayer text — never the real hotel graffiti's wording.
        private const string ReceptionGraffitiPngBase64 =
            "iVBORw0KGgoAAAANSUhEUgAABAAAAAEACAYAAAAtJQQkAAEAAElEQVR4nOz9eZBl25fXh32/a+9z7pDzVJVVlfXqzdNv6pGmaSYh" +
            "RLjBgGxADOEIhwtjhGzkkO1w2IEwkoUcDoUUbYFDHoByeAgIkHAYYYEE3YDdMtDQTf+m9/u93xuq3qvKqsqacs47nLP3Wv7jnJN5" +
            "K18NeYfKqnrvfCKq7pD3nrPvGfda67vWAmpqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampq" +
            "ampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampq" +
            "ampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampq" +
            "ampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampqampq" +
            "ampqampqampqampqampqampqampqampqampeUvi8B1BTU3Nyjp+w9lxGUVNTU1NTU1NTU1PzMlI7AGpqXnAIQAARgI4UHJ23FmFm" +
            "BlXArPg30vIJCB99PTADoICOOPyampqampqampqamheE2gFQU/OCUhn+DTJpizTbIlMtsu2IBkEXYVlm1uuqHXRNuz3VLDeEyhlw" +
            "0nUkgJ92bjolWwQExffVABgs9s26najdHIjP8vfW1NTU1NTUvHxcWVv9fZfXN/7z5z2O58GVtdWvX17f+P7zHkdNzTDUDoCamhcQ" +
            "AZgAfta56TPenT3r3IVl7y/MipxvCOcFSDLgoBft/pbGmw9CuH0vxnvbUTf3VQ/6Zlk8QdQ+AWTR+/l30+QbK85dEtIDpgaoAiFT" +
            "O9iI8eqPsvzafoydWglQU1NTU1NTU3FlbfX3Vc8f5QS4srb6Rwf+/tdOa1ynwZW11a9Xz2snQM3LRO0AqKl5wSCAJtBY8X7ljTR5" +
            "79Uk+bEl7y41yZaQiRACGA0M0RBytV7frLOj8c6tED+8nudX74e4saO6F8zik4z2lPAXk2TtZ9vN333eJ+95oEEU8gEDYkf1wcdZ" +
            "/o//Wa//K1shbMdaBVBTU/MVhAMP/MLbR9RO0pqvIo9TAAwa/xVfRidAbfzXvGz45z2AmiPKXOxqQsFHTTKIoxnI4ZtW5GmXudrA" +
            "gPx71LzwmucDAaRActb7s+83m7/hrTT52VnhsidSktW+NIAg4IXwiUijCZ2ZccnConPnzzv39vUQPriW5R/fi/FuV7UbC0m/AcCV" +
            "tdWfqdb3P7p559stcnpG3LlWoSyQ6m8GxMy4a4AWpQbqmoM1NTVfDaSoiyICUgAKSQIkD98TEq74HB1g2jPr9lR7J1Ff1dR8mfiq" +
            "yv+BlyPyf2Vt9dXL6xufPe9x1Lw41A6A50hl8FeTC0+IA50jnQO8A5wQTsBqP9GVn3UsjDGDRTXECGiuFmMh3TYFNJrFCIvRoNFs" +
            "0BkwcsG4mmdLAvgl7xbfaTZ+4p1G8lvmHM+IwYzUx+4vGgV0YmxOC9Nm4qdnnZxZcm7tapZ992aIn2/HuNs3y/7y2upPD371f3/h" +
            "7I/9Xza321OF8e/x8MRVo1mWmXUUCM/qN9fU1NS8SDjAteimZoSLDUojIX0Ciie8J5wHvSMTT0k9kdIgPdPdWzF8dgfhbl81r5UA" +
            "NTU1LwJX1lZfrR5rJ0BNRe0AOGXKwm50gHihS8mkSUnawsaUsNUCm22RdtNxugE2E6KVkA2CnmZCQhzJ0oCP0SwLhn4O6wdDyEuH" +
            "QKbW6ap2O9BuV9HvqcUA0wBkuVkezEIwU7XSWVBHd587ArDtpPVKkrzxZpr89KyTZZrByJPtm9IRkMJa805Wm+TUnJPl5Tx+cC3P" +
            "Prkf4p1Hfe2VJHmvCbZpZjagO1EAOdDvmnXKiFZ9jNTU1HypEYDTdO1LSfrOqz75qbbIggNTTzgWTnnAWDjwaaZg3I/xzo0Yv9vR" +
            "2MlVQ23819QUXF7f+Gtf5hoALwOX1zc+q43/muPUDoBToqrongCu7SSdFZmaczI3KzI369zctMjsFDndIKYbZNORDQckQgqPZNlG" +
            "oFQili+tyAQwMxhhRlCNMZgd9FT3e2YHmaEfzUJG6x0odvdj3N1X7XTV8q5Zbzfq9r5qLww5abmytvo7q+eX1zd+cTJb6quLB9yi" +
            "uKXX0+Qb8yLnnJkY+bR9Yjieh0qKANISzJ4V/+a0yNKKk0u3QvgRgL3jCziXJG95YXpc4m9m2lM92Ne4m5tmdQrAlwM5yiQaTBU6" +
            "fKh3cs1XmQaYLju3eilJv3bGubXkqDsKUJ03JKAKo8QD0/t3NV69kefXtmPcDXWdlJqah6iN/slzZW31X768vvFLJ/18bfzXHKcu" +
            "AngKCCAJ6WZEWosii2e8Wz6b+AvLTi5MO1lOiNRZkWIoMCEJK6YYZbp/pdbnoLE3WArg8D1jYbgBVIUV7dwMCiBEIPTNesEsi2aW" +
            "A7ob9f6HWf5rV7P8xoFqX084/x80/itKJwDl4eNqMO2g5jEIwGmR1vuN9Ju/sd36QwtOzpV/OtpsZqqkqSGYWTQAJFmkicDTDEVq" +
            "6iBUhcW8aOW3fWC2+7NTrX9Q/fWHveyPtIQLzsyDR+F/mrFn2L+a5//0nxx0/97NEG7XE9uXn4RwbZG2A33Z6UG16PpgikoRZLBC" +
            "GTRw7B05B485gmonQs2XhgTwi84tvps2f/KST781BS5Q6PBQyZ3iqalZF7Z9I+a//mm/9707Mb/TB/r1sV9TU/MsubK2+i9Xz4dx" +
            "AtTUDFIrAJ4hRBHVbQtbK94vXvR+7ZXEv7Po3bkm0U7ItMjvNyttLzMQMNjxkO7AIh/CDgu2H73B0jfgQAHgSo1A4kGk5FSxHhAw" +
            "mRVZuK/6+XoIGx1FhjHn7gmQzjiZFZARlqtZCEWqgkZD1LK/PI4MBUPtHIArHQAr3q+2BLMsov9HBreZRTL2zHa2Q7zdjXHXQEuE" +
            "zWmRhSmRpVTYdkYHKI8cASZihgY5nXjXmgHOXO3nb6BQk7i20IsZB41/ADAydlW3N1VvHhQ1AL7qu+ilxwEy793Cm43kG9PCOQCa" +
            "A3luyHO1GMxCDtNMLQ9qIQC5Fv+iGfKy3kgonAaIZogGxIjCX/AUJ4KWJ3v1unYM1rxQCMA2pXnOJRfOuOTVJmUaZofqu8MPqsKE" +
            "7MG2b8X8e9f6ve/fi+FuBmSjHstX1lbfrZ5fXt/4cIyfUVNT8yXn8vrGLw2rAKipOU7tAHhGCMCUSOadn73k5eLrafre2cSttcXN" +
            "JrBmYW0RACLAZ2VdDSy2sPAIuOoPBF1Ca6RA6iagBnGAW3Bu6b1G8jMtspEVaQgHXUOva9rrqnUyoBsMmcKyYBYiEKIhlu3qKmfA" +
            "Q0bCl116TgBCypRwel7kXAImGMz7NyoI65lt38jDdz/p979zP8TNYNBpkeaq9+fOJf6tZSeXZsQte2FLzFAchSaVM0AAEcAP7Ony" +
            "MDzmbjJjBvS3Y7xxK8s/76h2rM5pfakhgMQxWfLu/DfbyR9cTZJ3HJGURroqzKLCIhDyQiXUycx2g+EgN+1EQycYujnQj0A/qPYL" +
            "JRF6pRMh5GohmMUMpvmREyFTIIuw3Ax5MGQRyKNZHsp6JcEsRjs697/UJ3vNC0sKJAvils/59K1pcWc8kX7BMaoGE6Jntn0z5h98" +
            "2u99924Md3uwE6vnjjNo/FevaydATU3Nk6iN/5pxqR0AzwAHsEE0znq/9Gaj8fZr3r294GU1JdtCkHbCom7PEA78c6QjKMN4AC6v" +
            "b/zi8RoADaIx57h0ybvfOC+yAhRihmjUjNrpRdvuAQ96alt92E4v6kEX6PXMup2il303t8LAiLA8moVgiGpWRhkfUg98qSKIjnAt" +
            "kekZJ6sOktjAzyJVckPnfh6u/ajX/7XP8vzaftSuAeZJuRPjneshv34pSd54JfFfW/LuYpucd7S0qFH1UFrAk3ezGSIYdlXvXA/x" +
            "h3dDvNc3ywxFr9vqYy9D25uahyHAJtmaElluC884Iin/VAiCpHC2VdF9BTIzqMGUgGmRgVTJoa10CkWzo1SCqECAhWDoBbWDDLaX" +
            "m233zXYyxV7PbKenttONutsx3T2Itt9R63TVun2zflWgVK0uTFpzeiSAm3Vudi1NX1/27lJKtEyNg3fF0vi3ntnerZB/8Gm/9527" +
            "MWyMY/zXDE/VOQmPrmNynCfuF3viyxMsoKampuYlpXYATBgHsEU0LiT+7DuN5vuXEv/ujOOSB7yA8qLdTQjQFTnkQysABgv/lY4E" +
            "TpHtNrnYFM6gMiwAGNxUFMwpcMHUFAAtNUYjglm/B9vrqd3vqm31gO1+UcCw2zXrdrV4zA09BbIAy75sqQUCMiVbTXKBNDcYcTcQ" +
            "fbWDO1Gv3s7D7b2onbxsyxfM0I8x7Kse7EbdvhvC7dca6ftrzr0759zZhnBqYLL0ZMyoYNxX3fw8y7//aa//0XaMexHQQeMfKJwB" +
            "tRPg5YFFShATIvVks7TgH1XTwaTIIvLuMH2o6H9e5j7LQ3VHqtN7wIlQGEMMWogKcjPkERYMyIOhH2HdzNDpqW53FFsd1Qe7Qe/t" +
            "Rru/HeP93aj39qLuHaj2QplycBrbqOarSSn9b51zycVzLnm7BVkUmKMcRf9NDSq0PmznVsx/+EnW+/adGG73YP1YH5+nhgPYEKTT" +
            "4mYd4Abu8zoQEDCzh9SDChy2QT6cFxz9s4cDCmWqUvF6QJr08Nyi+q/a94ffrz7zssw9ampqvprUDoAJQgANIDnv/Zn3m81vXEqS" +
            "d2eECwLzxPHibC8GNFAMbqDK8WjLKUKDruxg4AHAiqJxh3J+BzgHOAhZrI8EQQOnpoGZ6LBsRWtCgCZqZDALmdle32yzq9jsw7Z6" +
            "Zvs91YOeodf5EqQWsLCwJCFTR06VaRpm5d/UkB/E+GAzD7c6ZgdxoBhf+Ts0M9PNGLcPTLtbqlt3nbv+app+/ax3r0+LLCdEg6Tj" +
            "4SoHVm9UQBkN2a7Ge5/l4ds/6PV/9W4I93IgP81t8TJzZW31t1fPL69v/KPnN5JHw6IYaeLBZnmMPc1wGSh8dniuRBs8fh5xBrH4" +
            "uDhCHOBBtqpmJTxalqmJGWFqiBHIeoq97Rg/vZfHD25l4ZM7eVjfDHbvwHQvV6v7qtc8ExpAsuTcmbUkfXfOuXMOSKCw6o5YGv/a" +
            "g+3cDvmHn/Z7374TJmf8X17f+LCuAfB0CKAh8GupX/16M/3ZNjmtxb1QoyFaUX9EFWZqUMNhYCBqURlZtXjPDFA1aDTADuuWHP7T" +
            "aKYKmJlpKD5r5Xta1j0JxXKRKyyPhjwCeTDLAxBz0xgVseydW6U2vRDzjZoXjytrq+cvr2/cet7jqPlqUTsAJkgKJGe8X3q32Xj/" +
            "1cS/Ny1cFJiAfCEv/QaYEipFf+NxiwDQkb5FtlxRjr7qG/+oX26lc+BwlVLI+hpl7wMBKCycAzBgSoHFWFS/BwA5llqw0wPuD5Na" +
            "EA0xosg9flRqwenfrAsDKZj1egoHQzCaEWAw9PfM7u+Z7eRA/rixRUC7ar1cw539qLv3ot5ZS9zViz55b9G5803hVCJFi0kW577C" +
            "oEE1y2D97RBvfR7Cdz7Nsh9shHinXxS1egGP3BePQeO/ev2iOQGKbiRIHZEWLx97fj6NIb7DqlvJ4UPV3cRXqSksGqu3HBZnxZ9d" +
            "TeSbr6X+wf0Qf/RZFv759Sx8+CCPtw9U90pFQH1M1kyEBEhmnVu4mDTeXnHu9QRoQw1V9N/UTIXaM9u5HfOPPu33v30nhFuTjvzX" +
            "Rv/TIUBPSc56f+GbzeT3Ljq5cPgnA8pKyoIBR+Px6D4KxwAMsAVp/LkH2v93rZIHFMY/FFArAgdqsKDGEGFRzXIl+0G1lxu6Eehk" +
            "ageZ2U7XbLdr2D2Ice9Asb+n2jmI1uvD+pmi24f2+lqkNpXr+dJdw66srX6zen55feO7z3MsLxNX1lbPV4+1E6DmNKkdABMiAWTe" +
            "uek3G8mbr6bJ+9NOlsTMES+m8Q+UxedACuiE4xcB9GDaEJkubHNUDoAn8bi/KwYkdCzUA4kjEpAsopflBO0oteB8lVqgqVGNyM36" +
            "/aPUgs0+sF0oB6zbM+t2zHpdtW5u6A6mFuRmeb8oVnYqEUcDLKrmD0K8/WGW/f0GmJaWEgmIGnQz6s2tGLeCanzSRjXAciDsqR50" +
            "TXvbGjev5+HaGeeXlr1fnXM8PyWy4skpA0JQ3duNunE/xJt3Nd6+F+LdXY272TFD6/L6xvfrGgAvNwTpyUQKJcjzLERSyWTjwEsC" +
            "oCcaDkwaiczOOLeynLjX11L/g896+T+9loUf3g/xXqbWq2XXNePiAGlT2hdc8up5l7zfhCxQjZDy1gJAhdo329kI+UefZr1v3wnh" +
            "VreW/T83CDAFWm1yqS2yUBn2j1C24bFvARBL/g0AWJLGn1Pm/0n1/oDz/yhib4hg4QsCqNEslOqCoIZczbIc1ouGXh/WzdQ6XbNO" +
            "T21vX+3BdtRb90LcuB90q6N2cGDW6an2Y+EM0Bd0ejgUg8Z/9bp2ApyMy+sbt2rjv+Z5UDsAJgABtEQaF1J//rU0+dqcyIoz889w" +
            "jj1gGz80jON/f+pyrMj5dVJ4zkd2ApSFeRpNYL5cyrgTpMf9BrOH+9F/IbXACi8BDZzSo9SCaAYYzamR0SxksP2e2lZHcT+DbXfN" +
            "9vqqBzuq9zdC/GxHbT+cwkTPAPTNwnqeb2zG+Mus8qyLUCkNsNzQ78TYyfHIvO0voIBmBt2OurcXtfMg6p1mnl9tCKdSsOkID9AM" +
            "lvfVOh2zTke1l1khtX7Uxq+N/pcaCuA8kUzC2fcMGIjUEQK4huNMIvJaW2RxQWR1wfsLH/b7//RWFj7vRuuGE54LNTXHKdL12Djr" +
            "knMXk8a3ZkXWHJCYHCrXNKqFPrC3EcPHn2b979TG//OnSpcr4gBVfv/w+faR+V9wlvybkflfQFlPZ2Ad1WN1OSIKSaIAgCeTh+oA" +
            "gHqY1lSoB9TMVMGQm3U7ppu7wTa2o97ZVLt5Kw/XNvJ4ezvqTle1m5U1jEbbIjVfBmrjv+Z5UDsAJoAHZEFk9lLi31xyct7BknGN" +
            "/zIn36p8Wyvy1wqPsSGU8rbBwgIigFDgxCiAkaW21g4d2w9TvV8VARw3BcATjaZwScoaAM+QpzkHDjf+U1MLHBaD4RWYwQBRmN0L" +
            "8cMI/O1uiNdULTsNuV4ErGvW78WYAQ95Yqp9iFGiBWXeo0bV0AF6jNghIEfCbDMz2LEuCzXHeJp37fL6xj964WsAEHRgImUr0Bcd" +
            "mokDGy3BUpK6dktksek4m7L3j673wqf7+nA9jJqak+IBN+1c64xPXpkWOZvDQmbWL3LIEaNZlpkdbGn8/HqefW8j5De7GF95cmVt" +
            "9Y9Vzy+vb/zV6nmZgjdge56ME4e8T7iM6vmAgftQStwLcH+gAK6sYVI5AUYaVmT+H4/4XVb7qtxeh9MwV/612F5EQzg7BS4vCd7I" +
            "zfIesLUZ/Gd3Qvz4Rpb/6EYer90L8cG+WqcsZvwCbOKampqvArUDYEwIoCnSOJu4M+e9fyOlNO1IkjYCRiMRFVk0DTksBCDkhpAX" +
            "k5JeLPPZ1SyAZgTpQUmJVkM43aDMJmTTmzoRkqSnmfDILn7oJiMGJ6Q83FRnOARFi7GWcMkBjdGXNBGGSS3wjvBlv2evQEyECQrL" +
            "+FQL9zzLQkH68EQpvjDTuReMgYn4YUIpjyp4Cso80YcrRQMA7L+/vvH/xYCeHXixtjAB8WQ6vq/vYZYs+QPV8wfM/+Yklw2AApOU" +
            "mJr38vqbkjQdkar2/svPs/yTA0WnrlNRMwoK5LsWb36c6S9FWAhFZ5kQzDQrXudds/2DGHcy2NgpYYPGf/X68vrGXxUAKeAa4pql" +
            "1776Bww4BQavSwPvVZ8ZqK/Bw2Uc+27xvEpyKA3o8rmZQUmYlZ03IpArLOZmmhuiwiyWRXXLQnqnXul+4Pr8QhZVrigVCtX+cEKD" +
            "pzSbxPQseXY1ka9fStyNG3n89ie97NvXQvx0M8TNnp5e6uEkuby+8d26BkBNzctF7QAYEwfItEh7NfEXpoXzAnNlAbwTYzAjIApo" +
            "btY/iLa7E+PtHdU7OzHuHJh1OmpZ3yzP1DTisDWWCc08yIZQmmCjKWy2KFNNYastnJkRWZp2stIEpxPCCekczFUaeRAQoS+86iTL" +
            "tjfDQACedFPCZhOccYC3Qlb3Ik7MH6seQJHT188Ve5khK3P0ar7EVBPKMoWFidAlhHeg86BLBL5Bek94gt4AUTPEsk99URwKsZgs" +
            "I0SzEGExGELZovK5TZYf8VudE6acoAJg0PivXk/eCVD4XxytMet48fWG/625Njpd04Ob/Xi9D2STXV/Nl50AxN0Yun2zz6o0Kz2s" +
            "8m4Wy7JwEYd52s/k9CWABPBnnJ87nySvtHjUtrVsk8PSKVAZ7VL9vXxPyuuX4+F7RSqcAFImkkkZNa8+X6T8kdVVyaxQPeSRyKMh" +
            "C7BeBnQys15XNeuZZX2zftesU7Tn1X7fLI9mMZTb5zSub+V1Wl5o6/+LlPUJCycsieYUpdlKODcvcvGMk3dWsvCPf9jPfu1mFtb3" +
            "Fd2X1QnwvMdQU1NzcmoHwBiUhq/MOZldce6VlNLAkBdug5mCiGbd7RjvbsR4bSOP65saN/ej7XdNs8yKqEQs2tU8VKG+cv17kkKw" +
            "MPDpPOCawmRa2G6JTE+T0wveL82LnJkWLjbBNBE2QJiQ9GQ1sRhlO9AT0iRbRYTxcFjP2+YZCgM0GHp9s92uWX9YOV75ox83Nznx" +
            "suyRT1+yjfkCUxn9ZVV8SUXSJtlsEumsk6lZ4UxbZCYVNlKymYLNlGh6su2AFATLtlExwHqZ4iAzO+gDnb7qwUHU/QOzbtes04nW" +
            "7xXKnRDMYigLP5327K5ycDggOY/kv7eJ/D+bzGJPE0JgyYyTtdcbyW/bjvH2Xsx2NkPcrFMBaobBAORACBofaqlaPZzWtZYAE3HJ" +
            "WefPveeTn5sTt8LDIvYP3+crI7v642HkHkDpvDeQNJQ5cIdnJ4+pBqxUCRx9qEwptDLFUMvnVl6rqAb0YZ0Di/d2FXd3YtjeVdvZ" +
            "1biza3rQM+tnh5Xzh+fK2mpV0R+X1zduPumzQgj5YisAnsChM0AAP+Vl6RXhT846OTvjZOU76P1/rmbh0wPFwWnUH6qpqfnqUjsA" +
            "xsSTbkY4PSVcENhQNrTB1EDLgO6dED/7pN//4EaIN3ZU9/pqedXDvsrBe9KNNViVdWZVQRu6CDwgd4RwCelbWWi2he0Zkekl5xYW" +
            "nay2hdMdtR0D4lgpAKRvkk2hEUctAF8qDIgBOOjAtrIhHQCljNM3nWu54rwyHJOID+zHh1IxSs2FPeLNw8moAoiqeV70YT81nuLU" +
            "eBKPHObzjISXulFJCNcUabTJqTkn7UUvi0vOnWmTc23h7JTDQoMy44hUjFU0DiAFMCNZ5YaoFT2jQymbDcEsy0y7PcN+12xvz2xv" +
            "L8SdPbXd3ag7e6p7B6q9TBFjMbk+tc1BwP3u9vQvA8CiJX/wAfO/Puqi+OSioQNZNpOG5sz8guerbzSS33wni1cPVA+6ap2X7oLz" +
            "JaK8TrjyuFDgqMZMZVi/aPtnMLf9JDxCeg/gML3qqVxe3/irx2sACEAxgwekQTaawhbtaPHV+Pjo7Xd4fziMLx8N9nFjIgg1wyNq" +
            "gbJYHAE7choQNDMDpyGz85Clc87eCt7Hjtn2Vow378Zw877Gu/ejbu2rHuSwOEwEe9D4r14/3gnAKiPrlJ2Pk6f01SAhGoteXv0a" +
            "k2YCNA29/+pqFj7aV3RHuT9cWVv9yer55fWNX5vkmL+MXFlb/ZnL6xu/8rzHUVNz2tQOgDFgkfeezDs3nYLuuN/9JN/Pgf6DEG59" +
            "2Ot/+2qef74Tdb808oaaMA0Yj4dPFUAwUxgCYdk+tCvETkK665S0TV6ddmw1Se7GuBeLNnqjQA8kTeEUig58D0UvXiIswHo9s90I" +
            "5Cf9UinjdGe8n7+Ypm/POFkoautBqzoCVtQUOOwBPDA5NsXAZ8r9rkUD4yrdnLkhfxDC7XshPDgtyTNRODVazrUTogGg2quHYz82" +
            "gR6M/jw08a9+b24a+mrhNCO2leHfIPy0SGveycKKdytnvLsw72S5LZxpUWYToilFlXxPUMryGiirQJe/rayjUQXODPADbcMIwoym" +
            "oKoZlLDQ8Hkn2tZ21Jt3Q7hxN+i9zaCbu6Z7vVjkFp+GI0AI94ud/Z//ne3pv7vJ/G9gpAiTwcCYm3UiEG8i+79eQPrfrf56y7Ir" +
            "MOwL4QRMWBQYdQ8tYFwo6mGtM4n7+lrq39vI43pfY90a8DlRXieSaecWGuS8meUR6Ecgi0AezEI0i9HM9EhO/5AjdFzH4JW11dcu" +
            "r29cG3bc+GKu/eGfq/elTOV2LCT5QoiUPkEz055pdtKOFIOF/yoKB68ZirS5aI+YQzxp2zxmwvH4eYhRnjBJ4eF/1aqtaGZcXEeZ" +
            "gkAKsEWZmifPnvf+vS2Nt26G8OmtED6/G8P9fbNenLyzejDt4csDqWLmZj3PvYXkNweg27Ne97N+uNYb8l4/aPxXr2snwOO5srb6" +
            "M9Vj7QSo+apROwDGoJS+N6bJefmCMu/JFNFDWi9qZz0Pn17Pw82tqPsBCJO8aQ46BrSYvWtuFrqI+S7QSSLFEZKrhVGjywTowLQJ" +
            "zparfBnluIRBoiLvq3WKnr8nM1YIMHHOL3l35t1G8ptXvH9bYM4MVkZu+PDHYYdzqir8P5AyMWgwo9hn0gcOPu5n//DbXfvH92K8" +
            "dxot0BJAFrybfj1N31527qIAEgFl2VkAOGx7VE3mVR92eBTvlZP7CMTNGG/fzPNbe2qdeBpGbxnxnxa2z3i3fCFxa+cT/8asyHJL" +
            "ZMqTDUck1cTySGQLMz61k0fVqhEY2Mdk2QajUNnSiFbbcWpe5Mz5RN7dj7Z1J+jVG3n+6e2g93aj7vbUsmcwYX4IAcURyW3L/nLj" +
            "6b/tURCgddXuX+3n/3A7xnWC+A6zf8kBTU80PfhLXtBOiOmUMtMgphpO2g1iKoFMOVpSHOijd0kxMxDGFrF4LnXfXOzLr++qbqta" +
            "9jJ6HV92HOBmvZ99P0l+w5pzP2tmvR6w2TPb6ZntdYt0mG5Xtd8z6+RALxYGYq5AlpvlmWo/AENFjiuurK2+Vj2e1AngAElA5yiJ" +
            "q3LsC2eVCOgI+DKPPklI50mfgoknxRPeg15A6Zoe3AjZ579w/szFatmX1zc+GPInHDpAhoogPB8GHQIUMkmAtOX81CLl/Bnn1q5l" +
            "/OHnMX6+rXE3O9Zib1wIwJW1ESa53OcNSYUZZx3PvtXwP7ejjft70XbvhngvP7YNr6ytvn95feMHz2usXyYur2/8Sm3813xVqR0A" +
            "40EB06Zw1pHJMHckFi3ntIvYvZ3nGzsaJ278P45yoqEKIJpFFrPxcSIwdESjQS6WvXLHnceUQVscN8IHl/kMNpVRYTErJqdD7QvC" +
            "6AnfJFpNYkpA9wgZ5rFtwkqF+bjtZdWyI9i+lCZfuxvjtf3M9vajPtPq5wTgSDfj3Mwl79+/mPjfkICpAkYeDpigwcofYnZYVqr6" +
            "LUdlpggf1PpXs/yXD9R+qWOhr2bP9Hj3gGsLmyteFta8e/1Smry75OVcU6TtgIQkWRj8RykOk5lXHqofqngaCaawRkLXaAqmpkXn" +
            "zni5uBH0s+tZ/sntqHd3QtzP7LDA50QhQSGcIxuPUG6cGANsP8bNj3r5P72ehR/majkBEcIDdIJCQeEA3xQ2p0Vac54LS96/djZx" +
            "31r07vU2sSC0cpuPtr0N1IRMlxP/zqJ3Z2/m8fMMlj/Lc6Lm0RBAE2itOHfptST5uRSYViAaGc0sRiDmZlnPbK+jerdndq9nttkD" +
            "dvuqOwdmWxshfLYRwu0u0B12B15e37g2jPEvAJpgY9UnqzPiFhtE6imJI1MHeE80HdhIwKYrHFethGg6MhXAkXAORAR0M4br/5Mz" +
            "8w+dr1fWVr82rBNg4Lh9mernVJd6czA/JTJ/kXx/uiEL7ZBPfZxnH92LcfO4AXucy+sbN4epAcCjFoBfKsgyvcnJK281/G/cyP1n" +
            "+2Z7e1EPKoXYlbXV96vH5+kE4LE7ZXX8vgwH7XFq47/mq0rtABgTlq21SLjSKX7i7xqomTLbV+vmdjrG/xfHMFwe5KMQgCnRagmW" +
            "haiKAI6EFq2Y8sqCKsob0wuQllGZaryKhw2lcZ0DBEGFhdwsH0YBcGwAEUeR3KdHkI8+91gHgIEUAxfEXVzzyVsbeX67B/SfNrGa" +
            "BAK4lGw2hFMp2dDyID8aMEsHwCN/AQeeuJxwjWKSzSKO+2wggITw805mLnq39nojee+cl3enxM15wh8viXVKWJXa6wDfFs42nG+1" +
            "xeYWnKwsh3j1s35+7V6IDw7UepNWeBCgI70jW1/M/T05BlgO9Peibm+FuNlX6+O4wqUMzznCeVKafaZtF7697N2vrCXu6280k9+y" +
            "krh3UnJqDF+hAXAt4fyc43IDTA+ALl7OOegLw5W11der55fXN66e5DuFEo5Jg5xNgekGOXO4E1jlldMikEfnLqlZgJmV1dDyntmd" +
            "72fZf75n9vf7MWajpAcNI/8XwE05N/dakv7keZ+8n4BNlI5NwCJRFtLjUfV8KeZKlaOQZU6QNsmpYcf6KMr7cGX8v4RQATAF0iXn" +
            "1rwwISma9X/wIMad/CkpdU8z+g/XUlQ7fKYFAKsrUjUveqiywrOGVG9Iz3p5+/WG/8Z6Fm50I3qVkuLy+sYPnmT8X17f+LVnXQPA" +
            "Aa5J8Z5Fu2QtlH+qgKmZKcwGU9qOzS9t8L1nfbF+xhGjmpqXmtoBMAZlmLos10YbzvxHVRAtB6kYpf/eC0A10W+TraZw3gEpignc" +
            "0L9GgdAF7m/k4QcHaluebKTAQku42CAXU3LGk15oBqMW/Y8oDkilcA5UkZPD/PljQ6145NgMiLmh1zcM3QHg2HKMRxL+p3z0yWOq" +
            "/mYgGkTrvHfvnvPJJ3tqe1E1nkbueOXMqBwv9vD7AE6k5zYrVBW5PcNc7dIZlSx5t/BG6t96O02+tezklVTYRmmIPKt1DwNJ5wGZ" +
            "clxsiJ+acbI4J7L4eT/7+HqI69tR93KbXEoAC++Z+7lG+69tIP+tGNHytqIjSS83y+Pjin2Vgw6GPIOxC+vtqu5txnj/bpCbu6ob" +
            "32g1/pvnG/6bCTCFEXt6G2Ae5ma9W2k5tpxit+7bOTqDxn/1+iROAALigSQBWijO80cdtyZF+7lW2eVeWLauc2TiyfRx18wra6sX" +
            "L69v3Bj9lz1MVYPFkdIg2ynZLK/ZsMcXsH3ofSvTYcQm5kGslv8SZAE8FrMiiu3mRc6+4f03M9VubvajHdU4iar2LFSXX3CUOEv+" +
            "dGT+F4dZVunkhwJZMMthxb3h2DyubLNIgiYCykBbRhlyyndCDC1yfi1xX7uQul/fUn0Qoh3e658W+X+WOf8CcJrSvJik5xZEzsCA" +
            "fpnGk8NiZppnZiE3BIXlZVpb0KKDVVSgLGxdtMjNTfP4mM4RV9ZWf/vAb/pHI4xVEhStr4EiV7HqUmHHrjWPcVIcf15T86WidgCM" +
            "AVFMrBUWCrXvUPcCCswltEZa5B6+rDd9OlLalGZq0iQgjzC+T4KpIe4FvftZHr59K8abajQCaUI0W2SrJWy1yFaTbDZEppvAfEu4" +
            "2BQuNcFZTzaEBilu5EqhCJC4Qj1QGRlmX3RQEIAFY79v2O+bZWrDtzM6nBRYJf2eIDSIwS04d3EtSd7ayPNbPaA/6RzLR6yWhPEp" +
            "v+kkm6pSbZzEMTISAqBBpGe9W3mnlb7/euJ/bElk1RFJmc//ot3H6cxEyFbi5FyDnJ4h51t5mPo0y69uhrhdpgSMNe7CUUn5Xy4v" +
            "pQCwiuRPPUD+fxthUVp0OkA34GTjqtIN1IAYrZtrvBPN/kUKtFqO88vevSGwxohSDKXRtYVnEmKqPMcnXhuDR48DT8cvXPdlgCiS" +
            "51MgTYE2iuZyJ9ks1fVVopn2VfcV+EINhytrqxerxwk7AWKE9azs5IHHGCHHeOgjZQ68/Id3tvV/dnb+0Ik1jPzf8AwviM8LUkXN" +
            "LYo791qSvr+rut23PDsw603gd7JQWx7hLPnT1eMwTgAhJTPr3c3j9++HeL1UXXlPSOEvpZOiPkziQO9oqQd9Kmw0yGYDnG44mfGw" +
            "hnCCUjLSPJAue/fGuSR59Wo/Xj1A7OE5HyYEkILJGefPvJs2fvqcJF/zZKM0rGOpnuxnZt3MsJ9DO7lZLwDdAOvnallWFszMYaFr" +
            "lt0N+a0djTvZsev2oPFfvR7GCUAADSBd9X51RmRZASmdFCEYQoRlWqhuo+LwMepR5y0dUDbAKoUDikDRs0jTq6k5bWoHwPiowkLZ" +
            "U3coAYCAviUyNycyn5IbmVl42a4qRJFr3SSaQqs6IYxyoxLAkMH299W2dqNu9a0wbgmIKyZbzhd5zM6BqQMaSVF7oNkWtppkqwU0" +
            "m06mGuBsU7jQBJabjvOpSdvRhCidA8dSCwDEaJZ1TXf7ZtmwBeoOowTP0I9joKWVCiBJPtkz2wvPWAVwWAR/Qj/r0Gia8IiJ0vhP" +
            "3MrXGo1vvZn6n5gWWRKYM/K5n1avJs2//1ne+1e+8IciEgqasSWcX01csyEy0xC2P+lnH97N42bPkI3tBCD4H29upf/jxYXsLvMr" +
            "brQ9amqW52YHuVo+rPWrgGWGbDPo5rUs/PBCiB/PipxrCNMRjzAT0qWURYKNYYbzCKMeOLqAVxkt4siqeCKL604RtY5A6MTYO+22" +
            "nC8gFMA1yFZKzg5ZDNcMsFgYDQfRLODYcX55fePGpI1/ADCYKpCPm3AvgHjC/+mbdz/umPZP6Px4aCiVk2yMYbx4kOppftnJxbUk" +
            "ee2Bxu1ejNmkVACDB1dk/hdHUAAQgGSqvY/7+a98p5v/s321jgJViwTHoxiPEJCUkAaZTDtpLogsrnh57Uzqv7bkeHFK3Lw3S0Um" +
            "4wigmTSB+RXhxRnh9Cax9bzVTQRkSqR13qcXlsWvTYlMC+AP03xQONb00Ki2CLPKIejMWE6/wGhgx3TvA/b+/g/z/veCxoNJzmPK" +
            "NJ/5d5LkN7+a+N/kyamolgVYNzMcBNh+MDsIQDc3dCPRD2b9XC2PsJAbsgCEHJbnZjE3yzNDyMx6e2b3O6p7p1GI+WlcWVv9qer5" +
            "5fWNX33W66tTKr5c1A6AMTDAKmmTjTCBZSH1mrqQ+FfuxXg35DH0CifAczdYhoBC+obIFB8vn3z6Qsr7eg70MlgWgMFWcTGgMJKO" +
            "RHqHk3dKkYPqHOGKIk70AiaeaKRAqyVstyjNFtFsikw1yenGsdQCIa2rurVv2MxPqc3e0BypANbW0uTtjRBu9VT7/WelAqh2yuRy" +
            "LsctNvlYUiA5493S+830G2+m/sfnhMuFj+3FMP6rx0c6AYAil8UMKdFa8nLJM2kmZIPof/9OHu91Df1RtxsBOpAp0fgw9v7Msnfu" +
            "6d/6IsX1Dv3csF8WyRxpSMGQ7Ua7dz/Xj9YS+4kUnOVoaQAE4RzRNpg76TXYAZKQzpFOQDpCBHAOcI5MSql6moBJQ5i2KGlDmDTA" +
            "RpNsCOm2Ve9cy7JrmzHsZy/X9fqxXF7fuDpsDQAC8KRrkzMNcqF0pp70XmgGhMxsv2O2/7jc/0kb/wCggEZDbsM77g8pD366Mv1s" +
            "HEfCl8v6LzCDNcj2WedeOev89V213Vg4SUaidNZQyC+Y2cPK/ysU0AO17XtB72zFuKM4VLp94aAQAMLi2tGApFOC7y56909eS9y7" +
            "bzfT33TOy3stw8xExABFLQA37+Tcope5jcjbIdpzdTYmgJ8TmT3j3MUWZQ7l+Tv4GQLmioBNWuoHD50oRWpFmb5BMDHyjPPnrofs" +
            "kwOgM+lAhgeSKZG5GZG5JjlrRY+fqIV6LViZAmIGIyFmRiMEIK1wXGipFMqDWpYbOvumdz8J8R99nOff2ytUS6eyS+RYuokB9pfX" +
            "Vn9i8DNX1lZ/6o8X6R8Tj7EIQC/wnuIAqyRTatVGBAxHHa3qdIqXhNoBMAYGIBg0L/KagaGDCdSUTC+myTtdwwGQ8X6Im92iJVLV" +
            "A/6Fl5l6MGmSMyhklCPl/6O8uAVDLxrCo370wLZ46K8RQJHDV4XgCy9zIX2GuEI1IL7IB/MeTOVYakGTTA3IH0S92VPt2pCT+i8k" +
            "JT4jjLAUbJ/3/r3VxH+yZ7qXD1QJfibrPFmO/4kW9SwiXQmQLDk3/3Yzfe+NNPmxWScrRaPFiRv/hzUmMMTu/izv/StPNP4Pl17M" +
            "HL1ZsuB47k16R0DM+t+9ncc7/acU0nrKwCUhUw82SyNtpG1T1gDoqCGOUbXEemadnRDvBDMd0fhH4X+lmSGqney48oCbFTd1xvvz" +
            "UyLtBpk0gTQl04a4ZkK0GuRUSk43KXMNciYFm55oSKEAYDDrXw/5P9/U+GBHY5dmzzs4NzFOWvivggATMm2LzDfIOSlqwJx4cyjQ" +
            "75htHpjt5WZxVKfS0Bg0Vnnfo124zVj0o3SkIynjjPwZXBcFeGjifXjtHXxv4P0qsi48dLBzTMcvIQY/Rzmz7PzZ9Rhud+N4NWCK" +
            "GgAQMxvVb/PQ4gygmsUIC7GSdj9hL9CADMYDxN5OxN69qPfuhnjzftT1H2+nv+uNNPlNTdgMx6w1Y4CRSGYdL8wKl1Iw6cCyUzs/" +
            "jiEA2+Ka5326tuDcakKkRT/WJ+6D6o9V2iUGnLR0JObEr7Yp0wJulQr7ivsAlo+9HgYK4T3RYLn+QwcSkKBQLpSunipL7tBZMdhl" +
            "slA2SOE4mDWb7QN3b4dwvXRanEY75mRKZLZBtohCZWGPWW+bbCqKFsxVbYXygDncttUxZCdLe6rUlcmZxK/Me3dGgDSYhb4hz1VD" +
            "MOQRCGbIFRa17GRkQIwGLdVWqsUj1EzVBq5DtePguVE7AMbAAESD5oa+GQgeFkg/MYRxVrj0dpr8+JRw5kY//3Qjxrv7ap0MluVq" +
            "IS8mmA/duF+UiEHhkUejSS6QowdBim1pITfrhsKrPNRyqm1z/AYZgRgM+VENdqsu8sdTCwTF5D7L7NChMwzkwKTrGToDTKAyJzx/" +
            "MUneupOHm11o71mpAI7klkcyv3GYtEMrAdy849TrDff6G6n/1ryTM2ImE5L9k2ZQUq24sZX5wqzqPXgppgoOKDxPj3JQAYUTYJi1" +
            "ipmbF559M/U/Fs1ibll+N8TNp1XTfhwCSEIkjkU9jFENDoXF3KxrsJGPNwMswEJPrV/Yj5TRjgpSzUIw7Siefs4KwKZzySWfvPrT" +
            "rdbvW3TunBicL+Z7BqORagCNJB3oCaTuqO1YUbYe5prkVAKkA40uv5IQQEImTZE5X1TEdxjCCaxmoav6oKt6EO3UIpxmgAZY1OJc" +
            "GCkTgICV6jM/Zg0fm4Sn31iUYM9o/Z5a0KL0hiqoKCfixWSc0VDU3CmNLiWJBPCtwik27cBUSnONNo4jwCwlm/MiyzOU1i50Pxs7" +
            "mwnCCTlMCFaF4U6kXixXaig3XFDrBY33crO+wNAUTr2S+J9OzZrjOqAd6VvOrbRF5gRMMF62ylgkgJujLJx3yVtT4pYc6IctelVS" +
            "jd9oxhY5NSNuJmHw+UAK7OX1je9fWVv9Oh5+/a9dXt/4GydZSal68yk4JaTjF6dlx9XsEUeTnC8o3StlQ4Nsz4tcnBVZeBDjvWed" +
            "BuABmXcy/3aS/vgZJ5cE8Gro5UQPwMfHP/9umvxEVjjp8wzIw2FXLQuHygcgBljoRT3IgPxp6a4EXMu56Teaybfeaia/oyWybEXB" +
            "7H5mdhBU93Oz/dxwUBQIRi8CWa7Wz4uUwTw35KF4HvpqeaaWh0MlBvIIC1YWiSwdB2bF9blSWaN0Lhw5NI4mW4fH1GkpMr4s1A6A" +
            "MVEg75keBCKM5pKm0UzmnKw06adXRC48iHprx+zeVggPdqLu7qvmGRCiIQ+wPBpiMDMrTgwDYNVJPODdOy0kBVpN4ZLjWMeTKqzX" +
            "Nz0IE66FMOAcGHgJ4AupBeMYqCw7FD17lNSUaJ1L3Purif9k13T32agAWN7jKRhjgnsxTf4P1fMPs/yVSYwMKAy6lmPjYurPv9FI" +
            "v77o5LzYZHL+aSZKam7I+qYHvag7PcNeXuQpe0ekHmwmwkZKNDzhUxS9xIXwRaOKMQoPFk4AmXOy8kbDf7NX3GR/uBV1Jx9h0kGQ" +
            "nkzKisij7ksaYNHQVxtb9m5KKItt5U46AT+2CAOgYYhIDA1MhX5OZH5eZL6s/F04VQkD3PFq7IfRKxRvUoEgoHjwZS7eOhGKiTZc" +
            "A5gqi60OJYEzAH1gpw+Mkj8/MgpYNMsxZvoGi9oQZRvg0Qy04xG6kcdilBzaWw/hh5/k+Scd04PCAVBE2QxA2aLtKDJoMEdag5QZ" +
            "cmrJuZVF59cWxJ2ZJufFLAFNMbITgCDgpsn5eXLmHrEVion+aAtDGa2dEAMG/VO5srb6B6rnl9c3/mb5fcuAsBV091PGj1b64Z8v" +
            "O3k9de7cJEbngUZD2JJjhQ9PEwE4Rdc85/zqgsiFFGhiEtc90jyRLDi3mEY2OhEZBs6Dy+sb36+eX1lb/deqx5M4AQrHJJKyOOxJ" +
            "W1PbsccvIIBrk7NLTlZuRbmeqY5dn+dxEECTaJwVd+H1xP/UisgbnmyUdyZ+uNeRd2fa/1H1+e/vdf7nv7XZjBEIUa2fE93crJMb" +
            "9nLTTgA6wdANtN6+2uaNPPzwdgh3ek9xnhOwBPBTlJkZJwtTThZY3AdVDcHM5QqLhZMRAhoIipUKG7Pys7AQDVlu1ssMB/mR46AT" +
            "zLrB0A9AL1fNgqFyHIRcS8eBWZ4fOQ4yM8QBx0HIzLJu1Im3UP4yUzsAxsNyWL4fdbdnujMtMjXKpYCgmQENsr2UuLV5J2f7hoOO" +
            "d9tds72eab9v6HbUdjqq+x2zXkctBrN+bpZlQNYr0waiIaiZBjMtz4JnmkbgCbZEmi1ywQENjDiRKU5g7HfUdvpmI+cXj8Kktg8P" +
            "JyjP3lEvZm5WuHox8W/dycPNDrQ36Y4AZfSfpfd8pP06aPwDwM/PTl3/lW5vIts7BZIVJ4uX0uSdFe8ueTIpU9JGnpzQCoswN/R3" +
            "Nd7fzHV9y3RjJ8T7e2o7B2ohqAGEONA1hb4tbMwIphe8X14UWZtzcq5FTjnCl6kIo6liSiXAonPn32ykP3agttfL8l6M1h1y0kEB" +
            "nCcSGS1qUywExUpDYayNc46ylGI6GVzw8IsRpcVMbVcNGZ7ilDDAIkzLFoZZVQQOj574fSEKVD0noZ5IE8JXuZmneb160fBAkpAt" +
            "GdIwKxVTkgF7wSw/zeiNGawwRE1HvVxUkWAHJKOnsRwu68SG6JNQQPfNNjdiuL4d495gPaFjjvDD1wLAgZKQvhnDrQUJ119N0tcu" +
            "OffuvHOrYpaMYe2ZANImZ2ecm/MxJrCYYdQzHoWaaRLh/yrce5KaS4PGf/W6cgIAQADCTtTt6/3w4eup/2RaZDkhGzaWY4cgVRIy" +
            "La8zz4VCZScLa0ny5pTIrBjcJNyeNEhKac7SrbTA1g6w/7jPXl7f+BvDGP8OQAq6MuVtYg4jAq4pMrvs3KUphh/tF2N+JganK9LV" +
            "5l9J/NcWRS61yHkhXRWVISnXDnr/TjnhlGk5FKCayWE0vYj8W9nAwACjxe2oN3tqe/dUt6gan3ScslA5uUTYcIVhryjnhY5wKOom" +
            "lB+timEfbvOB7NiiAHfRbQFBzZWFIosyDOUiBMcdB2YhGLIc1ssLx8FebtgvnBvWDcZe3+xgM48bn/Syj/ei7tVKgJNROwDGwADL" +
            "zeKO6s5etAcLYmc9mIxy0S9l1lbmrDfLvMrZQvZiMYJ5ptZXs6g0RNAyWKcTdbtjtn0Q435P0evA9g9UD/ajdntFH+48i0WvVZ2w" +
            "RIYAHCktopUCUwScHc5lhiMCoWe221Hbj0V7lpeNKlx+KhipDbB53ifvrybhk23TnTzqwTMwRAYu4JNhEgP0gMw6mbrUSF49n/jX" +
            "m8I2irzQsYx/BeJ+tJ2NGD9Zz/KPbwe9vRttrw/t5YW0zkrVTRH9JOhJaRDJlMTWrMjcipdz5xP/6op3r06LzNPMFfe24cdmpDoz" +
            "f8bJq6+nyeZ20O08ho3ukIUqSbCQ9Y4eSSo8+mbBrD9OodIy4VIaIg1f9mgelWjW7xm2IuxE20PNtF9EFnoKxBG7ITBh0Qpsou2/" +
            "XkIEoAd8ArRQttPDyU7xw+tKbtaJY9S3GAWDadkKrIo6Dn1ZqoxRD6bjGBmHSbAToExI0RwIGZCf5DyNAAIsZmahE9HfUz3oqB7k" +
            "SZK/g0ZjTmQF4zhVAUnJdktkulQJjuMhpxRSu4nd58y+mDo49DIA9NSye0HvbgW9sZbaT3lDY+w6BQYTUNxo8tKxEYAtcc0Vl5xd" +
            "csmrCaU5uaUbHZC2yZkZSus+KIrHpwGdVP4PACzSOhNHNOSo5s3YxwwNkgDtWeHqvHBuU/GgLAI+UYroP5tnnKxd8P6bbZHFgXt3" +
            "YeQ/rPY97rC20ipP3LF6BwpmDuZgpifpyVR2zHIJ2GBR8PT4dx5a9yNsgOrv1bwJjvCOqG6/vGSNv159+Dqz/87D3yscBxGIVjgO" +
            "cgOKDhNlf+pMrXPD8Tu38nBvX7UDe7btsb8s1A6AMTAAuVrcjra3pbpxDnjHw9Jx7KWyS4qV0krvSFecSWw2HaerNRtII1TFgsEY" +
            "kWg0xK7pzkG0e7uqWwdmu9sxbm0F3dkz7XTNej3VPC8uWGMXrqrkn81iIlzd2Ee6udNgueEgM+sqbNRCgs+NgdD/ad2nTczcjPDs" +
            "xSR5506I69347FQAwER3yFiLIoCmMD2XuJUL3r8+LVwWG7jJjTQiQwDzByHc/CyP37+a5R/dD/HBgVovFOfLI5U0wQotWhfI9mLs" +
            "3KPu3I68uxHijYupv3nJJ+8tellLhE0ZzUFBIzUBGucT9/b91N3eUd3No+ZhiO1IQLwwGWMeWR4HRDAbq5AXACRgOkWUBkGltB9u" +
            "PACsb7a7r3ovGHpPm8QbgGhmPdUsMz1QQ15Uqx4OAV0CtpoiLTeGQ+Vlhyh6qSdkw5NTGKEGjJKhb7av4ylKhqI8j7XIjy2O5VFP" +
            "CjF6D7YFHKb7wRdQmNkEhGg24iAGFAimZtn9GDYT4NNZcQtT9PMJ2SxUv6ONSoDEA81hVSLHIQ8DvAPDHnVUxY5XQidx7EVAe2b9" +
            "A7VtMwQIR54PVUNk8Q9SFFg6dR+AB92CuOlzPnmlTc6KmQM5kYg3i7wZNyUyt+D8/G2Nd3KNE7kOEIAHvTsyWCeC0kzAdEbc2WXv" +
            "L9xWvZVFzZ50P7yytvrO5fWNHw2zHg/4RSfzF5Pk/VnKeW9IHrH37THPjzP4TdWiBkA3g/X0BG1sSdALnBc0HOlPqHg7ydgIAJcs" +
            "/euDb75i6f/jc2Z/ZGDcBpQXjkPHQTmycj5DK5RMpTd16OPnytrq77q8vvH3hv3ey87EpDFfVRSwfdPu3Tze6art6sg3ycdgqHLL" +
            "pZTMOgGdA8QbfEo2G5RWm5yaEc4ue3fhlcR/4900+U3fbKS//adajd/+M+3Gb/npVvMnv9ZI37yYJGcXnZttCRt+fFkZHelbZMvR" +
            "Kpn4KJGUUgpqvQyWx2eYsvAs4cAF6TQwUlNh85z3753z7mLLSXOSkwTCqn9VwGXo3XIjy//U4Ov/9+7BORtxWRUekBmRmYtp8tqy" +
            "dxdSsjHWIWNmOdi/E+LV7/eyf/LdXvbt63m4tRPtICsq3Ko+ZgXVQR8By4oJYLYddP/zPNz6Xi/77vd7/V+5ncePemZ7RpYpuKMN" +
            "si0yd6mRvHc2cWcbwnSYHc2ixV3KMQzWan1RLS+KDI+2Dx0gbWF73rtVBzRgNnSNCQKMQDhQu7sd4kZm1jvJeLRwGuRdtd1o1h9R" +
            "reVSst2kTCXjF4A7EVfWVr/xrNcxCmV0t5mS08DwkVQ1y/tmB/FZtTJ9DBFmGZAFWNdGlPCyiEb7hGi6om/8i4KMcx8wABkQNlW3" +
            "74Sw3jN0ByS+I0BYcWNMMK4DoNAIO0zKWVRURnzqNWBQ7v+o18BhelTsww5ys56NH3WmAoywqqr6qU6LBGCLkq6IO3tG/Gsp2Jh0" +
            "Zx0x+Ba5MO/cSpMTqi1QnJeSEK6cW07s1BSQDvAtcHGRstYGZ56kIruytvrO4ONJIMAW2Twj8sp5J99qCGaMNtJveG2q+W9X/6rF" +
            "WxEe7+dHTtfHHlelWo++aJNbzR9O41JXTa0Ga/IMDuvQOVAGM0Mw21fY0EqyK2urv2vw8atErQAYEwWsFzW/G8L9O3m4NpX6uQbZ" +
            "sEk7Ap46jOJ8kKLzauKIpAE2WuTMgrjVvln3wPzOTtR792PcuJ2HW3dj3NxTPeir5TqiIsCDaUNkGkY1jnzDq/Kue8EQaYfR9JfK" +
            "ESAoiokXhYVP52YtZm6aXFlLknc2Jq4CYBmxPgw+jBTNuJHlf4qA66vtG/B3R1nGwIjQEDZWE1lZ8XKxSczS1I3csaqI/Gf3Qrz+" +
            "Qa//zz7t559sq+3lI6ahGMpIkCLLTbeC5iGa5WAD5xL/Rkq2WCgBhhswCW/ml5xcuJD4V+4HvdvTmMcTGLDlpJnFDdys0hkNCY2H" +
            "zo5Ri3gd7r9lL6tLXt7yRXXrUQoA0szCbtBbm0HvZ6b5SSfIEcj7ZnvREGwES4kAPdFokC1/CoZfZfxfWVv9xuX1je8949WdmCIF" +
            "hq5FTjfIuSGdS2ZAzM26PbMDLYprnpYCoKwBYHkwdBWII6bGkKT3ZMuTTjByMnClLrIiGXa8Oh0ycMEeFQMsg2X7pjsHpltTlBmx" +
            "kZ2HRtB8eR0aN+hAsLjDuvGPl9LKOJHj6lFG/yOWF2NRzKyD4nAYy+GhoPWLauqnnhbpAJkRTp/xyYUpkWUhZVRn2WOhMQEbM+Ty" +
            "FKW1hbgzVG7boxaJ8hqNokbLJIY5iJkhJVoLIq8siSxuq94LZaeu45+9vL7xo2EVAGXNhbkLSfL2DOWcM4ykuhgw+g9fXzvo/Xla" +
            "0X3FzMJJVEeFo5NOeNiJ4gXydRbjMzPLFd0yHWOoU+Xy+sbf+6oqAGoHwAQIgG6qbn+W558sJe7iErlKjjjNHp/yZlaco87oHK3h" +
            "KWkTmJ4TWV5x7pUL3t+/E+ON61l2fSPq3b0YD/KimuYwsmIK0GgA8+XqRnZ6WNEIiQnZagvbHsijmYay9Vo5qHLudvg7Xyh4ijUA" +
            "KozUhrPWOfj3V3P38WaM27kOXwvgytrq+cvrG7eOvV1NJB+SYo06VDOYGdTGSHktJiUyfSFJXptz7qwrquIqRrvRWwTzzRg3Puz1" +
            "f+2Tfv7JdrS9fAIOlKLfLeJ2tP1rCJ95YdIgm0uJeyUlWzBoUTxnCIpq3a3ziXvjRsZrOxEHPUN2ko1JwjkgGeucKSwULZ0jo0TO" +
            "mRB+zsniK43k64uJe9cRI9ZMIXKwsxnt892gO0FPnIdp0ZBnZh2DPVb6fbbJv1s9v9Oznz++eoJJQjaTUhI57Pgfx5W11a9Vzy+v" +
            "b3xQPn7vRTP+S5gCyRQ53wIWhk2niEDWNdvumO3lp1741SyHhRwPRWqH3o8EnAcbCeh5WC91lPGwcszZ2zPpX/1oL/ujAPD2TPoX" +
            "q898tJf96actxjCeA+FoPEA0055pr2+6q2bRoUpHHJmxx1V6oyfmdLMyEdoA/OW11cPz/PL6xt8ZY7Es73FjXm6LjIzMLCv6qZ8e" +
            "ArBBaayIX14WuZgAqZnp09w3ZmYcKs2N8EQ6S3d2nm7+DuODvOj6NtbPLSL19BynE89jIGkOSGedXFjxfu2W6o1ujNnjxjyM8S8A" +
            "m8LmGecurjr5WoNsjVpE+DHQQEYwBoOeRC5PAgnhHOHKOe5Et+fnzP7wYBrA58z+8JCLIAQIRP+k3YCO81U0/oE6BWAiKGCdqL0b" +
            "WbjxWR4+6Jjt2otjnloZxhUH8w1yatbJ0jnvX383TX7qJ1vNn/taI31v1fvlBpEOWRSLnmi0hEtle7GRfrQBUYRccu7iW4n/iffS" +
            "5KfeSpJvvZL498559/qKd2tLzq3MO5mfEc5MCVsNopmUBU5ckRoh5b/nUSzn0FA+1RyAEjFwili6mCTvLDk3nwwZzbqytnp+8HGQ" +
            "wfD/OBw5bWzkgksEkBJ+ycniWS+vtYTzAriho+klapbvqT64moXvftqPEzP+B8mBsB2t81kWr1/Pw8edqNvFTWq064Mruj8sn/X+" +
            "bEtOnvIhhxK+0VN1UHzJYnmTlTKiJwPH/aC3qHpeqg9cg2wse3fmzUbyY681k5+bFjlTprgONxaSkcy3o352Nw9XO2YndngVP95i" +
            "BnQNMDzCaTdo/D/qden4FA+kHnSTqgM4aPwff/0CGv8QAJ5MmiIzicgMhgsomAJ51+x+R3U/2uOLfz0LDEAouuX0C+fzaMUgxSCe" +
            "SDzhydFT6gwKhdq7M8VE+O2Z9K8NGv/le3/x0d9+eEyYoOy5aN912CZsxGUWNpiNqDI8BlmU252UYadm0P/duTO/bfDNK2urv3vo" +
            "gQEQwHuy6Ypi0GPWB6Hlhn7PrHPadZEcwGnh1GqSrM05f9aR7kSGKImyE095Wj09V5wG1xZZnBVZbHC41LbHjwLOFxHragyT3XZm" +
            "0gLnFkUuzZCzbkK2lAf8rMjcee/emqVcdJNMd0GlrDUaLEQinqD4CQmKkJ4Yr2Dvk/ic2R+u/g39ZQNNIUEtn7hC5UtOrQCYEDkQ" +
            "N2Pc+bjX/2GbnHrV+/dbgmkZWZs8ecr2HBCYCNlwZNqgn5oWmZsVmf+wjx/eysOdrqF/EiWAAGySrZZwqWwBODLezC8I35xNkzci" +
            "zKJRM2ina9jqq93vmm31zfZ6qp0e0O2qdrtmnX6RNtCPQB5gWdkyJEazGI8UA9VveZbqAXIiCsfhsTIyvJr4d1eD+9EDjdvDdAS4" +
            "vL5x6xEKgMqhIeBExCyHMtdRFyAA2yKt1cSdnRUuJGZ+pM1dRjL6QOdOiJ9f7WefbMa4M2njvyIH8s0Qtz/r51dXvDvfEplrkO2R" +
            "FkaiKdJeSdwrU31e2wUOTuL1FlAckcBoGLmCdhHgTIDmtMisB32RDlDIHxWmeljgwaoicUzApEFOzTlZfr3hv/Z2M/3tK9593cOS" +
            "UVKlCGPPsLeeh1/byML1nuqJrlclpkDMVHtW1LZwVeR1uDGASWH4ueqkf2FcvqdEmQLgGyIzAjRK0dtJNwVhpn3VrZ5Z7zTz5YDC" +
            "kaXFsZuPJ7mnSNFuTGTE4Fh58BkA/XA/+8PvTqd//aO97I+e0OA/Nh4YJxjYEdB5osmjMQ6NgVBYngPZuE6ASgEwxiIeHpvBTpJG" +
            "dULoAN8kpr2gKSc/Fx49NljsqN7fj7abF8UqT+USQwANSroifmFJ3IUUQ92rLAc6MGPRs96e6iAlaSmYznt/ZirmrT2N++N2qxJS" +
            "PJlIcbyNXOTzsZDqac0lJ28uOjl7T3k3qA0tPx+knE83V8WtnRX3bko2bQwFw7WD3p8fTAO4dtD781VAJwJBSzXmkxZeOfF9GWDj" +
            "ZJwpxx2ux9MK7Njj06CRyM3yOAHlzVeJ2gEwIQxAH8hv5/Fugv532IRcTPybbcGsA50RRnsxFBcExQh1RidEc9HJmYRJwxMpgO/c" +
            "zMLtLp4sLSYAT7opYbNZFEJJrDCgRjv5SHFFr3IpAiuAwU3NAXPRsFZ6laXoeEDk0E5fbbdruN9T2+oDuz3Vg55Zp2vW7ar1umad" +
            "HOirIYuwPJrlEYjRTKNBq8I647Q0G9wePNVGgA8jZpgiFtd88u5GHm8MWwvguPx/MJo7Qa9GVbBlpINECJlxMnPWu9eaIjOjRv5B" +
            "SgD6O0Hvft7PP7of9V7+jNuQZUB+P+r99Sz/ZEF4IfWuNZLhYWYeTGbJxXknM/ej3n9a9JQsipV5sAmMPJFXg1lTOP1G0//0nJfF" +
            "vtpBDuTBkOdqITcLOUyjIhgsANCGiEwLZhcTf3HJyRsriXtvXuSip03ZCLJrwiQa83t5/NG1bvbrW1E3gw3n9Y+A5mb5aGWVABSq" +
            "KnNg4qq+zF/RKUfZArDNIecSLHq5s1/I/7NJXIOHoVSCaATyMu1+VGONRVFeupEdCQazQ98J8NFe9sdGGUt5XX1IkTMqRNHit0G2" +
            "mpBZR7qTyIUfMy7NgV6v7PYwxrDAogibTMInXeoSbJyUtEEcwCbRmhIu+BG6iwxCgLlabzvGa/saN+PIxWOHRwCZFk6d88krs+LO" +
            "kEzMTJ8q7TdDDmRbMXweDWHe+bWGcP5pnVIMUEdJ5ukvTFNmHLgVYCdKbXschQJgvH3w1HUYZEp4Zllk7Tr5aadIJxp52A5w0yKz" +
            "57x/a07cRSki7mPt92sHvT//qPetKAB4IlVJoR6GF8INOXczGBDBLJoGM1gh34EIkZDwUqTzHC8sWK3G7GG14uMcB2IwBLO8ECjW" +
            "nJTaATBBFLCOWf96Hm4qoH2zzkXv3pr1btEbkyJCYsYXQBVQOSOIoj/4jGDx1SR5P4Chr73+nRAe9J9gFLGQ/0uTbHoyxdHJOM51" +
            "28qLkpbrsKIV4mGLN6m2ncG1o2BOgbNqpjTQaBKNDGZZ32yvZ7bZNdvMDFs90/2uWqdn6HZMe121TgZ0umq7HdVOGHtiUtw4pQwn" +
            "nrYfwEikRHPV+3dXvfvwgcatYVQAj6LcoZPYr8UYv3hBH2osKekXHBcWvVxMSmN2xHFZpta5H+PNW3m83Yk2TAR5JBSwjmrvdh43" +
            "LjXswSywOEoLOpDCQgkxtZy4pfUQb/WjPTEnvzhX6ZywOc7EmTC2nSy/3Ux/75tFj/FohSPNtDD8LRbVePsB1lGzLsE8IRotkaUm" +
            "uZAI2wLz1Y8ZbgQGpYSdXK9/3O3/gxv98HEn6tCTLgU0g+VWmFxfaGl0p2c//6QaAAaYFdKBJAG8jJH7Pcjl9Y0PHlUD4EWFAD2Q" +
            "JkCrvKGddH54KFPPgf34jJ1vj8OK3tJ52WXnJK2tHkmhhIAb9VpZbbSq5HU1OfhoL/vTw9QAKFZeivzGvAU5gC2wMU9ZaFHmaYdK" +
            "meGgmRlCT3VvN8atXC3D6Nu5uB8ZXBm2HDsSaUVOlP6bt+/8g79w7uzvqP4wbA0AAmgKk2Uvi7PCFQe6Mh9+xIEZclj/XrSruxHD" +
            "1DgZmwaYLIhfXHbJpZa4OVek1D/1e0ZqV+PBesw/iWZ5IpxJ4WbMqi6Gj0cAaZOzs5S5lOIzi2MpHsoUrUqV+iymZGaEpcbWivNv" +
            "zTN8bxe60x/RYK+i/+ecXFhx8kZKtI1mzyKipICF4v59orEKIJ70JFgW+j4pEsHsQR4/3grxZjRVL9L0wFQqmElEphKi7cFUCrWG" +
            "SFljgLCysLkpQYMR5KMdByQcjC4MWcOspnYATJwIaOUE6Jp1txP/4JIl7yw5d6ZFmXFF2ygUJtvzSFd/NA5004KFV1P/9d3gtzum" +
            "nRA1PClZWUjfJFtCIwop76ROvkctx1D0LK0uQOYKz2SzqAsMV8XgDWwrMK3AcjSLNKjCxABWqQUdw4N91evrQb/7SZ5/dBD1YMwo" +
            "FI/9O3XEhFNi82tJ8u6kOgKwSgOYzG+qagCMNI4mmSyIzDXBKRQX/+G9vQaLsHAQ9f5GHj/fNdsNp5Q3lhnCjtrW3Tx+dsbJKy1K" +
            "OspWFcA3hNMLTs42yU92i4rTj/88AVe0K2vhqIjPCGsmWLTAmy5fVMsqTGk5klZb4RwIKC50IkU/Zjf6qgkD4m7QWx/187//o27+" +
            "K1shbg6btmGAqZlmZnko2ms9cjSPKPw3sAyzMkKagHRWRlwnIdF90Y3+ijK9Q3xRBb9tRzbsib8PUjOz/SIKf/oTNwU0GkIRAB7t" +
            "Xlwdzb44voeWEVR2rD2mNscJCv89BAEbt/K5A9gE0hXnFs8n/lIqbIx8+S9u2PEAtrelutszzUeepBeeGlLgJnE3qhzSsbwn/fH1" +
            "jb8z6kGYAH7eycKrjfSdBe9fcUO2aT0GjbROxPbtLH6+p3owwTSFJ+IAmXYyteaTS3MiZ3xR/O9Ehf1yoL+jemc9z24DsHMu6cE5" +
            "Pcm+MjNNCL/o/HIzZs2DiBO1dX0U5XnoPdkqx/1MYjIEzRF+XuTSgnNnN1RvZaojFTN1gJsVmT/nk7fnxV10pMczuiayuAfmsUjd" +
            "O8HnCS9MHeBpQ+ndJFftr2f5Bz/q5L++r7EDUqSo25UkQp8I0xT0idCnROJJnwCpF6YJpeFpjQRserLlBdMpOZ0Ip5OiA08qZOJg" +
            "vqO201frxcnUGfnKUDsAngER0K5ZdjuEe/uqnXsx3n8lTS+eFXdx3slySzjtyYYDPGGTCiCNjZAySy68nqZfux/1blfzXsceK8Wi" +
            "B5KmcKpsAXhauTePXEepHDi8yEvxL/FkwsIp4MpJOgxuagaYmVZp7Fu45XNem8C4jlfMP31oTInWqk/eXvXhR5sxbgbVg3G8ogM/" +
            "qNq/I/8+o5naaP2MPcApkea894ue9ISpjRCRIkyK6vx6726I97pl/viVtdU/dHl94z8ddnnDoIB2VLsPQrzbU99tOZsZaXOawQNp" +
            "i5xuCxuOeGx4qIwKSgomnmxx/PxZOzzXHr1Ok8omIqpJzMCPHCHrAWZqlu1Gu/lxL//F73b6v3gnDzezESPHamZ9tTwo+ioIQxY+" +
            "BQBEIHQNnX3VXjD7SkYeCDAtusBMYcg+5YU310LfrDOuLHxUzKDRLBS++JGi92Y0MxbOcClk8sOPA6VnFKOK7I+WU4TLhj+eq+h6" +
            "IWNn44xzS68lydtnnHvNAwlGSUmgKYzom3a3Ve/tmnbCGIZspbJzRgebjNLusCvNiNu93GYy5zj9SureeCVx35wSnhmxreThoDJD" +
            "706IH27k4WZHh1c5jUoDTBbFL5/zydttcVWR3acM18zI2NW4vRHzTzYtbiZgcmC2FQy5O1KIPhaSSCDprLizLXCKwM44v0MA54Hm" +
            "KPtBzUyK3HtRMwOJN6aah1L6awe9P1s+NZixRUyveHfx8xA+7gKdUMwn/sBJ2kYCh8GNxqqT8ytOXm8Q08VqJz+VLL2MMR4pAJ52" +
            "XJEsCiqSRSrzMKtTWN5V3d6K8e5OiPuxUBCQAIVFbSISdGWhcgGlVAI4ARwJcWBCwAnhHZAmQp8KkwTlI5EEs+x2Fj7L4snbAdfU" +
            "DoBnhgKWGcJW1L0Ds979oA+Wvfv8QuLPL4k7N++4NC2ykBJtR3gBPUudy2FY4JShAYlZsuLkwgXvLtyP8V4vxPxRKoAydSBpgrPl" +
            "WF+E3JvHOQcq9QCAwgPqgURgaTDNy3zlseFR5OW5XYDEyCliYS3x726E/EZXtdcffYJd5ZIOTpBHpoy4VP9OPggATuhmHKdnhCtS" +
            "5F2PNgYSuVp/x+zBntp+MMQra6t/CABOwwmQmYVt1e1d1TszThZHmlyTFJprCafnHKfuRPoQLT5uZk2CiTBNiGkWRvlE1BwnHe2I" +
            "i1cDEWEhUzvYCvHzT3rxlz7s9/9/t7O43jP0R7nRlxcqy2ExALmBEUPcBxVmAK2rcW8jhs93YtwLp5if+wJBR7qmyFRKzrGox3FS" +
            "m8wM0GDW65kdqNnotWNGx4DCATCOdK2MuNNTqnaQo6RLlddEM47RoYOAFeMpahK44rh+4n35sJMHyRRMpoTtZXHLl9L0jTXn3m1T" +
            "5kaujmBgTmQ7Ue/dyvMbB6odG1NlVxgOJiTGKOFRjs5g0RhLp/QjD9zBn82jR1ZjSclkzsvs64l745vtxm9ZTf27ibBZGpGjDJFK" +
            "YD/ag0974VcfBLubFW1XnzlF5X/XOu+SC3NwZxOz9ITCGEazbEfjvdt5dmNfbb9JpLsa70c1LcoIP8WJAICka5LTM+LbiaqLpqOm" +
            "PVCKAq1TIzm8yZirZSKFU+/1qeb/ZvDPr001/73KCUDSPNlYEnljlvwXW8CDK2ur/y0AOKkTwANuRmTxgk/enxO35ibTCeFxmJmF" +
            "ULSWPNH2FcBVEXcOcT83IARDL6h1o1keisKDNviBI3+CDR4hHHjCgXcf6zgAgH7U3mmpOb8s1A6AZ0g52dSeWj9DzPdUD+6E+GDW" +
            "ybUVJ/Mr3p+ZFS7NCJemnFtoAG1ncGWagBT3clb+6VFvw8NBoug17l+/HsJnO1E7apY/YsV0RLNBLspwk7/nxRfu5WbQvlon2vgt" +
            "dlgorWWYC+QTMSpo8oXnTx2IMRVrrSb+zdXcf7ipupnHL6oArqyt/uTl9Y1fe+KiigdBUbBrEpQqgiHtXYCecFPEdFsw72BulOg/" +
            "AMJMu9Cd7RDv98z6Btjl9Y3/9DSM/9ILpQfR9rej3Tnn8TaJho1w03KgnxKZn/VuLsliAjw6t5YAPciUbHhKe6zI1DPHzEAzIERj" +
            "lql19jXevZPrh5/0sn9yPY8/2AzhXqbIRu6jiAErjYXRpahkWCcjwMKW6p31LLs+AaPmpYQoZM9T5GxTZEGKehZDTQ77Zjtds734" +
            "nCZtRS6s5ePuPxJ0RW7qSNL7w4uiceztQEAaRHPBuUUW18kq4lb+uXDmVo5dBzAFXYP0s+T0kvdnl8RdmnWy0ACnhSBteEPWYBbB" +
            "2FHd3ojxszsa7/cfryY86W8r77P0k7rPCgAvSFvC5mGJczt0VhdTr3JmUygQSEdKCiQt4cy8uIVXG+6Nt9Lkpy6k/utTwmUxczJq" +
            "gVoz9NX2r+fh21f74Ye7GsdS8J2U4nymXxS3fM4lb7VEpk7c853UnsWDBxpvbZpu980yArajcTvQ4uPSB96alv/i4339PQCAIuLN" +
            "lkh70fmF9Zjf6heOjxG6xIAecAk4LWTCIVJiSsdkv2txQ4xJC7LytO+ImZsBlxdFlm+T6398feP/+VfWVv/bJzH+CbBV5P6v/auL" +
            "s98B8B0AuHbQ+3MnHfOQaASyYJbpCVIACMABPgXaDmgOuy1zs27frB8eH5w7fGqPfPsRH36M4+CrqMIbl9oBcAocOgLMsn6MYU/j" +
            "wf0om5/l4eYU2V5wMjPr3PyMyMyUcHZGZKktspQALQcrWngJfXHzMy3v56Xk3J7uXh0SB/gF7y4sOLd4U+LdrCgy9tDJJYX8s9US" +
            "LAuHm/y9CNBAhcW+WV8fr6AebpkTTQFQM5NAGosuNidfrJBuili4mPh3N0JY78aHVQBX1lZ/snp8khOAAEtJ1iQOMDOYGkxHqbos" +
            "oGuJTDXIqvr/SBODCMb9aA92NO5k9lC+3v6wyxuFCFjPrL8fdUfN4sjpx2YuJaZb5LQDq6j+47areCL1xQ3c44UzWE1hZCTzXLHf" +
            "Vb2/F+3uZgif38jy79zM9er9EO8U/eLHK/RDAJ5kiy4RQ8TwbQjZMzu4kWcf3o3hTjamUfOyUjjl6FvkfIOcFWCYnFULQL9jdv+g" +
            "6AIwUt7suBQpAAhF7cqR220ZrVKUjZ57X3j5i/bpY9xC6MFkyflz3yKZq89ZFMipWni5cgIvRNG+UkDvCHGESwCfUhoJpSkwJ6CM" +
            "ltJgZqD2zPbvhPjZtTy7uhPj3iTy2IUESaeFCWBjOQIIbdAar6X+vQbZyMr2xwqzWKgCNFrR2pSECWAeZMsxnSPnlxP3ymLiLi05" +
            "WZsRWW0Kp2nmRzX+zYwByO4E/fSDbvbLt2K41TdkI/++ISCKFrsrzp1b8m7N8YTKNDMoEPdivLuR5zf2VQ8iTAMQD0z3D1Q3Zyjz" +
            "wof72b81Lf9F9fjxvv4eFhIi3yBm5oQrLbK5BxyM8lsEQEKmCTnFQmF3YgoHAA521D4PamHVcepJn1fADlvzen+pHeMn3Ri7J5X/" +
            "J0X0f+l/eGapN/j+a1PNf3fQCfDaVPP/XD2/ut/9E8VkkxxWaVIe01lm1iuP8SdCgAnpEmHbkQ0MEUAwQ4yGbm7ojRLkeOKyH1pN" +
            "zajUDoBTpJxhaGbQEDV2gP42sH83cjNhvNkA/JRjoy0y1aa0i5YybmpaOD8lXGqKzHgYnZGeTBJhs0gfqKpijnc/rIZJmDTI1ryT" +
            "uSaYdIA+Bs45AnCEawtbzaLNS4oTthR5USgv9P3M0FcbXXZZUUQHDhUA4+4Ey8msp3GrCZnxZItmGKbtXUo0VxL/+mruL2ypPhhU" +
            "AVxe3/i1kygAyqJLUq537N9UegBGaQNIDyZtkZmEaNCUNtoci9HMDtS29xUHlQTuytrqz6N8vLy+8XefsoyxCbDYMz3IYJ0m5YkT" +
            "jMdBks6QpGAzIeRJO0dAScjEF4WpxA4vRS8KFCXynuLevTx8cDOP372ZhU/u5uHObtR7B6rdYAgTatfJhExmHKcSMhVCxE56bJsE" +
            "IL8Xw+fX8+zq/ikW53rRKB0AaXFPQpuAs5PfA2hA7Jlt9lS70UYrDDouBrMAy6wwskZ3KhV5qkNNjh81HANHqmtyuACa0iBtynzT" +
            "cVpdJZPncXntUWrX0WsMvI+RLvc0LfoZ0nqw/TsxXLua939wJ4Z7o9brOI7AxMGcFIGPsZZFM5n17uzPTMkfyxW5oqrEaKqFY0gN" +
            "yM0YjRZMLQephYEJ36RMp05mPNF0QIqi3P3Ixn8E8/shXvugn//ip/3wg/1op3Z9SUC3KDK36v3FJqxd+KFOciySucVsU+Odexru" +
            "900zBSyYxX3TvW2Lt5fhLqWGBDxSuHy8r7/nIQUAAJrRg41pyuIMpb0JbkUMl15VzsOYgD4BGyM45SwC/V21uzuq27Mi73x60Psz" +
            "b0w1//3qAwM1ACAAzcwlRHteuDZDzu0AmydRNQnAlrB53rtX8IQAxKDxDwCvT7f+0o/2u3/EA1NCDnXNMSAGoJubdSOernwlAS/w" +
            "KdEUIBnyjLPcrJcVBQfteTh5a55M7QB4TpTGmEVAc7VIxD4BbinoyE1HugRwCcU1iWZCNlKyOSX0bbI9K25+SrDQKpwF023hfEPY" +
            "dkVue9WNbkQIZyazIvPTjs2dwlh66AOOlBalmZo0S6Nikl0AnjUWiaxvtt8164fJTEBZpQGMuyAFrKd6sJGHD+e9Pzfv5JWEbA+z" +
            "DCH9tMjCxTR572YebnbwsArgqcZ/yaHycUwKSSVjqbYYanNXDqeUbNFEjENHbY/GQdMD1b2OWr86pi+vb/zd0zL+rYh+xq5hv6u2" +
            "My22ICNW/CXAJtlqCVNH8HEyliJHGQm/2G/3RcHMEHuqu/dDvH4zz6/dzMJn22qb/aj9CU+CmQCNaXHzLXJG7GT3wLIPke1r3LzW" +
            "73//Tox3eo9OjfpKQBSV71NySoacRxAgVNFX3e0XaTin7kQpJd4azELZczyO6j0Xo0/Aliv6do+0jNL4rAopjpROV3lFi+44jzUM" +
            "nsn5bzCDEZEIXdXdjRg+/STrf3A9hPWuWW8S8tziBksR0tuoEvuHlsci/5qch5RpgTjMUauiowqDgTA7ChRYeWMUAmKV4T+aTo5m" +
            "hmjIHsR4/bu97O99t9v/J/dDvJdPwGlyktS2whCV5hnnV5fFv+IoyQnnjzQaOortBzHc2rcjh0UErKPa3Y3xXnDIG4Lm8QUOGv/F" +
            "0ogETGfEryyIW9hgvJtbHFrxRVISwjkiHVC8nXQZjLBwYLr7QOPdHXW35kTOXT3o/tknOZyEbEyLLJ1xcua+8lau9tRuFx7w8yLL" +
            "F73/JoB/fOIfCGBT4ycLIu+kkPYw163ymtfLzKrA1xMhixbCnmw4Fqk3J52/mZlFsyyY5aOoPmuePbUD4AWgyjcDYNEAmkXAQuGe" +
            "VwpwUFS6oPMkPeETME2JxrRIY8m5uSXvVpecrC44d35aOOfMEhMqTxzdenhIQrBNzk6RTUcKzQaL6MEDrkU0hYf9gcc9wQfH+Uwv" +
            "FuVFsNsx2+oVKQDjT0BZBGUxoQlWrta7G+LnHcNOymRmRpiKmRtCBcAUaK049+r5xF/YsYdVACdcBAWkjCNKHcBKWeUoEWgHuARI" +
            "yUKOOcIBQgCMBnZVu9kx2fFpGP8VaqaZaq+vtl8aHn4Upa0QbAqmG4LUEcJHF/UhAeeJRJ5FU+GJYCZEMuvk1dcbfqrteLZB/PK1" +
            "fvzggeo9LQr+TcRILK5ddC1wJgHbhLmTpAEQYKbauZ2Hj66HcG0/averGv0HDhUASUK2cJR+ciKjAYAz0mVkJ+B0Cpw9igizHMgD" +
            "rGdFntXQEXwCFEHiiXbZm3okisjzROWsp3KuW9GnmwrmGay3F/X+rRiufp5ln9yO4e5+kf87CeUOaIBYEZScVA0A4LCryUPrAgaK" +
            "DFYFcB9T42GMau1iRc7/3r0QP/0gC//w293+P76dx9v9CRn/1eOTnAClE2R6xSVrLboF2gn7vZtJhGWbGtbvxninp/pQYdbMkO2p" +
            "bnVNN1twlaH6xENcANemLMwV7QA/248Pq09PgqCoZ1B02Rqesk1sd09t+0GMn5wT97VEpInHdLoqZJLwbXJp2blL7RA/2Ufs4Akq" +
            "AJZOl1XnXznn/PufHvR+1xtTzX+n+vvTagDcy+OnM4m82XBwGOL8KgMQ/aoLwJM2bBH5IR0gUqRSVErQp+6PSkUUgTzakTLsytrq" +
            "7728vvG3TzremmdL7QB4AamcAYdOgfJNwmJWvJsB6ArAB4yyEePdds6bS07m19LklVe8f2fZuVdStfRkMq4vrN/K6GK7SWl5UIiH" +
            "XHgU0jdE2iwmz5OYt1TGs+GLUtKJOgescLT0e2ZboSwEN87yqskJraioPIHJiakh7Efd2YzxwZxwrZkkc42i//qJETKZcrJ4MU3e" +
            "uVWqALJhOwIQUha3Gus3VZEVteGlYFLmofmyOu6IO6tS3MSuWe+kPXAnTRla0p4hz4GR88cNRTQsZaH6edJny2q56QQLAB4/Fsbc" +
            "lBQCSGjNeSdrb7nmL/yWxhQAvP3v3bs/dTsPn2eK3iQcdQ5gU5i2BFOO5oinpzkbjEqEbdWNz/PsBw803s9gE5E0v6wQoAd8ArQx" +
            "gkOPpOVm+1YYOqd+KpbnoeVmWW7oKBBGPD9I0KdkMymK9w6d7GoAzGD/jYWpj76/l705whieGwQlwLKu2dadGK7eDOHzGzHe2gph" +
            "pwfLJ+okIyhlvYIJpdpVnPbxJzBDAMKB6ubNLP76B73sl3+Uhe/fyeOdzJBNQi59kuK2ArBBl6665MyiuHMJ4YwnKkZJkuirde+G" +
            "/Oamxr0cR0EiAywzDdsad3c13p0TOeuBxtPmo2aGlJbOi6xO001vQ/eyoS8tEHfU7WaYY4Sl38eiIfTM9h+orndomy1i7okLMpMG" +
            "OT0vbm1eOL+l2NQnVNlPAL8gsngh8e9PCVfETB5n9F876P0PBtMA/u8PtjNv2DIeqjNPfP01GCKQ50DVLu/JKQCF2tcLmWC47UmY" +
            "MSpyNUQ1s7+ytvp7gdoJ8CIxtoyq5vQoowQoCtVAAxD7hnwvau9eiFvX8rD+3V7/+x/0+r96L8bPi56bI3bLKUrtpo0yTxbHTnwP" +
            "Jk1yBoUXcfT8fzPtG7od072u2kFPdb+vdtA364bCSwkUkRXP4vFRk7ShLvSljCn2gb04odzEMl/eYUJyeSW0B/QfxHj3Vowfd1V3" +
            "tAhanXhCRYANsrXs3KXziT/fctKU4bZTlQIwCWVD0TN7hCiXEEgJlwjSMRI/CRiDIXYV2aBX+rRRAzKDRUMsVRGjjMMAE09MC5jg" +
            "CfpTAuKFyQSKhZJFb96Hzkc+3P1ijG1KriD9nw6+82dXli9cSPyrTaIxrmOtSCURNy3SmhZZJuWEygtqT213Pc9/dD3Pr+/HOBFJ" +
            "88sKARRt45AmQBukDavQULO8r7qvxUT0uWAwy2Exx2EawihDIQ3egY1kxMi0Afhfn1u+AABfn0n/zghjeJ4oUDhS9lR3NjVud017" +
            "ESNf1x4LAQrgxCaqADgtCmPNTIJZ2FfbXM/it3+9l//N/7rT+5vf6eW/cjuPt/uGbJLXlqfJ/4vWf5w+4/3FGedWOEROeTSEHY0b" +
            "9zTe6Zp2B/e3AQgw3Tc9ODDdCvboLjVfgFRHSebFXZgXN58UsvMTc1QDAH7EopxiMOSwkAH9TdW7D6J+Esz6T0rvJKmObMw5WVv2" +
            "/kJT5LEV8wVgW9g86+TSqsjXUrKBp6Q1Xtvv/ckP9rp/6G9t7a7cCeGm0myklr4GqFlQs2gnmIqVchvnCHfirhDlV42QCAtVHYc/" +
            "Xhr9L5Lxf2Vt9aerf897LM+DWgHwknMYWQVM1bLc4paqxSbZnJbG4py4pVEWS6MRdKXh8NCFjEXIrtEkF8oWLyPdsAhIDvY3Qvj2" +
            "RggfBUNoCJsNynSDWGiRS01ysUHOeDJ1NKNRQRiLysapKwqTSLktSv/IE9UDNMCpGfpFi8MJ9aAmCVQS/fGNZbMYzeKe2t6Nfnb1" +
            "vHdvt50sNCitYdKpBEimRZYvJsk7N/NwqzukCkDKatEj/YpjWJH/P1THhdLYkFTok+JGObLK1owxmvYzs+dVd6wYCAA1Q9nKeuRx" +
            "EPSe0i5rCDyW/2B15Wt/u7M/ZpEyMwNjXuQO5la045LCn2NKIwBSCBHCc+C8HJdvtJu/LVo3u5XF6xnGq4rtCGmJTLfFrTgywVNO" +
            "JoMhANlWjDev5/nH26rbYVgVzZcPCuAaZDslZ+RIuXXSc9OiWT8zO4gTu/4OjwGIZjGaZmbGUa8thUyWiaM4FulyQ/+gP3P7/vq/" +
            "f2557Xt7/Z9vvES2rcGqlqSLF33yfoMysxDz9TuMdzZj3O4UKQAT6rJDCumGbe32PFEzJQkFYh4t65t1t6Jev5HHf3Etyz+4nsdr" +
            "mzFudmOxnU5zbATQpKRnxS8tijvfAFtl8b+nf9mMfUNvI4arWxo3y04eD38EQN8s21V70Af2ErLlTrDfCJMWZW6OXGiQaXdIRQRB" +
            "58hklLkpiwiFRUPIzeKeYvd+jNcuiPuJRNB80rYRM2kDy0uUV9rghwfA/qOs+gTw8+IWzvvk7WnKWTF7Wl0jKizuaLyxkecf7avt" +
            "i9GfZFs+tJDynq1gHk8WtCNBEdIJOGx6E6sAkiPThrBBwP+pW3f+q4RIyh9btTjHsf1rh/89/HyiHDf6r6yt/vTl9Y1//gxW9cJS" +
            "OwBOgStrq7//8vrG33rW61HAMkPYUd1fD/HG+aDr04nMeTIZNkIDFiatIyu53SCSAs0msVxKrUailIl17sd47ZM8fO/Pr55pVX/7" +
            "X2zcyxKg0SLbLWGzRbaaZLsp0m4Ac03hQotYbghnE0jbwcCiFoGSpCNSKSIyvrwLVKkFoAEKs8ysHyczOWHRUgkyYs2F45gBqmXr" +
            "yAdR793M9aN56vnEscEhCiARkIawvezllfOJO79j+iCcrBYAC0cPBZyMAgBmakXb9WE3OR2QeCAdxxkRiZiZdXKz7Hm2rCiddkRR" +
            "zKp6a/jfZQaaUZ+wOf/y2upvAYDf257++DayIlFlgCVL/kT1/AHzv/T4MVO6qg+u9/J/eDfqJ2owL2x4suGBZkK0UpGZlnBuWrg8" +
            "JbLaEJTt4cZTHrzdTH5HX3X3f3Vm9sf/5PrG/2vU4ljlZMQ1wVZKtmBGPDX/n9rVuHsrhqu3Qn67q1/t6D9QHKiedC1ypkEuEENF" +
            "okyB0Dfb75jtn6Ra9pW11UvV88vrG5+POOwvDqRMCYqGbJwDtHSIuwQQGSpIdoTC9G9v7l28lKRqmEw7n9OAoBhMU7C14NzajPDM" +
            "OefevqPx6nqWfbqu8eZ2jLsZEMY9b0opGt2LW8z0CwiJ3CzrRLt1Mw/fvZHHj27l8fpGHm9uqm51VHthzNamo+IAmRaZOZ8kr886" +
            "v1I6Vk5EJMOBxu2NkK/vDXRDubK2+jurz/zx9Y1f7Jv1N2PY7KjfnaIsGpA+zc9mBvWAW3R+dSrk7T3Ejp7cOcKycN1g8b+TR62L" +
            "L2kAQpEuqJ0HMd7c9XqzBTfnntDuVElLgMaSk9eWnSzvqN4PZg8pYcrK/62zTl456/heKmgoqHzSGM0kM9u/F/WT21HXMyAT0tPA" +
            "YeshFQ5tC6GYXz55Y5T/PCClCniYbakEOePk7KtN//U5J2f7Zv3MkOeqeW4IEQhmyBQWtTgHogFRDaowLWoUmEYUaZNmh/LXhxwH" +
            "E6nh9RWldgA8Y66srf7+6vE0nAAAkBnCruruVoy3zifubQemwy7DihNOHxXL8ARbIq2WyLwDGhjxBFQgZIb9jtrmoPEPAP/b1ZX0" +
            "T6xvfO7KSbsnnJDeg4kDUk80GkSzcBBIqwk0m2Wf+BY53xAut4iFFFLm+sIIRhaNkSUz9LuGfpxAC0DgSJ7IxxQKGpYyUq7RTPfM" +
            "9m9k2acXvHun7fx8ahTQTrYeM3VkMi3uzCtJ+s6tPJ5YBfAfnVsBgF8H8OufZ/l/Mt4vKiLwo1ysKxWAI5uPSQE54QAQ8qIvbXzk" +
            "gX2KkHC+kLWPrBgxMMZyovK4Q/hPrG/8139pbfU3/5ed/W99o51WjjADHjb+q9ePcQIIAfbVDq7l4V981Av/oqfWZ6EOERJeQJ8S" +
            "6ayX2VXvXzmfup84693X57yc80SLJAqD+8k8YP4LS5b8W0evs19Y9NL7QzOzGQD8n9ZW/9U/sb7xN0fJLS5TYvy0uGmCyqcY/wqz" +
            "CGRbqhs3suzTHdXt/JSjdC8iBJiQ6ZTIfJOck6IN7InPJwX6XbPNA7O9vCgu+9jvDhr/1evJOgFMlcgBI4sE5ZHSAAQUAf3A+TzU" +
            "vLxMjVIz6Mth2h5RKQSdgY5spcJmWzizSDk3G8MPPs2zH90LcasP6z/2QnWS9RT5R4XCaEL32WdN+WNj33R/O9rN9RA/uZWH21tq" +
            "292yw8nzuBERQINMF8Utr0hyqUWZZaGCeep3DbC+6f5dza/dL1v/GR42/gHgr6yt/s4/ub7xD3c0dHpmHQWiK2zsJ6+ENE/6WefP" +
            "T4nMusjNMFBf4Gk4UDyZVPK0IVMIaEXOelAzDWbxQdT7m6qfLYq8JsAsH1PHoDSY/axzF5ecu3AzxuvdaA+pFzzgZ0Xmznn/5gxl" +
            "lQYpauU9GjOjAXHXbP33L872fj/wswDwn23u4rgz/yQ/r0x/1WJ+/3TnAQEpiym6Yax/A9QR/kzivzafuHeCWoxAHgzd3KzTN9sP" +
            "age52n4w6waiHwy9XC0LZiE3y3NDFsxCZpb3C8dBCIa8dByECMu7avvdqN3TVs98WagdAM+Yy+sbf+s0jX+gukBbtq+6Fw2hrF46" +
            "2qKOGUpFHi2lRbRSYLq8MAxzbTgkAqFnttNR23vc3yMAmuVFZL24lpfREQpARzhPigO8I70DU0c0EqDRErbblGaTaLeErQZlqgnM" +
            "p8L5A9WdA7P9SRSDK/POQD6UCz0ylVezsk76ZtmDGO/dDOHDBScXEmHjxKnwLAqsNYTtJe8unk/8U1UAV9ZWZ46/dylN/g0AuJHl" +
            "/8cxfpPpkMdKldPngUSODOYRBqBmoGpZ/XaYMUya4vfQ+aJP8cjHixGqQF8N4Umq43/7zr1r/9Js6zcIzAiOmvtgCsSO2t5u1J2D" +
            "qL3jkUoh5E6kv9mPn33alx+9lrr332mlv2M18d9sCmZwQn3pA+a/cPRK4KGtW8j+rfNIf+E/uPfgwwaRdgy9UX6EBxrTwrmyT6o+" +
            "7nwtjlNaT/XgbgzXN2K421UduWjjl4kyKuQb5KwvCpM6DFEHJpqFruqDnmpH7eQT+2dBqQLIS+HWOOlsLIvTjcyXIJJVdMsE0ABa" +
            "S85daAinmiKtj9D/4FbI73SB/kgeluof4YqaJy+Hm6Q0oNIpJ2fWUvy4CKeniR9czfTTe7C7nVioEE97XA6QGZGZNZ++OiNc9mYp" +
            "T5ACY2amZNhX3byZ55/uqe0+yRmrgPWA3r7pVoBlCdnACfYdzaQFtmcpMwklySw+1LXnid8FvAMa5ef1JOsbwJSIoaxhEQE9gO1v" +
            "qt7oAlspOfWEOZ4BQAOYWnbu1WnKB3vQnSpnrYr+n3Pu4hmRt1OyZYQ+YXAUUrpm+z8zO/VQ2+Y/uDiLH+13q3We+JSqrnd6wuu1" +
            "AOLJhITYcHYEUchvUwc2KUU6RhnlD7GYs8TCx45y6SwbfUDKojKqsBgN/dzQz8wOgup+bnYQDN2u2t6NLH77Wj/7dC8M35Xn8vrG" +
            "Px9MA/iqyf+B2gEwUR43ezhN47/CCpMnKkbLsVQA0RBjke97eGKxlOA1yWaZe1zdm4deBw0WDAeZWfdJnyuvcF+40EUAwZD3rRRS" +
            "o0xELgYknhBXOgcq9YCU6gED4k6Md3KbTD4vAYpRiLGdAGYG00Iub+UdzPY1HlzPsmsXvLvdkmQuNTaGVQHMiJy5mCTv3M7DzWFr" +
            "AUwC42GkayhKJ4B4Q0IbtQygAGYW1TItbjrPjUKiCJ8QbYyXQhNzs97TbnwCOgFSGG0cZ2Aplw6lc+oLRb6iIYZooY/Y39O4t6fx" +
            "/r7Z1jda6FxK/c80hLMg7SRKgIHVwgA0yJlPNbv8ejP5q1tR72Uh3hvB608HNJqUBY8nF5cSgAEW90y3bmTZ1Z2ou3WUoYAoJLYN" +
            "ctoBw3bmIAD0gZ0e0H/e6RQKaFEQ1GTUVJUypHlYeGxkL0IZsRztqy8aNKG5Gcjia57fIkwCLN4O4e6ILe6Ioh2ZI8zxqPr5C42a" +
            "qZC+Sa6ses4vOPf2ec+vnU30Vz/s4Vc/z8Nn28H2TvPaUjhomCyJXzrnk7da4mZPOmchiQzW29J4507M7/YsPvEcNsBys+5OjPeC" +
            "swA5ocqAVE/4RedXmjH//CCih5PtbxIQD6YyQj1OBWIwC4XiwGCA9dR690O8uef01jS5QqL52EkIqR5IF8W9uSCycp/cKFVO8ICf" +
            "ocytOv/WjLhzUhRcfMK2MygQ90xvP/rvwxfaLAMxlQPgqRCEFyYOcKV2Y9j1KQbmfGUUzwnhimWx7JpFgoe2xMC8tsjKUECLQIfL" +
            "FaY0sAvbywzbt3NZP6B2R/EkfxWN/kFeChnVy4ADmAIuJaSaBDzn8fiUbHDESQUBA81y03BMKURH+hbZcqzs05GWLwAkg/UyWP6v" +
            "39y4Pvj3y+sbV0+ynMo5UHVGUCBGIAYg7xv6HbXevtr+btFS7/6DGG/fCfHzeyGu9wy9SUy4Sq8Di/SCw4vYOIurLu6HOWx9Q/Yg" +
            "6p31PPygo7ZrwygHCxVAVQtg7XziHtsR4FHR/0Eupsm/PuTvqSh8UrChblrVAaZVigVs+Mq3AKoCERGW2XOMtBUKGrAhTBKyMWKl" +
            "YqDYmDEoeqVR/kjHirBUyZRpQIPb/rjc/wk1AIqaFIUsL8RiVY/ch5V6JTP0N4Pe/6SXf/t7nf7/n70/DbZk29aDsG+MOTPXWruv" +
            "flfVrtOfc/vX6iHJkizsQLIEIiTZz/BQWGCXJNPZAuwwJhAmgrBEABFgsMNGQlAYsHkPIYPkeCFhJBOSgfeE9Np77j33nnv6ql1V" +
            "u9rdryZzzvH5x8zce9Wu3ay19qrunPwqdq2Vq5k5M1fmnHN84xtj/JU7ZfyNkuhi9CIWQxAKKHMql95s57/zau7fbDtpj3sRKICW" +
            "iPNABlDtuLBLUApa/04oP74Xw90+bSLP5ZcVDsi8SGfckJz9cR87gTwx4/lBuf805f8AQMIiGfbFZWOPLaTQKKCKuHHysxyAMXnH" +
            "ppGddG8hXXnU6thmGmAx/dXhQ2UAijL9DYZqhIc0B03eHaFAITILWXzNZd98J29944xzi9nEYVwCJ5BTnOPnDq2SAjvAZ4L2rJNz" +
            "VzL/nR9rZ3/fb51p/73faGXfPudlKXuOzjgFZE5d55LzVxZEL3ly5H0nFVhcfxDD59vkE6To9dW1vz782eura3+9VqNumW0WQDmK" +
            "yqDuYybanlc93wZGrl5Uy/C9oAMZnyRiWkMWAQjVxc+SLDfMNjdpayXRA4+X3gspM4Lz51WvdERmJBFX0hbpXHHu2nmnb+aC2ZMS" +
            "EQtFBobduyG+f/j74ytvBVUVAIyUBVlE4L1oS0T8mAqAYXDo72B3UI159fgXmSrDhKE/E4BO4LyilavMZE5mM5G21AZOMzlPhEYB" +
            "MAVUC0t/3umciLhd42CXNiiNYUj2/NzgAW2LzCx6dz4TrZOhjDxp1gYSCR0QZUj1TPeOwUHyluocKEaZvHwSAQnEIBABBEc1+kdF" +
            "1al6bHimv4FUIYo4vTSRAIyQJxIDRcB2zLq3yvDZ1dzuzKpbzEgdOXN1UgHk885dXMn3cgEMimmVQTxp78lgNePTYSUjNQCQIjxt" +
            "JTuDRHnBniOFSEvE+/1s1hMREgRYgIOBWTgmp4E4EedU2nJIzOBxif+e2BdhkSiCMYw62QYibgbb+BTh+7NaLM04OXPOu697MB/3" +
            "NiGEHswuZPre6+3sx++V4VY/xv6onjMBkKu6OXXtlkjuUmbjQxeIBGAitml8cDOUH29a4/0fhqSQHJ8DMzh6cXfEV9MPXwK7o5Zg" +
            "nbbRPwQi5VkpJ8lMWkOSfIBetC5PN5EIIIXxkKeZQiiEEaFLGwQyWDWX1OVGSZoJ0/ySlA9WhR5Ui2yRDMhaqjMtkdkqTMkB3Iv1" +
            "HxcikFnI0us+++ZGDI96ZG/brDvuukjTX6UCmDxc47AuViqOYU8liCfix089r9cZ2xzQWnR69Z1W1m6pzArgfsDy/Y3IrRIIN1aW" +
            "l+svXV9dWzvlfp+AAMgh2Rl156/6/J22aufEL+0dASWC5WaM9++G4tCEqAdJAAKIpO3Sul2Lj031QqUcPfa3IykK+BmR+UV1s4/M" +
            "XKSN5ORVwHlIZ4JwQRoQAhKpXtuVBrAKA/jiCrjeEpl1Ke/JoW1AhDmQn/f69nyQ724ZtgDoouqZK5n/xqJzV93JCRclCMK2xXu3" +
            "y/IH//Tte+//m1cv/X31m//F+talN7JsLAIgOUAQA1CMWqZTAc0FbZ+UXs+DeOOBx4OoT5sZWQRj/0WHkb3KaAiAKUAA7Thtv57n" +
            "r511enGH3Fkrw73HMW7tGrt9Whm5x+4/U7LKAdpRaV/y7vw55y5nIi1J8saxjgegBUC6tBBoNjQxigPyNrBY2WITe1MJxgD2YmL5" +
            "XhrcWFl+5/rq2sfjfEcBUYHK5HXq91AvPg6urAuyeBzjvdWi+P5Z17qyIHJh5HADERUQLZHZc6orV7y/smm2HsxOnZ15lL1Xf3WZ" +
            "xnFBAqEEewbGwwzZETsgmuTLULwYi66ST7uZlD3fY1/KOt4xEQBp5QmVLFQAl8INOtiv4zu+NhKIAeyXYMkxEjKVQNgI8fEng/K7" +
            "5zP3xozoxTknF1IJxPENirbI0rXc/9YvMvfdTbP13cjdES1P8SLZgsrcjOqCCtwhZ1xQXSN94/ZqWf7wTlne7lnj/a+RFCyiuUhe" +
            "KQDGvqdNJAzMdisv8ws9tUYwkE+EuU0CSbWy80mS0w2N86dXJlFsJ8at74fibz+M4V5Ze/JZGzN7ZVjSOiQF5FAAZhS0VPycSGfJ" +
            "uXNL6i4tqZ6fUz2XQTqKxE0Ix7tvhQIH6rzI2Td8/rXHMT7smxUThAKIIKnZxvzeU7CUUJwmEoKxZJIVoy7iU83jVRm0VOVBqqSn" +
            "OAUZoJJSGAmpM07OvS7+txjbVhLFDwfl9/71y5dmhz9/Y2V5eZokgCAlcL7o3fKSuitVVvuRrjuKYGDsPjK7s0XbGrUcagRtl7az" +
            "Qbu7TL6TAzlEjp1+Jd1Iflbd0jmXnb8dw91+MspPTF6viZyc0xOqk7w52/5XPtvt/3N7x5cIgLIgu0UizwikMKF+tN79EO7tOr+x" +
            "ILIsQKbHOF88JFtSvbakeuGh2n0H8Ve8e/28c2+2ROZIHuu7IWl9cvNOtN+8Z3azR/b/2OraX/CAv+r9a7+j3fqf6PhrTSNZVqV8" +
            "T1z+CJKSOANmHNA6ZWjrVMEUujUojYN4wEHZYHQ0BMAUQABK6Kzq3DXvv6Yi2TXvHq9Hu3+vjHfuW3y8Y7bbJ3uFWYhEjEOe6Wlc" +
            "uTU7PqvSuur9pbfz/L0F584r4CsJzViTpkGsD+4OjMUBsbl4Qbutck72Y5gmMSgYiUGf3C3B52GEjoQbK8vv1I/jkQAioGhKJn26" +
            "PiTJZpLLD18eSQUQu6tl+dm13N+Z8X4pI/PRVQBqTpgvOHfpWp69dyeEu12z/rAK4Prq2vZxYQATJgFkJVcbO2YNqJlrFqVxB04i" +
            "ktJi3HZEJGUHbiu8E8hprI8bK8s/Vz+/vrr2CyN3AkAGaAqhgU4eomMCQIwYHJXQJ5EeojkkdyIzGK9c2zDMiKI09EoijJs1swTK" +
            "RzGufdov/86FzH2trX4hE4zuedqDwIF+yelrV1vZ1+8U8dMe4qjJf8QDfta5xbboWaVk2D9nddyhCKgRCI8s3PyiLD/cMttuMv8/" +
            "CQE0F2nnInMQwbjXr5FlQe6+iORnB8Ekhw8GxsoRPMmQQCHggUwnr1JSl7M6bYJSLYF4P8a7q2W4WYB7Y/vB9cawMq5maL2Jeohv" +
            "xXBnVvSzK85dXMmyty86/3oHsujIiY5PIJKD+QXnri07f2XdbKMck3yWfZLdYVLitIKKaEn0NoJ9frcMHw3IfiXV9gpxovAK5Bkk" +
            "b4m0ZhwWZkTPtFUWFZI5mbwaTbV/GKltlTOv5f4ne8x3/sTZs58d9tlpkQBp7hF/Vt3CJZddawtmq7ysI3GoBsRNi/cfhPJuz9iv" +
            "2txTYhzViAHskf3NGB4WPhvkoh2MoOBQ0rUg84uq59si7W1g96SBPoUOSOZFZquyhofOd2/Otv+V+rEmAao1aVEST2WVL4GwZdzc" +
            "ot25APemF2njuLlUiJbozHnvL69Fu9kG5l/z/jsLqlcUaJ2kZAwixVaMd24V5Qcb0Tb+3MryN+v3/szaw4GDtJPodKz1t0VgEMlB" +
            "rEj846qqSDqXLlPpuJS88VTX/DRBIJa03oDWD00AwMRoCIApIcXW0bxINuf0/JyTsxccr171/q0ts40Ns3sPQ7i/Hm1717jTo/X6" +
            "ZCIDyFiNNvVAeuyACux7NCuWTjMRP6faueLd8jut1tevZf7djsg8qvJGYx4Oo1m5FWxtQPQwtMCuYpnaHZXzVQnAiUAglGS3b9wu" +
            "iWLcReSzwvXVtY8nUQBIRVrz9OWJpPL/22FqkQFRPI52/1YRvn9G/cqiwzmMrAKgCsi2yuw5p9dWUkWAxyE+cxWAYH91fXQA+REg" +
            "aAPjoG/YNMK8wI97vRCACLSlmGmptFRFDvrNh8sYHZQyHvjczx3cHpUEUEBylbzjda5KAjQRKCokrQC6dowCQASSqWS5YFYnTDhI" +
            "gBEMJbhbJs/I2N/vR/buluHzu2X8zbNOX/dOWxOpAETZFs6tZP4nP/HuNzbNNurF6HFQADmQtUUXnKAVU33hAesydIRS4CiQ3Wib" +
            "n5Xl9++U5d3G+/8kpAopaYvMtUQWx8wBQAJWkr0+uWNkiRc47tce8RIsjThVX0REHKQ1qUwepzBmD3YFAolAKIBy3BCvQEYBw27E" +
            "YAtxd9vi5rrFzffyVv+az742A1nUCcMBRCAdkbmrPntzNYRbO7Bx6rsDSPLuSgUwvgxsCARYRuutFuX3/la3+K8ehfjIUu3ylMRX" +
            "oC4RXX5RdfaCl0uXM//epcx944zTKzMqSwrJJvDC7h9LRQLMODn/Zp79FgD/wSkO6UQIIDOq7UvOL59Tf82JZhjt/IsAEs1sx+zx" +
            "ADZoieQiTq0qVUzSDEStLqm+x9o6DWTYMtvsmj2eFZ0fNReAF8nnRc8vipvbgG1E2LH8swDIqgS7cox989lu/587qABAyjpflOAu" +
            "8aRXmYD1yO1HMX5xzbmfbqkuHXcISpFc0Dmn+uYF1VtnnF4879zbLZH54/L+WJIGxK7Zozsxfm/NbPXfunrp7eHP/Knl861f3tyZ" +
            "PUnh8FTbACNZFExe8z+/snwNOJoEEAG8wueCjgInhSw8T9CIWJV0HvAlIJJfVTQEwHRAAxjA0sAggGRAK1PNW4q5RerFS+S1NzI3" +
            "6JK7m8HW1mN8sGHc2qXtdI27PWNRgtGQCAFLyYkODQqsyt9ppqptiJ9RmV1UXVp27vJKnr113rlrHZUOQDfZ/EQtBOWjGB90ab26" +
            "dq8A8CJuVqXThsw7IGOSgY09F9teCUDbKsnnmo3+JExg/Fd/TP6wU0oAUqp2OTRavsoFsHu7DJ9dy2x1Rt1CBp7IKO83rnTCbMG7" +
            "S1fy7N3VEG53ow0KoK5Wg+ura9se0H9nZXlPjnirKP8cTrNAlb1EL2PRtQQQDNY1DLrGHTPG2lc7JuhAP6M4Mysy61Mc6Z4I4GAN" +
            "4xsry3/PcSTAJBCkUnkzKu1ZkSVNNYAnBUty0KNtR7LA4QoA8RDNFS0vMnsa7ySBIhA7NuH9HoCwafb4Vr/8/mu5/60zjuccZHwC" +
            "kRQvzJe8vn41c2+tlfGLAWJxXAm1dN5FMhFHQtdjfBTBsk+uF+TWgNwtiF5BGwzIwa7ZzloIdx7HsNHE/j8FyQE/K7LUFjmjR8fC" +
            "HooIFH1yo0tuB/JFhwCQgAWyDODAgDBpUk4lMg90xl2U73Uk9eXUUtbEqFF1by4aux+1A4IFYJtmsSDvCAQtSOeK9+92ILMntXNo" +
            "3yiSgfkZ1StnnVt6ZPYwjBjXDeyHcE1SOtUx+9NRyn9h+DUDYs+4/SDEe/fKuFYpUqoYgD3nCjIR3y7kowUXvnc5c69/vZX99Fu5" +
            "+7uWvFvxREtPkZdGRSCkX3JydeJGRkQGuAXVuQver3RUlqqKOqOcfhKgiHBR9NzbLv/aJbWdEiiK5MgJBS0UsLIgysqhFVgpawhE" +
            "BaQAi12zh2edXc3g8hOvdRF6IFtQt3xG3dm7Eu4NeHTYUDW/ik/5dVonzXcHjH8wqRxCIPp2ILyBAPtm/UfR7neBzTnIRRzTvoFw" +
            "gnxJ5fIbmf/GWe9em3N60ZH+uLWLQjAA+htmq7fK8MGO2QaA8wc/5yE1ATAOQgB6BdmLoP3x1bWb/+7K8mtHKgCkyh8kkquIl5RQ" +
            "dBz+f0+isP/w1AJZDjweECgdCUZiUKaEpV+i6inPFw0BMCVU8qGQWOS9+UOcpLJ5mWh7BmKLAC8qrwb40Cf6u2YPt4wPdi1udY3d" +
            "PtntJc/4oCBjIGF7DuZUYSAX+JZKNq/aWhCdP+PdxbNOX1tQPdsSmXEiDqnm9yTHAROJW9EePY72eGAsh24ucQJtibS9SI5923d8" +
            "WTdhJbnTJ7uR42WGf+lQVwAQUanKmpzmeIRglbTp0EYGZPkoxnu3yuL7Z137aubkAsZQAYBkS2T2gtPXVjJ/ddNsM0Qrh1UAAuBf" +
            "WHuY/8xM+3d+M89+X1tPJWxISQCrci4Y09sVAQzI0Ad7JoiTWP8AIBTXEp3viMx5iAc4mKSd08Cr6JzK3JzKGaeHJ6EbAcn7T+vu" +
            "BtsJOLqsYSIjJfeQVuWtnSjO2MhQGrtGhqdpqZNBAH1j/36IN9fK8MEZl73RUeST/ZaiM4LFKy3/nY8H5fd2DNsF9wmsw/YdSdsw" +
            "2/zuoP/f/bDABwUZS7KIQGFAiEnZEGNaAFphsSyfc5nMVwGK5JXrqC7kIvOVl21UkoQEih75sGu2E19wOU6iCoolypBK0Y6VLLeG" +
            "AKKKLBOZcYlYnLg/00ClDJSJJ+chxOT5HNyL8d6ZED5ZUj2Xq2vrZMpCICkIO2edOzMTQ6sfEUat310dUy3/HxmO2Z+uH58iAVKp" +
            "41BVRdi/HquTFgAUZOiCg02zncfRHj4K8c568Gs/1mn9vguZfzsjWzKajP5QEEIHZjsc/Edz0vqjB9+fhvw/KTdde1mzS2fEXfaQ" +
            "nKCNs0b0gD/v/TtnnX/LUtpEiWSqKEErS7BfEak7JbkbwV4BDAJRRFrI0rgxB9GR538lta26sODc+VZEe+eEcoAp5A1+KBxn5JAa" +
            "qQlBsLAD5WqIisSmPX4c46dnVV5XyMxR+YhUREBki+ou55nOtFTnM6BzXICoIXn/e2aP7sf44UOze30evkZxKi2MWQrTAJZEvySK" +
            "ZFYcnWA1xcSJZKhym4yb4JqEiZSRLI00UCjp4FUFPuVQgA6pNIYJgNqgH/7thokDASgBLAOttCYEYGI0BMCUQNAiGQ9mExbuGe8A" +
            "RB2ATCUjiFnI4pJz566Q70RkVoJF37jVM24Wxl6A1eW9EhMHZA7SygWtTKSVq7RySO5TQqaWw15d+IOigZEhoAzI/loIn61H2yiH" +
            "MmwKgLoEoAolEaaTxC/XNzB6JTn1WtA3VpbP1M+vr66tT7PtwzAUjjEdlZQQKVPz4YZyXRHgThk+u5bFWx31i+OoAESUDswX1C1f" +
            "8dm7t8twuxute4hcVCQtaE8f1kDo2MHCQ4hEHKR8EYOWTOaBAkgvyOecW2xJaAnQxQRdur669guT5ACojfFF1aVZJ2cFcGMy6nvt" +
            "UIR9YqcL7h6XBEcg6kVyr5JXDP5EUmOm+si908jtIhE3oj1aLcL7r7ey394BliZpR0DJVGbOevfm5dyvPIp25yCB9dS+Ae6aFX2W" +
            "awLcs7QCqs/F8Jhdh6g0i4pDIEglzVrAvAM6Fdk5qp0pRlrPbL1H9g9NXPGckUIAkvFiyVM5yZpIBOIykVYm4iZJMFopAKZChD9Z" +
            "kfb0Z7jKPTO4G8r7K849nhe9OGk4kUDgAb8oeqEF6SjQHedcOYHqmGF2Ucp/4RDjXyhAlJMTUbImsAnbihYHZl/0zfpG2E/Nyt9/" +
            "MXNvK+lGTcVzECoQI9hSnVuLg39zWVv/dP3etBIAOsDNqcxfytzr885dcCJjE1VSVYiAQPf4pXTMJNSqULQYwUjSkkFNIVUlWYD0" +
            "gHpi5JJyFDFP82dVl+fFzW7CtiyVEj60i7UCYFIljpEWybI2kIcRAds123oQwmeveffbWpC5SkFxxBxOzURmnVQVCVLVpiP3LYSU" +
            "4GA9xpu3yvLDHYubEbDrq2vv31hZ/k79uX/nweMzv7XVqo3ycYZRRrCMGK3qiQCiIs5Bxr3XhaLlZohf3C/jRwOzrgJ5ptrJgLlM" +
            "Zc4L5nLRTiZoKSQTgdN0NVXXDSjV5ZNOmagTZCLwCjghfAqfTglOx+xfgwoNATAlVF6maCN6NSoikB7wIokQaEFnZj0XSLlM1jXT" +
            "ZU/eUo+41eSrmpJ8D40opwqLA0AEQdwIvHe7DDe3zXYPsPPigaytMgtKrAbxSfapgGjFRgaOVdT+eAwb//X2sycBJC26UnbkqZAA" +
            "adFx9Bg9IIuHMd67VRTfO+vdtUxHVwEQlQpAZeaCd6+vZNnKhnEjxBgOqABEKOkPU1msH2R1R/5eCSu2Q9zoRbc+ozKv409KgAid" +
            "QRdFLs2pzD4WbNQr7uura3991BwA1fsjJ/6roYB0RNoLzp1vQWcrg3wSg1qi0XaNG7vGXiCPJBFS1QP4sRn8A/sjwACMlD34KBjA" +
            "nlnvXhE/exDiDxfVX86EMxx73BJRIJ9XvbSS+2/dHISPe9G6B2WbBxGreNVJ+98gwYv4THVGxgwpqb23JbldkseGbTwvEGAgQyD7" +
            "JK1KiDa2baSEd5C2h/i0jh1/tKy8jqceZrmvzJta2G4A4i7Y3QU3IjjIoO1J2/IirXnVizOpnNrj0WOKRKrcA2Mf10HPv2BPezTW" +
            "OTfA+sTgXrC19/vlL3eczna0Nb+gcmWiH71C8hjTL4pc+aDo/m//f9v9v/CDQfn9acy7yfuvrUvOXzyr/kou2gFTIodx26qmy/1Q" +
            "iaG3qtAM7yDDMneBQCXdWJQxSS4CdKJ+Qf3ledVFL3K/OCJkVKpj9YCXCe5hgC6NB6irgjzRTwLsE73H5N1N460ZhzPumDGwqhLg" +
            "HOCM5HFVAwCAIuyZrd83++Sh8X4/xbcDAK6vrr2vgCyozn47yy44kWzM4wNBBKAojzi+gxABfDLMnexXEDoRAmhpFh+V8Yv3dwf/" +
            "7eOUX0M0ETOZA3wmkuUqPhfJMhGfKbJMkHlIlqnkXjTPhC0HdDKVjofM5or5XHQuE8wSiDuR2wND2Vj/k6MhAKYEptpYFRvHmiEd" +
            "5dqsDPyq7kwytnxNsB4YLIed8QdfO13/04zA3Wibt4ryw7tFWOubFU+oGQBxkKwNWZD9iWAiGGBlqkfKKrRh2BM3kabnoPE//Pqz" +
            "IgGGV1rTKAE4hGNJkQhwx2L3dgifr4Rws5P5pSyV1xmtdRFRIJtXvXTFu3dul7LajegP5wIQQf3v1KhZXR7x295YWf6H6ufXV9d+" +
            "fvg9AiyM5YbZ9i65uUSESTxQBOhU/KLXy0tOl9aC3CuGCLtpx/wPQ5CSE511MndG5ZwHPJLBMX5jJEwYt4yPdiJ78WgCTQRwXpLc" +
            "7jR9J8CIlHDnNF7KkigfB7t3q1/+2tXM/2SWqhOMDQVd28mZi7n72nLmLm9afBAiX6pyol9GSEUCZyneHRhdUbI3TBYiu3H8EnDP" +
            "BAQQUgLfcshwHhsCEQfJvIhXgZ4iBuw0o60AUBVRqcft6d0QLIhB12x9QHZbgjmZUC3hAN9RPZurtEVER5zt67AGneIkK0P10Mcx" +
            "SjEginsh3vugX/ytJaeXvtnJfm+bmBsxo/6hMAgyRfuSd++93c6+c6eMd/oWB6etQuIBnVdduOrzt+fVXfBAhol4ricwstcZac4Q" +
            "TLiuAyktSGdR3JmWSN47Jml0NT75yps81uUv1Qo0kJF8uqsEUJJh3ezhQ7OPL6h+3QOzlJOrh5xo/JMagf56jF/cKcuPdyxuHxEa" +
            "o1kqNzouoZ+MCbJMeRlOPDMiEHUiTjG+WgSAFMTujnFjPcSHJWF1do3qPoYTERGoJklJ5dAUdXXJzfToNamqMgckwkAldyLom20+" +
            "KsPDYM28PykaAmA6IEFa9XfKCeq4QXKaBub+DkESggHZXQvxk8+K8pMti7vh6QFInKDdEjl7yhKABtI80JpVPVM4WAEOjAwBCEZa" +
            "SEZNbdicmhx4xhhenNQeiom6mXQhKVj+pFjrAVE8jHb/VlF+/5z3b2Qqo1cEANLEKjJz0fs3V7Ls0w3jZoixllKLVFo/7P9NfOqr" +
            "jIYGPp2vZdj4r7eHSYA08YLbkb1d404kiyyV0hn/fiAxIzJ3zunFGZGbXbAcNQb1NBBU9Zczv7zg9KIq3Pie76opERSGcjPGjd4J" +
            "ITQiEA/JJ01uBiR2kiCm4bUlwF3a7p0yfvwwhI9mM3/BCbJxzwUh9EB7yembV1vZ128X4YseYr9J2vfsIEjl03zy2sxgX9Ez8vch" +
            "EguznYiTpdfPAwRoQAxAUQ0mE41zSS4L9XWp9zGbqIjRUyvhpO4Lpr9YIBgHKXTjNBUTSFA8kSW1xOjdrMJPphdqlyaliAnGNAPQ" +
            "Iwarpa1+OAj/3YXMvXM5c99yxMQ5AVUgIHVG5MJrmfvOtdx9f4u2HiK7k55sBdAW11p22cWLzr/eFp1La5RnspQ8DpNf2iLmlP6M" +
            "c5c6QWe2EY+sHiEQ50Wyyt4dR90h1WBmEXse8qdgAHfNdh6FcLPn3cNWKml4elQG7T2zj+4b7w2GvP/Dn1KBuuRJr50qozVfrU8N" +
            "KefGSWNvveBz2Au5GYskE8Asxf+HmM5pPPjtMFSQ9MA9LXWf97fSfa9Ic5CksJkYjDG+BPPIq4qGAJgCqjuDKQZKiIncei8GdZjB" +
            "gOzfD+GLj4rB99dieDDg09IaBSQHOh3FeRXUSQAn2q0X+IvefT0TzGwbHw5o2z1jv090u7R+z9gt92qWoohpIAmBtEjEOn53aCB7" +
            "oYNAWpVMrQsCgZ0UJ1dNRt07IX6+UsbPOplfyIUtDnkhruXZv1Y/v1WU/+yBTosDsrl9FcCtbkRvSAVQqeqmowGoqhtgkjV2Lb/b" +
            "jLw/MOzmXmYmitcVQe4kv5j5NxaL8MmW2W7vkHi/acMDflFl/qLT12ZUz6TcoBOBBpa7Zo82o20VJ2RSF8A5lewU5cmqBbcgkkcu" +
            "jEYFARTG8kEZ76wOwq9eyrJvz0LOT8LrKagzIucvZ/rtc5n+xqbF9WjoNauBZwdJc0ArA2Y5vpwXkQwDctdeEgUAkKT3BhTA6GnR" +
            "D4EoxLkqWzYmGOTG9UQf0QbIVIbsNO0c2nbyIBoPc4+ODgFEFZQMog4iAo4jmHDTWF8xhV+pnYJ0iYBtR9v9tCg/vNzXX15ybmVO" +
            "eBanCcUUYSbIL3r3zhut/FurRVztYXIVgAPcksrCivdvzYuc9SdkoX8ZIUhhR/PiLnQEM8ewF3s5AGrV2rhHmpRuT+fyGn5/YBw8" +
            "jHZ3Pdpnc6KXfFJeTu4cSd7/8pHZp3fK8MluIkgPnWcF4hwkm1TAYUA0Io5yAwugLoVTuHEHJkulSEs7hoThk895xFtPfVuGOt/M" +
            "9adDQwBMD4yAGfdqn54qE/zzQmX8d++HeOuHg+I3Pi/Czd3I/kFWLUl24DoqnbbKkkvlnybO46Qifk6wPCP+vJEGoRqhgRJL2G6P" +
            "WB8YH/ZoGwNiu2+22wd6PbN+j+wOiH4gBhEoAhLT+E/evtf7v1699BQj+8dX1zbkNBK0E1ARlAoRPa1gnnt/Jy+ykhSR5YMY798q" +
            "i++fz/SNTPRi1SUOG/9AIgOeIgFIyVU6F71/ayXLPtkwbpQxltVxTcvbIpUXmfXfuA0QsB6t/zCG+126nTnqOYCWwsHHg5J+UeXC" +
            "stfLj6I8HESG47zop4UCMue0cy33V896dzkXtEDDJDa5kCjI/qMQv9iMthmMx5bREkCd7GUMngj1BRCNJVPIxKnOlQG2S27fLuMP" +
            "3wrx03bmlhR04y6cCWEmaJ3z7r2VVvbe/dJW+xYHpyUpGhwJcSLaVp3NRRZSFNHIKrC65F5/QO5aiuN9KeZHIlXwYeVgwgTGVj3n" +
            "uwkl6twns0+lIKwYW5lyOFpqW0RUNNOUQG7S8aSe4sSNmZdEJHlAJ9zvYR1hlVBu4nVBCZSPoz3+tIjfvdaK32ln/mc8mZ2mKoCQ" +
            "2hE5t+L121cz971Ns/Vg46sABEBbND/v/MU/dHZ2F8B/DQAf7djvn7RvLwIkKQJpKVoL6mYzib6kxcPmbE0KgHySi1+QvMpDSXWf" +
            "ap8ASiBukhuPjV9cIL49K3LmFDebCEQGsN17IX5432xtQB7m/a/7qE5kkuo5QgARqVLZKNe8AupFchHoqEkba5CIgSwtJembKl6K" +
            "SeNLgoYAmBIs/Rnk1ZCgUsCUkRnb90O4+aNB8f4nZfnZZrTuEWyzOBGdEW3n1Lbs1wSd9H4UB3gn8BARgThUNVUIN7MInInESuVs" +
            "UIISISxhvYFxq2d42CfXB8Bm32y3T/Z6ZO/P3HvY/1OXzq/WO/nf3L2POZW5mEp9DYcWEEm1MZXxpFqVnHrRJfsj+0iW8r4KIHx+" +
            "LYRPOlm2mAOtkR1A+yqAi1e8e/t2qbe6MfYMiFUL01AA1JPpoR7D66trP39cDoC6gcIY1gN3doiNc8CVSRLhAGkhO+Pc/Eore2ct" +
            "xLu7MQ76OLqM3GkgAHIgu+j1wmu5/9q8cxdU4EGZqOQYIezSdtfKcGv7GE9BtW/RxOLnaf6eLOSAknZSLR5Ofb8Q4CBa/14Rbt0u" +
            "wq+d9frejOgik+0zVvsKulknl6949+3PnLy/FbHVJ557ecevAgRABmSzIgsd1bOK8VRgBEKf3OqSOzFle5ZxZKzPCkwRVwGnULRB" +
            "SEFK6lsl5x37RuEUQgAq1CFp0yQBxAlcS2UmE2lj8raHQ8om+uIUUDVFMZ5qDQMC6EX2V8tw87NB+asXvHtvQZ6u2z5e78QyQX4x" +
            "c++93s6+fquMt3oW++WYxKYHdFHd3P/q4tLy8OvvzulfnYAEOOzUP5dbN4WKQ9ui7bPOX2jFcrUbURy2f0lJ9/LqPcN445OZMIQU" +
            "I3/ksRFgl9Z9EMOtFa9rHXXzCrjJym5TDBLWzT6/E8OnO8fP6ZIIAGSQ8XNXABBLc/goJL4IRLyKd4BKiuEfaV9JKIQQyYE1SXdf" +
            "ajQEwBRR0Wr1xPuy6qyEoAVKuWO2cbuMn348GPzgVhlXN812j4qhFQAecB1BS4UKnJz4ZAyQQ/sVgC7VH+1Ucd5aS5gJNxsVi0Zc" +
            "MtCEEArVKFKSxYDc/i83tx71jI8HwPpPtrLdnrE3HFpQAIOS6A5oO33jYAox4HV80lTEddWJHWlhQgAFWT6Idv9WET445/1bmerF" +
            "sfxIJFoqnYuZf+tatE83zNZ3zXb3vEmnvJ7rxehxF8xhRv9BGMAds+0HIdy6pPJG5rQjk+UBYCbSOu/c5Tda+Zs7Vuw8CHGjfAay" +
            "5AzIznt39u1W/rXzzl/LBZ1U2HMySX4hKLbMHtwP9qBnJ5fQFEkyvqHFwvj3bCX9LY8pNzguIhC3jJt3ivKD11rus5aXb1cqgLHa" +
            "MQgzoH0x99++0sreehB4t4ixeJaKjq8qBEle2xFZaoksVCE4o55nGlCWZtsGoCXSoghCKi9ZL2ZfSM4XEjGSZeXGnyhGiUjfcqI+" +
            "JbYbswuV5EtSFMJpp5HqGCahIQ6HAmgB7VmRxRzo6F7S97FBgBCBWB0RNnoXVUUmKu92GKpdn7r0YgDiptnmF0X44PU8fDib+SUH" +
            "+tPIwqtcAOeuevft5cy9v2m2EYwjhzcJgFw0P6f+wvi7TrccJdV6lidLAQ8rKes1yjEO6yebHrcvNZR0LZHZBXHn25C2AttPJahK" +
            "azDnIe1JChwQiJEIAcdL5A0pDOB+sHsbnneWFK/lwMwEV6UIgQGsd7uM7z+Idqc43vuPfUJ/r6LCOKCB4Zgyik9ABS5TbTuRbMwx" +
            "iREsC2MRUwLIBi8pGgJgSqilQX2yXxoHouIETxrKFJhwehK2MSCpj4RBYo/cWY/h/hchfvjJoPj0YYiPusZ+PF76KCriW6qzMl3j" +
            "v8ZR7RFpEKnHe7rEgraR8qGlmECBEDJjwJwB5yIZQZCptItESiyq0IK+8eGG8ebtGL5/qwy3+yMYUiMegWCi4jqHNfVEfoNjYQC7" +
            "Zr07IX5xuYwfz+SymAvbt4rynz02B0CNpOX1s6IXrzh957bqzZIsMAXj/8kjwgipDY9twXpm/btFvPt65tdnRJb8JFJUEVVAZpwu" +
            "vZb5d7dD3ChoxWbkzmkzLg8jA/wZp4vv5P69N3L/rVnFGd2r8DEmSDMRdqM9vlPax+uRm8UIJfk0VQFoCSrzYkKwmtRPEzM7DAPY" +
            "j9a/U4TP14r4/qLTN2agixPon6mAW3B65Wrmv/25K3+wa9gZ8OWJMf+yoCIA8pbqnAc6VWzoyCEhAsiM6sJb3v/ErMjCLrnbI/td" +
            "s14AepHsB2AQgTKSZUzkQDSSNqTaGhoXWU1Ep7kkSaRSgKPUxj6unRQmJ34oceq4JMJUyI7KUJiaB0IAtCDZkur8vOgZFclPwS2I" +
            "QGBgqGKtxzLAhxRyp0LVhhh5aokyAfQjB7fLuLpaxO9eyfw3Z4GzOM11WeUCuJTp117P/Xt3yrjatzg4JDHzoVBAZ0VmLjp3efx9" +
            "AwaxrsWNARkVyLxInnJcwNWLSZFa+AoIUmI2hWRVRvc6vKP6+L4KEJOcFxE4Ip9VWVpUN/fY7HGkPWVcCuA90E6nYOTwJAB7CQCL" +
            "AByZA6BGVRZze5128zL59Uy1JWOWRQWAKAgbwb64G8LHJ3j/AaT53AHZOOvDGgQsEiMnPRZAM6CtwFghhARiBPol2Y/k1JwGDaaP" +
            "hgCYAgigNIb1EDY/KfV7kSzOOndtRmUhA52qOgV9FUgTpZKfSV3rb7o3SD1BSrK0REwYgqEckP1Niw/vhvDxzbK8uRbs/maMOyEl" +
            "1TtxUPCQrC0yjzRpnzoWeEwcui8eqElbBXHmPpmukpSLT4YWBOLKQrQzXdqDuyL3AR4qJxsZsrcwmRK5M1ZSpCEVQHxwuyh/cMm7" +
            "tzOnl0A52ug/2EZSAcxc8P6tq5l9smO27QQ6RRnpsFdv4gYKonwc7dFasE+WnF32IpMl4EkqgPysd1ffaef9QJafI9zciNyJaQEw" +
            "MRQQL3BnnS69m2df+1o7/+klpxcdTzHeiqAk+o+j3btVlJ/vWNwd5Z5ViFMgB4WT5zcDkzE2PQUAAAQgbEY8vlvGD67m/qfaHrMC" +
            "+vFVAGAGdC7n/icv5/7vPI72oIz2TPM6fBVRqcB8S2ROgXHDb0RJv+Dcm99W/SNfAwaBDH2g14vx0QC43zd71BfZ6Me42Sd3ekC3" +
            "Sw56MfYLoFsCfSMHIZWPLSMZAhkjaUPE1J5BOeoiOZXwZeAplGCCZNn6JM+dZB4gQJskP8pTfZEqB8CUVhYe8PNO565m2WuLzl3y" +
            "kOw07ZrAisid0lBwRDq4ljRIyrMzFRzwYp8KAYhbZls3y/KDt4L7uJ35n1LCySnGXCXdrMqFa7n79scD/f6mxe1o6J/UoABoiWbn" +
            "XXbmovfXfrgdv/P1eff/qd8/Sf4vEOlG2/yoHPydW7G8HcGYi/oc4jKRLAO8F8ly1TyD5B5sZ6IzmchMDpnNIDOZSKsiwxxERFNm" +
            "LBMxS1FlIk7EK+lHVfGpSD6n7twZ587ejmGtSlT9xOlQwGWCzgS5IpJCiegFHl0FYO/DgHXNuvdDuPW6c49mVM4J4cYRJJJk37h9" +
            "O8Rff2h2+7jYfyD9rg5QD7TGXZdVY2GIQDEK6VaP9Tkw44D2OGtbArE06xUpgXczB7/EaAiAKSEC3IzW/XBQfHqvDA8WnVtcUFk4" +
            "49zZJafLHZXFHFAPzXKVlgK5ClUAn7LHwQ2RAjVzOextO+RGSuX7UBtWAqYMvUKSiEILZLkd+fBxjHcelOHug2gP12N8vGW227PR" +
            "S6BV8qpWDjlTyfJfphv7JPUAgL3QAq9AxwG5GUNyLp32WGTvcQprExEKSNg4rvJaBXA3hs/vhfDRjPgzuUqHkNE82iIpnlrl4hWv" +
            "79wrdTWkRfE0PC6ClDPitN66lHnZbPdWUd5c9nqvnflZR+rYvRRRIZGLzF7K/FtCwIvkn5fxi80YtwbcS5YzepNInpe2Ilty7sy7" +
            "uX/vvVb+02e9XnVkNvGZJGkisRtt/V4ZP3sU+LgYwcOtkuJ2vUoLE3gM9vZelfQJRLA9p+vpYYB1LXZvD8pPX8/9hwuqK22VhQka" +
            "NwXcotOrV3P/jVuD8KNutG4V191gSqgUAFkm0sE+cT36zyWiKbRL2i2AEEmJc1WvEiiqeFFllkUCIQChIIseudk3u9cjHw6A9b7Z" +
            "Ro/c6ZPdHtnrmvX7ZK8iCPqVF68ozIqC7J+k6iFoEXWCy4nVbRRCHJDrBJ7A1I/pzamJA5hMibDfRsoivyA6u+L8ymV1b82InBFw" +
            "Yl446cdZ9mCPB2BvHMKjWoPoeH7do5sjIKng++lJFwPYi+yvFvHWrdK+e8HjazPCxVOprkQsh7SWvf/W67l/Z620uwPEYgQvsc6o" +
            "dJZ9tnJG3RUn4kaO+Sc1guUjK2+uhvLjW7G4WxClJpWg1o9VLLpTiArgXarbnnmIzyC+JZrlIj4T8R7IcpEsE828IM8g7Y7I/JLz" +
            "FxdELznQywiTo5DagswvqDvXErR2gC6evLZFBd6LzEmybUa+SljlASnBXkme6AConC7FY7PHW+SDs8DrXmSsnCilSLHBeOtmCD/a" +
            "inHrBAUuBJCsGn9ln94bdX+MZCjIQZXk8FiIQLyK8yqdlHRwZAKARsSS6BZEvwkBeLnREABTRAnErWjdbrT+/Rgf5yJZR7TdUXQ6" +
            "Iu151c6Cc0vzKmdykZmWSJYLOm3R2VxlzgO5klqxiKopItCltZKQhKb1uJglL6UZGUjGSBQlOCiM/QGw26Pt7hi3t2Pc3iTXN2Pc" +
            "3oq20zMWZVWbc0x3h+aC9ozivJdX6ro5RCVGMTIW5MBGGAxPQm34TctbPmQoj60CeBjt4e0i/PCS9+9mkBbGWACSQK7avpBlb1+J" +
            "9unDMtyV/RXMqZz3sqcAON3ZJoC+sVgr492bRfnBopMLc6JLE/VPRJWUtsjC5cy9m0trZsGFxZtl+cmDYOtdWj8YYlU39ymJ7j7t" +
            "k/I/ZAI363Tmotfzb+bZ197I/HeSx4zuVDSKCAbG3oMQb94qyi92LO6OSNyJE3EO0pHDS4OPel1YJIpgDFPRKA+hIMr1yAdrwT5Y" +
            "zvntHNKpVABjnTADmAtmr+Tupy5k7lfXLT4KkaFZfEwPgpS41QMzGNf4r1CNa/VCl7ViC6mUlgzJaNN4IYIIFObcW5bkpBARVvWl" +
            "Y0mWfXKnZ/agT97vk48HwGbXbP1RjLdXQ/ho3WzzqNw2TJ4/K4EyCgqcQgWgIlrFH49NANQns1bvTdqH+suTzEXD33OVsbGgbv6a" +
            "cyvv5vmPnXf+mueEIUwVKJRA2jb5qEvbrSTCI3cxzbOnC2ca7o7thxdORQWwady8NSg/eCNzn7cy920lJslSs9c/Jd284tJrmf/2" +
            "Jz78cMfiTveEJKcZ4JdEF86rXm2LLICUEVVykurRs7sWw+cPLDzspbAcq0uvCZ+4rmTvv+pBKwGKpuTCIon000qK6QRwDuLnxc29" +
            "l+VfeydrLcxCF0a6WkXgBfmS6sUFcXObsM3heHYFJINkOWTOiWRj3gMkOSjJ3TgicWyAdYmtdbMvLhu/manMglQd4Rc3MnTJR6sx" +
            "/sZDszt9oDjpB9J6Phdpj3t7M4U3DALZjzj5nhMAmcDngramUoAjQwBGoghkAPYvmGYufvnwKhlyrwQs6cljaYx9sNyB9USw4QGX" +
            "qboMIa9Y0GzOiZ8V6cw4N9sWmclFWrW8KhO0c0jLC1oqkmsyup0xLX4COAhAvzD2SrI3IHZ6Zjtds24XySuyG1kMwLIkypJmkSfH" +
            "Nh0FL5COSqejctalmKBXNbtnivkUFgOwMExDAYC9tMtTE8zvrwlH7tsBFcCHHcmWWoIOR5XIi0BJNyty7mqWveMAy5OUbqxsuoe1" +
            "XK3YKhLgdAiA7Zjt3iziJ+e9XX4j1x/PydbIx/lEz5I8MRfMXfLu7TmVs+edXr4TwhcPY1zbitzaNXYHQAhmFmtPOlPaXyeimUjW" +
            "FmkvOZm/nPmrVzP3ziXn3uqoLCiop0wGhQCUW2b3V0P49EG0R6PGt6sAmSDPBXMq8CJw1Xx8VBKnQz0KBGIA+yVYcoTFwzhg+i23" +
            "VwfFR6/n7rM5lUt5CjMauykF/JJ3b1zO3Lt3Cv2ki9g/ScrZYDQIABWRHMgzYAYiPMW5PVKxxScNdQKASx5Gv58QFrXDsFYRhOjc" +
            "ayRLkGB6rXsrhF8tgP/nbghdM7OjQkIIsEzhBAMDok4YyiWE95COjul93Dt2PjHmn2q8rZKFOQ+4E0Jh9qYtB6gX1VzgOyKdRXVn" +
            "r/psZcW5r51x7lJG5HuFHyftGKElJWzGuPEvLZ//Rv369dW1//qkr2Iv0m46toTshadPBwawG613swhf3C7j++e9e7stnANk4jGI" +
            "IpYL2ldy/2Ov5e7XHoR4rx/tyCSnCmhHXeeyz1eWnLvoRD3GuE8DWW6ard2P4e6uWa8mmocmiOH9PtWHWL28V6udT9BFeyRBX7iz" +
            "JDp3xWWP2l5mHWSUhKLmIdmC+MuL6hbXJN4rGPdCURVAJuK9oI0xbZu3Ztv/OgB8C8Av330wUqgbU06i3oMQbve835kjz49i/INk" +
            "gPQ3Y1y9WZYfbifv/7G/0d74K8hzkdlxxxgCFhPBMYgjVL4QEXGSSio6ES/7Vb9OgqRk6DSF+LZIS5wggjDCqnwuqUvcD9V6sqt7" +
            "Lww/b/AM0BAAzwi1x9AqYyEAcRBNAAzqmSyLok7gvETnqkyrmYhmAs2SlMlrRfwxlaxBJBhARiBW3uvwZ5bPd+r9/lN37t+LYAyk" +
            "GdP+D3oux0VaHIjOiHRyyLykrOIl9u/N4YHopb9fDVKWhu6AKI+t9zIiDnhcTksB7JcBxHgns1IBhAcxPlotyw8vev9urjpWEiAC" +
            "zFTaF71/1wOSC2arGL1TG1KnvQ6HMSDKezE++KQovz/v9OxF795wpJ+UBEjXOPMFrxdnVM5czNx7W9HW1s1ub5Tx0Q6w241WFGQZ" +
            "gECCmQIzItmi08VF5y4sqVxc8u7qnMhZL8irtk9j/JMi7Bm3bpfxky+KcGs7Wm+UuLrkmhGQYEkMusbHHuhJ4i2q/CCkEGQVtFwl" +
            "cvIqyJBCZaSq08bSUJZEnFadsr1DBFAYi8fB7j8I9qMLnu9lTmaqBKpjGWIE0IbMXW35n/isX/7GRoybTUnAqUFUxLVUO7nIvOwr" +
            "i6ZHeSYcd4URyWP7xHxTJR1rQ6QtIiqAi8BsLtIW1GFxRxr/iCRLsgxkD2mcG5sAEEBVkzzXp/6MOWASVSGAZJmexsgGZUZ0/qxz" +
            "52dFC+7PKVK1nvjqquKAIrErucB3oNm8ytwZ55bPOHd1QfRsLjrjwBTffLr7XyhiPcaNP3p+8Ynr5sbK8u86iQRInadOw/1f00ej" +
            "5FEZByUQ1o3rt8rwwest99MXnXtP9xPSTQIq4RedXH0t99/5dBA+3Dbb7fPwsrU+hWwsXnL+jVlxZ8chs0iyT3bvxPKjRxYfDjC5" +
            "gmroe8NzPoF0wvu0YoNxY4fx8SL1sku5Ak5sV0hpQ2YXVc+2Ba0uMagHIUlrZ+9F2kMVSk48hDdn2//a8Pa/evnCu398de3RKMdY" +
            "ksW62aMts9UzTlcyIDvuLrGkago7Zg/vxPj9R8a1wYgliAXQHJJnQE0yjoMYgF5B9iun13H7gUPKY6RpHVMndBwJmpSQ515v+W/N" +
            "Ojk7MPQLWiiIsjAryxReWRpZVkrmQNaKZkRDndOFZsDTxEFlU9VjOqdXPvUrh4YAeE6oCQEMDQ6RjELU6sSaHa3YPojuuTmQ1jHA" +
            "cPFPAsCfX1leGd7Pv3Xl4qU/trr2xTRvCEmLP3UQF8B+YXQUBBXxLg14daI9ytNenJeKHKi9mT1yq2/sT2kBIPsxbGPl7zu8j6lE" +
            "0kSDWlIBsHc3xM/vlfHDGZEzLcEMZUQvRPKIuxnR8967DAQcxJ9Wul99PRWimMJ1EAHuRva/GIQv5lUXcpGZMyrLwlN43NP3JBO0" +
            "vGprVnXhIvlWmfkQgRDIsiSKAPYDOQAkZoC2VGbbqos50HYquZI6ERFxsDuAFsbuvTJ89vmg+NF6HL1UIQGEyPgI8fav7g5+fsGV" +
            "ZzNBOxNpZSqZE7R9Uhi1PdDxIjNeZNarzOfAXLXtnUAi0d82e1iQJ8oUJ0HK68CN1UH5w2u5+5kZpxc9pH3gYyctQJK3WNg66/Wt" +
            "S7l7/W6IN4tjvGUNRke1KHQzwHwbVTWL6Rv/o+LI37P2UkWyLMmdqqzWsb8/QSvBogD7MeWTmAgCOC/S9qJVTPNYl93e2uAUJ5UE" +
            "YqZO38rwzYvOXU2LfVFNtbxVEtenUmVqT8sMOAeqg6iHaCbIMpHci7YUrErATWM8owzI4lGMNydtwgn0FIn1nkDtoDn1hD0EA7hr" +
            "1r05CJ/eyf33l9r6WgeYPc18QBHLyPZK7n/8Wu5/9WG0h0W08uC4poDMqGtd8dnlM+qWc5EOOXoMQhApty0+vBuKW9sWu1Moj3z0" +
            "vkDbofV2aZsBHGSJrDsZIvSK7Jzzl2dVP9y0uGP7C2jJIN6lSgRTU4ochwjEbePG/RA+vuzcT2eCeYhEPBlWsuccEhIlUKzHuHqr" +
            "LH+0HeP2KGvQKoRCMkHuBR0Zk1QygIEYBGJgI1QPAiAO4iplxlhwYLbo3RvfcHotkCQlxqRE7pVkrzDuBHK7pHUD0Q1AvyQGwViW" +
            "ZFGts8qSLAsyFERZ7hMHwcDSkjMiBKDoW+wWhmJq5Zu+QmgIgBeIYUMeQ+xovXVwnhv1bp/2qEeApVnxKMabH5byi3MiS7nIYkfk" +
            "XFvkTEtk3olkKqSm/ECUVGotq2qW1kRGXTZmuItTIwi+MTPzb9fPf9Dt/uNHHIsFotsHHxeYUvm/CpPEXR4Fcl8iNdb3kFQAD6M9" +
            "vh3Kjy5m7t1ctc4FMCKUTixri5wFAKGddgEowPRrR5ZAXI+2/aN++aOW6ux7uc8WVM6PEfN4GFgt1sQJvBPx2b7stC5HFklYtcIX" +
            "FTgATmsN7zSMf1ICJDyM8dbHg/L7d0K817eT4wSHEQHbjLb14aB830OSykjqhT+cpm2nEC8Cr8nrn2UCn6nmmYjLBKoi3I5xYzPE" +
            "tcjpJ9YjwL5Zf62Mdx4G+2zB8VpH5IwKWkhlj4Zro+8/1qQS9sYWAiId0cWrrexbnw7C97fNduwZ9PmrBgEkF8lmVZfaqotV3P7L" +
            "SqzQgEFBbhdkEXl83WsiKfQi0Qdhk+a3U8J7Qf4vLZ89+4+t3rszdqerdibae92G0ByhZ9RdWVK9xOqeOCDDrmX/tb9hL5a70tgf" +
            "VG0f+zu/N5//hz/aLv7hY/uVEgeyS9tYC+EmUh6J8SA1D4W6T5Mb1QBMUhz3NAkAACiJ8Cjy0a0yfnAt9z+ee31LT/e70gHujNNr" +
            "r+XZtz4bhI93o3UHB8hgD7gl0bPXfPb1eXXnh0rOHlTqPNGXZKOJ9Rm31mL58UOLjwbPiOzd2yfAPtnbNHs4ILttkVkZzR6hF/EL" +
            "6pZnRecd5GEAI9I8nLzW4Fge69OAAHtk74Hx9qbxtle4tHqAASKa5lsvaW51EGHP7PE9sw8fkw+KEb3/QFLoZZCWo9Re+TEqcRER" +
            "Kf/XKDeOCFApAPxQwsEROyriAO9EWpWKj9UJSZ7+VGUhgLXiiUKIsl4nVsocA2MkylATB+R2MO4WsN1g6JWU3rbZw5v94gd3y3Cv" +
            "b2hy/oyJhgB4ifGyXMxEkrathXh/g/xbGZBJylfQ6oh0OirtjkinLTLTVp1rA/MtlXMdlXNtwUIG7SgISTagaTIqvCZywFWjCwVP" +
            "lRkbmRwYNv7r7aNIgAgUfWIrjOhNPQHVuolDf6cG9/6bAEkFEHt3y/DFFR9+NIvsXEvHyQVABdVEWI0Paqc8rprrOtVxHYYSKB+E" +
            "+OhnFxbWAfx1APis6P2DQjqMqno4HId6hqqFnD9secGpVKhOxn8Uscch3vloUPzG50X4YjuyN2oN6GEEIMZovSEJ8N5unljly54R" +
            "IFoFRdReB4EgklYYnyq7NC0EImxGu/9xv/xbAnbmnbuaQ+a8YCYT8SpwlbvSqdQiqRTOAFAIxqS9EYCwBdWrZ7y78CDGtdgkAzw1" +
            "0kWPrC2y4EVmqpjQo5RewAucviwlB+z2yfXRFABJjRfBIkWETcgAQOT3L3X+GwD4syuXvv3HVtd+fWTSPo2Op1ZHSTUIeSADJDuk" +
            "vakaRu/N5/9h/XgcCaCEDGC9tRg/vRPDnX98de3Bv72y/Nvr90fIAVCTE1pPsqe+wAgap+/lNsB2GHdvFuHjt1r+hwtOrrQgs6eY" +
            "j0gRa5Gd1zL9iZXc/fpjs0fDpU4VkJaqW3Juflb0HEkOwK6kyxKSysF6rYjfql1JbYMGllsxPlwti893zLafpfcfSIuBAa1Yj2G9" +
            "sHxAZZW+Y6QYesmBzqLqQks1LywGIOU/8EmROtY1/tlu/3//5mz7X623/5k7976LES+vyuFS3A/h5geqf+Wc6tUM6HhBy0E6mchs" +
            "Lpj3IjMZMQMB70X7eLUsP96JcYdjnGdNlRe86gRVRlLynjICpZ2c9FIEoipSV3mYYHdpWMXQviQtkbQi9nPsVSrZS0My/IfaZ2TJ" +
            "4RJqAoGgMYUvcT3EW70QNx8EWxfYibkbbqwsv319de2TCQ7pS4mGAHjFcX117YsbK8uvD28/i/0YgAFQFNECsOftVgcgJQuBcyLe" +
            "QXIHZF7Qbom0ZwSdjmqnDXRaTmdakPmO4Exb9XxbcCaHzrhUDpEKsSoQ2SuQ6fRDC0QIjUbrm3VT2af9795YWf5D9fPrq2t/aZzz" +
            "M03vPwRCOd0EXBDhodnjOyF8dMn79zLRK2P1UaiHPj8FOJ3MzQfaBP5vK8s/Pfzam3nnP/m46P8Dnkzs82nyMD9nCKkREtej3f1o" +
            "UP7aR4Pyo/Vo2+UpStrtMS/H3ScH3+Fe9t5ayjztAgBPwADuRNv5Ya/4tVtFuJWnsASfq+RZNb7kKSlR5gWZB3IvkmcqLSfS8kAK" +
            "ZxCZcUDeM25mgjxlg+aoCYwaHIE6DAwAArk1AHIRcQdVXth3GR/mnXou4WAEQgFs7aaKACeGgLBS9oTkjasXoGP3TwD96xv9v+fv" +
            "WWr/9X/y9v3vj9/vZ3JKnunY96Pt4h8+UQFAShAJD2Nc/bwoP3wcbaMEwihG/zASOSlqBtBNw/6vYrKnfC0SQGEoHgS7v1rG71/J" +
            "3Ldzp6+dco1gCrhz3r3xeua/8UURPu1G9Ir9eYGRjNu0Rx/H4m/Nms56SO6BTibSzkRnc2A2g8xkKi0H8UkBJiBpA8SNBxZvPbL4" +
            "oE97pt5/oFLdkLZD6/bBHQJRZDS5uYggV/VnnL/YCuXnO0CPSEljPODdUC3tUfHpTu9/9zjGj391UPynY9VfRlLaPTbb6BfFr+ci" +
            "P6zVdQp4Fckc4DMRnwG5E6Br3HwQw90CKX/BiBDsExzjKhyS5w0MsUpLduKOAHhAVfZCDSa5JI77Xj1PDH/moMpvmDhIxJUkRRNS" +
            "OVDmInU4xIm4sbL8dv3YkAAJDQHwJcCzMvoPorpThxfSMQIQskzlYbjnRUTlSayIAa0kQYkgELRyoN1W6cyIttuCTkdlpi0y3xJZ" +
            "bIucr0ML/H5oASmp1NIRoQWH4YmBpHoiBGORytvseQaHjf96e1QSoKoAMCxTPiUoPOXCJGUkjr3bZfjisg8fzkh2tq2YmYY8fVJU" +
            "Xi7iGRuTAPA4xJtnnC57lZawnjNebgipkRLWzdZ+VJS/+sN++cHDYOujxv1PGyeSBlNGSGVUN7fNdmolgqbsGqK1V6IyAqrwBdkL" +
            "Z0glprymjMXOgNgz2+xF60470ddXEZYyXu/ejvH7rix/cVZkuSVyviNysa262BLJXaoT7kFqcqSLepFMgVwPyM25Hw42jKkQBARY" +
            "krs9ciuOeO8YaBE8daiIQvT/dH+jHJLXj+pJ3EvWe1Cv/bLjBONfoyKuW7z7aSjeX43lnR5tMMkNOaQAmApS0kU+k7ko5TWx7c8H" +
            "5Y/eyNxHc6KXWoLOaZLCEmItcPb13P/klcL/5rpxvYwWKiIDAzLcCeXjRxZ3HeAr7613gFORLANcBsly1SyHuCy9lnkRV4LFoxDW" +
            "RslIPy0QsB65u2Xx3kW6t5w4lSfvl0PPlQDiIa050bNtoK2ApMS4ok7EVzUIxlHTVAYyrCoBOPbxl0DcNtsFsHuA6NHaoNaUyF+S" +
            "2iiVFx5nHypQL5JXpSVHvm7r+8aAEJ9W2R71HXXYz/7/nBYBPPB4GPbW9BSYAaEUlBxhTXl9de2Txvh/Eg0B0ODUqPXdOHDjRgCB" +
            "KFM1Z6AiCCr6DuoEWpEDziWmNFORPAPaB0ILOm3VuRaw0FY51xE519YnQwt+Y2f3H/mJudn/oN73D7rdP3lIaIEAxO9cmP/e7wTe" +
            "BfDuH1td+09Pc+z1inZotTcNj0Id/3+qdgqgfGxx/U4oP7ro3Tu5uGtTVSqMDgEgFESOMXGdBh8Mil9+K8++dd6719sqc0pocmuP" +
            "l1n+OUFAakkMHoV46+Oy/I0fDsofPAzx8Ysy/l8UDDAMyXJl/2qRSuA/tL3/XPZf3fPgkrDG+J8OIsBts+5HZfnhrRDuepF2BnRa" +
            "aWxuz4i0Z4BOS3WhrTrfIs+0Rc51VC91VM+0kqLDae3BIikikEQcZG4/qeD+Au/wRfxJJIEgGQSDwmzXyHDE554AAVa5IvSQ8IaR" +
            "UO1Eqoo+k2DYEzYVlfuLAoUQgwRB2DC790lZ/uYnZfnxptlOOfk9KYJTeSSf6iafkeyCAPrG4l5p924H+2A549dy1aujeisPhYAO" +
            "8Oe9e/u1zH3tZhE+7wL9Oot0BNAni0GMYf8r+/dLRaKKE6nJ1ZQcsjKAS7OiAMvnddEZwB7ZX4/xYfRCATOpwiSG1pNPjQEkRQE/" +
            "IzK/pH7uoZk3WqkCzUSy+njGvQeTCogTl8o+Yq7ZG0cS8zn5BScVwTHpAi4CpRGRI1S+Eoh6lVwFbnqOralCQIERMRjCqOW8G+P/" +
            "STQEQINnitqLeNCbGIGYspE8QQ6MHVrQAjrtKrTg9sbWT7ZV6tCCreHQAiaywX9ndvYXh/v3760s/0+vn5IEqPs9vHqdvJnKWJ7C" +
            "AqeuS3y7jDcv+/ijOdHzbT1dRuJTYY8ame7ur6+u/fKNoXjSf+z22t9ecjrfjbb9ejt/fNm7t+dEznqVvFp9vTwkAJPaY2DcuRfs" +
            "048GxW9+VoaPH0XbLNEkteGBpwe3j/tCg+kiAHHHbHcX6KISPmny+osXcUl+m4hcB7ScSDtHGqdnRNodkXZbZL6tutAGFlsiZzuq" +
            "FzsiF9oisz5VlfGVikAAsA4HqxRfwP74CDnEm1UZWBqAogD6NqL3iskjV56CICWEFAGdiFMRHXcQn9TwePlAAYUFOFiP8e6nIbz/" +
            "UTn40aMYN8IpQpkkqb/d1HR2RCqn/Iw8nBGI27TNLwblD1/P3KdzIue9YEZOMf8ahC3h/Ou5/6lPivD+ptnmrrE37Do9ShEZq0/U" +
            "pKrwyTM5ihd1miDAggzrFh8/jOEe1XknoiJS9VFMxCiptLxIVYkqJayV1qy68+e8v7hq5d0yIihEvUgu+7HnR+LN2fYv1M8/2+3/" +
            "kYo0sOp6mBbBdPB4TwVNXvlsglBKIcCUQX8kBYAIIF4kV4ivXGcv3dBEVHYEOJKqocHTaAiABi8MR5EDmHpogc7lgjMdkbPfOaIv" +
            "11fX/tJpcgAMH9Pp1yd7CfNPPagVQLlutn6nDB9d8v6dHO615Eh4IQPm1OMta1xfXfvl+rkAeBxsuzB+vkFubebZo6vevXXGucsd" +
            "JwuOzHXEeMNnAtIgIiQZiLBj8fFqaT/8dFD+YDWEu1uROyFN1A0avFQ4zMslJAZ7RC72VF5IpebEiahPMmT1iSDIPZBryt3QaYt0" +
            "ZioVQVtktiOy0FZdaAFn2iIXOqoX2qnyTF6140lqTea5oTADAVRJRLNQmpXGkTxDJGGRLC0N4BN54OsP+xRffYpqgi+lx20EEITA" +
            "gLJH23kQ4xefl8WHn4fwxbrFKRCaUikATk9g14ay7Tmbpw8C6EcO7pTx7t0yfnjJu/fmVds4xe8rAnogu5i5917L3HurZbzVtzgY" +
            "J0HsEFnwQqcYAiho5Z1Q3i6JvzqnOlfFymeZiM9EMy/Ic6DlITNeZCZPa7kZD+kYyIyYSfebqALeQ1pDKQAOPc/Dxn+1/R9/stP7" +
            "ByIYI/my8nApB4Agr8pgjrs+1Lh3vY/wYYHPVTpe0JYUXqdDqoyD5/bQ2P0x+zcuCDBGWhGMgc8mkudLj4YAaPDSYnqhBZKpIM+A" +
            "1u9dxE8dtb9Jjf4KVZjXdDBCptZR20m5AEJ580rwP5oTOd9WLLzIXADPGkTyVm4be70y3Ns27jx0en8lz9685PW1RdWLHZUFJ8gl" +
            "pR5+Th2jUQQmEoOx7JvtPgp2+/Oi/OGtED9/FG2jZxw8rxjMBg2mgZOI3EBigFQDGwcIgnrM9iLqqiSPlYIgcynMoJ1UXi6pCIB2" +
            "W3W+pbrYJs+kcDC92FE9mwPtTMSR7HVTAsD+qEYOAcZUIus0K0kKgEqmO1YOgP1uHLrAfnkh+7W8IhAGtO6mxftrZp/fKorP12J8" +
            "sE3rxlMSmuk6oSRihZgCCUCmvtfz7DOZDwNgm8b1L4rwwbXc/diMyhkHdE6jAgCAjsjiG23/k5+U4YMts+1o7L+KE3oEbJvW64Xi" +
            "Cy+iw2EJTuCq6gV1BQPvRFwuyHJo5kWka7bRi3HHQJOUJC+vmh7rHiIQjShCyjj/0qEaJ50QGZni38dswgwsLHnLT9qXQCBGSgmW" +
            "feOuEypNKk+c6H7Onaq84YHwrYN/PHxcOw1xQCNCSfRLMsQRwhoaPI2GAGgwMW6sLL9bP7++uvbR89z3UYvOE0IL5B9dXbv55570" +
            "9E9F/q9IhdOE4GmXbqn70wtOLIByw7hxuwwfX/Tu7Rx+5gWoAMi65vJz2msEzAzFI4thN1r/frRHl7x+sZJlb15y7q15J2eT9JiZ" +
            "AJlSQNmbsIDTnx+pjH4yJeApi8hel7azHuzB3TJ8eifEO49ifLxj7AbuyQ8bNPjS4DiCoH5SksMEwd54vRdmEKN4EecAl6SpyPyB" +
            "MIOOSHtGpJUDfpN8+DjG+3Xd6xP7SDCQIanCnx7Af8t89vP181/ZLv+hw9qoOixOkI8TN0vsZ0R8kTf/e/P5/6V+/qPt4n992Gco" +
            "VcxSlWjNgBjIMAC3N2N88Mjs7loo79wze7AV4/YADFMhNAUiIqICny6JU4RqYE/ubvEZJQGsYQB70fqrRbi9VmY/uuD41qzTFk5D" +
            "8IggE7Yuef/Na969fbeIqwNwEF/RuSN5pmkFeTAsQfb+GxoXqkSwkEpFV6bknUkBIDIjMn6ZPANiAAZlKpX3vJLejYVElKJdL2zH" +
            "+S7BpHAa4XsE4sCsu1qEDyNQdFQWM0G7qrQzk4nOZiqzmchcLjKTCdpOkFdkjdYKhSTdpaWc1kC6feFUkFVZ/Wv78ynigE8Oh4cR" +
            "BzQgBKJbEOFFq1leVTQEQIOJMGz819vPmwQ4CscsOBExHaP/mYL78rxpjGr7FQHKW1e8/3he9FJbMf/cPN8JU8lrMC4qNYB1jf2B" +
            "xWLLbOduaQ/OOv3oUqYXLjl/7YzXlRmVs7kwExMRESioMuSmEUBAq9ae9UvpcW+Bkn4xoYgRjJESjSwKY79n3NihbaxHPnhQhjv3" +
            "gz3aNNvsmvVLjp8RuEGDLxN4xHhdY5Qwg0rxpS7JXWPPrDeqNJpgjGBp3CtfuNePYeO/3j6CBKAQ6iEtHW9tteclGz6+Mb5/VJsj" +
            "Y9j4r7d/uF38k9g3hqzqpBGMJVn0ye0ubXPbbGOTfHCvLB+s0zZ3zXp9sjit1/8gFFCF5AJ4GfP8DvVjb0jfKwHwjGelAMR14+Mv" +
            "BuUHK5n7dltlyQGtMavT8onnhMwKzrzZ8j/xWRF+uG220yeeefm+Z4UhS4+HvPwUZGjEIJILWgGfAfOa8oW4oTaGpnHgs93+zx3I" +
            "AfAPGbBdEoNwePnSF46qLJ/zQDbuOqo6UzEC9T157PcNQD+yuFWUd+6V8XGqKJEq7SjgZa+0IXymmrUEWS7ivUiWCbJUqlfyTCXL" +
            "BC0PtGviwIvM5SpzmUgnE7QdJK/IgPp2MKnToVCqAV+0Uhr4WnlAwIy00mwQyZdStfEqoCEAGkwNN1aWV66vrq2+6H48bzyjoM2p" +
            "GoQFENbJjdshfHwx82/ncB0F3HNzx2NvInohQ7UlxjjGyH4fcbAV4+b9qHe/0PjpvMrCgtOlBaeLc6ILHZX5tmC2pdpxQKuSHnpB" +
            "nYGXkmgCaOU/qt1INJCRLHpmmzuG9a7Zxo5xcz3EBw+jrW8bu13a7iCyrGLyXkpvQ4MGB3FjZfkP1M+vr6794nGfnTaOUxHUYQZ4" +
            "MszgyILXN1aW5+rn11fXdlh9tgRCFBQYf+zdIwNVxHugrZi42oirDFwZ6sdIoQQHPmAHXnvCkB/6Su1tewo92kYEykiUgSwKcJAM" +
            "f+v1ga2tGNfXY1zfpHV7QK8fbVCCwY4595NCkDzFPWNvO9qDgtKrpMqKIRJWkh3xhL4+MbfpeCn7J7NHbpaQ4lnPSQZwN1rvZhG/" +
            "eCfET88599aMO7F++UGbZtiQpYhIBnSWM/+dK5n/79aC3RlEK78qntCDBymVRsQAKch+mopFUNWNV0kKAamM2c93+38UQ55nSwqg" +
            "QSDjS8rEa2VYd6qx5aBX/DgwEmVJFMbR1hsRsF5k0Ufcq0K0lyBV9nJxQWXv3KIq06uaDPZaDVCHbzhNuVqyTOBzVZ8L8lzUe0FN" +
            "HPhMJfepEljLCzqZSsdDZr3KXC6YzUVnvKAtEB2Ybe4YNwPk1OVbv6poCIAGU8XLSgLcWFn+Zv38+uraB1NuXk6RPfopVKuyqRrL" +
            "B1QAnyyIXGor5vH8VAB7da5fJOrFaSSKQbCwJdb1Io9ykawjkndUWjOp/OTMrNPZdpK4dXKR2UxkJsmPWbPhjIayBHqB6A/A/sDY" +
            "Gxj7XbPdHdr2VmSvTwwGtP7AGAITA99I/Ru8Shg2/uvt500CHIfjVF81hg3/g6/9E7fvFyVZBrJvgA0l8TvuPq3L0gnTcyrR8pDZ" +
            "qtzhqIOrUMAAxr6x31X2JFVB2LNF9hVh+5QtKbb/dhrbgKq4vTBWn03jLiWmR0YTmkEMRCRoBsRv7oVO7+OTsvz1AuwVRK9v1u3S" +
            "Bl1y0KMVJRDKpG4qytRGHeL1TBCJuBHi/V/pFf/vT4rwS5kgr+Tgrq5EIYBzKX7ciewZInVcuZPkZXRVzLLbjtxYj3EtjBgmchoE" +
            "IDw2e/RZEb571uvb5+HMCXI8TVoIABOyFsNXzFYyaatPUNL51gzwVzL35selvr9ttltw8ioLrzIMsJ7Z+qch/DcbtI9yQcdxz8vc" +
            "yURmc8G8F5nJiLZTaVXlOh0E7JNbXXAzvKRldxWAF/g8hTiMFQJTef8HJdmPI+QAGPre4WvQ6pUIAByO2XhCUypDT44hDqRS9kBl" +
            "nzhwAiSvf6oC412VGDJPqoIsE/UAw2a0B90QN22Csq0NGgLgSNxYWf5W/fz66tr3X2RfXkZcX1376EAYQO+FdeYEDBv/9fZ0SQAR" +
            "geixqWfHQ61OnOq6JABhg7Z5O5QfXcjcGxfg31bCTyGp8isHIrHckUBJxj5Y7gA9lSprucA5iHcQpwJfy+BExCkoDnsFec1S6aBQ" +
            "kLEwhJDkxDGQIRisis1sjP4GDV5SGGmBLCNZIg3hrhrP+Xe2yz/yM/PZf1x/9pe2ij8EsJvWsgQpSkAhtIIchEoQNCoBQIClWXgQ" +
            "wv3vYfA320FmsW9Q1+7rSq1OM+4vzllxAimHADm0aKdVBIDVpED1noF7Y1GVUIx/Y62nf3r5/B7h8M/dfVAQ+FUDYiRiJGMEQ0qS" +
            "wNrQf26krgHcMXY/GpQfeZHPdCgmXPZPte69LnukvOx/JiWdRPU8AuV2jJsln73xYIBtR9v6oF/86o7Z+oLqok81612V9M5VBpGo" +
            "JGPIpVh2VcA5gYIpBwaklmPTAZAds6208Ejl876Kk4wBtm22/aOy/F4W5EeVEenrBIIiknnA11UGvEiWC1wGyZzAGRDWze50zbb4" +
            "khmT6cIVzUVyL5ipwl9qFQBwwrqCAAPZL8l+4PRDHIYVRTz05SdfeZI44MFx8knioKIOqnsYrorQ1Oo2j2QIHJ3UaPAkGgLgEAwb" +
            "//V2QwI8jYoEWHnR/XgZUC82ptXes5DyJRWA9W6X4dYVHz9dFL3ccVg4ddbC0UBW8Wcv22BdaSvTopiAkFGAAHCAJ5OS7aGOWauN" +
            "BAB1Xem6SbyMx9qgwVcRh3n/h/FnVy61/8W1x+UubWvGbFcEGYloRAhg+VfWw38/AN1A9gL43QD2I1AEogy0MpBlBENhKHcYN3dj" +
            "XI9jGBIBsMdmOztl+YkTuIPet6Hn3Jc57Bl7w59D/XL97gEroR6bnvrun1hdG+7SU4v5Fz2eVSEAAwGLYz721GR2mFeyAg3gv7ey" +
            "/A/UL1xfXfsLp+3nQdxYWf7Z66trf7EEQsr9Um57iKvK1Wlt3BwgLVCrS/Zek6fIDAEggQibZo+CfbUNoQDEHbNdAF3gqTm7rjiC" +
            "JE2XlEywCuUTACVZFilR3ksHBSSHtHLIvANa8nRZviOT5hFgAAYFObCXaEky1Fke8vJhW3WoV/2GoFljnQoNATAl3FhZ3isxf311" +
            "7f0X2Zfnieura6vDJMDLKP9/DpD9rM8jhWseidoYfRYEAJBUAJu1CsC7N3J1HYVkz1oFUB/XM93JlHCgr4f2OR75ToMGXz5cX137" +
            "xReZA+AgpJZ6Y+9+jTxl3pStGNY/KfFLd0J434QMlZqnIEMJq8N3AoFQldMyS2XDzKpM5lU1gVhJbUceIQigAGKg2WHfOtazdkyb" +
            "rxJurCy/dn117eZxnxlhHhnrsG8MGf/19jRJgBsryz9bP15fXfuLBRFC5MGE/ceRFoe+fxAco8b7lxm2d4k8hT0yToDabKxzhgB4" +
            "edcoVX4DALAB0e2a7SbeghTCUjEEmFRr0IrUyKqcB477nvJgnG5izucNHrvZYFw0BMAUMGz819tfNRLgRffhOFxfXfvgGecAqDEt" +
            "VzpTtuUjJ7OJUakA+rfLcPtKFj5bdHJlRmSBzyEZwMs6wTZo0OBkvGijfwiSAZ157654SDuA/e0Q7xTJ8zfx+LJL690K5U1B1KpG" +
            "PEky4smQrIOeczz5+qnGuK+qEXdjZfm1+vEkEuA59ed/eH117b8a8ztPVUK6vrr2F2vjv37tkN/4K/mbvygcIVl/aWEAC7PyTgif" +
            "/wrw8zMic16QOewnzXNEKxN0PND5H51ZWP2bGzs/nQtmPaQDAXfMNvpE/6s6vjQ4HM8tA9irhnFyABwkAKrvfGUIgK8yFJAF52Z/" +
            "rNX69o+3W7//rHNvqtBjsoFWALiecetXur1f+LVB8Xc2Ytye9qCtgMyrzn0jz7/5E53W77nk3dsKZHuFWKYMAdzAuPuDovwv/nav" +
            "9zfvleFhOaa3bsjjlwj8/ZCCl1Gx16BBg2cEB2RL3r/xY+3Wzy06XdmMtvrd/uAXNkL4PB6TxOu4MIDrq2s7AIZlXMABw77Bs8WL" +
            "MP4PKgAqPKyfjEoCDOdDelblkG+sLP/u66trf/NZtN3g5YYglQHMRXInkpLkVVVH9nJIAP5fvnzht9Xf+dP3Hn6YQ7wKNJA7D0O8" +
            "u0XujFoatcGXH40C4Ag0Mf8NxoECIiAhHI7FmghVQNfUvf81DGDPrH87lLevRPfZktPlGZFFjkAIXsuzP1c/v1WU/+g4+z2FomHP" +
            "45dBZgCgBLvT8Po1aNDglYNkQOeMd2+cde4dlegzoIMpODQO8e43eE54EZ7/66trf+HGITkAxlUA1EmRn6XxXz82JMBXDwRQAjGQ" +
            "/aGwhacy7f+J1bX//M+vLP/h/+Xq2l8WAA7Q5NihlUSIjfHfYAgNATAFXF9de/+rmgOgQQWZahLAU5MIJyEAYcu4cbsIH110/vWW" +
            "dzNK5sepAIaN/3p7RBIghTQQcZIkxQ7w895f+fF26+fOePcGAKyH+PlvHuL1u7Gy/HdfX137G+PuYxg3Vpb/0PXVtb90mja+TLix" +
            "svwH6+fXV9f+8ovsS4MGQFIEKZC5FOuayfE11QHse/mHlQD1aw2+3DhOQXZYzP+48v/qO1Mz/m+sLH99qN0fXl9d+5uN8d/gQCLO" +
            "Q9dSw+EmAdj7RsNqNjiIhgCYEhqj/yuLvcy8dTbfaYDPmASoVQB3QrxzNcTPF51bnlE5g2cQFrTvVeOpFABnvHvjgvffqF886PW7" +
            "sbL8d9ePk5IAN1aW/1D92JAATxr/9XZDAjR4ldEY/V85vFIKsmHjv96uSYAX1acGryZeqgu7wUuHE1nzBg0anAgRiO5X7zkdCNJA" +
            "4zPOUROAuGm2vlqWH23EeDeSxX6RqemCVcmlSRsf8vjlDsgP8/rVRv9pFAC10d8Y/w0aNGjw6mNfQdb+ud8xN/Mnf8fczJ/88Xb7" +
            "5+a9v+IaJ1iDY3BjZflrL7oPDRo8KzQEQIMG04DslQIc928YRDKS6woAzxQGsG82uBvinQfRPu8TO5Sj6wEelPuPkQOgPq6JJQCj" +
            "4rTy/6qNv3T6njRo8OrgxsryT73oPpyEGyvL79xYWX7nz1cZ4xs0GBFPKMgueP+NM969Ma28EQ2+nKiN/4YEaPBlRUMANGhwSggg" +
            "CngFMqTaq16Sh7p+7kb5Q4pT3EtEzeewNglA3DLbWC2KjzZjXDOyrGvkHvhTAHqrKP/x+m/o9ROJjrpWNxpV2gtBHR4xLg7K/Rv5" +
            "/5cPtfH/MpMAN1aW3xne/jPL5xsZf4ORMYqC7GXB9dW1Hx633eD54Prq2ofDjw0afNnQyJ8aNDglCKA0i12zfqbYVYgHIMIns95X" +
            "5jwJiMheuWiCMpylRQdkNwDF81IB9MwGd0O4uxLiF4tOr8yqdipCYhiHsRGsXh9+HH5v77tpscWj5QUNnhlOmxuhMfq/3Li+uvZr" +
            "N1aWf+r66tqvvei+NGjQoDH6XxY0xn+DLzMaAqBBg1OAgPVi7N0syw+7tO226JxWXvE6KYACDiKokgSqpkz7qpJerTIUV0Yy3IDs" +
            "PwjhbmlW4jmQACUQN42bn5fhh3NOr5x1EC9o1WqEb7Rb/98f9Ae/ZyjJoVT/JcM/hQ2IEFaxAHtkgFSER5/cHZCFNQqA547rq2t/" +
            "YxrVERp8efGsjP8bK8uLQ/vYfBb7aNDgJPyZ5fN9AP8yAPxqv/h/vODunIgbK8v/vfr59dW1X3qRfWnQoMGXEw0B0KDBKUAABVDe" +
            "DeHRQ7NNhdSS+L3arIcYzjL0fHhbAIgBsWe2OyDD8yjaSoBds95nRfHRDm2nIzLnBE4h8k+cW3obAL7Rbv21f+fxxhdVJ2vCoi4y" +
            "WxMe0CosQET2KiOoiJbk4G4In/Ys9qypRfvc0Rj/DZ43ho3/entSEuD66trHw2EAf2rt4dzvmJs5ar9/YOh7vzjJ/l523FhZ/gfr" +
            "59dX1/6TF9mXlx1/fmX5reHtn27n/7O/uhP++RfVn5MwbPzX2w0J0KBBg2mjIQAaNDglDOCAKIto4YSPjhzUXyXMe27e8ioXwG6v" +
            "KD8XgSZDX/An79z/7v/5ysU//Cfv3P9LkP0yhzWhIfs8xhNExwHCAwagoPX69nxIjQYNGoyOGyvLf2/9/Prq2l+ZQnuLR71+GhIA" +
            "AByQX/T+m0e0/wcObn/ZSIBh47/ebkiABg0aPG80oWOvNhoCoEGDKaAK9j/JYH+p5e8RMCOL/V6mJ39sde3nMWTMj4EnPl5VN3jp" +
            "cWNl+dr11bVbL7ofDRo8Dwwb//X2NEiABg0aNHgRuLGyfPHga9dX1+6/iL58WTGcPLYhAV5NvJRZUBs0aPBiwKP/SIA23p8N/70q" +
            "xv/wY4MGDRo0eHXxJ1bXPh3eftlzAByU+zfy//FwmPF/3OsNJkNt9DfG/6uLhgBo0KBBgwq1579RADRoMDmOkvk/60SAB+X+Xzb5" +
            "P/B0zH8j/z8Zf2rtYfuv7nT/+Zfd+K9xfXXtl+q/F92XVwknGfkNCTBdNMb/q40mBKBBgwYNhtAY/w2+Sri+uvZXpp0DoGpn80VU" +
            "AfgyGv0H0Rj9DRo8iVGN+xsryxebcIAGDRoCoEGDBg0aNPhK41nF/Del/xo0aNCgQYOXD00IQIMGDRo0aNCgQYMGB3BjZfm1U37/" +
            "90+rLw0aNGgwLTQEQINXEjdWln9n/fei+9KgQYMGDRo0+HKhNv4nJQFq478hARo0aPCyoSEAGrxyOGj0NyRAgwZfftxYWV46+Pei" +
            "+9SgQYMvL66vrt0cfpzg+391+LFBgwYNXhY0OQAavHDIMZuH1J0/tBS97pNZh71/VAU6Vv/xuA81aNDgaZxwb071njrK2L+xsrx0" +
            "fXVtY0q7aXAIbqwsX76+unb3RfcDAARQBTIFMqnG/OHXDAgE7EX3c1zcWFn+A/Xzr0ISw1cJkxr/Q99vjP/ngOura/dHSQQ4SQLA" +
            "GyvLv2fo+39t3O83aPAyoiEAGjxXCCAOUFGoACoARCCA1NaDaPqYSPX59BGI7DXxNM54d676kgCQIcODYKphj6o2PQEjaazq00fQ" +
            "qg/F6oNm1XeqdtiQAw2+6tD9exFOJN2/ZHWnVvdtdZcaCQIWSVp173H/ERjjnjrJ09+QAM8ON1aWL9ePLwEJIBnQWfLu9TPevZ4B" +
            "HQFcBnTOePd6Ce5uhPhFAXTxCvG5w8Z/vd2QAA0ajI+TSIDTGv/1dkMCNPgyoCEAGjxX5ILWkncXZpwuOUHmBKqAE4h4SaSAijgV" +
            "iCbPjmr1ugNERPx/uL0h//D80uO6zV/Y3br2Mwut11B9HoCQMAiIZMwbgWBEjECIYBGNZSRDSZQFGUsyBmIQjYMS6BXG/sBYBLAM" +
            "RIzGWJEHJIAbK8sL9f6vr65tPf8z2aDBs0VFwKkm497lqlkmkmdA1lGdyUU6SmYiYgrQASoiCkANQEnGgVlRAEUgBwEYRLIIQIhk" +
            "jNy7p8B9guAJjCrzb0iAZ4Prq2t3XxLjHw7w895f+Xa79bMXvf/mgndXMiBf8P7Kt9vys/dD+OA3+4Of3wjh8wiUL7q/DRq8CNxY" +
            "WX73+uraRy+6Hy8KR5EATem/Bg2eREMANHhucAI3793Zb81m/4OrreynWyqLTpAL6UREHeCQBAFa+RJFkvEBA6CSjAQB8D66EAgJ" +
            "8FuzGSV59yNIEBJBRAMikmERmJQAZgKrbHghoCCEgDOAJbk7MD7sRd7fNT7ajXGza9zcidzYDbbZM3b/jctPk8s1GdAQAQ2+LHCA" +
            "ZiK+JdKZEZmfUZ1dVF1a8P58G1iaVT3bFrmQAXNGFgR6FKECXoFcRFpGMpDdAbk5IB93gce9GLe65HbPrNcld/vkTgH0g1lRAtES" +
            "KTCsvnlWxyeJWBQlCCMqHmJfoVD995UPD3oZjP8K4oH2gnNXF5y76oG2AFq/1ic3PdDGESqxBg2+7Lixsvxu/fhVJwFedB8avDy4" +
            "sbL8P66fX19d+89eZF9eJjQEQIPnBwIK+Dmni2e9Xmo7OVt57B2wJ/evnh7eQk0AMIUM7HsNCULqxbvUC/k6FpRPPkr9Xx1DKiQF" +
            "0BiJNwkGIxiQhYFxZzvyi40QP98o420Af3tq56NBg1Pixsryleura3em1Z4C6kX8vOr8WdUL51VXznn/xrzqcltkvq16xgMzXsSL" +
            "iBMzpUhEIttURByqeyup/xEMCEbGCMSYZSGQg4HZVpd8uGt2e5O8uxPjo11yZ5fsDswGA7IoyTCt4xqGAGiLZOe8v9ARWQqwWBKD" +
            "SBQRLCMRklIIMYIxkohErMMaqmYaouD5gwHob8V4uyUyv+D0mhdpBXKwFe3WVoy3A9DHK/YzXF9d+8UmB0CDaeD66tpHX3Xjf9q4" +
            "vrr215ocAK8uho3/ershARIaAqDB84YBCACiHDDQOZrnhges+crmR/Ww14RIRSyMgiqO2anAV40pSZlVPbvosLyc6099Bwt/9Lg2" +
            "bqwsLzQqgAbPCzdWlq/Uj9MgARzgZkRmz3t/ccX7r1/1/scWVd/IRVpOJFfAKeBBqibSjJC9dBsZsE/BVVAAuQMyiAgTQQAAjKoh" +
            "AtdKs7f7wGbfbLMHrO+Yre/EuL5ptr5ltg7gMaaMTODOeXfmp9qt3/5Gnv02gmWPfDQwbhbkTp/sDcz6faLfIwc9s6Jv7Be0oiSK" +
            "CBQRDJEIBsSQCA4LJA3cyx8C7BMDGNp+pazTlwgRCNsh3Hm/z//0jPNvvJn73z2jer5r9vCzIvzN9Rg+3w7xTkzzyyuFxuhvMC00" +
            "xv/00Rj9Db6MaAiABs8bJFGS+958POWhf6Go+xClslYyQcsTrVF6p4DYy3EcDb7kuL66dmcaxr+k5Gp+0bmlK869/Vae/5aLzn17" +
            "RuS8AxxEjKTIXrZOORivX1fgOOq6ryU3BqZb3gHeAbNetd0RuUBVEoCRVmZZ2Sc3N2P8DMCN0xzbUZ1pieRnnZ677N1rXsRFoKjz" +
            "FRLqAKoBDEQoyP7AuNWjrffNNgfE1gDc7Zv1CmO/Bwz6ZokoIPsDsojEIAJlTRRUagIzwgJpBrIJOxgbLIHe4xA/2Y5253EMn3hI" +
            "O4D9nWj3SrJnyfhvTl2DBg0aNGhwDBoCoMFzQ7XatSpB06uwUKsX4hEiI/W25aRdRA7iK1iKqsGrh9Ma/wpIDrTOen/hrSz71mve" +
            "/13nnXs3F5kTUiGS0m/I1MKqh+8iqRQFQFLsKEQkI62jOjevuvDL273/w2+f7/wfT2r0j42YADDF/Yh6EZeJZFWug9wnogNIlUm0" +
            "KnYgqCuHEGcCeJlkigRQKilKCCLI0lgWZG9AbvbIxwOzjT6xU4C7/Wj9PjgYGAc9ctA1Gwxog5IoY60oIENErShowg6OQjV/FEaG" +
            "IsRuCgdLY/SrWP6vQYMGDRo8O1xfXfvPmhwAh6MhABo8bzCtbV+9detH2v+L71r7Z496/xe623//tZb/zftFuLUduROJ+Dz716DB" +
            "OBBAW0B+0ftr77RaP/6a9z+9oPpaRs6ARGX8Py+QKY+AiAglERNzTrXz/u7gz35ntvWPHfXFf+bOfWuJ5GUyok/uswBe4JzAV5VC" +
            "hsciGxqbBEmlRBFoDmlXJIEA0LrkKCACBSMQSJwN4EqKBgAoIgQdAUTCykQE7PZpGz3jxoB7YQfdgVl/MBR20DMOCnJQgkUkyjo/" +
            "wSRhB8DTA25d5WH4Nxj63EtNLrAq53rYezdWll87be32Bg0aNGjw4jBcaavGpCG2jdF/OBoCoMHzBEmYgSGtV79cyZrfa/vft6hy" +
            "9VORX75Zhg83S9soifJVJDsafLkhAHKgddH7q19vtX7bSpb9+LzIlQxoG8BpuvzHxBOhBa4q6/nD3cF/8PXZ1j9y8MP/r/XtP/iN" +
            "PP/8UYx37odwd4fsnkQCKEQyEechGSB2yP15UkhSZc8/kbSUmnKTegdxVVIRQVXitP4cAZrDkpEXAxEAGhO/IAY6AxiJUND6A8NO" +
            "j1wfMG70DZsDsDsw9ga0fp8Y9IyDntmgTxsU5CAkNUEddlBWagIzwiJp8cmwA3gR7ai2M4E3wgyIljzsFkkjyUjaUKKWg8QC8JLl" +
            "NLixsvxa/diQAA0aNGjw6uEw479+vcmzNT00BECD5woCNEgAhHUq/5cJ71r7j9fPP9L+v3vw/Y+0/xerz/3sE6+RMueFmbjZjraW" +
            "2gNd+EzK7z4u44PCMDhNXoAbK8t/8Prq2l+e9PsNGhxEBmTnnLvwXqv1d73u/c/MilxUMoOI6Auz/Y8ECfAHu4N/v37BgBiBwZtZ" +
            "1r/s/Y89jPFzFflrN8vy8z45OIp0k6r8Xw7JvSA/kINk7H4deBzazd7rkU++TgWgIpkTZNUAeEjYgVpSE2CZdJEEqVQMhR0EQ0hh" +
            "B7bRIzf6ZusDYmdQhR0MwH7fWPT3wg5YFOQgEgWAMOPUr2T+8qy6hUCGgiwK42BAlgUZBmQ5MCtLsgypKkKoyjTG6vwngiDFRdRE" +
            "wTAh8NxDFa6vrt1sjP8GDRo0eDVxlPE//H5DAkwHDQHQ4HmDTF4v8pTW/7vW3jMIPtL+/+K0HRs2/uvtw0iAan9/8YkXqmzoLcX8" +
            "pdx9O1eZbasu/Kg3+NsPi3h7MCEJcGNl+Q/Wjw0J0GAacIDOq86/nmXffD3LfscscElJfYFe/7GhgAPZ8SIzbdULCpy9qfrrKnJT" +
            "Utz8cd/VXNDKRFrPQYXEI54P7/mosAPJgRakrlZ6aNjBAunOJK8/o6SwAyWohEhMYQKDlLSQmz2zxwPaZkns5qrxoneXFToXaDFA" +
            "hSBIMIKxJAYFrTcgdwbkbmHslkC/MCsG5KAgywIMfbNyYBZKogxAaWC0lPjQWCU/jASfF1HQGP8NGjRo8OrhJON/+HMNCXB6NARA" +
            "g+cKAmZEOK0sftj4r7enQQKcBik6WOjBzplM33GStVXgP8Tgl+4nEqA/7kFfX137y43x//Jg2LX7KqLKgN+66P3V17PsZ+ZElh3g" +
            "Rktx+XJhj7AgSaAsyMLIwyT9T8BBtKXa8SIdeXk0SKcNO/CsqzTshx1Um2AEloy4EMgSoAlouWhsq/otYnMnyFYJRMH+GSEwG+GC" +
            "geeMsMpkV4iIJaLAIhgLoiho3QFte0B2C8MeUVAk1UE5YCIKClpZEiERBYhW5W1IqoJEFESSJC0mksBeuQuzQYMGDRo0eMnREAAN" +
            "nivqjM1A0rxOuXk9sH3SovrZQISOzBe9Xnsb2e8CYOTgv71XxDtFkt+Ohcb4hyjg8IKTRjhAvYhLqfGTpVlZRXvX2UGvZvWET734" +
            "gqCAzqrOXfb+nXPOvZsBGV7x7OkxleF71DXbCWQ87hxXJQ+zGdX5XGReXr058MgxbSicoT4He3yVAlRB5kS8QESBmImUXsSp2WaV" +
            "UG+YYAAAOkAdJE+6AxHBkAKh+qQBZnALiSiggdVnRNRAMcKMDAUwGNB2B+Rusa8oGCRFgRUFURZk6JmVA1qxS+7sRNspyPJF3zcN" +
            "GjRo0KDBlwmv2uKnwSsOVmW1nkXbkoyZajdPGF511YHaO0gkoxIka6eXfKT9f/ekHAAj90WESssWvK68hex3BeMgWPFLD8v4oExl" +
            "EKcCB6hCHACksIqnM3njwPNXIct3DQVcLjI759xyBrRReT7xnEkBAaQFaV/22cW26kwgWaa46dJS0rVIILD2ZAIxJbzEXs335NUk" +
            "iP2M7TiaNNh7mNZvJABykfyccxfOO/dWC+iAtDp8ZYq7AY6Pi58qDAhd8lE/1YE/tn0F0BLJOqLzOaRTXUMv+20wLo4jCerfwQAE" +
            "IyTyiRCE487F8HW7d9/JPlHQQqIIEl3wNFEQK6IgHqIokCpZYSjAome2uVqGD384GHzwKISt8iUnqW6sLP/d9fPrq2t/48X15OXH" +
            "jZXlP3x9de0/f9H9eJ44MEkdGWv1MibW/LLiCabzhfWiQYMXh4YAaPC8QT654JwIP9L+//w9a//f6+3fYO+PIGKTKYTVgLp+NyMh" +
            "AUAQYQTEFBAHaWWKtohkmpJweSH1R9L/85PKgt+19o36+Ufavy4idLRsyevrb7Wz392Ltl2Qv7IZbDMA4TTHDyQFRUekc875SwKR" +
            "EhZToi5EApFgtKpcliWDlARpKQyDABn3XwOeJk5qvBDyQADXElm8nPmfeLeV/95575cd4CMQMqA959xyHuNnfTLUqpJnBQe4Je/P" +
            "fidv/+6LPntdAJTkoKy8mSWtF8FeCRQBKEqzMpBlCYQqiZoVZmEAK8tU0i3a/m8VDEwy6EQakFWCNaYs7rAhcgdPLxA5Sn4JAbSj" +
            "OnvJ+zeXnLumqpqanRhmpKiIkKlwgKXfoahIPlEg10TMacXcGNLf1HgNI1mQG4EsTmpXAPEiriXouJQEUE47Fr2CqEnQYAACOMm9" +
            "cyxRgP1r9CBR4FKVBKCqlKDpA0+EHlhfrb1jXPMiL/0aZdj4r7cbEuBw3FhZ/sP145eRBKgu4VopkzJ7iqgD6vyqohDdl9HsE6MG" +
            "1CU9LdIs8on5mGyIgZExHP+EJ8+zaEoEC8F+0pu6lOoQy1if64NOlQYNvjR46SfXBi8/xlnwsEoEVc1qKvse3bEggPseen/kZj/8" +
            "V3fL+KPC+G8SiDF5WmPyvNZeJqEK4BWuBclaTuZnVM/POVluOVloi8x2RM9kKvNO0FLSAbXidTQMG//19kfav45KCXDW65tvd/Lf" +
            "1TVuFCy/vxu5e5rKAAIgg/jz3l/68bz9+2ZE2wHoB1gvEL1ADgIwiECR6oezDMYQwBiAEMkYgFiQMYChJC2m3Ax7BimrsmA1YcNk" +
            "pCZvdkUeIJEHR8ndTxO/Kzkwc8n7b3+j3fr7L2f+x3NgDoA4wM97v/xui79nYLZ9tyx/fQDs4BnO0QKgLcgX1J1Zcm7JAc6qcxUr" +
            "HkXSeVFCBaDuyU8qAiaalSXYK4B+abZbgt1A9APYT6QBi5IWAhBKIpRgKGihICsSgSHtLxE8BsYIWCDLvlkRTiBBFNAZkYVzqu+0" +
            "Rc4IObF6whJnRIjEoqpJXwKDgdmjAblOICrQyUWWMpFFL9Jy6X4nkMoMKpAp4KsxQDEBMSBVBv0BsB2B4jhjvs6i5wUuA1palRgc" +
            "evsgvtRrPgqMQGGQeHzaxNPt5oT3DoYrQNI97pDyBn6pf4OvGq6vrv3nL8r4//1zM/9+/fyv7oSp5AsaMjSlIhfVayoxmou0cpF2" +
            "S6SdieSZSp6JZFk1Fir2LFCLZBmJsiQHfXLQNysHZIwpX8YgVLk0qqobeyTxV5C8PBQ1maKAOIE6EedTqVfngNwJMgd4Fck84HMR" +
            "70VUqnm0JEKZ1kIWKRbB0oiiSMlVQyRiSOfdGiLm2eH66trWKIkAmwSA00FDADQ4FWrvxxgkACsvIStjYBIjRAVwgeC9Mnz0cS/8" +
            "SjdytzJSj5wYK5mqqiDzIu1MZWZOMbPk9dyFzL+1mOm1BadXZkTOe5UZJR1EKJP1cf+AIeYVrQuZfu31dnZ3O9jD0sKt/gT5AIYh" +
            "AmmLtBadOzOvbs6AkslINBIGUPYW1xShJIPP0vRFA2JI2boHJTkIZC+AvchkkEagiGRZspoEwVgCMVSkQcFk/JZV1m/uZ/2OkSj6" +
            "Fvtl5WUcFwpoW3VpOct+7Jxzb1fx2ns5Hjwwc9bpW8tZ9mPrMX5WmnXtGakAUlY1kUzUZyJ16TirclhkTiQb8jdUxuwee7Tn4aGq" +
            "GbCQiCpWidEBqSIaKBAQysobFIEQaWUgioLsluRugHVLshcggxIcDMjBegyPPi+Lm9tmR5JKAkiump1x7tyC6hVHdqwyxMc9HxW5" +
            "Fkqg2zN7tBnj7XWzm7tmj/qWEsGVQBDAeZFWJtLJRdptoNV2br4FLM6InJ1VvdBWPdMCZrxIGyJOSAFpI5JvQkANkIHZbhwhtEYE" +
            "qqpqAEtyIKRXEVUgOyAJJfbVCk80gSdJy1dqLTjv9F+snxfkPxWIQDLixR/H8P4VAoSkJDk2p0OD0+OAJ3rvZTnwIexf++kGqEKc" +
            "xjVCDzP+5cnnKXPlFA2tP7N8/szw9u+fm/n3/5ud7kRtDXvvvYjLVfNc0GqJdGZVO3NOZ2fVLc47PTunerGj7nxLsJCLzDqRGS9o" +
            "KQBCIoUhkoNIdgPZLw29EiyisYxAOSB3uuTjnRAfb5ntdqP1euRW36zbJ4tAlqFKfPpVIgOGfwMFNFf1LZHWjGBm1un8rOr8jMrc" +
            "jMjsjOh8R2U+A+YylZlcZMaLzChJEwxKQy+CRUxrlxCIfs+41aNt7Rh3u8adXbONrWjbXaI7MBuUZKjmwa/MOX9eOIkEaIz/6aEh" +
            "ABqcCtdX1/7GOMY/qlB1gnuLiQmQFgYCC0TRj+x1o3UPDMZHxL9W3wS2RCCPBe5uIa2bGn+0mOm5y7l/+1LmvnEuc+/MqFz0YE4M" +
            "mXMTQCTFPbRUlq7m/qc3WvHmdrTNMth6PIXRKhCpGG4RJIIDkKw+2KH/RATCak1XH0p1guoQASMQaqOUYCI+CDGIiFBISHLR0pJx" +
            "ijIQgwDrlWQvkoMIDEqwt2X2aLUsP38cw1YxwSLeAOubbayV5XfPeX07V51vicyi8hQPyN1HMX6yVpbf7ZttPKu8EjUEIi0Rn4u0" +
            "q7jxo/ZHpN/0sMB6VqSBdyI+8TJ7C15F9TsNf57QvRAOI4NV4S2VhSolObgt+tG9GDd2zPo4IrREAZkRaZ9VvTgjctaL5Jhg8WKk" +
            "UaTskg/uxfiD1bJ8/1GMd3fIjQHZj/t14lPv040jTsQ5wDmRPAPylkh7UXVpUfX8kvdXFkVWZlUvtUTmnUiuQOZGyPFQWeJxQHaN" +
            "DMcdU+Vutl2z3dshfKqC+RnVc22RhbbqfAbJnaSKCAKBVIrQJOEVp4LcpTmzJgDqRfc0QxqeGead/kcA3q02P8pF/q2S+EdtP0fK" +
            "SwOjoKwqBLxUHTsE9Rw4vH3c5w/Ggw9vPO/fwQHaUuS5aNuJONkvNam1uqZiMxWAq8Y+FYAFubse7GFBDA62eyDBrxx4UtMJlQEn" +
            "0JSJR12SZisAlrRQGkN8Sa7NapDW2ujvCGYWnJ874/Tcmcxdmle3PKO61BbMtUTncsVMJjrrRNoOyJLoiU4BBQEKCCir0LwAwGqV" +
            "HYlIMlbkfD+2WJZE7JNbmyHeehzC6ka0x5vRHm3HuNEDB2W0Mn7JjVKtvPyZiM9V8rZIZ1Zk9ox3S2dVL5z37tqS09fnnF7uiCxl" +
            "Km1HZEntRaYJVpwKPAin1dqsHscNLAKlH8nCQESI65ObW8E+f2x262GIt+6HeGc9xs0dcrNvNiirqlYv2xj6KuMoEqAx/qeLhgBo" +
            "cGqME+/IJCE37Nmjk4+ZFQOsdbsnDcBD77P+34hQgGUvxt1Ns8ePC1u7m+knr7Wzb1/N/E+fzeStzMlsmjuOtkU+0v71gzkAnuhr" +
            "sqB1zsml19r+t6zHeKtHdruR3QnPgKgkD4Tsx1cfcdhPxuMe+Bz3yQPk6XdJNmn1nzCJDQT7xmmd+t5SyICLBkYwvR7J8pGFL7bM" +
            "1jfNdtOaZuwfmgXQvRfC97QPDWRvzrnLWknvd2K8+9Gg+C/vhfC9AuhO0P5YUIF4SOaAHOlc8YR9jtSfIS7mSNKg+n2cE3FDS+hE" +
            "5tCqIGoeu0+XCICZBecu5iIzAijHJJ8sraBsh7x/K4Rf+XAw+DsPze70zbqxMiK5fzzVs/oV7ikiaqnmI5G7bZHWbAhzC6pLC85d" +
            "WlK9uqh6eV71yozqxQyYAYkqUeFTx8fkyf//s/evMZZlWXoY9n1r73POvTfe+YzMjKqsZ3dVV/f0TM+TMxxRoihTBkFIAkmbECzB" +
            "zAEpCrBBGCAJUJYNwrJBg5QtwLAhWuSkbcAWKJi0TMAENZYtU0NyyOFM90y/u55ZlRmZGRmPzHjexzl7r+Uf+9zIyKzIiPuIiMys" +
            "ul931n3Evefu897rW9/6Vrdr1okDEE2VWVyvwvZ3VH/vR73yk4zIG2TepGu0hHlBFg2yKJy0CrDZIGZzkdkmudAg5wpyygszB5KJ" +
            "JFMYLNUi0Dkyr4mLJ7fDc0Yd/B/E2wA+VEP63ws01qSAsRDUSntJyJWD90Dpl7Y9NkN8yhUx8WIHs5hAqkPuRVTjkMLDQAA0BMVS" +
            "7l+5kvvXC8dWkknDCZAJ6cWQOSJLHSRQCJAL6YNa734Vf/TdvfBbWzFuREtjJoAMcIVzRR2siSRSwRGU+rUj4YX0fTl2LY13WS3d" +
            "VljYCHHlXlWtd9R6z/MAkHof5SLZFNma827uvHOXzmf+2pxzi7Mil5rCcw2RGQFykuIIh9RetV/myPpimCxd9qcS1j8AHNJlOl08" +
            "mLySQE41+vfw9Ea85N3b0fKqrbq5EeLH61W4ta56b72qVnfVdtoxdo4rB3vZkHybIIUwnxaZOudk4YJzly9k/pV5wdUZcZenHc+1" +
            "wPOFyIwjWwL4PqFuMLV0e7UDd9DasnR/YmdmbOaCGQP7CRCn4NXLTt+qwO6O6oPNED97GPWzu1X14f2g9zajru+q7pVmZXzBzUpf" +
            "JkyC/dPHhACY4ExRy5tPRNZJwBz5dOu/YceDOsOKGE1LxHJPdXcr6qPNPD54s5n98mLuv1EI5wchAY78LdIyIj+fubev5NlX10q9" +
            "34uxN8rNuq8zd4ATctAZ8iAfOzA1eRwY2CGZ2JQprTPaoO/ndSLgPehp1ucERtrddWZ3624VvrOtes+DTaYg2QKssxN1pTLbGzaQ" +
            "HRZ1lkpyMquzZKcVkQyz2FTqkmoX99RQPev7KZ1HKchmk5wXMjvsc8eBZhKB7kYIH31clt9+EMJnHaA7oPriCXIgAohmsWvW21Hd" +
            "XSfX8xjvNMgfnxM5v+j9W4vOfXNO5HqDnPZkBjPak+UBZkkmu9Ux24sDSNkNQNes6oW4yVoFlGbq0TmCDn2lQjqmHVLgk5F5kyxa" +
            "IkVDJG8AeSFsFCLNApwuBDNNynxT5PyscLYlMuMAP4yPyBE4tbIDO5x0OnY8Bwbz9NefqqQYbVjRUPVMe8e1dTxr3Fxa/PqN5ZUf" +
            "POvvHnBNx2ZLZL4OmJ0k8k5SbXIyQRRCMkKEdHWAbG3V3bvd+Nl2tJ2zIAEIuBnnFt5uZr/0esP/UiGcqferMkVASusryGgAXF2u" +
            "ZDtRH9yrtKOwyg4YSGSAu+j9wrU8e6NJNjzhvIj3SfmTOSL3YOGFLU9pZcBUnj7X8GAmhAdpHY0bH3TLf/wo6rd7GqpxA6v/6cr6" +
            "o4NlAP9wt/1nAPxvj9k+dSka8ylxUxe8u3Q5869ezPxr55y/Pu14OQObjnSJ4IDAzB5zO09g6HOX9dzmsXyCcID3lAbM2HL+3Lxz" +
            "S6/k2S9sRb2zFrIP7pXVR7d65U8exbh1ksHoSZzUI/4uXTKvbcyJzF/y7urVzL226P0bF7y8MS2ymBMtgt5JOtcSmWJ9Wry/DR4H" +
            "/gdW5XNJozShkQOSFXMwEbLhDY3Cu+lzIteuqv7Ua7l7sB709t0q/OB2FT54EOK9LdWdYAhfZBXGBF8cTAiACc4Ydf+nWnc1VnW9" +
            "gbR9I6+x4zIDLALWVetWVXxQqrV7prsB6F3L/c81HM+lG/xog2ZS1kuDnLuUu69dzN0Hu6o7MVpnFPkYQcnqFoBngKHGF602qxvz" +
            "NqjJqHD3YYi3iCfJiaQ+OBvGXQDxqU78rLb3IKDCLAA9w5GBEh3gGmQjB6aAEZ3vSZZm7Q3VWxuqD7pAb5zSi3qSZBHQyix2Yyx3" +
            "gd1t8tFajCvLIh9e9v76ovdfOWf2ZoNc8CIZzFyt/LEAlG3VjbbqXl0Leyz6pB9S9h4BAE0rPK6O6dfO9I83SiIHmAI5it8P7OAF" +
            "zDyReaCYdW72K3n21rt5/stz3l31j1uTjoL+OA6WHTwe++HB98BEgRr+ZwZbHYahMzMoWUXTaAYj+1b+9AJ4efL86E+wD/uJZ8YU" +
            "Cmhl2uuZ9cIL5Ld1c2nx6/3Hw0gAAZg7ya7mcvUrzeyXp0UWfeo2UaR/zOrSFk/S1eUmQqRWlg+D3oKVf7/XC+93jlGG3Vxa7Jdy" +
            "4MbyyoejrI8TuBnH2XOZvDbt5LwjivpP+0HTgY+nYy85pZelWfthFR/0zLr9a7AALJzLr+X++s+3mn9yxrlZgykBZX3JttSFByCl" +
            "VgRkTIoD6av5knmNdZoiLQHcCRwAFMD9w932jUvev1u/96OjviCA5KSfcTJzyfvFK5l/81qevXPO+7cagjkPlwlNkjrpwLY6GcLv" +
            "SLCe+SRVAhu5odkSP3fBu6+c9+7WntnuXmmdbtTuUdtOnlAnHF6mIfUK9dUrABFNq3DKpQZ98qUQFvPiFq5lbum1PPvGq97/wjkv" +
            "1wtiyguzVC5ifRXTQZykqkm1HpTAxBFN56XRNJmbd3Z9KXM/fb3KfvRhr/ztWyH8aC3GB3sxKdJO6PcnmOBUMCEAXgDcXFr80/3n" +
            "N5ZX/s7zHMsZoT9RHydwNwAmhKvrE08MtdN9tR106zPY+wqYAP5a4X+hQUyPON4EUh2Rn/Py5uXcv7nai3e7iN1R6hwJ0JHZvljt" +
            "BWCd+7UDSmgcwSDqMFhfNvkcwVRu4U8x+z80+jO2ytA7ygCxDtBcQTY8WWA0WbUAiB3Vze0QVrqqnZP0XagJHVMA0azbi7G3o7r9" +
            "UPXegxA+uuz9axede2vB++tT5GJmNiWkwEx7Zo9Ks944x9p+ocITLx8jGhDqUR4kBp6cLMPNqbUuOWkGWGe05PrB37S4p7ajMEnB" +
            "Y1phpAytgqCQzqXMaSaPPRMOBt4KwHai/jsHywB6qn8qp+wbgg46JiPDpsaV1RCWo1r0ZCMnpwrhVEFO5WDDkV4IEcBg6HeLQHqP" +
            "7jiiIJF+2OsaunXHixfilLuxvPKDoxQABpiaqppwVuTy5cy/lQladYbfp1L3ugTgwDFUH/sK45WruX/jQal3u4jdZ13zDgb//dfD" +
            "kgACsCCLBS/nphxnyNQ954j4NZFRJKKi+uVs+v/yy+emAeDqjeWVj5/4IMlCmDWFLYBqKftq9uR15yD9b3iSzFWm+2T2RDZ2BAjg" +
            "cnJq2rnFDGjg8XyDB86XJ1bSEa4lMnXR+0uvZv7tV4v8Zy94/0aDnHHCnLavm1Gcfrx/FNI5kyZArkHOLjh3fUpk3qXEwDNvVxmQ" +
            "zYibK8iWIzwflys4pi55joDLQOcJ55gMlBXsPdJ4dzVU612MZ2L8LAggGelnncxe8e7aW3n2jVcz/63zTl6fcu6ioxXcv1D3u9Gc" +
            "xkgOhfV9exyQiTBv0M1OUc6f8/LGYhV++ye9tuZm7gAAhU9JREFU8p9/VoaPtlS3+/4AZza6lxg3lxZ/4cbyyr943uP4MmFCADxn" +
            "HAz++6+/qCRAPRsdqGf5IKiLKZN/0CkgAHEv2O4dhA89mBfC2Su5+2lnloMcnd01Y0HMXvB8Yy7j97cVm6ooh9woZGp349MmHS/Y" +
            "OEHQDLS+yz2+EHc/1uZPnqk28IUw/DGDSzIIrfqdNZ712do4qSHpmj/SblEgVmZ7bbO+4/6pbIO+EkfNelWM1Z7q3rrq6gJ561qe" +
            "f+WKc988L/J6kzxvgBukBWAfN5cW/2T/+Y3llb875Lj2x/fUW/vvG6BeJHdkLhxvWrqj+uj3Or3fWI/xniOlALLG47KDqYKYLYRz" +
            "Lcp8ITJfS6kzhzQjFmgEaAQppN+K+j8QwDtAPdkzgENejxlU40ZV3f9hr/zxdgy7AMUBPiOznPQNkTyZZSIryDwXl2dAkSf37amC" +
            "nCooUzlQyD5RQIM9nsgbGHqm7dKsfNHaAB4l/zcAlSJuR9t6FPXOhcxebQhnaCa1UGKf5DiwUkQdIDccpy7l8tU5xx9uR2z2xuwS" +
            "cxSYZNVTF3P3aoMyDWCghiAG2Dts/kcH37u5tPjmjeWVjxOBZ1qa9SqzPQVmDkT4RylADiw+PRJwHmwMYgT6LBBwBTl3JfM//XaR" +
            "/3dmvF90gI9AyIDGtHOLeYy3umbBUttSZmQ25938K5l/882i+NmrmXuvJe5CRuT7Y+QLc689CANgBF2WgvdnRv8OcLPOL3wzy3/h" +
            "ivNvF+S0BxqSzFdzBxaOKIRoeGPDsz5XAXTUVn5YlX//d8x+s4rh4UlmuVmPbUrYvJj5y2/m2XuvZ/6nL3v39rSTRQ+0hOYBxNEb" +
            "2J4gCDL5vzAXNi+If3NKuDDn5MoMe//owyr+YD2EtdJQTkoCjsbNpcVf6D9OSICzw4QAmOCsYbXjfD8zMFYRQJ39P7XbQQBiO9ju" +
            "XYQPph1/a8oVF+edXIclF7BRlmmkebKYy9xrFzJ3dbXU+yW0GjaolNRmLSP3MywvBPp1pPElMfAaBKy3NQ5oPkfAwazXgUV/7jND" +
            "DIyszCo9upE7SXov0vBkoy+1HRJmpBnJgLNp0G4AIqBds14ZY7UHtLfMHq2K3Lme599ccu7nc5HZ0mx3kBaQB4P//uthSYCjIAAy" +
            "wjeF0xk5jTHKRSIQdlQf3SrLD+6E8HEAowOcA8QRmYDep/7WeUHmDUqj6SRvkkVBFA1KIxc2G8BMITLToCw0hfMFMd2k+JaTmANZ" +
            "7T8y0AGd1D2GjtneVgjbD2PcqbO2rFtY1CUSyTND6vHWwYPzQJYRPqdkDZEsJ32RiIM8F8kzoJELWg7MNmNca6v24gt0XRsECuie" +
            "6s79Mnx0NXdfaZqb82TzqY99TloPAB5WzDm5dimXaxuB96po1WkFDo6QKcHMnOPVjGjSTAbh0Y877dXMKrWqMusoENwI5wCRlC25" +
            "pOz0sN/vLyYHWpe9//q7jeKPX8n8N3NgGilz62e8X3y7sH+tp7pzv6p+LwDtXFhc8P7SVxrFN17P/S+ed/56ITJNGEG+DOZuJoD5" +
            "VFJx1M6UJjlz3fmfeTPLf6Ug55hO377av68AEAE90qVNCOguYjYtMpcB/iQnXQSYE37OydxrmX/z7aL4+euZ/9a841JGaQrN4bH5" +
            "7plgRrJf6z/f0erXD/0Qa8UVYWImU07OvUr+XBOcmfZh/oddfGelistds0G9cr6UuLG88i8mwf/ZY0IATHDmMBu7tdN+JqWWlJ4q" +
            "H1wBYTvq1p1e/OG5LF5vNXm5QbT2u+INiboe0rUcLy5k7pWmhJ/sRuxhSDZdAHGpxnicjPQgQWn/c4Mu0GJqBfciJMpPBAKKB3Ik" +
            "VcNAN/LU3QmMQC+172PqQw9m8niSdbD+8uma6WdtvP53xGAMsHDUmOrMCl2qP57maNd9oxkdkLvHLfqqEZYz/A8jEQEK9B7FuNFW" +
            "3d0y29hw7s7FLLv+UPWzyqyH53ywMcmqsyZkOgebtcR4lDFZNKvaao92VXd3ox509X7ap0BS8TTFCx+bGD72J8gd4TOwUQjzKbIx" +
            "71zz1Ty79Ir3XwPZVAwc3NAgUhqqAPT7YCtQDy5Jf/a3xePN8riuOEUSFCFZmy4K94kC+Pp67gJQ7sa4WyVjx5cGBlhPrbdW6YNH" +
            "Ue/NernmyGIQ0o2ktIjZq7l/524vfryrcU/t8/eEG8srH47jASCpdjw/52WhJbIgZD7oYaqG8Ky7raW/W318tC3Za4xCgtEBWQ42" +
            "PemE4LBOkMm8T+YXs+ynzjv3Zk7OHNwHHmidc/LGYpb91I7qp5WZLOb+2leLxs+9lvtvzXh3xQN53Tj3ZbiJ1eUAMOF+0P7Mz9KM" +
            "HnQFOd2gzB7YNv11fXov930eXN0p4sRkl5KC//yidxe/mmc/826R/0tXvf9G08lcnds4oV8aHAeD//7rZ5IAfTB5yhTC6cuZf6cQ" +
            "mWqS899j77fuVuGTtk58AY7CJPg/e0wIgOeMG8srf+fL5AFQRzU2aBB1HISjSwSHQWmoHoW4erdXfe9y7r5WZO7tJGAY8e5kZpmh" +
            "mHVyZdbL3GbUDdXhHK+5H5QOdy82M41AsMc3I5FU3y4H+jynn+h/ZV9i+ATZcBh5AKTAoNIT8gB43qijbefBvJbJDrROBKWEVauh" +
            "+rhtuiNG74WtjJzKyWYGFI6S1ZOq+lja7z+vdXYBAu5nUfnYLEsIODNzwZIh0zGDMpjRJQWAw5Dnn5opSORAsSBy4YHI7Z5qeZZZ" +
            "jQOKgG4VwkpbdftBjB92VHdrT4LneqwJgSzJ35t1/fJIZosGMJrFrupWz9CLT8r0n15eTEeNoRef7U9AQByJjPBzzjWMfL1FXprx" +
            "2SUMdv0kABqMlWr5LHXPcWUSNVEQjyMKUF9nXsaLRzTE3Wibq2X84IJ3r+XktINlg3SEyBybFzN5+1wmlzeiroZnmAGOavxXg01K" +
            "60LmlxIBAD9IPGcGVGbd/2Jv85v//en57x4Yy74HgMI0mIYyWs+cKYTPukccPcDUOSHPSZekCcMdCQpoV3Vzpaq+d97Lm7nITEFO" +
            "IV07tWe2txH14/UQfuDJeDXzb3y12fjFVzL/zSknF1ILuRdBZz4cCJhPJOBRVQBmRIzcb7P51CKevfh6jpCdVNIlkaYormT+6ntF" +
            "/gfea+R/9KJzb3oiJ8yML1nWPF30LSea57xcf5dZ0SRnvsfeP/q0rN7fUdv7orVonODlxYQAeAHwRQ/6D6Bv9HUS0nCzJMEXjFlr" +
            "O9CPAdZR666W+ulKGb835/hqRrRGlgaSIOimxC7OObmQkcslbOAyAKabsXdko56nDDzRqoDeoxiWO2q7BnOeLDJK04GNLDlWZwL4" +
            "2qUZJKzmOrQuezBLjlasDYP6wSkNEIUxmlkc0JX9JQAlGSEVQ6wPCUhXY/WTqvfD+yHcjmZKphaJOelzMsspPgN9RjgP+EwkSy2z" +
            "mHtYIyMbHtInDVqeyB0ld6mW23VMO12zUo9ot2gpo6wh1bo6AnJAaTAQJLWkYlNk4WqWfW1ddaVULbuDtwE8MdR162FXdbej2o4H" +
            "MtFH4cbyyt8dxwPgKBDJMdunnuYNPnbuH2VZpIGlYS+mLOqxOBh4P2MdYzBDMMScJgFmgYwKqAxREqIwrdJ1aqxJ7HFEwcsMBayj" +
            "2rnfi3eWinh/xvGqF+bHfxMQMzclnL+cu1fvl/GTbrRuOOHzyxHSEkzPe14piBkxuMEoIEPX0N6o9P5fuP9gZTeRE0/uNwMqQwiw" +
            "vgP9KOcAhXCezD3pmWqthz1ArATaD0L4gXQhwawz7dwVAZwCcTfq/U/K6v+7B7t1JfdXvtpo/NJS5n+qJVyoM+hngWdtm9FKC+tr" +
            "uqvJ/CM/a9B4ROvYZ6DeL/CC8dovA2nlCyC/kvmrP90o/tB7Rfavn/P+VQfzxpc4eVC3gfSGxpyTa28XWTMnmwLg47J6f3dCAkzw" +
            "gmBCAExw1jBLhYQDJC2PXg4N5rBf73bqJEAwxO2oj1bL8OErDbc1J3LQVXhYGGG+6XhhLnOLeTc094D2MMsiIammmwP7IBiAnmr7" +
            "06r68f0Y7tUSW+cI50HnSZfXPdA96f7CxfnF/nf/zxs7bU/mDshS/TEbHmx6opVRCg/mQsuCWadj+oWSuzlAMrCQxy3Qj9vepoBV" +
            "QGdb4+ZGDOulWQXUNa79PljJoE2kn11J7ukioCPg/tdXLvzqf7iy/pse3DdaO0AaZJVptRqq+6VqddSBY4CWQKcCdjWVAQyfmTZj" +
            "JjJ72fuvv222G81sNcY7XbOOnXJbqMMQH/tMDIyTDPo/B4IZ4T370uGRISCkhLUVFjDEdj3O56BekHgwE6MgufQPMpm3RCQx9Axl" +
            "TNfwl3OCfgaoDGEr2tZ6ZZ+d93gzF7T4pPv/4SAtF7SuZO5rnzr54WbUrTi8QewzIQALYXY+k4Upx4tOUNQ+Zsd9lVFRbgW9vRV1" +
            "vTQrccj+VwAhkY2ljeeXQiG8T5Uih/3UsTAg9sy27lbhO9uq9zzYrLe/KdAzcvdq5q6822j8yrU8e68hXJDRShaGQp8orx9x4BGG" +
            "fc17nzwfdMX3SwCcMCOPXg9N187K0g8PtJPSJIuurwAYd8KVAdlF7y59vVH84rtF/q8ueFkSmDOe+Lzh4PzwWYqHJ7bzjla/PpAH" +
            "wNG/SmfIpxwvvZ77X4xolAFW3uqFj3bN2s9bsTbBBBMCYIIzR7921PY7IA2POg2NWs58om0Aj/hN65r2HlVxZbvSW9OUc05SDf4o" +
            "yxNCMmB6SnjBE8Wxk8MDIEAPZBnYGqam24BYAd1d081HMW707HHgmG7q/bYK5P/h2qV/+eB3/4fnZ1p/8f7av0j16ynzz7rWOCed" +
            "h7gsTTx0R/XRXgztYQO0FxF9d+iMbA1jOqlAqGDd0qwMZvFJQsTqylID7InJ1P7Tv720+G8BwP9y8cIv/Lnllb9fkwYgUi961nYS" +
            "XdXeUVlCAxDMQlt1uxPj6pT359wIJk4kIarSIi++5v2vZGTrk7L8nVXV23sxbvfMKt33fvjyoVYAOIfULQKjbQfWAYGr1Lqa2kid" +
            "KBzhilpNgiGunQZoZdrrmQZ9OdX5ZwYDdM/i3oOq+vRqLvemxV1wRGOQsEmIbM7Lqxcyufqg4t1hlGEDgAWleT7z16adu1iXfh0P" +
            "M1awcj3oJzvRNoPiWeVqpkCMj1vEjUqQsza5deN000gtJW33YYi3+vdXAdhyrrmU+evvNBq/dC3PvtEUzg1qhDjsEBRQM8T0aAoD" +
            "TIww0mpjO4NJfc1Q0kBj6nBEeJqlOzKQdI/p+WEDNSrMGXIen6FPBMAQuyZNt8yR8OOWXmZAdt65c+828p/6apH9yoKXqy4Rnyc1" +
            "X+jvyf79WgDAkndJqNUPSpgIxAvN0yC1qlSBEYP+z40CEIObcrz4Rp79S13Ybid29m5X4fZptVGcYIJBMSEAJjhTWOoNZ2bjXeiZ" +
            "mHKk+sXxegUPg6gI2xEPN4J9eCm39xwGk3YeCjMTwBeCmYaktmGDmgAQQEaKJ4vhJLzQyqxXGaqAFJT2fzJFpwcC00OwGePWgTHs" +
            "1+9KympD6rlJNNOAkw9ezhoE4EDmkCyjTBGDy0MNFkq1vcosHBYUH3jjYDS1//TG8srfu7m0+CduLK/8vf6fDiMNjgu4DbDSLOyo" +
            "7nbMHllSImSjtLNi+g6b5MIr3v/MNLnwQPUnD8ryw3Wz1T3VnV6qEY+1xOdlPwQGAlPGUrLkzp+Nse77k9WuaTce095xWKROBfSF" +
            "sOXIbBjSUYHQM+x11Xo6vpHrFxoGoIwo10tbf1jY8jmPt6eEjYG+amAhnFrM/ZvLZfxgT+NueYgZ4ChwAKcEM3PCqwUxJynoPW5X" +
            "0kh0VXcehnCvrXpk9jIpRRD4OMs9GgFASHK0J8dYDqzuOgSg7zZfXPLu0juN4ueX8uynGsL51N/k5KJ/A1TNooLdnupOO+qjttl2" +
            "z3Svp7ZXAd2YiOEqkQNGAeBFfC5sNMDZppMLDcqFnMg96T1ReLJwqeTO4/NjTm70yX/kSLVJ3aI31HHyEOtNClKOYFRlRmpDKNNv" +
            "Ff6r7zTyX7ng3RsZ0DjBUk5V0NQsmBqUNIVZZVZVhm5pttU12zKztgCuRVloOV7KBTOZuYIwQfLgORkwndPTwgtv5dmvbhfxwY7a" +
            "7nqM69WAJV4TTHAamBAAE5wx7OANeeQ5pAGJXQUznIH8v4+6vnNvM4T7lbmQY2AF3efBFDBnZLMpLDwpwQbj5AVkHWz0HaYHJFRM" +
            "I6wXTYPZ4Wm8o37/WbXWT5MHX6TggCQLYZaTTZeumYNsa1ODVknqN2yt5T4eB//1Qg88HWaBCljHrL1nthaAriMLQ3LLHnZMBOhI" +
            "1wDmL3r/7ozZ4iWRNzdUP3sYwt2Hqis7qo/2VPfKpAroG7p9kQ6Lz0EA5kDDk8UYCgBDCqBiz9AdpL3hQRznc0CCdfu9liNzDtFa" +
            "S2GxZ7pXqgYzG8MB9cuBfkvAtTJ8upjLSkNkdiBzOdK8WX4+k6+c8/J760HXq2idcc8fAVg4ZuczOTeX8YonMiOPbalOQIKi3Krs" +
            "1mawtWfJ/4G+Dt1iTKqFkUvz6i9KrVQ6MYVfBvhzzp9/u9H41it5/q2G8JyYyUnF/mZmRmpPba+turEd9cGjED7bCPH2ZtSHuxq7" +
            "pVovAkFhWidCtF8K4EjJCJ+Ruac0C6Ix5WRqzrtz8yLXpp273CJnWyLzOTktRO7MXE0HG83MA/lxpQwGWISFVDUwGOp9wroEQEbx" +
            "ZiDABtm45t2r7zTyX77s3Xs5MYcT2sdqCAHo7MW4vqV6byvo/W2ztd0Yt9pmu51onZ5ZtzL0HGENQTZDmZt1cmnBy/XLzt6d83Kt" +
            "IFvO0CdIB6qROWbFVczcvPDqm0X2ixsa73Z6trcddffLqpib4PljQgAMiZtLi6/0n99YXrnzPMfysqGeEVvKHtn4LZ4NJGxks63R" +
            "fhJWwsqdYFuVokM3Zosggrmw2XKccknNcKzcs1Y+JLlx6pPcn8QfPxYDgloVDOEZ8f8+biyv/MbNpcU/evD1AIv/wkGIRLYQA5NN" +
            "BrA2THshvBAM0I7Z7kYId656v1sAc7Wx38gQwGdmzos0p8jFi2Y/0/F+czPGj9ZU318N4c5mjA87wF6p2qnMqr5h3xfyOAFdIWx4" +
            "sMB41yQLsG7PrBdgcdjA71k+B/tqlmRUeGyQ8LlBGczMqkxEmk5yZ4hqZmqmuv+Rxx+v/3OEnuj54ubS4i/3n99YXvmtk16+AtZV" +
            "665W8d6jSm8vOLnuhdkg+1MImXZy6WLmXlnuxVsdWDeOvxlZkM3zmbs67eWKIwcpXyPMGGC99RA/3ap0q3q2/B9AWu8IhL4ZGkYo" +
            "A0jkJC1LXigncn93gEw7N/1akb/zWpH93JTIJTF1PEYBcV3kb/aff6b65w8db/LEQDD09mJcX63CR8tl9YMHMS5vh7jZNdsrzapg" +
            "GtWeTYbuy39qg92UIJAsI4oG2ZpxbuaCcxcven993svSnPPXWsJznijETJBIhKIuVTsUNRmrWmef6/KDgRII3Ff7jbZTMiC75OXy" +
            "O438l5Yy/7NNkfNiNpgJ5VEwMAC9vWhr6zF+ci+E79+rwgdrQVd3VHdLQxlgVTSLMeUnNBEuEE/6HCxmhDOXvLu2lGdffSVzP3PO" +
            "uddawgUHeAxolHHkEInogeySd++8lec/uxbiaidqrzcpBZjgOWFCAAyBg8F///WEBBgOltL/ZsYIo47VYpcwCh0JGbnScEgYgGgW" +
            "O6p73agP1cklkbHYa/Fksylu2iF6IA60JgSZPXbfH3jVFbBIKyNtoBv+IEH/FxlpwkPJyCzVdoM26ITWzIJZ1+xkZdyjQAHrqXY3" +
            "VO/vqN6d9v5SZlaMm/kiSZoJgcwBRe5ca0pk/pzqG9ece7CrurJptvwohLvbqg93VHfaZt26LELti0MG0AG+6dxULmzJMSZcR8Ai" +
            "EHpme3uq3WgnW2vPpDhyHsyGdfIWQqZFZl/Ps9fORbfQMyu7qlVpVlVmIaTWn1HNQk30RIVptNSFwszsRSEKDgb//denQQJUhrgV" +
            "bWsj6O2rZls5ODXA18yMmgONi5l761wmP9xR3eqOaQaY5P+cnhO5WoAzSPL/48hJMzB2VDc2g95rm+0dS2AYNCZpO46VFzzrN2sR" +
            "mZPhylSeBQJoCIsrmX/1zUbxC/NOrnmoP6784WDw33/9NAlgZlQwdlW310L46NNu+e3bVfj4UYxrHdNOSO191QbMeKRWmUC6VQMl" +
            "YgWgQ2DrYYyrDyh3W1J+dM6781fy/Ppl594+7/0bLeF5kuKFTR7ThcQAjYZgw5M0ZPI4GZoD8IDMOTf31SL/5ltF9iuz4q7Vwf/o" +
            "h7WlatDS2NkI4dYnQf/5B93y26shLO+a7fRUe//ptcVLADIA+LXllbtPf5+wHoH2ZsTWWtS1OyHeup25n7yZ5z/zmne/cN671zyt" +
            "OAkeygxoiswu5f7rb4T8081oj6oYH511J50JJgAmBMAEZwwjoDRVWLTU73yki3/yACAdUr0bzlIFYLDK0GnD1gLstRxsjbqs2kkv" +
            "zwTNIYIGprswj6zz+9yXABLGaIh1De8XJPY6XQggHsg5RMaUtZkbgJiBUpBZMKjiCff0pyeEB4OgEw+IAhAexbh6r6q+P+/cq568" +
            "YmaU8eWvZkAECZoxAxpO5HJT5Nx5szcXge095x5sm917GMK9DdWVRzFudFItZjfUHgkv8/EoAArSN8npnGgNc6w8DTUrO6pbnUQA" +
            "nChBIiB9TRymq/Hg+94b/DnvX5l1/lowUzWrSlivZ7bXSxnO3VKtUwG9UmPZMytLQ9UzC13VsjQLtQokKBA0GWM+JgrUtKzfO8FV" +
            "fq5IyhvtPKjC7VeC+6xFXvREfmzdfSri9gsZX7uYydUHJe/1xjADJMDcMTuXyYWFjK84Ihuwha0EQ/moss82Kl2tzMpjxmAKaNTU" +
            "vWJkB0DQBEAy1dy/v498KnjAz4tbeLNR/NTFzL/lMcA+OAYGKMxEwWo7xpU7VfjOR93e792vqts7UXf7JOeYv9EnxwwAVC2WiGE3" +
            "Ym8z6sPVKtxf8P7Da3n2+hXv3znn5DUYANKBzw6tDTCFxWGnTSQpqfPSUORhn4B5JfPX327kf/C8c6/32/0NNYCDSF6J6Cl27pTh" +
            "93/U6/03H1XxhxshrvVUuwro315avHrwK7++tHjtxpMkQP8ebBHQoBo7qr1t1Z2NqA8eeX/va838jyx6924Ga41dKkLAwbI5kVde" +
            "y/y37lTVrd0Y97pAd7wFTzDB8JgQABOcLRINrmbHS92PQx1k9QmAM4MBVpn1utEeqqFrQHOomfSToBi9B5uDSnJrmaA4wA8ZvBEA" +
            "NWXqviiZ11NHyprCccjjVUg3I3LhWpa9PqeyU5pVpVkIsGDJiThYCn6iAtonZdJz0//9tUtz/WX92eWVjf7z/oRw2NpBBWxPdW85" +
            "hA/OV9WreZa1CmAWJ3v+GNICHcwkIxs5OTNDXrlg9vUl57p7ZqsPY/xwNcb3N2K8t6W61TZrV6q9UVr7vQggwIz0DXDagw2OHrBY" +
            "BEJNjpTxBO009o0Ka2d1I5Q2BFFB0gPiU/AIAM2668OswoIa+lVFBCEKUFM2OJRm3R5sr6e2V5rtVWadEtYtEzFQlUDYibq3HsLa" +
            "Vox7R3W1eJlgSGaADyt7uFbprQuZey+r/TdwTCAtZtIUzp3P3KszLr6/q3FPRzQD7NdeL3hZnPZyzaVe9wMozYyB1n2kemcrlb0d" +
            "61OrgFYYP/iFgR7Mj2tpdxwIoOlc42qeX7+aZV9vkLNjy7lhCqMoGR5VcfnjsvdPPuyWv7cawko7puDzNO6vNROgCiCqak9R7iRz" +
            "xrX7mb91xfs3BCyCWfsoKx4DLJpFw7ATFzOmFkBDfS0D/ILIhbca+c8tev91DzTGDP5hpHZUH31aht/9bqf3X39cVT/eiroVDIea" +
            "7g4CTffVEKPulWp32lH3OrDONxtFeTVzXy+AqaPKKwYdeyGYWczcV98qsvceBV1di7F8Ge97E7zcmBAAQ+DG8sqdiQfA2LBkAJBk" +
            "cUgX6lGNgihgNoocbRyYAdFQBcWOGvp9ukcnAIgsI5rk0bK9gxBQPOiH/Nm+fJ0e8DmYhX5FxiHZZzz1/LQy0y846nZUkg9D8hhM" +
            "PZhf9dl751321cq0CkA3ZUhtN5h1KrNOAHoB1q3MYlAtA1D92oXZT59e3t9aWjwPAH/l/joVCKVZt62xG3D8hPwgKqDaiPHBp1X1" +
            "7ZZz5y46925mNnViLlgH0F9mXSLgcjL3QLMh0poWmT/v/fWdGFceJWXA8qMY72+qbrY1ud+/LLJIAnAkcsLnRKPvwm2jeT/QzKyn" +
            "th0MzzRbGxUCMmP/mjn8Pj9wzU6DBcwBzoGpjjft8776ZT9MUGBKgTk1C4a6ZlpAGMQARsAehfjge93Ob3aBzzTG8jTNsW4sr/zW" +
            "aXsA9FETb7sbVbyzF92DpsjsIPGTkeaB/Hwmb1zMZfFh1EcxWmeU7eIITjtOL3h3rSCnaEY7XgFABeJetAePqni3a9oehLRPtfAW" +
            "kspvNBihrNVxA7S0OxIe8LPCc68U2Xszwosu1bwPdOx/pvrnn/YAMEBplEiEzRjvvt/t/eYHve7vroW4WqqVJ+DVMBAskYXWVeuV" +
            "Gqs91b31Kq4VgsZeiA/tCIf5uhtTxLBGjUbQ4GiQQTlOAmw6aS7l2RuvZf4XmuQcxlB/wlK3g67Z1u0qfPv3Or3/6qOy+tF21J1w" +
            "Qn47CmjPrFwLcT3CvpOMEgq5mvmv5cAUxiHN0wGdzTp35fU8/wOf9sL726pbHbPel2heNcELgC89AXBzaXGp//zG8srycZ+fBP3j" +
            "QQFEmGpqETcCA/0ERFJt15krAKJBA9CtjXRGvm4zrYN3HFpiDk86JnOafYngcUMXkNOUhas+e21aZLsyVCU0RiCoIaZ9kjLSdaYh" +
            "pm4BVmemk4YjPn4PeEwKfCHd3pl8GnyaDw+2rfvNmnMwz4mGQcyAqA6qsNLq7Wi1CbOBruaRCOA/ftZyf7nR+kM9WHstxk9vVeVn" +
            "mzEMlS2tuwF0/sKlcwHAPwTwD7+/1/vLNGseZ4Y1BvaPCaZ0XtYgzxUic3Pkm1eAcs+51XXV9+9X1QcrMS5vqa53VTsvCxFQHyNZ" +
            "RjaGNdd7CgKAPcNe3T3iREFAMmEmHMI49PM4MnONx7La/Uv7PlFApm3TJwrSOGg0lMKmJwUpdXnq15DTDPoPIvlvWG+9ivfXKv1o" +
            "zsmrOa01QP29Cuhmnbt6IfOv3Onq7Q5iF0NuGwLIhX7By/kFz9cc4G2Qcz31pys3K11+WMXVntlApIwBGsBKjQEjdvtJahWKJwrW" +
            "PjejgAAbThqLWXb1svdvFiJTGNKZ4OmafwKiMNtVW/+kV/6zD7rdb6+FsNoznCpp9SwYgAhoR63X01A5QqJBj7hoGvr39mF/rF/b" +
            "xn2S71h4QGYp89dz/945hyUPk5Gz/7UZXwV210L48Ied8r/9pKze33lG8H9jeeXuzaXFawdfD/5TQAWEh0EffWDVdwuRViHSuuDd" +
            "W5lZc9y+ABlt6qKXt69l7vqDED/rJRXAF2ruNMGLjS81AXAw+O+/HoQEmGAMWAqeo6I0s5iS0iNdSklAJAXOZ0oAAGmSE9HPcoyn" +
            "J0ySOsoQVDxJOBFmRjMb0EnRAPWAv+T923NO3oiGEMx6FVAGaOePz0/9k//7w92vB6AXgTIm19wqqIUAiwEI0SwGIJZmMcBCZaZ9" +
            "KXuEhbbqbs+s+0VqbdOvmwbUDG6oicuBjKkRyYnagUXa0STqiZTVc6q3WvIfHbW8P77Q+ke/v1v9j3JWfi2GtR1lZ9g68f9safEb" +
            "B19/Y6r469/f7f4H3ixTwE7AE+BY1CUCXgDk5HTh/cyM6rXLzv30WgjvL4fw+/dj/HQnxkcds46mCeuLe0wxtUZMhOTI248AxECp" +
            "YO1Uo3ui60wBJAMLMQpSC7LTvHYOQhQYAFoqFSgrs0rtxSd8hkUwxM2g22tVuLVUyHYmrl82dvT+NUMBTJ338uqC5w+3FVs6pBkg" +
            "ARZgY87J5RnvrgkHbGVKWgnb24p2bztgO+hA2VVTmFamZTAtDaJjBO+ZB5ouEWojLUYAmabMXsvzr0yJnBfWju7j5B3M0DPsLJfV" +
            "dz/o9H7veQb/TwwLiQiIA5w/qdTMIm2ofvf1fYxOkOYrx6Emn/LzXi5fyfzXcpGGjUPoEjRDbGtc/6Ss/sXHZfXjrajb1RGZ/2GC" +
            "/sNQq+YeftArvzfv5GKLnJt18gpHtbhMMBqkCcxcy7J3Pq3CD7ZVd/oKqQkmOAt8qQmACZ4PUmbZqnEzeyREmHrSntTYRsDoUrY+" +
            "DFQzHabGnIB4MOOwWTwSGVB4ujrznDIBPz+d/V8B4E+dm/7BP9/p/ff2M3hGWt0qWlNezxSIwRAi0KvMesGsE2FlR3Xvk1D9/r0Q" +
            "VnqmYzlWvyioSRnnwHFcgJ/eFAcXdLD8YqAfKMiGSwF0/f/x8TDGjxece82RjbqXtcnpl9VYXSUQxczlZCsD8iLLGrPOXbio+slK" +
            "Wf7ofoy3t2PcKoEXtk5SSOSk8yKeHP2awDTFZU+1VxNrJwpHuIJseSLH871u9tE/9jXCytKsshPufPAiwGrlzVqldx8Gu9WinfOE" +
            "P1aJTprAsjnPVy/m7tqDSldLaBgmiHKETHvOnM/cKwXQrMPf47Yxo1m1F3X1YRXvtoeQ/6uZVWZVhUTcuRGOs1oB4DKRZk1YDI06" +
            "+MwWvDt3zrtXcuEUzMgxyp3MDAGs1kP45KNO73cfVOFez9B73sH/sKjLB6Il6pmwwT1LJHkX98suj/weAWlSpq5l2auzwgsEBOO0" +
            "1DOgNPRWQnz/o275vYcxblSnoJR6GiVQrcW48lGv/PZ5J0tNZpcKYso4esmBEZZBisuZ+9pl75buh7hSxuHbvk5wNG4uLf7BG8sr" +
            "/+R5j+NFxIswAZjgywczQzAb0yiHEMckZz3rAzlJ95mNUkf7uUWlm6FxCG1ibQKY1y+H2ozWr8RIPQfNAfKd3erfBYDv7Fb/bk5p" +
            "FJRmQWk2hM0GpdmgNKfENafEtabFzcw7N3fOuQsXvb+ymGXXr2XZV6747Ksz4uYcT6538wsAkvCOKHhEqcXbLfl7J/Bbgyo5YgCq" +
            "WPs3nMDv4ie93m/cC+E7HbONSFYATM8uEDOkvswmpGuQC+ed++ob3v/qe0Xx332vKH5lyfvrU+SUG09efyrgfmYdmYdl9UEy8rYz" +
            "A0q1ruJk20fWaousIWw5cihPi1OGKRBLQy91AfjiMQAGoFSEzUrXV8v4QQnrgAPVtpsAbJHnL3i5PiWcGSagJgAv8LOO5xY83xrY" +
            "/b+W/29Hvb9exQddHUz+D6Rjv2dWVWptM3tmHfpxQ3fJp6aRgW4UMpKANEWal/P82ozwoqTuCyMOZ3+p1lF79Gmv93v3yurTjupI" +
            "ngwnjZtLiz81zOc1EQA6UhImJV4GEoo5QKaFs5e9e6sJmRODG0swSVjbdONWr/z2Soj3yuSTcuqw5LXQvVvFO8shfL9ttl53kTh2" +
            "XWYk+5/0/z29WNJkRrh4wftXWmRrkOVNMDhuLi3+wYOPEzyJLzUB8LTcfyL/P33Uk2NVQ4UxJ7hMcurc9VvenB0ohMuIhhtfRUNL" +
            "xeUVBrwZ1+aHzgMn0pu2jz4JUCMlc2qiAOj7A+y/1r6k3QO5BwtP5MlO8PlO4G8uLX6l/+8klpfWkQ30y/WfQj/4PwkS4MO2/pVj" +
            "/v4fRIMFGz0bfmN55fcOvv73lle+/1FVffdHvd7/+1YI/+iR6gclsK1HmEidJgQQb1Y0yfOXvf/mV7Lsj3290fjXrmfZu7Mis/4F" +
            "JAEEkJzIPZnb6LX1AJKBWgfWOylDqz5SNwu6nPsEwIty/7doKHtq7Z5a9UVtT6KA7prtrVbxzm601VQCd/wF3ABkZLHg5drFXC7k" +
            "jsWg5A0BNiCNeecuzzh3WQZ0MDdSS2BvK9rKjmI3DNh9wABEgwZFKBVds9Hv8QS8Jxu50I1iUloTJ9PnvVxvChecmR+L9DJjMKtW" +
            "Q/XBnbL6YEdPznRuHPSD/2FIAENtAjjEnrHa20MMTgxCO5pOSQoMyc55Nz8rXPREE+PVR0kwlKshvn+nih/uqe6epT9MBOKO6c6d" +
            "Mrz/IISfBLNwnG/T00H/U68NBssM+QJ5ZUZk1o/bYWCCJ9DP/E8UAIfjS18CMAn6nwtUiZENgvogIKR5GcKQ5iRQm+D4TDgjyaRo" +
            "rIu2wawy68RkjDjo9nCOLHg2xMdxYzIAUGOMqQXP+GURI+LpoP/m0uJXbiyvfDDq8gRgRmY5pclkYPa57f1hW//E2y35ex+29U+M" +
            "+jtDwBSoAqyMY7hsP00CbJpt9UL4cMvs0WaW3bvm/U+dE3l9irzkk0Egxg1shwHrA9vMsimRC0vkL+bkvCezz6rqR9tp8v1cCIrD" +
            "4EApRFoZ2Byzo4IGoNs16ylMDbCbS4u/PK5hXSLryIL0OZmPIstG7bty4Dg4srRl0IUqYMGs6pnthRNWPbxIMAA9tfJh0JW1Sn8y" +
            "5+RKAZs6rh89SQiRTTt35XLmX7vX07sdxM4g9wpHyJTj9IXMLWVEDmPfNPbIoaqhakdd36jicke1jWH2iRkqsxihPXtsbDosKITz" +
            "ZO5JT6atNOggCCB34hcyPzcjvODr1otjnJgEiY7a9t1e+cONEFdKszPJPh+HG8sr37u5tPhTN5ZXvjfI59OJa9DRlDb9NoACHn0k" +
            "EZAG2bjk3NVZJ1czYTHOdM8M1lHduVeGH64HfVDacF4Y46I+f3srVbx/tww/eiXzv5QlwlcwIhFhhFLIOSeXzzk5dz/K/RA1vgiq" +
            "ki8KJsH/s/GlJwAmOHukHDGqE6h1IlNP64EMaU4Q9ECWES0ZM5NWExcs1TpxCLlkmhyh+aJk8VINr/YqWPgiCXgFZI6UNZUjrpcn" +
            "Ffy/3ZL/J4B365c/PrD8vwLsmzeVtfdCPKn0RwRi26xThnBvx2x7NYR7r2TZO0vOfWveueu5WZMinmaEmY5TRzsMSEYzQ0FOX3Lu" +
            "K8jzyoDwaVX9eFd170XIwLG+HrREZnJy+ris0BGwCISu2k4nWjeo6a/XrepOhAQgmZHOgX7o1mpmqIBKaQqtY4gUmIokibZ/qvuB" +
            "DUMUqFkszdpfdBOsaNCdoFsrZfjwaiHfKsQ1B/keDWwKZs5lfGXOYW4rYqt3jPyZSJ4PM44L5zK+mZHFAME/LNXmVbuqG2uVrveG" +
            "kP8D+51+Yhg/QKYQ3pOOg5eopy8CUoCNc95dnnHukqNkA6z6ETBEQ3gYwq2VED9r24sh/e9j0OB/H6mLUYh1l58B/YfqMkVKMgE8" +
            "+h4gABtEc8HLUktwXsycjur+D0DBajvanQdRb7Vhe/3tf3Np8af7n7mxvPL7oy5/EERAd033VkL8dDPqnSb9FGljKdKEdNNOLl3K" +
            "/PWPq3BrDxi608cEE4yCCQEwwVnDYKnmcxgjo8NAAAJ4l0xpONwUYXSkGxtzD+Q0c2awMQIiMVBKtV5MbfiOXYU64PAe0iT4Qsih" +
            "DYjR0A9KvxAqXiL1si9E8iwRAA7DHWL9Y+JZ33nimHm7Jf/lU39/98O2/psH3zBAK7NuT7Ub7GSVFgpoCWiIcauj2tlW3bgv8smi" +
            "969ecu6NWedea5ELjswFyMZx5x4GdbGpFUDronNvhzxvl6qd22aftO3xRPB5QQAUZNYkZ3JBnygyAJhx8pd2ov6NQZcVDb222Wbb" +
            "tBNh1u9XfxIt64SgJ71jXYc74FYjIAEo10O49SDGuwZEDxS5sFWQUzk5VVCmcqAQ0tekQL9LaJ8ooICZA/xB0tJSUEEAVsHK+AVW" +
            "AAB1G0617loZ7z8K+tmMyIInGzh2nQ2eLGadW1ws/NJasLUqanXUsU+ARSoduDDl5GIKVAboGENqqcn9f1dtZ1D5/8HBqiFGsN/X" +
            "fNRbMwVwPpH8Q19nCrKYE3exITxHUz+Q98EzxkFQSlhvLYQPHoawVqlVL/FBagZYNNPUxQjDdGowgYnA5KgLCAFkpJt1MrMgci0D" +
            "i3E882mwYNp9FMPttSqs9epj/2DwDyQy4DRJAAPQVeuth3h/tQo/OCe80nCy8KzP72j1nxyU/e9o9Z88/RnCXJM8d17kzSb4uwQe" +
            "ndLwJ5jgCUwIgAnOHJYyXbF+MaqInQBEjPXc8mzCfwLMhH7ay1QhMiVCGUOGT8AYzULP0AsDBs4EmUF8BhQjBKUD4VvT2X4w+p3d" +
            "6t867vMGxBLWrWDVSRnTjYIbyysfHCwDGEf+D6SgKQMzj/12k8dOhg1mUEDJKkKjJddjCChCegLuKSfl9LUBkCZuqCqz3mnVPyqg" +
            "pVnvYYwbu6rbG6p37on8+LxzS+ede3VW5Oq0yGJL5GIGtGAmQtJOt/SDJF0BzF9y7r1enrfbZnsrIdzp4myMoJ45sFQm4htkyyPV" +
            "ZxtgM07+EjAcCaBmsau6VZqV/XZ4JxH8940KfQrAaTAdgjxkgNlKVS3/uKp+0o6xi9Ty0NVKKF9QsoZIlqcSgywn81wkz4BGnygo" +
            "yOmC0sqI3KGWdafDX3uq3W4yPnwhuzycJCpD3Iq2sdKNP77k3ZtTguI4/rgmmH1LePFi5t6alvDJXsSuHnE9EkBaIlMXvHslB/NB" +
            "gn8zMwVjW3VzvYx3uqp7oxD1mq5ToSbmh1HvHwSFEE84AYdajidlSqQxRS54ZTGuTk6Nuqe6vhHj3Y5hoI4ILzJqF+C+p8+g62KW" +
            "yBAnpD+utMORMiMyP+PkFUfJx5kXKGGV2t6OYnXPrP08u8FEQLdUN+9W4Sev5NnP5MD0UerAw4L+gyAguXBmwbu3ph3nXcS9ODzp" +
            "NsEEQ2NCAExw5rDkXh5SjetYCUSSJu4MSwAIMKc0FjJ3ueV4/qgL/yBQY+ypbnajttWO7/tdG+8xJ52nDByUPrUIHPE7/NZ09v84" +
            "+Ma3prP/8jgSIPV+tm51grL0UTFu0N9HbbYoGZm5FLjTBshmERSllZsWltdDuKcG80QjgzQ9OZUTrUxYOEgmgKsVLDismqM069Vd" +
            "FZyk1n8SzTSaxdP0WuyTdF0zLWMsd1V3V2NcbZLvzzt3/rL31y859968yBsFOZsBGUiKGWvH7lM5JWnmmiLnr2bZz+yare+ZbVcx" +
            "PozPqRSgrxLJhD4jm0zXAwLATtS/MaQCgIChNNuNdvL+BgIyY1/+P7BiiaiP+7ZpezvGvZ0YO4r9jiUUAEKKkHTJKENYH9dC+Nqw" +
            "NMuIrBDxDZEsB7OaKChykbxSLddiXK9SCcBLHVwdBwV0T7X9oIq3d6KuNsTP+scdXZ4NM+bC1oKXqxdyufhIdT1Eaz9rY4lAph3n" +
            "F3J3PRMWA+5wU7NqT21zvdKNntrQLe7qGvMYYJWNcS2ovyhPq0YG+V4mdFPOTbfEnRehjFf8DwbT3nYVbm+GuB5MT6J88bkiyXMs" +
            "6pDnW626dA5Hd/ohQEe4lsh0U2RBaDLONjMgdM22t1QflIaB/C9OCwZY26yzGvXutsa1WZNrgrG6G9ATzWnHy/POzeUSfRVf/mNs" +
            "ghcfEwJggjOHJYmgASdQwE64s6yDF4BNYnrOcalBLgjNj2NsGw3dvWjLPbPtmEy/jv8SAU+49NvH9+Ltw8xoZEheA2aWfI0o6WYu" +
            "NZlx6LYk4A5kgvp1vY9X3GDRrPyiZfD4OGs61DFWmYYHofrsR2XveztR20itKr0DfU74nJLlFO8Bl5PeA/73e8z+nfMz+9v0H2y2" +
            "r3rIBzk5nZHNDGyAwK7pThdWKqmnPUWoiQBTs7I0C3vA3pbqo7UY702T759z7tKCc4sLzi1Oi1xtARcKkRlnVqQsUX8xo+HdqeKv" +
            "/Xivt98ZgSRENZsiLy95/7PrMd7ZM9vrqD4zEDpt1O76PqlEngysh5H/I2XmUZrt1l1BTnSVCEgmzCT14lYMceFSmJZAFZBMPg8G" +
            "hREAzCJrPupAYMD9/3yeKJCaKBCXri3optKWl1laPRAMQKmoHgZbW630/VnRy+K4IAfaAr5hzf/sE3b+3MHvMWn4s2mRi1dy/+a9" +
            "Upc7MXYPy9BLIonzec+FlmBBMNh9ykiU0dqbld7dUdsaQf4PYL/NXKiDooHvUU+MBYCAltUlfoN+jwAd6KcE81OOl1K73tHJUjOj" +
            "0uKu6tpOiLuVjm6++iIhwjQ+7j40yP2NSJc774gjyzIIMAfzKeGUS3ONseYFBiCaxd0YN0tYWb+FG8srv3+WHgD9sVRqYTPq9k7U" +
            "B+qtgnAgL48j4Bpkc9ZxvgCzNtD5IhxjE7zYmBAAE5w5kpHZfoZrZNa0L2uVRAKMNMkY6gcB5I75uUzOzXi55olWXcIw0m/WUty4" +
            "q3avo9gzGyx4FpA+mW7JECtMA+OO6uqjGO4HsyCg90QzI5su9VsuHHloJqqn2jb2s37sZ//2Je0KsO5ioF8k5poAMyAbkmGigWib" +
            "7W7GuLkZ404/YKqP2bpuhNKvX5FU6i7fu9+tywPohPigzrb4jMxy0HuhlGrtjRjWKo3hrOrfa8ZHFUA0016M5Taws6F6vxnCB3Mi" +
            "c+ecu3Je5LUF516bIa80nDvnyaYzc5qMA4ca67tTxV/rPz5NAnggn3futSvev/0ghLtd4NBA6CxAkI5wjvT1tWAkuTMBIcSVhm60" +
            "Ew8y6ACXgw03nG9IXS/MqjT0NMlODh2aPX60p94C8Dmi4CBTsq9KOo3j+ebS4js3lld+ctLLHQcRiLuqW/d64cPF3H29gEwLUAAp" +
            "+O8/PkUCiAAsHOYuZPLmvOMPtiM2u4reIT/BJqV13vtrBaQ5qODDzLSH2FmvwmedEeX/aUHQaBbMHktFhl2C1UmCZOA33DyBgCso" +
            "0wVlgTCHcRRCpEW1bsdsqwfrvewMtwHQ1KlBI1AaGDEYAWAEIYAjeGzyQYisKZyu7xtRRjdHBQ0ekLxjCNHsiTnGWQT9T0MB7Zjt" +
            "bandq9Q6hcjsuJcuB2YtyowH+sf7F2YeNcGLiQkBMMHzgMFO5uKWpGZM5aSnfL0UQFqU6ctF9sasd68KmY8a/CMF/ywN5WYVV9tR" +
            "O3EwAoAkxJNOUlJtoIkRAUZofBTCvR9Xve/taNytv+odk6QvT4Gm+91e2//FSwtF/7t/e307d+R/6+ssp0v/Ck82MkrTgS2F6e7j" +
            "1mxnVZFx2qAjJBPxQ/o80GhSqZVV7bT8dGCTgqA0jXlqcvtE1rT/nqDuQZiiaKtM4/NSW1gdFCqgUTV0gM6O6vZqjKst8pNZkXOX" +
            "vX/lsuo755x7q0me82QGQMwMg7bJ+/Fe7688Hfz3h2CA5WTzgnNfnRX57naMD3vPaXsIwRxwnsj622bERTHC2FPtxlNocSiEy8mm" +
            "IzIMcY4aECuzbs+00hPw96gXcHBBp3bhvrm0+E7/8UUiAQzJTGy10gePgn426+RC/xz5hJ0/d5gCoAY9UMw5Xr6cu6W1Su+V0M+5" +
            "9DtCmoLZeS+v5sKWDKhgMjC2FduPgm2UNrz8v7+YdG1IXW1GjWQImgDwQu8e+6UMJJLzgCuEDUf4+ktjyM9Z9cy2OlE3o528Muf5" +
            "gKbGGBU9c4gAskG+xJRwyfzx3Y8oQF6Qsw5w404ISDLCQjh5YnQkGIDK0N2JulYCu2a43O9cO+oihcqmcDoX5hITKzPBBKeJCQEw" +
            "wXOAmeFkaj3rmjQOmyEYBbkgP5fJ5Ute3m0RFwQmGMRV+RkwSGxrfJBuIjZQT9sDdZGuDqOG+v0erLOjcftRjJsHJ3d1vft+b5//" +
            "8b3VOiMJkWRBJfV2dnXJgCPgHOE86IVkV3WnHcORxlQvGwiII7MD/bOP296pZtqAYFY9S9VhTz63Z/xpHxF1UXgdNp31JOjm0uLb" +
            "N5ZXPnz6/foY2i8RaAPtTdWHD1Xv3RP58ILItYtZ9vp5kTdmRK7m5DTSZHOggOSQ4B8AYGZGQJrAuRmReS+SlapnXj/eV3RkYO7A" +
            "bNyLkAHWS6U0J+qGLwBy0jeEUy5N3oeQ/yN2VdtdtTLa2Xf4uLm0+Kv95zeWV/7xMN+9sbzykxct+O8jGuJO1Ef3e+H9C16uF3RT" +
            "hHmS8ozgH0BqG9YUt3A113fvdMNHe4rd8oBnBAHmwmwhl7lpz3khMjM7tlONAQhq5Waln+5E24w6+nVcAQ2wMPa9wEAHZinxPBgE" +
            "QC50uUgi6Mfr/0c1ix217bbq7mkQc88DCrOQfBp6qSkTnyzpezZYd4Dxx5FKyfujNkY1jOzDQECiWVWqbRrYw4tRZmgBVu2qbXbN" +
            "dpLmD2KjHe8GwKi0BtjKCX9mLa0m+FJjQgBMcOYwA2KtAbDH9X0jyuhZd5k63T4AGZDNOrfwSiN793zuvpqRxWNJ/EiQr2jxJ77i" +
            "gF9ZaOHP31sZ2PRFQDrSwahDSI5pADTV8MaYZHlP3UjtMZ3xbJlu/8X+62T6RgKm4allnnV93klDEtmSAaoGN9DEoy6TYEiZ/xOb" +
            "rDyv+cDNpcW3+4+HkQDA50sEqhjLnRh31kVW78f4yWXnPryaZe9d8P4rM8AVBzQHVQIcBiGpgGZkNufc+SKERieVAZz5ZhLQ5WTD" +
            "E0W990ceQzCrumbdk3a5Fibj0IJsusfZu4HGqWahZ7bTVa3iKRpPHoaDwX//9SgkwCHLffXG8srtccc3DuqWgJ2VMi5fb+iDGSeL" +
            "uQyWic0FzflMrl/I5dLDqKshPm6HSYANSvOi91dbkJlUIscBAmhDCe2tVfGzPdXdca9dwazSAX1tDh0NoSSQ0fJh5OME6EGfpcBz" +
            "XALArG692oV1Ymqb99KHZvVcIEagq4ZghE21+CtPf67dtqc7kEgqHWR+nJOo0EAahZaRHMcEkAbTErYdzXovwtZPZVEWO6q7pemO" +
            "mYvg6CUOABSEFcKZgqlMi3gx1A4TfHFxZuZpE0xQo1+CFpHKA8e9xsk4tWWDwAHScmwtFe6tpcL93JTwEmHjyNr4tjb+xME3/ubV" +
            "xelBv0tCHCVLSoohYMlI56i6Tnvyn+njf3rwX0yThxiBWAGhglVVaiu0P6TDevQOM9znjaS2oPOPW2gNvLnrrghB8eya6bPASShj" +
            "+kH/s4L/p2GARUBLoNpR3V0JYeX9qvr+73e7/7+Pq+qfbqneNbIct4sBzSQHWk1gwSUX9edRekIHuKaTVk42R+lXXsMUiJWh3TXr" +
            "PV3nOtYAkUjDnPQZmbsh7/sGoIR16vKel35OenNp8dWDj88TlSFsRTxar+xWV/HIBlT+0kymyYUruX9z2snMweNOCDYFM/MeS7lg" +
            "LtVPHw8zxr1o648qXeuZjUWmKaAVWKmxbzI39LJqVZqk1pocuNMPkzzNZ7RWHfuPdcwaYGoIlVp1xvzXqcJgMZp2DRanWvyDh32m" +
            "1eIvH3xdK54KB+R9D6LDIAQy0sQIGB3GjTUMVik64QXqEhIN2jHrdtW2k7HyOGUmMJDIyGZOyUenxieYYHBMCIAJzhwpsDSz5J81" +
            "8oTZAKuz8KdWAuAAaTo0rxTu9Tea+S+fz+SrDubB0V1t39bGnzrs/ZtLi/ODfF8AZkSGoUsACK2N+gb/zpcaJOA8WBxnYPd2S/5B" +
            "/e//ZUjy3goW9IS8LkZBBrgW2cqTieFY1/pBg/+DqLNMWgLVbiICbr/f6/3OR2X5m1uqd1UkJiX/yHBCFhnZ8KlN4plDAGSEb5Kz" +
            "WSpvGJmMVKDqmO7sqXZiagl6YiDJjHQO/TaAg3/VzFCldnBfiIxUP/P/vBUAQFLNtC3urpTVre0YV6PaYMQYyVykdSlzXzvn5FLO" +
            "VH5CALkwm89kblrkvCOKgW4RZqzMykeVfbyt9ijaWPvaDKbBrAqm5Tj3GxLOk013oL3msT+epgPOUYpaIjeWAqCv0A5mquM0s3/B" +
            "YIAqUZ6fcn/sqM8dJAEIUAjvyLzuWvG5fUIADmQGOge6ce89qEWjmroWmA2b+DgFGFIXhZ5Zr2O2rbDeuMcZAebEdMZErpzUWCeY" +
            "4FmYHGQTPBfUtdEn4QFAGbJN0KBwgDQcmou5f/2rreJfupq7n83IqTEv9GOPsw5KMxlCQdHP6Kf+8QOXDXzpIYRL0u5nl6m83ZJ/" +
            "8NTrvx9poTKLqb7y7OEAmXNu/vUse/ei91dbaRI9thnTqKiJgHIjhNVbVfX9uyH8Xld1cxwiTZgcqXOyUZCZPAcFAAEWZNagtHKw" +
            "OYYayaJZ2VZ91FXthnHlEU9BUqvCzBHOhrAtqa+rrIBSxyAlbi4t/tFRvve03H9Y+f8Ry33uwT9QqysiyrXK1h8FXS4N7QEd++mI" +
            "bMZx8WIm16aS0R8JSINsXsjclWknF0SYHVf7j5qIr8zKtSrc3ou6M6Ah7TPXKZpZaVpVsO6opQQp2GTmhU0ZSl6dGggQJifhDGyg" +
            "MbU0lS/QTdMM0D8w1/zfDPLhAyQAxeicPe5CdBiSOTO8I4pxr8p9JSIIpxjjwDxhmAFds15XsVkp9kas/++DQmQFOV+QTSFPZU47" +
            "wQQHMSEAJjhzJAbXUkepMe+oBEw4VFurQZYJR7hpz5lXcv/W16aKf+XVwv+BhnCBZmOIFk4m6k6t4ZArhnIcN4WFmAzGzmQe83TN" +
            "/8vmAVCbu/mcbDFNQAfe8UGt1zOt4viH+NAggJzMzzl35atF8a98o9H4Q9ez7M15kdmTUAOMCgOsAspN1bXlqvrJTowr0QbMeB6+" +
            "PAgpOZOxXT1pOlPUUldfEFOOGMpc7ylQzbSntl0ZBvYDGWjBNUnqU/uuYa1SCJLBtGcjGhP2g/9xSID+v1G+/6JDAW2r7qyW8ZNd" +
            "1VVN7fOO284GMxRgazH3b896OecF3hFskFMLjtcaxLwzG+jeaDDdUb3/MOqDLsaT/6flwXpmVaXWtiSPHgUUwOdA04N+UIKv7zEU" +
            "kxfruIkG1q1Ycybz2y8KrC7DHBasyx+Pu48QoDhBBg5XPncIjKB5sCFGl/z2nj8UsEoRu2a7FdAekwCAAFkmnM6J5rBlWhNMMAom" +
            "JoATPBfUwWtftTi6f58RAkjtEjy2D6AAkgmyWS/z13L3lbca+a9czf3PNR3n6uB/vLplGL6Hzt/6KTT/7NN/u7G8snn890GC4sBc" +
            "Bm3uXEMNGsyi2dllpV+2oP8gBGSR6qabkvoeD4wSaJeG6qzIlqdAR8qMyPwF5965RL49S16YE/ne3RA+2IjxYces8zwk3QagNCu3" +
            "VB91zDaNrJjq94fGu1PF/xEA3kOB3+525QT4xKHQr6336RhpcAiZ8qGLM7A07EagOsFhAng8Tu43TRlwTMmAC3WHhf2LNTD4gX1j" +
            "eeU3bi4t/tEbyyu/Mey4vwxQwLpq3QdlvPdqpXcXRF5zYn3fkWeDhHdonM/49nkvVzYqWQ20cC7j3IyTS15Y2CD9S80kGDrrpX24" +
            "FexhUIQxNfNQgwVFVSVjzj5xNPS5QcB5ssiFIiQGEeCn0iNDKt2HWi2vHva398dAiCMbjqnjMJ8DqXsaGJHkoRCSEf6o+YfBLMLM" +
            "LPk9GcdK3BsJKYiZTFAI05nxIuwDBUJp6KT2kGONivWx3szIfMgyrQkmGAmTg2yC54V4AvI8A81I9jNbI4HJyEtyQT7rZe6V3L/5" +
            "XjP/1W9OFf/m9cL/Ssth4SSCf5hJUJYPK/3of/fo4VcP/mmQ4P/AeJ0jGhjCcMwAi7QyEJWO54r8pQCx75ye1dLuZ14rP2zrEzWU" +
            "P2rHf7U03TVYPBgwnRVSDSZ8A5jKgNY0uXjV+1/8WlH88W80Gn/ktSz72oJzF3KyeB5qAE1y915ptqMjpv/fnSr+1sHX/+Hl8288" +
            "F7KFYEZ4T4xr3CQQYw/WVoxnKHUYCEgmTLWlQ5ZfmcFISlOkmHau0RIpGsI8J71PaiTnkhlr/x/7LEN/k0yC/6NRGcK22tZG1Ntd" +
            "2CMb7F5jhLElnL+cu+szIrNNSvO8d4szTi6nrPWxIEh0zfY2qnBnXPn//sDMLJjFqNatT/BRzg4K4T2l8KSvu/0M9vvJqLYaNysL" +
            "AAL4jGjmgnwQPuVlwSjbpm+My9QG0B1GrNQeOFaqxcqsp7ASY6owHJE3hQtNYfOkFZ9jIpVVJm7qUE+EAUHUahOesqn1BBP0MVEA" +
            "THCmqI3B7CSbXDsO7gFQf4h940AhJBNmU5Tp2YwXLnv32lLhv3Upd19rCc85om/4N64kEkZqO9ra3V78/fu9+NmfW17ZCSPchIVw" +
            "dVZ64BuFATGqVcnJ+GT8F77oqI3TMpeyuw5H7KuDJICadcyszEjXoOQBEDWzpzsCPJUusP3/PPl8pKE7Mms4N8VaKpyZNeade61F" +
            "XlwQeet2CL9zu6p+/DDGBx3V3ZNuWXjk4IA+mVayDhpPIqHzPAiAOrPeN9cbVepKJmN3qcy60cbLwB62fAe4HCzccEoWMyA40q76" +
            "bCkDXNvQ6ZmVXdPQUyt7qiECIQCVJdPLGFKnkKiWsoD6pHnaQcKnf5yPe7y/9DBAO6btB2X47FrullvkJU/kOI4IMGpGNC5k8vb5" +
            "jD/cjrY1592VhnCBMAcc67FBMwvbUe88irpyEvJ/IF1IAixWsGrE5H8aXF1LnpGeQwj8oiEGtY6aBQPHchplKp/JCzL3td/QC5KA" +
            "HhdDr4P1uXHSk+Sz9okCVhrKnmEvGHo5oOMEtgJkuXC2QbYcKYS9EPugf8GX1BVhnMDdUPsy9Oeo449uggmOxoQAmOBI3Fxa/MqN" +
            "5ZUPTnixpnXAMa48D4AmSTz6brP7y3rqCSUF/PRMrd0KYbMpnJ31PH8py169lMl7C5m80RLO+1TPK+OYlB0EzdA17N4vw3c/7Zbf" +
            "24rx0UjBf12X7sEmh8jeWtreJQHJgCySSJNys4OB0yE31ZMMTF8mUEDJyMwTvp70DTQDFcBNUWZf9fnrC6ILPbOyNK1KsxBgwQwh" +
            "Jvl9UFgdLKVzQQFVM02tF83Mnrl/UheMZ4zdAVkBzDDNxRWk0UwKYOqCc282ydnzItfvhvDduyF8vF2bz9WtHU+VCCDAHPA1sZKl" +
            "TTZ+pg5nfGjuE4ig90A2pCfH5xZnMPTqfYATXhdHuIJsOQ5fppABxVKWfe1K5t810IKZRlgozbo9tXZPdaeE7VVApzTrlVHLEqh6" +
            "ZlXXtOqpVqVaFYAQgWCwEC0dZweIAo1qWr/3JbnEPIYBKCOqjco2Niq9fSGTdz1Y4LhtwZSRnXdy7VLmrk05tuYdr3owx/FKLxIm" +
            "JdDdqOyTzcoeVvHkyCc1aFSUfVv+kSXngHOkDNpis74uVqXZrppVGP94opBZUkx9caTZBsT/6lH7T/7rC62/e9xn2237rQMv99U+" +
            "R9VvKiwGs7bBwpjxLAm4nNJqiUz5IcvxThEpr2NGD7aEcOOQEgaGynTnQCvQsUtaJ5jgKLwoJ9IELyBuLi1+pf94kiRAHUWOmi17" +
            "AgTYEEzPeFlIAft+marUWX4h083Kk64Q5i3H5rRwfs67a3NeXp8WXmk4mS3IKU9rEJTUMe+EAiEzBrCzXsUf3+pWv71WxXuloRxt" +
            "fR/XHEs6fwcdI3OycdH7a0LkPUOvMosVLARYVHsckFo9MTdAzVIgqkC0PmGQ3utPtD5HEJxVJvk0keq7U3DHoZQWZt6YXfTZm3Pe" +
            "vxYNIZhVAdarzNo9s72g1q5g3QB06/dDUK0CUJVACGahNAslNFRqoUr7Jagh6ON2SGU3areEhac3dp2iKQpyoXYA759nChIeyKfJ" +
            "S7n3UzMi5y96f321qj5ajfHOI9VHHdVO6O//E9qeB8fmSd8iZ5rkQt1Kamj8eK/3Zw+WAfzF+2v/4nlkhARgThROmI2hAAAAqCF2" +
            "DV09GTJkHwIgJ31DOOXIYljClSQyIM/6ZVbpwRSYUof51APb1AAaKIDRQEQzDbBQmXV6antd053KrF0C3VKtV6mWvcdEQbkXtb0R" +
            "wsOOWfdvLy2+0f/9G8srH5/k9nhRoYDuqe6uV/GzJXWrTc9ZHh8EJIUP2bpSuLeDue5C7l7xguyY79W/Seuobj0KcXlPbfc48uXm" +
            "0uLP31he+Z0BVscUpgFWGceqmacQ4uua80GJBIXF0tCOQHkCFwV6MmuKTOXJR+MLEZgZDAqLq7vh71+a9v/Gsz53MPjvT65cMgEk" +
            "+EyaydRQ9Qx7Bmoq0Rxvkzkga5BTB1pCvhD7gIT3ginA+irBkcalZiGo7USz3smOcIIJDseEAJjgmbixvPLBKSgAzNLNYZxsGZC+" +
            "GzzFX8r9uyR9UOsxKQEcCOdAL7BMhJkDMgdmXlDkwkZGtHLKdE5OC60h7Dv8EjjJANaMESwfBr11q1P90+Vu+LATrT1Klqtfl56R" +
            "ztVtiYDBiBRn5qecO/+W8Feua6YKhmhWVbBuhHUrs04wdCK0imAvwKpgqKJpCGYxAlUw0wqIwRCDaShhMdZBaVIYWKwMvY7GfgD5" +
            "UoMAfZroDPGd1JvOp1aNOZiy9IlcgSr6JRgHNNGgq2WyjIlYidEsVIkc6JSGdmW6F0w7AeyVsN6O6sbdqvzsQQiPerAnsnYEJAca" +
            "TfKiSxn2z8GRWQHM5c5NzYlcvyTy3rrqB/er6sO1GJe3zNbbqu1g1icCTqQtnQNcU2TqvPfXpkQWSfoRTSn543b57+3GuPK9Xu+/" +
            "qCdNz6MEwBVkIwMbGDPNFWBlz6wXYPEkyYzay8Llycgs4+PrxsCwx6TEvgdgHQg4R7r67f4lap8oqI+bfaKgPuoFIA0mBlo009K0" +
            "+yDE5e90Or/1Vy+fbxz87ZtLi29+GUiA2gywt1bFexulfjIv8mpGa4I8mhAiLSPyC5l7F4BlwlmYHW+Lk07sajvo7YchrvagR/Yy" +
            "v7m0+PP9x+NIgPqaFxWoUgwPsZFrziEe8MMo3qIhVqadCFTjRp6JtDQ/5WSu9k3ZOVGG7jmgPi9VgQDA9tr6z6da8ktPf+6pzD+A" +
            "tD+YxJTPPMIMQACqrupWMAuw/eTMqPvCBOCUk5mCyGWA2pazAg/4nYynAEAsYZ2eaTuegg/MBBM8jQkBMMGROAX5PwCYMgUVYy0E" +
            "MAfNznv33pznO0yzS63/aPVFud/5igSJdOeSdBNL/3DsTGnE8ZkxQsJW0NufdKt//Em3+t5m0M1qDJdvAswAJ7Dhzt26Z3pByQq3" +
            "P4lXBUKaCFg0gzHVqadaP6s7iNF4oFxAozFE014F6wVDO8C6wawsYe1Hqvdvl+WnWxp3qzGJlJtLi3/6xvLK3xlnGWOgzjzRA8fZ" +
            "cX8e9WR3f/3rYEkcWKScSToW0S+J359DsP46UJfJRAWCmUUkV2UxQB/GsNxVbW+o7pQa9wPGOsMuTZFWU2RBksP+ocMXAGaWFWSR" +
            "eT87o/rqZee+taH6/koIP3gQwu1t1c2uWbsyK2MigkYiA1iX4DTI1iXnli47906TXKAqjq1zfjZiCey1zXYCTrxufhDQAb4hMp0T" +
            "U8P1Kn8CFoHQM9trq/biiG0RDx0gAIfkZZGRxQm0lzo6G52Iv4PX0z5R4GuioD7eD1x3SVSg31HN5XQuxS8NgiFuBdter+KnS4Xb" +
            "zkSaGCDbSUAKYh7JpZ4coFctYaxgvYeV3n44gPz/xvLK7wyhAIDVxzUPXOeOW49DloHUAm5wnx8kdUroRt0LZl0z2NjBp9G1wAsN" +
            "YUtIwRl20jktWCo3q7TeP+22/TMMuI2YzOqOMr2zAKv2TPeCWZn248j7wACYGNAC55sihTA+dyvjOkHgPJCnphdjeUWpARYNsW0o" +
            "Y1JkTgiACU4VEwJggueCOusXx0ks1sE939Xi/9Z/70Pp/hoO1Ek/8enHr/dvWm9r49c+lO6vjzqGZ+FA8H/nk271Tz5sl9/eqOLa" +
            "OME/Ui0iXd3Oa4S7qSEFpvtZvNo3QRzoHyfx+q4J/UkX94V+/aS1QfplAgF1WUAw6xUxFOsSVrdV22keNhpuLi3+6f7j8yIBBBAv" +
            "kjOZSI2iWHnW53ng7/3t+rmJFJOmUBz6ZmAkmAiATOVZUm46UqbIVk5OC+CtzvIc9tk6TlAxYwY0ZkUuN0Va8yJXrnp/b0v13qMQ" +
            "7m6rru2YbbVV26VZVZlFfTz+x2KGg8vuj6eW0LZEpi+JXH87z3/ugvdfycimmekwmb2DULNyT3V1V3Ur2on6ig6EWlrvWiJTGdni" +
            "GCZQaig7atsdtW60Ey69SGaWfaPCs3CYPva4tyevQ1BDrBLRVAFoHPrtLwEM0Da0vR7i8qOgn7VEzguPPz/MTIV1bfSAJIqC2lHb" +
            "2Ax6tzOA/B9IJMBACwdgqe1spQYb0YVvv7Ono/hnXO8+/6UUfIZd092u6q7VNMKoMABOmM16d2Va3IxjcDR7HoTjicIAjYY4bAKE" +
            "JIU41pNBAe0Z2hXQAVM2YYxtpiTQFM5NC6c96arnvA/65WwN56bMEJDusyMe6YnEA5GXqXTqZT+8JngJMCEAJngeMK3/WSrpG/li" +
            "97Y2/k9Pvf71D6X7Z57xcT712V/rP54UCZCiOZMAlpuVfnqrV/3mB+3ev1gr4/1qxLr/Puq6dGbY78E76qzmuO3d//vT2bz9v/cz" +
            "2gDyPhUjKVh16cvj3cBuLK/8neesAADT+vg0Dx2zBeTxOG75B4InM4PFgCSpPkhM9LOtDbJRy/8HzbwZSSPAHJieF3lthrx22bmy" +
            "7dzGrurdbbO7myE82DR7uKu6W5p1A1BGs6BAiInUMyAdp0K6jMwa5NS8yIWLzl2/4v03zjn3Wg7MCuDHEN9Yaba7rbq8a7Zdlyqc" +
            "KYjUJrIBTmdgY5wMV4SFjulm105WAQDslw15R4jRjPbCpNkPELJmlVmvMot/dnnl1t9aWny9/6Evg/y/D0MyA1yvbG210o8u5Ppe" +
            "C5yyY7KLHNZLw4zR0NsOurwe4v2eHS3/HwFWt/uMwHgF2wKDF2YHTH6PXJQBCGraUet01XZSG8uxnPtNwKzl5PKM47mMzLrJW+Cl" +
            "DtIMyadh6ImEmdEgYpCDu+Pm0uIv9j/ya8srvx3MYlut0zXbVkMYQyGVpPUkpxwX5kXOZ+TtLuy57oPEyKNokHNMDP3onQ7qBZgl" +
            "c+aX+8ia4GXBhACY4MxR25er2cmaXQ2LD6X76yca/Nd1l8HQ3Qjx44874R993C2/vVHG1dJwIhOsOih19RT+LG4Tg0oCARgiLOgJ" +
            "1TA/5+AfAooHc+CFaptIgIhAjIaon58qUEjfEGlJOh6HHnutLskyIMvI6YZzc/Mi1wPQ7Xm/0zZ72FZd75o96pptd1RrYzftBqBH" +
            "s+BI1yCnWyLzM84tLoi8MU1eLMgZAfJBJMpHQYGqrfpwI8bP9lT3nofxpJDImHqEC5GNWucMgGZmpdpOSCThSZYAUFINdV+ye+BP" +
            "+3jexzatlqNbMhP8UgX9T0MB21PdXa3i7evRrzYcrp8GZVMR3a1o9zaDbVV68p4tCsRgVo1jaknQaIQHPQdQQuz/tpm1VXtd2K6x" +
            "z6iNsRHNWIDTc95dbBCtXaCN53/ejAUzoFYbDccBpII1YVIIAngy+AeAX19a/MV//+7Kt9uqu7tRH0RvXU8e6kczKISQFuXCBe9e" +
            "bZT8cBfYw3PcBwQkJxpNwUJGZOwXmoyIaIht1QclbCz15AQTDIoJATDBmSJphq1uQTe+D8C4OIng3wDSjAC1G2xrNcT3P+lUv3mr" +
            "F76/WcWN0lCd1HoSpKM4GLWW5b8okxABIDHVrH8R9Gsk4DysOEOyZSDUJ04MtS/A03/3QJaT0yCjjUheyL53BozJ6M17oMjJqSng" +
            "gjr3ppkZzERJKhCD6l4JbAWzPZBWAHMNkXMeKJxIRlWp3Tj6pScjrr9ZJKsdswfrMT7oqvbOunVcrcaRjPS1Mdg40noBgJ5hNyYZ" +
            "6YlCQAopCkYFVJKh2v5U1dI+7itJPkcoHXh+Kts41RgJg7HU50wKnyVuLi1+88byynefft8A66mVG1W8v17G9+ea/mpmlo/hlfE5" +
            "GBjaUdcfxXi3Y7Z3WudPMOt3lhkNhDF1ASiGuWakPvRWtlW3AqgFKDY6SWggojO4BXHXFryf3VLdVLWT6DAAALi5tLjUf35jeWX5" +
            "hBZ7FAxAqtwbbt8bsE8S86iyjGjQPbXdzWjLJWwnB6fHGbAAvunk/MXMvTNDfmcTWD/tlrXPQt9rZ0rYKMApAh5DEFSfW57BKVW3" +
            "VJc7arsnXgY2wQSHYEIATHDmSNKzZDzHMZnOD6X7Zw6WARwh/z8dmAlIBEVvR/X+vTJ++1a3/N27ZfxkJ+hWsBM1J2OaDDHjmHWN" +
            "pwEDTA0hudy//HCAzyDNAeqmDy2TOI0xATCjxdhv3/gUA1BnfPMGMM96knciv/lY2i+1sWAqBiUd+rWdzk0psBCBKOmzGQDPJPmx" +
            "fgAzhJnX4SDZU917FOOdbdXNcApB82DjAB3ppV8GMyRmnPyV/vOO2v+8NGurnbz7cwR0V7W9VoXVYJY1KK2MKBzo9p1RU5JUmRzb" +
            "REjvnnJeP0AQHHZMjUMU0ABWpkFfLLXNqeHm0uI3+4+HkQDJDFA3V8rw8VLhfj5zPIfxlPSPYcZgqHaCrqz34kpXtTdGcPxMKKAB" +
            "LNVYYYz9yqRgKYh+p56BYKWh3An6sKu21RKZBk0w4noaYI7i57179aJ311YqWSsRT4TYPxj891+fBQmQ9g8CkkniUCDoBEeXnShg" +
            "bdPORggP2tFvtgQX5BldaQb92ZyYPeflzUuZu7SueruKGs6a/AXSPawhzC94d3HaywWh5HVl5ChjERJUlWon6kZHrRO/BNfACZ4/" +
            "JgTABGeOlMG0VAIwws3naZx50A8QqZTW1Fh2om0/rOIHd8rwu3fK8MP1Kj5oR+vEU8hmCRIBcCD7fxgTcJYB6dM/Ek9jMnnWEIAi" +
            "ST9fmnXVLPQFfpL+5KWWVfMpN+SDgVKdXT0MI+8jM2iElQEW9fP14pKRjYI8Vwfnp8kU9c3c9l8L4OXJ+4qecJMNGhB3zO6uhfBJ" +
            "R/W5yUCFRE44L/TkcAHOweAfAC5l7n/Ra+ub8YS7GShg3Rir22arGyH+ToP8QSHiG2SeJ/VClpNFIZJnQJELWwU4XYhM52QzI/In" +
            "iAKoAjQm/1XnUtvVzxEFtaJgEKKAiVEwq9TKkyjluLm0+Kv95zeWV/7xuMs7DdxYXvnus4J/IG3DjllnPejdh1E/a4qbdWPUUD+x" +
            "bFIrtfZ20JXNaFuVDn/M3VxafKP//MbyyieH/YzBtDILwbQyiI56FSApnmzI4/7vx8IAC2bVlurGbtTlOZFLya19ZBihMuV46YL3" +
            "r09L+Uk7ol0Oaep7c2nxj/af31he+Y3RhzM++okYoxnIuuvP8f4Klq7zlMcKAN5YXvntg2UAN5ZXfpsAembVhurGrtraguK6EH4c" +
            "obwY/DR57lrmX7tbxZ/sRe2MU2IyKgiwSU5d8O6VaZFFR3tmt50BYNEYdmNc3Yq6VsGqMZY1wQQDY0IATPBcoIBq3UPevSwXuxT0" +
            "EwaLim7XbHcr6Cf3q/j9+73qJytVXN6JuhUU4RSlaazljR3AjLX/HtNEvF/n26/N2zc+ekrie9T2HicwrSWfL38JgALaVt3+NFbf" +
            "3YIuF2DDwxoZ2fCQVkZO5WTLC3IHyepAKHVNIJTWF0Sw339SHOme2k8HjP3SI47OlNEARLNQqvXCIQSTA5CR3ou0YOZJyoFlnwbO" +
            "WnovAWivq368pnq3Z3bm8v96HBRAMjDzQNafGI+zzDKty4lnwAOge6rdtmqZLg6UupuIuJrAcqnMwwngffJ+yAoRX5BZkYiCPBfm" +
            "OVnU/5o5ZaaRzoOmr4mCunTEBGr9y+WziAIcuCYFoCwxPgFwMPjvv36RSYBn/c0AVIrwqNK1B734o4te3mwCs+OWAVja5lVHbeNh" +
            "1Lsdtb1hj9uDwX//9dMkQH2dstK0qoCuAjpqC0oBfUY2hzGRMwDBNO7EuLUZw50rmXwzVemNQUYSmpk0LmT+9StZtrStthliHDgD" +
            "fTD4779+niSAAdZv6zrod/pmAbXhrxx0mL2xvPLbTy0flVrcirq9pfH+FbheRrbGGTMJNCDTVzL/9Qsu/P5GjFtBrXOWNwACyIns" +
            "vJNzl5y81QBmaBDjaEQEDRJM249i/HQjxtWePl9zwwm+PJgQABM8F9TsczhQo/xi6dn7MAPIlM4Aq0qt11Pb3Kz01nrQjx6U4aOV" +
            "Kt7ZjbrVjVbWrfFObTSVobcew12BSQ62PNnwZMODzSw5vxee8KkmmSJ1+z4aDTTDfkaaVpv4SJLzPQ5K++TBgS1wUPZ71OqpmgX9" +
            "AvRIjoDuxLj3gfU+zIhPJclPnSMcAe/TpDRLWVTxGegyIvOAzyg+E+YeyD1YeKLpwWYuMpUDTQ9peCKXFBgJ0N/YVEKNoCY7SfIA" +
            "adAPnixN3Kw80IpvHwZYZdZ5FOOdFjk/DVzwIg2qyiiGgC8YJJDhUYy371fVB9uqO+E5ZH/2B5NMoHIP5gfItZHRNfROq5yhPk5i" +
            "BACzmC4FT4RDT5z3AtCxrvGoiYK6/MPVZQ+u9po4jCjIMrKRg0UhbOWU6aJPmBGZI51YvwWlRjOyY7rTNnTV7Ln7wrwoUED3zPYe" +
            "lPGz1xt+vcikNY53BgDADNFQ7cb4cK1M8v/TMtC0WoYfzNqWjut82GUQoCN8TjQz0gkHv8FGg+5G3d2owr1enncyQQNjlVEQjvBz" +
            "Tq4tFdm7qyGsdGPslRivu8+N5ZXl0/AAOG5FkxeTxWHYekuEQb916xPKt8OggHXUdjaifdpRe9ikLKSuuqPtg1SKweKid19d9PLW" +
            "ciXLXcReOEPVIQG2RJpXMvf6Re/fyUQKG6OU1Qjtme08VL2zFXW7eg4dbSb4cmJCAExw5kipUVOt25i9ALG/AajLlJlucmlgUQ0a" +
            "zarSsL0T9f5mpXcexXh7o4x3Hla6tqu601XrqeFzwdhJI91MY+/Tyu7cC1xzKSj1ZGpXl5HOgz4nna8zej4Fq86T3gkzB3oHFB4o" +
            "PJl7ouUhzQzIHaVwNJ8y2ZTasQ2ARXBf1gup1cB1UCx1r3lRGCKe6A//UqMCYtTYRn2AHgyQUgaYrFP+4lI4I6n9XQqUpK/MSISM" +
            "dzVJkEN8LswyUDIyywDvycxTMk9kOVA4splBmjk5lQlbGdjwtXt+V+N2W3X3sOA3APFhjGvf7/X+64chfHQty9674NxXG+RClgQC" +
            "DmaUMV34zxqaGoKHPbP1O1X1OyshfNZR7T7PYNGBUoi0UnZyuO25E/WvHSwD+Kys/lLH9G/Whmmnvk59VYh97q2ECCDU7VowAFHQ" +
            "VxTIU0SBq4mCWlGQFaQvhFkBZrkwz8jcg82uWW8rxu1Qt407DdxcWvy3byyv/OentfyThgHoRes9rPTBahnfn3FysRC2MM4Nk7RK" +
            "rb2teLAdbaey0yGc6vonC2qhMuuamdbqhWHHTqbrYyMDXXImHez0MMC6Zr31oKtb0e62xE0LbKw5r5mhoMwsZtlXXyvinb2o25sx" +
            "bo5LRJ5kzX8dlYsnXTSLhwXHhlSjMawCAKhNOwlxhCPrYsRnw7qwzloVlrczf3/OyXUPFDb69lKYsQnMLeXZu8sh/mTPdG/vDFUA" +
            "OZGfc3L5lSz7qSnyYvKBGnF9DFCwakdbXwvxsz3D7oQAneCsMCEAJjhz9KVn0VCldsQDzQoGqXN/6meeeE48nvD2b3qGVIqQXhtV" +
            "DTGatUuzna7aZkdtay/q5o5i5VEV7j2sdG0v6nbXrFNGq5KZ4dldsAMQ26qdNtAFnjRUE/SzxukeLUwyZYJkCkz7AbvUhkpOCOcA" +
            "n0OcJ70nXAY4X5MHjvSO4jyReTBzsMJDckc0MrLpwaYnG470pVq7Y9atJxVfCBxNZljtfpeOpqfM7Q4lDQjQpfppSfuHaR+xbu8I" +
            "iqQ2jz7JpvfrtH0Gek+KweJ2jA87MX6u/Z0B1jPrroZwe091fS3GWxed++6FLLt+TuT6jMiVjJzzQP5Urf4Luctq13pRsmybbSxX" +
            "1e99Upbf3Yzx0XMz/0Palx7IWiIzOTnNEboA7ET9a0A6xnpqtzvRukFfHPXMQXJgEKLg6eOfBx55CFFQqwqckF5hthd1d9zs143l" +
            "lX98mAfAzaXFf7v/+DKRABHQbdVH98r4/mLhvpFTmqO20DQzVTJ0zLYfVvGzjtqujZA5vbG88skAHgAwM6vMYlDrWvL6GWXcFMJ7" +
            "Su6FXvr90gf4YpKga9iMYX01VD8+7+SVhmB2nDIAknBmfs65K68VxU9vhrhe9qy3p9o+ruzvxvLKb5y2B4ADJBfJpp1MT5HNtRA2" +
            "VK3zjIFZTPMXNUsE/yC/kT5El0oPj96YClipWq5HXdtQvX0V9nPe2BirIyOhGSRf9O7d1/Psg/UQH/Y0VtUZ3A8cINMiU69l/u2r" +
            "mf965jgOmQHUar5Nswf3y3C/o7H7PFraTvDlxIQAmOC54H916eIigH8K4J9+gO5ftaeyTAce95/XurEnHg/8vR/lp+prmhmotSO9" +
            "KVBZ8hwIZlYGQy/CymDWC4ZeMOtVhm5pttuJ9nBPbXUnxLXtqFu70To9Rbs07VZqVTBEeyyNP3M8KyhNd6EngtKn786HTdDrwJSs" +
            "zQNS1W4iD5zUz2vioCYQHpMHHnQZ6TPSqyFuxbDW1fhc6rKfB55imZ4mnQ5FwOOj5zjSALXSwCWlASVNohnVYpVaOH0OCmgJaFTd" +
            "2VNtb6iuzsT40SXnrl32/u0F596YIa80RRY80ISZCHmQFHshoIDBDCEF/2v3QvjhB73eP1sL4d6w5lsnDQGQk1mTnMkFrZpMGWnb" +
            "RUPZNttsm3YjPu/q+KLDHj8eefwfRRTUB96JrPthNf83llf+85ct+Af2JdTd1Sre2wx6Z1pkPicOqgAO22QH33u8rUmqQdtRd1bL" +
            "uNo17Y56nX5W0P/U2BFgIYwpkU/kkWVZIrCHCh0VsF3VnXtl9cmrefYog0yN6kVwEBnRvODdW283is2OafduWX3aUTu2nOK0av4F" +
            "oCdcS1zrUuYvL2XZW56c6nQ6/6yr4QE+HxybAhbNosIqA+KgG5aAORgH3Y6VQbeibj2owq23i2y7kP3jd9TT3QiTaSeL13P/syvB" +
            "390z292JunuabQEJoEEUV7175c1G9vMzwstikHF72vRU2w+q8OEj1fXTUuRMMMFhmBAAE5w5/ta1xZ8/+Por2vir37fOX5Z6AphE" +
            "pylfwLpHQB3wMxHVhCUDGlNLvWjq4mazJKFVNVRaB/hR0YlAp1LbqWB7pdp2T7HdNdspo+50zTqdaN2OWq+syYHK0AumvcosREPU" +
            "VBLw3IL+YfCMzN1Tfzr8W88gD564xR2mOqgDUwSz0zRA/EJgWNIgot9Lcv/TB9Usz0QENAIaVGNHtbOpunk3hDvzzn33ivevXXLu" +
            "a/MibxTkrDMTESHNRAao7TxtGACaMZLljtnKvRB+/8Nu93fvh/BpD3iu0n8gnQM56Qqy5cACY0xozSx0o26VaqV+QVpoHoZBiYKT" +
            "wGHGdC9b8N9HZYhb0R6uVPqjC95ey4gpIf0BNVv6l44d1ZqgTrdHJEo81W9ZT7G9GezuttrWWQQbqdG8VUDyQh3xvKWAzlNcKrUZ" +
            "fBEKWCdqd7Wq7j0I4SdNyeeaxAzHIAFICszYEJ5byrOfrmClGuK9qlruaVLAjbrsYdF342+IFPPezV/1/rXrjeIbl5372o7q1k+6" +
            "/AGJ1cM2mcGgsGip7GbQjVrfd+jJwboyGGB7pu2VEG+vV/HDVu7nM6IxzjU8qQBQXPLuK+8U+R/Yjrr9mepHHcOpZNAJIAeyS85d" +
            "+moj/9bVzH89FzZTuunZ22BGsr+8o9VfP3wlACV012z9bhU+3DXbnmT/JzhLTAiACV4IfNoN/wSwoGBQWOhn62t5WlQimlmMBrVk" +
            "fqZmFmMqy9Nadq4KxGimdU1+DGYhKCoFQjQroyEEWBUUVQAqM6tSOzXEYGb17wH7ZXIvv6P9MBhE9nsQT6oOXgJ25CXF4ETO59FX" +
            "BATVvS7Q2VZ9uBHj/TmR98+JXJ7z/so8eXnaucst8kJBzolZQ/oWB4+Jr7PZvWYC0iqgu6X66Z0QfveTXu/3V0O43wU6z5tgIgAh" +
            "6cksAxtMypiR7dkNhh5sJz5nVcMXBX15+mEkwMsITV0c9u724meLmdyPcIWDuQhTTT41VQQqNevFZLpXGtCLhl4EghoqM1QBVvYU" +
            "2/er8MlO1Ed2Cm1qn4IpoMGsMhhtdJKMkmrOPfcrSgZfTgDilurG7V75gwvev5lTWp5H97A/dkAkPeCnhRdez7Ofp0Ec8dsrVbi9" +
            "p9qJdqpmwOi34CuE+Yy4qUuZu/pKnr/zSuZ/es77VzOyVQajJz2fsbkMsABoBIPh6ED2IIh+FwAOpMgwAKVatR505XYVvnPRu7ec" +
            "8CI5nhKDBmkIz7+W+Z/rNIq9ElbeLePtntmJkgCJ7EV20bkL7xT5z75V5L86TXdJzNxRaz8j2V/uPx5GAhBgada+W4XvrVTxdjc+" +
            "X0+bCb58mBAAE7wQ+K3t7t/Dgdr8ujZR1fYDD6sDfABWe4LtKwYOButmSUbbz5nCamfp+k2rn+8npOzJxwlGwGTbvfjQNCGP0UzL" +
            "GMudGLdXRe62QpiaFZk959zieefeWHDu7Wnycm425UmfHCQImtVdI/Ynbp+TIb87Vfyl/vMf7/X+xqDjQm3ACTNnZOyYba7F+JPb" +
            "VfU7t0P44FEI6xVQPe/gvw8SzITeE7mAB7fHwdn2kafFjJN/v35E1e39YU0EwORUGhP9GvUvQvDfR6koV8rw2e/u2t9rCqdhqb1j" +
            "HWD3zWpjXZ6m9f0ztWS1xyoBNVQ903Yndaw5VaR7s8VEbJGjkmR9D4ksdUPhsCyCJRVA525Z3b6ah/enJJ91xDmYkWMSAUJm0yKX" +
            "Xs+zX8zJ5rT0fudOFT/dCmG7MqvshP1w6oy/FMJsStzUee8uX8v8G0tZ9o3zmX+7JZwlmcEMnigywsshRn39CVNMZswV0vHyLB+T" +
            "/blUAimgd0Qm3FeLHbmaEdDNGLZv9fjjV3P3SS7ZVAFMYSxDy+TDMuvk2jtF/i9HIgK931ypwu2O2okQxanTC/MLXi5+Lc++9fVG" +
            "8UfPO3nLw7LjSJMdrf76MxUABglAtRH01se98J2HqmvPs6PNBF9OTAiACU4FhxkxHXj9z28uLf5S//WfvbvyO0ekOI+6sdgzXxx4" +
            "OZlRT9DHzaXFV28sr9x+3uN4njDAYiIDykq16gCdLdXN1RhXC/KTGZHfXRA5P+fchWmR803yXFNkpgBmc5HZjJyiWYE0Id8n6w4G" +
            "/0AiA3681/uP8flTMDWASy02owLBSFWzWAHldox37sf4/eWy/PFajHd3VfdCahn6wpzK+2UvJDVN8vvEyNOKiadbLxIAZpz8+YPL" +
            "+yMzU//N/2e3PWn/dEL4IgX/QFIB7Ebb7fXCR/2gNZndpFruAwR3H48VO0+qswzp3D+TQ60m7avaAHDo7D2QTiCCcI9b1T6Bm0uL" +
            "f+zG8so/OGoZFRA2o67f6va+u+DcZZ/5Vg40hxnHYajNdf2Uk/PXmf3ctHB+3sfvfdYrP3wYwmrbtB3UQn2NGDrJ0DeOrU00XUMk" +
            "nxbOnPPu8hWfvXo1z75+3rs3muScE2Z1e09D6giUe9DXpO3nNrohBeap7IhmgPTLSgBo3ZEk9Mmj1MkBCIZeBeta8o0ZCIbU5nQl" +
            "6t1bZfztWXHnMyevCZCNaA65Dwdk806uvZfnfyQD8++j90/uhfDJjmo7JiXoUETAvmkp4FpOWhedu/Jukf3s14rsD1/y7iseVlgq" +
            "Tj123M8I/qmk7amu3yrDP7tdVh+14+h+HBNMMComBMAEJ46DwX//9WEkwNmOaoIvO24uLb7af/yykwDAfoTQN4MqS7OwC+xtxri+" +
            "JvJZI4RGi2y1RGamReamRS7NiizNiCwVwLlcpOkBZ4DxGZOsCPT6WTCauTp4UUvtqaqguttR3eoBnT2ztY0Qbj1UvbsR48qO6k5p" +
            "Vr4oWf+DqM3ZemshrLbI2y2RhYwsPJE5AAZCoApQayNN78hMAP8s2Wx8jl0NJnjxEQFVRfnrS5f/jV9bXvn7/fdf5KjBDBrMghnM" +
            "RgvzrK6zhufnJec3lxb/WP/xKBLAAHRVu/eq6rPzZfndlnBhzrslZ5aN2lWhj5oMdA3B3KUse6/l3IXLTt68G8KP7lfh7laID7tm" +
            "u6VpFQ3RUqmhPcnLPF6vA10zxAtdBhYNsjXlZPqCdxev+OyNC7l7d07c5UJkxhMF09bV2rmn3/XHu317nsNLAHpmvU2NK03lLAGX" +
            "7gWIalZWtG5UdCPQi0AZTbtKlNHQ3dZ4dz3G+5UNrlqKgG7FuPVxr/z+Ze/enBa51CTmxz5+CRMzP+/k2teK7A9PEfMf9OSffRbi" +
            "R5sxbnRVeyHZ6DyhDD24vettBgGYEa4QKWZE5q95d/2tIv/5NzL3C3Pe/f/bu7cet67rDuD/tfc5JOc+GssyLdOy5NqNY6BJWwQB" +
            "kjgtmrc+9aEokPaRKNCXPvUz9K1oP0Ezr30ICtRA27RpkUtjJwF8SeSLZFuSdeNoqLlfSZ6z91qrD4dHoiWNLM1FnBmtH0DxohG5" +
            "SY4IrnXWXuuFBFrtj7Pcy3olV9mcC/H8pV723irL8pOYYGDMvSwBYIx5KjRb7RsW/D9YPxkgAMAAR5GwDXTXgPWEaLEYEUm1KtHo" +
            "KNHEKNHYqHNjI86NV4nGq8DE76N23/3eZj4vquqA1BONQhU5sN5TXe6qrndV1zdiXNpU3eqobndFNjItmnHKwBe2w0RRjBe7FcJy" +
            "h+XnH7rs/Ci52oh3lRpRtUqo1pwbqRKNVIHxmnOTNaITNeemao4mUlB13N9fecxFCeihe77m8PhBo/5n5XlzIAlwSKkWycUI7K3t" +
            "u4MicS4daFCqANBstf/jUSoAgKIXwFrk1c972cVp75+vOTc5SjTTr+PeYxIARERUgY5Med8YI5qZSZKz5yqyuBTjtZUY59ZZVruq" +
            "W5loJ6jmoehlpMXzQzkO1juQSwnpiHO1CefGJhN/csa7xmTiT485f3KMaLri3USRvIBDccT/3piWnJJPibzb4ZlFaFjmePPtrDc7" +
            "EmhcoYiqwgplgPvrY0W5rUTLyxwV2bbKek/ksSb+ZIp8Icr81Ty+P+PdS88lfsIrkvs3KTymIgngJ7yrv1JJvz3jfeOFyB/czMOF" +
            "hRjn1llXe9BuVARWES6aOhMISACfOEcpKB0h1Kacm3w2cc+frqRfqXv/2jOJPzfu6FkHVPYc/Cs0AJ3FKJc+6eZvtSLf6Klm9qFv" +
            "hsESAMaYp4YF/4+mHDXJgARVJtUMQIeAVQ94T+QTIu+J0gRIHVB5t51V/r5+8k5k+48LKzUF/k0A6TftcP37Drlqt6eaBSAEkTyo" +
            "RgH4TjnzIQ+EGdCeaO+2xNtLhEUHcokj8iDvgeJESByo4glpClSrzlVGyVVHHFVqRK/91YnJT8r7+4fFlVqusnTYn7cZrmar/ebs" +
            "0Qj+ARRHfWPxf3sPVTzF8J8ElD6ocdyjBP+lAITFyO0rvfy9MeemT1fS36uqjn3JOPtHXykRedXEOxpPnRudVP/sycS9HLSSd1W3" +
            "Oiy3t0UXesIbuWroJ/3ggCQh8olzlRSoVggjFefGaqDxmqfJEXKTFUfjDqi6ohLC9de80+cFUfH5nBQTfe/PvyigHdXNz2N+0YGo" +
            "X2qhd/cv6WB/pXv+afEZ/bjvqxRVAFtXsvziycSdmfR0ety5UwP3u3sEJVWqeZp6ziVfmXKucS7131xkvrwQ+PKayPym6Oo2Sycr" +
            "+kJ5T6iMEo2MeT8y4Whi2ruZE849fyJxZ6acf6FKNOUcKm4/YiWFRkLYiHLrchZ/dSUPFzZYtuIhrHAzTwdLADwiO3L46Jqt9i8e" +
            "1gPAGHN0DOxdVaA4Uk2q1N9vSv0/CAD9TatNnujOvlXcDeih/RH3SgRVlbIM9igE/A/ST5IwK5igyPgLM+7LkKJ8fZwngi+OyFEC" +
            "8r+ZX/QeSJTguiLzmWg8ci+CeeL2I/jv7wv3ZVRYHuUFgNlG/flmqz2/18foU1YNUhw93t1aCeoIVDTc3FvneAW0J9Jt5fnnow4T" +
            "VefGTyX+dxPV6n4mAQB4p0qOaCRxfhSqGCdS8XpGFQIqjkAXSdFycwSpIwiVcXeR7fDlef+5P/LzJ4CS/oSSnaovih4Amg3+7UF/" +
            "BgUgLDMvXMny9056d/Zshb5bAapKtPcmeP3R0Qm0NuapOkp+esa7s+cq6R91RZe2WOY6ImsCwBFqVXJTI0TP1jyNV4hqKch7qHeO" +
            "PIE87VdraIUKgbuMlWt5/O3FXvb+YuSlYJNfzBBZAuAR2N7hx2dBvzHH171JgRIDiHe/NH3he+fdC8cvzNW753rPTSWOqiDVgHuS" +
            "A+XPWxMo84RQCoxMJP50AqpFaG8z8q0c6Mw26nVg/5IACkgABVGKuL8h5qMvGOQSoErF6Lk9iQCvM29dzfJPaj4ZT6kyMuP9S141" +
            "3a8kAAB8YcIAERKA4KhWXBucpHKn/l2paB+i/aZ8e/k8UAcgoWJywkN/cA8Pshva759yPY9XJ13+1phzz9cT/5pTONA+HA2nu0lp" +
            "KqrV0pQwNkpu6oR3DVEtG8oqESUeqDhC0n9P+nmZYprUnrcmoLhHEChTdOZC/PijXvbWfIw38qI/jjFDs6ds6tOiDPot+Ddm92Yb" +
            "9VeHvQZz8PTuSQcuG3yx8aL0x7j1T/YSmSfCA8lEkpz+Wq32/W+Njfzt12q1708kyWkPJGXQv08VACpQCaqBVXLdQ6kzEXxCVHPF" +
            "qLo9R+kBCMuRlz/r9c5fyvJfrjDfZFCuB5+cVBRNUcv99FGLBnARX9hvv7fgH/1EgiNKcAi/5weAV1k2PsvC+Yu9/H9XWG5KkT/e" +
            "vwxMnxZJBSYqRiNWHI32T2MpodrvklhOPLjzHmB/PpMJgA+K3u0QP/uo1/vptRAvdUS79plvhu3QfTAcVhb8G7N7ZfBvSQBjjBkq" +
            "SoGRE4k/ezJJXjuR+LNpMRKPgH0L/ov9MaoaVEIO9PbSB6DYI48RRzvOqn9sAQiLIS580u2991mW/2Il8s0I5Nq3X4+zA93htG8I" +
            "0KToSVKOXzxU+v0YFj/u5b+6kIcfr7HcjIpM9UAC4zLxslNyZf/fA4WDqs9Ft+fy+OH5bvajS1n4YJNlI/Z7PxgzTJYAMMYcuGar" +
            "fWnw3JhBBDgHpL5oKJg+aN63McfNbKP+7fL0JB/3Sf1/U0BzRc6qXexy1Fl/JF5SJTeaEiU7dbXfxdqQq+YLId6+2O29+2mW/Wwp" +
            "xMu56rYSyRNIAhyYMsj1RHfe29lG/S+Gu6r7ZUDejnHufLf3s4+y8J9LkT/NFZuiR3wsnsIpSLuia9dD/PX73d6bF7L8nWWWFRv5" +
            "Zw4L+5JljHkiLPg3O3joEUljhmW2Uf/eAd73tx92/ajrH3LVoMq5aE9Ud1sB4AhIE0ItBXnax436RYJC88UQFz7u9t75sNv7cSuP" +
            "H3RYVgQUVPUoJgKIFEQgOKKEiOifG/U/Bw5fEkAB7SmyuTzefK/b+/kHvfxH84E/7ImuChCPXJF8kXnRqOiuRLn6SR7/+51O780L" +
            "WXh/OcqyBf/3m23UXxn2Gp5WlgAwxhgzNA/bkzzstZmnVxn8H2QS4LhTqAbVGFUz1Tul6IOnnRCK76eegMQTqgnRaOoodfuZAUAR" +
            "sAXVfDnG5U+z/IPz3e7/XMnzX6/GeDMoulJUA+zjIx6MYsSKOgVJgHY2mdtbzKsRyn/dav8rADRb7R8Od5X3Y0AzRdYO8db5Xvbr" +
            "33az/7qex3e2WBcYFEmPTJwiDGQd1qW5EN//IMvffKfT+/dP8/DxCst6sLL/+5TBvyUBhsO+YJk9m23U/6C83Gy1fzPMtRhjjpw7" +
            "FQAz3r/iiBOrADDD1my1fzLbqH+v2Wr/ZNhrOaqKbnfKDGWCegKl/b9SFI0wWRUiQBQoQ1UG9oA7JXKAOgGQqwZVPGSo3e4pgKCI" +
            "65E3ctVLmyJra5XK3JlK+vVnfHJuxNNMokgJus/ph71TLUYGihJHlU5H4tJiiJ+1svDx1Tz/tBu5I4AcxuC/JEUSIF+IvJhJ/v6m" +
            "8OqmVlfPpcm3Tnj3YgrUFMX4xGGv9R5EAIlCcsX2BvPcrcAXLmX5O9cif7bCvNwTzXkP/S+Os2arfXm2UX+l2WpfHvZankaWADB7" +
            "Mhj8l9ctCWDM02m2UX+9vNxstS886r+zHgDmMDrI4L/Zav9ysOy/2Wr/8qAea5giwB3RrY5qJ4hof2sAMzSPonlQZAHaCSqdqNqJ" +
            "gl4AMobmUZEHlRhV44bI+kqMtyMLH1QUyAB3WLq3ROe2WDcWY7x1tlJ9/bnUf2XG+xdrjiadaoUAB6KhDThRVQURBGABYhDtbDEv" +
            "LMX4+e0Yr7RDvL4U49IWc+eozJrv94sIK8xrmcon66obG1JZfDVN3jiV+K/WnJtwqk4JAoWU4/6GoBjjqIASNCiyjsjaQuDProT4" +
            "q0tZ+GiJeX5bZDsq2Lr9P5wF/8NjCQBjjDF7Nhj8l9cfJwlgzNPmuAb9JQV4m2Xjcpa/txz5JgAKQGDVmItyUIm5IgQoi2oUIKqC" +
            "uWgfEEWLru0MMEM5Y8njAR9NFUByVVmNca2j0l2NsvRc6i83KpVXTyX+1Wnvz1SJJjyo6qCe6E7TvQM/ytvvYs8RFFk0z0RW10Xa" +
            "q8ytpRCvz4fYWou82lHpBtF4FI88M8Dbop2beby+LbqxFOLcq9XKN8+k/ptTztVTRxUQlIqw+smlAYqAHwAJq0aGxi5jfSnypRsh" +
            "vn81DxfnI99cZ9kIqmEvUy+MeRIsAWCMMQNmG/XvNFvtt4e9DmOMOcoEQFcku5aHmy2K8/0oWRSqohBVVUbRK+Ce8W/37rrX/v09" +
            "saOpDEiXpRdYFjeE12+HeOtUmnzyXJqefca7MzNJem7U0akUqDi4lIpkwG4SAQ8KYcuNDv2t/cpCxEF0uyeyti26usm8tMp8ox3j" +
            "jaUYlzqsmx2RXlTlfqLgyGJARDVbDHFpW2R7geVWK/EXX66kf3gq9a+NOZqskBtPCCkBqVOQFqmA/ajKIODORg/tv6FBgBhFs57q" +
            "6iZze5nlWjvEq/NRri9Gbq8Lr3dFMznir715elgCwOxJs9X+jfUAMMfFbKP+nfLckgDGmOOk3GozuM1m8DYBou7zkUsGpCOSEZAD" +
            "d6KzOzHSYQ6WFNAARGbhjCVfF1mby0Nryvupk0moz6TJ6RnvGpPenxkhN5MSvAMcESUOOrhNoExoOLobYBIBHgqHoooADqSiEJBy" +
            "FA2sCBEIQbXTUd7cZG4tR7m6GOOtlRhXt0U2eqrdXCRw0Uvh2Bx1VgABiJss212RG2vMyzcjX3ou8Y0X0uSVk97/zpSjZ8e8O1UB" +
            "xhNHFQdUAAAEKX+PqWiR4HC38aTq3V+78v0pju0XbxhBASFlFmQB0ukIVrdEltaZ51cE1xZDuL4Ypb3CsrZdVFsEBsTK/c1RYgkA" +
            "s2cW9Jvjotlqv23B/+40W+0Lu+0BYIw5cJQCI9OJf+lE4l9KgRECfL8B50sBur0W+XoOdLDPgUw/yjqywZEUDQtjZOEekG2wrC9E" +
            "vl3Lss+mfDI54d30hKPpySR5ZtzRqVHnTlWIxh0IIGUCST/RkhTJF0qcU+fUVQAkIIAVLJA8qnYylfUO61pHdHlLeHmDZXWNeX2T" +
            "ebOnutlTdHPhyArWLwa0R8Zso/6NZqv97pf9XLElA7LKsrEl0rnNPH8lD59Oe3filPenTqXJmWlHp6e9f3HcUSMhVDz19wYQJU4V" +
            "DuT7+/a9I7hiUiJUoZEVDCiLgpk0siIE1V5PZXOLdX5NpLXC3FqMcnsl8tq26kam2s1EstDf438UX39jDlc7U2PMoTfbqH+12Wpf" +
            "HPY6nmazjfrLzVb782GvYz94oHIqSV7/zvjo3z3j/SvLzJff3ur800KMF7h/1NAYszceSKeT5OzXa9W/PJUkr08XSYBaAHprka8v" +
            "xHjhfC/7l7UYr/ERaRw3LP1DyUQAJUQ+cZRUQGnNUa3qqJaCRhKi6ohzSYWQJkRJ6lwlBVVcUbbu+kEjiUJYNQbVPECzoNrriXYz" +
            "kV5PtZuJZplqlqmEKCr9EvMjHXTONurfKC8/ShJgkOs34UsJvupcdZRodNy58enETU8QzYw5NzXh3TMjRCcSR+NOVYlIPeC8UjV1" +
            "GPVENVG4CM1y0U6AbvZEVzuK1Q7LekdlY0t1a5t1fVtka1t0u6uS5VLs7S9f/yP7BhgDqwAw5omabdT/pLzcbLV/Osy17MZso/7V" +
            "8vxhSYDZRv1Py8vNVvtHT2JtT4vZRv3l8vy4JAGMMQeOEqA26f0Lk96/kAA1Alx5W091PQFqsANDX2qgokFFVXLW2AV6m4wtIpAD" +
            "OaIiOeBAjgBygHMEX8wR1LtbIYpadSlPCgirsqiqQEX0TrB5bALOZqv97qNWANyrX2bPouCcJWwBnRXilXl2txIgqYDSqqOaA6pU" +
            "TJZBxTmqELwnSjyQKOCjqmSqIRMNEYis6MVi8kSI0MBAZFGOqsx3X//j8hYYYwkA83CzjfobzVb7rWGv4zgYDP7L60ctCdBstS8+" +
            "TvBfXrckwP5pttqfW/BvjHlMGoHeBvNclWhi0rsXE6JqVM02WG5uMM9FoAcLch5LGcj3m8X1I3tlUiDv943v+7LEig7e38DlY2k3" +
            "wf+ggSQMc5EMiGVlhuPitdai5wI8UZGFAREVbQGKWYKqzHejesHd+9TB99WY48gSAGZHs436G+W5JQFMycr/h8+Cf2PM42AgbsZ4" +
            "68Oe/vCET86eqyR/POrcyY7I0tU8/nyV47XNyLcYiMNe63GgAH7QqH+3vN5stf9vWGsZVsJ4tlH/Xnm52Wr/5CAfa6BCQvnuzQwU" +
            "syUHUirltIBjnWAx5stYAsDsqNlqv2XBvzHmoAyjK7kxTykNQHcl8pVNllsrHK8koFqE9rZYbgfVrhTBv8VFezDbqJ/b4fY/GkYS" +
            "YFhbxgaD//L6QScBdvKgkZLGPO3csBdgDjcL/vfPveX+uyn/nx04onBY3Vvub+X/ZgdUdiB/UFfy8jbYnmRj9oUCwkCeqW6uRL66" +
            "GOPFlchXM9VNBvLjmmybbdTfKE8H/Dj3Bv83D/LxHkUZ9FvVmDFmkH2xMuaImP1iOeEvhrkWY/bKupIbYw7ag4L+gzqwscPR/xcH" +
            "Hndo2wCetHsrAICD3wZgjHl0VgFgzBFRBv0W/Jtj4qFdycvbYIlqY8wR9zQF/8D9wb4F/8YcLtYDwJgjxIJ/c4xYV3JjzLHRbLWv" +
            "DlYBNFvtqwCuDnFJQ2VBvzGHlx1ZMcYYMwxUAUanEn9mp67k65Fv5EAHlgQwxuzS4DYA62tkjDGWADDGGDMk/Y7/SUo0Mu7dcw/q" +
            "Sn5cG5MZY4wxxgyDJQCMMcYMFQGOAF8OaFaALfA3xhhjjDHGGGOMMcYYY4wxxhhjjDHGGGOMMcYYY4wxxhhjjDHGGGOMMcYYY4wx" +
            "xhhjjDHGGGOMMcYYY4wxxhhjjDHGGGOMMcYYY4wxxhhjjDHGGGOMMcYYY4wxxhhjjDHGGGOMMcYYY4wxxhhjjDHGGGOMMcYYY4wx" +
            "xhhjjDHGGGOMMcYYY4wxxhhjjDHGGGOMMcYYY4wxxhhjDoX/B+Xqa8hRyQOlAAAAAElFTkSuQmCC";

        private const string ExtinguisherLabelPngBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAYAAAAKACAIAAAAaTTh1AABoUUlEQVR4nO3dd3wT5R8H8CdJ06Qr3XsPKGWV1Za9QfYWEBAZCoKg" +
            "oCgi/FAQVBRkg6KCiCh7tECB0pbVFigb2jIKlO490ybN/P1xeIQ0SZO7JE/Sft8vXrwuN57nyTX55O65xZCI+AgAAHBg4m4AAKD5" +
            "ggACAGADAQQAwAYCCACADQQQAAAbCCAAADYQQAAAbCzUTTjjF2LMdgAAmrBh2Zkqx8MWEAAAGwggAAA2EEAAAGwggAAA2EAAAQCw" +
            "gQACAGADAQQAwAYCCACADQQQAAAbCCAAADYQQAAAbCCAAADYQAABALCBAAIAYAMBBADARu39gHSl7n4fAICmR1/3C4MtIAAANhBA" +
            "AABsIIAAANhAAAEAsIEAAgBgAwEEAMAGAggAgA0EEAAAGwggAAA2ejsTWjN4zioA5sU41zbAFhAAABsIIAAANhBAAABsjNQHpAiu" +
            "mwfANBm/rxa2gAAA2EAAAQCwgQACAGADAQQAwAYCCACADQQQAAAbCCAAADYQQAAAbCCAAADYQAABALCBAAIAYAMBBADABgIIAIAN" +
            "BBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEEAMAGAggAgA0EEAAAGwggAAA2EEAAAGwggAAA2EAAAQCwgQACAGADAQQA" +
            "wAYCCACADQQQAAAbCCAAADYQQAAAbCCAAADYQAABALCBAAIAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsLHA" +
            "3QAATI5cIim7dr0i9Vb1w7S63Lz6wkJJnUAuFjM5HAtbW66nh7W/n337ds5dI+3bt0MMBu72mjGzDKCHy/6Xvf9f+uU4dunc7dhB" +
            "xTGll6/emDZD5cxMNrvH6RN2rUK1Kbn8Rur1iVPlMlnDSQwmM+rgfqeoiJRxkypu3tK91dpquWRxyMcfkS81rLSwr5cHzp6pcpLm" +
            "Ve3cLSrq4P5GW5I8enzlnXsNxyutfyOvEJX4TzOz/vgzP+a0pKam4VSpQCAVCOpLSqruPyiIOY0Q4nq4+0yc4D99KsfNTfuWaP8B" +
            "ZliwWFbWFjbWbHt7m+Ag25Bgh47hLr16Mi0tta/OlJllABmOS++eftOmZP/9T8NJMrH43uLPe8QcY1g0stKkdYL7ny1VmT4IoYBZ" +
            "7zlFReihrSagLOV6yaUrrn164W6IHtSXlj7+/qfcI8eQXK79UsLCoswt21/s+iNw7vshC+YxORz9tkoukUpqaiQ1NcLCoprHT4iR" +
            "FrY2HkPeavHZJ1be3vqtzvigD0hZ2Ipl1n6+KidVp6U/3byt0RIy1v5Q9zJb5STb4ODQpUtotc/EPFm3XqdvrGkqvXL1yqDhuYeP" +
            "UnsvUqEwc/O2pJHj+M+e6b1tDUn4tblHjl3qO/jFH3uMUJ1BQQApY1lbhW/8icFUvWaebd9Z9eChhsXLkpJVbkAhhBgWrPYbf9T7" +
            "jyReVQ/TCk6dwd0KWvKOHk99b7aorIxmOTWPHqeMnVR5+64+GtU4WX19xqq1mVt3GKc6A4EAUsExokvA+6r7ROQS6b1FS2Qikcqp" +
            "Ej7//pIv1f2KBs//0KFDuN5aaTKerN8ol0hxt4Kiwthz9z9bqq/2iysrb7w7k//kqV5K08bTDZs0/yKaOAgg1UK/+My2RYjKSfyn" +
            "mU9++lnlpPRv1gjy8lVO4rUJa7Food7aZ0pqX2TlHDqMuxVU8J88vffJZ+p66xBCls7OQXPf73b88IBbKUMy0/ulXI7Yt8dn4gQW" +
            "l6tuEUlNzc2ZH0j4tYZpsjK5TPboux+NU5chNLVOaA0HdHTCtLQM37Q+efR4lb+NL37b7f7WIMcunRVHFick5h46oro0Njt843ql" +
            "3mulA3AN1WW9vNh7gMpJXA/3/jeSNC9uTJmbtnqPG6Pha6kNI68QuVR695NPpUKhuhk8hg1p+/0aS0cHcoyVt5eVt5drn17B8+bc" +
            "/fhTdZsedTm5Gd+ubbfuO53aQ1D8AMslUnFVVXVGRu6ho/knotUtUn7turiyku3goG4GUwZbQGrZt2sbsmC+yklymezep19IBQJy" +
            "jLiy8sEXy9UV1eKzT7Q8fm+mhIVFL/f8hbsVusk9eKQ6LUPdVM+Rwzvt3KqYPopsgoOiDv5tF9ZKQ+E1GY9otpBhwbJ0dnLp2aPD" +
            "lp/Dvlb76ZJLpWUp12nWhQsEkCYhH39k37aNykl1WS8ffbeOfJn2v1X1xcUq53To1CFo7gcGaZ8pebbjV3F1Ne5WaEsuk2Vu26lu" +
            "qk1wUPjGnzSfYWhha9tl9y51G31ymSxzy3a6rVQQMPM9a38/dVOFhYV6rMuYIIA0YVhYhG9ar+6kr5d/7S9LSkYIFZ45m38yRuU8" +
            "LCur8J9/YrBYBmylaRBXVT3fuQt3K7RVcvGSIDdX3dRWX36uzZl+Vt5egR/MUje18FxcfUkJxfY1wGAynXt0UzdVVFaur4qMDAKo" +
            "EbYtW7T8bJHqaXL5/SVf1mW9fLh8pbrFQ7/83CYo0EBtMzVZu/fq8StnUIWnYtVNsg7wd39rkJblBLw/i2Gh+tdFLpEUnYuj0jg1" +
            "uO7u6iapO2vE9Jlru40pcO77jp07qZwkyMu/OmyUut8f5+7dAma8a8imYcO0tFTqg0cISQWCTC1O1DQFxYmX1E3yHD5U+3IsHR2c" +
            "u6vdMClRXwsV6k+SZDs66rMiI4IAahyDyQzf+BPL2krlVHUHXC1sbdtv+KEJX6kY+qWKU7qz/zlYl51j/MbopC4nV8Nph659++hU" +
            "mlv/vuomVd69r1NRmgkK1Hb08FqH6bEiY4IA0op1gH+rZUt1WqT118ubwKU6GjhFRrg2+O7JJZIn6zfiaI4OatLVHvxCCNm1aqlT" +
            "aXahauevLympLy3VqTR15DJZ2dVklZPY9vYOHdrrpRbja2rnAWWsWpuxaq02c9oEB/VJPK99yf7Tpxadiyu9qtXJJm4D+vtMelv7" +
            "ws1U6BeflSReUto1yD8ZE/ThB6b8myzIy1M3iePmxra316k0W/UBhBAS5uVzXFx0KlClF7/tVtdsn0kTzPf6HtgC0hqD0X79DxZ2" +
            "do3OaOno0O5HrULQ3PFah3mNGqE8Vi5//OMGHM3RVn2R2p5yS2cnXUuz1Nj/IixSfXKGNuRSqai8ovRq0t2Fix+t/UHlPFwP9xaf" +
            "LKBcBXZNbQvIoLhenq2/WXH/s0b2xdqsWcVxdTVOk7BruWRxwelYuUSiOLIk4WL5jVSnSBO964hEUKdukoWNja6lMVgslpWV4lmp" +
            "iqR1autSSftNeISQpaNDxN4/tPlRNFmwBaQbu1ahmvuVGSyWbcsWRmsPdtb+fr6TJzYc//iH9cZvjJbUXUuMEKJ2NQnLSu1SGuqi" +
            "ybFzpx6nT2g4G9ssQADpQCYS3Vv8ueZbxsil0nuLlihtETRtLRYtYFkpHyKsuHmrOD4BS3sapeEkQw2XhmkgFahdSv+3LmQwnLt3" +
            "6/Tr9m7HD1n5+Oi5cKODANLBk59+1uZOC1ret6zJ4Li5Bcx8r+H4x+s2aLjQHCMLK2t1kyS1Ol/FLpdK1e1/IYRY1mrrokxSWyur" +
            "r9d7sVg0tT4gfV0N31DFzVsvftut5czPtu90HzTAvn07Q7TEBAXNn5O9/19xVZXiyJpHj/NPxHiPG42rVepYuqk9LCUu1/maBlFF" +
            "hYapHDd99wbK5VX37t/9+NPCM2fDt/xM8w4E2MEWkFakAsG9T7/Q/vdcLpHeW/x5k/mZahSbxwuap+KC26cbNprg3qiG87OERcW6" +
            "XlKreaPYyttLp9K0V3j2/J35H5vmNqb2IIC08mjtD3VZL3VahP8087Ga+5Y1SQGzZjR8MkRdTm7233p4fol+aT5HqebRY51K0zA/" +
            "x8VF1+OhYV8vH5adOSw7c9DD2z3PxrRcsljDmQHFFxLM6AJglSCAGleWlPxyn+rbPDPZ7DZrVqm7FDDr9z0VqTcN2TQTwuJyW3yi" +
            "4qE3mVu2S+vUdpFgYe3nq+FbXXLxsk6labjgy57GCcpsHo/XOizk4496x5/jtVGbmE83bql9/oJyLdhBADVC822eQxYt9J8+NXDu" +
            "+yqnvrpvmYl9/QzH953J1gH+SiPrS0vJ58mYDg0XfBWeVnuhfEPiysrSJNVXSCCE3PrpdlmZSpZOjl12/8bm8VROlYlEGd9+T78W" +
            "XCCAGpH+9bfqbvNsH94+eP5chFDLzxapuyCo7mV2hppzWJsehgVL7a1LTIznyGHqJtW+yNL+Nhovftut7ob2DAuW9rf10Izr6aHy" +
            "0l9CcXyCQR/oaFAQQJoUxyfkHj6qchKTwwnf9OpOY0xLy/BNG9Q9sDD7739Kr1w1YCtNideoERr2F0yHa98+GrqiH/3wkzYnEAry" +
            "8l/8rvbJXO6DB+n0uFTNfCdP0nBjqScbNuurIiODAFJLVKHpNs+hX3xmGxxMvuS1CWux+GPVs8rl9z9fpvJRv00QgxH6+We4G9E4" +
            "BpMZslD1Db8RQrXPnjd6xqmEX3tr9lx1ZwAxmMxGHwOtE4YFS0OBZUnJZtrbCAGkVtryleru7+cUGREwe4bSyOD5cx06qn7slzC/" +
            "IP3rb/XbPJPl2r+vyV4Fpshn0gQNG2sFMadvz1sorqxUObX22fPrk6dVq7+th8+kCXq/H4DX6JFNbyOoqZ2IqNO1fAihiL92u/bt" +
            "3XB8wakz6h74ybK2ar9hXcMjXwwWK3zj+qtDRqo8nT/3yDH3oW+5D1L9VJkmJvTLJSnjJuFuRSMYLFaHzT9fHT5G3elahWfOll9P" +
            "9Xl7nMeQt6z8fNj29qKSUv6zZ/nRpwtOxmi4aMPa1yfsf2q3nek0OOTjj+4tUt0ZVJacYsoXAKsDW0Aq1JeUpKm/zXPY8i/VPZ/A" +
            "JigwdNkX6hZ8uHS5qKKSfvNMn2OXzm4D+uNuReNsW7bosHmDhquLRWVlz3/5LXnMhPhOXc8GhyV07XVj6ozcg4c1pI+FnV2XPb9Z" +
            "2Op8Vb02NG8EPf15iyEqNSgIIBUeqE8Kl149/d6dqmHZgBnvqrtJcH1padpX/6PfPLMQuvQzs7hTusewIeE//6juxvK6YtvbR+7b" +
            "Y7jbIRAbQeqmliWnlF9PNVDVBmIGHxEjyz10pPiC6su4Lezs2v/U2DkXDEb4zz+qu0VLwenY/OhTNFtoFuxahXqOHom7FVrxHj82" +
            "4s8/LJ2daZZjF9qy24lDDp066KNRajWyEbTRzHqCIIDeIMwvSP9mjbqprb9ZwfXybLQQrpdn61Vqt3TSVnyj7hGGTUzLJYvVnZpg" +
            "alx69+wVd9p7/FhqDxFgcbkhH3/U49RxxQOjBtLYRtC18ms3DN0GPYIAUiCX31/ypYTPVznRbWB/n7fHa1mSz4Rx6k5CE1dWPli6" +
            "gmILzYq1r4/f1Mm4W6EtjotL+Mafesed8Z0ySft7DHI93EMWzu97NaHlksVGuzFzU9oIYkhEqr9vZ/xCdCpoWHamhqmKpWmeEwDs" +
            "ZGJx+bXrFam3qh6mCXJyhUXF0ro6uUTCtLRk2dhYeXpY+/vZt2/n1C3KIbx9U3rykvbfU33lg3lsIQNgTEw226VXT5dePXE3pOmD" +
            "XTAAADYQQAAAbCCAAADYQAABALCBAAIAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEEAMAGAggA" +
            "gA0EEAAAGwggAAA2EEAAAGwggAAA2EAAAQCwgQACAGADAQQAwAYCCACADQQQAAAbCCAAADYQQAAAbCCAAADYQAABALCBAAIAYAMB" +
            "BADABgIIAICNhfGrPOMXYvxKAQAmCLaAAADYQAABALCBAAIAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEA" +
            "AgBgAwEEAMAGAggAgA0EEAAAGwggAAA2EEBAK5ZOToPu3h1ZUNAnIYHj4oK7OaCJwHBDMmCOwjds4Lq7V6elpUycKCovx90c0ETA" +
            "FhBonN/UqR5DhlTdv588YQKkD9Aj2AICjcvevz97/37crQBNEGwBAQCwMbMtoBG5uQwWS2mkVCgUlZZW3r+fd/RowZkzKhd07dvX" +
            "a9Qop4gIjpsby8pKUl1d+/JlWUpK9j//1D5/rrmixF69+JmZ5KSov/92GzCAGE77+uvnu3Y1XDxg5sx2331HDJdcvnxt0iQ6jdHM" +
            "tU+fV6W5u7OsrMRVVXXZ2dTemvugQZF//UUM8589S+zZs9FFlP4ij3/88cnGjUo1hq9f7zd1KvmyNisroVs3bdpDsAkK8ps82alr" +
            "V5uAALaDg0woFJWXC/Lyyq5fL75woeL2beUVoqfVy+bxAmbOdB840LZFCwtbW6lQKOHzxRUVtS9f1mVnZ27dWl9Som49NHRp4MDq" +
            "tDQTeWumw8wCSCUWl2vl42Pl4+M5bFhxQsLN2bOlQiE51crbu/Mvvzh26aK4iKWzs6Wzs2OnTsHz5mXt3p2+erVMLNayupxDh8gA" +
            "8nn7bZUB5DN+PDmce+iQgRrD9fTs/MsvTpGRiiM5Li4cF5dXpe3Zk75qlfZvjT7/6dMzt21TrJFtb++tsDZ0wrK2brtmjd/kyYjB" +
            "IEcy2WwLOztrf3/n7t2dunRJmTiRnKTH1WvXsmXXgwe5Hh7kGAsbGwsbG667u12rVgihnIMHFQPIjN6aSTHjACJ+LZmWlk5RUR03" +
            "b+Z6eiKE3Pr3b/311w+WLSPmsfL27hUby3F1RQghuTxz+/asvXvri4t5YWGtvvrKtXdvBpMZ+P771v7+qTNmyGUybeotPHtWXF3N" +
            "5vEQQvZt29q1bFnz5IniDDYBAY6dOxPDktpacqNMv43henr2io3lurtrKm32bGtf39SZM7V8a/RxPTw8hg3LP3mSHOM3dSqLy6VQ" +
            "lIWtbffjx+3btiVeVt679/innypSU2VisU1QkPfo0YGzZyvOr8fVy2AyO+/aRaSPqLz83pIl5deuSQUCm6Agz2HDAmbMsHR21rC4" +
            "yu04E3lrpsbs+4BkIlHplStpq1aRY3wnTyY/8Z127nz1Z0Po8YYNGWvXCnJzZSJR5b17N6ZNq7xzh5jkPmhQ0Ny52teo+AVr+POu" +
            "OKYgJkYqEBiiMZ127HiVPppLGzw48IMPtHxreqH45WEwmQEzZlArJ3zDBvIrWpqUlDRqVHF8vLi6WioQVKelZXz3XWLv3hX/vU2k" +
            "19Xr2LmzXWgoMZy5dWthbKyookIqFFanpz9ev/5CRMTzX39FNL7nGN+aqTH7ACKU37hBDrO4XOuAAISQa+/eThERxEhRRUXmtm2K" +
            "i8jE4ozvvydfhixYwORwtKwuR2GvymfcOMWt6FdjGsyp38a49Orl3LWrDqVZWmrxtmiRCoWSmhqEkFNEBK9NG2Kk++DB1r6+CKH6" +
            "4mKdSnMID/caNYoYlkskdxctkolESvMI8vIe/fc29bt6bUNePztTwucrTZUKBGnffFOdkaHD+1GA962ZmiYSQIw3IwDJ5QghjyFD" +
            "yBEliYmy+nqlpcqSksTV1cSwpZOTUmeKBhU3b5J9flY+Ps5RUeQkx06dbIKCiOG6nJyya9eIYf02RqfSOC4uSn0HhiATibIPHCCG" +
            "yY0gciDrv75tLXmPHUsOl1y+LMjN1Ty/flev4l5MyIIF5PdfL/C+NVPTRAJIcaVLhcK6ly8RQg4dOpAjVf5eyWWymsePyZeK8zfq" +
            "jY2gCRPIYcX9r9zDh4ko1HtjdC3NsWNHDaXpS9aePcT79Rk3ztLR0a5lS5eePRFCUoEg599/dSqK7ERDCDU8GNSQfldv5d275LC1" +
            "v3+P6OgBN2502r496IMPyI07yvC+NVNjxp3QBKITuvXKleSYnAMHiKNgij2FoooKlYuLFcbrdIlT7pEjrZYuJXa+PEeOfPDVVzKR" +
            "iGFh4T169Ot5Dh8mh/XbGMWp2pSmudNUX2pfvChOSHAbMIDJ4fhNnUrsfCGEco8cEVdV6VQU2eWBtNt90+/qrXn8OD8mxmvkSHKM" +
            "ta+vta+v97hxCCH+s2ePf/wxPzpa3eL9rlxRGlOempr0324X3rdmasw4gBr+mRFCxYmJ6atXv3qhtF+mkuI8/22taEOQl1ealET8" +
            "wrN5PPeBAwvOnHHr25f8uJTfuFGblaW6In03ptHSmGw23dK08+KPP4hzFAJmzrR0cHg1cvdunQvSZnXpOr8uq/fOwoX1xcUB773H" +
            "sFD+jtgGB3f+9Veuu/vz337TrZENm6Gv+fX7yTGiprALJhOJBHl5hbGxN99///qUKeRRJ1FpKTmPpaOjymXZ/31JEEL1ZWU61dtw" +
            "L0xx/0txqt4bo3hBlqXCUupKM9oFXMUXLxK9Y1ZeXixra4RQaVJSzaNHupajuGnAcXNrdH69/61l9fUPV6yI69z5wZdf5kdHCwsL" +
            "lWYIXbpUXdd+Yq9eMZ6eiv/IzR9kAm/NpJhxAJF/5tP+/he6dEmdNavg9GnFGRT35HlhYQ1LYDCZ5NFWpfm1UXD6tKS2lhh2GzjQ" +
            "ytub7C+UCoUFMTGGa0zlvXvksOJS6kqrUjgHV7EXU+nnXfFcXpnCyZw6kMuVtnde/P47hWIqbt0ihx07dWp0fgP9reuLi7P27r01" +
            "d25cx46XBg7MO3GCnGRhY2PbooU2hSgxkbdmIsw4gBpVePYsOezat2/D3yvn7t2J8wkRQqLycsVj+dqQ1tWRkcdkszvt2EGef1QY" +
            "G0semDBEYwpjY98orcEelmJpkpqa0suXyUnCoiJymPNm35Bi94TibDrJOXiQPHQtyM0tioujUIjiV921d28rb2/N8xv6b40Qqk5L" +
            "uz1/PnF8g6B87FU7JvjWMGrKAVRy+XJ5aioxbOnkFDx/vuJUJpvd6ssvyZeZ27Y1PMDZKMXLLBSPxCntf+m9MSWXLpGlcVxdg+bM" +
            "0VDa8127FK9NKUtOJodd/rva69XLXr3I4dKkJA0N0EDC55NvP+vPP+VSKYVCKu/eJXt5GRYWHTZubBiyVt7erf475V2/q9elZ8/W" +
            "K1eS3+rX5HLy7cglkrrsbJ3eFAHvWzM1TTmAEEK3580jL9gJ/fzzVsuWWXl7My0t7du3j9y3jzwgWhQX9/zXXymUX5qc3PA8DmFh" +
            "YamqDnL9NkaxtFbLloV+8QXX07NhaRW3bj3dvFlxwWe//EJeMRQ0d67vpEmWjo5cd/eQhQs9hw8nxovKyrL//lubNaDSw+XLib3j" +
            "zO3bKRdy77PPqh4+JIZdevXqcfKkW//+FnZ2LC6X16ZNq2XL+l2+rHh6gR5XL5PNDp43b+Dt2+1++MGtXz+OiwuTzbb29W2zejV5" +
            "klfhuXNKG7lm8dZMDUMiUj7Rk3DGL0TleHWGZWu6+EXX0tRp9Mrphqx8fDrv3KnuTDy5TKbyis1GL25+uHw50dnRaunSFosWKU7K" +
            "3L49Y80aPTZGHStv7047d2o4Ta44IeH2vHkNvyceQ4d23LLFwtZW5VLCwsLUmTMVuxK0uRpeXF19VlVvFMHCxmbof0tpfzU8y9q6" +
            "3dq1vpMmqTsSVHrlyhtXbOpp9br16xf1zz8aZqh59Chl4kSdroYnPzAEXG9Ne/r9RqsrzYwPw2tJkJt7deRI1759vUePdoyI4Lq5" +
            "saysxNXVdS9fliYn07+PQc6hQ0oBpHj6j0EbI8jLSxo1irgdh2OXLlwPD7adHfmBfvT990+3bFG5YGFsbGKvXn5Tprj27m0bEmLB" +
            "4yG5XFRRUfPoUXF8fM7Bg5R/2/VLWld3d/HizG3bfCdNcu7WzSYw0ILHk9XXE/esKL9xo+j8ecX59bV6K+7cuffpp7w2bXht2nA9" +
            "PNg8noWdHZLLReXl1RkZhbGxOQcO0Pyq43prpsbMtoCAZkw2O+rff1169EAICQsKro4a1eiZ/gCoZJwtoCbeB9TcyMTim7NmEbcH" +
            "4Xp6djt40LzOiwXNDQRQUyOurr4+dSpxtptNUFDXAwdUHM0BwDQ0/T6gZkiQm3s+PBx3KwBoHGwBAQCwgQACAGADAQQAwAYCCACA" +
            "DQQQAAAbCCAAADYQQAAAbCCAAADYQAABALCBAAIAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEE" +
            "AMAGAggAgA0EEAAAGwggAAA2GB7Lo/mJiwAAXIz/BGPYAgIAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEA" +
            "AgBgAwEEAMAGAggAgA0EEAAAGwggAAA2EEAAAGwggAAA2EAAAQCwgQACAGADAQQAwAYCCACADQQQAAAbCCAAADYQQAAAbCCAAADY" +
            "QAABALCBAAIAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEEAMAGAggAgA0EEAAAGwggAAA2EEAA" +
            "AGwggAAA2EAAAQCwgQACTV/6gxu4mwBUgwACTRyRPpBBpgkCCDRxrdtFkv8DUwMBBJo+SB+TBQEEAMAGAggAgA0EEAAAGwvcDQDA" +
            "/AiLimvS0gV5eYL8AkF+gTA/X1ReIRUIZUKhVCiQCoUIISaHw7K0ZFnbWDo7Wbo4c1xdbQL9bQIDbYODbIKDGCwW7jdhEiCAAGic" +
            "XCarvHO37Gpy1f0HVfcfCIuKG11EKqmT1tahikpBXp7SJJaVlX27tvYd2jt37+rctSvL2sowrTYDEECNkInF8Z27iSsr6RfFsGD1" +
            "v5HEcXGhX5Su4jt1rS8tNVDhDCaTYWHBYFswLdgsLseCx2PzeBb2PI6rq5WXJ9fT09rX2za0JZY3TpNUKCxJuFh8IaE4IVFUXqG3" +
            "YgWC8hup5TdSX+z6g8lmO0Z0dn9rsOfwIRw3N31VYS6aTgCRZ5rp95hrcVy8XtIHISSXSPOPRwd+MEsvpZkOuUwmF4mQSCRFSFyF" +
            "kJqtA0tnJ7tWrZwiuzh1jXLs1IHJ4Ri5nRqkP7ih9LGpfZGVvW9/7uFj4qoqg1YtE4vLkq+VJV/LWLXGKSrCZ9JEzxFDmZaWBq3U" +
            "dDSRAFI8z7Xhh4mO3CPH9FUUUVrTCyAticrKy5KSy5KSEUIsKyu3/n09Rw53G9gf+5eNPFWa+NhU3LqduWlryeWrSC43ZjPkMllZ" +
            "yvWylOsZq9f4TJwQMGsG18PdmA3AoikcBWt4lr2+zrsXlZWXXLykl6IINRmPqtMy9FigmZIKBAWnY29/uCCxa++nm7aKKioxNoY8" +
            "VZr/7NmtD+aljJ1YcumKkdNHkai84vkvv13s0ffhlyvqsnNwNcM4mkIAGU7eiZNyiVTPZep1k8rc1ZeWPv1586Ve/bN2/6n3Va29" +
            "0OB2aStXXRk4rOhcHK42KJGJxdn/HMhYvRZ3QwwLAkgTQ4RF3olojN800ySurk7/Zk3y2LcbHjAygsrbd68OHfnyz31yKfxdjK0p" +
            "BFDDHh+99AEZaHdJVFam3926JqPq3v2kYaMrbt02Wo1ymezpz5tTxk+qfZFltEqBoqYQQOjNxNFXD7R+u5+NU7K5E1VUpr47s+LW" +
            "HSPUJRUK73y44OmmrbDhg1ETOQqG9H30XS6V5h+P1mOBiohD+2wHBwOVb9Yk/Npbs+f0PHea627Ak2JEZWU3Z86pvHvPcFUAbZjx" +
            "FlD6gxvEP0MUXnLpsuHO3JOJxfnRpw1UeBMgKq+4u3CR4Y5DCQsKk0dPgPQxBeYaQEon/ui9/LzDht1LgmNhmpVfu5EffcoQJYvK" +
            "K25Mfa/JH942F+YaQAYlrq4uios3aBWVd+/xnz0zaBXm7vG6DXrvnZHwa1Onz+Jnwpo3FRBAKhREn5KJRIauJe/wcUNXYdYEubkl" +
            "iXo9XCiX35m/sOr+A32WCegx107o1u0iDXTxFzLWUaq8Y8dbfvEpgwm/AWrlHDzsNrC/uqm6fgCebf+l5OJl/bTsTVxPD8cunR06" +
            "dbDx97f292M7OlhYWTO5HJlIJBUIpYI6YWGRIDdPkJNb9TCt6t59QV6+IZphjsw1gJDBbvRb+/xF5e27hihZibCwqCwp2aVXTyPU" +
            "RYdDx/DuJ49qnkcukYqrq8UVFdXpGRU3b+dHx4jKyulXXXrlqlwiYVio+JTqevVfxc1bT37eRL9JirieHt5jx3iNGWnXKlTlDCwr" +
            "K5aVFUKOVt7ejp07kePri4uLEy4VxyeUXrkqrRPot1XmxYwDyECMeZJO7pHjph9A2mBYsCydHC2dHG2CgzxHDm+14svsv/95/MN6" +
            "qYDWt0taJ6i8d1/xq0tQefWfhgyS8GvvLFikxxPQrf18gxfM95kwVmU4Norj5uY7+W3fyW9La+vyo0/l/Huw2R6Sg+3/N8hlsrxj" +
            "J4xWXdHZ8xJ+bcPxBj3DwAiYbHbAzPe6Rx+lf65T1f2H9NuTuXW7ML+AfjkIIYaFRfCCeb3jz/pOfpta+ihi2Vj7vjOxe/TR7tFH" +
            "NexsNmEQQG8oT7mmr0+qNqQCQeHpM0ojDX2GgdHYhbbsvGsHzULqsl7SLyHr9z00CyFwPdy7Hz8U+sVner+ZkUOH8C67d/U8G+Pa" +
            "p5d+SzZxEEBvyDXw6T8qanxzj89wtxbBwqlrpMewIXRKqMtRccKOTlf/pa9eKxOL6bSBYN+ubY/TJ+zD29MvSh1e67CIfXu67N5l" +
            "HeBvuFpMCgTQa9LausKz56gt6zdtCrUFy2/cbNonxfm8PY7O4hI+X+V4La/+q3rwsPhCAp0GEHhtwiL/2ctxdaVfVKPcBvbvfSE2" +
            "eP6HzeHG9RBArxWcPkPtkATDwiJ06WfW/n5UapXL84425ROCnLt1QwwG5cWltXXqJrVuF0n807D4C33sfFl5e0fu/4ttb0+/KC0x" +
            "LS1Dv1zS7dgh25AQo1WKBQTQa5SPf7n27sW2t/ccMYza4nlHjpHXPRno1iIYsayt6Hx15TIZ5WWFhUUFMXSvuWNyOJ1+22Hp5Eiz" +
            "HAocOoaHfrnE+PUaEwTQK4Lc3PLrqdSW9Rw1AiHkNWoEtcXrcnLLb9wkXxri1iJ4sXl2WJZ9+dffcomE8uKE0KVL7Nu2oVkIUAfO" +
            "A3ol98hxapdfMzkc98EDEUJ2Ya1sQ4KpXWeUe+SYU1QE+bJp5A5JXF1DeVkLHo/ysgW0L2e1b9smYOZ0moUADWAL6BXKHTFuA/pZ" +
            "2NoQw54jh1MrpPD0GZrn7JksqUBA58k21n6+1BasTkun37sf9vUKU+4JNvfzxRAEEKEi9Wbdy2xqyyrueXmOohhAEn5t0dnz1JY1" +
            "ceXXbtC5s499u7bUFiyMpXhAk+TUNVJxs9TUNI3zxSCAEKLR/cyysXbt35d8aRscbBfWimobmuaxMJpnljt0CKe2YCHtQA+e/yHN" +
            "EgynyZwvBgGEpEJhwalYasu6Dx7E4nIVx1Duii5LShYWFFJb1mRV3r1H575ivDZh1E7JE1dV8Z9mUq4XIcR1d3Pp3RQu0zNxEECo" +
            "6FycpIZiL6lXg30uyt1Acpks7/gJasuaprqsl7dmf0hn/8t73FhqC1beuUfzjq5e48bAnVKMAFYx9bujsu3tXXorX7lj7edr374d" +
            "xZY0lVuUySXSnH8OXh02ur6khHIhlk6OvpPfprZs5Z27lOsluJv2paFN5nyx5n4YXlhUXHo1mdqy7kMGM9nshuO9Ro2gdts9/rNn" +
            "lXfvUe71wEgukUr4NaKKypqMRxW3buefiKETPYQWiz62sKN4EhDNu1tY2No4dOxApwQjMOg9+YymuQdQ/rETlG883HD/i+A5YljG" +
            "2h+o7QLkHTlmagFUeefeGT9jXxDgFBlB+fI6hFAtvbs+O3bpTP9WG0ZgvrlDau67YJSPf1k6Ozt376ZyEtfL07FTR2rF5kef1sul" +
            "22aN6+He8ZetDAuKJ+DIZTIBve58XlgYncWB9pp1AFXdf0D5WInn8CEaTlHzpHosTFxZWWzgB3KYOK6XZ+T+vRwXF8ol1BcW0bwC" +
            "wy5M9S1Wgd416wCic/dVzRHjOWIo5WMozfnBzbw2rbsfP2zbgtYeX11uLs1m2AQG0CwBaKn5BpBMLC44GUNtWa6Hu1NEFw0zcFxd" +
            "nbpS3D8vuXhJVFZGbVnzxWSzW362qEfMMa6nB82i6ouKaZbAcXenWQLQUvMNoOL4RFFFJbVlPUcMa/QeN9RPCJJI804Y6rH0Johl" +
            "ZeU/fWrvi3EhnyzQS9evtE7tLYS0wWAyOa7UdwCBTppvANF5OLI2XTweQ4dQ7kZtVg9uduzcya1/PysvT30VKBUI6SzOsrEx5QtQ" +
            "m5hmGkCi8orihIvUlrX289XmSLmlk6NLj+7UqqhOy6jJeERtWbNTejUpdcb7CZE9n27aqpdbAkiF9AJI3zecBxo00wDKP3GS8oES" +
            "7fetKO+FoebXFV1fUvL0582X+gzMO3aC5lUUNFNM70+8ABo00wCi8/QL7S83VXeqtDbyj0fr8UF65kJYWHRv0ZLb8xbivDsSjTtY" +
            "A101xwCqefS4Oi2d2rK2ITrccIPN47lQfcxTfWlpyaVL1JY1d4Vnzl4bP5nyvQGU7k+gK1l9PZ3FgU6aYwAZ7vSfhrzo7IUZ/SFl" +
            "RhBw+h/in+bZqh6mXZ8yXVxdTaEKlpUVpaa9QrMLCeik2QWQXCrNP079ILeut/tpeMMg7RVfSKBzM1MTpJg7jWZQ7bPnt+cuoLAf" +
            "yqS3BSStq6PzKA6gk2YXQKWXrlC+UJvXJswmKFCnRZRumagTmUhE/7bqZq0sKfnxTxt0XcrCxppOpXKpVFRaSqcEoD0zuORXv4y5" +
            "//VqqZHDC8+cpVZj7pFjfu9Opbasvjh0DO9+8mijs0mFQgmfL6nh12W9rE5Lr7h5u+TyFfpPxXnx227fiRNsgoO0X4Tj5kazUmFh" +
            "Ef1CgDaa1xaQuLq6iMalntQ6dNwG9GNR/U2uvHOv9tlzassaGYvL5bi42AQGuPbrE7xgXpc/fxuQmhS6dAnL+nWPTNbwKSqHNZBL" +
            "JOmr1ujUEisfL53mb6g26yXNEoCWmlcAFcScpnyMw6FTBysfHwoLsrhc94EDqFWKzPmEIEtn5+CPPux9Idax8+ubk2QNn0L8076c" +
            "kouXq+7d135+rocH5XPQCc3nLFDsmlcA0bnEgfLd5hG9MxLzjp0w6z5RKx+fiH17KD9dh5BzqPF9QBKDxeK607qitTo9g87iQHvN" +
            "KIBqX2RV3LpDbVkGk0n50e8IIdd+fSjfXVRYUFiWnEK5alNgYWvbadcOpqUl5RIKTsbIRCLt57cN0aHPqKGK1FvN8CxQLJpRANHZ" +
            "/HGKiqDTK8lksz3eGkR58SZwbaqVtxedZxyLq6vLr+vw3Ct7ere1lfD5lXfv0ikBaKnZHAWTy+k8Ia8s5brx74tMKow932ZNLfkA" +
            "aDPl8/b457/+TnnxqnsPXHpp+6AuR9q3lC++kOjYpTPNQkCjmssWUFnKNUFePu5WUCQVCArPUHx0oumwbdmCzs3GKnXph7anHUB5" +
            "x827681cNJcAMvfLGsz3WJgiu5YtKC9bo0vHsKWjg21IMOW6ENH1RvV5TUB7zSKApLV1hbEUTwU0EeXXU+ty6N7qGDtLZyfKy4oq" +
            "KnSa351Gpxvh2Y5faZYAGtUsAqgg9qy0Dt/tHfRCLs87avbPTbWwtaW8rKS2TqcnuHkMG0K5LkJZckrFzVs0CwGaNYsAagJHkRBC" +
            "TSCAxFVUrm5/RS6X1NRoP7t9u7bUThxVlP7NGugJMqimH0CCvLyylOu4W6EHdS+zK1Jv4m4FLaKycjqL6/oMWzrnjhKq7j94+edf" +
            "NAsBGjT9AMo7SvcWn6bDvLui5fLqDFpnGLOsdLukzv+9aTSvyUAIPf5hfXUanBhtKM0hgMx+z4VUEHPGfG+XVZWWTmsLiMFgWel2" +
            "ox+up4fnsKHUa0QIISQVCm/PmUf5CU50VN699/iH9cav15iaeABV3LxV+yILdyv0RsLnF509j7sVFOUeOERnca6bK4W7NQd+MItO" +
            "pYS6nNzUaTOo3Z6RGplY/Hjd+pSxE/mZFB8dbi6aeACZ9z6LKmb6juqyXmb/c5BOCdYB/hSWsg9vT/mGcIqqHjxMnTaTZh+WlooT" +
            "Eq8MHPps+y+69nmZo6YcQLL6+oKYM7hboWdlV5OFhUW4W6EbcVXVrQ/m0bw5mW0wxRMLW69crpcHrlbevXd1+OiqBw/pF6VOTcaj" +
            "1Pdm35zxQVPabNesKQdQ4bk4nQ7cmgW5TJZ3/ATuVuigLuvljakzah4/oVmOY2QEtQVtggIDZ8+gWTtBmF+QMubtpz9v1unSfG1U" +
            "PXh464N5V4aMLElsXo9CacoB1DRO/2koz0wuK6kvLn66aeuVwcOr7j+gX5pztyjKy4Z8soDOZWiKZGLx001brwwalnv4KP1bdkgF" +
            "gtzDR1PGTkwaPqboXFyTOVyrvSZ7NXx9cXHplSTcrTAIfuazqnv37cPb427IG2T19RI+X1xdU/ciq+phWsWt26WXr+qrF8OhYzid" +
            "BLGwte2wdeP1SdP01Z7aF1n3P1v6ZMMm73FjvMeMstXxGjdRWVnJxctFcfGll69I+LV6aZKZarIBlHfsJJ1PW7ejBxwjuuixPUpE" +
            "FZXxnbtS7hbJPXLMaAFUeecexluREHwmTqBZglNkRItFC59s2KSP5rwizC94tm3ns207rby9HCO6OHRobx3gb+3nZ+noyLKyYnI5" +
            "crFYKhBI6wTCwiJBXl5dTk71w/Sq+w/qsnP02Ayz1mQDiM7RImtfH0PfC8bS0cG1b+/iCwnUFs8/eSps5XLKz302L5ZOjl6jR9Ev" +
            "J3jh/PIbN0uvXKVflBJBXr4gLzr/BPXnzTVbTbMPqOrBQ/6Tp5QX9xo3xggPCPceN4bysuLKSsrhZXZCPv5ILzdjYzCZnX7dxmvT" +
            "mn5RQF+aZgDR7H72HjtaXy3RwH3QAMo3ikZNt4tdiV2rUD0+Gc3C1jby7z91fbokMJwmGEByiST/ZAzlxR06hhvnA8rkcOjcMqI4" +
            "8ZJxzovDiMnhdNi6Ub97mpbOTpH791p5e+uxTEBZEwyg4vhEUbluN69S5D1urB4b00hdNDa15BJJ/smm3OnAYDLbb1hnF9pS7yVb" +
            "eXt1jz5C80lBQC+aYADR6X5mWFjQeYaXrpy7RXG9PCkvbu73mdWEwWjz3Wr699NQh+Pq2vXwv+6DqD8wEuhFUwsgUXlFcXwi5cXd" +
            "+ve1dHLUY3sawWB40zi+U52WXvPosR6bYyJY1ladft3uN2WywWv5bWfwgnkMZlP7FpiRprbq80/G0LnmiM6RKYo1jqdVo5lem6qB" +
            "fds23U8e9Rgy2Ah1MZjM0C8+63rkX2s/XyNUBxpqagFE59gQm8dzG9hfj43Rhm3LFrzWYZQXzz8e3WSumWbzeGErlnWPOWaIfh8N" +
            "HLt07nXutN+7UxksuncvA7pqUgHEf/KUzsXKniOG0Xl8MGV0NrvqS0pKL13RX1vwsHR2arlkcb9rlwPnzMaSAiwb67ZrV/U6d8pt" +
            "gLF/gdRhstm+70wMW7kcd0MMq0mdCU1zf4Tm3hBlXmNGPvpuHeWbn+ceOaaXW94YH8vKyqV3T58J49wG9NPLHTNosm3ZosueXeU3" +
            "Up9u3FqWhO2hYJaODj4TJwTMmqGvC2hNGf6/ur7IpdK8YycpL26Eyy/U4bi5OXfvVnqV4qWzRecviKur2TyefltlICwba/s2bRw6" +
            "hrv07ukUFYllk1Mzp8iIqH//qn32/OW+f/KOHDPajRAZTKZjZBffSW97jhjG5HCMUyl2TSeASq8k1RcXU17cOJdfqOM9fgzlAJKJ" +
            "RAXRp/ymTdFvk6hhWFgw2Wwmm82y4rIdHNgO9paOjlxPDytfX2s/X9vgIOvAALM46mQTHNT6mxWhSz8rTrhYHBdfknjRQLeFZliw" +
            "HDt3cn9rsOfI4Vx3N0NUYcoYEhFf5QRdL4Aelq3p5rWKpWmeEwATJJdKK27dLktKqbr3oOrBw/qSEjqlMTkcXpswhw4dnLt3de7e" +
            "TS9XuumF9t9TfeVD09kCAsBwGCyWU2SE0393ZRQWFFZnZAhy8oT5BYL8fEF+gbi8QioUSoUCqVAoE9YjhJiWlkxLS5aNNcfJydLF" +
            "mePmZu3vZxMUaBsUaNsixBT6vEwBrAUAdMb19GgOPcRGYAZ74wCApgoCCACADQQQAAAbCCAAADYQQAAAbCCAAADYQAABALCBAAIA" +
            "YAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEEAMAGAggAgA0EEAAAm6ZzT+hbt+9cuZL84GFaaWlp" +
            "TQ3fwsLC2ckpKCigS5fO/fv1tre3J2b7YM5Hj588JYYjI7qs/+k7Lcvf8POWk9GnFMfs2/u7v7+fhkXu3rt/5sy5tPSM0tIysVhs" +
            "a2vDs7NzcXUJCQ4KCQmOioxwdHQgZ1ZsmDrLvlwytMFD03WqxUDv1KSoXJMWFhZWVlwPD49WoS0HDujXsWM4lrZRpuXH2+w0hQDK" +
            "fPZ83boNSp85iUSSl5+fl59/5Wrytu2/nDx+0NbWlnIVEokk8eJlpZHn4+I/eH+myvllMvn6DZtOnY5VHFlZWVVZWZWdk3v79l2k" +
            "Jk10YohadH2n5kIikdTU8GtqMp8+zYw5deatwQOXffk5k4ntSXDaM8LHGyOz3wW7mpQ8b/4nmrcdxGKxVCqlU8u16zeqGzwhMy4u" +
            "QS6Xq5z/r337lXLBEAxRi67v1EydO3/h9BmD/4HoM87HGyPz3gJ6+jRz9bff19fXEy8ZDMaQtwaNGjU8MCCAyWQUFBQmp1w7cvRE" +
            "WVk5zYrOn49vOLKwqOjBg7T27dsqjZdIJAcPHSFf9u/f592p73h7e0mlsuzsnKTklJhTsRUVFRqq02bfkH4tKun0Tk0fuSaFwvqk" +
            "5JRv1/wgk8mISfEJF0eOGIa1dY0w2scbI/MOoM1bdwiF9eTLLz7/dPiwt8iXgYEBgYEBE8aP3b5jF4PGY5dra+uSU66TL52cnMrL" +
            "X/3Jz8ddaPi1fP48q7a2jhi2s7NduWIZ87+HEYeFhYaFhb43feqhw0e5XC7lJhmoFl3fqRnhcjkD+vc9d/7CtWs3iDFFhdQf5G0c" +
            "xvl442XGu2AZGY/v339Ivuzfv4/in4fE4XA+XbyQx+NRrujixcsikYgYtrGxmT1rOjkp8eJlsViiNH8Nv4Yc5nK5zAaPQmez2VOn" +
            "TO7XtzflJhmoFl3fKR1yufxk9Kn3Zs4ZMGjY2PGTN/y8pbKySo/lN8rOTj+dJgZ6I0b7eONlxgF07foNxZcTxo01UEXn417vlXTv" +
            "HtWndy8Wi0W8rKnhp1y7rjS/o4MDOVxSUrpl6w5DfLUMUYuu75SOH9dv3PDzlhcvssRiSVlZ+cnoU/Pmf1JVZagMEgrrExMvpabe" +
            "Isd06xall5IN9EaM9vHGy4x3wZ49f0EOs9nsVq1aGqKWkpLSe/fvky979+rB49mFh7cjjjEhhM7Hxffu1UNxkYCAAA9398KiIuLl" +
            "kaMnjh2PbtkiJCQkuFWr0A4d2vv5+miu9Ebqzd59lQ9d8Xi8U9GvO33o10L/nVL24GHa6dNnlUbm5efv/Wv/xwvn66UKgso1iRDq" +
            "2CH8nckT6ZdvuDdinI83dma8BVRZWUkOO9jbW1gYJEzPx8XLZK8OAHE4nKjISISQ4vcwJeU6n89XXITJZCxatEBxn0gmkz16/OTU" +
            "6dj1GzZNe3fWrNkfXr58lWbD9F4LhXdK2c2bt1WOT1UzXr+cnZ3mfDCTy+XQL8pwb8Q4H2/szDiA3mCwPri4CwnkcGREZ+JT26tn" +
            "D7LbTywWNzxxpnu3qJ/X/xAQ4K+yzMxnz1esXL17z18026bfWqi9U2rUdZoyjdKZWlZWPn/B4oZbLhQY6Y2Yaxdz48w4gBwUOkEq" +
            "K6sMcSrEs2fPnytsCff6b3PA1dUlNPT1JrFi1wmpU6cOe/fs2rbl53envdMhvH3Do1F/7dufk5Orst7IiC6XL55X+qe4/6WXWvT1" +
            "TimIioxQ+dWNjOyil/JfF/jfmoyPO/3H7zvDw9sR4+Vy+c+btpLH+Cgz3BsxwsfbFJhxAAUHBZLDYrE4I+Ox3qs4p3BSDIvF6tG9" +
            "G/lScd/k/v2HRUUqjukyGIz27dt+8P7MLZvXx54+vnXzhqjICHKqTCa/kXqTfiP1UgvNd6qrsLDQiW+PUxrp4+P97rQp9AtXic1m" +
            "twgJ/vp/X5FjxGJxQiLdDTrDvREjfLxNgRnvWHaNitzz5z7y5bHjJ9u2ba3H8mUyeXx8IvlSKpUOH6n8USPI5fK4CwnTpk7WUBqL" +
            "xQoPb9e6ddjY8ZPJU431fnSMWi36fadamj9vjpen5/GTMbm5efb2vF49e7w/+z0ez45+yRq4uDhbW1vV1QmIl/kFBfTLNNAbMfTH" +
            "20SY8RZQWFio4qlxF+ITz56LazhbfX39xk1bG15e0Kg7d++WlJZqObPivklRUfHX36zJVrXjY2HBUrz+yM6O+sdUj7VQfqd0MBiM" +
            "sWNH/fXnbwkXzhw/esA4J7OUlJaS6YMQsmDp4QfYQG/E0B9vE2HGW0AIoU8Wzv9o4WLybNHvf1h/7/6DkSOGBQUGIMQoKChITrl+" +
            "5OjxsrLyWTOnayxJBZUXJaiTlfXy6dPMFi1CEEJyuTzx4uWLl6507Bjev2+fdu3buru5sVjMvLz8v/cfUNweadMmTNdWkfRYC+V3" +
            "akbEYknWy5dbtu5QHBkSEoSrPdow6MfbRJh3ALVoEbLyf8u+WfUdcf6uXC4/ffqs9kc31J0kMmhQ/6Wff3r5yutj2GPHjlr8yQKl" +
            "2YTC+tFjJwoEr35Rz8fFK34t5XL57dt3yZNoGmrXtk2b1qqjQUPD/rf8S8UxdGohiEQimu/UlKlbkwghVxcXfZ3WZCA0P95mwYx3" +
            "wQg9e3T/ZeeWli01fR/YbDZ5Rq+Wrl5NIa+0QggNfWtQw3m4XE6fPj3JlxfiE4nzaFgWrEbP2mgRErx61f90apISfdVC552aLxcX" +
            "5x++X03zcjwjMNDH23SY9xYQISQ46PddO27eun3lavKD+w9LSsv4fD6bbeHk5BQcFNilc6f+/fvoereUuAuv90r8/HxbtQpVOdtb" +
            "gweePftqz7ysrPz27TtdunRydXGJOXkk9eat+w8eZj59VlBYWFVVJRKJLC05Tk6OLUJC+vTu0a9fH5ofGn3VQued0mm/8XE4HHt7" +
            "XmBAQLdukUOHDLayssLdIq0Y4uNtOhgSkepzW8/46baNPSw7U8NUxdI0zwkAwEX776m+8sHsd8EAAOYLAggAgA0EEAAAGwggAAA2" +
            "EEAAAGwggAAA2EAAAQCwgQACAGADAQQAwAYCCACADQQQAAAbCCAAADYQQAAAbCCAAADYQAABALCBAAIAYAMBBADABgIIAIANBBAA" +
            "ABsIIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEEAMAGAggAgA0EEAAAGwggAAA2EEAAAGwggAAA2FjgboDJSX9wgxho3S4Sb0sA" +
            "aPJgC+gNZPooDQMADAEC6LWGiQMZBIBBQQABALCBAAIAYGPSndBn/EKMXGPA6X8UX2YNn5Jl5BYAYADDsjNxN0E12AJ6Q9bwKSqH" +
            "AQCGYNJbQFhA7gBgNCYdQCa73QgA0AvYBQMAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEEAMAG" +
            "AggAgA0EEAAAGwggAAA2EEAAAGwggAAA2EAAAQCwgQACAGADAQQAwAYCCACADQQQAAAbCCBACzy9GtABAQSoI9IHMghQBgEEqGvd" +
            "LpL8HwAKTPq5YITKyqpr12+kXLtx48bN2tpaYuTOHZvbtA6jWXJpadmJkzE3b97Ozcuvra21sbHx9vbs3Knj2DGjXF1dFOfMzs6Z" +
            "Nn02MTxq1PAln35CTjofF79m7Tpi+LNPPx49aoS6RUaPnVRRUdFoq6ZOmTR3zmzFxRtiMpkXE86qm6r9shrel5YkyPrrVWvT0tIr" +
            "KiqYTJa1tbWDPc/b29vf33funNm6tockFovjLiQkp1x/8uRpZWWVVCq1t+fxeLygwIB27dr26tndxcVZc/u1+bsQGAwGh8Nxc3Nt" +
            "367t+HGjg4ODGjZS5UclokvnMaNHEi0xGnJ7s2nkvhkE0Mqvv717777ei42OObN5y3axWEyOqa6urq6uzsh4fPDQkQUfzRs7ZqTe" +
            "K21iDh85tm37r3K5/L8Rkvr6+oqKihdZL5NTmGQA6erO3Xtr1q4rKSlVHFlaWlZaWvb8+YsL8YlMJoMMFPrkcrlQKMzOzsnOzjl7" +
            "Lu67tau6RkUozqDho/LvgcOffPzRqJHD9NUYzRT3dtMf3GgCGWQGAeTgYD940IBu3aLq6up+Wr9JL2VGx5xZv+FVUVGREfM+fN/X" +
            "1ycnJ/eXX3+/dj1VLJZs3LRVv59yhNDJ4wfJYT6fP2zEOGK4W9eodT98q2FBatsm9JfVLC8/f8fO34j0GT9uzORJE5ycHAsLiy5e" +
            "unLw0FE+n0+tPTdSby798n9SqRQhxOPxZs6Y1rNHdycnp+rq6tKysoyMR1evprDZbL28BaIxAoHgytXktd/9KJfLJRLJlq07ukbt" +
            "Iedp7KMiJqYaLYOaGDMIoNWr/kcMXLx0RS8FlpaWbdm6gxhuERL83dpVbLYFQigoKHDtmlUfzlv4NPMZQmjL1p09uncz8ga2GUlK" +
            "ukbEhJ2d7ccL5zEYDISQr6/Pu9PeGTd21OYtOyiUyefzV3/7PVGstbXVjm0b/fx8iUnOzk7Ozk6hLVuMGa3nLVMrK6vBgwacPnP2" +
            "zp17CKHc3Lyqqip7e3uEUElp6eYt24nZNHxUNm/Z3r1bFHxUKGiOndAnTsaIRCJieOqUycRHisBmW0ydMpkYFovFJ6NPYWifmSgv" +
            "LyeHicgg2djYfLXscwplnjh5qrq6hhh+d9o7ZPoYgavL614/mUz2qj0nYsg9L80flRMnY4zQSMV9riaw/4WaZwDdvHmbHO7SpaPS" +
            "1MjIzq/nvHXHSG0yQ+5ubsRATQ1/+YpVDx6mKcUQBSkp18nhAf370SxNJ2SXk4ODvaOjIzF885a2H5XUm7cM3MBXWreLJP4ZpzpD" +
            "M4NdML3LzcsjBmxsrHk8ntJUW1tbOzvbmho+Qijvvznxio4+HR19WnHM8OFDln7+qaGX1SwqKsLS0pLYlky5dj3l2nVLS8sWIcHt" +
            "27cd0L9fy5YhFNrzMjuHGOByuR4e7vQbqQ2iD4g80DF92hRyUl5ePjGgxUelwCiNbWqaYwDV1tYRA1wuV+UMXC6X+FQR/wOVvLw8" +
            "P144/+eNW8gdFpFIlJaekZae8e+BwwP69/1q2ReK+yzaIE+zsLa2Vhw/YtSE6upq8qWNjU3s6eP0mo9QgzR0dnZ6b/pUxT4m8qPC" +
            "4TTyUSFbDnTSHAPIxsaa6GiorxepnEEoFBIDHI6l8ZqlnmkeBUMIjRo5LLx922Mnoq9fT83Pf2MTID7hoo+P9+xZ7+nUHltb26qq" +
            "KoSQQCAwRIM1k0qlLBZLcYzCR0WochHyo2JjY2Po5jVJzbEPyMvTkxjg8/kNjxbz+Xxyw8fHx5sYeONz+fq0F4QUOiyVZ2se/P39" +
            "Fn+y4MA/e08eP7jyf8vat2tLTqJw1NLP14cYEAgExcUl5PhT0UcuXzw/ZMggpflp/l1GjRp+MeHcvr2/h4WFIoQqK6t+Wr/p8uWr" +
            "5Aze3l7EQG1tneImGEHxo+Lt7dnouwMNNccA6ty5Ezl8+849pampqa97EyO6vOpltLOzI0fW8N/Y2OYrvGzYTdB8ODo6DhzQb8vm" +
            "9b7/hQixLaOTrl1f961qk1/0/y5MJsPf32/1N/8jzy3atGV7fX09MdxF4aNy86byEQmVHxWgkyYVQIOHjOrdd3DvvoO3bNupYbax" +
            "Y0aSfRP/Hjis+FMpkUj2//vqdEE224I8EZHHs/P2evVjmJH+SCZ7/WOblpZODhM/pM1E7Nnz0TFnFFcFQojJZDo6OhDDzs46nxcz" +
            "ZvRIW1tbYvivff8UFRVrnl9ffxd3d7cRw4cQw6WlZWfPxb1qz5iRZDD9c+CgRCIhF3nzo8IePVqf56w2H00qgLTk5uY678M5xHBa" +
            "WvrKr799+TJbLJa8yHq5fMWqJ08yiUmffLxA8UDM6NHDiYHCoqJNm7eVlJRWV9ecOBlD/lD36NFN8VySJo/P56/fsGn6e7OPHD2R" +
            "nZ0jEomqqqoOHzn24EEaMUPPHt10LdPOznbF8qVMJgMhVF1dPf+jRWdiz1VUVEokkoKCwqJCFXmkr7/LxLfHE/UihA4eOkpkmauL" +
            "y4KPPiRGPnmS+dWKb168yBKLxUoflYULPmxWf3o9MoNO6G9Wr01IuKQ0ct78Vx2ZkyZN+GjeHF3LnDB+DIOBduzcJRZLLl9Junwl" +
            "SXGqhYXFzBnvKp1cP/Ht8RmPniQmXkIInTgZo3TiWWBgwBdLFuvaDC01PHSNENr167ZWoS31uCy1WrJzcsnTyhWFhYVOeWcihfZ0" +
            "7xb147q1a9auq6ysKikt/WHdBg21I/39Xby9vXr26E58EnJz864mJffu1QMhRFwSuG37L2Kx+Nq1G9euvXHvETbbYsH8D/V+cnbz" +
            "YQYBZCDjx43p3bvnyZOnbt26k5Obx+fziX0xBoOx6ecf27dvqzQ/k8lc9fXywQP7nz134fHjJ+UVFTKZzM7ONjgoqHfvHsOHDdHX" +
            "BUrmolevHgwG89Gjx8+fv6iqqq7h14jFEjs728DAgL59eo8cMdTCguKnKzKiy6ED+2Jjz6dcu5757HlVVTWLxXJwsHewtw8I9O/U" +
            "oUPnzq/PCdTj32XypLfJn6IDBw8TAYQQGjtmZM+e3U6ciEm9eTs/P7+2ts7GxtrLy6tLZxU3TgA6YUhEqk91OeOn+kQydYZlZ2qY" +
            "qlia5jlxkcvlX634JikpBSEUEdH5xx/WNMNDWqCZ0/57qq98aI59QCoxGIwVXy0ljuCkpt6idi0lAEAnEECv2dhYr/32aysrK4TQ" +
            "iZMxR47o4VxbAIAGzbcPSKWAAP9zsSdxtwKA5gK2gAAA2EAAAQCwgQACAGADAQQAwAYCCACADQQQAAAbCCAAADYQQAAAbCCAAADY" +
            "QAABALCBAAIAYAMBBADABgIIAIANBBAAABsIIAAANqZ+PyCJRPLgQVrytev37t7Pzcuvq6uztrYODPDv16/P6FEjdH3yb0PLV3xz" +
            "5Woy+XLf3t/9/f2U5snOzpk2fbbSSDbbwsnJqU2bsDGjR3YIb69yZqWngJ6Pi1+zdh0x/NmnHxPP/FEq/Md1a7tGRZAvyRvyOzo6" +
            "njx+ECE0euykioqKRt/X1CmThg4Z3LDZJCaTeTHhbKPlELRZSw1pWBX6rQip+hsxGAwOh+Pi4tyqVejwYW917tRR5YJa1nj/wcOj" +
            "x06mpaVXVFQwmSxra2sHe563t7e/v+/cOa/rVflRIem0zpsJU98CiruQ8Mnizw8ePPLo8RPivvF8Pv/Bw7QtW3d8tGARzQdy19Tw" +
            "r11/4yEH5+PitVxWLJYUFRUnJFz6+JMlu/f8RacZin7/Y4/8zSd8avDL1jXEP33VrhKdtYSxIrlcLhQKc3PzLlxIWPzp0oOHjlKu" +
            "8fCRYws//iwx8VJxcYlYLKmvr6+oqHiR9fJqUvK/Bw5TbiFApr8FROgaFTFp0oTWYa3Kyyu2btuZnHIdIfTo8ZNfd+3+dPFCysUm" +
            "Jl4SiyWKY+LiEt6fPYPBYKhbhPgll8nkT548WfXt93l5+QihP/f+HR7eTt1vrE6ePMm8ciWpd++e6mYgtoMQQukPXn9zftm6Zu/+" +
            "mHU/fKs4Z3Z2jlKzqTWJwlrCWxH5N3r0+PEXS5cTD3f/7fc9o0YOI+63q1ONefn5O3b+RvwqjB83ZvKkCU5OjoWFRRcvXTl46GjD" +
            "R3srNUOnljdDpr4FZGNt/c3K5T+uW9u5U0crKytvb6+vV37F4716IG98QiKdwsmfO/LJLYVFReRz9TRgMhmtWoUumD+XHHMm9hyd" +
            "lij6Y/depceNNqSYPoT3phrq0VSU1xLeiphMRuuwVv379SVeikSily+zKdSYlHRNKpUihOzsbD9eOM/d3Y3NZvv6+rw77Z2D/+4d" +
            "PGgAteYBgqkHUO/ePfv376M4xsrKKjgoiBiuqeHX1QmolVxYWPTg4auP2sS3x3E4HGL4fNwFLUto3boVOdzww00B8SCtF1kv4+Np" +
            "Base0V9LplORpaUlhRrLy8vJYSKJSDY2Nl8t+1xfzWueTD2AVKqqriYGOByOlRWXWiHn4+LJ3pZBA/tHRnQmhhMvXlbaLFdHsbOG" +
            "gfSwPzJ0yGBiYPeffyl91nGhv5ZwVSSTyR89epyQ+OqZun6+PgEBARRqdHdzIwZqavjLV6x68DDNRP40TYP5BRDxKE5iuEePrpR7" +
            "IsjNb28vr6CgwF49Xz0Gs6aGn3LtujYlZGQ8Jof9/H2pNUNRy5YhxNM48/Lyz56N0zBn63aRSmP27o9ROSchOvp0776DFf+t++ln" +
            "bZpEfy1pSY8VEW+2b/+35ny4sLq6GiEU2rLFD99/Sz76Xacao6IiyE2nlGvXP1qw+K2ho+fN/2TnL7+Rz4bX0AwK67xZMbMA4vP5" +
            "5JFsLpc7a+Z71Mp59PgJ2Ufbu3cPhFD37l3JR6E2evBFJpM/evxk245fyTHDhr5FrSVKZs+eQXxP9v61X/Mvv2IGfbhwhV5qV0Jz" +
            "LZlORbl5eTdSb1Kr0cvL8+OF85nM198UkUiUlp7x74HD78+Zv2r1d/rdEmxuzOMoGKGmhv/pZ0uzc3IRQkwmc+X/vvTz9dEwf/qD" +
            "Gw23FAjnz7/ezyc2Ong8u/Dwdrdv30UIpaRc5/P5tra2DReMjj4dHX1aaeR706fq5RAYQigwwL9/v74X4hMLi4piTilXpMQvsPWw" +
            "EeO0KZbaERnKawlvReSbLSwq2rJl59Wk5Nrauk2bt/v4eEdGdKFQ46iRw8Lbtz12Ivr69dT8/ALFuuITLvr4eM+epeKHEI6CacNs" +
            "toCqq2sWffrF4ydPEUIsFmvlimU9e3TXMD9xnKjh0SKEkEwmi0941TXg7OzUunUYMUx8EBFCYrE48eJlze1hsy1cXV369euzedNP" +
            "ip+/N54o/+YZPTKZTPVsb5o1czrxe7vv73/r60Wam2E4ellLeCvycHf/fMki8mV0zBnKNfr7+y3+ZMGBf/aePH5w5f+WtW/Xlpx0" +
            "8dIVCm0DBPPYAqqurl60+IvMZ88RQhYWFt+s/ErDmTKE1u0i1W0B3Ui9RZ5MXFZW3qefir2n83HxI0cMazi+0Z81Ozs7criG/8Z5" +
            "knyFlzweT10JPj7eQ94adCb2XFlZ+fXrqRrqMig6a8l0KnJ0dOByuUKhECFU8N/GC50aHR0dBw7o179fn3ffez8nJxchVFVVRaFh" +
            "gGAGW0CVlVWf/Jc+bLbF6lUr1KXP4CGjiN6+Ldt2IlU9tQRt+hTu339YVFRMobU8np23lxcxnJH+SPGMnrS0dHI4LCxUQyEzZkwj" +
            "rjKRSLD1Lxh0LRmtooqKCiJ9EEJW1lYUaow9ez465ozSmVlMJtPR0YEYdnZ2ptAwQDD1LaCKispFn37x4kUWQojNtvh29dfdu0XR" +
            "KVAgEFy9mkQMD+jf9+uVXylOffky+9333kcIyeXyuAsJ06ZOplDF6NHDd+z8DSFUWFS0afO2d6e9w+FwEhIvktvqPXp0c3Vx0VCC" +
            "h7v78GFDT5zUdGDLoIywloxQUVFR8eYtO8iXXaMiKdTI5/O3bvvl0KEjY8aMiozo7OHhLhAIzsfFk+cr9uzRTadWAUWmHkCJFy8R" +
            "6YMQEoslXy77n9IMe/fsCgwM0L7AS5evCoX1xDB55JXk7+/n4+Odm5uHEDofF0/tqzXx7fEZj54kJl5CCJ04GaOUI4GBAV8sWdxo" +
            "IdPfnXIm9pxIpJ8+IJV957t+3dYqtKXK+fW+ltQ1ICvrpd7/HCrratM6bML4sZTfWnZO7patO1ADYWGhU96ZqH0zNKzz5skMdsH0" +
            "S+Hse4sohevOSWTfdlbWy6dPNZ3ooQ6TyVz19fLv167q07uXh7u7paWlhYWFo6NDl86dPl288Pdd28mtdw1cXJzHjB5BoXa9MMJa" +
            "MkJFxGrv1KnDp4sXbt2ygcvlUKixV68eHy+cP3jQgJDgIFcXFy6Xw2KxHBzsO3YMX7xo4fatG5WuLwM6YUhEqq+mO+MXolNBw7I1" +
            "fTgUS9M8JwAAF+2/p/rKh2a3BQQAMB0QQAAAbCCAAADYQAABALCBAAIAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhA" +
            "AAEAsIEAAgBgAwEEAMDG1G9IZkzkHezV3csVAKBfsAX0iuLzM1Q+SwMAoHcQQAAAbGAXDBgE7M8CbZhBAD1//iI+4eKtW3cKi4qr" +
            "qqq4XK6nh3vHjh3Gjxvt5eVJzqbhOagaLF/xzZWrycTwL1vXEANK5WRn50ybPltpQTbbwsnJqU2bsDGjR3YIb69hZgaDweFw3Nxc" +
            "27drO37c6ODgIJUzk08cU1kdiclkXkw4ixAaPXYS+XArDaZOmTR3zmwty1RJZSM1U9qfteF5+Pv7NboU0nFVozf/fAihfXt/b1gR" +
            "hfY3WqxSO39ct7arwu2lv1m9NiHhEkLI0dHx5PGDSoULhfWxZ89fu3YjM/NZVXW1hQXL0cHR29srokunAQP6ubgoP+RHm/dovkx9" +
            "F0wkEs2YNXff3/+mZzwqLy+XSqW1tbWZz54fPnJsxqw5d+/dJ2bT8BxUDWpq+Neuv17kw4Urkq6naZliYrGkqKg4IeHSx58s2b3n" +
            "Lw1zyuVyoVCYnZ1z6nTsB3MXXMP3rEHjaPhXqK0upFOgulWt9OdDenpcPYVif/9jj/zNp+Cqk5p6a9I70zdu2ppy7XpJaalIJKqr" +
            "E+Tl599Ivbl9566k5BT6jTEvpr4FxGAwwsJCR48a0bZNa3d3t6qq6n8PHD567ARCSCis37Fj165ftyGNz0HVIDHxklj8xpP/4uIS" +
            "3p89g8FgqFuE+AmVyeRPnjxZ9e33eXn5CKE/9/4dHt6u4ePhiZkFAsGVq8lrv/tRLpdLJJItW3d0jdqjZQs1/GIr/rTy+XzyIfHd" +
            "ukat++FbamUajlwu17BWVWp0VVP482mDQrFPnmReuZLU6NN6U65dX/bVSuIZhy4uznPnzO4aFcHhcItLSrKzs69cSeZYcug3xryY" +
            "+hYQm83+defWYUPf8vPzJXZkPvl4vru7GzH1ZXYOOaeG9FG3ZaTwhBY2MVBYVEQ+cE4DJpPRqlXogvlzyTFnYs+pm9nKymrwoAEd" +
            "Orzad8jNzWuGD/PVZq2qpGFVU/7zaUat2D9271V6eqqSmhr+t2vWEfPY2tpu37rxrcED7e3tuVyOn69Pzx7dl325ZMiQQXppjBkx" +
            "9QBSidzc9fgvidRJf3BD3d5ZYWHRg4ev/pAT3x7H4bz68Tkfd0HLZrRu3YocfvkyW/PMio9ClclkWlZhdgoLi+Z9rPzwyA8XrtB+" +
            "rarUcFXT//OpRKFYCwsLhNCLrJfx8YkaSj5xMobPf/UIrHenvePp6WGIxpgdcwogqVRaUFC4cfO24uIShBCTyZwx410N8yuGTsPt" +
            "o/Nx8WSQDRrYPzKiMzGcePGy0kavOoq7/QzUyCZxSUkpMeDgYO/o6KhN+eaIWKsfLlxBjiGGtV+rKjVc1fT/fCpRKHbokMHEwO4/" +
            "/5JKpepKvnbt9aexX7/eBmqM2TGPAMrOzundd3C/AUMnvTP9+PFohFBIcND2bRv79dX0hyRCp3W7SJV7Z+TGrbeXV1BQIPmU3poa" +
            "fsq169q0KiPjMTns5++rbjbiUeJkf/n0aVO0KZwQHX26d9/Biv/W/fSz9osbrUwSuVa//X5H63aR2Xmvdja1X6sqNVzV9P98KlEo" +
            "tmXLkN69eiCE8vLyz56NU1dydk4uMcDlcj3c3Q3UGLNjHgHUUOaz59u2/1paWqZ5NnUdQ48eP8n+r/+od+8eCKHu3buyWCxiTKMH" +
            "GmQy+aPHT7bt+JUcM2zoWw1nI77qbw0dvWbtOrlc7uzs9OnihRMmjNVcuPmiuVZVUrmqDVERnfbPnj2DyWQghPb+tV/dtgm5/2Vt" +
            "bW3QxpgXUz8KRvDz87188bxYLCkqKjoZc/rgwSMIobS09K9WfLPrl60aFlR3Otz586/3oomfLx7PLjy83e3bdxFCKSnX+Xy+ra1t" +
            "wwKjo09HR59WGvne9KkND4E1JJVKyQ+QlgxxxMpwR8Eor1WVNKzqLVt36LEi+u0PDPDv36/vhfjEwqKimFPKbSbY2toSBx8EAoFB" +
            "G2NezGkLiM228PHx/mjeHOLvgRB69Ojxs2fP1c2v7vIumUwWn3CJGHZ2dmrdOowYJosVi8WJFy832hhXV5d+/fps3vTT7FnvqZxn" +
            "1KjhFxPO7dv7e1hYKEKosrLqp/WbLl++qrlkM6WXtaqS0qo2UEU0i501czqTyUQI7fv73/p6UcMZ/Hx9iAGBQFBYVGTQxpgR89gC" +
            "UtKyZYvLV5KI4aLiEsVzi0kND3uRJwrdSL1FnkNcVlbep5+KvafzcfEjRwxrOF7XzQcmk+Hv77f6m/9NmTZTLBYjhDZt2R4VFUEe" +
            "0Wgy6KxVldStar1XpJdifXy8h7w16EzsubKy8uuqzjXt2jWSPKSVmHj5nclvG64xZsSctoBIT58+I4ednZ3I4cFDRhG9qlu27dSw" +
            "uDb7z/fvPywqKqbTSEXu7m4jhg8hhktLy86eU9tVab6MtlYNVBH9YmfMmMZmWyCEJBIV3UBjRo8k95j+3v9vQYGms8ON/xHFxdS3" +
            "gDZt3i5H8j69enp7ezk5OZaWlkXHnLl0+Qox1d/fr2WLEJ0KFAgEV6++2noa0L/v1yu/Upz68mX2u++9jxCSy+VxFxKmTZ2sjzeB" +
            "EEIT3x5/MvoUcR7awUNHR44YTnRbNg1GW6sGqkgvxXq4uw8fNvTEyRiVU+3sbFcsX/rV8pUymbymhv/RwsUfzn2/a1Qkh2NZWlqW" +
            "nZNz+fLV8PD2Q94ahOsjioWpB1BlVWVCwiXi0LsSV1eX1av+p+6cdOLiDKUxCKFLl68KhfXEGPK4Jsnf38/Hxzs3Nw8hdD4uXo9/" +
            "XW9vr549uhN7jrm5eVeTksn9eQ1UdsTu+nVbq9CWlFtCp0x1y2ZlvTTOWqX55zNo+9Mf3BgyMGrIwCjF06AUde8W9eO6tWu/+7Gi" +
            "orK0tGzN2nVKM7RqFUr/PZoXU98F+3TRx198vrhb1yhvby8Oh8Nms11cnLt06fTxwvn79+0ODPDXsKzikS9yWOHcdosohSuYST17" +
            "dCcGsrJePn2aqZ+3gRBCaPKk17v9Bw4e1mPJ2BltrRqoIvrFKv7akbdVaCgyosvBf/ctXrSwa9dIFxdnNpttZWXl5eUZEdF5/rwP" +
            "unfvqpfGmBGGRMRXOeGMn267NsOyNa0IxdI0zwmAOVK5uW12tP+e6isfTH0LCADQhEEAAaAHKvf3QaNMvRMaAHMBuUMBbAEBALCB" +
            "AAIAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEEAMAGAggAgA0EEAAAGwggAAA2EEAAAGwggAAA" +
            "2MANyZomdc+kBsCkwBZQE6TumdQAmBoIoKZG5TOpsbQEgEZBAAEAsIEAAgBgAwHU1DTsdYZ+aGCyIICaIHhGFTAXcBi+aYLcASql" +
            "P7hhUp8N2AICoLkgjoea1FFRCCAAmgti2we2gAAAeJhU+iAIIAAARhBAAABsIIAAANhAAAEAsIEAAgBgY9InIp7xC8HdBACagmHZ" +
            "mbiboBpsAQEAsIEAAgBgY9K7YCa73QgA0AvYAgIAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEE" +
            "AMAGAggAgA0EEAAAGwggAAA2EEAAAGwggAAA2EAAAQCwMekbkpmFvv2HyGQyYvjvv/7w8/MlJyWnXP9y2f+IYT9fn7/37VZckM/n" +
            "Hz8Rk5xyPTs7u7a2jsPhWFtb8Xg8Ly9PL0/PaVMnOTo6KtV1I/VmYuKlBw/Ty8rK6+vrbW1tvDw9O3RoP2L4UB8fbwqNLywsij17" +
            "/v79h9nZOdU1NXK53M7O1s7OztPDo3XrVuHh7TqEt1f5TlX64/edLUKCG87s4e6+/+/dbDabnPPXXX/s/+cgMfzF54tHDB9KswoC" +
            "k8mwsrL29HBv377dmNEjAgL81ZWTl5f/ztQZimP2/vlboKr5Nfx9AX0QQHhkZb38dMmXpaVl5BiBQCAQCMrKyl+8yEIIDRkySDGA" +
            "ioqKv1n9XVpaumIhlZVVlZVV6RmPDhw8PG7s6Pnz5lhYaPsHFQrrd+zcFR1zWuk7XFZWXlZWnpX1MuXa9YahSU1hUdGJkzFvTxhH" +
            "vyjNZDJ5bW1t5rPnmc+en4w+tfyrLwYO6Kdyztiz55XGnDsX9+Hc9w3dQqAEAggDmUz+9TdriPSxt7f/fMmiDuHtOBxObm7e5StJ" +
            "x09EV1ZWKc5fVFQ858OFFRUVCCEGgzHlnYmjR49wdnJ69vzFrl27b966LZPJjxw9kZ9f8N3a1Uwmo9EGCASCTxZ9/ujxE+Kln5/v" +
            "e+9O7dSpA4/Hq6mpTkt/FJ+QePHiFQ0l6LotsO/vf4cPG2ptbaX9IjpVQcxcXl5+6PCxf/49hBCSSqXrN2yKioyws7NVmlkul58/" +
            "H6808nxc/JwPZjGZ0ClhVLC6MUhPz3iR9ZIYnjZlUu9ePXg8HofDCQ4Omjnj3UMH/p40cTxL4Zuw+tvvifRBCM14b9rcObM93N3Z" +
            "bHar0JbrflgTFhZKTEpOuX7o8BFtGrDup5/J9Gnfru3vu7YPGtTf2dmJzbZwcnLq1bP7NyuX//Xnb+3at9XXW66srDp4SKu20eHk" +
            "5DTng9nu7m7Ey7o6we07dxrOdvfu/cKiImKY3DEsLS27eeu2oVsIlEAAYfAyO4cctrK2VprK5XI+mj83KCiQeHnz1u0HD9OIYR6P" +
            "N3XKJMWZ2WyLOR/MIl/u/+eQSCTSXPujx08SEi4RwywWa/lXX3C53Iaz+fn5Lv38U63ej3YOHjqitGVnCEwmw9/Pj3ypuJNLij33" +
            "ev9r7pzZ5PDZs3EGbRtoCAIIA8W9pH/+PfjwYbqGma9cTSaHo6K6WFpaKs3QsUMHW9tXexlVVVVkWqkTn3CRHI7o0snT00O7VlNk" +
            "Y2PdokUIQqiuTvDX3/8YtC6CTP66V8ve3l5pqlAovHTpKjHs7u729oSx3t5exMsrV5Nra2uN0EJAggDCoFWrUHI4P79g/oJFEye/" +
            "u3rND0eOHH+a+Uxp5kePHpPDQYGBDUtjMhkBAX4q51dJMe9atw7TqeWUMOZ8MJMYOnnyFLnvYyAymTz7vw1MJpPZtk1rpRkuXroi" +
            "EAiI4QH9+zIYjAH9+xIv6+vrEy9eNmjzgBLohMYgMMC/X9/eip/1wsKiwsKiCxcSEEJ+vj6zZ73Xr18fYpLibguPZ6eyQHsejxyu" +
            "qKjUXDvZnYQQclI40CaVSvsNGKo088IFH6o8ejVt+mylMe3attm+baPKGqMiIzp2CL9z955YLN6956+vvvxccwspVEEoLy//9+CR" +
            "4uIS4uWE8WM8PNyV5jl77vV+1sCB/RFCAwf0+2vfq02zs2fjyHMCgBFAAOGx/KsvnJycTpyMkUqlSpOyc3K/XrW2tKyM+ObL5fJG" +
            "S1Och8Fo5CjYGwU2NrO+zJkza978TxBC589fmDJ5ot7LV0orJyenqVMmNozO4uKSu3fvEcP+/n4hwUEIoYAA/+DgoGfPniOE7j94" +
            "mJef7+3lpfcWApUggPCwtLT85OP5706bfPlK0p279x88eKjUXfr7H3vHjB7JZrMdHR0KC1/ttlRX16gsrbrm9XgHB+VeDyVOTk4F" +
            "BYXEsOLWEIvFunzxPELor33//P7Hn5oL0fUwfJvWYb16dr9yNVkmk+/6bY+/f+PL0jnrTywW8fm1crlcKY7PnouTyV7l76CB/cnx" +
            "Awf0JQIIIXTu3IVZM6dTqxfoCgKILktLS6FQSAwrbc4ovuRwOA2XdXJyGjN65JjRIxFCTzOf/fPPQbKHWCAQZL3MbhES3KpVaEbG" +
            "q26d5y9eNCxEJpNnZWWTLxU7mFRq2yaMPKExPf2R5pn1aM4Hs5KSr8lksqtJyXx++8YX0MXff/3h6emRnv5ozXfrioqKa2r4e/7c" +
            "V1dX99H8uYqznTt/gRz+/Y8/Vebs2XNxM2e82+iGJNAL6ISmy9nZiRxWOsxcUV6hcjaVWoQEr/zfMi8vz9ej5HKEUK+e3ckRN27c" +
            "EovFSgvevXuPz+cTw/b29u3attFcEdnnihBKvXmrpKRU8/z64u/vN+StQcTw3Xv39V4+m80OD2/37eqV5EHGQ4ePKR4TTEtLz8nJ" +
            "bbScwsKie/cf6L15QCUIILo6dexADt+6/cZpb4ovOyrMdvv23R07f2t4xJfBYLBYLGKYxWIRYdSlcycyU6qqqv49cFhxEYlE8tvv" +
            "e8iXU6dMbHicXkmrVqFkD7dEIvl+3fqGoWYgs2ZOV7wizBBahbYc8N/lF3K5/Pff/yQnxSp0P+/ft/vyxfOK/w4d2EdOhROCjAYC" +
            "iK5JE8ez2a/2ZA8dPhp79nx1dXVZWfn+fw5cuvzqagYHB/uRI14fWxFLxAcOHh43YcrPG7dev5FaUVEpFksKC4u2bNtJ/kT37NHd" +
            "xsaGGF75v2XkdWG79+zd9dvuoqJisVj8+MnTL75ckZaeQUzq3i1q4tsTtGnz0s8/Jc7NQQjdvHl73kefXLmaXF1dLRZL8vLzH/93" +
            "krTeubm5jhs7ykCFk957dyq5EXTn7j1ia0ssFpOnX7q4OPv6+igt5eHhTh4yS7x4WSisN3Q7AYI+IPr8/Hy/Xrn8u+9/rKsTCIX1" +
            "3/+wXmkGFxfn79Z8Q54rSBIIBCdOxpw4GdOwzMDAgE8XLyBfuru7/frLllWrv09LS5fJ5H/vP/D3/gOK8zOZjLFjRn80f442F4Ih" +
            "hKytrbZv/XnT5u2xZ8/L5fInTzKXr/hGmwVJDY+RI4QWffLRuLGjNS/47rR3Tp2Ora2tM1wVfn6+/fv1vRCfSLzcs2ff5k0/Xb2a" +
            "TO6oduwYrnLBTh07nIk9hxASCASXr1wdPGiAvpoE1IEA0oPevXq0Dtt96nTszVu3s7Nz+PxaBoPB49kFBgZ06xo5bOhb5LYMIaxV" +
            "q6VffJaZ+Szz2bPSkjJ+bW1tbS2DwbC35wUHBfXq2X3o0LfIrSqCh7v7zu2bbqTeTEi49PBhWll5uVBYb2tr6+Xl0bFDOIXbcXC5" +
            "3C+XfjZlyqTY2PN3793Py8vj82vZbLY9j2fHs/P0cG/btnW7dm1DW7bQwwpSwOPx3pk8sdGjbDS9N31qQuJF4oDXnbv37ty9p7j/" +
            "1bGD6gDq2DGcCCCEUGzs+YYBBPSOIRHxVU444xeiU0HDsjM1TFUsTfOcAABctP+e6isfMGwB6dp0AEBTBZ3QAABsIIAAANhAAAEA" +
            "sDFSHxB0PAMAGoItIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEEAMAGAggAgA0EEAAAGwggAAA2ejsTGq5xBwDoCraAAADYQAAB" +
            "ALCBAAIAYAMBBADABgIIAIANBBAAABsIIAAANhBAAABsIIAAANhAAAEAsIEAAgBgAwEEAMAGAggAgA0EEAAAGwggAAA2DImIj7sN" +
            "AIBmCraAAADYQAABALCBAAIAYAMBBADABgIIAIANBBAAABsIIAAANv8H3mL3JTER+WwAAAAASUVORK5CYII=";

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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
            byte[] pngBytes = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), pngBytes))
            {
                File.WriteAllBytes(fullPath, pngBytes);
            }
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
