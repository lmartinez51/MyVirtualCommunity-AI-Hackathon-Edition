using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using MyVirtualCommunity.Client.World;
using UColor = UnityEngine.Color;
using GColor = System.Drawing.Color;
using GFont = System.Drawing.Font;
using GFontStyle = System.Drawing.FontStyle;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Clean, real-scale, completely open exterior-matched structural shell for
    /// "La Esquina de Chihuas · Resto-Bar" (X = -12.00 to -52.00, SW salon 10.10 m clear E-W):
    ///   - ZERO internal partition walls, booths, tables, chairs, stools, or kitchen dividers
    ///   - ALL 3 real exterior doors physically aligned 1:1:
    ///       1. Main entrance on Av. Benito Juárez (X = -12.00, Z = -17.18)
    ///       2. Double EXIT door on 413 C. Ignacio Mariscal (X = -51.72, Z = -17.88..-16.32)
    ///          with World Core-driven bottom daylight slit
    ///       3. Single panic-bar emergency exit door on 175 Azucenas (Z = -26.40, X = -43.20..-42.30)
    ///   - Authentic South wall (May 2023 / Apr 2024 / Mar 2022):
    ///       * Warm cream-yellow bar-end plaster wall (X = -51.60..-49.30) + wainscot seam
    ///       * Dark vertical mullion separator (X = -49.30..-49.10)
    ///       * Raised backlit cutout "LA ESQUINA DE CHIHUAS" sign (NO box border!)
    ///       * Slate-blue wall + uniform world-UV stepped brick rising East->West to mullion
    ///       * Cream SE corner pillar with vertical air vent grille (X = -42.18..-41.60)
    ///   - ONLY Barra 1 anchored flush against the blind West Mariscal wall (Z = -26.20..-19.20),
    ///     with smooth procedural curved white canopy, dark upper AC-vent bulkhead, hidden magenta
    ///     indirect cove lighting, and sculpted dark ceiling lobes over the SW open hall.
    ///   - Bartender entrance cleanly open on the far-right / North end (Z = -19.80..-19.00).
    /// </summary>
    public static class LaEsquinaDeChihuasShellBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string ShellRootName = "LaEsquinaDeChihuas_Shell_Root";

        private const string MatDir = "Assets/Settings/Chihuas";
        private const string TexDir = "Assets/Textures/Environment/Chihuas";
        private const string VerifyShotsDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\renders_chihuas_shell";

        private const string CutoutTexPath = TexDir + "/T_CH_BarEndLogoCutout.png";
        private const string HaloTexPath = TexDir + "/T_CH_BarEndLogoHalo.png";
        private const string StaffSignTexPath = TexDir + "/T_CH_StaffOnlySign.png";
        private const string LobbyHeroTexPath = TexDir + "/T_CH_Gallery_LobbyHero.png";
        private const string VasCutoutTexPath = TexDir + "/T_CH_VasOVienesCutout.png";
        private const string VasHaloTexPath = TexDir + "/T_CH_VasOVienesHalo.png";
        private const string TipoCambioTexPath = TexDir + "/T_CH_TipoCambioSign_Clean.png";
        private const string NoFumarTexPath = TexDir + "/T_CH_NoFumarSign.png";
        private const string TalaveraTexPath = TexDir + "/T_CH_TalaveraPlanter.png";
        private const string WestRestoCutoutTexPath = TexDir + "/T_CH_WestRestoBarCutout.png";
        private const string WestRestoHaloTexPath = TexDir + "/T_CH_WestRestoBarHalo.png";
        private const string Exit413SignTexPath = TexDir + "/T_CH_Exit413Sign.png";
        private const string ExtintorPlaqueTexPath = TexDir + "/T_CH_ExtintorPlaque.png";
        private const string RutaEvacTexPath = TexDir + "/T_CH_RutaEvacuacion.png";
        private const string ChihuahuaNeonTexPath = TexDir + "/T_CH_ChihuahuaNeonMap.png";
        private const string LaXNightTexPath = TexDir + "/T_CH_Gallery_LaX_Night.png";
        private const string JuanGabrielTexPath = TexDir + "/T_CH_Gallery_JuanGabriel.png";
        private const string PanchoVillaTexPath = TexDir + "/T_CH_Gallery_PanchoVilla.png";
        private const string JuarezHeritage0TexPath = TexDir + "/T_CH_Gallery_JuarezHeritage_0.png";
        private const string JuarezHeritage1TexPath = TexDir + "/T_CH_Gallery_JuarezHeritage_1.png";
        private const string JuarezHeritage2TexPath = TexDir + "/T_CH_Gallery_JuarezHeritage_2.png";
        private const string JuarezHeritage3TexPath = TexDir + "/T_CH_Gallery_JuarezHeritage_3.png";
        private const string JuarezHeritage4TexPath = TexDir + "/T_CH_Gallery_JuarezHeritage_4.png";
        private const string VenetianPlasterTexPath = TexDir + "/T_CH_VenetianPlasterLobe.png";
        private const string MexicoMapTexPath = TexDir + "/T_CH_MexicoMapMural.png";
        private const string TuftedLeatherTexPath = TexDir + "/T_CH_TuftedBlackLeather.png";
        private const string BoothWoodTexPath = TexDir + "/T_CH_DarkWalnutBoothWood.png";
        private const string TvSportsHdTexPath = TexDir + "/T_CH_TvSports_HD.png";
        private const string TvMusicHdTexPath = TexDir + "/T_CH_TvMusic_HD.png";
        private const string TvPromoHdTexPath = TexDir + "/T_CH_TvPromo_HD.png";
        private const string TableMenuTexPath = TexDir + "/T_CH_TableMenu.png";
        private const string ChihuasExtSignCutoutTexPath = TexDir + "/T_CH_ExtSign_Cutout.png";
        private const string ChihuasExtSignHaloTexPath = TexDir + "/T_CH_ExtSign_Halo.png";
        private const string ChihuasQrPlaqueTexPath = TexDir + "/T_CH_QrPlaque_GoogleMaps.png";
        private const string EstebanChestLogoTexPath = TexDir + "/T_CH_Esteban_ChestLogo.png";
        private const string ChihuasMapsUrl = "https://maps.app.goo.gl/BgQDCkhitQbiyyA38";
        private const string CanopyMeshAssetPath = MatDir + "/CH_Bar1_CurvedCanopy.asset";
        private const string Bar2CanopyMeshAssetPath = MatDir + "/CH_Bar2_CurvedCanopy.asset";
        private const string LobesMeshAssetPath = MatDir + "/CH_Hall_CeilingLobes.asset";
        private const string Salon1LobesMeshAssetPath = MatDir + "/CH_Salon1_CeilingLobes.asset";
        private const string ChandelierGlobeMeshAssetPath = MatDir + "/CH_WovenChandelierShade.asset";
        private const string SteppedBrickMeshAssetPath = MatDir + "/CH_SouthWall_SteppedBrickMesh.asset";
        private const string EastStoneMeshAssetPath = MatDir + "/CH_EastWall_StackedStoneMesh.asset";
        private const string NorthStoneMeshAssetPath = MatDir + "/CH_NorthWall_StackedStoneMesh.asset";
        private const string Salon1SouthStoneMeshAssetPath = MatDir + "/CH_Salon1_SouthStoneMesh.asset";
        private const string EntryStoneMeshAssetPath = MatDir + "/CH_Entry_StackedStoneMesh.asset";
        private const string EntryBrickMeshAssetPath = MatDir + "/CH_Entry_SteppedBrickMesh.asset";

        private const float FloorTopY = 0.20f;
        private const float SwEastBoundaryX = -41.50f;
        private const float SwInteriorEastX = -41.60f;
        private const float AzucenasDoorMinX = -43.20f;
        private const float AzucenasDoorMaxX = -42.30f;
        private const float BanosCorrMinZ = -22.05f;
        private const float BanosCorrMaxZ = -20.77f;
        private const float BanosCorrMidZ = -21.41f;
        private const float SwNorthWallZ = BanosCorrMinZ;
        private const float SwSouthWallZ = -28.80f;

        [MenuItem("MyVirtualCommunity/La Esquina de Chihuas/Rebuild Structural Shell Only")]
        public static void RebuildStructuralShellOnlyMenu()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[ChihuasShellBuilder] Failed to open scene: {ScenePath}");
                return;
            }
            GameObject bldgRoot = GameObject.Find("NWCorner_AnnexBuilding");
            if (bldgRoot == null)
            {
                Debug.LogError("[ChihuasShellBuilder] Missing 'NWCorner_AnnexBuilding'.");
                return;
            }
            BuildChihuasArchitecturalShell(bldgRoot.transform);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("MyVirtualCommunity/La Esquina de Chihuas/Rebuild Full Annex + Chihuas Shell, Verify & Capture")]
        public static void RebuildAndVerifyChihuasShell()
        {
            WestAzucenasCornerBuilder.RebuildNWCornerAnnexBuildingOnly();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[ChihuasShellBuilder] FAIL: Could not re-open {ScenePath}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            // Strict idempotency pass
            GameObject bldgRoot = GameObject.Find("NWCorner_AnnexBuilding");
            if (bldgRoot != null)
            {
                BuildChihuasArchitecturalShell(bldgRoot.transform);
            }
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            bool ok = RunVerificationChecks();
            CaptureVerificationScreenshots();

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        public static void BuildChihuasArchitecturalShell(Transform bldgRoot)
        {
            if (bldgRoot == null) throw new ArgumentNullException(nameof(bldgRoot));

            Transform existing = bldgRoot.Find(ShellRootName);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            // Clean open-canvas reset: destroy any old decorated interior root!
            Transform oldInt = bldgRoot.Find("LaEsquinaDeChihuas_Interior_Root");
            if (oldInt != null) UnityEngine.Object.DestroyImmediate(oldInt.gameObject);

            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(TexDir);

            // Generate dedicated backlit cutout logo + halo + East gallery + North Vas ó Vienes + West 413/Resto-Bar wall textures & import cleanly
            GenerateBarEndLogoTextures();
            GenerateEastWallGalleryTextures();
            GenerateNorthWallTextures();
            GenerateWestExitAndLogoTextures();
            GenerateSalon1Textures();
            GenerateTvAndMenuTextures();
            GenerateChihuasExteriorFase3Textures();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureAlphaTextureImporter(CutoutTexPath);
            ConfigureAlphaTextureImporter(HaloTexPath);
            ConfigureAlphaTextureImporter(VasCutoutTexPath);
            ConfigureAlphaTextureImporter(VasHaloTexPath);
            ConfigureAlphaTextureImporter(WestRestoCutoutTexPath);
            ConfigureAlphaTextureImporter(WestRestoHaloTexPath);
            ConfigureAlphaTextureImporter(ChihuahuaNeonTexPath);
            ConfigureAlphaTextureImporter(ChihuasExtSignCutoutTexPath);
            ConfigureAlphaTextureImporter(ChihuasExtSignHaloTexPath);
            ConfigureAlphaTextureImporter(EstebanChestLogoTexPath);
            ConfigurePointOpaqueTextureImporter(ChihuasQrPlaqueTexPath);
            ConfigureOpaqueTextureImporter(StaffSignTexPath);
            ConfigureOpaqueTextureImporter(LobbyHeroTexPath);
            ConfigureOpaqueTextureImporter(TipoCambioTexPath);
            ConfigureOpaqueTextureImporter(NoFumarTexPath);
            ConfigureOpaqueTextureImporter(TalaveraTexPath);
            ConfigureOpaqueTextureImporter(Exit413SignTexPath);
            ConfigureOpaqueTextureImporter(ExtintorPlaqueTexPath);
            ConfigureOpaqueTextureImporter(RutaEvacTexPath);
            ConfigureOpaqueTextureImporter(LaXNightTexPath);
            ConfigureOpaqueTextureImporter(JuanGabrielTexPath);
            ConfigureOpaqueTextureImporter(PanchoVillaTexPath);
            ConfigureOpaqueTextureImporter(JuarezHeritage0TexPath);
            ConfigureOpaqueTextureImporter(JuarezHeritage1TexPath);
            ConfigureOpaqueTextureImporter(JuarezHeritage2TexPath);
            ConfigureOpaqueTextureImporter(JuarezHeritage3TexPath);
            ConfigureOpaqueTextureImporter(JuarezHeritage4TexPath);
            ConfigureOpaqueTextureImporter(MexicoMapTexPath);
            EnsureRepeatWrapMode(VenetianPlasterTexPath);
            EnsureRepeatWrapMode(TuftedLeatherTexPath);
            EnsureRepeatWrapMode(BoothWoodTexPath);
            for (int gi = 0; gi < 6; gi++)
                ConfigureOpaqueTextureImporter($"{TexDir}/T_CH_Gallery_Bw_{gi}.png");
            ConfigureOpaqueTextureImporter($"{TexDir}/T_CH_NightCityMural.png");
            ConfigureOpaqueTextureImporter(TvSportsHdTexPath);
            ConfigureOpaqueTextureImporter(TvMusicHdTexPath);
            ConfigureOpaqueTextureImporter(TvPromoHdTexPath);
            ConfigureOpaqueTextureImporter(TableMenuTexPath);

            // Build & persist curved woven bentwood chandelier shade asset once for all pendant lamps
            Mesh wovenShadeMesh = BuildWovenChandelierGlobeMesh();
            SaveOrReplaceMeshAsset(wovenShadeMesh, ChandelierGlobeMeshAssetPath);

            // Ensure stepped brick & stacked stone textures wrap cleanly for world-space UVs
            string brickTexPath = $"{TexDir}/T_CH_SteppedBrick.png";
            EnsureRepeatWrapMode(brickTexPath);
            string stoneTexPath = $"{TexDir}/T_CH_StackedStone.png";
            EnsureRepeatWrapMode(stoneTexPath);

            // Reuse polished materials where available, with safe fallbacks
            Material woodFloorMat = LoadOrColor($"{MatDir}/CH_WoodPlankFloor_Tex.mat", new UColor(0.46f, 0.34f, 0.22f), 0.34f, 0.0f);
            Material stackedStoneMat = LoadOrColor($"{MatDir}/CH_StackedStone_Small.mat", new UColor(0.56f, 0.43f, 0.30f), 0.14f, 0.0f);
            Material stackedStoneWorldMat = CreateOrGetTexMat($"{MatDir}/CH_StackedStone_WorldUV.mat", stoneTexPath, 0.14f, Vector2.one, new UColor(0.96f, 0.90f, 0.82f));
            Material steppedBrickMat = CreateOrGetTexMat($"{MatDir}/CH_SteppedBrick_WorldUV.mat", brickTexPath, 0.14f, Vector2.one, new UColor(0.92f, 0.86f, 0.80f));
            Material creamPlasterMat = CreateOrGetColorMat($"{MatDir}/CH_CreamPlaster.mat", new UColor(0.84f, 0.77f, 0.63f), 0.14f, 0.0f);
            Material yellowUpperMat = CreateOrGetColorMat($"{MatDir}/CH_BarEndYellowUpper.mat", new UColor(0.87f, 0.76f, 0.53f), 0.12f, 0.0f);
            Material yellowLowerMat = CreateOrGetColorMat($"{MatDir}/CH_BarEndYellowLower.mat", new UColor(0.90f, 0.82f, 0.63f), 0.26f, 0.0f);
            Material yellowSeamMat = CreateOrGetColorMat($"{MatDir}/CH_BarEndYellowSeam.mat", new UColor(0.76f, 0.65f, 0.44f), 0.18f, 0.0f);
            Material darkNavyMat = CreateOrGetColorMat($"{MatDir}/CH_DarkNavyUpper.mat", new UColor(0.11f, 0.24f, 0.38f), 0.16f, 0.0f);
            Material royalBlueMat = CreateOrGetColorMat($"{MatDir}/CH_RoyalBlueBand.mat", new UColor(0.08f, 0.27f, 0.56f), 0.18f, 0.0f);
            Material darkWoodGlossMat = LoadOrColor($"{MatDir}/CH_DarkWoodGloss.mat", new UColor(0.21f, 0.12f, 0.06f), 0.62f, 0.02f);
            Material darkWoodMatteMat = LoadOrColor($"{MatDir}/CH_DarkWoodMatte.mat", new UColor(0.18f, 0.10f, 0.05f), 0.28f, 0.0f);
            Material darkBulkheadMat = CreateOrGetColorMat($"{MatDir}/CH_DarkBulkhead.mat", new UColor(0.16f, 0.16f, 0.18f), 0.18f, 0.05f);
            Material darkCeilingLobeMat = CreateOrGetTexMat($"{MatDir}/CH_CeilingDarkLobe.mat", VenetianPlasterTexPath, 0.24f, new Vector2(1f, 1f), new UColor(0.95f, 0.88f, 0.80f));
            Material blackMetalMat = CreateOrGetColorMat($"{MatDir}/CH_BlackMetal.mat", new UColor(0.09f, 0.10f, 0.11f), 0.44f, 0.55f);
            Material aluminumMat = CreateOrGetColorMat($"{MatDir}/CH_Aluminum.mat", new UColor(0.76f, 0.78f, 0.81f), 0.68f, 0.72f);
            Material acVentWhiteMat = CreateOrGetColorMat($"{MatDir}/CH_AcVentWhite.mat", new UColor(0.92f, 0.92f, 0.90f), 0.32f, 0.0f);
            Material mirrorMat = LoadOrColor($"{MatDir}/CH_BarMirror.mat", new UColor(0.22f, 0.26f, 0.34f), 0.88f, 0.75f);
            Material whiteCanopyMat = CreateOrGetColorMat($"{MatDir}/CH_WhiteCanopy.mat", new UColor(0.93f, 0.91f, 0.86f), 0.20f, 0.0f);
            Material exteriorStuccoMat = CreateOrGetColorMat($"{MatDir}/CH_ExteriorStucco.mat", new UColor(0.86f, 0.83f, 0.77f), 0.10f, 0.0f);
            Material clearGlassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/West_StorefrontClearGlass.mat")
                ?? CreateOrGetTransparentMat($"{MatDir}/CH_ClearGlass.mat", new UColor(0.32f, 0.44f, 0.48f, 0.24f), 0.92f);

            Material barEndLogoCutoutMat = CreateOrGetAlphaClipMat($"{MatDir}/CH_BarEndLogoCutout.mat", CutoutTexPath, 0.45f, 0.34f);
            Material barEndLogoHaloMat = CreateOrGetAdditiveGlowMat($"{MatDir}/CH_BarEndLogoHalo.mat", HaloTexPath, new UColor(1.00f, 0.80f, 0.24f), 1.55f);
            Material westRestoCutoutMat = CreateOrGetAlphaClipMat($"{MatDir}/CH_WestRestoBarCutout.mat", WestRestoCutoutTexPath, 0.45f, 0.34f);
            Material westRestoHaloMat = CreateOrGetAdditiveGlowMat($"{MatDir}/CH_WestRestoBarHalo.mat", WestRestoHaloTexPath, new UColor(1.00f, 0.80f, 0.24f), 1.55f);
            Material exit413SignMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_Exit413Sign.mat", Exit413SignTexPath, new UColor(0.32f, 1.00f, 0.48f) * 1.45f);
            Material extintorPlaqueMat = CreateOrGetTexMat($"{MatDir}/CH_ExtintorPlaque.mat", ExtintorPlaqueTexPath, 0.24f, Vector2.one, UColor.white);
            Material thermostatLcdMat = CreateOrGetEmissiveMat($"{MatDir}/CH_ThermostatLcd.mat", new UColor(0.28f, 0.72f, 1.00f), new UColor(0.25f, 0.68f, 1.00f) * 1.6f);
            Material galleryBw0Mat = CreateOrGetTexMat($"{MatDir}/CH_Gallery_Bw_0.mat", $"{TexDir}/T_CH_Gallery_Bw_0.png", 0.20f, Vector2.one, UColor.white);
            Material mexicoMapMat = CreateOrGetTexMat($"{MatDir}/CH_MexicoMapMural.mat", MexicoMapTexPath, 0.18f, Vector2.one, UColor.white);
            Material banosSignMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_BanosSign.mat", $"{TexDir}/T_CH_BanosSign.png", new UColor(1.00f, 0.86f, 0.35f) * 1.15f);
            Material nightCityMat = CreateOrGetTexMat($"{MatDir}/CH_NightCityMural.mat", $"{TexDir}/T_CH_NightCityMural.png", 0.22f, Vector2.one, UColor.white);
            Material laXGalleryMat = CreateOrGetTexMat($"{MatDir}/CH_Gallery_LaX_Night.mat", LaXNightTexPath, 0.20f, Vector2.one, UColor.white);
            Material juanGabrielMat = CreateOrGetTexMat($"{MatDir}/CH_Gallery_JuanGabriel.mat", JuanGabrielTexPath, 0.20f, Vector2.one, UColor.white);
            Material panchoVillaMat = CreateOrGetTexMat($"{MatDir}/CH_Gallery_PanchoVilla.mat", PanchoVillaTexPath, 0.20f, Vector2.one, UColor.white);
            Material[] juarezHeritageMats =
            {
                CreateOrGetTexMat($"{MatDir}/CH_Gallery_JuarezHeritage_0.mat", JuarezHeritage0TexPath, 0.20f, Vector2.one, UColor.white),
                CreateOrGetTexMat($"{MatDir}/CH_Gallery_JuarezHeritage_1.mat", JuarezHeritage1TexPath, 0.20f, Vector2.one, UColor.white),
                CreateOrGetTexMat($"{MatDir}/CH_Gallery_JuarezHeritage_2.mat", JuarezHeritage2TexPath, 0.20f, Vector2.one, UColor.white),
                CreateOrGetTexMat($"{MatDir}/CH_Gallery_JuarezHeritage_3.mat", JuarezHeritage3TexPath, 0.20f, Vector2.one, UColor.white),
                CreateOrGetTexMat($"{MatDir}/CH_Gallery_JuarezHeritage_4.mat", JuarezHeritage4TexPath, 0.20f, Vector2.one, UColor.white),
            };
            Material rutaEvacMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_RutaEvacuacion.mat", RutaEvacTexPath, new UColor(0.28f, 0.90f, 0.44f) * 0.65f);
            Material chihuahuaNeonMat = CreateOrGetAdditiveGlowMat($"{MatDir}/CH_ChihuahuaNeon.mat", ChihuahuaNeonTexPath, new UColor(0.18f, 0.68f, 1.00f), 1.65f);
            Material kitchenTileMat = CreateOrGetColorMat($"{MatDir}/CH_KitchenTile.mat", new UColor(0.88f, 0.89f, 0.86f), 0.46f, 0.0f);
            Material coolFluoMat = CreateOrGetEmissiveMat($"{MatDir}/CH_CoolKitchenFluo.mat", new UColor(0.92f, 0.98f, 1.00f), new UColor(0.80f, 0.94f, 1.00f) * 2.2f);
            Material fireRedMat = CreateOrGetColorMat($"{MatDir}/CH_FireExtRed.mat", new UColor(0.74f, 0.10f, 0.10f), 0.58f, 0.20f);
            Material vasCutoutMat = CreateOrGetAlphaClipMat($"{MatDir}/CH_VasOVienesCutout.mat", VasCutoutTexPath, 0.45f, 0.34f);
            Material vasHaloMat = CreateOrGetAdditiveGlowMat($"{MatDir}/CH_VasOVienesHalo.mat", VasHaloTexPath, new UColor(1.00f, 0.80f, 0.24f), 1.55f);
            Material tipoCambioMat = CreateOrGetTexMat($"{MatDir}/CH_TipoCambio_Clean.mat", TipoCambioTexPath, 0.24f, Vector2.one, UColor.white);
            Material noFumarMat = CreateOrGetTexMat($"{MatDir}/CH_NoFumar.mat", NoFumarTexPath, 0.24f, Vector2.one, UColor.white);
            Material talaveraMat = CreateOrGetTexMat($"{MatDir}/CH_TalaveraPlanter.mat", TalaveraTexPath, 0.52f, Vector2.one, UColor.white);
            Material cubeWoodLightMat = LoadOrColor($"{MatDir}/CH_CubeWoodLight.mat", new UColor(0.50f, 0.34f, 0.20f), 0.28f, 0.0f);
            Material cubeWoodMidMat = LoadOrColor($"{MatDir}/CH_CubeWoodMid.mat", new UColor(0.35f, 0.22f, 0.12f), 0.28f, 0.0f);
            Material cubeWoodDarkMat = LoadOrColor($"{MatDir}/CH_CubeWoodDark.mat", new UColor(0.21f, 0.13f, 0.07f), 0.28f, 0.0f);
            Material plantGreenMat = LoadOrColor($"{MatDir}/CH_PlantGreen.mat", new UColor(0.16f, 0.46f, 0.20f), 0.18f, 0.0f);
            Material posScreenMat = CreateOrGetEmissiveMat($"{MatDir}/CH_PosScreen.mat", new UColor(0.12f, 0.34f, 0.52f), new UColor(0.20f, 0.62f, 0.90f) * 1.15f);
            Material tuftedLeatherMat = CreateOrGetTexMat($"{MatDir}/CH_TuftedBlackLeather.mat", TuftedLeatherTexPath, 0.52f, new Vector2(2.4f, 1.0f), UColor.white);
            Material smoothBlackLeatherMat = CreateOrGetColorMat($"{MatDir}/CH_SmoothBlackLeather.mat", new UColor(0.08f, 0.08f, 0.09f), 0.48f, 0.04f);
            Material boothWoodMat = CreateOrGetTexMat($"{MatDir}/CH_DarkWalnutBoothWood.mat", BoothWoodTexPath, 0.68f, new Vector2(1.4f, 1.2f), UColor.white);
            Material menuGreenMat = CreateOrGetColorMat($"{MatDir}/CH_MenuGreen.mat", new UColor(0.11f, 0.24f, 0.14f), 0.35f, 0.05f);
            Material napkinWhiteMat = CreateOrGetColorMat($"{MatDir}/CH_NapkinWhite.mat", new UColor(0.95f, 0.94f, 0.91f), 0.12f, 0.0f);
            Material staffSignMat = CreateOrGetTexMat($"{MatDir}/CH_StaffOnlySign.mat", StaffSignTexPath, 0.28f, Vector2.one, UColor.white);
            Material lobbyHeroMat = CreateOrGetTexMat($"{MatDir}/CH_Gallery_LobbyHero.mat", LobbyHeroTexPath, 0.20f, Vector2.one, UColor.white);
            // Photorealistic vintage B&W Ciudad Juárez photo pool for Salón 2's East "LOBBY" gallery (replaces old vector placeholders!)
            Material[] eastGalleryBwMats =
            {
                juarezHeritageMats[0],
                juarezHeritageMats[1],
                juarezHeritageMats[2],
                juarezHeritageMats[3],
                juarezHeritageMats[4],
                panchoVillaMat,
                CreateOrGetTexMat($"{MatDir}/CH_S2_Gallery_Crop_0.mat", JuarezHeritage3TexPath, 0.20f, new Vector2(0.58f, 0.72f), UColor.white, new Vector2(0.32f, 0.16f)),
                CreateOrGetTexMat($"{MatDir}/CH_S2_Gallery_Crop_1.mat", JuarezHeritage4TexPath, 0.20f, new Vector2(0.60f, 0.68f), UColor.white, new Vector2(0.08f, 0.22f)),
                CreateOrGetTexMat($"{MatDir}/CH_S2_Gallery_Crop_2.mat", JuarezHeritage0TexPath, 0.20f, new Vector2(0.55f, 0.65f), UColor.white, new Vector2(0.05f, 0.22f)),
                CreateOrGetTexMat($"{MatDir}/CH_S2_Gallery_Crop_3.mat", JuarezHeritage1TexPath, 0.20f, new Vector2(0.56f, 0.64f), UColor.white, new Vector2(0.42f, 0.20f)),
                CreateOrGetTexMat($"{MatDir}/CH_S2_Gallery_Crop_4.mat", JuarezHeritage2TexPath, 0.20f, new Vector2(0.76f, 0.58f), UColor.white, new Vector2(0.12f, 0.30f)),
                CreateOrGetTexMat($"{MatDir}/CH_S2_Gallery_Crop_5.mat", JuarezHeritage3TexPath, 0.20f, new Vector2(0.54f, 0.62f), UColor.white, new Vector2(0.04f, 0.12f)),
            };

            Material exitSlitMat = CreateOrGetEmissiveMat($"{MatDir}/CH_ExitSlitMat.mat", new UColor(0.90f, 0.96f, 1.00f), new UColor(0.90f, 0.96f, 1.00f) * 0.85f);
            Material exitSignGreenMat = CreateOrGetEmissiveMat($"{MatDir}/CH_ExitSignGreen.mat", new UColor(0.12f, 0.72f, 0.28f), new UColor(0.12f, 0.85f, 0.32f) * 0.65f);
            Material azDoorMatteMat = CreateOrGetColorMat($"{MatDir}/CH_AzucenasDoorMatte.mat", new UColor(0.10f, 0.11f, 0.12f), 0.12f, 0.0f);
            Material magentaLedMat = LoadOrEmissive($"{MatDir}/CH_MagentaLed.mat", new UColor(0.92f, 0.22f, 0.98f), new UColor(0.88f, 0.14f, 0.98f) * 3.2f);
            Material barRiserGlowMat = LoadOrEmissive($"{MatDir}/CH_BarRiserGlow.mat", new UColor(0.96f, 0.86f, 1.00f), new UColor(0.86f, 0.42f, 0.98f) * 1.9f);
            Material warmBulbMat = LoadOrEmissive($"{MatDir}/CH_WarmBulb.mat", new UColor(1.00f, 0.94f, 0.76f), new UColor(1.00f, 0.82f, 0.46f) * 2.6f);
            Material tvSportsMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_TvSports_HD.mat", TvSportsHdTexPath, UColor.white * 0.72f);
            Material tvMusicMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_TvMusic_HD.mat", TvMusicHdTexPath, UColor.white * 0.78f);
            Material tvPromoMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_TvPromo_HD.mat", TvPromoHdTexPath, UColor.white * 0.74f);
            Material tableMenuMat = CreateOrGetTexMat($"{MatDir}/CH_TableMenu.mat", TableMenuTexPath, 0.24f, Vector2.one, UColor.white);
            Material chairFrameMat = CreateOrGetColorMat($"{MatDir}/CH_ChairMatteFrame.mat", new UColor(0.11f, 0.09f, 0.08f), 0.12f, 0.0f);
            Material bottleLabelMat = CreateOrGetColorMat($"{MatDir}/CH_Bottle_Label.mat", new UColor(0.92f, 0.88f, 0.78f), 0.22f, 0.0f);
            Material[] bottleMats =
            {
                LoadOrColor($"{MatDir}/CH_Bottle_Amber.mat", new UColor(0.76f, 0.40f, 0.08f), 0.82f, 0.10f),
                LoadOrColor($"{MatDir}/CH_Bottle_Green.mat", new UColor(0.14f, 0.56f, 0.24f), 0.82f, 0.10f),
                LoadOrColor($"{MatDir}/CH_Bottle_Clear.mat", new UColor(0.84f, 0.90f, 0.94f), 0.90f, 0.15f),
                LoadOrColor($"{MatDir}/CH_Bottle_Ruby.mat", new UColor(0.66f, 0.10f, 0.22f), 0.82f, 0.10f),
                LoadOrColor($"{MatDir}/CH_Bottle_Cobalt.mat", new UColor(0.12f, 0.28f, 0.72f), 0.84f, 0.10f),
                LoadOrColor($"{MatDir}/CH_Bottle_Gold.mat", new UColor(0.86f, 0.68f, 0.18f), 0.84f, 0.25f),
            };

            GameObject root = new GameObject(ShellRootName);
            root.transform.SetParent(bldgRoot, false);
            root.transform.localPosition = Vector3.zero;

            // Neighbor backing infills (MÉDICO South + restroom block North of entire straight BAÑOS + South chase + dead pocket behind S2 North wall)
            CreateBoxBounds("CH_Medico_SouthSolid", root.transform, SwEastBoundaryX, -26.00f, 0.00f, 3.84f, -28.35f, -22.84f, exteriorStuccoMat, keepCollider: true);
            CreateBoxBounds("CH_Banos_RestroomBlockNorth", root.transform, -43.44f, -35.04f, 0.00f, 3.84f, -20.73f, -18.88f, exteriorStuccoMat, keepCollider: true);
            CreateBoxBounds("CH_Banos_SouthChase_Back", root.transform, SwEastBoundaryX, -35.04f, 0.00f, 3.84f, -22.84f, -22.26f, exteriorStuccoMat, keepCollider: true);
            CreateBoxBounds("CH_S2_NorthWall_SolidChase", root.transform, -51.60f, -43.44f, 0.00f, 4.55f, -21.95f, -18.88f, exteriorStuccoMat, keepCollider: true);

            // =====================================================================
            // 1. OPEN INTERIOR SHELL — REAL-WORLD LAYOUT (West -> East = 40.00 m)
            //   Salón 2 (SW Corner):       X = -51.60 .. -41.60, Z = -28.80 .. -22.05 (6.75m N-S!)
            //   BAÑOS Connecting Corridor: X = -43.40 .. -35.00, Z = -22.05 .. -20.77 (100% STRAIGHT, Y = 0.20 .. 2.60)
            //   Salón 1 (Main Hall):       X = -35.00 .. -18.15, Z = -22.80 .. -15.46 (Y = 0.20 .. 4.51)
            //   Inner Entry Alcove:        X = -18.15 .. -15.45, Z = -18.55 .. -15.46 (Y = 0.20 .. 3.10) — 1.54m L-booth pocket!
            //   Av. Juárez Entry Pasillo:  X = -15.45 .. -12.00, Z = -18.55 .. -16.90 (Y = 0.20 .. 2.95)
            //   Open Kitchen (Protruding): X = -37.50 .. -30.40, Z = -18.15 .. -13.45 (+ West wing Z=-18.88..-18.15)
            // ZERO tables, chairs, booths, barstools, waiting benches, or trash cans!
            // =====================================================================
            Transform hall = CreateGroup("OpenMainHall", root.transform);

            // Continuous non-overlapping wood-plank floors (exact Y = 0.20, split cleanly around protruding kitchen!)
            CreateBoxBounds("CH_Hall_Floor_SW", hall, -51.60f, -41.52f, 0.00f, 0.20f, SwSouthWallZ, SwNorthWallZ, woodFloorMat, keepCollider: true);
            CreateBoxBounds("CH_BanosCorridor_Floor", hall, -43.40f, -35.00f, 0.00f, 0.20f, BanosCorrMinZ, BanosCorrMaxZ, woodFloorMat, keepCollider: true);
            CreateBoxBounds("CH_Hall_Floor_Salon1_South", hall, -35.00f, -18.15f, 0.00f, 0.20f, -22.80f, -18.15f, woodFloorMat, keepCollider: true);
            CreateBoxBounds("CH_Hall_Floor_Salon1_North", hall, -30.40f, -18.15f, 0.00f, 0.20f, -18.15f, -15.46f, woodFloorMat, keepCollider: true);
            CreateBoxBounds("CH_EntryAlcove_Floor", hall, -18.15f, -15.45f, 0.00f, 0.20f, -18.55f, -15.46f, woodFloorMat, keepCollider: true);
            CreateBoxBounds("CH_EntryPasillo_Floor", hall, -15.45f, -12.00f, 0.00f, 0.20f, -18.55f, -16.90f, woodFloorMat, keepCollider: true);
            CreateBoxBounds("CH_Entry_ThresholdPlate", hall, -12.04f, -11.95f, 0.202f, 0.206f, -18.45f, -16.95f, aluminumMat, keepCollider: false);

            // Clean flat ceilings directly under WestManzana roof slabs (ZERO coplanar overlap!)
            CreateBoxBounds("CH_Hall_Ceiling_SW", hall, -51.60f, -41.52f, 4.51f, 4.55f, SwSouthWallZ, SwNorthWallZ, creamPlasterMat, keepCollider: true);
            CreateBoxBounds("CH_BanosCorridor_Ceiling", hall, -43.40f, -35.00f, 2.60f, 2.68f, -22.09f, -20.73f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_Hall_Ceiling_Salon1", hall, -35.00f, -18.15f, 4.51f, 4.55f, -22.80f, -15.46f, creamPlasterMat, keepCollider: true);
            CreateBoxBounds("CH_EntryAlcove_Ceiling", hall, -18.15f, -15.45f, 3.10f, 3.18f, -18.55f, -15.46f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_EntryPasillo_Ceiling", hall, -15.45f, -12.00f, 2.95f, 3.04f, -18.55f, -16.90f, creamPlasterMat, keepCollider: true);

            // --- SOUTH PERIMETER WALL (175 Azucenas, Z = -28.80, X = -51.60 .. -41.60 = 10.00m!) ---
            // A) Warm cream-yellow bar-end plaster wall (X = -51.60 .. -49.30, aligned 1:1 with Barra 1)
            CreateBoxBounds("CH_SouthWall_BarEndYellow_Lower", hall, -51.60f, -49.30f, FloorTopY, 1.28f, -28.80f, -28.72f, yellowLowerMat, keepCollider: true);
            CreateBoxBounds("CH_SouthWall_BarEndYellow_Upper", hall, -51.60f, -49.30f, 1.28f, 4.55f, -28.80f, -28.72f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_SouthWall_BarEndYellow_Seam", hall, -51.60f, -49.30f, 1.27f, 1.295f, -28.72f, -28.710f, yellowSeamMat, keepCollider: false);
            // Dark espresso vertical structural mullion separating yellow wall from slate-blue+brick wall
            CreateBoxBounds("CH_SouthWall_BarEndMullion", hall, -49.30f, -49.10f, FloorTopY, 4.55f, -28.80f, -28.58f, darkWoodMatteMat, keepCollider: true);

            // Raised backlit cutout "LA ESQUINA DE CHIHUAS" sign (NO picture-frame border!)
            Transform logoGrp = CreateGroup("CH_BarEndLogo_Group", hall);
            CreateQuad("CH_BarEndLogo_Halo", logoGrp, new Vector3(-50.33f, 2.52f, -28.708f), Quaternion.Euler(0f, 180f, 0f), new Vector2(1.78f, 0.90f), barEndLogoHaloMat);
            CreateQuad("CH_BarEndLogo_Cutout", logoGrp, new Vector3(-50.33f, 2.52f, -28.672f), Quaternion.Euler(0f, 180f, 0f), new Vector2(1.58f, 0.78f), barEndLogoCutoutMat);

            // B) Slate-blue wall + 175 Azucenas emergency door + SE cream corner pillar (X = -49.10 .. -41.60)
            CreateBoxBounds("CH_SouthWall_West", hall, -49.10f, AzucenasDoorMinX, FloorTopY, 4.55f, -28.80f, -28.72f, darkNavyMat, keepCollider: true);
            CreateBoxBounds("CH_SouthWall_East", hall, AzucenasDoorMaxX, SwInteriorEastX, FloorTopY, 4.55f, -28.80f, -28.72f, darkNavyMat, keepCollider: true);
            CreateBoxBounds("CH_SouthWall_DoorHeader", hall, AzucenasDoorMinX, AzucenasDoorMaxX, 2.32f, 4.55f, -28.80f, -28.72f, darkNavyMat, keepCollider: true);

            // Aligned 175 Azucenas functional outward-swinging emergency exit door (X = -43.20..-42.30, opens from inside ONLY!)
            Transform oldExtDoorBack = bldgRoot.Find("WestManzana_Buildings/Zone2_SWCorner_ChihuasBlue/WM_Azucenas_ServiceDoor_Back");
            if (oldExtDoorBack != null) UnityEngine.Object.DestroyImmediate(oldExtDoorBack.gameObject);
            GameObject strayBack = GameObject.Find("WM_Azucenas_ServiceDoor_Back");
            if (strayBack != null) UnityEngine.Object.DestroyImmediate(strayBack);

            float doorCenterX = 0.5f * (AzucenasDoorMinX + AzucenasDoorMaxX);
            var azDoorPivot = new GameObject("CH_Azucenas_EmergencyDoor_Pivot");
            azDoorPivot.transform.SetParent(hall, false);
            // Aligned precisely inside WM_Azucenas_ServiceDoor_RevealL/R/Top (X=-43.15..-42.35, Y=0.20..2.26!)
            azDoorPivot.transform.localPosition = new Vector3(-43.15f, FloorTopY, -28.90f);
            azDoorPivot.transform.localRotation = Quaternion.identity;

            // Matte non-metallic door leaf & trim (eliminates white dashed grazing specular lines!)
            var azDoorLeaf = CreateBox("CH_Azucenas_EmergencyExitDoor", azDoorPivot.transform,
                new Vector3(0.40f, 1.0275f, 0f), new Vector3(0.80f, 2.055f, 0.07f), azDoorMatteMat, keepCollider: true);
            Material panicBarMatteMat = CreateOrGetColorMat($"{MatDir}/CH_PanicBarMatte.mat", new UColor(0.68f, 0.70f, 0.73f), 0.22f, 0.0f);
            CreateBox("CH_Azucenas_EmergencyPanicBar", azDoorPivot.transform,
                new Vector3(0.40f, 0.84f, 0.06f), new Vector3(0.64f, 0.055f, 0.035f), panicBarMatteMat, keepCollider: false);

            // Crisp dark-framed illuminated "EXIT" placard (replaces blank green cube!)
            CreateBox("CH_Azucenas_EmergencyPlacard", azDoorPivot.transform,
                new Vector3(0.40f, 1.76f, 0.044f), new Vector3(0.34f, 0.155f, 0.018f), azDoorMatteMat, keepCollider: false);
            CreateQuad("CH_Azucenas_EmergencyExitFace", azDoorPivot.transform,
                new Vector3(0.40f, 1.76f, 0.055f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.31f, 0.132f), exit413SignMat);

            var azDoorCtrl = azDoorPivot.AddComponent<ChihuasEmergencyExitDoorController>();
            azDoorCtrl.doorLeafCollider = azDoorLeaf.GetComponent<Collider>();
            azDoorCtrl.closedLocalYaw = 0f;
            azDoorCtrl.openLocalYaw = 88f;
            azDoorCtrl.doorCenterWorld = new Vector3(doorCenterX, 1.20f, -28.85f);
            azDoorCtrl.thresholdBoxCenter = new Vector3(doorCenterX, 1.20f, -28.85f);
            azDoorCtrl.SetOpenImmediateForVerification(false);

            // Interior matte frame aligned cleanly with exterior reveal (top Y=2.26..2.32, zero overhang!)
            CreateBoxBounds("CH_Azucenas_DoorFrameW", hall, -43.20f, -43.14f, FloorTopY, 2.32f, -28.74f, -28.70f, azDoorMatteMat, keepCollider: false);
            CreateBoxBounds("CH_Azucenas_DoorFrameE", hall, -42.36f, -42.30f, FloorTopY, 2.32f, -28.74f, -28.70f, azDoorMatteMat, keepCollider: false);
            CreateBoxBounds("CH_Azucenas_DoorFrameTop", hall, -43.20f, -42.30f, 2.26f, 2.32f, -28.74f, -28.70f, azDoorMatteMat, keepCollider: false);

            // Warm yellow-cream SE corner pillar with vertical air-vent grille (matches Sep 2023 & Mar 2022!)
            CreateBoxBounds("CH_SouthWall_SECornerPillar", hall, -42.18f, SwInteriorEastX, FloorTopY, 4.55f, -28.72f, -28.54f, yellowUpperMat, keepCollider: true);
            CreateBox("CH_SouthWall_SEVentFrame", hall, new Vector3(-41.90f, 1.78f, -28.536f), new Vector3(0.24f, 0.56f, 0.015f), aluminumMat, keepCollider: false);
            for (int v = 0; v < 5; v++)
            {
                float vx = Mathf.Lerp(-41.98f, -41.82f, v / 4f);
                CreateBox($"CH_SouthWall_SEVentSlit_{v}", hall, new Vector3(vx, 1.78f, -28.528f), new Vector3(0.016f, 0.48f, 0.010f), darkBulkheadMat, keepCollider: false);
            }

            // World-space-UV procedural stepped brick cladding on South wall (ZERO brick behind Barra 1!)
            Mesh brickMesh = BuildSouthSteppedBrickMesh();
            SaveOrReplaceMeshAsset(brickMesh, SteppedBrickMeshAssetPath);
            var brickGo = new GameObject("CH_SouthWall_SteppedBrick");
            brickGo.transform.SetParent(hall, false);
            brickGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(SteppedBrickMeshAssetPath);
            brickGo.AddComponent<MeshRenderer>().sharedMaterial = steppedBrickMat;

            // --- WEST PERIMETER WALL OF SALÓN 2 (Blind Mariscal section backing Barra 1, Z = -28.80..-22.05) ---
            CreateBoxBounds("CH_WestWall_Bar1Back", hall, -51.60f, -51.52f, FloorTopY, 4.55f, SwSouthWallZ, SwNorthWallZ, darkNavyMat, keepCollider: true);

            // --- SALÓN 2 EAST WALL (X = -41.60, 100% SOLID UNBROKEN Sep 2023 "LOBBY" WALL — ZERO CORRIDOR OPENING!) ---
            CreateBoxBounds("CH_EastWall_MedicoBack_Solid", hall, SwInteriorEastX, -41.56f, FloorTopY, 4.55f, SwSouthWallZ, -22.09f, darkNavyMat, keepCollider: true);

            // Decorated Salón 2 East Wall (100% continuous Sep 2023 "LOBBY" gallery + single center cream pillar!)
            BuildEastGalleryWall(hall, stackedStoneWorldMat, yellowUpperMat, darkWoodMatteMat, blackMetalMat,
                aluminumMat, acVentWhiteMat, warmBulbMat, staffSignMat, lobbyHeroMat, eastGalleryBwMats);

            // Enclosed North Vestibule + Zona 1 mural antecámara + glass door portal + compact Zona 2 BAÑOS corridor
            BuildBanosConnectingCorridor(hall, yellowUpperMat, stackedStoneWorldMat, darkWoodMatteMat, darkWoodGlossMat,
                darkBulkheadMat, blackMetalMat, aluminumMat, acVentWhiteMat, clearGlassMat, warmBulbMat, fireRedMat,
                banosSignMat, nightCityMat);

            // Decorated Salón 2 North Partition Wall (Z=-19.00) — East segment CLOSED solidly!
            BuildNorthVasOVienesWall(hall, creamPlasterMat, darkNavyMat, darkBulkheadMat, stackedStoneWorldMat, yellowUpperMat,
                darkWoodMatteMat, darkWoodGlossMat, blackMetalMat, aluminumMat, acVentWhiteMat, warmBulbMat,
                vasCutoutMat, vasHaloMat, tipoCambioMat, noFumarMat, talaveraMat,
                new[] { cubeWoodLightMat, cubeWoodMidMat, cubeWoodDarkMat }, plantGreenMat, posScreenMat);

            // Av. Benito Juárez Main Entrance Alcove (X=-15.20..-12.00) + Giant East yellow RESTO-BAR Logo Wall (X=-15.20)
            BuildEastEntryAlcoveAndLogoWall(hall, creamPlasterMat, darkNavyMat, stackedStoneWorldMat, steppedBrickMat,
                yellowUpperMat, yellowLowerMat, yellowSeamMat, darkWoodMatteMat, darkWoodGlossMat, darkBulkheadMat,
                blackMetalMat, aluminumMat, acVentWhiteMat, warmBulbMat, magentaLedMat, tvPromoMat,
                exit413SignMat, extintorPlaqueMat, thermostatLcdMat, juarezHeritageMats[1], fireRedMat,
                westRestoCutoutMat, westRestoHaloMat,
                tuftedLeatherMat, smoothBlackLeatherMat, boothWoodMat, menuGreenMat, tableMenuMat, napkinWhiteMat, plantGreenMat, talaveraMat, chairFrameMat);

            // Complete Base Architecture of Salón 1 (X=-35.00..-15.20, Z=-22.80..-16.25, open center floor!)
            BuildSalon1BaseArchitecture(hall, woodFloorMat, darkNavyMat, royalBlueMat, darkBulkheadMat, darkCeilingLobeMat,
                stackedStoneWorldMat, steppedBrickMat, yellowUpperMat, darkWoodMatteMat, darkWoodGlossMat, blackMetalMat,
                aluminumMat, acVentWhiteMat, clearGlassMat, mirrorMat, whiteCanopyMat, kitchenTileMat,
                coolFluoMat, warmBulbMat, magentaLedMat, barRiserGlowMat, tvMusicMat, tvSportsMat, tvPromoMat,
                bottleMats, bottleLabelMat, mexicoMapMat, banosSignMat, laXGalleryMat, juanGabrielMat, panchoVillaMat, juarezHeritageMats,
                talaveraMat, new[] { cubeWoodLightMat, cubeWoodMidMat, cubeWoodDarkMat }, plantGreenMat, exitSlitMat,
                rutaEvacMat, tuftedLeatherMat, smoothBlackLeatherMat, boothWoodMat, menuGreenMat, tableMenuMat, napkinWhiteMat, posScreenMat, chairFrameMat);

            // Sculpted dark concrete ceiling lobes over SW open hall (framing a recessed warm-cream center channel!)
            Mesh lobesMesh = BuildSwHallCeilingLobesMesh();
            SaveOrReplaceMeshAsset(lobesMesh, LobesMeshAssetPath);
            var lobesGo = new GameObject("CH_Hall_CeilingLobes");
            lobesGo.transform.SetParent(hall, false);
            lobesGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(LobesMeshAssetPath);
            lobesGo.AddComponent<MeshRenderer>().sharedMaterial = darkCeilingLobeMat;

            // =====================================================================
            // 3. ONLY BARRA 1 — ANCHORED FLUSH AGAINST WEST MARISCAL WALL!
            // Smooth procedural S-curved white canopy + upper dark AC-vent bulkhead + hidden cove LED!
            // Bartender entry cleanly open on the far-right / North end (Z = -19.80 .. -19.00)!
            // NO stools, NO tables, NO chairs, NO booths!
            // =====================================================================
            Transform bar = CreateGroup("Barra1_WestMariscal", root.transform);

            // Solid glossy mirror backing framed by 4 dark-wood pilaster columns extending cleanly to canopy soffit (Y=3.25)
            float[] pilasterZs = { -28.58f, -26.80f, -25.02f, -23.24f };
            for (int i = 0; i < pilasterZs.Length; i++)
                CreateBox($"CH_Bar1_Pilaster_{i}", bar, new Vector3(-51.45f, 1.725f, pilasterZs[i]), new Vector3(0.18f, 3.05f, 0.20f), darkWoodMatteMat, keepCollider: true);
            for (int m = 0; m < 3; m++)
            {
                float zMid = 0.5f * (pilasterZs[m] + pilasterZs[m + 1]);
                float zLen = Mathf.Abs(pilasterZs[m + 1] - pilasterZs[m]) - 0.18f;
                CreateBox($"CH_Bar1_Mirror_{m}", bar, new Vector3(-51.49f, 2.12f, zMid), new Vector3(0.03f, 1.72f, zLen), mirrorMat, keepCollider: false);
            }

            // 3 Suspended flat-screen TVs centered in the 3 mirror bays (facing East +X)
            float[] tvZs = { -27.69f, -25.91f, -24.13f };
            Material[] bar1TvMats = { tvMusicMat, tvSportsMat, tvPromoMat };
            for (int i = 0; i < tvZs.Length; i++)
            {
                BuildWallTv(bar, $"CH_Bar1_TV_{i}", new Vector3(-51.14f, 2.26f, tvZs[i]),
                    Quaternion.Euler(8f, -90f, 0f), new Vector2(1.26f, 0.70f), blackMetalMat,
                    bar1TvMats[i % bar1TvMats.Length]);
            }

            // Back-Bar cabinet + 3-tier glowing liquor bottle risers + 45 multi-part bottles
            CreateBoxBounds("CH_Bar1_BackCab", bar, -51.52f, -51.05f, FloorTopY, 1.15f, -28.46f, -23.30f, darkWoodMatteMat, keepCollider: true);
            for (int tier = 0; tier < 3; tier++)
            {
                float ty = 1.18f + tier * 0.10f;
                float tx = -51.42f + tier * 0.12f;
                CreateBoxBounds($"CH_Bar1_Riser_{tier}", bar, tx - 0.06f, tx + 0.06f, 1.15f, ty, -28.40f, -23.36f, barRiserGlowMat, keepCollider: false);
                for (int bi = 0; bi < 15; bi++)
                {
                    float bz = Mathf.Lerp(-28.22f, -23.48f, bi / 14f);
                    float bh = 0.22f + ((tier * 5 + bi * 3) % 4) * 0.036f;
                    BuildLiquorBottle(bar, $"CH_Bar1_Bottle_{tier}_{bi}", new Vector3(tx, ty, bz), bh,
                        bottleMats[(tier * 2 + bi) % bottleMats.Length], bottleLabelMat, aluminumMat);
                }
            }

            // Smooth procedural S-curved white suspended ceiling canopy (Y = 3.10 .. 3.25m, Z = -28.72 .. -23.30)
            Mesh canopyMesh = BuildBar1CurvedCanopyMesh();
            SaveOrReplaceMeshAsset(canopyMesh, CanopyMeshAssetPath);
            var canopyGo = new GameObject("CH_Bar1_CurvedCanopy");
            canopyGo.transform.SetParent(bar, false);
            canopyGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(CanopyMeshAssetPath);
            canopyGo.AddComponent<MeshRenderer>().sharedMaterial = whiteCanopyMat;

            // 14 small flush warm recessed downlight discs in 2 neat rows tracking the canopy curve
            for (int i = 0; i < 7; i++)
            {
                float t = Mathf.Lerp(0.08f, 0.92f, i / 6f);
                float lz = Mathf.Lerp(-28.72f, -23.30f, t);
                float xF = CanopyFrontX(t);
                float xB = CanopyBackX(t);
                CreateCeilingDisc(bar, $"CH_Bar1_SpotFront_{i}", new Vector3(Mathf.Lerp(xB, xF, 0.72f), 3.095f, lz), 0.042f, warmBulbMat);
                CreateCeilingDisc(bar, $"CH_Bar1_SpotBack_{i}", new Vector3(Mathf.Lerp(xB, xF, 0.28f), 3.095f, lz), 0.042f, warmBulbMat);
            }

            // Dark dropped upper bulkhead fascia (Y = 3.44 .. 4.55, stops cleanly at Z=-23.30 leaving 1.25m open before VAS ó VIENES!)
            CreateBoxBounds("CH_Bar1_UpperBulkhead", bar, -49.42f, -49.18f, 3.44f, 4.55f, -28.72f, -23.30f, darkBulkheadMat, keepCollider: false);
            CreateBoxBounds("CH_Bar1_CoveUpperCeiling", bar, -51.60f, -49.42f, 4.46f, 4.51f, -28.72f, -23.30f, darkBulkheadMat, keepCollider: false);

            float[] acVentZs = { -27.65f, -25.95f, -24.25f };
            for (int i = 0; i < acVentZs.Length; i++)
            {
                float vz = acVentZs[i];
                CreateBox($"CH_Bar1_AcVentFrame_{i}", bar, new Vector3(-49.175f, 3.84f, vz), new Vector3(0.02f, 0.15f, 0.96f), acVentWhiteMat, keepCollider: false);
                for (int sl = 0; sl < 3; sl++)
                {
                    float sy = Mathf.Lerp(3.795f, 3.885f, sl / 2f);
                    CreateBox($"CH_Bar1_AcVentSlot_{i}_{sl}", bar, new Vector3(-49.163f, sy, vz), new Vector3(0.012f, 0.016f, 0.88f), darkBulkheadMat, keepCollider: false);
                }
            }

            float[] accentCanZs = { -28.10f, -27.02f, -25.95f, -24.88f, -23.80f };
            for (int i = 0; i < accentCanZs.Length; i++)
            {
                var can = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                can.name = $"CH_Bar1_AccentCan_{i}";
                can.transform.SetParent(bar, false);
                can.transform.localPosition = new Vector3(-49.09f, 4.30f, accentCanZs[i]);
                can.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
                can.transform.localScale = new Vector3(0.085f, 0.09f, 0.085f);
                can.GetComponent<Renderer>().sharedMaterial = blackMetalMat;
                UnityEngine.Object.DestroyImmediate(can.GetComponent<Collider>());
            }

            // Hidden indirect magenta/purple LED cove strips tucked deeper INSIDE the cove above the white curved canopy
            CreateBoxBounds("CH_Bar1_CoveHiddenLed_Front", bar, -49.68f, -49.58f, 3.27f, 3.31f, -28.60f, -23.38f, magentaLedMat, keepCollider: false);
            CreateBoxBounds("CH_Bar1_CoveHiddenLed_Back", bar, -51.14f, -51.04f, 3.27f, 3.31f, -28.60f, -23.38f, magentaLedMat, keepCollider: false);

            // Main dark-wood bar counter (Z = -28.20..-23.00 -> leaves 0.95m open bartender entrance on far right/North!)
            CreateBoxBounds("CH_Bar1_CounterBody", bar, -50.15f, -49.60f, FloorTopY, 1.24f, -28.20f, -23.00f, darkWoodMatteMat, keepCollider: true);
            for (int p = 0; p < 4; p++)
            {
                float pz = Mathf.Lerp(-27.65f, -23.55f, p / 3f);
                CreateBox($"CH_Bar1_FrontPanel_{p}", bar, new Vector3(-49.585f, 0.70f, pz), new Vector3(0.025f, 0.74f, 0.86f), darkWoodGlossMat, keepCollider: false);
            }
            CreateBoxBounds("CH_Bar1_TopSlab", bar, -50.18f, -49.48f, 1.24f, 1.32f, -28.22f, -22.98f, darkWoodGlossMat, keepCollider: true);
            CreateBoxBounds("CH_Bar1_MagentaUnderLed", bar, -49.58f, -49.52f, 1.20f, 1.24f, -28.20f, -23.00f, magentaLedMat, keepCollider: false);

            // Unobstructed AI NPC bartender station inside the 0.90m service aisle
            var btAnchor = new GameObject("Chihuas_Bar1_BartenderStation");
            btAnchor.transform.SetParent(bar, false);
            btAnchor.transform.localPosition = new Vector3(-50.60f, FloorTopY, -25.60f);
            btAnchor.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // Faces East +X

            // Complete Salón 2 ceiling decoration, projector (NO South screen!), barstools, booths, tables & X-back chairs
            BuildSalon2CeilingAndFurniture(hall, tuftedLeatherMat, smoothBlackLeatherMat, boothWoodMat,
                darkWoodMatteMat, darkWoodGlossMat, blackMetalMat, aluminumMat, acVentWhiteMat,
                warmBulbMat, menuGreenMat, tableMenuMat, napkinWhiteMat, darkBulkheadMat);

            // =====================================================================
            // 4. EVEN NEUTRAL + COVE + LOGO LIGHTING (all shadows = None)
            // =====================================================================
            Transform lRoot = CreateGroup("TempLighting", root.transform);
            (string name, float x, float y, float z, UColor col, float intensity, float range)[] lights =
            {
                // Av. Juárez entry pasillo & inner L-booth alcove
                ("CH_Shell_TempLight_EntryPasilloE", -12.85f, 2.65f, -17.725f, new UColor(1.00f, 0.90f, 0.72f), 1.15f, 5.5f),
                ("CH_Shell_TempLight_EntryPasilloW", -14.55f, 2.65f, -17.725f, new UColor(1.00f, 0.90f, 0.72f), 1.15f, 5.5f),
                ("CH_Shell_TempLight_EntryAlcove", -16.65f, 2.75f, -16.95f, new UColor(1.00f, 0.88f, 0.67f), 1.45f, 7.8f),
                // Salón 1 main lighting (East -> West)
                ("CH_EastRestoBar_GlowLight", -18.90f, 3.30f, -20.675f, new UColor(1.00f, 0.75f, 0.23f), 0.90f, 4.8f),
                ("CH_Shell_TempLight_S1East", -21.00f, 3.85f, -20.48f, new UColor(1.00f, 0.92f, 0.78f), 1.65f, 13.5f),
                ("CH_Shell_TempLight_S1Mid", -26.60f, 3.85f, -20.48f, new UColor(1.00f, 0.93f, 0.80f), 1.75f, 14.0f),
                ("CH_Shell_TempLight_S1West", -32.20f, 3.85f, -20.48f, new UColor(1.00f, 0.93f, 0.80f), 1.65f, 13.0f),
                ("CH_Bar2_MagentaWash", -24.50f, 2.75f, -16.60f, new UColor(0.90f, 0.22f, 0.98f), 1.35f, 8.2f),
                ("CH_Kitchen_CoolLight_Main", -32.70f, 2.65f, -15.80f, new UColor(0.88f, 0.96f, 1.00f), 1.35f, 9.2f),
                ("CH_Kitchen_CoolLight_West", -36.20f, 2.65f, -16.00f, new UColor(0.86f, 0.95f, 1.00f), 1.15f, 8.0f),
                ("CH_Kitchen_HeatLampWarm", -32.15f, 1.56f, -17.68f, new UColor(1.00f, 0.76f, 0.42f), 0.85f, 3.6f),
                ("CH_MapCubes_WarmLight", -33.20f, 3.10f, -20.20f, new UColor(1.00f, 0.89f, 0.69f), 1.00f, 7.0f),
                ("CH_Salon1_SouthGalleryLight_W", -30.00f, 3.40f, -21.40f, new UColor(1.00f, 0.90f, 0.72f), 1.05f, 9.0f),
                ("CH_Salon1_SouthGalleryLight_E", -22.20f, 3.40f, -21.40f, new UColor(1.00f, 0.90f, 0.72f), 1.05f, 9.0f),
                // Straight connecting BAÑOS corridor + entry mouth (warm yellow hallway wash)
                ("CH_BanosCorr_Light_W", -40.10f, 2.38f, BanosCorrMidZ, new UColor(1.00f, 0.89f, 0.68f), 1.20f, 5.5f),
                ("CH_BanosCorr_Light_E", -36.40f, 2.38f, BanosCorrMidZ, new UColor(1.00f, 0.89f, 0.68f), 1.20f, 5.5f),
                ("CH_BanosEntry_Light", -42.45f, 2.38f, BanosCorrMidZ, new UColor(1.00f, 0.89f, 0.68f), 1.20f, 5.5f),
                // Salón 2 SW Corner (-28.80 .. -22.05)
                ("CH_Shell_TempLight_SWCenter", -45.20f, 3.85f, -25.40f, new UColor(1.00f, 0.92f, 0.78f), 1.65f, 12.5f),
                ("CH_Shell_CoveWash_S", -49.75f, 3.40f, -27.45f, new UColor(0.90f, 0.22f, 0.98f), 1.25f, 6.2f),
                ("CH_Shell_CoveWash_Mid", -49.75f, 3.40f, -25.80f, new UColor(0.90f, 0.22f, 0.98f), 1.25f, 6.2f),
                ("CH_Shell_CoveWash_N", -49.75f, 3.40f, -24.10f, new UColor(0.90f, 0.22f, 0.98f), 1.25f, 6.2f),
                ("CH_Shell_CoveWash_Back", -51.15f, 3.36f, -25.80f, new UColor(0.90f, 0.22f, 0.98f), 0.75f, 5.5f),
                ("CH_BarEndLogo_GlowLight", -50.33f, 2.52f, -28.32f, new UColor(1.00f, 0.76f, 0.24f), 0.55f, 2.6f),
                ("CH_EastGallery_WarmLight_N", -42.55f, 3.20f, -23.60f, new UColor(1.00f, 0.89f, 0.69f), 0.95f, 6.5f),
                ("CH_EastGallery_WarmLight_S", -42.55f, 3.20f, -27.00f, new UColor(1.00f, 0.89f, 0.69f), 0.95f, 6.5f),
                ("CH_VasOVienes_GlowLight", -49.78f, 3.38f, -22.73f, new UColor(1.00f, 0.75f, 0.23f), 0.62f, 3.2f),
                ("CH_NorthCubes_WarmLight", -46.10f, 3.15f, -23.35f, new UColor(1.00f, 0.89f, 0.69f), 0.85f, 6.5f),
            };
            for (int i = 0; i < lights.Length; i++)
            {
                var lGo = new GameObject(lights[i].name);
                lGo.transform.SetParent(lRoot, false);
                lGo.transform.localPosition = new Vector3(lights[i].x, lights[i].y, lights[i].z);
                var pt = lGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = lights[i].col;
                pt.intensity = lights[i].intensity;
                pt.range = lights[i].range;
                pt.shadows = LightShadows.None;
                pt.renderMode = LightRenderMode.Auto;
            }

            // Fase 3: Upgrade exterior glass doors (S closed, N scheduled 1PM-2AM), gold door logo, backlit cutout sign, QR plaque & dimming
            UpgradeChihuasStorefrontEntrance(bldgRoot, root.transform, clearGlassMat, aluminumMat, darkWoodMatteMat);

            // Esteban Hernández (Doorman NPC seated on chrome backless barstool in front of closed South door)
            BuildEstebanDoormanNpc(bldgRoot, aluminumMat, smoothBlackLeatherMat);

            // Spatialized Ambient Rock Latino Audio + Room Tone (fades automatically with schedule!)
            BuildChihuasAmbientAudio(bldgRoot, root.transform);

            Debug.Log("[ChihuasShellBuilder] Built 10.10m real-scale SW shell + yellow bar-end logo + smooth curved canopy, AC bulkhead, hidden cove & ceiling lobes + Fase 3 entrance.");
        }

        // =========================================================================
        // PROCEDURAL MESHES (SAVED AS PERSISTENT .asset FILES!)
        // =========================================================================
        private static float CanopyFrontX(float t) => -49.24f + 0.20f * Mathf.Sin(t * Mathf.PI * 2.0f - 0.35f) - 0.14f * Mathf.Pow(t, 3f);
        private static float CanopyBackX(float t) => -50.90f + 0.12f * Mathf.Sin(t * Mathf.PI * 2.0f - 0.35f);

        private static Mesh BuildBar1CurvedCanopyMesh()
        {
            const int segs = 48;
            const float zMin = -28.72f;
            const float zMax = -23.30f;
            const float yBot = 3.10f;
            const float yTop = 3.25f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            for (int s = 0; s < segs; s++)
            {
                float t0 = s / (float)segs;
                float t1 = (s + 1) / (float)segs;
                float z0 = Mathf.Lerp(zMin, zMax, t0);
                float z1 = Mathf.Lerp(zMin, zMax, t1);
                float xf0 = CanopyFrontX(t0), xf1 = CanopyFrontX(t1);
                float xb0 = CanopyBackX(t0), xb1 = CanopyBackX(t1);

                // Underside (-Y normal)
                AddQuad(
                    new Vector3(xb0, yBot, z0), new Vector3(xf0, yBot, z0),
                    new Vector3(xf1, yBot, z1), new Vector3(xb1, yBot, z1),
                    new Vector2(0f, t0), new Vector2(1f, t0), new Vector2(1f, t1), new Vector2(0f, t1));

                // Topside (+Y normal)
                AddQuad(
                    new Vector3(xb0, yTop, z0), new Vector3(xb1, yTop, z1),
                    new Vector3(xf1, yTop, z1), new Vector3(xf0, yTop, z0),
                    new Vector2(0f, t0), new Vector2(0f, t1), new Vector2(1f, t1), new Vector2(1f, t0));

                // Front curved fascia (+X outward normal)
                AddQuad(
                    new Vector3(xf0, yBot, z0), new Vector3(xf0, yTop, z0),
                    new Vector3(xf1, yTop, z1), new Vector3(xf1, yBot, z1),
                    new Vector2(t0, 0f), new Vector2(t0, 1f), new Vector2(t1, 1f), new Vector2(t1, 0f));

                // Rear curved fascia (-X outward normal)
                AddQuad(
                    new Vector3(xb0, yBot, z0), new Vector3(xb1, yBot, z1),
                    new Vector3(xb1, yTop, z1), new Vector3(xb0, yTop, z0),
                    new Vector2(t0, 0f), new Vector2(t1, 0f), new Vector2(t1, 1f), new Vector2(t0, 1f));
            }

            // South end cap (-Z normal)
            {
                float xf0 = CanopyFrontX(0f), xb0 = CanopyBackX(0f);
                AddQuad(
                    new Vector3(xb0, yBot, zMin), new Vector3(xb0, yTop, zMin),
                    new Vector3(xf0, yTop, zMin), new Vector3(xf0, yBot, zMin),
                    new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            }
            // North end cap (+Z normal)
            {
                float xf1 = CanopyFrontX(1f), xb1 = CanopyBackX(1f);
                AddQuad(
                    new Vector3(xb1, yBot, zMax), new Vector3(xf1, yBot, zMax),
                    new Vector3(xf1, yTop, zMax), new Vector3(xb1, yTop, zMax),
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            }

            var mesh = new Mesh { name = "CH_Bar1_CurvedCanopy" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSwHallCeilingLobesMesh()
        {
            const int segs = 32;
            const float xWest = -49.12f;
            const float xEast = SwInteriorEastX; // -41.60
            const float yBot = 4.43f;
            const float yTop = 4.51f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(a.x * 0.25f, a.z * 0.25f));
                uvs.Add(new Vector2(b.x * 0.25f, b.z * 0.25f));
                uvs.Add(new Vector2(c.x * 0.25f, c.z * 0.25f));
                uvs.Add(new Vector2(d.x * 0.25f, d.z * 0.25f));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            void AddLobeBand(float xBase, float dirSign, float zStart, float zEnd, float maxDepth)
            {
                // dirSign = +1 protrudes East from xBase; -1 protrudes West from xBase
                for (int s = 0; s < segs; s++)
                {
                    float u0 = s / (float)segs;
                    float u1 = (s + 1) / (float)segs;
                    float z0 = Mathf.Lerp(zStart, zEnd, u0);
                    float z1 = Mathf.Lerp(zStart, zEnd, u1);
                    float w0 = maxDepth * Mathf.Sin(u0 * Mathf.PI);
                    float w1 = maxDepth * Mathf.Sin(u1 * Mathf.PI);
                    float xOut0 = xBase + dirSign * w0;
                    float xOut1 = xBase + dirSign * w1;

                    if (dirSign > 0f)
                    {
                        // Underside (-Y)
                        AddQuad(new Vector3(xBase, yBot, z0), new Vector3(xOut0, yBot, z0), new Vector3(xOut1, yBot, z1), new Vector3(xBase, yBot, z1));
                        // Curved inner rim (+X)
                        AddQuad(new Vector3(xOut0, yBot, z0), new Vector3(xOut0, yTop, z0), new Vector3(xOut1, yTop, z1), new Vector3(xOut1, yBot, z1));
                    }
                    else
                    {
                        // Underside (-Y)
                        AddQuad(new Vector3(xOut0, yBot, z0), new Vector3(xBase, yBot, z0), new Vector3(xBase, yBot, z1), new Vector3(xOut1, yBot, z1));
                        // Curved inner rim (-X)
                        AddQuad(new Vector3(xOut0, yBot, z0), new Vector3(xOut1, yBot, z1), new Vector3(xOut1, yTop, z1), new Vector3(xOut0, yTop, z0));
                    }
                }
            }

            // Two sleek flat sculpted dark ceiling discs on West edge (flush with Barra 1 bulkhead at -23.30!) + two on East edge
            AddLobeBand(xWest, +1f, -28.50f, -26.05f, 1.32f);
            AddLobeBand(xWest, +1f, -25.70f, -23.30f, 1.24f);
            AddLobeBand(xEast, -1f, -28.50f, -25.55f, 1.34f);
            AddLobeBand(xEast, -1f, -25.15f, -22.20f, 1.34f);

            var mesh = new Mesh { name = "CH_Hall_CeilingLobes" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSouthSteppedBrickMesh()
        {
            const float zBack = -28.72f;
            const float zFront = -28.67f;
            const float uvScale = 0.55f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddWorldUvQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            void AddBrickSlab(float xMin, float xMax, float yMin, float yMax)
            {
                // Front face (+Z normal facing North into the room)
                AddWorldUvQuad(
                    new Vector3(xMin, yMin, zFront), new Vector3(xMax, yMin, zFront),
                    new Vector3(xMax, yMax, zFront), new Vector3(xMin, yMax, zFront),
                    new Vector2(xMin * uvScale, yMin * uvScale), new Vector2(xMax * uvScale, yMin * uvScale),
                    new Vector2(xMax * uvScale, yMax * uvScale), new Vector2(xMin * uvScale, yMax * uvScale));
                // Top cap (+Y normal)
                AddWorldUvQuad(
                    new Vector3(xMin, yMax, zBack), new Vector3(xMin, yMax, zFront),
                    new Vector3(xMax, yMax, zFront), new Vector3(xMax, yMax, zBack),
                    new Vector2(xMin * uvScale, 0f), new Vector2(xMin * uvScale, 0.05f * uvScale),
                    new Vector2(xMax * uvScale, 0.05f * uvScale), new Vector2(xMax * uvScale, 0f));
                // East step side (+X normal)
                AddWorldUvQuad(
                    new Vector3(xMax, yMin, zFront), new Vector3(xMax, yMin, zBack),
                    new Vector3(xMax, yMax, zBack), new Vector3(xMax, yMax, zFront),
                    new Vector2(0f, yMin * uvScale), new Vector2(0.05f * uvScale, yMin * uvScale),
                    new Vector2(0.05f * uvScale, yMax * uvScale), new Vector2(0f, yMax * uvScale));
                // West step side (-X normal)
                AddWorldUvQuad(
                    new Vector3(xMin, yMin, zBack), new Vector3(xMin, yMin, zFront),
                    new Vector3(xMin, yMax, zFront), new Vector3(xMin, yMax, zBack),
                    new Vector2(0f, yMin * uvScale), new Vector2(0.05f * uvScale, yMin * uvScale),
                    new Vector2(0.05f * uvScale, yMax * uvScale), new Vector2(0f, yMax * uvScale));
            }

            // 8 rising steps East (-43.35) -> West (-46.15), topY = 0.72 up to 2.32
            const int stepCount = 8;
            const float xEast = -43.35f;
            const float xStepEnd = -46.15f;
            float dx = (xEast - xStepEnd) / stepCount;
            for (int i = 0; i < stepCount; i++)
            {
                float xMax = xEast - i * dx;
                float xMin = xMax - dx;
                float topY = Mathf.Lerp(0.72f, 2.32f, i / (float)(stepCount - 1));
                AddBrickSlab(xMin, xMax, FloorTopY, topY);
            }

            // Flat brick apron under future 4x3 Video Wall (X = -48.50 .. -46.15, topY = 2.32)
            AddBrickSlab(-48.50f, -46.15f, FloorTopY, 2.32f);

            // Full-height vertical brick return column flush against dark mullion (X = -49.10 .. -48.50, topY = 4.51)
            AddBrickSlab(-49.10f, -48.50f, FloorTopY, 4.51f);

            var mesh = new Mesh { name = "CH_SouthWall_SteppedBrickMesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void SaveOrReplaceMeshAsset(Mesh mesh, string assetPath)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, assetPath);
            }
            AssetDatabase.SaveAssets();
        }

        // =========================================================================
        // 3-ZONE STRAIGHT BAÑOS CORRIDOR (X=-43.40..-35.00, Z=-22.05..-20.77, Y=0.20..2.60)
        //   ZONA 0 (-43.40..-41.60, 1.80m): Open Salón 2 entry mouth (South 100% open!)
        //   ZONA 1 (-41.60..-39.40, 2.20m): Antecámara — North stacked stone, South framed
        //     photorealistic night city mural, woven black spherical pendant + 4 spots
        //   PORTAL (-39.40..-39.15): Left black jamb + motion sensor, right glossy walnut
        //     pillar + square plinth box + intercom, black header + emergency light,
        //     frameless glass door swung WEST into Zona 1 hugging North stone wall!
        //   ZONA 2 (-39.15..-35.00, 4.15m): Compact clean yellow corridor — 2 BAÑOS doors
        //     on North wall, clean yellow South wall w/ dark niche + black door w/ knob
        // =========================================================================
        private static void BuildBanosConnectingCorridor(Transform hall, Material yellowUpperMat,
            Material stackedStoneWorldMat, Material darkWoodMatteMat, Material darkWoodGlossMat, Material darkBulkheadMat,
            Material blackMetalMat, Material aluminumMat, Material whiteMat, Material clearGlassMat,
            Material warmBulbMat, Material fireRedMat, Material banosSignMat, Material nightCityMat)
        {
            Transform corr = CreateGroup("BanosConnectingCorridor", hall);

            // --- ZONA 0: OPEN SALÓN 2 ENTRY MOUTH (X=-43.40..-41.60, South 100% open!) ---
            CreateBoxBounds("CH_BanosEntry_WestWall", corr, -43.44f, -43.40f, FloorTopY, 2.60f, -22.01f, -20.73f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_BanosEntry_WestBaseboard", corr, -43.40f, -43.385f, FloorTopY, 0.28f, -22.01f, BanosCorrMaxZ, blackMetalMat, keepCollider: false);
            CreateCeilingDisc(corr, "CH_BanosEntry_Spot_0", new Vector3(-42.50f, 2.594f, -21.80f), 0.032f, warmBulbMat);
            CreateCeilingDisc(corr, "CH_BanosEntry_Spot_1", new Vector3(-42.50f, 2.594f, -20.98f), 0.032f, warmBulbMat);

            // --- ZONA 0 + ZONA 1 NORTH STACKED-STONE WALL (split into 2x 2.00m slabs for crisp stone proportions) ---
            CreateBoxBounds("CH_BanosEntry_NorthWall_W", corr, -43.40f, -41.40f, FloorTopY, 2.60f, BanosCorrMaxZ, -20.73f, stackedStoneWorldMat, keepCollider: true);
            CreateBoxBounds("CH_BanosEntry_NorthWall_E", corr, -41.40f, -39.40f, FloorTopY, 2.60f, BanosCorrMaxZ, -20.73f, stackedStoneWorldMat, keepCollider: true);
            CreateBoxBounds("CH_BanosEntry_NorthBaseboard", corr, -43.40f, -39.40f, FloorTopY, 0.28f, -20.785f, BanosCorrMaxZ, blackMetalMat, keepCollider: false);

            // --- ZONA 1: ANTECÁMARA BEFORE GLASS DOOR (X=-41.60..-39.40, 2.20m) ---
            // Solid South wall + framed photorealistic night aerial city mural (facing North +Z)
            CreateBoxBounds("CH_BanosZone1_SouthWall", corr, -41.60f, -39.40f, FloorTopY, 2.60f, -22.09f, BanosCorrMinZ, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_BanosZone1_Baseboard_S", corr, -41.60f, -39.40f, FloorTopY, 0.28f, BanosCorrMinZ, -22.035f, blackMetalMat, keepCollider: false);

            Transform muralGrp = CreateGroup("CH_BanosZone1_MuralGroup", corr);
            CreateBoxBounds("MuralFrame_Top", muralGrp, -41.52f, -39.48f, 2.455f, 2.50f, -22.05f, -22.026f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("MuralFrame_Bot", muralGrp, -41.52f, -39.48f, 0.34f, 0.385f, -22.05f, -22.026f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("MuralFrame_West", muralGrp, -41.52f, -41.475f, 0.385f, 2.455f, -22.05f, -22.026f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("MuralFrame_East", muralGrp, -39.525f, -39.48f, 0.385f, 2.455f, -22.05f, -22.026f, darkWoodMatteMat, keepCollider: false);
            CreateQuad("CH_BanosZone1_MuralPhoto", muralGrp, new Vector3(-40.50f, 1.42f, -22.036f), Quaternion.Euler(0f, 180f, 0f), new Vector2(1.95f, 2.07f), nightCityMat);

            // Zona 1 Ceiling: woven black spherical pendant lamp + 4 corner pin-spots
            BuildSphericalPendantLamp(corr, "CH_BanosEntry_Pendant", new Vector3(-40.55f, 2.26f, -21.38f), 2.60f, 0.21f, blackMetalMat, warmBulbMat);
            CreateCeilingDisc(corr, "CH_BanosZone1_Spot_0", new Vector3(-41.28f, 2.594f, -21.82f), 0.032f, warmBulbMat);
            CreateCeilingDisc(corr, "CH_BanosZone1_Spot_1", new Vector3(-41.28f, 2.594f, -20.96f), 0.032f, warmBulbMat);
            CreateCeilingDisc(corr, "CH_BanosZone1_Spot_2", new Vector3(-39.72f, 2.594f, -21.82f), 0.032f, warmBulbMat);
            CreateCeilingDisc(corr, "CH_BanosZone1_Spot_3", new Vector3(-39.72f, 2.594f, -20.96f), 0.032f, warmBulbMat);

            // --- PORTAL: JAN 2025 / JUL 2022 GLASS-DOOR FRAME (@ X=-39.40..-39.15) ---
            // Left (North) slim matte-black jamb
            CreateBoxBounds("CH_BanosCorr_PortalBlackJamb_N", corr, -39.40f, -39.20f, FloorTopY, 2.596f, -20.84f, -20.77f, blackMetalMat, keepCollider: false);

            // Right (South) chunky glossy dark-walnut pillar + square wooden plinth box + high white intercom
            CreateBoxBounds("CH_BanosCorr_PortalWoodPillar_S", corr, -39.40f, -39.15f, FloorTopY, 2.596f, -22.09f, -21.79f, darkWoodGlossMat, keepCollider: true);
            CreateBoxBounds("CH_BanosCorr_PortalWoodPlinth_S", corr, -39.425f, -39.145f, FloorTopY, 0.78f, -22.045f, -21.775f, darkWoodGlossMat, keepCollider: false);
            CreateBoxBounds("CH_BanosCorr_PortalWoodPlinthCap", corr, -39.432f, -39.140f, 0.78f, 0.805f, -22.048f, -21.768f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("CH_BanosCorr_PortalWoodTrimGroove", corr, -39.428f, -39.142f, 0.770f, 0.780f, -22.046f, -21.772f, blackMetalMat, keepCollider: false);
            CreateBox("CH_BanosCorr_PortalPillarIntercom", corr, new Vector3(-39.412f, 2.26f, -21.92f), new Vector3(0.024f, 0.11f, 0.075f), whiteMat, keepCollider: false);

            // Matte-black transom header + brushed-aluminum track + emergency twin-bulb light + junction box + motion sensor
            CreateBoxBounds("CH_BanosCorr_PortalBlackHeader", corr, -39.40f, -39.20f, 2.22f, 2.596f, -21.79f, -20.84f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_BanosCorr_PortalTrack_Top", corr, -39.405f, -39.195f, 2.205f, 2.22f, -21.79f, -20.84f, aluminumMat, keepCollider: false);
            CreateBox("CH_BanosCorr_EmergLightHousing", corr, new Vector3(-39.415f, 2.48f, -21.31f), new Vector3(0.03f, 0.085f, 0.20f), whiteMat, keepCollider: false);
            CreateBox("CH_BanosCorr_EmergLightRedDot", corr, new Vector3(-39.432f, 2.48f, -21.31f), new Vector3(0.012f, 0.024f, 0.024f), fireRedMat, keepCollider: false);
            var emergLampN = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            emergLampN.name = "CH_BanosCorr_EmergLightLampN";
            emergLampN.transform.SetParent(corr, false);
            emergLampN.transform.localPosition = new Vector3(-39.425f, 2.48f, -21.25f);
            emergLampN.transform.localScale = new Vector3(0.022f, 0.055f, 0.055f);
            emergLampN.GetComponent<Renderer>().sharedMaterial = warmBulbMat;
            UnityEngine.Object.DestroyImmediate(emergLampN.GetComponent<Collider>());
            var emergLampS = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            emergLampS.name = "CH_BanosCorr_EmergLightLampS";
            emergLampS.transform.SetParent(corr, false);
            emergLampS.transform.localPosition = new Vector3(-39.425f, 2.48f, -21.37f);
            emergLampS.transform.localScale = new Vector3(0.022f, 0.055f, 0.055f);
            emergLampS.GetComponent<Renderer>().sharedMaterial = warmBulbMat;
            UnityEngine.Object.DestroyImmediate(emergLampS.GetComponent<Collider>());
            CreateBox("CH_BanosCorr_EmergJunctionBox", corr, new Vector3(-39.412f, 2.48f, -21.48f), new Vector3(0.025f, 0.06f, 0.08f), whiteMat, keepCollider: false);
            CreateBox("CH_BanosCorr_PortalMotionSensor", corr, new Vector3(-39.416f, 2.28f, -20.805f), new Vector3(0.035f, 0.12f, 0.06f), whiteMat, keepCollider: false);

            // Open frameless clear glass door swung WEST into Zona 1 (hugging North stone wall)
            var glassPivot = new GameObject("CH_BanosCorr_GlassDoor_Pivot");
            glassPivot.transform.SetParent(corr, false);
            glassPivot.transform.localPosition = new Vector3(-39.35f, FloorTopY, -20.855f);
            glassPivot.transform.localRotation = Quaternion.Euler(0f, 86f, 0f);
            CreateBox("CH_BanosCorr_GlassDoor_Pane", glassPivot.transform, new Vector3(0f, 1.00f, -0.46f), new Vector3(0.018f, 2.00f, 0.92f), clearGlassMat, keepCollider: true);
            CreateBox("CH_BanosCorr_GlassDoor_HandleOuter", glassPivot.transform, new Vector3(0.055f, 0.98f, -0.78f), new Vector3(0.022f, 0.62f, 0.022f), aluminumMat, keepCollider: false);
            CreateBox("CH_BanosCorr_GlassDoor_HandleInner", glassPivot.transform, new Vector3(-0.055f, 0.98f, -0.78f), new Vector3(0.022f, 0.62f, 0.022f), aluminumMat, keepCollider: false);
            CreateBox("CH_BanosCorr_GlassDoor_HandleStandoffTop", glassPivot.transform, new Vector3(0f, 1.20f, -0.78f), new Vector3(0.11f, 0.020f, 0.020f), aluminumMat, keepCollider: false);
            CreateBox("CH_BanosCorr_GlassDoor_HandleStandoffBot", glassPivot.transform, new Vector3(0f, 0.76f, -0.78f), new Vector3(0.11f, 0.020f, 0.020f), aluminumMat, keepCollider: false);
            CreateBox("CH_BanosCorr_GlassDoor_TopHinge", glassPivot.transform, new Vector3(0f, 1.96f, -0.07f), new Vector3(0.045f, 0.065f, 0.14f), aluminumMat, keepCollider: false);
            CreateBox("CH_BanosCorr_GlassDoor_BotHinge", glassPivot.transform, new Vector3(0f, 0.06f, -0.07f), new Vector3(0.045f, 0.065f, 0.14f), aluminumMat, keepCollider: false);
            CreateBox("CH_BanosCorr_GlassFloorPlate", corr, new Vector3(-39.35f, FloorTopY + 0.004f, -20.855f), new Vector3(0.14f, 0.008f, 0.24f), aluminumMat, keepCollider: false);
            CreateBox("CH_BanosCorr_GlassDoorStop", corr, new Vector3(-40.26f, FloorTopY + 0.03f, -20.92f), new Vector3(0.035f, 0.06f, 0.035f), blackMetalMat, keepCollider: false);

            // --- ZONA 2: COMPACT CLEAN YELLOW CORRIDOR EAST OF GLASS DOOR (X=-39.15..-35.00, 4.15m) ---
            float[] z2Spots = { -38.30f, -36.45f, -35.50f };
            for (int i = 0; i < z2Spots.Length; i++)
                CreateCeilingDisc(corr, $"CH_BanosCorr_Spot_{i}", new Vector3(z2Spots[i], 2.594f, -21.35f), 0.038f, warmBulbMat);
            CreateBox("CH_BanosCorr_CeilingAcVent", corr, new Vector3(-37.40f, 2.595f, -21.35f), new Vector3(0.34f, 0.008f, 0.22f), whiteMat, keepCollider: false);
            for (int sl = 0; sl < 3; sl++)
            {
                float sz = Mathf.Lerp(-21.41f, -21.29f, sl / 2f);
                CreateBox($"CH_BanosCorr_CeilingAcSlat_{sl}", corr, new Vector3(-37.40f, 2.590f, sz), new Vector3(0.30f, 0.006f, 0.018f), darkBulkheadMat, keepCollider: false);
            }

            // NORTH WALL (Z=-20.77, LEFT walking East): yellow plaster + 2 restroom doors
            CreateBoxBounds("CH_BanosCorr_NorthWall", corr, -39.20f, -35.00f, FloorTopY, 2.60f, BanosCorrMaxZ, -20.73f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_BanosCorr_Baseboard_N", corr, -39.20f, -35.00f, FloorTopY, 0.28f, -20.785f, BanosCorrMaxZ, blackMetalMat, keepCollider: false);
            (string name, float xMin, float xMax)[] wcDoors =
            {
                ("West", -38.45f, -37.55f),
                ("East", -37.15f, -36.25f),
            };
            foreach (var d in wcDoors)
            {
                float xc = 0.5f * (d.xMin + d.xMax);
                CreateBoxBounds($"CH_BanosCorr_Door_{d.name}", corr, d.xMin, d.xMax, FloorTopY, 2.22f, -20.81f, BanosCorrMaxZ, darkWoodMatteMat, keepCollider: true);
                CreateBoxBounds($"CH_BanosCorr_DoorJambW_{d.name}", corr, d.xMin - 0.04f, d.xMin + 0.01f, FloorTopY, 2.26f, -20.82f, BanosCorrMaxZ, blackMetalMat, keepCollider: false);
                CreateBoxBounds($"CH_BanosCorr_DoorJambE_{d.name}", corr, d.xMax - 0.01f, d.xMax + 0.04f, FloorTopY, 2.26f, -20.82f, BanosCorrMaxZ, blackMetalMat, keepCollider: false);
                CreateBoxBounds($"CH_BanosCorr_DoorTop_{d.name}", corr, d.xMin - 0.04f, d.xMax + 0.04f, 2.21f, 2.27f, -20.82f, BanosCorrMaxZ, blackMetalMat, keepCollider: false);
                CreateBox($"CH_BanosCorr_DoorHandle_{d.name}", corr, new Vector3(d.xMax - 0.14f, 1.04f, -20.84f), new Vector3(0.025f, 0.44f, 0.032f), aluminumMat, keepCollider: false);
                CreateBox($"CH_BanosCorr_DoorSmallPlaque_{d.name}", corr, new Vector3(xc, 1.62f, -20.82f), new Vector3(0.14f, 0.05f, 0.008f), aluminumMat, keepCollider: false);
                CreateQuad($"CH_BanosCorr_DoorPlaque_{d.name}", corr, new Vector3(xc, 2.38f, -20.78f), Quaternion.identity, new Vector2(0.42f, 0.14f), banosSignMat);
            }

            // SOUTH WALL (Z=-22.05, RIGHT walking East): clean yellow plaster + recessed dark niche (-38.15..-37.15) + closed black door (-36.60..-35.70)
            CreateBoxBounds("CH_BanosCorr_SouthWall_W", corr, -39.15f, -38.15f, FloorTopY, 2.60f, -22.09f, BanosCorrMinZ, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_BanosCorr_SouthWall_E", corr, -37.15f, -35.00f, FloorTopY, 2.60f, -22.09f, BanosCorrMinZ, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_BanosCorr_SouthWall_NicheBot", corr, -38.15f, -37.15f, FloorTopY, 1.15f, -22.09f, BanosCorrMinZ, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_BanosCorr_SouthWall_NicheTop", corr, -38.15f, -37.15f, 1.95f, 2.60f, -22.09f, BanosCorrMinZ, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_BanosCorr_Baseboard_S", corr, -39.15f, -35.00f, FloorTopY, 0.28f, BanosCorrMinZ, -22.035f, blackMetalMat, keepCollider: false);

            // Recessed dark rectangular niche with slim white sill
            CreateBoxBounds("CH_BanosCorr_NicheBack", corr, -38.15f, -37.15f, 1.15f, 1.95f, -22.26f, -22.22f, darkBulkheadMat, keepCollider: true);
            CreateBoxBounds("CH_BanosCorr_NicheSideW", corr, -38.19f, -38.15f, 1.15f, 1.95f, -22.26f, BanosCorrMinZ, yellowUpperMat, keepCollider: false);
            CreateBoxBounds("CH_BanosCorr_NicheSideE", corr, -37.15f, -37.11f, 1.15f, 1.95f, -22.26f, BanosCorrMinZ, yellowUpperMat, keepCollider: false);
            CreateBoxBounds("CH_BanosCorr_NicheHead", corr, -38.19f, -37.11f, 1.95f, 1.99f, -22.26f, BanosCorrMinZ, yellowUpperMat, keepCollider: false);
            CreateBoxBounds("CH_BanosCorr_NicheSill", corr, -38.19f, -37.11f, 1.12f, 1.16f, -22.26f, -22.02f, whiteMat, keepCollider: false);

            // Closed matte-black service door on South wall near Salón 1 exit (X=-36.60..-35.70) with round chrome doorknob
            CreateBoxBounds("CH_BanosCorr_DoorSouth", corr, -36.60f, -35.70f, FloorTopY, 2.26f, BanosCorrMinZ, -22.01f, blackMetalMat, keepCollider: true);
            CreateBoxBounds("CH_BanosCorr_DoorSouthJambW", corr, -36.64f, -36.59f, FloorTopY, 2.30f, BanosCorrMinZ, -22.00f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_BanosCorr_DoorSouthJambE", corr, -35.71f, -35.66f, FloorTopY, 2.30f, BanosCorrMinZ, -22.00f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_BanosCorr_DoorSouthTop", corr, -36.64f, -35.66f, 2.25f, 2.31f, BanosCorrMinZ, -22.00f, blackMetalMat, keepCollider: false);
            var sDoorRose = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sDoorRose.name = "CH_BanosCorr_DoorSouthKnobRose";
            sDoorRose.transform.SetParent(corr, false);
            sDoorRose.transform.localPosition = new Vector3(-36.46f, 1.04f, -22.005f);
            sDoorRose.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sDoorRose.transform.localScale = new Vector3(0.065f, 0.008f, 0.065f);
            sDoorRose.GetComponent<Renderer>().sharedMaterial = aluminumMat;
            UnityEngine.Object.DestroyImmediate(sDoorRose.GetComponent<Collider>());
            var sDoorKnob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sDoorKnob.name = "CH_BanosCorr_DoorSouthKnob";
            sDoorKnob.transform.SetParent(corr, false);
            sDoorKnob.transform.localPosition = new Vector3(-36.46f, 1.04f, -21.97f);
            sDoorKnob.transform.localScale = new Vector3(0.055f, 0.055f, 0.055f);
            sDoorKnob.GetComponent<Renderer>().sharedMaterial = aluminumMat;
            UnityEngine.Object.DestroyImmediate(sDoorKnob.GetComponent<Collider>());
        }

        // =========================================================================
        // SALÓN 1 BASE ARCHITECTURE (REAL-WORLD REBALANCE: X=-35.00..-18.15, Z=-22.80..-15.46)
        //   NORTH WALL (19.55m East->West, ZERO GAP!):
        //     Entry L-booth + TV + 7-step brick (-15.45..-19.75 = 4.30m)
        //     + Lengthened Barra 2 (-29.25..-19.75 = 9.50m)
        //     + Audio/Lighting Rack corner (-30.40..-29.25 = 1.15m)
        //     + Protruding 3D Commercial Open Kitchen (-37.50..-30.40, 4.60m visible facade, closed door w/ porthole!)
        //   WEST WALL (X=-35.00, Z=-22.80..-18.15 = 4.65m):
        //     BAÑOS archway + clean 2.60m yellow wall (Mapa de México REMOVED temporarily) + 5 Talaveras + 3D cubes
        //   SOUTH WALL (Z=-22.80, X=-35.00..-18.15 = 16.85m):
        //     Stacked stone + 5 yellow cols + royal-blue band + "La X" B&W gallery
        // ZERO tables, chairs, booths, barstools, or trash cans!
        // =========================================================================
        private static void BuildSalon1BaseArchitecture(Transform hall, Material woodFloorMat, Material darkNavyMat,
            Material royalBlueMat, Material darkBulkheadMat, Material darkCeilingLobeMat, Material stackedStoneWorldMat,
            Material steppedBrickMat, Material yellowUpperMat, Material darkWoodMatteMat, Material darkWoodGlossMat,
            Material blackMetalMat, Material aluminumMat, Material whiteMat, Material clearGlassMat, Material mirrorMat,
            Material whiteCanopyMat, Material kitchenTileMat, Material coolFluoMat, Material warmBulbMat,
            Material magentaLedMat, Material barRiserGlowMat, Material tvMusicMat, Material tvSportsMat, Material tvPromoMat,
            Material[] bottleMats, Material bottleLabelMat, Material mexicoMapMat, Material banosSignMat,
            Material laXGalleryMat, Material juanGabrielMat, Material panchoVillaMat, Material[] juarezHeritageMats,
            Material talaveraMat, Material[] cubeWoodMats, Material plantGreenMat,
            Material blueLedMat, Material rutaEvacMat, Material tuftedLeatherMat,
            Material smoothBlackLeatherMat, Material boothWoodMat, Material menuGreenMat, Material tableMenuMat,
            Material napkinWhiteMat, Material posScreenMat, Material chairFrameMat)
        {
            Transform s1 = CreateGroup("Salon1_BaseArchitecture", hall);
            Material stainlessMat = CreateOrGetColorMat($"{MatDir}/CH_KitchenStainless.mat", new UColor(0.70f, 0.72f, 0.75f), 0.72f, 0.80f);
            Material castIronMat = CreateOrGetColorMat($"{MatDir}/CH_KitchenCastIron.mat", new UColor(0.14f, 0.14f, 0.16f), 0.30f, 0.65f);
            Material copperWarmMat = CreateOrGetColorMat($"{MatDir}/CH_KitchenBrassPan.mat", new UColor(0.72f, 0.46f, 0.24f), 0.66f, 0.78f);
            Material kitchenFloorMat = CreateOrGetColorMat($"{MatDir}/CH_KitchenFloorTile.mat", new UColor(0.56f, 0.58f, 0.60f), 0.32f, 0.0f);

            // 1. NORTH WALL EAST TRANSITION: dark petrol-blue behind 7-step brick ramp (X=-19.75..-18.15)
            CreateBoxBounds("CH_S1_NorthEast_NavyWall", s1, -19.75f, -18.15f, FloorTopY, 4.55f, -15.50f, -15.46f, darkNavyMat, keepCollider: true);

            // 2. LENGTHENED BARRA 2 (North Wall, X=-29.25..-19.75 = 9.50m, faces SOUTH -Z!)
            Transform b2 = CreateGroup("Barra2_Salon1", s1);
            CreateBoxBounds("CH_Bar2_BackWall", b2, -29.25f, -19.75f, FloorTopY, 4.55f, -15.50f, -15.46f, darkNavyMat, keepCollider: true);
            float[] pXs = { -29.15f, -26.05f, -22.95f, -19.85f };
            for (int i = 0; i < pXs.Length; i++)
                CreateBox($"CH_Bar2_Pilaster_{i}", b2, new Vector3(pXs[i], 1.60f, -15.59f), new Vector3(0.18f, 2.80f, 0.18f), darkWoodMatteMat, keepCollider: true);
            for (int m = 0; m < 3; m++)
            {
                float xMid = 0.5f * (pXs[m] + pXs[m + 1]);
                float xLen = Mathf.Abs(pXs[m + 1] - pXs[m]) - 0.18f;
                CreateBox($"CH_Bar2_Mirror_{m}", b2, new Vector3(xMid, 2.02f, -15.53f), new Vector3(xLen, 1.60f, 0.03f), mirrorMat, keepCollider: false);
            }
            // 2 tilted lower back-bar TVs (facing South -Z = Quaternion.Euler(8, 0, 0))
            BuildWallTv(b2, "CH_Bar2_TV_0", new Vector3(-27.60f, 2.18f, -15.85f), Quaternion.Euler(8f, 0f, 0f), new Vector2(1.32f, 0.74f), blackMetalMat, tvPromoMat);
            BuildWallTv(b2, "CH_Bar2_TV_1", new Vector3(-21.40f, 2.18f, -15.85f), Quaternion.Euler(8f, 0f, 0f), new Vector2(1.32f, 0.74f), blackMetalMat, tvSportsMat);

            // Back-bar cabinet + 3-tier glowing bottle risers + 60 multi-part bottles
            CreateBoxBounds("CH_Bar2_BackCab", b2, -29.15f, -19.85f, FloorTopY, 1.12f, -15.93f, -15.51f, darkWoodMatteMat, keepCollider: true);
            for (int tier = 0; tier < 3; tier++)
            {
                float ty = 1.15f + tier * 0.095f;
                float tz = -15.61f - tier * 0.11f;
                CreateBoxBounds($"CH_Bar2_Riser_{tier}", b2, -29.09f, -19.91f, 1.12f, ty, tz - 0.055f, tz + 0.055f, barRiserGlowMat, keepCollider: false);
                for (int bi = 0; bi < 20; bi++)
                {
                    float bx = Mathf.Lerp(-28.90f, -20.10f, bi / 19f);
                    float bh = 0.21f + ((tier * 5 + bi * 3) % 4) * 0.034f;
                    BuildLiquorBottle(b2, $"CH_Bar2_Bottle_{tier}_{bi}", new Vector3(bx, ty, tz), bh,
                        bottleMats[(tier * 2 + bi) % bottleMats.Length], bottleLabelMat, aluminumMat);
                }
            }

            // Smooth procedural wavy white canopy over lengthened Barra 2 (saved asset!)
            Mesh b2CanopyMesh = BuildBar2CurvedCanopyMesh();
            SaveOrReplaceMeshAsset(b2CanopyMesh, Bar2CanopyMeshAssetPath);
            var b2CanopyGo = new GameObject("CH_Bar2_CurvedCanopy");
            b2CanopyGo.transform.SetParent(b2, false);
            b2CanopyGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Bar2CanopyMeshAssetPath);
            b2CanopyGo.AddComponent<MeshRenderer>().sharedMaterial = whiteCanopyMat;
            for (int i = 0; i < 12; i++)
            {
                float t = Mathf.Lerp(0.05f, 0.95f, i / 11f);
                float lx = Mathf.Lerp(-29.25f, -19.75f, t);
                float lz = Mathf.Lerp(-15.61f, Bar2CanopySouthZ(t), 0.58f);
                CreateCeilingDisc(b2, $"CH_Bar2_Spot_{i}", new Vector3(lx, 2.944f, lz), 0.038f, warmBulbMat);
            }

            // Continuous dark upper bulkhead beam from kitchen East fascia (-30.36) to alcove bulkhead (-18.19)
            // aligned flush at Z=-18.22 with kitchen front + recessed curved canopy + magenta cove + split AC + 3 upper TVs + 2 vents!
            CreateBoxBounds("CH_Bar2_UpperBulkhead", b2, -30.36f, -18.19f, 3.10f, 4.55f, -18.22f, -18.00f, darkBulkheadMat, keepCollider: false);
            CreateBoxBounds("CH_Bar2_BulkheadLedLip", b2, -30.36f, -18.21f, 3.06f, 3.10f, -18.22f, -18.15f, magentaLedMat, keepCollider: false);
            CreateBoxBounds("CH_Bar2_CoveUpperCeiling", b2, -30.36f, -18.19f, 4.46f, 4.51f, -18.00f, -15.46f, darkBulkheadMat, keepCollider: false);
            CreateBoxBounds("CH_Bar2_CoveHiddenLed", b2, -29.25f, -19.75f, 3.095f, 3.115f, -16.65f, -16.55f, magentaLedMat, keepCollider: false);
            float[] upTvXs = { -28.00f, -24.00f, -20.00f };
            Material[] bar2UpTvMats = { tvMusicMat, tvSportsMat, tvPromoMat };
            for (int i = 0; i < upTvXs.Length; i++)
                BuildWallTv(b2, $"CH_Bar2_UpperTV_{i}", new Vector3(upTvXs[i], 3.74f, -18.36f),
                    Quaternion.Euler(8f, 0f, 0f), new Vector2(1.36f, 0.76f), blackMetalMat,
                    bar2UpTvMats[i % bar2UpTvMats.Length]);
            float[] acVentXs = { -26.00f, -22.00f };
            for (int i = 0; i < acVentXs.Length; i++)
            {
                CreateBox($"CH_Bar2_BulkheadAcVent_{i}", b2, new Vector3(acVentXs[i], 4.24f, -18.23f), new Vector3(0.76f, 0.16f, 0.02f), whiteMat, keepCollider: false);
                CreateBox($"CH_Bar2_BulkheadAcSlit_{i}", b2, new Vector3(acVentXs[i], 4.24f, -18.242f), new Vector3(0.66f, 0.06f, 0.01f), darkBulkheadMat, keepCollider: false);
            }
            // White wall-mounted split AC unit at the kitchen/bar junction (matches Feb 2019 photo!)
            CreateBox("CH_Bar2_BulkheadSplitAc", b2, new Vector3(-30.25f, 3.92f, -18.32f), new Vector3(0.86f, 0.26f, 0.20f), whiteMat, keepCollider: false);
            CreateBox("CH_Bar2_BulkheadSplitAcSlot", b2, new Vector3(-30.25f, 3.84f, -18.424f), new Vector3(0.76f, 0.04f, 0.012f), darkBulkheadMat, keepCollider: false);

            // Dark-wood Barra 2 counter (X=-29.15..-20.15 = 9.00m, leaves 0.88m bartender aisle + East entry open!)
            CreateBoxBounds("CH_Bar2_CounterBody", b2, -29.15f, -20.15f, FloorTopY, 1.24f, -17.31f, -16.81f, darkWoodMatteMat, keepCollider: true);
            for (int p = 0; p < 8; p++)
            {
                float px = Mathf.Lerp(-28.55f, -20.75f, p / 7f);
                CreateBox($"CH_Bar2_FrontPanel_{p}", b2, new Vector3(px, 0.70f, -17.325f), new Vector3(0.92f, 0.74f, 0.025f), darkWoodGlossMat, keepCollider: false);
            }
            CreateBoxBounds("CH_Bar2_TopSlab", b2, -29.19f, -20.11f, 1.24f, 1.32f, -17.37f, -16.77f, darkWoodGlossMat, keepCollider: true);
            CreateBoxBounds("CH_Bar2_MagentaUnderLed", b2, -29.15f, -20.15f, 1.20f, 1.24f, -17.37f, -17.31f, magentaLedMat, keepCollider: false);

            var bt2 = new GameObject("Chihuas_Bar2_BartenderStation");
            bt2.transform.SetParent(b2, false);
            bt2.transform.localPosition = new Vector3(-24.65f, FloorTopY, -16.37f);
            bt2.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Faces South -Z

            // Barra 2 Countertop Equipment (Y = 1.32f, all keepCollider: false so zero snagging!)
            Transform eq = CreateGroup("CH_Bar2_CounterEquip", b2);
            const float barTopY = 1.32f;

            // A) Bartender POS Station (X = -27.80, Z = -16.96)
            CreateBox("CH_Bar2_POS_CashDrawer", eq, new Vector3(-27.80f, barTopY + 0.05f, -16.96f), new Vector3(0.40f, 0.10f, 0.32f), chairFrameMat, keepCollider: false);
            CreateBox("CH_Bar2_POS_CashKey", eq, new Vector3(-27.80f, barTopY + 0.05f, -16.796f), new Vector3(0.025f, 0.025f, 0.012f), aluminumMat, keepCollider: false);
            Transform b2Mon = CreateGroup("CH_Bar2_POS_Monitor", eq);
            b2Mon.localPosition = new Vector3(-27.84f, barTopY + 0.10f, -16.96f);
            b2Mon.localRotation = Quaternion.Euler(0f, 162f, 0f); // Faces North-East toward bartender
            CreateBox("StandBase", b2Mon, new Vector3(0f, 0.015f, 0f), new Vector3(0.15f, 0.03f, 0.13f), chairFrameMat, keepCollider: false);
            CreateBox("StandNeck", b2Mon, new Vector3(0f, 0.105f, 0.02f), new Vector3(0.042f, 0.16f, 0.042f), chairFrameMat, keepCollider: false);
            CreateBox("Bezel", b2Mon, new Vector3(0f, 0.20f, -0.01f), new Vector3(0.35f, 0.25f, 0.034f), chairFrameMat, keepCollider: false);
            CreateQuad("Screen", b2Mon, new Vector3(0f, 0.20f, -0.029f), Quaternion.identity, new Vector2(0.31f, 0.21f), posScreenMat);
            CreateBox("CH_Bar2_POS_Printer", eq, new Vector3(-27.46f, barTopY + 0.055f, -16.94f), new Vector3(0.14f, 0.11f, 0.17f), chairFrameMat, keepCollider: false);
            CreateBox("CH_Bar2_POS_ReceiptPaper", eq, new Vector3(-27.46f, barTopY + 0.125f, -16.88f), new Vector3(0.075f, 0.04f, 0.008f), whiteMat, keepCollider: false);
            var b2Shaker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            b2Shaker.name = "CH_Bar2_POS_Shaker";
            b2Shaker.transform.SetParent(eq, false);
            b2Shaker.transform.localPosition = new Vector3(-28.12f, barTopY + 0.085f, -17.00f);
            b2Shaker.transform.localScale = new Vector3(0.072f, 0.085f, 0.072f);
            b2Shaker.GetComponent<Renderer>().sharedMaterial = aluminumMat;
            UnityEngine.Object.DestroyImmediate(b2Shaker.GetComponent<Collider>());

            // B) 2 Commercial Blenders (X = -26.20 and -25.75, Z = -16.98)
            float[] blenderXs = { -26.20f, -25.75f };
            for (int bl = 0; bl < blenderXs.Length; bl++)
            {
                float bx = blenderXs[bl];
                CreateBox($"CH_Bar2_BlenderBase_{bl}", eq, new Vector3(bx, barTopY + 0.08f, -16.98f), new Vector3(0.18f, 0.16f, 0.18f), chairFrameMat, keepCollider: false);
                CreateBox($"CH_Bar2_BlenderPitcher_{bl}", eq, new Vector3(bx, barTopY + 0.28f, -16.98f), new Vector3(0.14f, 0.24f, 0.14f), clearGlassMat, keepCollider: false);
                CreateBox($"CH_Bar2_BlenderLid_{bl}", eq, new Vector3(bx, barTopY + 0.415f, -16.98f), new Vector3(0.15f, 0.03f, 0.15f), chairFrameMat, keepCollider: false);
                CreateBox($"CH_Bar2_BlenderHandle_{bl}", eq, new Vector3(bx + 0.092f, barTopY + 0.28f, -16.98f), new Vector3(0.04f, 0.16f, 0.025f), chairFrameMat, keepCollider: false);
            }

            // C) Chrome Double-Tap Draft Beer Tower + Slotted Drip Tray (X = -23.80, Z = -17.02)
            CreateBox("CH_Bar2_DripTray", eq, new Vector3(-23.80f, barTopY + 0.011f, -16.96f), new Vector3(0.38f, 0.022f, 0.18f), aluminumMat, keepCollider: false);
            CreateBox("CH_Bar2_DripTrayGrate", eq, new Vector3(-23.80f, barTopY + 0.023f, -16.96f), new Vector3(0.34f, 0.004f, 0.14f), darkBulkheadMat, keepCollider: false);
            var tapCol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tapCol.name = "CH_Bar2_BeerTower_Column";
            tapCol.transform.SetParent(eq, false);
            tapCol.transform.localPosition = new Vector3(-23.80f, barTopY + 0.17f, -17.04f);
            tapCol.transform.localScale = new Vector3(0.085f, 0.17f, 0.085f);
            tapCol.GetComponent<Renderer>().sharedMaterial = aluminumMat;
            UnityEngine.Object.DestroyImmediate(tapCol.GetComponent<Collider>());
            CreateBox("CH_Bar2_BeerTower_TBar", eq, new Vector3(-23.80f, barTopY + 0.35f, -17.04f), new Vector3(0.28f, 0.055f, 0.06f), aluminumMat, keepCollider: false);
            float[] tapXs = { -23.88f, -23.72f };
            for (int ti = 0; ti < tapXs.Length; ti++)
            {
                CreateBox($"CH_Bar2_BeerFaucet_{ti}", eq, new Vector3(tapXs[ti], barTopY + 0.34f, -16.97f), new Vector3(0.024f, 0.024f, 0.09f), aluminumMat, keepCollider: false);
                CreateBox($"CH_Bar2_BeerTapHandle_{ti}", eq, new Vector3(tapXs[ti], barTopY + 0.43f, -16.94f), new Vector3(0.022f, 0.16f, 0.022f), chairFrameMat, keepCollider: false);
            }

            // D) 3 Bar Caddies (napkin & straw organizers)
            float[] caddyXs = { -28.55f, -24.85f, -21.65f };
            for (int ci = 0; ci < caddyXs.Length; ci++)
            {
                float cx = caddyXs[ci];
                CreateBox($"CH_Bar2_Caddy_{ci}", eq, new Vector3(cx, barTopY + 0.05f, -17.18f), new Vector3(0.20f, 0.10f, 0.12f), chairFrameMat, keepCollider: false);
                CreateBox($"CH_Bar2_CaddyNapkins_{ci}", eq, new Vector3(cx - 0.04f, barTopY + 0.07f, -17.18f), new Vector3(0.09f, 0.10f, 0.09f), napkinWhiteMat, keepCollider: false);
                CreateBox($"CH_Bar2_CaddyStraws_{ci}", eq, new Vector3(cx + 0.055f, barTopY + 0.09f, -17.18f), new Vector3(0.035f, 0.14f, 0.035f), whiteMat, keepCollider: false);
            }

            // E) 2 Neat Clusters of Clear Pint/Rocks Glasses
            float[] glassClusterXs = { -22.55f, -20.80f };
            for (int gci = 0; gci < glassClusterXs.Length; gci++)
            {
                float gx = glassClusterXs[gci];
                (float ox, float oz, float h)[] offs = { (-0.06f, 0.02f, 0.075f), (0.04f, 0.03f, 0.060f), (0.00f, -0.05f, 0.075f) };
                for (int gi = 0; gi < offs.Length; gi++)
                {
                    var gl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    gl.name = $"CH_Bar2_Glass_{gci}_{gi}";
                    gl.transform.SetParent(eq, false);
                    gl.transform.localPosition = new Vector3(gx + offs[gi].ox, barTopY + offs[gi].h, -16.98f + offs[gi].oz);
                    gl.transform.localScale = new Vector3(0.065f, offs[gi].h, 0.065f);
                    gl.GetComponent<Renderer>().sharedMaterial = clearGlassMat;
                    UnityEngine.Object.DestroyImmediate(gl.GetComponent<Collider>());
                }
            }

            // 3. TALL BLACK AUDIO / LIGHTING RACK (X=-30.40..-29.25 = 1.15m, tucked into 90° corner beside Kitchen East glass!)
            Transform rack = CreateGroup("AudioRack_Corner", s1);
            CreateBoxBounds("CH_AudioRack_CornerPier", rack, -30.40f, -29.25f, FloorTopY, 4.55f, -15.55f, -15.46f, stackedStoneWorldMat, keepCollider: true);
            CreateBoxBounds("CH_AudioRack_Cabinet", rack, -30.22f, -29.52f, FloorTopY, 2.28f, -16.24f, -15.57f, blackMetalMat, keepCollider: true);
            CreateBoxBounds("CH_AudioRack_MixerTop", rack, -30.19f, -29.55f, 2.28f, 2.38f, -16.14f, -15.61f, darkBulkheadMat, keepCollider: false);
            for (int r = 0; r < 6; r++)
            {
                float ry = 0.48f + r * 0.19f;
                CreateBoxBounds($"CH_AudioRack_AmpLed_{r}", rack, -30.15f, -29.59f, ry, ry + 0.032f, -16.252f, -16.238f, blueLedMat, keepCollider: false);
                CreateBoxBounds($"CH_AudioRack_Panel_{r}", rack, -30.17f, -29.57f, ry - 0.055f, ry + 0.065f, -16.246f, -16.238f, aluminumMat, keepCollider: false);
            }

            // 4. REAL PROTRUDING 3D COMMERCIAL OPEN KITCHEN (X=-37.50..-30.40, Z=-18.15..-13.45 + West wing Z=-18.88..-18.15)
            //    Visible Salón 1 frontage: 4.60m (1.10m CLOSED rustic swing door w/ see-through porthole + 3.50m 2-pane glass!)
            //    East 90° 2-pane glass return (2.69m) extends past Barra 2 & Audio Rack pocket cleanly.
            Transform k = CreateGroup("OpenKitchen_Salon1", s1);

            // Floors (zero overlap with Salón 1 wood floor!)
            CreateBoxBounds("CH_Kitchen_Floor_Main", k, -35.00f, -30.40f, 0.00f, FloorTopY, -18.15f, -13.45f, kitchenFloorMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_Floor_WestWing", k, -37.50f, -35.00f, 0.00f, FloorTopY, -18.88f, -13.45f, kitchenFloorMat, keepCollider: true);

            // Enclosure walls & ceilings (Y=0.20..3.00)
            CreateBoxBounds("CH_Kitchen_BackWall", k, -37.50f, -30.40f, FloorTopY, 3.00f, -13.49f, -13.41f, kitchenTileMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_EastRearWall", k, -30.44f, -30.36f, FloorTopY, 3.00f, -15.46f, -13.45f, kitchenTileMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_WestFarWall", k, -37.54f, -37.46f, FloorTopY, 3.00f, -18.88f, -13.45f, kitchenTileMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_WestWing_SouthWall", k, -37.50f, -35.00f, FloorTopY, 3.00f, -18.88f, -18.80f, kitchenTileMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_Ceiling_Main", k, -35.00f, -30.40f, 2.94f, 3.00f, -18.15f, -13.45f, whiteMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_Ceiling_WestWing", k, -37.50f, -35.00f, 2.94f, 3.00f, -18.88f, -13.45f, whiteMat, keepCollider: true);

            // 4 Cool-white fluorescent ceiling strips
            CreateBoxBounds("CH_Kitchen_FluoStrip_0", k, -34.60f, -33.10f, 2.90f, 2.94f, -15.30f, -15.16f, coolFluoMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_FluoStrip_1", k, -32.70f, -31.20f, 2.90f, 2.94f, -15.30f, -15.16f, coolFluoMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_FluoStrip_2", k, -33.80f, -32.20f, 2.90f, 2.94f, -17.72f, -17.60f, coolFluoMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_FluoStrip_West", k, -37.00f, -35.50f, 2.90f, 2.94f, -16.10f, -15.96f, coolFluoMat, keepCollider: false);

            // --- 3D COMMERCIAL KITCHEN EQUIPMENT (clearly visible through glass & porthole!) ---
            // A) Front Stainless Expo / Pass-Through Counter + Plates + Gastronorm Pans + Heat-Lamp Bar
            CreateBoxBounds("CH_Kitchen_ExpoCounter", k, -33.75f, -30.55f, FloorTopY, 1.02f, -18.02f, -17.38f, stainlessMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_ExpoUnderShelf", k, -33.65f, -30.65f, 0.36f, 0.40f, -17.96f, -17.44f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_ExpoTicketRail", k, -33.40f, -30.90f, 1.56f, 1.60f, -17.74f, -17.68f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_HeatLampBar", k, -33.25f, -31.05f, 1.60f, 1.68f, -17.78f, -17.60f, stainlessMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_HeatLampRodW", k, -33.15f, -33.11f, 1.68f, 2.94f, -17.71f, -17.67f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_HeatLampRodE", k, -31.19f, -31.15f, 1.68f, 2.94f, -17.71f, -17.67f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_HeatLampGlow", k, -33.15f, -31.15f, 1.585f, 1.60f, -17.74f, -17.64f, warmBulbMat, keepCollider: false);
            // White stacked ceramic dinner plates
            for (int st = 0; st < 2; st++)
            {
                float px = -33.30f + st * 0.34f;
                for (int pl = 0; pl < 4; pl++)
                {
                    var plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    plate.name = $"CH_Kitchen_Plate_{st}_{pl}";
                    plate.transform.SetParent(k, false);
                    plate.transform.localPosition = new Vector3(px, 1.045f + pl * 0.028f, -17.66f);
                    plate.transform.localScale = new Vector3(0.24f, 0.012f, 0.24f);
                    plate.GetComponent<Renderer>().sharedMaterial = whiteMat;
                    UnityEngine.Object.DestroyImmediate(plate.GetComponent<Collider>());
                }
            }
            // 4 Stainless gastronorm condiment/prep pans
            for (int gp = 0; gp < 4; gp++)
            {
                CreateBoxBounds($"CH_Kitchen_GastroPan_{gp}", k, -32.45f + gp * 0.36f, -32.15f + gp * 0.36f, 1.02f, 1.12f, -17.82f, -17.54f, aluminumMat, keepCollider: false);
                CreateBoxBounds($"CH_Kitchen_GastroInset_{gp}", k, -32.42f + gp * 0.36f, -32.18f + gp * 0.36f, 1.10f, 1.125f, -17.79f, -17.57f, castIronMat, keepCollider: false);
            }

            // B) Long Commercial Exhaust Hood extending continuously behind West wall (Dec 2023!) + Backsplash
            CreateBoxBounds("CH_Kitchen_Hood", k, -37.10f, -30.70f, 2.05f, 2.86f, -14.70f, -13.52f, stainlessMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_HoodRim", k, -37.12f, -30.68f, 2.02f, 2.06f, -14.72f, -14.62f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_Backsplash", k, -37.10f, -30.70f, 0.94f, 2.05f, -13.54f, -13.49f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_WallShelf", k, -36.60f, -30.90f, 1.54f, 1.60f, -14.08f, -13.52f, stainlessMat, keepCollider: false);
            for (int sh = 0; sh < 7; sh++)
            {
                float sx = Mathf.Lerp(-36.20f, -31.30f, sh / 6f);
                var pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pot.name = $"CH_Kitchen_ShelfPot_{sh}";
                pot.transform.SetParent(k, false);
                pot.transform.localPosition = new Vector3(sx, 1.72f, -13.80f);
                pot.transform.localScale = sh % 2 == 0 ? new Vector3(0.24f, 0.12f, 0.24f) : new Vector3(0.16f, 0.11f, 0.16f);
                pot.GetComponent<Renderer>().sharedMaterial = sh % 3 == 0 ? copperWarmMat : (sh % 3 == 1 ? aluminumMat : whiteMat);
                UnityEngine.Object.DestroyImmediate(pot.GetComponent<Collider>());
            }

            // C) Back Hot Cooking Line (Z=-14.55..-13.55, Y=0.20..0.96)
            // Flat-top griddle (X=-33.40..-31.80)
            CreateBoxBounds("CH_Kitchen_Grill", k, -33.40f, -31.80f, FloorTopY, 0.94f, -14.55f, -13.55f, stainlessMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_GrillPlate", k, -33.32f, -31.88f, 0.94f, 0.98f, -14.48f, -13.66f, castIronMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_GrillGuard", k, -33.34f, -31.86f, 0.98f, 1.08f, -13.68f, -13.62f, aluminumMat, keepCollider: false);
            for (int kn = 0; kn < 4; kn++)
                CreateBox($"CH_Kitchen_GrillKnob_{kn}", k, new Vector3(-33.15f + kn * 0.36f, 0.80f, -14.57f), new Vector3(0.06f, 0.06f, 0.04f), blackMetalMat, keepCollider: false);

            // 4-burner commercial gas range + oven (X=-35.20..-33.50)
            CreateBoxBounds("CH_Kitchen_Range", k, -35.20f, -33.50f, FloorTopY, 0.94f, -14.55f, -13.55f, stainlessMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_RangeOvenDoor", k, -35.06f, -33.64f, 0.34f, 0.78f, -14.57f, -14.54f, castIronMat, keepCollider: false);
            for (int br = 0; br < 4; br++)
            {
                float bx = -34.92f + (br % 2) * 0.84f;
                float bz = br < 2 ? -14.28f : -13.84f;
                CreateBox($"CH_Kitchen_BurnerGrate_{br}", k, new Vector3(bx, 0.96f, bz), new Vector3(0.36f, 0.04f, 0.34f), castIronMat, keepCollider: false);
            }
            var stockPot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stockPot.name = "CH_Kitchen_StockPot";
            stockPot.transform.SetParent(k, false);
            stockPot.transform.localPosition = new Vector3(-34.08f, 1.12f, -13.84f);
            stockPot.transform.localScale = new Vector3(0.28f, 0.14f, 0.28f);
            stockPot.GetComponent<Renderer>().sharedMaterial = aluminumMat;
            UnityEngine.Object.DestroyImmediate(stockPot.GetComponent<Collider>());
            var fryPan = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fryPan.name = "CH_Kitchen_FryingPan";
            fryPan.transform.SetParent(k, false);
            fryPan.transform.localPosition = new Vector3(-34.92f, 1.00f, -14.28f);
            fryPan.transform.localScale = new Vector3(0.26f, 0.03f, 0.26f);
            fryPan.GetComponent<Renderer>().sharedMaterial = castIronMat;
            UnityEngine.Object.DestroyImmediate(fryPan.GetComponent<Collider>());

            // Twin-basket stainless deep fryer (X=-31.70..-30.75)
            CreateBoxBounds("CH_Kitchen_Fryer", k, -31.70f, -30.75f, FloorTopY, 0.94f, -14.55f, -13.55f, stainlessMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_FryerWell_L", k, -31.60f, -31.26f, 0.92f, 0.96f, -14.42f, -13.82f, castIronMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_FryerWell_R", k, -31.18f, -30.84f, 0.92f, 0.96f, -14.42f, -13.82f, castIronMat, keepCollider: false);
            CreateBox("CH_Kitchen_FryerHandle_L", k, new Vector3(-31.43f, 1.02f, -14.46f), new Vector3(0.04f, 0.04f, 0.26f), blackMetalMat, keepCollider: false);
            CreateBox("CH_Kitchen_FryerHandle_R", k, new Vector3(-31.01f, 1.02f, -14.46f), new Vector3(0.04f, 0.04f, 0.26f), blackMetalMat, keepCollider: false);

            // West wing upright stainless refrigerator (visible through closed door porthole!) & prep tables
            CreateBoxBounds("CH_Kitchen_Fridge", k, -37.35f, -36.45f, FloorTopY, 2.20f, -16.80f, -15.60f, stainlessMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_FridgeDoorLine", k, -36.46f, -36.44f, 0.28f, 2.12f, -16.21f, -16.19f, castIronMat, keepCollider: false);
            CreateBox("CH_Kitchen_FridgeHandle_S", k, new Vector3(-36.41f, 1.24f, -16.34f), new Vector3(0.04f, 0.42f, 0.03f), blackMetalMat, keepCollider: false);
            CreateBox("CH_Kitchen_FridgeHandle_N", k, new Vector3(-36.41f, 1.24f, -16.06f), new Vector3(0.04f, 0.42f, 0.03f), blackMetalMat, keepCollider: false);

            CreateBoxBounds("CH_Kitchen_WestPrepNorth", k, -37.35f, -35.30f, FloorTopY, 0.94f, -14.55f, -13.55f, aluminumMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_WestPrepSouth", k, -37.35f, -35.30f, FloorTopY, 0.94f, -18.60f, -17.30f, aluminumMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_WestPrepTub_0", k, -36.90f, -36.40f, 0.94f, 1.18f, -18.18f, -17.68f, whiteMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_WestPrepTub_1", k, -36.15f, -35.65f, 0.94f, 1.16f, -18.18f, -17.68f, whiteMat, keepCollider: false);

            // White oscillating wall fan
            CreateBox("CH_Kitchen_FanMount", k, new Vector3(-31.10f, 2.26f, -13.54f), new Vector3(0.14f, 0.14f, 0.12f), whiteMat, keepCollider: false);
            var fan = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fan.name = "CH_Kitchen_OscillatingFan";
            fan.transform.SetParent(k, false);
            fan.transform.localPosition = new Vector3(-31.10f, 2.22f, -13.70f);
            fan.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            fan.transform.localScale = new Vector3(0.42f, 0.04f, 0.42f);
            fan.GetComponent<Renderer>().sharedMaterial = whiteMat;
            UnityEngine.Object.DestroyImmediate(fan.GetComponent<Collider>());

            // Future AI NPC Cook anchor in clear 2.83m hot-line / expo aisle facing South (-Z)
            var cookAnchor = new GameObject("Chihuas_Kitchen_CookStation");
            cookAnchor.transform.SetParent(k, false);
            cookAnchor.transform.localPosition = new Vector3(-32.50f, FloorTopY, -16.00f);
            cookAnchor.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            // --- VISIBLE SALÓN 1 GLASS & CLOSED DOOR ENCLOSURE (Z=-18.15 + East 90° return X=-30.40) ---
            // Closed rustic dark-wood swing door (X=-35.00..-33.90 = 1.10m) built from 4 segments around see-through square porthole!
            CreateBoxBounds("CH_Kitchen_SwingDoor_Bot", k, -34.98f, -33.92f, FloorTopY, 1.38f, -18.19f, -18.11f, darkWoodMatteMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_SwingDoor_Top", k, -34.98f, -33.92f, 1.82f, 2.32f, -18.19f, -18.11f, darkWoodMatteMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_SwingDoor_Left", k, -34.98f, -34.65f, 1.38f, 1.82f, -18.19f, -18.11f, darkWoodMatteMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_SwingDoor_Right", k, -34.25f, -33.92f, 1.38f, 1.82f, -18.19f, -18.11f, darkWoodMatteMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_DoorPortholeFrame", k, -34.68f, -34.22f, 1.35f, 1.39f, -18.205f, -18.095f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_DoorPortholeTop", k, -34.68f, -34.22f, 1.81f, 1.85f, -18.205f, -18.095f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_DoorPortholeGlass", k, -34.65f, -34.25f, 1.38f, 1.82f, -18.16f, -18.14f, clearGlassMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_DoorPushPlate", k, -34.18f, -34.02f, 0.96f, 1.24f, -18.205f, -18.19f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_DoorTransomGlass", k, -34.96f, -33.92f, 2.36f, 2.66f, -18.16f, -18.14f, clearGlassMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_DoorTransomBar", k, -35.00f, -33.88f, 2.32f, 2.36f, -18.20f, -18.10f, aluminumMat, keepCollider: false);

            // South 2-pane clear viewing window (X=-33.90..-30.40 = 3.50m, matching Dec 2023 & Sep 2024!)
            CreateBoxBounds("CH_Kitchen_FrontHalfWall", k, -33.90f, -30.40f, FloorTopY, 1.14f, -18.24f, -18.06f, darkWoodMatteMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_PassShelf", k, -33.90f, -30.40f, 1.14f, 1.19f, -18.34f, -17.96f, stainlessMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_GlassTopFrame", k, -33.90f, -30.36f, 2.36f, 2.42f, -18.20f, -18.10f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_GlassPost_W", k, -33.92f, -33.86f, FloorTopY, 2.42f, -18.20f, -18.10f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_GlassPost_Mid", k, -32.19f, -32.11f, 1.19f, 2.36f, -18.20f, -18.10f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_GlassPost_Corner", k, -30.44f, -30.36f, 1.19f, 2.42f, -18.20f, -18.10f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_GlassPane", k, -33.86f, -30.44f, 1.19f, 2.36f, -18.17f, -18.13f, clearGlassMat, keepCollider: true);

            // East 90° 2-pane glass side-return enclosing Audio Rack corner (X=-30.40, Z=-18.15..-15.46 = 2.69m!)
            CreateBoxBounds("CH_Kitchen_EastHalfWall", k, -30.48f, -30.32f, FloorTopY, 1.14f, -18.15f, -15.46f, darkWoodMatteMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_EastPassSill", k, -30.52f, -30.28f, 1.14f, 1.19f, -18.15f, -15.46f, stainlessMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_EastGlassTopFrame", k, -30.45f, -30.35f, 2.36f, 2.42f, -18.15f, -15.46f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_EastGlassPost_Mid", k, -30.45f, -30.35f, 1.19f, 2.36f, -16.84f, -16.76f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_EastGlassPost_N", k, -30.45f, -30.35f, 1.19f, 2.36f, -15.52f, -15.44f, aluminumMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_EastGlassPane", k, -30.42f, -30.38f, 1.19f, 2.36f, -18.10f, -15.50f, clearGlassMat, keepCollider: true);
            CreateBoxBounds("CH_Kitchen_EastUpperFascia", k, -30.44f, -30.36f, 2.38f, 4.55f, -18.11f, -15.46f, darkBulkheadMat, keepCollider: false);

            // Upper South dark bulkhead fascia above Open Kitchen (Y=2.38..4.55, flush with CH_Bar2_UpperBulkhead at Z=-18.22!) + 2 tilted TVs
            CreateBoxBounds("CH_Kitchen_UpperNavyFascia", k, -35.00f, -30.36f, 2.66f, 4.55f, -18.22f, -18.11f, darkBulkheadMat, keepCollider: false);
            CreateBoxBounds("CH_Kitchen_UpperNavyFascia_Win", k, -33.90f, -30.36f, 2.38f, 2.66f, -18.22f, -18.11f, darkBulkheadMat, keepCollider: false);
            BuildWallTv(k, "CH_Kitchen_TV_0", new Vector3(-34.10f, 3.08f, -18.36f), Quaternion.Euler(8f, 0f, 0f), new Vector2(1.14f, 0.64f), blackMetalMat, tvSportsMat);
            BuildWallTv(k, "CH_Kitchen_TV_1", new Vector3(-32.00f, 3.08f, -18.36f), Quaternion.Euler(8f, 0f, 0f), new Vector2(1.22f, 0.68f), blackMetalMat, tvPromoMat);

            // 5. WEST END WALL (X=-34.94, Z=-22.80..-18.15 = 4.65m, facing EAST +X!)
            //    ZERO coplanar overlap with BAÑOS corridor (-35.04..-35.00)!
            //    SW: narrowed 1.28m BAÑOS archway (-22.05..-20.77) + glowing sign | Right: authentic cropped Mapa de México mural!
            Transform ww = CreateGroup("Salon1_WestMapAndBanosWall", s1);
            CreateBoxBounds("CH_S1_WestWall_SouthPier", ww, -35.00f, -34.94f, FloorTopY, 3.12f, -22.80f, BanosCorrMinZ, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_S1_WestWall_SouthPierBaseboard", ww, -34.94f, -34.925f, FloorTopY, 0.28f, -22.76f, BanosCorrMinZ, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_S1_WestWall_BanosHeader", ww, -35.00f, -34.94f, 2.60f, 3.12f, BanosCorrMinZ, BanosCorrMaxZ, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_S1_WestWall_MapBack", ww, -35.00f, -34.94f, FloorTopY, 3.12f, BanosCorrMaxZ, -18.15f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_S1_WestWall_UpperNavy", ww, -35.00f, -34.94f, 3.12f, 4.55f, -22.80f, -18.15f, darkNavyMat, keepCollider: true);
            CreateBoxBounds("CH_S1_WestWall_Baseboard", ww, -34.94f, -34.925f, FloorTopY, 0.28f, BanosCorrMaxZ, -18.15f, blackMetalMat, keepCollider: false);

            // Reinstalled high-detail cropped Mapa de México mural (Baja Norte & Yucatán cropped out, matching real bar!)
            Transform mapFrame = CreateGroup("CH_Salon1_MapFrame", ww);
            CreateBoxBounds("TopBar", mapFrame, -34.94f, -34.90f, 2.99f, 3.03f, -20.71f, -18.19f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("BotBar", mapFrame, -34.94f, -34.90f, 0.29f, 0.33f, -20.71f, -18.19f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("SouthBar", mapFrame, -34.94f, -34.90f, 0.33f, 2.99f, -20.71f, -20.67f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("NorthBar", mapFrame, -34.94f, -34.90f, 0.33f, 2.99f, -18.23f, -18.19f, darkWoodMatteMat, keepCollider: false);
            CreateQuad("CH_Salon1_MexicoMapMural", ww, new Vector3(-34.918f, 1.66f, -19.45f), Quaternion.Euler(0f, -90f, 0f), new Vector2(2.44f, 2.66f), mexicoMapMat);

            // Glowing yellow BAÑOS sign centered cleanly above narrowed 1.28m archway — 100% clear of South soffit beam!
            CreateBoxBounds("CH_Salon1_BanosSignBox", ww, -34.94f, -34.86f, 2.64f, 3.04f, -22.08f, -20.74f, blackMetalMat, keepCollider: false);
            CreateQuad("CH_Salon1_BanosSign", ww, new Vector3(-34.852f, 2.84f, BanosCorrMidZ), Quaternion.Euler(0f, -90f, 0f), new Vector2(1.26f, 0.34f), banosSignMat);

            // Continuous dark-wood top ledge + 5 Talavera ceramic planters with spiky green plants
            CreateBoxBounds("CH_Salon1_WestTopLedge", ww, -34.94f, -34.74f, 3.04f, 3.12f, -22.70f, -18.20f, darkWoodMatteMat, keepCollider: false);
            for (int mp = 0; mp < 5; mp++)
            {
                float mz = Mathf.Lerp(-22.25f, -18.60f, mp / 4f);
                CreateBox($"CH_Salon1_MapPot_{mp}", ww, new Vector3(-34.82f, 3.22f, mz), new Vector3(0.20f, 0.20f, 0.36f), talaveraMat, keepCollider: false);
                for (int lf = 0; lf < 4; lf++)
                {
                    var bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bush.name = $"CH_Salon1_MapPlant_{mp}_{lf}";
                    bush.transform.SetParent(ww, false);
                    bush.transform.localPosition = new Vector3(-34.82f, 3.45f, mz + (lf - 1.5f) * 0.09f);
                    bush.transform.localScale = new Vector3(0.14f, 0.26f + (lf % 2) * 0.06f, 0.14f);
                    bush.GetComponent<Renderer>().sharedMaterial = plantGreenMat;
                    UnityEngine.Object.DestroyImmediate(bush.GetComponent<Collider>());
                }
            }

            // 3D staggered golden-brown wooden cubes high on the dark navy West wall (4 rows x 6 cols, Z=-22.30..-18.55)
            const int wcRows = 4;
            const int wcCols = 6;
            for (int r = 0; r < wcRows; r++)
            {
                for (int c = 0; c < wcCols; c++)
                {
                    float cz = Mathf.Lerp(-22.30f, -18.55f, c / (float)(wcCols - 1));
                    float cy = Mathf.Lerp(3.52f, 4.30f, r / (float)(wcRows - 1));
                    int hash = (r * 19 + c * 29) % 7;
                    float depth = 0.08f + (hash % 4) * 0.045f;
                    float sz = 0.24f + ((r + c) % 2) * 0.04f;
                    Material cMat = cubeWoodMats[(r * 3 + c * 2) % cubeWoodMats.Length];
                    CreateBox($"CH_S1_WestWoodCube_{r}_{c}", ww,
                        new Vector3(-34.94f + depth * 0.5f, cy, cz),
                        new Vector3(depth, sz * 0.90f, sz * 1.45f), cMat, keepCollider: false);
                }
            }

            // 6. SOUTH WALL OF SALÓN 1 (Z=-22.80, X=-35.00..-18.15 = 16.85m, facing NORTH +Z!)
            Transform sw = CreateGroup("Salon1_SouthGalleryWall", s1);
            CreateBoxBounds("CH_S1_SouthBackWall", sw, -35.00f, -18.15f, FloorTopY, 4.55f, -22.84f, -22.80f, darkNavyMat, keepCollider: true);

            Mesh s1StoneMesh = BuildSalon1SouthStoneMesh();
            SaveOrReplaceMeshAsset(s1StoneMesh, Salon1SouthStoneMeshAssetPath);
            var s1StoneGo = new GameObject("CH_Salon1_SouthStone");
            s1StoneGo.transform.SetParent(sw, false);
            s1StoneGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Salon1SouthStoneMeshAssetPath);
            s1StoneGo.AddComponent<MeshRenderer>().sharedMaterial = stackedStoneWorldMat;

            // 3 MASSIVE WIDE CREAM PILLARS (0.58m deep, Z=-22.80..-22.22, Y=0.20..2.28) + DEEP 0.58m SOFFIT BEAM ("viga")
            // Matches Mar 2017 & Jan 2025: 3 wide recessed booth bays + 0.60m narrow niche beside BAÑOS!
            (float xMin, float xMax, bool hasExitSign, float signW, float signH)[] pillars =
            {
                (-23.87f, -23.15f, false, 0f, 0f),
                (-29.37f, -28.65f, true, 0.34f, 0.14f),
                (-34.34f, -33.78f, true, 0.26f, 0.11f),
            };
            for (int c = 0; c < pillars.Length; c++)
            {
                var p = pillars[c];
                CreateBoxBounds($"CH_S1_SouthCol_{c}", sw, p.xMin, p.xMax, FloorTopY, 2.28f, -22.80f, -22.22f, yellowUpperMat, keepCollider: true);
                CreateBoxBounds($"CH_S1_SouthColBase_N_{c}", sw, p.xMin - 0.015f, p.xMax + 0.015f, FloorTopY, 0.28f, -22.22f, -22.205f, blackMetalMat, keepCollider: false);
                CreateBoxBounds($"CH_S1_SouthColBase_W_{c}", sw, p.xMin - 0.015f, p.xMin, FloorTopY, 0.28f, -22.80f, -22.22f, blackMetalMat, keepCollider: false);
                CreateBoxBounds($"CH_S1_SouthColBase_E_{c}", sw, p.xMax, p.xMax + 0.015f, FloorTopY, 0.28f, -22.80f, -22.22f, blackMetalMat, keepCollider: false);
                if (p.hasExitSign)
                {
                    CreateQuad($"CH_S1_SouthCol_ExitSign_{c}", sw,
                        new Vector3(0.5f * (p.xMin + p.xMax), 2.12f, -22.212f),
                        Quaternion.Euler(0f, 180f, 0f), new Vector2(p.signW, p.signH), rutaEvacMat);
                }
            }
            CreateBoxBounds("CH_S1_SouthBaseboard", sw, -34.94f, -18.19f, FloorTopY, 0.28f, -22.76f, -22.745f, blackMetalMat, keepCollider: false);
            // Full 0.58m beam across the 3 booth bays & pillars; steps back cleanly to 0.20m in West 0.60m corner niche beside BAÑOS!
            CreateBoxBounds("CH_S1_SouthMidLedge", sw, -34.34f, -18.19f, 2.28f, 2.74f, -22.80f, -22.22f, yellowUpperMat, keepCollider: false);
            CreateBoxBounds("CH_S1_SouthMidLedge_WestCorner", sw, -34.94f, -34.34f, 2.28f, 2.74f, -22.80f, -22.60f, yellowUpperMat, keepCollider: false);
            CreateBoxBounds("CH_S1_SouthRoyalBlueBand", sw, -34.94f, -18.19f, 2.74f, 2.84f, -22.80f, -22.76f, royalBlueMat, keepCollider: false);

            // 9 recessed soffit downlights (3 per recessed booth bay, flush at Y=2.274, Z=-22.52) + 3 white duplex outlets
            float[] baySpotXs = { -22.25f, -20.67f, -19.10f, -27.75f, -26.26f, -24.77f, -32.95f, -31.58f, -30.20f };
            for (int i = 0; i < baySpotXs.Length; i++)
                CreateCeilingDisc(sw, $"CH_S1_SouthLedgeSpot_{i}", new Vector3(baySpotXs[i], 2.274f, -22.52f), 0.038f, warmBulbMat);
            float[] bayOutletXs = { -20.67f, -26.26f, -31.58f };
            for (int i = 0; i < bayOutletXs.Length; i++)
            {
                CreateBox($"CH_S1_SouthOutlet_{i}", sw, new Vector3(bayOutletXs[i], 1.38f, -22.752f), new Vector3(0.14f, 0.10f, 0.014f), whiteMat, keepCollider: false);
                CreateBox($"CH_S1_SouthOutletPlugA_{i}", sw, new Vector3(bayOutletXs[i] - 0.028f, 1.38f, -22.744f), new Vector3(0.024f, 0.034f, 0.008f), blackMetalMat, keepCollider: false);
                CreateBox($"CH_S1_SouthOutletPlugB_{i}", sw, new Vector3(bayOutletXs[i] + 0.028f, 1.38f, -22.744f), new Vector3(0.024f, 0.034f, 0.008f), blackMetalMat, keepCollider: false);
            }
            // Recessed downlights on the underside of South & North sculpted Venetian-plaster ceiling borders (Y=4.424)
            for (int i = 0; i < 10; i++)
                CreateCeilingDisc(sw, $"CH_S1_SouthGallerySpot_{i}", new Vector3(Mathf.Lerp(-34.30f, -18.90f, i / 9f), 4.424f, -22.52f), 0.040f, warmBulbMat);
            for (int i = 0; i < 8; i++)
                CreateCeilingDisc(sw, $"CH_S1_NorthGallerySpot_{i}", new Vector3(Mathf.Lerp(-34.10f, -19.00f, i / 7f), 4.424f, -18.42f), 0.040f, warmBulbMat);

            // Varied photorealistic UV-cropped vintage B&W materials for surrounding collage frames (zero cartoon silhouettes!)
            Material[] collageMats =
            {
                juarezHeritageMats[0],
                juarezHeritageMats[1],
                juarezHeritageMats[2],
                CreateOrGetTexMat($"{MatDir}/CH_Collage_Crop_0.mat", JuarezHeritage0TexPath, 0.20f, new Vector2(0.55f, 0.65f), UColor.white, new Vector2(0.05f, 0.22f)),
                CreateOrGetTexMat($"{MatDir}/CH_Collage_Crop_1.mat", JuarezHeritage0TexPath, 0.20f, new Vector2(0.50f, 0.72f), UColor.white, new Vector2(0.46f, 0.20f)),
                CreateOrGetTexMat($"{MatDir}/CH_Collage_Crop_2.mat", JuarezHeritage1TexPath, 0.20f, new Vector2(0.56f, 0.64f), UColor.white, new Vector2(0.02f, 0.25f)),
                CreateOrGetTexMat($"{MatDir}/CH_Collage_Crop_3.mat", JuarezHeritage1TexPath, 0.20f, new Vector2(0.52f, 0.66f), UColor.white, new Vector2(0.45f, 0.18f)),
                CreateOrGetTexMat($"{MatDir}/CH_Collage_Crop_4.mat", JuarezHeritage2TexPath, 0.20f, new Vector2(0.80f, 0.56f), UColor.white, new Vector2(0.10f, 0.36f)),
                CreateOrGetTexMat($"{MatDir}/CH_Collage_Crop_5.mat", JuarezHeritage2TexPath, 0.20f, new Vector2(0.84f, 0.52f), UColor.white, new Vector2(0.08f, 0.12f)),
            };

            // AUTHENTIC 21-FRAME SALON-STYLE B&W GALLERY (Mar 2017 & Feb 2019!)
            // West Cluster beside BAÑOS (X = -34.86 .. -30.52, 13 frames + Juan Gabriel hero = 14 frames!)
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_JuanGabriel", -34.86f, -33.76f, 2.84f, 3.98f, darkWoodMatteMat, juanGabrielMat, 0.032f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WTop_0", -34.86f, -34.34f, 4.04f, 4.40f, darkWoodMatteMat, collageMats[3], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WTop_1", -34.28f, -33.76f, 4.04f, 4.40f, darkWoodMatteMat, collageMats[6], 0.026f);
            // Col 2 (-33.68..-32.78)
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC2_0", -33.68f, -32.78f, 2.84f, 3.16f, darkWoodMatteMat, collageMats[5], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC2_1", -33.68f, -32.78f, 3.22f, 4.04f, darkWoodMatteMat, juarezHeritageMats[2], 0.028f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC2_2", -33.68f, -32.78f, 4.10f, 4.40f, darkWoodMatteMat, collageMats[4], 0.026f);
            // Col 3 (-32.70..-31.56)
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC3_0", -32.70f, -31.56f, 2.84f, 3.16f, darkWoodMatteMat, collageMats[1], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC3_1", -32.70f, -31.56f, 3.22f, 3.54f, darkWoodMatteMat, collageMats[7], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC3_2", -32.70f, -31.56f, 3.60f, 4.10f, darkWoodMatteMat, juarezHeritageMats[0], 0.028f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC3_3", -32.70f, -31.56f, 4.16f, 4.40f, darkWoodMatteMat, collageMats[8], 0.024f);
            // Col 4 (-31.48..-30.52)
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC4_0", -31.48f, -30.52f, 2.84f, 3.16f, darkWoodMatteMat, collageMats[3], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC4_1", -31.48f, -30.52f, 3.22f, 3.54f, darkWoodMatteMat, collageMats[0], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC4_2", -31.48f, -30.52f, 3.60f, 3.94f, darkWoodMatteMat, collageMats[5], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_WC4_3", -31.48f, -30.52f, 4.00f, 4.40f, darkWoodMatteMat, collageMats[2], 0.026f);

            // Centerpiece Mega-Frame: "La X" de Sebastián at night (5.60m wide x 1.56m tall!)
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_LaXCenter", -30.42f, -24.82f, 2.84f, 4.40f, darkWoodMatteMat, laXGalleryMat, 0.036f);

            // East Cluster (X = -24.72 .. -18.36, Pancho Villa hero + 7 frames!)
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_PanchoVilla", -24.72f, -22.24f, 2.86f, 3.92f, darkWoodMatteMat, panchoVillaMat, 0.032f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_ETop_0", -24.72f, -23.92f, 3.98f, 4.40f, darkWoodMatteMat, collageMats[4], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_ETop_1", -23.84f, -23.04f, 3.98f, 4.40f, darkWoodMatteMat, collageMats[8], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_ETop_2", -22.96f, -22.24f, 3.98f, 4.40f, darkWoodMatteMat, collageMats[7], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_E_Landmark", -22.14f, -20.16f, 2.86f, 3.92f, darkWoodMatteMat, juarezHeritageMats[1], 0.030f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_ETop_3", -22.14f, -21.18f, 3.98f, 4.40f, darkWoodMatteMat, collageMats[3], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_ETop_4", -21.10f, -20.16f, 3.98f, 4.40f, darkWoodMatteMat, collageMats[6], 0.026f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_EFar_0", -20.06f, -18.36f, 2.86f, 3.60f, darkWoodMatteMat, collageMats[0], 0.028f);
            BuildNorthFacingGalleryFrame(sw, "CH_S1_Gallery_EFar_1", -20.06f, -18.36f, 3.68f, 4.40f, darkWoodMatteMat, collageMats[5], 0.028f);

            // 6b. 6 RECESSED SOUTH-WALL BOOTHS (3 Bays x 2 Back-to-Back Tufted L-Booths w/ 4-Rail Dividers & Walnut Tables)
            Transform booths = CreateGroup("Salon1_SouthWallBooths", s1);
            BuildSouthBoothBay(booths, "Bay1_East", -23.15f, -18.23f, -20.69f,
                tuftedLeatherMat, smoothBlackLeatherMat, boothWoodMat, darkWoodGlossMat, blackMetalMat, chairFrameMat, menuGreenMat, tableMenuMat, napkinWhiteMat);
            BuildSouthBoothBay(booths, "Bay2_Center", -28.65f, -23.87f, -26.26f,
                tuftedLeatherMat, smoothBlackLeatherMat, boothWoodMat, darkWoodGlossMat, blackMetalMat, chairFrameMat, menuGreenMat, tableMenuMat, napkinWhiteMat);
            BuildSouthBoothBay(booths, "Bay3_West", -33.78f, -29.37f, -31.58f,
                tuftedLeatherMat, smoothBlackLeatherMat, boothWoodMat, darkWoodGlossMat, blackMetalMat, chairFrameMat, menuGreenMat, tableMenuMat, napkinWhiteMat);

            // 7. SALÓN 1 HIGH CEILING SCULPTED VENETIAN-PLASTER LOBES & 4 WOVEN BENTWOOD CHANDELIERS
            Mesh s1LobesMesh = BuildSalon1CeilingLobesMesh();
            SaveOrReplaceMeshAsset(s1LobesMesh, Salon1LobesMeshAssetPath);
            var s1LobesGo = new GameObject("CH_Salon1_CeilingLobes");
            s1LobesGo.transform.SetParent(s1, false);
            s1LobesGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Salon1LobesMeshAssetPath);
            s1LobesGo.AddComponent<MeshRenderer>().sharedMaterial = darkCeilingLobeMat;

            float[] chandXs = { -20.00f, -24.15f, -28.30f, -32.45f };
            for (int i = 0; i < chandXs.Length; i++)
                BuildSphericalPendantLamp(s1, $"CH_Salon1_Chandelier_{i}", new Vector3(chandXs[i], 3.74f, -20.48f), 4.51f, 0.44f, darkWoodGlossMat, warmBulbMat, blackMetalMat);

            // 8. SALÓN 1 FURNITURE: 11 Barra 2 barstools, 12 South booth chairs + 1 entry booth chair, 7 walnut tables + 26 matte X-back chairs + trash bin
            BuildSalon1Furniture(s1, boothWoodMat, darkWoodMatteMat, menuGreenMat, tableMenuMat, napkinWhiteMat, blackMetalMat, darkBulkheadMat);
        }

        private static void BuildSalon1Furniture(Transform s1,
            Material boothWoodMat, Material darkWoodMatteMat, Material menuGreenMat, Material tableMenuMat, Material napkinWhiteMat,
            Material blackMetalMat, Material darkBulkheadMat)
        {
            Transform furn = CreateGroup("Salon1_Furniture", s1);

            // Matte non-metallic chair/frame materials to prevent white grazing specular/Fresnel edge lines
            Material chairFrameMat = CreateOrGetColorMat($"{MatDir}/CH_ChairMatteFrame.mat", new UColor(0.11f, 0.09f, 0.08f), 0.12f, 0.0f);
            Material chairSeatMat = CreateOrGetColorMat($"{MatDir}/CH_ChairMatteSeat.mat", new UColor(0.10f, 0.10f, 0.11f), 0.16f, 0.0f);

            // A) BARRA 2 — 11 high matte X-back barstools facing North (+Z) toward bar overhang (-17.37)
            Transform stools = CreateGroup("CH_S1_Bar2Stools", furn);
            for (int i = 0; i < 11; i++)
            {
                float sx = Mathf.Lerp(-28.75f, -20.55f, i / 10f);
                BuildXBackBarstool(stools, $"CH_S1_Barstool_{i}", new Vector3(sx, FloorTopY, -17.71f), 0f,
                    darkWoodMatteMat, chairSeatMat, chairFrameMat);
            }

            // B) 12 matte X-back chairs tucked on the North side of all 6 South-wall booth tables + 1 Entry L-booth chair
            Transform boothChairs = CreateGroup("CH_S1_SouthBoothChairs", furn);
            float[] boothTableXs = { -21.87f, -19.51f, -27.44f, -25.08f, -32.76f, -30.40f };
            for (int bi = 0; bi < boothTableXs.Length; bi++)
            {
                float tx = boothTableXs[bi];
                BuildXBackDiningChair(boothChairs, $"CH_S1_BoothChair_{bi}_W", new Vector3(tx - 0.24f, FloorTopY, -21.05f), 180f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
                BuildXBackDiningChair(boothChairs, $"CH_S1_BoothChair_{bi}_E", new Vector3(tx + 0.24f, FloorTopY, -21.05f), 180f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            }
            BuildXBackDiningChair(boothChairs, "CH_S1_EntryBoothChair", new Vector3(-17.34f, FloorTopY, -16.52f), 90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);

            // C) 7 matte-base walnut pedestal tables + 26 matte X-back chairs
            Transform dining = CreateGroup("CH_S1_CenterDining", furn);
            float[] centerXs = { -20.85f, -23.15f, -25.85f, -28.35f, -31.15f };
            for (int ti = 0; ti < centerXs.Length; ti++)
            {
                float tx = centerXs[ti];
                BuildBoothPedestalTable(dining, $"S1_DiningTable_{ti}", new Vector3(tx, FloorTopY, -19.55f), 0.84f, 0.74f,
                    boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
                BuildXBackDiningChair(dining, $"S1_Chair_{ti}_N", new Vector3(tx, FloorTopY, -19.55f + 0.41f), 180f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
                BuildXBackDiningChair(dining, $"S1_Chair_{ti}_S", new Vector3(tx, FloorTopY, -19.55f - 0.41f), 0f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
                BuildXBackDiningChair(dining, $"S1_Chair_{ti}_W", new Vector3(tx - 0.47f, FloorTopY, -19.55f), 90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
                BuildXBackDiningChair(dining, $"S1_Chair_{ti}_E", new Vector3(tx + 0.47f, FloorTopY, -19.55f), -90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            }

            // East RESTO-BAR wall 4-top table (NO jukebox!)
            BuildBoothPedestalTable(dining, "S1_DiningTable_EastWall", new Vector3(-18.78f, FloorTopY, -20.22f), 0.78f, 0.72f,
                boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
            BuildXBackDiningChair(dining, "S1_Chair_EastWall_N", new Vector3(-18.78f, FloorTopY, -19.82f), 180f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            BuildXBackDiningChair(dining, "S1_Chair_EastWall_S", new Vector3(-18.78f, FloorTopY, -20.62f), 0f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            BuildXBackDiningChair(dining, "S1_Chair_EastWall_W", new Vector3(-19.22f, FloorTopY, -20.22f), 90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            BuildXBackDiningChair(dining, "S1_Chair_EastWall_E", new Vector3(-18.34f, FloorTopY, -20.22f), -90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);

            // West Mapa de México 2-top table shifted 0.20m South (clears kitchen wooden door cleanly!)
            BuildBoothPedestalTable(dining, "S1_DiningTable_WestMap", new Vector3(-34.38f, FloorTopY, -19.65f), 0.72f, 0.72f,
                boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
            BuildXBackDiningChair(dining, "S1_Chair_WestMap_N", new Vector3(-34.38f, FloorTopY, -19.24f), 180f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            BuildXBackDiningChair(dining, "S1_Chair_WestMap_S", new Vector3(-34.38f, FloorTopY, -20.06f), 0f, darkWoodMatteMat, chairSeatMat, chairFrameMat);

            // Black trash bin tucked cleanly in SW corner pocket beside BAÑOS exit (strictly South of walkway!)
            Transform bin = CreateGroup("CH_S1_BanosExitTrashBin", furn);
            bin.localPosition = new Vector3(-34.68f, FloorTopY, -22.34f);
            CreateBox("Body", bin, new Vector3(0f, 0.34f, 0f), new Vector3(0.34f, 0.68f, 0.34f), chairFrameMat, keepCollider: true);
            CreateBox("Rim", bin, new Vector3(0f, 0.695f, 0f), new Vector3(0.37f, 0.05f, 0.37f), blackMetalMat, keepCollider: false);
            CreateBox("Opening", bin, new Vector3(0f, 0.718f, 0f), new Vector3(0.28f, 0.012f, 0.28f), darkBulkheadMat, keepCollider: false);
        }

        private static void BuildSouthBoothBay(Transform parent, string name, float xMin, float xMax, float xMid,
            Material tuftedLeatherMat, Material smoothLeatherMat, Material boothWoodMat, Material capWoodMat,
            Material blackMetalMat, Material chairFrameMat, Material menuGreenMat, Material tableMenuMat, Material napkinWhiteMat)
        {
            Transform bay = CreateGroup(name, parent);

            // Continuous South-wall tufted black-leather banquette against stacked stone
            CreateBoxBounds("Backrest_South", bay, xMin + 0.02f, xMax - 0.02f, 0.46f, 1.06f, -22.76f, -22.58f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_South", bay, xMin + 0.02f, xMax - 0.02f, 0.36f, 0.48f, -22.60f, -22.08f, smoothLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_South", bay, xMin + 0.02f, xMax - 0.02f, FloorTopY, 0.36f, -22.60f, -22.14f, blackMetalMat, keepCollider: true);

            // Center double-sided walnut privacy divider + glossy cap rail
            CreateBoxBounds("Divider_Panel", bay, xMid - 0.06f, xMid + 0.06f, FloorTopY, 1.06f, -22.76f, -21.24f, boothWoodMat, keepCollider: true);
            CreateBoxBounds("Divider_Cap", bay, xMid - 0.08f, xMid + 0.08f, 1.06f, 1.10f, -22.76f, -21.22f, capWoodMat, keepCollider: false);

            // Signature 4-rail open horizontal wood/metal balustrade above center divider (Y=1.10..1.58)
            float[] postZs = { -22.46f, -21.38f };
            for (int p = 0; p < postZs.Length; p++)
                CreateBox($"Divider_Post_{p}", bay, new Vector3(xMid, 1.34f, postZs[p]), new Vector3(0.036f, 0.48f, 0.036f), blackMetalMat, keepCollider: false);
            float[] railYs = { 1.19f, 1.31f, 1.43f, 1.55f };
            for (int r = 0; r < railYs.Length; r++)
                CreateBoxBounds($"Divider_Rail_{r}", bay, xMid - 0.018f, xMid + 0.018f, railYs[r] - 0.015f, railYs[r] + 0.015f, -22.74f, -21.24f, capWoodMat, keepCollider: false);

            // Back-to-back tufted leather return benches on West & East sides of the center divider
            CreateBoxBounds("Backrest_RetW", bay, xMid - 0.20f, xMid - 0.06f, 0.46f, 1.06f, -22.58f, -21.28f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_RetW", bay, xMid - 0.68f, xMid - 0.18f, 0.36f, 0.48f, -22.10f, -21.28f, smoothLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_RetW", bay, xMid - 0.62f, xMid - 0.18f, FloorTopY, 0.36f, -22.10f, -21.32f, blackMetalMat, keepCollider: true);

            CreateBoxBounds("Backrest_RetE", bay, xMid + 0.06f, xMid + 0.20f, 0.46f, 1.06f, -22.58f, -21.28f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_RetE", bay, xMid + 0.18f, xMid + 0.68f, 0.36f, 0.48f, -22.10f, -21.28f, smoothLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_RetE", bay, xMid + 0.18f, xMid + 0.62f, FloorTopY, 0.36f, -22.10f, -21.32f, blackMetalMat, keepCollider: true);

            // Two glossy walnut pedestal tables (1 per half-bay) w/ matte pedestal, branded menu & napkin holder
            BuildBoothPedestalTable(bay, "Table_W", new Vector3(xMid - 1.18f, FloorTopY, -21.56f), 1.04f, 0.78f,
                boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
            BuildBoothPedestalTable(bay, "Table_E", new Vector3(xMid + 1.18f, FloorTopY, -21.56f), 1.04f, 0.78f,
                boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
        }

        private static void BuildBoothPedestalTable(Transform parent, string name, Vector3 basePos, float sizeX, float sizeZ,
            Material topMat, Material metalMat, Material menuGreenMat, Material napkinWhiteMat, Material tableMenuMat)
        {
            Transform tg = CreateGroup(name, parent);
            tg.localPosition = basePos;

            // Cast-iron matte 4-prong X-foot base + square central steel pedestal
            CreateBox("BaseFoot_X", tg, new Vector3(0f, 0.02f, 0f), new Vector3(Mathf.Min(sizeX, sizeZ) * 0.78f, 0.04f, 0.06f), metalMat, keepCollider: false);
            CreateBox("BaseFoot_Z", tg, new Vector3(0f, 0.02f, 0f), new Vector3(0.06f, 0.04f, Mathf.Min(sizeX, sizeZ) * 0.78f), metalMat, keepCollider: false);
            CreateBox("Pedestal", tg, new Vector3(0f, 0.28f, 0f), new Vector3(0.09f, 0.52f, 0.09f), metalMat, keepCollider: true);
            CreateBox("MountPlate", tg, new Vector3(0f, 0.53f, 0f), new Vector3(0.26f, 0.02f, 0.26f), metalMat, keepCollider: false);

            // Glossy walnut tabletop (Y=0.54..0.585 local -> 0.74..0.785 world)
            CreateBox("TableTop", tg, new Vector3(0f, 0.5625f, 0f), new Vector3(sizeX, 0.045f, sizeZ), topMat, keepCollider: true);

            // Branded upright green menu tent (front & back printed faces!)
            CreateBox("MenuTent", tg, new Vector3(-0.08f, 0.67f, -0.02f), new Vector3(0.11f, 0.17f, 0.020f), menuGreenMat, keepCollider: false);
            CreateQuad("MenuFace_Front", tg, new Vector3(-0.08f, 0.67f, -0.031f), Quaternion.identity, new Vector2(0.104f, 0.164f), tableMenuMat);
            CreateQuad("MenuFace_Back", tg, new Vector3(-0.08f, 0.67f, -0.009f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.104f, 0.164f), tableMenuMat);

            // Tabletop napkin dispenser with crisp white paper stack
            Transform nap = CreateGroup("NapkinHolder", tg);
            nap.localPosition = new Vector3(0.075f, 0.585f, 0.03f);
            CreateBox("Base", nap, new Vector3(0f, 0.006f, 0f), new Vector3(0.095f, 0.012f, 0.068f), metalMat, keepCollider: false);
            CreateBox("SideF", nap, new Vector3(0f, 0.062f, -0.029f), new Vector3(0.095f, 0.112f, 0.010f), metalMat, keepCollider: false);
            CreateBox("SideB", nap, new Vector3(0f, 0.062f, 0.029f), new Vector3(0.095f, 0.112f, 0.010f), metalMat, keepCollider: false);
            CreateBox("Napkins", nap, new Vector3(0f, 0.064f, 0f), new Vector3(0.088f, 0.104f, 0.044f), napkinWhiteMat, keepCollider: false);

            // Small glass/silver salt shaker beside menu tent & napkin dispenser
            var shakerBody = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shakerBody.name = "SaltShaker_Body";
            shakerBody.transform.SetParent(tg, false);
            shakerBody.transform.localPosition = new Vector3(-0.02f, 0.618f, 0.09f);
            shakerBody.transform.localScale = new Vector3(0.036f, 0.032f, 0.036f);
            shakerBody.GetComponent<Renderer>().sharedMaterial = napkinWhiteMat;
            UnityEngine.Object.DestroyImmediate(shakerBody.GetComponent<Collider>());
            var shakerCap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shakerCap.name = "SaltShaker_Cap";
            shakerCap.transform.SetParent(tg, false);
            shakerCap.transform.localPosition = new Vector3(-0.02f, 0.654f, 0.09f);
            shakerCap.transform.localScale = new Vector3(0.038f, 0.008f, 0.038f);
            shakerCap.GetComponent<Renderer>().sharedMaterial = metalMat;
            UnityEngine.Object.DestroyImmediate(shakerCap.GetComponent<Collider>());
        }

        // =========================================================================
        // SALÓN 2 CEILING DECORATION & COMPLETE FURNITURE
        //   - Ceiling: 2 woven bentwood chandeliers, 6 recessed pin-spots, 2 corner PA speakers,
        //     2 return-air diffusers, 1 ceiling-mounted projector pointing South (NO South screen!)
        //   - Barra 1: 7 high X-back barstools
        //   - North Alcove: 2 back-to-back tufted L-booths w/ 3-rail divider & walnut tables
        //   - East "LOBBY" Wall: 3 authentic booths (Sep 2023) + SE corner pedestal accent
        //   - Center Dining Floor: 4 walnut 4-top tables + 16 X-back chairs
        // =========================================================================
        private static void BuildSalon2CeilingAndFurniture(Transform hall,
            Material tuftedLeatherMat, Material smoothLeatherMat, Material boothWoodMat,
            Material darkWoodMatteMat, Material capWoodMat, Material blackMetalMat,
            Material aluminumMat, Material whiteMat, Material warmBulbMat,
            Material menuGreenMat, Material tableMenuMat, Material napkinWhiteMat, Material darkBulkheadMat)
        {
            Transform s2 = CreateGroup("Salon2_CeilingAndFurniture", hall);

            // --- 1. CEILING DETAILS ---
            BuildSphericalPendantLamp(s2, "CH_S2_Chandelier_0", new Vector3(-45.55f, 3.74f, -24.25f), 4.51f, 0.44f, capWoodMat, warmBulbMat, blackMetalMat);
            BuildSphericalPendantLamp(s2, "CH_S2_Chandelier_1", new Vector3(-45.55f, 3.74f, -26.85f), 4.51f, 0.44f, capWoodMat, warmBulbMat, blackMetalMat);

            float[] spotXs = { -47.00f, -44.10f };
            float[] spotZs = { -23.70f, -25.55f, -27.40f };
            for (int xi = 0; xi < spotXs.Length; xi++)
                for (int zi = 0; zi < spotZs.Length; zi++)
                    CreateCeilingDisc(s2, $"CH_S2_CeilSpot_{xi}_{zi}", new Vector3(spotXs[xi], 4.502f, spotZs[zi]), 0.042f, warmBulbMat);

            // 2 Corner PA Speakers angled slightly downward toward center floor
            (string nm, Vector3 pos, Quaternion rot)[] speakers =
            {
                ("CH_S2_Speaker_NW", new Vector3(-48.62f, 4.18f, -22.42f), Quaternion.Euler(24f, 138f, 0f)),
                ("CH_S2_Speaker_SW", new Vector3(-49.00f, 4.18f, -28.42f), Quaternion.Euler(24f, 42f, 0f)),
            };
            foreach (var sp in speakers)
            {
                Transform sg = CreateGroup(sp.nm, s2);
                sg.localPosition = sp.pos;
                sg.localRotation = sp.rot;
                CreateBox("Cabinet", sg, Vector3.zero, new Vector3(0.30f, 0.46f, 0.26f), darkBulkheadMat, keepCollider: false);
                CreateBox("Grille", sg, new Vector3(0f, 0f, 0.132f), new Vector3(0.26f, 0.40f, 0.012f), blackMetalMat, keepCollider: false);
                CreateBox("Bracket", sg, new Vector3(0f, 0.26f, -0.06f), new Vector3(0.06f, 0.16f, 0.06f), blackMetalMat, keepCollider: false);
            }

            // 2 Ceiling Return-Air Diffusers along North ceiling border
            float[] diffXs = { -47.10f, -44.30f };
            for (int i = 0; i < diffXs.Length; i++)
            {
                CreateBox($"CH_S2_AirDiffuserFrame_{i}", s2, new Vector3(diffXs[i], 4.502f, -22.45f), new Vector3(0.62f, 0.016f, 0.34f), whiteMat, keepCollider: false);
                for (int sl = 0; sl < 4; sl++)
                {
                    float dz = Mathf.Lerp(-22.56f, -22.34f, sl / 3f);
                    CreateBox($"CH_S2_AirDiffuserSlot_{i}_{sl}", s2, new Vector3(diffXs[i], 4.492f, dz), new Vector3(0.54f, 0.010f, 0.018f), darkBulkheadMat, keepCollider: false);
                }
            }

            // Subtle Ceiling-Mounted Projector pointing South (-Z) toward the blank Azucenas wall (NO monitor/TV added!)
            Transform proj = CreateGroup("CH_S2_CeilingProjector", s2);
            proj.localPosition = new Vector3(-46.20f, 4.26f, -23.40f);
            CreateBox("MountPole", proj, new Vector3(0f, 0.16f, 0f), new Vector3(0.04f, 0.18f, 0.04f), blackMetalMat, keepCollider: false);
            CreateBox("MountPlate", proj, new Vector3(0f, 0.245f, 0f), new Vector3(0.16f, 0.015f, 0.16f), blackMetalMat, keepCollider: false);
            CreateBox("Body", proj, new Vector3(0f, 0f, 0f), new Vector3(0.32f, 0.12f, 0.26f), whiteMat, keepCollider: false);
            CreateBox("LensRing", proj, new Vector3(0f, 0f, -0.135f), new Vector3(0.09f, 0.07f, 0.02f), blackMetalMat, keepCollider: false);
            var lens = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lens.name = "LensGlass";
            lens.transform.SetParent(proj, false);
            lens.transform.localPosition = new Vector3(0f, 0f, -0.146f);
            lens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            lens.transform.localScale = new Vector3(0.056f, 0.012f, 0.056f);
            lens.GetComponent<Renderer>().sharedMaterial = aluminumMat;
            UnityEngine.Object.DestroyImmediate(lens.GetComponent<Collider>());

            // Matte non-metallic chair materials to eliminate grazing-angle white specular/Fresnel edge lines
            Material chairFrameMat = CreateOrGetColorMat($"{MatDir}/CH_ChairMatteFrame.mat", new UColor(0.11f, 0.09f, 0.08f), 0.12f, 0.0f);
            Material chairSeatMat = CreateOrGetColorMat($"{MatDir}/CH_ChairMatteSeat.mat", new UColor(0.10f, 0.10f, 0.11f), 0.16f, 0.0f);

            // --- 2. BARRA 1 — 7 HIGH X-BACK BARSTOOLS (X = -49.14, facing West -X) ---
            Transform stools = CreateGroup("CH_S2_Bar1Stools", s2);
            for (int i = 0; i < 7; i++)
            {
                float sz = Mathf.Lerp(-27.95f, -23.33f, i / 6f);
                BuildXBackBarstool(stools, $"CH_S2_Barstool_{i}", new Vector3(-49.14f, FloorTopY, sz), -90f,
                    darkWoodMatteMat, chairSeatMat, chairFrameMat);
            }

            // --- 3. NORTH ALCOVE — 2 BACK-TO-BACK TUFTED L-BOOTHS (Dec 2021 & Sep 2026) ---
            Transform nBooths = CreateGroup("CH_S2_NorthAlcoveBooths", s2);
            CreateBoxBounds("Backrest_North", nBooths, -48.14f, -43.82f, 0.46f, 1.06f, -22.27f, -22.11f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_North", nBooths, -48.14f, -43.82f, 0.36f, 0.48f, -22.77f, -22.25f, smoothLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_North", nBooths, -48.14f, -43.82f, FloorTopY, 0.36f, -22.71f, -22.25f, blackMetalMat, keepCollider: true);

            // Center double-sided walnut privacy divider + 3-rail horizontal balustrade
            CreateBoxBounds("Divider_Panel", nBooths, -46.04f, -45.92f, FloorTopY, 1.06f, -23.56f, -22.11f, boothWoodMat, keepCollider: true);
            CreateBoxBounds("Divider_Cap", nBooths, -46.06f, -45.90f, 1.06f, 1.10f, -23.58f, -22.11f, capWoodMat, keepCollider: false);
            float[] nbPostZs = { -23.42f, -22.36f };
            for (int p = 0; p < nbPostZs.Length; p++)
                CreateBox($"Divider_Post_{p}", nBooths, new Vector3(-45.98f, 1.32f, nbPostZs[p]), new Vector3(0.036f, 0.44f, 0.036f), blackMetalMat, keepCollider: false);
            float[] nbRailYs = { 1.18f, 1.32f, 1.46f };
            for (int r = 0; r < nbRailYs.Length; r++)
                CreateBoxBounds($"Divider_Rail_{r}", nBooths, -45.998f, -45.962f, nbRailYs[r] - 0.015f, nbRailYs[r] + 0.015f, -23.54f, -22.13f, capWoodMat, keepCollider: false);

            // Back-to-back tufted return benches
            CreateBoxBounds("Backrest_RetW", nBooths, -46.18f, -46.04f, 0.46f, 1.06f, -23.52f, -22.27f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_RetW", nBooths, -46.66f, -46.16f, 0.36f, 0.48f, -23.52f, -22.75f, smoothLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_RetW", nBooths, -46.60f, -46.16f, FloorTopY, 0.36f, -23.48f, -22.75f, blackMetalMat, keepCollider: true);

            CreateBoxBounds("Backrest_RetE", nBooths, -45.92f, -45.78f, 0.46f, 1.06f, -23.52f, -22.27f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_RetE", nBooths, -45.80f, -45.30f, 0.36f, 0.48f, -23.52f, -22.75f, smoothLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_RetE", nBooths, -45.80f, -45.36f, FloorTopY, 0.36f, -23.48f, -22.75f, blackMetalMat, keepCollider: true);

            // 2 glossy walnut booth tables + tucked X-back chairs on South edge (matte pedestals & branded menus!)
            BuildBoothPedestalTable(nBooths, "NorthBooth_Table_W", new Vector3(-47.14f, FloorTopY, -23.18f), 0.96f, 0.74f,
                boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
            BuildBoothPedestalTable(nBooths, "NorthBooth_Table_E", new Vector3(-44.82f, FloorTopY, -23.18f), 0.96f, 0.74f,
                boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
            BuildXBackDiningChair(nBooths, "NorthBooth_Chair_W0", new Vector3(-47.34f, FloorTopY, -23.62f), 0f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            BuildXBackDiningChair(nBooths, "NorthBooth_Chair_W1", new Vector3(-46.92f, FloorTopY, -23.62f), 0f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            BuildXBackDiningChair(nBooths, "NorthBooth_Chair_E0", new Vector3(-45.04f, FloorTopY, -23.62f), 0f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            BuildXBackDiningChair(nBooths, "NorthBooth_Chair_E1", new Vector3(-44.62f, FloorTopY, -23.62f), 0f, darkWoodMatteMat, chairSeatMat, chairFrameMat);

            // --- 4. EAST "LOBBY" WALL — 3 AUTHENTIC BOOTHS + SE CORNER PEDESTAL (Sep 2023) ---
            Transform eBooths = CreateGroup("CH_S2_EastBooths", s2);

            // A) North Booth (left of center cream pillar, Z = -25.56 .. -23.18)
            CreateBoxBounds("NorthEnd_Panel", eBooths, -42.34f, -41.66f, FloorTopY, 1.06f, -23.24f, -23.16f, boothWoodMat, keepCollider: true);
            CreateBoxBounds("NorthEnd_Cap", eBooths, -42.36f, -41.66f, 1.06f, 1.10f, -23.26f, -23.14f, capWoodMat, keepCollider: false);
            CreateBoxBounds("Backrest_EastN", eBooths, -41.82f, -41.66f, 0.46f, 1.06f, -25.56f, -23.24f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_EastN", eBooths, -42.32f, -41.80f, 0.36f, 0.48f, -25.56f, -23.24f, smoothLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_EastN", eBooths, -42.26f, -41.80f, FloorTopY, 0.36f, -25.56f, -23.24f, blackMetalMat, keepCollider: true);
            BuildBoothPedestalTable(eBooths, "EastBooth_Table_N", new Vector3(-42.58f, FloorTopY, -24.40f), 0.72f, 1.04f,
                boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
            BuildXBackDiningChair(eBooths, "EastBooth_Chair_N0", new Vector3(-43.00f, FloorTopY, -24.68f), 90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            BuildXBackDiningChair(eBooths, "EastBooth_Chair_N1", new Vector3(-43.00f, FloorTopY, -24.12f), 90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);

            // B) Center & South Booth Pair (right of center cream pillar, Z = -28.02 .. -25.92 — keeps 0.90m clear exit aisle to 175 Azucenas!)
            CreateBoxBounds("Backrest_EastS", eBooths, -41.82f, -41.66f, 0.46f, 1.06f, -28.02f, -25.92f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_EastS", eBooths, -42.32f, -41.80f, 0.36f, 0.48f, -28.02f, -25.92f, smoothLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_EastS", eBooths, -42.26f, -41.80f, FloorTopY, 0.36f, -28.02f, -25.92f, blackMetalMat, keepCollider: true);

            // Walnut divider + 3-rail balustrade at Z = -26.96
            CreateBoxBounds("Divider_S_Panel", eBooths, -42.92f, -41.66f, FloorTopY, 1.06f, -27.02f, -26.90f, boothWoodMat, keepCollider: true);
            CreateBoxBounds("Divider_S_Cap", eBooths, -42.94f, -41.66f, 1.06f, 1.10f, -27.04f, -26.88f, capWoodMat, keepCollider: false);
            float[] ebPostXs = { -42.80f, -41.88f };
            for (int p = 0; p < ebPostXs.Length; p++)
                CreateBox($"Divider_S_Post_{p}", eBooths, new Vector3(ebPostXs[p], 1.32f, -26.96f), new Vector3(0.036f, 0.44f, 0.036f), blackMetalMat, keepCollider: false);
            for (int r = 0; r < nbRailYs.Length; r++)
                CreateBoxBounds($"Divider_S_Rail_{r}", eBooths, -42.90f, -41.68f, nbRailYs[r] - 0.015f, nbRailYs[r] + 0.015f, -26.978f, -26.942f, capWoodMat, keepCollider: false);

            // Back-to-back tufted return benches facing North & South
            CreateBoxBounds("Backrest_EastRetN", eBooths, -42.88f, -41.82f, 0.46f, 1.06f, -26.90f, -26.76f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_EastRetN", eBooths, -42.88f, -42.30f, 0.36f, 0.48f, -26.78f, -26.32f, smoothLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_EastRetN", eBooths, -42.84f, -42.30f, FloorTopY, 0.36f, -26.78f, -26.36f, blackMetalMat, keepCollider: true);

            CreateBoxBounds("Backrest_EastRetS", eBooths, -42.88f, -41.82f, 0.46f, 1.06f, -27.16f, -27.02f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_EastRetS", eBooths, -42.88f, -42.30f, 0.36f, 0.48f, -27.60f, -27.14f, smoothLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_EastRetS", eBooths, -42.84f, -42.30f, FloorTopY, 0.36f, -27.56f, -27.14f, blackMetalMat, keepCollider: true);

            BuildBoothPedestalTable(eBooths, "EastBooth_Table_Mid", new Vector3(-42.58f, FloorTopY, -26.38f), 0.72f, 0.72f,
                boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
            BuildBoothPedestalTable(eBooths, "EastBooth_Table_S", new Vector3(-42.58f, FloorTopY, -27.54f), 0.72f, 0.72f,
                boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
            BuildXBackDiningChair(eBooths, "EastBooth_Chair_Mid0", new Vector3(-43.00f, FloorTopY, -26.38f), 90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            BuildXBackDiningChair(eBooths, "EastBooth_Chair_S0", new Vector3(-43.00f, FloorTopY, -27.54f), 90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);

            // C) SE Corner Pedestal Stand + Stylized Dark-Bronze Decorative Accent (Sep 2023 far right)
            Transform ped = CreateGroup("CH_S2_CornerPedestal", eBooths);
            CreateBoxBounds("Base", ped, -42.20f, -41.66f, FloorTopY, 1.04f, -28.54f, -28.20f, darkWoodMatteMat, keepCollider: true);
            CreateBoxBounds("TopCap", ped, -42.22f, -41.66f, 1.04f, 1.08f, -28.54f, -28.18f, capWoodMat, keepCollider: false);
            var scBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            scBase.name = "AccentBase";
            scBase.transform.SetParent(ped, false);
            scBase.transform.localPosition = new Vector3(-41.93f, 1.12f, -28.37f);
            scBase.transform.localScale = new Vector3(0.22f, 0.04f, 0.22f);
            scBase.GetComponent<Renderer>().sharedMaterial = blackMetalMat;
            UnityEngine.Object.DestroyImmediate(scBase.GetComponent<Collider>());
            var scTorso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            scTorso.name = "AccentSilhouette";
            scTorso.transform.SetParent(ped, false);
            scTorso.transform.localPosition = new Vector3(-41.93f, 1.40f, -28.37f);
            scTorso.transform.localScale = new Vector3(0.16f, 0.24f, 0.14f);
            scTorso.GetComponent<Renderer>().sharedMaterial = capWoodMat;
            UnityEngine.Object.DestroyImmediate(scTorso.GetComponent<Collider>());
            var scTop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            scTop.name = "AccentHat";
            scTop.transform.SetParent(ped, false);
            scTop.transform.localPosition = new Vector3(-41.93f, 1.68f, -28.37f);
            scTop.transform.localScale = new Vector3(0.28f, 0.028f, 0.28f);
            scTop.GetComponent<Renderer>().sharedMaterial = capWoodMat;
            UnityEngine.Object.DestroyImmediate(scTop.GetComponent<Collider>());

            // --- 5. CENTER DINING FLOOR — 4 WALNUT 4-TOP TABLES + 16 X-BACK CHAIRS ---
            Transform dining = CreateGroup("CH_S2_CenterDining", s2);
            (float x, float z)[] tablePos =
            {
                (-47.25f, -25.25f),
                (-47.25f, -27.30f),
                (-44.75f, -25.25f),
                (-44.75f, -27.30f),
            };
            for (int ti = 0; ti < tablePos.Length; ti++)
            {
                var tp = tablePos[ti];
                BuildBoothPedestalTable(dining, $"S2_DiningTable_{ti}", new Vector3(tp.x, FloorTopY, tp.z), 0.86f, 0.74f,
                    boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);
                BuildXBackDiningChair(dining, $"S2_Chair_{ti}_N", new Vector3(tp.x, FloorTopY, tp.z + 0.42f), 180f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
                BuildXBackDiningChair(dining, $"S2_Chair_{ti}_S", new Vector3(tp.x, FloorTopY, tp.z - 0.42f), 0f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
                BuildXBackDiningChair(dining, $"S2_Chair_{ti}_W", new Vector3(tp.x - 0.48f, FloorTopY, tp.z), 90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
                BuildXBackDiningChair(dining, $"S2_Chair_{ti}_E", new Vector3(tp.x + 0.48f, FloorTopY, tp.z), -90f, darkWoodMatteMat, chairSeatMat, chairFrameMat);
            }
        }

        private static void BuildXBackDiningChair(Transform parent, string name, Vector3 basePos, float yawDeg,
            Material woodMat, Material seatMat, Material metalMat)
        {
            Transform cg = CreateGroup(name, parent);
            cg.localPosition = basePos;
            cg.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Non-overlapping joints & matte finish (zero grazing specular or Z-fighting!)
            float lx = 0.175f, lz = 0.175f;

            // Seat cushion (strictly in front of back stiles: rear edge -0.1575 < -0.158) + inner apron strictly between legs
            CreateBox("Seat", cg, new Vector3(0f, 0.47f, 0.025f), new Vector3(0.42f, 0.04f, 0.365f), seatMat, keepCollider: false);
            CreateBox("SeatApron", cg, new Vector3(0f, 0.43f, 0f), new Vector3(0.314f, 0.04f, 0.314f), woodMat, keepCollider: false);

            // 4 slender legs stopping cleanly beneath Seat / BackTopRail
            CreateBox("Leg_FL", cg, new Vector3(-lx, 0.205f, lz), new Vector3(0.032f, 0.41f, 0.032f), metalMat, keepCollider: false);
            CreateBox("Leg_FR", cg, new Vector3(lx, 0.205f, lz), new Vector3(0.032f, 0.41f, 0.032f), metalMat, keepCollider: false);
            CreateBox("Leg_BL", cg, new Vector3(-lx, 0.43f, -lz), new Vector3(0.034f, 0.86f, 0.034f), metalMat, keepCollider: false);
            CreateBox("Leg_BR", cg, new Vector3(lx, 0.43f, -lz), new Vector3(0.034f, 0.86f, 0.034f), metalMat, keepCollider: false);

            // Stretchers strictly between inner leg faces
            CreateBox("Str_L", cg, new Vector3(-lx, 0.16f, 0f), new Vector3(0.022f, 0.022f, 0.312f), metalMat, keepCollider: false);
            CreateBox("Str_R", cg, new Vector3(lx, 0.16f, 0f), new Vector3(0.022f, 0.022f, 0.312f), metalMat, keepCollider: false);
            CreateBox("Str_F", cg, new Vector3(0f, 0.16f, lz), new Vector3(0.312f, 0.022f, 0.022f), metalMat, keepCollider: false);
            CreateBox("Str_B", cg, new Vector3(0f, 0.16f, -lz), new Vector3(0.312f, 0.022f, 0.022f), metalMat, keepCollider: false);

            // Backrest top rail resting cleanly ON TOP of back legs + back-to-back non-intersecting "X" bars
            CreateBox("BackTopRail", cg, new Vector3(0f, 0.888f, -lz), new Vector3(0.384f, 0.056f, 0.034f), woodMat, keepCollider: false);
            var x1 = CreateBox("BackX_1", cg, new Vector3(0f, 0.675f, -lz + 0.006f), new Vector3(0.40f, 0.024f, 0.011f), metalMat, keepCollider: false);
            x1.transform.localRotation = Quaternion.Euler(0f, 0f, 43f);
            var x2 = CreateBox("BackX_2", cg, new Vector3(0f, 0.675f, -lz - 0.006f), new Vector3(0.40f, 0.024f, 0.011f), metalMat, keepCollider: false);
            x2.transform.localRotation = Quaternion.Euler(0f, 0f, -43f);
        }

        private static void BuildXBackBarstool(Transform parent, string name, Vector3 basePos, float yawDeg,
            Material woodMat, Material seatMat, Material metalMat)
        {
            Transform sg = CreateGroup(name, parent);
            sg.localPosition = basePos;
            sg.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Compact seat+base collider strictly within X=-49.32..-48.96 so stools feel solid without snagging
            var col = sg.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.37f, 0f);
            col.size = new Vector3(0.36f, 0.74f, 0.36f);

            float lx = 0.165f, lz = 0.165f;

            // Seat cushion (rear edge -0.1485 < -0.149) + inner apron strictly between legs
            CreateBox("Seat", sg, new Vector3(0f, 0.74f, 0.024f), new Vector3(0.40f, 0.04f, 0.345f), seatMat, keepCollider: false);
            CreateBox("SeatApron", sg, new Vector3(0f, 0.70f, 0f), new Vector3(0.296f, 0.04f, 0.296f), woodMat, keepCollider: false);

            // 4 tall slender matte legs stopping cleanly beneath Seat / BackTopRail
            CreateBox("Leg_FL", sg, new Vector3(-lx, 0.34f, lz), new Vector3(0.030f, 0.68f, 0.030f), metalMat, keepCollider: false);
            CreateBox("Leg_FR", sg, new Vector3(lx, 0.34f, lz), new Vector3(0.030f, 0.68f, 0.030f), metalMat, keepCollider: false);
            CreateBox("Leg_BL", sg, new Vector3(-lx, 0.54f, -lz), new Vector3(0.032f, 1.08f, 0.032f), metalMat, keepCollider: false);
            CreateBox("Leg_BR", sg, new Vector3(lx, 0.54f, -lz), new Vector3(0.032f, 1.08f, 0.032f), metalMat, keepCollider: false);

            // Horizontal footrest ring strictly between inner leg faces at Y=0.28 local
            CreateBox("Footrest_L", sg, new Vector3(-lx, 0.28f, 0f), new Vector3(0.022f, 0.022f, 0.294f), metalMat, keepCollider: false);
            CreateBox("Footrest_R", sg, new Vector3(lx, 0.28f, 0f), new Vector3(0.022f, 0.022f, 0.294f), metalMat, keepCollider: false);
            CreateBox("Footrest_F", sg, new Vector3(0f, 0.28f, lz), new Vector3(0.294f, 0.022f, 0.022f), metalMat, keepCollider: false);
            CreateBox("Footrest_B", sg, new Vector3(0f, 0.28f, -lz), new Vector3(0.294f, 0.022f, 0.022f), metalMat, keepCollider: false);

            // Backrest top rail resting cleanly ON TOP of back legs + back-to-back non-intersecting "X" bars
            CreateBox("BackTopRail", sg, new Vector3(0f, 1.106f, -lz), new Vector3(0.362f, 0.052f, 0.032f), woodMat, keepCollider: false);
            var x1 = CreateBox("BackX_1", sg, new Vector3(0f, 0.92f, -lz + 0.006f), new Vector3(0.37f, 0.022f, 0.011f), metalMat, keepCollider: false);
            x1.transform.localRotation = Quaternion.Euler(0f, 0f, 43f);
            var x2 = CreateBox("BackX_2", sg, new Vector3(0f, 0.92f, -lz - 0.006f), new Vector3(0.37f, 0.022f, 0.011f), metalMat, keepCollider: false);
            x2.transform.localRotation = Quaternion.Euler(0f, 0f, -43f);
        }

        private static void BuildNorthFacingGalleryFrame(Transform parent, string name, float xMin, float xMax, float yMin, float yMax, Material frameMat, Material photoMat, float border = 0.032f)
        {
            const float zWall = -22.80f;
            const float thick = 0.042f;
            Transform fg = CreateGroup(name, parent);
            CreateBoxBounds("TopBar", fg, xMin, xMax, yMax - border, yMax, zWall, zWall + thick, frameMat, keepCollider: false);
            CreateBoxBounds("BotBar", fg, xMin, xMax, yMin, yMin + border, zWall, zWall + thick, frameMat, keepCollider: false);
            CreateBoxBounds("WestBar", fg, xMin, xMin + border, yMin + border, yMax - border, zWall, zWall + thick, frameMat, keepCollider: false);
            CreateBoxBounds("EastBar", fg, xMax - border, xMax, yMin + border, yMax - border, zWall, zWall + thick, frameMat, keepCollider: false);
            CreateQuad("Photo", fg, new Vector3(0.5f * (xMin + xMax), 0.5f * (yMin + yMax), zWall + 0.022f), Quaternion.Euler(0f, 180f, 0f),
                new Vector2((xMax - xMin) - border * 2f, (yMax - yMin) - border * 2f), photoMat);
        }

        private static float Bar2CanopySouthZ(float t) => -17.23f + 0.10f * Mathf.Sin(t * Mathf.PI * 2.0f - 0.35f);

        private static Mesh BuildBar2CurvedCanopyMesh()
        {
            const int segs = 40;
            const float xMin = -29.25f;
            const float xMax = -19.75f;
            const float zNorth = -15.50f;
            const float yBot = 2.95f;
            const float yTop = 3.09f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(a.x * 0.25f, a.z * 0.25f));
                uvs.Add(new Vector2(b.x * 0.25f, b.z * 0.25f));
                uvs.Add(new Vector2(c.x * 0.25f, c.z * 0.25f));
                uvs.Add(new Vector2(d.x * 0.25f, d.z * 0.25f));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            for (int s = 0; s < segs; s++)
            {
                float t0 = s / (float)segs;
                float t1 = (s + 1) / (float)segs;
                float x0 = Mathf.Lerp(xMin, xMax, t0);
                float x1 = Mathf.Lerp(xMin, xMax, t1);
                float zS0 = Bar2CanopySouthZ(t0), zS1 = Bar2CanopySouthZ(t1);

                // Underside (-Y normal)
                AddQuad(new Vector3(x0, yBot, zNorth), new Vector3(x0, yBot, zS0), new Vector3(x1, yBot, zS1), new Vector3(x1, yBot, zNorth));
                // Topside (+Y normal)
                AddQuad(new Vector3(x0, yTop, zNorth), new Vector3(x1, yTop, zNorth), new Vector3(x1, yTop, zS1), new Vector3(x0, yTop, zS0));
                // South curved fascia (-Z normal)
                AddQuad(new Vector3(x0, yBot, zS0), new Vector3(x0, yTop, zS0), new Vector3(x1, yTop, zS1), new Vector3(x1, yBot, zS1));
            }
            // West (-X) & East (+X) end caps
            AddQuad(new Vector3(xMin, yBot, zNorth), new Vector3(xMin, yTop, zNorth), new Vector3(xMin, yTop, Bar2CanopySouthZ(0f)), new Vector3(xMin, yBot, Bar2CanopySouthZ(0f)));
            AddQuad(new Vector3(xMax, yBot, Bar2CanopySouthZ(1f)), new Vector3(xMax, yTop, Bar2CanopySouthZ(1f)), new Vector3(xMax, yTop, zNorth), new Vector3(xMax, yBot, zNorth));

            var mesh = new Mesh { name = "CH_Bar2_CurvedCanopy" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSalon1SouthStoneMesh()
        {
            const float zBack = -22.80f;
            const float zFront = -22.76f;
            const float uvX = 0.52f;
            const float uvY = 0.65f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddWorldUvQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            // Full stacked stone span facing North (+Z), butts cleanly at X=-34.94 and meets 2.28m soffit beam!
            AddWorldUvQuad(
                new Vector3(-18.19f, FloorTopY, zFront), new Vector3(-18.19f, 2.28f, zFront),
                new Vector3(-34.94f, 2.28f, zFront), new Vector3(-34.94f, FloorTopY, zFront),
                new Vector2(-18.19f * uvX, FloorTopY * uvY), new Vector2(-18.19f * uvX, 2.28f * uvY),
                new Vector2(-34.94f * uvX, 2.28f * uvY), new Vector2(-34.94f * uvX, FloorTopY * uvY));
            // Top cap (+Y)
            AddWorldUvQuad(
                new Vector3(-18.19f, 2.28f, zFront), new Vector3(-18.19f, 2.28f, zBack),
                new Vector3(-34.94f, 2.28f, zBack), new Vector3(-34.94f, 2.28f, zFront),
                new Vector2(0f, 0f), new Vector2(0f, 0.04f), new Vector2(10f, 0.04f), new Vector2(10f, 0f));

            var mesh = new Mesh { name = "CH_Salon1_SouthStoneMesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSalon1CeilingLobesMesh()
        {
            const int segs = 120;
            const float xStart = -34.94f;
            const float xEnd = -18.19f;
            const float zSouth = -22.80f;
            const float zNorth = -18.15f;
            const float yBot = 4.43f;
            const float yTop = 4.51f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(a.x * 0.22f, a.z * 0.22f));
                uvs.Add(new Vector2(b.x * 0.22f, b.z * 0.22f));
                uvs.Add(new Vector2(c.x * 0.22f, c.z * 0.22f));
                uvs.Add(new Vector2(d.x * 0.22f, d.z * 0.22f));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            // Continuous undulating Venetian-plaster scalloped soffit:
            // Wide cream bays (0.36m border) centered on chandeliers X = -32.45, -28.30, -24.15, -20.00
            // curving gracefully inward (1.08m lobes) between bays!
            float ScallopDepth(float x)
            {
                float phase = ((x + 32.45f) / 4.15f) * Mathf.PI * 2f;
                return 0.72f - 0.36f * Mathf.Cos(phase);
            }

            for (int s = 0; s < segs; s++)
            {
                float x0 = Mathf.Lerp(xStart, xEnd, s / (float)segs);
                float x1 = Mathf.Lerp(xStart, xEnd, (s + 1) / (float)segs);
                float d0 = ScallopDepth(x0);
                float d1 = ScallopDepth(x1);

                // South border
                float zS0 = zSouth + d0;
                float zS1 = zSouth + d1;
                AddQuad(new Vector3(x0, yBot, zSouth), new Vector3(x1, yBot, zSouth), new Vector3(x1, yBot, zS1), new Vector3(x0, yBot, zS0));
                AddQuad(new Vector3(x1, yBot, zS1), new Vector3(x1, yTop, zS1), new Vector3(x0, yTop, zS0), new Vector3(x0, yBot, zS0));

                // North border
                float zN0 = zNorth - d0;
                float zN1 = zNorth - d1;
                AddQuad(new Vector3(x0, yBot, zN0), new Vector3(x1, yBot, zN1), new Vector3(x1, yBot, zNorth), new Vector3(x0, yBot, zNorth));
                AddQuad(new Vector3(x0, yBot, zN0), new Vector3(x0, yTop, zN0), new Vector3(x1, yTop, zN1), new Vector3(x1, yBot, zN1));
            }

            var mesh = new Mesh { name = "CH_Salon1_CeilingLobes" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildWovenChandelierGlobeMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddBoxQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(0f, 1f));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            Vector3 SpherePt(float latRad, float lonRad, float r)
            {
                float cl = Mathf.Cos(latRad);
                return new Vector3(Mathf.Cos(lonRad) * cl * r, Mathf.Sin(latRad) * r, Mathf.Sin(lonRad) * cl * r);
            }

            void AddCurvedBand(float lat0, float lat1, float lon0, float lon1, float rIn, float rOut, int segs)
            {
                for (int s = 0; s < segs; s++)
                {
                    float a0 = Mathf.Lerp(lon0, lon1, s / (float)segs);
                    float a1 = Mathf.Lerp(lon0, lon1, (s + 1) / (float)segs);
                    Vector3 o00 = SpherePt(lat0, a0, rOut);
                    Vector3 o10 = SpherePt(lat0, a1, rOut);
                    Vector3 o11 = SpherePt(lat1, a1, rOut);
                    Vector3 o01 = SpherePt(lat1, a0, rOut);
                    Vector3 i00 = SpherePt(lat0, a0, rIn);
                    Vector3 i10 = SpherePt(lat0, a1, rIn);
                    Vector3 i11 = SpherePt(lat1, a1, rIn);
                    Vector3 i01 = SpherePt(lat1, a0, rIn);
                    // Outer face, Inner face, Top face, Bottom face
                    AddBoxQuad(o00, o01, o11, o10);
                    AddBoxQuad(i10, i11, i01, i00);
                    AddBoxQuad(o01, i01, i11, o11);
                    AddBoxQuad(i00, o00, o10, i10);
                }
            }

            // 7 staggered latitude rows of curved overlapping bentwood slats (hand-woven basket sphere!)
            float[] latDegs = { -56f, -38f, -20f, 0f, 20f, 38f, 56f };
            const int slatsPerRow = 14;
            float dLon = (Mathf.PI * 2f) / slatsPerRow;
            float halfBandLat = 5.4f * Mathf.Deg2Rad;
            for (int r = 0; r < latDegs.Length; r++)
            {
                float lat = latDegs[r] * Mathf.Deg2Rad;
                float stagger = (r % 2 == 1) ? dLon * 0.5f : 0f;
                for (int s = 0; s < slatsPerRow; s++)
                {
                    float lon0 = stagger + s * dLon + dLon * 0.08f;
                    float lon1 = stagger + (s + 1) * dLon - dLon * 0.08f;
                    float rShift = (s % 2 == 0) ? 0.012f : -0.012f;
                    AddCurvedBand(lat - halfBandLat, lat + halfBandLat, lon0, lon1, 0.94f + rShift, 1.00f + rShift, 3);
                }
            }

            // 12 smooth curved meridian ribs binding the woven slats into a crisp globe
            const int ribs = 12;
            const int ribSegs = 12;
            float halfRibLon = 2.6f * Mathf.Deg2Rad;
            for (int m = 0; m < ribs; m++)
            {
                float lon = (m / (float)ribs) * Mathf.PI * 2f;
                float lon0 = lon - halfRibLon;
                float lon1 = lon + halfRibLon;
                for (int s = 0; s < ribSegs; s++)
                {
                    float lat0 = Mathf.Lerp(-64f, 66f, s / (float)ribSegs) * Mathf.Deg2Rad;
                    float lat1 = Mathf.Lerp(-64f, 66f, (s + 1) / (float)ribSegs) * Mathf.Deg2Rad;
                    Vector3 o00 = SpherePt(lat0, lon0, 0.975f);
                    Vector3 o10 = SpherePt(lat0, lon1, 0.975f);
                    Vector3 o11 = SpherePt(lat1, lon1, 0.975f);
                    Vector3 o01 = SpherePt(lat1, lon0, 0.975f);
                    Vector3 i00 = SpherePt(lat0, lon0, 0.92f);
                    Vector3 i10 = SpherePt(lat0, lon1, 0.92f);
                    Vector3 i11 = SpherePt(lat1, lon1, 0.92f);
                    Vector3 i01 = SpherePt(lat1, lon0, 0.92f);
                    AddBoxQuad(o00, o01, o11, o10);
                    AddBoxQuad(i10, i11, i01, i00);
                    AddBoxQuad(i00, i01, o01, o00);
                    AddBoxQuad(o10, o11, i11, i10);
                }
            }

            var mesh = new Mesh { name = "CH_WovenChandelierShade" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildLiquorBottle(Transform parent, string name, Vector3 basePos, float totalH,
            Material bodyMat, Material labelMat, Material capMat)
        {
            Transform bg = CreateGroup(name, parent);
            bg.localPosition = basePos;

            float bodyH = totalH * 0.62f;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.transform.SetParent(bg, false);
            body.transform.localPosition = new Vector3(0f, bodyH * 0.5f, 0f);
            body.transform.localScale = new Vector3(0.056f, bodyH * 0.5f, 0.056f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

            float labelH = totalH * 0.24f;
            var label = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            label.name = "Label";
            label.transform.SetParent(bg, false);
            label.transform.localPosition = new Vector3(0f, totalH * 0.36f, 0f);
            label.transform.localScale = new Vector3(0.058f, labelH * 0.5f, 0.058f);
            label.GetComponent<Renderer>().sharedMaterial = labelMat;
            UnityEngine.Object.DestroyImmediate(label.GetComponent<Collider>());

            float shH = totalH * 0.14f;
            var shoulder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shoulder.name = "Shoulder";
            shoulder.transform.SetParent(bg, false);
            shoulder.transform.localPosition = new Vector3(0f, bodyH + shH * 0.5f, 0f);
            shoulder.transform.localScale = new Vector3(0.036f, shH * 0.5f, 0.036f);
            shoulder.GetComponent<Renderer>().sharedMaterial = bodyMat;
            UnityEngine.Object.DestroyImmediate(shoulder.GetComponent<Collider>());

            float neckH = totalH * 0.20f;
            var neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            neck.name = "Neck";
            neck.transform.SetParent(bg, false);
            neck.transform.localPosition = new Vector3(0f, bodyH + shH + neckH * 0.5f, 0f);
            neck.transform.localScale = new Vector3(0.020f, neckH * 0.5f, 0.020f);
            neck.GetComponent<Renderer>().sharedMaterial = bodyMat;
            UnityEngine.Object.DestroyImmediate(neck.GetComponent<Collider>());

            float capH = totalH * 0.045f;
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "Cap";
            cap.transform.SetParent(bg, false);
            cap.transform.localPosition = new Vector3(0f, bodyH + shH + neckH + capH * 0.5f, 0f);
            cap.transform.localScale = new Vector3(0.022f, capH * 0.5f, 0.022f);
            cap.GetComponent<Renderer>().sharedMaterial = capMat;
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        private static void GenerateTvAndMenuTextures()
        {
            var sfC = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            var sfL = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center
            };

            // 1. Live Soccer Broadcast (1024x576)
            using (var bmp = new Bitmap(1024, 576, PixelFormat.Format24bppRgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                // Night stadium sky & tiered stands
                using (var sky = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, 1024, 210), GColor.FromArgb(14, 20, 38), GColor.FromArgb(30, 42, 68), 90f))
                    g.FillRectangle(sky, 0, 0, 1024, 210);
                // Tiered crowd dots
                for (int r = 0; r < 6; r++)
                {
                    int cy = 112 + r * 14;
                    using (var rowBrush = new SolidBrush(GColor.FromArgb(24 + r * 4, 30 + r * 4, 46 + r * 5)))
                        g.FillRectangle(rowBrush, 0, cy, 1024, 10);
                    for (int c = 0; c < 48; c++)
                    {
                        int px = (c * 23 + r * 11) % 1024;
                        int lum = 70 + ((c * 37 + r * 19) % 110);
                        using (var dot = new SolidBrush(GColor.FromArgb(lum, lum - 8, lum - 16)))
                            g.FillEllipse(dot, px, cy + 2, 5, 5);
                    }
                }
                // Stadium floodlight halos
                int[] floodXs = { 160, 420, 680, 900 };
                foreach (int fx in floodXs)
                {
                    using (var halo = new SolidBrush(GColor.FromArgb(46, 255, 248, 214)))
                        g.FillEllipse(halo, fx - 54, 10, 108, 66);
                    using (var bulb = new SolidBrush(GColor.FromArgb(255, 252, 232)))
                        g.FillEllipse(bulb, fx - 14, 30, 28, 16);
                }
                // Lush striped green pitch
                for (int st = 0; st < 12; st++)
                {
                    using (var pBrush = new SolidBrush(st % 2 == 0 ? GColor.FromArgb(34, 128, 52) : GColor.FromArgb(28, 110, 44)))
                        g.FillRectangle(pBrush, st * 86, 198, 86, 330);
                }
                using (var linePen = new Pen(GColor.FromArgb(228, 242, 228), 4f))
                {
                    g.DrawRectangle(linePen, 38, 214, 948, 294);
                    g.DrawLine(linePen, 512, 214, 512, 508);
                    g.DrawEllipse(linePen, 434, 292, 156, 140);
                    g.DrawRectangle(linePen, 38, 286, 142, 150);
                    g.DrawRectangle(linePen, 844, 286, 142, 150);
                }
                // Small player markers + ball
                (int x, int y, bool home)[] players =
                {
                    (220, 320, true), (310, 410, true), (450, 355, true), (570, 280, true), (690, 390, true),
                    (360, 290, false), (480, 430, false), (610, 350, false), (740, 310, false), (820, 370, false),
                };
                foreach (var pl in players)
                {
                    using (var sh = new SolidBrush(GColor.FromArgb(90, 0, 0, 0)))
                        g.FillEllipse(sh, pl.x - 9, pl.y + 4, 18, 9);
                    using (var j = new SolidBrush(pl.home ? GColor.FromArgb(40, 190, 88) : GColor.FromArgb(30, 96, 196)))
                        g.FillEllipse(j, pl.x - 10, pl.y - 10, 20, 20);
                }
                using (var ball = new SolidBrush(GColor.White))
                    g.FillEllipse(ball, 540, 360, 12, 12);
                // Top-left scoreboard bug
                using (var sbBg = new SolidBrush(GColor.FromArgb(228, 16, 22, 34)))
                    g.FillRectangle(sbBg, 28, 24, 388, 52);
                using (var liveBg = new SolidBrush(GColor.FromArgb(204, 28, 36)))
                    g.FillRectangle(liveBg, 28, 24, 86, 52);
                using (var fLive = new GFont("Impact", 26f, GFontStyle.Bold, GraphicsUnit.Pixel))
                using (var fScore = new GFont("Impact", 28f, GFontStyle.Bold, GraphicsUnit.Pixel))
                using (var white = new SolidBrush(GColor.White))
                using (var gold = new SolidBrush(GColor.FromArgb(255, 212, 68)))
                {
                    g.DrawString("LIVE", fLive, white, new RectangleF(28, 24, 86, 52), sfC);
                    g.DrawString("JUA  2 - 1  MTY", fScore, white, new RectangleF(122, 24, 222, 52), sfC);
                    g.DrawString("74'", fLive, gold, new RectangleF(346, 24, 62, 52), sfC);
                }
                // Bottom ticker bar
                using (var tkBg = new SolidBrush(GColor.FromArgb(14, 26, 52)))
                    g.FillRectangle(tkBg, 0, 528, 1024, 48);
                using (var tkAccent = new SolidBrush(GColor.FromArgb(236, 178, 34)))
                    g.FillRectangle(tkAccent, 0, 524, 1024, 4);
                using (var fTk = new GFont("Arial", 20f, GFontStyle.Bold, GraphicsUnit.Pixel))
                using (var white = new SolidBrush(GColor.FromArgb(242, 246, 250)))
                    g.DrawString("FUTBOL EN VIVO  •  JORNADA 12  •  DISFRUTA EN LA ESQUINA DE CHIHUAS", fTk, white, new RectangleF(24, 528, 976, 48), sfC);
                bmp.Save(TvSportsHdTexPath, ImageFormat.Png);
            }

            // 2. Live Concert / Music Broadcast (1024x576)
            using (var bmp = new Bitmap(1024, 576, PixelFormat.Format24bppRgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var bg = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, 1024, 576), GColor.FromArgb(22, 10, 42), GColor.FromArgb(8, 6, 18), 90f))
                    g.FillRectangle(bg, 0, 0, 1024, 576);
                // Sweeping spotlight cones from upper trusses
                PointF[][] cones =
                {
                    new[] { new PointF(140, 0), new PointF(20, 576), new PointF(340, 576) },
                    new[] { new PointF(512, 0), new PointF(310, 576), new PointF(714, 576) },
                    new[] { new PointF(884, 0), new PointF(684, 576), new PointF(1004, 576) },
                };
                GColor[] coneCols =
                {
                    GColor.FromArgb(72, 236, 48, 224),
                    GColor.FromArgb(68, 255, 196, 42),
                    GColor.FromArgb(72, 34, 210, 255),
                };
                for (int ci = 0; ci < cones.Length; ci++)
                {
                    using (var cb = new SolidBrush(coneCols[ci]))
                        g.FillPolygon(cb, cones[ci]);
                }
                // Stage truss bar + fixture dots
                using (var truss = new SolidBrush(GColor.FromArgb(18, 16, 26)))
                    g.FillRectangle(truss, 0, 0, 1024, 24);
                for (int bi = 0; bi < 10; bi++)
                {
                    using (var lb = new SolidBrush(bi % 3 == 0 ? GColor.FromArgb(255, 92, 246) : (bi % 3 == 1 ? GColor.FromArgb(255, 224, 96) : GColor.FromArgb(80, 236, 255))))
                        g.FillEllipse(lb, 64 + bi * 98, 14, 22, 14);
                }
                // 24-band glowing equalizer bars across lower third
                int[] heights = { 82, 142, 196, 134, 246, 290, 212, 164, 274, 326, 252, 184, 264, 312, 238, 152, 224, 286, 198, 140, 216, 174, 118, 86 };
                for (int ei = 0; ei < 24; ei++)
                {
                    int bx = 56 + ei * 38;
                    int bh = heights[ei];
                    int segs = bh / 20;
                    for (int s = 0; s < segs; s++)
                    {
                        float t = s / 16f;
                        int rr = Mathf.RoundToInt(Mathf.Lerp(232f, 255f, t));
                        int gg = Mathf.RoundToInt(Mathf.Lerp(42f, 218f, t));
                        int bb = Mathf.RoundToInt(Mathf.Lerp(226f, 64f, t));
                        using (var sb = new SolidBrush(GColor.FromArgb(228, rr, gg, bb)))
                            g.FillRectangle(sb, bx, 488 - s * 20, 28, 14);
                    }
                }
                // Sleek bottom-left music chyron
                using (var chBg = new SolidBrush(GColor.FromArgb(224, 16, 10, 28)))
                    g.FillRectangle(chBg, 32, 502, 560, 50);
                using (var chBar = new SolidBrush(GColor.FromArgb(236, 52, 228)))
                    g.FillRectangle(chBar, 32, 502, 10, 50);
                using (var fCh = new GFont("Impact", 26f, GFontStyle.Bold, GraphicsUnit.Pixel))
                using (var white = new SolidBrush(GColor.White))
                    g.DrawString("CHIHUAS LIVE  •  ROCK & CUMBIA", fCh, white, new RectangleF(56, 502, 524, 50), sfL);
                bmp.Save(TvMusicHdTexPath, ImageFormat.Png);
            }

            // 3. Branded La Esquina de Chihuas Promo Screen (1024x576)
            using (var bmp = new Bitmap(1024, 576, PixelFormat.Format24bppRgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var bg = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, 1024, 576), GColor.FromArgb(46, 28, 16), GColor.FromArgb(18, 10, 8), 90f))
                    g.FillRectangle(bg, 0, 0, 1024, 576);
                using (var goldPen = new Pen(GColor.FromArgb(234, 182, 58), 6f))
                    g.DrawRectangle(goldPen, 24, 24, 976, 528);
                using (var goldThin = new Pen(GColor.FromArgb(164, 122, 38), 2f))
                    g.DrawRectangle(goldThin, 36, 36, 952, 504);
                using (var fTitle = new GFont("Impact", 54f, GFontStyle.Bold))
                using (var fSub = new GFont("Arial", 22f, GFontStyle.Bold))
                using (var gold = new SolidBrush(GColor.FromArgb(248, 200, 68)))
                using (var cream = new SolidBrush(GColor.FromArgb(246, 236, 212)))
                {
                    g.DrawString("LA ESQUINA DE CHIHUAS", fTitle, gold, new RectangleF(48, 66, 928, 86), sfC);
                    g.DrawString("RESTO-BAR  •  CD. JUÁREZ, CHIH.", fSub, cream, new RectangleF(48, 152, 928, 42), sfC);
                }
                using (var rule = new SolidBrush(GColor.FromArgb(234, 182, 58)))
                    g.FillRectangle(rule, 160, 208, 704, 4);
                // 3 Crisp promo tiles
                string[] tileLines1 = { "TARROS", "ALITAS &", "HAMBURGUESAS" };
                string[] tileLines2 = { "BIEN FRÍOS", "BONELESS", "& CORTES" };
                for (int ti = 0; ti < 3; ti++)
                {
                    int tx = 66 + ti * 310;
                    using (var tBg = new SolidBrush(GColor.FromArgb(62, 38, 20)))
                        g.FillRectangle(tBg, tx, 250, 272, 236);
                    using (var tBorder = new Pen(GColor.FromArgb(234, 182, 58), 3f))
                        g.DrawRectangle(tBorder, tx, 250, 272, 236);
                    using (var tAccent = new SolidBrush(GColor.FromArgb(234, 182, 58)))
                        g.FillRectangle(tAccent, tx + 24, 290, 224, 6);
                    using (var fTile = new GFont("Impact", ti == 2 ? 30f : 36f, GFontStyle.Bold, GraphicsUnit.Pixel))
                    using (var cream = new SolidBrush(GColor.FromArgb(250, 240, 218)))
                    using (var gold = new SolidBrush(GColor.FromArgb(248, 200, 68)))
                    {
                        g.DrawString(tileLines1[ti], fTile, gold, new RectangleF(tx + 10, 316, 252, 62), sfC);
                        g.DrawString(tileLines2[ti], fTile, cream, new RectangleF(tx + 10, 376, 252, 62), sfC);
                    }
                }
                bmp.Save(TvPromoHdTexPath, ImageFormat.Png);
            }

            // 4. Branded Table Menu Card (512x768)
            using (var bmp = new Bitmap(512, 768, PixelFormat.Format24bppRgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(24, 52, 32));
                using (var goldPen = new Pen(GColor.FromArgb(218, 174, 66), 10f))
                    g.DrawRectangle(goldPen, 20, 20, 472, 728);
                using (var thinPen = new Pen(GColor.FromArgb(182, 146, 56), 3f))
                    g.DrawRectangle(thinPen, 38, 38, 436, 692);
                using (var fEmblem = new GFont("Impact", 32f, GFontStyle.Bold))
                using (var fMenu = new GFont("Impact", 74f, GFontStyle.Bold))
                using (var fSec = new GFont("Impact", 34f, GFontStyle.Bold))
                using (var gold = new SolidBrush(GColor.FromArgb(236, 192, 74)))
                using (var cream = new SolidBrush(GColor.FromArgb(244, 234, 206)))
                {
                    g.DrawString("LA ESQUINA DE", fEmblem, cream, new RectangleF(48, 66, 416, 50), sfC);
                    g.DrawString("CHIHUAS", fEmblem, gold, new RectangleF(48, 128, 416, 54), sfC);
                    g.FillRectangle(gold, 108, 192, 296, 5);
                    g.DrawString("MENÚ", fMenu, gold, new RectangleF(48, 224, 416, 108), sfC);
                    g.FillRectangle(gold, 108, 344, 296, 5);
                    string[] secs = { "BEBIDAS", "BOTANAS", "PLATILLOS" };
                    for (int si = 0; si < secs.Length; si++)
                    {
                        int sy = 398 + si * 96;
                        g.DrawString(secs[si], fSec, cream, new RectangleF(48, sy, 416, 50), sfC);
                        g.FillRectangle(gold, 152, sy + 52, 208, 3);
                    }
                }
                bmp.Save(TableMenuTexPath, ImageFormat.Png);
            }
        }

        private static void GenerateSalon1Textures()
        {
            // 0. Seamless warm Venetian plaster texture for sculpted ceiling soffit lobes (512x512)
            using (var bmp = new Bitmap(512, 512, PixelFormat.Format24bppRgb))
            {
                for (int y = 0; y < 512; y++)
                {
                    float fy = (y / 512f) * Mathf.PI * 2f;
                    for (int x = 0; x < 512; x++)
                    {
                        float fx = (x / 512f) * Mathf.PI * 2f;
                        float n =
                            0.45f * Mathf.Sin(fx * 2f + 0.4f) * Mathf.Cos(fy * 2f - 0.2f) +
                            0.30f * Mathf.Sin(fx * 5f - fy * 3f) +
                            0.25f * Mathf.Cos(fx * 9f + fy * 7f + 1.1f);
                        float t = Mathf.Clamp01(0.5f + n * 0.26f);
                        int r = Mathf.RoundToInt(Mathf.Lerp(92f, 128f, t));
                        int g = Mathf.RoundToInt(Mathf.Lerp(70f, 100f, t));
                        int b = Mathf.RoundToInt(Mathf.Lerp(48f, 70f, t));
                        bmp.SetPixel(x, y, GColor.FromArgb(r, g, b));
                    }
                }
                bmp.Save(VenetianPlasterTexPath, ImageFormat.Png);
            }

            // 0b. Seamless diamond-tufted black leather upholstery texture (512x512, 8x8 button grid)
            using (var bmp = new Bitmap(512, 512, PixelFormat.Format24bppRgb))
            {
                const int cells = 6;
                float cell = 512f / cells;
                for (int y = 0; y < 512; y++)
                {
                    for (int x = 0; x < 512; x++)
                    {
                        float u = (x + y * 0.5f) / cell;
                        float v = (x - y * 0.5f) / cell;
                        float fu = u - Mathf.Floor(u) - 0.5f;
                        float fv = v - Mathf.Floor(v) - 0.5f;
                        // Soft pillow puffiness inside diamond + sharp crease seams
                        float puff = Mathf.Clamp01(1f - (Mathf.Abs(fu) * 1.4f + Mathf.Abs(fv) * 1.4f));
                        float crease = Mathf.Clamp01(Mathf.Min(Mathf.Abs(Mathf.Abs(fu) - 0.5f), Mathf.Abs(Mathf.Abs(fv) - 0.5f)) * 18f);
                        // Recessed button dimple at each diamond intersection
                        float dx = Mathf.Abs(Mathf.Abs(fu) - 0.5f);
                        float dy = Mathf.Abs(Mathf.Abs(fv) - 0.5f);
                        float bDist = Mathf.Sqrt(dx * dx + dy * dy);
                        float btn = bDist < 0.09f ? 0.35f : (bDist < 0.16f ? 0.65f + (bDist - 0.09f) * 5f : 1f);
                        float grain = 0.03f * Mathf.Sin(x * 1.7f) * Mathf.Cos(y * 1.9f);
                        float shade = Mathf.Clamp01((0.36f + puff * 0.42f + grain) * (0.55f + 0.45f * crease) * btn);
                        int r = Mathf.RoundToInt(Mathf.Lerp(12f, 48f, shade));
                        int g = Mathf.RoundToInt(Mathf.Lerp(12f, 46f, shade));
                        int b = Mathf.RoundToInt(Mathf.Lerp(14f, 49f, shade));
                        bmp.SetPixel(x, y, GColor.FromArgb(r, g, b));
                    }
                }
                bmp.Save(TuftedLeatherTexPath, ImageFormat.Png);
            }

            // 0c. Seamless dark-walnut horizontal plank wood grain texture (512x512)
            using (var bmp = new Bitmap(512, 512, PixelFormat.Format24bppRgb))
            {
                const int planks = 6;
                float ph = 512f / planks;
                for (int y = 0; y < 512; y++)
                {
                    int plankIdx = Mathf.FloorToInt(y / ph);
                    float py = (y % ph) / ph;
                    float seam = (py < 0.035f || py > 0.965f) ? 0.58f : 1f;
                    float plankTone = 0.86f + ((plankIdx * 37) % 5) * 0.06f;
                    for (int x = 0; x < 512; x++)
                    {
                        float fx = (x / 512f) * Mathf.PI * 2f;
                        float fy = (y / 512f) * Mathf.PI * 2f;
                        float grain =
                            0.50f * Mathf.Sin(fy * 28f + plankIdx * 1.7f + Mathf.Sin(fx * 2f + plankIdx) * 1.8f) +
                            0.30f * Mathf.Sin(fy * 64f + fx * 3f) +
                            0.20f * Mathf.Cos(fx * 6f - plankIdx * 2.1f);
                        float t = Mathf.Clamp01((0.52f + grain * 0.22f) * plankTone) * seam;
                        int r = Mathf.RoundToInt(Mathf.Lerp(42f, 108f, t));
                        int g = Mathf.RoundToInt(Mathf.Lerp(24f, 64f, t));
                        int b = Mathf.RoundToInt(Mathf.Lerp(12f, 34f, t));
                        bmp.SetPixel(x, y, GColor.FromArgb(r, g, b));
                    }
                }
                bmp.Save(BoothWoodTexPath, ImageFormat.Png);
            }
            // 1. RUTA DE EVACUACIÓN green/white arrow plaque (512x192, crisp unclipped!)
            using (var bmp = new Bitmap(512, 192))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(20, 128, 58));
                using (var border = new Pen(GColor.FromArgb(244, 250, 244), 10f))
                    g.DrawRectangle(border, 12, 12, 488, 168);
                // Bold right-pointing evacuation arrow
                using (var white = new SolidBrush(GColor.FromArgb(246, 252, 246)))
                {
                    g.FillRectangle(white, 344, 78, 72, 36);
                    g.FillPolygon(white, new[] { new PointF(406, 48), new PointF(468, 96), new PointF(406, 144) });
                }
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var fTop = new GFont("Impact", 26f, GFontStyle.Bold))
                using (var fBot = new GFont("Impact", 28f, GFontStyle.Bold))
                using (var white = new SolidBrush(GColor.FromArgb(246, 252, 246)))
                {
                    g.DrawString("RUTA DE", fTop, white, new RectangleF(32, 38, 298, 56), sf);
                    g.DrawString("EVACUACIÓN", fBot, white, new RectangleF(32, 92, 298, 62), sf);
                }
                bmp.Save(RutaEvacTexPath, ImageFormat.Png);
            }

            // 2. Electric-blue neon State of Chihuahua outline (512x512, alpha transparent!)
            using (var bmp = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(0, 0, 0, 0));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                PointF[] chih =
                {
                    new PointF(146, 70), new PointF(286, 70), new PointF(344, 140),
                    new PointF(392, 224), new PointF(414, 306), new PointF(368, 376),
                    new PointF(296, 422), new PointF(206, 434), new PointF(142, 378),
                    new PointF(98, 298), new PointF(112, 206), new PointF(146, 134),
                };
                (float width, GColor col)[] passes =
                {
                    (40f, GColor.FromArgb(28, 36, 152, 255)),
                    (24f, GColor.FromArgb(72, 64, 184, 255)),
                    (12f, GColor.FromArgb(156, 118, 212, 255)),
                    (6f, GColor.FromArgb(255, 214, 244, 255)),
                };
                foreach (var p in passes)
                {
                    using (var pen = new Pen(p.col, p.width) { LineJoin = LineJoin.Round })
                        g.DrawPolygon(pen, chih);
                }
                bmp.Save(ChihuahuaNeonTexPath, ImageFormat.Png);
            }
        }

        // =========================================================================
        // AV. BENITO JUÁREZ ENTRY PASILLO (X=-15.45..-12.00, Z=-18.55..-16.90)
        // + INNER STACKED-STONE ALCOVE WITH PUERTA NEGRA DOBLE & 1.54m L-BOOTH POCKET
        //   (X=-17.85..-15.45, Z=-18.55..-15.46)
        // + 4.25m EAST YELLOW WALL "LA ESQUINA DE CHIHUAS · RESTO-BAR" (X=-17.85)
        // Exact match to user croquis, Mar 2017, Apr 2022 & Mar 2024 video!
        // ZERO tables, chairs, booths, waiting benches, or trash cans!
        // =========================================================================
        private static void BuildEastEntryAlcoveAndLogoWall(Transform hall, Material creamPlasterMat, Material darkNavyMat,
            Material stackedStoneWorldMat, Material steppedBrickMat, Material yellowUpperMat,
            Material yellowLowerMat, Material yellowSeamMat, Material darkWoodMatteMat, Material darkWoodGlossMat,
            Material darkBulkheadMat, Material blackMetalMat, Material aluminumMat, Material whiteMat,
            Material warmBulbMat, Material magentaLedMat, Material tvMusicMat, Material exit413SignMat,
            Material extintorPlaqueMat, Material thermostatLcdMat, Material galleryBw0Mat, Material fireRedMat,
            Material westRestoCutoutMat, Material westRestoHaloMat,
            Material tuftedLeatherMat, Material smoothBlackLeatherMat, Material boothWoodMat,
            Material menuGreenMat, Material tableMenuMat, Material napkinWhiteMat, Material plantGreenMat, Material talaveraMat, Material chairFrameMat)
        {
            Transform bay = CreateGroup("EastJuarez_EntryAlcove", hall);

            // Entry Pasillo connecting Av. Juárez double glass doors (X=-12.00) -> Puerta Negra Doble (X=-15.45)
            // Runs between Grupo Billemex (Z=-18.55) and México Mágico's front barista chase (Z=-16.90)!
            CreateBoxBounds("CH_EntryPasillo_SouthWall", bay, -15.45f, -12.00f, FloorTopY, 2.95f, -18.59f, -18.55f, creamPlasterMat, keepCollider: true);
            CreateBoxBounds("CH_EntryPasillo_NorthWall", bay, -15.45f, -12.00f, FloorTopY, 2.95f, -16.94f, -16.90f, creamPlasterMat, keepCollider: true);
            CreateBoxBounds("CH_EntryPasillo_Baseboard_S", bay, -15.45f, -12.00f, FloorTopY, 0.28f, -18.55f, -18.535f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_EntryPasillo_Baseboard_N", bay, -15.45f, -12.82f, FloorTopY, 0.28f, -16.955f, -16.94f, blackMetalMat, keepCollider: false);
            // Interior warm-plaster transom backing & south door return jamb sealing the X=-12.00 door frame to ceiling & walls
            CreateBoxBounds("CH_EntryPasillo_EastHeaderBack", bay, -12.02f, -12.00f, 2.34f, 2.95f, -18.55f, -16.94f, creamPlasterMat, keepCollider: false);
            CreateBoxBounds("CH_EntryPasillo_SouthJamb", bay, -12.04f, -12.00f, FloorTopY, 2.34f, -18.55f, -18.45f, creamPlasterMat, keepCollider: false);
            CreateCeilingDisc(bay, "CH_EntryPasillo_Spot_0", new Vector3(-12.65f, 2.942f, -17.725f), 0.045f, warmBulbMat);
            CreateCeilingDisc(bay, "CH_EntryPasillo_Spot_1", new Vector3(-13.75f, 2.942f, -17.725f), 0.045f, warmBulbMat);
            CreateCeilingDisc(bay, "CH_EntryPasillo_Spot_2", new Vector3(-14.85f, 2.942f, -17.725f), 0.045f, warmBulbMat);

            // Inner 3.09m-wide stacked-stone entrance portal backing at X=-15.45:
            //   - South doorway (Puerta Negra Doble): Z=-18.46..-17.00 (1.46m clear), Y=0.20..2.35
            //   - North uninterrupted stacked-stone L-booth pocket: Z=-17.00..-15.46 (1.54m wide!), Y=0.20..3.10
            CreateBoxBounds("CH_Entry_StoneBack_S", bay, -15.45f, -15.37f, FloorTopY, 3.18f, -18.55f, -18.46f, darkNavyMat, keepCollider: true);
            CreateBoxBounds("CH_Entry_StoneBack_N", bay, -15.45f, -15.37f, FloorTopY, 3.18f, -17.00f, -15.46f, darkNavyMat, keepCollider: true);
            CreateBoxBounds("CH_Entry_StoneBack_Header", bay, -15.45f, -15.37f, 2.35f, 3.18f, -18.46f, -17.00f, darkNavyMat, keepCollider: true);

            // World-UV stacked-stone cladding facing West (-X) across entire 3.09m width
            Mesh stoneMesh = BuildEntryStackedStoneMesh();
            SaveOrReplaceMeshAsset(stoneMesh, EntryStoneMeshAssetPath);
            var stoneGo = new GameObject("CH_Entry_StackedStone");
            stoneGo.transform.SetParent(bay, false);
            stoneGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(EntryStoneMeshAssetPath);
            stoneGo.AddComponent<MeshRenderer>().sharedMaterial = stackedStoneWorldMat;

            // Puerta Negra Doble: dark-wood frame + clean continuous aluminum door track (ZERO z-fighting!) + glowing green EXIT plaque
            CreateBoxBounds("CH_Entry_DoorFrameS", bay, -15.51f, -15.35f, FloorTopY, 2.35f, -18.50f, -18.45f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("CH_Entry_DoorFrameN", bay, -15.51f, -15.35f, FloorTopY, 2.35f, -17.01f, -16.96f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("CH_Entry_TransomHeader", bay, -15.51f, -15.35f, 2.29f, 2.36f, -18.48f, -16.98f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_Entry_TransomTrack", bay, -15.512f, -15.35f, 2.275f, 2.290f, -18.48f, -16.98f, aluminumMat, keepCollider: false);
            CreateQuad("CH_Entry_ExitSign", bay, new Vector3(-15.496f, 2.50f, -17.73f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.42f, 0.19f), exit413SignMat);

            // Slatted dark-wood Puerta Negra Doble leaves swung cleanly open East into the Pasillo (clear 1.40m walkway!)
            // Scheduled 1 min offset vs outer glass door (12:59 open / 02:01 close) so Esteban is hidden inside when closed.
            var blackDoorS = new GameObject("CH_Entry_BlackDoorLeaf_S_Pivot");
            blackDoorS.transform.SetParent(bay, false);
            blackDoorS.transform.localPosition = new Vector3(-15.45f, FloorTopY, -18.46f);
            blackDoorS.transform.localRotation = Quaternion.Euler(0f, 88f, 0f); // local +Z swings East (+X) along South pasillo wall
            var blackDoorSPanel = CreateBox("CH_Entry_BlackDoorLeaf_S_Panel", blackDoorS.transform, new Vector3(0f, 1.04f, 0.36f), new Vector3(0.045f, 2.08f, 0.72f), darkWoodMatteMat, keepCollider: true);
            CreateBox("CH_Entry_BlackDoorLeaf_S_Handle", blackDoorS.transform, new Vector3(-0.04f, 0.96f, 0.62f), new Vector3(0.035f, 0.18f, 0.035f), aluminumMat, keepCollider: false);
            AttachChihuasInnerBlackDoorSchedule(blackDoorS, 88.0f, blackDoorSPanel.GetComponent<Collider>());

            var blackDoorN = new GameObject("CH_Entry_BlackDoorLeaf_N_Pivot");
            blackDoorN.transform.SetParent(bay, false);
            blackDoorN.transform.localPosition = new Vector3(-15.45f, FloorTopY, -17.00f);
            blackDoorN.transform.localRotation = Quaternion.Euler(0f, -88f, 0f); // local -Z swings East (+X) along North pasillo wall
            var blackDoorNPanel = CreateBox("CH_Entry_BlackDoorLeaf_N_Panel", blackDoorN.transform, new Vector3(0f, 1.04f, -0.36f), new Vector3(0.045f, 2.08f, 0.72f), darkWoodMatteMat, keepCollider: true);
            CreateBox("CH_Entry_BlackDoorLeaf_N_Handle", blackDoorN.transform, new Vector3(-0.04f, 0.96f, -0.62f), new Vector3(0.035f, 0.18f, 0.035f), aluminumMat, keepCollider: false);
            AttachChihuasInnerBlackDoorSchedule(blackDoorN, -88.0f, blackDoorNPanel.GetComponent<Collider>());

            // Subtle black welcome mat inside Puerta Negra Doble (X=-16.25..-15.55, Z=-18.36..-17.10)
            CreateBoxBounds("CH_Entry_FloorMat", bay, -16.25f, -15.55f, 0.202f, 0.214f, -18.36f, -17.10f, blackMetalMat, keepCollider: false);

            // South wall of alcove (Z=-18.55): projecting yellow SALIENTE (X=-16.12..-15.45, Z=-18.55..-18.38)
            CreateBoxBounds("CH_Entry_SouthSaliente", bay, -16.12f, -15.45f, FloorTopY, 3.10f, -18.55f, -18.38f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_Entry_SalienteBaseboard_N", bay, -16.12f, -15.45f, FloorTopY, 0.28f, -18.38f, -18.365f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_Entry_SalienteBaseboard_W", bay, -16.135f, -16.12f, FloorTopY, 0.28f, -18.55f, -18.38f, blackMetalMat, keepCollider: false);

            // West face of yellow saliente (X=-16.12, facing West -X): red fire extinguisher + bracket + plaque + thermostat + switches + lamp
            var ext = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ext.name = "CH_Entry_FireExtinguisher";
            ext.transform.SetParent(bay, false);
            ext.transform.localPosition = new Vector3(-16.20f, 1.05f, -18.465f);
            ext.transform.localScale = new Vector3(0.13f, 0.23f, 0.13f);
            ext.GetComponent<Renderer>().sharedMaterial = fireRedMat;
            UnityEngine.Object.DestroyImmediate(ext.GetComponent<Collider>());
            CreateBox("CH_Entry_FireExtNozzle", bay, new Vector3(-16.20f, 1.30f, -18.465f), new Vector3(0.055f, 0.08f, 0.055f), blackMetalMat, keepCollider: false);
            CreateBox("CH_Entry_FireExtBracket", bay, new Vector3(-16.15f, 1.12f, -18.465f), new Vector3(0.06f, 0.06f, 0.12f), blackMetalMat, keepCollider: false);
            CreateQuad("CH_Entry_SalientePlaque", bay, new Vector3(-16.128f, 2.02f, -18.465f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.14f, 0.21f), extintorPlaqueMat);
            CreateBox("CH_Entry_SalienteThermostat", bay, new Vector3(-16.13f, 1.66f, -18.465f), new Vector3(0.025f, 0.095f, 0.14f), whiteMat, keepCollider: false);
            CreateBox("CH_Entry_SalienteThermostatLcd", bay, new Vector3(-16.145f, 1.66f, -18.465f), new Vector3(0.008f, 0.056f, 0.092f), thermostatLcdMat, keepCollider: false);
            CreateBox("CH_Entry_SalienteSwitch_0", bay, new Vector3(-16.13f, 1.40f, -18.465f), new Vector3(0.018f, 0.11f, 0.075f), whiteMat, keepCollider: false);
            CreateBox("CH_Entry_SalienteSwitch_1", bay, new Vector3(-16.13f, 1.24f, -18.465f), new Vector3(0.018f, 0.11f, 0.075f), whiteMat, keepCollider: false);
            CreateBox("CH_Entry_EmergencyLampBase", bay, new Vector3(-16.14f, 2.98f, -18.455f), new Vector3(0.06f, 0.09f, 0.16f), whiteMat, keepCollider: false);

            // Recessed yellow South wall (X=-18.15..-16.12) + large framed B&W photo facing North (+Z)
            CreateBoxBounds("CH_Entry_SouthRecessedWall", bay, -18.15f, -16.12f, FloorTopY, 3.10f, -18.59f, -18.55f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_Entry_SouthBaseboard", bay, -18.15f, -16.12f, FloorTopY, 0.28f, -18.55f, -18.535f, blackMetalMat, keepCollider: false);
            Transform sf = CreateGroup("CH_Entry_SouthFramedPhoto", bay);
            const float fX0 = -17.90f, fX1 = -16.36f, fY0 = 1.26f, fY1 = 2.74f, fBr = 0.04f;
            CreateBoxBounds("TopBar", sf, fX0, fX1, fY1 - fBr, fY1, -18.55f, -18.50f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("BotBar", sf, fX0, fX1, fY0, fY0 + fBr, -18.55f, -18.50f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("WestBar", sf, fX0, fX0 + fBr, fY0 + fBr, fY1 - fBr, -18.55f, -18.50f, darkWoodMatteMat, keepCollider: false);
            CreateBoxBounds("EastBar", sf, fX1 - fBr, fX1, fY0 + fBr, fY1 - fBr, -18.55f, -18.50f, darkWoodMatteMat, keepCollider: false);
            CreateQuad("Photo", sf, new Vector3(0.5f * (fX0 + fX1), 0.5f * (fY0 + fY1), -18.522f), Quaternion.Euler(0f, 180f, 0f),
                new Vector2((fX1 - fX0) - fBr * 2f, (fY1 - fY0) - fBr * 2f), galleryBw0Mat);

            // North wall of alcove (Z=-15.50..-15.46, lengthened to X=-18.15!): dark petrol-blue + tilted TV + clean separation from stepped brick!
            CreateBoxBounds("CH_Entry_NorthNavyWall", bay, -18.15f, -15.45f, FloorTopY, 3.10f, -15.50f, -15.46f, darkNavyMat, keepCollider: true);
            BuildWallTv(bay, "CH_Entry_BayTV", new Vector3(-16.95f, 2.34f, -15.63f), Quaternion.Euler(8f, 0f, 0f), new Vector2(1.24f, 0.70f), blackMetalMat, tvMusicMat);

            Mesh brkMesh = BuildEntrySteppedBrickMesh();
            SaveOrReplaceMeshAsset(brkMesh, EntryBrickMeshAssetPath);
            var brkGo = new GameObject("CH_Entry_SteppedBrick");
            brkGo.transform.SetParent(bay, false);
            brkGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(EntryBrickMeshAssetPath);
            brkGo.AddComponent<MeshRenderer>().sharedMaterial = steppedBrickMat;

            // Alcove lowered ceiling spots (4) + 1 woven spherical chandelier centered over the Entry L-Booth!
            for (int i = 0; i < 4; i++)
                CreateCeilingDisc(bay, $"CH_Entry_CeilSpot_{i}", new Vector3(Mathf.Lerp(-17.75f, -15.80f, i / 3f), 3.094f, -17.00f), 0.038f, warmBulbMat);
            BuildSphericalPendantLamp(bay, "CH_Entry_BayChandelier", new Vector3(-16.82f, 2.66f, -16.46f), 3.10f, 0.24f, darkWoodGlossMat, warmBulbMat, blackMetalMat);

            // AUTHENTIC MAR 2017 ENTRY L-BOOTH inside the 1.54m stacked-stone pocket (X=-17.55..-15.49, Z=-17.02..-15.50)
            Transform lb = CreateGroup("CH_Entry_LBooth", bay);
            // East leg planter ledge + 3 dark ceramic planters w/ spiky aloe/agave leaf clusters
            CreateBoxBounds("PlanterLedge", lb, -15.68f, -15.49f, FloorTopY, 1.06f, -16.92f, -15.50f, darkWoodMatteMat, keepCollider: true);
            float[] potZs = { -16.62f, -16.20f, -15.78f };
            for (int pi = 0; pi < potZs.Length; pi++)
            {
                CreateBox($"Pot_{pi}", lb, new Vector3(-15.585f, 1.13f, potZs[pi]), new Vector3(0.14f, 0.14f, 0.16f), talaveraMat, keepCollider: false);
                for (int lf = 0; lf < 5; lf++)
                {
                    var leaf = CreateBox($"Aloe_{pi}_{lf}", lb,
                        new Vector3(-15.585f, 1.24f, potZs[pi] + (lf - 2) * 0.028f),
                        new Vector3(0.022f, 0.16f + (lf % 2) * 0.05f, 0.026f), plantGreenMat, keepCollider: false);
                    leaf.transform.localRotation = Quaternion.Euler((lf - 2) * 14f, 0f, (lf % 2 == 0 ? 12f : -12f));
                }
            }
            // East banquette leg (facing West -X)
            CreateBoxBounds("Backrest_E", lb, -15.84f, -15.68f, 0.46f, 1.08f, -16.92f, -15.50f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_E", lb, -16.32f, -15.82f, 0.36f, 0.48f, -16.92f, -15.50f, smoothBlackLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_E", lb, -16.26f, -15.82f, FloorTopY, 0.36f, -16.92f, -15.50f, blackMetalMat, keepCollider: true);
            // North banquette leg (facing South -Z)
            CreateBoxBounds("Backrest_N", lb, -17.55f, -15.82f, 0.46f, 1.08f, -15.66f, -15.50f, tuftedLeatherMat, keepCollider: true);
            CreateBoxBounds("Seat_N", lb, -17.55f, -16.30f, 0.36f, 0.48f, -16.16f, -15.64f, smoothBlackLeatherMat, keepCollider: true);
            CreateBoxBounds("Plinth_N", lb, -17.55f, -16.26f, FloorTopY, 0.36f, -16.10f, -15.64f, blackMetalMat, keepCollider: true);
            // 45° mitered inner corner cushion wedge
            var miter = CreateBox("Seat_CornerMiter", lb, new Vector3(-16.24f, 0.42f, -16.08f), new Vector3(0.32f, 0.12f, 0.32f), smoothBlackLeatherMat, keepCollider: false);
            miter.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

            // Signature South walnut privacy divider + 3-rail balustrade (Z=-17.02..-16.92, X=-17.24..-15.49)
            CreateBoxBounds("Divider_Panel", lb, -17.24f, -15.49f, FloorTopY, 1.04f, -17.02f, -16.92f, boothWoodMat, keepCollider: true);
            CreateBoxBounds("Divider_Cap", lb, -17.26f, -15.49f, 1.04f, 1.08f, -17.04f, -16.90f, darkWoodGlossMat, keepCollider: false);
            float[] ePostXs = { -17.16f, -16.18f };
            for (int ep = 0; ep < ePostXs.Length; ep++)
                CreateBox($"Divider_Post_{ep}", lb, new Vector3(ePostXs[ep], 1.29f, -16.97f), new Vector3(0.04f, 0.42f, 0.04f), blackMetalMat, keepCollider: false);
            float[] eRailYs = { 1.19f, 1.33f, 1.47f };
            for (int er = 0; er < eRailYs.Length; er++)
                CreateBoxBounds($"Divider_Rail_{er}", lb, -17.22f, -15.49f, eRailYs[er] - 0.016f, eRailYs[er] + 0.016f, -16.986f, -16.954f, darkWoodGlossMat, keepCollider: false);

            // Square glossy walnut pedestal table + matte pedestal + branded menu & napkin holder
            BuildBoothPedestalTable(lb, "Entry_Table", new Vector3(-16.82f, FloorTopY, -16.46f), 0.84f, 0.84f,
                boothWoodMat, chairFrameMat, menuGreenMat, napkinWhiteMat, tableMenuMat);

            // Upper bulkhead West face (X=-18.19..-18.11, Y=3.10..4.55, Z=-18.55..-15.46): magenta LED + AC unit + 2 vents
            CreateBoxBounds("CH_Entry_UpperBulkhead", bay, -18.19f, -18.11f, 3.10f, 4.55f, -18.55f, -15.46f, darkBulkheadMat, keepCollider: false);
            CreateBoxBounds("CH_Entry_BulkheadLedLip", bay, -18.21f, -18.15f, 3.06f, 3.10f, -18.55f, -15.46f, magentaLedMat, keepCollider: false);
            CreateBox("CH_Entry_BulkheadAcUnit", bay, new Vector3(-18.29f, 3.68f, -17.65f), new Vector3(0.20f, 0.26f, 0.86f), whiteMat, keepCollider: false);
            CreateBox("CH_Entry_BulkheadAcSlot", bay, new Vector3(-18.394f, 3.60f, -17.65f), new Vector3(0.012f, 0.04f, 0.78f), darkBulkheadMat, keepCollider: false);
            CreateBox("CH_Entry_BulkheadVent_0", bay, new Vector3(-18.20f, 4.08f, -16.65f), new Vector3(0.02f, 0.22f, 0.42f), aluminumMat, keepCollider: false);
            CreateBox("CH_Entry_BulkheadVent_1", bay, new Vector3(-18.20f, 4.02f, -16.05f), new Vector3(0.02f, 0.34f, 0.28f), aluminumMat, keepCollider: false);

            // GIANT 4.25m EAST YELLOW WALL: "LA ESQUINA DE CHIHUAS · RESTO-BAR" (X=-18.15, Z=-22.80..-18.55)
            // Straight ahead at the end of the BAÑOS corridor sightline (Z=-21.70 -> sees "...HUAS"!)
            Transform logoWall = CreateGroup("East470_RestoBarLogoWall", hall);
            CreateBoxBounds("CH_EastLogoWall_Lower", logoWall, -18.19f, -18.15f, FloorTopY, 1.28f, -22.80f, -18.55f, yellowLowerMat, keepCollider: true);
            CreateBoxBounds("CH_EastLogoWall_Upper", logoWall, -18.19f, -18.15f, 1.28f, 4.55f, -22.80f, -18.55f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_EastLogoWall_Seam", logoWall, -18.202f, -18.19f, 1.27f, 1.295f, -22.80f, -18.55f, yellowSeamMat, keepCollider: false);

            // Raised backlit cutout facing West (-X = Quaternion.Euler(0, 90, 0))
            CreateQuad("CH_EastRestoBar_Halo", logoWall, new Vector3(-18.206f, 3.22f, -20.675f), Quaternion.Euler(0f, 90f, 0f), new Vector2(3.46f, 1.48f), westRestoHaloMat);
            CreateQuad("CH_EastRestoBar_Cutout", logoWall, new Vector3(-18.242f, 3.22f, -20.675f), Quaternion.Euler(0f, 90f, 0f), new Vector2(3.24f, 1.36f), westRestoCutoutMat);

            // Tiny corner security dome camera near South corner of East yellow logo wall (clear of 0.58m soffit beam!)
            CreateBox("CH_EastLogoWall_SecCamBase", logoWall, new Vector3(-18.25f, 2.58f, -22.14f), new Vector3(0.08f, 0.04f, 0.08f), whiteMat, keepCollider: false);
            var wCam = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            wCam.name = "CH_EastLogoWall_SecCamDome";
            wCam.transform.SetParent(logoWall, false);
            wCam.transform.localPosition = new Vector3(-18.25f, 2.54f, -22.14f);
            wCam.transform.localScale = new Vector3(0.068f, 0.058f, 0.068f);
            wCam.GetComponent<Renderer>().sharedMaterial = blackMetalMat;
            UnityEngine.Object.DestroyImmediate(wCam.GetComponent<Collider>());
        }

        private static void BuildSphericalPendantLamp(Transform parent, string name, Vector3 center, float ceilY, float radius, Material slatMat, Material bulbMat, Material hardwareMat = null)
        {
            Material hMat = hardwareMat ?? slatMat;
            Transform lg = CreateGroup(name, parent);
            float rodLen = Mathf.Max(0.08f, ceilY - (center.y + radius * 0.90f));
            CreateBox("Rod", lg, new Vector3(center.x, center.y + radius * 0.90f + rodLen * 0.5f, center.z), new Vector3(0.026f, rodLen, 0.026f), hMat, keepCollider: false);
            CreateBox("Canopy", lg, new Vector3(center.x, ceilY - 0.02f, center.z), new Vector3(0.18f, 0.04f, 0.18f), hMat, keepCollider: false);

            var shadeGo = new GameObject("WovenShade");
            shadeGo.transform.SetParent(lg, false);
            shadeGo.transform.localPosition = center;
            shadeGo.transform.localScale = Vector3.one * radius;
            shadeGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ChandelierGlobeMeshAssetPath);
            shadeGo.AddComponent<MeshRenderer>().sharedMaterial = slatMat;

            // Bronze/dark socket collar + elongated glowing Edison bulb inside upper globe
            CreateBox("SocketCollar", lg, new Vector3(center.x, center.y + radius * 0.24f, center.z), new Vector3(radius * 0.14f, radius * 0.22f, radius * 0.14f), hMat, keepCollider: false);
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Bulb";
            bulb.transform.SetParent(lg, false);
            bulb.transform.localPosition = new Vector3(center.x, center.y - radius * 0.02f, center.z);
            bulb.transform.localScale = new Vector3(radius * 0.26f, radius * 0.36f, radius * 0.26f);
            bulb.GetComponent<Renderer>().sharedMaterial = bulbMat;
            UnityEngine.Object.DestroyImmediate(bulb.GetComponent<Collider>());
        }

        private static Mesh BuildEntryStackedStoneMesh()
        {
            const float xBack = -15.45f;
            const float xFront = -15.49f;
            const float uvZ = 0.52f;
            const float uvY = 0.65f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddWorldUvQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            void AddStoneBay(float zMin, float zMax, float yMin, float yMax)
            {
                // Front face (-X normal facing West into Salón 1!)
                AddWorldUvQuad(
                    new Vector3(xFront, yMin, zMax), new Vector3(xFront, yMax, zMax),
                    new Vector3(xFront, yMax, zMin), new Vector3(xFront, yMin, zMin),
                    new Vector2(zMax * uvZ, yMin * uvY), new Vector2(zMax * uvZ, yMax * uvY),
                    new Vector2(zMin * uvZ, yMax * uvY), new Vector2(zMin * uvZ, yMin * uvY));
                // North return (+Z normal)
                AddWorldUvQuad(
                    new Vector3(xBack, yMin, zMax), new Vector3(xBack, yMax, zMax),
                    new Vector3(xFront, yMax, zMax), new Vector3(xFront, yMin, zMax),
                    new Vector2(0f, yMin * uvY), new Vector2(0f, yMax * uvY),
                    new Vector2(0.04f * uvZ, yMax * uvY), new Vector2(0.04f * uvZ, yMin * uvY));
                // South return (-Z normal)
                AddWorldUvQuad(
                    new Vector3(xFront, yMin, zMin), new Vector3(xFront, yMax, zMin),
                    new Vector3(xBack, yMax, zMin), new Vector3(xBack, yMin, zMin),
                    new Vector2(0f, yMin * uvY), new Vector2(0f, yMax * uvY),
                    new Vector2(0.04f * uvZ, yMax * uvY), new Vector2(0.04f * uvZ, yMin * uvY));
            }

            AddStoneBay(-18.55f, -18.46f, FloorTopY, 3.10f); // South pier to saliente
            AddStoneBay(-18.46f, -17.00f, 2.35f, 3.10f);     // Header above Puerta Negra Doble
            AddStoneBay(-17.00f, -15.46f, FloorTopY, 3.10f); // 1.54m wide North L-booth stacked-stone pocket!

            var mesh = new Mesh { name = "CH_Entry_StackedStoneMesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildEntrySteppedBrickMesh()
        {
            const float zBack = -15.50f;
            const float zFront = -15.55f;
            const float uvScale = 0.55f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddWorldUvQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            void AddBrickStep(float xMin, float xMax, float yTop)
            {
                // Front face (-Z normal facing South)
                AddWorldUvQuad(
                    new Vector3(xMin, FloorTopY, zFront), new Vector3(xMin, yTop, zFront),
                    new Vector3(xMax, yTop, zFront), new Vector3(xMax, FloorTopY, zFront),
                    new Vector2(xMin * uvScale, FloorTopY * uvScale), new Vector2(xMin * uvScale, yTop * uvScale),
                    new Vector2(xMax * uvScale, yTop * uvScale), new Vector2(xMax * uvScale, FloorTopY * uvScale));
                // Top cap (+Y normal)
                AddWorldUvQuad(
                    new Vector3(xMin, yTop, zFront), new Vector3(xMin, yTop, zBack),
                    new Vector3(xMax, yTop, zBack), new Vector3(xMax, yTop, zFront),
                    new Vector2(xMin * uvScale, 0f), new Vector2(xMin * uvScale, 0.05f * uvScale),
                    new Vector2(xMax * uvScale, 0.05f * uvScale), new Vector2(xMax * uvScale, 0f));
                // East step side (+X normal)
                AddWorldUvQuad(
                    new Vector3(xMax, FloorTopY, zFront), new Vector3(xMax, yTop, zFront),
                    new Vector3(xMax, yTop, zBack), new Vector3(xMax, FloorTopY, zBack),
                    new Vector2(0f, FloorTopY * uvScale), new Vector2(0f, yTop * uvScale),
                    new Vector2(0.05f * uvScale, yTop * uvScale), new Vector2(0.05f * uvScale, FloorTopY * uvScale));
            }

            // 7-step rising tan brick ramp East (-18.15) -> West (-19.75) connecting alcove cleanly to Barra 2!
            const int steps = 7;
            float dx = 1.60f / steps;
            for (int s = 0; s < steps; s++)
            {
                float xMax = -18.15f - s * dx;
                float xMin = xMax - dx;
                float yTop = Mathf.Lerp(0.72f, 2.72f, s / (float)(steps - 1));
                AddBrickStep(xMin, xMax, yTop);
            }

            var mesh = new Mesh { name = "CH_Entry_SteppedBrickMesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void GenerateWestExitAndLogoTextures()
        {
            // 1 & 2. Giant "LA ESQUINA DE CHIHUAS · RESTO-BAR" cutout + golden halo (1536x640, >=80px margins!)
            const int W = 1536;
            const int H = 640;
            void DrawRestoBarSilhouette(System.Drawing.Graphics g, Brush fillBrush, Pen strokePen)
            {
                var sfC = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                // Top & bottom full-width accent bars with center diamond
                DrawShapeBar(g, fillBrush, strokePen, 118, 74, 1300, 14);
                DrawShapeBar(g, fillBrush, strokePen, 118, 548, 1300, 14);
                PointF[] dTop = { new PointF(768, 58), new PointF(790, 81), new PointF(768, 104), new PointF(746, 81) };
                PointF[] dBot = { new PointF(768, 532), new PointF(790, 555), new PointF(768, 578), new PointF(746, 555) };
                if (strokePen != null) { g.DrawPolygon(strokePen, dTop); g.DrawPolygon(strokePen, dBot); }
                if (fillBrush != null) { g.FillPolygon(fillBrush, dTop); g.FillPolygon(fillBrush, dBot); }

                // Flanking accent bars beside bottom "RESTO-BAR"
                DrawShapeBar(g, fillBrush, strokePen, 232, 488, 224, 10);
                DrawShapeBar(g, fillBrush, strokePen, 1080, 488, 224, 10);

                // Side framing ticks beside CHIHUAS
                DrawShapeBar(g, fillBrush, strokePen, 118, 212, 16, 224);
                DrawShapeBar(g, fillBrush, strokePen, 1402, 212, 16, 224);

                using (var gp = new GraphicsPath())
                using (var ff = new FontFamily("Impact"))
                {
                    gp.AddString("LA", ff, (int)GFontStyle.Bold, 56f, new RectangleF(138, 108, 150, 74), sfC);
                    gp.AddString("ESQUINA", ff, (int)GFontStyle.Bold, 112f, new RectangleF(290, 92, 920, 124), sfC);
                    gp.AddString("DE", ff, (int)GFontStyle.Bold, 56f, new RectangleF(1210, 112, 166, 74), sfC);
                    gp.AddString("CHIHUAS", ff, (int)GFontStyle.Bold, 210f, new RectangleF(156, 210, 1224, 232), sfC);
                    gp.AddString("RESTO-BAR", ff, (int)GFontStyle.Bold, 52f, new RectangleF(472, 456, 592, 72), sfC);

                    if (strokePen != null) g.DrawPath(strokePen, gp);
                    if (fillBrush != null) g.FillPath(fillBrush, gp);
                }
            }

            using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(0, 0, 0, 0));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var rimPen = new Pen(GColor.FromArgb(255, 168, 114, 42), 6f) { LineJoin = LineJoin.Round })
                using (var woodBrush = new SolidBrush(GColor.FromArgb(255, 40, 24, 14)))
                    DrawRestoBarSilhouette(g, woodBrush, rimPen);
                bmp.Save(WestRestoCutoutTexPath, ImageFormat.Png);
            }

            using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(0, 0, 0, 0));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                (float width, GColor col)[] passes =
                {
                    (74f, GColor.FromArgb(22, 255, 168, 24)),
                    (54f, GColor.FromArgb(36, 255, 184, 34)),
                    (38f, GColor.FromArgb(56, 255, 204, 48)),
                    (24f, GColor.FromArgb(86, 255, 218, 68)),
                    (12f, GColor.FromArgb(132, 255, 232, 102)),
                };
                foreach (var p in passes)
                {
                    using (var pen = new Pen(p.col, p.width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var fill = new SolidBrush(p.col))
                        DrawRestoBarSilhouette(g, fill, pen);
                }
                bmp.Save(WestRestoHaloTexPath, ImageFormat.Png);
            }

            // 3. Green glowing SALIDA / EXIT running-figure plaque (512x256, crisp unclipped!)
            using (var bmp = new Bitmap(512, 256))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(22, 134, 62));
                using (var border = new Pen(GColor.FromArgb(244, 252, 244), 12f))
                    g.DrawRectangle(border, 16, 16, 480, 224);
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                // Running person doorway graphic on left
                using (var white = new SolidBrush(GColor.FromArgb(246, 252, 246)))
                {
                    g.FillRectangle(white, 56, 52, 86, 152);
                    using (var green = new SolidBrush(GColor.FromArgb(22, 134, 62)))
                    {
                        g.FillEllipse(green, 92, 68, 26, 26);
                        g.FillPolygon(green, new[] { new PointF(84, 102), new PointF(118, 102), new PointF(126, 146), new PointF(96, 146) });
                        g.FillPolygon(green, new[] { new PointF(94, 142), new PointF(108, 142), new PointF(80, 192), new PointF(68, 186) });
                        g.FillPolygon(green, new[] { new PointF(108, 142), new PointF(122, 142), new PointF(132, 188), new PointF(118, 192) });
                    }
                }
                using (var fExit = new GFont("Impact", 66f, GFontStyle.Bold))
                using (var white = new SolidBrush(GColor.FromArgb(248, 255, 248)))
                    g.DrawString("EXIT", fExit, white, new RectangleF(164, 48, 310, 160), sf);
                bmp.Save(Exit413SignTexPath, ImageFormat.Png);
            }

            // 4. Red vertical EXTINTOR / emergency safety plaque (256x384, crisp unclipped!)
            using (var bmp = new Bitmap(256, 384))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(164, 24, 28));
                using (var border = new Pen(GColor.FromArgb(246, 242, 236), 8f))
                    g.DrawRectangle(border, 12, 12, 232, 360);
                // White extinguisher silhouette
                using (var white = new SolidBrush(GColor.FromArgb(248, 246, 242)))
                {
                    g.FillRectangle(white, 92, 134, 72, 148);
                    g.FillEllipse(white, 92, 110, 72, 48);
                    g.FillRectangle(white, 118, 86, 20, 32);
                    g.FillRectangle(white, 96, 82, 54, 12);
                    g.FillPolygon(white, new[] { new PointF(138, 92), new PointF(176, 118), new PointF(168, 132), new PointF(138, 106) });
                }
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var fTxt = new GFont("Impact", 30f, GFontStyle.Bold))
                using (var white = new SolidBrush(GColor.FromArgb(248, 246, 242)))
                    g.DrawString("EXTINTOR", fTxt, white, new RectangleF(16, 294, 224, 68), sf);
                bmp.Save(ExtintorPlaqueTexPath, ImageFormat.Png);
            }
        }

        // =========================================================================
        // NORTH PARTITION WALL (Z = -22.05 = SwNorthWallZ):
        //   West   (-51.60..-48.55): VAS ó VIENES cutout + POS station
        //   Center (-48.55..-43.40): Yellow inverted-U alcove + 40 3D wood cubes + 4 Talavera planters
        //   East   (-43.40..-41.60): OPEN 1.80m x 2.18m PORTAL directly into straight BAÑOS corridor!
        // =========================================================================
        private static void BuildNorthVasOVienesWall(Transform hall, Material creamPlasterMat, Material darkNavyMat,
            Material darkBulkheadMat, Material stackedStoneWorldMat, Material yellowUpperMat, Material darkWoodMatteMat,
            Material darkWoodGlossMat, Material blackMetalMat, Material aluminumMat, Material whiteMat, Material warmBulbMat,
            Material vasCutoutMat, Material vasHaloMat, Material tipoCambioMat, Material noFumarMat,
            Material talaveraMat, Material[] cubeWoodMats, Material plantGreenMat, Material posScreenMat)
        {
            Transform g = CreateGroup("NorthWall_VasOVienesAndCubes", hall);

            // Structural backing strictly behind stone veneer & below navy cube wall (ZERO overlap/Z-fighting!)
            CreateBoxBounds("CH_NorthWall_Back413", g, -51.60f, -48.55f, FloorTopY, 4.55f, -22.01f, -21.93f, creamPlasterMat, keepCollider: true);
            CreateBoxBounds("CH_NorthWall_BackSalon1", g, -48.55f, -43.44f, FloorTopY, 2.66f, -22.01f, -21.93f, darkBulkheadMat, keepCollider: true);
            // South-facing continuous slate-blue wall behind 3D wood cubes & ABOVE the open East portal (X=-48.55..-41.60!)
            CreateBoxBounds("CH_NorthWall_CubesNavyBack", g, -48.55f, -41.60f, 2.66f, 4.55f, -22.07f, -21.95f, darkNavyMat, keepCollider: true);

            // Persistent world-space-UV stacked-stone mesh (2 recessed bays facing South -Z)
            Mesh nStoneMesh = BuildNorthStackedStoneMesh();
            SaveOrReplaceMeshAsset(nStoneMesh, NorthStoneMeshAssetPath);
            var nStoneGo = new GameObject("CH_NorthWall_StackedStone");
            nStoneGo.transform.SetParent(g, false);
            nStoneGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(NorthStoneMeshAssetPath);
            nStoneGo.AddComponent<MeshRenderer>().sharedMaterial = stackedStoneWorldMat;

            // Dark baseboards & booth-alcove duplex electrical outlet
            CreateBoxBounds("CH_NorthWall_Baseboard_Vas", g, -51.02f, -48.55f, FloorTopY, 0.28f, -22.105f, -22.09f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_NorthWall_Baseboard_Alcove", g, -48.18f, -43.78f, FloorTopY, 0.28f, -22.105f, -22.09f, blackMetalMat, keepCollider: false);
            CreateBox("CH_NorthWall_AlcoveOutlet", g, new Vector3(-44.85f, 1.48f, -22.096f), new Vector3(0.16f, 0.11f, 0.014f), whiteMat, keepCollider: false);
            CreateBox("CH_NorthWall_AlcoveOutletPlugA", g, new Vector3(-44.882f, 1.48f, -22.104f), new Vector3(0.026f, 0.038f, 0.008f), blackMetalMat, keepCollider: false);
            CreateBox("CH_NorthWall_AlcoveOutletPlugB", g, new Vector3(-44.818f, 1.48f, -22.104f), new Vector3(0.026f, 0.038f, 0.008f), blackMetalMat, keepCollider: false);

            // ---- TRAMO OESTE: VAS ó VIENES (-51.60 .. -48.55) + FULL POS STATION ----
            // NW dark-wood corner pilaster + narrow vertical white air vent strip
            CreateBoxBounds("CH_NorthWall_NWPilaster", g, -51.60f, -51.34f, FloorTopY, 4.46f, -22.31f, -21.93f, darkWoodMatteMat, keepCollider: true);
            CreateBox("CH_NorthWall_NWVentFrame", g, new Vector3(-51.335f, 3.05f, -22.17f), new Vector3(0.012f, 0.68f, 0.12f), aluminumMat, keepCollider: false);
            for (int v = 0; v < 3; v++)
                CreateBox($"CH_NorthWall_NWVentSlot_{v}", g, new Vector3(-51.326f, 3.05f, Mathf.Lerp(-22.205f, -22.135f, v / 2f)), new Vector3(0.008f, 0.60f, 0.014f), blackMetalMat, keepCollider: false);

            // Recessed left wood sign backing holding TIPO DE CAMBIO 18.05 + NO FUMAR (flush with stone at -22.09!)
            CreateBoxBounds("CH_NorthWall_SignBacking", g, -51.34f, -51.02f, FloorTopY, 2.48f, -22.09f, -22.01f, darkWoodMatteMat, keepCollider: true);
            CreateQuad("CH_NorthWall_TipoCambioSign", g, new Vector3(-51.18f, 1.94f, -22.098f), Quaternion.identity, new Vector2(0.26f, 0.20f), tipoCambioMat);
            CreateQuad("CH_NorthWall_NoFumarSign", g, new Vector3(-51.18f, 1.66f, -22.098f), Quaternion.identity, new Vector2(0.26f, 0.13f), noFumarMat);

            // Projecting cream-yellow sign soffit (Y = 2.48 .. 4.42, Z = -22.31 .. -21.93) + dark wood bottom trim
            CreateBoxBounds("CH_NorthWall_VasSoffit", g, -51.34f, -48.55f, 2.48f, 4.42f, -22.31f, -21.93f, yellowUpperMat, keepCollider: false);
            CreateBoxBounds("CH_NorthWall_VasSoffitCap", g, -51.34f, -48.55f, 2.44f, 2.48f, -22.31f, -21.93f, darkWoodMatteMat, keepCollider: false);

            // 3 recessed warm downlights + 2 mini dark security dome cameras underneath the soffit
            float[] vasSpotXs = { -50.65f, -49.78f, -48.92f };
            for (int i = 0; i < vasSpotXs.Length; i++)
                CreateCeilingDisc(g, $"CH_NorthWall_VasSpot_{i}", new Vector3(vasSpotXs[i], 2.435f, -22.17f), 0.036f, warmBulbMat);
            float[] vasCamXs = { -50.90f, -49.78f };
            for (int i = 0; i < vasCamXs.Length; i++)
            {
                CreateBox($"CH_NorthWall_VasCamBase_{i}", g, new Vector3(vasCamXs[i], 2.432f, -22.19f), new Vector3(0.08f, 0.025f, 0.08f), whiteMat, keepCollider: false);
                var dc = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dc.name = $"CH_NorthWall_VasCamDome_{i}";
                dc.transform.SetParent(g, false);
                dc.transform.localPosition = new Vector3(vasCamXs[i], 2.405f, -22.19f);
                dc.transform.localScale = new Vector3(0.068f, 0.058f, 0.068f);
                dc.GetComponent<Renderer>().sharedMaterial = blackMetalMat;
                UnityEngine.Object.DestroyImmediate(dc.GetComponent<Collider>());
            }

            // Raised backlit cutout "VAS ó VIENES pero siempre VUELVES" sign (shifted East for 100% visibility!)
            Transform vasGrp = CreateGroup("CH_VasOVienes_Group", g);
            CreateQuad("CH_VasOVienes_Halo", vasGrp, new Vector3(-49.78f, 3.38f, -22.322f), Quaternion.identity, new Vector2(2.08f, 1.66f), vasHaloMat);
            CreateQuad("CH_VasOVienes_Cutout", vasGrp, new Vector3(-49.78f, 3.38f, -22.358f), Quaternion.identity, new Vector2(1.92f, 1.54f), vasCutoutMat);

            // Complete Bartender POS Station tucked strictly West of X=-50.48 (flush with stone at -22.09!)
            Transform pos = CreateGroup("Barra1_POS_Station", g);
            CreateBoxBounds("CH_Bar1_POS_Counter", pos, -51.04f, -50.48f, FloorTopY, 1.06f, -22.47f, -22.09f, darkWoodMatteMat, keepCollider: true);
            CreateBoxBounds("CH_Bar1_POS_TopSlab", pos, -51.06f, -50.46f, 1.06f, 1.12f, -22.49f, -22.09f, darkWoodGlossMat, keepCollider: true);
            // Cash drawer + silver keyhole
            CreateBox("CH_Bar1_POS_CashDrawer", pos, new Vector3(-50.76f, 1.175f, -22.25f), new Vector3(0.42f, 0.11f, 0.34f), blackMetalMat, keepCollider: false);
            CreateBox("CH_Bar1_POS_CashKey", pos, new Vector3(-50.76f, 1.175f, -22.424f), new Vector3(0.025f, 0.025f, 0.012f), aluminumMat, keepCollider: false);
            // Angled POS touchscreen monitor facing SE toward bartender
            Transform mon = CreateGroup("CH_Bar1_POS_Monitor", pos);
            mon.localPosition = new Vector3(-50.86f, 1.23f, -22.21f);
            mon.localRotation = Quaternion.Euler(0f, -24f, 0f);
            CreateBox("StandBase", mon, new Vector3(0f, 0.015f, 0f), new Vector3(0.16f, 0.03f, 0.14f), blackMetalMat, keepCollider: false);
            CreateBox("StandNeck", mon, new Vector3(0f, 0.11f, 0.02f), new Vector3(0.045f, 0.17f, 0.045f), blackMetalMat, keepCollider: false);
            CreateBox("Bezel", mon, new Vector3(0f, 0.21f, -0.01f), new Vector3(0.36f, 0.26f, 0.035f), blackMetalMat, keepCollider: false);
            CreateQuad("Screen", mon, new Vector3(0f, 0.21f, -0.030f), Quaternion.identity, new Vector2(0.32f, 0.22f), posScreenMat);
            // Thermal receipt printer + tiny white paper stub
            CreateBox("CH_Bar1_POS_Printer", pos, new Vector3(-50.56f, 1.18f, -22.21f), new Vector3(0.14f, 0.12f, 0.18f), blackMetalMat, keepCollider: false);
            CreateBox("CH_Bar1_POS_ReceiptPaper", pos, new Vector3(-50.56f, 1.255f, -22.27f), new Vector3(0.08f, 0.045f, 0.008f), whiteMat, keepCollider: false);
            // Stainless cocktail shaker + straw caddy on front counter edge
            var shaker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaker.name = "CH_Bar1_POS_Shaker";
            shaker.transform.SetParent(pos, false);
            shaker.transform.localPosition = new Vector3(-50.94f, 1.20f, -22.39f);
            shaker.transform.localScale = new Vector3(0.075f, 0.085f, 0.075f);
            shaker.GetComponent<Renderer>().sharedMaterial = aluminumMat;
            UnityEngine.Object.DestroyImmediate(shaker.GetComponent<Collider>());
            CreateBox("CH_Bar1_POS_StrawCaddy", pos, new Vector3(-50.54f, 1.175f, -22.41f), new Vector3(0.09f, 0.11f, 0.09f), blackMetalMat, keepCollider: false);

            // ---- TRAMO CENTRAL: YELLOW INVERTED-U ALCOVE + 40 3D WOOD CUBES + 4 TALAVERA PLANTERS (-48.55 .. -43.40) ----
            CreateBoxBounds("CH_NorthWall_PortalLegW", g, -48.55f, -48.18f, FloorTopY, 2.38f, -22.55f, -22.01f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_NorthWall_PortalLegE", g, -43.78f, -43.40f, FloorTopY, 2.38f, -22.55f, -22.01f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_NorthWall_Baseboard_LegW", g, -48.56f, -48.17f, FloorTopY, 0.28f, -22.565f, -22.55f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_NorthWall_Baseboard_LegE", g, -43.79f, -43.39f, FloorTopY, 0.28f, -22.565f, -22.55f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_NorthWall_PortalLedge", g, -48.55f, -43.40f, 2.38f, 2.66f, -22.55f, -22.01f, yellowUpperMat, keepCollider: false);

            // ---- TRAMO ESTE: OPEN 1.80m x 2.18m ACCESS PORTAL DIRECTLY INTO STRAIGHT BAÑOS CORRIDOR (-43.40 .. -41.60) ----
            CreateBoxBounds("CH_NorthWall_PortalDoorLintel", g, -43.40f, -41.60f, 2.38f, 2.66f, -22.29f, -22.09f, yellowUpperMat, keepCollider: false);
            CreateCeilingDisc(g, "CH_NorthWall_PortalSpot_0", new Vector3(-42.90f, 2.375f, -22.17f), 0.036f, warmBulbMat);
            CreateCeilingDisc(g, "CH_NorthWall_PortalSpot_1", new Vector3(-42.10f, 2.375f, -22.17f), 0.036f, warmBulbMat);

            for (int i = 0; i < 6; i++)
            {
                float lx = Mathf.Lerp(-47.82f, -44.15f, i / 5f);
                CreateCeilingDisc(g, $"CH_NorthWall_AlcoveSpot_{i}", new Vector3(lx, 2.375f, -22.29f), 0.036f, warmBulbMat);
            }

            // 40 Sculptural staggered 3D wooden cubes (10 cols x 4 rows across X=-48.18..-43.68, strictly below Y=4.42!)
            int cols = 10;
            int rows = 4;
            float cx0 = -48.18f;
            float cx1 = -43.68f;
            float cy0 = 3.04f;
            float cy1 = 4.18f;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float cx = Mathf.Lerp(cx0, cx1, c / (float)(cols - 1));
                    float cy = Mathf.Lerp(cy0, cy1, r / (float)(rows - 1));
                    int hash = (r * 17 + c * 31) % 7;
                    float depth = 0.10f + (hash % 4) * 0.048f;
                    float sz = 0.31f + ((r + c) % 2) * 0.04f;
                    Material cMat = cubeWoodMats[(r * 3 + c * 2) % cubeWoodMats.Length];
                    CreateBox($"CH_NorthWall_WoodCube_{r}_{c}", g,
                        new Vector3(cx, cy, -22.07f - depth * 0.5f),
                        new Vector3(sz, sz * 0.90f, depth), cMat, keepCollider: false);
                }
            }

            // 4 Rectangular Talavera ceramic planter boxes with lush green plants (NO seasonal decor!)
            float[] planterXs = { -47.78f, -46.57f, -45.36f, -44.15f };
            for (int p = 0; p < planterXs.Length; p++)
            {
                float px = planterXs[p];
                CreateBox($"CH_NorthWall_PlanterBox_{p}", g, new Vector3(px, 2.75f, -22.33f), new Vector3(0.68f, 0.18f, 0.22f), talaveraMat, keepCollider: false);
                for (int f = 0; f < 5; f++)
                {
                    float fx = px + Mathf.Lerp(-0.24f, 0.24f, f / 4f);
                    float fh = 0.22f + ((p + f) % 3) * 0.055f;
                    var leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    leaf.name = $"CH_NorthWall_PlanterLeaf_{p}_{f}";
                    leaf.transform.SetParent(g, false);
                    leaf.transform.localPosition = new Vector3(fx, 2.86f + fh * 0.42f, -22.33f + ((f % 2 == 0) ? 0.02f : -0.02f));
                    leaf.transform.localScale = new Vector3(0.16f, fh, 0.14f);
                    leaf.GetComponent<Renderer>().sharedMaterial = plantGreenMat;
                    UnityEngine.Object.DestroyImmediate(leaf.GetComponent<Collider>());
                }
            }
        }

        private static Mesh BuildNorthStackedStoneMesh()
        {
            const float uvX = 0.52f;
            const float uvY = 0.65f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddWorldUvQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            void AddStoneBay(float xMin, float xMax, float yMin, float yMax, float zBack, float zFront)
            {
                // Front face (-Z normal facing South into Salón 2 — clockwise viewed from South: BL->TL->TR->BR!)
                AddWorldUvQuad(
                    new Vector3(xMin, yMin, zFront), new Vector3(xMin, yMax, zFront),
                    new Vector3(xMax, yMax, zFront), new Vector3(xMax, yMin, zFront),
                    new Vector2(xMin * uvX, yMin * uvY), new Vector2(xMin * uvX, yMax * uvY),
                    new Vector2(xMax * uvX, yMax * uvY), new Vector2(xMax * uvX, yMin * uvY));
                // East return (+X normal)
                AddWorldUvQuad(
                    new Vector3(xMax, yMin, zFront), new Vector3(xMax, yMax, zFront),
                    new Vector3(xMax, yMax, zBack), new Vector3(xMax, yMin, zBack),
                    new Vector2(0f, yMin * uvY), new Vector2(0f, yMax * uvY),
                    new Vector2(0.06f * uvX, yMax * uvY), new Vector2(0.06f * uvX, yMin * uvY));
                // West return (-X normal)
                AddWorldUvQuad(
                    new Vector3(xMin, yMin, zBack), new Vector3(xMin, yMax, zBack),
                    new Vector3(xMin, yMax, zFront), new Vector3(xMin, yMin, zFront),
                    new Vector2(0f, yMin * uvY), new Vector2(0f, yMax * uvY),
                    new Vector2(0.06f * uvX, yMax * uvY), new Vector2(0.06f * uvX, yMin * uvY));
            }

            // Bay 1: Recessed lower wall under VAS ó VIENES (-51.02 .. -48.55, proud 8cm in front of Back413!)
            AddStoneBay(-51.02f, -48.55f, FloorTopY, 2.48f, -22.01f, -22.09f);
            // Bay 2: Booth alcove back wall inside yellow inverted-U portal (-48.18 .. -43.78)
            AddStoneBay(-48.18f, -43.78f, FloorTopY, 2.38f, -22.01f, -22.09f);

            var mesh = new Mesh { name = "CH_NorthWall_StackedStoneMesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void GenerateNorthWallTextures()
        {
            // 1 & 2. VAS ó VIENES pero siempre VUELVES cutout + soft golden halo (1024x1024, >=72px margins!)
            const int S = 1024;
            void DrawVasSilhouette(System.Drawing.Graphics g, Brush fillBrush, Pen strokePen)
            {
                var sfCenter = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                // Horizontal divider rule between VIENES & pero
                DrawShapeBar(g, fillBrush, strokePen, 118, 412, 788, 12);
                // Small flanking diamond dots beside "pero"
                PointF[] dL = { new PointF(146, 514), new PointF(168, 492), new PointF(190, 514), new PointF(168, 536) };
                PointF[] dR = { new PointF(834, 514), new PointF(856, 492), new PointF(878, 514), new PointF(856, 536) };
                if (strokePen != null) { g.DrawPolygon(strokePen, dL); g.DrawPolygon(strokePen, dR); }
                if (fillBrush != null) { g.FillPolygon(fillBrush, dL); g.FillPolygon(fillBrush, dR); }

                using (var gp = new GraphicsPath())
                using (var ffImp = new FontFamily("Impact"))
                using (var ffScript = new FontFamily("Georgia"))
                {
                    gp.AddString("VAS ó", ffImp, (int)GFontStyle.Bold, 116f, new RectangleF(104, 86, 816, 138), sfCenter);
                    gp.AddString("VIENES", ffImp, (int)GFontStyle.Bold, 174f, new RectangleF(92, 212, 840, 192), sfCenter);
                    gp.AddString("pero", ffScript, (int)GFontStyle.Bold | (int)GFontStyle.Italic, 148f, new RectangleF(196, 418, 632, 168), sfCenter);
                    gp.AddString("siempre", ffScript, (int)GFontStyle.Bold | (int)GFontStyle.Italic, 92f, new RectangleF(160, 574, 704, 124), sfCenter);
                    gp.AddString("VUELVES", ffImp, (int)GFontStyle.Bold, 152f, new RectangleF(84, 710, 856, 200), sfCenter);

                    if (strokePen != null) g.DrawPath(strokePen, gp);
                    if (fillBrush != null) g.FillPath(fillBrush, gp);
                }
            }

            using (var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(0, 0, 0, 0));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var rimPen = new Pen(GColor.FromArgb(255, 168, 114, 42), 6f) { LineJoin = LineJoin.Round })
                using (var woodBrush = new SolidBrush(GColor.FromArgb(255, 40, 24, 14)))
                    DrawVasSilhouette(g, woodBrush, rimPen);
                bmp.Save(VasCutoutTexPath, ImageFormat.Png);
            }

            using (var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(0, 0, 0, 0));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                (float width, GColor col)[] passes =
                {
                    (74f, GColor.FromArgb(22, 255, 168, 24)),
                    (54f, GColor.FromArgb(36, 255, 184, 34)),
                    (38f, GColor.FromArgb(56, 255, 204, 48)),
                    (24f, GColor.FromArgb(86, 255, 218, 68)),
                    (12f, GColor.FromArgb(132, 255, 232, 102)),
                };
                foreach (var p in passes)
                {
                    using (var pen = new Pen(p.col, p.width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var fill = new SolidBrush(p.col))
                        DrawVasSilhouette(g, fill, pen);
                }
                bmp.Save(VasHaloTexPath, ImageFormat.Png);
            }

            // 3. TIPO DE CAMBIO 18.05 (512x384, crisp unclipped!)
            using (var bmp = new Bitmap(512, 384))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(118, 26, 28)); // burgundy plaque
                using (var border = new Pen(GColor.FromArgb(236, 224, 198), 8f))
                    g.DrawRectangle(border, 14, 14, 484, 356);
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var fHdr = new GFont("Impact", 36f, GFontStyle.Bold))
                using (var cream = new SolidBrush(GColor.FromArgb(246, 238, 220)))
                    g.DrawString("TIPO DE CAMBIO", fHdr, cream, new RectangleF(24, 32, 464, 72), sf);

                // Flip-card boxes for 1 8 . 0 5
                string[] digits = { "1", "8", ".", "0", "5" };
                int[] dxs = { 34, 134, 232, 280, 380 };
                int[] dws = { 90, 90, 40, 90, 90 };
                using (var cardBg = new SolidBrush(GColor.FromArgb(246, 244, 238)))
                using (var ink = new SolidBrush(GColor.FromArgb(24, 20, 18)))
                using (var fNum = new GFont("Impact", 92f, GFontStyle.Bold))
                {
                    for (int i = 0; i < digits.Length; i++)
                    {
                        if (digits[i] != ".")
                            g.FillRectangle(cardBg, dxs[i], 136, dws[i], 188);
                        g.DrawString(digits[i], fNum, digits[i] == "." ? cardBg : ink, new RectangleF(dxs[i] - 4, 134, dws[i] + 8, 196), sf);
                    }
                }
                bmp.Save(TipoCambioTexPath, ImageFormat.Png);
            }

            // 4. NO FUMAR plaque (512x256, crisp unclipped!)
            using (var bmp = new Bitmap(512, 256))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(118, 26, 28));
                using (var border = new Pen(GColor.FromArgb(242, 236, 224), 10f))
                    g.DrawRectangle(border, 16, 16, 480, 224);
                using (var ring = new Pen(GColor.FromArgb(242, 236, 224), 10f))
                using (var bar = new SolidBrush(GColor.FromArgb(242, 236, 224)))
                {
                    g.DrawEllipse(ring, 38, 74, 108, 108);
                    g.FillRectangle(bar, 58, 122, 60, 14);
                    g.FillRectangle(bar, 122, 122, 10, 14);
                    g.DrawLine(ring, 56, 92, 130, 164);
                }
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var fNo = new GFont("Impact", 34f, GFontStyle.Bold))
                using (var cream = new SolidBrush(GColor.FromArgb(248, 244, 236)))
                    g.DrawString("NO FUMAR", fNo, cream, new RectangleF(162, 58, 326, 140), sf);
                bmp.Save(NoFumarTexPath, ImageFormat.Png);
            }

            // 5. Talavera ceramic planter tile pattern (512x256)
            using (var bmp = new Bitmap(512, 256))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(GColor.FromArgb(236, 232, 220));
                using (var cobalt = new SolidBrush(GColor.FromArgb(24, 62, 138)))
                using (var terra = new SolidBrush(GColor.FromArgb(182, 86, 44)))
                using (var gold = new SolidBrush(GColor.FromArgb(218, 164, 54)))
                using (var cobaltPen = new Pen(GColor.FromArgb(24, 62, 138), 6f))
                {
                    g.FillRectangle(cobalt, 0, 0, 512, 26);
                    g.FillRectangle(cobalt, 0, 230, 512, 26);
                    for (int i = 0; i < 4; i++)
                    {
                        float cx = 64 + i * 128;
                        g.DrawEllipse(cobaltPen, cx - 44, 72, 88, 112);
                        g.FillPolygon(cobalt, new[] { new PointF(cx, 54), new PointF(cx + 26, 128), new PointF(cx, 202), new PointF(cx - 26, 128) });
                        g.FillEllipse(terra, cx - 18, 110, 36, 36);
                        g.FillEllipse(gold, cx - 8, 120, 16, 16);
                    }
                }
                bmp.Save(TalaveraTexPath, ImageFormat.Png);
            }
        }

        // =========================================================================
        // EAST GALLERY WALL (Sep 2023 Option A — open floor, NO seasonal decor)
        // X = -41.60, Z = -28.58 .. -22.05 (6.75m unbroken!), faces West (-X)
        // =========================================================================
        private static void BuildEastGalleryWall(Transform hall, Material stackedStoneWorldMat, Material yellowUpperMat,
            Material darkWoodMatteMat, Material blackMetalMat, Material aluminumMat, Material outletWhiteMat,
            Material warmBulbMat, Material staffSignMat, Material lobbyHeroMat, Material[] galleryBwMats)
        {
            Transform g = CreateGroup("EastWall_Sep2023Gallery", hall);

            // 1. Lower world-space-UV stacked stone veneer (Y = 0.20 .. 2.38, segmented around staff door & center column)
            Mesh stoneMesh = BuildEastStackedStoneMesh();
            SaveOrReplaceMeshAsset(stoneMesh, EastStoneMeshAssetPath);
            var stoneGo = new GameObject("CH_EastWall_StackedStone");
            stoneGo.transform.SetParent(g, false);
            stoneGo.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(EastStoneMeshAssetPath);
            stoneGo.AddComponent<MeshRenderer>().sharedMaterial = stackedStoneWorldMat;

            // Subtle dark baseboard along 100% continuous stacked stone wall (Z=-28.58..-22.97)
            CreateBoxBounds("CH_EastWall_Baseboard_S", g, -41.655f, -41.64f, FloorTopY, 0.28f, -28.58f, -22.97f, blackMetalMat, keepCollider: false);

            // Two crisp white rectangular electrical outlets on the stone wall (visible in Sep 2023)
            float[] outletZs = { -23.25f, -27.85f };
            for (int i = 0; i < outletZs.Length; i++)
            {
                CreateBox($"CH_EastWall_Outlet_{i}", g, new Vector3(-41.646f, 1.48f, outletZs[i]), new Vector3(0.014f, 0.11f, 0.16f), outletWhiteMat, keepCollider: false);
                CreateBox($"CH_EastWall_OutletPlug_{i}a", g, new Vector3(-41.654f, 1.48f, outletZs[i] - 0.032f), new Vector3(0.008f, 0.038f, 0.026f), blackMetalMat, keepCollider: false);
                CreateBox($"CH_EastWall_OutletPlug_{i}b", g, new Vector3(-41.654f, 1.48f, outletZs[i] + 0.032f), new Vector3(0.008f, 0.038f, 0.026f), blackMetalMat, keepCollider: false);
            }

            // 2. Closed matte-black staff door ("SOLO PERSONAL AUTORIZADO") at far-left/North end (Z = -22.97 .. -22.09, Y = 0.20 .. 2.32)
            CreateBoxBounds("CH_EastWall_StaffDoor_Slab", g, -41.628f, -41.58f, FloorTopY, 2.32f, -22.97f, -22.09f, blackMetalMat, keepCollider: true);
            CreateBoxBounds("CH_EastWall_StaffDoor_JambN", g, -41.66f, -41.60f, FloorTopY, 2.36f, -22.11f, -22.05f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_EastWall_StaffDoor_JambS", g, -41.66f, -41.60f, FloorTopY, 2.36f, -23.01f, -22.95f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_EastWall_StaffDoor_Header", g, -41.66f, -41.60f, 2.30f, 2.37f, -23.01f, -22.05f, blackMetalMat, keepCollider: false);

            // Round brushed-aluminum doorknob & rose on South/right edge
            var rose = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rose.name = "CH_EastWall_StaffDoor_KnobRose";
            rose.transform.SetParent(g, false);
            rose.transform.localPosition = new Vector3(-41.635f, 1.04f, -22.84f);
            rose.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rose.transform.localScale = new Vector3(0.068f, 0.008f, 0.068f);
            rose.GetComponent<Renderer>().sharedMaterial = aluminumMat;
            UnityEngine.Object.DestroyImmediate(rose.GetComponent<Collider>());

            var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            knob.name = "CH_EastWall_StaffDoor_Knob";
            knob.transform.SetParent(g, false);
            knob.transform.localPosition = new Vector3(-41.675f, 1.04f, -22.84f);
            knob.transform.localScale = new Vector3(0.062f, 0.056f, 0.056f);
            knob.GetComponent<Renderer>().sharedMaterial = aluminumMat;
            UnityEngine.Object.DestroyImmediate(knob.GetComponent<Collider>());

            // Green safety sign on upper door center (faces West -X, Quaternion.Euler(0, 90, 0))
            CreateQuad("CH_EastWall_StaffOnlySign", g, new Vector3(-41.634f, 1.78f, -22.53f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.32f, 0.16f), staffSignMat);

            // 3. ONE slim cream center pillar centered directly beneath the "LOBBY" hero photo (Z = -25.78!)
            CreateBoxBounds("CH_EastWall_CenterCreamPillar", g, -41.78f, SwInteriorEastX, FloorTopY, 2.38f, -25.96f, -25.60f, yellowUpperMat, keepCollider: true);
            CreateBoxBounds("CH_EastWall_CenterPillarBase_W", g, -41.795f, -41.78f, FloorTopY, 0.28f, -25.975f, -25.585f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_EastWall_CenterPillarBase_N", g, -41.78f, SwInteriorEastX, FloorTopY, 0.28f, -25.60f, -25.585f, blackMetalMat, keepCollider: false);
            CreateBoxBounds("CH_EastWall_CenterPillarBase_S", g, -41.78f, SwInteriorEastX, FloorTopY, 0.28f, -25.975f, -25.96f, blackMetalMat, keepCollider: false);

            // 4. ONE continuous unbroken cream-yellow mid-ledge spanning corner to corner (Sep 2023!)
            CreateBoxBounds("CH_EastWall_MidLedge", g, -41.78f, SwInteriorEastX, 2.38f, 2.66f, -28.58f, SwNorthWallZ, yellowUpperMat, keepCollider: false);

            // 7 warm recessed downlights evenly spaced underneath the continuous ledge
            for (int i = 0; i < 7; i++)
            {
                float lz = Mathf.Lerp(-28.15f, -22.35f, i / 6f);
                CreateCeilingDisc(g, $"CH_EastWall_LedgeSpot_{i}", new Vector3(-41.70f, 2.375f, lz), 0.036f, warmBulbMat);
            }

            // 5. Upper gallery ceiling pin-spot discs (7 warm discs) + subtle corner security dome camera
            for (int i = 0; i < 7; i++)
            {
                float gz = Mathf.Lerp(-28.15f, -22.35f, i / 6f);
                CreateCeilingDisc(g, $"CH_EastWall_GallerySpot_{i}", new Vector3(-41.84f, 4.502f, gz), 0.038f, warmBulbMat);
            }
            CreateBox("CH_EastWall_SecCamBase", g, new Vector3(-41.76f, 4.44f, -28.44f), new Vector3(0.11f, 0.05f, 0.11f), outletWhiteMat, keepCollider: false);
            var camDome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            camDome.name = "CH_EastWall_SecCamDome";
            camDome.transform.SetParent(g, false);
            camDome.transform.localPosition = new Vector3(-41.76f, 4.39f, -28.44f);
            camDome.transform.localScale = new Vector3(0.085f, 0.075f, 0.085f);
            camDome.GetComponent<Renderer>().sharedMaterial = blackMetalMat;
            UnityEngine.Object.DestroyImmediate(camDome.GetComponent<Collider>());

            // 6. Upgraded Photorealistic Vintage Ciudad Juárez B&W Historic Photo Gallery (16 real 3D walnut frames, ZERO overlap!)
            Transform gal = CreateGroup("VintagePhotoGallery", g);

            // Centerpiece Hero: authentic 1950s Av. Juárez "LOBBY" marquee centered directly above CH_EastWall_CenterCreamPillar (Z=-25.78!)
            BuildFramedGalleryPhoto(gal, "CH_EastWall_Gallery_HeroLobby", -26.42f, -25.14f, 2.75f, 4.33f, darkWoodMatteMat, lobbyHeroMat);

            // North (Left) Wing: 9 balanced frames across 3 rows (Z = -25.02 .. -22.15)
            (float zMin, float zMax, float yMin, float yMax, int texIdx)[] northFrames =
            {
                // Top row (3 frames)
                (-23.03f, -22.15f, 3.88f, 4.32f, 3),
                (-24.02f, -23.13f, 3.88f, 4.32f, 4),
                (-25.02f, -24.12f, 3.88f, 4.32f, 6),
                // Middle row (3 frames)
                (-23.07f, -22.15f, 3.26f, 3.78f, 0),
                (-24.04f, -23.17f, 3.26f, 3.78f, 7),
                (-25.02f, -24.14f, 3.26f, 3.78f, 1),
                // Bottom row (3 frames)
                (-23.05f, -22.15f, 2.73f, 3.16f, 8),
                (-24.02f, -23.15f, 2.73f, 3.16f, 9),
                (-25.02f, -24.12f, 2.73f, 3.16f, 5),
            };
            for (int i = 0; i < northFrames.Length; i++)
            {
                var f = northFrames[i];
                BuildFramedGalleryPhoto(gal, $"CH_EastWall_Gallery_N_{i}", f.zMin, f.zMax, f.yMin, f.yMax, darkWoodMatteMat, galleryBwMats[f.texIdx]);
            }

            // South (Right) Wing: 6 balanced frames across 3 rows (Z = -28.42 .. -26.54)
            (float zMin, float zMax, float yMin, float yMax, int texIdx)[] southFrames =
            {
                // Top row (2 frames)
                (-27.42f, -26.54f, 3.88f, 4.32f, 2),
                (-28.42f, -27.54f, 3.88f, 4.32f, 11),
                // Middle row (2 frames)
                (-27.44f, -26.54f, 3.26f, 3.78f, 4),
                (-28.42f, -27.56f, 3.26f, 3.78f, 3),
                // Bottom row (2 frames)
                (-27.40f, -26.54f, 2.73f, 3.16f, 10),
                (-28.42f, -27.52f, 2.73f, 3.16f, 0),
            };
            for (int i = 0; i < southFrames.Length; i++)
            {
                var f = southFrames[i];
                BuildFramedGalleryPhoto(gal, $"CH_EastWall_Gallery_S_{i}", f.zMin, f.zMax, f.yMin, f.yMax, darkWoodMatteMat, galleryBwMats[f.texIdx]);
            }
        }

        private static void BuildFramedGalleryPhoto(Transform parent, string name, float zMin, float zMax, float yMin, float yMax, Material frameMat, Material photoMat)
        {
            const float xWall = SwInteriorEastX; // -41.60
            const float frameThick = 0.045f;
            const float border = 0.036f;

            Transform fg = CreateGroup(name, parent);
            // Backing mat sits 1.8 cm West of wall, photo Quad at 2.2 cm, 4 beveled frame bars protrude 4.5 cm
            CreateBoxBounds("TopBar", fg, xWall - frameThick, xWall, yMax - border, yMax, zMin, zMax, frameMat, keepCollider: false);
            CreateBoxBounds("BotBar", fg, xWall - frameThick, xWall, yMin, yMin + border, zMin, zMax, frameMat, keepCollider: false);
            CreateBoxBounds("NorthBar", fg, xWall - frameThick, xWall, yMin + border, yMax - border, zMax - border, zMax, frameMat, keepCollider: false);
            CreateBoxBounds("SouthBar", fg, xWall - frameThick, xWall, yMin + border, yMax - border, zMin, zMin + border, frameMat, keepCollider: false);

            float photoW = (zMax - zMin) - border * 2f;
            float photoH = (yMax - yMin) - border * 2f;
            float zMid = 0.5f * (zMin + zMax);
            float yMid = 0.5f * (yMin + yMax);
            // Quaternion.Euler(0, 90, 0) faces West (-X) with left->right mapping North (+Z) -> South (-Z)
            CreateQuad("Photo", fg, new Vector3(xWall - 0.022f, yMid, zMid), Quaternion.Euler(0f, 90f, 0f), new Vector2(photoW, photoH), photoMat);
        }

        private static Mesh BuildEastStackedStoneMesh()
        {
            const float xBack = SwInteriorEastX; // -41.60
            const float xFront = -41.64f;
            const float uvZ = 0.52f;
            const float uvY = 0.65f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddWorldUvQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            void AddStoneSlab(float zMin, float zMax, float yMin, float yMax)
            {
                // Front face (-X normal facing West into room — clockwise viewed from West: BL->TL->TR->BR!)
                AddWorldUvQuad(
                    new Vector3(xFront, yMin, zMax), new Vector3(xFront, yMax, zMax),
                    new Vector3(xFront, yMax, zMin), new Vector3(xFront, yMin, zMin),
                    new Vector2(zMax * uvZ, yMin * uvY), new Vector2(zMax * uvZ, yMax * uvY),
                    new Vector2(zMin * uvZ, yMax * uvY), new Vector2(zMin * uvZ, yMin * uvY));
                // South return (-Z normal)
                AddWorldUvQuad(
                    new Vector3(xFront, yMin, zMin), new Vector3(xFront, yMax, zMin),
                    new Vector3(xBack, yMax, zMin), new Vector3(xBack, yMin, zMin),
                    new Vector2(0f, yMin * uvY), new Vector2(0f, yMax * uvY),
                    new Vector2(0.04f * uvZ, yMax * uvY), new Vector2(0.04f * uvZ, yMin * uvY));
                // North return (+Z normal)
                AddWorldUvQuad(
                    new Vector3(xBack, yMin, zMax), new Vector3(xBack, yMax, zMax),
                    new Vector3(xFront, yMax, zMax), new Vector3(xFront, yMin, zMax),
                    new Vector2(0f, yMin * uvY), new Vector2(0f, yMax * uvY),
                    new Vector2(0.04f * uvZ, yMax * uvY), new Vector2(0.04f * uvZ, yMin * uvY));
                // Top cap (+Y normal)
                AddWorldUvQuad(
                    new Vector3(xFront, yMax, zMax), new Vector3(xBack, yMax, zMax),
                    new Vector3(xBack, yMax, zMin), new Vector3(xFront, yMax, zMin),
                    new Vector2(zMax * uvZ, 0f), new Vector2(zMax * uvZ, 0.04f * uvZ),
                    new Vector2(zMin * uvZ, 0.04f * uvZ), new Vector2(zMin * uvZ, 0f));
            }

            // 100% continuous stacked stone wall South of staff door (-28.58..-22.97)
            AddStoneSlab(-28.58f, -22.97f, FloorTopY, 2.38f);

            var mesh = new Mesh { name = "CH_EastWall_StackedStoneMesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // =========================================================================
        // DEDICATED BACKLIT CUTOUT LOGO & HALO TEXTURES (System.Drawing, 1024x512)
        // =========================================================================
        private static void GenerateBarEndLogoTextures()
        {
            const int W = 1024;
            const int H = 512;

            // Helper draws the exact cutout silhouette (bars + "LA ESQUINA DE" + "CHIHUAS")
            void DrawLogoSilhouette(System.Drawing.Graphics g, Brush fillBrush, Pen strokePen)
            {
                var sfCenter = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                var sfLeft = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Near,
                    LineAlignment = StringAlignment.Center
                };

                // Slim top & double bottom accent bars (generous >=84px horizontal & >=60px vertical margins!)
                DrawShapeBar(g, fillBrush, strokePen, 104, 72, 816, 14);
                DrawShapeBar(g, fillBrush, strokePen, 104, 412, 816, 12);
                DrawShapeBar(g, fillBrush, strokePen, 104, 434, 816, 10);

                // Vertical corner framing tick bars beside "CHIHUAS"
                DrawShapeBar(g, fillBrush, strokePen, 104, 206, 14, 194);
                DrawShapeBar(g, fillBrush, strokePen, 906, 206, 14, 194);

                using (var gp = new GraphicsPath())
                using (var ff = new FontFamily("Impact"))
                {
                    // Small stacked "LA" on left
                    gp.AddString("LA", ff, (int)GFontStyle.Bold, 48f, new RectangleF(108, 102, 104, 62), sfCenter);
                    // Bold condensed "ESQUINA" center
                    gp.AddString("ESQUINA", ff, (int)GFontStyle.Bold, 96f, new RectangleF(204, 84, 576, 114), sfCenter);
                    // Small "DE" on right
                    gp.AddString("DE", ff, (int)GFontStyle.Bold, 48f, new RectangleF(786, 110, 126, 62), sfLeft);
                    // Huge bold condensed "CHIHUAS" filling main band
                    gp.AddString("CHIHUAS", ff, (int)GFontStyle.Bold, 178f, new RectangleF(112, 190, 800, 214), sfCenter);

                    if (strokePen != null) g.DrawPath(strokePen, gp);
                    if (fillBrush != null) g.FillPath(fillBrush, gp);
                }
            }

            // 1. T_CH_BarEndLogoCutout.png (alpha-clipped dark espresso wood silhouette)
            using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(0, 0, 0, 0));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                // Subtle warm gold rim bevel directly behind the dark espresso wood letters
                using (var rimPen = new Pen(GColor.FromArgb(255, 168, 114, 42), 6f) { LineJoin = LineJoin.Round })
                using (var woodBrush = new SolidBrush(GColor.FromArgb(255, 40, 24, 14)))
                {
                    DrawLogoSilhouette(g, woodBrush, rimPen);
                }
                bmp.Save(CutoutTexPath, ImageFormat.Png);
            }

            // 2. T_CH_BarEndLogoHalo.png (soft golden-amber transparent glow strictly hugging silhouette)
            using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(0, 0, 0, 0));
                g.SmoothingMode = SmoothingMode.AntiAlias;

                // Layered multi-width strokes fade smoothly to 0 alpha well before canvas edge!
                (float width, GColor col)[] passes =
                {
                    (78f, GColor.FromArgb(22, 255, 168, 24)),
                    (58f, GColor.FromArgb(36, 255, 184, 34)),
                    (40f, GColor.FromArgb(58, 255, 204, 48)),
                    (26f, GColor.FromArgb(88, 255, 218, 68)),
                    (14f, GColor.FromArgb(132, 255, 232, 102)),
                };
                foreach (var p in passes)
                {
                    using (var pen = new Pen(p.col, p.width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var fill = new SolidBrush(p.col))
                    {
                        DrawLogoSilhouette(g, fill, pen);
                    }
                }
                bmp.Save(HaloTexPath, ImageFormat.Png);
            }
        }

        private static void DrawShapeBar(System.Drawing.Graphics g, Brush fillBrush, Pen strokePen, float x, float y, float w, float h)
        {
            if (strokePen != null) g.DrawRectangle(strokePen, x, y, w, h);
            if (fillBrush != null) g.FillRectangle(fillBrush, x, y, w, h);
        }

        private static void GenerateEastWallGalleryTextures()
        {
            GenStaffOnlySign(StaffSignTexPath);
            // Photorealistic T_CH_Gallery_LobbyHero.png & T_CH_Gallery_JuarezHeritage_0..4.png are preserved on disk!
        }

        private static void GenStaffOnlySign(string path)
        {
            using (var bmp = new Bitmap(512, 256))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(24, 92, 46)); // #185C2E safety green

                using (var border = new Pen(GColor.FromArgb(242, 245, 242), 10f))
                    g.DrawRectangle(border, 16, 16, 480, 224);

                // Left circular no-entry restricted icon (scaled down so text has generous width!)
                using (var iconRing = new Pen(GColor.FromArgb(242, 245, 242), 9f))
                using (var barBrush = new SolidBrush(GColor.FromArgb(242, 245, 242)))
                {
                    g.DrawEllipse(iconRing, 38, 76, 104, 104);
                    g.FillRectangle(barBrush, 60, 118, 60, 20);
                }

                // Generous margins & fitted font size so Mono GDI+ NEVER clips any glyph
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var fTop = new GFont("Impact", 25f, GFontStyle.Bold))
                using (var fBot = new GFont("Impact", 28f, GFontStyle.Bold))
                using (var white = new SolidBrush(GColor.FromArgb(246, 248, 246)))
                {
                    g.DrawString("SOLO PERSONAL", fTop, white, new RectangleF(152, 62, 336, 66), sf);
                    g.DrawString("AUTORIZADO", fBot, white, new RectangleF(152, 128, 336, 66), sf);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenLobbyHeroPhoto(string path)
        {
            const int W = 1024;
            const int H = 1200;
            using (var bmp = new Bitmap(W, H))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(228, 222, 208)); // warm cream vintage mat

                var photoRect = new Rectangle(34, 34, W - 68, H - 68);
                g.SetClip(photoRect);

                // Nighttime silver-gelatin gradient sky
                using (var sky = new LinearGradientBrush(photoRect, GColor.FromArgb(24, 24, 24), GColor.FromArgb(72, 70, 66), 90f))
                    g.FillRectangle(sky, photoRect);

                // Avenida Juárez vanishing-point asphalt road
                using (var road = new LinearGradientBrush(new Rectangle(34, 740, W - 68, 426), GColor.FromArgb(88, 86, 82), GColor.FromArgb(30, 30, 28), 90f))
                    g.FillPolygon(road, new[] { new PointF(470, 740), new PointF(560, 740), new PointF(1010, 1180), new PointF(24, 1180) });
                using (var dash = new SolidBrush(GColor.FromArgb(140, 210, 206, 198)))
                {
                    g.FillPolygon(dash, new[] { new PointF(512, 780), new PointF(518, 780), new PointF(526, 850), new PointF(504, 850) });
                    g.FillPolygon(dash, new[] { new PointF(502, 910), new PointF(528, 910), new PointF(542, 1020), new PointF(488, 1020) });
                }

                // Flanking 1950s street facades (left & right receding perspective)
                using (var bDark = new SolidBrush(GColor.FromArgb(38, 37, 35)))
                using (var bMid = new SolidBrush(GColor.FromArgb(62, 60, 56)))
                using (var litWin = new SolidBrush(GColor.FromArgb(205, 224, 220, 208)))
                {
                    // Left facade strip
                    g.FillPolygon(bDark, new[] { new PointF(34, 180), new PointF(385, 510), new PointF(385, 760), new PointF(34, 1090) });
                    g.FillPolygon(bMid, new[] { new PointF(34, 480), new PointF(320, 590), new PointF(320, 740), new PointF(34, 930) });
                    // Right facade strip
                    g.FillPolygon(bDark, new[] { new PointF(990, 200), new PointF(615, 520), new PointF(615, 760), new PointF(990, 1090) });
                    g.FillPolygon(bMid, new[] { new PointF(990, 490), new PointF(680, 600), new PointF(680, 740), new PointF(990, 930) });
                    // Lit storefront windows & neon bands
                    for (int i = 0; i < 6; i++)
                    {
                        float t = i / 5f;
                        g.FillRectangle(litWin, 70 + t * 230, 700 - t * 65, 36 - t * 14, 58 - t * 26);
                        g.FillRectangle(litWin, 900 - t * 210, 700 - t * 65, 36 - t * 14, 58 - t * 26);
                    }
                }

                // Soft layered neon street atmospheric glow (no hard ellipse edges!)
                for (int gl = 0; gl < 5; gl++)
                {
                    float pad = gl * 36f;
                    using (var glow = new SolidBrush(GColor.FromArgb(10, 244, 240, 228)))
                    {
                        g.FillEllipse(glow, 220 - pad * 0.5f, 120 - pad * 0.5f, 440 + pad, 620 + pad);
                        g.FillEllipse(glow, 520 - pad * 0.4f, 380 - pad * 0.4f, 300 + pad * 0.8f, 300 + pad * 0.8f);
                    }
                }

                // Iconic tall vertical "LOBBY" marquee blade sign (left-center, unmistakable silhouette!)
                using (var box = new SolidBrush(GColor.FromArgb(24, 24, 22)))
                using (var neonBorder = new Pen(GColor.FromArgb(242, 240, 230), 10f))
                using (var halo = new Pen(GColor.FromArgb(72, 250, 246, 235), 22f))
                {
                    var signRect = new Rectangle(246, 118, 148, 488);
                    g.DrawRectangle(halo, signRect);
                    g.FillRectangle(box, signRect);
                    g.DrawRectangle(neonBorder, signRect);
                }
                var sfVert = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var fMarquee = new GFont("Impact", 52f, GFontStyle.Bold))
                using (var fGlow = new SolidBrush(GColor.FromArgb(95, 255, 252, 240)))
                using (var fWhite = new SolidBrush(GColor.FromArgb(248, 246, 238)))
                {
                    string letters = "LOBBY";
                    for (int i = 0; i < letters.Length; i++)
                    {
                        var r = new RectangleF(248, 134 + i * 91, 144, 84);
                        g.DrawString(letters[i].ToString(), fMarquee, fGlow, new RectangleF(r.X - 2, r.Y, r.Width, r.Height), sfVert);
                        g.DrawString(letters[i].ToString(), fMarquee, fWhite, r, sfVert);
                    }
                }

                // Secondary horizontal projecting cantina marquee ("CAFE BAR") on right — unclipped!
                using (var mFill = new SolidBrush(GColor.FromArgb(236, 232, 222)))
                using (var mEdge = new Pen(GColor.FromArgb(30, 30, 28), 6f))
                {
                    g.FillPolygon(mFill, new[] { new PointF(604, 456), new PointF(862, 422), new PointF(862, 514), new PointF(604, 526) });
                    g.DrawPolygon(mEdge, new[] { new PointF(604, 456), new PointF(862, 422), new PointF(862, 514), new PointF(604, 526) });
                }
                using (var fSmall = new GFont("Impact", 26f, GFontStyle.Bold))
                using (var ink = new SolidBrush(GColor.FromArgb(28, 26, 24)))
                    g.DrawString("CAFE BAR", fSmall, ink, new RectangleF(612, 444, 244, 72), sfVert);

                // Two classic 1950s rounded sedans driving down Av. Juárez with headlights
                DrawClassicSedan(g, 412, 905, 1.15f);
                DrawClassicSedan(g, 588, 835, 0.72f);

                // Vintage silver-gelatin film grain + soft vignette
                var rng = new System.Random(1954);
                for (int i = 0; i < 1800; i++)
                {
                    int v = rng.Next(2) == 0 ? 245 : 18;
                    using (var b = new SolidBrush(GColor.FromArgb(rng.Next(12, 28), v, v, v)))
                        g.FillRectangle(b, 34 + rng.Next(W - 68), 34 + rng.Next(H - 68), 3, 3);
                }
                using (var vig = new Pen(GColor.FromArgb(110, 12, 12, 10), 48f))
                    g.DrawRectangle(vig, photoRect);

                g.ResetClip();
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void DrawClassicSedan(System.Drawing.Graphics g, float cx, float cy, float sc)
        {
            using (var body = new SolidBrush(GColor.FromArgb(28, 28, 26)))
            using (var chrome = new SolidBrush(GColor.FromArgb(215, 212, 204)))
            using (var head = new SolidBrush(GColor.FromArgb(250, 248, 232)))
            using (var beam = new SolidBrush(GColor.FromArgb(52, 245, 242, 224)))
            {
                // Headlight cones
                g.FillPolygon(beam, new[] { new PointF(cx - 42 * sc, cy + 12 * sc), new PointF(cx - 95 * sc, cy + 95 * sc), new PointF(cx - 5 * sc, cy + 95 * sc) });
                g.FillPolygon(beam, new[] { new PointF(cx + 42 * sc, cy + 12 * sc), new PointF(cx + 5 * sc, cy + 95 * sc), new PointF(cx + 95 * sc, cy + 95 * sc) });
                // Roof & body silhouette
                g.FillEllipse(body, cx - 50 * sc, cy - 52 * sc, 100 * sc, 54 * sc);
                g.FillRectangle(body, cx - 64 * sc, cy - 22 * sc, 128 * sc, 48 * sc);
                // Windshield highlight
                g.FillRectangle(new SolidBrush(GColor.FromArgb(128, 126, 118)), cx - 40 * sc, cy - 40 * sc, 80 * sc, 18 * sc);
                // Chrome bumper & dual headlights
                g.FillRectangle(chrome, cx - 66 * sc, cy + 18 * sc, 132 * sc, 10 * sc);
                g.FillEllipse(head, cx - 52 * sc, cy - 8 * sc, 20 * sc, 20 * sc);
                g.FillEllipse(head, cx + 32 * sc, cy - 8 * sc, 20 * sc, 20 * sc);
            }
        }

        private static void GenVintageJuarezBwPhoto(string path, int motif)
        {
            const int W = 640;
            const int H = 480;
            using (var bmp = new Bitmap(W, H))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(GColor.FromArgb(228, 222, 208)); // vintage mat border
                var r = new Rectangle(22, 22, W - 44, H - 44);
                g.SetClip(r);

                using (var sky = new LinearGradientBrush(r, GColor.FromArgb(178, 174, 164), GColor.FromArgb(108, 104, 96), 90f))
                    g.FillRectangle(sky, r);

                var dark = new SolidBrush(GColor.FromArgb(42, 40, 36));
                var mid = new SolidBrush(GColor.FromArgb(84, 80, 74));
                var light = new SolidBrush(GColor.FromArgb(212, 208, 198));
                var rng = new System.Random(2100 + motif * 97);

                try
                {
                    switch (motif)
                    {
                        case 0: // Paso del Norte Bridge & pedestrians
                            g.FillRectangle(mid, 22, 320, 596, 138);
                            g.FillPolygon(dark, new[] { new PointF(22, 310), new PointF(260, 210), new PointF(380, 210), new PointF(618, 310), new PointF(618, 345), new PointF(22, 345) });
                            using (var truss = new Pen(GColor.FromArgb(34, 32, 30), 6f))
                            {
                                g.DrawLine(truss, 40, 310, 600, 310);
                                for (int x = 60; x < 580; x += 65)
                                {
                                    g.DrawLine(truss, x, 310, x + 32, 225);
                                    g.DrawLine(truss, x + 32, 225, x + 65, 310);
                                }
                            }
                            for (int p = 0; p < 12; p++)
                                g.FillRectangle(dark, 110 + p * 36, 286 + (p % 2) * 8, 9, 26);
                            break;
                        case 1: // Monumento a Benito Juárez & plaza trees
                            g.FillRectangle(mid, 22, 338, 596, 120);
                            g.FillEllipse(dark, 60, 210, 140, 130);
                            g.FillEllipse(dark, 450, 218, 130, 125);
                            g.FillRectangle(light, 270, 290, 100, 62);
                            g.FillRectangle(light, 296, 162, 48, 130);
                            g.FillPolygon(dark, new[] { new PointF(264, 162), new PointF(320, 132), new PointF(376, 162) });
                            g.FillEllipse(dark, 310, 96, 20, 34);
                            g.FillRectangle(dark, 312, 122, 16, 26);
                            break;
                        case 2: // Ex-Aduana Fronteriza (brick arches & clock pediment)
                            g.FillRectangle(mid, 22, 344, 596, 114);
                            g.FillRectangle(dark, 82, 178, 476, 172);
                            g.FillPolygon(dark, new[] { new PointF(252, 178), new PointF(320, 120), new PointF(388, 178) });
                            g.FillEllipse(light, 304, 144, 32, 32);
                            for (int a = 0; a < 7; a++)
                                g.FillEllipse(light, 104 + a * 64, 240, 42, 74);
                            g.FillRectangle(light, 82, 218, 476, 10);
                            break;
                        case 3: // 1950s Avenida Juárez storefronts & streetcar
                            g.FillRectangle(new SolidBrush(GColor.FromArgb(60, 58, 54)), 22, 308, 596, 150);
                            for (int b = 0; b < 5; b++)
                            {
                                int bh = 120 + (b % 2) * 52;
                                g.FillRectangle(b % 2 == 0 ? dark : mid, 24 + b * 120, 310 - bh, 112, bh);
                                for (int w = 0; w < 3; w++)
                                    g.FillRectangle(light, 40 + b * 120 + w * 28, 220, 16, 24);
                            }
                            g.FillRectangle(light, 220, 294, 160, 58);
                            g.FillRectangle(dark, 234, 304, 132, 20);
                            g.FillEllipse(dark, 242, 346, 24, 24);
                            g.FillEllipse(dark, 334, 346, 24, 24);
                            break;
                        case 4: // Misión de Guadalupe & Catedral twin towers
                            g.FillRectangle(mid, 22, 348, 596, 110);
                            g.FillRectangle(light, 200, 180, 240, 172);
                            g.FillRectangle(light, 172, 92, 62, 260);
                            g.FillRectangle(light, 406, 92, 62, 260);
                            g.FillPolygon(dark, new[] { new PointF(168, 92), new PointF(203, 46), new PointF(238, 92) });
                            g.FillPolygon(dark, new[] { new PointF(402, 92), new PointF(437, 46), new PointF(472, 92) });
                            g.FillEllipse(dark, 290, 240, 60, 108);
                            break;
                        default: // Sierra de Juárez skyline & historic downtown rooftops
                            g.FillPolygon(mid, new[] { new PointF(22, 260), new PointF(150, 176), new PointF(295, 226), new PointF(440, 152), new PointF(618, 238), new PointF(618, 355), new PointF(22, 355) });
                            g.FillRectangle(dark, 22, 326, 596, 132);
                            for (int b = 0; b < 11; b++)
                            {
                                int bw = 38 + rng.Next(26);
                                int bh = 38 + rng.Next(66);
                                g.FillRectangle(dark, 28 + b * 54, 328 - bh, bw, bh);
                            }
                            break;
                    }

                    // Silver-gelatin grain + vintage edge vignette
                    for (int i = 0; i < 650; i++)
                    {
                        int v = rng.Next(2) == 0 ? 240 : 20;
                        using (var gb = new SolidBrush(GColor.FromArgb(rng.Next(12, 28), v, v, v)))
                            g.FillRectangle(gb, 22 + rng.Next(W - 44), 22 + rng.Next(H - 44), 2, 2);
                    }
                    using (var vig = new Pen(GColor.FromArgb(88, 18, 16, 14), 26f))
                        g.DrawRectangle(vig, r);
                }
                finally
                {
                    dark.Dispose();
                    mid.Dispose();
                    light.Dispose();
                }

                g.ResetClip();
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void EnsureRepeatWrapMode(string assetPath)
        {
            if (!File.Exists(assetPath)) return;
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null && imp.wrapMode != TextureWrapMode.Repeat)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.SaveAndReimport();
            }
        }

        private static void ConfigureOpaqueTextureImporter(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaIsTransparency = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        private static void ConfigureAlphaTextureImporter(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        private static void ConfigurePointOpaqueTextureImporter(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaIsTransparency = false;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Point;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 1024;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        // =========================================================================
        // FASE 3: EXTERIOR TEXTURES (DOOR LOGO, BACKLIT CUTOUT SIGN, QR PLAQUE)
        // =========================================================================
        private static void DrawForkSilhouette(System.Drawing.Graphics g, Brush fillBrush, Pen strokePen, float x, float y, float w, float h, bool pointingRight)
        {
            float dir = pointingRight ? 1f : -1f;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;
            // Handle + neck + tine base + 4 tines
            float handleL = w * 0.54f;
            float neckL = w * 0.16f;
            float tineBaseL = w * 0.08f;
            float tineL = w * 0.22f;

            float xHandleStart = pointingRight ? x : x + w;
            float xNeck = xHandleStart + dir * handleL;
            float xBase = xNeck + dir * neckL;
            float xTineStart = xBase + dir * tineBaseL;
            float xTineEnd = xTineStart + dir * tineL;

            void DrawPart(float x0, float x1, float halfH)
            {
                float lx = Mathf.Min(x0, x1);
                float rw = Mathf.Abs(x1 - x0);
                if (strokePen != null) g.DrawRectangle(strokePen, lx, cy - halfH, rw, halfH * 2f);
                if (fillBrush != null) g.FillRectangle(fillBrush, lx, cy - halfH, rw, halfH * 2f);
            }

            DrawPart(xHandleStart, xNeck, h * 0.22f);
            DrawPart(xNeck, xBase, h * 0.10f);
            DrawPart(xBase, xTineStart, h * 0.44f);
            for (int t = 0; t < 4; t++)
            {
                float ty = Mathf.Lerp(cy - h * 0.42f, cy + h * 0.42f, t / 3f);
                float lx = Mathf.Min(xTineStart, xTineEnd);
                float rw = Mathf.Abs(xTineEnd - xTineStart);
                float th = Mathf.Max(2f, h * 0.12f);
                if (strokePen != null) g.DrawRectangle(strokePen, lx, ty - th * 0.5f, rw, th);
                if (fillBrush != null) g.FillRectangle(fillBrush, lx, ty - th * 0.5f, rw, th);
            }
        }

        private static void DrawBeerBottleSilhouette(System.Drawing.Graphics g, Brush fillBrush, Pen strokePen, float x, float y, float w, float h, bool neckLeft)
        {
            float cy = y + h * 0.5f;
            using (var gp = new GraphicsPath())
            {
                float bW = w * 0.54f;
                float shW = w * 0.18f;
                float nW = w * 0.22f;
                float capW = w * 0.06f;

                float bodyH = h * 0.46f;
                float neckH = h * 0.20f;
                float capH = h * 0.26f;

                if (neckLeft)
                {
                    float x0 = x;
                    gp.AddPolygon(new[]
                    {
                        new PointF(x0, cy - capH),
                        new PointF(x0 + capW, cy - capH),
                        new PointF(x0 + capW, cy - neckH),
                        new PointF(x0 + capW + nW, cy - neckH),
                        new PointF(x0 + capW + nW + shW, cy - bodyH),
                        new PointF(x0 + w, cy - bodyH),
                        new PointF(x0 + w, cy + bodyH),
                        new PointF(x0 + capW + nW + shW, cy + bodyH),
                        new PointF(x0 + capW + nW, cy + neckH),
                        new PointF(x0 + capW, cy + neckH),
                        new PointF(x0 + capW, cy + capH),
                        new PointF(x0, cy + capH),
                    });
                }
                else
                {
                    float x1 = x + w;
                    gp.AddPolygon(new[]
                    {
                        new PointF(x1, cy - capH),
                        new PointF(x1 - capW, cy - capH),
                        new PointF(x1 - capW, cy - neckH),
                        new PointF(x1 - capW - nW, cy - neckH),
                        new PointF(x1 - capW - nW - shW, cy - bodyH),
                        new PointF(x, cy - bodyH),
                        new PointF(x, cy + bodyH),
                        new PointF(x1 - capW - nW - shW, cy + bodyH),
                        new PointF(x1 - capW - nW, cy + neckH),
                        new PointF(x1 - capW, cy + neckH),
                        new PointF(x1 - capW, cy + capH),
                        new PointF(x1, cy + capH),
                    });
                }
                gp.CloseFigure();
                if (strokePen != null) g.DrawPath(strokePen, gp);
                if (fillBrush != null) g.FillPath(fillBrush, gp);
            }
        }

        private static void DrawDiamondBar(System.Drawing.Graphics g, Brush fillBrush, Pen strokePen, float x, float y, float w, float h, float diamondR)
        {
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;
            float gap = diamondR * 1.45f;
            DrawShapeBar(g, fillBrush, strokePen, x, y, (cx - gap) - x, h);
            DrawShapeBar(g, fillBrush, strokePen, cx + gap, y, (x + w) - (cx + gap), h);
            PointF[] pts =
            {
                new PointF(cx, cy - diamondR),
                new PointF(cx + diamondR * 1.25f, cy),
                new PointF(cx, cy + diamondR),
                new PointF(cx - diamondR * 1.25f, cy),
            };
            if (strokePen != null) g.DrawPolygon(strokePen, pts);
            if (fillBrush != null) g.FillPolygon(fillBrush, pts);
        }

        private static void GenerateChihuasExteriorFase3Textures()
        {
            // 1. Upgraded Exterior Sign: T_CH_ExtSign_Cutout.png & T_CH_ExtSign_Halo.png (1536x520 alpha PNGs — Apr 2022 photo!)
            {
                const int W = 1536;
                const int H = 520;

                void DrawExtSignSilhouette(System.Drawing.Graphics g, Brush fillBrush, Pen strokePen)
                {
                    var sfC = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                    { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                    // Top & bottom framing bars with centered diamond accent (generous outer margin for smooth halo!)
                    DrawDiamondBar(g, fillBrush, strokePen, 92f, 34f, W - 184f, 10f, 14f);
                    DrawDiamondBar(g, fillBrush, strokePen, 92f, 474f, W - 184f, 10f, 14f);

                    using (var gpTop = new GraphicsPath())
                    using (var gpEsq = new GraphicsPath())
                    using (var gpMain = new GraphicsPath())
                    using (var ff = new FontFamily("Impact"))
                    {
                        // Top line: wide-balanced "LA  ESQUINA  DE" cleanly between top bar & CHIHUAS!
                        gpTop.AddString("LA", ff, (int)GFontStyle.Bold, 58f, new RectangleF(186f, 62f, 128f, 68f), sfC);
                        gpEsq.AddString("ESQUINA", ff, (int)GFontStyle.Bold, 92f, new RectangleF(0f, 0f, 900f, 100f), sfC);
                        var eBounds = gpEsq.GetBounds();
                        using (var mxE = new Matrix())
                        {
                            mxE.Translate(-eBounds.X, -eBounds.Y, MatrixOrder.Append);
                            mxE.Scale(830f / Mathf.Max(1f, eBounds.Width), 76f / Mathf.Max(1f, eBounds.Height), MatrixOrder.Append);
                            mxE.Translate(352f, 58f, MatrixOrder.Append);
                            gpEsq.Transform(mxE);
                        }
                        gpTop.AddPath(gpEsq, false);
                        gpTop.AddString("DE", ff, (int)GFontStyle.Bold, 58f, new RectangleF(1222f, 62f, 128f, 68f), sfC);

                        // Center giant wide-fill "CHIHUAS" stretched horizontally to match Apr 2022 full bar width!
                        gpMain.AddString("CHIHUAS", ff, (int)GFontStyle.Bold, 232f, new RectangleF(0f, 0f, 1000f, 240f), sfC);
                        var bounds = gpMain.GetBounds();
                        float targetW = W - 216f;
                        float targetH = 236f;
                        float sx = targetW / Mathf.Max(1f, bounds.Width);
                        float sy = targetH / Mathf.Max(1f, bounds.Height);
                        using (var mx = new Matrix())
                        {
                            mx.Translate(-bounds.X, -bounds.Y, MatrixOrder.Append);
                            mx.Scale(sx, sy, MatrixOrder.Append);
                            mx.Translate(108f, 152f, MatrixOrder.Append);
                            gpMain.Transform(mx);
                        }

                        if (strokePen != null) { g.DrawPath(strokePen, gpTop); g.DrawPath(strokePen, gpMain); }
                        if (fillBrush != null) { g.FillPath(fillBrush, gpTop); g.FillPath(fillBrush, gpMain); }
                    }

                    // Bottom line: [fork] RESTO-BAR [beer bottle]
                    DrawForkSilhouette(g, fillBrush, strokePen, 236f, 408f, 210f, 38f, pointingRight: true);
                    DrawBeerBottleSilhouette(g, fillBrush, strokePen, 1090f, 402f, 210f, 48f, neckLeft: true);

                    using (var fSub = new GFont("Arial", 50f, GFontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        g.DrawString("R E S T O - B A R", fSub, fillBrush, new RectangleF(460f, 396f, 616f, 62f), sfC);
                    }
                }

                // Cutout dark espresso lettering with warm golden bevel rim
                using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    g.Clear(GColor.FromArgb(0, 0, 0, 0));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    using (var rimPen = new Pen(GColor.FromArgb(255, 162, 102, 34), 6f) { LineJoin = LineJoin.Round })
                    using (var espressoBrush = new SolidBrush(GColor.FromArgb(255, 44, 21, 10)))
                    {
                        DrawExtSignSilhouette(g, espressoBrush, rimPen);
                    }
                    bmp.Save(ChihuasExtSignCutoutTexPath, ImageFormat.Png);
                }

                // Soft backlit warm golden-amber halo directly on cream stucco wall (ZERO yellow box!)
                using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    g.Clear(GColor.FromArgb(0, 0, 0, 0));
                    g.SmoothingMode = SmoothingMode.AntiAlias;

                    (float width, GColor col)[] passes =
                    {
                        (82f, GColor.FromArgb(20, 255, 162, 20)),
                        (62f, GColor.FromArgb(34, 255, 180, 32)),
                        (44f, GColor.FromArgb(56, 255, 200, 46)),
                        (28f, GColor.FromArgb(88, 255, 216, 68)),
                        (16f, GColor.FromArgb(132, 255, 232, 108)),
                    };
                    foreach (var p in passes)
                    {
                        using (var pen = new Pen(p.col, p.width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                        using (var fill = new SolidBrush(p.col))
                        {
                            DrawExtSignSilhouette(g, fill, pen);
                        }
                    }
                    bmp.Save(ChihuasExtSignHaloTexPath, ImageFormat.Png);
                }
            }

            // 3. QR Code Plaque: T_CH_QrPlaque_GoogleMaps.png (512x620 opaque card using ISO/IEC 18004 QrCodeEncoder)
            {
                const int W = 512;
                const int H = 620;
                bool[,] qr = QrCodeEncoder.EncodeByteModeLevelM(ChihuasMapsUrl);
                int n = qr.GetLength(0);
                int quietModules = 4;
                int totalModules = n + quietModules * 2;
                int modSize = 408 / totalModules; // Exact integer module pixels -> crisp scannability!
                int cardSize = totalModules * modSize;
                int qrX = (W - cardSize) / 2;
                int qrY = 120;

                using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    var ivory = GColor.FromArgb(255, 250, 243, 227);
                    var espresso = GColor.FromArgb(255, 34, 17, 8);
                    var gold = GColor.FromArgb(255, 208, 156, 62);
                    g.Clear(ivory);

                    // Outer walnut frame & inner gold accent border strictly outside quiet zone
                    using (var outerPen = new Pen(espresso, 14f))
                    using (var innerPen = new Pen(gold, 5f))
                    using (var modBrush = new SolidBrush(espresso))
                    using (var goldBrush = new SolidBrush(gold))
                    using (var fTitle = new GFont("Impact", 36f, GFontStyle.Bold, GraphicsUnit.Pixel))
                    using (var fSub = new GFont("Arial", 22f, GFontStyle.Bold, GraphicsUnit.Pixel))
                    using (var fFoot = new GFont("Arial", 24f, GFontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        var sfC = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                        { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        g.DrawRectangle(outerPen, 7f, 7f, W - 14f, H - 14f);
                        g.DrawRectangle(innerPen, 20f, 20f, W - 40f, H - 40f);

                        // Header
                        g.DrawString("LA ESQUINA DE CHIHUAS", fTitle, modBrush, new RectangleF(24f, 34f, W - 48f, 48f), sfC);
                        g.DrawString("RESTO-BAR  ·  EST. 2017", fSub, goldBrush, new RectangleF(24f, 78f, W - 48f, 30f), sfC);

                        // Crisp pixel-aligned QR matrix
                        g.SmoothingMode = SmoothingMode.None;
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.PixelOffsetMode = PixelOffsetMode.Default;

                        using (var quietBg = new SolidBrush(GColor.White))
                        {
                            g.FillRectangle(quietBg, qrX, qrY, cardSize, cardSize);
                        }
                        int ox = qrX + quietModules * modSize;
                        int oy = qrY + quietModules * modSize;
                        for (int r = 0; r < n; r++)
                        {
                            for (int c = 0; c < n; c++)
                            {
                                if (qr[r, c])
                                {
                                    g.FillRectangle(modBrush, ox + c * modSize, oy + r * modSize, modSize, modSize);
                                }
                            }
                        }

                        // Subtle gold frame outside the 4-module quiet zone
                        g.DrawRectangle(innerPen, qrX - 3, qrY - 3, cardSize + 6, cardSize + 6);

                        // Footer
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        int footY = qrY + cardSize + 20;
                        g.DrawString("ESCANEA · GOOGLE MAPS", fFoot, modBrush, new RectangleF(24f, footY, W - 48f, 40f), sfC);
                    }
                    bmp.Save(ChihuasQrPlaqueTexPath, ImageFormat.Png);
                }
            }

            // 4. Esteban Hernández polo chest emblem: T_CH_Esteban_ChestLogo.png (256x256 transparent gold CH crest)
            {
                const int W = 256;
                const int H = 256;
                using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    g.Clear(GColor.FromArgb(0, 0, 0, 0));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    var gold = GColor.FromArgb(255, 228, 198, 142);
                    using (var goldBrush = new SolidBrush(gold))
                    using (var goldPen = new Pen(gold, 6f))
                    using (var fCh = new GFont("Impact", 120f, GFontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        var sfC = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                        { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        DrawDiamondBar(g, goldBrush, null, 24f, 36f, W - 48f, 8f, 14f);
                        g.DrawString("CH", fCh, goldBrush, new RectangleF(16f, 56f, W - 32f, 144f), sfC);
                        DrawDiamondBar(g, goldBrush, null, 24f, 208f, W - 48f, 8f, 14f);
                    }
                    bmp.Save(EstebanChestLogoTexPath, ImageFormat.Png);
                }
            }
        }

        private static void UpgradeChihuasStorefrontEntrance(
            Transform bldgRoot,
            Transform chihuasShellRoot,
            Material clearGlassMat,
            Material aluminumMat,
            Material darkWoodMatteMat)
        {
            Material extCutoutMat = CreateOrGetAlphaClipMat($"{MatDir}/CH_ExtSign_Cutout.mat", ChihuasExtSignCutoutTexPath, 0.42f, 0.32f);
            Material extHaloMat = CreateOrGetAdditiveGlowMat($"{MatDir}/CH_ExtSign_Halo.mat", ChihuasExtSignHaloTexPath, new UColor(1.00f, 0.80f, 0.24f), 1.45f);
            Material qrPlaqueMat = CreateOrGetTexMat($"{MatDir}/CH_QrPlaque_GoogleMaps.mat", ChihuasQrPlaqueTexPath, 0.20f, Vector2.one, UColor.white);
            // Make sure QR texture stays Point-filtered on material usage too
            var qrTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ChihuasQrPlaqueTexPath);
            if (qrTex != null) qrTex.filterMode = FilterMode.Point;

            // 1. South/Left glass door leaf (side of Grupo Billemex) -> ALWAYS CLOSED (0 deg)
            Transform dS = bldgRoot.Find("EsqChihuas_DoorLeaf_S_Pivot");
            if (dS != null)
            {
                dS.localRotation = Quaternion.Euler(0f, 0f, 0f);
                Transform sGlass = dS.Find("EsqChihuas_DoorLeaf_S_Glass");
                if (sGlass != null)
                {
                    var sc = sGlass.GetComponent<Collider>();
                    if (sc != null) sc.enabled = true;
                }
                var oldCtrl = dS.GetComponent<StorefrontDoorScheduleController>();
                if (oldCtrl != null) UnityEngine.Object.DestroyImmediate(oldCtrl);
            }

            // 2. North/Right glass door leaf (side of México Mágico) -> OPEN 88 deg (1PM-2AM), CLOSED 0 deg (2AM-1PM) + Gold Logo
            StorefrontDoorScheduleController doorCtrl = null;
            Transform dN = bldgRoot.Find("EsqChihuas_DoorLeaf_N_Pivot");
            if (dN != null)
            {
                dN.localRotation = Quaternion.Euler(0f, 88f, 0f);
                Transform nGlass = dN.Find("EsqChihuas_DoorLeaf_N_Glass");
                BoxCollider nCol = null;
                if (nGlass != null)
                {
                    nCol = nGlass.GetComponent<BoxCollider>();
                    if (nCol != null)
                    {
                        nCol.enabled = true;
                        // Slightly extend Westward (toward Z=-17.71) when closed to seal the 2cm gap with the South leaf
                        nCol.size = new Vector3(1.0f, 1.0f, 1.054f);
                        nCol.center = new Vector3(0f, 0f, -0.027f);
                    }
                }

                // Remove old logo quads if present (entrance glass door kept completely clean per user request!)
                var oldLogoOut = dN.Find("EsqChihuas_DoorLogo_Out");
                if (oldLogoOut != null) UnityEngine.Object.DestroyImmediate(oldLogoOut.gameObject);
                var oldLogoIn = dN.Find("EsqChihuas_DoorLogo_In");
                if (oldLogoIn != null) UnityEngine.Object.DestroyImmediate(oldLogoIn.gameObject);

                doorCtrl = dN.GetComponent<StorefrontDoorScheduleController>();
                if (doorCtrl == null) doorCtrl = dN.gameObject.AddComponent<StorefrontDoorScheduleController>();
                doorCtrl.linkedBusinessId = "restaurant:la-esquina-de-chihuas";
                doorCtrl.businessStatusPollIntervalSeconds = 2.0f;
                doorCtrl.openLocalYaw = 88.0f;
                doorCtrl.closedLocalYaw = 0.0f;
                doorCtrl.doorLeafCollider = nCol;
                // After closing at 02:00, main entrance closes even if player is inside — exit is ONLY via Salón 2 emergency door!
                doorCtrl.protectPlayerInteriorExit = false;
                doorCtrl.interiorSafeBoundsCenter = new Vector3(-31.80f, 2.20f, -21.10f);
                doorCtrl.interiorSafeBoundsSize = new Vector3(39.60f, 4.40f, 15.60f);
                doorCtrl.closedLightIntensityMultiplier = 0.14f;
                doorCtrl.closedLightRangeMultiplier = 0.72f;
                doorCtrl.closedFixtureEmissionMultiplier = 0.06f;
                doorCtrl.closedFixtureBaseColorMultiplier = 0.30f;
                doorCtrl.closedSignGlowMultiplier = 0.08f;
            }

            // 3. Upgrade Sign_EsqChihuas_Wall: remove flat yellow box & build backlit espresso cutout sign directly on cream wall!
            Transform oldSign = bldgRoot.Find("Sign_EsqChihuas_Wall");
            if (oldSign != null) UnityEngine.Object.DestroyImmediate(oldSign.gameObject);

            var signRoot = new GameObject("Sign_EsqChihuas_Wall");
            signRoot.transform.SetParent(bldgRoot, false);
            signRoot.transform.localPosition = new Vector3(-11.918f, 2.64f, -17.70f);

            var haloQuad = CreateQuad("EsqChihuas_WallHalo", signRoot.transform,
                new Vector3(0.005f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector2(1.64f, 0.56f), extHaloMat);
            var cutoutQuad = CreateQuad("EsqChihuas_WallFace", signRoot.transform,
                new Vector3(0.036f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector2(1.52f, 0.51f), extCutoutMat);

            var glowLightGo = new GameObject("EsqChihuas_WallGlowLight");
            glowLightGo.transform.SetParent(signRoot.transform, false);
            glowLightGo.transform.localPosition = new Vector3(0.36f, -0.02f, 0f);
            var glowLight = glowLightGo.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = new UColor(1.0f, 0.76f, 0.28f, 1f);
            glowLight.intensity = 1.45f;
            glowLight.range = 3.8f;
            glowLight.enabled = false;
            glowLight.shadows = LightShadows.None;
            glowLight.renderMode = LightRenderMode.Auto;

            var signGlow = signRoot.AddComponent<IlluminatedSignGlowController>();
            signGlow.baseEmissiveMaterial = null; // keep cutout espresso face crisp; haloFadeRenderers drives golden backlight!
            signGlow.emissiveRenderers = System.Array.Empty<Renderer>();
            signGlow.haloFadeRenderers = new Renderer[] { haloQuad.GetComponent<Renderer>() };
            signGlow.haloBaseColor = new UColor(1.0f, 0.80f, 0.24f, 1f);
            signGlow.dayHaloIntensity = 0.85f;
            signGlow.nightHaloIntensity = 1.45f;
            signGlow.nightGlowLights = new Light[] { glowLight };
            signGlow.nightLightColor = new UColor(1.0f, 0.76f, 0.28f, 1f);
            signGlow.nightLightIntensity = 1.45f;
            signGlow.nightLightRange = 3.8f;
            signGlow.SetBusinessOpenMultiplier(1.0f);

            // 4. Opción A: Crisp QR Code plaque on adjacent cream wall (EsqChihuas_PortalFrame_N, between door & México Mágico)
            Transform oldQr = bldgRoot.Find("EsqChihuas_QRPlaque");
            if (oldQr != null) UnityEngine.Object.DestroyImmediate(oldQr.gameObject);

            Transform qrRoot = CreateGroup("EsqChihuas_QRPlaque", bldgRoot);
            qrRoot.localPosition = new Vector3(-11.912f, 1.54f, -16.60f);
            CreateBox("EsqChihuas_QRBacking", qrRoot, new Vector3(-0.001f, 0f, 0f), new Vector3(0.010f, 0.41f, 0.34f), darkWoodMatteMat, keepCollider: false);
            CreateQuad("EsqChihuas_QRFace", qrRoot, new Vector3(0.006f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.32f, 0.388f), qrPlaqueMat);

            // 5. Wire Chihuas interior lighting, emissives, surfaces & BOTH exterior signs (wall + rooftop marquee) to the scheduled door controller!
            if (doorCtrl != null)
            {
                Transform marqueeTr = bldgRoot.Find("Sign_EsqChihuas_RooftopMarquee");
                var marqueeGlow = marqueeTr != null ? marqueeTr.GetComponent<IlluminatedSignGlowController>() : null;
                if (marqueeGlow != null)
                {
                    doorCtrl.managedIlluminatedSigns = new IlluminatedSignGlowController[] { signGlow, marqueeGlow };
                }
                else
                {
                    doorCtrl.managedIlluminatedSigns = new IlluminatedSignGlowController[] { signGlow };
                }
                doorCtrl.BindInteriorLightingFromRoot(chihuasShellRoot);
                doorCtrl.SetClosedImmediate(false);
            }
        }

        private static void BuildEstebanDoormanNpc(
            Transform bldgRoot,
            Material chromeMat,
            Material blackLeatherMat)
        {
            Transform oldNpc = bldgRoot.Find("Chihuas_EstebanDoorman");
            if (oldNpc != null) UnityEngine.Object.DestroyImmediate(oldNpc.gameObject);
            Transform oldStool = bldgRoot.Find("CH_Esteban_Stool");
            if (oldStool != null) UnityEngine.Object.DestroyImmediate(oldStool.gameObject);

            // 1. Chrome backless round barstool matching Apr 2022 photo (seated Y = 0.20 sidewalk top)
            var stoolGo = new GameObject("CH_Esteban_Stool");
            stoolGo.transform.SetParent(bldgRoot, false);
            stoolGo.transform.localPosition = new Vector3(-11.58f, FloorTopY, -18.44f);
            stoolGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Round black padded vinyl cushion (top at 0.60m above floor matching tall barstool sit!)
            var seat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            seat.name = "Stool_Cushion";
            seat.transform.SetParent(stoolGo.transform, false);
            seat.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            seat.transform.localScale = new Vector3(0.35f, 0.040f, 0.35f);
            seat.GetComponent<Renderer>().sharedMaterial = blackLeatherMat;
            UnityEngine.Object.DestroyImmediate(seat.GetComponent<Collider>());

            // Chrome underside rim pan
            var pan = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pan.name = "Stool_RimPan";
            pan.transform.SetParent(stoolGo.transform, false);
            pan.transform.localPosition = new Vector3(0f, 0.515f, 0f);
            pan.transform.localScale = new Vector3(0.33f, 0.012f, 0.33f);
            pan.GetComponent<Renderer>().sharedMaterial = chromeMat;
            UnityEngine.Object.DestroyImmediate(pan.GetComponent<Collider>());

            // 4 slightly splayed slim chrome legs
            for (int i = 0; i < 4; i++)
            {
                float ang = (45f + i * 90f) * Mathf.Deg2Rad;
                Vector3 topP = new Vector3(Mathf.Cos(ang) * 0.12f, 0.51f, Mathf.Sin(ang) * 0.12f);
                Vector3 botP = new Vector3(Mathf.Cos(ang) * 0.21f, 0.00f, Mathf.Sin(ang) * 0.21f);
                Vector3 midP = 0.5f * (topP + botP);
                Vector3 legDir = topP - botP;
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leg.name = $"Stool_Leg_{i}";
                leg.transform.SetParent(stoolGo.transform, false);
                leg.transform.localPosition = midP;
                leg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, legDir.normalized);
                leg.transform.localScale = new Vector3(0.022f, legDir.magnitude * 0.5f, 0.022f);
                leg.GetComponent<Renderer>().sharedMaterial = chromeMat;
                UnityEngine.Object.DestroyImmediate(leg.GetComponent<Collider>());
            }

            // Chrome circular footrest ring at Y = 0.19m (16 segments)
            const int ringSegs = 16;
            const float ringR = 0.185f;
            const float ringY = 0.19f;
            for (int s = 0; s < ringSegs; s++)
            {
                float a0 = (s / (float)ringSegs) * Mathf.PI * 2f;
                float a1 = ((s + 1) / (float)ringSegs) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * ringR, ringY, Mathf.Sin(a0) * ringR);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * ringR, ringY, Mathf.Sin(a1) * ringR);
                Vector3 segDir = p1 - p0;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                seg.name = $"Stool_Ring_{s}";
                seg.transform.SetParent(stoolGo.transform, false);
                seg.transform.localPosition = 0.5f * (p0 + p1);
                seg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, segDir.normalized);
                seg.transform.localScale = new Vector3(0.018f, segDir.magnitude * 0.54f, 0.018f);
                seg.GetComponent<Renderer>().sharedMaterial = chromeMat;
                UnityEngine.Object.DestroyImmediate(seg.GetComponent<Collider>());
            }

            // 2. Esteban Hernández male Bobblehead NPC (all-black polo & pants, gold CH crest on left chest, no mask!)
            var estebanGo = new GameObject("Chihuas_EstebanDoorman");
            estebanGo.transform.SetParent(bldgRoot, false);
            estebanGo.transform.localPosition = new Vector3(-11.58f, FloorTopY, -18.44f);
            estebanGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // Facing East (+X) onto Av. Benito Juárez

            var bobble = estebanGo.AddComponent<MyVirtualCommunity.Character.BobbleheadCharacter>();
            bobble.Initialize(MyVirtualCommunity.Character.BobbleheadConfig.CreateEstebanChihuasConfig());

            var anim = estebanGo.AddComponent<MyVirtualCommunity.Character.BobbleheadAnimator>();
            anim.SetAttendantMode(true);
            anim.CacheInitialPoses(forceRecache: true);
            anim.ForcePoseDirect();

            // Attach golden CH crest to his LEFT chest (-X on Torso when facing +Z)
            Material chestLogoMat = CreateOrGetAlphaClipMat($"{MatDir}/CH_Esteban_ChestLogo.mat", EstebanChestLogoTexPath, 0.35f, 0.45f);
            if (bobble.Torso != null)
            {
                CreateQuad("Esteban_ChestLogo", bobble.Torso,
                    new Vector3(-0.088f, 0.062f, 0.200f),
                    Quaternion.Euler(-4f, 196f, 0f),
                    new Vector2(0.070f, 0.070f),
                    chestLogoMat);
            }

            var cap = estebanGo.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.84f, 0f);
            cap.radius = 0.24f;
            cap.height = 1.68f;

            var point = estebanGo.AddComponent<InteractionPoint>();
            point.category = InteractionCategory.StorefrontAttendant;
            point.characterId = EstebanChihuasDoormanController.CharacterId;
            point.characterName = "Esteban Hernández";
            point.characterRole = "Encargado de Entrada · La Esquina de Chihuas";
            point.avatar = "[Esteban]";
            point.actorArchetype = "business_attendant";
            point.hasEmploymentSchedule = true;
            point.canEnterOffDuty = true;
            point.isWitness = false;
            point.canInteract = true;
            point.interactionRadius = 2.4f; // Reduced personal-space radius (vs. 5.0m for Óptica Fashion)
            point.landmarkId = "restaurant:la-esquina-de-chihuas";
            point.title = "Esteban Hernández — La Esquina de Chihuas";
            point.subtitle = "Encargado de entrada · Diario 13:00–02:00 (retiro 01:55)";
            point.address = "Av. Benito Juárez, Centro, 32000 Juárez, Chih.";
            point.description = "Encargado de entrada de La Esquina de Chihuas. Atiende de forma seria y amable exclusivamente dudas sobre horarios y servicios del establecimiento.";
            point.suggestedPromptsEn = new[]
            {
                "What are the operating hours for La Esquina de Chihuas?",
                "Is La Esquina de Chihuas open right now?",
                "What food, drinks, and services does La Esquina de Chihuas offer?",
                "Where is La Esquina de Chihuas located?"
            };
            point.suggestedPromptsEs = new[]
            {
                "¿Cuál es el horario de La Esquina de Chihuas?",
                "¿Está abierto La Esquina de Chihuas en este momento?",
                "¿Qué servicios, comida y bebidas ofrecen en La Esquina de Chihuas?",
                "¿Dónde se ubica La Esquina de Chihuas?"
            };

            Transform dN = bldgRoot.Find("EsqChihuas_DoorLeaf_N_Pivot");
            var northDoorCtrl = dN != null ? dN.GetComponent<StorefrontDoorScheduleController>() : null;

            var ctrl = estebanGo.AddComponent<EstebanChihuasDoormanController>();
            ctrl.Configure(bobble, anim, point, cap, stoolGo.transform, northDoorCtrl);
            // Save canonical neutral limb rotations into BorderCorridorScene.unity (runtime Awake() applies seated pose once!)
            ctrl.ResetToNeutralStandingForSceneSave();
        }

        private static void BuildChihuasAmbientAudio(Transform bldgRoot, Transform chihuasShellRoot)
        {
            AudioClip t1 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chihuas/chihuas_rock_latino_01.wav");
            AudioClip t2 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chihuas/chihuas_rock_latino_02.wav");
            AudioClip rt = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chihuas/chihuas_room_tone.wav");

            Transform audioGrp = CreateGroup("CH_AmbientAudio", chihuasShellRoot);

            GameObject MakeSpeaker(string name, Vector3 pos, out AudioSource src, out AudioLowPassFilter lpf)
            {
                var go = new GameObject(name);
                go.transform.SetParent(audioGrp, false);
                go.transform.localPosition = pos;
                src = go.AddComponent<AudioSource>();
                lpf = go.AddComponent<AudioLowPassFilter>();
                lpf.cutoffFrequency = 22000f;
                return go;
            }

            MakeSpeaker("CH_Speaker_Salon1", new Vector3(-25.5f, 3.6f, -19.5f), out var s1, out var f1);
            MakeSpeaker("CH_Speaker_Salon2", new Vector3(-46.5f, 3.6f, -25.4f), out var s2, out var f2);
            var rtGo = new GameObject("CH_RoomTone_Source");
            rtGo.transform.SetParent(audioGrp, false);
            rtGo.transform.localPosition = new Vector3(-30.0f, 2.2f, -19.5f);
            var rtSrc = rtGo.AddComponent<AudioSource>();

            Transform dN = bldgRoot.Find("EsqChihuas_DoorLeaf_N_Pivot");
            var doorCtrl = dN != null ? dN.GetComponent<StorefrontDoorScheduleController>() : null;

            var audioCtrl = chihuasShellRoot.gameObject.AddComponent<ChihuasAmbientAudioController>();
            var tracks = (t1 != null && t2 != null) ? new[] { t1, t2 } : (t1 != null ? new[] { t1 } : System.Array.Empty<AudioClip>());
            audioCtrl.Configure(tracks, rt, s1, f1, s2, f2, rtSrc, doorCtrl);
        }

        // =========================================================================
        // VERIFICATION CHECKS (8/8) & SCREENSHOTS
        // =========================================================================
        private static bool RunVerificationChecks()
        {
            int passed = 0;
            int total = 0;
            void Check(string label, bool cond)
            {
                total++;
                if (cond) { passed++; Debug.Log($"[ChihuasShellVerify] PASS: {label}"); }
                else { Debug.LogError($"[ChihuasShellVerify] FAIL: {label}"); }
            }

            Physics.SyncTransforms();

            // 1. Strict idempotency & old interior removed
            int rootCount = 0;
            foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
                if (tr != null && tr.gameObject.scene.IsValid() && tr.name == ShellRootName) rootCount++;
            Check($"Single {ShellRootName} instance & old interior cleared",
                rootCount == 1 && GameObject.Find("LaEsquinaDeChihuas_Interior_Root") == null);

            // 2. Av. Juárez double glass entrance doors present (1.50m at Z=-18.45..-16.95)
            //    South leaf ALWAYS closed (0°), North leaf open (88°) with StorefrontDoorScheduleController & gold logo!
            GameObject dS = GameObject.Find("EsqChihuas_DoorLeaf_S_Pivot");
            GameObject dN = GameObject.Find("EsqChihuas_DoorLeaf_N_Pivot");
            var dNCtrl = dN != null ? dN.GetComponent<StorefrontDoorScheduleController>() : null;
            bool dSClosed = dS != null && Mathf.Abs(Mathf.DeltaAngle(dS.transform.localEulerAngles.y, 0f)) < 1.0f;
            bool dNOpen = dN != null && Mathf.Abs(Mathf.DeltaAngle(dN.transform.localEulerAngles.y, 88f)) < 1.0f;
            Check("Av. Juárez double glass doors (1.50m): S closed (0°), N open (88°), schedule controller wired",
                dS != null && dN != null &&
                Mathf.Abs(dN.transform.position.z - dS.transform.position.z - 1.50f) < 0.02f &&
                dSClosed && dNOpen &&
                dNCtrl != null &&
                dNCtrl.linkedBusinessId == "restaurant:la-esquina-de-chihuas");

            // 3. Entry Pasillo + Puerta Negra Doble + 1.54m stacked-stone L-booth pocket + yellow saliente
            GameObject entryStoneGo = GameObject.Find("CH_Entry_StackedStone");
            GameObject entrySaliente = GameObject.Find("CH_Entry_SouthSaliente");
            GameObject entryExitSign = GameObject.Find("CH_Entry_ExitSign");
            GameObject stoneNorthPier = GameObject.Find("CH_Entry_StoneBack_N");
            float boothPocketW = stoneNorthPier != null ? stoneNorthPier.GetComponent<Renderer>().bounds.size.z : 0f;
            Check("Pasillo, Puerta Negra Doble, EXIT sign, 1.54m L-booth stacked-stone pocket & saliente present",
                GameObject.Find("CH_EntryPasillo_Floor") != null &&
                GameObject.Find("CH_Entry_BlackDoorLeaf_S_Pivot") != null &&
                GameObject.Find("CH_Entry_BlackDoorLeaf_N_Pivot") != null &&
                entryStoneGo != null && entrySaliente != null && entryExitSign != null &&
                boothPocketW >= 1.50f &&
                GameObject.Find("CH_EastRestoBar_Cutout") != null);

            // 4. Exterior 413 C. Ignacio Mariscal sealed closed cleanly
            GameObject ext413Door = GameObject.Find("WM_Mariscal_413_ClosedDoor");
            GameObject ext413Solid = GameObject.Find("WM_Mariscal_413_InteriorSolid");
            Check("413 C. Ignacio Mariscal sealed closed externally (no fake interior EXIT door)",
                ext413Door != null && ext413Solid != null && GameObject.Find("CH_Z6_ExitDoor_LeafS_Pivot") == null);

            // 5. 175 Azucenas exterior emergency door aligns directly with interior panic-bar door (X = -42.75, Z = -28.80!)
            bool azHit = Physics.Raycast(new Vector3(-42.75f, 1.20f, -27.40f), Vector3.back, out var hAz, 2.5f)
                && hAz.collider != null && hAz.collider.gameObject.name == "CH_Azucenas_EmergencyExitDoor";
            Debug.Log($"  [175 AZUCENAS RAYCAST] hit={hAz.collider?.gameObject.name} at {hAz.point}");
            Check("175 Azucenas interior emergency exit door aligned at X=-42.75, Z=-28.80", azHit);

            // 6. FULL unobstructed capsule walkability (r=0.32m):
            //    Av. Benito Juárez -> Pasillo -> Open Puerta Negra Doble -> L-Booth Alcove -> Salón 1
            //    -> STRAIGHT through BAÑOS Corridor -> Open Glass Door -> LEFT TURN directly into Salón 2 (Barra 1 & 175 Azucenas)
            float r = 0.32f;
            Vector3[] walkPts =
            {
                new Vector3(-11.00f, FloorTopY, -17.33f), // Outside Av. Benito Juárez (aligned with open North leaf!)
                new Vector3(-12.50f, FloorTopY, -17.33f), // Through open North glass door into Pasillo
                new Vector3(-14.00f, FloorTopY, -17.72f), // Mid Entry Pasillo
                new Vector3(-15.45f, FloorTopY, -17.73f), // Through open Puerta Negra Doble!
                new Vector3(-16.65f, FloorTopY, -17.73f), // Inside entry alcove past yellow saliente
                new Vector3(-17.85f, FloorTopY, -17.73f), // Entering Salón 1 cleanly past Entry L-booth divider!
                new Vector3(-19.20f, FloorTopY, -19.40f), // Salón 1 East end facing RESTO-BAR wall
                new Vector3(-24.50f, FloorTopY, -19.40f), // In front of lengthened Barra 2
                new Vector3(-24.50f, FloorTopY, -18.42f), // North aisle behind Barra 2 barstools
                new Vector3(-28.50f, FloorTopY, -18.42f), // North aisle behind Barra 2 West barstools
                new Vector3(-29.85f, FloorTopY, -19.40f), // In front of Audio Rack corner
                new Vector3(-32.20f, FloorTopY, -20.10f), // In front of protruding Open Kitchen window
                new Vector3(-33.50f, FloorTopY, -19.45f), // In front of clean West wall (future Mapa)
                new Vector3(-34.20f, FloorTopY, BanosCorrMidZ), // In front of narrowed BAÑOS archway
                new Vector3(-35.20f, FloorTopY, BanosCorrMidZ), // Entering BAÑOS corridor East end
                new Vector3(-37.80f, FloorTopY, BanosCorrMidZ), // Mid BAÑOS corridor (past WC doors & niche)
                new Vector3(-40.40f, FloorTopY, BanosCorrMidZ), // West BAÑOS corridor approaching glass door
                new Vector3(-39.28f, FloorTopY, -21.31f),       // Straight through relocated open glass doorway (centered in 0.93m opening!)
                new Vector3(-40.55f, FloorTopY, BanosCorrMidZ), // Zona 1 antecámara between night mural & stone wall
                new Vector3(-42.50f, FloorTopY, BanosCorrMidZ), // Inside entry mouth (past glass door!)
                new Vector3(-42.50f, FloorTopY, SwNorthWallZ),  // LEFT TURN SOUTH through Salón 2 North portal!
                new Vector3(-43.55f, FloorTopY, -23.00f),       // Inside portal, cleanly East of North alcove booth
                new Vector3(-43.55f, FloorTopY, -24.15f),       // North cross-aisle
                new Vector3(-46.00f, FloorTopY, -24.15f),       // Center dining aisle (North)
                new Vector3(-46.00f, FloorTopY, -26.25f),       // Center dining aisle (Mid)
                new Vector3(-43.60f, FloorTopY, -27.80f),       // SE walkway around East booth chairs
                new Vector3(-42.75f, FloorTopY, -28.32f),       // Salón 2 right in front of 175 Azucenas door
            };
            bool walkOk = true;
            foreach (Vector3 pt in walkPts)
            {
                Collider[] hits = Physics.OverlapCapsule(
                    new Vector3(pt.x, pt.y + r + 0.05f, pt.z),
                    new Vector3(pt.x, pt.y + 1.80f - r - 0.05f, pt.z),
                    r, ~0, QueryTriggerInteraction.Ignore);
                foreach (var h in hits)
                {
                    if (h != null && h.enabled && !h.isTrigger)
                    {
                        Debug.LogError($"  [WALK OBSTACLE] at {pt}: '{h.gameObject.name}'");
                        walkOk = false;
                    }
                }
            }
            Check("Unobstructed walkability Av. Juárez -> Pasillo -> Puerta Negra Doble -> Salón 1 -> BAÑOS -> Salón 2 -> Azucenas (r=0.32m)", walkOk);

            // 7. Exact floor grounding (0.20) & headroom (pasillo 2.75 / alcove 2.90 / corridor 2.40 / Salón 1 & 2 4.31m)
            bool GroundAndHeadroom(float x, float z, float expectedClear)
            {
                bool gOk = Physics.Raycast(new Vector3(x, 1.5f, z), Vector3.down, out var gh, 2.0f)
                    && Mathf.Abs(gh.point.y - FloorTopY) < 0.005f;
                bool cOk = Physics.Raycast(new Vector3(x, 1.0f, z), Vector3.up, out var ch, 6.0f)
                    && Mathf.Abs((ch.point.y - FloorTopY) - expectedClear) < 0.14f;
                Debug.Log($"  [G/H] ({x:F1},{z:F1}) floor={gh.point.y:F2} clear={(ch.point.y - FloorTopY):F2}m (exp {expectedClear:F2}m)");
                return gOk && cOk;
            }
            Check("Exact floor grounding (0.20) & headroom (pasillo 2.75 / alcove 2.90 / Salón 1 & 2 4.31 / corridor 2.40m)",
                GroundAndHeadroom(-13.8f, -17.72f, 2.75f) &&
                GroundAndHeadroom(-16.6f, -17.73f, 2.90f) &&
                GroundAndHeadroom(-24.0f, -20.45f, 4.31f) &&
                GroundAndHeadroom(-37.8f, BanosCorrMidZ, 2.40f) &&
                GroundAndHeadroom(-42.5f, BanosCorrMidZ, 2.40f) &&
                GroundAndHeadroom(-46.0f, -26.25f, 4.31f));

            // 8. Persistent mesh assets + closed Salón 2 North wall + continuous Kitchen/Rack/Barra 2 + both bartender aisles open
            GameObject canopyGo = GameObject.Find("CH_Bar1_CurvedCanopy");
            GameObject lobesGo = GameObject.Find("CH_Hall_CeilingLobes");
            GameObject brickGo = GameObject.Find("CH_SouthWall_SteppedBrick");
            GameObject eastStoneGo = GameObject.Find("CH_EastWall_StackedStone");
            GameObject northStoneGo = GameObject.Find("CH_NorthWall_StackedStone");
            GameObject entryBrickGo = GameObject.Find("CH_Entry_SteppedBrick");
            GameObject b2CanopyGo = GameObject.Find("CH_Bar2_CurvedCanopy");
            GameObject s1StoneGo = GameObject.Find("CH_Salon1_SouthStone");
            GameObject s1LobesGo = GameObject.Find("CH_Salon1_CeilingLobes");
            bool assetsSaved =
                IsSavedAsset(canopyGo) && IsSavedAsset(lobesGo) && IsSavedAsset(brickGo) &&
                IsSavedAsset(eastStoneGo) && IsSavedAsset(northStoneGo) && IsSavedAsset(entryStoneGo) &&
                IsSavedAsset(entryBrickGo) && IsSavedAsset(b2CanopyGo) && IsSavedAsset(s1StoneGo) && IsSavedAsset(s1LobesGo);

            GameObject bt = GameObject.Find("Chihuas_Bar1_BartenderStation");
            bool btClear = bt != null && !Physics.CheckCapsule(
                bt.transform.position + Vector3.up * 0.35f,
                bt.transform.position + Vector3.up * 1.40f, 0.26f);
            GameObject bt2 = GameObject.Find("Chihuas_Bar2_BartenderStation");
            bool bt2Clear = bt2 != null && !Physics.CheckCapsule(
                bt2.transform.position + Vector3.up * 0.35f,
                bt2.transform.position + Vector3.up * 1.40f, 0.26f);
            GameObject cook = GameObject.Find("Chihuas_Kitchen_CookStation");
            bool cookClear = cook != null && !Physics.CheckCapsule(
                cook.transform.position + Vector3.up * 0.35f,
                cook.transform.position + Vector3.up * 1.40f, 0.26f);
            bool entryOpen = !Physics.CheckCapsule(
                new Vector3(-49.90f, FloorTopY + 0.35f, -22.52f),
                new Vector3(-49.90f, FloorTopY + 1.40f, -22.52f), 0.25f);
            bool fase3ClosedToggleOk = false;
            if (dNCtrl != null)
            {
                dNCtrl.SetClosedImmediate(true);
                bool isClosedNow = Mathf.Abs(Mathf.DeltaAngle(dN.transform.localEulerAngles.y, 0f)) < 1.0f &&
                                   dNCtrl.CurrentLightingOpenFactor < 0.01f;
                dNCtrl.SetClosedImmediate(false);
                bool isOpenAgain = Mathf.Abs(Mathf.DeltaAngle(dN.transform.localEulerAngles.y, 88f)) < 1.0f &&
                                   dNCtrl.CurrentLightingOpenFactor > 0.99f;
                fase3ClosedToggleOk = isClosedNow && isOpenAgain;
            }
            GameObject estebanGo = GameObject.Find("Chihuas_EstebanDoorman");
            GameObject estebanStoolGo = GameObject.Find("CH_Esteban_Stool");
            var estebanPt = estebanGo != null ? estebanGo.GetComponent<InteractionPoint>() : null;
            var estebanCtrl = estebanGo != null ? estebanGo.GetComponent<EstebanChihuasDoormanController>() : null;
            bool estebanOk = false;
            if (estebanGo != null && estebanStoolGo != null && estebanPt != null && estebanCtrl != null)
            {
                bool radiusOk = Mathf.Abs(estebanPt.interactionRadius - 2.4f) < 0.01f;
                estebanCtrl.ApplyAuthoritativeStateForVerification(onDuty: false, immediate: true);
                bool offDutyOk = estebanCtrl.IsOffDuty && !estebanCtrl.CanAcceptPlayerInteraction() && estebanGo.transform.localPosition.x < -18f;

                // Simulate runtime CacheTransformReferences() (where LeftLegRoot becomes Thigh_L!) and verify NO double hip/thigh rotation!
                var estebanBobble = estebanGo.GetComponent<MyVirtualCommunity.Character.BobbleheadCharacter>();
                if (estebanBobble != null) estebanBobble.CacheTransformReferences();
                estebanCtrl.ApplyAuthoritativeStateForVerification(onDuty: true, immediate: true);
                Transform hL = estebanBobble != null && estebanBobble.VisualRoot != null ? estebanBobble.VisualRoot.Find("Pelvis/Left_Leg_Root") : null;
                Transform tL = hL != null ? hL.Find("Thigh_L") : null;
                Transform cL = tL != null ? tL.Find("Calf_L") : null;
                float hipAng = hL != null ? Mathf.DeltaAngle(0f, hL.localEulerAngles.x) : -999f;
                float thighAng = tL != null ? Mathf.DeltaAngle(0f, tL.localEulerAngles.x) : -999f;
                float calfAng = cL != null ? Mathf.DeltaAngle(0f, cL.localEulerAngles.x) : -999f;
                bool singleRotOk = Mathf.Abs(hipAng - (-72f)) < 1.0f && Mathf.Abs(thighAng) < 1.0f && Mathf.Abs(calfAng - 68f) < 1.0f;
                Debug.Log($"  [ESTEBAN RUNTIME POSE CHECK] hip={hipAng:F1} thigh={thighAng:F1} calf={calfAng:F1} singleRotOk={singleRotOk}");

                bool onDutyOk = !estebanCtrl.IsOffDuty && estebanCtrl.CanAcceptPlayerInteraction() && estebanGo.transform.localPosition.x > -12f;
                estebanCtrl.ResetToNeutralStandingForSceneSave();
                bool neutralSavedOk = hL == null || (Mathf.Abs(Mathf.DeltaAngle(0f, hL.localEulerAngles.x)) < 0.5f && Mathf.Abs(Mathf.DeltaAngle(0f, tL.localEulerAngles.x)) < 0.5f);
                estebanOk = radiusOk && offDutyOk && onDutyOk && singleRotOk && neutralSavedOk && GameObject.Find("Esteban_ChestLogo") != null;
            }
            // Also verify 175 Azucenas one-way emergency door + Rock Latino ambient audio controller
            var azDoorGo = GameObject.Find("CH_Azucenas_EmergencyDoor_Pivot");
            var azDoorCtrl = azDoorGo != null ? azDoorGo.GetComponent<ChihuasEmergencyExitDoorController>() : null;
            bool azDoorOk = false;
            if (azDoorCtrl != null)
            {
                bool outsideRejected = !azDoorCtrl.IsPlayerInInsideRange(new Vector3(-42.75f, 0.2f, -29.60f));
                bool insideAccepted = azDoorCtrl.IsPlayerInInsideRange(new Vector3(-42.75f, 0.2f, -28.00f));
                azDoorCtrl.SetOpenImmediateForVerification(true);
                bool openPassClear = !Physics.CheckCapsule(
                    new Vector3(-42.75f, FloorTopY + 0.36f, -28.90f),
                    new Vector3(-42.75f, FloorTopY + 1.40f, -28.90f), 0.28f);
                azDoorCtrl.SetOpenImmediateForVerification(false);
                azDoorOk = outsideRejected && insideAccepted && openPassClear;
                Debug.Log($"  [AZUCENAS DOOR] outsideRejected={outsideRejected} insideAccepted={insideAccepted} openPassClear={openPassClear}");
            }
            var audioCtrlChk = GameObject.Find(ShellRootName)?.GetComponent<ChihuasAmbientAudioController>();
            bool audioOk = audioCtrlChk != null && audioCtrlChk.musicTracks != null && audioCtrlChk.musicTracks.Length >= 2 && audioCtrlChk.roomToneClip != null;
            Debug.Log($"  [CHIHUAS AUDIO] ok={audioOk} tracks={(audioCtrlChk?.musicTracks?.Length ?? 0)}");

            Check("All mesh assets persisted + solid Sep 2023 LOBBY wall + straight BAÑOS corridor + North portal + 3D Kitchen/Rack/9.5m Barra 2 + Fase 3 entrance/QR/dimming + Esteban NPC + audio + Azucenas exit",
                assetsSaved &&
                estebanOk &&
                azDoorOk &&
                audioOk &&
                dNCtrl != null &&
                dNCtrl.ManagedLightCount > 0 &&
                dNCtrl.ManagedEmissiveCount > 0 &&
                dNCtrl.managedIlluminatedSigns != null && dNCtrl.managedIlluminatedSigns.Length >= 2 &&
                GameObject.Find("EsqChihuas_DoorLogo_Out") == null &&
                GameObject.Find("EsqChihuas_DoorLogo_In") == null &&
                GameObject.Find("EsqChihuas_QRPlaque") != null &&
                GameObject.Find("EsqChihuas_WallHalo") != null &&
                fase3ClosedToggleOk &&
                IsSavedAsset(GameObject.Find("CH_Salon1_Chandelier_0")?.transform.Find("WovenShade")?.gameObject) &&
                GameObject.Find("CH_EastWall_MedicoBack_Solid") != null &&
                GameObject.Find("CH_EastWall_PortalDarkPost_S") == null &&
                GameObject.Find("CH_EastWall_PortalBlackHeader") == null &&
                GameObject.Find("CH_EastWall_CenterCreamPillar") != null &&
                GameObject.Find("CH_EastWall_MidLedge") != null &&
                GameObject.Find("CH_NorthWall_PortalDoorLintel") != null &&
                GameObject.Find("CH_NorthWall_ClosedEastBacking") == null &&
                GameObject.Find("CH_NorthVestibule_Floor") == null &&
                GameObject.Find("CH_BanosTurn_Floor") == null &&
                GameObject.Find("CH_BanosEntry_WestWall") != null &&
                GameObject.Find("CH_BanosZone1_SouthWall") != null &&
                GameObject.Find("CH_BanosZone1_MuralPhoto") != null &&
                GameObject.Find("CH_BanosCorr_PortalBlackHeader") != null &&
                GameObject.Find("CH_BanosCorr_PortalWoodPillar_S") != null &&
                GameObject.Find("CH_BanosCorr_PortalWoodPlinth_S") != null &&
                GameObject.Find("CH_BanosEntry_Pendant") != null &&
                GameObject.Find("CH_BanosCorr_EmergLightHousing") != null &&
                GameObject.Find("CH_BanosCorr_FireExtinguisher") == null &&
                GameObject.Find("CH_BanosCorr_RutaEvacSign") == null &&
                GameObject.Find("CH_BanosCorr_AcReturnGrille") == null &&
                GameObject.Find("Salon2_CeilingAndFurniture") != null &&
                GameObject.Find("Salon1_Furniture") != null &&
                GameObject.Find("CH_S1_Bar2Stools") != null &&
                GameObject.Find("CH_S1_SouthBoothChairs") != null &&
                GameObject.Find("CH_S1_CenterDining") != null &&
                GameObject.Find("CH_S2_Chandelier_0") != null &&
                GameObject.Find("CH_S2_Chandelier_1") != null &&
                GameObject.Find("CH_S2_EastBooths") != null &&
                GameObject.Find("CH_S2_NorthAlcoveBooths") != null &&
                GameObject.Find("CH_S2_Bar1Stools") != null &&
                GameObject.Find("CH_S2_CenterDining") != null &&
                GameObject.Find("CH_S2_SouthTV") == null &&
                GameObject.Find("CH_S2_ChihuahuaNeonMap") == null &&
                GameObject.Find("CH_Bar2_CounterBody") != null &&
                GameObject.Find("CH_Bar2_CounterEquip") != null &&
                GameObject.Find("CH_S1_BanosExitTrashBin") != null &&
                GameObject.Find("CH_Entry_TransomSlot_0") == null &&
                GameObject.Find("CH_AudioRack_Cabinet") != null &&
                GameObject.Find("CH_Kitchen_GlassPane") != null &&
                GameObject.Find("CH_Kitchen_EastGlassPane") != null &&
                GameObject.Find("CH_Kitchen_Grill") != null &&
                GameObject.Find("CH_Kitchen_ExpoCounter") != null &&
                GameObject.Find("CH_Kitchen_Fridge") != null &&
                GameObject.Find("CH_Kitchen_SwingDoor_Bot") != null &&
                GameObject.Find("CH_Salon1_MexicoMapMural") != null &&
                GameObject.Find("CH_Salon1_MapFrame") != null &&
                GameObject.Find("CH_Entry_LBooth") != null &&
                GameObject.Find("Salon1_SouthWallBooths") != null &&
                GameObject.Find("CH_S1_Gallery_JuanGabriel") != null &&
                GameObject.Find("CH_S1_Gallery_LaXCenter") != null &&
                GameObject.Find("CH_S1_Gallery_PanchoVilla") != null &&
                GameObject.Find("CH_Salon1_BanosSign") != null &&
                GameObject.Find("CH_S1_SouthMidLedge_WestCorner") != null &&
                GameObject.Find("CH_BanosCorr_GlassDoor_Pivot") != null &&
                GameObject.Find("CH_BarEndLogo_Cutout") != null &&
                GameObject.Find("CH_EastWall_Gallery_HeroLobby") != null &&
                GameObject.Find("CH_VasOVienes_Cutout") != null &&
                GameObject.Find("CH_Bar1_POS_Monitor") != null &&
                btClear && bt2Clear && cookClear && entryOpen);

            Debug.Log($"[ChihuasShellVerify] SUMMARY: {passed}/{total} checks passed.");
            return passed == total;
        }

        private static bool IsSavedAsset(GameObject go)
        {
            Mesh m = go != null ? go.GetComponent<MeshFilter>()?.sharedMesh : null;
            return m != null && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m));
        }

        private static void CaptureVerificationScreenshots()
        {
            Directory.CreateDirectory(VerifyShotsDir);
            var camGo = new GameObject("Temp_ChihuasOpenShellCam");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 280f;
            cam.clearFlags = CameraClearFlags.Skybox;

            var dNPivotGo = GameObject.Find("EsqChihuas_DoorLeaf_N_Pivot");
            var dNCtrl = dNPivotGo != null ? dNPivotGo.GetComponent<StorefrontDoorScheduleController>() : null;
            var estebanShotGo = GameObject.Find("Chihuas_EstebanDoorman");
            var estebanShotCtrl = estebanShotGo != null ? estebanShotGo.GetComponent<EstebanChihuasDoormanController>() : null;

            try
            {
                // 1. Exterior Av. Juárez facade OPEN (Esteban seated on stool, S closed, N open w/ gold logo, backlit cutout sign, QR plaque!)
                if (dNCtrl != null) dNCtrl.SetClosedImmediate(false);
                if (estebanShotCtrl != null) estebanShotCtrl.ApplyAuthoritativeStateForVerification(onDuty: true, immediate: true);
                cam.fieldOfView = 56f;
                cam.transform.position = new Vector3(-5.80f, 1.72f, -17.30f);
                cam.transform.LookAt(new Vector3(-12.00f, 1.85f, -17.40f));
                WarmupCamera(cam);
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "01_juarez_exterior_facade.png"));

                // 1e. Close-up 3/4 view of Esteban seated naturally on tall chrome backless barstool (verify legs, feet, chest logo & zero clipping!)
                cam.fieldOfView = 50f;
                cam.transform.position = new Vector3(-9.75f, 1.18f, -17.35f);
                cam.transform.LookAt(new Vector3(-11.58f, 0.96f, -18.44f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "01e_esteban_doorman_closeup.png"));

                // 1f. Preview Esteban standing up in front of his stool while talking
                if (estebanShotCtrl != null) estebanShotCtrl.ApplyStandingPreviewForVerification();
                cam.fieldOfView = 50f;
                cam.transform.position = new Vector3(-9.55f, 1.24f, -17.35f);
                cam.transform.LookAt(new Vector3(-11.30f, 1.00f, -18.44f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "01f_esteban_standing_talking.png"));
                if (estebanShotCtrl != null) estebanShotCtrl.ApplyAuthoritativeStateForVerification(onDuty: true, immediate: true);

                // 1d. Close-up of QR plaque on adjacent cream wall + open North door gold logo!
                cam.fieldOfView = 48f;
                cam.transform.position = new Vector3(-10.15f, 1.48f, -16.82f);
                cam.transform.LookAt(new Vector3(-11.95f, 1.50f, -16.76f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "01d_qr_plaque_closeup.png"));

                // 1b. Standing inside the Entry Pasillo looking West through Puerta Negra Doble into Salón 1
                cam.fieldOfView = 66f;
                cam.transform.position = new Vector3(-12.35f, 1.62f, -17.72f);
                cam.transform.LookAt(new Vector3(-24.00f, 1.65f, -17.50f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "01b_entry_pasillo_looking_west.png"));

                // 2. Mar 2017 / Video 0:22 match: looking East at 1.54m stacked-stone L-booth pocket + open Puerta Negra Doble + saliente + chandelier + TV
                cam.fieldOfView = 72f;
                cam.transform.position = new Vector3(-19.20f, 1.65f, -16.90f);
                cam.transform.LookAt(new Vector3(-15.45f, 1.62f, -17.00f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "02_entry_alcove_looking_east_mar2017.png"));

                // 2b. Foreground entry alcove South wall & upper ceiling seam (confirm zero diagonal flickering & no floating pink rod!)
                cam.fieldOfView = 68f;
                cam.transform.position = new Vector3(-18.60f, 1.85f, -16.70f);
                cam.transform.LookAt(new Vector3(-17.80f, 2.25f, -19.20f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "02b_entry_alcove_south_wall_noflicker.png"));

                // 3. Jan 2025 match: looking East across Salón 1 toward 4.25m yellow RESTO-BAR wall, 9.5m Barra 2 on left, South gallery on right
                cam.fieldOfView = 72f;
                cam.transform.position = new Vector3(-29.20f, 1.85f, -20.10f);
                cam.transform.LookAt(new Vector3(-18.15f, 2.35f, -20.00f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "03_salon1_east_restobar_wall_jan2025.png"));

                // 4. Aug 2026 / Photo 2 match: protruding 3D Kitchen East glass + Audio Rack pocket + 9.5m Barra 2 + 7-step brick + RESTO-BAR wall
                cam.fieldOfView = 72f;
                cam.transform.position = new Vector3(-31.80f, 1.85f, -21.80f);
                cam.transform.LookAt(new Vector3(-24.80f, 2.15f, -16.50f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "04_barra2_rack_kitchen_continuous.png"));

                // 4b. Close-up straight into the protruding 3D Commercial Open Kitchen & closed porthole door
                cam.fieldOfView = 62f;
                cam.transform.position = new Vector3(-32.80f, 1.68f, -21.20f);
                cam.transform.LookAt(new Vector3(-33.10f, 1.50f, -16.50f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "04b_open_kitchen_3d_closeup.png"));

                // 4c. Interior view inside the 3D Open Kitchen confirming equipment depth, West wing & cook aisle
                cam.fieldOfView = 68f;
                cam.transform.position = new Vector3(-30.90f, 1.72f, -16.10f);
                cam.transform.LookAt(new Vector3(-36.20f, 1.35f, -15.80f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "04c_kitchen_inside_looking_west.png"));

                // 5. Dec 2023 & Sep 2024 match: looking West across Salón 1 toward BAÑOS + cropped Mapa de México + woven chandeliers + scalloped ceiling!
                cam.fieldOfView = 72f;
                cam.transform.position = new Vector3(-26.50f, 1.85f, -20.48f);
                cam.transform.LookAt(new Vector3(-35.00f, 2.25f, -20.30f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "05_salon1_west_map_banos_cubes.png"));

                // 5b. Oblique Salón 1 angle matching user's BAÑOS close-up (verify zero soffit clipping & crisp Juan Gabriel portrait!)
                cam.fieldOfView = 64f;
                cam.transform.position = new Vector3(-31.00f, 1.72f, -19.80f);
                cam.transform.LookAt(new Vector3(-34.90f, 2.35f, -21.65f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "05b_west_map_and_juangabriel_closeup.png"));

                // 6. Jan 2025 match: standing inside Zona 1 mouth framing night mural (R), stone + open glass door (L), pendant overhead & ...HUAS!
                cam.fieldOfView = 64f;
                cam.transform.position = new Vector3(-41.55f, 1.54f, -21.38f);
                cam.transform.LookAt(new Vector3(-18.15f, 1.78f, -21.31f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "06_banos_corridor_sightline_to_restobar.png"));

                // 6b. Walking West down BAÑOS corridor through glass door toward Zona 1 & Salón 2 left turn
                cam.fieldOfView = 70f;
                cam.transform.position = new Vector3(-38.00f, 1.62f, -21.31f);
                cam.transform.LookAt(new Vector3(-43.40f, 1.58f, -21.95f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "06b_banos_walking_west_left_turn.png"));

                // 6c. Zona 0 -> Salón 2 corner seam close-up (confirm ZERO flicker!)
                cam.fieldOfView = 68f;
                cam.transform.position = new Vector3(-41.90f, 1.55f, -21.45f);
                cam.transform.LookAt(new Vector3(-43.40f, 1.50f, -22.25f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "06c_portal_jamb_closeup_noflicker.png"));

                // 7. Video 0:13 match: Salón 1 South wall (3 massive pillars, 0.58m beam, 6 booths, "La X" & 21-frame gallery)
                cam.fieldOfView = 72f;
                cam.transform.position = new Vector3(-26.40f, 1.85f, -18.55f);
                cam.transform.LookAt(new Vector3(-26.00f, 2.40f, -22.80f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "07_salon1_south_gallery_lax.png"));

                // 7b. Exact Mar 2017 booth perspective: 3 wide pillars, 0.58m soffit beam, 6 tufted L-booths, 4-rail dividers, tables & BAÑOS!
                cam.fieldOfView = 68f;
                cam.transform.position = new Vector3(-21.20f, 1.65f, -19.20f);
                cam.transform.LookAt(new Vector3(-31.80f, 1.45f, -22.20f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "07b_south_booths_perspective_mar2017.png"));

                // 8. Salón 2 East wall (100% solid unbroken Sep 2023 "LOBBY" gallery + centered slim cream pillar + black staff door!)
                cam.fieldOfView = 68f;
                cam.transform.position = new Vector3(-47.40f, 1.80f, -25.40f);
                cam.transform.LookAt(new Vector3(-41.60f, 2.20f, -25.40f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "08_salon2_east_gallery_and_glass_portal.png"));

                // 9. Salón 2 North wall (VAS ó VIENES + POS + alcove + OPEN East portal directly into straight BAÑOS corridor!)
                cam.fieldOfView = 72f;
                cam.transform.position = new Vector3(-45.80f, 1.80f, -27.40f);
                cam.transform.LookAt(new Vector3(-45.40f, 2.15f, SwNorthWallZ));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "09_salon2_north_closed_wall.png"));

                // 9b. Diagonal Barra 1 view verifying 100% unobstructed "VAS ó VIENES pero siempre VUELVES"!
                cam.fieldOfView = 66f;
                cam.transform.position = new Vector3(-46.20f, 1.72f, -26.80f);
                cam.transform.LookAt(new Vector3(-49.78f, 2.85f, -22.31f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "09b_salon2_vas_o_vienes_diagonal.png"));

                // 9c. User's exact video arrow POV: standing inside straight BAÑOS entry mouth looking South-West into Salón 2!
                cam.fieldOfView = 68f;
                cam.transform.position = new Vector3(-42.50f, 1.65f, -21.55f);
                cam.transform.LookAt(new Vector3(-45.60f, 1.90f, -28.80f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "09c_salon2_video_pov_looking_south.png"));

                // 9d. Apr 2024 match: standing near SE corner looking NW across dining tables, X-back chairs, barstools, chandeliers & Barra 1!
                cam.fieldOfView = 70f;
                cam.transform.position = new Vector3(-43.55f, 1.65f, -27.80f);
                cam.transform.LookAt(new Vector3(-48.80f, 1.85f, -24.40f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "09d_salon2_bar_and_tables_apr2024.png"));

                // 10. Exterior 413 C. Ignacio Mariscal (closed doors!)
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(-65.50f, 2.00f, -18.80f);
                cam.transform.LookAt(new Vector3(-52.00f, 2.20f, -18.80f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "10_mariscal_413_closed_exterior.png"));

                // 10b. 175 Azucenas functional emergency exit door swung outward onto sidewalk!
                var azShotCtrl = GameObject.Find("CH_Azucenas_EmergencyDoor_Pivot")?.GetComponent<ChihuasEmergencyExitDoorController>();
                if (azShotCtrl != null) azShotCtrl.SetOpenImmediateForVerification(true);
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(-41.20f, 1.55f, -32.20f);
                cam.transform.LookAt(new Vector3(-42.95f, 1.25f, -28.80f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "10b_azucenas_emergency_door_open.png"));
                if (azShotCtrl != null) azShotCtrl.SetOpenImmediateForVerification(false);

                // 11. High drone overview confirming watertight sobretecho roofs & zero gaps
                cam.fieldOfView = 54f;
                cam.transform.position = new Vector3(-12.0f, 36.0f, -46.0f);
                cam.transform.LookAt(new Vector3(-32.0f, 2.0f, -20.0f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "11_drone_sobretecho_roofs.png"));

                // 12. Shifted Azucenas West x Av. Juárez NW/SW corners + ramps + Óptica MGR / Farmalivio / MÉDICO / 175 Azucenas
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(1.50f, 5.80f, -43.50f);
                cam.transform.LookAt(new Vector3(-18.00f, 1.80f, -29.00f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "12_azucenas_juarez_shifted_exterior.png"));

                // 13. Shifted Azucenas West x Calle Ignacio Mariscal 4-way corner + Plaza Peatonal SE curve
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(-46.00f, 15.00f, -50.00f);
                cam.transform.LookAt(new Vector3(-59.25f, 1.00f, -28.00f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "13_azucenas_mariscal_shifted_exterior.png"));

                // Fase 3 CLOSED-state preview captures (both glass doors closed, exterior sign & interior dimmed, Esteban Off-Duty inside Salón 1!)
                if (dNCtrl != null)
                {
                    dNCtrl.SetClosedImmediate(true);
                    if (estebanShotCtrl != null) estebanShotCtrl.ApplyAuthoritativeStateForVerification(onDuty: false, immediate: true);
                    cam.fieldOfView = 56f;
                    cam.transform.position = new Vector3(-5.80f, 1.72f, -17.30f);
                    cam.transform.LookAt(new Vector3(-12.00f, 1.85f, -17.40f));
                    RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "01c_juarez_exterior_closed_dimmed.png"));

                    cam.fieldOfView = 72f;
                    cam.transform.position = new Vector3(-29.20f, 1.85f, -20.10f);
                    cam.transform.LookAt(new Vector3(-18.15f, 2.35f, -20.00f));
                    RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "03b_salon1_closed_dimmed.png"));
                }
            }
            finally
            {
                if (dNCtrl != null) dNCtrl.SetClosedImmediate(false);
                if (estebanShotCtrl != null) estebanShotCtrl.ResetToNeutralStandingForSceneSave();
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        // =========================================================================
        // HELPERS
        // =========================================================================
        private static void BuildWallTv(Transform parent, string name, Vector3 pos, Quaternion rot, Vector2 screenSize, Material bezelMat, Material screenMat)
        {
            Transform tv = CreateGroup(name, parent);
            tv.localPosition = pos;
            tv.localRotation = rot;
            CreateBox("Bezel", tv, Vector3.zero, new Vector3(screenSize.x + 0.08f, screenSize.y + 0.08f, 0.05f), bezelMat, keepCollider: false);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Screen";
            q.transform.SetParent(tv, false);
            q.transform.localPosition = new Vector3(0f, 0f, -0.028f);
            q.transform.localRotation = Quaternion.identity;
            q.transform.localScale = new Vector3(screenSize.x, screenSize.y, 1f);
            q.GetComponent<Renderer>().sharedMaterial = screenMat;
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
        }

        private static void CreateCeilingDisc(Transform parent, string name, Vector3 pos, float r, Material mat)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            d.name = name;
            d.transform.SetParent(parent, false);
            d.transform.localPosition = pos;
            d.transform.localScale = new Vector3(r * 2f, 0.008f, r * 2f);
            d.GetComponent<Renderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(d.GetComponent<Collider>());
        }

        private static Transform CreateGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            return go.transform;
        }

        private static GameObject CreateBoxBounds(string name, Transform parent, float minX, float maxX, float minY, float maxY, float minZ, float maxZ, Material mat, bool keepCollider)
        {
            Vector3 c = new Vector3(0.5f * (minX + maxX), 0.5f * (minY + maxY), 0.5f * (minZ + maxZ));
            Vector3 s = new Vector3(Mathf.Abs(maxX - minX), Mathf.Abs(maxY - minY), Mathf.Abs(maxZ - minZ));
            return CreateBox(name, parent, c, s, mat, keepCollider);
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            if (!keepCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject CreateQuad(string name, Transform parent, Vector3 pos, Quaternion rot, Vector2 scale, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = rot;
            q.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var r = q.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            return q;
        }

        private static Shader FindLitShader() => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        private static Material LoadOrColor(string path, UColor fallback, float smoothness, float metallic)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            return CreateOrGetColorMat(path, fallback, smoothness, metallic);
        }

        private static Material LoadOrEmissive(string path, UColor baseCol, UColor emissiveCol)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            return CreateOrGetEmissiveMat(path, baseCol, emissiveCol);
        }

        private static Material CreateOrGetColorMat(string path, UColor c, float smoothness, float metallic)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(FindLitShader()); AssetDatabase.CreateAsset(m, path); }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrGetTexMat(string path, string texPath, float smoothness, Vector2 tiling, UColor tint, Vector2? offset = null)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(FindLitShader()); AssetDatabase.CreateAsset(m, path); }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Vector2 uvOff = offset ?? Vector2.zero;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling); m.SetTextureOffset("_BaseMap", uvOff); }
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", tiling); m.SetTextureOffset("_MainTex", uvOff); }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrGetEmissiveTexMat(string path, string texPath, UColor emissiveCol)
        {
            Material m = CreateOrGetTexMat(path, texPath, 0.25f, Vector2.one, UColor.white);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emissiveCol);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrGetAlphaClipMat(string path, string texPath, float cutoff, float smoothness)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(FindLitShader()); AssetDatabase.CreateAsset(m, path); }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 1f);
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", cutoff);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // Render cleanly regardless of facing
            m.EnableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", UColor.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", UColor.white);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.08f);
            m.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrGetAdditiveGlowMat(string path, string texPath, UColor tint, float intensity)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? FindLitShader();
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != sh) { m.shader = sh; }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f); // Standard Alpha
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            UColor hdr = new UColor(tint.r * intensity, tint.g * intensity, tint.b * intensity, 1f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", hdr);
            if (m.HasProperty("_Color")) m.SetColor("_Color", hdr);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", hdr); }
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrGetEmissiveMat(string path, UColor baseCol, UColor emissiveCol)
        {
            Material m = CreateOrGetColorMat(path, baseCol, 0.35f, 0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emissiveCol);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrGetTransparentMat(string path, UColor c, float smoothness)
        {
            Material m = CreateOrGetColorMat(path, c, smoothness, 0f);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void WarmupCamera(Camera cam)
        {
            var rt = RenderTexture.GetTemporary(256, 144, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            RenderTexture.ReleaseTemporary(rt);
        }

        private static void RenderToFile(Camera cam, int w, int h, string fullPath)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prevRt = RenderTexture.active;
            var prevCam = cam.targetTexture;
            cam.targetTexture = rt;
            RenderTexture.active = rt;
            cam.Render();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            cam.targetTexture = prevCam;
            RenderTexture.active = prevRt;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log($"[ChihuasShellBuilder] Saved screenshot: {fullPath}");
        }

        private static StorefrontDoorScheduleController AttachChihuasInnerBlackDoorSchedule(
            GameObject pivotGo, float openYaw, Collider leafCol)
        {
            if (pivotGo == null) return null;
            var ctrl = pivotGo.GetComponent<StorefrontDoorScheduleController>();
            if (ctrl == null) ctrl = pivotGo.AddComponent<StorefrontDoorScheduleController>();
            ctrl.linkedBusinessId = "restaurant:la-esquina-de-chihuas-inner-doors";
            ctrl.businessStatusPollIntervalSeconds = 2.0f;
            ctrl.openLocalYaw = openYaw;
            ctrl.closedLocalYaw = 0.0f;
            ctrl.swingSpeedDegreesPerSecond = 85.0f;
            ctrl.doorLeafCollider = leafCol;
            ctrl.protectPlayerInteriorExit = false;
            ctrl.controlInteriorLighting = false;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        [MenuItem("MyVirtualCommunity/Upgrade Chihuas Inner Black Doors Schedule")]
        public static void UpgradeChihuasInnerBlackDoorsInOpenScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[ChihuasShellBuilder] Failed to open scene: {ScenePath}");
                return;
            }

            // 1. Update outer North glass door: close even if player is inside (exit ONLY via Salón 2 emergency door!)
            var dNOuter = GameObject.Find("EsqChihuas_DoorLeaf_N_Pivot");
            StorefrontDoorScheduleController outerCtrl = null;
            if (dNOuter != null)
            {
                outerCtrl = dNOuter.GetComponent<StorefrontDoorScheduleController>();
                if (outerCtrl != null)
                {
                    outerCtrl.protectPlayerInteriorExit = false;
                    outerCtrl.businessStatusPollIntervalSeconds = 2.0f;
                    EditorUtility.SetDirty(outerCtrl);
                }
            }

            // 2. Wire inner black double hallway doors with 1-min offset schedule (12:59 open / 02:01 close)
            var blackSGo = GameObject.Find("CH_Entry_BlackDoorLeaf_S_Pivot");
            var blackNGo = GameObject.Find("CH_Entry_BlackDoorLeaf_N_Pivot");
            StorefrontDoorScheduleController blackSCtrl = null;
            StorefrontDoorScheduleController blackNCtrl = null;

            if (blackSGo != null)
            {
                var panelS = blackSGo.transform.Find("CH_Entry_BlackDoorLeaf_S_Panel");
                blackSCtrl = AttachChihuasInnerBlackDoorSchedule(blackSGo, 88.0f, panelS != null ? panelS.GetComponent<Collider>() : null);
            }
            if (blackNGo != null)
            {
                var panelN = blackNGo.transform.Find("CH_Entry_BlackDoorLeaf_N_Panel");
                blackNCtrl = AttachChihuasInnerBlackDoorSchedule(blackNGo, -88.0f, panelN != null ? panelN.GetComponent<Collider>() : null);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ChihuasShellBuilder] Upgraded outer glass door (protectPlayerInteriorExit=false) and inner black doors (S={blackSCtrl != null}, N={blackNCtrl != null}).");

            // Render 2 verification shots with both doors closed (02:01) to confirm Esteban is hidden from exterior!
            string outDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\chihuas_secret_verify";
            Directory.CreateDirectory(outDir);
            var camGo = new GameObject("Temp_ChihuasClosedVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 200f;
            cam.fieldOfView = 55f;

            bool prevOuterClosed = outerCtrl != null && outerCtrl.IsClosed;
            try
            {
                if (outerCtrl != null) outerCtrl.SetClosedImmediate(true);
                if (blackSCtrl != null) blackSCtrl.SetClosedImmediate(true);
                if (blackNCtrl != null) blackNCtrl.SetClosedImmediate(true);

                // Exterior looking East->West into glass door & closed black pasillo doors
                cam.transform.position = new Vector3(-7.60f, 1.65f, -17.72f);
                cam.transform.LookAt(new Vector3(-15.50f, 1.35f, -17.72f));
                WarmupCamera(cam);
                RenderToFile(cam, 1280, 720, Path.Combine(outDir, "chihuas_closed_exterior.png"));

                // Interior entry alcove looking West->East at closed black pasillo doors
                cam.transform.position = new Vector3(-18.20f, 1.62f, -17.72f);
                cam.transform.LookAt(new Vector3(-15.40f, 1.25f, -17.72f));
                RenderToFile(cam, 1280, 720, Path.Combine(outDir, "chihuas_closed_interior_blackdoors.png"));
            }
            finally
            {
                if (outerCtrl != null) outerCtrl.SetClosedImmediate(prevOuterClosed);
                if (blackSCtrl != null) blackSCtrl.SetClosedImmediate(false);
                if (blackNCtrl != null) blackNCtrl.SetClosedImmediate(false);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        [MenuItem("MyVirtualCommunity/Restore Chihuas QR Plaque & Wall Halo")]
        public static void FixChihuasFacadeQrAndSignOffsetInOpenScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[ChihuasShellBuilder] Failed to open scene: {ScenePath}");
                return;
            }

            var signGo = GameObject.Find("Sign_EsqChihuas_Wall");
            if (signGo != null)
            {
                Vector3 p = signGo.transform.localPosition;
                p.x = -11.918f;
                signGo.transform.localPosition = p;
                EditorUtility.SetDirty(signGo.transform);
            }

            var qrGo = GameObject.Find("EsqChihuas_QRPlaque");
            if (qrGo != null)
            {
                Vector3 p = qrGo.transform.localPosition;
                p.x = -11.912f;
                qrGo.transform.localPosition = p;
                EditorUtility.SetDirty(qrGo.transform);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ChihuasShellBuilder] Restored Sign_EsqChihuas_Wall ({signGo != null}, x=-11.918) and EsqChihuas_QRPlaque ({qrGo != null}, x=-11.912).");

            // Render close-up verification shot showing both QR plaque & backlit golden sign halo
            string outDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\chihuas_secret_verify";
            Directory.CreateDirectory(outDir);
            var camGo = new GameObject("Temp_ChihuasQrHaloCam");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 100f;
            cam.fieldOfView = 55f;
            try
            {
                cam.transform.position = new Vector3(-7.90f, 1.85f, -17.35f);
                cam.transform.LookAt(new Vector3(-11.92f, 2.02f, -17.25f));
                WarmupCamera(cam);
                RenderToFile(cam, 1280, 720, Path.Combine(outDir, "chihuas_qr_and_halo_restored.png"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }
    }
}
