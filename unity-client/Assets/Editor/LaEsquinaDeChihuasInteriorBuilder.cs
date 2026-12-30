using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UColor = UnityEngine.Color;
using GColor = System.Drawing.Color;
using GFont = System.Drawing.Font;
using GFontStyle = System.Drawing.FontStyle;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Phase C permanent twin-salon interior decoration &amp; furnishing builder for
    /// "La Esquina de Chihuas · Resto-Bar" at full 40.00 m scale (X = -12.00 to -52.00).
    /// Grounded in Jan 2025 / Sep 2026 / Dec 2023 / Dec 2021 / Mar 2017 permanent identity:
    ///   - Warm rustic oak plank floors, horizontal stacked stone (piedra laja), running-bond brick
    ///   - 11 iconic spherical black wood-slat chandeliers + recessed warm downlights + track cans
    ///   - Zone 1: Night aerial Juárez mural, 2 chandeliers, emergency exit light
    ///   - Zone 2: Warm BAÑOS hallway, niche plant, backlit BAÑOS marquee, Pancho Villa figure
    ///   - Zone 3 (Salón Norte): Giant backlit LA ESQUINA DE CHIHUAS RESTO-BAR logo, 2-panel "La X"
    ///             historical B&amp;W photo gallery, 3 L-shaped tufted booth alcoves, Mapa de México mural
    ///             + 4 Talavera plants + celosía, 4 fascia TVs, magenta/purple LED &amp; dining tables
    ///   - Zone 4 (Open Kitchen): Audio/DJ rack, rustic door + cool window, exhaust hood, stainless counters
    ///   - Zone 5 (Double-Sided Island Bar): Dual wavy white canopies + magenta cove LED, open 3-arch
    ///             low illuminated liquor bottle spine (~72 bottles), North &amp; South bar counters + 18 stools,
    ///             5 suspended arch TVs (2 N / 3 S), 2 POS stations, bartender &amp; cashier AI NPC anchors
    ///   - Zone 6 (SW Exit Alcove / 413 Mariscal): L-booth, rail + 3 plants, TV, chandelier, green EXIT sign,
    ///             doormat, stainless trash bin, framed B&amp;W photo &amp; wall switch/keypad details
    ///   - Zone 7 (Salón Sur): Giant 4x3 glowing Video Wall, compact LA ESQUINA DE CHIHUAS sign,
    ///             VAS Ó VIENES pero siempre VUELVES sign + TIPO DE CAMBIO 18.05 / NO FUMAR plaque,
    ///             3D wooden cube mural + 5 Talavera plants, distinct 2-row B&amp;W photo gallery,
    ///             3 South tufted booths, 4 central dining tables, fire extinguisher &amp; Pancho Villa statue
    /// </summary>
    public static class LaEsquinaDeChihuasInteriorBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string InteriorRootName = "LaEsquinaDeChihuas_Interior_Root";

        private const string TexDir = "Assets/Textures/Environment/Chihuas";
        private const string MatDir = "Assets/Settings/Chihuas";
        private const string VerifyShotsDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\renders_chihuas_interior";

        private const float FloorTopY = 0.20f;

        [MenuItem("MyVirtualCommunity/La Esquina de Chihuas/Rebuild Interior Decoration Only")]
        public static void RebuildInteriorOnlyMenu()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[ChihuasInteriorBuilder] Failed to open scene: {ScenePath}");
                return;
            }
            GameObject bldgRoot = GameObject.Find("NWCorner_AnnexBuilding");
            if (bldgRoot == null)
            {
                Debug.LogError("[ChihuasInteriorBuilder] Missing 'NWCorner_AnnexBuilding'.");
                return;
            }
            BuildChihuasInterior(bldgRoot.transform);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("MyVirtualCommunity/La Esquina de Chihuas/Rebuild Full Annex + Chihuas Interior, Verify & Capture")]
        public static void RebuildAndVerifyChihuasInterior()
        {
            WestAzucenasCornerBuilder.RebuildNWCornerAnnexBuildingOnly();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[ChihuasInteriorBuilder] FAIL: Could not re-open {ScenePath}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            // Strict idempotency pass
            GameObject bldgRoot = GameObject.Find("NWCorner_AnnexBuilding");
            if (bldgRoot != null)
            {
                BuildChihuasInterior(bldgRoot.transform);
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

        public static void BuildChihuasInterior(Transform bldgRoot)
        {
            if (bldgRoot == null) throw new ArgumentNullException(nameof(bldgRoot));

            Transform existing = bldgRoot.Find(InteriorRootName);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);

            GenerateAllProceduralTextures();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureTextureImporters();

            // Procedural textured materials
            Material woodFloorMat = CreateOrGetTexMat($"{MatDir}/CH_WoodPlankFloor_Tex.mat", $"{TexDir}/T_CH_WoodPlankFloor.png", 0.34f, new Vector2(4.5f, 2.5f));
            Material woodFloorHallMat = CreateOrGetTexMat($"{MatDir}/CH_WoodPlankFloor_Hall.mat", $"{TexDir}/T_CH_WoodPlankFloor.png", 0.34f, new Vector2(2.4f, 1.0f));
            Material stackedStoneMat = CreateOrGetTexMat($"{MatDir}/CH_StackedStone_Tex.mat", $"{TexDir}/T_CH_StackedStone.png", 0.14f, new Vector2(5.2f, 1.3f));
            Material stackedStoneSmallMat = CreateOrGetTexMat($"{MatDir}/CH_StackedStone_Small.mat", $"{TexDir}/T_CH_StackedStone.png", 0.14f, new Vector2(2.2f, 1.3f));
            Material brickMat = CreateOrGetTexMat($"{MatDir}/CH_SteppedBrick_Tex.mat", $"{TexDir}/T_CH_SteppedBrick.png", 0.14f, new Vector2(1.0f, 1.0f));
            Material tuftedLeatherMat = CreateOrGetTexMat($"{MatDir}/CH_TuftedLeather_Tex.mat", $"{TexDir}/T_CH_TuftedLeather.png", 0.42f, new Vector2(2.4f, 1.0f));
            Material westLogoMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_WestLogoSign.mat", $"{TexDir}/T_CH_WestLogoSign.png", new UColor(1.0f, 0.86f, 0.48f) * 1.15f);
            Material southLogoMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_SouthLogoSign.mat", $"{TexDir}/T_CH_SouthLogoSign.png", new UColor(1.0f, 0.86f, 0.42f) * 1.25f);
            Material vasOVienesMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_VasOVienesSign.mat", $"{TexDir}/T_CH_VasOVienesSign.png", new UColor(1.0f, 0.84f, 0.38f) * 1.25f);
            Material videoWallMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_VideoWall4x3.mat", $"{TexDir}/T_CH_VideoWall4x3.png", new UColor(0.84f, 0.92f, 1.0f) * 1.35f);
            Material tipoCambioMat = CreateOrGetTexMat($"{MatDir}/CH_TipoCambioSign.mat", $"{TexDir}/T_CH_TipoCambioSign.png", 0.22f, Vector2.one);
            Material mexicoMapMat = CreateOrGetTexMat($"{MatDir}/CH_MexicoMapMural.mat", $"{TexDir}/T_CH_MexicoMapMural.png", 0.18f, Vector2.one);
            Material banosSignMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_BanosSign.mat", $"{TexDir}/T_CH_BanosSign.png", new UColor(1.0f, 0.86f, 0.35f) * 1.35f);
            Material photoGalleryMat = CreateOrGetTexMat($"{MatDir}/CH_JuarezPhotoGallery.mat", $"{TexDir}/T_CH_JuarezPhotoGallery.png", 0.18f, Vector2.one);
            Material southGalleryMat = CreateOrGetTexMat($"{MatDir}/CH_SouthPhotoGallery.mat", $"{TexDir}/T_CH_SouthPhotoGallery.png", 0.18f, Vector2.one);
            Material nightCityMat = CreateOrGetTexMat($"{MatDir}/CH_NightCityMural.mat", $"{TexDir}/T_CH_NightCityMural.png", 0.24f, Vector2.one);
            Material tvMusicMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_TvMusic.mat", $"{TexDir}/T_CH_TvScreen_Music.png", new UColor(0.88f, 0.72f, 1.0f) * 1.25f);
            Material tvSportsMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_TvSports.mat", $"{TexDir}/T_CH_TvScreen_Sports.png", new UColor(0.75f, 0.96f, 0.82f) * 1.20f);
            Material exitSignMat = CreateOrGetEmissiveTexMat($"{MatDir}/CH_ExitSign.mat", $"{TexDir}/T_CH_ExitSign.png", new UColor(0.28f, 1.0f, 0.45f) * 1.85f);
            Material menuCardMat = CreateOrGetTexMat($"{MatDir}/CH_MenuCard.mat", $"{TexDir}/T_CH_MenuCard.png", 0.24f, Vector2.one);

            // Solid & emissive accent materials
            Material darkWoodMat = CreateOrGetColorMat($"{MatDir}/CH_DarkWoodGloss.mat", new UColor(0.21f, 0.12f, 0.06f), 0.62f, 0.02f);
            Material darkWoodMatte = CreateOrGetColorMat($"{MatDir}/CH_DarkWoodMatte.mat", new UColor(0.18f, 0.10f, 0.05f), 0.28f, 0.0f);
            Material cubeWoodLightMat = CreateOrGetColorMat($"{MatDir}/CH_CubeWoodLight.mat", new UColor(0.46f, 0.31f, 0.18f), 0.28f, 0.0f);
            Material cubeWoodMidMat = CreateOrGetColorMat($"{MatDir}/CH_CubeWoodMid.mat", new UColor(0.32f, 0.20f, 0.11f), 0.28f, 0.0f);
            Material cubeWoodDarkMat = CreateOrGetColorMat($"{MatDir}/CH_CubeWoodDark.mat", new UColor(0.20f, 0.12f, 0.06f), 0.28f, 0.0f);
            Material blackMetalMat = CreateOrGetColorMat($"{MatDir}/CH_BlackMetal.mat", new UColor(0.08f, 0.08f, 0.09f), 0.48f, 0.62f);
            Material blackSlatMat = CreateOrGetColorMat($"{MatDir}/CH_BlackWoodSlat.mat", new UColor(0.10f, 0.08f, 0.06f), 0.26f, 0.04f);
            Material stainlessMat = CreateOrGetColorMat($"{MatDir}/CH_Stainless.mat", new UColor(0.74f, 0.76f, 0.79f), 0.76f, 0.84f);
            Material whiteCanopyMat = CreateOrGetColorMat($"{MatDir}/CH_WhiteCanopy.mat", new UColor(0.92f, 0.90f, 0.85f), 0.24f, 0.0f);
            Material yellowHallMat = CreateOrGetColorMat($"{MatDir}/CH_YellowHallWall.mat", new UColor(0.86f, 0.74f, 0.44f), 0.14f, 0.0f);
            Material plantGreenMat = CreateOrGetColorMat($"{MatDir}/CH_PlantGreen.mat", new UColor(0.16f, 0.46f, 0.20f), 0.18f, 0.0f);
            Material talaveraMat = CreateOrGetColorMat($"{MatDir}/CH_TalaveraPot.mat", new UColor(0.16f, 0.34f, 0.66f), 0.56f, 0.0f);
            Material napkinWhiteMat = CreateOrGetColorMat($"{MatDir}/CH_NapkinWhite.mat", new UColor(0.95f, 0.94f, 0.92f), 0.12f, 0.0f);
            Material doormatMat = CreateOrGetColorMat($"{MatDir}/CH_Doormat.mat", new UColor(0.08f, 0.08f, 0.09f), 0.06f, 0.0f);
            Material bronzeMat = CreateOrGetColorMat($"{MatDir}/CH_BronzeStatue.mat", new UColor(0.32f, 0.23f, 0.14f), 0.48f, 0.65f);
            Material fireRedMat = CreateOrGetColorMat($"{MatDir}/CH_FireExtRed.mat", new UColor(0.74f, 0.10f, 0.10f), 0.58f, 0.20f);
            Material warmBulbMat = CreateOrGetEmissiveMat($"{MatDir}/CH_WarmBulb.mat", new UColor(1.0f, 0.94f, 0.76f), new UColor(1.0f, 0.82f, 0.46f) * 2.8f);
            Material coolFluoMat = CreateOrGetEmissiveMat($"{MatDir}/CH_CoolKitchenFluo.mat", new UColor(0.92f, 0.98f, 1.0f), new UColor(0.80f, 0.94f, 1.0f) * 2.4f);
            Material magentaLedMat = CreateOrGetEmissiveMat($"{MatDir}/CH_MagentaLed.mat", new UColor(0.92f, 0.22f, 0.98f), new UColor(0.88f, 0.14f, 0.98f) * 3.4f);
            Material barRiserGlowMat = CreateOrGetEmissiveMat($"{MatDir}/CH_BarRiserGlow.mat", new UColor(0.96f, 0.86f, 1.0f), new UColor(0.86f, 0.42f, 0.98f) * 1.9f);
            Material acWhiteMat = CreateOrGetColorMat($"{MatDir}/CH_AcWhite.mat", new UColor(0.93f, 0.93f, 0.92f), 0.34f, 0.0f);
            Material[] bottleMats =
            {
                CreateOrGetColorMat($"{MatDir}/CH_Bottle_Amber.mat", new UColor(0.76f, 0.40f, 0.08f), 0.82f, 0.1f),
                CreateOrGetColorMat($"{MatDir}/CH_Bottle_Green.mat", new UColor(0.14f, 0.56f, 0.24f), 0.82f, 0.1f),
                CreateOrGetColorMat($"{MatDir}/CH_Bottle_Clear.mat", new UColor(0.84f, 0.90f, 0.94f), 0.90f, 0.15f),
                CreateOrGetColorMat($"{MatDir}/CH_Bottle_Ruby.mat", new UColor(0.66f, 0.10f, 0.22f), 0.82f, 0.1f),
                CreateOrGetColorMat($"{MatDir}/CH_Bottle_Cobalt.mat", new UColor(0.12f, 0.28f, 0.72f), 0.84f, 0.1f),
                CreateOrGetColorMat($"{MatDir}/CH_Bottle_Gold.mat", new UColor(0.86f, 0.68f, 0.18f), 0.84f, 0.25f),
            };

            // Upgrade shell materials directly (ZERO duplicate floor/wall slabs, ZERO Z-fighting!)
            Transform shellRoot = bldgRoot.Find(LaEsquinaDeChihuasShellBuilder.ShellRootName);
            if (shellRoot != null)
            {
                AssignChildMat(shellRoot, "CH_Z1_Floor", woodFloorHallMat);
                AssignChildMat(shellRoot, "CH_Z2_Floor", woodFloorHallMat);
                AssignChildMat(shellRoot, "CH_Z3_Floor", woodFloorMat);
                AssignChildMat(shellRoot, "CH_Z5_Floor", woodFloorMat);
                AssignChildMat(shellRoot, "CH_Z6_Floor", woodFloorHallMat);
                AssignChildMat(shellRoot, "CH_Z7_Floor", woodFloorMat);

                AssignChildMat(shellRoot, "CH_Z1_SouthWall", stackedStoneSmallMat);
                AssignChildMat(shellRoot, "CH_Z3_NorthWall_AlcoveBack_Stone", stackedStoneMat);
                AssignChildMat(shellRoot, "CH_Z6_WestWall_South", stackedStoneSmallMat);
                AssignChildMat(shellRoot, "CH_Z6_WestWall_North", stackedStoneSmallMat);
                AssignChildMat(shellRoot, "CH_Z6_WestWall_Header", stackedStoneSmallMat);
                AssignChildMat(shellRoot, "CH_Z7_SouthStoneWall_West", stackedStoneMat);
                AssignChildMat(shellRoot, "CH_Z7_SouthStoneWall_East", stackedStoneSmallMat);
                AssignChildMat(shellRoot, "CH_Z7_SouthStoneWall_DoorHeader", stackedStoneSmallMat);

                AssignChildMat(shellRoot, "CH_Z2_SouthWall", yellowHallMat);
                AssignChildMat(shellRoot, "CH_Z2_NorthWall", yellowHallMat);
                AssignChildMat(shellRoot, "CH_Z2_BanosHeader", yellowHallMat);

                for (int s = 0; s < 6; s++)
                    AssignChildMat(shellRoot, $"CH_Z5_SteppedBrickCladding_{s}", brickMat);
                for (int s = 0; s < 10; s++)
                    AssignChildMat(shellRoot, $"CH_Z7_WestSteppedBrick_{s}", brickMat);

                // Replace Phase B.2 temp lights & temporary Video Wall mount (keep CH_Z6_ExitDoor_LightSlit & SlitLight intact!)
                Transform tempLights = shellRoot.Find("TempLighting");
                if (tempLights != null) UnityEngine.Object.DestroyImmediate(tempLights.gameObject);
                Transform vwMount = shellRoot.Find("Zone7_SouthSalon/CH_Z7_VideoWallMount");
                if (vwMount != null) UnityEngine.Object.DestroyImmediate(vwMount.gameObject);
            }

            GameObject root = new GameObject(InteriorRootName);
            root.transform.SetParent(bldgRoot, false);
            root.transform.localPosition = Vector3.zero;

            // Build all 7 decorated zones
            BuildZone1FrontCorridor(root.transform, nightCityMat, darkWoodMatte, blackSlatMat, warmBulbMat, acWhiteMat);
            BuildZone2BanosHallway(root.transform, banosSignMat, blackMetalMat, warmBulbMat, stainlessMat, bronzeMat, plantGreenMat, talaveraMat, yellowHallMat);
            BuildZone3MainDiningHall(root.transform, westLogoMat, mexicoMapMat, photoGalleryMat, tuftedLeatherMat, darkWoodMat, darkWoodMatte, blackMetalMat, blackSlatMat, warmBulbMat, magentaLedMat, tvMusicMat, tvSportsMat, talaveraMat, plantGreenMat, napkinWhiteMat, menuCardMat, stainlessMat, acWhiteMat, exitSignMat);
            BuildZone4OpenKitchen(root.transform, stainlessMat, coolFluoMat, blackMetalMat, napkinWhiteMat, whiteCanopyMat);
            BuildZone5LongBarWing(root.transform, whiteCanopyMat, darkWoodMat, darkWoodMatte, blackMetalMat, magentaLedMat, barRiserGlowMat, warmBulbMat, tvMusicMat, tvSportsMat, stainlessMat, bottleMats);
            BuildZone6ExitAlcove(root.transform, tuftedLeatherMat, darkWoodMat, darkWoodMatte, blackMetalMat, blackSlatMat, warmBulbMat, tvMusicMat, exitSignMat, doormatMat, stainlessMat, plantGreenMat, talaveraMat, photoGalleryMat, napkinWhiteMat, menuCardMat, acWhiteMat);
            BuildZone7SouthSalon(root.transform, videoWallMat, southLogoMat, vasOVienesMat, tipoCambioMat, southGalleryMat, stackedStoneMat, tuftedLeatherMat, darkWoodMat, darkWoodMatte, cubeWoodLightMat, cubeWoodMidMat, cubeWoodDarkMat, blackMetalMat, blackSlatMat, warmBulbMat, talaveraMat, plantGreenMat, napkinWhiteMat, menuCardMat, stainlessMat, bronzeMat, fireRedMat);

            // Permanent tuned lighting budget (14 point lights, zero shadows for smooth FPS)
            BuildPermanentLighting(root.transform);

            Debug.Log("[ChihuasInteriorBuilder] Built complete Phase C twin-salon 40.00m permanent interior for La Esquina de Chihuas.");
        }

        // =========================================================================
        // ZONE 1 — FRONT ENTRANCE CORRIDOR (X = -18.50 .. -12.00)
        // =========================================================================
        private static void BuildZone1FrontCorridor(Transform root, Material nightCityMat, Material darkWoodMatte, Material blackSlatMat, Material warmBulbMat, Material acWhiteMat)
        {
            Transform g = CreateGroup("Zone1_Decor", root);

            // Large framed aerial night cityscape of Ciudad Juárez on North wall (faces South -Z)
            CreateBox("CH_Z1_MuralFrame", g, new Vector3(-15.25f, 1.56f, -16.31f), new Vector3(4.96f, 2.24f, 0.035f), darkWoodMatte);
            CreateQuad("CH_Z1_NightCityMural", g, new Vector3(-15.25f, 1.56f, -16.332f), Quaternion.identity, new Vector2(4.80f, 2.12f), nightCityMat);

            // 2 Spherical black wood-slat chandeliers (bottom Y = 2.27m, clear of player head!)
            CreateSphericalChandelier(g, "CH_Chandelier_Z1_0", new Vector3(-13.80f, 2.52f, -17.18f), 2.95f, 0.25f, blackSlatMat, warmBulbMat);
            CreateSphericalChandelier(g, "CH_Chandelier_Z1_1", new Vector3(-16.70f, 2.52f, -17.18f), 2.95f, 0.25f, blackSlatMat, warmBulbMat);

            // 5 warm ceiling spot discs
            float[] spotXs = { -12.75f, -14.00f, -15.25f, -16.50f, -17.75f };
            for (int i = 0; i < spotXs.Length; i++)
                CreateCeilingDisc(g, $"CH_Z1_Spot_{i}", new Vector3(spotXs[i], 2.942f, -17.18f), 0.09f, warmBulbMat);

            // Emergency exit twin-head lamp above interior glass door frame
            CreateBox("CH_Z1_EmergencyLight", g, new Vector3(-18.43f, 2.48f, -17.18f), new Vector3(0.06f, 0.11f, 0.26f), acWhiteMat);
        }

        // =========================================================================
        // ZONE 2 — BAÑOS TRANSITION HALLWAY (X = -25.80 .. -18.50)
        // =========================================================================
        private static void BuildZone2BanosHallway(Transform root, Material banosSignMat, Material blackMetalMat, Material warmBulbMat, Material stainlessMat, Material bronzeMat, Material plantMat, Material potMat, Material yellowHallMat)
        {
            Transform g = CreateGroup("Zone2_BanosDecor", root);

            // 4 warm ceiling spot discs along hallway
            float[] spotXs = { -19.50f, -21.25f, -23.00f, -24.75f };
            for (int i = 0; i < spotXs.Length; i++)
                CreateCeilingDisc(g, $"CH_Z2_Spot_{i}", new Vector3(spotXs[i], 2.842f, -17.04f), 0.09f, warmBulbMat);

            // Restroom door handle & plaque (North wall Z = -16.34)
            CreateBox("CH_Z2_RestroomHandle", g, new Vector3(-22.72f, 1.08f, -16.365f), new Vector3(0.05f, 0.05f, 0.06f), stainlessMat);
            CreateBox("CH_Z2_RestroomPlaque", g, new Vector3(-23.00f, 1.62f, -16.352f), new Vector3(0.18f, 0.14f, 0.014f), stainlessMat);

            // Small decorative potted accent in niche (X = -20.70)
            CreatePottedPlant(g, "CH_Z2_NichePlant", new Vector3(-20.70f, 1.18f, -16.39f), 0.08f, 0.12f, potMat, plantMat);

            // Backlit yellow BAÑOS marquee sign centered over doorway mouth (faces West -X into Salón Norte)
            CreateBox("CH_BanosSign_Box", g, new Vector3(-25.88f, 2.92f, -17.04f), new Vector3(0.14f, 0.36f, 1.14f), blackMetalMat);
            CreateQuad("CH_BanosSign_FaceW", g, new Vector3(-25.958f, 2.92f, -17.04f), Quaternion.Euler(0f, 90f, 0f), new Vector2(1.08f, 0.30f), banosSignMat);
            CreateBoxBounds("CH_BanosSign_UnderSoffit", g, -25.92f, -25.78f, 2.45f, 2.74f, -17.78f, -16.34f, yellowHallMat, false);

            // Stylized Pancho Villa pedestal figurine tucked against North corner wall
            Transform villa = CreateGroup("CH_Z2_PanchoVillaFigure", g);
            villa.localPosition = new Vector3(-25.45f, FloorTopY, -16.50f);
            CreateBox("Pedestal", villa, new Vector3(0f, 0.28f, 0f), new Vector3(0.26f, 0.56f, 0.26f), blackMetalMat);
            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "Figure"; torso.transform.SetParent(villa, false);
            torso.transform.localPosition = new Vector3(0f, 0.90f, 0f);
            torso.transform.localScale = new Vector3(0.22f, 0.34f, 0.18f);
            SetMat(torso, bronzeMat); UnityEngine.Object.DestroyImmediate(torso.GetComponent<Collider>());
            var hat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hat.name = "Sombrero"; hat.transform.SetParent(villa, false);
            hat.transform.localPosition = new Vector3(0f, 1.24f, 0f);
            hat.transform.localScale = new Vector3(0.32f, 0.025f, 0.32f);
            SetMat(hat, bronzeMat); UnityEngine.Object.DestroyImmediate(hat.GetComponent<Collider>());
        }

        // =========================================================================
        // ZONE 3 — SALÓN NORTE: DOUBLE-HEIGHT MAIN DINING HALL (X = -47.20 .. -25.80)
        // =========================================================================
        private static void BuildZone3MainDiningHall(
            Transform root, Material westLogoMat, Material mexicoMapMat, Material photoGalleryMat,
            Material tuftedLeatherMat, Material darkWoodMat, Material darkWoodMatte, Material blackMetalMat,
            Material blackSlatMat, Material warmBulbMat, Material magentaLedMat, Material tvMusicMat,
            Material tvSportsMat, Material talaveraMat, Material plantGreenMat, Material napkinWhiteMat,
            Material menuCardMat, Material stainlessMat, Material acWhiteMat, Material exitSignMat)
        {
            Transform g = CreateGroup("Zone3_MainHallDecor", root);

            // 1. Dark ceiling side trim beams + 5 giant spherical black wood-slat chandeliers
            CreateBoxBounds("CH_Z3_CeilingBeamS", g, -47.20f, -25.80f, 4.56f, 4.78f, -20.05f, -19.65f, blackMetalMat, false);
            CreateBoxBounds("CH_Z3_CeilingBeamN", g, -47.20f, -25.80f, 4.56f, 4.78f, -16.70f, -16.34f, blackMetalMat, false);
            float[] chXs = { -28.00f, -32.25f, -36.50f, -40.75f, -45.00f };
            for (int i = 0; i < chXs.Length; i++)
                CreateSphericalChandelier(g, $"CH_Chandelier_Z3_{i}", new Vector3(chXs[i], 3.78f, -18.25f), 4.76f, 0.42f, blackSlatMat, warmBulbMat);

            // 2. Giant Backlit West Wall Logo ("LA ESQUINA DE CHIHUAS · RESTO-BAR", faces East +X)
            CreateBox("CH_WestLogo_BackFrame", g, new Vector3(-47.12f, 3.22f, -18.18f), new Vector3(0.06f, 1.54f, 3.30f), darkWoodMatte);
            CreateQuad("CH_WestLogoSign", g, new Vector3(-47.082f, 3.22f, -18.18f), Quaternion.Euler(0f, -90f, 0f), new Vector2(3.18f, 1.44f), westLogoMat);

            // High-mounted mini-split AC unit & 2 ventilation grilles near West upper South fascia
            CreateBox("CH_Z3_MiniSplitAC", g, new Vector3(-45.20f, 4.02f, -19.86f), new Vector3(1.12f, 0.30f, 0.24f), acWhiteMat);
            CreateBox("CH_Z3_AcGrille_0", g, new Vector3(-43.10f, 4.30f, -19.99f), new Vector3(0.72f, 0.30f, 0.04f), acWhiteMat);
            CreateBox("CH_Z3_AcGrille_1", g, new Vector3(-37.80f, 4.30f, -19.99f), new Vector3(0.72f, 0.30f, 0.04f), acWhiteMat);

            // 3. East Wall Mapa de México Mural (faces West -X) + Talavera shelf + dark lattice screen
            CreateBox("CH_Mapa_Frame", g, new Vector3(-25.87f, 1.60f, -18.92f), new Vector3(0.04f, 2.74f, 2.18f), darkWoodMatte);
            CreateQuad("CH_MexicoMapMural", g, new Vector3(-25.896f, 1.60f, -18.92f), Quaternion.Euler(0f, 90f, 0f), new Vector2(2.08f, 2.64f), mexicoMapMat);
            CreateBox("CH_EastPlantShelf", g, new Vector3(-25.96f, 3.04f, -18.92f), new Vector3(0.28f, 0.06f, 2.24f), darkWoodMatte);
            for (int p = 0; p < 4; p++)
            {
                float pz = -19.72f + p * 0.54f;
                CreatePottedPlant(g, $"CH_TalaveraPlant_{p}", new Vector3(-25.96f, 3.07f, pz), 0.13f, 0.24f, talaveraMat, plantGreenMat);
            }
            // Dark wood decorative lattice screen (celosía) above Talavera shelf
            for (int r = 0; r < 3; r++)
                CreateBox($"CH_EastLattice_H_{r}", g, new Vector3(-25.87f, 3.55f + r * 0.38f, -18.92f), new Vector3(0.05f, 0.05f, 2.30f), darkWoodMatte);
            for (int c = 0; c < 5; c++)
                CreateBox($"CH_EastLattice_V_{c}", g, new Vector3(-25.87f, 3.93f, -19.90f + c * 0.49f), new Vector3(0.05f, 1.12f, 0.05f), darkWoodMatte);

            // 4. North Upper B&W Historical Photo Gallery ("La X" centerpiece, 2 framed sections facing South -Z)
            CreateBox("CH_Gallery_Frame_0", g, new Vector3(-41.65f, 3.92f, -16.35f), new Vector3(9.94f, 1.58f, 0.04f), blackMetalMat);
            CreateQuad("CH_JuarezPhotoGallery_0", g, new Vector3(-41.65f, 3.92f, -16.378f), Quaternion.identity, new Vector2(9.80f, 1.48f), photoGalleryMat);
            CreateBox("CH_Gallery_Frame_1", g, new Vector3(-31.35f, 3.92f, -16.35f), new Vector3(9.94f, 1.58f, 0.04f), blackMetalMat);
            CreateQuad("CH_JuarezPhotoGallery_1", g, new Vector3(-31.35f, 3.92f, -16.378f), Quaternion.identity, new Vector2(9.80f, 1.48f), photoGalleryMat);

            // 5. 3 Spacious North Booth Alcoves (keeps main aisle at Z = -18.55 wide open!)
            (string name, float minX, float maxX, float midPierW, float midPierE, int baseIdx)[] alcoves =
            {
                ("CH_NorthAlcove_East",   -33.30f, -27.10f, -30.20f, -30.12f, 0),
                ("CH_NorthAlcove_Center", -39.95f, -33.75f, -36.85f, -36.77f, 2),
                ("CH_NorthAlcove_West",   -46.85f, -40.40f, -43.62f, -43.54f, 4),
            };
            for (int a = 0; a < alcoves.Length; a++)
            {
                var al = alcoves[a];
                Transform ag = CreateGroup(al.name, g);
                float pad = 0.06f;
                CreateBoxBounds("BenchSeat_N", ag, al.minX + pad, al.maxX - pad, FloorTopY, 0.66f, -16.86f, -16.38f, tuftedLeatherMat, true);
                CreateBoxBounds("BenchBack_N", ag, al.minX + pad, al.maxX - pad, 0.66f, 1.32f, -16.54f, -16.36f, tuftedLeatherMat, true);

                // Center divider wing with 4-bar black metal rail
                float divX = al.midPierW;
                CreateBoxBounds("DivPanel_BackE", ag, divX, al.midPierE, FloorTopY, 1.32f, -17.64f, -16.54f, darkWoodMatte, true);
                CreateBoxBounds("DivBack_W", ag, divX - 0.14f, divX, 0.66f, 1.32f, -17.64f, -16.54f, tuftedLeatherMat, true);
                CreateBoothWingRail(ag, $"DivRail_Alc{a}", divX - 0.04f, -17.62f, -16.54f, 1.32f, 1.84f, blackMetalMat);

                // East & West pier-backed return wings (compact so chairs stay north of Z = -17.82!)
                CreateBoxBounds("PierWingBack_W", ag, al.minX + 0.02f, al.minX + 0.18f, 0.66f, 1.32f, -17.44f, -16.54f, tuftedLeatherMat, true);
                CreateBoxBounds("PierWingBack_E", ag, al.maxX - 0.18f, al.maxX - 0.02f, 0.66f, 1.32f, -17.44f, -16.54f, tuftedLeatherMat, true);

                // 2 pedestal booth tables (Z = -17.26) + 2 cross-back chairs each (Z = -17.64 -> south edge -17.82)
                float tWestX = 0.5f * (al.minX + divX);
                float tEastX = 0.5f * (al.midPierE + al.maxX);
                CreatePedestalTable(ag, $"CH_BoothTable_{al.baseIdx}", new Vector3(tWestX, FloorTopY, -17.26f), 0.86f, 0.56f, darkWoodMat, blackMetalMat, napkinWhiteMat, menuCardMat, stainlessMat);
                BuildCrossBackChair(ag, $"BoothChair_{al.baseIdx}_L", new Vector3(tWestX - 0.25f, FloorTopY, -17.64f), 0f, darkWoodMat, blackMetalMat);
                BuildCrossBackChair(ag, $"BoothChair_{al.baseIdx}_R", new Vector3(tWestX + 0.25f, FloorTopY, -17.64f), 0f, darkWoodMat, blackMetalMat);

                CreatePedestalTable(ag, $"CH_BoothTable_{al.baseIdx + 1}", new Vector3(tEastX, FloorTopY, -17.26f), 0.86f, 0.56f, darkWoodMat, blackMetalMat, napkinWhiteMat, menuCardMat, stainlessMat);
                BuildCrossBackChair(ag, $"BoothChair_{al.baseIdx + 1}_L", new Vector3(tEastX - 0.25f, FloorTopY, -17.64f), 0f, darkWoodMat, blackMetalMat);
                BuildCrossBackChair(ag, $"BoothChair_{al.baseIdx + 1}_R", new Vector3(tEastX + 0.25f, FloorTopY, -17.64f), 0f, darkWoodMat, blackMetalMat);

                // 2 soffit downlights per alcove
                CreateCeilingDisc(g, $"CH_AlcoveSpot_{a}_W", new Vector3(tWestX, 2.642f, -16.58f), 0.068f, warmBulbMat);
                CreateCeilingDisc(g, $"CH_AlcoveSpot_{a}_E", new Vector3(tEastX, 2.642f, -16.58f), 0.068f, warmBulbMat);
            }

            // Green exit arrow signs on the 2 middle piers facing South (-Z)
            CreateQuad("CH_PierExitSign_MidE", g, new Vector3(-33.525f, 2.48f, -16.812f), Quaternion.identity, new Vector2(0.24f, 0.12f), exitSignMat);
            CreateQuad("CH_PierExitSign_MidW", g, new Vector3(-40.175f, 2.48f, -16.812f), Quaternion.identity, new Vector2(0.24f, 0.12f), exitSignMat);

            // 6. Dining Tables along the Open Kitchen stretch (Z = -19.28, 2 chairs E/W -> North edge -18.92, aisle -18.55 clear!)
            float[] tableXs = { -28.05f, -30.35f, -32.65f };
            for (int t = 0; t < tableXs.Length; t++)
                BuildDiningTableSet(g, $"CH_DiningTable_{t}", new Vector3(tableXs[t], FloorTopY, -19.28f), 0.72f, 2, darkWoodMat, blackMetalMat, napkinWhiteMat, menuCardMat, stainlessMat);
            // Cozy 2-top near Mapa de México mural (chairs E/W cleanly clear of X = -25.84)
            BuildDiningTableSet(g, "CH_DiningTable_Mapa", new Vector3(-26.75f, FloorTopY, -19.15f), 0.62f, 2, darkWoodMat, blackMetalMat, napkinWhiteMat, menuCardMat, stainlessMat);

            // 7. South Upper TV Fascia — Magenta/Purple LED strip + 4 angled flat-screen TVs (face North +Z)
            CreateBoxBounds("CH_Z3_MagentaFasciaLed", g, -47.20f, -25.80f, 2.845f, 2.885f, -20.02f, -19.95f, magentaLedMat, false);
            float[] fasciaTvXs = { -28.80f, -34.20f, -39.60f, -44.20f };
            for (int i = 0; i < fasciaTvXs.Length; i++)
                BuildWallTv(g, $"CH_FasciaTV_{i}", new Vector3(fasciaTvXs[i], 3.74f, -19.96f), Quaternion.Euler(14f, 180f, 0f), new Vector2(1.52f, 0.86f), blackMetalMat, i % 2 == 0 ? tvMusicMat : tvSportsMat);
        }

        // =========================================================================
        // ZONE 4 — OPEN GLASS KITCHEN (X = -34.00 .. -25.80, Z = -24.70 .. -20.05)
        // =========================================================================
        private static void BuildZone4OpenKitchen(Transform root, Material stainlessMat, Material coolFluoMat, Material blackMetalMat, Material plateMat, Material canopyMat)
        {
            Transform g = CreateGroup("Zone4_KitchenDecor", root);

            // Rustic door window framing & push plate on North side of CH_Z4_ServiceDoor (Z = -20.03)
            CreateBox("CH_KitchenDoor_WinFrame", g, new Vector3(-26.40f, 1.82f, -20.015f), new Vector3(0.46f, 0.46f, 0.03f), blackMetalMat);
            CreateBox("CH_KitchenDoor_WinGlow", g, new Vector3(-26.40f, 1.82f, -20.005f), new Vector3(0.38f, 0.38f, 0.015f), coolFluoMat);
            CreateBox("CH_KitchenDoor_PushPlate", g, new Vector3(-26.78f, 1.12f, -20.015f), new Vector3(0.10f, 0.32f, 0.02f), stainlessMat);

            // Audio/DJ amplifier rack visible at West corner of kitchen glass (Photo Aug 2026)
            CreateBox("CH_Kitchen_AudioRack", g, new Vector3(-33.55f, FloorTopY + 0.88f, -20.45f), new Vector3(0.56f, 1.76f, 0.48f), blackMetalMat);
            for (int r = 0; r < 5; r++)
                CreateBox($"CH_Kitchen_AudioLed_{r}", g, new Vector3(-33.55f, FloorTopY + 0.42f + r * 0.24f, -20.20f), new Vector3(0.44f, 0.03f, 0.02f), coolFluoMat);

            // Interior commercial stainless exhaust hood
            CreateBoxBounds("CH_Kitchen_Hood", g, -33.40f, -27.40f, 2.15f, 2.86f, -24.45f, -22.95f, stainlessMat, false);
            CreateBoxBounds("CH_Kitchen_HoodLip", g, -33.44f, -27.36f, 2.08f, 2.16f, -24.48f, -22.92f, blackMetalMat, false);

            // Prep counter & pass/back shelves behind glass
            CreateBoxBounds("CH_Kitchen_PrepCounter", g, -33.50f, -27.20f, FloorTopY, 1.12f, -24.55f, -23.60f, stainlessMat, false);
            CreateBoxBounds("CH_Kitchen_PassShelf", g, -33.20f, -27.40f, 1.16f, 1.22f, -21.40f, -20.75f, stainlessMat, false);
            CreateBoxBounds("CH_Kitchen_BackShelf", g, -33.45f, -27.25f, 1.62f, 1.66f, -24.55f, -24.15f, stainlessMat, false);

            // Stacked plates & stainless pots
            for (int i = 0; i < 6; i++)
            {
                var stack = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stack.name = $"CH_Kitchen_PlateStack_{i}"; stack.transform.SetParent(g, false);
                stack.transform.localPosition = new Vector3(-32.80f + i * 0.92f, 1.28f, -21.08f);
                stack.transform.localScale = new Vector3(0.24f, 0.08f, 0.24f);
                SetMat(stack, i % 2 == 0 ? plateMat : stainlessMat);
                UnityEngine.Object.DestroyImmediate(stack.GetComponent<Collider>());
            }

            // 2 Cool fluorescent ceiling fixtures inside kitchen
            float[] fluoXs = { -32.10f, -28.60f };
            for (int i = 0; i < fluoXs.Length; i++)
            {
                CreateBoxBounds($"CH_Kitchen_FluoBody_{i}", g, fluoXs[i] - 1.10f, fluoXs[i] + 1.10f, 2.98f, 3.04f, -22.50f, -22.20f, canopyMat, false);
                CreateBoxBounds($"CH_Kitchen_FluoTube_{i}", g, fluoXs[i] - 1.00f, fluoXs[i] + 1.00f, 2.94f, 2.98f, -22.40f, -22.30f, coolFluoMat, false);
            }
        }

        // =========================================================================
        // ZONE 5 — CENTRAL DOUBLE-SIDED ISLAND BAR (OPEN 3 ARCHES! X = -42.50 .. -34.20)
        // =========================================================================
        private static void BuildZone5LongBarWing(
            Transform root, Material whiteCanopyMat, Material darkWoodMat, Material darkWoodMatte,
            Material blackMetalMat, Material magentaLedMat, Material barRiserGlowMat,
            Material warmBulbMat, Material tvMusicMat, Material tvSportsMat, Material stainlessMat, Material[] bottleMats)
        {
            Transform g = CreateGroup("Zone5_BarDecor", root);

            // 1. Double-sided sculpted wavy white ceiling canopies (North & South!) + Magenta cove LED
            int segs = 9;
            for (int i = 0; i < segs; i++)
            {
                float t = i / (float)(segs - 1);
                float cx = Mathf.Lerp(-42.30f, -34.45f, t);
                float waveY = 2.86f + 0.08f * Mathf.Sin(t * Mathf.PI * 2.0f);
                CreateBox($"CH_BarCanopyN_Seg_{i}", g, new Vector3(cx, waveY, -20.25f), new Vector3(1.10f, 0.08f, 1.32f), whiteCanopyMat);
                CreateBox($"CH_BarCanopyS_Seg_{i}", g, new Vector3(cx, waveY, -21.80f), new Vector3(1.10f, 0.08f, 1.32f), whiteCanopyMat);
            }
            for (int i = 0; i < 8; i++)
            {
                float lx = -41.90f + i * 1.02f;
                CreateCeilingDisc(g, $"CH_BarCanopySpotN_{i}", new Vector3(lx, 2.805f, -20.15f), 0.06f, warmBulbMat);
                CreateCeilingDisc(g, $"CH_BarCanopySpotS_{i}", new Vector3(lx, 2.805f, -21.90f), 0.06f, warmBulbMat);
            }
            // Magenta/Purple cove LED strip along South face of bar soffit (matching Salón Sur photo identity!)
            CreateBoxBounds("CH_Z5_SouthCoveMagentaLed", g, -47.20f, -34.00f, 2.845f, 2.885f, -22.10f, -22.03f, magentaLedMat, false);

            // 2. Central LOW illuminated liquor bottle spine (columns sit strictly INSIDE Z = -21.22..-20.83!)
            // Leaves Y = 1.42..2.55 COMPLETELY OPEN see-through across all 3 arches!
            CreateBoxBounds("CH_Bar_BottleSpineBase", g, -42.35f, -34.35f, FloorTopY, 1.20f, -21.22f, -20.83f, darkWoodMatte, true);
            CreateBoxBounds("CH_Bar_BottleSpineRiser", g, -42.30f, -34.40f, 1.20f, 1.26f, -21.18f, -20.87f, barRiserGlowMat, false);
            (float bx0, float bx1)[] bays = { (-42.20f, -39.95f), (-39.50f, -37.20f), (-36.75f, -34.45f) };
            for (int b = 0; b < bays.Length; b++)
            {
                for (int row = 0; row < 2; row++)
                {
                    float bz = row == 0 ? -20.94f : -21.11f;
                    for (int k = 0; k < 12; k++)
                    {
                        float bx = Mathf.Lerp(bays[b].bx0, bays[b].bx1, k / 11f);
                        var bottle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        bottle.name = $"CH_SpineBottle_{b}_{row}_{k}"; bottle.transform.SetParent(g, false);
                        float bh = 0.052f + ((b * 7 + row * 3 + k * 5) % 4) * 0.009f; // top Y = 1.364..1.418
                        bottle.transform.localPosition = new Vector3(bx, 1.26f + bh, bz);
                        bottle.transform.localScale = new Vector3(0.048f, bh, 0.048f);
                        SetMat(bottle, bottleMats[(b * 3 + row + k) % bottleMats.Length]);
                        UnityEngine.Object.DestroyImmediate(bottle.GetComponent<Collider>());
                    }
                }
            }

            // 3. NORTH Bar Counter + Magenta Under-Lip LED + 9 High Cross-Back Barstools (facing South -Z)
            CreateBoxBounds("CH_Bar_CounterBody_N", g, -42.50f, -34.30f, FloorTopY, 1.24f, -20.16f, -19.76f, darkWoodMatte, true);
            for (int p = 0; p < 6; p++)
            {
                float px = -41.78f + p * 1.34f;
                CreateBox($"CH_BarN_FrontPanel_{p}", g, new Vector3(px, 0.70f, -19.745f), new Vector3(1.12f, 0.74f, 0.025f), darkWoodMat);
            }
            CreateBoxBounds("CH_Bar_TopSlab_N", g, -42.54f, -34.26f, 1.24f, 1.32f, -20.20f, -19.66f, darkWoodMat, true);
            CreateBoxBounds("CH_Bar_MagentaLed_N", g, -42.50f, -34.30f, 1.20f, 1.24f, -19.75f, -19.70f, magentaLedMat, false);
            for (int s = 0; s < 9; s++)
            {
                float sx = -41.90f + s * 0.88f;
                BuildHighBarstool(g, $"CH_Barstool_N_{s}", new Vector3(sx, FloorTopY, -19.36f), 0f, darkWoodMat, blackMetalMat);
            }

            // 4. SOUTH Bar Counter + Magenta Under-Lip LED + 9 High Cross-Back Barstools (facing North +Z)
            CreateBoxBounds("CH_Bar_CounterBody_S", g, -42.50f, -34.30f, FloorTopY, 1.24f, -22.29f, -21.89f, darkWoodMatte, true);
            for (int p = 0; p < 6; p++)
            {
                float px = -41.78f + p * 1.34f;
                CreateBox($"CH_BarS_FrontPanel_{p}", g, new Vector3(px, 0.70f, -22.305f), new Vector3(1.12f, 0.74f, 0.025f), darkWoodMat);
            }
            CreateBoxBounds("CH_Bar_TopSlab_S", g, -42.54f, -34.26f, 1.24f, 1.32f, -22.39f, -21.85f, darkWoodMat, true);
            CreateBoxBounds("CH_Bar_MagentaLed_S", g, -42.50f, -34.30f, 1.20f, 1.24f, -22.35f, -22.30f, magentaLedMat, false);
            for (int s = 0; s < 9; s++)
            {
                float sx = -41.90f + s * 0.88f;
                BuildHighBarstool(g, $"CH_Barstool_S_{s}", new Vector3(sx, FloorTopY, -22.69f), 180f, darkWoodMat, blackMetalMat);
            }

            // 5. 5 Suspended Arch TVs (bottom Y = 1.91m — high above Y = 1.72m open sightline!)
            // 2 facing North (center bay left unobstructed!)
            BuildWallTv(g, "CH_BarArchTV_N_0", new Vector3(-41.12f, 2.22f, -20.90f), Quaternion.Euler(8f, 180f, 0f), new Vector2(1.08f, 0.62f), blackMetalMat, tvMusicMat);
            BuildWallTv(g, "CH_BarArchTV_N_1", new Vector3(-35.60f, 2.22f, -20.90f), Quaternion.Euler(8f, 180f, 0f), new Vector2(1.08f, 0.62f), blackMetalMat, tvSportsMat);
            // 3 facing South (matching Dec 2023 Photo 1!)
            BuildWallTv(g, "CH_BarArchTV_S_0", new Vector3(-41.12f, 2.22f, -21.15f), Quaternion.Euler(8f, 0f, 0f), new Vector2(1.08f, 0.62f), blackMetalMat, tvSportsMat);
            BuildWallTv(g, "CH_BarArchTV_S_1", new Vector3(-38.36f, 2.22f, -21.15f), Quaternion.Euler(8f, 0f, 0f), new Vector2(1.08f, 0.62f), blackMetalMat, tvMusicMat);
            BuildWallTv(g, "CH_BarArchTV_S_2", new Vector3(-35.60f, 2.22f, -21.15f), Quaternion.Euler(8f, 0f, 0f), new Vector2(1.08f, 0.62f), blackMetalMat, tvSportsMat);

            // 6. 2 POS Cash Registers & Shakers + Clear AI NPC Anchors
            CreateBox("CH_Bar_POS_W_Base", g, new Vector3(-42.30f, 1.36f, -19.95f), new Vector3(0.28f, 0.08f, 0.24f), blackMetalMat);
            CreateBox("CH_Bar_POS_W_Screen", g, new Vector3(-42.30f, 1.56f, -20.03f), new Vector3(0.32f, 0.24f, 0.03f), blackMetalMat);
            for (int sh = 0; sh < 3; sh++)
            {
                var shaker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shaker.name = $"CH_Bar_Shaker_{sh}"; shaker.transform.SetParent(g, false);
                shaker.transform.localPosition = new Vector3(-41.60f + sh * 0.14f, 1.42f, -19.95f);
                shaker.transform.localScale = new Vector3(0.068f, 0.10f, 0.068f);
                SetMat(shaker, stainlessMat); UnityEngine.Object.DestroyImmediate(shaker.GetComponent<Collider>());
            }
            // East-end Dell POS cash register (Dec 2024 Photo 3!)
            CreateBox("CH_Bar_POS_E_Base", g, new Vector3(-34.55f, 1.36f, -22.08f), new Vector3(0.28f, 0.08f, 0.24f), blackMetalMat);
            CreateBox("CH_Bar_POS_E_Screen", g, new Vector3(-34.55f, 1.56f, -22.00f), new Vector3(0.32f, 0.24f, 0.03f), blackMetalMat);

            var bartenderAnchor = new GameObject("Chihuas_BartenderStation");
            bartenderAnchor.transform.SetParent(g, false);
            bartenderAnchor.transform.localPosition = new Vector3(-38.36f, FloorTopY, -20.50f);
            bartenderAnchor.transform.localRotation = Quaternion.Euler(0f, 0f, 0f); // Faces North +Z

            var cashierAnchor = new GameObject("Chihuas_CashierStation");
            cashierAnchor.transform.SetParent(g, false);
            cashierAnchor.transform.localPosition = new Vector3(-34.80f, FloorTopY, -21.55f);
            cashierAnchor.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Faces South -Z
        }

        // =========================================================================
        // ZONE 6 — SOUTH-WEST EXIT ALCOVE (413 C. Ignacio Mariscal, X = -51.60 .. -47.20)
        // =========================================================================
        private static void BuildZone6ExitAlcove(
            Transform root, Material tuftedLeatherMat, Material darkWoodMat, Material darkWoodMatte,
            Material blackMetalMat, Material blackSlatMat, Material warmBulbMat, Material tvMusicMat,
            Material exitSignMat, Material doormatMat, Material stainlessMat, Material plantMat,
            Material potMat, Material photoGalleryMat, Material napkinWhiteMat, Material menuCardMat, Material acWhiteMat)
        {
            Transform g = CreateGroup("Zone6_ExitAlcoveDecor", root);

            // L-shaped black tufted leather corner booth against South & West stone walls
            CreateBoxBounds("CH_Z6_BoothSeatS", g, -51.45f, -48.65f, FloorTopY, 0.66f, -23.25f, -22.72f, tuftedLeatherMat, true);
            CreateBoxBounds("CH_Z6_BoothBackS", g, -51.45f, -48.65f, 0.66f, 1.24f, -23.28f, -23.10f, tuftedLeatherMat, true);
            CreateBoxBounds("CH_Z6_BoothSeatW", g, -51.45f, -50.90f, FloorTopY, 0.66f, -22.72f, -22.18f, tuftedLeatherMat, true);
            CreateBoxBounds("CH_Z6_BoothBackW", g, -51.48f, -51.30f, 0.66f, 1.24f, -22.72f, -22.18f, tuftedLeatherMat, true);

            // Booth square dark-wood table + props
            CreatePedestalTable(g, "CH_Z6_BoothTable", new Vector3(-49.65f, FloorTopY, -22.62f), 0.78f, 0.68f, darkWoodMat, blackMetalMat, napkinWhiteMat, menuCardMat, stainlessMat);

            // Half-wall wood divider + 4-bar horizontal black metal rail + 3 small potted green plants
            CreateBoxBounds("CH_Z6_HalfWallDivider", g, -51.45f, -48.65f, FloorTopY, 1.12f, -22.25f, -22.09f, darkWoodMatte, true);
            CreateBoothDividerRail(g, "CH_Z6_DividerRail", -50.05f, -22.17f, darkWoodMat, blackMetalMat, spanZ: false, widthX: 2.74f);
            for (int p = 0; p < 3; p++)
                CreatePottedPlant(g, $"CH_Z6_RailPlant_{p}", new Vector3(-50.95f + p * 0.90f, 1.13f, -22.17f), 0.09f, 0.16f, potMat, plantMat);

            // 1 Flat-Screen TV on dark-blue South wall above L-booth (faces North +Z)
            BuildWallTv(g, "CH_AlcoveTV", new Vector3(-49.60f, 2.26f, -23.24f), Quaternion.Euler(0f, 180f, 0f), new Vector2(1.24f, 0.72f), blackMetalMat, tvMusicMat);

            // 1 Spherical wood-slat chandelier (bottom Y = 2.25m, clear of player head!)
            CreateSphericalChandelier(g, "CH_Chandelier_Z6", new Vector3(-49.40f, 2.52f, -21.37f), 3.09f, 0.27f, blackSlatMat, warmBulbMat);

            // Glowing green EXIT sign above 413 Mariscal double door (faces East +X)
            CreateBox("CH_Z6_ExitSign_Box", g, new Vector3(-51.49f, 2.58f, -21.37f), new Vector3(0.06f, 0.24f, 0.44f), blackMetalMat);
            CreateQuad("CH_Z6_ExitSign_Face", g, new Vector3(-51.455f, 2.58f, -21.37f), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.38f, 0.19f), exitSignMat);

            // Black entrance doormat & cylindrical stainless trash bin
            CreateBox("CH_Z6_Doormat", g, new Vector3(-50.95f, FloorTopY + 0.004f, -21.37f), new Vector3(0.88f, 0.008f, 1.48f), doormatMat);
            var bin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bin.name = "CH_Z6_TrashBin"; bin.transform.SetParent(g, false);
            bin.transform.localPosition = new Vector3(-50.85f, FloorTopY + 0.34f, -20.28f);
            bin.transform.localScale = new Vector3(0.28f, 0.34f, 0.28f);
            SetMat(bin, stainlessMat); UnityEngine.Object.DestroyImmediate(bin.GetComponent<Collider>());

            // Framed B&W photo on yellow North wall (faces South -Z) + wall switches/alarm box
            CreateBox("CH_Z6_PhotoFrame", g, new Vector3(-49.25f, 1.68f, -20.07f), new Vector3(1.52f, 0.88f, 0.03f), blackMetalMat);
            CreateQuad("CH_Z6_FramedPhoto", g, new Vector3(-49.25f, 1.68f, -20.092f), Quaternion.identity, new Vector2(1.42f, 0.78f), photoGalleryMat);
            CreateBox("CH_Z6_WallSwitch_0", g, new Vector3(-50.82f, 1.25f, -20.07f), new Vector3(0.14f, 0.22f, 0.03f), acWhiteMat);
            CreateBox("CH_Z6_WallSwitch_1", g, new Vector3(-50.56f, 1.38f, -20.07f), new Vector3(0.18f, 0.14f, 0.04f), acWhiteMat);
        }

        // =========================================================================
        // ZONE 7 — SALÓN SUR: DOUBLE-HEIGHT SOUTH SALON (X = -47.20 .. -34.00, Z = -26.40 .. -22.00)
        // =========================================================================
        private static void BuildZone7SouthSalon(
            Transform root, Material videoWallMat, Material southLogoMat, Material vasOVienesMat,
            Material tipoCambioMat, Material southGalleryMat, Material stackedStoneMat,
            Material tuftedLeatherMat, Material darkWoodMat, Material darkWoodMatte,
            Material cubeLightMat, Material cubeMidMat, Material cubeDarkMat,
            Material blackMetalMat, Material blackSlatMat, Material warmBulbMat,
            Material talaveraMat, Material plantGreenMat, Material napkinWhiteMat,
            Material menuCardMat, Material stainlessMat, Material bronzeMat, Material fireRedMat)
        {
            Transform g = CreateGroup("Zone7_SouthSalonDecor", root);

            // 1. Dark ceiling side trim beams + 3 giant spherical wood-slat chandeliers
            CreateBoxBounds("CH_Z7_CeilingBeamN", g, -47.20f, -34.00f, 4.30f, 4.52f, -22.36f, -22.00f, blackMetalMat, false);
            CreateBoxBounds("CH_Z7_CeilingBeamS", g, -47.20f, -34.00f, 4.30f, 4.52f, -26.36f, -26.00f, blackMetalMat, false);
            float[] chXs = { -36.80f, -40.60f, -44.40f };
            for (int i = 0; i < chXs.Length; i++)
                CreateSphericalChandelier(g, $"CH_Chandelier_Z7_{i}", new Vector3(chXs[i], 3.65f, -24.20f), 4.51f, 0.42f, blackSlatMat, warmBulbMat);

            // 6 black angled track spotlight cans along North upper bar fascia
            for (int i = 0; i < 6; i++)
            {
                float sx = -46.20f + i * 2.25f;
                var can = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                can.name = $"CH_Z7_TrackCan_{i}"; can.transform.SetParent(g, false);
                can.transform.localPosition = new Vector3(sx, 4.18f, -22.15f);
                can.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
                can.transform.localScale = new Vector3(0.11f, 0.14f, 0.11f);
                SetMat(can, blackMetalMat); UnityEngine.Object.DestroyImmediate(can.GetComponent<Collider>());
            }

            // 2. WEST FEATURE WALL: Giant 4x3 Glowing Video Wall + Compact Logo + Fire Extinguisher + Pancho Villa Statue
            CreateBox("CH_Z7_VideoWall4x3_Bezel", g, new Vector3(-47.08f, 3.12f, -24.66f), new Vector3(0.06f, 1.54f, 2.74f), blackMetalMat);
            CreateQuad("CH_Z7_VideoWall4x3", g, new Vector3(-47.042f, 3.12f, -24.66f), Quaternion.Euler(0f, -90f, 0f), new Vector2(2.64f, 1.44f), videoWallMat);

            CreateBox("CH_SouthLogo_BackFrame", g, new Vector3(-47.09f, 2.38f, -22.725f), new Vector3(0.05f, 0.56f, 1.02f), darkWoodMatte);
            CreateQuad("CH_SouthLogoSign", g, new Vector3(-47.058f, 2.38f, -22.725f), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.96f, 0.50f), southLogoMat);

            // Red fire extinguisher mounted beside SW pillar
            var ext = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ext.name = "CH_Z7_FireExtinguisher"; ext.transform.SetParent(g, false);
            ext.transform.localPosition = new Vector3(-47.05f, 1.35f, -26.02f);
            ext.transform.localScale = new Vector3(0.14f, 0.28f, 0.14f);
            SetMat(ext, fireRedMat); UnityEngine.Object.DestroyImmediate(ext.GetComponent<Collider>());

            // Pancho Villa bronze statue in SW corner
            Transform villaS = CreateGroup("CH_Z7_PanchoVillaStatue", g);
            villaS.localPosition = new Vector3(-46.62f, FloorTopY, -25.95f);
            CreateBox("Pedestal", villaS, new Vector3(0f, 0.30f, 0f), new Vector3(0.30f, 0.60f, 0.30f), blackMetalMat);
            var vBody = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            vBody.name = "Figure"; vBody.transform.SetParent(villaS, false);
            vBody.transform.localPosition = new Vector3(0f, 0.96f, 0f);
            vBody.transform.localScale = new Vector3(0.24f, 0.36f, 0.20f);
            SetMat(vBody, bronzeMat); UnityEngine.Object.DestroyImmediate(vBody.GetComponent<Collider>());
            var vHat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            vHat.name = "Sombrero"; vHat.transform.SetParent(villaS, false);
            vHat.transform.localPosition = new Vector3(0f, 1.32f, 0f);
            vHat.transform.localScale = new Vector3(0.36f, 0.028f, 0.36f);
            SetMat(vHat, bronzeMat); UnityEngine.Object.DestroyImmediate(vHat.GetComponent<Collider>());

            // 3. EAST FEATURE WALL: "VAS Ó VIENES pero siempre VUELVES" + stacked stone + TIPO DE CAMBIO / NO FUMAR
            CreateBoxBounds("CH_Z7_EastStoneCladding", g, -34.11f, -34.07f, FloorTopY, 2.28f, -26.30f, -22.25f, stackedStoneMat, false);
            CreateBox("CH_VasOVienes_Back", g, new Vector3(-34.12f, 3.25f, -24.10f), new Vector3(0.06f, 1.84f, 2.34f), darkWoodMatte);
            CreateQuad("CH_VasOVienesSign", g, new Vector3(-34.158f, 3.25f, -24.10f), Quaternion.Euler(0f, 90f, 0f), new Vector2(2.22f, 1.74f), vasOVienesMat);
            CreateQuad("CH_TipoCambioSign", g, new Vector3(-34.16f, 1.65f, -22.45f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.30f, 0.44f), tipoCambioMat);

            // 4. SOUTH FEATURE WALL: B&W Photo Gallery (West) + 3D Wood Cube Mural & 5 Talavera Plants (East)
            CreateBox("CH_Z7_GalleryFrame", g, new Vector3(-43.50f, 3.62f, -26.30f), new Vector3(5.94f, 1.46f, 0.04f), blackMetalMat);
            CreateQuad("CH_SouthPhotoGallery", g, new Vector3(-43.50f, 3.62f, -26.275f), Quaternion.Euler(0f, 180f, 0f), new Vector2(5.80f, 1.36f), southGalleryMat);

            // 3D Staggered Wooden Cube Art Mural (3 rows x 9 cols matching Dec 2021 & Sep 2026 photos!)
            Transform cubeMural = CreateGroup("CH_Z7_WoodCubeMural", g);
            Material[] cubeMats = { cubeLightMat, cubeMidMat, cubeDarkMat };
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 9; col++)
                {
                    float cx = Mathf.Lerp(-39.95f, -34.65f, col / 8f);
                    float cy = 3.22f + row * 0.42f;
                    float depth = 0.08f + ((row * 3 + col * 5) % 4) * 0.032f;
                    CreateBox($"WoodCube_{row}_{col}", cubeMural, new Vector3(cx, cy, -26.30f + depth * 0.5f), new Vector3(0.46f, 0.34f, depth), cubeMats[(row + col) % cubeMats.Length]);
                }
            }
            // 5 Talavera Potted Plants on the cream soffit ledge
            for (int p = 0; p < 5; p++)
            {
                float px = Mathf.Lerp(-39.80f, -34.70f, p / 4f);
                CreatePottedPlant(g, $"CH_Z7_TalaveraPlant_{p}", new Vector3(px, 2.79f, -26.18f), 0.13f, 0.24f, talaveraMat, plantGreenMat);
            }

            // 5. 3 South Wall Tufted Booths (X = -46.20 .. -36.45, leaving 175 Azucenas door X = -36.20..-35.30 clear!)
            CreateBoxBounds("CH_Z7_BoothBenchS", g, -46.20f, -36.45f, FloorTopY, 0.66f, -26.30f, -25.84f, tuftedLeatherMat, true);
            CreateBoxBounds("CH_Z7_BoothBackS", g, -46.20f, -36.45f, 0.66f, 1.32f, -26.32f, -26.14f, tuftedLeatherMat, true);
            float[] sDivXs = { -43.00f, -39.70f };
            for (int d = 0; d < sDivXs.Length; d++)
            {
                CreateBoxBounds($"CH_Z7_BoothDiv_{d}", g, sDivXs[d] - 0.05f, sDivXs[d] + 0.05f, FloorTopY, 1.32f, -26.14f, -25.25f, darkWoodMatte, true);
                CreateBoothWingRail(g, $"CH_Z7_BoothRail_{d}", sDivXs[d], -26.14f, -25.25f, 1.32f, 1.82f, blackMetalMat);
            }
            float[] sBoothXs = { -44.60f, -41.35f, -38.08f };
            for (int b = 0; b < sBoothXs.Length; b++)
            {
                CreatePedestalTable(g, $"CH_Z7_BoothTable_{b}", new Vector3(sBoothXs[b], FloorTopY, -25.44f), 0.86f, 0.54f, darkWoodMat, blackMetalMat, napkinWhiteMat, menuCardMat, stainlessMat);
                BuildCrossBackChair(g, $"CH_Z7_BoothChair_{b}_L", new Vector3(sBoothXs[b] - 0.25f, FloorTopY, -25.06f), 180f, darkWoodMat, blackMetalMat);
                BuildCrossBackChair(g, $"CH_Z7_BoothChair_{b}_R", new Vector3(sBoothXs[b] + 0.25f, FloorTopY, -25.06f), 180f, darkWoodMat, blackMetalMat);
            }
            // 6 warm soffit downlights along South soffit beam
            for (int i = 0; i < 6; i++)
                CreateCeilingDisc(g, $"CH_Z7_SoffitSpot_{i}", new Vector3(-46.00f + i * 2.15f, 2.442f, -26.18f), 0.068f, warmBulbMat);

            // 6. 4 Central Salón Sur Dining Tables (Z = -24.02, 2 chairs E/W -> promenade Z = -23.28 wide open!)
            float[] sTableXs = { -36.90f, -39.30f, -41.70f, -44.10f };
            for (int t = 0; t < sTableXs.Length; t++)
                BuildDiningTableSet(g, $"CH_Z7_DiningTable_{t}", new Vector3(sTableXs[t], FloorTopY, -24.02f), 0.68f, 2, darkWoodMat, blackMetalMat, napkinWhiteMat, menuCardMat, stainlessMat);
        }

        // =========================================================================
        // PERMANENT TUNED LIGHTING BUDGET (14 point lights, shadows = None)
        // =========================================================================
        private static void BuildPermanentLighting(Transform root)
        {
            Transform g = CreateGroup("Lighting", root);
            (float x, float y, float z, UColor color, float intensity, float range)[] lights =
            {
                (-15.25f, 2.48f, -17.18f, new UColor(1.00f, 0.86f, 0.62f), 1.35f, 7.0f),   // Z1 corridor
                (-22.15f, 2.48f, -17.04f, new UColor(1.00f, 0.84f, 0.56f), 1.25f, 6.8f),   // Z2 BAÑOS
                (-28.80f, 3.65f, -18.25f, new UColor(1.00f, 0.86f, 0.64f), 1.65f, 10.0f),  // Z3 East
                (-36.50f, 3.65f, -18.25f, new UColor(1.00f, 0.86f, 0.64f), 1.65f, 10.5f),  // Z3 Center
                (-44.20f, 3.65f, -18.25f, new UColor(1.00f, 0.86f, 0.64f), 1.65f, 10.0f),  // Z3 West
                (-30.00f, 2.65f, -22.30f, new UColor(0.86f, 0.95f, 1.00f), 1.50f, 7.5f),   // Z4 Open kitchen cool
                (-36.20f, 2.25f, -19.85f, new UColor(0.88f, 0.28f, 0.98f), 1.95f, 8.2f),   // Z5 Bar N East Magenta
                (-40.80f, 2.25f, -19.85f, new UColor(0.88f, 0.28f, 0.98f), 1.95f, 8.2f),   // Z5 Bar N West Magenta
                (-36.20f, 2.25f, -22.25f, new UColor(0.88f, 0.28f, 0.98f), 1.95f, 8.2f),   // Z5 Bar S East Magenta
                (-40.80f, 2.25f, -22.25f, new UColor(0.88f, 0.28f, 0.98f), 1.95f, 8.2f),   // Z5 Bar S West Magenta
                (-49.40f, 2.45f, -21.45f, new UColor(1.00f, 0.84f, 0.60f), 1.15f, 6.2f),   // Z6 SW Exit alcove
                (-36.80f, 3.55f, -24.20f, new UColor(1.00f, 0.86f, 0.64f), 1.65f, 10.0f),  // Z7 Salón Sur East
                (-40.60f, 3.55f, -24.20f, new UColor(1.00f, 0.86f, 0.64f), 1.65f, 10.5f),  // Z7 Salón Sur Center
                (-44.40f, 3.55f, -24.20f, new UColor(1.00f, 0.86f, 0.64f), 1.65f, 10.0f),  // Z7 Salón Sur West
            };
            for (int i = 0; i < lights.Length; i++)
            {
                var lGo = new GameObject($"CH_Light_{i}");
                lGo.transform.SetParent(g, false);
                lGo.transform.localPosition = new Vector3(lights[i].x, lights[i].y, lights[i].z);
                var pt = lGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = lights[i].color;
                pt.intensity = lights[i].intensity;
                pt.range = lights[i].range;
                pt.shadows = LightShadows.None;
                pt.renderMode = LightRenderMode.Auto;
            }
        }

        // =========================================================================
        // REUSABLE FURNITURE & DECOR HELPERS
        // =========================================================================
        private static void CreateSphericalChandelier(Transform parent, string name, Vector3 center, float ceilingY, float radius, Material slatMat, Material bulbMat)
        {
            Transform ch = CreateGroup(name, parent);
            ch.localPosition = center;
            float rodLen = Mathf.Max(0.15f, ceilingY - center.y - radius);
            var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rod.name = "Rod"; rod.transform.SetParent(ch, false);
            rod.transform.localPosition = new Vector3(0f, radius + rodLen * 0.5f, 0f);
            rod.transform.localScale = new Vector3(0.025f, rodLen * 0.5f, 0.025f);
            SetMat(rod, slatMat); UnityEngine.Object.DestroyImmediate(rod.GetComponent<Collider>());

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Bulb"; bulb.transform.SetParent(ch, false);
            bulb.transform.localPosition = Vector3.zero;
            bulb.transform.localScale = Vector3.one * (radius * 0.56f);
            SetMat(bulb, bulbMat); UnityEngine.Object.DestroyImmediate(bulb.GetComponent<Collider>());

            // Full 360-degree globe built from 12 meridian arcs of wooden slats
            for (int m = 0; m < 12; m++)
            {
                float ang = m * 30f;
                for (int s = 0; s < 8; s++)
                {
                    float lat = (s - 3.5f) * 20f * Mathf.Deg2Rad;
                    float rRing = Mathf.Cos(lat) * radius;
                    float y = Mathf.Sin(lat) * radius;
                    Vector3 p = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * rRing, y, Mathf.Sin(ang * Mathf.Deg2Rad) * rRing);
                    var slat = CreateBox($"Slat_{m}_{s}", ch, p, new Vector3(0.018f, radius * 0.34f, radius * 0.24f), slatMat);
                    slat.transform.localRotation = Quaternion.Euler(0f, -ang, -lat * Mathf.Rad2Deg * 0.65f);
                }
            }
        }

        private static void BuildNorthBooth(Transform parent, int idx, float cx, Material leatherMat, Material woodMat, Material metalMat, Material napkinMat, Material menuMat, Material stainlessMat)
        {
            Transform b = CreateGroup($"CH_NorthBooth_{idx}", parent);
            // Bench seat & tufted backrest against North stone wall (Z = -17.12 .. -16.36)
            CreateBoxBounds("Seat", b, cx - 0.88f, cx + 0.88f, FloorTopY, 0.66f, -16.96f, -16.38f, leatherMat, true);
            CreateBoxBounds("Backrest", b, cx - 0.88f, cx + 0.88f, 0.66f, 1.32f, -16.56f, -16.36f, leatherMat, true);
            // Table tucked neatly in front of bench (south edge at Z = -17.78, leaving main aisle wide open!)
            CreatePedestalTable(b, $"CH_BoothTable_{idx}", new Vector3(cx, FloorTopY, -17.34f), 0.92f, 0.62f, woodMat, metalMat, napkinMat, menuMat, stainlessMat);
            // 2 Cross-back chairs on South side of booth table
            BuildCrossBackChair(b, $"BoothChair_{idx}_L", new Vector3(cx - 0.28f, FloorTopY, -17.92f), 0f, woodMat, metalMat);
            BuildCrossBackChair(b, $"BoothChair_{idx}_R", new Vector3(cx + 0.28f, FloorTopY, -17.92f), 0f, woodMat, metalMat);
        }

        private static void CreateBoothWingRail(Transform parent, string name, float x, float minZ, float maxZ, float baseY, float topY, Material metalMat)
        {
            Transform rRoot = CreateGroup(name, parent);
            float midZ = 0.5f * (minZ + maxZ);
            float lenZ = Mathf.Abs(maxZ - minZ);
            float h = topY - baseY;
            float midY = baseY + h * 0.5f;
            CreateBox("PostF", rRoot, new Vector3(x, midY, minZ + 0.03f), new Vector3(0.04f, h, 0.04f), metalMat);
            CreateBox("PostB", rRoot, new Vector3(x, midY, maxZ - 0.03f), new Vector3(0.04f, h, 0.04f), metalMat);
            for (int i = 0; i < 4; i++)
            {
                float by = baseY + 0.12f + i * ((h - 0.16f) / 3f);
                CreateBox($"Bar_{i}", rRoot, new Vector3(x, by, midZ), new Vector3(0.022f, 0.022f, lenZ), metalMat);
            }
        }

        private static void CreateBoothDividerRail(Transform parent, string name, float cx, float cz, Material woodMat, Material metalMat, bool spanZ = true, float widthX = 0.86f)
        {
            Transform d = CreateGroup(name, parent);
            d.localPosition = new Vector3(cx, FloorTopY, cz);
            if (spanZ)
            {
                CreateBox("PostF", d, new Vector3(0f, 0.80f, -0.45f), new Vector3(0.05f, 1.60f, 0.05f), metalMat);
                CreateBox("PostB", d, new Vector3(0f, 0.80f, 0.45f), new Vector3(0.05f, 1.60f, 0.05f), metalMat);
                for (int r = 0; r < 4; r++)
                    CreateBox($"Bar_{r}", d, new Vector3(0f, 0.98f + r * 0.16f, 0f), new Vector3(0.025f, 0.025f, 0.92f), metalMat);
                CreateBox("Base", d, new Vector3(0f, 0.44f, 0f), new Vector3(0.09f, 0.88f, 0.94f), woodMat);
            }
            else
            {
                CreateBox("PostL", d, new Vector3(-widthX * 0.5f, 1.18f, 0f), new Vector3(0.045f, 0.56f, 0.045f), metalMat);
                CreateBox("PostR", d, new Vector3(widthX * 0.5f, 1.18f, 0f), new Vector3(0.045f, 0.56f, 0.045f), metalMat);
                for (int r = 0; r < 4; r++)
                    CreateBox($"Bar_{r}", d, new Vector3(0f, 1.00f + r * 0.13f, 0f), new Vector3(widthX, 0.022f, 0.022f), metalMat);
            }
        }

        private static void BuildDiningTableSet(Transform parent, string name, Vector3 pos, float size, int chairCount, Material woodMat, Material metalMat, Material napkinMat, Material menuMat, Material stainlessMat)
        {
            Transform g = CreateGroup(name, parent);
            g.localPosition = pos;
            CreatePedestalTable(g, "Table", Vector3.zero, size, size, woodMat, metalMat, napkinMat, menuMat, stainlessMat);
            float off = size * 0.5f + 0.24f;
            if (chairCount >= 2)
            {
                BuildCrossBackChair(g, "Chair_E", new Vector3(off, 0f, 0f), -90f, woodMat, metalMat);
                BuildCrossBackChair(g, "Chair_W", new Vector3(-off, 0f, 0f), 90f, woodMat, metalMat);
            }
            if (chairCount >= 4)
            {
                BuildCrossBackChair(g, "Chair_N", new Vector3(0f, 0f, off), 180f, woodMat, metalMat);
                BuildCrossBackChair(g, "Chair_S", new Vector3(0f, 0f, -off), 0f, woodMat, metalMat);
            }
        }

        private static void CreatePedestalTable(Transform parent, string name, Vector3 pos, float sizeX, float sizeZ, Material woodMat, Material metalMat, Material napkinMat, Material menuMat, Material stainlessMat)
        {
            Transform t = CreateGroup(name, parent);
            t.localPosition = pos;
            CreateBox("Top", t, new Vector3(0f, 0.76f, 0f), new Vector3(sizeX, 0.045f, sizeZ), woodMat, true);
            CreateBox("Post", t, new Vector3(0f, 0.37f, 0f), new Vector3(0.08f, 0.74f, 0.08f), metalMat, true);
            CreateBox("FootX", t, new Vector3(0f, 0.025f, 0f), new Vector3(0.54f, 0.05f, 0.07f), metalMat);
            CreateBox("FootZ", t, new Vector3(0f, 0.025f, 0f), new Vector3(0.07f, 0.05f, 0.54f), metalMat);

            // Napkin holder in "X", menu card & salt shaker
            CreateBox("Napkins", t, new Vector3(-0.08f, 0.84f, 0f), new Vector3(0.07f, 0.11f, 0.12f), napkinMat);
            CreateBox("NapkinWireA", t, new Vector3(-0.08f, 0.84f, 0.065f), new Vector3(0.11f, 0.11f, 0.01f), metalMat);
            CreateBox("MenuTent", t, new Vector3(0.08f, 0.86f, 0.02f), new Vector3(0.10f, 0.16f, 0.03f), menuMat);
            var salt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            salt.name = "Salt"; salt.transform.SetParent(t, false);
            salt.transform.localPosition = new Vector3(0.18f, 0.82f, -0.08f);
            salt.transform.localScale = new Vector3(0.042f, 0.045f, 0.042f);
            SetMat(salt, stainlessMat); UnityEngine.Object.DestroyImmediate(salt.GetComponent<Collider>());
        }

        private static void BuildCrossBackChair(Transform parent, string name, Vector3 pos, float yawDeg, Material woodMat, Material metalMat)
        {
            Transform c = CreateGroup(name, parent);
            c.localPosition = pos;
            c.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            CreateBox("Seat", c, new Vector3(0f, 0.45f, 0f), new Vector3(0.38f, 0.035f, 0.36f), woodMat);
            float[] lx = { -0.16f, 0.16f };
            float[] lz = { -0.15f, 0.15f };
            foreach (float x in lx)
                foreach (float z in lz)
                    CreateBox($"Leg_{x:F2}_{z:F2}", c, new Vector3(x, 0.225f, z), new Vector3(0.03f, 0.45f, 0.03f), metalMat);
            // Backrest posts + signature "X" crossbars on rear edge (-Z)
            CreateBox("BackPostL", c, new Vector3(-0.16f, 0.67f, -0.16f), new Vector3(0.028f, 0.44f, 0.028f), metalMat);
            CreateBox("BackPostR", c, new Vector3(0.16f, 0.67f, -0.16f), new Vector3(0.028f, 0.44f, 0.028f), metalMat);
            CreateBox("BackTop", c, new Vector3(0f, 0.88f, -0.16f), new Vector3(0.36f, 0.035f, 0.030f), metalMat);
            var xA = CreateBox("BackX_A", c, new Vector3(0f, 0.66f, -0.16f), new Vector3(0.42f, 0.022f, 0.018f), metalMat);
            xA.transform.localRotation = Quaternion.Euler(0f, 0f, 44f);
            var xB = CreateBox("BackX_B", c, new Vector3(0f, 0.66f, -0.16f), new Vector3(0.42f, 0.022f, 0.018f), metalMat);
            xB.transform.localRotation = Quaternion.Euler(0f, 0f, -44f);
        }

        private static void BuildHighBarstool(Transform parent, string name, Vector3 pos, float yawDeg, Material woodMat, Material metalMat)
        {
            Transform s = CreateGroup(name, parent);
            s.localPosition = pos;
            s.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            CreateBox("Seat", s, new Vector3(0f, 0.82f, 0f), new Vector3(0.38f, 0.04f, 0.36f), woodMat, true);
            float[] lx = { -0.16f, 0.16f };
            float[] lz = { -0.15f, 0.15f };
            foreach (float x in lx)
                foreach (float z in lz)
                    CreateBox($"Leg_{x:F2}_{z:F2}", s, new Vector3(x, 0.41f, z), new Vector3(0.03f, 0.82f, 0.03f), metalMat);
            CreateBox("FootF", s, new Vector3(0f, 0.28f, -0.15f), new Vector3(0.32f, 0.024f, 0.024f), metalMat);
            CreateBox("FootB", s, new Vector3(0f, 0.28f, 0.15f), new Vector3(0.32f, 0.024f, 0.024f), metalMat);
            // Backrest facing bar (North side of stool, back on South side Z = +0.16 -> faces -Z toward bar!)
            CreateBox("BackPostL", s, new Vector3(-0.16f, 1.04f, 0.16f), new Vector3(0.028f, 0.42f, 0.028f), metalMat);
            CreateBox("BackPostR", s, new Vector3(0.16f, 1.04f, 0.16f), new Vector3(0.028f, 0.42f, 0.028f), metalMat);
            CreateBox("BackTop", s, new Vector3(0f, 1.24f, 0.16f), new Vector3(0.36f, 0.034f, 0.028f), metalMat);
            var xA = CreateBox("BackX_A", s, new Vector3(0f, 1.03f, 0.16f), new Vector3(0.42f, 0.022f, 0.018f), metalMat);
            xA.transform.localRotation = Quaternion.Euler(0f, 0f, 44f);
            var xB = CreateBox("BackX_B", s, new Vector3(0f, 1.03f, 0.16f), new Vector3(0.42f, 0.022f, 0.018f), metalMat);
            xB.transform.localRotation = Quaternion.Euler(0f, 0f, -44f);
        }

        private static void BuildWallTv(Transform parent, string name, Vector3 pos, Quaternion rot, Vector2 screenSize, Material bezelMat, Material screenMat)
        {
            Transform tv = CreateGroup(name, parent);
            tv.localPosition = pos;
            tv.localRotation = rot;
            CreateBox("Bezel", tv, Vector3.zero, new Vector3(screenSize.x + 0.08f, screenSize.y + 0.08f, 0.05f), bezelMat);
            // Screen sits on local -Z face so Quaternion.Euler(tilt, 180, 0) faces +Z into the dining hall
            CreateQuad("Screen", tv, new Vector3(0f, 0f, -0.028f), Quaternion.identity, screenSize, screenMat);
        }

        private static void CreatePottedPlant(Transform parent, string name, Vector3 basePos, float r, float h, Material potMat, Material leafMat)
        {
            Transform p = CreateGroup(name, parent);
            p.localPosition = basePos;
            var pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pot.name = "Pot"; pot.transform.SetParent(p, false);
            pot.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
            pot.transform.localScale = new Vector3(r * 1.8f, h * 0.5f, r * 1.8f);
            SetMat(pot, potMat); UnityEngine.Object.DestroyImmediate(pot.GetComponent<Collider>());
            for (int f = 0; f < 4; f++)
            {
                float a = f * 90f * Mathf.Deg2Rad;
                var leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                leaf.name = $"Leaf_{f}"; leaf.transform.SetParent(p, false);
                leaf.transform.localPosition = new Vector3(Mathf.Cos(a) * r * 0.45f, h + r * 0.55f, Mathf.Sin(a) * r * 0.45f);
                leaf.transform.localScale = new Vector3(r * 1.15f, r * 1.45f, r * 0.90f);
                SetMat(leaf, leafMat); UnityEngine.Object.DestroyImmediate(leaf.GetComponent<Collider>());
            }
        }

        private static void CreateCeilingDisc(Transform parent, string name, Vector3 pos, float r, Material mat)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            d.name = name; d.transform.SetParent(parent, false);
            d.transform.localPosition = pos;
            d.transform.localScale = new Vector3(r * 2f, 0.008f, r * 2f);
            SetMat(d, mat); UnityEngine.Object.DestroyImmediate(d.GetComponent<Collider>());
        }

        private static GameObject CreateQuad(string name, Transform parent, Vector3 pos, Quaternion rot, Vector2 scale, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name; q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = rot;
            q.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            SetMat(q, mat);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            return q;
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

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            SetMat(go, mat);
            if (!keepCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void AssignChildMat(Transform root, string nameContains, Material mat)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null && string.Equals(r.gameObject.name, nameContains, StringComparison.Ordinal))
                {
                    r.sharedMaterial = mat;
                }
            }
        }

        private static void SetMat(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        // =========================================================================
        // VERIFICATION & SCREENSHOTS
        // =========================================================================
        private static bool RunVerificationChecks()
        {
            int passed = 0; int total = 0;
            void Check(string label, bool cond)
            {
                total++;
                if (cond) { passed++; Debug.Log($"[ChihuasIntVerify] PASS: {label}"); }
                else { Debug.LogError($"[ChihuasIntVerify] FAIL: {label}"); }
            }

            // 1. Idempotency
            int rootCount = 0;
            foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
                if (tr != null && tr.gameObject.scene.IsValid() && tr.name == InteriorRootName) rootCount++;
            Check($"Single {InteriorRootName} instance", rootCount == 1);

            // 2. All key permanent Phase C twin-salon landmarks exist
            Check("Key Phase C signage, chandeliers, twin salons, 4x3 Video Wall, VAS Ó VIENES, island bar & TVs present",
                GameObject.Find("CH_WestLogoSign") != null &&
                GameObject.Find("CH_SouthLogoSign") != null &&
                GameObject.Find("CH_VasOVienesSign") != null &&
                GameObject.Find("CH_Z7_VideoWall4x3") != null &&
                GameObject.Find("CH_TipoCambioSign") != null &&
                GameObject.Find("CH_MexicoMapMural") != null &&
                GameObject.Find("CH_BanosSign_FaceW") != null &&
                GameObject.Find("CH_JuarezPhotoGallery_0") != null &&
                GameObject.Find("CH_SouthPhotoGallery") != null &&
                GameObject.Find("CH_Chandelier_Z3_4") != null &&
                GameObject.Find("CH_Chandelier_Z7_2") != null &&
                GameObject.Find("CH_Bar_CounterBody_N") != null &&
                GameObject.Find("CH_Bar_CounterBody_S") != null &&
                GameObject.Find("CH_Barstool_N_8") != null &&
                GameObject.Find("CH_Barstool_S_8") != null &&
                GameObject.Find("CH_Z6_ExitSign_Face") != null &&
                GameObject.Find("Chihuas_BartenderStation") != null &&
                GameObject.Find("Chihuas_CashierStation") != null);

            // 3. Continuous player walkability across BOTH salons, cross-passage & exit alcove (r = 0.28m)
            float r = 0.28f;
            Vector3[] walkPts =
            {
                new Vector3(-11.00f, FloorTopY, -17.18f), // Sidewalk
                new Vector3(-15.00f, FloorTopY, -17.18f), // Z1 corridor
                new Vector3(-18.50f, FloorTopY, -17.16f), // Inner glass door
                new Vector3(-22.00f, FloorTopY, -17.04f), // Z2 BAÑOS hallway
                new Vector3(-25.80f, FloorTopY, -17.04f), // Z3 BAÑOS mouth
                new Vector3(-28.00f, FloorTopY, -18.55f), // Z3 Salón Norte aisle East
                new Vector3(-36.50f, FloorTopY, -18.55f), // Z3 Salón Norte aisle Center
                new Vector3(-44.00f, FloorTopY, -18.55f), // Z3 Salón Norte aisle West
                new Vector3(-45.95f, FloorTopY, -21.02f), // West Cross-Passage N<->S
                new Vector3(-49.50f, FloorTopY, -21.37f), // Z6 SW Exit Alcove
                new Vector3(-45.50f, FloorTopY, -23.28f), // Z7 Salón Sur aisle West
                new Vector3(-41.00f, FloorTopY, -23.28f), // Z7 Salón Sur aisle Center
                new Vector3(-36.50f, FloorTopY, -23.28f), // Z7 Salón Sur aisle East
            };
            bool walkOk = true;
            foreach (var pt in walkPts)
            {
                Collider[] hits = Physics.OverlapCapsule(
                    new Vector3(pt.x, pt.y + r + 0.05f, pt.z),
                    new Vector3(pt.x, pt.y + 1.80f - r - 0.05f, pt.z),
                    r, ~0, QueryTriggerInteraction.Ignore);
                foreach (var h in hits)
                {
                    if (h != null && h.enabled && !h.isTrigger)
                    {
                        Debug.LogError($"  [CH INT OBSTACLE] at {pt}: '{h.gameObject.name}' bounds={h.bounds}");
                        walkOk = false;
                    }
                }
            }
            Check("Unobstructed walkability across Salón Norte, Salón Sur, cross-passage & exit alcove (r=0.28m)", walkOk);

            // 4. Clear bartender & cashier standing pockets behind the double-sided island bar
            bool CheckAnchorClear(string anchorName)
            {
                GameObject a = GameObject.Find(anchorName);
                if (a == null) { Debug.LogError($"  [ANCHOR MISSING] {anchorName}"); return false; }
                Vector3 bp = a.transform.position;
                Collider[] hits = Physics.OverlapCapsule(
                    new Vector3(bp.x, bp.y + 0.30f, bp.z),
                    new Vector3(bp.x, bp.y + 1.35f, bp.z),
                    0.26f, ~0, QueryTriggerInteraction.Ignore);
                bool ok = true;
                foreach (var h in hits)
                {
                    if (h != null && h.enabled && !h.isTrigger)
                    {
                        Debug.LogError($"  [ANCHOR OBSTACLE] {anchorName} hit '{h.gameObject.name}'");
                        ok = false;
                    }
                }
                return ok;
            }
            Check("Future AI anchors Chihuas_BartenderStation & Chihuas_CashierStation unobstructed (r=0.26m)",
                CheckAnchorClear("Chihuas_BartenderStation") && CheckAnchorClear("Chihuas_CashierStation"));

            // 5. Open-arch sightline raycast through the central island bar (above low bottles Y=1.42, below arch TVs Y=1.91)
            bool archSightlineOk = false;
            if (Physics.Raycast(new Vector3(-38.36f, 1.72f, -18.55f), Vector3.back, out var archHit, 10.0f))
            {
                archSightlineOk = archHit.collider != null &&
                                  string.Equals(archHit.collider.gameObject.name, "CH_Z7_SouthStoneWall_West", StringComparison.Ordinal);
                Debug.Log($"  [INT ARCH SIGHTLINE] hit '{archHit.collider?.gameObject.name}' at {archHit.point}");
            }
            Check("Open-arch sightline raycast connects Salón Norte -> Salón Sur South stone wall through bottles/TVs", archSightlineOk);

            // 6. All 18 procedural textures exist on disk
            string[] reqTex = {
                "T_CH_WoodPlankFloor.png", "T_CH_StackedStone.png", "T_CH_SteppedBrick.png", "T_CH_TuftedLeather.png",
                "T_CH_WestLogoSign.png", "T_CH_SouthLogoSign.png", "T_CH_VasOVienesSign.png", "T_CH_VideoWall4x3.png",
                "T_CH_TipoCambioSign.png", "T_CH_MexicoMapMural.png", "T_CH_BanosSign.png", "T_CH_JuarezPhotoGallery.png",
                "T_CH_SouthPhotoGallery.png", "T_CH_NightCityMural.png", "T_CH_TvScreen_Music.png", "T_CH_TvScreen_Sports.png",
                "T_CH_ExitSign.png", "T_CH_MenuCard.png"
            };
            bool texOk = true;
            foreach (var f in reqTex) if (!File.Exists(Path.Combine(TexDir, f))) { Debug.LogError($"Missing tex: {f}"); texOk = false; }
            Check("All 18 procedural Chihuas textures generated on disk", texOk);

            Debug.Log($"[ChihuasIntVerify] SUMMARY: {passed}/{total} checks passed.");
            return passed == total;
        }

        private static void CaptureVerificationScreenshots()
        {
            Directory.CreateDirectory(VerifyShotsDir);
            var camGo = new GameObject("Temp_ChihuasIntVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f; cam.farClipPlane = 240f; cam.clearFlags = CameraClearFlags.Skybox;

            GameObject sunGo = GameObject.Find("Sun_DirectionalLight");
            Light sunLight = sunGo != null ? sunGo.GetComponent<Light>() : null;
            float origSunInt = sunLight != null ? sunLight.intensity : 1f;
            UColor origSunCol = sunLight != null ? sunLight.color : UColor.white;
            float origAmbInt = RenderSettings.ambientIntensity;
            UColor origAmbSky = RenderSettings.ambientSkyColor;
            UColor origAmbEq = RenderSettings.ambientEquatorColor;
            UColor origAmbGnd = RenderSettings.ambientGroundColor;

            try
            {
                // 02: Zone 1 corridor looking West
                cam.fieldOfView = 62f;
                cam.transform.position = new Vector3(-12.60f, 1.56f, -17.18f);
                cam.transform.LookAt(new Vector3(-32.00f, 1.55f, -17.08f));
                WarmupCamera(cam);
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "02_zone1_corridor_photo10.png"));

                // 03: Salón Norte looking West (logo, 3 booth alcoves, 5 chandeliers, bar arches, TVs)
                cam.fieldOfView = 68f;
                cam.transform.position = new Vector3(-26.40f, 1.85f, -18.30f);
                cam.transform.LookAt(new Vector3(-47.20f, 2.25f, -18.70f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "03_zone3_main_hall_west_photo2.png"));

                // 04: Salón Norte looking East (BAÑOS sign, Mapa de México, gallery, booths, tables)
                cam.fieldOfView = 68f;
                cam.transform.position = new Vector3(-45.50f, 1.82f, -18.45f);
                cam.transform.LookAt(new Vector3(-25.84f, 2.20f, -18.50f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "04_zone3_main_hall_east_photo1_4.png"));

                // 05: Open Kitchen + Mapa de México close-up
                cam.fieldOfView = 62f;
                cam.transform.position = new Vector3(-33.00f, 1.68f, -18.45f);
                cam.transform.LookAt(new Vector3(-27.20f, 1.62f, -20.50f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "05_zone4_open_kitchen_and_mapa.png"));

                // 06: Central Double-Sided Island Bar North side (magenta LED, bottles, 3 arches seeing into Salón Sur!)
                cam.fieldOfView = 66f;
                cam.transform.position = new Vector3(-34.80f, 1.72f, -18.35f);
                cam.transform.LookAt(new Vector3(-41.20f, 1.65f, -22.20f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "06_zone5_island_bar_north_magenta.png"));

                // 07: SW Exit Alcove (413 Mariscal — L-booth, rail plants, TV, chandelier, EXIT door & slit)
                cam.fieldOfView = 64f;
                cam.transform.position = new Vector3(-47.45f, 1.62f, -21.40f);
                cam.transform.LookAt(new Vector3(-51.50f, 1.48f, -22.00f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "07_zone6_exit_alcove_413.png"));

                // 08: BAÑOS sign visibility + Mapa de México close-up
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(-32.20f, 1.72f, -18.70f);
                cam.transform.LookAt(new Vector3(-25.85f, 2.10f, -17.95f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "08_banos_and_mapa_closeup.png"));

                // 09: Salón Sur looking West (Video Wall 4x3, stepped brick, South Logo, Island Bar S, 3 booths, gallery!)
                cam.fieldOfView = 70f;
                cam.transform.position = new Vector3(-34.80f, 1.80f, -24.10f);
                cam.transform.LookAt(new Vector3(-47.10f, 2.25f, -24.00f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "09_zone7_south_salon_west_videowall.png"));

                // 10: Salón Sur looking East (VAS Ó VIENES, TIPO DE CAMBIO, 3D wood cube mural, 5 Talavera plants, Azucenas door!)
                cam.fieldOfView = 70f;
                cam.transform.position = new Vector3(-46.20f, 1.82f, -24.05f);
                cam.transform.LookAt(new Vector3(-34.10f, 2.40f, -24.30f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "10_zone7_south_salon_east_vas_o_vienes.png"));

                // 11: Salón Sur wide hero matching Dec 2023 Photo 1 (Video Wall left, Bar+cove+3 TVs center, cubes/booths right!)
                cam.fieldOfView = 72f;
                cam.transform.position = new Vector3(-36.20f, 1.72f, -25.10f);
                cam.transform.LookAt(new Vector3(-44.60f, 2.25f, -21.95f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "11_zone7_hero_dec2023_angle.png"));

                // 12: Cross-passage view uniting Salón Norte, Bar end stub, EXIT Alcove & Salón Sur
                cam.fieldOfView = 70f;
                cam.transform.position = new Vector3(-46.10f, 1.78f, -18.55f);
                cam.transform.LookAt(new Vector3(-43.80f, 1.80f, -24.20f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "12_cross_passage_twin_salon.png"));

                // 01: Exterior Av. Juárez view at Night showing glowing entrance & warm corridor
                if (sunLight != null) { sunLight.intensity = 0.25f; if (ColorUtility.TryParseHtmlString("#8CAAD8", out UColor nc)) sunLight.color = nc; }
                RenderSettings.ambientIntensity = 0.65f;
                if (ColorUtility.TryParseHtmlString("#1E2538", out UColor nSky)) RenderSettings.ambientSkyColor = nSky;
                if (ColorUtility.TryParseHtmlString("#161B2A", out UColor nEq)) RenderSettings.ambientEquatorColor = nEq;
                if (ColorUtility.TryParseHtmlString("#0E111A", out UColor nGnd)) RenderSettings.ambientGroundColor = nGnd;
                cam.fieldOfView = 52f;
                cam.transform.position = new Vector3(-5.80f, 1.65f, -17.18f);
                cam.transform.LookAt(new Vector3(-12.00f, 1.65f, -17.18f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "01_exterior_av_juarez_night.png"));
            }
            finally
            {
                if (sunLight != null) { sunLight.intensity = origSunInt; sunLight.color = origSunCol; }
                RenderSettings.ambientIntensity = origAmbInt;
                RenderSettings.ambientSkyColor = origAmbSky;
                RenderSettings.ambientEquatorColor = origAmbEq;
                RenderSettings.ambientGroundColor = origAmbGnd;
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        // =========================================================================
        // PROCEDURAL TEXTURE GENERATORS (System.Drawing) — 18 textures!
        // =========================================================================
        private static void GenerateAllProceduralTextures()
        {
            GenWoodPlankFloor(Path.Combine(TexDir, "T_CH_WoodPlankFloor.png"));
            GenStackedStone(Path.Combine(TexDir, "T_CH_StackedStone.png"));
            GenSteppedBrick(Path.Combine(TexDir, "T_CH_SteppedBrick.png"));
            GenTuftedLeather(Path.Combine(TexDir, "T_CH_TuftedLeather.png"));
            GenWestLogoSign(Path.Combine(TexDir, "T_CH_WestLogoSign.png"));
            GenSouthLogoSign(Path.Combine(TexDir, "T_CH_SouthLogoSign.png"));
            GenVasOVienesSign(Path.Combine(TexDir, "T_CH_VasOVienesSign.png"));
            GenVideoWall4x3(Path.Combine(TexDir, "T_CH_VideoWall4x3.png"));
            GenTipoCambioSign(Path.Combine(TexDir, "T_CH_TipoCambioSign.png"));
            GenMexicoMapMural(Path.Combine(TexDir, "T_CH_MexicoMapMural.png"));
            GenBanosSign(Path.Combine(TexDir, "T_CH_BanosSign.png"));
            GenJuarezPhotoGallery(Path.Combine(TexDir, "T_CH_JuarezPhotoGallery.png"));
            GenSouthPhotoGallery(Path.Combine(TexDir, "T_CH_SouthPhotoGallery.png"));
            GenNightCityMural(Path.Combine(TexDir, "T_CH_NightCityMural.png"));
            GenTvMusic(Path.Combine(TexDir, "T_CH_TvScreen_Music.png"));
            GenTvSports(Path.Combine(TexDir, "T_CH_TvScreen_Sports.png"));
            GenExitSign(Path.Combine(TexDir, "T_CH_ExitSign.png"));
            GenMenuCard(Path.Combine(TexDir, "T_CH_MenuCard.png"));
        }

        private static void GenWoodPlankFloor(string path)
        {
            using (var bmp = new Bitmap(1024, 1024))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                var rng = new System.Random(101);
                int rows = 12;
                int rh = 1024 / rows;
                for (int r = 0; r < rows; r++)
                {
                    int x = -(r % 3) * 170;
                    while (x < 1024)
                    {
                        int pw = 240 + rng.Next(180);
                        int br = 112 + rng.Next(36);
                        int bg = 82 + rng.Next(26);
                        int bb = 50 + rng.Next(18);
                        using (var brush = new SolidBrush(GColor.FromArgb(br, bg, bb)))
                            g.FillRectangle(brush, x, r * rh, pw, rh);
                        using (var gp = new Pen(GColor.FromArgb(40, 45, 28, 15), 1.5f))
                            for (int gl = 0; gl < 5; gl++)
                                g.DrawLine(gp, x, r * rh + 10 + gl * 16, x + pw, r * rh + 10 + gl * 16 + rng.Next(-3, 4));
                        using (var seam = new Pen(GColor.FromArgb(140, 32, 20, 10), 3))
                            g.DrawRectangle(seam, x, r * rh, pw, rh);
                        x += pw;
                    }
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenStackedStone(string path)
        {
            using (var bmp = new Bitmap(1024, 1024))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(62, 46, 30));
                var rng = new System.Random(202);
                int y = 0;
                while (y < 1024)
                {
                    int h = 34 + rng.Next(28);
                    int x = -rng.Next(80);
                    while (x < 1024)
                    {
                        int w = 96 + rng.Next(140);
                        int t = rng.Next(-22, 24);
                        var c = GColor.FromArgb(ClampByte(152 + t), ClampByte(116 + (int)(t * 0.8f)), ClampByte(78 + (int)(t * 0.6f)));
                        using (var b = new SolidBrush(c))
                            g.FillRectangle(b, x + 2, y + 2, w - 4, h - 4);
                        using (var hi = new Pen(GColor.FromArgb(45, 255, 230, 190), 2))
                            g.DrawLine(hi, x + 3, y + 4, x + w - 4, y + 4);
                        x += w;
                    }
                    y += h;
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenSteppedBrick(string path)
        {
            using (var bmp = new Bitmap(512, 512))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(95, 82, 70));
                var rng = new System.Random(303);
                int bh = 36, bw = 88;
                for (int row = 0; row < 15; row++)
                {
                    int ox = (row % 2 == 0) ? 0 : -bw / 2;
                    for (int x = ox; x < 512; x += bw)
                    {
                        int t = rng.Next(-20, 22);
                        using (var b = new SolidBrush(GColor.FromArgb(ClampByte(158 + t), ClampByte(108 + (int)(t * 0.7f)), ClampByte(82 + (int)(t * 0.5f)))))
                            g.FillRectangle(b, x + 2, row * bh + 2, bw - 4, bh - 4);
                    }
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenTuftedLeather(string path)
        {
            using (var bmp = new Bitmap(512, 512))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(GColor.FromArgb(22, 22, 26));
                int step = 64;
                using (var crease = new Pen(GColor.FromArgb(140, 8, 8, 10), 4))
                using (var sheen = new SolidBrush(GColor.FromArgb(22, 255, 255, 255)))
                using (var btn = new SolidBrush(GColor.FromArgb(56, 56, 62)))
                {
                    for (int y = 0; y <= 512; y += step)
                        for (int x = 0; x <= 512; x += step)
                            g.FillEllipse(sheen, x - 20, y - 20, 40, 40);
                    for (int i = -512; i <= 1024; i += step)
                    {
                        g.DrawLine(crease, i, 0, i + 512, 512);
                        g.DrawLine(crease, i, 512, i + 512, 0);
                    }
                    for (int y = 0; y <= 512; y += step)
                        for (int x = 0; x <= 512; x += step)
                            g.FillEllipse(btn, x - 5, y - 5, 10, 10);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenWestLogoSign(string path)
        {
            using (var bmp = new Bitmap(1536, 640))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(212, 192, 152));
                using (var glow = new LinearGradientBrush(new Rectangle(0, 0, 1536, 640), GColor.FromArgb(236, 206, 128), GColor.FromArgb(182, 146, 86), 90f))
                    g.FillRectangle(glow, 32, 32, 1472, 576);
                using (var border = new Pen(GColor.FromArgb(30, 22, 14), 14))
                    g.DrawRectangle(border, 48, 48, 1440, 544);
                using (var accent = new SolidBrush(GColor.FromArgb(30, 22, 14)))
                {
                    g.FillRectangle(accent, 110, 92, 1316, 14);
                    g.FillRectangle(accent, 110, 534, 1316, 14);
                }
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using (var fTop = new GFont("Impact", 70, GFontStyle.Bold))
                using (var fBig = new GFont("Impact", 184, GFontStyle.Bold))
                using (var fSub = new GFont("Georgia", 46, GFontStyle.Bold))
                using (var ink = new SolidBrush(GColor.FromArgb(24, 18, 12)))
                using (var halo = new SolidBrush(GColor.FromArgb(180, 255, 224, 112)))
                {
                    g.DrawString("LA ESQUINA DE", fTop, halo, new RectangleF(0, 108, 1536, 98), sf);
                    g.DrawString("LA ESQUINA DE", fTop, ink, new RectangleF(0, 112, 1536, 98), sf);
                    g.DrawString("CHIHUAS", fBig, halo, new RectangleF(0, 218, 1536, 224), sf);
                    g.DrawString("CHIHUAS", fBig, ink, new RectangleF(0, 224, 1536, 224), sf);
                    g.DrawString("•  RESTO - BAR  •", fSub, ink, new RectangleF(0, 456, 1536, 70), sf);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenMexicoMapMural(string path)
        {
            const int W = 1280;
            const int H = 1024;
            const float padX = 44f;
            const float padY = 38f;
            const float mapW = W - padX * 2f;
            const float mapH = H - padY * 2f;
            const float lonMin = -119.0f;
            const float lonMax = -84.2f;
            const float latMin = 12.4f;
            const float latMax = 37.4f;

            PointF Geo(float lon, float lat)
            {
                float x = padX + (lon - lonMin) / (lonMax - lonMin) * mapW;
                float y = padY + (latMax - lat) / (latMax - latMin) * mapH;
                return new PointF(x, y);
            }

            using (var bmp = new Bitmap(W, H))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                // 1. Turquoise vintage ocean gradient (Pacific, Mar de Cortés, Gulf of Mexico)
                using (var ocean = new LinearGradientBrush(
                    new Rectangle(0, 0, W, H),
                    GColor.FromArgb(46, 152, 174),
                    GColor.FromArgb(24, 108, 134),
                    55f))
                {
                    g.FillRectangle(ocean, 0, 0, W, H);
                }

                // Subtle latitude/longitude graticule lines across ocean
                using (var gridPen = new Pen(GColor.FromArgb(36, 212, 245, 250), 1.4f))
                {
                    for (float lon = -115f; lon <= -85f; lon += 5f)
                    {
                        var p0 = Geo(lon, latMax);
                        var p1 = Geo(lon, latMin);
                        g.DrawLine(gridPen, p0, p1);
                    }
                    for (float lat = 15f; lat <= 35f; lat += 5f)
                    {
                        var p0 = Geo(lonMin, lat);
                        var p1 = Geo(lonMax, lat);
                        g.DrawLine(gridPen, p0, p1);
                    }
                }

                // Clip landmass drawing inside the vintage border opening
                g.SetClip(new RectangleF(padX, padY, mapW, mapH));

                // 4. Baja California Peninsula polygon (completely separated from Sonora by Mar de Cortés!)
                PointF[] baja =
                {
                    Geo(-117.12f, 32.54f), // Tijuana / Playas
                    Geo(-116.65f, 31.85f), // Ensenada
                    Geo(-116.05f, 30.80f), // San Quintín
                    Geo(-115.65f, 29.75f), // Punta Baja
                    Geo(-114.95f, 28.80f), // Bahía Vizcaíno N
                    Geo(-114.35f, 27.85f), // Guerrero Negro / Cedros
                    Geo(-114.70f, 27.20f), // Punta Eugenia
                    Geo(-113.55f, 26.65f), // Punta Abreojos
                    Geo(-112.60f, 26.05f),
                    Geo(-112.15f, 25.05f), // Bahía Magdalena
                    Geo(-111.15f, 24.15f), // Todos Santos N
                    Geo(-110.22f, 23.40f),
                    Geo(-109.90f, 22.88f), // Cabo San Lucas
                    Geo(-109.42f, 23.06f), // San José del Cabo / East Cape
                    Geo(-109.85f, 23.80f), // La Ventana
                    Geo(-110.32f, 24.18f), // La Paz
                    Geo(-110.75f, 24.95f),
                    Geo(-111.35f, 26.00f), // Loreto
                    Geo(-111.90f, 26.90f), // Mulegé
                    Geo(-112.28f, 27.38f), // Santa Rosalía
                    Geo(-113.05f, 28.35f),
                    Geo(-113.55f, 28.98f), // Bahía de los Ángeles
                    Geo(-114.20f, 29.85f),
                    Geo(-114.70f, 30.80f), // San Felipe
                    Geo(-114.92f, 31.62f), // Colorado River Delta West
                    Geo(-114.75f, 32.50f), // Mexicali / Algodones
                    Geo(-115.50f, 32.68f), // Mexicali
                    Geo(-116.30f, 32.62f)  // Tecate
                };

                // 5. Mainland Mexico + complete Yucatán Peninsula (48+ accurate coastal/border vertices)
                PointF[] mainland =
                {
                    // Northern Border (West -> East)
                    Geo(-114.75f, 32.50f), // Colorado Delta / San Luis RC
                    Geo(-113.30f, 32.02f), // Sonoyta
                    Geo(-111.10f, 31.33f), // Nogales
                    Geo(-109.55f, 31.33f), // Agua Prieta
                    Geo(-108.20f, 31.33f), // Corner NM/Chihuahua
                    Geo(-108.20f, 31.76f), // Palomas border
                    Geo(-106.48f, 31.76f), // Ciudad Juárez / Paso del Norte
                    Geo(-105.45f, 30.92f),
                    Geo(-104.68f, 30.08f), // Ojinaga
                    Geo(-103.85f, 29.26f),
                    Geo(-103.18f, 28.98f), // Big Bend bottom
                    Geo(-102.50f, 29.75f), // Big Bend east
                    Geo(-101.40f, 29.68f), // Ciudad Acuña
                    Geo(-100.52f, 28.72f), // Piedras Negras
                    Geo(-99.51f, 27.51f),  // Nuevo Laredo
                    Geo(-99.05f, 26.45f),
                    Geo(-98.26f, 26.08f),  // Reynosa
                    Geo(-97.16f, 25.95f),  // Matamoros / Gulf mouth

                    // Gulf of Mexico Coast (North -> East Yucatán)
                    Geo(-97.70f, 24.45f),  // La Pesca
                    Geo(-97.86f, 22.25f),  // Tampico
                    Geo(-97.35f, 21.00f),  // Tuxpan
                    Geo(-96.60f, 20.10f),  // Nautla
                    Geo(-96.13f, 19.20f),  // Veracruz
                    Geo(-95.30f, 18.62f),  // Los Tuxtlas
                    Geo(-94.42f, 18.16f),  // Coatzacoalcos
                    Geo(-93.15f, 18.42f),  // Paraíso / Tabasco
                    Geo(-91.83f, 18.65f),  // Ciudad del Carmen
                    Geo(-90.75f, 19.35f),  // Champotón
                    Geo(-90.52f, 19.86f),  // Campeche
                    Geo(-90.42f, 20.85f),  // Celestún
                    Geo(-89.66f, 21.28f),  // Progreso / Mérida
                    Geo(-88.35f, 21.52f),  // Río Lagartos
                    Geo(-87.10f, 21.52f),  // Holbox / Cabo Catoche
                    Geo(-86.80f, 21.12f),  // Cancún
                    Geo(-87.42f, 20.22f),  // Tulum
                    Geo(-87.55f, 19.25f),  // Sian Ka'an
                    Geo(-87.80f, 18.45f),  // Mahahual
                    Geo(-88.30f, 18.50f),  // Chetumal

                    // Southern Border (Belize / Guatemala)
                    Geo(-89.15f, 17.82f),
                    Geo(-90.98f, 17.82f),
                    Geo(-90.48f, 17.22f),
                    Geo(-91.38f, 16.65f),
                    Geo(-91.95f, 15.85f),
                    Geo(-92.22f, 14.53f),  // Suchiate / Chiapas S

                    // Pacific Coast (SE -> NW into Mar de Cortés)
                    Geo(-93.18f, 15.32f),  // Tonalá
                    Geo(-94.25f, 16.12f),  // Salina Cruz / Tehuantepec
                    Geo(-95.18f, 16.15f),
                    Geo(-96.48f, 15.68f),  // Puerto Ángel
                    Geo(-97.70f, 16.00f),  // Puerto Escondido
                    Geo(-99.10f, 16.58f),
                    Geo(-99.90f, 16.86f),  // Acapulco
                    Geo(-101.55f, 17.64f), // Zihuatanejo
                    Geo(-102.25f, 17.95f), // Lázaro Cárdenas
                    Geo(-103.50f, 18.35f),
                    Geo(-104.32f, 19.06f), // Manzanillo
                    Geo(-105.68f, 20.41f), // Cabo Corrientes
                    Geo(-105.23f, 20.66f), // Puerto Vallarta
                    Geo(-105.45f, 21.65f), // San Blas
                    Geo(-106.42f, 23.20f), // Mazatlán
                    Geo(-107.48f, 24.42f), // Altata / Culiacán
                    Geo(-108.45f, 25.25f), // Topolobampo
                    Geo(-109.25f, 25.85f), // Los Mochis
                    Geo(-109.90f, 26.80f), // Navojoa coast
                    Geo(-110.90f, 27.92f), // Guaymas
                    Geo(-111.95f, 28.82f), // Bahía de Kino
                    Geo(-112.95f, 30.10f), // Puerto Libertad
                    Geo(-113.55f, 31.32f), // Puerto Peñasco
                    Geo(-114.62f, 31.82f)  // Colorado River Delta East
                };

                // Draw coastal water shadow FIRST so it only softens coastlines in the ocean (never over US/Guatemala)
                using (var mexShade = new Pen(GColor.FromArgb(65, 22, 54, 68), 9f) { LineJoin = LineJoin.Round })
                {
                    g.DrawPolygon(mexShade, baja);
                    g.DrawPolygon(mexShade, mainland);
                }

                // 2. US Southwest borderland (muted dusty parchment-mauve above the Mexico border)
                PointF[] usSouth =
                {
                    Geo(-119.5f, 38.0f), Geo(-83.5f, 38.0f), Geo(-83.5f, 30.2f),
                    Geo(-87.5f, 30.3f), Geo(-89.4f, 29.1f), Geo(-91.8f, 29.6f),
                    Geo(-94.0f, 29.7f), Geo(-95.6f, 28.8f), Geo(-96.9f, 27.6f),
                    Geo(-97.2f, 26.0f),
                    // Return west along US-Mexico border (Río Bravo + straight desert border)
                    Geo(-98.2f, 26.1f), Geo(-99.1f, 26.5f), Geo(-99.5f, 27.5f),
                    Geo(-100.5f, 28.7f), Geo(-101.6f, 29.8f), Geo(-102.9f, 29.1f),
                    Geo(-103.3f, 29.0f), Geo(-104.7f, 30.4f), Geo(-106.5f, 31.76f),
                    Geo(-108.2f, 31.76f), Geo(-108.2f, 31.33f), Geo(-111.1f, 31.33f),
                    Geo(-114.8f, 32.50f), Geo(-117.1f, 32.54f), Geo(-117.6f, 33.4f),
                    Geo(-118.4f, 34.0f), Geo(-119.5f, 34.4f)
                };
                using (var usLand = new SolidBrush(GColor.FromArgb(196, 174, 152)))
                using (var usEdge = new Pen(GColor.FromArgb(110, 82, 62), 2.5f))
                {
                    g.FillPolygon(usLand, usSouth);
                    g.DrawPolygon(usEdge, usSouth);
                }

                // Faint US state boundaries (AZ / NM / TX)
                using (var usStatePen = new Pen(GColor.FromArgb(95, 118, 96, 78), 1.8f) { DashStyle = DashStyle.Dash })
                {
                    g.DrawLine(usStatePen, Geo(-114.6f, 37.8f), Geo(-114.6f, 32.5f)); // CA/AZ
                    g.DrawLine(usStatePen, Geo(-109.05f, 37.8f), Geo(-109.05f, 31.33f)); // AZ/NM
                    g.DrawLine(usStatePen, Geo(-103.0f, 37.8f), Geo(-103.0f, 32.0f)); // NM/TX north
                    g.DrawLine(usStatePen, Geo(-106.5f, 32.0f), Geo(-103.0f, 32.0f)); // NM/TX south
                    g.DrawLine(usStatePen, Geo(-114.6f, 37.0f), Geo(-103.0f, 37.0f)); // UT/CO north
                }

                // 3. Central America continuation (Guatemala / Belize subtle muted tan)
                PointF[] centralAm =
                {
                    Geo(-92.2f, 14.5f), Geo(-92.1f, 15.2f), Geo(-91.8f, 16.0f),
                    Geo(-91.4f, 16.7f), Geo(-90.5f, 17.2f), Geo(-91.0f, 17.8f),
                    Geo(-89.1f, 17.8f), Geo(-88.3f, 18.5f), Geo(-88.1f, 17.9f),
                    Geo(-88.2f, 16.0f), Geo(-87.0f, 15.7f), Geo(-84.0f, 15.2f),
                    Geo(-84.0f, 12.0f), Geo(-90.2f, 12.0f), Geo(-91.5f, 13.8f)
                };
                using (var caLand = new SolidBrush(GColor.FromArgb(184, 164, 136)))
                using (var caEdge = new Pen(GColor.FromArgb(110, 78, 54), 2.2f))
                {
                    g.FillPolygon(caLand, centralAm);
                    g.DrawPolygon(caEdge, centralAm);
                }

                // Warm vintage parchment fill + dark cartographic outline brushes
                using (var mexLand = new SolidBrush(GColor.FromArgb(218, 190, 146)))
                using (var mexOutline = new Pen(GColor.FromArgb(62, 40, 24), 3.6f) { LineJoin = LineJoin.Round })
                {
                    // Land fills
                    g.FillPolygon(mexLand, baja);
                    g.FillPolygon(mexLand, mainland);

                    // Subtle Cozumel island off Yucatán
                    var coz = Geo(-86.92f, 20.42f);
                    g.FillEllipse(mexLand, coz.X - 6f, coz.Y - 12f, 12f, 24f);
                    g.DrawEllipse(mexOutline, coz.X - 6f, coz.Y - 12f, 12f, 24f);

                    // 6. Highlight Chihuahua State in vintage crimson
                    PointF[] chihuahua =
                    {
                        Geo(-108.85f, 31.33f), Geo(-108.20f, 31.33f), Geo(-108.20f, 31.76f),
                        Geo(-106.48f, 31.76f), Geo(-105.45f, 30.92f), Geo(-104.68f, 30.08f),
                        Geo(-103.85f, 29.26f), Geo(-103.40f, 28.98f), Geo(-103.75f, 28.05f),
                        Geo(-103.95f, 26.95f), Geo(-105.05f, 26.65f), Geo(-106.35f, 25.65f),
                        Geo(-107.18f, 26.15f), Geo(-107.90f, 27.10f), Geo(-108.60f, 28.05f),
                        Geo(-108.88f, 29.65f)
                    };
                    using (var chihFill = new SolidBrush(GColor.FromArgb(215, 186, 56, 68)))
                    using (var chihPen = new Pen(GColor.FromArgb(120, 32, 34), 2.8f))
                    {
                        g.FillPolygon(chihFill, chihuahua);
                        g.DrawPolygon(chihPen, chihuahua);
                    }

                    // Faint interior state border accents (Sonora/Durango/Coahuila/Sinaloa)
                    using (var stPen = new Pen(GColor.FromArgb(88, 92, 64, 42), 1.4f))
                    {
                        g.DrawLine(stPen, Geo(-108.85f, 31.33f), Geo(-109.25f, 25.85f));
                        g.DrawLine(stPen, Geo(-103.95f, 26.95f), Geo(-102.50f, 29.75f));
                        g.DrawLine(stPen, Geo(-106.35f, 25.65f), Geo(-104.20f, 23.80f));
                        g.DrawLine(stPen, Geo(-107.18f, 26.15f), Geo(-107.48f, 24.42f));
                        g.DrawLine(stPen, Geo(-90.42f, 20.85f), Geo(-87.42f, 20.22f)); // Yucatán/QRoo/Campeche hint
                        g.DrawLine(stPen, Geo(-90.75f, 19.35f), Geo(-89.15f, 17.82f));
                    }

                    // Crisp dark ink coastlines on top
                    g.DrawPolygon(mexOutline, baja);
                    g.DrawPolygon(mexOutline, mainland);
                }

                // 7. Camino Real de Tierra Adentro dashed route & historic cities
                (string label, float lon, float lat, float dx, float dy, StringAlignment align)[] routeCities =
                {
                    ("Santa Fe",       -105.94f, 35.69f,   9f, -10f, StringAlignment.Near),
                    ("Albuquerque",    -106.65f, 35.08f, -10f,  -4f, StringAlignment.Far),
                    ("Las Cruces",     -106.78f, 32.32f, -10f,  -8f, StringAlignment.Far),
                    ("Paso del Norte", -106.48f, 31.76f, -10f,  15f, StringAlignment.Far),
                    ("Chihuahua",      -106.08f, 28.64f,  10f,  -8f, StringAlignment.Near),
                    ("Durango",        -104.66f, 24.02f,  10f,  -4f, StringAlignment.Near),
                    ("Zacatecas",      -102.58f, 22.77f,  10f,  -8f, StringAlignment.Near),
                    ("Guanajuato",     -101.26f, 21.02f,  10f,  -8f, StringAlignment.Near),
                    ("Querétaro",      -100.39f, 20.59f,  10f,  -1f, StringAlignment.Near),
                    ("México",          -99.13f, 19.43f,   9f,   8f, StringAlignment.Near),
                };

                PointF[] routePts = new PointF[routeCities.Length];
                for (int i = 0; i < routeCities.Length; i++)
                    routePts[i] = Geo(routeCities[i].lon, routeCities[i].lat);

                using (var routePen = new Pen(GColor.FromArgb(220, 68, 28, 20), 3.4f) { DashStyle = DashStyle.Dash })
                {
                    g.DrawCurve(routePen, routePts, 0.28f);
                }

                using (var dotBrush = new SolidBrush(GColor.FromArgb(52, 22, 16)))
                using (var dotHalo = new SolidBrush(GColor.FromArgb(236, 224, 196)))
                using (var cityFont = new GFont("Georgia", 12.5f, GFontStyle.Bold))
                using (var cityHalo = new SolidBrush(GColor.FromArgb(190, 232, 212, 178)))
                using (var cityInk = new SolidBrush(GColor.FromArgb(34, 22, 14)))
                {
                    for (int i = 0; i < routeCities.Length; i++)
                    {
                        var c = routeCities[i];
                        var pt = routePts[i];
                        float rDot = (c.label == "Paso del Norte" || c.label == "México") ? 6.5f : 4.6f;
                        g.FillEllipse(dotHalo, pt.X - rDot - 1.5f, pt.Y - rDot - 1.5f, (rDot + 1.5f) * 2f, (rDot + 1.5f) * 2f);
                        g.FillEllipse(dotBrush, pt.X - rDot, pt.Y - rDot, rDot * 2f, rDot * 2f);

                        var sfCity = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                        {
                            Alignment = c.align,
                            LineAlignment = StringAlignment.Center
                        };
                        float boxW = 220f;
                        float bx = c.align == StringAlignment.Far ? pt.X + c.dx - boxW : pt.X + c.dx;
                        var rect = new RectangleF(bx, pt.Y + c.dy - 11f, boxW, 24f);
                        g.DrawString(c.label, cityFont, cityHalo, new RectangleF(rect.X + 1.2f, rect.Y + 1.2f, rect.Width, rect.Height), sfCity);
                        g.DrawString(c.label, cityFont, cityInk, rect, sfCity);
                    }
                }

                // Subtle geographic note for Mar de Cortés along gulf gap
                using (var gulfFont = new GFont("Georgia", 11.5f, GFontStyle.Italic | GFontStyle.Bold))
                using (var gulfBrush = new SolidBrush(GColor.FromArgb(200, 228, 250, 255)))
                {
                    var st = g.Save();
                    var mcPt = Geo(-111.7f, 27.6f);
                    g.TranslateTransform(mcPt.X, mcPt.Y);
                    g.RotateTransform(52f);
                    g.DrawString("Mar de Cortés", gulfFont, gulfBrush, -52f, -9f);
                    g.Restore(st);
                }

                // 8. Stylized Chihuahua-shaped cream-parchment callout emblem (top-right)
                PointF jzPt = Geo(-106.48f, 31.76f);
                PointF[] callout =
                {
                    new PointF(774, 84),  new PointF(1038, 84), new PointF(1108, 128),
                    new PointF(1162, 198),new PointF(1194, 234),new PointF(1170, 312),
                    new PointF(1118, 372),new PointF(960, 376), new PointF(840, 344),
                    new PointF(768, 290), new PointF(740, 194)
                };
                // Pointer line from Paso del Norte (Ciudad Juárez) to the zoomed callout emblem
                using (var ptrHalo = new Pen(GColor.FromArgb(170, 240, 228, 198), 7f))
                using (var ptrPen = new Pen(GColor.FromArgb(32, 22, 14), 3.6f))
                {
                    g.DrawLine(ptrHalo, jzPt, new PointF(762, 144));
                    g.DrawLine(ptrPen, jzPt, new PointF(762, 144));
                }
                // Drop shadow + emblem fill + bold ink border
                PointF[] calloutShadow = Array.ConvertAll(callout, p => new PointF(p.X + 7f, p.Y + 8f));
                using (var shb = new SolidBrush(GColor.FromArgb(88, 16, 12, 10)))
                    g.FillPolygon(shb, calloutShadow);
                using (var cb = new SolidBrush(GColor.FromArgb(240, 226, 196)))
                using (var cp = new Pen(GColor.FromArgb(28, 20, 14), 8.5f) { LineJoin = LineJoin.Round })
                using (var cInner = new Pen(GColor.FromArgb(115, 78, 52), 2f) { LineJoin = LineJoin.Round })
                {
                    g.FillPolygon(cb, callout);
                    g.DrawPolygon(cp, callout);
                    g.DrawPolygon(cInner, callout);
                }

                // Emblem typography (cleanly centered inside Chihuahua silhouette with generous margin)
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var fCity = new GFont("Georgia", 33f, GFontStyle.Bold))
                using (var fSub = new GFont("Impact", 23f, GFontStyle.Bold))
                using (var fBig = new GFont("Impact", 50f, GFontStyle.Bold))
                using (var ink = new SolidBrush(GColor.FromArgb(26, 18, 12)))
                using (var redAcc = new SolidBrush(GColor.FromArgb(164, 42, 52)))
                {
                    g.DrawString("Cd. Juárez", fCity, ink, new RectangleF(762, 122, 356, 54), sf);
                    g.FillRectangle(redAcc, 827, 184, 226, 5);
                    g.DrawString("LA ESQUINA DE", fSub, ink, new RectangleF(756, 198, 384, 36), sf);
                    g.DrawString("CHIHUAS", fBig, ink, new RectangleF(756, 236, 392, 82), sf);
                }

                // 9. Clean, unclipped Ocean Labels
                using (var fSea = new GFont("Georgia", 26f, GFontStyle.Bold))
                using (var fSeaShadow = new SolidBrush(GColor.FromArgb(95, 10, 42, 54)))
                using (var fSeaLight = new SolidBrush(GColor.FromArgb(236, 250, 255)))
                {
                    var rPac = new RectangleF(92, 742, 300, 92);
                    g.DrawString("OCÉANO\nPACÍFICO", fSea, fSeaShadow, new RectangleF(rPac.X + 2, rPac.Y + 2, rPac.Width, rPac.Height), sf);
                    g.DrawString("OCÉANO\nPACÍFICO", fSea, fSeaLight, rPac, sf);

                    var rGulf = new RectangleF(804, 444, 340, 88);
                    g.DrawString("GOLFO DE\nMÉXICO", fSea, fSeaShadow, new RectangleF(rGulf.X + 2, rGulf.Y + 2, rGulf.Width, rGulf.Height), sf);
                    g.DrawString("GOLFO DE\nMÉXICO", fSea, fSeaLight, rGulf, sf);
                }

                // Subtle vintage compass rose in bottom-left Pacific
                float crX = 148f, crY = 636f, crR = 32f;
                using (var crPen = new Pen(GColor.FromArgb(140, 232, 248, 252), 2.0f))
                using (var crFill = new SolidBrush(GColor.FromArgb(115, 232, 248, 252)))
                {
                    g.DrawEllipse(crPen, crX - crR * 0.65f, crY - crR * 0.65f, crR * 1.3f, crR * 1.3f);
                    g.FillPolygon(crFill, new[] { new PointF(crX, crY - crR), new PointF(crX - 7, crY), new PointF(crX + 7, crY) });
                    g.DrawPolygon(crPen, new[] { new PointF(crX, crY + crR), new PointF(crX - 7, crY), new PointF(crX + 7, crY) });
                    g.DrawPolygon(crPen, new[] { new PointF(crX - crR, crY), new PointF(crX, crY - 6), new PointF(crX, crY + 6) });
                    g.DrawPolygon(crPen, new[] { new PointF(crX + crR, crY), new PointF(crX, crY - 6), new PointF(crX, crY + 6) });
                    using (var fN = new GFont("Georgia", 13f, GFontStyle.Bold))
                        g.DrawString("N", fN, crFill, new RectangleF(crX - 12, crY - crR - 21, 24, 18), sf);
                }

                g.ResetClip();

                // 10. Vintage border frame with cream side diamonds
                using (var frameDark = new SolidBrush(GColor.FromArgb(42, 30, 20)))
                {
                    g.FillRectangle(frameDark, 0, 0, W, (int)padY);
                    g.FillRectangle(frameDark, 0, H - (int)padY, W, (int)padY);
                    g.FillRectangle(frameDark, 0, 0, (int)padX, H);
                    g.FillRectangle(frameDark, W - (int)padX, 0, (int)padX, H);
                }
                using (var pinGold = new Pen(GColor.FromArgb(206, 178, 128), 3f))
                {
                    g.DrawRectangle(pinGold, padX - 4f, padY - 4f, mapW + 8f, mapH + 8f);
                    g.DrawRectangle(pinGold, 10f, 10f, W - 20f, H - 20f);
                }
                using (var diamBrush = new SolidBrush(GColor.FromArgb(230, 212, 176)))
                {
                    for (int dy = 110; dy <= H - 110; dy += 112)
                    {
                        g.FillPolygon(diamBrush, new[] { new PointF(22, dy - 10), new PointF(31, dy), new PointF(22, dy + 10), new PointF(13, dy) });
                        g.FillPolygon(diamBrush, new[] { new PointF(W - 22, dy - 10), new PointF(W - 31, dy), new PointF(W - 22, dy + 10), new PointF(W - 13, dy) });
                    }
                    for (int dx = 120; dx <= W - 120; dx += 130)
                    {
                        g.FillPolygon(diamBrush, new[] { new PointF(dx - 9, 19), new PointF(dx, 26), new PointF(dx + 9, 19), new PointF(dx, 12) });
                        g.FillPolygon(diamBrush, new[] { new PointF(dx - 9, H - 19), new PointF(dx, H - 26), new PointF(dx + 9, H - 19), new PointF(dx, H - 12) });
                    }
                }

                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenBanosSign(string path)
        {
            using (var bmp = new Bitmap(512, 192))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 512, 192), GColor.FromArgb(255, 228, 92), GColor.FromArgb(232, 178, 38), 90f))
                    g.FillRectangle(bg, 0, 0, 512, 192);
                using (var border = new Pen(GColor.FromArgb(32, 22, 10), 10))
                    g.DrawRectangle(border, 12, 12, 488, 168);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using (var f = new GFont("Impact", 72, GFontStyle.Bold))
                using (var ink = new SolidBrush(GColor.FromArgb(28, 18, 8)))
                    g.DrawString("BAÑOS", f, ink, new RectangleF(16, 22, 480, 152), sf);
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenJuarezPhotoGallery(string path)
        {
            using (var bmp = new Bitmap(2048, 512))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(GColor.FromArgb(24, 52, 86)); // Navy wall
                var rng = new System.Random(404);
                // Side smaller B&W framed vintage photos
                for (int i = 0; i < 6; i++)
                {
                    int x = i < 3 ? 40 + i * 210 : 1410 + (i - 3) * 205;
                    DrawBwPhotoCard(g, x, 42, 180, 195, rng);
                    DrawBwPhotoCard(g, x, 266, 180, 195, rng);
                }
                // Iconic centerpiece: monumental "La X" de Sebastián in B&W
                g.FillRectangle(Brushes.Black, 686, 20, 696, 472);
                using (var sky = new LinearGradientBrush(new Rectangle(704, 38, 660, 436), GColor.FromArgb(36, 38, 42), GColor.FromArgb(14, 14, 16), 90f))
                    g.FillRectangle(sky, 704, 38, 660, 436);
                // City lights scatter
                using (var lit = new SolidBrush(GColor.FromArgb(150, 235, 235, 235)))
                    for (int k = 0; k < 220; k++) g.FillEllipse(lit, 708 + rng.Next(650), 270 + rng.Next(195), 3, 3);
                // Monumental X silhouette
                using (var xPen = new Pen(GColor.FromArgb(215, 215, 215), 54))
                {
                    g.DrawLine(xPen, 910, 465, 1140, 88);
                    g.DrawLine(xPen, 1160, 465, 930, 88);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void DrawBwPhotoCard(System.Drawing.Graphics g, int x, int y, int w, int h, System.Random rng)
        {
            g.FillRectangle(Brushes.Black, x, y, w, h);
            int tone = 95 + rng.Next(55);
            using (var bg = new LinearGradientBrush(new Rectangle(x + 8, y + 8, w - 16, h - 16), GColor.FromArgb(tone, tone, tone), GColor.FromArgb(35, 35, 35), 90f))
                g.FillRectangle(bg, x + 8, y + 8, w - 16, h - 16);
            using (var sil = new SolidBrush(GColor.FromArgb(32, 32, 32)))
                g.FillRectangle(sil, x + 22, y + h - 75, w - 44, 58);
        }

        private static void GenNightCityMural(string path)
        {
            using (var bmp = new Bitmap(1024, 768))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(14, 16, 22));
                var rng = new System.Random(505);
                using (var road = new Pen(GColor.FromArgb(180, 245, 198, 92), 6))
                {
                    g.DrawLine(road, 0, 520, 1024, 240);
                    g.DrawLine(road, 220, 768, 760, 0);
                    g.DrawLine(road, 0, 260, 1024, 620);
                }
                for (int i = 0; i < 650; i++)
                {
                    int sz = 2 + rng.Next(5);
                    var c = rng.Next(3) == 0 ? GColor.FromArgb(220, 255, 220, 128) : GColor.FromArgb(160, 255, 180, 82);
                    using (var b = new SolidBrush(c))
                        g.FillEllipse(b, rng.Next(1024), rng.Next(768), sz, sz);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenTvMusic(string path)
        {
            using (var bmp = new Bitmap(640, 360))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 640, 360), GColor.FromArgb(24, 16, 78), GColor.FromArgb(162, 34, 196), 45f))
                    g.FillRectangle(bg, 0, 0, 640, 360);
                using (var spot = new SolidBrush(GColor.FromArgb(85, 110, 220, 255)))
                {
                    g.FillPolygon(spot, new[] { new Point(120, 0), new Point(220, 360), new Point(360, 360) });
                    g.FillPolygon(spot, new[] { new Point(520, 0), new Point(290, 360), new Point(440, 360) });
                }
                using (var fig = new SolidBrush(GColor.FromArgb(22, 18, 28)))
                    g.FillEllipse(fig, 270, 95, 100, 110);
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenTvSports(string path)
        {
            using (var bmp = new Bitmap(640, 360))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(28, 128, 56));
                using (var stripe = new SolidBrush(GColor.FromArgb(36, 152, 66)))
                    for (int x = 0; x < 640; x += 64) g.FillRectangle(stripe, x, 0, 32, 360);
                using (var ln = new Pen(GColor.White, 5))
                {
                    g.DrawLine(ln, 320, 0, 320, 360);
                    g.DrawEllipse(ln, 260, 120, 120, 120);
                }
                g.FillRectangle(Brushes.Black, 18, 18, 210, 42);
                g.DrawString("LIVE  2 - 1", new GFont("Arial", 22, GFontStyle.Bold), Brushes.White, 34, 24);
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenExitSign(string path)
        {
            using (var bmp = new Bitmap(256, 128))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(16, 168, 72));
                using (var bp = new Pen(GColor.White, 8)) g.DrawRectangle(bp, 8, 8, 240, 112);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("EXIT", new GFont("Impact", 64, GFontStyle.Bold), Brushes.White, new RectangleF(0, 4, 256, 120), sf);
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenMenuCard(string path)
        {
            using (var bmp = new Bitmap(256, 384))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(24, 52, 34));
                using (var bp = new Pen(GColor.FromArgb(232, 192, 76), 8)) g.DrawRectangle(bp, 14, 14, 228, 356);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using (var gold = new SolidBrush(GColor.FromArgb(238, 198, 78)))
                using (var fMenu = new GFont("Impact", 30, GFontStyle.Bold))
                    g.DrawString("CHIHUAS\nMENÚ", fMenu, gold, new RectangleF(16, 80, 224, 200), sf);
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenSouthLogoSign(string path)
        {
            using (var bmp = new Bitmap(1024, 512))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(218, 188, 108)); // warm backlit yellow-gold
                using (var glow = new LinearGradientBrush(new Rectangle(0, 0, 1024, 512),
                    GColor.FromArgb(248, 218, 118), GColor.FromArgb(204, 162, 68), 90f))
                    g.FillRectangle(glow, 18, 18, 988, 476);
                using (var border = new Pen(GColor.FromArgb(28, 20, 12), 12))
                    g.DrawRectangle(border, 30, 30, 964, 452);
                using (var accent = new SolidBrush(GColor.FromArgb(28, 20, 12)))
                {
                    g.FillRectangle(accent, 76, 66, 872, 12);
                    g.FillRectangle(accent, 76, 434, 872, 12);
                }
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var fTop = new GFont("Impact", 54f, GFontStyle.Bold))
                using (var fBig = new GFont("Impact", 132f, GFontStyle.Bold))
                using (var ink = new SolidBrush(GColor.FromArgb(24, 18, 12)))
                using (var halo = new SolidBrush(GColor.FromArgb(190, 255, 232, 120)))
                {
                    g.DrawString("LA ESQUINA DE", fTop, halo, new RectangleF(16, 86, 992, 92), sf);
                    g.DrawString("LA ESQUINA DE", fTop, ink, new RectangleF(16, 90, 992, 92), sf);
                    g.DrawString("CHIHUAS", fBig, halo, new RectangleF(16, 186, 992, 224), sf);
                    g.DrawString("CHIHUAS", fBig, ink, new RectangleF(16, 192, 992, 224), sf);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenVasOVienesSign(string path)
        {
            using (var bmp = new Bitmap(1024, 1024))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(230, 212, 146));
                using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 1024, 1024),
                    GColor.FromArgb(242, 224, 152), GColor.FromArgb(214, 184, 98), 90f))
                    g.FillRectangle(bg, 0, 0, 1024, 1024);

                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var halo = new SolidBrush(GColor.FromArgb(210, 255, 214, 64)))
                using (var ink = new SolidBrush(GColor.FromArgb(30, 20, 10)))
                using (var f1 = new GFont("Impact", 118f, GFontStyle.Bold))
                using (var f2 = new GFont("Impact", 156f, GFontStyle.Bold))
                using (var fScript = new GFont("Georgia", 104f, GFontStyle.Bold | GFontStyle.Italic))
                using (var fScriptSm = new GFont("Georgia", 72f, GFontStyle.Bold | GFontStyle.Italic))
                using (var fBot = new GFont("Impact", 136f, GFontStyle.Bold))
                {
                    // Warm backlit halos behind each line (matching Dec 2024 Photo 3!)
                    void DrawGlowText(string text, GFont font, RectangleF rect)
                    {
                        for (int ox = -8; ox <= 8; ox += 4)
                            for (int oy = -8; oy <= 8; oy += 4)
                                g.DrawString(text, font, halo, new RectangleF(rect.X + ox, rect.Y + oy, rect.Width, rect.Height), sf);
                        g.DrawString(text, font, ink, rect, sf);
                    }

                    DrawGlowText("VAS ó", f1, new RectangleF(24, 34, 976, 152));
                    DrawGlowText("VIENES", f2, new RectangleF(24, 210, 976, 206));
                    g.FillRectangle(ink, 110, 426, 804, 14);
                    DrawGlowText("pero", fScript, new RectangleF(24, 452, 976, 136));
                    DrawGlowText("siempre", fScriptSm, new RectangleF(24, 592, 976, 108));
                    DrawGlowText("VUELVES", fBot, new RectangleF(24, 728, 976, 202));
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenVideoWall4x3(string path)
        {
            const int W = 1600;
            const int H = 900;
            using (var bmp = new Bitmap(W, H))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                // Rich cobalt/cyan live stadium concert broadcast gradient
                using (var sky = new LinearGradientBrush(new Rectangle(0, 0, W, H),
                    GColor.FromArgb(14, 34, 98), GColor.FromArgb(38, 128, 224), 72f))
                    g.FillRectangle(sky, 0, 0, W, H);

                // Dramatic stage spotlight cones sweeping upward
                using (var beamA = new SolidBrush(GColor.FromArgb(90, 120, 225, 255)))
                using (var beamB = new SolidBrush(GColor.FromArgb(75, 210, 140, 255)))
                using (var beamC = new SolidBrush(GColor.FromArgb(110, 255, 255, 255)))
                {
                    g.FillPolygon(beamA, new[] { new PointF(280, H), new PointF(40, 0), new PointF(440, 0) });
                    g.FillPolygon(beamB, new[] { new PointF(800, H), new PointF(560, 0), new PointF(1040, 0) });
                    g.FillPolygon(beamA, new[] { new PointF(1320, H), new PointF(1140, 0), new PointF(1560, 0) });
                    g.FillEllipse(beamC, 650, 230, 300, 300);
                }

                // Bright stadium horizon band + cheering crowd silhouette
                using (var hor = new LinearGradientBrush(new Rectangle(0, 560, W, 340),
                    GColor.FromArgb(110, 240, 255), GColor.FromArgb(20, 40, 96), 90f))
                    g.FillRectangle(hor, 0, 560, W, 340);

                // Stylized stage performer silhouette in center
                using (var sil = new SolidBrush(GColor.FromArgb(22, 24, 52)))
                {
                    g.FillEllipse(sil, 756, 310, 88, 96);
                    g.FillPolygon(sil, new[] { new PointF(712, 650), new PointF(756, 408), new PointF(844, 408), new PointF(888, 650) });
                    g.FillPolygon(sil, new[] { new PointF(738, 430), new PointF(612, 280), new PointF(646, 260), new PointF(772, 412) });
                    g.FillPolygon(sil, new[] { new PointF(862, 430), new PointF(1010, 300), new PointF(978, 276), new PointF(830, 412) });
                    // Crowd heads across bottom
                    var rng = new System.Random(424);
                    for (int cx = 0; cx < W; cx += 42)
                    {
                        int r = 18 + rng.Next(12);
                        int cy = 790 + rng.Next(60);
                        g.FillEllipse(sil, cx - r, cy - r, r * 2, r * 2);
                        g.FillRectangle(sil, cx - r, cy + r / 2, r * 2, 160);
                    }
                }

                // Live corner badge
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.FillRectangle(new SolidBrush(GColor.FromArgb(22, 178, 92)), 1344, 42, 208, 56);
                using (var fLive = new GFont("Arial", 21f, GFontStyle.Bold))
                    g.DrawString("EN VIVO", fLive, Brushes.White, new RectangleF(1344, 42, 208, 56), sf);

                // Crisp 4x3 (12-screen) dark-mullion video wall bezel grid!
                using (var mullion = new Pen(GColor.FromArgb(245, 16, 18, 24), 10f))
                {
                    for (int c = 1; c < 4; c++)
                    {
                        float x = W * (c / 4f);
                        g.DrawLine(mullion, x, 0, x, H);
                    }
                    for (int r = 1; r < 3; r++)
                    {
                        float y = H * (r / 3f);
                        g.DrawLine(mullion, 0, y, W, y);
                    }
                    g.DrawRectangle(mullion, 5, 5, W - 10, H - 10);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenTipoCambioSign(string path)
        {
            using (var bmp = new Bitmap(256, 384))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(245, 242, 234));
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                // Upper TIPO DE CAMBIO card (red header, crisp black 18.05 digits)
                g.FillRectangle(new SolidBrush(GColor.FromArgb(182, 28, 28)), 16, 16, 224, 62);
                using (var bp = new Pen(GColor.FromArgb(30, 24, 20), 6))
                {
                    g.DrawRectangle(bp, 16, 16, 224, 174);
                    g.DrawRectangle(bp, 16, 212, 224, 154);
                }
                using (var fHd = new GFont("Arial", 14.5f, GFontStyle.Bold))
                using (var fRate = new GFont("Impact", 40f, GFontStyle.Bold))
                using (var fNo = new GFont("Arial", 20f, GFontStyle.Bold))
                using (var red = new Pen(GColor.FromArgb(196, 28, 28), 10))
                {
                    g.DrawString("TIPO DE CAMBIO", fHd, Brushes.White, new RectangleF(10, 16, 236, 62), sf);
                    g.DrawString("18.05", fRate, Brushes.Black, new RectangleF(8, 86, 240, 96), sf);
                    // Lower NO FUMAR plaque
                    g.DrawEllipse(red, 84, 230, 88, 88);
                    g.DrawLine(red, 98, 304, 158, 244);
                    g.DrawString("NO FUMAR", fNo, Brushes.Black, new RectangleF(12, 326, 232, 38), sf);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenSouthPhotoGallery(string path)
        {
            const int W = 2048;
            const int H = 768;
            using (var bmp = new Bitmap(W, H))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(GColor.FromArgb(20, 24, 30));
                var rng = new System.Random(707);

                // Distinct 2-row vintage B&W framed Juárez/Chihuahua photo collage (Salón Sur!)
                int[] rowCounts = { 6, 7 };
                for (int row = 0; row < 2; row++)
                {
                    int cols = rowCounts[row];
                    int pad = 26;
                    int cellW = (W - pad * (cols + 1)) / cols;
                    int cellH = row == 0 ? 336 : 336;
                    int y = row == 0 ? 30 : 396;
                    for (int c = 0; c < cols; c++)
                    {
                        int x = pad + c * (cellW + pad);
                        // White mat & black frame
                        g.FillRectangle(new SolidBrush(GColor.FromArgb(228, 224, 214)), x, y, cellW, cellH);
                        g.FillRectangle(new SolidBrush(GColor.FromArgb(34 + rng.Next(26), 34 + rng.Next(24), 38 + rng.Next(24))), x + 16, y + 16, cellW - 32, cellH - 32);
                        // Distinct vintage sepia/silver silhouettes per frame
                        int v = 132 + rng.Next(64);
                        using (var sky = new LinearGradientBrush(new Rectangle(x + 16, y + 16, cellW - 32, cellH - 32),
                            GColor.FromArgb(v, v, v - 8), GColor.FromArgb(42, 42, 46), 90f))
                            g.FillRectangle(sky, x + 16, y + 16, cellW - 32, cellH - 32);
                        using (var sil = new SolidBrush(GColor.FromArgb(26, 26, 30)))
                        {
                            int mode = (row * 5 + c) % 4;
                            if (mode == 0)
                            {
                                // Desert Sierra / mountains
                                g.FillPolygon(sil, new[] {
                                    new PointF(x + 16, y + cellH - 16),
                                    new PointF(x + cellW * 0.35f, y + cellH * 0.44f),
                                    new PointF(x + cellW * 0.62f, y + cellH * 0.62f),
                                    new PointF(x + cellW * 0.85f, y + cellH * 0.38f),
                                    new PointF(x + cellW - 16, y + cellH - 16)
                                });
                            }
                            else if (mode == 1)
                            {
                                // Historic street skyline buildings
                                for (int b = 0; b < 4; b++)
                                {
                                    int bw = (cellW - 44) / 4;
                                    int bh = 80 + rng.Next(130);
                                    g.FillRectangle(sil, x + 22 + b * bw, y + cellH - 16 - bh, bw - 8, bh);
                                }
                            }
                            else if (mode == 2)
                            {
                                // Classic arch / mission silhouette
                                g.FillRectangle(sil, x + 16, y + cellH * 0.56f, cellW - 32, cellH * 0.44f - 16);
                                g.FillEllipse(new SolidBrush(GColor.FromArgb(v, v, v)), x + cellW * 0.34f, y + cellH * 0.62f, cellW * 0.32f, cellH * 0.36f);
                                g.FillRectangle(sil, x + cellW * 0.44f, y + cellH * 0.30f, cellW * 0.12f, cellH * 0.28f);
                            }
                            else
                            {
                                // Vintage portrait bust
                                g.FillEllipse(sil, x + cellW * 0.36f, y + cellH * 0.28f, cellW * 0.28f, cellH * 0.30f);
                                g.FillPolygon(sil, new[] {
                                    new PointF(x + cellW * 0.22f, y + cellH - 16),
                                    new PointF(x + cellW * 0.38f, y + cellH * 0.56f),
                                    new PointF(x + cellW * 0.62f, y + cellH * 0.56f),
                                    new PointF(x + cellW * 0.78f, y + cellH - 16)
                                });
                            }
                        }
                        using (var frame = new Pen(GColor.FromArgb(14, 14, 16), 8))
                            g.DrawRectangle(frame, x, y, cellW, cellH);
                    }
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static int ClampByte(int v) => Math.Max(0, Math.Min(255, v));

        private static void ConfigureTextureImporters()
        {
            string[] files = Directory.GetFiles(TexDir, "T_CH_*.png");
            foreach (string f in files)
            {
                string assetPath = f.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) continue;
                imp.textureType = TextureImporterType.Default;
                imp.sRGBTexture = true;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
        }

        private static Shader FindLitShader() => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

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

        private static Material CreateOrGetEmissiveMat(string path, UColor baseCol, UColor emissiveCol)
        {
            Material m = CreateOrGetColorMat(path, baseCol, 0.35f, 0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emissiveCol);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrGetTexMat(string path, string texPath, float smoothness, Vector2 tiling)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(FindLitShader()); AssetDatabase.CreateAsset(m, path); }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", UColor.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", UColor.white);
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling); }
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", tiling); }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrGetEmissiveTexMat(string path, string texPath, UColor emissiveTint)
        {
            Material m = CreateOrGetTexMat(path, texPath, 0.25f, Vector2.one);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", emissiveTint);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void WarmupCamera(Camera cam)
        {
            var rt = RenderTexture.GetTemporary(256, 144, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture;
            cam.targetTexture = rt; cam.Render();
            cam.targetTexture = prev;
            RenderTexture.ReleaseTemporary(rt);
        }

        private static void RenderToFile(Camera cam, int w, int h, string fullPath)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prevRt = RenderTexture.active;
            var prevCam = cam.targetTexture;
            cam.targetTexture = rt; RenderTexture.active = rt;
            cam.Render();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            cam.targetTexture = prevCam; RenderTexture.active = prevRt;
            UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log($"[ChihuasInteriorBuilder] Saved screenshot: {fullPath}");
        }
    }
}
