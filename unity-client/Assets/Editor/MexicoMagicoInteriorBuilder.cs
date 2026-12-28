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
    /// Dedicated, idempotent builder for the complete walkable interior of
    /// "México Mágico (Café Express-O)" inside its carved 13.60m × 2.64m × 2.80m
    /// structural shell in BorderCorridorScene.unity.
    ///
    /// Photographic fidelity (grounded in user's Mar 2026 &amp; Oct 2026 references):
    ///   - Regenerates unstretched 1560×300 hot-pink neon front banner texture.
    ///   - Inward-swinging right/north glass entrance door (+88° hinge) with VISA decal,
    ///     overhead black door closer, push/pull handles &amp; flush aluminum threshold.
    ///   - Lower café menu/frappe photo-grid posters inside the 3 left display windows.
    ///   - Continuous beige ceramic tile floor applied directly to MexicoMagico_Shell_Floor
    ///     (zero duplicate slab, zero Z-fighting), varnished golden pine plywood ceiling liner,
    ///     vibrant turquoise painted brick (South/left) &amp; rosa mexicano brick (North/right)
    ///     above glossy black wainscoting tiles.
    ///   - Zone 1 (Front Barista): glass refrigerated display vitrine, stainless L-counter
    ///     with cash drawer/POS laptop/copper café-de-olla pot, red/chrome 2-group espresso
    ///     machine, floating syrup/coffee shelves, 2 cage Edison pendant lamps.
    ///   - Zone 2 (Seating Gallery): 5.30m varnished wood bar counter, 6 black industrial
    ///     metal barstools, 16 staggered pink/black shelves holding 10 stylized colorful
    ///     sugar skulls (calaveritas) &amp; 6 potted plants/succulents, plus 5.20m framed
    ///     pastel-chalk mural on the North wall.
    ///   - Zone 3 (3-Step Tiled Staircase &amp; Mid-Rear Prep): 3 steps (0.15m rise each),
    ///     raised platform (Y=0.65m), stainless rolling rack with bagged pan de muerto,
    ///     trash bin &amp; chrome prep counter.
    ///   - Zone 4 (Rear 2-Step Rise &amp; Storage Alcove): 2 steps (to Y=0.95m), horizontal
    ///     staff rail, rear wire storage rack &amp; cool-white fluorescent depth contrast.
    /// </summary>
    public static class MexicoMagicoInteriorBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string InteriorRootName = "MexicoMagico_Interior_Root";

        public const float StorefrontX = -11.96f;
        public const float RearInnerWallX = -25.60f;
        public const float SouthInnerZ = -16.17f;
        public const float NorthInnerZ = -13.53f;
        public const float CenterZ = -14.85f;
        public const float FloorTopY = 0.20f;
        public const float CeilingBottomY = 3.00f;

        private const string TexDir = "Assets/Textures/Environment/MexicoMagico";
        private const string MatDir = "Assets/Settings/MexicoMagico";
        private const string BannerTexPath = "Assets/Textures/Environment/T_West_Sign_MexicoMagico_Banner.png";
        private const string VerifyShotsDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\renders_mexico_magico_interior";

        [MenuItem("MyVirtualCommunity/México Mágico/Rebuild Interior Only")]
        public static void RebuildInteriorOnlyMenu()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[MexicoMagicoInteriorBuilder] Failed to open scene: {ScenePath}");
                return;
            }
            GameObject bldgRoot = GameObject.Find("NWCorner_AnnexBuilding");
            if (bldgRoot == null)
            {
                Debug.LogError("[MexicoMagicoInteriorBuilder] Missing 'NWCorner_AnnexBuilding'.");
                return;
            }
            BuildMexicoMagicoInterior(bldgRoot.transform);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("MyVirtualCommunity/México Mágico/Rebuild Full Annex + Interior, Verify & Capture")]
        public static void RebuildAndVerifyMexicoMagicoInterior()
        {
            // Full annex rebuild invokes BuildMexicoMagicoInterior automatically and saves BorderCorridorScene
            WestAzucenasCornerBuilder.RebuildNWCornerAnnexBuildingOnly();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[MexicoMagicoInteriorBuilder] FAIL: Could not re-open {ScenePath}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            // Test strict idempotency (second call produces zero duplicates)
            GameObject bldgRoot = GameObject.Find("NWCorner_AnnexBuilding");
            if (bldgRoot != null)
            {
                BuildMexicoMagicoInterior(bldgRoot.transform);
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

        /// <summary>
        /// Idempotently builds the complete walkable México Mágico interior inside NWCorner_AnnexBuilding.
        /// Safe to call directly from WestAzucenasCornerBuilder.BuildNorthWestCornerBuilding.
        /// </summary>
        public static void BuildMexicoMagicoInterior(Transform bldgRoot)
        {
            if (bldgRoot == null)
            {
                throw new ArgumentNullException(nameof(bldgRoot));
            }

            // Clean prior interior root and any stray legacy temp objects for strict idempotency
            Transform existing = bldgRoot.Find(InteriorRootName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
            for (int li = 0; li < 4; li++)
            {
                GameObject oldTemp = GameObject.Find($"MexicoMagico_Shell_TempLight_{li}");
                if (oldTemp != null) UnityEngine.Object.DestroyImmediate(oldTemp);
            }

            EnsureDirectories();
            GenerateAllProceduralTextures();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureTextureImporters();

            // Materials
            Material floorTileMat = CreateOrGetTexMat($"{MatDir}/MM_CeramicTileFloor.mat", $"{TexDir}/T_MM_CeramicTileFloor.png", 0.30f, new Vector2(31.0f, 6.2f));
            Material plywoodMat = CreateOrGetTexMat($"{MatDir}/MM_PlywoodCeiling.mat", $"{TexDir}/T_MM_PlywoodCeiling.png", 0.42f, new Vector2(6.5f, 1.4f));
            Material brickTurqMat = CreateOrGetTexMat($"{MatDir}/MM_BrickTurquoise.mat", $"{TexDir}/T_MM_BrickTurquoise.png", 0.14f, new Vector2(8.5f, 1.1f));
            Material brickPinkMat = CreateOrGetTexMat($"{MatDir}/MM_BrickRosaMexicano.mat", $"{TexDir}/T_MM_BrickRosaMexicano.png", 0.14f, new Vector2(8.5f, 1.1f));
            Material blackWainscotMat = CreateOrGetTexMat($"{MatDir}/MM_BlackWainscotTile.mat", $"{TexDir}/T_MM_BlackWainscotTile.png", 0.56f, new Vector2(10.0f, 1.0f));
            Material chalkboardMat = CreateOrGetTexMat($"{MatDir}/MM_ChalkboardMural.mat", $"{TexDir}/T_MM_ChalkboardMural.png", 0.06f, Vector2.one);
            Material posterStripMat = CreateOrGetTexMat($"{MatDir}/MM_DisplayPosterStrip.mat", $"{TexDir}/T_MM_DisplayPosterStrip.png", 0.22f, Vector2.one);
            Material diamondMenuMat = CreateOrGetTexMat($"{MatDir}/MM_DiamondMenuDecal.mat", $"{TexDir}/T_MM_DiamondMenuDecal.png", 0.28f, Vector2.one);
            Material visaDecalMat = CreateOrGetTransparentTexMat($"{MatDir}/MM_VisaDoorDecal.mat", $"{TexDir}/T_MM_VisaDoorDecal.png");

            // Ensure exterior neon banner material points at our regenerated unstretched 1560x300 PNG
            Material extBannerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/West_Sign_MexicoMagico_Banner.mat");
            Texture2D extBannerTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BannerTexPath);
            if (extBannerMat != null && extBannerTex != null)
            {
                if (extBannerMat.HasProperty("_BaseMap")) extBannerMat.SetTexture("_BaseMap", extBannerTex);
                if (extBannerMat.HasProperty("_MainTex")) extBannerMat.SetTexture("_MainTex", extBannerTex);
                if (extBannerMat.HasProperty("_EmissionMap")) extBannerMat.SetTexture("_EmissionMap", extBannerTex);
                EditorUtility.SetDirty(extBannerMat);
            }

            Material creamWallMat = CreateOrGetColorMat($"{MatDir}/MM_RearCreamWall.mat", new UColor(0.86f, 0.84f, 0.79f), 0.12f, 0f);
            Material blackMetalMat = CreateOrGetColorMat($"{MatDir}/MM_BlackMetal.mat", new UColor(0.08f, 0.09f, 0.10f), 0.42f, 0.55f);
            Material stainlessMat = CreateOrGetColorMat($"{MatDir}/MM_StainlessSteel.mat", new UColor(0.72f, 0.74f, 0.77f), 0.72f, 0.82f);
            Material aluminumMat = CreateOrGetColorMat($"{MatDir}/MM_Aluminum.mat", new UColor(0.78f, 0.80f, 0.82f), 0.66f, 0.70f);
            Material warmWoodBarMat = CreateOrGetColorMat($"{MatDir}/MM_WarmWoodBar.mat", new UColor(0.66f, 0.44f, 0.24f), 0.48f, 0.02f);
            Material espressoRedMat = CreateOrGetColorMat($"{MatDir}/MM_EspressoRed.mat", new UColor(0.72f, 0.12f, 0.14f), 0.60f, 0.35f);
            Material copperMat = CreateOrGetColorMat($"{MatDir}/MM_Copper.mat", new UColor(0.78f, 0.48f, 0.26f), 0.74f, 0.85f);
            Material pinkShelfMat = CreateOrGetColorMat($"{MatDir}/MM_PinkShelf.mat", new UColor(0.90f, 0.12f, 0.48f), 0.34f, 0.05f);
            Material whitePlasticMat = CreateOrGetColorMat($"{MatDir}/MM_WhitePlastic.mat", new UColor(0.93f, 0.93f, 0.92f), 0.32f, 0.0f);
            Material plantGreenMat = CreateOrGetColorMat($"{MatDir}/MM_PlantGreen.mat", new UColor(0.18f, 0.48f, 0.24f), 0.18f, 0.0f);
            Material leafBrightMat = CreateOrGetColorMat($"{MatDir}/MM_LeafBright.mat", new UColor(0.28f, 0.60f, 0.30f), 0.20f, 0.0f);
            Material breadGoldMat = CreateOrGetColorMat($"{MatDir}/MM_PanDeMuertoGold.mat", new UColor(0.78f, 0.56f, 0.28f), 0.16f, 0.0f);
            Material crateBlueMat = CreateOrGetColorMat($"{MatDir}/MM_CrateBlue.mat", new UColor(0.20f, 0.44f, 0.72f), 0.28f, 0.0f);
            Material cardboardMat = CreateOrGetColorMat($"{MatDir}/MM_Cardboard.mat", new UColor(0.62f, 0.48f, 0.32f), 0.10f, 0.0f);
            Material laptopSilverMat = CreateOrGetColorMat($"{MatDir}/MM_LaptopSilver.mat", new UColor(0.78f, 0.80f, 0.83f), 0.58f, 0.62f);
            Material clearGlassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/West_StorefrontClearGlass.mat")
                ?? CreateOrGetTransparentColorMat($"{MatDir}/MM_ClearGlass.mat", new UColor(0.32f, 0.44f, 0.48f, 0.26f), 0.92f);
            Material vitrineGlassMat = CreateOrGetTransparentColorMat($"{MatDir}/MM_VitrineGlass.mat", new UColor(0.72f, 0.86f, 0.90f, 0.22f), 0.94f);
            Material frostedKitchenGlassMat = CreateOrGetTransparentColorMat($"{MatDir}/MM_FrostedKitchenGlass.mat", new UColor(0.78f, 0.92f, 0.96f, 0.62f), 0.35f);
            Material mirrorSteelMat = CreateOrGetColorMat($"{MatDir}/MM_MirrorSteel.mat", new UColor(0.84f, 0.87f, 0.90f), 0.92f, 0.95f);
            Material warmBulbMat = CreateOrGetEmissiveMat($"{MatDir}/MM_WarmBulb.mat", new UColor(1.0f, 0.94f, 0.78f), new UColor(1.0f, 0.82f, 0.50f) * 2.4f);
            Material coolFluoMat = CreateOrGetEmissiveMat($"{MatDir}/MM_CoolFluorescent.mat", new UColor(0.92f, 0.97f, 1.0f), new UColor(0.78f, 0.92f, 1.0f) * 2.2f);
            Material laptopScreenMat = CreateOrGetEmissiveMat($"{MatDir}/MM_LaptopScreen.mat", new UColor(0.18f, 0.42f, 0.76f), new UColor(0.24f, 0.52f, 0.92f) * 1.15f);
            Material sensorLedMat = CreateOrGetEmissiveMat($"{MatDir}/MM_SensorRedLed.mat", new UColor(1.0f, 0.12f, 0.12f), new UColor(1.0f, 0.12f, 0.12f) * 2.0f);

            // Skull palette matching colorful Día de los Muertos display in Photo 2
            Material[] skullMats = new Material[]
            {
                CreateOrGetColorMat($"{MatDir}/MM_Skull_White.mat", new UColor(0.95f, 0.94f, 0.92f), 0.40f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Skull_Turquoise.mat", new UColor(0.24f, 0.78f, 0.76f), 0.42f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Skull_Cobalt.mat", new UColor(0.20f, 0.34f, 0.68f), 0.42f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Skull_Orange.mat", new UColor(0.94f, 0.42f, 0.14f), 0.40f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Skull_Pink.mat", new UColor(0.92f, 0.18f, 0.52f), 0.42f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Skull_Yellow.mat", new UColor(0.96f, 0.80f, 0.18f), 0.40f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Skull_Purple.mat", new UColor(0.46f, 0.24f, 0.62f), 0.40f, 0f),
            };
            Material[] syrupMats = new Material[]
            {
                CreateOrGetColorMat($"{MatDir}/MM_Syrup_Amber.mat", new UColor(0.76f, 0.42f, 0.12f), 0.68f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Syrup_Berry.mat", new UColor(0.68f, 0.10f, 0.22f), 0.68f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Syrup_Vanilla.mat", new UColor(0.90f, 0.82f, 0.58f), 0.65f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Syrup_Mint.mat", new UColor(0.20f, 0.70f, 0.48f), 0.65f, 0f),
            };

            // Apply ceramic tile floor material directly to MexicoMagico_Shell_Floor (ZERO duplicate slab, ZERO Z-fighting!)
            GameObject shellFloor = GameObject.Find("MexicoMagico_Shell_Floor");
            if (shellFloor != null && shellFloor.TryGetComponent<Renderer>(out var floorRend))
            {
                floorRend.sharedMaterial = floorTileMat;
            }
            // Also match threshold apron strictly elevated above Sidewalk_West (Y=0.201..0.206) to a subtle warm tile
            GameObject thresholdFloor = GameObject.Find("MexicoMagico_ProtrudingFloor");
            if (thresholdFloor != null && thresholdFloor.TryGetComponent<Renderer>(out var thrRend))
            {
                Material thrMat = CreateOrGetTexMat($"{MatDir}/MM_ThresholdTile.mat", $"{TexDir}/T_MM_CeramicTileFloor.png", 0.22f, new Vector2(1.1f, 6.2f));
                thrRend.sharedMaterial = thrMat;
            }

            // Root container
            GameObject root = new GameObject(InteriorRootName);
            root.transform.SetParent(bldgRoot, false);
            root.transform.localPosition = Vector3.zero;

            // 1. Accessible Storefront Door (+88° inward swing) & Window Decals
            BuildStorefrontDoorAndDecals(root.transform, blackMetalMat, aluminumMat, clearGlassMat, visaDecalMat, posterStripMat);

            // 2. Interior Architectural Lining (Plywood Ceiling, Turquoise/Pink Brick, Black Wainscot, Fixtures)
            BuildArchitecturalLining(root.transform, plywoodMat, brickTurqMat, brickPinkMat, blackWainscotMat, creamWallMat, whitePlasticMat, sensorLedMat, warmBulbMat, coolFluoMat);

            // 3. Zone 1: Front Barista, Vitrine, Mirror-Stainless POS Counter, Espresso Back-Bar & AI NPC Barista Pocket
            BuildZone1BaristaCounter(root.transform, blackMetalMat, stainlessMat, mirrorSteelMat, aluminumMat, espressoRedMat, copperMat, vitrineGlassMat, warmWoodBarMat, laptopSilverMat, laptopScreenMat, whitePlasticMat, plantGreenMat, diamondMenuMat, cardboardMat, warmBulbMat, syrupMats);

            // 4. Zone 2: Turquoise & Rosa Mexicano Seating Gallery (X = -15.40..-21.20m)
            BuildZone2SeatingGallery(root.transform, warmWoodBarMat, blackMetalMat, pinkShelfMat, whitePlasticMat, chalkboardMat, plantGreenMat, leafBrightMat, sensorLedMat, warmBulbMat, skullMats);

            Material stepTileMat = CreateOrGetTexMat($"{MatDir}/MM_StepTile.mat", $"{TexDir}/T_MM_CeramicTileFloor.png", 0.30f, new Vector2(0.65f, 5.8f));
            Material platZ3TileMat = CreateOrGetTexMat($"{MatDir}/MM_PlatformZ3Tile.mat", $"{TexDir}/T_MM_CeramicTileFloor.png", 0.30f, new Vector2(4.6f, 5.8f));
            Material platZ4TileMat = CreateOrGetTexMat($"{MatDir}/MM_PlatformZ4Tile.mat", $"{TexDir}/T_MM_CeramicTileFloor.png", 0.30f, new Vector2(2.1f, 5.8f));

            // 5. Zone 3: 3-Step Tiled Staircase & Raised Mid-Rear Prep (X = -21.20..-24.10m)
            BuildZone3StairsAndPrep(root.transform, stepTileMat, platZ3TileMat, aluminumMat, stainlessMat, blackMetalMat, warmWoodBarMat, breadGoldMat, crateBlueMat, whitePlasticMat, cardboardMat);

            // 6. Zone 4: Rear 2-Step Rise, Partition Wall, Frosted-Glass Back Kitchen Door & Storage Alcove (X = -24.10..-25.60m)
            BuildZone4RearStorageAlcove(root.transform, stepTileMat, platZ4TileMat, aluminumMat, stainlessMat, blackMetalMat, creamWallMat, warmWoodBarMat, frostedKitchenGlassMat, cardboardMat, crateBlueMat, whitePlasticMat, coolFluoMat);

            // 7. Interior Lighting Budget (5 warm + 1 cool rear, zero shadows for smooth FPS)
            BuildInteriorLighting(root.transform);

            Debug.Log("[MexicoMagicoInteriorBuilder] Built complete walkable interior of México Mágico cleanly.");
        }

        // =========================================================================
        // 1. ACCESSIBLE INWARD-SWINGING DOOR & WINDOW POSTERS
        // =========================================================================

        private static void BuildStorefrontDoorAndDecals(
            Transform root, Material blackMetalMat, Material aluminumMat,
            Material clearGlassMat, Material visaDecalMat, Material posterStripMat)
        {
            Transform g = CreateGroup("StorefrontDoor", root);

            // Flush brushed aluminum saddle plate strictly at X = -12.01..-11.90f, Y = 0.2020..0.2070 (zero overlap & strictly above apron!)
            CreateBox("MexicoMagico_DoorThresholdPlate", g,
                new Vector3(-11.955f, 0.2045f, -14.01f), new Vector3(0.11f, 0.005f, 0.96f), aluminumMat, keepCollider: false);

            // Hinged right/north door leaf swung INWARD +88° against North wall (clear opening ~0.84m across Z = -14.46..-13.62)
            GameObject pivot = new GameObject("MexicoMagico_DoorLeaf_Pivot");
            pivot.transform.SetParent(g, false);
            pivot.transform.localPosition = new Vector3(StorefrontX, FloorTopY, -13.56f);
            pivot.transform.localRotation = Quaternion.Euler(0f, 88f, 0f);

            // 3 hinge barrels on north jamb
            float[] hingeYs = new float[] { 0.40f, 1.18f, 1.92f };
            for (int i = 0; i < hingeYs.Length; i++)
            {
                var hb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                hb.name = $"MM_DoorHinge_{i}";
                hb.transform.SetParent(g, false);
                hb.transform.localPosition = new Vector3(StorefrontX - 0.025f, FloorTopY + hingeYs[i], -13.56f);
                hb.transform.localScale = new Vector3(0.030f, 0.050f, 0.030f);
                SetMat(hb, blackMetalMat);
                UnityEngine.Object.DestroyImmediate(hb.GetComponent<Collider>());
            }

            // Local leaf extends along -Z from 0 (hinge) to -0.90m (latch edge)
            CreateBox("MM_DoorLeaf_StileHinge", pivot.transform, new Vector3(0f, 1.07f, -0.03f), new Vector3(0.055f, 2.10f, 0.06f), blackMetalMat);
            CreateBox("MM_DoorLeaf_StileLatch", pivot.transform, new Vector3(0f, 1.07f, -0.87f), new Vector3(0.055f, 2.10f, 0.06f), blackMetalMat);
            CreateBox("MM_DoorLeaf_TopRail", pivot.transform, new Vector3(0f, 2.08f, -0.45f), new Vector3(0.055f, 0.08f, 0.90f), blackMetalMat);
            CreateBox("MM_DoorLeaf_BottomRail", pivot.transform, new Vector3(0f, 0.08f, -0.45f), new Vector3(0.055f, 0.12f, 0.90f), blackMetalMat);
            CreateBox("MM_DoorLeaf_Glass", pivot.transform, new Vector3(0f, 1.09f, -0.45f), new Vector3(0.025f, 1.94f, 0.80f), clearGlassMat, keepCollider: true);

            // Vertical pull handles on both sides at latch edge
            CreateBox("MM_DoorHandle_Out", pivot.transform, new Vector3(0.06f, 1.00f, -0.80f), new Vector3(0.032f, 0.34f, 0.026f), blackMetalMat);
            CreateBox("MM_DoorHandle_In", pivot.transform, new Vector3(-0.06f, 1.00f, -0.80f), new Vector3(0.032f, 0.34f, 0.026f), blackMetalMat);

            // Hydraulic overhead door closer bar
            CreateBox("MM_DoorCloser_Body", pivot.transform, new Vector3(-0.05f, 2.05f, -0.18f), new Vector3(0.05f, 0.05f, 0.22f), blackMetalMat);
            CreateBox("MM_DoorCloser_Arm", g, new Vector3(StorefrontX - 0.12f, 2.28f, -13.72f), new Vector3(0.24f, 0.022f, 0.022f), blackMetalMat);

            // VISA decal on door glass (visible from outside & inside)
            var visaOut = GameObject.CreatePrimitive(PrimitiveType.Quad);
            visaOut.name = "MM_Door_VisaDecal_Out";
            visaOut.transform.SetParent(pivot.transform, false);
            visaOut.transform.localPosition = new Vector3(0.018f, 1.50f, -0.45f);
            visaOut.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            visaOut.transform.localScale = new Vector3(0.24f, 0.12f, 1.0f);
            SetMat(visaOut, visaDecalMat);
            UnityEngine.Object.DestroyImmediate(visaOut.GetComponent<Collider>());

            var visaIn = GameObject.CreatePrimitive(PrimitiveType.Quad);
            visaIn.name = "MM_Door_VisaDecal_In";
            visaIn.transform.SetParent(pivot.transform, false);
            visaIn.transform.localPosition = new Vector3(-0.018f, 1.50f, -0.45f);
            visaIn.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            visaIn.transform.localScale = new Vector3(0.24f, 0.12f, 1.0f);
            SetMat(visaIn, visaDecalMat);
            UnityEngine.Object.DestroyImmediate(visaIn.GetComponent<Collider>());

            // Lower display posters mounted inside the 3 left display windows (facing East +X outward!)
            float[] winCentersZ = new float[] { -15.89f, -15.33f, -14.77f };
            for (int w = 0; w < winCentersZ.Length; w++)
            {
                var pQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                pQuad.name = $"MM_DisplayWindow_Poster_{w}";
                pQuad.transform.SetParent(g, false);
                pQuad.transform.localPosition = new Vector3(-11.99f, 0.74f, winCentersZ[w]);
                pQuad.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                pQuad.transform.localScale = new Vector3(0.49f, 0.94f, 1.0f);
                SetMat(pQuad, posterStripMat);
                UnityEngine.Object.DestroyImmediate(pQuad.GetComponent<Collider>());
            }
        }

        // =========================================================================
        // 2. INTERIOR ARCHITECTURAL LINING & CEILING FIXTURES
        // =========================================================================

        private static void BuildArchitecturalLining(
            Transform root, Material plywoodMat, Material brickTurqMat, Material brickPinkMat,
            Material blackWainscotMat, Material creamWallMat, Material whitePlasticMat,
            Material sensorLedMat, Material warmBulbMat, Material coolFluoMat)
        {
            Transform g = CreateGroup("ArchitecturalLining", root);

            float lenX = Mathf.Abs(RearInnerWallX - (-12.02f)); // 13.58m
            float midX = 0.5f * (-12.02f + RearInnerWallX);      // -18.81m
            float innerW = NorthInnerZ - SouthInnerZ;            // 2.64m

            // Seamless varnished golden pine plywood ceiling liner (8mm below 3.00m structural roof shell)
            CreateBox("MM_Ceiling_PlywoodLiner", g,
                new Vector3(midX, 2.990f, CenterZ), new Vector3(lenX, 0.012f, innerW - 0.01f), plywoodMat);

            // SOUTH WALL (Left looking West, Z = -16.158m): glossy black wainscot + vibrant TURQUOISE brick
            CreateBox("MM_SouthWall_Wainscot", g,
                new Vector3(midX, 0.75f, SouthInnerZ + 0.014f), new Vector3(lenX, 1.10f, 0.016f), blackWainscotMat);
            CreateBox("MM_SouthWall_TurquoiseBrick", g,
                new Vector3(midX, 2.14f, SouthInnerZ + 0.014f), new Vector3(lenX, 1.68f, 0.016f), brickTurqMat);

            // NORTH WALL (Right looking West, Z = -13.544m): glossy black wainscot + vibrant ROSA MEXICANO brick
            CreateBox("MM_NorthWall_Wainscot", g,
                new Vector3(midX, 0.72f, NorthInnerZ - 0.014f), new Vector3(lenX, 1.04f, 0.016f), blackWainscotMat);
            // Stepped wainscot trim along Zones 3 & 4 (sits strictly above Y=1.24m -> zero Z-fighting!)
            CreateBox("MM_NorthWall_Wainscot_Raised", g,
                new Vector3(-23.80f, 1.39f, NorthInnerZ - 0.016f), new Vector3(3.56f, 0.30f, 0.014f), blackWainscotMat);
            CreateBox("MM_NorthWall_PinkBrick", g,
                new Vector3(midX, 2.115f, NorthInnerZ - 0.014f), new Vector3(lenX, 1.73f, 0.016f), brickPinkMat);

            // Rear West cream wall liner (X = -25.585m)
            CreateBox("MM_RearWall_Cream", g,
                new Vector3(RearInnerWallX + 0.014f, 1.60f, CenterZ), new Vector3(0.016f, 2.78f, innerW - 0.01f), creamWallMat);

            // White electrical outlets along the wood bar backsplash (South wall)
            float[] outletXs = new float[] { -16.20f, -18.00f, -19.80f };
            for (int i = 0; i < outletXs.Length; i++)
            {
                CreateBox($"MM_Outlet_{i}", g,
                    new Vector3(outletXs[i], 1.24f, SouthInnerZ + 0.028f), new Vector3(0.11f, 0.075f, 0.018f), whitePlasticMat);
            }

            // Ceiling fixtures matching Mar 2026 Photo 3: AC return grille, round smoke detector, white dome camera right above vitrine
            CreateBox("MM_Ceiling_AcGrille", g,
                new Vector3(-13.55f, 2.978f, -15.25f), new Vector3(0.46f, 0.018f, 0.46f), whitePlasticMat);
            for (int sl = -3; sl <= 3; sl++)
            {
                CreateBox($"MM_AcGrille_Slats_{sl}", g,
                    new Vector3(-13.55f + sl * 0.055f, 2.968f, -15.25f), new Vector3(0.018f, 0.008f, 0.38f), creamWallMat);
            }

            var smokeDet = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            smokeDet.name = "MM_SmokeDetector";
            smokeDet.transform.SetParent(g, false);
            smokeDet.transform.localPosition = new Vector3(-14.35f, 2.968f, -15.75f);
            smokeDet.transform.localScale = new Vector3(0.14f, 0.022f, 0.14f);
            SetMat(smokeDet, whitePlasticMat);
            UnityEngine.Object.DestroyImmediate(smokeDet.GetComponent<Collider>());

            var camDome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            camDome.name = "MM_SecurityCamera_Door";
            camDome.transform.SetParent(g, false);
            camDome.transform.localPosition = new Vector3(-12.35f, 2.92f, -14.78f);
            camDome.transform.localScale = new Vector3(0.11f, 0.08f, 0.11f);
            SetMat(camDome, whitePlasticMat);
            UnityEngine.Object.DestroyImmediate(camDome.GetComponent<Collider>());

            // Recessed circular LED ceiling downlights running down the corridor
            float[] downlightXs = new float[] { -13.10f, -15.20f, -17.50f, -19.80f, -22.20f, -23.40f };
            for (int d = 0; d < downlightXs.Length; d++)
            {
                var dl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                dl.name = $"MM_Downlight_{d}";
                dl.transform.SetParent(g, false);
                dl.transform.localPosition = new Vector3(downlightXs[d], 2.980f, -14.35f);
                dl.transform.localScale = new Vector3(0.16f, 0.006f, 0.16f);
                SetMat(dl, warmBulbMat);
                UnityEngine.Object.DestroyImmediate(dl.GetComponent<Collider>());
            }

            // Cool-white fluorescent bar in rear storage alcove (Zone 4)
            CreateBox("MM_Zone4_FluorescentFixture", g,
                new Vector3(-25.00f, 2.965f, CenterZ), new Vector3(0.14f, 0.032f, 1.30f), whitePlasticMat);
            CreateBox("MM_Zone4_FluorescentTube", g,
                new Vector3(-25.00f, 2.942f, CenterZ), new Vector3(0.06f, 0.018f, 1.20f), coolFluoMat);

            // Corner red-LED sensor/speaker above chalkboard mural (visible in Photo 2!)
            CreateBox("MM_ChalkboardCorner_Sensor", g,
                new Vector3(-15.72f, 2.86f, NorthInnerZ - 0.06f), new Vector3(0.16f, 0.12f, 0.10f), whitePlasticMat);
            CreateBox("MM_ChalkboardCorner_Led", g,
                new Vector3(-15.72f, 2.84f, NorthInnerZ - 0.115f), new Vector3(0.025f, 0.025f, 0.015f), sensorLedMat);
        }

        // =========================================================================
        // 3. ZONE 1 — FRONT BARISTA, VITRINE, MIRROR-STAINLESS POS COUNTER,
        //    ESPRESSO BACK-BAR & SPACIOUS FUTURE AI NPC BARISTA POCKET
        //    Customer walkway: Z = -14.54..-13.55m (0.99m clear!)
        //    Barista pocket behind counter: X = -12.20..-14.02m, Z = -16.15..-15.04m
        //    (1.82m long x 1.11m deep completely unobstructed!)
        // =========================================================================

        private static void BuildZone1BaristaCounter(
            Transform root, Material blackMetalMat, Material stainlessMat, Material mirrorSteelMat,
            Material aluminumMat, Material espressoRedMat, Material copperMat, Material vitrineGlassMat,
            Material warmWoodMat, Material laptopSilverMat, Material laptopScreenMat,
            Material whitePlasticMat, Material plantGreenMat, Material diamondMenuMat,
            Material cardboardMat, Material warmBulbMat, Material[] syrupMats)
        {
            Transform g = CreateGroup("Zone1_BaristaCounter", root);

            // Official verified standing anchor for future AI NPC barista behind counter (facing North +Z)
            var baristaAnchor = new GameObject("MexicoMagico_BaristaStation");
            baristaAnchor.transform.SetParent(g, false);
            baristaAnchor.transform.localPosition = new Vector3(-13.38f, FloorTopY, -15.52f);
            baristaAnchor.transform.localRotation = Quaternion.identity;

            // --- A. FRONT VITRINE BASE & TALL BLACK-FRAMED GLASS TOWER (X = -12.14..-12.74, Z = -15.04..-14.54) ---
            CreateBox("MM_Vitrine_Base", g,
                new Vector3(-12.44f, FloorTopY + 0.43f, -14.79f), new Vector3(0.60f, 0.86f, 0.50f), stainlessMat, keepCollider: true);

            // Tilted-diamond colorful café menu decals matching Photo 3 on East (+X) and North (+Z) faces
            var vDecalEast = GameObject.CreatePrimitive(PrimitiveType.Quad);
            vDecalEast.name = "MM_Vitrine_DiamondMenu_East";
            vDecalEast.transform.SetParent(g, false);
            vDecalEast.transform.localPosition = new Vector3(-12.135f, FloorTopY + 0.43f, -14.79f);
            vDecalEast.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            vDecalEast.transform.localScale = new Vector3(0.46f, 0.80f, 1.0f);
            SetMat(vDecalEast, diamondMenuMat);
            UnityEngine.Object.DestroyImmediate(vDecalEast.GetComponent<Collider>());

            var vDecalNorth = GameObject.CreatePrimitive(PrimitiveType.Quad);
            vDecalNorth.name = "MM_Vitrine_DiamondMenu_North";
            vDecalNorth.transform.SetParent(g, false);
            vDecalNorth.transform.localPosition = new Vector3(-12.44f, FloorTopY + 0.43f, -14.535f);
            vDecalNorth.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            vDecalNorth.transform.localScale = new Vector3(0.54f, 0.80f, 1.0f);
            SetMat(vDecalNorth, diamondMenuMat);
            UnityEngine.Object.DestroyImmediate(vDecalNorth.GetComponent<Collider>());

            // Black lower compressor housing + tall glass tower (Y = 1.06..2.02m)
            CreateBox("MM_Vitrine_CompressorBase", g,
                new Vector3(-12.44f, FloorTopY + 0.90f, -14.79f), new Vector3(0.58f, 0.08f, 0.48f), blackMetalMat);
            CreateBox("MM_Vitrine_GlassCase", g,
                new Vector3(-12.44f, FloorTopY + 1.38f, -14.79f), new Vector3(0.56f, 0.88f, 0.46f), vitrineGlassMat, keepCollider: true);

            float[] vpx = new float[] { -12.71f, -12.17f };
            float[] vpz = new float[] { -15.01f, -14.57f };
            foreach (float x in vpx)
                foreach (float z in vpz)
                    CreateBox($"MM_Vitrine_Post_{x:F2}_{z:F2}", g, new Vector3(x, FloorTopY + 1.38f, z), new Vector3(0.032f, 0.92f, 0.032f), blackMetalMat);
            CreateBox("MM_Vitrine_TopCap", g, new Vector3(-12.44f, FloorTopY + 1.83f, -14.79f), new Vector3(0.60f, 0.045f, 0.50f), blackMetalMat);

            for (int sh = 0; sh < 3; sh++)
            {
                float sy = FloorTopY + 1.12f + sh * 0.25f;
                CreateBox($"MM_Vitrine_Shelf_{sh}", g, new Vector3(-12.44f, sy, -14.79f), new Vector3(0.50f, 0.015f, 0.40f), aluminumMat);
                for (int c = 0; c < 4; c++)
                {
                    var can = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    can.name = $"MM_Vitrine_Drink_{sh}_{c}";
                    can.transform.SetParent(g, false);
                    can.transform.localPosition = new Vector3(-12.60f + c * 0.105f, sy + 0.068f, -14.79f + (c % 2 == 0 ? -0.08f : 0.08f));
                    can.transform.localScale = sh == 2 ? new Vector3(0.046f, 0.088f, 0.046f) : new Vector3(0.054f, 0.058f, 0.054f);
                    SetMat(can, sh == 1 ? espressoRedMat : (sh == 2 ? vitrineGlassMat : syrupMats[c % syrupMats.Length]));
                    UnityEngine.Object.DestroyImmediate(can.GetComponent<Collider>());
                }
            }

            // Small brass/copper café de olla pot right beside the vitrine junction
            var pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pot.name = "MM_CafeDeOlla_CopperPot";
            pot.transform.SetParent(g, false);
            pot.transform.localPosition = new Vector3(-12.80f, FloorTopY + 0.96f, -14.68f);
            pot.transform.localScale = new Vector3(0.16f, 0.075f, 0.16f);
            SetMat(pot, copperMat);
            UnityEngine.Object.DestroyImmediate(pot.GetComponent<Collider>());

            // --- B. POLISHED MIRROR-STAINLESS POS COUNTER (X = -12.74..-14.16, 1.42m long, Z = -15.04..-14.54) ---
            CreateBox("MM_PosCounter_Body", g,
                new Vector3(-13.45f, FloorTopY + 0.44f, -14.79f), new Vector3(1.42f, 0.88f, 0.50f), stainlessMat, keepCollider: true);
            CreateBox("MM_PosCounter_Top", g,
                new Vector3(-13.45f, FloorTopY + 0.89f, -14.79f), new Vector3(1.44f, 0.036f, 0.54f), mirrorSteelMat);
            // Dark recessed toe-kick strip
            CreateBox("MM_PosCounter_ToeKick", g,
                new Vector3(-13.45f, FloorTopY + 0.04f, -14.56f), new Vector3(1.38f, 0.08f, 0.06f), blackMetalMat);
            // Framed recessed mirror-steel panel on North aisle face (Photo 3 signature detail!)
            CreateBox("MM_PosCounter_MirrorTrim", g,
                new Vector3(-13.40f, FloorTopY + 0.46f, -14.535f), new Vector3(1.12f, 0.66f, 0.018f), aluminumMat);
            CreateBox("MM_PosCounter_MirrorPanel", g,
                new Vector3(-13.40f, FloorTopY + 0.46f, -14.525f), new Vector3(1.04f, 0.58f, 0.012f), mirrorSteelMat);
            // Open lower service niche illusion & subtle black cable conduits on West end (X = -14.16)
            CreateBox("MM_PosCounter_WestNiche", g,
                new Vector3(-14.165f, FloorTopY + 0.30f, -14.79f), new Vector3(0.02f, 0.42f, 0.36f), blackMetalMat);
            CreateBox("MM_PosCounter_CableA", g,
                new Vector3(-14.168f, FloorTopY + 0.58f, -14.66f), new Vector3(0.018f, 0.62f, 0.018f), blackMetalMat);
            CreateBox("MM_PosCounter_CableB", g,
                new Vector3(-14.168f, FloorTopY + 0.55f, -14.70f), new Vector3(0.016f, 0.56f, 0.016f), blackMetalMat);

            // Compact black card terminal near East end
            CreateBox("MM_CardTerminal", g,
                new Vector3(-12.98f, FloorTopY + 0.935f, -14.74f), new Vector3(0.09f, 0.055f, 0.14f), blackMetalMat);

            // Heavy matte-black cash drawer + open silver HP-style POS laptop facing SOUTH (-Z) toward barista!
            // Silver outer back lid faces NORTH (+Z) toward customers in the aisle, matching Photo 3!
            CreateBox("MM_CashDrawer", g,
                new Vector3(-13.42f, FloorTopY + 0.965f, -14.78f), new Vector3(0.42f, 0.11f, 0.38f), blackMetalMat);
            CreateBox("MM_Laptop_Base", g,
                new Vector3(-13.42f, FloorTopY + 1.03f, -14.78f), new Vector3(0.34f, 0.018f, 0.23f), laptopSilverMat);
            var lapLid = CreateBox("MM_Laptop_Lid", g,
                new Vector3(-13.42f, FloorTopY + 1.14f, -14.68f), new Vector3(0.34f, 0.22f, 0.014f), laptopSilverMat);
            lapLid.transform.localRotation = Quaternion.Euler(14f, 0f, 0f); // Tilts slightly toward +Z so silver back faces customers
            var lapScr = CreateBox("MM_Laptop_Screen", lapLid.transform,
                new Vector3(0f, 0f, -0.56f), new Vector3(0.90f, 0.84f, 0.18f), laptopScreenMat); // Faces -Z (barista!)
            lapScr.transform.localRotation = Quaternion.identity;

            // --- C. BACK-BAR ESPRESSO STATION (X = -14.04..-15.36, Z = -16.14..-15.58, staggered West of barista spot!) ---
            CreateBox("MM_BackBar_Col", g,
                new Vector3(-14.70f, FloorTopY + 0.38f, -15.86f), new Vector3(1.32f, 0.76f, 0.56f), blackMetalMat, keepCollider: true);
            UnityEngine.Object.DestroyImmediate(g.Find("MM_BackBar_Col").GetComponent<MeshRenderer>());
            // Open-frame dark steel under-counter table + lower shelf
            float[] bbX = new float[] { -15.32f, -14.08f };
            float[] bbZ = new float[] { -16.10f, -15.62f };
            foreach (float x in bbX)
                foreach (float z in bbZ)
                    CreateBox($"MM_BackBar_Leg_{x:F2}_{z:F2}", g, new Vector3(x, FloorTopY + 0.38f, z), new Vector3(0.045f, 0.76f, 0.045f), blackMetalMat);
            CreateBox("MM_BackBar_LowerShelf", g,
                new Vector3(-14.70f, FloorTopY + 0.18f, -15.86f), new Vector3(1.26f, 0.03f, 0.50f), blackMetalMat);
            CreateBox("MM_BackBar_LowerJug0", g, new Vector3(-14.95f, FloorTopY + 0.32f, -15.86f), new Vector3(0.18f, 0.24f, 0.18f), whitePlasticMat);
            CreateBox("MM_BackBar_LowerJug1", g, new Vector3(-14.48f, FloorTopY + 0.29f, -15.84f), new Vector3(0.22f, 0.18f, 0.22f), cardboardMat);
            CreateBox("MM_BackBar_Top", g,
                new Vector3(-14.70f, FloorTopY + 0.775f, -15.86f), new Vector3(1.34f, 0.04f, 0.56f), stainlessMat);

            // Upgraded Commercial 2-Group Red & Chrome Espresso Machine
            float emX = -14.68f;
            float emBaseY = FloorTopY + 0.80f;
            CreateBox("MM_Espresso_Body", g, new Vector3(emX, emBaseY + 0.22f, -15.90f), new Vector3(0.70f, 0.44f, 0.40f), espressoRedMat);
            CreateBox("MM_Espresso_FrontFace", g, new Vector3(emX, emBaseY + 0.21f, -15.69f), new Vector3(0.66f, 0.34f, 0.04f), mirrorSteelMat);
            CreateBox("MM_Espresso_DripTray", g, new Vector3(emX, emBaseY + 0.04f, -15.60f), new Vector3(0.68f, 0.06f, 0.16f), aluminumMat);
            CreateBox("MM_Espresso_CupRail", g, new Vector3(emX, emBaseY + 0.48f, -15.90f), new Vector3(0.66f, 0.02f, 0.36f), aluminumMat);

            // 2 Chrome group heads + protruding black portafilter handles + 2 angled steam wands
            float[] grpOffsets = new float[] { -0.17f, 0.17f };
            for (int gi = 0; gi < grpOffsets.Length; gi++)
            {
                float gx = emX + grpOffsets[gi];
                var grp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                grp.name = $"MM_Espresso_GroupHead_{gi}";
                grp.transform.SetParent(g, false);
                grp.transform.localPosition = new Vector3(gx, emBaseY + 0.20f, -15.64f);
                grp.transform.localScale = new Vector3(0.085f, 0.055f, 0.085f);
                SetMat(grp, mirrorSteelMat);
                UnityEngine.Object.DestroyImmediate(grp.GetComponent<Collider>());

                var pf = CreateBox($"MM_Espresso_Portafilter_{gi}", g,
                    new Vector3(gx, emBaseY + 0.155f, -15.54f), new Vector3(0.032f, 0.028f, 0.16f), blackMetalMat);
                pf.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            }
            float[] wandOffsets = new float[] { -0.30f, 0.30f };
            for (int wi = 0; wi < wandOffsets.Length; wi++)
            {
                var wand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wand.name = $"MM_Espresso_SteamWand_{wi}";
                wand.transform.SetParent(g, false);
                wand.transform.localPosition = new Vector3(emX + wandOffsets[wi], emBaseY + 0.16f, -15.61f);
                wand.transform.localRotation = Quaternion.Euler(18f, 0f, wi == 0 ? 14f : -14f);
                wand.transform.localScale = new Vector3(0.014f, 0.12f, 0.014f);
                SetMat(wand, aluminumMat);
                UnityEngine.Object.DestroyImmediate(wand.GetComponent<Collider>());
            }

            // Stacked ceramic cups on top warmer
            for (int cu = 0; cu < 4; cu++)
            {
                var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cup.name = $"MM_Espresso_Cup_{cu}";
                cup.transform.SetParent(g, false);
                cup.transform.localPosition = new Vector3(emX - 0.21f + cu * 0.14f, emBaseY + 0.50f, -15.90f);
                cup.transform.localScale = new Vector3(0.075f, 0.042f, 0.075f);
                SetMat(cup, cu % 2 == 0 ? whitePlasticMat : espressoRedMat);
                UnityEngine.Object.DestroyImmediate(cup.GetComponent<Collider>());
            }

            // Coffee grinder & lush green potted plant on corner of espresso bench (Photo 3!)
            CreateBox("MM_CoffeeGrinder_Base", g, new Vector3(-14.20f, emBaseY + 0.14f, -15.90f), new Vector3(0.18f, 0.28f, 0.22f), blackMetalMat);
            var hopper = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hopper.name = "MM_CoffeeGrinder_Hopper";
            hopper.transform.SetParent(g, false);
            hopper.transform.localPosition = new Vector3(-14.20f, emBaseY + 0.36f, -15.90f);
            hopper.transform.localScale = new Vector3(0.16f, 0.10f, 0.16f);
            SetMat(hopper, vitrineGlassMat);
            UnityEngine.Object.DestroyImmediate(hopper.GetComponent<Collider>());

            CreateSmallPottedPlant(g, "MM_Counter_Plant", new Vector3(-14.15f, emBaseY, -15.65f), whitePlasticMat, plantGreenMat);

            // --- D. BLACK STEEL-FRAMED INDUSTRIAL DOUBLE FLOATING SHELVES (X = -14.08..-15.42, Photo 3!) ---
            float[] shelfYs = new float[] { 1.66f, 2.08f };
            CreateBox("MM_BackBar_FrameBracket_E", g, new Vector3(-14.08f, 2.02f, -15.99f), new Vector3(0.036f, 0.78f, 0.26f), blackMetalMat);
            CreateBox("MM_BackBar_FrameBracket_W", g, new Vector3(-15.42f, 2.02f, -15.99f), new Vector3(0.036f, 0.78f, 0.26f), blackMetalMat);

            for (int s = 0; s < shelfYs.Length; s++)
            {
                CreateBox($"MM_BackBar_Shelf_{s}", g,
                    new Vector3(-14.75f, shelfYs[s], -15.99f), new Vector3(1.36f, 0.032f, 0.26f), blackMetalMat);
                if (s == 0)
                {
                    for (int b = 0; b < 9; b++)
                    {
                        float bx = -15.29f + b * 0.135f;
                        var bottle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        bottle.name = $"MM_SyrupBottle_{b}";
                        bottle.transform.SetParent(g, false);
                        bottle.transform.localPosition = new Vector3(bx, shelfYs[s] + 0.15f, -15.99f);
                        bottle.transform.localScale = new Vector3(0.062f, 0.135f, 0.062f);
                        SetMat(bottle, b % 3 == 0 ? vitrineGlassMat : syrupMats[b % syrupMats.Length]);
                        UnityEngine.Object.DestroyImmediate(bottle.GetComponent<Collider>());

                        var neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        neck.name = $"MM_SyrupPump_{b}";
                        neck.transform.SetParent(g, false);
                        neck.transform.localPosition = new Vector3(bx, shelfYs[s] + 0.30f, -15.99f);
                        neck.transform.localScale = new Vector3(0.020f, 0.045f, 0.020f);
                        SetMat(neck, b % 2 == 0 ? whitePlasticMat : blackMetalMat);
                        UnityEngine.Object.DestroyImmediate(neck.GetComponent<Collider>());
                    }
                }
                else
                {
                    for (int k = 0; k < 5; k++)
                    {
                        CreateBox($"MM_CoffeeBag_{k}", g,
                            new Vector3(-15.25f + k * 0.25f, shelfYs[s] + 0.145f, -15.99f),
                            new Vector3(0.15f, 0.26f, 0.12f), cardboardMat);
                    }
                }
            }

            // Compact black wall chalkboard/menu sign tucked near front-south window
            CreateBox("MM_FrontWindow_MenuSign", g,
                new Vector3(-12.60f, 2.04f, -16.10f), new Vector3(0.68f, 0.44f, 0.032f), blackMetalMat);

            // 2 Black Wire-Cage Edison Pendant Lamps over Zone 1 (Photo 3!)
            CreateCagePendantLamp(g, "MM_Pendant_Z1_0", new Vector3(-13.25f, 2.34f, -15.20f), blackMetalMat, warmBulbMat);
            CreateCagePendantLamp(g, "MM_Pendant_Z1_1", new Vector3(-14.50f, 2.34f, -15.20f), blackMetalMat, warmBulbMat);
        }

        // =========================================================================
        // 4. ZONE 2 — TURQUOISE & ROSA MEXICANO SEATING GALLERY
        //    Unified bar + stools collider keeps Z >= -15.20m -> 1.65m clear aisle!
        // =========================================================================

        private static void BuildZone2SeatingGallery(
            Transform root, Material warmWoodBarMat, Material blackMetalMat,
            Material pinkShelfMat, Material whitePlasticMat, Material chalkboardMat,
            Material plantGreenMat, Material leafBrightMat, Material sensorLedMat,
            Material warmBulbMat, Material[] skullMats)
        {
            Transform g = CreateGroup("Zone2_SeatingGallery", root);

            // Unified invisible collider covering bar + tucked stools cleanly (leaves Z = -15.20..-13.55 completely open!)
            GameObject unifiedCol = new GameObject("MM_Zone2_BarAndStools_Collider");
            unifiedCol.transform.SetParent(g, false);
            unifiedCol.transform.localPosition = new Vector3(-18.25f, FloorTopY + 0.56f, -15.675f);
            var bc = unifiedCol.AddComponent<BoxCollider>();
            bc.size = new Vector3(5.36f, 1.12f, 0.95f); // X = -20.93..-15.57, Z = -16.15..-15.20

            // Natural varnished wood bar counter (5.30m long, slab + solid vertical East leg panel matching Photo 3!)
            CreateBox("MM_WoodBar_Slab", g,
                new Vector3(-18.25f, FloorTopY + 0.88f, -15.90f), new Vector3(5.30f, 0.08f, 0.50f), warmWoodBarMat);
            CreateBox("MM_WoodBar_EastLeg", g,
                new Vector3(-15.64f, FloorTopY + 0.44f, -15.90f), new Vector3(0.08f, 0.88f, 0.48f), warmWoodBarMat);
            CreateBox("MM_WoodBar_WestLeg", g,
                new Vector3(-20.86f, FloorTopY + 0.44f, -15.90f), new Vector3(0.08f, 0.88f, 0.48f), warmWoodBarMat);
            CreateBox("MM_WoodBar_MidSupport", g,
                new Vector3(-18.25f, FloorTopY + 0.44f, -16.08f), new Vector3(5.20f, 0.88f, 0.04f), blackMetalMat);

            // Countertop condiments (sugar shakers, napkin holders, menus, decorative skull mugs)
            float[] propXs = new float[] { -16.30f, -17.90f, -19.50f };
            for (int p = 0; p < propXs.Length; p++)
            {
                var sugar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                sugar.name = $"MM_SugarShaker_{p}";
                sugar.transform.SetParent(g, false);
                sugar.transform.localPosition = new Vector3(propXs[p], FloorTopY + 0.98f, -15.95f);
                sugar.transform.localScale = new Vector3(0.065f, 0.06f, 0.065f);
                SetMat(sugar, whitePlasticMat);
                UnityEngine.Object.DestroyImmediate(sugar.GetComponent<Collider>());

                CreateBox($"MM_NapkinHolder_{p}", g,
                    new Vector3(propXs[p] + 0.24f, FloorTopY + 0.97f, -15.92f), new Vector3(0.11f, 0.10f, 0.08f), blackMetalMat);
                CreateBox($"MM_MenuBook_{p}", g,
                    new Vector3(propXs[p] - 0.22f, FloorTopY + 0.928f, -15.86f), new Vector3(0.18f, 0.016f, 0.22f), blackMetalMat);
            }
            CreateDecorativeSkull(g, "MM_Bar_SkullMug_0", new Vector3(-17.10f, FloorTopY + 0.92f, -15.95f), skullMats[0], blackMetalMat, 0.82f);
            CreateDecorativeSkull(g, "MM_Bar_SkullMug_1", new Vector3(-20.15f, FloorTopY + 0.92f, -15.95f), skullMats[1], blackMetalMat, 0.82f);

            // 6 Black Industrial Tolix-Style Metal Barstools tucked cleanly in front of the bar
            float[] stoolXs = new float[] { -16.10f, -16.95f, -17.80f, -18.65f, -19.50f, -20.35f };
            for (int i = 0; i < stoolXs.Length; i++)
            {
                CreateBarstool(g, $"MM_Barstool_{i}", new Vector3(stoolXs[i], FloorTopY, -15.45f), blackMetalMat);
            }

            // 16 Staggered Alternating Hot-Pink & Black Floating Wall Shelves on Turquoise Brick Wall
            // Displaying 10 colorful Day-of-the-Dead sugar skulls (calaveritas) & 6 potted succulents/plants!
            float[] shelfXs = new float[]
            {
                -15.85f, -16.50f, -17.15f, -17.80f, -18.45f, -19.10f, -19.75f, -20.40f,
                -16.18f, -16.82f, -17.48f, -18.12f, -18.78f, -19.42f, -20.08f, -20.70f
            };
            float[] shelfHeights = new float[]
            {
                1.56f, 1.98f, 1.50f, 2.12f, 1.62f, 2.02f, 1.52f, 2.06f,
                2.44f, 1.66f, 2.48f, 1.72f, 2.42f, 1.60f, 2.50f, 1.78f
            };
            for (int i = 0; i < shelfXs.Length; i++)
            {
                Material shMat = (i % 2 == 0) ? pinkShelfMat : blackMetalMat;
                CreateBox($"MM_GalleryShelf_{i}", g,
                    new Vector3(shelfXs[i], shelfHeights[i], SouthInnerZ + 0.13f),
                    new Vector3(0.36f, 0.032f, 0.24f), shMat);

                bool isPlant = (i % 3 == 2); // 5-6 plants, 10-11 sugar skulls!
                if (isPlant)
                {
                    CreateSmallPottedPlant(g, $"MM_GalleryPlant_{i}",
                        new Vector3(shelfXs[i], shelfHeights[i] + 0.016f, SouthInnerZ + 0.13f),
                        i % 2 == 0 ? whitePlasticMat : blackMetalMat,
                        i % 4 == 0 ? leafBrightMat : plantGreenMat);
                }
                else
                {
                    CreateDecorativeSkull(g, $"MM_GallerySkull_{i}",
                        new Vector3(shelfXs[i], shelfHeights[i] + 0.016f, SouthInnerZ + 0.13f),
                        skullMats[i % skullMats.Length], blackMetalMat, 1.0f);
                }
            }

            // 3 Black Wire-Cage Edison Pendant Lamps hanging cleanly above the seating bar (clear of floating shelves)
            CreateCagePendantLamp(g, "MM_Pendant_Z2_0", new Vector3(-16.65f, 2.28f, -15.18f), blackMetalMat, warmBulbMat);
            CreateCagePendantLamp(g, "MM_Pendant_Z2_1", new Vector3(-18.40f, 2.28f, -15.18f), blackMetalMat, warmBulbMat);
            CreateCagePendantLamp(g, "MM_Pendant_Z2_2", new Vector3(-20.15f, 2.28f, -15.18f), blackMetalMat, warmBulbMat);

            // Giant Framed Chalkboard Mural on North Rosa Mexicano Wall (5.20m x 1.38m, exact 3.76:1 aspect ratio!)
            float cbMidX = -18.25f;
            float cbMidY = 2.07f;
            float cbW = 5.20f;
            float cbH = 1.38f;
            float cbZ = NorthInnerZ - 0.036f;

            var cbQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            cbQuad.name = "MM_Chalkboard_MuralFace";
            cbQuad.transform.SetParent(g, false);
            cbQuad.transform.localPosition = new Vector3(cbMidX, cbMidY, cbZ - 0.004f);
            cbQuad.transform.localRotation = Quaternion.identity; // Faces -Z (into room toward bar & walkway), reads L->R!
            cbQuad.transform.localScale = new Vector3(cbW, cbH, 1.0f);
            SetMat(cbQuad, chalkboardMat);
            UnityEngine.Object.DestroyImmediate(cbQuad.GetComponent<Collider>());

            // Black wood perimeter frame
            CreateBox("MM_Chalkboard_FrameTop", g, new Vector3(cbMidX, cbMidY + cbH * 0.5f + 0.03f, cbZ), new Vector3(cbW + 0.12f, 0.06f, 0.045f), blackMetalMat);
            CreateBox("MM_Chalkboard_FrameBot", g, new Vector3(cbMidX, cbMidY - cbH * 0.5f - 0.03f, cbZ), new Vector3(cbW + 0.12f, 0.06f, 0.045f), blackMetalMat);
            CreateBox("MM_Chalkboard_FrameE", g, new Vector3(cbMidX + cbW * 0.5f + 0.03f, cbMidY, cbZ), new Vector3(0.06f, cbH + 0.12f, 0.045f), blackMetalMat);
            CreateBox("MM_Chalkboard_FrameW", g, new Vector3(cbMidX - cbW * 0.5f - 0.03f, cbMidY, cbZ), new Vector3(0.06f, cbH + 0.12f, 0.045f), blackMetalMat);
        }

        // =========================================================================
        // 5. ZONE 3 — 3-STEP TILED STAIRCASE & RAISED MID-REAR PREP STATION
        // =========================================================================

        private static void BuildZone3StairsAndPrep(
            Transform root, Material stepTileMat, Material platformTileMat, Material aluminumMat, Material stainlessMat,
            Material blackMetalMat, Material warmWoodMat, Material breadGoldMat,
            Material crateBlueMat, Material whitePlasticMat, Material cardboardMat)
        {
            Transform g = CreateGroup("Zone3_StairsAndPrep", root);
            float innerW = NorthInnerZ - SouthInnerZ; // 2.64m

            // 3 ceramic-tiled steps (0.28m tread × 0.15m rise -> Y = 0.35, 0.50, 0.65)
            for (int st = 0; st < 3; st++)
            {
                float topY = FloorTopY + (st + 1) * 0.15f;
                float h = topY - FloorTopY;
                float xCenter = -21.34f - st * 0.28f;
                CreateBox($"MM_Zone3_Step_{st}", g,
                    new Vector3(xCenter, FloorTopY + h * 0.5f, CenterZ),
                    new Vector3(0.28f, h, innerW - 0.01f), stepTileMat, keepCollider: true);
                CreateBox($"MM_Zone3_StepNosing_{st}", g,
                    new Vector3(xCenter + 0.135f, topY + 0.004f, CenterZ),
                    new Vector3(0.024f, 0.008f, innerW - 0.01f), aluminumMat);
            }

            // Raised mid-rear platform (X = -22.04..-24.10, top Y = 0.65m)
            float platTopY = 0.65f;
            CreateBox("MM_Zone3_RaisedPlatform", g,
                new Vector3(-23.07f, FloorTopY + (platTopY - FloorTopY) * 0.5f, CenterZ),
                new Vector3(2.06f, platTopY - FloorTopY, innerW - 0.01f), platformTileMat, keepCollider: true);

            // Stainless rolling bakery/prep rack with bagged Pan de Muerto (South/left side, Z = -16.10..-15.16 -> 1.63m clear North walkway!)
            float rX = -22.52f;
            float rZ = -15.64f;
            CreateBox("MM_RollingRack_Col", g, new Vector3(rX, platTopY + 0.52f, rZ), new Vector3(0.62f, 1.04f, 0.72f), stainlessMat, keepCollider: true);
            UnityEngine.Object.DestroyImmediate(g.Find("MM_RollingRack_Col").GetComponent<MeshRenderer>());
            float[] rxp = new float[] { rX - 0.28f, rX + 0.28f };
            float[] rzp = new float[] { rZ - 0.32f, rZ + 0.32f };
            foreach (float x in rxp)
                foreach (float z in rzp)
                    CreateBox($"MM_RackPost_{x:F2}_{z:F2}", g, new Vector3(x, platTopY + 0.52f, z), new Vector3(0.03f, 1.04f, 0.03f), stainlessMat);
            for (int sh = 0; sh < 3; sh++)
            {
                float sy = platTopY + 0.24f + sh * 0.36f;
                CreateBox($"MM_RackShelf_{sh}", g, new Vector3(rX, sy, rZ), new Vector3(0.60f, 0.025f, 0.68f), stainlessMat);
                if (sh == 1)
                {
                    for (int b = 0; b < 3; b++)
                    {
                        var pan = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        pan.name = $"MM_PanDeMuerto_{b}";
                        pan.transform.SetParent(g, false);
                        pan.transform.localPosition = new Vector3(rX - 0.14f + b * 0.15f, sy + 0.075f, rZ - 0.12f);
                        pan.transform.localScale = new Vector3(0.14f, 0.09f, 0.14f);
                        SetMat(pan, breadGoldMat);
                        UnityEngine.Object.DestroyImmediate(pan.GetComponent<Collider>());
                    }
                    CreateBox("MM_Rack_Crate", g, new Vector3(rX, sy + 0.12f, rZ + 0.16f), new Vector3(0.40f, 0.20f, 0.26f), crateBlueMat);
                }
                else if (sh == 0)
                {
                    CreateBox("MM_Rack_Tub", g, new Vector3(rX, sy + 0.11f, rZ), new Vector3(0.44f, 0.18f, 0.44f), whitePlasticMat);
                }
                else
                {
                    CreateBox("MM_Rack_TopMixer", g, new Vector3(rX, sy + 0.16f, rZ - 0.08f), new Vector3(0.32f, 0.30f, 0.32f), stainlessMat);
                }
            }

            // Black cylindrical trash bin right beside the steps
            var bin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bin.name = "MM_Zone3_TrashBin";
            bin.transform.SetParent(g, false);
            bin.transform.localPosition = new Vector3(-23.06f, platTopY + 0.26f, -15.32f);
            bin.transform.localScale = new Vector3(0.30f, 0.26f, 0.30f);
            SetMat(bin, blackMetalMat);

            // Chrome beverage/crepe prep counter further west (X = -23.15..-24.04, Z = -16.12..-15.48)
            CreateBox("MM_Zone3_PrepCounter", g,
                new Vector3(-23.60f, platTopY + 0.44f, -15.80f), new Vector3(0.88f, 0.88f, 0.62f), stainlessMat, keepCollider: true);
            CreateBox("MM_Zone3_PrepShelf1", g,
                new Vector3(-23.60f, platTopY + 1.48f, -15.98f), new Vector3(0.88f, 0.03f, 0.28f), warmWoodMat);
            CreateBox("MM_Zone3_PrepShelf2", g,
                new Vector3(-23.60f, platTopY + 1.88f, -15.98f), new Vector3(0.88f, 0.03f, 0.28f), warmWoodMat);
            for (int j = 0; j < 4; j++)
            {
                CreateBox($"MM_Zone3_SupplyBox_{j}", g,
                    new Vector3(-23.90f + j * 0.20f, platTopY + 1.60f, -15.98f), new Vector3(0.14f, 0.20f, 0.16f),
                    j % 2 == 0 ? cardboardMat : whitePlasticMat);
            }
        }

        // =========================================================================
        // 6. ZONE 4 — REAR 2-STEP RISE, PARTITION WALL, FROSTED-GLASS BACK
        //    KITCHEN/STORAGE DOOR & COOL-LIT BACK-OF-HOUSE ALCOVE
        // =========================================================================

        private static void BuildZone4RearStorageAlcove(
            Transform root, Material stepTileMat, Material alcoveTileMat, Material aluminumMat, Material stainlessMat,
            Material blackMetalMat, Material creamWallMat, Material warmWoodMat, Material frostedGlassMat,
            Material cardboardMat, Material crateBlueMat, Material whitePlasticMat, Material coolFluoMat)
        {
            Transform g = CreateGroup("Zone4_RearStorageAlcove", root);
            float innerW = NorthInnerZ - SouthInnerZ; // 2.64m

            // 2 tiled steps (X = -24.10..-24.62 -> Y = 0.80, 0.95)
            for (int st = 0; st < 2; st++)
            {
                float topY = 0.65f + (st + 1) * 0.15f;
                float h = topY - FloorTopY;
                float xCenter = -24.23f - st * 0.26f;
                CreateBox($"MM_Zone4_Step_{st}", g,
                    new Vector3(xCenter, FloorTopY + h * 0.5f, CenterZ),
                    new Vector3(0.26f, h, innerW - 0.01f), stepTileMat, keepCollider: true);
                CreateBox($"MM_Zone4_StepNosing_{st}", g,
                    new Vector3(xCenter + 0.125f, topY + 0.004f, CenterZ),
                    new Vector3(0.024f, 0.008f, innerW - 0.01f), aluminumMat);
            }

            // Raised alcove floor (X = -24.62..-25.60, top Y = 0.95m)
            float alcoveY = 0.95f;
            CreateBox("MM_Zone4_AlcoveFloor", g,
                new Vector3(-25.11f, FloorTopY + (alcoveY - FloorTopY) * 0.5f, CenterZ),
                new Vector3(0.98f, alcoveY - FloorTopY, innerW - 0.01f), alcoveTileMat, keepCollider: true);

            // --- REAR PARTITION WALL AT X = -24.64m (matches Aug 2018 & Oct 2026 photos!) ---
            float partX = -24.64f;
            // Left/South solid wall (Z = -16.17..-14.56m, width 1.61m, Y = 0.95..3.00m)
            CreateBox("MM_RearPartition_SouthWall", g,
                new Vector3(partX, 1.975f, -15.365f), new Vector3(0.09f, 2.05f, 1.61f), creamWallMat, keepCollider: true);

            // 3 warm wooden kitchen shelves on East face of partition wall (matching Oct 2026!)
            for (int ks = 0; ks < 3; ks++)
            {
                float ksy = alcoveY + 0.72f + ks * 0.36f;
                CreateBox($"MM_RearPartition_Shelf_{ks}", g,
                    new Vector3(partX + 0.14f, ksy, -15.32f), new Vector3(0.22f, 0.03f, 1.18f), warmWoodMat);
                for (int j = 0; j < 4; j++)
                {
                    CreateBox($"MM_RearKitchenJar_{ks}_{j}", g,
                        new Vector3(partX + 0.14f, ksy + 0.10f, -15.72f + j * 0.27f),
                        new Vector3(0.11f, 0.17f, 0.11f),
                        (ks + j) % 3 == 0 ? whitePlasticMat : ((ks + j) % 3 == 1 ? cardboardMat : crateBlueMat));
                }
            }

            // Right/North framed doorway (Z = -14.56..-13.56m, width 1.00m, Y = 0.95..2.92m)
            CreateBox("MM_BackKitchenDoor_Header", g,
                new Vector3(partX, 2.96f, -14.06f), new Vector3(0.09f, 0.08f, 1.00f), creamWallMat, keepCollider: true);
            CreateBox("MM_BackKitchenDoor_Frame_S", g,
                new Vector3(partX, 1.935f, -14.54f), new Vector3(0.10f, 1.97f, 0.05f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_Frame_N", g,
                new Vector3(partX, 1.935f, -13.58f), new Vector3(0.10f, 1.97f, 0.05f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_Frame_Top", g,
                new Vector3(partX, 2.90f, -14.06f), new Vector3(0.10f, 0.05f, 1.00f), blackMetalMat);

            // Closed Translucent Frosted-Glass Back Kitchen/Storage Door Leaf
            Transform dLeaf = CreateGroup("MM_BackKitchenDoor_Leaf", g);
            dLeaf.localPosition = new Vector3(partX, alcoveY, -14.06f);
            CreateBox("MM_BackKitchenDoor_StileS", dLeaf, new Vector3(0f, 0.96f, -0.42f), new Vector3(0.045f, 1.92f, 0.06f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_StileN", dLeaf, new Vector3(0f, 0.96f, 0.42f), new Vector3(0.045f, 1.92f, 0.06f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_TopRail", dLeaf, new Vector3(0f, 1.88f, 0f), new Vector3(0.045f, 0.08f, 0.90f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_BotRail", dLeaf, new Vector3(0f, 0.08f, 0f), new Vector3(0.045f, 0.14f, 0.90f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_FrostedGlass", dLeaf, new Vector3(0f, 0.98f, 0f), new Vector3(0.022f, 1.72f, 0.78f), frostedGlassMat, keepCollider: true);
            CreateBox("MM_BackKitchenDoor_Handle", dLeaf, new Vector3(0.05f, 0.92f, -0.34f), new Vector3(0.04f, 0.03f, 0.12f), aluminumMat);

            // Steel wire storage rack behind frosted glass against rear West wall (X = -25.38)
            float rkX = -25.38f;
            CreateBox("MM_StorageRack_Col", g, new Vector3(rkX, alcoveY + 0.85f, CenterZ), new Vector3(0.38f, 1.70f, 2.24f), stainlessMat, keepCollider: true);
            UnityEngine.Object.DestroyImmediate(g.Find("MM_StorageRack_Col").GetComponent<MeshRenderer>());
            float[] postsZ = new float[] { CenterZ - 1.08f, CenterZ - 0.36f, CenterZ + 0.36f, CenterZ + 1.08f };
            foreach (float pz in postsZ)
            {
                CreateBox($"MM_StorePost_F_{pz:F2}", g, new Vector3(rkX + 0.17f, alcoveY + 0.85f, pz), new Vector3(0.025f, 1.70f, 0.025f), stainlessMat);
                CreateBox($"MM_StorePost_B_{pz:F2}", g, new Vector3(rkX - 0.17f, alcoveY + 0.85f, pz), new Vector3(0.025f, 1.70f, 0.025f), stainlessMat);
            }
            for (int sh = 0; sh < 4; sh++)
            {
                float sy = alcoveY + 0.18f + sh * 0.44f;
                CreateBox($"MM_StoreShelf_{sh}", g, new Vector3(rkX, sy, CenterZ), new Vector3(0.36f, 0.022f, 2.20f), stainlessMat);
                for (int b = 0; b < 4; b++)
                {
                    float bz = CenterZ - 0.78f + b * 0.52f;
                    Material bMat = (sh + b) % 3 == 0 ? cardboardMat : ((sh + b) % 3 == 1 ? crateBlueMat : whitePlasticMat);
                    CreateBox($"MM_StoreBox_{sh}_{b}", g, new Vector3(rkX, sy + 0.15f, bz), new Vector3(0.28f, 0.26f, 0.34f), bMat);
                }
            }
        }

        // =========================================================================
        // 7. INTERIOR LIGHTING (5 warm + 1 cool rear, shadows = None)
        // =========================================================================

        private static void BuildInteriorLighting(Transform root)
        {
            Transform g = CreateGroup("Lighting", root);

            (float x, float y, float z, UColor color, float intensity, float range)[] lights =
            {
                (-13.60f, 2.66f, -14.85f, new UColor(1.0f, 0.90f, 0.74f), 1.05f, 5.8f),
                (-16.60f, 2.62f, -14.95f, new UColor(1.0f, 0.88f, 0.70f), 0.95f, 5.8f),
                (-18.80f, 2.62f, -14.85f, new UColor(1.0f, 0.88f, 0.70f), 0.95f, 5.8f),
                (-20.90f, 2.62f, -14.85f, new UColor(1.0f, 0.88f, 0.70f), 0.90f, 5.8f),
                (-23.00f, 2.65f, -14.85f, new UColor(1.0f, 0.91f, 0.76f), 0.95f, 5.5f),
                (-24.95f, 2.55f, -14.15f, new UColor(0.70f, 0.94f, 1.00f), 1.65f, 5.0f),
            };
            for (int i = 0; i < lights.Length; i++)
            {
                var lGo = new GameObject($"MM_Light_{i}");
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
        // PROP HELPERS (Barstools, Cage Lamps, Sugar Skulls, Potted Plants)
        // =========================================================================

        private static void CreateBarstool(Transform parent, string name, Vector3 floorPos, Material mat)
        {
            Transform s = CreateGroup(name, parent);
            s.localPosition = floorPos;
            CreateBox("Seat", s, new Vector3(0f, 0.76f, 0f), new Vector3(0.32f, 0.036f, 0.32f), mat);
            // 4 splayed legs
            float[] lx = new float[] { -0.14f, 0.14f };
            float[] lz = new float[] { -0.14f, 0.14f };
            foreach (float x in lx)
                foreach (float z in lz)
                {
                    var leg = CreateBox($"Leg_{x:F2}_{z:F2}", s, new Vector3(x * 1.12f, 0.38f, z * 1.12f), new Vector3(0.024f, 0.76f, 0.024f), mat);
                    leg.transform.localRotation = Quaternion.Euler(z > 0 ? 4f : -4f, 0f, x > 0 ? -4f : 4f);
                }
            // Footrest ring
            CreateBox("FootF", s, new Vector3(0f, 0.24f, 0.15f), new Vector3(0.30f, 0.02f, 0.02f), mat);
            CreateBox("FootB", s, new Vector3(0f, 0.24f, -0.15f), new Vector3(0.30f, 0.02f, 0.02f), mat);
            CreateBox("FootL", s, new Vector3(-0.15f, 0.24f, 0f), new Vector3(0.02f, 0.02f, 0.30f), mat);
            CreateBox("FootR", s, new Vector3(0.15f, 0.24f, 0f), new Vector3(0.02f, 0.02f, 0.30f), mat);
            // Short Tolix backrest on North (+Z) edge
            CreateBox("BackPostL", s, new Vector3(-0.11f, 0.90f, 0.15f), new Vector3(0.022f, 0.26f, 0.022f), mat);
            CreateBox("BackPostR", s, new Vector3(0.11f, 0.90f, 0.15f), new Vector3(0.022f, 0.26f, 0.022f), mat);
            CreateBox("BackRest", s, new Vector3(0f, 0.99f, 0.16f), new Vector3(0.28f, 0.08f, 0.024f), mat);
        }

        private static void CreateCagePendantLamp(Transform parent, string name, Vector3 bulbPos, Material blackMat, Material bulbMat)
        {
            Transform l = CreateGroup(name, parent);
            l.localPosition = bulbPos;
            float cordLen = (CeilingBottomY - 0.02f) - bulbPos.y;
            var cord = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cord.name = "Cord";
            cord.transform.SetParent(l, false);
            cord.transform.localPosition = new Vector3(0f, cordLen * 0.5f, 0f);
            cord.transform.localScale = new Vector3(0.014f, cordLen * 0.5f, 0.014f);
            SetMat(cord, blackMat);
            UnityEngine.Object.DestroyImmediate(cord.GetComponent<Collider>());

            var canopy = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            canopy.name = "Canopy";
            canopy.transform.SetParent(l, false);
            canopy.transform.localPosition = new Vector3(0f, cordLen - 0.02f, 0f);
            canopy.transform.localScale = new Vector3(0.10f, 0.02f, 0.10f);
            SetMat(canopy, blackMat);
            UnityEngine.Object.DestroyImmediate(canopy.GetComponent<Collider>());

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Bulb";
            bulb.transform.SetParent(l, false);
            bulb.transform.localPosition = Vector3.zero;
            bulb.transform.localScale = new Vector3(0.07f, 0.09f, 0.07f);
            SetMat(bulb, bulbMat);
            UnityEngine.Object.DestroyImmediate(bulb.GetComponent<Collider>());

            // Minimalist wire cage (4 vertical ribs + top/bottom crossbars)
            float[] angs = new float[] { 0f, 90f, 180f, 270f };
            foreach (float a in angs)
            {
                float rad = a * Mathf.Deg2Rad;
                var rib = CreateBox($"Rib_{a:F0}", l,
                    new Vector3(Mathf.Cos(rad) * 0.09f, -0.01f, Mathf.Sin(rad) * 0.09f),
                    new Vector3(0.010f, 0.18f, 0.010f), blackMat);
                rib.transform.localRotation = Quaternion.Euler(0f, -a, 0f);
            }
            CreateBox("CageTopBarA", l, new Vector3(0f, 0.08f, 0f), new Vector3(0.18f, 0.010f, 0.012f), blackMat);
            CreateBox("CageTopBarB", l, new Vector3(0f, 0.08f, 0f), new Vector3(0.012f, 0.010f, 0.18f), blackMat);
            CreateBox("CageBotBarA", l, new Vector3(0f, -0.10f, 0f), new Vector3(0.18f, 0.010f, 0.012f), blackMat);
            CreateBox("CageBotBarB", l, new Vector3(0f, -0.10f, 0f), new Vector3(0.012f, 0.010f, 0.18f), blackMat);
        }

        private static void CreateDecorativeSkull(Transform parent, string name, Vector3 basePos, Material colorMat, Material darkMat, float scale)
        {
            Transform sk = CreateGroup(name, parent);
            sk.localPosition = basePos;
            sk.localScale = Vector3.one * scale;

            var cran = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cran.name = "Cranium";
            cran.transform.SetParent(sk, false);
            cran.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            cran.transform.localScale = new Vector3(0.15f, 0.15f, 0.155f);
            SetMat(cran, colorMat);
            UnityEngine.Object.DestroyImmediate(cran.GetComponent<Collider>());

            CreateBox("Jaw", sk, new Vector3(0f, 0.045f, 0.025f), new Vector3(0.095f, 0.08f, 0.10f), colorMat);

            // Dark hollow eyes facing North (+Z into café corridor)
            var eyeL = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeL.name = "EyeL";
            eyeL.transform.SetParent(sk, false);
            eyeL.transform.localPosition = new Vector3(-0.032f, 0.115f, 0.068f);
            eyeL.transform.localScale = new Vector3(0.038f, 0.042f, 0.024f);
            SetMat(eyeL, darkMat);
            UnityEngine.Object.DestroyImmediate(eyeL.GetComponent<Collider>());

            var eyeR = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeR.name = "EyeR";
            eyeR.transform.SetParent(sk, false);
            eyeR.transform.localPosition = new Vector3(0.032f, 0.115f, 0.068f);
            eyeR.transform.localScale = new Vector3(0.038f, 0.042f, 0.024f);
            SetMat(eyeR, darkMat);
            UnityEngine.Object.DestroyImmediate(eyeR.GetComponent<Collider>());

            CreateBox("Nose", sk, new Vector3(0f, 0.082f, 0.078f), new Vector3(0.018f, 0.024f, 0.018f), darkMat);
        }

        private static void CreateSmallPottedPlant(Transform parent, string name, Vector3 basePos, Material potMat, Material leafMat)
        {
            Transform p = CreateGroup(name, parent);
            p.localPosition = basePos;

            var pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pot.name = "Pot";
            pot.transform.SetParent(p, false);
            pot.transform.localPosition = new Vector3(0f, 0.075f, 0f);
            pot.transform.localScale = new Vector3(0.13f, 0.075f, 0.13f);
            SetMat(pot, potMat);
            UnityEngine.Object.DestroyImmediate(pot.GetComponent<Collider>());

            for (int f = 0; f < 5; f++)
            {
                float a = f * 72f * Mathf.Deg2Rad;
                var frond = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                frond.name = $"Leaf_{f}";
                frond.transform.SetParent(p, false);
                frond.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.045f, 0.185f + (f % 2) * 0.03f, Mathf.Sin(a) * 0.045f);
                frond.transform.localScale = new Vector3(0.085f, 0.12f, 0.085f);
                SetMat(frond, leafMat);
                UnityEngine.Object.DestroyImmediate(frond.GetComponent<Collider>());
            }
        }

        // =========================================================================
        // VERIFICATION & SCREENSHOT CAPTURE
        // =========================================================================

        private static bool RunVerificationChecks()
        {
            int passed = 0;
            int total = 0;
            void Check(string label, bool ok)
            {
                total++;
                if (ok)
                {
                    passed++;
                    Debug.Log($"  [PASS] {label}");
                }
                else
                {
                    Debug.LogError($"  [FAIL] {label}");
                }
            }

            // 1. Strict idempotency
            int rootCount = 0;
            foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t != null && t.name == InteriorRootName) rootCount++;
            }
            Check($"Idempotent México Mágico interior root count == 1 (got {rootCount})", rootCount == 1);

            // 2. Zero entrance floor Z-fighting / coplanar overlap
            GameObject shellFloor = GameObject.Find("MexicoMagico_Shell_Floor");
            GameObject thrFloor = GameObject.Find("MexicoMagico_ProtrudingFloor");
            GameObject doorPlate = GameObject.Find("MexicoMagico_DoorThresholdPlate");
            bool zeroFlicker = false;
            if (shellFloor != null && thrFloor != null && doorPlate != null)
            {
                float sfMaxX = shellFloor.GetComponent<Renderer>().bounds.max.x;
                float thrMinY = thrFloor.GetComponent<Renderer>().bounds.min.y;
                float thrMaxY = thrFloor.GetComponent<Renderer>().bounds.max.y;
                float thrMinX = thrFloor.GetComponent<Renderer>().bounds.min.x;
                float plateMinY = doorPlate.GetComponent<Renderer>().bounds.min.y;
                float plateMaxY = doorPlate.GetComponent<Renderer>().bounds.max.y;
                zeroFlicker = sfMaxX <= -11.995f && thrMinY >= 0.2005f && thrMinX >= -11.905f &&
                              plateMinY >= 0.2015f && plateMaxY > thrMaxY + 0.001f;
                Debug.Log($"  [FLOOR] shellFloor.maxX={sfMaxX:F4}, thrFloor=({thrMinX:F4}, Y={thrMinY:F4}..{thrMaxY:F4}), plate.Y={plateMinY:F4}..{plateMaxY:F4}");
            }
            Check("Entrance threshold zero coplanar overlap (Shell_Floor maxX <= -12.00, apron minX >= -11.90, plate top > apron top + 1mm)", zeroFlicker);

            // 3. Key props & architectural landmarks exist
            Check("All key interior zones & props present (door pivot, vitrine, espresso, barista station, bar, 6 stools, chalkboard, skulls, 3+2 steps, rear partition & frosted kitchen door)",
                GameObject.Find("MexicoMagico_DoorLeaf_Pivot") != null &&
                GameObject.Find("MM_Door_VisaDecal_Out") != null &&
                GameObject.Find("MM_Vitrine_GlassCase") != null &&
                GameObject.Find("MM_Espresso_Body") != null &&
                GameObject.Find("MexicoMagico_BaristaStation") != null &&
                GameObject.Find("MM_WoodBar_Slab") != null &&
                GameObject.Find("MM_Barstool_5") != null &&
                GameObject.Find("MM_Chalkboard_MuralFace") != null &&
                GameObject.Find("MM_Zone3_Step_2") != null &&
                GameObject.Find("MM_Zone4_Step_1") != null &&
                GameObject.Find("MM_RearPartition_SouthWall") != null &&
                GameObject.Find("MM_BackKitchenDoor_Leaf") != null &&
                GameObject.Find("MM_StorageRack_Col") != null);

            // 3b. Future AI NPC barista standing anchor unobstructed behind POS counter
            GameObject baristaGo = GameObject.Find("MexicoMagico_BaristaStation");
            bool baristaClear = false;
            if (baristaGo != null)
            {
                Vector3 bp = baristaGo.transform.position;
                Collider[] bHits = Physics.OverlapCapsule(
                    new Vector3(bp.x, bp.y + 0.37f, bp.z),
                    new Vector3(bp.x, bp.y + 1.43f, bp.z),
                    0.32f, ~0, QueryTriggerInteraction.Ignore);
                baristaClear = true;
                foreach (var bh in bHits)
                {
                    if (bh != null && bh.enabled && !bh.isTrigger)
                    {
                        Debug.LogError($"  [BARISTA OBSTACLE] hit '{bh.gameObject.name}' bounds={bh.bounds}");
                        baristaClear = false;
                    }
                }
            }
            Check("Future AI NPC anchor MexicoMagico_BaristaStation (-13.38, 0.20, -15.52) is clear of all colliders (r=0.32m)", baristaClear);

            // 4. Full continuous walkability (effective player radius 0.32m) from sidewalk -> through open door -> Zone 1 customer aisle -> Zone 2 -> up 3 steps onto Zone 3 platform!
            float r = 0.32f;
            Vector3[] samples = new Vector3[]
            {
                new Vector3(-10.80f, 0.20f, -14.01f), // Sidewalk outside door
                new Vector3(-11.50f, 0.20f, -14.01f), // Portal threshold apron
                new Vector3(-11.96f, 0.20f, -14.04f), // Doorway center beside swung door leaf
                new Vector3(-12.60f, 0.20f, -14.04f), // Inside door beside vitrine
                new Vector3(-13.60f, 0.20f, -14.04f), // Customer aisle beside mirror-stainless POS counter
                new Vector3(-15.00f, 0.20f, -14.15f), // Past espresso bench
                new Vector3(-17.00f, 0.20f, -14.30f), // Mid seating gallery beside barstools
                new Vector3(-19.50f, 0.20f, -14.30f), // West seating gallery beside chalkboard
                new Vector3(-20.85f, 0.20f, -14.30f), // Foot of 3-step staircase
                new Vector3(-22.50f, 0.65f, -14.30f), // Top of Zone 3 raised platform
                new Vector3(-23.60f, 0.65f, -14.30f), // Past rolling rack & prep counter
            };
            bool walkOk = true;
            foreach (Vector3 pt in samples)
            {
                Vector3 bot = new Vector3(pt.x, pt.y + r + 0.05f, pt.z);
                Vector3 top = new Vector3(pt.x, pt.y + 1.80f - r - 0.05f, pt.z);
                Collider[] hits = Physics.OverlapCapsule(bot, top, r, ~0, QueryTriggerInteraction.Ignore);
                foreach (var h in hits)
                {
                    if (h != null && h.enabled && !h.isTrigger)
                    {
                        Debug.LogError($"  [WALK OBSTACLE] at {pt}: '{h.gameObject.name}' bounds={h.bounds}");
                        walkOk = false;
                    }
                }
            }
            Check("Continuous player capsule walkability (eff r=0.32m) from sidewalk through door to Zone 3 raised platform", walkOk);

            // 5. Grounding raycasts on entrance, corridor, Zone 3 raised platform, and Zone 4 alcove
            bool gDoor = Physics.Raycast(new Vector3(-11.75f, 1.0f, -14.01f), Vector3.down, out var hDoor, 1.5f) && Mathf.Abs(hDoor.point.y - 0.20f) < 0.02f;
            bool gCorr = Physics.Raycast(new Vector3(-18.00f, 1.0f, -14.30f), Vector3.down, out var hCorr, 1.5f) && Mathf.Abs(hCorr.point.y - 0.20f) < 0.02f;
            bool gZ3 = Physics.Raycast(new Vector3(-23.00f, 1.5f, -14.30f), Vector3.down, out var hZ3, 1.5f) && Mathf.Abs(hZ3.point.y - 0.65f) < 0.02f;
            bool gZ4 = Physics.Raycast(new Vector3(-24.90f, 1.8f, -14.30f), Vector3.down, out var hZ4, 1.5f) && Mathf.Abs(hZ4.point.y - 0.95f) < 0.02f;
            Check($"Floor grounding verified (door={hDoor.point.y:F2}, corr={hCorr.point.y:F2}, z3={hZ3.point.y:F2}, z4={hZ4.point.y:F2})",
                gDoor && gCorr && gZ3 && gZ4);

            Debug.Log($"[MexicoMagicoVerify] SUMMARY: {passed}/{total} checks passed.");
            return passed == total;
        }

        private static void CaptureVerificationScreenshots()
        {
            Directory.CreateDirectory(VerifyShotsDir);
            var camGo = new GameObject("Temp_MexicoMagicoVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.Skybox;

            try
            {
                // Shot 1: Exterior facade + crisp wide neon banner + open door + flush threshold
                cam.fieldOfView = 50f;
                cam.transform.position = new Vector3(-6.40f, 1.65f, -14.95f);
                cam.transform.LookAt(new Vector3(-11.95f, 1.60f, -14.85f));
                WarmupCamera(cam);
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "01_exterior_facade_and_threshold.png"));

                // Shot 2: Interior looking East toward barista vitrine, mirror-stainless POS counter, espresso & open door (matches Photo 3!)
                cam.fieldOfView = 64f;
                cam.transform.position = new Vector3(-15.60f, 1.56f, -14.18f);
                cam.transform.LookAt(new Vector3(-12.50f, 1.25f, -14.88f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "02_interior_looking_east_barista_door.png"));

                // Shot 3: Interior wide shot looking West down seating gallery toward stairs & glowing frosted-glass kitchen door (matches Photo 2!)
                cam.fieldOfView = 66f;
                cam.transform.position = new Vector3(-15.20f, 1.62f, -14.70f);
                cam.transform.LookAt(new Vector3(-24.60f, 1.60f, -14.40f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "03_interior_corridor_wide_west.png"));

                // Shot 4: Barista AI NPC POV from MexicoMagico_BaristaStation looking North over POS laptop screen toward customer aisle
                cam.fieldOfView = 64f;
                cam.transform.position = new Vector3(-13.38f, 1.62f, -15.52f);
                cam.transform.LookAt(new Vector3(-13.38f, 1.24f, -14.00f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "04_interior_barista_pov_north.png"));

                // Shot 5: Zone 3 stairs, folding flap, 2nd steps, rear partition shelves & frosted-glass back kitchen/storage door
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(-19.80f, 1.56f, -14.45f);
                cam.transform.LookAt(new Vector3(-24.80f, 1.58f, -14.55f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "05_interior_rear_steps_and_kitchen_door.png"));

                // Shot 6: Close-up of chalkboard mural & turquoise skull shelves from across the corridor
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(-17.80f, 1.68f, -15.55f);
                cam.transform.LookAt(new Vector3(-18.25f, 2.02f, -13.56f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "06_interior_chalkboard_and_skulls_closeup.png"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        // =========================================================================
        // PROCEDURAL TEXTURE GENERATORS (System.Drawing)
        // =========================================================================

        private static void EnsureDirectories()
        {
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(Path.GetDirectoryName(BannerTexPath));
        }

        private static void GenerateAllProceduralTextures()
        {
            GenerateWideNeonBanner(BannerTexPath, 1560, 300);
            GeneratePlywoodCeiling($"{TexDir}/T_MM_PlywoodCeiling.png", 1024, 1024);
            GenerateCeramicTileFloor($"{TexDir}/T_MM_CeramicTileFloor.png", 512, 512);
            GeneratePaintedBrick($"{TexDir}/T_MM_BrickTurquoise.png", 512, 512, GColor.FromArgb(56, 181, 174), GColor.FromArgb(30, 118, 112), seed: 17);
            GeneratePaintedBrick($"{TexDir}/T_MM_BrickRosaMexicano.png", 512, 512, GColor.FromArgb(228, 36, 128), GColor.FromArgb(140, 16, 76), seed: 42);
            GenerateBlackWainscot($"{TexDir}/T_MM_BlackWainscotTile.png", 512, 512);
            GenerateChalkboardMural($"{TexDir}/T_MM_ChalkboardMural.png", 2048, 544);
            GenerateDisplayPosterStrip($"{TexDir}/T_MM_DisplayPosterStrip.png", 512, 1024);
            GenerateDiamondMenuDecal($"{TexDir}/T_MM_DiamondMenuDecal.png", 512, 512);
            GenerateVisaDecal($"{TexDir}/T_MM_VisaDoorDecal.png", 256, 128);
        }

        private static void GenerateWideNeonBanner(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(GColor.FromArgb(255, 8, 8, 10));

            GColor hotPink = GColor.FromArgb(255, 255, 28, 134);
            GColor dimPink = GColor.FromArgb(120, 255, 28, 134);
            using (var penOuter = new Pen(hotPink, 10f))
            using (var penInner = new Pen(dimPink, 4f))
            {
                g.DrawRectangle(penOuter, 18, 18, w - 36, h - 36);
                g.DrawRectangle(penInner, 34, 34, w - 68, h - 68);
            }

            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var fontTop = new GFont("Georgia", 58f, GFontStyle.Bold, GraphicsUnit.Pixel);
            using var fontBot = new GFont("Georgia", 62f, GFontStyle.Bold, GraphicsUnit.Pixel);
            using var glowBrush = new SolidBrush(GColor.FromArgb(75, 255, 20, 128));
            using var textBrush = new SolidBrush(hotPink);

            g.DrawString("CAFÉ PREMIUM • CAFÉ DE OLLA", fontTop, glowBrush, new RectangleF(0, 56, w, 98), sf);
            g.DrawString("CAFÉ PREMIUM • CAFÉ DE OLLA", fontTop, textBrush, new RectangleF(0, 54, w, 98), sf);

            g.DrawString("PAN DE MUERTO", fontBot, glowBrush, new RectangleF(0, 158, w, 96), sf);
            g.DrawString("PAN DE MUERTO", fontBot, textBrush, new RectangleF(0, 156, w, 96), sf);

            bmp.Save(path, ImageFormat.Png);
        }

        private static void GeneratePlywoodCeiling(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            var rnd = new System.Random(101);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    double nx = x / (double)w;
                    double ny = y / (double)h;
                    double swirl = Math.Sin(ny * Math.PI * 10.0 + Math.Sin(nx * Math.PI * 4.0) * 1.6) * 0.5
                                 + Math.Sin(ny * Math.PI * 22.0 + Math.Cos(nx * Math.PI * 6.0) * 0.9) * 0.3
                                 + Math.Sin((nx * 2.0 + ny * 3.0) * Math.PI * 4.0) * 0.2;
                    double knotDist = Math.Sqrt(Math.Pow(nx - 0.32, 2) * 3.0 + Math.Pow(ny - 0.58, 2));
                    double knot = Math.Exp(-knotDist * knotDist * 65.0) * 0.35;
                    double grain = Math.Max(0, Math.Min(1, 0.55 + swirl * 0.28 - knot + (rnd.NextDouble() - 0.5) * 0.04));

                    int r = (int)(135 + grain * 82);
                    int gg = (int)(92 + grain * 66);
                    int b = (int)(44 + grain * 36);
                    // Subtle panel seams at midlines
                    if (x == w / 2 || y == h / 2 || x == 0 || y == 0)
                    {
                        r = (int)(r * 0.62); gg = (int)(gg * 0.62); b = (int)(b * 0.62);
                    }
                    bmp.SetPixel(x, y, GColor.FromArgb(255, Math.Min(255, r), Math.Min(255, gg), Math.Min(255, b)));
                }
            }
            bmp.Save(path, ImageFormat.Png);
        }

        private static void GenerateCeramicTileFloor(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            var rnd = new System.Random(202);
            int half = w / 2;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int lx = x % half;
                    int ly = y % half;
                    bool grout = lx < 4 || ly < 4 || lx > half - 3 || ly > half - 3;
                    if (grout)
                    {
                        bmp.SetPixel(x, y, GColor.FromArgb(255, 86, 80, 72));
                    }
                    else
                    {
                        double mottling = Math.Sin(x * 0.05) * Math.Cos(y * 0.05) * 6.0 + (rnd.NextDouble() - 0.5) * 5.0;
                        int tileShift = ((x / half) + (y / half)) % 2 == 0 ? 4 : -4;
                        int r = Math.Max(0, Math.Min(255, (int)(206 + mottling + tileShift)));
                        int gg = Math.Max(0, Math.Min(255, (int)(196 + mottling + tileShift)));
                        int b = Math.Max(0, Math.Min(255, (int)(180 + mottling + tileShift)));
                        bmp.SetPixel(x, y, GColor.FromArgb(255, r, gg, b));
                    }
                }
            }
            bmp.Save(path, ImageFormat.Png);
        }

        private static void GeneratePaintedBrick(string path, int w, int h, GColor brickBase, GColor mortarColor, int seed)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.Clear(mortarColor);
            var rnd = new System.Random(seed);
            int rows = 8;
            int cols = 4;
            int rowH = h / rows;
            int colW = w / cols;
            int mortar = 5;

            for (int r = 0; r < rows; r++)
            {
                int offset = (r % 2 == 0) ? 0 : colW / 2;
                for (int c = -1; c <= cols; c++)
                {
                    int bx = c * colW + offset;
                    int by = r * rowH;
                    int dr = rnd.Next(-14, 15);
                    int dg = rnd.Next(-14, 15);
                    int db = rnd.Next(-12, 13);
                    var col = GColor.FromArgb(255,
                        Math.Max(0, Math.Min(255, brickBase.R + dr)),
                        Math.Max(0, Math.Min(255, brickBase.G + dg)),
                        Math.Max(0, Math.Min(255, brickBase.B + db)));
                    using var brush = new SolidBrush(col);
                    g.FillRectangle(brush, bx + mortar, by + mortar, colW - mortar * 2, rowH - mortar * 2);
                }
            }
            bmp.Save(path, ImageFormat.Png);
        }

        private static void GenerateBlackWainscot(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.Clear(GColor.FromArgb(255, 22, 23, 25));
            using var pen = new Pen(GColor.FromArgb(255, 8, 8, 10), 4f);
            for (int x = 0; x <= w; x += w / 4) g.DrawLine(pen, x, 0, x, h);
            for (int y = 0; y <= h; y += h / 4) g.DrawLine(pen, 0, y, w, y);
            using var sheen = new SolidBrush(GColor.FromArgb(14, 255, 255, 255));
            g.FillRectangle(sheen, 0, 0, w, h / 3);
            bmp.Save(path, ImageFormat.Png);
        }

        private static void GenerateChalkboardMural(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(GColor.FromArgb(255, 32, 34, 38));

            // Soft chalk dust haze
            var rnd = new System.Random(77);
            for (int i = 0; i < 65; i++)
            {
                int cx = rnd.Next(0, w);
                int cy = rnd.Next(0, h);
                int rr = rnd.Next(40, 180);
                using var br = new SolidBrush(GColor.FromArgb(rnd.Next(6, 16), 210, 210, 220));
                g.FillEllipse(br, cx - rr, cy - rr, rr * 2, rr * 2);
            }

            // Scattered pastel chalk dots & stars
            GColor[] dots = {
                GColor.FromArgb(215, 255, 110, 170),
                GColor.FromArgb(215, 255, 232, 110),
                GColor.FromArgb(215, 100, 224, 220),
                GColor.FromArgb(215, 170, 130, 255),
                GColor.FromArgb(215, 255, 170, 88),
            };
            for (int i = 0; i < 70; i++)
            {
                using var br = new SolidBrush(dots[i % dots.Length]);
                int rad = rnd.Next(6, 18);
                g.FillEllipse(br, rnd.Next(30, w - 30), rnd.Next(24, h - 24), rad, rad);
            }

            // Left menu chalk text
            using var menuFont = new GFont("Comic Sans MS", 40f, GFontStyle.Bold, GraphicsUnit.Pixel);
            using var whiteChalk = new SolidBrush(GColor.FromArgb(235, 245, 242, 232));
            using var pinkChalk = new SolidBrush(GColor.FromArgb(235, 255, 112, 178));
            using var yellowChalk = new SolidBrush(GColor.FromArgb(235, 255, 224, 96));
            using var cyanChalk = new SolidBrush(GColor.FromArgb(235, 104, 224, 222));

            g.DrawString("CAFÉ DE OLLA", menuFont, yellowChalk, 56, 62);
            g.DrawString("CHOCOLATE", menuFont, pinkChalk, 56, 138);
            g.DrawString("FRAPPE", menuFont, cyanChalk, 56, 214);
            g.DrawString("LATTE", menuFont, whiteChalk, 56, 290);
            g.DrawString("PAN DE MUERTO", menuFont, yellowChalk, 56, 376);

            // Central stepped Aztec pyramid emblem inside chalk oval with "EXPRESSO" below
            int px = 980;
            int py = 240;
            using (var ovalPen = new Pen(GColor.FromArgb(225, 250, 248, 240), 10f))
            {
                g.DrawEllipse(ovalPen, px - 220, py - 185, 440, 350);
            }
            using (var rayPen = new Pen(GColor.FromArgb(200, 255, 224, 96), 8f))
            {
                for (int r = -3; r <= 3; r++)
                {
                    double ang = -Math.PI / 2 + r * 0.24;
                    g.DrawLine(rayPen, px, py - 65, px + (int)(Math.Cos(ang) * 145), py - 65 + (int)(Math.Sin(ang) * 115));
                }
            }
            GColor pyrCol = GColor.FromArgb(235, 236, 168, 198);
            using (var pyrBr = new SolidBrush(pyrCol))
            using (var pyrLn = new Pen(GColor.FromArgb(230, 80, 38, 60), 4f))
            {
                for (int step = 0; step < 5; step++)
                {
                    int sw = 320 - step * 48;
                    int sy = py + 110 - step * 36;
                    g.FillRectangle(pyrBr, px - sw / 2, sy - 32, sw, 32);
                    g.DrawRectangle(pyrLn, px - sw / 2, sy - 32, sw, 32);
                }
                g.FillRectangle(new SolidBrush(GColor.FromArgb(230, 255, 198, 222)), px - 36, py - 102, 72, 34);
                // Center stairs
                g.FillPolygon(new SolidBrush(GColor.FromArgb(220, 255, 238, 246)), new[]
                {
                    new Point(px - 22, py - 68), new Point(px + 22, py - 68),
                    new Point(px + 54, py + 110), new Point(px - 54, py + 110)
                });
            }
            using var expFont = new GFont("Georgia", 58f, GFontStyle.Bold, GraphicsUnit.Pixel);
            using var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString("EXPRESSO", expFont, whiteChalk, new RectangleF(px - 260, 428, 520, 80), sf);

            // Playful pastel-chalk cute mascot doodles (left blue bunny, right yellow puppy & pink bunny!)
            DrawChalkCuteFace(g, 560, 270, 92, GColor.FromArgb(230, 126, 204, 242), GColor.FromArgb(230, 245, 245, 250), earsUp: true);
            DrawChalkCuteFace(g, 1460, 285, 108, GColor.FromArgb(235, 250, 222, 114), GColor.FromArgb(235, 255, 242, 188), earsUp: false);
            DrawChalkCuteFace(g, 1790, 270, 102, GColor.FromArgb(235, 255, 152, 196), GColor.FromArgb(235, 255, 210, 228), earsUp: true);

            // Cheerful chalk rainbow & sun near bottom right
            GColor[] rb = { GColor.Red, GColor.Orange, GColor.Yellow, GColor.LightGreen, GColor.DeepSkyBlue };
            for (int k = 0; k < rb.Length; k++)
            {
                using var rPen = new Pen(GColor.FromArgb(200, rb[k].R, rb[k].G, rb[k].B), 9f);
                g.DrawArc(rPen, 1620 + k * 10, 395 + k * 10, 220 - k * 20, 200 - k * 20, 180, 180);
            }
            using (var sunBr = new SolidBrush(GColor.FromArgb(235, 255, 220, 74)))
            {
                g.FillEllipse(sunBr, 1580, 72, 74, 74);
            }

            bmp.Save(path, ImageFormat.Png);
        }

        private static void DrawChalkCuteFace(System.Drawing.Graphics g, int cx, int cy, int r, GColor fill, GColor earFill, bool earsUp)
        {
            using var br = new SolidBrush(fill);
            using var eBr = new SolidBrush(earFill);
            using var eye = new SolidBrush(GColor.FromArgb(240, 38, 34, 42));
            using var blush = new SolidBrush(GColor.FromArgb(145, 255, 120, 156));
            using var pen = new Pen(GColor.FromArgb(220, 255, 252, 245), 5f);

            if (earsUp)
            {
                g.FillEllipse(eBr, cx - r * 0.72f, cy - r * 1.65f, r * 0.48f, r * 1.05f);
                g.FillEllipse(eBr, cx + r * 0.24f, cy - r * 1.65f, r * 0.48f, r * 1.05f);
            }
            else
            {
                g.FillEllipse(eBr, cx - r * 1.25f, cy - r * 0.25f, r * 0.56f, r * 0.96f);
                g.FillEllipse(eBr, cx + r * 0.69f, cy - r * 0.25f, r * 0.56f, r * 0.96f);
            }
            g.FillEllipse(br, cx - r, cy - r * 0.85f, r * 2, r * 1.72f);
            g.DrawEllipse(pen, cx - r, cy - r * 0.85f, r * 2, r * 1.72f);
            g.FillEllipse(eye, cx - r * 0.40f, cy - r * 0.12f, 18, 22);
            g.FillEllipse(eye, cx + r * 0.22f, cy - r * 0.12f, 18, 22);
            g.FillEllipse(blush, cx - r * 0.64f, cy + r * 0.12f, 28, 16);
            g.FillEllipse(blush, cx + r * 0.36f, cy + r * 0.12f, 28, 16);
            g.DrawArc(new Pen(GColor.FromArgb(230, 50, 40, 46), 4f), cx - 18, cy + 12, 36, 22, 0, 180);
        }

        private static void GenerateDisplayPosterStrip(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(GColor.FromArgb(255, 248, 244, 236));

            GColor[] swatches = {
                GColor.FromArgb(255, 224, 52, 128),
                GColor.FromArgb(255, 58, 178, 172),
                GColor.FromArgb(255, 232, 146, 54),
                GColor.FromArgb(255, 96, 58, 142),
                GColor.FromArgb(255, 198, 72, 66),
                GColor.FromArgb(255, 62, 148, 92),
            };
            using var font = new GFont("Segoe UI", 34f, GFontStyle.Bold, GraphicsUnit.Pixel);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var topBr = new SolidBrush(GColor.FromArgb(255, 22, 18, 24));
            g.FillRectangle(topBr, 0, 0, w, 130);
            g.DrawString("CAFÉ & FRAPPÉS", font, new SolidBrush(GColor.FromArgb(255, 255, 48, 142)), new RectangleF(0, 16, w, 98), sf);

            int pad = 20;
            int cw = (w - pad * 3) / 2;
            int ch = 250;
            string[] labels = { "OLLA", "MOCHA", "MAZAPÁN", "MATCHA", "CHAI", "PAN" };
            using var smallFont = new GFont("Segoe UI", 24f, GFontStyle.Bold, GraphicsUnit.Pixel);
            for (int i = 0; i < 6; i++)
            {
                int col = i % 2;
                int row = i / 2;
                int x = pad + col * (cw + pad);
                int y = 155 + row * (ch + 24);
                using var br = new SolidBrush(swatches[i]);
                g.FillRectangle(br, x, y, cw, ch);
                g.FillEllipse(new SolidBrush(GColor.FromArgb(220, 250, 244, 234)), x + 36, y + 34, cw - 72, cw - 72);
                g.FillEllipse(new SolidBrush(GColor.FromArgb(220, 96, 62, 42)), x + 56, y + 54, cw - 112, cw - 112);
                g.DrawString(labels[i], smallFont, Brushes.White, new RectangleF(x, y + ch - 48, cw, 40), sf);
            }
            bmp.Save(path, ImageFormat.Png);
        }

        private static void GenerateDiamondMenuDecal(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(GColor.FromArgb(255, 240, 238, 234));
            using var borderPen = new Pen(GColor.FromArgb(255, 170, 172, 175), 14f);
            g.DrawRectangle(borderPen, 7, 7, w - 14, h - 14);

            GColor[] cols = {
                GColor.FromArgb(255, 224, 52, 128),
                GColor.FromArgb(255, 58, 178, 172),
                GColor.FromArgb(255, 234, 152, 48),
                GColor.FromArgb(255, 86, 164, 82),
                GColor.FromArgb(255, 118, 66, 162),
                GColor.FromArgb(255, 210, 74, 62),
            };
            int idx = 0;
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 2; c++)
                {
                    int cx = c == 0 ? w / 3 : (2 * w) / 3;
                    int cy = 104 + r * 150;
                    int d = 82;
                    var pts = new[] {
                        new Point(cx, cy - d),
                        new Point(cx + d, cy),
                        new Point(cx, cy + d),
                        new Point(cx - d, cy)
                    };
                    g.FillPolygon(new SolidBrush(cols[idx % cols.Length]), pts);
                    g.DrawPolygon(new Pen(GColor.White, 8f), pts);
                    g.FillEllipse(new SolidBrush(GColor.FromArgb(230, 252, 246, 234)), cx - 28, cy - 28, 56, 56);
                    g.FillEllipse(new SolidBrush(GColor.FromArgb(220, 96, 62, 42)), cx - 18, cy - 18, 36, 36);
                    idx++;
                }
            }
            bmp.Save(path, ImageFormat.Png);
        }

        private static void GenerateVisaDecal(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(GColor.Transparent);
            g.FillRectangle(new SolidBrush(GColor.FromArgb(238, 250, 250, 252)), 10, 10, w - 20, h - 20);
            g.FillRectangle(new SolidBrush(GColor.FromArgb(255, 24, 52, 134)), 10, 10, w - 20, 22);
            g.FillRectangle(new SolidBrush(GColor.FromArgb(255, 238, 178, 32)), 10, h - 32, w - 20, 22);
            using var font = new GFont("Arial", 54f, GFontStyle.Bold | GFontStyle.Italic, GraphicsUnit.Pixel);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("VISA", font, new SolidBrush(GColor.FromArgb(255, 24, 52, 134)), new RectangleF(0, 26, w, h - 52), sf);
            bmp.Save(path, ImageFormat.Png);
        }

        private static void ConfigureTextureImporters()
        {
            string[] repeatPaths =
            {
                $"{TexDir}/T_MM_PlywoodCeiling.png",
                $"{TexDir}/T_MM_CeramicTileFloor.png",
                $"{TexDir}/T_MM_BrickTurquoise.png",
                $"{TexDir}/T_MM_BrickRosaMexicano.png",
                $"{TexDir}/T_MM_BlackWainscotTile.png",
            };
            foreach (string p in repeatPaths)
            {
                if (AssetImporter.GetAtPath(p) is TextureImporter ti)
                {
                    ti.wrapMode = TextureWrapMode.Repeat;
                    ti.alphaIsTransparency = false;
                    ti.SaveAndReimport();
                }
            }

            string[] clampPaths =
            {
                BannerTexPath,
                $"{TexDir}/T_MM_ChalkboardMural.png",
                $"{TexDir}/T_MM_DisplayPosterStrip.png",
                $"{TexDir}/T_MM_DiamondMenuDecal.png",
            };
            foreach (string p in clampPaths)
            {
                if (AssetImporter.GetAtPath(p) is TextureImporter ti)
                {
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.SaveAndReimport();
                }
            }

            if (AssetImporter.GetAtPath($"{TexDir}/T_MM_VisaDoorDecal.png") is TextureImporter vti)
            {
                vti.wrapMode = TextureWrapMode.Clamp;
                vti.alphaIsTransparency = true;
                vti.textureCompression = TextureImporterCompression.Uncompressed;
                vti.SaveAndReimport();
            }
        }

        // =========================================================================
        // UNITY HELPERS
        // =========================================================================

        private static Transform CreateGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            return go.transform;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            SetMat(go, mat);
            if (!keepCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            return go;
        }

        private static void SetMat(GameObject go, Material mat)
        {
            if (go.TryGetComponent<Renderer>(out var r) && mat != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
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

        private static Material CreateOrGetTransparentColorMat(string path, UColor c, float smoothness)
        {
            Material m = CreateOrGetColorMat(path, c, smoothness, 0.05f);
            ConfigureTransparent(m);
            return m;
        }

        private static Material CreateOrGetTransparentTexMat(string path, string texPath)
        {
            Material m = CreateOrGetTexMat(path, texPath, 0.30f, Vector2.one);
            ConfigureTransparent(m);
            return m;
        }

        private static void ConfigureTransparent(Material m)
        {
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(m);
        }

        private static void WarmupCamera(Camera cam)
        {
            var rt = RenderTexture.GetTemporary(256, 256, 16);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
        }

        private static void RenderToFile(Camera cam, int w, int h, string filePath)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log($"[MexicoMagicoInteriorBuilder] Saved screenshot: {filePath}");
        }
    }
}
