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
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.World;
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
        public const float FrontStepX = -15.45f;
        public const float RearInnerWallX = -25.60f;
        public const float SouthInnerZ = -16.17f;
        public const float RearSouthInnerZ = -15.38f;
        public const float NorthInnerZ = -13.53f;
        public const float CenterZ = -14.85f;
        public const float RearCenterZ = -14.455f;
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

            // Materials (ceramic floor tiles split cleanly at X = -15.45 for the L-shaped café)
            Material floorTileMat = CreateOrGetTexMat($"{MatDir}/MM_CeramicTileFloor.mat", $"{TexDir}/T_MM_CeramicTileFloor.png", 0.30f, new Vector2(7.8f, 6.2f));
            Material floorTileRearMat = CreateOrGetTexMat($"{MatDir}/MM_CeramicTileFloorRear.mat", $"{TexDir}/T_MM_CeramicTileFloor.png", 0.30f, new Vector2(23.2f, 4.4f));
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
            Material napkinWhiteMat = CreateOrGetColorMat($"{MatDir}/MM_NapkinWhite.mat", new UColor(0.97f, 0.96f, 0.94f), 0.10f, 0f);
            Material darkSmokyGlassMat = CreateOrGetTransparentColorMat($"{MatDir}/MM_SmokyDispenserGlass.mat", new UColor(0.14f, 0.15f, 0.18f, 0.56f), 0.85f);
            Material sugarGranuleMat = CreateOrGetColorMat($"{MatDir}/MM_SugarGranule.mat", new UColor(0.98f, 0.97f, 0.95f), 0.18f, 0f);
            Material spiceAmberMat = CreateOrGetColorMat($"{MatDir}/MM_SpiceAmber.mat", new UColor(0.46f, 0.28f, 0.14f), 0.18f, 0f);
            Material menuCoverMat = CreateOrGetTexMat($"{MatDir}/MM_SpiralMenuCover.mat", $"{TexDir}/T_MM_SpiralMenuCover.png", 0.34f, Vector2.one);
            Material menuPagesMat = CreateOrGetColorMat($"{MatDir}/MM_MenuPages.mat", new UColor(0.94f, 0.91f, 0.85f), 0.12f, 0f);
            Material cecyApronMat = CreateOrGetTexMat($"{MatDir}/MM_CecyApron.mat", $"{TexDir}/T_MM_CecyApron.png", 0.16f, Vector2.one);
            Material cecyApronSkirtMat = CreateOrGetTexMat($"{MatDir}/MM_CecyApronSkirt.mat", $"{TexDir}/T_MM_CecyApronSkirt.png", 0.16f, Vector2.one);
            Material cecyApronStrapMat = CreateOrGetTexMat($"{MatDir}/MM_CecyApronStrap.mat", $"{TexDir}/T_MM_CecyApronStrap.png", 0.16f, Vector2.one);
            Material cecyApronBlackMat = CreateOrGetColorMat($"{MatDir}/MM_CecyApronFabric.mat", new UColor(0.11f, 0.11f, 0.14f), 0.14f, 0f);

            // Sculpted, UV-mapped Día de los Muertos ceramic calaverita mesh + 7 hand-painted glaze materials
            Mesh calaveritaMesh = EnsureCalaveritaMeshAsset($"{MatDir}/MM_CalaveritaSkull.asset");
            Material[] skullMats = new Material[]
            {
                CreateOrGetTexMat($"{MatDir}/MM_Skull_White.mat", $"{TexDir}/T_MM_Calaverita_0.png", 0.58f, Vector2.one),
                CreateOrGetTexMat($"{MatDir}/MM_Skull_Turquoise.mat", $"{TexDir}/T_MM_Calaverita_1.png", 0.58f, Vector2.one),
                CreateOrGetTexMat($"{MatDir}/MM_Skull_Cobalt.mat", $"{TexDir}/T_MM_Calaverita_2.png", 0.58f, Vector2.one),
                CreateOrGetTexMat($"{MatDir}/MM_Skull_Orange.mat", $"{TexDir}/T_MM_Calaverita_3.png", 0.58f, Vector2.one),
                CreateOrGetTexMat($"{MatDir}/MM_Skull_Pink.mat", $"{TexDir}/T_MM_Calaverita_4.png", 0.58f, Vector2.one),
                CreateOrGetTexMat($"{MatDir}/MM_Skull_Yellow.mat", $"{TexDir}/T_MM_Calaverita_5.png", 0.58f, Vector2.one),
                CreateOrGetTexMat($"{MatDir}/MM_Skull_Purple.mat", $"{TexDir}/T_MM_Calaverita_6.png", 0.58f, Vector2.one),
            };
            Material[] syrupMats = new Material[]
            {
                CreateOrGetColorMat($"{MatDir}/MM_Syrup_Amber.mat", new UColor(0.76f, 0.42f, 0.12f), 0.68f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Syrup_Berry.mat", new UColor(0.68f, 0.10f, 0.22f), 0.68f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Syrup_Vanilla.mat", new UColor(0.90f, 0.82f, 0.58f), 0.65f, 0f),
                CreateOrGetColorMat($"{MatDir}/MM_Syrup_Mint.mat", new UColor(0.20f, 0.70f, 0.48f), 0.65f, 0f),
            };

            // Apply ceramic tile floor materials directly to both L-shape shell slabs (ZERO duplicate slab, ZERO Z-fighting!)
            GameObject shellFloor = GameObject.Find("MexicoMagico_Shell_Floor");
            if (shellFloor != null && shellFloor.TryGetComponent<Renderer>(out var floorRend))
            {
                floorRend.sharedMaterial = floorTileMat;
            }
            GameObject shellFloorRear = GameObject.Find("MexicoMagico_Shell_Floor_Rear");
            if (shellFloorRear != null && shellFloorRear.TryGetComponent<Renderer>(out var floorRearRend))
            {
                floorRearRend.sharedMaterial = floorTileRearMat;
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
            BuildZone2SeatingGallery(
                root.transform, warmWoodBarMat, blackMetalMat, pinkShelfMat, whitePlasticMat,
                chalkboardMat, plantGreenMat, leafBrightMat, sensorLedMat, warmBulbMat,
                calaveritaMesh, skullMats, stainlessMat, vitrineGlassMat, darkSmokyGlassMat,
                napkinWhiteMat, sugarGranuleMat, spiceAmberMat, menuCoverMat, menuPagesMat);

            Material stepTileMat = CreateOrGetTexMat($"{MatDir}/MM_StepTile.mat", $"{TexDir}/T_MM_CeramicTileFloor.png", 0.30f, new Vector2(0.65f, 4.1f));
            Material platZ3TileMat = CreateOrGetTexMat($"{MatDir}/MM_PlatformZ3Tile.mat", $"{TexDir}/T_MM_CeramicTileFloor.png", 0.30f, new Vector2(4.6f, 4.1f));
            Material platZ4TileMat = CreateOrGetTexMat($"{MatDir}/MM_PlatformZ4Tile.mat", $"{TexDir}/T_MM_CeramicTileFloor.png", 0.30f, new Vector2(2.1f, 4.1f));

            // 5. Zone 3: 3-Step Tiled Staircase & Raised Mid-Rear Prep (X = -21.20..-24.10m)
            BuildZone3StairsAndPrep(root.transform, stepTileMat, platZ3TileMat, aluminumMat, stainlessMat, blackMetalMat, warmWoodBarMat, breadGoldMat, crateBlueMat, whitePlasticMat, cardboardMat);

            // 6. Zone 4: Rear 2-Step Rise, Partition Wall, Frosted-Glass Back Kitchen Door & Storage Alcove (X = -24.10..-25.60m)
            BuildZone4RearStorageAlcove(root.transform, stepTileMat, platZ4TileMat, aluminumMat, stainlessMat, blackMetalMat, creamWallMat, warmWoodBarMat, frostedKitchenGlassMat, cardboardMat, crateBlueMat, whitePlasticMat, coolFluoMat);

            // 7. Interior Lighting Budget (5 warm + 1 cool rear, zero shadows for smooth FPS)
            BuildInteriorLighting(root.transform);

            // Bind interior lights, emissive fixtures (excluding red sensor LED) & opaque interior surfaces (+ both shell floors)
            Transform doorPivotT = root.transform.Find("StorefrontDoor/MexicoMagico_DoorLeaf_Pivot");
            if (doorPivotT != null && doorPivotT.TryGetComponent<StorefrontDoorScheduleController>(out var doorCtrl))
            {
                Renderer shellFloorRend = shellFloor != null ? shellFloor.GetComponent<Renderer>() : null;
                Renderer shellFloorRearRend = shellFloorRear != null ? shellFloorRear.GetComponent<Renderer>() : null;
                doorCtrl.BindInteriorLightingFromRoot(root.transform, shellFloorRend, shellFloorRearRend);
                EditorUtility.SetDirty(doorCtrl);
            }

            // 8. AI NPC Barista "Cecy" (Cecilia) behind POS counter with custom México Mágico apron & name badge
            BuildCecyBaristaNpc(root.transform, cecyApronMat, cecyApronSkirtMat, cecyApronStrapMat, cecyApronBlackMat, pinkShelfMat);

            // 9. Calm, low-volume ambient café audio (acoustic/bossa loops + soft room tone synced to door schedule)
            BuildMexicoMagicoAmbientAudio(bldgRoot, root.transform);

            Debug.Log("[MexicoMagicoInteriorBuilder] Built complete walkable interior of México Mágico cleanly.");
        }

        private static void BuildMexicoMagicoAmbientAudio(Transform bldgRoot, Transform root)
        {
            AudioClip t1 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/MexicoMagico/mm_cafe_acoustic_01.wav");
            AudioClip t2 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/MexicoMagico/mm_cafe_acoustic_02.wav");
            AudioClip rt = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/MexicoMagico/mm_cafe_room_tone.wav");

            GameObject audioGrp = new GameObject("MexicoMagico_AmbientAudio");
            audioGrp.transform.SetParent(root, false);
            audioGrp.transform.localPosition = Vector3.zero;

            GameObject speakerGo = new GameObject("MexicoMagico_Speaker_Main");
            speakerGo.transform.SetParent(audioGrp.transform, false);
            speakerGo.transform.localPosition = new Vector3(-17.50f, 2.78f, -14.70f);
            AudioSource mainSpeaker = speakerGo.AddComponent<AudioSource>();
            AudioLowPassFilter mainFilter = speakerGo.AddComponent<AudioLowPassFilter>();
            mainFilter.cutoffFrequency = 16500f;

            GameObject rtGo = new GameObject("MexicoMagico_RoomTone");
            rtGo.transform.SetParent(audioGrp.transform, false);
            rtGo.transform.localPosition = new Vector3(-14.20f, 2.50f, -14.80f);
            AudioSource rtSrc = rtGo.AddComponent<AudioSource>();

            Transform doorPivotT = root.Find("StorefrontDoor/MexicoMagico_DoorLeaf_Pivot");
            if (doorPivotT == null && bldgRoot != null)
            {
                doorPivotT = bldgRoot.Find("MexicoMagico_DoorLeaf_Pivot");
            }
            StorefrontDoorScheduleController doorCtrl = doorPivotT != null
                ? doorPivotT.GetComponent<StorefrontDoorScheduleController>()
                : null;

            var audioCtrl = audioGrp.AddComponent<MexicoMagicoAmbientAudioController>();
            AudioClip[] tracks = (t1 != null && t2 != null)
                ? new[] { t1, t2 }
                : (t1 != null ? new[] { t1 } : Array.Empty<AudioClip>());
            audioCtrl.Configure(tracks, rt, mainSpeaker, mainFilter, rtSrc, doorCtrl);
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
            GameObject doorGlassGo = CreateBox("MM_DoorLeaf_Glass", pivot.transform, new Vector3(0f, 1.09f, -0.45f), new Vector3(0.025f, 1.94f, 0.80f), clearGlassMat, keepCollider: true);

            // Schedule-driven door controller bound to authoritative World Core hours ("cafe:mexico-magico")
            var doorCtrl = pivot.AddComponent<StorefrontDoorScheduleController>();
            doorCtrl.linkedBusinessId = "cafe:mexico-magico";
            doorCtrl.businessStatusPollIntervalSeconds = 5.0f;
            doorCtrl.openLocalYaw = 88.0f;
            doorCtrl.closedLocalYaw = 0.0f;
            doorCtrl.swingSpeedDegreesPerSecond = 110.0f;
            doorCtrl.protectPlayerInteriorExit = true;
            doorCtrl.interiorSafeBoundsCenter = new Vector3(-18.88f, 1.50f, -14.85f);
            doorCtrl.interiorSafeBoundsSize = new Vector3(13.56f, 3.00f, 2.70f);
            doorCtrl.doorLeafCollider = doorGlassGo.GetComponent<Collider>();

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
            float frontLenX = Mathf.Abs(FrontStepX - (-12.02f)); // 3.43m (X = -15.45..-12.02)
            float frontMidX = 0.5f * (-12.02f + FrontStepX);     // -13.735m
            float rearLenX = Mathf.Abs(RearInnerWallX - FrontStepX); // 10.15m (X = -25.60..-15.45)
            float rearMidX = 0.5f * (FrontStepX + RearInnerWallX);   // -20.525m
            float frontW = NorthInnerZ - SouthInnerZ;            // 2.64m
            float rearW = NorthInnerZ - RearSouthInnerZ;         // 1.85m

            // Seamless varnished golden pine plywood ceiling liner split cleanly for L-shaped café (8mm below 3.00m roof)
            CreateBox("MM_Ceiling_PlywoodLiner", g,
                new Vector3(frontMidX, 2.990f, CenterZ), new Vector3(frontLenX, 0.012f, frontW - 0.01f), plywoodMat);
            CreateBox("MM_Ceiling_PlywoodLiner_Rear", g,
                new Vector3(rearMidX, 2.990f, RearCenterZ), new Vector3(rearLenX, 0.012f, rearW - 0.01f), plywoodMat);

            // SOUTH WALL FRONT (Zone 1 barista pocket, X = -15.45..-12.02, Z = -16.156m)
            CreateBox("MM_SouthWall_Wainscot", g,
                new Vector3(frontMidX, 0.75f, SouthInnerZ + 0.014f), new Vector3(frontLenX, 1.10f, 0.016f), blackWainscotMat);
            CreateBox("MM_SouthWall_TurquoiseBrick", g,
                new Vector3(frontMidX, 2.14f, SouthInnerZ + 0.014f), new Vector3(frontLenX, 1.68f, 0.016f), brickTurqMat);

            // SOUTH WALL REAR (Zones 2-4 narrow real 1.85m hallway, X = -25.60..-15.45, Z = -15.366m)
            CreateBox("MM_SouthWall_Wainscot_Rear", g,
                new Vector3(rearMidX, 0.75f, RearSouthInnerZ + 0.014f), new Vector3(rearLenX, 1.10f, 0.016f), blackWainscotMat);
            CreateBox("MM_SouthWall_TurquoiseBrick_Rear", g,
                new Vector3(rearMidX, 2.14f, RearSouthInnerZ + 0.014f), new Vector3(rearLenX, 1.68f, 0.016f), brickTurqMat);

            // Step-in West return wall lining strictly East of MexicoMagico_Shell_StepWall (-15.37, facing East +X inside café, Z = -16.16..-15.37)
            CreateBox("MM_SouthWall_StepWainscot", g,
                new Vector3(FrontStepX + 0.088f, 0.75f, -15.765f), new Vector3(0.016f, 1.10f, 0.79f), blackWainscotMat);
            CreateBox("MM_SouthWall_StepBrick", g,
                new Vector3(FrontStepX + 0.088f, 2.14f, -15.765f), new Vector3(0.016f, 1.68f, 0.79f), brickTurqMat);

            // NORTH WALL (Right looking West, Z = -13.544m): glossy black wainscot + vibrant ROSA MEXICANO brick
            CreateBox("MM_NorthWall_Wainscot", g,
                new Vector3(midX, 0.72f, NorthInnerZ - 0.014f), new Vector3(lenX, 1.04f, 0.016f), blackWainscotMat);
            // Stepped wainscot trim along Zones 3 & 4 (sits strictly above Y=1.24m -> zero Z-fighting!)
            CreateBox("MM_NorthWall_Wainscot_Raised", g,
                new Vector3(-23.80f, 1.39f, NorthInnerZ - 0.016f), new Vector3(3.56f, 0.30f, 0.014f), blackWainscotMat);
            CreateBox("MM_NorthWall_PinkBrick", g,
                new Vector3(midX, 2.115f, NorthInnerZ - 0.014f), new Vector3(lenX, 1.73f, 0.016f), brickPinkMat);

            // Rear West cream wall liner (X = -25.585m, narrowed to real 1.85m hallway!)
            CreateBox("MM_RearWall_Cream", g,
                new Vector3(RearInnerWallX + 0.014f, 1.60f, RearCenterZ), new Vector3(0.016f, 2.78f, rearW - 0.01f), creamWallMat);

            // White electrical outlets along the wood bar backsplash (Rear South wall)
            float[] outletXs = new float[] { -16.20f, -18.00f, -19.80f };
            for (int i = 0; i < outletXs.Length; i++)
            {
                CreateBox($"MM_Outlet_{i}", g,
                    new Vector3(outletXs[i], 1.24f, RearSouthInnerZ + 0.028f), new Vector3(0.11f, 0.075f, 0.018f), whitePlasticMat);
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
                new Vector3(-25.00f, 2.965f, RearCenterZ), new Vector3(0.14f, 0.032f, 1.15f), whitePlasticMat);
            CreateBox("MM_Zone4_FluorescentTube", g,
                new Vector3(-25.00f, 2.942f, RearCenterZ), new Vector3(0.06f, 0.018f, 1.05f), coolFluoMat);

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

            // Official verified standing anchor for AI NPC barista on wooden step behind counter (facing North +Z)
            var baristaAnchor = new GameObject("MexicoMagico_BaristaStation");
            baristaAnchor.transform.SetParent(g, false);
            baristaAnchor.transform.localPosition = new Vector3(-13.38f, FloorTopY + 0.18f, -15.36f);
            baristaAnchor.transform.localRotation = Quaternion.identity;

            // Sturdy varnished wooden barista step/platform (0.92m × 0.44m × 0.18m high -> top Y = 0.38m)
            // so Cecy stands clearly visible above the POS counter and can step down/up behind it.
            float stepTopY = FloorTopY + 0.18f;
            CreateBox("MM_BaristaWoodStep_Deck", g,
                new Vector3(-13.38f, stepTopY - 0.018f, -15.32f), new Vector3(0.92f, 0.036f, 0.44f), warmWoodMat, keepCollider: true);
            CreateBox("MM_BaristaWoodStep_SideE", g,
                new Vector3(-12.95f, FloorTopY + 0.072f, -15.32f), new Vector3(0.05f, 0.144f, 0.42f), warmWoodMat, keepCollider: true);
            CreateBox("MM_BaristaWoodStep_SideW", g,
                new Vector3(-13.81f, FloorTopY + 0.072f, -15.32f), new Vector3(0.05f, 0.144f, 0.42f), warmWoodMat, keepCollider: true);
            CreateBox("MM_BaristaWoodStep_RearKick", g,
                new Vector3(-13.38f, FloorTopY + 0.072f, -15.515f), new Vector3(0.84f, 0.144f, 0.035f), blackMetalMat);
            CreateBox("MM_BaristaWoodStep_FrontKick", g,
                new Vector3(-13.38f, FloorTopY + 0.072f, -15.125f), new Vector3(0.84f, 0.144f, 0.035f), blackMetalMat);
            CreateBox("MM_BaristaWoodStep_EdgeStrip", g,
                new Vector3(-13.38f, stepTopY + 0.002f, -15.53f), new Vector3(0.92f, 0.005f, 0.024f), aluminumMat);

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
            Material warmBulbMat, Mesh calaveritaMesh, Material[] skullMats,
            Material stainlessMat, Material vitrineGlassMat, Material darkSmokyGlassMat,
            Material napkinWhiteMat, Material sugarGranuleMat, Material spiceAmberMat,
            Material menuCoverMat, Material menuPagesMat)
        {
            Transform g = CreateGroup("Zone2_SeatingGallery", root);

            // Unified invisible collider covering bar + tucked stools cleanly (leaves Z = -14.52..-13.53 = 0.99m clear!)
            GameObject unifiedCol = new GameObject("MM_Zone2_BarAndStools_Collider");
            unifiedCol.transform.SetParent(g, false);
            unifiedCol.transform.localPosition = new Vector3(-18.25f, FloorTopY + 0.56f, -14.95f);
            var bc = unifiedCol.AddComponent<BoxCollider>();
            bc.size = new Vector3(5.36f, 1.12f, 0.86f); // X = -20.93..-15.57, Z = -15.38..-14.52

            // Natural varnished wood bar counter (5.30m long x 0.46m deep inside real 1.85m hallway!)
            CreateBox("MM_WoodBar_Slab", g,
                new Vector3(-18.25f, FloorTopY + 0.88f, -15.15f), new Vector3(5.30f, 0.08f, 0.46f), warmWoodBarMat);
            CreateBox("MM_WoodBar_EastLeg", g,
                new Vector3(-15.64f, FloorTopY + 0.44f, -15.15f), new Vector3(0.08f, 0.88f, 0.44f), warmWoodBarMat);
            CreateBox("MM_WoodBar_WestLeg", g,
                new Vector3(-20.86f, FloorTopY + 0.44f, -15.15f), new Vector3(0.08f, 0.88f, 0.44f), warmWoodBarMat);
            CreateBox("MM_WoodBar_MidSupport", g,
                new Vector3(-18.25f, FloorTopY + 0.44f, -15.33f), new Vector3(5.20f, 0.88f, 0.04f), blackMetalMat);

            // Countertop condiments (classic glass sugar pourers, matte-black napkin dispensers, spiral MENÚ notebooks, decorative calaveritas)
            float barTopY = FloorTopY + 0.92f;
            float[] propXs = new float[] { -16.30f, -17.90f, -19.50f };
            float[] menuYaws = new float[] { -7f, 6f, -5f };
            for (int p = 0; p < propXs.Length; p++)
            {
                CreateSugarDispenser(g, $"MM_SugarDispenser_{p}",
                    new Vector3(propXs[p], barTopY, -15.20f), vitrineGlassMat, sugarGranuleMat, stainlessMat);
                CreateNapkinDispenser(g, $"MM_NapkinDispenser_{p}",
                    new Vector3(propXs[p] + 0.24f, barTopY, -15.17f), blackMetalMat, darkSmokyGlassMat, napkinWhiteMat);
                CreateSpiralMenuNotebook(g, $"MM_SpiralMenu_{p}",
                    new Vector3(propXs[p] - 0.22f, barTopY, -15.11f), menuYaws[p], blackMetalMat, menuPagesMat, menuCoverMat);
            }
            // Mini salt & pepper shaker pair clearly spaced to the East of the first napkin dispenser (matching the real photo foreground)
            CreateMiniShaker(g, "MM_SaltShaker_0", new Vector3(-15.90f, barTopY, -15.19f), vitrineGlassMat, sugarGranuleMat, stainlessMat);
            CreateMiniShaker(g, "MM_PepperShaker_0", new Vector3(-15.84f, barTopY, -15.19f), vitrineGlassMat, spiceAmberMat, stainlessMat);

            CreateDecorativeSkull(g, "MM_Bar_SkullMug_0", new Vector3(-17.10f, barTopY, -15.20f), calaveritaMesh, skullMats[0], 0.90f);
            CreateDecorativeSkull(g, "MM_Bar_SkullMug_1", new Vector3(-20.15f, barTopY, -15.20f), calaveritaMesh, skullMats[1], 0.90f);

            // 6 Black Industrial Tolix-Style Metal Barstools tucked cleanly in front of the bar
            float[] stoolXs = new float[] { -16.10f, -16.95f, -17.80f, -18.65f, -19.50f, -20.35f };
            for (int i = 0; i < stoolXs.Length; i++)
            {
                CreateBarstool(g, $"MM_Barstool_{i}", new Vector3(stoolXs[i], FloorTopY, -14.74f), blackMetalMat);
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
                    new Vector3(shelfXs[i], shelfHeights[i], RearSouthInnerZ + 0.13f),
                    new Vector3(0.36f, 0.032f, 0.24f), shMat);

                bool isPlant = (i % 3 == 2); // 5-6 plants, 10-11 sugar skulls!
                if (isPlant)
                {
                    CreateSmallPottedPlant(g, $"MM_GalleryPlant_{i}",
                        new Vector3(shelfXs[i], shelfHeights[i] + 0.016f, RearSouthInnerZ + 0.13f),
                        i % 2 == 0 ? whitePlasticMat : blackMetalMat,
                        i % 4 == 0 ? leafBrightMat : plantGreenMat);
                }
                else
                {
                    CreateDecorativeSkull(g, $"MM_GallerySkull_{i}",
                        new Vector3(shelfXs[i], shelfHeights[i] + 0.016f, RearSouthInnerZ + 0.13f),
                        calaveritaMesh, skullMats[i % skullMats.Length], 1.0f);
                }
            }

            // 3 Black Wire-Cage Edison Pendant Lamps hanging cleanly above the seating bar (clear of floating shelves)
            CreateCagePendantLamp(g, "MM_Pendant_Z2_0", new Vector3(-16.65f, 2.28f, -14.68f), blackMetalMat, warmBulbMat);
            CreateCagePendantLamp(g, "MM_Pendant_Z2_1", new Vector3(-18.40f, 2.28f, -14.68f), blackMetalMat, warmBulbMat);
            CreateCagePendantLamp(g, "MM_Pendant_Z2_2", new Vector3(-20.15f, 2.28f, -14.68f), blackMetalMat, warmBulbMat);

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
            float innerW = NorthInnerZ - RearSouthInnerZ; // 1.85m

            // 3 ceramic-tiled steps (0.28m tread × 0.15m rise -> Y = 0.35, 0.50, 0.65)
            for (int st = 0; st < 3; st++)
            {
                float topY = FloorTopY + (st + 1) * 0.15f;
                float h = topY - FloorTopY;
                float xCenter = -21.34f - st * 0.28f;
                CreateBox($"MM_Zone3_Step_{st}", g,
                    new Vector3(xCenter, FloorTopY + h * 0.5f, RearCenterZ),
                    new Vector3(0.28f, h, innerW - 0.01f), stepTileMat, keepCollider: true);
                CreateBox($"MM_Zone3_StepNosing_{st}", g,
                    new Vector3(xCenter + 0.135f, topY + 0.004f, RearCenterZ),
                    new Vector3(0.024f, 0.008f, innerW - 0.01f), aluminumMat);
            }

            // Raised mid-rear platform (X = -22.04..-24.10, top Y = 0.65m)
            float platTopY = 0.65f;
            CreateBox("MM_Zone3_RaisedPlatform", g,
                new Vector3(-23.07f, FloorTopY + (platTopY - FloorTopY) * 0.5f, RearCenterZ),
                new Vector3(2.06f, platTopY - FloorTopY, innerW - 0.01f), platformTileMat, keepCollider: true);

            // Stainless rolling bakery/prep rack with bagged Pan de Muerto (South/left side -> >1.20m clear North walkway!)
            float rX = -22.52f;
            float rZ = -15.07f;
            CreateBox("MM_RollingRack_Col", g, new Vector3(rX, platTopY + 0.52f, rZ), new Vector3(0.62f, 1.04f, 0.58f), stainlessMat, keepCollider: true);
            UnityEngine.Object.DestroyImmediate(g.Find("MM_RollingRack_Col").GetComponent<MeshRenderer>());
            float[] rxp = new float[] { rX - 0.28f, rX + 0.28f };
            float[] rzp = new float[] { rZ - 0.25f, rZ + 0.25f };
            foreach (float x in rxp)
                foreach (float z in rzp)
                    CreateBox($"MM_RackPost_{x:F2}_{z:F2}", g, new Vector3(x, platTopY + 0.52f, z), new Vector3(0.03f, 1.04f, 0.03f), stainlessMat);
            for (int sh = 0; sh < 3; sh++)
            {
                float sy = platTopY + 0.24f + sh * 0.36f;
                CreateBox($"MM_RackShelf_{sh}", g, new Vector3(rX, sy, rZ), new Vector3(0.60f, 0.025f, 0.54f), stainlessMat);
                if (sh == 1)
                {
                    for (int b = 0; b < 3; b++)
                    {
                        var pan = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        pan.name = $"MM_PanDeMuerto_{b}";
                        pan.transform.SetParent(g, false);
                        pan.transform.localPosition = new Vector3(rX - 0.14f + b * 0.15f, sy + 0.075f, rZ - 0.10f);
                        pan.transform.localScale = new Vector3(0.14f, 0.09f, 0.14f);
                        SetMat(pan, breadGoldMat);
                        UnityEngine.Object.DestroyImmediate(pan.GetComponent<Collider>());
                    }
                    CreateBox("MM_Rack_Crate", g, new Vector3(rX, sy + 0.12f, rZ + 0.13f), new Vector3(0.40f, 0.20f, 0.22f), crateBlueMat);
                }
                else if (sh == 0)
                {
                    CreateBox("MM_Rack_Tub", g, new Vector3(rX, sy + 0.11f, rZ), new Vector3(0.44f, 0.18f, 0.38f), whitePlasticMat);
                }
                else
                {
                    CreateBox("MM_Rack_TopMixer", g, new Vector3(rX, sy + 0.16f, rZ - 0.06f), new Vector3(0.32f, 0.30f, 0.28f), stainlessMat);
                }
            }

            // Black cylindrical trash bin right beside the steps
            var bin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bin.name = "MM_Zone3_TrashBin";
            bin.transform.SetParent(g, false);
            bin.transform.localPosition = new Vector3(-23.02f, platTopY + 0.26f, -14.88f);
            bin.transform.localScale = new Vector3(0.28f, 0.26f, 0.28f);
            SetMat(bin, blackMetalMat);

            // Chrome beverage/crepe prep counter further west (X = -23.15..-24.04, Z = -15.36..-14.82)
            CreateBox("MM_Zone3_PrepCounter", g,
                new Vector3(-23.60f, platTopY + 0.44f, -15.09f), new Vector3(0.88f, 0.88f, 0.54f), stainlessMat, keepCollider: true);
            CreateBox("MM_Zone3_PrepShelf1", g,
                new Vector3(-23.60f, platTopY + 1.48f, -15.22f), new Vector3(0.88f, 0.03f, 0.24f), warmWoodMat);
            CreateBox("MM_Zone3_PrepShelf2", g,
                new Vector3(-23.60f, platTopY + 1.88f, -15.22f), new Vector3(0.88f, 0.03f, 0.24f), warmWoodMat);
            for (int j = 0; j < 4; j++)
            {
                CreateBox($"MM_Zone3_SupplyBox_{j}", g,
                    new Vector3(-23.90f + j * 0.20f, platTopY + 1.60f, -15.22f), new Vector3(0.14f, 0.20f, 0.14f),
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
            float innerW = NorthInnerZ - RearSouthInnerZ; // 1.85m

            // 2 tiled steps (X = -24.10..-24.62 -> Y = 0.80, 0.95)
            for (int st = 0; st < 2; st++)
            {
                float topY = 0.65f + (st + 1) * 0.15f;
                float h = topY - FloorTopY;
                float xCenter = -24.23f - st * 0.26f;
                CreateBox($"MM_Zone4_Step_{st}", g,
                    new Vector3(xCenter, FloorTopY + h * 0.5f, RearCenterZ),
                    new Vector3(0.26f, h, innerW - 0.01f), stepTileMat, keepCollider: true);
                CreateBox($"MM_Zone4_StepNosing_{st}", g,
                    new Vector3(xCenter + 0.125f, topY + 0.004f, RearCenterZ),
                    new Vector3(0.024f, 0.008f, innerW - 0.01f), aluminumMat);
            }

            // Raised alcove floor (X = -24.62..-25.60, top Y = 0.95m)
            float alcoveY = 0.95f;
            CreateBox("MM_Zone4_AlcoveFloor", g,
                new Vector3(-25.11f, FloorTopY + (alcoveY - FloorTopY) * 0.5f, RearCenterZ),
                new Vector3(0.98f, alcoveY - FloorTopY, innerW - 0.01f), alcoveTileMat, keepCollider: true);

            // --- REAR PARTITION WALL AT X = -24.64m (matches Aug 2018 & Oct 2026 inside real 1.85m width!) ---
            float partX = -24.64f;
            // Left/South solid wall (Z = -15.38..-14.48m, width 0.90m, Y = 0.95..3.00m)
            CreateBox("MM_RearPartition_SouthWall", g,
                new Vector3(partX, 1.975f, -14.93f), new Vector3(0.09f, 2.05f, 0.90f), creamWallMat, keepCollider: true);

            // 3 warm wooden kitchen shelves on East face of partition wall
            for (int ks = 0; ks < 3; ks++)
            {
                float ksy = alcoveY + 0.72f + ks * 0.36f;
                CreateBox($"MM_RearPartition_Shelf_{ks}", g,
                    new Vector3(partX + 0.14f, ksy, -14.93f), new Vector3(0.22f, 0.03f, 0.78f), warmWoodMat);
                for (int j = 0; j < 3; j++)
                {
                    CreateBox($"MM_RearKitchenJar_{ks}_{j}", g,
                        new Vector3(partX + 0.14f, ksy + 0.10f, -15.18f + j * 0.25f),
                        new Vector3(0.11f, 0.17f, 0.11f),
                        (ks + j) % 3 == 0 ? whitePlasticMat : ((ks + j) % 3 == 1 ? cardboardMat : crateBlueMat));
                }
            }

            // Right/North framed doorway (Z = -14.48..-13.56m, width 0.92m, Y = 0.95..2.92m)
            CreateBox("MM_BackKitchenDoor_Header", g,
                new Vector3(partX, 2.96f, -14.02f), new Vector3(0.09f, 0.08f, 0.92f), creamWallMat, keepCollider: true);
            CreateBox("MM_BackKitchenDoor_Frame_S", g,
                new Vector3(partX, 1.935f, -14.46f), new Vector3(0.10f, 1.97f, 0.05f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_Frame_N", g,
                new Vector3(partX, 1.935f, -13.58f), new Vector3(0.10f, 1.97f, 0.05f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_Frame_Top", g,
                new Vector3(partX, 2.90f, -14.02f), new Vector3(0.10f, 0.05f, 0.92f), blackMetalMat);

            // Closed Translucent Frosted-Glass Back Kitchen/Storage Door Leaf
            Transform dLeaf = CreateGroup("MM_BackKitchenDoor_Leaf", g);
            dLeaf.localPosition = new Vector3(partX, alcoveY, -14.02f);
            CreateBox("MM_BackKitchenDoor_StileS", dLeaf, new Vector3(0f, 0.96f, -0.38f), new Vector3(0.045f, 1.92f, 0.06f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_StileN", dLeaf, new Vector3(0f, 0.96f, 0.38f), new Vector3(0.045f, 1.92f, 0.06f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_TopRail", dLeaf, new Vector3(0f, 1.88f, 0f), new Vector3(0.045f, 0.08f, 0.82f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_BotRail", dLeaf, new Vector3(0f, 0.08f, 0f), new Vector3(0.045f, 0.14f, 0.82f), blackMetalMat);
            CreateBox("MM_BackKitchenDoor_FrostedGlass", dLeaf, new Vector3(0f, 0.98f, 0f), new Vector3(0.022f, 1.72f, 0.70f), frostedGlassMat, keepCollider: true);
            CreateBox("MM_BackKitchenDoor_Handle", dLeaf, new Vector3(0.05f, 0.92f, -0.31f), new Vector3(0.04f, 0.03f, 0.12f), aluminumMat);

            // Steel wire storage rack behind frosted glass against rear West wall (X = -25.38, fits Z = -15.30..-13.60)
            float rkX = -25.38f;
            CreateBox("MM_StorageRack_Col", g, new Vector3(rkX, alcoveY + 0.85f, RearCenterZ), new Vector3(0.38f, 1.70f, 1.70f), stainlessMat, keepCollider: true);
            UnityEngine.Object.DestroyImmediate(g.Find("MM_StorageRack_Col").GetComponent<MeshRenderer>());
            float[] postsZ = new float[] { RearCenterZ - 0.81f, RearCenterZ - 0.27f, RearCenterZ + 0.27f, RearCenterZ + 0.81f };
            foreach (float pz in postsZ)
            {
                CreateBox($"MM_StorePost_F_{pz:F2}", g, new Vector3(rkX + 0.17f, alcoveY + 0.85f, pz), new Vector3(0.025f, 1.70f, 0.025f), stainlessMat);
                CreateBox($"MM_StorePost_B_{pz:F2}", g, new Vector3(rkX - 0.17f, alcoveY + 0.85f, pz), new Vector3(0.025f, 1.70f, 0.025f), stainlessMat);
            }
            for (int sh = 0; sh < 4; sh++)
            {
                float sy = alcoveY + 0.18f + sh * 0.44f;
                CreateBox($"MM_StoreShelf_{sh}", g, new Vector3(rkX, sy, RearCenterZ), new Vector3(0.36f, 0.022f, 1.66f), stainlessMat);
                for (int b = 0; b < 3; b++)
                {
                    float bz = RearCenterZ - 0.52f + b * 0.52f;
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
                (-16.60f, 2.62f, -14.45f, new UColor(1.0f, 0.88f, 0.70f), 0.95f, 5.8f),
                (-18.80f, 2.62f, -14.45f, new UColor(1.0f, 0.88f, 0.70f), 0.95f, 5.8f),
                (-20.90f, 2.62f, -14.45f, new UColor(1.0f, 0.88f, 0.70f), 0.90f, 5.8f),
                (-23.00f, 2.65f, -14.45f, new UColor(1.0f, 0.91f, 0.76f), 0.95f, 5.5f),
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
        // 8. AI NPC BARISTA — "CECY" (CECILIA) WITH CUSTOM MÉXICO MÁGICO APRON
        // =========================================================================

        private static void BuildCecyBaristaNpc(
            Transform root, Material apronFrontMat, Material apronSkirtMat, Material apronStrapMat, Material apronFabricMat, Material pinkTrimMat)
        {
            Transform g = CreateGroup("BaristaNpc", root);

            var cecyGo = new GameObject("Cecy_MexicoMagico_Attendant");
            cecyGo.transform.SetParent(g, false);
            cecyGo.transform.localPosition = new Vector3(-13.38f, FloorTopY + 0.18f, -15.36f); // Elevated on wooden barista step!
            cecyGo.transform.localRotation = Quaternion.identity; // Faces North (+Z) toward customer aisle

            var bobble = cecyGo.AddComponent<BobbleheadCharacter>();
            bobble.Initialize(BobbleheadConfig.CreateCecyMexicoMagicoConfig());
            bobble.BuildCharacter();

            var anim = cecyGo.AddComponent<BobbleheadAnimator>();
            anim.SetAttendantMode(true);
            anim.SetExternalControllerActive(false);
            anim.CacheInitialPoses(true);
            anim.ForcePoseDirect();

            // Attach continuous full knee-length kitchen apron (chest bib + proud shoulder straps + waist belt + knee skirt)
            if (bobble.Torso != null)
            {
                Mesh apronBibMesh = EnsureCecyApronBibMeshAsset($"{MatDir}/MM_CecyApronBib.asset");
                var bibGo = new GameObject("MM_CecyApron_Front");
                bibGo.transform.SetParent(bobble.Torso, false);
                bibGo.transform.localPosition = Vector3.zero;
                bibGo.transform.localRotation = Quaternion.identity;
                var mf = bibGo.AddComponent<MeshFilter>();
                mf.sharedMesh = apronBibMesh;
                var mr = bibGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = apronFrontMat;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;

                // Smooth extruded Catmull-Rom 3D fabric ribbon mesh for both left & right shoulder straps (tirantes)
                // Runs seamlessly from front bib -> over shoulders -> down entire back into the waist belt!
                Mesh strapsMesh = EnsureCecyApronStrapsMeshAsset($"{MatDir}/MM_CecyApronStraps.asset");
                var strapsGo = new GameObject("MM_CecyApron_Straps");
                strapsGo.transform.SetParent(bobble.Torso, false);
                strapsGo.transform.localPosition = Vector3.zero;
                strapsGo.transform.localRotation = Quaternion.identity;
                var stmf = strapsGo.AddComponent<MeshFilter>();
                stmf.sharedMesh = strapsMesh;
                var stmr = strapsGo.AddComponent<MeshRenderer>();
                stmr.sharedMaterial = apronStrapMat;
                stmr.shadowCastingMode = ShadowCastingMode.On;
                stmr.receiveShadows = true;

                // Waist wrap belt + rosa mexicano trim strip + rear tie bow seamlessly joining bib & skirt
                var belt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                belt.name = "MM_CecyApron_WaistBelt";
                belt.transform.SetParent(bobble.Torso, false);
                belt.transform.localPosition = new Vector3(0f, -0.160f, 0f);
                belt.transform.localScale = new Vector3(0.390f, 0.024f, 0.326f);
                SetMat(belt, apronFabricMat);
                UnityEngine.Object.DestroyImmediate(belt.GetComponent<Collider>());

                var beltTrim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beltTrim.name = "MM_CecyApron_WaistTrim";
                beltTrim.transform.SetParent(bobble.Torso, false);
                beltTrim.transform.localPosition = new Vector3(0f, -0.160f, 0f);
                beltTrim.transform.localScale = new Vector3(0.394f, 0.007f, 0.330f);
                SetMat(beltTrim, pinkTrimMat);
                UnityEngine.Object.DestroyImmediate(beltTrim.GetComponent<Collider>());

                CreateBox("MM_CecyApron_BackBow", bobble.Torso,
                    new Vector3(0f, -0.160f, -0.172f), new Vector3(0.115f, 0.050f, 0.026f), pinkTrimMat);
            }

            if (bobble.Pelvis != null)
            {
                // Knee-length apron skirt wrapping front half of waist down to knee height with front pocket & hem trim
                Mesh skirtMesh = EnsureCecyApronSkirtMeshAsset($"{MatDir}/MM_CecyApronSkirt.asset");
                var skirtGo = new GameObject("MM_CecyApron_Skirt");
                skirtGo.transform.SetParent(bobble.Pelvis, false);
                skirtGo.transform.localPosition = Vector3.zero;
                skirtGo.transform.localRotation = Quaternion.identity;
                var smf = skirtGo.AddComponent<MeshFilter>();
                smf.sharedMesh = skirtMesh;
                var smr = skirtGo.AddComponent<MeshRenderer>();
                smr.sharedMaterial = apronSkirtMat;
                smr.shadowCastingMode = ShadowCastingMode.On;
                smr.receiveShadows = true;
            }

            // Solid capsule collider aligned with her standing body (never protrudes into POS counter)
            var cap = cecyGo.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.84f, 0f);
            cap.radius = 0.24f;
            cap.height = 1.66f;

            // InteractionPoint bound to canonical World Core BusinessAttendantId
            var point = cecyGo.AddComponent<InteractionPoint>();
            point.category = InteractionCategory.StorefrontAttendant;
            point.characterId = MexicoMagicoBaristaController.CharacterId;
            point.characterName = "Cecy";
            point.characterRole = "Barista · México Mágico";
            point.avatar = "[Cecy]";
            point.actorArchetype = "business_attendant";
            point.hasEmploymentSchedule = true;
            point.canEnterOffDuty = true;
            point.isWitness = false;
            point.canInteract = true;
            point.interactionRadius = 2.35f; // Strictly front counter interior zone (never through glass or from back stairs!)
            point.landmarkId = "cafe:mexico-magico";
            point.title = "Cecy — México Mágico";
            point.subtitle = "Barista y encargada virtual · Dom–Jue 8–22h, Vie–Sáb 8–24h";
            point.address = "Av. Benito Juárez 832, Centro, 32000 Juárez, Chih., México";
            point.description = "Barista virtual de México Mágico detrás del mostrador. Te recibe con una sonrisa, comparte horarios oficiales y atiende pedidos simulados del menú.";
            point.suggestedPromptsEn = new[]
            {
                "What are the operating hours for México Mágico?",
                "Is México Mágico open right now?",
                "What do you recommend from the México Mágico menu?",
                "Where is México Mágico located on Avenida Juárez?"
            };
            point.suggestedPromptsEs = new[]
            {
                "¿Cuáles son los horarios de atención de México Mágico?",
                "¿Está abierto México Mágico ahorita?",
                "¿Qué me recomiendas del menú de México Mágico?",
                "¿Dónde está ubicado México Mágico en la Avenida Juárez?"
            };

            var ctrl = cecyGo.AddComponent<MexicoMagicoBaristaController>();
            ctrl.Configure(bobble, anim, point, cap);
        }

        private static Mesh EnsureCecyApronStrapsMeshAsset(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "MM_CecyApronStraps" };
                AssetDatabase.CreateAsset(mesh, assetPath);
            }

            const float tTop = 0.204f, tBot = 0.174f, tH = 0.34f;
            Vector3 TorsoSurf(float t, float phiDeg, float extraClear)
            {
                float y = Mathf.Lerp(-tH * 0.5f, tH * 0.5f, t);
                float pt = t < 0.86f ? Mathf.Pow(t / 0.86f, 0.85f) : Mathf.Lerp(1.0f, 0.74f, (t - 0.86f) / 0.14f);
                float rx = Mathf.Lerp(tBot, tTop * 1.08f, pt);
                float rz = Mathf.Lerp(tBot * 0.82f, tTop * 0.76f, pt);
                if (t > 0.28f && t < 0.88f)
                {
                    float cb = Mathf.Sin((t - 0.28f) / 0.60f * Mathf.PI) * 0.020f;
                    rz += cb;
                    rx += cb * 0.55f;
                }
                float phi = phiDeg * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(phi) * (rx + extraClear), y, Mathf.Cos(phi) * (rz + extraClear));
            }

            Vector3 EvalCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
            {
                float t2 = t * t;
                float t3 = t2 * t;
                return 0.5f * ((2f * p1) +
                    (-p0 + p2) * t +
                    (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                    (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            const float halfW = 0.016f;   // 3.2cm wide tailored strap
            const float halfT = 0.004f;   // 0.8cm crisp fabric thickness
            const int samplesPerSeg = 6;
            const float clear = 0.012f;

            float[] sideSigns = { -1f, 1f };
            foreach (float sx in sideSigns)
            {
                // 8 smooth control points hugging exact Feminine torso contour from bib -> shoulder -> waist belt
                Vector3[] ctrl =
                {
                    TorsoSurf(0.70f, sx * 30f, clear),          // 0: Tucked cleanly inside top of front bib
                    TorsoSurf(0.84f, sx * 31f, clear + 0.002f), // 1: Upper chest curve
                    TorsoSurf(0.95f, sx * 36f, clear + 0.003f), // 2: Front collarbone rise
                    new Vector3(sx * 0.114f, 0.181f, 0.042f),   // 3: Front shoulder crest
                    new Vector3(sx * 0.116f, 0.183f, -0.028f),  // 4: Shoulder apex (proud of blouse!)
                    TorsoSurf(0.92f, sx * 144f, clear + 0.003f),// 5: Rear shoulder curve
                    TorsoSurf(0.55f, sx * 149f, clear + 0.004f),// 6: Mid-back
                    TorsoSurf(0.01f, sx * 152f, clear + 0.003f),// 7: Anchored squarely inside back waist belt!
                };

                var spine = new List<Vector3>();
                for (int i = 0; i < ctrl.Length - 1; i++)
                {
                    Vector3 p0 = ctrl[Mathf.Max(0, i - 1)];
                    Vector3 p1 = ctrl[i];
                    Vector3 p2 = ctrl[i + 1];
                    Vector3 p3 = ctrl[Mathf.Min(ctrl.Length - 1, i + 2)];
                    int steps = i == ctrl.Length - 2 ? samplesPerSeg : samplesPerSeg - 1;
                    for (int s = 0; s <= steps; s++)
                    {
                        float t = s / (float)samplesPerSeg;
                        if (i < ctrl.Length - 2 && s == samplesPerSeg) continue;
                        spine.Add(EvalCatmullRom(p0, p1, p2, p3, t));
                    }
                }

                int count = spine.Count;
                var oL = new Vector3[count];
                var oR = new Vector3[count];
                var iL = new Vector3[count];
                var iR = new Vector3[count];

                for (int i = 0; i < count; i++)
                {
                    Vector3 prev = spine[Mathf.Max(0, i - 1)];
                    Vector3 next = spine[Mathf.Min(count - 1, i + 1)];
                    Vector3 tang = (next - prev).normalized;
                    // Strictly outward everywhere on front (+Z), shoulder (+Y), and back (-Z) with zero flip/twist!
                    Vector3 outN = Vector3.Cross(Vector3.right, tang).normalized;
                    Vector3 side = Vector3.Cross(tang, outN).normalized;

                    Vector3 c = spine[i];
                    oL[i] = c + outN * halfT - side * halfW;
                    oR[i] = c + outN * halfT + side * halfW;
                    iL[i] = c - outN * halfT - side * halfW;
                    iR[i] = c - outN * halfT + side * halfW;
                }

                void AddStrip(Vector3[] edgeA, Vector3[] edgeB, float uA, float uB, bool flipWinding)
                {
                    int baseIdx = verts.Count;
                    for (int i = 0; i < count; i++)
                    {
                        float v = i / (float)(count - 1);
                        verts.Add(edgeA[i]);
                        uvs.Add(new Vector2(uA, v));
                        verts.Add(edgeB[i]);
                        uvs.Add(new Vector2(uB, v));
                    }
                    for (int i = 0; i < count - 1; i++)
                    {
                        int a = baseIdx + i * 2;
                        int b = a + 1;
                        int c = a + 2;
                        int d = a + 3;
                        if (!flipWinding)
                        {
                            tris.Add(a); tris.Add(b); tris.Add(c);
                            tris.Add(b); tris.Add(d); tris.Add(c);
                        }
                        else
                        {
                            tris.Add(a); tris.Add(c); tris.Add(b);
                            tris.Add(b); tris.Add(c); tris.Add(d);
                        }
                    }
                }

                // 4 solid faces: outer (with centered hot-pink stripe), inner, left edge, right edge
                AddStrip(oL, oR, 0f, 1f, false);
                AddStrip(iL, iR, 0.05f, 0.10f, true);
                AddStrip(iL, oL, 0.05f, 0.10f, false);
                AddStrip(oR, iR, 0.90f, 0.95f, false);
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Mesh EnsureCecyApronBibMeshAsset(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "MM_CecyApronBib" };
                AssetDatabase.CreateAsset(mesh, assetPath);
            }

            // Conforms exactly to Feminine BobbleheadGeometry.CreateTorsoMesh with +0.011m proud clearance
            const float torsoRadTop = 0.204f;
            const float torsoRadBot = 0.174f;
            const float rxTop = torsoRadTop * 1.08f;
            const float rzTop = torsoRadTop * 0.76f;
            const float rxBot = torsoRadBot;
            const float rzBot = torsoRadBot * 0.82f;
            const float height = 0.34f;
            const float clearance = 0.012f;

            const float tMin = 0.00f;
            const float tMax = 0.80f;
            const float phiLeftDeg = 54f;
            const float phiRightDeg = -54f;
            const int cols = 16;
            const int rows = 10;

            var verts = new List<Vector3>((rows + 1) * (cols + 1));
            var uvs = new List<Vector2>((rows + 1) * (cols + 1));
            var tris = new List<int>(rows * cols * 6);

            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float t = Mathf.Lerp(tMin, tMax, v);
                float y = Mathf.Lerp(-height * 0.5f, height * 0.5f, t);

                float profileT = t < 0.86f ? Mathf.Pow(t / 0.86f, 0.85f) : Mathf.Lerp(1.0f, 0.74f, (t - 0.86f) / 0.14f);
                float rx = Mathf.Lerp(rxBot, rxTop, profileT);
                float rz = Mathf.Lerp(rzBot, rzTop, profileT);
                if (t > 0.28f && t < 0.88f)
                {
                    float chestBulge = Mathf.Sin((t - 0.28f) / 0.60f * Mathf.PI) * 0.020f;
                    rz += chestBulge;
                    rx += chestBulge * 0.55f;
                }

                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float phi = Mathf.Lerp(phiLeftDeg, phiRightDeg, u) * Mathf.Deg2Rad;
                    float cosP = Mathf.Cos(phi);
                    float sinP = Mathf.Sin(phi);
                    float x = sinP * (rx + clearance);
                    float z = cosP * (rz + clearance);
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int a = r * stride + c;
                    int b = a + 1;
                    int d = a + stride;
                    int e = d + 1;
                    // Outward facing +Z (phiLeft -> phiRight goes +X -> -X, so (a, d, b) faces +Z!)
                    tris.Add(a); tris.Add(d); tris.Add(b);
                    tris.Add(b); tris.Add(d); tris.Add(e);
                }
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Mesh EnsureCecyApronSkirtMeshAsset(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "MM_CecyApronSkirt" };
                AssetDatabase.CreateAsset(mesh, assetPath);
            }

            // Wraps front ~156° around Feminine pelvis down to knee height (Y = 0.225m from soles)
            const int cols = 18;
            const int rows = 8;
            const float yTop = 0.02f;
            const float yBot = -0.275f;
            const float rxTop = 0.194f;
            const float rzTop = 0.166f;
            const float rxBot = 0.214f;
            const float rzBot = 0.178f;
            const float phiLeftDeg = 78f;
            const float phiRightDeg = -78f;

            var verts = new List<Vector3>((rows + 1) * (cols + 1));
            var uvs = new List<Vector2>((rows + 1) * (cols + 1));
            var tris = new List<int>(rows * cols * 6);

            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float y = Mathf.Lerp(yBot, yTop, v);
                float rx = Mathf.Lerp(rxBot, rxTop, v);
                float rz = Mathf.Lerp(rzBot, rzTop, v);
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float phi = Mathf.Lerp(phiLeftDeg, phiRightDeg, u) * Mathf.Deg2Rad;
                    verts.Add(new Vector3(Mathf.Sin(phi) * rx, y, Mathf.Cos(phi) * rz));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int a = r * stride + c;
                    int b = a + 1;
                    int d = a + stride;
                    int e = d + 1;
                    tris.Add(a); tris.Add(d); tris.Add(b);
                    tris.Add(b); tris.Add(d); tris.Add(e);
                }
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // =========================================================================
        // PROP HELPERS (Barstools, Cage Lamps, Sugar Skulls, Potted Plants)
        // =========================================================================

        private static void CreateBarstool(Transform parent, string name, Vector3 floorPos, Material mat)
        {
            Transform s = CreateGroup(name, parent);
            s.localPosition = floorPos;

            // Seat top slab + recessed under-seat apron
            CreateBox("Seat", s, new Vector3(0f, 0.760f, 0f), new Vector3(0.32f, 0.036f, 0.32f), mat);
            CreateBox("SeatApron", s, new Vector3(0f, 0.728f, 0f), new Vector3(0.28f, 0.030f, 0.28f), mat);

            // 4 properly splayed legs: top anchors strictly tucked under the seat corners, feet flared outward on the floor
            float topR = 0.130f;
            float topY = 0.742f;
            float botR = 0.175f;
            float botY = 0.0f;
            int[] signs = new int[] { -1, 1 };
            foreach (int sx in signs)
            {
                foreach (int sz in signs)
                {
                    Vector3 top = new Vector3(sx * topR, topY, sz * topR);
                    Vector3 bot = new Vector3(sx * botR, botY, sz * botR);
                    Vector3 dir = top - bot;
                    var leg = CreateBox($"Leg_{sx}_{sz}", s, 0.5f * (top + bot), new Vector3(0.022f, dir.magnitude, 0.022f), mat);
                    leg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);

                    // Floor rubber foot pad
                    CreateBox($"FootPad_{sx}_{sz}", s, new Vector3(bot.x, 0.006f, bot.z), new Vector3(0.028f, 0.012f, 0.028f), mat);
                }
            }

            // Flush footrest rungs calculated exactly along the splayed leg geometry at Y = 0.24m
            float footY = 0.24f;
            float tFoot = footY / topY;
            float rFoot = Mathf.Lerp(botR, topR, tFoot);
            float barLen = rFoot * 2.0f;
            CreateBox("FootF", s, new Vector3(0f, footY, rFoot), new Vector3(barLen, 0.018f, 0.018f), mat);
            CreateBox("FootB", s, new Vector3(0f, footY, -rFoot), new Vector3(barLen, 0.018f, 0.018f), mat);
            CreateBox("FootL", s, new Vector3(-rFoot, footY, 0f), new Vector3(0.018f, 0.018f, barLen), mat);
            CreateBox("FootR", s, new Vector3(rFoot, footY, 0f), new Vector3(0.018f, 0.018f, barLen), mat);

            // Refined Tolix backrest on North (+Z) edge with subtle ergonomic backward rake
            Vector3 pBotL = new Vector3(-0.125f, 0.760f, 0.145f);
            Vector3 pTopL = new Vector3(-0.125f, 1.000f, 0.182f);
            Vector3 pDirL = pTopL - pBotL;
            var postL = CreateBox("BackPostL", s, 0.5f * (pBotL + pTopL), new Vector3(0.020f, pDirL.magnitude, 0.020f), mat);
            postL.transform.localRotation = Quaternion.FromToRotation(Vector3.up, pDirL.normalized);

            Vector3 pBotR = new Vector3(0.125f, 0.760f, 0.145f);
            Vector3 pTopR = new Vector3(0.125f, 1.000f, 0.182f);
            Vector3 pDirR = pTopR - pBotR;
            var postR = CreateBox("BackPostR", s, 0.5f * (pBotR + pTopR), new Vector3(0.020f, pDirR.magnitude, 0.020f), mat);
            postR.transform.localRotation = Quaternion.FromToRotation(Vector3.up, pDirR.normalized);

            // Slim vertical center splat bar
            Vector3 pBotC = new Vector3(0f, 0.760f, 0.145f);
            Vector3 pTopC = new Vector3(0f, 0.990f, 0.180f);
            Vector3 pDirC = pTopC - pBotC;
            var splat = CreateBox("BackSplat", s, 0.5f * (pBotC + pTopC), new Vector3(0.032f, pDirC.magnitude, 0.012f), mat);
            splat.transform.localRotation = Quaternion.FromToRotation(Vector3.up, pDirC.normalized);

            var backRest = CreateBox("BackRest", s, new Vector3(0f, 1.000f, 0.182f), new Vector3(0.285f, 0.062f, 0.022f), mat);
            backRest.transform.localRotation = Quaternion.FromToRotation(Vector3.up, pDirL.normalized);
        }

        private static void CreateNapkinDispenser(
            Transform parent, string name, Vector3 basePos,
            Material blackMat, Material smokyGlassMat, Material napkinWhiteMat)
        {
            Transform d = CreateGroup(name, parent);
            d.localPosition = basePos;

            // Slightly wider matte-black base foot + main body + beveled top hood
            CreateBox("BaseFoot", d, new Vector3(0f, 0.008f, 0f), new Vector3(0.126f, 0.016f, 0.088f), blackMat);
            CreateBox("MainBody", d, new Vector3(0f, 0.062f, 0f), new Vector3(0.116f, 0.098f, 0.078f), blackMat);
            var hood = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hood.name = "TopHood";
            hood.transform.SetParent(d, false);
            hood.transform.localPosition = new Vector3(0f, 0.110f, 0f);
            hood.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            hood.transform.localScale = new Vector3(0.078f, 0.058f, 0.032f);
            SetMat(hood, blackMat);
            UnityEngine.Object.DestroyImmediate(hood.GetComponent<Collider>());

            // Internal white stack of paper napkins + smoky-clear front viewing window (facing +Z corridor)
            CreateBox("NapkinStack", d, new Vector3(0f, 0.062f, 0.032f), new Vector3(0.092f, 0.074f, 0.018f), napkinWhiteMat);
            CreateBox("FrontWindow", d, new Vector3(0f, 0.062f, 0.041f), new Vector3(0.096f, 0.078f, 0.004f), smokyGlassMat);

            // Folded white napkin corner peeking out top slot
            var peek = CreateBox("NapkinPeek", d, new Vector3(0f, 0.132f, 0.004f), new Vector3(0.064f, 0.024f, 0.004f), napkinWhiteMat);
            peek.transform.localRotation = Quaternion.Euler(18f, 0f, -6f);
        }

        private static void CreateSugarDispenser(
            Transform parent, string name, Vector3 basePos,
            Material glassMat, Material sugarMat, Material chromeMat)
        {
            Transform d = CreateGroup(name, parent);
            d.localPosition = basePos;

            // Inner white granular sugar fill (lower ~56%)
            var fill = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fill.name = "SugarFill";
            fill.transform.SetParent(d, false);
            fill.transform.localPosition = new Vector3(0f, 0.040f, 0f);
            fill.transform.localScale = new Vector3(0.062f, 0.038f, 0.062f);
            SetMat(fill, sugarMat);
            UnityEngine.Object.DestroyImmediate(fill.GetComponent<Collider>());

            // Tall clear diner glass body
            var jar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            jar.name = "GlassBody";
            jar.transform.SetParent(d, false);
            jar.transform.localPosition = new Vector3(0f, 0.066f, 0f);
            jar.transform.localScale = new Vector3(0.072f, 0.066f, 0.072f);
            SetMat(jar, glassMat);
            UnityEngine.Object.DestroyImmediate(jar.GetComponent<Collider>());

            // Brushed chrome screw collar & dome cap
            var collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            collar.name = "ChromeCollar";
            collar.transform.SetParent(d, false);
            collar.transform.localPosition = new Vector3(0f, 0.132f, 0f);
            collar.transform.localScale = new Vector3(0.076f, 0.010f, 0.076f);
            SetMat(collar, chromeMat);
            UnityEngine.Object.DestroyImmediate(collar.GetComponent<Collider>());

            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "ChromeDome";
            dome.transform.SetParent(d, false);
            dome.transform.localPosition = new Vector3(0f, 0.138f, 0f);
            dome.transform.localScale = new Vector3(0.072f, 0.032f, 0.072f);
            SetMat(dome, chromeMat);
            UnityEngine.Object.DestroyImmediate(dome.GetComponent<Collider>());

            // Angled chrome pouring spout
            var spout = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spout.name = "PourSpout";
            spout.transform.SetParent(d, false);
            spout.transform.localPosition = new Vector3(0f, 0.156f, 0.016f);
            spout.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
            spout.transform.localScale = new Vector3(0.015f, 0.016f, 0.015f);
            SetMat(spout, chromeMat);
            UnityEngine.Object.DestroyImmediate(spout.GetComponent<Collider>());
        }

        private static void CreateMiniShaker(
            Transform parent, string name, Vector3 basePos,
            Material glassMat, Material fillMat, Material chromeMat)
        {
            Transform sh = CreateGroup(name, parent);
            sh.localPosition = basePos;

            var fill = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fill.name = "Fill";
            fill.transform.SetParent(sh, false);
            fill.transform.localPosition = new Vector3(0f, 0.022f, 0f);
            fill.transform.localScale = new Vector3(0.028f, 0.020f, 0.028f);
            SetMat(fill, fillMat);
            UnityEngine.Object.DestroyImmediate(fill.GetComponent<Collider>());

            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Glass";
            body.transform.SetParent(sh, false);
            body.transform.localPosition = new Vector3(0f, 0.030f, 0f);
            body.transform.localScale = new Vector3(0.034f, 0.030f, 0.034f);
            SetMat(body, glassMat);
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

            var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.name = "Cap";
            cap.transform.SetParent(sh, false);
            cap.transform.localPosition = new Vector3(0f, 0.062f, 0f);
            cap.transform.localScale = new Vector3(0.034f, 0.018f, 0.034f);
            SetMat(cap, chromeMat);
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        private static void CreateSpiralMenuNotebook(
            Transform parent, string name, Vector3 basePos, float yawDegrees,
            Material blackMat, Material pagesMat, Material coverMat)
        {
            Transform nb = CreateGroup(name, parent);
            nb.localPosition = basePos;
            nb.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);

            // Black back cover + cream paper block
            CreateBox("BackCover", nb, new Vector3(0f, 0.0015f, 0f), new Vector3(0.180f, 0.003f, 0.230f), blackMat);
            CreateBox("PageBlock", nb, new Vector3(-0.002f, 0.0075f, 0f), new Vector3(0.172f, 0.009f, 0.222f), pagesMat);
            CreateBox("FrontCoverBase", nb, new Vector3(0f, 0.0135f, 0f), new Vector3(0.180f, 0.003f, 0.230f), blackMat);

            // Printed México Mágico MENÚ front cover quad (faces UP +Y, readable right-side-up from +Z customer side!)
            var coverQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            coverQuad.name = "FrontCoverArt";
            coverQuad.transform.SetParent(nb, false);
            coverQuad.transform.localPosition = new Vector3(0f, 0.0155f, 0f);
            coverQuad.transform.localRotation = Quaternion.Euler(90f, 180f, 0f);
            coverQuad.transform.localScale = new Vector3(0.178f, 0.228f, 1.0f);
            SetMat(coverQuad, coverMat);
            UnityEngine.Object.DestroyImmediate(coverQuad.GetComponent<Collider>());

            // 14 black wire spiral rings along the left spine edge (from customer +Z POV facing -Z, left = +X)
            int rings = 14;
            for (int r = 0; r < rings; r++)
            {
                float rz = Mathf.Lerp(-0.102f, 0.102f, r / (float)(rings - 1));
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = $"SpiralRing_{r}";
                ring.transform.SetParent(nb, false);
                ring.transform.localPosition = new Vector3(0.091f, 0.0085f, rz);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ring.transform.localScale = new Vector3(0.016f, 0.0025f, 0.020f);
                SetMat(ring, blackMat);
                UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
            }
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

        private static void CreateDecorativeSkull(Transform parent, string name, Vector3 basePos, Mesh skullMesh, Material ceramicMat, float scale)
        {
            var sk = new GameObject(name);
            sk.transform.SetParent(parent, false);
            sk.transform.localPosition = basePos;
            sk.transform.localRotation = Quaternion.identity;
            sk.transform.localScale = Vector3.one * scale;

            var mf = sk.AddComponent<MeshFilter>();
            mf.sharedMesh = skullMesh;
            var mr = sk.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ceramicMat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
        }

        private static Mesh EnsureCalaveritaMeshAsset(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "MM_CalaveritaSkull" };
                AssetDatabase.CreateAsset(mesh, assetPath);
            }

            const int lonSegs = 28;
            const int latSegs = 20;
            const float height = 0.185f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= latSegs; i++)
            {
                float v = i / (float)latSegs; // 0 = flat base, 1 = crown
                float y = v * height;

                // Anatomical rounded skull silhouette (tapered jaw -> prominent cheekbones -> rounded cranium)
                float rx;
                float rzFront;
                float rzBack;
                float zOffset;

                if (v < 0.26f)
                {
                    float t = v / 0.26f;
                    float sm = t * t * (3f - 2f * t);
                    rx = Mathf.Lerp(0.046f, 0.062f, sm);
                    rzFront = Mathf.Lerp(0.062f, 0.072f, sm);
                    rzBack = Mathf.Lerp(0.048f, 0.056f, sm);
                    zOffset = Mathf.Lerp(0.014f, 0.010f, sm);
                }
                else if (v < 0.48f)
                {
                    float t = (v - 0.26f) / 0.22f;
                    float bulge = Mathf.Sin(t * Mathf.PI);
                    rx = Mathf.Lerp(0.062f, 0.068f, t) + bulge * 0.008f; // Cheekbone fullness
                    rzFront = Mathf.Lerp(0.072f, 0.074f, t) + bulge * 0.005f;
                    rzBack = Mathf.Lerp(0.056f, 0.074f, t);
                    zOffset = Mathf.Lerp(0.010f, 0.002f, t);
                }
                else
                {
                    float t = (v - 0.48f) / 0.52f;
                    float dome = Mathf.Sqrt(Mathf.Max(0.0001f, 1f - t * t));
                    rx = 0.072f * dome;
                    rzFront = 0.078f * dome;
                    rzBack = 0.084f * dome;
                    zOffset = 0.002f * (1f - t);
                }

                // Slightly narrow bottom edge only if at exact pole
                if (i == latSegs)
                {
                    rx = 0f; rzFront = 0f; rzBack = 0f;
                }

                for (int j = 0; j <= lonSegs; j++)
                {
                    float u = j / (float)lonSegs; // u=0.5 faces +Z front!
                    float phi = (u - 0.5f) * Mathf.PI * 2f;
                    float sp = Mathf.Sin(phi);
                    float cp = Mathf.Cos(phi);

                    float rz = cp >= 0f ? rzFront : rzBack;
                    // Subtle cheekbone pinch on front-lower sides
                    float cheekPinch = 1.0f;
                    if (v > 0.14f && v < 0.34f && cp > 0.2f)
                    {
                        float env = Mathf.Sin(((v - 0.14f) / 0.20f) * Mathf.PI);
                        cheekPinch = 1.0f - env * 0.08f * Mathf.Abs(sp);
                    }

                    // Gentle concave dimple for real ceramic eye socket silhouette
                    float eyeIndent = 0f;
                    if (cp > 0.35f && v > 0.40f && v < 0.64f)
                    {
                        float duL = (u - 0.415f) / 0.055f;
                        float duR = (u - 0.585f) / 0.055f;
                        float dv = (v - 0.52f) / 0.095f;
                        float dL = duL * duL + dv * dv;
                        float dR = duR * duR + dv * dv;
                        if (dL < 1f) eyeIndent = Mathf.Max(eyeIndent, (1f - dL) * 0.007f);
                        if (dR < 1f) eyeIndent = Mathf.Max(eyeIndent, (1f - dR) * 0.007f);
                    }

                    float x = sp * rx * cheekPinch;
                    float z = cp * (rz - eyeIndent) + zOffset;
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int rowStride = lonSegs + 1;
            for (int i = 0; i < latSegs; i++)
            {
                for (int j = 0; j < lonSegs; j++)
                {
                    int a = i * rowStride + j;
                    int b = a + 1;
                    int c = a + rowStride;
                    int d = c + 1;
                    // Clockwise winding in Unity LH coords faces outward (+Z at u=0.5)
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            // Flat bottom cap at Y = 0 so skull rests cleanly on shelf/bar
            int centerIdx = verts.Count;
            verts.Add(new Vector3(0f, 0f, 0.007f));
            uvs.Add(new Vector2(0.05f, 0.05f));
            for (int j = 0; j < lonSegs; j++)
            {
                tris.Add(centerIdx);
                tris.Add(j + 1);
                tris.Add(j);
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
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

            // 3b. AI NPC barista standing anchor on wooden step unobstructed behind POS counter (Cecy capsule r=0.24m)
            GameObject baristaGo = GameObject.Find("MexicoMagico_BaristaStation");
            bool baristaClear = false;
            if (baristaGo != null)
            {
                Vector3 bp = baristaGo.transform.position;
                Collider[] bHits = Physics.OverlapCapsule(
                    new Vector3(bp.x, bp.y + 0.30f, bp.z),
                    new Vector3(bp.x, bp.y + 1.35f, bp.z),
                    0.24f, ~0, QueryTriggerInteraction.Ignore);
                baristaClear = true;
                foreach (var bh in bHits)
                {
                    if (bh != null && bh.enabled && !bh.isTrigger &&
                        bh.gameObject.name != "Cecy_MexicoMagico_Attendant" &&
                        !bh.gameObject.name.StartsWith("MM_BaristaWoodStep", StringComparison.Ordinal))
                    {
                        Debug.LogError($"  [BARISTA OBSTACLE] hit '{bh.gameObject.name}' bounds={bh.bounds}");
                        baristaClear = false;
                    }
                }
            }
            Check("AI NPC anchor MexicoMagico_BaristaStation (-13.38, 0.38, -15.36) on wooden step is clear of furniture colliders (r=0.24m)", baristaClear);

            // 4. Full continuous walkability (effective player radius 0.32m) from sidewalk -> through open door -> Zone 1 customer aisle -> Zone 2 -> up 3 steps onto Zone 3 platform!
            float r = 0.32f;
            Vector3[] samples = new Vector3[]
            {
                new Vector3(-10.80f, 0.20f, -14.01f), // Sidewalk outside door
                new Vector3(-11.50f, 0.20f, -14.01f), // Portal threshold apron
                new Vector3(-11.96f, 0.20f, -14.04f), // Doorway center beside swung door leaf
                new Vector3(-12.60f, 0.20f, -14.04f), // Inside door beside vitrine
                new Vector3(-13.60f, 0.20f, -14.04f), // Customer aisle beside mirror-stainless POS counter
                new Vector3(-15.00f, 0.20f, -14.05f), // Past espresso bench entering narrowed 1.85m hallway
                new Vector3(-17.00f, 0.20f, -14.05f), // Mid seating gallery beside barstools
                new Vector3(-19.50f, 0.20f, -14.05f), // West seating gallery beside chalkboard
                new Vector3(-20.85f, 0.20f, -14.05f), // Foot of 3-step staircase
                new Vector3(-22.50f, 0.65f, -14.05f), // Top of Zone 3 raised platform
                new Vector3(-23.60f, 0.65f, -14.05f), // Past rolling rack & prep counter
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

            // 6. Schedule-driven door controller (closed blocking, open clear, player-inside exit safety)
            GameObject doorPivot = GameObject.Find("MexicoMagico_DoorLeaf_Pivot");
            StorefrontDoorScheduleController doorCtrl = doorPivot != null ? doorPivot.GetComponent<StorefrontDoorScheduleController>() : null;
            bool doorScheduleOk = false;
            if (doorCtrl != null && doorCtrl.linkedBusinessId == "cafe:mexico-magico")
            {
                // Closed state blocks doorway at Z=-14.01
                doorCtrl.SetClosedImmediate(true);
                bool closedBlocked = false;
                Collider[] cHits = Physics.OverlapCapsule(
                    new Vector3(-11.96f, 0.57f, -14.01f),
                    new Vector3(-11.96f, 1.43f, -14.01f),
                    0.28f, ~0, QueryTriggerInteraction.Ignore);
                foreach (var ch in cHits)
                {
                    if (ch != null && ch.enabled && ch.gameObject.name == "MM_DoorLeaf_Glass")
                    {
                        closedBlocked = true;
                        break;
                    }
                }

                // Player-inside safety holds door open even when business reports CLOSED
                var tempPlayer = new GameObject("Temp_InsidePlayerProbe");
                tempPlayer.transform.position = new Vector3(-14.50f, 0.20f, -14.50f);
                doorCtrl.ApplyAuthoritativeBusinessStatus(new MyVirtualCommunity.Client.Api.BusinessOperationalStatusDto
                {
                    businessId = "cafe:mexico-magico",
                    status = "CLOSED",
                    isOpen = false
                });
                doorCtrl.StepDoorForVerification(1.5f, tempPlayer.transform);
                bool heldOpenInside = doorCtrl.HeldOpenForPlayerExit && doorCtrl.CurrentLocalYaw > 45f;
                UnityEngine.Object.DestroyImmediate(tempPlayer);

                // Restore open state for saved scene
                doorCtrl.SetClosedImmediate(false);
                doorScheduleOk = closedBlocked && heldOpenInside;
                Debug.Log($"  [DOOR] closedBlocked={closedBlocked}, heldOpenInside={heldOpenInside}");
            }
            Check("StorefrontDoorScheduleController ('cafe:mexico-magico') closes flush to block entry & holds open when player is inside", doorScheduleOk);

            // 6b. Schedule-driven interior lighting dimming (6 point lights + 13 emissive fixtures; sensor LED excluded)
            bool lightingDimOk = false;
            if (doorCtrl != null)
            {
                Light l0 = GameObject.Find("MM_Light_0")?.GetComponent<Light>();
                Light l5 = GameObject.Find("MM_Light_5")?.GetComponent<Light>();
                bool boundOk = doorCtrl.controlInteriorLighting && doorCtrl.ManagedLightCount == 6 && doorCtrl.ManagedEmissiveCount == 13 && doorCtrl.ManagedSurfaceCount > 20;

                doorCtrl.SetClosedImmediate(true);
                bool allLightsStillOn = true;
                for (int li = 0; li < 6; li++)
                {
                    Light lt = GameObject.Find($"MM_Light_{li}")?.GetComponent<Light>();
                    if (lt == null || !lt.enabled) allLightsStillOn = false;
                }
                bool dimmedClosed = l0 != null && l5 != null &&
                                    l0.intensity > 0.05f && l0.intensity < 0.25f &&
                                    l5.intensity > 0.10f && l5.intensity < 0.35f &&
                                    doorCtrl.CurrentLightingOpenFactor <= 0.001f;
                float l0Closed = l0 != null ? l0.intensity : -1f;
                float l5Closed = l5 != null ? l5.intensity : -1f;

                doorCtrl.SetClosedImmediate(false);
                bool restoredOpen = l0 != null && l5 != null &&
                                    Mathf.Abs(l0.intensity - 1.05f) < 0.01f &&
                                    Mathf.Abs(l5.intensity - 1.65f) < 0.01f &&
                                    doorCtrl.CurrentLightingOpenFactor >= 0.999f;

                lightingDimOk = boundOk && allLightsStillOn && dimmedClosed && restoredOpen;
                Debug.Log($"  [DIM] boundOk={boundOk} (lights={doorCtrl.ManagedLightCount}, emissives={doorCtrl.ManagedEmissiveCount}, surfaces={doorCtrl.ManagedSurfaceCount}), allOn={allLightsStillOn}, l0Closed={l0Closed:F3}, l5Closed={l5Closed:F3}, restoredOpen={restoredOpen}");
            }
            Check("Interior lighting & emissive fixtures dim visibly when closed (staying faintly lit) and restore cleanly when open", lightingDimOk);

            // 6c. Calm café ambient audio controller wired with 2 acoustic loops + room tone + schedule door
            GameObject mmAudioGo = GameObject.Find("MexicoMagico_AmbientAudio");
            MexicoMagicoAmbientAudioController mmAudioCtrl = mmAudioGo != null
                ? mmAudioGo.GetComponent<MexicoMagicoAmbientAudioController>()
                : null;
            bool mmAudioOk = mmAudioCtrl != null &&
                             mmAudioCtrl.musicTracks != null &&
                             mmAudioCtrl.musicTracks.Length == 2 &&
                             mmAudioCtrl.musicTracks[0] != null &&
                             mmAudioCtrl.musicTracks[1] != null &&
                             mmAudioCtrl.roomToneClip != null &&
                             mmAudioCtrl.mainSpeaker != null &&
                             mmAudioCtrl.mainFilter != null &&
                             mmAudioCtrl.roomToneSource != null &&
                             mmAudioCtrl.scheduleDoorController != null;
            Check("MexicoMagicoAmbientAudioController wired with 2 acoustic café loops, room tone, speaker, low-pass filter & door schedule", mmAudioOk);

            // 7. AI NPC Cecy (barista, apron, bounded pocket, one-time welcome bubble, head tracking, schedule visibility)
            GameObject cecyGo = GameObject.Find("Cecy_MexicoMagico_Attendant");
            MexicoMagicoBaristaController cecyCtrl = cecyGo != null ? cecyGo.GetComponent<MexicoMagicoBaristaController>() : null;
            InteractionPoint cecyPoint = cecyGo != null ? cecyGo.GetComponent<InteractionPoint>() : null;
            bool cecyOk = false;
            if (cecyGo != null && cecyCtrl != null && cecyPoint != null &&
                cecyPoint.characterId == MexicoMagicoBaristaController.CharacterId &&
                GameObject.Find("MM_CecyApron_Front") != null)
            {
                // Bounded pocket furniture clearance (on-step serving spots + off-step floor spot)
                bool pocketClear = true;
                Vector3[] pocketSpots = new[]
                {
                    new Vector3(-13.38f, 0.38f, -15.36f),
                    new Vector3(-13.12f, 0.38f, -15.36f),
                    new Vector3(-13.66f, 0.20f, -15.84f),
                };
                foreach (Vector3 ps in pocketSpots)
                {
                    Collider[] hits = Physics.OverlapCapsule(
                        new Vector3(ps.x, ps.y + 0.30f, ps.z),
                        new Vector3(ps.x, ps.y + 1.25f, ps.z),
                        0.24f, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var h in hits)
                    {
                        if (h != null && h.enabled && !h.isTrigger &&
                            h.gameObject.name != "Cecy_MexicoMagico_Attendant" &&
                            !h.gameObject.name.StartsWith("MM_BaristaWoodStep", StringComparison.Ordinal))
                        {
                            Debug.LogError($"  [CECY POCKET OBSTACLE] pos={ps} hit '{h.gameObject.name}'");
                            pocketClear = false;
                        }
                    }
                }

                // Wooden step grounding check
                bool stepGrounded = Physics.Raycast(new Vector3(-13.38f, 1.0f, -15.32f), Vector3.down, out var hStep, 1.5f)
                    && Mathf.Abs(hStep.point.y - 0.38f) < 0.02f;

                // Welcome bubble state machine: silent at door -> fires once 2 steps in -> stays off after timer -> resets on exit
                cecyCtrl.ApplyAuthoritativeOpenState(true);
                cecyCtrl.StepForVerification(0.1f, new Vector3(-11.50f, 0.20f, -14.01f)); // Outside
                bool silentDoor = !cecyCtrl.HasGreetedThisVisit;
                cecyCtrl.StepForVerification(0.1f, new Vector3(-12.10f, 0.20f, -14.01f)); // Just inside door
                silentDoor = silentDoor && !cecyCtrl.HasGreetedThisVisit;

                cecyCtrl.StepForVerification(0.2f, new Vector3(-12.90f, 0.20f, -14.04f)); // 2 steps inside & off to side!
                bool greetedOnce = cecyCtrl.HasGreetedThisVisit && cecyCtrl.IsWelcomeBubbleVisible && Mathf.Abs(cecyCtrl.CurrentHeadYaw) > 10f;

                // Verify direct HeadHinge rotation matches smoothed yaw (no jitter fighting)
                var hinge = cecyGo.GetComponent<BobbleheadCharacter>()?.HeadHinge;
                bool headHingeTurned = hinge != null && Mathf.Abs(Mathf.DeltaAngle(0f, hinge.localEulerAngles.y)) > 8f;

                cecyCtrl.StepForVerification(6.0f, new Vector3(-13.80f, 0.20f, -14.04f)); // Still inside after duration
                bool noRepeatInside = cecyCtrl.HasGreetedThisVisit && !cecyCtrl.IsWelcomeBubbleVisible;

                cecyCtrl.StepForVerification(0.1f, new Vector3(-11.50f, 0.20f, -14.01f)); // Exit to sidewalk
                bool resetOnExit = !cecyCtrl.HasGreetedThisVisit;

                // Schedule visibility hide/show & strict interior-only tight counter radius checks
                cecyCtrl.ApplyAuthoritativeOpenState(false);
                bool hiddenWhenClosed = !cecyCtrl.IsVisible && !cecyPoint.canInteract;
                cecyCtrl.ApplyAuthoritativeOpenState(true);

                bool radiusTight = Mathf.Abs(cecyPoint.interactionRadius - 2.35f) < 0.01f;
                bool outsideBlocked = !MexicoMagicoBaristaController.IsPointInsideMexicoMagicoInterior(new Vector3(-11.20f, 0.20f, -15.00f));
                bool insideAllowed = MexicoMagicoBaristaController.IsPointInsideMexicoMagicoInterior(new Vector3(-13.38f, 0.20f, -14.04f));

                cecyOk = pocketClear && stepGrounded && silentDoor && greetedOnce && headHingeTurned && noRepeatInside && resetOnExit && hiddenWhenClosed && radiusTight && outsideBlocked && insideAllowed;
                Debug.Log($"  [CECY] pocketClear={pocketClear}, stepGrounded={stepGrounded}, silentDoor={silentDoor}, greetedOnce={greetedOnce}, headYaw={cecyCtrl.CurrentHeadYaw:F1}, headHingeTurned={headHingeTurned}, noRepeatInside={noRepeatInside}, resetOnExit={resetOnExit}, hiddenWhenClosed={hiddenWhenClosed}, radiusTight={radiusTight}, outsideBlocked={outsideBlocked}, insideAllowed={insideAllowed}");
            }
            Check("AI NPC Cecy ('cecy-mexico-magico-attendant') pocket clear, welcome once/visit, head-tracking & schedule hide/show", cecyOk);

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

                // Shot 3: Interior wide shot looking West down narrowed 1.85m seating gallery toward stairs & frosted-glass kitchen door
                cam.fieldOfView = 66f;
                cam.transform.position = new Vector3(-15.20f, 1.62f, -14.20f);
                cam.transform.LookAt(new Vector3(-24.60f, 1.60f, -14.20f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "03_interior_corridor_wide_west.png"));

                // Shot 4: Barista AI NPC POV from MexicoMagico_BaristaStation looking North over POS laptop screen toward customer aisle
                cam.fieldOfView = 64f;
                cam.transform.position = new Vector3(-13.38f, 1.62f, -15.52f);
                cam.transform.LookAt(new Vector3(-13.38f, 1.24f, -14.00f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "04_interior_barista_pov_north.png"));

                // Shot 5: Zone 3 stairs, folding flap, 2nd steps, rear partition shelves & frosted-glass back kitchen/storage door
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(-19.80f, 1.56f, -14.12f);
                cam.transform.LookAt(new Vector3(-24.80f, 1.58f, -14.28f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "05_interior_rear_steps_and_kitchen_door.png"));

                // Shot 6: Close-up of chalkboard mural & turquoise skull shelves from across the narrowed corridor
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(-17.80f, 1.68f, -14.88f);
                cam.transform.LookAt(new Vector3(-18.25f, 2.02f, -13.56f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "06_interior_chalkboard_and_skulls_closeup.png"));

                // Shot 7: Close-up of front neon banner & scannable Google Maps QR code in bottom-right corner
                cam.fieldOfView = 34f;
                cam.transform.position = new Vector3(-8.20f, 2.66f, -14.85f);
                cam.transform.LookAt(new Vector3(-11.81f, 2.68f, -14.85f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "07_banner_qr_closeup.png"));

                // Shot 8: Exterior door closed state (outside business hours) with visibly dimmed interior & Cecy off-duty
                var doorPivot = GameObject.Find("MexicoMagico_DoorLeaf_Pivot");
                var doorCtrl = doorPivot != null ? doorPivot.GetComponent<StorefrontDoorScheduleController>() : null;
                var cecyGoShot = GameObject.Find("Cecy_MexicoMagico_Attendant");
                var cecyCtrlShot = cecyGoShot != null ? cecyGoShot.GetComponent<MexicoMagicoBaristaController>() : null;
                if (doorCtrl != null) doorCtrl.SetClosedImmediate(true);
                if (cecyCtrlShot != null) cecyCtrlShot.ApplyAuthoritativeOpenState(false);
                cam.fieldOfView = 48f;
                cam.transform.position = new Vector3(-7.60f, 1.55f, -14.15f);
                cam.transform.LookAt(new Vector3(-11.96f, 1.35f, -14.15f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "08_exterior_door_closed.png"));

                // Shot 13: Interior closed dimmed state (same angle as Shot 3 for direct open-vs-closed comparison)
                cam.fieldOfView = 66f;
                cam.transform.position = new Vector3(-15.20f, 1.62f, -14.20f);
                cam.transform.LookAt(new Vector3(-24.60f, 1.60f, -14.20f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "13_interior_closed_dimmed.png"));

                // Shots 14 & 15: Nighttime comparison using exact src/domain/time-of-day.ts Night parameters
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
                    if (sunLight != null)
                    {
                        sunLight.intensity = 0.25f;
                        if (ColorUtility.TryParseHtmlString("#8CAAD8", out UColor nightSun)) sunLight.color = nightSun;
                    }
                    RenderSettings.ambientIntensity = 0.65f;
                    if (ColorUtility.TryParseHtmlString("#1E2538", out UColor nSky)) RenderSettings.ambientSkyColor = nSky;
                    if (ColorUtility.TryParseHtmlString("#161B2A", out UColor nEq)) RenderSettings.ambientEquatorColor = nEq;
                    if (ColorUtility.TryParseHtmlString("#0E111A", out UColor nGnd)) RenderSettings.ambientGroundColor = nGnd;

                    // Shot 14: Nighttime OPEN (door open, lights full, Cecy on duty)
                    if (doorCtrl != null) doorCtrl.SetClosedImmediate(false);
                    if (cecyCtrlShot != null) cecyCtrlShot.ApplyAuthoritativeOpenState(true);
                    cam.fieldOfView = 50f;
                    cam.transform.position = new Vector3(-6.40f, 1.65f, -14.95f);
                    cam.transform.LookAt(new Vector3(-11.95f, 1.60f, -14.85f));
                    RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "14_night_exterior_open.png"));

                    // Shot 15: Nighttime CLOSED (door closed, lights dimmed, Cecy off duty)
                    if (doorCtrl != null) doorCtrl.SetClosedImmediate(true);
                    if (cecyCtrlShot != null) cecyCtrlShot.ApplyAuthoritativeOpenState(false);
                    RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "15_night_exterior_closed.png"));
                }
                finally
                {
                    if (sunLight != null)
                    {
                        sunLight.intensity = origSunInt;
                        sunLight.color = origSunCol;
                    }
                    RenderSettings.ambientIntensity = origAmbInt;
                    RenderSettings.ambientSkyColor = origAmbSky;
                    RenderSettings.ambientEquatorColor = origAmbEq;
                    RenderSettings.ambientGroundColor = origAmbGnd;
                    if (doorCtrl != null) doorCtrl.SetClosedImmediate(false);
                    if (cecyCtrlShot != null) cecyCtrlShot.ApplyAuthoritativeOpenState(true);
                }

                // Shot 9: Close-up of fixed Tolix barstools, painted calaveritas, napkin/sugar dispensers, mini shakers & spiral MENÚ
                cam.fieldOfView = 54f;
                cam.transform.position = new Vector3(-15.55f, 1.56f, -14.05f);
                cam.transform.LookAt(new Vector3(-16.95f, 1.16f, -15.17f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "09_bar_props_stools_and_skulls_closeup.png"));

                // Shot 10: Close-up of AI NPC Cecy elevated on wooden step behind the POS counter
                cam.fieldOfView = 44f;
                cam.transform.position = new Vector3(-13.06f, 1.62f, -14.06f);
                cam.transform.LookAt(new Vector3(-13.38f, 1.24f, -15.36f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "10_cecy_barista_closeup.png"));

                // Shot 11: Unobstructed full-front view of Cecy on wooden step showing tirantes, continuous knee-length apron & "Cecy" badge
                string[] tempHideNames =
                {
                    "MM_PosCounter_Body", "MM_PosCounter_Top", "MM_PosCounter_ToeKick",
                    "MM_PosCounter_MirrorTrim", "MM_PosCounter_MirrorPanel",
                    "MM_CashDrawer", "MM_Laptop_Base", "MM_Laptop_Lid", "MM_CardTerminal"
                };
                var tempHidden = new List<GameObject>();
                foreach (var n in tempHideNames)
                {
                    var go = GameObject.Find(n);
                    if (go != null && go.activeSelf) { go.SetActive(false); tempHidden.Add(go); }
                }
                cam.fieldOfView = 52f;
                cam.transform.position = new Vector3(-13.38f, 1.18f, -13.78f);
                cam.transform.LookAt(new Vector3(-13.38f, 0.96f, -15.36f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "11_cecy_full_front_apron.png"));

                // Shot 12: Rear view of Cecy verifying smooth shoulder straps connect cleanly into back waist belt & bow
                cam.fieldOfView = 48f;
                cam.transform.position = new Vector3(-13.38f, 1.16f, -16.08f);
                cam.transform.LookAt(new Vector3(-13.38f, 0.96f, -15.36f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "12_cecy_back_straps.png"));
                foreach (var go in tempHidden) go.SetActive(true);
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
            GenerateWideNeonBanner(BannerTexPath, 2048, 394);
            GeneratePlywoodCeiling($"{TexDir}/T_MM_PlywoodCeiling.png", 1024, 1024);
            GenerateCeramicTileFloor($"{TexDir}/T_MM_CeramicTileFloor.png", 512, 512);
            GeneratePaintedBrick($"{TexDir}/T_MM_BrickTurquoise.png", 512, 512, GColor.FromArgb(56, 181, 174), GColor.FromArgb(30, 118, 112), seed: 17);
            GeneratePaintedBrick($"{TexDir}/T_MM_BrickRosaMexicano.png", 512, 512, GColor.FromArgb(228, 36, 128), GColor.FromArgb(140, 16, 76), seed: 42);
            GenerateBlackWainscot($"{TexDir}/T_MM_BlackWainscotTile.png", 512, 512);
            GenerateChalkboardMural($"{TexDir}/T_MM_ChalkboardMural.png", 2048, 544);
            GenerateDisplayPosterStrip($"{TexDir}/T_MM_DisplayPosterStrip.png", 512, 1024);
            GenerateDiamondMenuDecal($"{TexDir}/T_MM_DiamondMenuDecal.png", 512, 512);
            GenerateVisaDecal($"{TexDir}/T_MM_VisaDoorDecal.png", 256, 128);
            GenerateSpiralMenuCover($"{TexDir}/T_MM_SpiralMenuCover.png", 512, 640);
            GenerateCecyApronTexture($"{TexDir}/T_MM_CecyApron.png", 512, 640);
            GenerateCecyApronSkirtTexture($"{TexDir}/T_MM_CecyApronSkirt.png", 512, 512);
            GenerateCecyApronStrapTexture($"{TexDir}/T_MM_CecyApronStrap.png", 64, 64);

            GColor[] skullBases =
            {
                GColor.FromArgb(255, 245, 242, 236), // White
                GColor.FromArgb(255, 58, 198, 192),  // Turquoise
                GColor.FromArgb(255, 48, 86, 174),   // Cobalt
                GColor.FromArgb(255, 238, 108, 36),  // Orange
                GColor.FromArgb(255, 234, 42, 134),  // Hot Pink
                GColor.FromArgb(255, 246, 204, 44),  // Yellow
                GColor.FromArgb(255, 118, 60, 158),  // Purple
            };
            GColor[] skullAccentsA =
            {
                GColor.FromArgb(255, 234, 34, 126),  // Pink on White
                GColor.FromArgb(255, 248, 196, 40),  // Gold on Turquoise
                GColor.FromArgb(255, 248, 148, 34),  // Marigold on Cobalt
                GColor.FromArgb(255, 54, 196, 188),  // Turquoise on Orange
                GColor.FromArgb(255, 250, 214, 52),  // Yellow on Pink
                GColor.FromArgb(255, 232, 34, 128),  // Pink on Yellow
                GColor.FromArgb(255, 250, 158, 36),  // Orange on Purple
            };
            GColor[] skullAccentsB =
            {
                GColor.FromArgb(255, 52, 190, 182),  // Turquoise on White
                GColor.FromArgb(255, 234, 38, 130),  // Pink on Turquoise
                GColor.FromArgb(255, 245, 242, 235), // Cream on Cobalt
                GColor.FromArgb(255, 245, 240, 228), // Cream on Orange
                GColor.FromArgb(255, 54, 196, 188),  // Turquoise on Pink
                GColor.FromArgb(255, 48, 86, 174),   // Cobalt on Yellow
                GColor.FromArgb(255, 54, 200, 190),  // Turquoise on Purple
            };
            for (int i = 0; i < skullBases.Length; i++)
            {
                GenerateCalaveritaTexture($"{TexDir}/T_MM_Calaverita_{i}.png", 512, 512, skullBases[i], skullAccentsA[i], skullAccentsB[i], seed: 300 + i * 19);
            }
        }

        private const string MexicoMagicoMapsUrl = "https://maps.app.goo.gl/BfEXMtANRxJnqU63A";

        private static void GenerateWideNeonBanner(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(GColor.FromArgb(255, 8, 8, 10));

            GColor hotPink = GColor.FromArgb(255, 255, 28, 134);
            GColor dimPink = GColor.FromArgb(120, 255, 28, 134);
            GColor turquoise = GColor.FromArgb(255, 56, 181, 174);
            using (var penOuter = new Pen(hotPink, 13f))
            using (var penInner = new Pen(dimPink, 5f))
            {
                g.DrawRectangle(penOuter, 24, 24, w - 48, h - 48);
                g.DrawRectangle(penInner, 45, 45, w - 90, h - 90);
            }

            // Shift text layout left to leave crisp visual balance beside the bottom-right QR code
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var fontTop = new GFont("Georgia", 74f, GFontStyle.Bold, GraphicsUnit.Pixel);
            using var fontBot = new GFont("Georgia", 80f, GFontStyle.Bold, GraphicsUnit.Pixel);
            using var glowBrush = new SolidBrush(GColor.FromArgb(75, 255, 20, 128));
            using var textBrush = new SolidBrush(hotPink);

            float textAreaX = 58f;
            float textAreaW = 1647f;
            g.DrawString("CAFÉ PREMIUM • CAFÉ DE OLLA", fontTop, glowBrush, new RectangleF(textAreaX, 74f, textAreaW, 128f), sf);
            g.DrawString("CAFÉ PREMIUM • CAFÉ DE OLLA", fontTop, textBrush, new RectangleF(textAreaX, 71f, textAreaW, 128f), sf);

            g.DrawString("PAN DE MUERTO", fontBot, glowBrush, new RectangleF(textAreaX, 208f, textAreaW, 126f), sf);
            g.DrawString("PAN DE MUERTO", fontBot, textBrush, new RectangleF(textAreaX, 205f, textAreaW, 126f), sf);

            // Real ISO/IEC 18004 QR Code (Version 3-M, 29x29) in bottom-right inside inner neon border
            bool[,] qr = QrCodeEncoder.EncodeByteModeLevelM(MexicoMagicoMapsUrl);
            int n = qr.GetLength(0);
            int quietModules = 4;
            int modSize = 7; // Exact integer pixels -> 37 * 7 = 259x259 px
            int cardSize = (n + quietModules * 2) * modSize;
            int qrCardX = 1726;
            int qrCardY = 78;

            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Default;

            // High-contrast blush-white quiet zone card + deep plum-magenta modules (>16:1 contrast!)
            using (var cardBg = new SolidBrush(GColor.FromArgb(255, 255, 245, 250)))
            using (var modBrush = new SolidBrush(GColor.FromArgb(255, 36, 3, 20)))
            using (var framePen = new Pen(hotPink, 4f))
            using (var cornerPen = new Pen(turquoise, 4f))
            {
                g.FillRectangle(cardBg, qrCardX, qrCardY, cardSize, cardSize);

                int ox = qrCardX + quietModules * modSize;
                int oy = qrCardY + quietModules * modSize;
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

                // Hot-pink accent border strictly OUTSIDE the 4-module quiet zone
                int fx = qrCardX - 4;
                int fy = qrCardY - 4;
                int fs = cardSize + 8;
                g.DrawRectangle(framePen, fx, fy, fs, fs);

                // Subtle turquoise corner brackets tying into México Mágico's brick palette
                int bl = 22;
                g.DrawLine(cornerPen, fx - 2, fy - 2, fx + bl, fy - 2);
                g.DrawLine(cornerPen, fx - 2, fy - 2, fx - 2, fy + bl);
                g.DrawLine(cornerPen, fx + fs + 2, fy - 2, fx + fs - bl, fy - 2);
                g.DrawLine(cornerPen, fx + fs + 2, fy - 2, fx + fs + 2, fy + bl);
                g.DrawLine(cornerPen, fx - 2, fy + fs + 2, fx + bl, fy + fs + 2);
                g.DrawLine(cornerPen, fx - 2, fy + fs + 2, fx - 2, fy + fs - bl);
                g.DrawLine(cornerPen, fx + fs + 2, fy + fs + 2, fx + fs - bl, fy + fs + 2);
                g.DrawLine(cornerPen, fx + fs + 2, fy + fs + 2, fx + fs + 2, fy + fs - bl);
            }

            bmp.Save(path, ImageFormat.Png);
        }

        private static void GenerateSpiralMenuCover(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(GColor.FromArgb(255, 18, 18, 22));

            GColor hotPink = GColor.FromArgb(255, 255, 28, 134);
            GColor dimPink = GColor.FromArgb(145, 255, 28, 134);
            GColor turquoise = GColor.FromArgb(255, 56, 181, 174);
            GColor cream = GColor.FromArgb(255, 248, 238, 222);

            // Double hot-pink neon border (shifted slightly left of spiral spine margin)
            int padR = 54;
            using (var penOuter = new Pen(hotPink, 8f))
            using (var penInner = new Pen(dimPink, 3f))
            using (var penTurq = new Pen(turquoise, 5f))
            {
                g.DrawRectangle(penOuter, 26, 26, w - 26 - padR, h - 52);
                g.DrawRectangle(penInner, 40, 40, w - 40 - padR - 14, h - 80);

                // Subtle turquoise corner brackets
                int bx0 = 22, by0 = 22, bx1 = w - padR + 4, by1 = h - 22, bl = 34;
                g.DrawLine(penTurq, bx0, by0, bx0 + bl, by0);
                g.DrawLine(penTurq, bx0, by0, bx0, by0 + bl);
                g.DrawLine(penTurq, bx1, by0, bx1 - bl, by0);
                g.DrawLine(penTurq, bx1, by0, bx1, by0 + bl);
                g.DrawLine(penTurq, bx0, by1, bx0 + bl, by1);
                g.DrawLine(penTurq, bx0, by1, bx0, by1 - bl);
                g.DrawLine(penTurq, bx1, by1, bx1 - bl, by1);
                g.DrawLine(penTurq, bx1, by1, bx1, by1 - bl);
            }

            float cx = (26 + (w - padR)) * 0.5f;
            float cw = (w - 26 - padR) - 24f;
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            // Top brand header
            using (var fontBrand = new GFont("Georgia", 26f, GFontStyle.Bold, GraphicsUnit.Pixel))
            using (var brushCream = new SolidBrush(cream))
            {
                g.DrawString("MÉXICO MÁGICO", fontBrand, brushCream, new RectangleF(cx - cw * 0.5f, 78, cw, 44), sf);
            }

            // Small stylized folk-art calaverita medallion in turquoise & hot pink
            float my = 205f;
            using (var medPen = new Pen(turquoise, 4f))
            using (var pinkBrush = new SolidBrush(hotPink))
            using (var turqBrush = new SolidBrush(turquoise))
            using (var darkBrush = new SolidBrush(GColor.FromArgb(255, 18, 18, 22)))
            {
                g.DrawEllipse(medPen, cx - 58, my - 58, 116, 116);
                g.FillEllipse(pinkBrush, cx - 36, my - 38, 72, 66);
                g.FillRectangle(pinkBrush, cx - 20, my + 12, 40, 26);
                g.FillEllipse(darkBrush, cx - 22, my - 16, 16, 18);
                g.FillEllipse(darkBrush, cx + 6, my - 16, 16, 18);
                g.FillPolygon(darkBrush, new[] { new PointF(cx, my + 2), new PointF(cx - 6, my + 12), new PointF(cx + 6, my + 12) });
                g.FillEllipse(turqBrush, cx - 6, my - 30, 12, 12);
                for (int t = -1; t <= 1; t++)
                    g.DrawLine(new Pen(darkBrush, 2f), cx + t * 9, my + 20, cx + t * 9, my + 34);
            }

            // Bold iconic "MENÚ" in hot pink Georgia serif with subtle neon glow
            using (var fontMenu = new GFont("Georgia", 92f, GFontStyle.Bold, GraphicsUnit.Pixel))
            using (var glowBrush = new SolidBrush(GColor.FromArgb(85, 255, 20, 128)))
            using (var textBrush = new SolidBrush(hotPink))
            {
                g.DrawString("MENÚ", fontMenu, glowBrush, new RectangleF(cx - cw * 0.5f, 314, cw, 116), sf);
                g.DrawString("MENÚ", fontMenu, textBrush, new RectangleF(cx - cw * 0.5f, 310, cw, 116), sf);
            }

            // Decorative divider & snack bar subtitle
            using (var divPen = new Pen(turquoise, 3f))
            {
                g.DrawLine(divPen, cx - 96, 444, cx + 96, 444);
            }
            using (var fontSub = new GFont("Georgia", 21f, GFontStyle.Bold, GraphicsUnit.Pixel))
            using (var brushTurq = new SolidBrush(turquoise))
            using (var brushCream = new SolidBrush(cream))
            {
                g.DrawString("CAFÉ & SNACK BAR", fontSub, brushTurq, new RectangleF(cx - cw * 0.5f, 466, cw, 38), sf);
                g.DrawString("Café de Olla • Frappés", new GFont("Georgia", 18f, GFontStyle.Italic, GraphicsUnit.Pixel), brushCream, new RectangleF(cx - cw * 0.5f, 514, cw, 32), sf);
                g.DrawString("Pan de Muerto", new GFont("Georgia", 18f, GFontStyle.Italic, GraphicsUnit.Pixel), brushCream, new RectangleF(cx - cw * 0.5f, 544, cw, 32), sf);
            }

            // Small punched spiral-binding holes on right edge (mapped to +X spine facing customer)
            using (var holeBrush = new SolidBrush(GColor.FromArgb(255, 8, 8, 10)))
            {
                for (int i = 0; i < 14; i++)
                {
                    float hy = 34f + i * ((h - 68f) / 13f);
                    g.FillEllipse(holeBrush, w - 28f, hy - 6f, 12f, 12f);
                }
            }

            bmp.Save(path, ImageFormat.Png);
        }

        private static void GenerateCalaveritaTexture(
            string path, int w, int h, GColor baseCol, GColor accentA, GColor accentB, int seed)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(baseCol);

            var rnd = new System.Random(seed);
            GColor dark = GColor.FromArgb(255, 22, 16, 20);
            GColor cream = GColor.FromArgb(255, 250, 246, 236);

            // Subtle hand-glazed ceramic shading & speckles
            using (var shadeBrush = new SolidBrush(GColor.FromArgb(28, 0, 0, 0)))
            {
                g.FillRectangle(shadeBrush, 0, h - 55, w, 55);
            }
            for (int s = 0; s < 140; s++)
            {
                int sx = rnd.Next(w);
                int sy = rnd.Next(h);
                int sr = rnd.Next(1, 3);
                using var sp = new SolidBrush(GColor.FromArgb(rnd.Next(12, 32), 20, 14, 18));
                g.FillEllipse(sp, sx, sy, sr, sr);
            }

            // NOTE: Unity UV v=1 is PNG top (y=0), v=0 is bottom (y=h). u=0.50 is x=w*0.50 (+Z front!).
            // Horizontal circumference is ~1.85x taller arc -> draw motifs slightly taller in Y to project circularly!
            float cx = w * 0.50f;

            // 1. Forehead cempasúchil marigold blossom (v ≈ 0.76 -> y ≈ 123)
            DrawFolkFlower(g, cx, h * 0.24f, 18f, 32f, 10, accentA, accentB, cream);
            // Flanking temple swirls / dots
            using (var brB = new SolidBrush(accentB))
            using (var brA = new SolidBrush(accentA))
            using (var penA = new Pen(accentA, 5f))
            {
                g.FillEllipse(brB, cx - 54f, h * 0.26f, 14f, 22f);
                g.FillEllipse(brB, cx + 40f, h * 0.26f, 14f, 22f);
                g.FillEllipse(brA, cx - 72f, h * 0.30f, 10f, 16f);
                g.FillEllipse(brA, cx + 62f, h * 0.30f, 10f, 16f);
                g.DrawArc(penA, cx - 80f, h * 0.16f, 44f, 68f, 120f, 140f);
                g.DrawArc(penA, cx + 36f, h * 0.16f, 44f, 68f, 280f, 140f);
            }

            // 2. Ornate scalloped petal eye rings + deep hollow dark sockets (v ≈ 0.52 -> y ≈ 246)
            float eyeY = h * 0.48f;
            float eyeDx = w * 0.085f; // u = 0.415 and 0.585 matching mesh eyeIndent!
            DrawCalaveritaEye(g, cx - eyeDx, eyeY, 21f, 36f, 12, accentA, accentB, cream, dark);
            DrawCalaveritaEye(g, cx + eyeDx, eyeY, 21f, 36f, 12, accentA, accentB, cream, dark);

            // 3. Inverted heart / teardrop nose cavity (v ≈ 0.34 -> y ≈ 338)
            float noseY = h * 0.66f;
            using (var darkBr = new SolidBrush(dark))
            using (var rimPen = new Pen(accentB, 3f))
            {
                PointF[] nosePoly =
                {
                    new PointF(cx, noseY - 28f),
                    new PointF(cx + 12f, noseY + 4f),
                    new PointF(cx + 7f, noseY + 18f),
                    new PointF(cx, noseY + 10f),
                    new PointF(cx - 7f, noseY + 18f),
                    new PointF(cx - 12f, noseY + 4f),
                };
                g.FillPolygon(darkBr, nosePoly);
                g.DrawPolygon(rimPen, nosePoly);
            }

            // 4. Painted cheek floral dots
            using (var brA = new SolidBrush(accentA))
            using (var brB = new SolidBrush(accentB))
            {
                g.FillEllipse(brA, cx - 86f, h * 0.60f, 14f, 22f);
                g.FillEllipse(brA, cx + 72f, h * 0.60f, 14f, 22f);
                g.FillEllipse(brB, cx - 102f, h * 0.68f, 10f, 16f);
                g.FillEllipse(brB, cx + 92f, h * 0.68f, 10f, 16f);
            }

            // 5. Grinning Día de los Muertos painted smile with individual tooth blocks (v ≈ 0.15 -> y ≈ 435)
            float mouthY = h * 0.85f;
            float mouthW = 92f;
            using (var toothBr = new SolidBrush(cream))
            using (var darkPen = new Pen(dark, 4f))
            using (var thinPen = new Pen(dark, 3f))
            {
                // Curved cream tooth band
                FillRoundedOrRectToothRow(g, cx, mouthY, mouthW, 34f, toothBr, darkPen, thinPen);
                // Smile end curls
                g.DrawArc(darkPen, cx - mouthW * 0.5f - 22f, mouthY - 24f, 22f, 30f, 20f, 150f);
                g.DrawArc(darkPen, cx + mouthW * 0.5f, mouthY - 24f, 22f, 30f, 10f, 150f);
            }

            // 6. Subtle back-of-head crown mandala/swirl so skulls also look handcrafted from side angles
            DrawFolkFlower(g, 0f, h * 0.36f, 20f, 34f, 10, accentB, accentA, cream);
            DrawFolkFlower(g, w, h * 0.36f, 20f, 34f, 10, accentB, accentA, cream);

            bmp.Save(path, ImageFormat.Png);
        }

        private static void DrawFolkFlower(
            System.Drawing.Graphics g, float cx, float cy, float rx, float ry,
            int petals, GColor petalCol, GColor innerCol, GColor dotCol)
        {
            using var brP = new SolidBrush(petalCol);
            using var brI = new SolidBrush(innerCol);
            using var brD = new SolidBrush(dotCol);
            for (int i = 0; i < petals; i++)
            {
                float ang = i * (360f / petals) * Mathf.Deg2Rad;
                float px = cx + Mathf.Cos(ang) * rx;
                float py = cy + Mathf.Sin(ang) * ry;
                g.FillEllipse(brP, px - rx * 0.42f, py - ry * 0.36f, rx * 0.84f, ry * 0.72f);
            }
            g.FillEllipse(brI, cx - rx * 0.62f, cy - ry * 0.58f, rx * 1.24f, ry * 1.16f);
            g.FillEllipse(brD, cx - rx * 0.28f, cy - ry * 0.26f, rx * 0.56f, ry * 0.52f);
        }

        private static void DrawCalaveritaEye(
            System.Drawing.Graphics g, float cx, float cy, float rx, float ry,
            int petals, GColor petalA, GColor petalB, GColor dotCol, GColor socketCol)
        {
            using var brA = new SolidBrush(petalA);
            using var brB = new SolidBrush(petalB);
            using var brDot = new SolidBrush(dotCol);
            using var brSock = new SolidBrush(socketCol);

            // Outer ring of alternating scalloped marigold petals
            for (int i = 0; i < petals; i++)
            {
                float ang = i * (360f / petals) * Mathf.Deg2Rad;
                float px = cx + Mathf.Cos(ang) * rx * 1.04f;
                float py = cy + Mathf.Sin(ang) * ry * 1.02f;
                g.FillEllipse(i % 2 == 0 ? brA : brB, px - rx * 0.36f, py - ry * 0.30f, rx * 0.72f, ry * 0.60f);
            }
            // Crisp inner cream beaded ring
            g.FillEllipse(brDot, cx - rx * 0.88f, cy - ry * 0.86f, rx * 1.76f, ry * 1.72f);
            // Deep hollow dark eye socket
            g.FillEllipse(brSock, cx - rx * 0.74f, cy - ry * 0.74f, rx * 1.48f, ry * 1.48f);
        }

        private static void FillRoundedOrRectToothRow(
            System.Drawing.Graphics g, float cx, float cy, float totalW, float totalH,
            Brush toothBr, Pen borderPen, Pen linePen)
        {
            float left = cx - totalW * 0.5f;
            float top = cy - totalH * 0.5f;
            g.FillRectangle(toothBr, left, top, totalW, totalH);
            g.DrawRectangle(borderPen, left, top, totalW, totalH);
            // Horizontal jaw split
            g.DrawLine(linePen, left, cy, left + totalW, cy);
            // 7 vertical tooth divisions
            int teeth = 7;
            for (int t = 1; t < teeth; t++)
            {
                float tx = left + (totalW * t) / teeth;
                g.DrawLine(linePen, tx, top, tx, top + totalH);
            }
        }

        private static void GenerateCecyApronTexture(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // Rich matte black/charcoal café apron fabric
            g.Clear(GColor.FromArgb(255, 22, 22, 28));

            GColor hotPink = GColor.FromArgb(255, 255, 28, 134);
            GColor dimPink = GColor.FromArgb(145, 255, 28, 134);
            GColor turquoise = GColor.FromArgb(255, 56, 181, 174);
            GColor cream = GColor.FromArgb(255, 252, 246, 238);
            GColor plum = GColor.FromArgb(255, 42, 6, 26);

            // Subtle fabric weave lines
            using (var weavePen = new Pen(GColor.FromArgb(16, 255, 255, 255), 1f))
            {
                for (int y = 0; y < h; y += 6) g.DrawLine(weavePen, 0, y, w, y);
            }

            // Double rosa mexicano & turquoise trim border framing top & sides (bottom flows cleanly into waist belt!)
            using (var outerPen = new Pen(hotPink, 16f))
            using (var innerPen = new Pen(turquoise, 5f))
            {
                g.DrawLine(outerPen, 16, 16, w - 16, 16);
                g.DrawLine(outerPen, 16, 16, 16, h);
                g.DrawLine(outerPen, w - 16, 16, w - 16, h);

                g.DrawLine(innerPen, 34, 34, w - 34, 34);
                g.DrawLine(innerPen, 34, 34, 34, h);
                g.DrawLine(innerPen, w - 34, 34, w - 34, h);
            }

            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            // Upper-left chest (Cecy's left chest -> viewer's right)
            // White/cream square name badge framed in rosa mexicano & turquoise!
            float bx = 276f, by = 62f, bw = 178f, bh = 96f;
            using (var badgeBg = new SolidBrush(cream))
            using (var badgePink = new Pen(hotPink, 5f))
            using (var badgeTurq = new Pen(turquoise, 2f))
            using (var badgeText = new SolidBrush(plum))
            using (var nameFont = new GFont("Georgia", 46f, GFontStyle.Bold, GraphicsUnit.Pixel))
            {
                g.FillRectangle(badgeBg, bx, by, bw, bh);
                g.DrawRectangle(badgePink, bx, by, bw, bh);
                g.DrawRectangle(badgeTurq, bx + 6f, by + 6f, bw - 12f, bh - 12f);
                g.DrawString("Cecy", nameFont, badgeText, new RectangleF(bx, by, bw, bh), sf);
            }

            // Center apron branding: "MÉXICO MÁGICO" larger & crisper without competing pocket!
            using (var glowBrush = new SolidBrush(GColor.FromArgb(80, 255, 20, 128)))
            using (var pinkBrush = new SolidBrush(hotPink))
            using (var brandFont = new GFont("Georgia", 72f, GFontStyle.Bold, GraphicsUnit.Pixel))
            {
                g.DrawString("MÉXICO", brandFont, glowBrush, new RectangleF(24, 224, w - 48, 96), sf);
                g.DrawString("MÉXICO", brandFont, pinkBrush, new RectangleF(24, 220, w - 48, 96), sf);
                g.DrawString("MÁGICO", brandFont, glowBrush, new RectangleF(24, 316, w - 48, 96), sf);
                g.DrawString("MÁGICO", brandFont, pinkBrush, new RectangleF(24, 312, w - 48, 96), sf);
            }

            // Turquoise accent divider + crisp subtitle
            using (var divPen = new Pen(turquoise, 6f))
            using (var subFont = new GFont("Georgia", 30f, GFontStyle.Bold, GraphicsUnit.Pixel))
            using (var turqBrush = new SolidBrush(turquoise))
            {
                g.DrawLine(divPen, 84, 444, w - 84, 444);
                g.DrawString("CAFÉ & SNACK BAR", subFont, turqBrush, new RectangleF(24, 470, w - 48, 56), sf);
            }

            bmp.Save(path, ImageFormat.Png);
        }

        private static void GenerateCecyApronSkirtTexture(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(GColor.FromArgb(255, 22, 22, 28));

            GColor hotPink = GColor.FromArgb(255, 255, 28, 134);
            GColor turquoise = GColor.FromArgb(255, 56, 181, 174);

            // Subtle matching fabric weave
            using (var weavePen = new Pen(GColor.FromArgb(16, 255, 255, 255), 1f))
            {
                for (int y = 0; y < h; y += 6) g.DrawLine(weavePen, 0, y, w, y);
            }

            // Side vertical trim + bold bottom hem matching the chest bib so it reads as ONE continuous apron!
            using (var outerPen = new Pen(hotPink, 16f))
            using (var innerPen = new Pen(turquoise, 5f))
            {
                g.DrawLine(outerPen, 16, 0, 16, h - 16);
                g.DrawLine(outerPen, w - 16, 0, w - 16, h - 16);
                g.DrawLine(outerPen, 16, h - 16, w - 16, h - 16);

                g.DrawLine(innerPen, 34, 0, 34, h - 34);
                g.DrawLine(innerPen, w - 34, 0, w - 34, h - 34);
                g.DrawLine(innerPen, 34, h - 34, w - 34, h - 34);
            }

            // Centered wide utility/order pocket across the front skirt
            using (var pocketBg = new SolidBrush(GColor.FromArgb(255, 16, 16, 22)))
            using (var pocketPink = new Pen(hotPink, 6f))
            using (var pocketTurq = new Pen(turquoise, 3f))
            {
                g.FillRectangle(pocketBg, 108, 108, w - 216, 176);
                g.DrawRectangle(pocketPink, 108, 108, w - 216, 176);
                g.DrawLine(pocketTurq, 114, 128, w - 114, 128);
                // Center pocket stitch divider (pen/order pad!)
                g.DrawLine(pocketTurq, w * 0.5f, 108, w * 0.5f, 284);
            }

            bmp.Save(path, ImageFormat.Png);
        }

        private static void GenerateCecyApronStrapTexture(string path, int w, int h)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.Clear(GColor.FromArgb(255, 22, 22, 28));
            // Crisp woven hot-pink center stripe & subtle turquoise edge stitching
            using (var pinkBr = new SolidBrush(GColor.FromArgb(255, 255, 28, 134)))
            using (var turqBr = new SolidBrush(GColor.FromArgb(255, 56, 181, 174)))
            {
                g.FillRectangle(turqBr, 4, 0, 4, h);
                g.FillRectangle(turqBr, w - 8, 0, 4, h);
                g.FillRectangle(pinkBr, w / 2 - 8, 0, 16, h);
            }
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
                $"{TexDir}/T_MM_SpiralMenuCover.png",
                $"{TexDir}/T_MM_CecyApron.png",
                $"{TexDir}/T_MM_CecyApronSkirt.png",
                $"{TexDir}/T_MM_CecyApronStrap.png",
                $"{TexDir}/T_MM_Calaverita_0.png",
                $"{TexDir}/T_MM_Calaverita_1.png",
                $"{TexDir}/T_MM_Calaverita_2.png",
                $"{TexDir}/T_MM_Calaverita_3.png",
                $"{TexDir}/T_MM_Calaverita_4.png",
                $"{TexDir}/T_MM_Calaverita_5.png",
                $"{TexDir}/T_MM_Calaverita_6.png",
            };
            foreach (string p in clampPaths)
            {
                if (AssetImporter.GetAtPath(p) is TextureImporter ti)
                {
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    if (p == BannerTexPath)
                    {
                        ti.maxTextureSize = 2048;
                        ti.mipmapEnabled = true;
                        ti.filterMode = FilterMode.Trilinear;
                        ti.anisoLevel = 8;
                    }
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