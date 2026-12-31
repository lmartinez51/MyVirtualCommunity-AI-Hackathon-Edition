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
using UColor = UnityEngine.Color;
using GColor = System.Drawing.Color;
using GFont = System.Drawing.Font;
using GFontStyle = System.Drawing.FontStyle;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Phase A idempotent builder that completes ALL missing exterior buildings of Manzana Oeste
    /// from the existing Av. Benito Juárez rear walls all the way west to Calle Ignacio Mariscal
    /// (X = -52.00m), grounded in Street View references (175 Azucenas, 413 &amp; 619 C. Ignacio Mariscal)
    /// and Google Maps satellite imagery:
    ///   1. Calle Azucenas South Facade — White MÉDICO Wing (X=-34..-26, Z=-26.80, h=3.84m)
    ///   2. SW Corner (Azucenas x Mariscal) — Blue + Stepped-Brick "La Esquina de Chihuas"
    ///      (X=-52..-34, Z=-26.80..-20.60, h=4.75m, hollow interior for Phase B)
    ///   3. 413 C. Ignacio Mariscal — Weathered beige stone-grid bay with recessed dark double
    ///      EXIT door &amp; boarded side windows (X=-52..-34, Z=-20.60..-16.10, h=4.35m, hollow interior)
    ///   4. Grupo Valuemex — Dark espresso-brown facade, gold/cream sign, teller window, bench &amp; trees
    ///      (X=-52..-45, Z=-16.10..-11.20, h=4.85m)
    ///   5. Building A Rear (619 C. Ignacio Mariscal) — South tower (h=8.40m) + 2-story rear block
    ///      (h=7.80m) with roll-up shutters, bricked-up windows &amp; projecting hanging AC cage
    ///   6. Building B Rear — 3-story crenellated block with 8 merlons &amp; 2nd-floor balcony (h=8.60/9.04m)
    ///   7. Building C Rear (Dental Jarquín) — 1-story NW corner closing Calle Gardenias (h=4.30m)
    /// </summary>
    public static class WestManzanaBuildingsBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string RootName = "WestManzana_ExteriorBuildings_Root";

        private const string TexDir = "Assets/Textures/Environment/WestManzana";
        private const string MatDir = "Assets/Settings/WestManzana";
        private const string VerifyShotsDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\renders_west_manzana_buildings";

        private const float LotSouthZ = -29.20f;
        private const float LotWestX = -52.00f;
        private const float LotNorthZ = 21.72f;
        private const float SidewalkTopY = 0.20f;

        [MenuItem("MyVirtualCommunity/West Manzana/Rebuild Exterior Buildings Only")]
        public static void RebuildAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[WestManzanaBuildingsBuilder] Failed to open scene: {ScenePath}");
                return;
            }

            BuildInOpenScene();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[WestManzanaBuildingsBuilder] Saved BorderCorridorScene cleanly.");
        }

        [MenuItem("MyVirtualCommunity/West Manzana/Rebuild, Verify & Capture Exterior Buildings")]
        public static void RebuildVerifyAndCapture()
        {
            RebuildAndSave();
            bool ok = RunVerificationChecks();
            CaptureVerificationScreenshots();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        public static void BuildInOpenScene()
        {
            CleanupPreviousObjects();

            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);

            GenerateAllProceduralTextures();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureTextureImporters();

            // Procedural textured materials
            Material signMedicoMat = CreateOrGetTexMat($"{MatDir}/WM_Sign_Medico.mat", $"{TexDir}/T_WM_Sign_Medico.png", 0.28f, Vector2.one);
            Material signChihuasMat = CreateOrGetTexMat($"{MatDir}/WM_Sign_ChihuasMariscal.mat", $"{TexDir}/T_WM_Sign_ChihuasMariscal.png", 0.22f, Vector2.one);
            Material signValuemexMat = CreateOrGetTexMat($"{MatDir}/WM_Sign_GrupoValuemex.mat", $"{TexDir}/T_WM_Sign_GrupoValuemex.png", 0.24f, Vector2.one);
            Material stoneGridMat = CreateOrGetTexMat($"{MatDir}/WM_MariscalStoneGrid.mat", $"{TexDir}/T_WM_MariscalStoneGrid.png", 0.10f, new Vector2(1.4f, 1.2f));
            Material weatheredPlasterMat = CreateOrGetTexMat($"{MatDir}/WM_WeatheredPlaster.mat", $"{TexDir}/T_WM_WeatheredPlaster.png", 0.06f, new Vector2(2.2f, 1.6f));
            Material weatheredPlasterTowerMat = CreateOrGetTexMat($"{MatDir}/WM_WeatheredPlaster_Tower.mat", $"{TexDir}/T_WM_WeatheredPlaster.png", 0.06f, new Vector2(1.2f, 1.8f));
            Material extBrickSouthMat = CreateOrGetTexMat($"{MatDir}/WM_ExteriorBrick_South.mat", $"{TexDir}/T_WM_ExteriorBrick.png", 0.10f, new Vector2(1.0f, 1.0f));
            Material extBrickWestMat = CreateOrGetTexMat($"{MatDir}/WM_ExteriorBrick_West.mat", $"{TexDir}/T_WM_ExteriorBrick.png", 0.10f, new Vector2(0.8f, 1.0f));
            Material shutterMat = CreateOrGetTexMat($"{MatDir}/WM_MariscalShutter.mat", $"{TexDir}/T_WM_MariscalShutter.png", 0.36f, new Vector2(1.0f, 1.0f));

            // Shared / solid architectural materials
            Material creamStuccoMat = LoadOrFallbackMat("Assets/Settings/West_CreamStucco.mat", new UColor(0.90f, 0.88f, 0.84f), 0.08f);
            Material rusticOchreMat = LoadOrFallbackMat("Assets/Settings/West_RusticStucco.mat", new UColor(0.74f, 0.64f, 0.46f), 0.08f);
            Material stoneMasonryMat = LoadOrFallbackMat("Assets/Settings/West_StoneMasonry.mat", new UColor(0.76f, 0.72f, 0.65f), 0.10f);
            Material darkZocaloMat = LoadOrFallbackMat("Assets/Settings/West_DarkZocalo.mat", new UColor(0.22f, 0.25f, 0.27f), 0.12f);
            Material darkGlassMat = LoadOrFallbackMat("Assets/Settings/West_DarkGlass.mat", new UColor(0.10f, 0.13f, 0.16f), 0.80f);
            Material whiteFrameMat = LoadOrFallbackMat("Assets/Settings/West_WhiteFrame.mat", new UColor(0.93f, 0.94f, 0.95f), 0.30f);
            Material aluminumMat = LoadOrFallbackMat("Assets/Settings/West_Aluminum.mat", new UColor(0.62f, 0.65f, 0.68f), 0.58f);
            Material chihuasBlueMat = CreateOrGetColorMat($"{MatDir}/WM_ChihuasSlateBlue.mat", new UColor(0.105f, 0.294f, 0.400f), 0.14f, 0.0f);
            Material valuemexBrownMat = CreateOrGetColorMat($"{MatDir}/WM_ValuemexEspresso.mat", new UColor(0.165f, 0.118f, 0.094f), 0.16f, 0.04f);
            Material darkDoorMat = CreateOrGetColorMat($"{MatDir}/WM_DarkServiceDoor.mat", new UColor(0.11f, 0.11f, 0.12f), 0.24f, 0.25f);
            Material darkTrimMat = CreateOrGetColorMat($"{MatDir}/WM_DarkParapetTrim.mat", new UColor(0.24f, 0.25f, 0.26f), 0.14f, 0.08f);
            Material boardedWoodMat = CreateOrGetColorMat($"{MatDir}/WM_BoardedWood.mat", new UColor(0.56f, 0.44f, 0.30f), 0.10f, 0.0f);
            Material rustedSteelMat = CreateOrGetColorMat($"{MatDir}/WM_RustedSteel.mat", new UColor(0.32f, 0.22f, 0.16f), 0.28f, 0.52f);
            Material rooftopWhiteMat = CreateOrGetColorMat($"{MatDir}/WM_RooftopWhite.mat", new UColor(0.84f, 0.82f, 0.78f), 0.08f, 0.0f);
            Material rooftopDarkMat = CreateOrGetColorMat($"{MatDir}/WM_RooftopDark.mat", new UColor(0.46f, 0.45f, 0.43f), 0.08f, 0.0f);
            Material brickedWindowMat = CreateOrGetColorMat($"{MatDir}/WM_BrickedWindow.mat", new UColor(0.68f, 0.62f, 0.55f), 0.06f, 0.0f);
            Material balconyWoodMat = CreateOrGetColorMat($"{MatDir}/WM_BalconyWood.mat", new UColor(0.50f, 0.34f, 0.20f), 0.20f, 0.0f);
            Material benchMetalMat = CreateOrGetColorMat($"{MatDir}/WM_BenchMetal.mat", new UColor(0.48f, 0.50f, 0.52f), 0.42f, 0.55f);
            Material benchSlatMat = CreateOrGetColorMat($"{MatDir}/WM_BenchSlat.mat", new UColor(0.60f, 0.56f, 0.48f), 0.22f, 0.0f);
            Material treeTrunkMat = CreateOrGetColorMat($"{MatDir}/WM_TreeTrunk.mat", new UColor(0.30f, 0.22f, 0.15f), 0.08f, 0.0f);
            Material treeLeafMat = CreateOrGetColorMat($"{MatDir}/WM_TreeLeaf.mat", new UColor(0.24f, 0.42f, 0.18f), 0.16f, 0.0f);
            Material planterSoilMat = CreateOrGetColorMat($"{MatDir}/WM_PlanterSoil.mat", new UColor(0.22f, 0.17f, 0.12f), 0.04f, 0.0f);
            Material sconceMat = CreateOrGetColorMat($"{MatDir}/WM_WallSconce.mat", new UColor(0.14f, 0.14f, 0.15f), 0.36f, 0.40f);
            Material acBoxMat = CreateOrGetColorMat($"{MatDir}/WM_SwampCooler.mat", new UColor(0.76f, 0.74f, 0.68f), 0.26f, 0.18f);

            Transform envParent = GameObject.Find("Environment")?.transform;
            GameObject root = new GameObject(RootName);
            if (envParent != null) root.transform.SetParent(envParent, false);
            root.transform.position = Vector3.zero;

            // 1. Calle Azucenas South Facade — White MÉDICO Wing (X=-34..-26, Z=-26.80..-25.95, h=3.84m)
            BuildAzucenasMedicoWing(root.transform, creamStuccoMat, darkTrimMat, darkZocaloMat,
                whiteFrameMat, darkGlassMat, aluminumMat, signMedicoMat, sconceMat, rooftopWhiteMat);

            // 2. SW Corner (Azucenas x Mariscal) — Blue + Stepped-Brick "La Esquina de Chihuas" (HOLLOW interior!)
            BuildChihuasCornerBlueWing(root.transform, chihuasBlueMat, extBrickSouthMat, extBrickWestMat,
                darkDoorMat, darkTrimMat, rooftopWhiteMat, signChihuasMat, aluminumMat);

            // 3. 413 C. Ignacio Mariscal — Beige Stone-Grid Bay with Dark Double EXIT Door (HOLLOW interior!)
            BuildMariscal413ExitBay(root.transform, stoneGridMat, darkDoorMat, boardedWoodMat,
                darkTrimMat, rooftopWhiteMat, rustedSteelMat, whiteFrameMat, aluminumMat);

            // 4. Grupo Valuemex — Dark Espresso Facade + Bench + 2 Curb Trees
            BuildGrupoValuemex(root.transform, valuemexBrownMat, signValuemexMat, darkDoorMat,
                boardedWoodMat, darkTrimMat, benchMetalMat, benchSlatMat, treeTrunkMat, treeLeafMat, planterSoilMat);

            // 5. Building A Rear (619 C. Ignacio Mariscal) — Tower (h=8.40m) + 2-Story Block (h=7.80m)
            BuildBuildingARear619(root.transform, weatheredPlasterMat, weatheredPlasterTowerMat, darkTrimMat,
                rooftopDarkMat, whiteFrameMat, darkGlassMat, shutterMat, brickedWindowMat, rustedSteelMat,
                acBoxMat, boardedWoodMat, aluminumMat);

            // 6. Building B Rear — 3-Story Crenellated Block (h=8.60m / 9.04m merlons) + Balcony
            BuildBuildingBRear(root.transform, rusticOchreMat, stoneMasonryMat, darkTrimMat,
                rooftopDarkMat, darkGlassMat, shutterMat, balconyWoodMat, rustedSteelMat, whiteFrameMat);

            // 7. Building C Rear (Dental Jarquín) — 1-Story NW Corner closing Calle Gardenias (h=4.30m)
            BuildBuildingCRearDental(root.transform, creamStuccoMat, darkTrimMat, darkZocaloMat,
                darkGlassMat, whiteFrameMat, rooftopWhiteMat, aluminumMat);

            Physics.SyncTransforms();
            Debug.Log("[WestManzanaBuildingsBuilder] Built all 7 exterior Manzana Oeste building zones cleanly (Phase A).");
        }

        // =========================================================================
        // Zone 1 — Calle Azucenas white "MÉDICO" wing (175 Azucenas, right side)
        // X = -41.50 .. -26.00 (15.50m), Z = -29.20 .. -28.35, Y = 0.00 .. 3.84m
        // =========================================================================
        private static void BuildAzucenasMedicoWing(Transform root, Material creamMat, Material darkTrimMat,
            Material darkZocaloMat, Material whiteFrameMat, Material darkGlassMat, Material aluminumMat,
            Material signMedicoMat, Material sconceMat, Material roofMat)
        {
            Transform g = CreateGroup("Zone1_Azucenas_MedicoWing", root);

            // Main South exterior wall facing Calle Azucenas (door bay cut at X=-38.80..-37.20, Y=0.20..2.22)
            CreateBoxBounds("WM_Azucenas_MedicoWall_East", g, -37.20f, -26.00f, 0.00f, 3.84f, -29.20f, -28.35f, creamMat, true);
            CreateBoxBounds("WM_Azucenas_MedicoWall_West", g, -41.50f, -38.80f, 0.00f, 3.84f, -29.20f, -28.35f, creamMat, true);
            CreateBoxBounds("WM_Azucenas_MedicoWall_Header", g, -38.80f, -37.20f, 2.22f, 3.84f, -29.20f, -28.35f, creamMat, true);
            CreateBoxBounds("WM_Azucenas_MedicoWall_DoorThreshold", g, -38.80f, -37.20f, 0.00f, 0.194f, -29.20f, -28.35f, darkZocaloMat, true);

            // Dark parapet coping & zócalo
            CreateBoxBounds("WM_Azucenas_Medico_Coping", g, -41.52f, -26.00f, 3.82f, 3.94f, -29.26f, -29.08f, darkTrimMat, false);
            CreateBoxBounds("WM_Azucenas_Medico_ZocaloE", g, -37.20f, -26.00f, 0.20f, 0.48f, -29.23f, -29.19f, darkZocaloMat, false);
            CreateBoxBounds("WM_Azucenas_Medico_ZocaloW", g, -41.50f, -38.80f, 0.20f, 0.48f, -29.23f, -29.19f, darkZocaloMat, false);

            // MÉDICO recessed double white-framed glass entrance doors (X=-38.80..-37.20, center -38.00)
            CreateBoxBounds("WM_Azucenas_Medico_DoorRecessBack", g, -38.80f, -37.20f, 0.20f, 2.22f, -28.72f, -28.60f, darkTrimMat, true);
            CreateBox("WM_Azucenas_Medico_DoorGlass", g, new Vector3(-38.00f, 1.21f, -28.80f), new Vector3(1.52f, 1.94f, 0.04f), darkGlassMat, true);
            CreateBox("WM_Azucenas_Medico_DoorFrameL", g, new Vector3(-38.76f, 1.21f, -28.80f), new Vector3(0.08f, 2.02f, 0.08f), whiteFrameMat, false);
            CreateBox("WM_Azucenas_Medico_DoorFrameR", g, new Vector3(-37.24f, 1.21f, -28.80f), new Vector3(0.08f, 2.02f, 0.08f), whiteFrameMat, false);
            CreateBox("WM_Azucenas_Medico_DoorFrameMid", g, new Vector3(-38.00f, 1.21f, -28.80f), new Vector3(0.06f, 2.02f, 0.08f), whiteFrameMat, false);
            CreateBox("WM_Azucenas_Medico_DoorFrameTop", g, new Vector3(-38.00f, 2.18f, -28.80f), new Vector3(1.60f, 0.08f, 0.08f), whiteFrameMat, false);
            CreateBox("WM_Azucenas_Medico_DoorPushL", g, new Vector3(-38.18f, 1.08f, -28.84f), new Vector3(0.05f, 0.34f, 0.03f), aluminumMat, false);
            CreateBox("WM_Azucenas_Medico_DoorPushR", g, new Vector3(-37.82f, 1.08f, -28.84f), new Vector3(0.05f, 0.34f, 0.03f), aluminumMat, false);

            // Projecting white rectangular awning box above MÉDICO door (Y=2.26..2.58, projecting 0.48m South)
            CreateBoxBounds("WM_Azucenas_Medico_Awning", g, -38.92f, -37.08f, 2.26f, 2.58f, -29.68f, -29.20f, whiteFrameMat, false);

            // Double-sided projecting vertical orange MÉDICO sign (faces East +X & West -X along Azucenas)
            CreateBox("WM_Azucenas_MedicoSign", g, new Vector3(-38.00f, 3.05f, -29.55f), new Vector3(0.10f, 0.96f, 0.38f), darkTrimMat, false);
            CreateQuad("WM_Azucenas_MedicoSign_E", g, new Vector3(-37.946f, 3.05f, -29.55f), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.36f, 0.92f), signMedicoMat);
            CreateQuad("WM_Azucenas_MedicoSign_W", g, new Vector3(-38.054f, 3.05f, -29.55f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.36f, 0.92f), signMedicoMat);
            CreateBox("WM_Azucenas_MedicoSign_Bracket", g, new Vector3(-38.00f, 3.05f, -29.29f), new Vector3(0.06f, 0.08f, 0.20f), darkTrimMat, false);

            // Two barred windows on white MÉDICO facade: wide West (1.40x0.90m) & small square East vent (0.72x0.72m) matching 171 Azucenas
            float[] winMinXs = { -34.80f, -29.40f };
            float[] winWs = { 1.40f, 0.72f };
            float[] winBotYs = { 1.15f, 1.28f };
            float[] winTopYs = { 2.05f, 2.00f };
            for (int w = 0; w < winMinXs.Length; w++)
            {
                float wx0 = winMinXs[w];
                float wx1 = wx0 + winWs[w];
                float wxc = 0.5f * (wx0 + wx1);
                float wy0 = winBotYs[w];
                float wy1 = winTopYs[w];
                float wyc = 0.5f * (wy0 + wy1);
                float wyH = wy1 - wy0;
                string suf = w == 0 ? "" : $"_{w}";
                CreateBoxBounds($"WM_Azucenas_Medico_WinFrame{suf}", g, wx0 - 0.08f, wx1 + 0.08f, wy0 - 0.08f, wy1 + 0.08f, -29.24f, -29.16f, aluminumMat, false);
                CreateBoxBounds($"WM_Azucenas_Medico_WinGlass{suf}", g, wx0, wx1, wy0, wy1, -29.25f, -29.20f, darkGlassMat, false);
                int barsV = w == 0 ? 5 : 3;
                for (int v = 0; v < barsV; v++)
                {
                    float bx = Mathf.Lerp(wx0 + 0.14f, wx1 - 0.14f, v / (float)(barsV - 1));
                    CreateBox($"WM_Azucenas_WinBarV{suf}_{v}", g, new Vector3(bx, wyc, -29.265f), new Vector3(0.025f, wyH, 0.025f), whiteFrameMat, false);
                }
                int barsH = w == 0 ? 3 : 2;
                for (int h = 0; h < barsH; h++)
                {
                    float by = Mathf.Lerp(wy0 + 0.16f, wy1 - 0.16f, h / (float)(barsH - 1));
                    CreateBox($"WM_Azucenas_WinBarH{suf}_{h}", g, new Vector3(wxc, by, -29.265f), new Vector3(winWs[w], 0.025f, 0.025f), whiteFrameMat, false);
                }
            }

            // Three small dark wall sconces along the white facade
            CreateBox("WM_Azucenas_Sconce_W", g, new Vector3(-40.35f, 2.35f, -29.24f), new Vector3(0.14f, 0.24f, 0.10f), sconceMat, false);
            CreateBox("WM_Azucenas_Sconce_Mid", g, new Vector3(-35.95f, 2.35f, -29.24f), new Vector3(0.14f, 0.24f, 0.10f), sconceMat, false);
            CreateBox("WM_Azucenas_Sconce_E", g, new Vector3(-27.25f, 2.35f, -29.24f), new Vector3(0.14f, 0.24f, 0.10f), sconceMat, false);

            // Roof slab connecting NWCorner_AnnexBuilding (-26..-41.50) seamlessly up to Salón 1 South wall (-22.84)
            CreateBoxBounds("WM_Azucenas_MedicoRoof", g, -41.50f, -26.00f, 3.64f, 3.84f, -29.20f, -22.84f, roofMat, true);
        }

        // =========================================================================
        // ZONE 2 — SW CORNER BLUE + STEPPED BRICK "LA ESQUINA DE CHIHUAS"
        // X = -52.00 .. -41.50 (10.50m real scale!), Z = -29.20 .. -19.00, Y = 0.00 .. 4.75m
        // =========================================================================
        private static void BuildChihuasCornerBlueWing(Transform root, Material blueMat, Material brickSouthMat,
            Material brickWestMat, Material darkDoorMat, Material darkTrimMat, Material roofMat,
            Material signChihuasMat, Material aluminumMat)
        {
            Transform g = CreateGroup("Zone2_SWCorner_ChihuasBlue", root);

            // South exterior slate-blue wall along 175 Azucenas (service door opening at X=-43.20..-42.30, Y=0.20..2.32)
            CreateBoxBounds("WM_Azucenas_BlueWall", g, -52.00f, -43.20f, 0.00f, 4.75f, -29.20f, -28.80f, blueMat, true);
            CreateBoxBounds("WM_Azucenas_BlueWall_EastSeg", g, -42.30f, -41.50f, 0.00f, 4.75f, -29.20f, -28.80f, blueMat, true);
            CreateBoxBounds("WM_Azucenas_BlueWall_DoorHeader", g, -43.20f, -42.30f, 2.32f, 4.75f, -29.20f, -28.80f, blueMat, true);
            CreateBoxBounds("WM_Azucenas_BlueWall_DoorThreshold", g, -43.20f, -42.30f, 0.00f, 0.194f, -29.20f, -28.80f, darkTrimMat, true);

            // Recessed single dark service door opening on 175 Azucenas (center X=-42.75, 0.80m from white MÉDICO)
            // Note: Door leaf is now the functional outward-swinging CH_Azucenas_EmergencyDoor_Pivot built by LaEsquinaDeChihuasShellBuilder!
            CreateBox("WM_Azucenas_ServiceDoor_RevealL", g, new Vector3(-43.18f, 1.26f, -29.06f), new Vector3(0.06f, 2.12f, 0.28f), darkTrimMat, false);
            CreateBox("WM_Azucenas_ServiceDoor_RevealR", g, new Vector3(-42.32f, 1.26f, -29.06f), new Vector3(0.06f, 2.12f, 0.28f), darkTrimMat, false);
            CreateBox("WM_Azucenas_ServiceDoor_RevealTop", g, new Vector3(-42.75f, 2.29f, -29.06f), new Vector3(0.90f, 0.06f, 0.28f), darkTrimMat, false);

            // 14 stepped-brick steps protruding 0.06m on 175 Azucenas (descending from SW X=-52.00 topY=4.50 down to X=-43.45 topY=1.05)
            int sSteps = 14;
            float sx0 = -52.00f;
            float sx1 = -43.45f;
            float sStepW = (sx1 - sx0) / sSteps;
            for (int i = 0; i < sSteps; i++)
            {
                float xMin = sx0 + i * sStepW;
                float xMax = xMin + sStepW;
                float topY = Mathf.Lerp(4.50f, 1.05f, i / (float)(sSteps - 1));
                CreateBoxBounds($"WM_Azucenas_SteppedBrick_{i}", g, xMin, xMax, SidewalkTopY, topY, -29.26f, -29.20f, brickSouthMat, false);
            }

            // West exterior slate-blue wall along Calle Ignacio Mariscal — real Street View proportion!
            // X=-52.00..-51.60, Z=-28.80..-19.00 (10.20m total incl. Azucenas corner), h=4.75m
            CreateBoxBounds("WM_Mariscal_BlueWall", g, -52.00f, -51.60f, 0.00f, 4.75f, -28.80f, -19.00f, blueMat, true);

            // 18 stepped-brick steps protruding 0.06m on Mariscal (rising from North Z=-19.00 topY=0.45 up to South Z=-29.20 topY=4.50)
            int wSteps = 18;
            float wz0 = -19.00f;
            float wz1 = -29.20f;
            float wStepDz = Mathf.Abs(wz1 - wz0) / wSteps;
            for (int i = 0; i < wSteps; i++)
            {
                float zMax = wz0 - i * wStepDz;
                float zMin = zMax - wStepDz;
                float topY = Mathf.Lerp(0.45f, 4.50f, i / (float)(wSteps - 1));
                CreateBoxBounds($"WM_Mariscal_SteppedBrick_{i}", g, -52.06f, -52.00f, SidewalkTopY, topY, zMin, zMax, brickWestMat, false);
            }

            // Raised wood-framed LA ESQUINA DE CHIHUAS logo sign on Mariscal blue wall (faces West -X!)
            CreateBox("WM_Mariscal_ChihuasLogo_Back", g, new Vector3(-52.025f, 2.95f, -24.00f), new Vector3(0.05f, 1.42f, 2.90f), darkTrimMat, false);
            CreateQuad("WM_Mariscal_ChihuasLogo", g, new Vector3(-52.06f, 2.95f, -24.00f), Quaternion.Euler(0f, 90f, 0f), new Vector2(2.80f, 1.34f), signChihuasMat);

            // Small grey electrical meter box near North base of blue wall
            CreateBox("WM_Mariscal_BlueWall_ElecBox", g, new Vector3(-52.06f, 0.65f, -19.22f), new Vector3(0.12f, 0.42f, 0.28f), aluminumMat, false);

            // Parapet step-down walls & flat white roofs cleanly capping the entire open Chihuas hall (zero overlap!)
            // East transition wall at X=-41.52..-41.48 stays strictly East of interior wall CH_EastWall_MedicoBack (-41.60..-41.52).
            CreateBoxBounds("WM_ChihuasBlue_EastTransitionWall", g, -41.52f, -41.48f, 3.84f, 4.75f, -29.20f, -19.00f, blueMat, true);
            CreateBoxBounds("WM_ChihuasBlue_RoofSlab_SW", g, -51.70f, -41.50f, 4.55f, 4.75f, -28.90f, -19.00f, roofMat, true);
            CreateBoxBounds("WM_ChihuasBlue_ParapetCapS", g, -52.04f, -41.48f, 4.75f, 4.83f, -29.24f, -29.02f, darkTrimMat, false);
            CreateBoxBounds("WM_ChihuasBlue_ParapetCapW", g, -52.04f, -51.82f, 4.75f, 4.83f, -29.24f, -18.98f, darkTrimMat, false);

            // Recessed Salón 1 Double-Height Sobretecho Roof (X=-35.00..-18.15, Z=-22.80..-15.46, Y=4.55..4.75)
            // Step-down walls sit strictly 2cm OUTSIDE interior faces to guarantee zero Z-fighting with Salón 1!
            CreateBoxBounds("WM_ChihuasBlue_RoofSlab_Salon1", g, -35.02f, -18.13f, 4.55f, 4.75f, -22.82f, -15.44f, roofMat, true);
            CreateBoxBounds("WM_ChihuasBlue_S1StepW", g, -35.10f, -35.02f, 3.84f, 4.75f, -22.82f, -15.44f, roofMat, true);
            CreateBoxBounds("WM_ChihuasBlue_S1StepE", g, -18.13f, -18.05f, 3.84f, 4.75f, -22.82f, -15.44f, roofMat, true);
            CreateBoxBounds("WM_ChihuasBlue_S1StepS", g, -35.02f, -18.13f, 3.84f, 4.75f, -22.90f, -22.82f, roofMat, true);
            CreateBoxBounds("WM_ChihuasBlue_S1StepN", g, -35.02f, -18.13f, 3.84f, 4.75f, -15.44f, -15.36f, roofMat, true);
            CreateBoxBounds("WM_ChihuasBlue_S1CapS", g, -35.10f, -18.05f, 4.75f, 4.83f, -22.90f, -22.70f, darkTrimMat, false);
            CreateBoxBounds("WM_ChihuasBlue_S1CapN", g, -35.10f, -18.05f, 4.75f, 4.83f, -15.56f, -15.36f, darkTrimMat, false);
            CreateBoxBounds("WM_ChihuasBlue_S1CapW", g, -35.10f, -34.90f, 4.75f, 4.83f, -22.90f, -15.36f, darkTrimMat, false);
            CreateBoxBounds("WM_ChihuasBlue_S1CapE", g, -18.25f, -18.05f, 4.75f, 4.83f, -22.90f, -15.36f, darkTrimMat, false);

            // Lower flat roofs covering Open Kitchen (strictly OUTSIDE Salón 1's recessed sobretecho!), Audio Rack gap, Entry Alcove, BAÑOS corridor & restrooms
            CreateBoxBounds("WM_Chihuas_Roof_OpenKitchen", g, -37.54f, -30.35f, 3.64f, 3.84f, -15.44f, -13.40f, roofMat, true);
            CreateBoxBounds("WM_Chihuas_Roof_OpenKitchenWestWing", g, -37.54f, -35.02f, 3.64f, 3.84f, -18.88f, -15.44f, roofMat, true);
            CreateBoxBounds("WM_Chihuas_Roof_AudioRackGap", g, -30.35f, -25.60f, 3.64f, 3.84f, -15.46f, -13.44f, roofMat, true);
            CreateBoxBounds("WM_Chihuas_Roof_EntryAlcove", g, -18.15f, -15.40f, 3.64f, 3.84f, -18.55f, -15.44f, roofMat, true);
            CreateBoxBounds("WM_Chihuas_Roof_BanosCorridor", g, -41.50f, -35.00f, 3.64f, 3.84f, -22.80f, -20.60f, roofMat, true);
            CreateBoxBounds("WM_Chihuas_Roof_RestroomsNorth", g, -41.50f, -35.00f, 3.64f, 3.84f, -20.60f, -18.88f, roofMat, true);

            // Solid enclosed external neighbor blocks covering unused NW lot West of kitchen (zero roof holes in drone view!)
            CreateBoxBounds("WM_InternalNeighbor_NWBlock", g, -48.60f, -37.54f, 0.00f, 4.35f, -18.88f, -11.20f, roofMat, true);
            CreateBoxBounds("WM_InternalNeighbor_NorthKitchenStrip", g, -37.54f, -25.80f, 0.00f, 4.35f, -13.44f, -11.20f, roofMat, true);
        }

        // =========================================================================
        // ZONE 3 — 413 C. IGNACIO MARISCAL BEIGE BAY + ASYMMETRIC DOUBLE EXIT DOOR
        // X = -52.00 .. -48.60 (3.00m interior depth!), Z = -19.00 .. -15.20, Y = 0.00 .. 4.35m
        // Doorway shifted North to Z = -17.04 .. -15.60 (center -16.32), matching Mar 2017!
        // =========================================================================
        private static void BuildMariscal413ExitBay(Transform root, Material stoneGridMat, Material darkDoorMat,
            Material boardedWoodMat, Material darkTrimMat, Material roofMat, Material rustedSteelMat,
            Material whiteFrameMat, Material aluminumMat)
        {
            Transform g = CreateGroup("Zone3_Mariscal413_ExitBay", root);

            // West facade wall split cleanly around the 1.44m x 2.15m double EXIT door opening (Z=-17.04..-15.60, Y=0.20..2.35)
            CreateBoxBounds("WM_Mariscal_413_WallSouth", g, -52.00f, -51.60f, 0.00f, 4.35f, -19.00f, -17.04f, stoneGridMat, true);
            CreateBoxBounds("WM_Mariscal_413_WallNorth", g, -52.00f, -51.60f, 0.00f, 4.35f, -15.60f, -15.20f, stoneGridMat, true);
            CreateBoxBounds("WM_Mariscal_413_WallHeader", g, -52.00f, -51.60f, 2.35f, 4.35f, -17.04f, -15.60f, stoneGridMat, true);
            CreateBoxBounds("WM_Mariscal_413_Threshold", g, -52.00f, -51.60f, 0.00f, 0.20f, -17.04f, -15.60f, darkTrimMat, true);

            // 413 C. Ignacio Mariscal is now an external closed bay / storage behind Salón 2 (real double entrance is on Av. Benito Juárez!)
            CreateBoxBounds("WM_Mariscal_413_ClosedDoor", g, -51.78f, -51.68f, 0.20f, 2.35f, -17.04f, -15.60f, darkDoorMat, true);
            CreateBox("WM_Mariscal_413_ClosedDoor_Seam", g, new Vector3(-51.79f, 1.275f, -16.32f), new Vector3(0.015f, 2.12f, 0.03f), darkTrimMat, false);
            CreateBoxBounds("WM_Mariscal_413_InteriorSolid", g, -51.60f, -48.60f, 0.00f, 4.15f, -18.88f, -15.20f, roofMat, true);
            CreateBox("WM_Mariscal_413_ExitDoor_Transom", g, new Vector3(-51.83f, 2.14f, -16.32f), new Vector3(0.04f, 0.07f, 1.44f), darkTrimMat, false);
            CreateBox("WM_Mariscal_413_ExitDoor_JambS", g, new Vector3(-51.86f, 1.275f, -17.01f), new Vector3(0.28f, 2.15f, 0.06f), darkTrimMat, false);
            CreateBox("WM_Mariscal_413_ExitDoor_JambN", g, new Vector3(-51.86f, 1.275f, -15.63f), new Vector3(0.28f, 2.15f, 0.06f), darkTrimMat, false);
            CreateBox("WM_Mariscal_413_ExitDoor_TopFrame", g, new Vector3(-51.86f, 2.32f, -16.32f), new Vector3(0.28f, 0.06f, 1.44f), darkTrimMat, false);
            // Small white sign placard above doorway (visible in Mar 2019 Street View)
            CreateBox("WM_Mariscal_413_Placard", g, new Vector3(-52.02f, 2.68f, -16.32f), new Vector3(0.04f, 0.28f, 0.56f), whiteFrameMat, false);
            // Tiny conduit pipe next to door
            CreateBox("WM_Mariscal_413_Conduit", g, new Vector3(-52.02f, 1.25f, -18.92f), new Vector3(0.05f, 2.10f, 0.05f), aluminumMat, false);

            // Single recessed boarded/opaque window centered on the wider South masonry wing (Z=-18.74..-17.26, Y=0.65..2.32)
            CreateBoxBounds("WM_Mariscal_413_WinSouthFrame", g, -52.03f, -51.96f, 0.61f, 2.36f, -18.78f, -17.22f, darkTrimMat, false);
            CreateBoxBounds("WM_Mariscal_413_WinSouthBoard", g, -52.01f, -51.95f, 0.65f, 2.32f, -18.74f, -17.26f, boardedWoodMat, false);

            // Flat white roof strictly over 413 bay (X=-52.00..-48.60, Z=-19.00..-15.20)
            CreateBoxBounds("WM_Mariscal_413_Roof", g, -52.00f, -48.60f, 4.15f, 4.35f, -19.00f, -15.20f, roofMat, true);
            CreateBoxBounds("WM_Mariscal_413_ParapetCap", g, -52.04f, -51.82f, 4.35f, 4.43f, -19.00f, -15.20f, darkTrimMat, false);

            // Open rusted-steel rooftop billboard frame (X=-51.60, Z=-18.25..-15.95, Y=4.35..5.65)
            float[] postsZ = { -18.25f, -17.10f, -15.95f };
            for (int i = 0; i < postsZ.Length; i++)
                CreateBox($"WM_Mariscal_413_RoofFramePost_{i}", g, new Vector3(-51.60f, 5.00f, postsZ[i]), new Vector3(0.08f, 1.30f, 0.08f), rustedSteelMat, false);
            CreateBox("WM_Mariscal_413_RoofFrameTop", g, new Vector3(-51.60f, 5.62f, -17.10f), new Vector3(0.08f, 0.08f, 2.36f), rustedSteelMat, false);
            CreateBox("WM_Mariscal_413_RoofFrameMid", g, new Vector3(-51.60f, 5.00f, -17.10f), new Vector3(0.06f, 0.06f, 2.36f), rustedSteelMat, false);
            CreateBox("WM_Mariscal_413_RoofFrameBot", g, new Vector3(-51.60f, 4.44f, -17.10f), new Vector3(0.08f, 0.08f, 2.36f), rustedSteelMat, false);
        }

        // =========================================================================
        // ZONE 4 — GRUPO VALUEMEX + BENCH + 2 CURB TREES
        // X = -52.00 .. -48.60 (3.40m depth backing the 4.00m interior yellow wall!), Z = -15.20 .. -11.20
        // =========================================================================
        private static void BuildGrupoValuemex(Transform root, Material brownMat, Material signMat,
            Material darkDoorMat, Material boardedMat, Material darkTrimMat, Material benchMetalMat,
            Material benchSlatMat, Material trunkMat, Material leafMat, Material soilMat)
        {
            Transform g = CreateGroup("Zone4_Mariscal_GrupoValuemex", root);

            // Main dark espresso-brown facade mass
            CreateBoxBounds("WM_Mariscal_GrupoValuemex", g, -52.00f, -48.60f, 0.00f, 4.85f, -15.20f, -11.20f, brownMat, true);
            CreateBoxBounds("WM_Valuemex_RoofCap", g, -52.04f, -48.58f, 4.85f, 4.94f, -15.22f, -11.18f, darkTrimMat, false);

            // Projecting dark canopy (Y=2.25..2.42, projecting 0.60m West)
            CreateBoxBounds("WM_Valuemex_Canopy", g, -52.60f, -52.00f, 2.25f, 2.42f, -15.16f, -11.24f, darkTrimMat, false);

            // Cream/gold Grupo Valuemex sign facing West (-X)
            CreateBox("WM_Valuemex_SignBox", g, new Vector3(-52.025f, 3.60f, -13.20f), new Vector3(0.05f, 1.36f, 2.04f), darkTrimMat, false);
            CreateQuad("WM_Valuemex_SignFace", g, new Vector3(-52.056f, 3.60f, -13.20f), Quaternion.Euler(0f, 90f, 0f), new Vector2(1.96f, 1.28f), signMat);

            // Recessed left/North entrance door (Z=-12.60..-11.75) & right/South boarded teller window (Z=-14.78..-13.05)
            CreateBoxBounds("WM_Valuemex_Door", g, -52.03f, -51.96f, 0.20f, 2.18f, -12.60f, -11.75f, darkDoorMat, false);
            CreateBoxBounds("WM_Valuemex_TellerFrame", g, -52.04f, -51.96f, 0.92f, 2.12f, -14.78f, -13.05f, darkTrimMat, false);
            CreateBoxBounds("WM_Valuemex_TellerBoard", g, -52.02f, -51.95f, 0.98f, 2.06f, -14.71f, -13.12f, boardedMat, false);
            CreateBoxBounds("WM_Valuemex_TellerLedge", g, -52.22f, -52.00f, 0.90f, 0.98f, -14.83f, -13.00f, darkTrimMat, false);

            // Public bench on Mariscal sidewalk flush near Valuemex (leaves >1.1m clear walkway at X=-53.80..-53.05!)
            Transform bench = CreateGroup("WM_Mariscal_SidewalkBench", g);
            bench.localPosition = new Vector3(-52.72f, SidewalkTopY, -13.95f);
            CreateBox("LegS", bench, new Vector3(0f, 0.22f, -0.78f), new Vector3(0.46f, 0.44f, 0.08f), benchMetalMat, true);
            CreateBox("LegN", bench, new Vector3(0f, 0.22f, 0.78f), new Vector3(0.46f, 0.44f, 0.08f), benchMetalMat, true);
            CreateBox("Seat", bench, new Vector3(0f, 0.45f, 0f), new Vector3(0.50f, 0.06f, 1.72f), benchSlatMat, true);
            CreateBox("Back", bench, new Vector3(0.20f, 0.72f, 0f), new Vector3(0.06f, 0.40f, 1.72f), benchSlatMat, false);

            // 2 small leafy curb trees matching 413 C. Ignacio Mariscal (signs stay unobstructed!)
            CreateCurbTree(g, "WM_Mariscal_CurbTree_South", new Vector3(-54.22f, SidewalkTopY, -25.95f), trunkMat, leafMat, soilMat);
            CreateCurbTree(g, "WM_Mariscal_CurbTree_North", new Vector3(-54.22f, SidewalkTopY, -12.05f), trunkMat, leafMat, soilMat);
        }

        // =========================================================================
        // ZONE 5 — BUILDING A REAR (619 C. Ignacio Mariscal)
        // South Tower (h=8.40m) + Main 2-Story Block (h=7.80m) + AC Cage + Shutters
        // =========================================================================
        private static void BuildBuildingARear619(Transform root, Material plasterMat, Material plasterTowerMat,
            Material darkTrimMat, Material roofDarkMat, Material whiteFrameMat, Material darkGlassMat,
            Material shutterMat, Material brickedWinMat, Material rustedSteelMat, Material acBoxMat,
            Material boardedMat, Material aluminumMat)
        {
            Transform g = CreateGroup("Zone5_Mariscal619_BuildingARear", root);

            // South taller tower block (X=-52.00..-43.50, Z=-11.20..-5.20, h=8.40m)
            CreateBoxBounds("WM_BuildingA_Tower619", g, -52.00f, -43.50f, 0.00f, 8.40f, -11.20f, -5.20f, plasterTowerMat, true);
            CreateBoxBounds("WM_BuildingA_Tower619_RoofCap", g, -52.04f, -43.46f, 8.38f, 8.54f, -11.24f, -5.16f, darkTrimMat, false);

            // Recessed white double metal door on South tower ground floor (Z=-8.40)
            CreateBoxBounds("WM_BuildingA_TowerDoor", g, -52.03f, -51.96f, 0.20f, 2.22f, -9.15f, -7.65f, whiteFrameMat, false);
            CreateBox("WM_BuildingA_TowerDoor_Seam", g, new Vector3(-52.04f, 1.21f, -8.40f), new Vector3(0.02f, 2.00f, 0.03f), aluminumMat, false);
            // Wall-mounted swamp-cooler AC box & boarded horizontal slot window
            CreateBox("WM_BuildingA_Tower_SwampCooler", g, new Vector3(-52.32f, 3.55f, -8.40f), new Vector3(0.64f, 0.68f, 0.88f), acBoxMat, false);
            CreateBox("WM_BuildingA_Tower_SlotWin", g, new Vector3(-52.02f, 5.45f, -8.25f), new Vector3(0.05f, 0.56f, 1.95f), boardedMat, false);

            // Rooftop timber/steel scaffolding frame on tower (Y=8.40..9.65)
            float[] scZ = { -10.50f, -8.20f, -5.90f };
            for (int i = 0; i < scZ.Length; i++)
            {
                CreateBox($"WM_Tower_ScaffW_{i}", g, new Vector3(-51.65f, 9.05f, scZ[i]), new Vector3(0.07f, 1.26f, 0.07f), rustedSteelMat, false);
                CreateBox($"WM_Tower_ScaffE_{i}", g, new Vector3(-49.20f, 9.05f, scZ[i]), new Vector3(0.07f, 1.26f, 0.07f), rustedSteelMat, false);
            }
            CreateBox("WM_Tower_ScaffTopW", g, new Vector3(-51.65f, 9.65f, -8.20f), new Vector3(0.07f, 0.07f, 4.70f), rustedSteelMat, false);
            CreateBox("WM_Tower_ScaffTopE", g, new Vector3(-49.20f, 9.65f, -8.20f), new Vector3(0.07f, 0.07f, 4.70f), rustedSteelMat, false);

            // Main 2-story rear block (X=-52.00..-24.02, Z=-5.20..+6.00, h=7.80m)
            CreateBoxBounds("WM_BuildingA_MainRear", g, -52.00f, -24.02f, 0.00f, 7.80f, -5.20f, 6.00f, plasterMat, true);
            // Rear fill behind tower connecting flush to Optica_MainBuilding & México Mágico rear (zero overlap with expanded Salón 1 Z=-19..-11.20!)
            CreateBoxBounds("WM_BuildingA_SouthRearFill", g, -43.50f, -24.02f, 0.00f, 7.80f, -11.20f, -5.20f, plasterMat, true);
            // Narrow watertight rear seal strictly East of Salón 1 behind México Mágico
            CreateBoxBounds("WM_BuildingA_EastShopGapFill", g, -25.80f, -24.02f, 0.00f, 7.80f, -13.44f, -11.20f, plasterMat, true);

            // Dark-grey roof slab + perimeter parapet coping on Building A West wing & South rear fill
            CreateBoxBounds("WM_BuildingA_RoofDark", g, -51.80f, -24.10f, 7.76f, 7.84f, -5.00f, 5.80f, roofDarkMat, false);
            CreateBoxBounds("WM_BuildingA_SouthFillRoofDark", g, -43.50f, -24.10f, 7.76f, 7.84f, -11.20f, -5.00f, roofDarkMat, false);
            CreateBoxBounds("WM_BuildingA_EastShopGapFillRoofDark", g, -25.78f, -24.10f, 7.76f, 7.84f, -13.42f, -11.20f, roofDarkMat, false);
            CreateBoxBounds("WM_BuildingA_ParapetW", g, -52.04f, -51.80f, 7.80f, 8.02f, -5.20f, 6.00f, darkTrimMat, false);
            CreateBoxBounds("WM_BuildingA_ParapetS", g, -43.50f, -24.02f, 7.80f, 7.98f, -11.20f, -10.98f, darkTrimMat, false);
            CreateBoxBounds("WM_BuildingA_MidLedge", g, -52.08f, -51.96f, 3.65f, 3.80f, -5.20f, 6.00f, darkTrimMat, false);

            // 3 ground-floor bays facing Mariscal (roll-up shutters + white-barred windows at Z=-3.0, +0.5, +4.0)
            float[] bayZs = { -3.00f, 0.50f, 4.00f };
            for (int b = 0; b < bayZs.Length; b++)
            {
                float bz = bayZs[b];
                CreateBox($"WM_BuildingA_ShutterFrame_{b}", g, new Vector3(-52.02f, 1.38f, bz), new Vector3(0.06f, 2.36f, 2.48f), darkTrimMat, false);
                CreateQuad($"WM_BuildingA_Shutter_{b}", g, new Vector3(-52.055f, 1.38f, bz), Quaternion.Euler(0f, 90f, 0f), new Vector2(2.34f, 2.24f), shutterMat);
                // Small barred side window on bay 0 & bay 1
                if (b < 2)
                {
                    float wz = bz - 1.48f;
                    if (wz > -5.0f)
                    {
                        CreateBox($"WM_BuildingA_BarWin_{b}", g, new Vector3(-52.03f, 1.72f, wz), new Vector3(0.04f, 1.12f, 0.72f), darkGlassMat, false);
                        for (int vb = 0; vb < 3; vb++)
                            CreateBox($"WM_BuildingA_WinBar_{b}_{vb}", g, new Vector3(-52.055f, 1.72f, wz - 0.22f + vb * 0.22f), new Vector3(0.02f, 1.12f, 0.025f), whiteFrameMat, false);
                    }
                }
            }

            // 4 recessed bricked-up 2nd-floor windows (Y=5.15)
            float[] upWinZs = { -3.80f, -1.20f, 1.40f, 4.00f };
            for (int i = 0; i < upWinZs.Length; i++)
            {
                CreateBox($"WM_BuildingA_BrickedWinFrame_{i}", g, new Vector3(-52.02f, 5.15f, upWinZs[i]), new Vector3(0.05f, 0.96f, 1.18f), darkTrimMat, false);
                CreateBox($"WM_BuildingA_BrickedWinFill_{i}", g, new Vector3(-52.035f, 5.15f, upWinZs[i]), new Vector3(0.04f, 0.84f, 1.06f), brickedWinMat, false);
            }

            // Signature projecting rusted-steel hanging AC cage (X=-52.48, Y=4.65, Z=+2.60, 0.95 x 1.85 x 1.35m)
            Transform cage = CreateGroup("WM_Mariscal_BuildingA_AcCage", g);
            cage.localPosition = new Vector3(-52.48f, 4.65f, 2.60f);
            float cw = 0.95f, ch = 1.85f, cd = 1.35f;
            // Corner vertical posts
            for (int xi = -1; xi <= 1; xi += 2)
                for (int zi = -1; zi <= 1; zi += 2)
                    CreateBox($"Post_{xi}_{zi}", cage, new Vector3(xi * cw * 0.5f, 0f, zi * cd * 0.5f), new Vector3(0.04f, ch, 0.04f), rustedSteelMat, false);
            // Horizontal bottom/mid/top frame rings
            float[] ringYs = { -ch * 0.5f, 0f, ch * 0.5f };
            for (int ri = 0; ri < ringYs.Length; ri++)
            {
                CreateBox($"RingW_{ri}", cage, new Vector3(-cw * 0.5f, ringYs[ri], 0f), new Vector3(0.04f, 0.04f, cd), rustedSteelMat, false);
                CreateBox($"RingE_{ri}", cage, new Vector3(cw * 0.5f, ringYs[ri], 0f), new Vector3(0.04f, 0.04f, cd), rustedSteelMat, false);
                CreateBox($"RingS_{ri}", cage, new Vector3(0f, ringYs[ri], -cd * 0.5f), new Vector3(cw, 0.04f, 0.04f), rustedSteelMat, false);
                CreateBox($"RingN_{ri}", cage, new Vector3(0f, ringYs[ri], cd * 0.5f), new Vector3(cw, 0.04f, 0.04f), rustedSteelMat, false);
            }
            // Inner AC unit silhouette
            CreateBox("AcUnitInner", cage, new Vector3(0.08f, -0.35f, 0f), new Vector3(0.68f, 0.72f, 0.88f), acBoxMat, false);
        }

        // =========================================================================
        // ZONE 6 — BUILDING B REAR (3-Story Crenellated "Bar La Cucaracha")
        // X = -52.00 .. -24.02, Z = +6.00 .. +15.00, Y = 0.00 .. 8.60m (+9.04 merlons)
        // =========================================================================
        private static void BuildBuildingBRear(Transform root, Material ochreMat, Material stoneMat,
            Material darkTrimMat, Material roofDarkMat, Material darkGlassMat, Material shutterMat,
            Material balconyWoodMat, Material rustedSteelMat, Material whiteFrameMat)
        {
            Transform g = CreateGroup("Zone6_Mariscal_BuildingBRear", root);

            CreateBoxBounds("WM_BuildingB_MainRear", g, -52.00f, -24.02f, 0.00f, 8.60f, 6.00f, 15.00f, ochreMat, true);
            CreateBoxBounds("WM_BuildingB_RoofDark", g, -51.80f, -24.10f, 8.56f, 8.64f, 6.20f, 14.80f, roofDarkMat, false);

            // West parapet trim + 8 white-capped merlons matching Photo 2 left side
            CreateBox("WM_BuildingB_ParapetW", g, new Vector3(-52.04f, 8.55f, 10.50f), new Vector3(0.24f, 0.14f, 9.04f), stoneMat, false);
            for (int i = 0; i < 8; i++)
            {
                float mz = 6.38f + i * 1.18f;
                CreateBox($"WM_BuildingB_Merlon_{i}", g, new Vector3(-52.04f, 8.82f, mz), new Vector3(0.22f, 0.40f, 0.62f), ochreMat, false);
                CreateBox($"WM_BuildingB_MerlonCap_{i}", g, new Vector3(-52.04f, 9.04f, mz), new Vector3(0.26f, 0.06f, 0.66f), whiteFrameMat, false);
            }

            // 2nd-floor projecting wood/iron balcony (X=-52.45, Y=4.35, Z=+9.40..+14.40)
            Transform bal = CreateGroup("WM_Mariscal_BuildingB_Balcony", g);
            CreateBoxBounds("Deck", bal, -52.95f, -52.00f, 4.26f, 4.40f, 9.40f, 14.40f, balconyWoodMat, false);
            CreateBoxBounds("RailTop", bal, -52.95f, -52.89f, 5.26f, 5.33f, 9.40f, 14.40f, rustedSteelMat, false);
            CreateBoxBounds("RailS", bal, -52.95f, -52.00f, 5.26f, 5.33f, 9.40f, 9.46f, rustedSteelMat, false);
            CreateBoxBounds("RailN", bal, -52.95f, -52.00f, 5.26f, 5.33f, 14.34f, 14.40f, rustedSteelMat, false);
            for (int p = 0; p < 11; p++)
            {
                float pz = Mathf.Lerp(9.46f, 14.34f, p / 10f);
                CreateBox($"Baluster_{p}", bal, new Vector3(-52.92f, 4.83f, pz), new Vector3(0.04f, 0.88f, 0.04f), rustedSteelMat, false);
            }
            // Underside angled steel brackets
            for (int b = 0; b < 3; b++)
            {
                float bz = Mathf.Lerp(9.80f, 14.00f, b / 2f);
                CreateBox($"Bracket_{b}", bal, new Vector3(-52.48f, 4.02f, bz), new Vector3(0.86f, 0.08f, 0.08f), rustedSteelMat, false);
            }

            // 2nd & 3rd floor dark rectangular windows facing Mariscal
            float[] winZs = { 7.60f, 10.60f, 13.40f };
            for (int i = 0; i < winZs.Length; i++)
            {
                CreateBox($"WM_BuildingB_Win3_{i}", g, new Vector3(-52.02f, 6.95f, winZs[i]), new Vector3(0.06f, 1.32f, 1.15f), darkGlassMat, false);
                CreateBox($"WM_BuildingB_Win2_{i}", g, new Vector3(-52.02f, 5.18f, winZs[i]), new Vector3(0.06f, 1.38f, 1.12f), darkGlassMat, false);
            }
            // Ground-floor shutter & door bays facing Mariscal
            CreateQuad("WM_BuildingB_Shutter0", g, new Vector3(-52.03f, 1.35f, 8.20f), Quaternion.Euler(0f, 90f, 0f), new Vector2(2.40f, 2.25f), shutterMat);
            CreateQuad("WM_BuildingB_Shutter1", g, new Vector3(-52.03f, 1.35f, 12.60f), Quaternion.Euler(0f, 90f, 0f), new Vector2(2.40f, 2.25f), shutterMat);
            CreateBox("WM_BuildingB_TrimCorniceMid", g, new Vector3(-52.04f, 3.68f, 10.50f), new Vector3(0.14f, 0.14f, 9.00f), darkTrimMat, false);
        }

        // =========================================================================
        // ZONE 7 — BUILDING C REAR (Dental Jarquín NW Corner, Gardenias x Mariscal)
        // X = -52.00 .. -32.02, Z = +15.00 .. +21.72, Y = 0.00 .. 4.30m
        // =========================================================================
        private static void BuildBuildingCRearDental(Transform root, Material creamMat, Material darkTrimMat,
            Material darkZocaloMat, Material darkGlassMat, Material whiteFrameMat, Material roofMat, Material aluminumMat)
        {
            Transform g = CreateGroup("Zone7_Gardenias_DentalRear", root);

            CreateBoxBounds("WM_Gardenias_DentalRear", g, -52.00f, -32.02f, 0.00f, 4.30f, 15.00f, LotNorthZ, creamMat, true);
            CreateBoxBounds("WM_Gardenias_DentalRear_RoofCap", g, -51.85f, -32.08f, 4.26f, 4.34f, 15.15f, LotNorthZ - 0.15f, roofMat, false);
            CreateBoxBounds("WM_Gardenias_DentalRear_CopingN", g, -52.04f, -32.02f, 4.28f, 4.42f, LotNorthZ - 0.10f, LotNorthZ + 0.06f, darkTrimMat, false);
            CreateBoxBounds("WM_Gardenias_DentalRear_CopingW", g, -52.04f, -51.86f, 4.28f, 4.42f, 15.00f, LotNorthZ + 0.06f, darkTrimMat, false);
            CreateBoxBounds("WM_Gardenias_DentalRear_ZocaloN", g, -52.02f, -32.02f, 0.20f, 0.60f, LotNorthZ - 0.02f, LotNorthZ + 0.04f, darkZocaloMat, false);
            CreateBoxBounds("WM_Gardenias_DentalRear_ZocaloW", g, -52.04f, -51.98f, 0.20f, 0.60f, 15.00f, LotNorthZ, darkZocaloMat, false);

            // Recessed commercial windows along Calle Gardenias (North face, Z=+21.72)
            float[] nWinXs = { -47.50f, -42.00f, -36.50f };
            for (int i = 0; i < nWinXs.Length; i++)
            {
                CreateBox($"WM_Gardenias_WinN_{i}", g, new Vector3(nWinXs[i], 1.85f, LotNorthZ + 0.02f), new Vector3(3.40f, 1.80f, 0.06f), darkGlassMat, false);
                CreateBox($"WM_Gardenias_WinFrameN_{i}", g, new Vector3(nWinXs[i], 1.85f, LotNorthZ + 0.04f), new Vector3(0.08f, 1.86f, 0.06f), whiteFrameMat, false);
                CreateBox($"WM_Gardenias_WinSillN_{i}", g, new Vector3(nWinXs[i], 0.94f, LotNorthZ + 0.05f), new Vector3(3.52f, 0.08f, 0.12f), aluminumMat, false);
            }

            // Recessed commercial window & door along Calle Ignacio Mariscal (West face, X=-52.00)
            CreateBox("WM_Gardenias_WinW_0", g, new Vector3(-52.02f, 1.85f, 19.30f), new Vector3(0.06f, 1.80f, 2.80f), darkGlassMat, false);
            CreateBox("WM_Gardenias_WinW_Mullion", g, new Vector3(-52.04f, 1.85f, 19.30f), new Vector3(0.06f, 1.86f, 0.08f), whiteFrameMat, false);
            CreateBox("WM_Gardenias_DoorW", g, new Vector3(-52.02f, 1.24f, 16.45f), new Vector3(0.06f, 2.08f, 1.15f), whiteFrameMat, false);
            CreateBox("WM_Gardenias_DoorWGlass", g, new Vector3(-52.04f, 1.32f, 16.45f), new Vector3(0.04f, 1.72f, 0.92f), darkGlassMat, false);
        }

        // =========================================================================
        // VERIFICATION & 6 SCREENSHOTS
        // =========================================================================
        public static bool RunVerificationChecks()
        {
            int passed = 0, total = 0;
            void Check(string desc, bool cond)
            {
                total++;
                if (cond) { passed++; Debug.Log($"[WestManzanaBldgVerify] PASS: {desc}"); }
                else Debug.LogError($"[WestManzanaBldgVerify] FAIL: {desc}");
            }

            Physics.SyncTransforms();

            // 1. Single root instance (idempotency)
            int rootCount = 0;
            foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
                if (tr != null && tr.gameObject.scene.IsValid() && tr.name == RootName) rootCount++;
            Check($"Single {RootName} instance (idempotency)", rootCount == 1);

            // 2. Key landmarks exist
            Check("All Phase A landmark objects present",
                GameObject.Find("WM_Azucenas_MedicoSign") != null &&
                GameObject.Find("WM_Azucenas_BlueWall") != null &&
                GameObject.Find("WM_Mariscal_ChihuasLogo") != null &&
                GameObject.Find("WM_Mariscal_413_Threshold") != null &&
                GameObject.Find("WM_Mariscal_GrupoValuemex") != null &&
                GameObject.Find("WM_Mariscal_BuildingA_AcCage") != null &&
                GameObject.Find("WM_Mariscal_BuildingB_Balcony") != null &&
                GameObject.Find("WM_Gardenias_DentalRear") != null);

            // 3. Old empty lot pad removed
            Check("WestManzana_UrbanLot_Pad & obsolete placeholders removed",
                GameObject.Find("WestManzana_UrbanLot_Pad") == null &&
                GameObject.Find("NWAnnex_WestNeighbor_Block") == null &&
                GameObject.Find("NWAnnex_WestNeighbor_NorthWing") == null);

            // 4. Mariscal East sidewalk walkability (X=-53.55, Z=-25..+20, r=0.28m)
            float r = 0.28f;
            bool mariscalClear = true;
            for (float z = -25f; z <= 20f; z += 1.5f)
            {
                Collider[] hits = Physics.OverlapCapsule(
                    new Vector3(-53.55f, SidewalkTopY + r + 0.05f, z),
                    new Vector3(-53.55f, SidewalkTopY + 1.80f - r - 0.05f, z),
                    r, ~0, QueryTriggerInteraction.Ignore);
                foreach (var h in hits)
                {
                    if (h != null && h.enabled && !h.isTrigger)
                    {
                        Debug.LogError($"  [MARISCAL SW OBSTACLE] z={z:F1} hit '{h.gameObject.name}' bounds={h.bounds}");
                        mariscalClear = false;
                    }
                }
            }
            Check("Mariscal East sidewalk walkable (X=-53.55, Z=-25..+20, r=0.28m)", mariscalClear);

            // 5. Azucenas North sidewalk walkability (Z=-30.35, X=-50..-20, r=0.28m)
            bool azClear = true;
            for (float x = -50f; x <= -20f; x += 2.0f)
            {
                Collider[] hits = Physics.OverlapCapsule(
                    new Vector3(x, SidewalkTopY + r + 0.05f, -30.35f),
                    new Vector3(x, SidewalkTopY + 1.80f - r - 0.05f, -30.35f),
                    r, ~0, QueryTriggerInteraction.Ignore);
                foreach (var h in hits)
                {
                    if (h != null && h.enabled && !h.isTrigger)
                    {
                        Debug.LogError($"  [AZUCENAS SW OBSTACLE] x={x:F1} hit '{h.gameObject.name}' bounds={h.bounds}");
                        azClear = false;
                    }
                }
            }
            Check("Azucenas North sidewalk walkable (Z=-27.85, X=-50..-20, r=0.28m)", azClear);

            // 6. All procedural textures generated on disk
            string[] reqTex = {
                "T_WM_Sign_Medico.png",
                "T_WM_Sign_ChihuasMariscal.png",
                "T_WM_Sign_GrupoValuemex.png",
                "T_WM_MariscalStoneGrid.png",
                "T_WM_WeatheredPlaster.png",
                "T_WM_ExteriorBrick.png",
                "T_WM_MariscalShutter.png"
            };
            bool texOk = true;
            foreach (var f in reqTex)
                if (!File.Exists(Path.Combine(TexDir, f))) { Debug.LogError($"Missing tex: {f}"); texOk = false; }
            Check("All 7 procedural WestManzana textures exist on disk", texOk);

            Debug.Log($"[WestManzanaBldgVerify] SUMMARY: {passed}/{total} checks passed.");
            return passed == total;
        }

        private static void CaptureVerificationScreenshots()
        {
            Directory.CreateDirectory(VerifyShotsDir);
            var camGo = new GameObject("Temp_WestManzanaBldgCam");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.12f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.Skybox;

            try
            {
                // 1. High Drone SE matching user's drone screenshot
                cam.fieldOfView = 54f;
                cam.transform.position = new Vector3(-2.0f, 34.0f, -44.0f);
                cam.transform.LookAt(new Vector3(-31.0f, 2.0f, -3.5f));
                WarmupCamera(cam);
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "01_drone_manzana_oeste_overview.png"));

                // 2. Street View: 175 Azucenas (MÉDICO + 10.50m blue stepped-brick wall + service door)
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(-40.0f, 1.90f, -38.0f);
                cam.transform.LookAt(new Vector3(-41.5f, 2.30f, -26.8f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "02_azucenas_175_medico_and_blue_wall.png"));

                // 3. Street View: 413 C. Ignacio Mariscal (Chihuas blue wall + 413 EXIT bay + Valuemex + bench + trees)
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(-63.5f, 1.95f, -21.2f);
                cam.transform.LookAt(new Vector3(-52.0f, 2.45f, -21.2f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "03_mariscal_413_chihuas_and_valuemex.png"));

                // 4. Street View: 619 C. Ignacio Mariscal (Building A tower/2-story + AC cage + Building B crenellated balcony)
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(-64.5f, 2.25f, -4.0f);
                cam.transform.LookAt(new Vector3(-52.0f, 4.10f, 2.0f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "04_mariscal_619_buildingA_and_B_rear.png"));

                // 5. NW corner Gardenias x Mariscal looking SE at Dental Jarquín rear + Building B
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(-61.0f, 3.20f, 29.5f);
                cam.transform.LookAt(new Vector3(-42.0f, 2.60f, 12.0f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "05_gardenias_nw_corner_dental_rear.png"));

                // 6. Direct top-down matching satellite Photo 2
                cam.fieldOfView = 56f;
                cam.transform.position = new Vector3(-32.0f, 78.0f, -2.5f);
                cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "06_topdown_manzana_roofs.png"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        // =========================================================================
        // PROCEDURAL TEXTURES (System.Drawing)
        // =========================================================================
        private static void GenerateAllProceduralTextures()
        {
            GenSignMedico(Path.Combine(TexDir, "T_WM_Sign_Medico.png"));
            GenSignChihuasMariscal(Path.Combine(TexDir, "T_WM_Sign_ChihuasMariscal.png"));
            GenSignGrupoValuemex(Path.Combine(TexDir, "T_WM_Sign_GrupoValuemex.png"));
            GenMariscalStoneGrid(Path.Combine(TexDir, "T_WM_MariscalStoneGrid.png"));
            GenWeatheredPlaster(Path.Combine(TexDir, "T_WM_WeatheredPlaster.png"));
            GenExteriorBrick(Path.Combine(TexDir, "T_WM_ExteriorBrick.png"));
            GenMariscalShutter(Path.Combine(TexDir, "T_WM_MariscalShutter.png"));
        }

        private static void GenSignMedico(string path)
        {
            using (var bmp = new Bitmap(256, 640))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(217, 107, 39)); // #D96B27
                using (var border = new Pen(GColor.FromArgb(245, 240, 232), 8))
                    g.DrawRectangle(border, 10, 10, 236, 620);

                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                string[] letters = { "M", "É", "D", "I", "C", "O" };
                using (var f = new GFont("Arial", 64f, GFontStyle.Bold))
                {
                    for (int i = 0; i < letters.Length; i++)
                        g.DrawString(letters[i], f, Brushes.White, new RectangleF(16, 26 + i * 80, 224, 78), sf);
                }
                // White downward arrow
                g.FillRectangle(Brushes.White, 112, 524, 32, 46);
                g.FillPolygon(Brushes.White, new[] { new PointF(80, 562), new PointF(176, 562), new PointF(128, 610) });
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenSignChihuasMariscal(string path)
        {
            using (var bmp = new Bitmap(1024, 512))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(27, 75, 102)); // #1B4B66 matches slate-blue wall
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var fTop = new GFont("Impact", 46f, GFontStyle.Bold))
                using (var fBig = new GFont("Impact", 112f, GFontStyle.Bold))
                using (var shadow = new SolidBrush(GColor.FromArgb(30, 16, 8)))
                using (var woodTop = new SolidBrush(GColor.FromArgb(204, 108, 42)))
                using (var woodBot = new LinearGradientBrush(new Rectangle(0, 120, 1024, 290), GColor.FromArgb(224, 122, 48), GColor.FromArgb(148, 64, 22), 90f))
                {
                    g.DrawString("LA ESQUINA DE", fTop, shadow, new RectangleF(16, 62, 992, 74), sf);
                    g.DrawString("LA ESQUINA DE", fTop, woodTop, new RectangleF(12, 56, 992, 74), sf);
                    g.DrawString("CHIHUAS", fBig, shadow, new RectangleF(18, 162, 992, 210), sf);
                    g.DrawString("CHIHUAS", fBig, woodBot, new RectangleF(12, 154, 992, 210), sf);
                    // Rustic underline accents
                    g.FillRectangle(shadow, 134, 400, 760, 14);
                    g.FillRectangle(woodTop, 130, 394, 760, 14);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenSignGrupoValuemex(string path)
        {
            using (var bmp = new Bitmap(768, 512))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.FromArgb(228, 213, 168)); // #E4D5A8
                using (var brown = new SolidBrush(GColor.FromArgb(46, 32, 22)))
                {
                    g.FillRectangle(brown, 0, 0, 768, 38);
                    g.FillRectangle(brown, 0, 474, 768, 38);
                    g.FillRectangle(brown, 24, 58, 720, 10);
                    g.FillRectangle(brown, 24, 444, 720, 10);
                }
                var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                using (var fTop = new GFont("Impact", 92f, GFontStyle.Bold))
                using (var fBot = new GFont("Impact", 82f, GFontStyle.Bold))
                using (var ink = new SolidBrush(GColor.FromArgb(32, 22, 16)))
                {
                    g.DrawString("Grupo", fTop, ink, new RectangleF(16, 92, 736, 152), sf);
                    g.DrawString("Valuemex", fBot, ink, new RectangleF(16, 250, 736, 160), sf);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenMariscalStoneGrid(string path)
        {
            using (var bmp = new Bitmap(1024, 1024))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(125, 112, 88)); // #7D7058 mortar/relief
                var rng = new System.Random(606);
                int[] rows = { 210, 210, 210, 210, 184 };
                int[] cols = { 256, 256, 256, 256 };
                int y = 0;
                for (int r = 0; r < rows.Length; r++)
                {
                    int x = 0;
                    for (int c = 0; c < cols.Length; c++)
                    {
                        int t = rng.Next(-14, 16);
                        var col = GColor.FromArgb(ClampByte(169 + t), ClampByte(155 + t), ClampByte(128 + (int)(t * 0.8f)));
                        using (var b = new SolidBrush(col))
                            g.FillRectangle(b, x + 12, y + 12, cols[c] - 24, rows[r] - 24);
                        using (var stain = new SolidBrush(GColor.FromArgb(20, 62, 50, 36)))
                            g.FillRectangle(stain, x + 12, y + 12, cols[c] - 24, 34);
                        x += cols[c];
                    }
                    y += rows[r];
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenWeatheredPlaster(string path)
        {
            using (var bmp = new Bitmap(1024, 1024))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(214, 206, 190)); // #D6CEBE
                var rng = new System.Random(707);
                for (int i = 0; i < 65; i++)
                {
                    int sx = rng.Next(1024);
                    int sw = 24 + rng.Next(96);
                    int sh = 120 + rng.Next(360);
                    int a = 14 + rng.Next(24);
                    using (var b = new SolidBrush(GColor.FromArgb(a, 118, 104, 82)))
                        g.FillRectangle(b, sx, rng.Next(0, 260), sw, sh);
                }
                for (int i = 0; i < 38; i++)
                {
                    int px = rng.Next(1024);
                    int py = rng.Next(1024);
                    int pw = 40 + rng.Next(140);
                    int ph = 30 + rng.Next(90);
                    using (var b = new SolidBrush(GColor.FromArgb(18, 152, 134, 108)))
                        g.FillEllipse(b, px, py, pw, ph);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenExteriorBrick(string path)
        {
            using (var bmp = new Bitmap(512, 512))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(118, 98, 86));
                var rng = new System.Random(808);
                int bh = 32, bw = 86;
                for (int r = 0; r < 17; r++)
                {
                    int ox = (r % 2 == 0) ? 0 : -bw / 2;
                    for (int x = ox; x < 512; x += bw)
                    {
                        int t = rng.Next(-18, 18);
                        using (var b = new SolidBrush(GColor.FromArgb(ClampByte(139 + t), ClampByte(93 + (int)(t * 0.7f)), ClampByte(74 + (int)(t * 0.6f)))))
                            g.FillRectangle(b, x + 2, r * bh + 2, bw - 4, bh - 4);
                    }
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenMariscalShutter(string path)
        {
            using (var bmp = new Bitmap(512, 512))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(196, 198, 196));
                for (int y = 0; y < 512; y += 18)
                {
                    using (var hi = new SolidBrush(GColor.FromArgb(216, 218, 216)))
                        g.FillRectangle(hi, 0, y, 512, 8);
                    using (var lo = new SolidBrush(GColor.FromArgb(148, 150, 148)))
                        g.FillRectangle(lo, 0, y + 14, 512, 4);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static int ClampByte(int v) => Math.Max(0, Math.Min(255, v));

        // =========================================================================
        // HELPERS
        // =========================================================================
        private static void CreateCurbTree(Transform parent, string name, Vector3 basePos, Material trunkMat, Material leafMat, Material soilMat)
        {
            Transform tr = CreateGroup(name, parent);
            tr.localPosition = basePos;
            // Flush square curb grate
            CreateBox("Planter", tr, new Vector3(0f, 0.008f, 0f), new Vector3(0.42f, 0.016f, 0.42f), soilMat, false);
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tr, false);
            trunk.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            trunk.transform.localScale = new Vector3(0.11f, 1.05f, 0.11f);
            SetMat(trunk, trunkMat);
            // Tiny trunk collider kept well west of walkway (center -54.22, r=0.055 -> east edge -54.165)

            // Airy multi-sphere foliage above pedestrian headroom (Y=2.05..3.55m)
            (float ox, float oy, float oz, float s)[] puffs =
            {
                (0f, 2.55f, 0f, 1.35f),
                (-0.35f, 2.38f, 0.32f, 0.96f),
                (0.32f, 2.40f, -0.34f, 0.92f),
                (0.24f, 2.95f, 0.22f, 0.88f),
                (-0.28f, 2.88f, -0.25f, 0.86f),
            };
            for (int i = 0; i < puffs.Length; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                p.name = $"Leaf_{i}";
                p.transform.SetParent(tr, false);
                p.transform.localPosition = new Vector3(puffs[i].ox, puffs[i].oy, puffs[i].oz);
                p.transform.localScale = Vector3.one * puffs[i].s;
                SetMat(p, leafMat);
                UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
            }
        }

        private static void CleanupPreviousObjects()
        {
            Transform[] all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Transform tr in all)
            {
                if (tr != null && tr.gameObject.scene.IsValid() && tr.name == RootName)
                    UnityEngine.Object.DestroyImmediate(tr.gameObject);
            }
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
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            SetMat(go, mat);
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
            SetMat(q, mat);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            return q;
        }

        private static void SetMat(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        private static void ConfigureTextureImporters()
        {
            foreach (string f in Directory.GetFiles(TexDir, "T_WM_*.png"))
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

        private static Material LoadOrFallbackMat(string path, UColor c, float smoothness)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            return CreateOrGetColorMat(path, c, smoothness, 0f);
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
            Debug.Log($"[WestManzanaBuildingsBuilder] Saved screenshot: {fullPath}");
        }
    }
}
