using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Procedural mesh &amp; PBR texture generator for the hand-dug Sewer Tunnel cavern
    /// (Phase 1 visual overhaul, following the ElRimanSkeletalLegMeshGenerator pattern).
    ///
    /// Generates:
    ///   - 4 sculpted 3D cavern shell variants (organic irregular earthen/rocky walls and
    ///     hand-carved arched ceiling — zero sharp 90-degree box corners, seamless end rings).
    ///   - 2 bumpy packed-earth floor mesh variants with real-world meter UVs.
    ///   - 1 sculpted 90-degree corner cavern lining (East/South walls + rocky vaulted ceiling,
    ///     open toward West entry and North ramp).
    ///   - 3 faceted subterranean boulder meshes for rocks half-embedded in walls and bases.
    ///   - 6 seamless 512x512 procedural Albedo + Normal Map PNG pairs representing geological
    ///     zones along the 560 m tunnel: dry sandy earth, dark wet river clay, fractured rocky
    ///     caliche/terracotta, gravelled dirt floor, rough-hewn timber, and weathered stone.
    /// </summary>
    public static class SewerTunnelCavernMeshGenerator
    {
        public const string MeshDir = "Assets/Meshes/SewerTunnel";
        public const string TexDir = "Assets/Textures/SewerTunnel";
        public const string MatDir = "Assets/Settings";

        public const int ShellVariantCount = 4;
        public const int FloorVariantCount = 2;
        public const int BoulderVariantCount = 3;

        private const int TexSize = 512;

        // Avoids regenerating identical textures/meshes 6+ times in a single EditMode test run
        // while guaranteeing fresh assets on every new Unity Editor / batchmode migrate session.
        private static bool _assetsVerifiedThisSession = false;

        public sealed class CavernAssetBundle
        {
            public Mesh[] ShellMeshes;
            public Mesh[] FloorMeshes;
            public Mesh[] BoulderMeshes;
            public Mesh CornerShellMesh;
            public Mesh WestPortalShellMesh;
            public Mesh RestChamberShellMesh;
            public Mesh RestChamberFloorMesh;

            // World-scale grain-matched chamfered timber meshes (wood fibers strictly along long axis)
            public Mesh TimberPostMesh;
            public Mesh TimberCapXMesh;
            public Mesh TimberCapZMesh;
            public Mesh TimberStepMesh;

            // Professional sculpted excavation tool & prop meshes
            public Mesh PickaxeHeadMesh;
            public Mesh ShovelBladeMesh;
            public Mesh WheelbarrowTrayMesh;
            public Mesh WheelbarrowDirtMesh;
            public Mesh BucketMesh;
            public Mesh DirtSackMesh;
            public Mesh DeskLampShadeMesh;
            public Mesh CotPillowMesh;
            public Mesh HangingCoatMesh;
            public Mesh HangingShirtMesh;
            public Mesh JerrycanBodyMesh;

            // Six wall/ceiling materials across 3 geological zones (A/B tonal pairs per zone)
            // so color and texture naturally shift from dry earth -> dark wet clay -> caliche rock.
            public Material DryEarthMatA;
            public Material DryEarthMatB;
            public Material WetClayMatA;
            public Material WetClayMatB;
            public Material CalicheRockMatA;
            public Material CalicheRockMatB;

            public Material FloorEarthMat;
            public Material WheelbarrowSoilMat;
            public Material TimberRoughMat;
            public Material BoulderRockMat;
            public Material DarkEarthBackingMat;

            // Phase 3 materials (rest chamber, generator, fuel cans, hanging cable & bulbs, props)
            public Material BulbGlassOffMat;
            public Material BulbGlassOnMat;
            public Material BulbGlassDeadMat;
            public Material GeneratorRedMat;
            public Material JerrycanRedMat;
            public Material DarkMetalMat;
            public Material IndustrialSteelDoorMat;
            public Material CableBlackMat;
            public Material CableOrangeMat;
            public Material LedOffMat;
            public Material LedOnMat;
            public Material CandleWaxMat;
            public Material CandleFlameMat;
            public Material FabricOliveMat;
            public Material FabricClothMat;
            public Material PaperMapMat;
            public Material RadioFaceMat;
            public Material WaterJugMat;
            public Material LampShadeGreenMat;
            public Material BrassMat;
            public Material OutletIvoryMat;
            public Material HardHatYellowMat;

            // Dedicated tool & prop PBR materials
            public Material ToolSteelMat;
            public Material ToolWoodMat;
            public Material RustIronMat;
            public Material BurlapSackMat;
            public Material RubberTireMat;

            // Phase 4 materials (El Paso — E 6th Ave street, sidewalks, facades, barricades & street sign)
            public Material AsphaltMat;
            public Material SidewalkConcreteMat;
            public Material FacadeBrickMat;
            public Material FacadeStuccoCreamMat;
            public Material FacadeStuccoTanMat;
            public Material FacadeBlockGrayMat;
            public Material WindowDarkMat;
            public Material StreetPaintYellowMat;
            public Material StreetPaintWhiteMat;
            public Material BarricadeOrangeMat;
            public Material StreetSignE6thMat;
            public Material StreetLampGlowMat;
            public Material CastIronMat;

            // El Paso municipal storm-drain junction (MH-604 beneath E 6th Ave)
            public Mesh ElPasoManholeRiserMesh;
            public Mesh ElPasoCeilingMesh;
            public Material ElPasoConcreteMat;
            public Material ElPasoConcreteDarkMat;
            public Material ElPasoWaterMat;
            public Material ElPasoGalvanizedMat;
            public Material ElPasoPushBarMat;
            public Material ElPasoCageLampMat;
            public Material ElPasoStencilSignMat;
            public Material ElPasoCamoPanelMat;
            public Material ElPasoBarricadeSignMat;
            public Material ElPasoOneWayDoorSignMat;
        }

        public static string GetShellMeshPath(int variant) => $"{MeshDir}/M_SewerTunnel_CavernShell_V{variant}.asset";
        public static string GetFloorMeshPath(int variant) => $"{MeshDir}/M_SewerTunnel_CavernFloor_V{variant}.asset";
        public static string GetBoulderMeshPath(int variant) => $"{MeshDir}/M_SewerTunnel_Boulder_V{variant}.asset";
        public static string CornerShellMeshPath => $"{MeshDir}/M_SewerTunnel_CavernCorner.asset";
        public static string WestPortalShellMeshPath => $"{MeshDir}/M_SewerTunnel_CavernShell_WestPortal.asset";
        public static string RestChamberShellMeshPath => $"{MeshDir}/M_SewerTunnel_RestChamberShell.asset";
        public static string RestChamberFloorMeshPath => $"{MeshDir}/M_SewerTunnel_RestChamberFloor.asset";
        public static string TimberPostMeshPath => $"{MeshDir}/M_SewerTunnel_TimberPost.asset";
        public static string TimberCapXMeshPath => $"{MeshDir}/M_SewerTunnel_TimberCapX.asset";
        public static string TimberCapZMeshPath => $"{MeshDir}/M_SewerTunnel_TimberCapZ.asset";
        public static string TimberStepMeshPath => $"{MeshDir}/M_SewerTunnel_TimberStep.asset";
        public static string PickaxeHeadMeshPath => $"{MeshDir}/M_SewerTunnel_PickaxeHead.asset";
        public static string ShovelBladeMeshPath => $"{MeshDir}/M_SewerTunnel_ShovelBlade.asset";
        public static string WheelbarrowTrayMeshPath => $"{MeshDir}/M_SewerTunnel_WheelbarrowTray.asset";
        public static string WheelbarrowDirtMeshPath => $"{MeshDir}/M_SewerTunnel_WheelbarrowDirt.asset";
        public static string BucketMeshPath => $"{MeshDir}/M_SewerTunnel_Bucket.asset";
        public static string DirtSackMeshPath => $"{MeshDir}/M_SewerTunnel_DirtSack.asset";
        public static string DeskLampShadeMeshPath => $"{MeshDir}/M_SewerTunnel_DeskLampShade.asset";
        public static string CotPillowMeshPath => $"{MeshDir}/M_SewerTunnel_CotPillow.asset";
        public static string HangingCoatMeshPath => $"{MeshDir}/M_SewerTunnel_HangingCoat.asset";
        public static string HangingShirtMeshPath => $"{MeshDir}/M_SewerTunnel_HangingShirt.asset";
        public static string JerrycanBodyMeshPath => $"{MeshDir}/M_SewerTunnel_JerrycanBody.asset";
        public static string ElPasoManholeRiserMeshPath => $"{MeshDir}/M_SewerTunnel_ElPasoManholeRiser.asset";
        public static string ElPasoCeilingMeshPath => $"{MeshDir}/M_SewerTunnel_ElPasoCeiling.asset";

        public static CavernAssetBundle EnsureAllAssets(bool forceRegenerate = false)
        {
            bool rebuild = forceRegenerate || !_assetsVerifiedThisSession;

            EnsureAssetFolder(MeshDir);
            EnsureAssetFolder(TexDir);
            EnsureAssetFolder(MatDir);

            var bundle = new CavernAssetBundle
            {
                ShellMeshes = new Mesh[ShellVariantCount],
                FloorMeshes = new Mesh[FloorVariantCount],
                BoulderMeshes = new Mesh[BoulderVariantCount],
            };

            // 1. Procedural meshes
            for (int i = 0; i < ShellVariantCount; i++)
            {
                bundle.ShellMeshes[i] = EnsureMeshAsset(GetShellMeshPath(i), () => BuildCavernShellMesh(101 + i * 37), rebuild);
            }
            for (int i = 0; i < FloorVariantCount; i++)
            {
                bundle.FloorMeshes[i] = EnsureMeshAsset(GetFloorMeshPath(i), () => BuildCavernFloorMesh(307 + i * 53), rebuild);
            }
            for (int i = 0; i < BoulderVariantCount; i++)
            {
                bundle.BoulderMeshes[i] = EnsureMeshAsset(GetBoulderMeshPath(i), () => BuildBoulderMesh(509 + i * 71), rebuild);
            }
            bundle.CornerShellMesh = EnsureMeshAsset(CornerShellMeshPath, () => BuildCornerCavernMesh(811), rebuild);
            bundle.WestPortalShellMesh = EnsureMeshAsset(WestPortalShellMeshPath, () => BuildWestPortalCavernShellMesh(919), rebuild);
            bundle.RestChamberShellMesh = EnsureMeshAsset(RestChamberShellMeshPath, () => BuildRestChamberShellMesh(947), rebuild);
            bundle.RestChamberFloorMesh = EnsureMeshAsset(RestChamberFloorMeshPath, () => BuildRestChamberFloorMesh(977), rebuild);

            // 1b. World-scale grain-matched chamfered timber beams & sculpted excavation tools
            bundle.TimberPostMesh = EnsureMeshAsset(TimberPostMeshPath, () => BuildTimberBeamMesh(1, 1.85f, 0.13f), rebuild);
            bundle.TimberCapXMesh = EnsureMeshAsset(TimberCapXMeshPath, () => BuildTimberBeamMesh(0, 1.32f, 0.13f), rebuild);
            bundle.TimberCapZMesh = EnsureMeshAsset(TimberCapZMeshPath, () => BuildTimberBeamMesh(2, 1.32f, 0.13f), rebuild);
            bundle.TimberStepMesh = EnsureMeshAsset(TimberStepMeshPath, () => BuildTimberBeamMesh(0, 1.44f, 0.36f), rebuild);
            bundle.PickaxeHeadMesh = EnsureMeshAsset(PickaxeHeadMeshPath, BuildPickaxeHeadMesh, rebuild);
            bundle.ShovelBladeMesh = EnsureMeshAsset(ShovelBladeMeshPath, BuildShovelBladeMesh, rebuild);
            bundle.WheelbarrowTrayMesh = EnsureMeshAsset(WheelbarrowTrayMeshPath, BuildWheelbarrowTrayMesh, rebuild);
            bundle.WheelbarrowDirtMesh = EnsureMeshAsset(WheelbarrowDirtMeshPath, BuildWheelbarrowDirtMesh, rebuild);
            bundle.BucketMesh = EnsureMeshAsset(BucketMeshPath, BuildBucketMesh, rebuild);
            bundle.DirtSackMesh = EnsureMeshAsset(DirtSackMeshPath, BuildDirtSackMesh, rebuild);
            bundle.DeskLampShadeMesh = EnsureMeshAsset(DeskLampShadeMeshPath, BuildDeskLampShadeMesh, rebuild);
            bundle.CotPillowMesh = EnsureMeshAsset(CotPillowMeshPath, BuildCotPillowMesh, rebuild);
            bundle.HangingCoatMesh = EnsureMeshAsset(HangingCoatMeshPath, () => BuildHangingGarmentMesh(isCoat: true), rebuild);
            bundle.HangingShirtMesh = EnsureMeshAsset(HangingShirtMeshPath, () => BuildHangingGarmentMesh(isCoat: false), rebuild);
            bundle.JerrycanBodyMesh = EnsureMeshAsset(JerrycanBodyMeshPath, BuildJerrycanBodyMesh, rebuild);
            bundle.ElPasoManholeRiserMesh = EnsureMeshAsset(ElPasoManholeRiserMeshPath, BuildElPasoManholeRiserMesh, rebuild);
            bundle.ElPasoCeilingMesh = EnsureMeshAsset(ElPasoCeilingMeshPath, BuildElPasoCeilingMesh, rebuild);

            // 2. Seamless 512x512 Albedo + Normal textures + Phase 3 hand-drawn map & radio face textures
            EnsureTexturePair("T_SewerTunnel_DryEarth", 1001, SurfaceKind.DryEarth, rebuild, out Texture2D dryAlb, out Texture2D dryNrm);
            EnsureTexturePair("T_SewerTunnel_WetClay", 2002, SurfaceKind.WetClay, rebuild, out Texture2D wetAlb, out Texture2D wetNrm);
            EnsureTexturePair("T_SewerTunnel_CalicheRock", 3003, SurfaceKind.CalicheRock, rebuild, out Texture2D rockAlb, out Texture2D rockNrm);
            EnsureTexturePair("T_SewerTunnel_FloorEarth", 4004, SurfaceKind.FloorEarth, rebuild, out Texture2D flrAlb, out Texture2D flrNrm);
            EnsureTexturePair("T_SewerTunnel_FineSoil", 4111, SurfaceKind.FineSoil, rebuild, out Texture2D fineSoilAlb, out Texture2D fineSoilNrm);
            EnsureTexturePair("T_SewerTunnel_Timber", 5005, SurfaceKind.TimberRough, rebuild, out Texture2D timAlb, out Texture2D timNrm);
            EnsureTexturePair("T_SewerTunnel_Boulder", 6006, SurfaceKind.BoulderStone, rebuild, out Texture2D bldAlb, out Texture2D bldNrm);
            EnsureTexturePair("T_SewerTunnel_ElPasoConcrete", 7007, SurfaceKind.ElPasoConcrete, rebuild, out Texture2D epConcAlb, out Texture2D epConcNrm);
            EnsureTexturePair("T_SewerTunnel_SteelDoor", 7213, SurfaceKind.IndustrialSteel, rebuild, out Texture2D steelDoorAlb, out Texture2D steelDoorNrm);
            EnsureTexturePair("T_SewerTunnel_WovenFabric", 7309, SurfaceKind.WovenFabric, rebuild, out Texture2D fabricAlb, out Texture2D fabricNrm);
            EnsureTexturePair("T_SewerTunnel_JerrycanRed", 7417, SurfaceKind.JerrycanMetal, rebuild, out Texture2D jerryAlb, out Texture2D jerryNrm);
            Texture2D handMapTex = EnsureHandDrawnMapTexture(rebuild);
            Texture2D radioFaceTex = EnsureRadioFaceTexture(rebuild);

            // 3. PBR Materials (URP/Lit with _BaseMap, _BumpMap, _BumpScale, _NORMALMAP)
            // Keep SewerTunnel_Dirt.mat, SewerTunnel_DirtDark.mat, SewerTunnel_Timber.mat updated too
            // so every legacy reference immediately benefits from full procedural textures + normals.
            bundle.DryEarthMatA = EnsurePbrMaterial($"{MatDir}/SewerTunnel_Dirt.mat",
                new Color(1.00f, 0.96f, 0.91f), dryAlb, dryNrm, 1.50f, 0.08f, Vector2.one);
            bundle.DryEarthMatB = EnsurePbrMaterial($"{MatDir}/SewerTunnel_DryEarthB.mat",
                new Color(0.86f, 0.78f, 0.71f), dryAlb, dryNrm, 1.55f, 0.06f, Vector2.one);

            bundle.WetClayMatA = EnsurePbrMaterial($"{MatDir}/SewerTunnel_WetClayA.mat",
                new Color(0.95f, 0.93f, 0.92f), wetAlb, wetNrm, 1.60f, 0.26f, Vector2.one);
            bundle.WetClayMatB = EnsurePbrMaterial($"{MatDir}/SewerTunnel_WetClayB.mat",
                new Color(0.80f, 0.82f, 0.85f), wetAlb, wetNrm, 1.65f, 0.32f, Vector2.one);

            bundle.CalicheRockMatA = EnsurePbrMaterial($"{MatDir}/SewerTunnel_CalicheRockA.mat",
                new Color(0.98f, 0.94f, 0.90f), rockAlb, rockNrm, 1.75f, 0.12f, Vector2.one);
            bundle.CalicheRockMatB = EnsurePbrMaterial($"{MatDir}/SewerTunnel_CalicheRockB.mat",
                new Color(0.88f, 0.82f, 0.78f), rockAlb, rockNrm, 1.75f, 0.10f, Vector2.one);

            bundle.FloorEarthMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_FloorEarth.mat",
                new Color(0.96f, 0.93f, 0.89f), flrAlb, flrNrm, 1.35f, 0.10f, Vector2.one);

            bundle.WheelbarrowSoilMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_WheelbarrowSoil.mat",
                new Color(0.92f, 0.88f, 0.84f), fineSoilAlb, fineSoilNrm, 1.25f, 0.05f, new Vector2(1.4f, 1.4f));

            bundle.TimberRoughMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_Timber.mat",
                new Color(0.96f, 0.92f, 0.86f), timAlb, timNrm, 1.15f, 0.16f, Vector2.one);

            bundle.BoulderRockMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_Boulder.mat",
                new Color(0.95f, 0.94f, 0.92f), bldAlb, bldNrm, 1.65f, 0.14f, Vector2.one);

            bundle.DarkEarthBackingMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_DirtDark.mat",
                new Color(0.72f, 0.68f, 0.65f), wetAlb, wetNrm, 1.30f, 0.08f, Vector2.one);

            // 4. Phase 3 Rest Chamber, Generator & Hanging Bulb Materials
            bundle.BulbGlassOffMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_BulbGlass_Off.mat",
                new Color(0.24f, 0.22f, 0.19f), 0.35f, 0.05f, false, Color.black);
            bundle.BulbGlassOnMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_BulbGlass_On.mat",
                new Color(1.00f, 0.88f, 0.62f), 0.45f, 0.0f, true, new Color(2.35f, 1.55f, 0.68f));
            bundle.BulbGlassDeadMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_BulbGlass_Dead.mat",
                new Color(0.11f, 0.10f, 0.10f), 0.22f, 0.08f, false, Color.black);
            bundle.GeneratorRedMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_GenRed.mat",
                new Color(0.48f, 0.12f, 0.10f), 0.28f, 0.22f, false, Color.black);
            bundle.JerrycanRedMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_JerrycanRed.mat",
                new Color(0.92f, 0.88f, 0.86f), jerryAlb, jerryNrm, 0.85f, 0.26f, Vector2.one);
            bundle.JerrycanRedMat.SetFloat("_Metallic", 0.32f);
            bundle.DarkMetalMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_DarkMetal.mat",
                new Color(0.18f, 0.19f, 0.21f), 0.34f, 0.55f, false, Color.black);
            bundle.IndustrialSteelDoorMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_SteelDoor.mat",
                new Color(0.86f, 0.88f, 0.89f), steelDoorAlb, steelDoorNrm, 0.85f, 0.30f, new Vector2(1.0f, 1.6f));
            bundle.IndustrialSteelDoorMat.SetFloat("_Metallic", 0.64f);
            bundle.CableBlackMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_CableBlack.mat",
                new Color(0.08f, 0.08f, 0.09f), 0.14f, 0.05f, false, Color.black);
            bundle.CableOrangeMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_CableOrange.mat",
                new Color(0.68f, 0.28f, 0.08f), 0.24f, 0.04f, false, Color.black);
            bundle.LedOffMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_GenLed_Off.mat",
                new Color(0.14f, 0.16f, 0.14f), 0.40f, 0.0f, false, Color.black);
            bundle.LedOnMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_GenLed_On.mat",
                new Color(0.55f, 0.95f, 0.42f), 0.40f, 0.0f, true, new Color(0.65f, 1.85f, 0.45f));
            bundle.CandleWaxMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_CandleWax.mat",
                new Color(0.76f, 0.70f, 0.58f), 0.22f, 0.0f, false, Color.black);
            bundle.CandleFlameMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_CandleFlame.mat",
                new Color(1.00f, 0.78f, 0.32f), 0.10f, 0.0f, true, new Color(2.60f, 1.35f, 0.32f));
            bundle.FabricOliveMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_FabricOlive.mat",
                new Color(0.32f, 0.38f, 0.27f), fabricAlb, fabricNrm, 0.95f, 0.06f, new Vector2(2.6f, 2.6f));
            bundle.FabricClothMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_FabricCloth.mat",
                new Color(0.72f, 0.65f, 0.53f), fabricAlb, fabricNrm, 0.85f, 0.06f, new Vector2(2.4f, 2.4f));
            bundle.PaperMapMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_PaperMap.mat",
                new Color(0.95f, 0.92f, 0.86f), handMapTex, null, 0.0f, 0.08f, Vector2.one);
            bundle.RadioFaceMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_RadioFace.mat",
                Color.white, radioFaceTex, null, 0.0f, 0.25f, Vector2.one);
            bundle.WaterJugMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_WaterJug.mat",
                new Color(0.56f, 0.67f, 0.74f), 0.46f, 0.0f, false, Color.black);
            bundle.LampShadeGreenMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_LampShadeGreen.mat",
                new Color(0.11f, 0.26f, 0.18f), 0.48f, 0.36f, false, Color.black);
            bundle.BrassMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_Brass.mat",
                new Color(0.62f, 0.48f, 0.22f), 0.48f, 0.76f, false, Color.black);
            bundle.OutletIvoryMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_OutletIvory.mat",
                new Color(0.76f, 0.73f, 0.66f), 0.26f, 0.0f, false, Color.black);
            bundle.HardHatYellowMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_HardHatYellow.mat",
                new Color(0.68f, 0.50f, 0.10f), 0.36f, 0.04f, false, Color.black);

            // 4b. Dedicated PBR materials for forged steel tools, oiled hickory handles, rusted iron & burlap sacks
            bundle.ToolSteelMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_ToolSteel.mat",
                new Color(0.26f, 0.27f, 0.29f), 0.46f, 0.80f, false, Color.black);
            bundle.ToolWoodMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_ToolWood.mat",
                new Color(0.76f, 0.58f, 0.40f), timAlb, timNrm, 0.75f, 0.28f, new Vector2(0.45f, 1.15f));
            bundle.RustIronMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_RustIron.mat",
                new Color(0.28f, 0.21f, 0.17f), bldAlb, bldNrm, 0.42f, 0.30f, new Vector2(1.8f, 1.8f));
            bundle.RustIronMat.SetFloat("_Metallic", 0.58f);
            bundle.BurlapSackMat = EnsurePbrMaterial($"{MatDir}/SewerTunnel_BurlapSack.mat",
                new Color(0.64f, 0.54f, 0.40f), dryAlb, dryNrm, 0.85f, 0.05f, new Vector2(2.2f, 2.2f));
            bundle.RubberTireMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/SewerTunnel_RubberTire.mat",
                new Color(0.07f, 0.07f, 0.08f), 0.12f, 0.02f, false, Color.black);

            // 5. Phase 4 El Paso (E 6th Ave) Surface Materials & Procedural Street Sign
            Texture2D e6thSignTex = EnsureElPasoStreetSignTexture(rebuild);
            bundle.AsphaltMat = EnsurePbrMaterial($"{MatDir}/ElPaso_E6th_Asphalt.mat",
                new Color(0.24f, 0.24f, 0.25f), flrAlb, flrNrm, 0.45f, 0.12f, new Vector2(12f, 3f));
            bundle.SidewalkConcreteMat = EnsurePbrMaterial($"{MatDir}/ElPaso_E6th_Sidewalk.mat",
                new Color(0.68f, 0.65f, 0.60f), bldAlb, bldNrm, 0.30f, 0.08f, new Vector2(10f, 2f));
            bundle.FacadeBrickMat = EnsurePbrMaterial($"{MatDir}/ElPaso_E6th_Brick.mat",
                new Color(0.56f, 0.30f, 0.22f), rockAlb, rockNrm, 0.65f, 0.08f, new Vector2(3f, 2f));
            bundle.FacadeStuccoCreamMat = EnsurePbrMaterial($"{MatDir}/ElPaso_E6th_StuccoCream.mat",
                new Color(0.76f, 0.70f, 0.59f), dryAlb, dryNrm, 0.35f, 0.06f, new Vector2(3f, 2f));
            bundle.FacadeStuccoTanMat = EnsurePbrMaterial($"{MatDir}/ElPaso_E6th_StuccoTan.mat",
                new Color(0.66f, 0.54f, 0.42f), dryAlb, dryNrm, 0.42f, 0.06f, new Vector2(3f, 2f));
            bundle.FacadeBlockGrayMat = EnsurePbrMaterial($"{MatDir}/ElPaso_E6th_Cinderblock.mat",
                new Color(0.52f, 0.51f, 0.49f), bldAlb, bldNrm, 0.50f, 0.08f, new Vector2(4f, 2f));
            bundle.WindowDarkMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/ElPaso_E6th_WindowDark.mat",
                new Color(0.08f, 0.10f, 0.13f), 0.72f, 0.15f, false, Color.black);
            bundle.StreetPaintYellowMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/ElPaso_E6th_PaintYellow.mat",
                new Color(0.78f, 0.62f, 0.18f), 0.10f, 0.0f, false, Color.black);
            bundle.StreetPaintWhiteMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/ElPaso_E6th_PaintWhite.mat",
                new Color(0.80f, 0.79f, 0.75f), 0.10f, 0.0f, false, Color.black);
            bundle.BarricadeOrangeMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/ElPaso_E6th_BarricadeOrange.mat",
                new Color(0.82f, 0.34f, 0.10f), 0.25f, 0.0f, false, Color.black);
            bundle.StreetSignE6thMat = EnsurePbrMaterial($"{MatDir}/ElPaso_E6th_StreetSign.mat",
                Color.white, e6thSignTex, null, 0.0f, 0.35f, Vector2.one);
            bundle.StreetLampGlowMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/ElPaso_E6th_StreetLampGlow.mat",
                new Color(1.00f, 0.84f, 0.52f), 0.35f, 0.0f, true, new Color(1.90f, 1.32f, 0.60f));
            bundle.CastIronMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/ElPaso_E6th_CastIron.mat",
                new Color(0.20f, 0.21f, 0.22f), 0.30f, 0.62f, false, Color.black);

            // 6. El Paso Municipal Storm-Drain Junction Materials (MH-604 beneath E 6th Ave)
            bundle.ElPasoConcreteMat = EnsurePbrMaterial($"{MatDir}/ElPaso_Sewer_Concrete.mat",
                new Color(0.92f, 0.93f, 0.91f), epConcAlb, epConcNrm, 1.25f, 0.14f, new Vector2(1.5f, 1.5f));
            bundle.ElPasoConcreteDarkMat = EnsurePbrMaterial($"{MatDir}/ElPaso_Sewer_ConcreteDark.mat",
                new Color(0.58f, 0.60f, 0.59f), epConcAlb, epConcNrm, 1.40f, 0.28f, new Vector2(1.5f, 1.5f));
            bundle.ElPasoWaterMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/ElPaso_Sewer_Water.mat",
                new Color(0.05f, 0.11f, 0.10f), 0.88f, 0.12f, false, Color.black);
            bundle.ElPasoGalvanizedMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/ElPaso_Sewer_Galvanized.mat",
                new Color(0.54f, 0.56f, 0.58f), 0.42f, 0.78f, false, Color.black);
            bundle.ElPasoPushBarMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/ElPaso_Sewer_PushBar.mat",
                new Color(0.46f, 0.48f, 0.50f), 0.48f, 0.82f, false, Color.black);
            bundle.ElPasoCageLampMat = EnsureSolidOrEmissiveMaterial($"{MatDir}/ElPaso_Sewer_CageLamp.mat",
                new Color(0.84f, 0.98f, 0.90f), 0.45f, 0.0f, true, new Color(1.55f, 2.25f, 1.85f));

            Texture2D epStencilTex = EnsureMunicipalSignTexture(
                "T_ElPaso_SewerJunctionSign.png",
                new Color32(72, 76, 74, 255), new Color32(215, 222, 210, 255), new Color32(180, 148, 42, 255),
                new[] { "CITY OF EL PASO - EPWATER", "STORM DRAIN JUNCTION MH-604", "E 6TH AVE - RESTRICTED" },
                rebuild);
            bundle.ElPasoStencilSignMat = EnsurePbrMaterial($"{MatDir}/ElPaso_Sewer_JunctionSign.mat",
                Color.white, epStencilTex, null, 0.0f, 0.12f, Vector2.one);

            Texture2D epCamoTex = EnsureMunicipalSignTexture(
                "T_ElPaso_CamoPanelSign.png",
                new Color32(58, 62, 61, 255), new Color32(182, 186, 178, 255), new Color32(118, 122, 118, 255),
                new[] { "EPWATER STORM UTILITY", "FLUSH SERVICE PANEL 06-S", "SEALED - DO NOT OBSTRUCT" },
                rebuild);
            bundle.ElPasoCamoPanelMat = EnsurePbrMaterial($"{MatDir}/ElPaso_Sewer_CamoPanel.mat",
                Color.white, epCamoTex, null, 0.0f, 0.24f, Vector2.one);

            Texture2D epBarricadeTex = EnsureMunicipalSignTexture(
                "T_ElPaso_CollectorBarricade.png",
                new Color32(142, 42, 28, 255), new Color32(236, 236, 228, 255), new Color32(232, 194, 52, 255),
                new[] { "RESTRICTED - EPWATER", "COLLECTOR LINE CLOSED", "MAINTENANCE BARRICADE" },
                rebuild);
            bundle.ElPasoBarricadeSignMat = EnsurePbrMaterial($"{MatDir}/ElPaso_Sewer_BarricadeSign.mat",
                Color.white, epBarricadeTex, null, 0.0f, 0.22f, Vector2.one);

            Texture2D epExitDoorTex = EnsureMunicipalSignTexture(
                "T_ElPaso_OneWayExitSign.png",
                new Color32(26, 29, 31, 255), new Color32(218, 186, 78, 255), new Color32(142, 46, 28, 255),
                new[] { "PUSH BAR TO EXIT", "SOLO SALIDA - ONE WAY", "AUTO-LATCHING DOOR" },
                rebuild);
            bundle.ElPasoOneWayDoorSignMat = EnsurePbrMaterial($"{MatDir}/ElPaso_Sewer_OneWayExitSign.mat",
                new Color(0.84f, 0.84f, 0.82f), epExitDoorTex, null, 0.0f, 0.18f, Vector2.one);

            _assetsVerifiedThisSession = true;
            return bundle;
        }

        // =========================================================================
        // 1. SCULPTED 3D CAVERN MESHES
        // =========================================================================

        /// <summary>
        /// Unit-normalized organic cavern shell:
        ///   localX in [-0.5, +0.5] (scaled by segment width ~1.60 m)
        ///   localY in [-0.04, +1.0] (scaled by segment height ~2.00 m)
        ///   localZ in [-0.506, +0.506] (scaled by segment boxLen ~4-6 m)
        /// Seamless canonical hand-dug arch at z ends; sculpted 3D earthen/rocky relief
        /// (bumps, hollows, tool grooves, irregular cavern haunches) throughout the interior.
        /// </summary>
        private static Mesh BuildCavernShellMesh(int seed)
        {
            const int rings = 16;          // along Z (17 rings)
            const int profSteps = 24;      // around West wall -> Ceiling arch -> East wall (25 verts)
            const float zMin = -0.506f;
            const float zMax = 0.506f;

            int ringVerts = profSteps + 1;
            int totalVerts = (rings + 1) * ringVerts;
            Vector3[] verts = new Vector3[totalVerts];
            Vector2[] uvs = new Vector2[totalVerts];
            int[] tris = new int[rings * profSteps * 6];

            // Precompute canonical cross-section profile + inward normals + arc-length U
            Vector2[] canonPos = new Vector2[ringVerts];
            Vector2[] canonInward = new Vector2[ringVerts];
            float[] arcU = new float[ringVerts];

            float wallHalfX = 0.486f;
            float shoulderY = 0.68f;       // where rough earthen walls curve organically into ceiling
            float crownY = 0.985f;
            float archRy = crownY - shoulderY;

            for (int p = 0; p <= profSteps; p++)
            {
                float u = p / (float)profSteps;
                float x, y;
                if (u < 0.28f)
                {
                    // West wall rising from floor skirt (-0.04) to shoulder (0.68)
                    float t = u / 0.28f;
                    x = -wallHalfX;
                    y = Mathf.Lerp(-0.04f, shoulderY, t);
                }
                else if (u <= 0.72f)
                {
                    // Hand-dug irregular cavern arch (squashed superellipse: organic cave ceiling,
                    // neither a sharp 90-deg box nor a smooth industrial pipe)
                    float t = (u - 0.28f) / 0.44f; // 0 (West) -> 1 (East)
                    float ang = Mathf.Lerp(Mathf.PI, 0f, t);
                    float c = Mathf.Cos(ang);
                    float s = Mathf.Sin(ang);
                    // Superellipse exponent 0.85 rounds the corners organically while keeping wide headroom
                    x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.82f) * wallHalfX;
                    y = shoulderY + Mathf.Pow(Mathf.Max(0f, s), 0.78f) * archRy;
                }
                else
                {
                    // East wall descending from shoulder (0.68) to floor skirt (-0.04)
                    float t = (u - 0.72f) / 0.28f;
                    x = wallHalfX;
                    y = Mathf.Lerp(shoulderY, -0.04f, t);
                }
                canonPos[p] = new Vector2(x, y);
            }

            // Compute inward 2D normals and real-world scaled arc-length U
            float accumArc = 0f;
            for (int p = 0; p <= profSteps; p++)
            {
                if (p > 0)
                {
                    Vector2 d = canonPos[p] - canonPos[p - 1];
                    // Approximate world meters (width ~1.6 m, height ~2.0 m)
                    accumArc += new Vector2(d.x * 1.60f, d.y * 2.00f).magnitude;
                }
                arcU[p] = accumArc * 0.52f; // ~1.9 m per texture repeat (crisp non-repetitive grain)

                Vector2 prev = canonPos[Mathf.Max(0, p - 1)];
                Vector2 next = canonPos[Mathf.Min(profSteps, p + 1)];
                Vector2 tang = (next - prev).normalized;
                // Tang goes West-up -> Ceiling-right -> East-down; inward is (+tang.y, -tang.x)
                canonInward[p] = new Vector2(tang.y, -tang.x).normalized;
            }

            // Generate displaced 3D vertices
            for (int r = 0; r <= rings; r++)
            {
                float tz = r / (float)rings;
                float z = Mathf.Lerp(zMin, zMax, tz);
                float vCoord = tz * 2.65f; // ~5 m nominal segment -> ~1.9 m per texture repeat

                // Smoothly taper displacement to 0 at end rings so adjacent segments join seamlessly.
                // Clamp sin >= 0 because float32 Mathf.Sin(Mathf.PI) is ~ -8.7e-8, which makes Pow(..., 0.5f) NaN.
                float endEnvelope = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(tz) * Mathf.PI)), 0.50f);
                // Slight persistent organic wave even near ends using a shared low-freq seed (997)
                // so the canonical profile itself looks hand-carved rather than geometrically sterile!

                for (int p = 0; p <= profSteps; p++)
                {
                    float u = p / (float)profSteps;
                    Vector2 baseXY = canonPos[p];
                    Vector2 inward = canonInward[p];

                    // Keep bottom skirt anchored below floor
                    float floorPin = Mathf.Clamp01((baseXY.y + 0.02f) / 0.14f);

                    // Shared gentle profile irregularity (identical across all variants at ends)
                    float sharedShape = (Fbm2D(u * 4.5f, 0.35f, 997) - 0.5f) * 0.022f;

                    // Multi-octave rocky/earthen displacement unique per shell variant
                    float broad = (Fbm2D(u * 3.8f, tz * 2.8f, seed) - 0.5f) * 0.068f;
                    float medium = (Fbm2D(u * 9.5f, tz * 7.2f, seed + 13) - 0.5f) * 0.038f;
                    // Ridged rock/pickaxe gouges
                    float ridge = (0.5f - Mathf.Abs(Fbm2D(u * 14.0f, tz * 10.5f, seed + 29) - 0.5f)) * 0.032f;

                    // Bulge mostly inward (negative or positive along inward normal) while staying
                    // inside the outer backing boxes (|x| <= 0.494, y <= 0.996) and preserving
                    // comfortable walking clearance (|x| >= 0.415 -> >= 1.32 m wide, y >= 0.89 -> >= 1.78 m tall).
                    float disp = (sharedShape + (broad + medium + ridge) * endEnvelope) * floorPin;
                    float px = baseXY.x + inward.x * disp;
                    float py = baseXY.y + inward.y * disp;

                    // Clamp strictly within safe cavern envelope
                    if (u < 0.32f) px = Mathf.Clamp(px, -0.494f, -0.418f);
                    else if (u > 0.68f) px = Mathf.Clamp(px, 0.418f, 0.494f);
                    else px = Mathf.Clamp(px, -0.494f, 0.494f);

                    if (u >= 0.34f && u <= 0.66f)
                    {
                        py = Mathf.Clamp(py, 0.86f, 0.995f);
                    }
                    else
                    {
                        py = Mathf.Clamp(py, -0.045f, 0.995f);
                    }

                    int idx = r * ringVerts + p;
                    verts[idx] = new Vector3(px, py, z);
                    uvs[idx] = new Vector2(arcU[p], vCoord);
                }
            }

            // Inward-facing triangles: (i00, i10, i01) & (i10, i11, i01)
            int ti = 0;
            for (int r = 0; r < rings; r++)
            {
                for (int p = 0; p < profSteps; p++)
                {
                    int i00 = r * ringVerts + p;
                    int i10 = i00 + 1;
                    int i01 = i00 + ringVerts;
                    int i11 = i01 + 1;

                    tris[ti++] = i00;
                    tris[ti++] = i10;
                    tris[ti++] = i01;

                    tris[ti++] = i10;
                    tris[ti++] = i11;
                    tris[ti++] = i01;
                }
            }

            Mesh mesh = new Mesh { name = $"M_SewerTunnel_CavernShell_{seed}" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Uneven packed-earth visual floor strip with real-world meter UVs and subtle +/-8 mm
        /// organic undulations sitting cleanly over the flat Floor BoxCollider.
        /// </summary>
        private static Mesh BuildCavernFloorMesh(int seed)
        {
            const int xSteps = 8;
            const int zSteps = 14;
            const float xHalf = 0.51f;
            const float zHalf = 0.506f;

            int rowVerts = xSteps + 1;
            Vector3[] verts = new Vector3[(zSteps + 1) * rowVerts];
            Vector2[] uvs = new Vector2[verts.Length];
            int[] tris = new int[xSteps * zSteps * 6];

            for (int iz = 0; iz <= zSteps; iz++)
            {
                float tz = iz / (float)zSteps;
                float z = Mathf.Lerp(-zHalf, zHalf, tz);
                float endFade = Mathf.Sin(Mathf.Clamp01(tz) * Mathf.PI);

                for (int ix = 0; ix <= xSteps; ix++)
                {
                    float tx = ix / (float)xSteps;
                    float x = Mathf.Lerp(-xHalf, xHalf, tx);
                    // Slightly higher earthen edges where walls meet floor, slightly trodden center track
                    float edgeRise = Mathf.Pow(Mathf.Abs(tx - 0.5f) * 2f, 2.2f) * 0.022f;
                    float bump = (Fbm2D(tx * 5.0f, tz * 8.0f, seed) - 0.5f) * 0.016f * endFade;
                    float y = 0.008f + edgeRise + bump;

                    int idx = iz * rowVerts + ix;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(tx * 0.95f, tz * 2.75f);
                }
            }

            // Upward-facing (+Y) triangles: Cross(+Z, +X) = +Y -> (i00, i01, i10)
            int ti = 0;
            for (int iz = 0; iz < zSteps; iz++)
            {
                for (int ix = 0; ix < xSteps; ix++)
                {
                    int i00 = iz * rowVerts + ix;
                    int i10 = i00 + 1;
                    int i01 = i00 + rowVerts;
                    int i11 = i01 + 1;

                    tris[ti++] = i00;
                    tris[ti++] = i01;
                    tris[ti++] = i10;

                    tris[ti++] = i10;
                    tris[ti++] = i01;
                    tris[ti++] = i11;
                }
            }

            Mesh mesh = new Mesh { name = $"M_SewerTunnel_CavernFloor_{seed}" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Sculpted rocky cavern lining for the 90-degree corner chamber (Tunnel_Corner_EastNorth).
        /// Covers the East wall, South wall, West ramp cheek, and irregular hand-dug ceiling dome
        /// while leaving the West entry (-X) and North ramp exit (+Z) completely open.
        /// Local coordinates match Tunnel_Corner_EastNorth (origin at (41.0, -3.20, 28.0)).
        /// </summary>
        private static Mesh BuildCornerCavernMesh(int seed)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Helper: add a displaced rocky wall panel facing inward toward the chamber center
            void AddRockyQuad(Vector3 origin, Vector3 uAxis, Vector3 vAxis, Vector3 inwardNormal,
                int uSegs, int vSegs, float dispAmp, int panelSeed)
            {
                int baseIdx = verts.Count;
                float uLen = uAxis.magnitude;
                float vLen = vAxis.magnitude;
                for (int iv = 0; iv <= vSegs; iv++)
                {
                    float tv = iv / (float)vSegs;
                    for (int iu = 0; iu <= uSegs; iu++)
                    {
                        float tu = iu / (float)uSegs;
                        float edgeFade = Mathf.Sin(Mathf.Clamp01(tu) * Mathf.PI) * Mathf.Sin(Mathf.Clamp01(tv) * Mathf.PI);
                        float n = (Fbm2D(tu * 4.5f, tv * 4.5f, panelSeed) - 0.5f) * 2f;
                        float ridge = (0.5f - Mathf.Abs(Fbm2D(tu * 9.0f, tv * 9.0f, panelSeed + 19) - 0.5f));
                        float d = (n * 0.7f + ridge * 0.5f) * dispAmp * (0.25f + 0.75f * edgeFade);
                        // Gentle natural arch inward near top of walls
                        Vector3 p = origin + uAxis * tu + vAxis * tv + inwardNormal * Mathf.Max(-0.02f, d);
                        verts.Add(p);
                        uvs.Add(new Vector2(tu * uLen * 0.55f, tv * vLen * 0.55f));
                    }
                }

                // Determine winding so Cross(B - A, C - A) aligns with inwardNormal
                Vector3 testCross = Vector3.Cross(uAxis, vAxis);
                bool flip = Vector3.Dot(testCross, inwardNormal) < 0f;
                int row = uSegs + 1;
                for (int iv = 0; iv < vSegs; iv++)
                {
                    for (int iu = 0; iu < uSegs; iu++)
                    {
                        int i00 = baseIdx + iv * row + iu;
                        int i10 = i00 + 1;
                        int i01 = i00 + row;
                        int i11 = i01 + 1;
                        if (!flip)
                        {
                            tris.Add(i00); tris.Add(i10); tris.Add(i01);
                            tris.Add(i10); tris.Add(i11); tris.Add(i01);
                        }
                        else
                        {
                            tris.Add(i00); tris.Add(i01); tris.Add(i10);
                            tris.Add(i10); tris.Add(i01); tris.Add(i11);
                        }
                    }
                }
            }

            // East rocky wall (X = +0.80, facing -X, spanning Z = -0.82..+1.35, Y = -0.06..+2.04)
            AddRockyQuad(
                new Vector3(0.80f, -0.06f, -0.82f),
                new Vector3(0f, 0f, 2.17f),
                new Vector3(0f, 2.10f, 0f),
                Vector3.left, 8, 8, 0.08f, seed + 1);

            // South rocky wall (Z = -0.80, facing +Z, spanning X = -0.82..+0.82, Y = -0.06..+2.04)
            AddRockyQuad(
                new Vector3(-0.82f, -0.06f, -0.80f),
                new Vector3(1.64f, 0f, 0f),
                new Vector3(0f, 2.10f, 0f),
                Vector3.forward, 8, 8, 0.08f, seed + 2);

            // West ramp cheek (X = -0.80, facing +X, spanning Z = +0.78..+1.35, Y = -0.06..+2.04)
            AddRockyQuad(
                new Vector3(-0.80f, -0.06f, 0.78f),
                new Vector3(0f, 0f, 0.57f),
                new Vector3(0f, 2.10f, 0f),
                Vector3.right, 4, 8, 0.05f, seed + 3);

            // Irregular carved ceiling dome (Y = +1.98, facing -Y, spanning X = -0.84..+0.84, Z = -0.84..+1.35)
            AddRockyQuad(
                new Vector3(-0.84f, 1.98f, -0.84f),
                new Vector3(1.68f, 0f, 0f),
                new Vector3(0f, 0f, 2.19f),
                Vector3.down, 8, 9, 0.09f, seed + 4);

            // Packed-dirt corner floor (Y = +0.008, facing +Y, spanning X = -0.84..+0.84, Z = -0.84..+0.84)
            AddRockyQuad(
                new Vector3(-0.84f, 0.008f, -0.84f),
                new Vector3(1.68f, 0f, 0f),
                new Vector3(0f, 0f, 1.68f),
                Vector3.up, 7, 7, 0.014f, seed + 5);

            Mesh mesh = new Mesh { name = "M_SewerTunnel_CavernCorner" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Variant of BuildCavernShellMesh with a clean hand-dug doorway cutout on the West
        /// wall (-X) around localZ in [-0.185, +0.185] for the Phase 3 rest chamber entrance.
        /// Keeps seamless ends, full East wall, vaulted ceiling, and South/North West jambs.
        /// </summary>
        private static Mesh BuildWestPortalCavernShellMesh(int seed)
        {
            const int rings = 16;
            const int profSteps = 24;
            const float zMin = -0.506f;
            const float zMax = 0.506f;

            int ringVerts = profSteps + 1;
            int totalVerts = (rings + 1) * ringVerts;
            Vector3[] verts = new Vector3[totalVerts];
            Vector2[] uvs = new Vector2[totalVerts];
            var tris = new List<int>(rings * profSteps * 6);

            Vector2[] canonPos = new Vector2[ringVerts];
            Vector2[] canonInward = new Vector2[ringVerts];
            float[] arcU = new float[ringVerts];

            float wallHalfX = 0.486f;
            float shoulderY = 0.68f;
            float crownY = 0.985f;
            float archRy = crownY - shoulderY;

            for (int p = 0; p <= profSteps; p++)
            {
                float u = p / (float)profSteps;
                float x, y;
                if (u < 0.28f)
                {
                    float t = u / 0.28f;
                    x = -wallHalfX;
                    y = Mathf.Lerp(-0.04f, shoulderY, t);
                }
                else if (u <= 0.72f)
                {
                    float t = (u - 0.28f) / 0.44f;
                    float ang = Mathf.Lerp(Mathf.PI, 0f, t);
                    float c = Mathf.Cos(ang);
                    float s = Mathf.Sin(ang);
                    x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.82f) * wallHalfX;
                    y = shoulderY + Mathf.Pow(Mathf.Max(0f, s), 0.78f) * archRy;
                }
                else
                {
                    float t = (u - 0.72f) / 0.28f;
                    x = wallHalfX;
                    y = Mathf.Lerp(shoulderY, -0.04f, t);
                }
                canonPos[p] = new Vector2(x, y);
            }

            float accumArc = 0f;
            for (int p = 0; p <= profSteps; p++)
            {
                if (p > 0)
                {
                    Vector2 d = canonPos[p] - canonPos[p - 1];
                    accumArc += new Vector2(d.x * 1.60f, d.y * 2.00f).magnitude;
                }
                arcU[p] = accumArc * 0.52f;
                Vector2 prev = canonPos[Mathf.Max(0, p - 1)];
                Vector2 next = canonPos[Mathf.Min(profSteps, p + 1)];
                Vector2 tang = (next - prev).normalized;
                canonInward[p] = new Vector2(tang.y, -tang.x).normalized;
            }

            for (int r = 0; r <= rings; r++)
            {
                float tz = r / (float)rings;
                float z = Mathf.Lerp(zMin, zMax, tz);
                float vCoord = tz * 2.65f;
                float endEnvelope = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(tz) * Mathf.PI)), 0.50f);

                for (int p = 0; p <= profSteps; p++)
                {
                    float u = p / (float)profSteps;
                    Vector2 baseXY = canonPos[p];
                    Vector2 inward = canonInward[p];
                    float floorPin = Mathf.Clamp01((baseXY.y + 0.02f) / 0.14f);
                    float sharedShape = (Fbm2D(u * 4.5f, 0.35f, 997) - 0.5f) * 0.022f;
                    float broad = (Fbm2D(u * 3.8f, tz * 2.8f, seed) - 0.5f) * 0.064f;
                    float medium = (Fbm2D(u * 9.5f, tz * 7.2f, seed + 13) - 0.5f) * 0.034f;
                    float ridge = (0.5f - Mathf.Abs(Fbm2D(u * 14.0f, tz * 10.5f, seed + 29) - 0.5f)) * 0.028f;
                    float disp = (sharedShape + (broad + medium + ridge) * endEnvelope) * floorPin;
                    float px = baseXY.x + inward.x * disp;
                    float py = baseXY.y + inward.y * disp;

                    if (u < 0.32f) px = Mathf.Clamp(px, -0.494f, -0.425f);
                    else if (u > 0.68f) px = Mathf.Clamp(px, 0.425f, 0.494f);
                    else px = Mathf.Clamp(px, -0.494f, 0.494f);

                    if (u >= 0.34f && u <= 0.66f) py = Mathf.Clamp(py, 0.87f, 0.995f);
                    else py = Mathf.Clamp(py, -0.045f, 0.995f);

                    int idx = r * ringVerts + p;
                    verts[idx] = new Vector3(px, py, z);
                    uvs[idx] = new Vector2(arcU[p], vCoord);
                }
            }

            // Omit West-wall quads across the doorway opening (localZ in [-0.185, +0.185], p <= 9).
            for (int r = 0; r < rings; r++)
            {
                float z0 = Mathf.Lerp(zMin, zMax, r / (float)rings);
                float z1 = Mathf.Lerp(zMin, zMax, (r + 1) / (float)rings);
                float zMid = (z0 + z1) * 0.5f;
                bool inDoorZ = Mathf.Abs(zMid) < 0.185f;

                for (int p = 0; p < profSteps; p++)
                {
                    if (inDoorZ && p <= 9) continue;

                    int i00 = r * ringVerts + p;
                    int i10 = i00 + 1;
                    int i01 = i00 + ringVerts;
                    int i11 = i01 + 1;

                    tris.Add(i00); tris.Add(i10); tris.Add(i01);
                    tris.Add(i10); tris.Add(i11); tris.Add(i01);
                }
            }

            Mesh mesh = new Mesh { name = $"M_SewerTunnel_CavernShell_WestPortal_{seed}" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Sculpted cavern walls, vaulted ceiling, and alcove threshold neck for the Phase 3
        /// excavated rest chamber (3.50 m E-W x 4.20 m N-S x 2.24 m H, open on the East face
        /// between Z = -0.86 and +0.86 to connect smoothly into the main North tunnel).
        /// </summary>
        private static Mesh BuildRestChamberShellMesh(int seed)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddChamberPanel(Vector3 origin, Vector3 uAxis, Vector3 vAxis, Vector3 inwardNormal,
                int uSegs, int vSegs, float dispAmp, float domeLift, int panelSeed)
            {
                int baseIdx = verts.Count;
                float uLen = uAxis.magnitude;
                float vLen = vAxis.magnitude;
                for (int iv = 0; iv <= vSegs; iv++)
                {
                    float tv = iv / (float)vSegs;
                    for (int iu = 0; iu <= uSegs; iu++)
                    {
                        float tu = iu / (float)uSegs;
                        float edgeFade = Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(tu) * Mathf.PI))
                                       * Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(tv) * Mathf.PI));
                        float n = (Fbm2D(tu * 5.2f, tv * 5.2f, panelSeed) - 0.5f) * 2f;
                        float ridge = 0.5f - Mathf.Abs(Fbm2D(tu * 10.5f, tv * 10.5f, panelSeed + 17) - 0.5f);
                        float d = (n * 0.65f + ridge * 0.55f) * dispAmp * (0.20f + 0.80f * edgeFade);
                        // Optional upward vault arch for the ceiling panel (negative along downward normal = upward)
                        float archOffset = domeLift > 0f ? -Mathf.Pow(Mathf.Max(0f, edgeFade), 0.55f) * domeLift : 0f;
                        Vector3 p = origin + uAxis * tu + vAxis * tv + inwardNormal * (Mathf.Max(-0.02f, d) + archOffset);
                        verts.Add(p);
                        uvs.Add(new Vector2(tu * uLen * 0.52f, tv * vLen * 0.52f));
                    }
                }

                Vector3 testCross = Vector3.Cross(uAxis, vAxis);
                bool flip = Vector3.Dot(testCross, inwardNormal) < 0f;
                int row = uSegs + 1;
                for (int iv = 0; iv < vSegs; iv++)
                {
                    for (int iu = 0; iu < uSegs; iu++)
                    {
                        int i00 = baseIdx + iv * row + iu;
                        int i10 = i00 + 1;
                        int i01 = i00 + row;
                        int i11 = i01 + 1;
                        if (!flip)
                        {
                            tris.Add(i00); tris.Add(i10); tris.Add(i01);
                            tris.Add(i10); tris.Add(i11); tris.Add(i01);
                        }
                        else
                        {
                            tris.Add(i00); tris.Add(i01); tris.Add(i10);
                            tris.Add(i10); tris.Add(i01); tris.Add(i11);
                        }
                    }
                }
            }

            const float hx = 1.74f;
            const float hz = 2.09f;
            const float doorHalfZ = 0.86f;
            const float doorH = 1.92f;
            const float wallTopY = 2.04f;

            // West wall (X = -hx, facing +X)
            AddChamberPanel(new Vector3(-hx, -0.05f, -hz), new Vector3(0f, 0f, hz * 2f), new Vector3(0f, wallTopY + 0.14f, 0f),
                Vector3.right, 12, 8, 0.11f, 0f, seed + 1);
            // North wall (Z = +hz, facing -Z)
            AddChamberPanel(new Vector3(-hx, -0.05f, hz), new Vector3(hx * 2f, 0f, 0f), new Vector3(0f, wallTopY + 0.14f, 0f),
                Vector3.back, 10, 8, 0.11f, 0f, seed + 2);
            // South wall (Z = -hz, facing +Z)
            AddChamberPanel(new Vector3(-hx, -0.05f, -hz), new Vector3(hx * 2f, 0f, 0f), new Vector3(0f, wallTopY + 0.14f, 0f),
                Vector3.forward, 10, 8, 0.11f, 0f, seed + 3);

            // East wall South jamb (Z = -hz .. -doorHalfZ)
            AddChamberPanel(new Vector3(hx, -0.05f, -hz), new Vector3(0f, 0f, hz - doorHalfZ), new Vector3(0f, wallTopY + 0.14f, 0f),
                Vector3.left, 5, 8, 0.08f, 0f, seed + 4);
            // East wall North jamb (Z = +doorHalfZ .. +hz)
            AddChamberPanel(new Vector3(hx, -0.05f, doorHalfZ), new Vector3(0f, 0f, hz - doorHalfZ), new Vector3(0f, wallTopY + 0.14f, 0f),
                Vector3.left, 5, 8, 0.08f, 0f, seed + 5);
            // East wall doorway lintel face (Z = -doorHalfZ..+doorHalfZ, Y = doorH..wallTopY+0.14)
            AddChamberPanel(new Vector3(hx, doorH, -doorHalfZ - 0.04f), new Vector3(0f, 0f, (doorHalfZ + 0.04f) * 2f),
                new Vector3(0f, (wallTopY + 0.14f) - doorH, 0f), Vector3.left, 6, 3, 0.05f, 0f, seed + 6);

            // Alcove doorway neck bridging from chamber East face (+1.74) into main tunnel West face (+2.24)
            AddChamberPanel(new Vector3(hx - 0.02f, -0.05f, -doorHalfZ), new Vector3(0.54f, 0f, 0f), new Vector3(0f, doorH + 0.08f, 0f),
                Vector3.forward, 3, 6, 0.04f, 0f, seed + 7);
            AddChamberPanel(new Vector3(hx - 0.02f, -0.05f, doorHalfZ), new Vector3(0.54f, 0f, 0f), new Vector3(0f, doorH + 0.08f, 0f),
                Vector3.back, 3, 6, 0.04f, 0f, seed + 8);
            AddChamberPanel(new Vector3(hx - 0.02f, doorH, -doorHalfZ - 0.02f), new Vector3(0.54f, 0f, 0f), new Vector3(0f, 0f, (doorHalfZ + 0.02f) * 2f),
                Vector3.down, 3, 6, 0.04f, 0f, seed + 9);

            // Irregular vaulted cavern ceiling arching from Y = 2.00 at perimeter up to ~2.24 at center
            AddChamberPanel(new Vector3(-hx - 0.03f, 2.00f, -hz - 0.03f), new Vector3((hx + 0.03f) * 2f, 0f, 0f),
                new Vector3(0f, 0f, (hz + 0.03f) * 2f), Vector3.down, 12, 12, 0.08f, 0.24f, seed + 10);

            Mesh mesh = new Mesh { name = "M_SewerTunnel_RestChamberShell" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Packed-earth visual floor for the Phase 3 rest chamber + doorway threshold strip.
        /// </summary>
        private static Mesh BuildRestChamberFloorMesh(int seed)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddFloorPatch(float xMin, float xMax, float zMin, float zMax, int xSegs, int zSegs, int patchSeed)
            {
                int baseIdx = verts.Count;
                for (int iz = 0; iz <= zSegs; iz++)
                {
                    float tz = iz / (float)zSegs;
                    float z = Mathf.Lerp(zMin, zMax, tz);
                    for (int ix = 0; ix <= xSegs; ix++)
                    {
                        float tx = ix / (float)xSegs;
                        float x = Mathf.Lerp(xMin, xMax, tx);
                        float fade = Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(tx) * Mathf.PI))
                                   * Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(tz) * Mathf.PI));
                        float bump = (Fbm2D(x * 1.6f, z * 1.6f, patchSeed) - 0.5f) * 0.018f * fade;
                        verts.Add(new Vector3(x, 0.008f + bump, z));
                        uvs.Add(new Vector2(x * 0.58f, z * 0.58f));
                    }
                }
                int row = xSegs + 1;
                for (int iz = 0; iz < zSegs; iz++)
                {
                    for (int ix = 0; ix < xSegs; ix++)
                    {
                        int i00 = baseIdx + iz * row + ix;
                        int i10 = i00 + 1;
                        int i01 = i00 + row;
                        int i11 = i01 + 1;
                        tris.Add(i00); tris.Add(i01); tris.Add(i10);
                        tris.Add(i10); tris.Add(i01); tris.Add(i11);
                    }
                }
            }

            AddFloorPatch(-1.76f, 1.76f, -2.11f, 2.11f, 10, 12, seed);
            AddFloorPatch(1.72f, 2.34f, -0.90f, 0.90f, 4, 6, seed + 19);

            Mesh mesh = new Mesh { name = "M_SewerTunnel_RestChamberFloor" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Craggy faceted subterranean boulder mesh (radius ~0.5 m before scaling)
        /// for half-buried rocks embedded along cavern walls and floor bases.
        /// </summary>
        private static Mesh BuildBoulderMesh(int seed)
        {
            const int latSegs = 8;
            const int lonSegs = 12;
            int rowVerts = lonSegs + 1;
            Vector3[] verts = new Vector3[(latSegs + 1) * rowVerts];
            Vector2[] uvs = new Vector2[verts.Length];
            int[] tris = new int[latSegs * lonSegs * 6];

            for (int ilat = 0; ilat <= latSegs; ilat++)
            {
                float v = ilat / (float)latSegs;
                float phi = v * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int ilon = 0; ilon <= lonSegs; ilon++)
                {
                    float u = ilon / (float)lonSegs;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(
                        sinPhi * Mathf.Cos(theta),
                        cosPhi,
                        sinPhi * Mathf.Sin(theta));

                    // Periodic angular sampling so seam at lon=0 and lon=lonSegs matches seamlessly
                    float nx = dir.x * 1.8f + 3.1f;
                    float ny = dir.y * 1.8f + 5.7f;
                    float nz = dir.z * 1.8f + 2.3f;
                    float rockN = Fbm2D(nx + nz * 0.7f, ny + nz * 0.5f, seed);
                    float facet = Fbm2D(nx * 2.4f, ny * 2.4f + nz * 1.9f, seed + 17);
                    float r = 0.34f + rockN * 0.20f + (facet - 0.5f) * 0.08f;

                    int idx = ilat * rowVerts + ilon;
                    verts[idx] = new Vector3(dir.x * r, dir.y * r * 0.78f, dir.z * r);
                    uvs[idx] = new Vector2(u * 2f, v * 2f);
                }
            }

            // Outward-facing triangles
            int ti = 0;
            for (int ilat = 0; ilat < latSegs; ilat++)
            {
                for (int ilon = 0; ilon < lonSegs; ilon++)
                {
                    int i00 = ilat * rowVerts + ilon;
                    int i10 = i00 + 1;
                    int i01 = i00 + rowVerts;
                    int i11 = i01 + 1;

                    tris[ti++] = i00;
                    tris[ti++] = i10;
                    tris[ti++] = i01;

                    tris[ti++] = i10;
                    tris[ti++] = i11;
                    tris[ti++] = i01;
                }
            }

            Mesh mesh = new Mesh { name = $"M_SewerTunnel_Boulder_{seed}" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // =========================================================================
        // 2. SEAMLESS PROCEDURAL PBR TEXTURES (ALBEDO + NORMAL MAP)
        // =========================================================================

        private enum SurfaceKind
        {
            DryEarth,
            WetClay,
            CalicheRock,
            FloorEarth,
            FineSoil,
            TimberRough,
            BoulderStone,
            ElPasoConcrete,
            IndustrialSteel,
            WovenFabric,
            JerrycanMetal
        }

        private static void EnsureTexturePair(string baseName, int seed, SurfaceKind kind, bool rebuild,
            out Texture2D albedoTex, out Texture2D normalTex)
        {
            string albPath = $"{TexDir}/{baseName}_Albedo.png";
            string nrmPath = $"{TexDir}/{baseName}_Normal.png";

            Texture2D existingAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath);
            Texture2D existingNrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            if (!rebuild && existingAlb != null && existingNrm != null)
            {
                albedoTex = existingAlb;
                normalTex = existingNrm;
                return;
            }

            // Even if rebuild is true, skip expensive PNG rewrite if already valid on disk unless missing
            // — wait: check if files exist; if missing, generate; if present and already valid normal map, reuse!
            if (existingAlb != null && existingNrm != null)
            {
                var nrmImp = AssetImporter.GetAtPath(nrmPath) as TextureImporter;
                if (nrmImp != null && nrmImp.textureType == TextureImporterType.NormalMap)
                {
                    albedoTex = existingAlb;
                    normalTex = existingNrm;
                    return;
                }
            }

            GenerateProceduralTexturePair(albPath, nrmPath, seed, kind);
            albedoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath);
            normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
        }

        private static void GenerateProceduralTexturePair(string albPath, string nrmPath, int seed, SurfaceKind kind)
        {
            string fullAlb = Path.GetFullPath(Path.Combine(Application.dataPath, "..", albPath));
            string fullNrm = Path.GetFullPath(Path.Combine(Application.dataPath, "..", nrmPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullAlb));

            Color[] albPixels = new Color[TexSize * TexSize];
            float[] heights = new float[TexSize * TexSize];

            float normalStrength = 2.4f;
            for (int y = 0; y < TexSize; y++)
            {
                float v = y / (float)TexSize;
                for (int x = 0; x < TexSize; x++)
                {
                    float u = x / (float)TexSize;
                    EvaluateSurfacePixel(u, v, seed, kind, out Color col, out float h, out normalStrength);
                    int idx = y * TexSize + x;
                    albPixels[idx] = col;
                    heights[idx] = h;
                }
            }

            // Write Albedo PNG
            var albTex = new Texture2D(TexSize, TexSize, TextureFormat.RGB24, false);
            albTex.SetPixels(albPixels);
            albTex.Apply();
            File.WriteAllBytes(fullAlb, albTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(albTex);

            // Compute seamless Sobel tangent-space Normal Map from heights[]
            Color[] nrmPixels = new Color[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                int ym = (y - 1 + TexSize) % TexSize;
                int yp = (y + 1) % TexSize;
                for (int x = 0; x < TexSize; x++)
                {
                    int xm = (x - 1 + TexSize) % TexSize;
                    int xp = (x + 1) % TexSize;

                    float hL = heights[y * TexSize + xm];
                    float hR = heights[y * TexSize + xp];
                    float hD = heights[ym * TexSize + x];
                    float hU = heights[yp * TexSize + x];
                    float hDL = heights[ym * TexSize + xm];
                    float hDR = heights[ym * TexSize + xp];
                    float hUL = heights[yp * TexSize + xm];
                    float hUR = heights[yp * TexSize + xp];

                    float dx = (hUR + 2f * hR + hDR) - (hUL + 2f * hL + hDL);
                    float dy = (hUL + 2f * hU + hUR) - (hDL + 2f * hD + hDR);
                    Vector3 n = new Vector3(-dx * normalStrength, -dy * normalStrength, 1f).normalized;
                    nrmPixels[y * TexSize + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
                }
            }

            var nrmTex = new Texture2D(TexSize, TexSize, TextureFormat.RGB24, false);
            nrmTex.SetPixels(nrmPixels);
            nrmTex.Apply();
            File.WriteAllBytes(fullNrm, nrmTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(nrmTex);

            AssetDatabase.Refresh();

            if (AssetImporter.GetAtPath(albPath) is TextureImporter albImp)
            {
                albImp.wrapMode = TextureWrapMode.Repeat;
                albImp.maxTextureSize = TexSize;
                albImp.anisoLevel = 4;
                albImp.SaveAndReimport();
            }
            if (AssetImporter.GetAtPath(nrmPath) is TextureImporter nrmImp)
            {
                nrmImp.textureType = TextureImporterType.NormalMap;
                nrmImp.wrapMode = TextureWrapMode.Repeat;
                nrmImp.maxTextureSize = TexSize;
                nrmImp.anisoLevel = 4;
                nrmImp.SaveAndReimport();
            }
        }

        private static void EvaluateSurfacePixel(float u, float v, int seed, SurfaceKind kind,
            out Color color, out float height, out float normalStrength)
        {
            // Seamless multi-octave periodic fBM
            float f1 = PeriodicNoise(u, v, 4, 4, seed);
            float f2 = PeriodicNoise(u, v, 8, 8, seed + 11);
            float f3 = PeriodicNoise(u, v, 16, 16, seed + 23);
            float f4 = PeriodicNoise(u, v, 32, 32, seed + 37);
            float f5 = PeriodicNoise(u, v, 64, 64, seed + 53);
            float fbm = f1 * 0.42f + f2 * 0.26f + f3 * 0.16f + f4 * 0.10f + f5 * 0.06f;

            switch (kind)
            {
                case SurfaceKind.DryEarth:
                {
                    // Warm desert earth, sandy ochre strata, embedded pebbles & pickaxe gouges
                    normalStrength = 2.6f;
                    float strata = 0.5f + 0.5f * Mathf.Sin((u * 5f + f1 * 1.15f + f2 * 0.45f) * Mathf.PI * 2f);
                    SamplePeriodicVoronoi(u, v, 10, seed + 71, out float d1, out float edge);
                    float pebble = Mathf.Clamp01(1f - d1 * 2.4f);
                    float crack = 1f - Mathf.SmoothStep(0.02f, 0.14f, edge);
                    // Subtle diagonal pickaxe scrapes
                    float pick = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(((u * 6f + v * 4f) + f2 * 0.6f) * Mathf.PI * 2f), 4f) * f3;

                    Color sandyOchre = new Color(0.42f, 0.31f, 0.20f);
                    Color midSoil = new Color(0.28f, 0.20f, 0.13f);
                    Color darkCrevice = new Color(0.13f, 0.09f, 0.06f);
                    Color paleStone = new Color(0.50f, 0.43f, 0.34f);

                    color = Color.Lerp(midSoil, sandyOchre, Mathf.Clamp01(strata * 0.65f + fbm * 0.35f));
                    color = Color.Lerp(color, paleStone, pebble * 0.45f * Mathf.SmoothStep(0.55f, 0.85f, f3));
                    color = Color.Lerp(color, darkCrevice, Mathf.Clamp01(crack * 0.45f + pick * 0.35f));
                    float grain = (f5 - 0.5f) * 0.09f;
                    color = new Color(Mathf.Clamp01(color.r + grain), Mathf.Clamp01(color.g + grain), Mathf.Clamp01(color.b + grain));

                    height = fbm * 0.55f + strata * 0.18f + pebble * 0.28f - crack * 0.25f - pick * 0.22f;
                    break;
                }

                case SurfaceKind.WetClay:
                {
                    // Dark damp river-silt clay under Rio Bravo: slate-umber pockets + seepage streaks
                    normalStrength = 2.8f;
                    SamplePeriodicVoronoi(u, v, 8, seed + 83, out float d1, out float edge);
                    float clump = Mathf.Clamp01(1f - d1 * 2.1f);
                    float fissure = 1f - Mathf.SmoothStep(0.02f, 0.16f, edge);
                    float seep = PeriodicNoise(u, v, 12, 4, seed + 97);

                    Color darkUmber = new Color(0.18f, 0.14f, 0.10f);
                    Color slateClay = new Color(0.16f, 0.17f, 0.18f);
                    Color dampBlack = new Color(0.09f, 0.07f, 0.06f);
                    Color mineralRust = new Color(0.27f, 0.18f, 0.12f);

                    color = Color.Lerp(darkUmber, slateClay, Mathf.Clamp01(f1 * 0.7f + f2 * 0.3f));
                    color = Color.Lerp(color, mineralRust, Mathf.SmoothStep(0.58f, 0.88f, seep) * 0.50f);
                    color = Color.Lerp(color, dampBlack, Mathf.Clamp01(fissure * 0.55f + (1f - fbm) * 0.25f));
                    float grain = (f5 - 0.5f) * 0.06f;
                    color = new Color(Mathf.Clamp01(color.r + grain), Mathf.Clamp01(color.g + grain), Mathf.Clamp01(color.b + grain));

                    height = fbm * 0.50f + clump * 0.36f - fissure * 0.34f + f4 * 0.12f;
                    break;
                }

                case SurfaceKind.CalicheRock:
                {
                    // Fractured desert rock, limestone/caliche veins, terracotta mineral pockets
                    normalStrength = 3.1f;
                    SamplePeriodicVoronoi(u, v, 7, seed + 109, out float d1, out float edge);
                    SamplePeriodicVoronoi(u, v, 16, seed + 127, out float d2, out float edge2);
                    float crackBig = 1f - Mathf.SmoothStep(0.015f, 0.11f, edge);
                    float crackFine = 1f - Mathf.SmoothStep(0.015f, 0.10f, edge2);
                    float facetSlope = Mathf.Clamp01(1f - d1 * 1.4f);
                    float calicheBand = 0.5f + 0.5f * Mathf.Sin((u * 3f + f1 * 1.4f) * Mathf.PI * 2f);

                    Color stoneGrey = new Color(0.32f, 0.30f, 0.28f);
                    Color terracotta = new Color(0.38f, 0.23f, 0.16f);
                    Color calichePale = new Color(0.47f, 0.42f, 0.34f);
                    Color deepCrack = new Color(0.10f, 0.09f, 0.08f);

                    color = Color.Lerp(stoneGrey, terracotta, Mathf.SmoothStep(0.35f, 0.75f, f1));
                    color = Color.Lerp(color, calichePale, Mathf.SmoothStep(0.60f, 0.90f, calicheBand) * 0.55f);
                    color = Color.Lerp(color, deepCrack, Mathf.Clamp01(crackBig * 0.68f + crackFine * 0.32f));
                    float speckle = (f5 - 0.5f) * 0.10f;
                    color = new Color(Mathf.Clamp01(color.r + speckle), Mathf.Clamp01(color.g + speckle), Mathf.Clamp01(color.b + speckle));

                    height = facetSlope * 0.42f + (1f - d2) * 0.18f + fbm * 0.35f - crackBig * 0.42f - crackFine * 0.18f;
                    break;
                }

                case SurfaceKind.FloorEarth:
                {
                    // Packed trodden dirt floor with scattered crushed gravel stones
                    normalStrength = 2.2f;
                    SamplePeriodicVoronoi(u, v, 18, seed + 149, out float d1, out float _);
                    float gravel = Mathf.Clamp01(1f - d1 * 2.8f) * Mathf.SmoothStep(0.45f, 0.75f, f3);
                    float centerWear = 1f - Mathf.Abs(u - 0.5f) * 1.6f;

                    Color dirtBase = new Color(0.25f, 0.19f, 0.13f);
                    Color wornPath = new Color(0.18f, 0.13f, 0.09f);
                    Color gravelCol = new Color(0.42f, 0.38f, 0.33f);

                    color = Color.Lerp(dirtBase, wornPath, Mathf.Clamp01(centerWear * 0.45f + (1f - fbm) * 0.25f));
                    color = Color.Lerp(color, gravelCol, gravel * 0.60f);
                    float grit = (f5 - 0.5f) * 0.08f;
                    color = new Color(Mathf.Clamp01(color.r + grit), Mathf.Clamp01(color.g + grit), Mathf.Clamp01(color.b + grit));

                    height = fbm * 0.45f + gravel * 0.42f + f4 * 0.15f;
                    break;
                }

                case SurfaceKind.TimberRough:
                {
                    // Rough-hewn aged wood grain with fibers, dark knots, and damp end stains
                    normalStrength = 1.9f;
                    float fiber = PeriodicNoise(u, v, 32, 4, seed + 163);
                    float ring = 0.5f + 0.5f * Mathf.Sin((u * 14f + f1 * 1.6f) * Mathf.PI * 2f);
                    float grime = f2 * 0.5f + f3 * 0.5f;

                    Color woodLight = new Color(0.39f, 0.29f, 0.19f);
                    Color woodDark = new Color(0.20f, 0.14f, 0.09f);
                    Color woodGrime = new Color(0.12f, 0.09f, 0.06f);

                    color = Color.Lerp(woodDark, woodLight, Mathf.Clamp01(ring * 0.55f + fiber * 0.45f));
                    color = Color.Lerp(color, woodGrime, Mathf.SmoothStep(0.55f, 0.90f, grime) * 0.45f);
                    height = ring * 0.35f + fiber * 0.50f + f4 * 0.15f;
                    break;
                }

                case SurfaceKind.ElPasoConcrete:
                {
                    // Poured municipal storm-drain concrete: form-panel seams, aggregate speckles,
                    // subtle vertical moisture streaks & damp darker lower staining.
                    normalStrength = 1.65f;
                    float seamU = Mathf.Min(Mathf.Abs(u - 0.5f), Mathf.Min(u, 1f - u));
                    float seamV = Mathf.Min(Mathf.Abs(v - 0.5f), Mathf.Min(v, 1f - v));
                    float formJoint = 1f - Mathf.SmoothStep(0.004f, 0.015f, Mathf.Min(seamU, seamV));
                    float streak = PeriodicNoise(u, v, 18, 3, seed + 211);
                    float fineAgg = PeriodicNoise(u, v, 48, 48, seed + 223);
                    float dampStain = Mathf.SmoothStep(0.45f, 0.88f, f2 * 0.65f + streak * 0.35f);

                    Color concLight = new Color(0.50f, 0.51f, 0.49f);
                    Color concMid = new Color(0.38f, 0.39f, 0.38f);
                    Color concDamp = new Color(0.23f, 0.25f, 0.24f);

                    color = Color.Lerp(concMid, concLight, Mathf.Clamp01(fbm * 0.60f + fineAgg * 0.40f));
                    color = Color.Lerp(color, concDamp, dampStain * 0.55f);
                    color = Color.Lerp(color, new Color(0.16f, 0.17f, 0.16f), formJoint * 0.65f);
                    height = fbm * 0.42f + fineAgg * 0.28f - formJoint * 0.45f - dampStain * 0.10f;
                    break;
                }

                case SurfaceKind.FineSoil:
                {
                    // Loose shoveled sandy-loam excavated soil with crisp fine sand grain & small dark clods
                    // (zero giant blister dots, calibrated dark earthy albedo so flashlight reveals rich granular soil).
                    normalStrength = 2.0f;
                    float fineSand = PeriodicNoise(u, v, 96, 96, seed + 301);
                    float medGrain = PeriodicNoise(u, v, 40, 40, seed + 317);
                    float clod = PeriodicNoise(u, v, 14, 14, seed + 331);
                    float gritSpeck = Mathf.SmoothStep(0.76f, 0.94f, fineSand);

                    Color darkLoam = new Color(0.14f, 0.10f, 0.07f);
                    Color midSoil = new Color(0.24f, 0.17f, 0.11f);
                    Color ochreSand = new Color(0.35f, 0.26f, 0.17f);
                    Color quartzFleck = new Color(0.46f, 0.39f, 0.31f);

                    color = Color.Lerp(darkLoam, midSoil, Mathf.Clamp01(fbm * 0.65f + clod * 0.35f));
                    color = Color.Lerp(color, ochreSand, Mathf.SmoothStep(0.42f, 0.85f, medGrain * 0.6f + f2 * 0.4f) * 0.62f);
                    color = Color.Lerp(color, quartzFleck, gritSpeck * 0.42f);
                    float micro = (fineSand - 0.5f) * 0.08f;
                    color = new Color(Mathf.Clamp01(color.r + micro), Mathf.Clamp01(color.g + micro), Mathf.Clamp01(color.b + micro));
                    height = fbm * 0.42f + clod * 0.24f + medGrain * 0.22f + fineSand * 0.18f;
                    break;
                }

                case SurfaceKind.IndustrialSteel:
                {
                    // Heavy cold-rolled brushed gunmetal steel with subtle vertical oil streaks,
                    // faint oxide/rust patina near seams, and fine micro-scratches.
                    normalStrength = 1.15f;
                    float brush = PeriodicNoise(u, v, 72, 6, seed + 401);
                    float scratch = PeriodicNoise(u, v, 12, 64, seed + 419);
                    float oilStreak = PeriodicNoise(u, v, 16, 4, seed + 433);
                    float rustPatch = Mathf.SmoothStep(0.64f, 0.90f, f1 * 0.6f + f2 * 0.4f);

                    Color gunmetalDark = new Color(0.13f, 0.14f, 0.15f);
                    Color gunmetalMid = new Color(0.22f, 0.24f, 0.25f);
                    Color brushedHi = new Color(0.30f, 0.32f, 0.33f);
                    Color rustOxide = new Color(0.26f, 0.15f, 0.10f);

                    color = Color.Lerp(gunmetalDark, gunmetalMid, Mathf.Clamp01(fbm * 0.55f + brush * 0.45f));
                    color = Color.Lerp(color, brushedHi, Mathf.SmoothStep(0.55f, 0.88f, scratch) * 0.32f);
                    color = Color.Lerp(color, rustOxide, rustPatch * 0.38f);
                    color *= Mathf.Lerp(0.84f, 1.06f, oilStreak);
                    height = brush * 0.38f + fbm * 0.32f + scratch * 0.20f - rustPatch * 0.12f;
                    break;
                }

                case SurfaceKind.WovenFabric:
                {
                    // Tactile heavy canvas / army wool twill weave with warp/weft thread relief & soft wear.
                    normalStrength = 1.25f;
                    float warp = 0.5f + 0.5f * Mathf.Sin(u * 128f * Mathf.PI * 2f);
                    float weft = 0.5f + 0.5f * Mathf.Sin((v * 128f + u * 32f) * Mathf.PI * 2f);
                    float weave = warp * 0.55f + weft * 0.45f;
                    float drape = PeriodicNoise(u, v, 6, 3, seed + 503);

                    float lum = Mathf.Lerp(0.68f, 1.04f, weave * 0.42f + fbm * 0.38f + drape * 0.20f);
                    color = new Color(lum, lum * 0.99f, lum * 0.96f);
                    height = weave * 0.46f + fbm * 0.34f + drape * 0.20f;
                    break;
                }

                case SurfaceKind.JerrycanMetal:
                {
                    // Weathered stamped industrial crimson-red painted steel with subtle dark grime & edge chips.
                    normalStrength = 1.10f;
                    float grime = PeriodicNoise(u, v, 10, 10, seed + 607);
                    float chip = Mathf.SmoothStep(0.80f, 0.95f, f3 * 0.6f + f4 * 0.4f);
                    Color baseRed = new Color(0.46f, 0.11f, 0.09f);
                    Color deepRed = new Color(0.28f, 0.07f, 0.06f);
                    Color bareSteel = new Color(0.32f, 0.30f, 0.29f);

                    color = Color.Lerp(deepRed, baseRed, Mathf.Clamp01(fbm * 0.60f + grime * 0.40f));
                    color = Color.Lerp(color, bareSteel, chip * 0.45f);
                    height = fbm * 0.45f + grime * 0.30f - chip * 0.25f;
                    break;
                }

                default: // BoulderStone
                {
                    normalStrength = 3.0f;
                    SamplePeriodicVoronoi(u, v, 9, seed + 181, out float d1, out float edge);
                    float crack = 1f - Mathf.SmoothStep(0.02f, 0.12f, edge);

                    Color stoneDark = new Color(0.22f, 0.21f, 0.20f);
                    Color stoneMid = new Color(0.36f, 0.34f, 0.31f);
                    Color rustTint = new Color(0.34f, 0.24f, 0.17f);

                    color = Color.Lerp(stoneDark, stoneMid, Mathf.Clamp01(fbm * 0.75f + (1f - d1) * 0.25f));
                    color = Color.Lerp(color, rustTint, Mathf.SmoothStep(0.62f, 0.92f, f2) * 0.35f);
                    color = Color.Lerp(color, new Color(0.08f, 0.08f, 0.08f), crack * 0.55f);
                    height = fbm * 0.50f + (1f - d1) * 0.35f - crack * 0.35f;
                    break;
                }
            }
        }

        // =========================================================================
        // 3. DETERMINISTIC NOISE & ASSET HELPERS
        // =========================================================================

        private static float Hash2Int(int x, int y, int seed)
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0xFFFF) / 65535f;
        }

        private static float SmoothNoise2D(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);

            float a = Hash2Int(ix, iy, seed);
            float b = Hash2Int(ix + 1, iy, seed);
            float c = Hash2Int(ix, iy + 1, seed);
            float d = Hash2Int(ix + 1, iy + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }

        private static float Fbm2D(float x, float y, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = 1f;
            for (int i = 0; i < 4; i++)
            {
                sum += SmoothNoise2D(x * freq, y * freq, seed + i * 31) * amp;
                freq *= 2.03f;
                amp *= 0.5f;
            }
            return sum;
        }

        private static float PeriodicNoise(float u, float v, int freqX, int freqY, int seed)
        {
            float x = u * freqX;
            float y = v * freqY;
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);

            int x0 = ((ix % freqX) + freqX) % freqX;
            int x1 = (x0 + 1) % freqX;
            int y0 = ((iy % freqY) + freqY) % freqY;
            int y1 = (y0 + 1) % freqY;

            float a = Hash2Int(x0, y0, seed);
            float b = Hash2Int(x1, y0, seed);
            float c = Hash2Int(x0, y1, seed);
            float d = Hash2Int(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }

        private static void SamplePeriodicVoronoi(float u, float v, int cells, int seed,
            out float nearestDist, out float edgeDist)
        {
            float gx = u * cells;
            float gy = v * cells;
            int cx = Mathf.FloorToInt(gx);
            int cy = Mathf.FloorToInt(gy);

            float d1 = 10f;
            float d2 = 10f;
            for (int oy = -1; oy <= 1; oy++)
            {
                for (int ox = -1; ox <= 1; ox++)
                {
                    int nx = cx + ox;
                    int ny = cy + oy;
                    int wx = ((nx % cells) + cells) % cells;
                    int wy = ((ny % cells) + cells) % cells;
                    float px = nx + Hash2Int(wx, wy, seed);
                    float py = ny + Hash2Int(wx, wy, seed + 17);
                    float dx = px - gx;
                    float dy = py - gy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist < d1)
                    {
                        d2 = d1;
                        d1 = dist;
                    }
                    else if (dist < d2)
                    {
                        d2 = dist;
                    }
                }
            }
            nearestDist = d1;
            edgeDist = d2 - d1;
        }

        private static void EnsureAssetFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string normalized = assetFolderPath.Replace('\\', '/').TrimEnd('/');
            string[] parts = normalized.Split('/');
            if (parts.Length < 2) return;
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static Mesh EnsureMeshAsset(string assetPath, Func<Mesh> builder, bool rebuild)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (!rebuild && existing != null)
            {
                return existing;
            }

            Mesh generated = builder();
            string parentDir = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parentDir)) EnsureAssetFolder(parentDir);

            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(generated, existing);
                UnityEngine.Object.DestroyImmediate(generated);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(generated, assetPath);
            AssetDatabase.SaveAssetIfDirty(generated);
            return generated;
        }

        private static Material EnsurePbrMaterial(string matPath, Color baseColor, Texture2D albedo,
            Texture2D normal, float bumpScale, float smoothness, Vector2 tiling)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                string dir = Path.GetDirectoryName(matPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            mat.color = baseColor;
            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", albedo);
                    mat.SetTextureScale("_BaseMap", tiling);
                }
                if (mat.HasProperty("_MainTex"))
                {
                    mat.SetTexture("_MainTex", albedo);
                    mat.SetTextureScale("_MainTex", tiling);
                }
            }
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static Material EnsureSolidOrEmissiveMaterial(string matPath, Color baseColor,
            float smoothness, float metallic, bool emissive, Color emissionColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                string dir = Path.GetDirectoryName(matPath)?.Replace('\\', '/');
                if (!string.IsNullOrEmpty(dir)) EnsureAssetFolder(dir);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            mat.color = baseColor;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        // 256x256 aged hand-sketched tunnel route map for the rest chamber table (Rio Bravo
        // crossing line, east-leg dogleg, chamber mark, and north ascent arrow — zero text logos).
        private static Texture2D EnsureHandDrawnMapTexture(bool rebuild)
        {
            string assetPath = $"{TexDir}/T_SewerTunnel_HandMap.png";
            if (!rebuild)
            {
                Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (existing != null) return existing;
            }

            const int size = 256;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float grain = (Fbm2D(u * 14f, v * 14f, 7101) - 0.5f) * 0.09f;
                    float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) * 12f);
                    float stain = (Fbm2D(u * 4.5f, v * 4.5f, 7129) - 0.5f) * 0.11f;
                    Color c = new Color(0.76f + grain + stain, 0.69f + grain + stain * 0.9f, 0.54f + grain * 0.8f);
                    c *= Mathf.Lerp(0.74f, 1.0f, edge);

                    // Faint blue-slate wavy Rio Bravo river band across v ~ 0.55..0.64
                    float riverCenter = 0.58f + Mathf.Sin(u * 9.0f) * 0.03f;
                    if (Mathf.Abs(v - riverCenter) < 0.045f)
                    {
                        c = Color.Lerp(c, new Color(0.38f, 0.46f, 0.50f), 0.42f);
                    }

                    // Charcoal hand-sketched tunnel route: horizontal dogleg at v ~ 0.22 (u 0.30..0.52),
                    // then straight north line at u ~ 0.52 (v 0.22..0.86)
                    bool onEastLeg = Mathf.Abs(v - 0.22f) < 0.012f && u >= 0.30f && u <= 0.53f;
                    bool onNorthLeg = Mathf.Abs(u - 0.52f) < 0.012f && v >= 0.21f && v <= 0.86f;
                    // Rest chamber circle off West side at (0.47, 0.54)
                    float chamberDist = Vector2.Distance(new Vector2(u, v), new Vector2(0.47f, 0.54f));
                    bool onChamberMark = chamberDist < 0.036f && chamberDist > 0.018f;
                    // Reddish pencil X at north exit (0.52, 0.86)
                    float exDx = Mathf.Abs(u - 0.52f);
                    float exDy = Mathf.Abs(v - 0.86f);
                    bool onExitMark = exDx < 0.04f && exDy < 0.04f && Mathf.Abs(exDx - exDy) < 0.011f;

                    if (onEastLeg || onNorthLeg)
                    {
                        c = Color.Lerp(c, new Color(0.16f, 0.14f, 0.12f), 0.78f);
                    }
                    if (onChamberMark || onExitMark)
                    {
                        c = Color.Lerp(c, new Color(0.58f, 0.16f, 0.12f), 0.82f);
                    }

                    // Faint crease folds
                    if (Mathf.Abs(u - 0.50f) < 0.005f || Mathf.Abs(v - 0.50f) < 0.005f)
                    {
                        c *= 0.88f;
                    }

                    pixels[y * size + x] = (Color32)new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
                }
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string fullPath = Path.Combine(projectRoot, assetPath);
            EnsureAssetFolder(TexDir);
            File.WriteAllBytes(fullPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        // 256x64 U.S. green reflective street-blade sign reading "E 6TH AVE" for El Paso exit.
        private static Texture2D EnsureElPasoStreetSignTexture(bool rebuild)
        {
            string assetPath = $"{TexDir}/T_SewerTunnel_E6thSign.png";
            if (!rebuild)
            {
                Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (existing != null) return existing;
            }

            const int w = 256;
            const int h = 64;
            Color32[] pixels = new Color32[w * h];
            Color32 greenBg = new Color32(18, 92, 48, 255);
            Color32 whiteInk = new Color32(236, 240, 234, 255);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = (x >= 4 && x < w - 4 && y >= 4 && y < h - 4) &&
                                  (x < 7 || x >= w - 7 || y < 7 || y >= h - 7);
                    pixels[y * w + x] = border ? whiteInk : greenBg;
                }
            }

            // Crisp 5x7 uppercase bitmap glyphs for "E 6TH AVE"
            var glyphs = new Dictionary<char, string[]>
            {
                ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
                ['6'] = new[] { "01110", "10000", "10000", "11110", "10001", "10001", "01110" },
                ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
                ['H'] = new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
                ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
                ['V'] = new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" },
                [' '] = new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" },
            };

            string text = "E 6TH AVE";
            const int scale = 4;
            int charAdvance = 6 * scale;
            int totalTextW = text.Length * charAdvance - scale;
            int startX = (w - totalTextW) / 2;
            int startY = (h - 7 * scale) / 2;

            for (int ci = 0; ci < text.Length; ci++)
            {
                if (!glyphs.TryGetValue(text[ci], out string[] rows)) continue;
                int ox = startX + ci * charAdvance;
                for (int gy = 0; gy < 7; gy++)
                {
                    // Flip gy so row 0 is top of texture (y increases upward in Texture2D)
                    string row = rows[6 - gy];
                    for (int gx = 0; gx < 5; gx++)
                    {
                        if (row[gx] != '1') continue;
                        for (int sy = 0; sy < scale; sy++)
                        {
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int px = ox + gx * scale + sx;
                                int py = startY + gy * scale + sy;
                                if (px >= 0 && px < w && py >= 0 && py < h)
                                {
                                    pixels[py * w + px] = whiteInk;
                                }
                            }
                        }
                    }
                }
            }

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string fullPath = Path.Combine(projectRoot, assetPath);
            EnsureAssetFolder(TexDir);
            File.WriteAllBytes(fullPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        // =========================================================================
        // 6. WORLD-SCALE GRAIN-MATCHED TIMBER & SCULPTED EXCAVATION TOOL MESHES
        // =========================================================================

        /// <summary>
        /// Unit cube [-0.5..+0.5] whose wood-grain V coordinate strictly follows the beam's
        /// primary lengthAxis (0 = X, 1 = Y, 2 = Z) at uniform real-world grain scale,
        /// eliminating stretched/sideways grain on horizontal cap beams & stair treads.
        /// </summary>
        private static Mesh BuildTimberBeamMesh(int lengthAxis, float refLength, float refThickness)
        {
            const float vPerMeter = 0.62f;
            const float uPerMeter = 1.90f;
            float vSpan = Mathf.Max(0.12f, refLength * vPerMeter);
            float uSpan = Mathf.Max(0.10f, refThickness * uPerMeter);

            Vector3[] p =
            {
                new Vector3(-0.5f, -0.5f, -0.5f), // 0
                new Vector3( 0.5f, -0.5f, -0.5f), // 1
                new Vector3( 0.5f,  0.5f, -0.5f), // 2
                new Vector3(-0.5f,  0.5f, -0.5f), // 3
                new Vector3(-0.5f, -0.5f,  0.5f), // 4
                new Vector3( 0.5f, -0.5f,  0.5f), // 5
                new Vector3( 0.5f,  0.5f,  0.5f), // 6
                new Vector3(-0.5f,  0.5f,  0.5f), // 7
            };

            // 6 faces, each with outward normal (CW winding viewed from outside for Unity front-face)
            int[][] faceIdx =
            {
                new[] { 0, 3, 2, 1 }, // -Z
                new[] { 5, 6, 7, 4 }, // +Z
                new[] { 4, 7, 3, 0 }, // -X
                new[] { 1, 2, 6, 5 }, // +X
                new[] { 3, 7, 6, 2 }, // +Y
                new[] { 4, 0, 1, 5 }, // -Y
            };

            var verts = new Vector3[24];
            var uvs = new Vector2[24];
            var tris = new int[36];

            for (int f = 0; f < 6; f++)
            {
                int vBase = f * 4;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 v = p[faceIdx[f][k]];
                    verts[vBase + k] = v;

                    // Map primary grain axis to V (fibers run along V in T_SewerTunnel_Timber)
                    // and the orthogonal in-plane axis to U.
                    float coordU, coordV;
                    if (lengthAxis == 0) // beam runs along X
                    {
                        coordV = (v.x + 0.5f) * vSpan;
                        coordU = (f >= 4 ? (v.z + 0.5f) : (f <= 1 ? (v.y + 0.5f) : (v.y + 0.5f))) * uSpan;
                        if (f == 2 || f == 3)
                        {
                            // End grain caps
                            coordU = (v.z + 0.5f) * uSpan;
                            coordV = (v.y + 0.5f) * uSpan;
                        }
                    }
                    else if (lengthAxis == 1) // post runs along Y
                    {
                        coordV = (v.y + 0.5f) * vSpan;
                        coordU = (f <= 1 ? (v.x + 0.5f) : (v.z + 0.5f)) * uSpan;
                        if (f >= 4)
                        {
                            coordU = (v.x + 0.5f) * uSpan;
                            coordV = (v.z + 0.5f) * uSpan;
                        }
                    }
                    else // beam runs along Z
                    {
                        coordV = (v.z + 0.5f) * vSpan;
                        coordU = (f >= 4 ? (v.x + 0.5f) : (v.y + 0.5f)) * uSpan;
                        if (f <= 1)
                        {
                            coordU = (v.x + 0.5f) * uSpan;
                            coordV = (v.y + 0.5f) * uSpan;
                        }
                    }
                    uvs[vBase + k] = new Vector2(coordU, coordV);
                }

                int tBase = f * 6;
                tris[tBase + 0] = vBase + 0;
                tris[tBase + 1] = vBase + 1;
                tris[tBase + 2] = vBase + 2;
                tris[tBase + 3] = vBase + 0;
                tris[tBase + 4] = vBase + 2;
                tris[tBase + 5] = vBase + 3;
            }

            Mesh m = new Mesh { name = $"M_SewerTunnel_TimberAxis{lengthAxis}" };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Sculpted forged-steel double-ended mining pickaxe head: swollen central oval eye
        /// collar, gracefully arched tapered 4-sided pick spike (-X) and flared beveled mattock
        /// adze blade (+X). Centered at the eye socket (0, 0, 0).
        /// </summary>
        private static Mesh BuildPickaxeHeadMesh()
        {
            const int rings = 18;
            const int sides = 8;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float u = r / (float)rings;        // 0 (-X spike) .. 0.5 (eye) .. 1 (+X mattock)
                float x = Mathf.Lerp(-0.26f, 0.25f, u);
                float distFromCenter = Mathf.Abs(u - 0.5f) * 2f; // 0 at eye, 1 at tips
                // Authentic downward curve of a forged railroad/mining pickaxe
                float archY = -0.058f * distFromCenter * distFromCenter;

                float halfH, halfW;
                if (u < 0.5f)
                {
                    // Pick spike side (-X): tapers smoothly from eye boss to a forged square spike
                    float t = (0.5f - u) * 2f; // 0 at eye -> 1 at tip
                    float boss = Mathf.Exp(-t * t * 18f);
                    halfH = Mathf.Lerp(0.025f, 0.0045f, Mathf.Pow(t, 0.85f)) + boss * 0.014f;
                    halfW = Mathf.Lerp(0.024f, 0.0045f, Mathf.Pow(t, 0.90f)) + boss * 0.015f;
                }
                else
                {
                    // Mattock/chisel blade side (+X): widens into a flat beveled digging blade
                    float t = (u - 0.5f) * 2f; // 0 at eye -> 1 at blade edge
                    float boss = Mathf.Exp(-t * t * 18f);
                    halfH = Mathf.Lerp(0.025f, 0.0038f, Mathf.Pow(t, 0.80f)) + boss * 0.014f;
                    halfW = Mathf.Lerp(0.025f, 0.036f, Mathf.Pow(t, 0.70f)) + boss * 0.014f;
                }

                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f + Mathf.PI * 0.125f;
                    float cs = Mathf.Cos(ang);
                    float sn = Mathf.Sin(ang);
                    // Slightly squared forged cross-section (superellipse exponent 0.75)
                    float ly = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 0.78f) * halfH;
                    float lz = Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), 0.78f) * halfW;
                    verts.Add(new Vector3(x, archY + ly, lz));
                    uvs.Add(new Vector2(u * 2f, s / (float)sides));
                }
            }

            for (int r = 0; r < rings; r++)
            {
                int a0 = r * sides;
                int b0 = (r + 1) * sides;
                for (int s = 0; s < sides; s++)
                {
                    int sn = (s + 1) % sides;
                    tris.Add(a0 + s);
                    tris.Add(b0 + s);
                    tris.Add(b0 + sn);
                    tris.Add(a0 + s);
                    tris.Add(b0 + sn);
                    tris.Add(a0 + sn);
                }
            }

            // Cap both forged ends cleanly
            int leftCenter = verts.Count;
            verts.Add(new Vector3(-0.265f, -0.059f, 0f));
            uvs.Add(new Vector2(0f, 0.5f));
            for (int s = 0; s < sides; s++)
            {
                int sn = (s + 1) % sides;
                tris.Add(leftCenter);
                tris.Add(sn);
                tris.Add(s);
            }

            int rightCenter = verts.Count;
            int lastRing = rings * sides;
            verts.Add(new Vector3(0.255f, -0.059f, 0f));
            uvs.Add(new Vector2(2f, 0.5f));
            for (int s = 0; s < sides; s++)
            {
                int sn = (s + 1) % sides;
                tris.Add(rightCenter);
                tris.Add(lastRing + s);
                tris.Add(lastRing + sn);
            }

            Mesh m = new Mesh { name = "M_SewerTunnel_PickaxeHead" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Sculpted round-point steel shovel blade with concave dished scoop, rolled top
        /// foot-tread shoulders, stiffening spine ridge, and tapered conical steel ferrule
        /// socket (local Y = 0 at spade tip -> Y = 0.40 at top of socket).
        /// </summary>
        private static Mesh BuildShovelBladeMesh()
        {
            const int rows = 10;
            const int cols = 10;
            const float thick = 0.005f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Front & back dished spade faces
            for (int face = 0; face < 2; face++)
            {
                int baseV = verts.Count;
                float zOff = (face == 0) ? 0f : -thick;

                for (int r = 0; r <= rows; r++)
                {
                    float v = r / (float)rows; // 0 = sharp tip, 1 = shoulder top
                    float y = v * 0.27f;
                    // Pointed round-spade silhouette
                    float widthProfile = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(v * 0.92f + 0.08f) * Mathf.PI * 0.55f), 0.72f);
                    if (v > 0.85f) widthProfile *= Mathf.Lerp(1.0f, 0.96f, (v - 0.85f) / 0.15f);
                    float halfW = 0.112f * widthProfile;

                    for (int c = 0; c <= cols; c++)
                    {
                        float u = c / (float)cols;
                        float sx = (u * 2f - 1f); // -1 .. +1
                        float x = sx * halfW;
                        // Concave scoop + subtle central stiffening spine near the socket
                        float dishZ = (sx * sx - 1f) * 0.022f * Mathf.Sin(v * Mathf.PI);
                        float spine = Mathf.Exp(-sx * sx * 14f) * v * v * 0.014f;
                        // Rolled foot-tread flanges strictly on left/right shoulders (blended flat across center frog)
                        float treadMask = Mathf.SmoothStep(0.18f, 0.42f, Mathf.Abs(sx));
                        float treadZ = (v > 0.90f) ? (v - 0.90f) * 0.16f * treadMask : 0f;
                        verts.Add(new Vector3(x, y, dishZ + spine + treadZ + zOff));
                        uvs.Add(new Vector2(u, v));
                    }
                }

                int stride = cols + 1;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int i00 = baseV + r * stride + c;
                        int i10 = i00 + 1;
                        int i01 = i00 + stride;
                        int i11 = i01 + 1;
                        if (face == 0)
                        {
                            tris.Add(i00); tris.Add(i01); tris.Add(i11);
                            tris.Add(i00); tris.Add(i11); tris.Add(i10);
                        }
                        else
                        {
                            tris.Add(i00); tris.Add(i11); tris.Add(i01);
                            tris.Add(i00); tris.Add(i10); tris.Add(i11);
                        }
                    }
                }
            }

            // Solid forged conical steel socket ferrule + frog weld sleeving seamlessly from blade spine (Y = 0.18)
            // up around the wooden handle base (Y = 0.42) with outward-facing normals (zero back-face gap!).
            const int sockRings = 8;
            const int sockSides = 12;
            int sockBase = verts.Count;
            for (int r = 0; r <= sockRings; r++)
            {
                float t = r / (float)sockRings;
                float y = Mathf.Lerp(0.185f, 0.420f, t);
                // Flared welded frog base smoothly tapering into tight cylindrical socket around shaft
                float rad = Mathf.Lerp(0.027f, 0.0215f, Mathf.SmoothStep(0f, 1f, t));
                // Smoothly bridges from blade center spine (+0.002) back to handle axis (-0.010)
                float zCenter = Mathf.Lerp(0.002f, -0.010f, Mathf.SmoothStep(0f, 1f, t));
                for (int s = 0; s < sockSides; s++)
                {
                    float ang = (s / (float)sockSides) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rad, y, zCenter + Mathf.Sin(ang) * rad));
                    uvs.Add(new Vector2(s / (float)sockSides, t));
                }
            }
            for (int r = 0; r < sockRings; r++)
            {
                int a0 = sockBase + r * sockSides;
                int b0 = sockBase + (r + 1) * sockSides;
                for (int s = 0; s < sockSides; s++)
                {
                    int sn = (s + 1) % sockSides;
                    // Outward normals in Unity LH coordinates (y increases from a0 to b0, ang increases CCW)
                    tris.Add(a0 + s); tris.Add(b0 + s); tris.Add(b0 + sn);
                    tris.Add(a0 + s); tris.Add(b0 + sn); tris.Add(a0 + sn);
                }
            }
            // Cap lower ferrule weld and upper lip so socket is completely watertight from every angle
            int botCap = verts.Count;
            verts.Add(new Vector3(0f, 0.185f, 0.002f));
            uvs.Add(new Vector2(0.5f, 0f));
            for (int s = 0; s < sockSides; s++)
            {
                int sn = (s + 1) % sockSides;
                tris.Add(botCap); tris.Add(sockBase + s); tris.Add(sockBase + sn);
            }
            int topRing = sockBase + sockRings * sockSides;
            int topCap = verts.Count;
            verts.Add(new Vector3(0f, 0.420f, -0.010f));
            uvs.Add(new Vector2(0.5f, 1f));
            for (int s = 0; s < sockSides; s++)
            {
                int sn = (s + 1) % sockSides;
                tris.Add(topCap); tris.Add(topRing + sn); tris.Add(topRing + s);
            }

            Mesh m = new Mesh { name = "M_SewerTunnel_ShovelBlade" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Hollow flared trapezoidal steel wheelbarrow hopper with angled front pour nose
        /// and rolled lip rim (local origin at bottom center of tray).
        /// </summary>
        private static Mesh BuildWheelbarrowTrayMesh()
        {
            // Outer bottom (y=0), outer top rim (y=0.26), inner rim (inset), inner floor (y=0.018)
            Vector3[] ob =
            {
                new Vector3(-0.20f, 0.00f, -0.28f), // 0 BL
                new Vector3( 0.20f, 0.00f, -0.28f), // 1 BR
                new Vector3( 0.19f, 0.00f,  0.24f), // 2 FR
                new Vector3(-0.19f, 0.00f,  0.24f), // 3 FL
            };
            Vector3[] ot =
            {
                new Vector3(-0.28f, 0.25f, -0.37f), // 4 BL
                new Vector3( 0.28f, 0.25f, -0.37f), // 5 BR
                new Vector3( 0.26f, 0.28f,  0.46f), // 6 FR (sloped forward nose)
                new Vector3(-0.26f, 0.28f,  0.46f), // 7 FL
            };
            Vector3[] it =
            {
                new Vector3(-0.262f, 0.25f, -0.352f), // 8
                new Vector3( 0.262f, 0.25f, -0.352f), // 9
                new Vector3( 0.242f, 0.28f,  0.440f), // 10
                new Vector3(-0.242f, 0.28f,  0.440f), // 11
            };
            Vector3[] ib =
            {
                new Vector3(-0.185f, 0.018f, -0.265f), // 12
                new Vector3( 0.185f, 0.018f, -0.265f), // 13
                new Vector3( 0.175f, 0.018f,  0.225f), // 14
                new Vector3(-0.175f, 0.018f,  0.225f), // 15
            };

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
                tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
            }

            // Outer 4 sloped sides
            for (int k = 0; k < 4; k++)
            {
                int kn = (k + 1) % 4;
                AddQuad(ob[k], ob[kn], ot[kn], ot[k]);
                // Top rim lip
                AddQuad(ot[k], ot[kn], it[kn], it[k]);
                // Inner 4 sloped walls (reversed winding)
                AddQuad(it[k], it[kn], ib[kn], ib[k]);
            }
            // Outer underside & inner floor
            AddQuad(ob[0], ob[3], ob[2], ob[1]);
            AddQuad(ib[0], ib[1], ib[2], ib[3]);

            Mesh m = new Mesh { name = "M_SewerTunnel_WheelbarrowTray" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// High-detail conformal excavated soil & sand heap seated tightly across the ENTIRE
        /// inner trapezoidal floor and walls of BuildWheelbarrowTrayMesh (zero corner gaps!),
        /// rising organically into an asymmetric, hand-shoveled pile with realistic scoop ridges.
        /// </summary>
        private static Mesh BuildWheelbarrowDirtMesh()
        {
            const int nx = 20;
            const int nz = 24;
            int stride = nx + 1;
            int totalVerts = (nx + 1) * (nz + 1);
            Vector3[] verts = new Vector3[totalVerts];
            Vector2[] uvs = new Vector2[totalVerts];
            var tris = new List<int>(nx * nz * 6);

            // Evaluate exact inner wall bounds of BuildWheelbarrowTrayMesh at height fraction hT in [0..1]
            // Inner bottom: x +/-0.185..-0.175, z -0.265..+0.225 (y = 0.018)
            // Inner rim:    x +/-0.262..-0.242, z -0.352..+0.440 (y = 0.25..0.28)
            for (int iz = 0; iz <= nz; iz++)
            {
                float vz = iz / (float)nz; // 0 = rear wall, 1 = front sloped pour nose
                float snz = vz * 2f - 1f;  // [-1..+1]
                for (int ix = 0; ix <= nx; ix++)
                {
                    float ux = ix / (float)nx; // 0 = left wall, 1 = right wall
                    float snx = ux * 2f - 1f;  // [-1..+1]

                    // Distance inward from tray wall edge (0 on exact inner wall perimeter, 1 at center)
                    float edgeDist = 1f - Mathf.Max(Mathf.Abs(snx), Mathf.Abs(snz));
                    float rimBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edgeDist * 1.35f));

                    // Natural uneven wall fill line: fills 100% of floor/corners, slightly lower toward front pour nose
                    float edgeNoise = (Fbm2D(snx * 2.4f + 4.1f, snz * 2.4f + 7.3f, 8821) - 0.5f) * 0.038f;
                    float rimY = Mathf.Lerp(0.185f, 0.155f, vz) + edgeNoise * 0.7f;

                    // Multi-scoop asymmetric shoveled mound rising cleanly in the middle/slightly off-center
                    float d1 = Vector2.Distance(new Vector2(snx, snz), new Vector2(-0.10f, -0.06f));
                    float d2 = Vector2.Distance(new Vector2(snx, snz), new Vector2( 0.22f,  0.14f));
                    float d3 = Vector2.Distance(new Vector2(snx, snz), new Vector2(-0.24f,  0.22f));
                    float scoop1 = Mathf.Exp(-d1 * d1 * 2.2f) * 0.145f;
                    float scoop2 = Mathf.Exp(-d2 * d2 * 3.1f) * 0.095f;
                    float scoop3 = Mathf.Exp(-d3 * d3 * 3.8f) * 0.055f;

                    float ridge = (1f - Mathf.Abs(Fbm2D(snx * 3.6f + 1.7f, snz * 4.2f + 2.9f, 8837) * 2f - 1f)) * 0.036f;
                    float microClod = (Fbm2D(snx * 9.5f + 5.1f, snz * 11.0f + 3.7f, 8861) - 0.5f) * 0.022f;

                    float y = rimY + (scoop1 + scoop2 + scoop3 + ridge) * rimBlend + microClod * (0.25f + 0.75f * rimBlend);
                    y = Mathf.Clamp(y, 0.06f, 0.345f);

                    // Compute exact inner tray X and Z bounds at the perimeter fill height so the dirt skirt
                    // seats flush against every sloped inner steel wall (zero gap AND zero exterior poke-through!)
                    float wallH = Mathf.Clamp01((Mathf.Min(y, 0.235f) - 0.018f) / 0.235f);
                    float zBack = Mathf.Lerp(-0.262f, -0.346f, wallH);
                    float zFront = Mathf.Lerp(0.222f, 0.432f, wallH);
                    float z = Mathf.Lerp(zBack, zFront, vz);

                    float xHalfBack = Mathf.Lerp(0.183f, 0.256f, wallH);
                    float xHalfFront = Mathf.Lerp(0.173f, 0.237f, wallH);
                    float xHalf = Mathf.Lerp(xHalfBack, xHalfFront, vz);
                    float x = snx * xHalf;

                    // Tuck outer perimeter vertices slightly down into the tray seam so edges look naturally settled
                    if (ix == 0 || ix == nx || iz == 0 || iz == nz)
                    {
                        y -= 0.018f;
                    }

                    int idx = iz * stride + ix;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(x * 2.2f + 0.5f, z * 2.2f + 0.5f);
                }
            }

            for (int iz = 0; iz < nz; iz++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    int a = iz * stride + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // +Y upward normals in Unity left-handed coordinates
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            Mesh m = new Mesh { name = "M_SewerTunnel_WheelbarrowDirt" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Spun-metal flared workshop desk lamp shade (hollow conical dome with rolled lip rim
        /// and upper ventilation neck, local origin at top socket neck Y = 0, hanging down to -0.135 m).
        /// </summary>
        private static Mesh BuildDeskLampShadeMesh()
        {
            Vector2[] prof =
            {
                new Vector2(0.001f,  0.025f), // top cap center
                new Vector2(0.026f,  0.025f), // neck top
                new Vector2(0.030f,  0.000f), // neck base
                new Vector2(0.056f, -0.028f), // upper shoulder
                new Vector2(0.095f, -0.088f), // mid flare
                new Vector2(0.118f, -0.128f), // outer bottom rim
                new Vector2(0.120f, -0.134f), // rolled bead outer
                new Vector2(0.112f, -0.134f), // rolled bead inner
                new Vector2(0.088f, -0.086f), // inner cone
                new Vector2(0.048f, -0.028f), // inner upper
                new Vector2(0.022f, -0.004f), // inner socket roof
                new Vector2(0.001f, -0.004f),
            };
            return BuildLatheMesh("M_SewerTunnel_DeskLampShade", prof, 24, 1.0f);
        }

        private static Mesh BuildLatheMesh(string meshName, Vector2[] prof, int segs, float uvTileV)
        {
            var verts = new List<Vector3>(prof.Length * segs);
            var uvs = new List<Vector2>(prof.Length * segs);
            var tris = new List<int>((prof.Length - 1) * segs * 6);

            for (int p = 0; p < prof.Length; p++)
            {
                float r = prof[p].x;
                float y = prof[p].y;
                float v = (p / (float)(prof.Length - 1)) * uvTileV;
                for (int s = 0; s < segs; s++)
                {
                    float ang = (s / (float)segs) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r));
                    uvs.Add(new Vector2(s / (float)segs, v));
                }
            }

            for (int p = 0; p < prof.Length - 1; p++)
            {
                int a0 = p * segs;
                int b0 = (p + 1) * segs;
                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    tris.Add(a0 + s); tris.Add(b0 + sn); tris.Add(b0 + s);
                    tris.Add(a0 + s); tris.Add(a0 + sn); tris.Add(b0 + sn);
                }
            }

            Mesh m = new Mesh { name = meshName };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Softly plump, beveled field-cot pillow with pinched stitched corners and gentle center dimple.
        /// Spans roughly X [-0.18..+0.18], Y [0..0.11], Z [-0.26..+0.26].
        /// </summary>
        private static Mesh BuildCotPillowMesh()
        {
            const int rings = 8;
            const int segs = 20;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Superellipse-blended plump pillow: top dome + bottom face
            for (int side = 0; side < 2; side++)
            {
                float signY = (side == 0) ? 1f : -1f;
                int baseIdx = verts.Count;
                verts.Add(new Vector3(0f, 0.052f + signY * 0.046f, 0f));
                uvs.Add(new Vector2(0.5f, 0.5f));

                for (int r = 1; r <= rings; r++)
                {
                    float t = r / (float)rings;
                    float dome = Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
                    for (int s = 0; s < segs; s++)
                    {
                        float ang = (s / (float)segs) * Mathf.PI * 2f;
                        float ca = Mathf.Cos(ang);
                        float sa = Mathf.Sin(ang);
                        // Squircle cross-section for rectangular pillow with soft rounded corners
                        float sx = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 0.58f);
                        float sz = Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), 0.58f);
                        float x = sx * 0.185f * t;
                        float z = sz * 0.265f * t;
                        float dimple = (side == 0) ? -Mathf.Exp(-t * t * 5.0f) * 0.012f : 0f;
                        float crease = (Fbm2D(x * 8f + 1.2f, z * 8f + 2.3f, 9203) - 0.5f) * 0.008f;
                        float y = 0.052f + signY * (0.052f * dome + dimple) + crease;
                        verts.Add(new Vector3(x, Mathf.Max(0.002f, y), z));
                        uvs.Add(new Vector2(0.5f + x * 2.2f, 0.5f + z * 1.6f));
                    }
                }

                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    if (side == 0)
                    {
                        tris.Add(baseIdx); tris.Add(baseIdx + 1 + sn); tris.Add(baseIdx + 1 + s);
                    }
                    else
                    {
                        tris.Add(baseIdx); tris.Add(baseIdx + 1 + s); tris.Add(baseIdx + 1 + sn);
                    }
                }
                for (int r = 1; r < rings; r++)
                {
                    int a0 = baseIdx + 1 + (r - 1) * segs;
                    int b0 = baseIdx + 1 + r * segs;
                    for (int s = 0; s < segs; s++)
                    {
                        int sn = (s + 1) % segs;
                        if (side == 0)
                        {
                            tris.Add(a0 + s); tris.Add(a0 + sn); tris.Add(b0 + sn);
                            tris.Add(a0 + s); tris.Add(b0 + sn); tris.Add(b0 + s);
                        }
                        else
                        {
                            tris.Add(a0 + s); tris.Add(b0 + sn); tris.Add(a0 + sn);
                            tris.Add(a0 + s); tris.Add(b0 + s); tris.Add(b0 + sn);
                        }
                    }
                }
            }

            Mesh m = new Mesh { name = "M_SewerTunnel_CotPillow" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Sculpted draped work coat or shirt hanging vertically from a wall peg (local origin at
        /// collar peg hook Y = 0, draping down to -0.68 / -0.58 m along -Y, facing +X into the room).
        /// Features natural pinched collar gather, tapered draped silhouette & vertical gravity pleats.
        /// </summary>
        private static Mesh BuildHangingGarmentMesh(bool isCoat)
        {
            const int rows = 14;
            const int cols = 14;
            float height = isCoat ? 0.72f : 0.58f;
            float maxHalfZ = isCoat ? 0.20f : 0.165f;
            float baseThick = isCoat ? 0.078f : 0.056f;
            int seed = isCoat ? 9311 : 9377;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int ringStride = cols * 2;
            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows; // 0 = peg top, 1 = hem bottom
                // Pinched at peg collar, widens through shoulders, hangs softly flared at hem
                float widthProfile = Mathf.Clamp01(0.24f + Mathf.Pow(v, 0.42f) * 0.78f);
                float halfZ = maxHalfZ * widthProfile;
                float y = -v * height;
                float gravityOut = Mathf.Sin(v * Mathf.PI * 0.65f) * 0.032f + v * 0.025f;

                for (int k = 0; k < ringStride; k++)
                {
                    float ang = (k / (float)ringStride) * Mathf.PI * 2f;
                    float sz = Mathf.Cos(ang);
                    float sx = Mathf.Sin(ang);

                    // Soft vertical cloth pleats running down from the peg pinch
                    float pleat = Mathf.Sin(sz * (isCoat ? 5.2f : 6.4f) + v * 1.2f) * 0.016f * (0.3f + 0.7f * v);
                    float n = (Fbm2D(sz * 3.0f + 2.0f, v * 4.5f + 1.0f, seed) - 0.5f) * 0.014f * v;
                    float hemWave = (r == rows) ? Mathf.Sin(sz * 7f) * 0.014f : 0f;

                    float z = sz * halfZ;
                    float x = gravityOut + sx * (baseThick * 0.5f * (0.45f + 0.55f * widthProfile)) + pleat + n;
                    verts.Add(new Vector3(x, y + hemWave, z));
                    uvs.Add(new Vector2((k / (float)ringStride) * 1.4f, v * 1.4f));
                }
            }

            for (int r = 0; r < rows; r++)
            {
                int a0 = r * ringStride;
                int b0 = (r + 1) * ringStride;
                for (int k = 0; k < ringStride; k++)
                {
                    int kn = (k + 1) % ringStride;
                    tris.Add(a0 + k); tris.Add(b0 + kn); tris.Add(a0 + kn);
                    tris.Add(a0 + k); tris.Add(b0 + k); tris.Add(b0 + kn);
                }
            }

            // Cap top collar & bottom hem so mesh is completely solid from every viewing angle
            int topCenter = verts.Count;
            verts.Add(new Vector3(0.01f, 0.012f, 0f));
            uvs.Add(new Vector2(0.5f, 0f));
            for (int k = 0; k < ringStride; k++)
            {
                int kn = (k + 1) % ringStride;
                tris.Add(topCenter); tris.Add(k); tris.Add(kn);
            }

            int botStart = rows * ringStride;
            int botCenter = verts.Count;
            verts.Add(new Vector3(0.03f, -height, 0f));
            uvs.Add(new Vector2(0.5f, 1f));
            for (int k = 0; k < ringStride; k++)
            {
                int kn = (k + 1) % ringStride;
                tris.Add(botCenter); tris.Add(botStart + kn); tris.Add(botStart + k);
            }

            Mesh m = new Mesh { name = isCoat ? "M_SewerTunnel_HangingCoat" : "M_SewerTunnel_HangingShirt" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Chamfered 20L stamped-steel military gasoline jerrycan body (Y = 0..0.41, X = +/-0.145, Z = +/-0.082)
        /// with beveled vertical corners and raised embossed X-reinforcement ribs on both broad sides.
        /// </summary>
        private static Mesh BuildJerrycanBodyMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(0f, 1f));
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
                tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
            }

            // Octagonal chamfered horizontal ring profile (counter-clockwise looking down from +Y)
            const float hx = 0.142f, hz = 0.080f, ch = 0.022f;
            Vector2[] ring =
            {
                new Vector2(-hx + ch, -hz),
                new Vector2( hx - ch, -hz),
                new Vector2( hx, -hz + ch),
                new Vector2( hx,  hz - ch),
                new Vector2( hx - ch,  hz),
                new Vector2(-hx + ch,  hz),
                new Vector2(-hx,  hz - ch),
                new Vector2(-hx, -hz + ch),
            };

            // Vertical profile: bottom foot -> body -> tapered upper shoulder -> flat top deck
            float[] yLevels = { 0.00f, 0.025f, 0.355f, 0.405f };
            float[] scales = { 0.96f, 1.00f, 1.00f, 0.88f };

            for (int ly = 0; ly < yLevels.Length - 1; ly++)
            {
                float y0 = yLevels[ly], y1 = yLevels[ly + 1];
                float s0 = scales[ly], s1 = scales[ly + 1];
                for (int k = 0; k < ring.Length; k++)
                {
                    int kn = (k + 1) % ring.Length;
                    Vector3 p00 = new Vector3(ring[k].x * s0, y0, ring[k].y * s0);
                    Vector3 p10 = new Vector3(ring[kn].x * s0, y0, ring[kn].y * s0);
                    Vector3 p11 = new Vector3(ring[kn].x * s1, y1, ring[kn].y * s1);
                    Vector3 p01 = new Vector3(ring[k].x * s1, y1, ring[k].y * s1);
                    AddQuad(p00, p10, p11, p01);
                }
            }

            // Top & bottom octagonal caps
            int topIdx = verts.Count;
            verts.Add(new Vector3(0f, yLevels[yLevels.Length - 1], 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            float sTop = scales[scales.Length - 1];
            for (int k = 0; k < ring.Length; k++)
            {
                verts.Add(new Vector3(ring[k].x * sTop, yLevels[yLevels.Length - 1], ring[k].y * sTop));
                uvs.Add(new Vector2(0.5f + ring[k].x * 2f, 0.5f + ring[k].y * 2f));
            }
            for (int k = 0; k < ring.Length; k++)
            {
                int kn = (k + 1) % ring.Length;
                tris.Add(topIdx); tris.Add(topIdx + 1 + kn); tris.Add(topIdx + 1 + k);
            }

            // Raised embossed X-stiffening ribs stamped on both broad Z faces (+hz and -hz)
            void AddEmbossedRib(float sideSign, Vector2 a, Vector2 b, float halfW, float depth)
            {
                Vector2 dir = (b - a).normalized;
                Vector2 perp = new Vector2(-dir.y, dir.x) * halfW;
                float zBase = sideSign * hz;
                float zOut = sideSign * (hz + depth);
                Vector3 v0 = new Vector3(a.x - perp.x, a.y - perp.y, zOut);
                Vector3 v1 = new Vector3(b.x - perp.x, b.y - perp.y, zOut);
                Vector3 v2 = new Vector3(b.x + perp.x, b.y + perp.y, zOut);
                Vector3 v3 = new Vector3(a.x + perp.x, a.y + perp.y, zOut);
                if (sideSign > 0f) AddQuad(v0, v3, v2, v1);
                else AddQuad(v0, v1, v2, v3);

                // Side bevel skirts on the embossed rib
                Vector3 b0 = new Vector3(v0.x, v0.y, zBase);
                Vector3 b1 = new Vector3(v1.x, v1.y, zBase);
                Vector3 b2 = new Vector3(v2.x, v2.y, zBase);
                Vector3 b3 = new Vector3(v3.x, v3.y, zBase);
                if (sideSign > 0f)
                {
                    AddQuad(b0, b1, v1, v0);
                    AddQuad(b2, b3, v3, v2);
                }
                else
                {
                    AddQuad(b1, b0, v0, v1);
                    AddQuad(b3, b2, v2, v3);
                }
            }

            foreach (float sideSign in new[] { -1f, 1f })
            {
                AddEmbossedRib(sideSign, new Vector2(-0.088f, 0.09f), new Vector2(0.088f, 0.29f), 0.015f, 0.008f);
                AddEmbossedRib(sideSign, new Vector2(-0.088f, 0.29f), new Vector2(0.088f, 0.09f), 0.015f, 0.008f);
            }

            Mesh m = new Mesh { name = "M_SewerTunnel_JerrycanBody" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        private static Texture2D EnsureRadioFaceTexture(bool rebuild)
        {
            string assetPath = $"{TexDir}/T_SewerTunnel_RadioFace.png";
            if (!rebuild)
            {
                Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (existing != null) return existing;
            }

            const int w = 256;
            const int h = 128;
            Color32[] pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    // Dark brushed metal radio face
                    Color col = new Color(0.14f, 0.145f, 0.15f);

                    // Left speaker grille panel (perforated horizontal mesh slots)
                    if (u >= 0.06f && u <= 0.56f && v >= 0.14f && v <= 0.86f)
                    {
                        bool dotX = (x % 7) >= 2 && (x % 7) <= 5;
                        bool dotY = (y % 6) >= 2 && (y % 6) <= 4;
                        col = (dotX && dotY) ? new Color(0.04f, 0.04f, 0.045f) : new Color(0.24f, 0.23f, 0.21f);
                    }
                    // Right upper analog AM/FM tuning dial window
                    else if (u >= 0.62f && u <= 0.94f && v >= 0.52f && v <= 0.84f)
                    {
                        col = new Color(0.68f, 0.64f, 0.52f); // aged ivory dial face
                        // Dark horizontal frequency rail + tick marks
                        if (Mathf.Abs(v - 0.68f) < 0.025f) col = new Color(0.18f, 0.17f, 0.15f);
                        if ((x % 9 == 0) && v >= 0.62f && v <= 0.78f) col = new Color(0.18f, 0.17f, 0.15f);
                        // Crimson tuning needle at ~102 MHz
                        if (Mathf.Abs(u - 0.81f) < 0.012f) col = new Color(0.76f, 0.14f, 0.10f);
                    }
                    // Metallic bezel frame lines
                    if (x < 4 || x >= w - 4 || y < 4 || y >= h - 4)
                    {
                        col = new Color(0.42f, 0.43f, 0.44f);
                    }

                    pixels[y * w + x] = col;
                }
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string fullPath = Path.Combine(projectRoot, assetPath);
            EnsureAssetFolder(TexDir);
            File.WriteAllBytes(fullPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        /// <summary>
        /// Tapered hollow ribbed steel mining bucket with rolled lip rim (bottom at Y = 0, top at Y = 0.31).
        /// </summary>
        private static Mesh BuildBucketMesh()
        {
            // (radius, height) lathe profile: outer bottom -> outer ribs -> rolled lip -> inner wall -> inner floor
            Vector2[] prof =
            {
                new Vector2(0.001f, 0.000f),
                new Vector2(0.112f, 0.000f),
                new Vector2(0.122f, 0.085f),
                new Vector2(0.128f, 0.095f), // lower rib
                new Vector2(0.125f, 0.105f),
                new Vector2(0.139f, 0.210f),
                new Vector2(0.145f, 0.220f), // upper rib
                new Vector2(0.142f, 0.230f),
                new Vector2(0.153f, 0.300f),
                new Vector2(0.160f, 0.310f), // rolled rim outer
                new Vector2(0.147f, 0.312f), // rolled rim top
                new Vector2(0.141f, 0.296f), // inner wall top
                new Vector2(0.105f, 0.015f), // inner wall bottom
                new Vector2(0.001f, 0.015f), // inner floor center
            };

            const int segs = 18;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int p = 0; p < prof.Length; p++)
            {
                float r = prof[p].x;
                float y = prof[p].y;
                float v = p / (float)(prof.Length - 1);
                for (int s = 0; s < segs; s++)
                {
                    float ang = (s / (float)segs) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r));
                    uvs.Add(new Vector2(s / (float)segs, v));
                }
            }

            for (int p = 0; p < prof.Length - 1; p++)
            {
                int a0 = p * segs;
                int b0 = (p + 1) * segs;
                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    tris.Add(a0 + s); tris.Add(b0 + sn); tris.Add(b0 + s);
                    tris.Add(a0 + s); tris.Add(a0 + sn); tris.Add(b0 + sn);
                }
            }

            Mesh m = new Mesh { name = "M_SewerTunnel_Bucket" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Organic slumped burlap excavation dirt sack with flattened bottom, pinched ears,
        /// natural fabric folds, and a gathered tied neck nub (origin at bottom center).
        /// </summary>
        private static Mesh BuildDirtSackMesh()
        {
            const int lat = 10;
            const int lon = 16;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int j = 0; j <= lat; j++)
            {
                float v = j / (float)lat;
                float phi = (v - 0.5f) * Mathf.PI; // -pi/2 .. +pi/2
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);

                for (int i = 0; i <= lon; i++)
                {
                    float u = i / (float)lon;
                    float theta = u * Mathf.PI * 2f;
                    float nx = cp * Mathf.Cos(theta);
                    float ny = sp;
                    float nz = cp * Mathf.Sin(theta);

                    // Pillow-like sack proportions with gravity slump & tied neck at +X end
                    float x = nx * 0.30f;
                    float z = nz * 0.19f;
                    float y = ny * 0.11f;

                    // Flatten underside so it rests solidly on the dirt floor
                    if (y < 0f) y *= 0.42f;
                    // Pinch slightly near +X end to simulate tied burlap neck
                    if (nx > 0.55f)
                    {
                        float pinch = (nx - 0.55f) / 0.45f;
                        float neckScale = Mathf.Lerp(1.0f, 0.45f, Mathf.Sin(pinch * Mathf.PI * 0.7f));
                        y *= neckScale;
                        z *= neckScale;
                    }
                    // Organic lumpy dirt fill & cloth creases
                    float lump = (Fbm2D(u * 4.5f, v * 3.5f, 9103) - 0.5f) * 0.028f;
                    x += nx * lump;
                    y += Mathf.Max(0f, ny) * lump * 0.9f;
                    z += nz * lump;

                    verts.Add(new Vector3(x, y + 0.048f, z));
                    uvs.Add(new Vector2(u * 2f, v * 1.5f));
                }
            }

            int stride = lon + 1;
            for (int j = 0; j < lat; j++)
            {
                for (int i = 0; i < lon; i++)
                {
                    int i00 = j * stride + i;
                    int i10 = i00 + 1;
                    int i01 = i00 + stride;
                    int i11 = i01 + 1;
                    tris.Add(i00); tris.Add(i01); tris.Add(i11);
                    tris.Add(i00); tris.Add(i11); tris.Add(i10);
                }
            }

            Mesh m = new Mesh { name = "M_SewerTunnel_DirtSack" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Recessed hollow circular concrete manhole riser chimney (inner radius 0.44 m, outer flange
        /// radius 0.56 m, height 0.56 m from Y = 0 at vault ceiling up to Y = 0.56 right beneath the
        /// cast-iron E 6th Ave street lid). Open at the bottom so looking up from the ladder shows a
        /// real ribbed concrete manhole shaft instead of a flat cylinder protruding below the ceiling.
        /// </summary>
        private static Mesh BuildElPasoManholeRiserMesh()
        {
            const int sides = 24;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Profile points (radius, y, vCoord) sweeping from outer underside ceiling lip ->
            // inner vertical concrete throat with 2 subtle precast ring joints -> top rim beneath lid.
            Vector3[] profile =
            {
                new Vector3(0.56f, 0.00f, 0.00f), // outer flush ceiling flange
                new Vector3(0.47f, 0.00f, 0.12f), // inner chamfer start
                new Vector3(0.44f, 0.05f, 0.22f), // lower precast riser inner wall
                new Vector3(0.45f, 0.22f, 0.48f), // subtle precast ring joint groove
                new Vector3(0.435f, 0.25f, 0.54f),
                new Vector3(0.435f, 0.42f, 0.78f),
                new Vector3(0.42f, 0.52f, 0.94f), // cast-iron frame neck right under lid
                new Vector3(0.00f, 0.53f, 1.00f), // dark recessed underside cap (no sky bleed)
            };

            int pCount = profile.Length;
            for (int p = 0; p < pCount; p++)
            {
                float r = profile[p].x;
                float y = profile[p].y;
                float v = profile[p].z;
                for (int s = 0; s <= sides; s++)
                {
                    float u = s / (float)sides;
                    float theta = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r));
                    uvs.Add(new Vector2(u * 2.0f, v));
                }
            }

            int stride = sides + 1;
            for (int p = 0; p < pCount - 1; p++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int i00 = p * stride + s;
                    int i10 = i00 + 1;
                    int i01 = i00 + stride;
                    int i11 = i01 + 1;
                    // Inward-facing / downward-facing normals visible from inside the storm drain
                    tris.Add(i00); tris.Add(i10); tris.Add(i11);
                    tris.Add(i00); tris.Add(i11); tris.Add(i01);
                }
            }

            Mesh m = new Mesh { name = "M_SewerTunnel_ElPasoManholeRiser" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Single unified underside ceiling mesh for the entire El Paso storm-drain junction
        /// (main gallery + North manhole alcove) with uniform world-scale planar UVs and an exact
        /// circular cutout around the manhole riser at (0, 0), eliminating stretched vs squished
        /// box UVs and any square corner gap behind the round concrete riser collar.
        /// </summary>
        private static Mesh BuildElPasoCeilingMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            const float uvScale = 0.42f; // * 1.5 material tiling = uniform ~0.63 tiles/m across entire ceiling
            const float joinZ = -1.08f;

            // 1. Main East-West gallery ceiling quad: x in [-2.85..+2.85], z in [-6.95..joinZ], facing -Y
            Vector3[] gPts =
            {
                new Vector3(-2.85f, 0f, -6.95f),
                new Vector3( 2.85f, 0f, -6.95f),
                new Vector3( 2.85f, 0f,  joinZ),
                new Vector3(-2.85f, 0f,  joinZ),
            };
            int gBase = verts.Count;
            for (int i = 0; i < 4; i++)
            {
                verts.Add(gPts[i]);
                uvs.Add(new Vector2(gPts[i].x * uvScale, gPts[i].z * uvScale));
            }
            tris.Add(gBase + 0); tris.Add(gBase + 1); tris.Add(gBase + 2);
            tris.Add(gBase + 0); tris.Add(gBase + 2); tris.Add(gBase + 3);

            // 2. North manhole alcove ceiling: rect [-1.55..+1.55] x [joinZ..+0.98] minus centered circle r = 0.45 m
            const float minX = -1.55f, maxX = 1.55f;
            const float minZ = joinZ, maxZ = 0.98f;
            const float holeR = 0.45f;

            var angles = new List<float>();
            const int circleSteps = 24;
            for (int i = 0; i < circleSteps; i++)
            {
                angles.Add(-Mathf.PI + (i / (float)circleSteps) * Mathf.PI * 2f);
            }
            // Insert the 4 exact outer rectangle corner angles so outer edges stay razor straight
            angles.Add(Mathf.Atan2(minZ, minX));
            angles.Add(Mathf.Atan2(minZ, maxX));
            angles.Add(Mathf.Atan2(maxZ, maxX));
            angles.Add(Mathf.Atan2(maxZ, minX));
            angles.Sort();

            // Deduplicate nearly identical angles
            var ringAngles = new List<float>();
            for (int i = 0; i < angles.Count; i++)
            {
                if (ringAngles.Count == 0 || Mathf.Abs(angles[i] - ringAngles[ringAngles.Count - 1]) > 0.002f)
                {
                    ringAngles.Add(angles[i]);
                }
            }

            int ringBase = verts.Count;
            int count = ringAngles.Count;
            for (int i = 0; i < count; i++)
            {
                float a = ringAngles[i];
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);

                Vector3 inner = new Vector3(ca * holeR, 0f, sa * holeR);
                float tx = ca > 1e-5f ? (maxX / ca) : (ca < -1e-5f ? (minX / ca) : 1e9f);
                float tz = sa > 1e-5f ? (maxZ / sa) : (sa < -1e-5f ? (minZ / sa) : 1e9f);
                float t = Mathf.Min(tx, tz);
                Vector3 outer = new Vector3(ca * t, 0f, sa * t);

                verts.Add(inner);
                uvs.Add(new Vector2(inner.x * uvScale, inner.z * uvScale));
                verts.Add(outer);
                uvs.Add(new Vector2(outer.x * uvScale, outer.z * uvScale));
            }

            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                int in0 = ringBase + i * 2;
                int out0 = in0 + 1;
                int in1 = ringBase + next * 2;
                int out1 = in1 + 1;

                // Downward-facing (-Y) winding visible from inside the El Paso storm drain
                tris.Add(in0); tris.Add(out0); tris.Add(out1);
                tris.Add(in0); tris.Add(out1); tris.Add(in1);
            }

            Mesh m = new Mesh { name = "M_SewerTunnel_ElPasoCeiling" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        // Crisp 512x192 stenciled municipal sign / utility plaque texture with full 5x7 uppercase bitmap font.
        private static Texture2D EnsureMunicipalSignTexture(string fileName, Color32 bgColor, Color32 textColor,
            Color32 borderColor, string[] lines, bool rebuild)
        {
            string assetPath = $"{TexDir}/{fileName}";
            if (!rebuild)
            {
                Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (existing != null) return existing;
            }

            const int w = 512;
            const int h = 192;
            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = (x >= 8 && x < w - 8 && y >= 8 && y < h - 8) &&
                                  (x < 14 || x >= w - 14 || y < 14 || y >= h - 14);
                    // Subtle weathered grime variation
                    int grime = ((x * 37 + y * 91) ^ (x * y)) & 15;
                    byte r = (byte)Mathf.Clamp(bgColor.r + grime - 8, 0, 255);
                    byte g = (byte)Mathf.Clamp(bgColor.g + grime - 8, 0, 255);
                    byte b = (byte)Mathf.Clamp(bgColor.b + grime - 8, 0, 255);
                    pixels[y * w + x] = border ? borderColor : new Color32(r, g, b, 255);
                }
            }

            // Corner rivets
            int[][] rivets = { new[] { 24, 24 }, new[] { w - 24, 24 }, new[] { 24, h - 24 }, new[] { w - 24, h - 24 } };
            foreach (int[] rv in rivets)
            {
                for (int dy = -5; dy <= 5; dy++)
                {
                    for (int dx = -5; dx <= 5; dx++)
                    {
                        if (dx * dx + dy * dy > 25) continue;
                        int px = rv[0] + dx, py = rv[1] + dy;
                        if (px >= 0 && px < w && py >= 0 && py < h)
                            pixels[py * w + px] = borderColor;
                    }
                }
            }

            var font = GetBitmapFont5x7();
            int lineCount = lines.Length;
            const int scale = 3;
            int lineStep = 7 * scale + 18;
            int totalH = lineCount * lineStep - 18;
            int topY = (h + totalH) / 2 - 7 * scale;

            for (int li = 0; li < lineCount; li++)
            {
                string txt = (lines[li] ?? "").ToUpperInvariant();
                int charAdv = 6 * scale;
                int lineW = txt.Length * charAdv - scale;
                int startX = (w - lineW) / 2;
                int baseY = topY - li * lineStep;
                Color32 ink = (li == 0) ? borderColor : textColor;

                for (int ci = 0; ci < txt.Length; ci++)
                {
                    if (!font.TryGetValue(txt[ci], out string[] rows)) continue;
                    int ox = startX + ci * charAdv;
                    for (int gy = 0; gy < 7; gy++)
                    {
                        string row = rows[6 - gy];
                        for (int gx = 0; gx < 5; gx++)
                        {
                            if (row[gx] != '1') continue;
                            for (int sy = 0; sy < scale; sy++)
                            {
                                for (int sx = 0; sx < scale; sx++)
                                {
                                    int px = ox + gx * scale + sx;
                                    int py = baseY + gy * scale + sy;
                                    if (px >= 0 && px < w && py >= 0 && py < h)
                                        pixels[py * w + px] = ink;
                                }
                            }
                        }
                    }
                }
            }

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string fullPath = Path.Combine(projectRoot, assetPath);
            EnsureAssetFolder(TexDir);
            File.WriteAllBytes(fullPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Dictionary<char, string[]> GetBitmapFont5x7()
        {
            return new Dictionary<char, string[]>
            {
                ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
                ['B'] = new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" },
                ['C'] = new[] { "01110", "10001", "10000", "10000", "10000", "10001", "01110" },
                ['D'] = new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" },
                ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
                ['F'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" },
                ['G'] = new[] { "01110", "10001", "10000", "10111", "10001", "10001", "01110" },
                ['H'] = new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
                ['I'] = new[] { "01110", "00100", "00100", "00100", "00100", "00100", "01110" },
                ['J'] = new[] { "00111", "00010", "00010", "00010", "10010", "10010", "01100" },
                ['K'] = new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" },
                ['L'] = new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" },
                ['M'] = new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
                ['N'] = new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" },
                ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
                ['P'] = new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" },
                ['Q'] = new[] { "01110", "10001", "10001", "10001", "10101", "10010", "01101" },
                ['R'] = new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
                ['S'] = new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" },
                ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
                ['U'] = new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" },
                ['V'] = new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" },
                ['W'] = new[] { "10001", "10001", "10001", "10101", "10101", "11011", "10001" },
                ['X'] = new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" },
                ['Y'] = new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" },
                ['Z'] = new[] { "11111", "00001", "00010", "00100", "01000", "10000", "11111" },
                ['0'] = new[] { "01110", "10011", "10101", "10101", "11001", "10001", "01110" },
                ['1'] = new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
                ['2'] = new[] { "01110", "10001", "00001", "00110", "01000", "10000", "11111" },
                ['3'] = new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" },
                ['4'] = new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
                ['5'] = new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" },
                ['6'] = new[] { "01110", "10000", "10000", "11110", "10001", "10001", "01110" },
                ['7'] = new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
                ['8'] = new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
                ['9'] = new[] { "01110", "10001", "10001", "01111", "00001", "00001", "01110" },
                ['-'] = new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" },
                ['.'] = new[] { "00000", "00000", "00000", "00000", "00000", "01100", "01100" },
                [' '] = new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" },
            };
        }
    }
}
