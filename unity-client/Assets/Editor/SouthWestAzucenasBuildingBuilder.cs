using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UColor = UnityEngine.Color;
using GColor = System.Drawing.Color;
using GGraphics = System.Drawing.Graphics;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent builder for the northern building of Manzana SW (Av. Benito Juárez
    /// × Calle Azucenas × Calle Ignacio Mariscal), the matching charcoal-and-terracotta
    /// paver promenade (both raised east section and flush west section), and the 3 trees
    /// (1 large broad-canopy shade tree near the truncated curb + 2 young trees west).
    ///
    /// Strict user scope:
    ///   - NO floral mural on the West (Calle Ignacio Mariscal) wall: plain matte white stucco.
    ///   - NO stalls, NO booths, NO phone booths, NO benches, NO dumpsters, NO vehicles.
    ///   - ONLY the 3 trees on the North promenade (plus steel bollards placed by SouthAzucenasManzanasBuilder).
    /// </summary>
    public static class SouthWestAzucenasBuildingBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string RootName = "Manzana_SW_North_Building_Root";
        private const string TexDir = "Assets/GeneratedTextures";
        private const string MatDir = "Assets/Settings";

        public const string PaverTexPath = "Assets/GeneratedTextures/T_SW_Azucenas_PaverGrid.png";
        public const string PaverMatPath = "Assets/Settings/SW_Azucenas_PaverGrid.mat";
        public const string WoodDoorTexPath = "Assets/GeneratedTextures/T_SW_RusticWoodDoor.png";
        public const string ArchTileTexPath = "Assets/GeneratedTextures/T_SW_ArchCheckeredTiles.png";
        public const string ShutterTexPath = "Assets/GeneratedTextures/T_SW_WhiteMetalShutter.png";

        // Canonical building footprint (matches SouthEastAzucenasBuildingsBuilder.NorthFaceZ = -43.50f)
        public const float BaseY = -0.05f;         // Sunk slightly below flush Y=0.005 so zero base gap on either side
        public const float RaisedFloorY = 0.200f;
        public const float FlushFloorY = 0.005f;
        public const float NorthFaceZ = -43.50f;
        public const float SouthFaceZ = -62.50f;
        public const float EastFaceX = -12.00f;
        public const float WestFaceX = -52.00f;
        public const float ChamferEastZ = -47.20f;
        public const float ChamferNorthX = -15.70f;
        public const float RoofDeckY = 4.75f;
        public const float ParapetTopY = 5.20f;

        [MenuItem("MyVirtualCommunity/South Azucenas/Rebuild SW North Building & Trees")]
        public static void RebuildAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[SouthWestAzucenasBuildingBuilder] Failed to open scene: {ScenePath}");
                return;
            }
            BuildInOpenScene();
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[SouthWestAzucenasBuildingBuilder] Saved SW north building & 3 trees cleanly.");
        }

        public static void BuildInOpenScene(Transform optionalParent = null)
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            EnsureDir(TexDir);
            EnsureDir(MatDir);

            // Generate crisp procedural textures (imported synchronously)
            GeneratePaverGridTexture(PaverTexPath);
            GenerateRusticWoodDoorTexture(WoodDoorTexPath);
            GenerateArchCheckeredTileTexture(ArchTileTexPath);
            GenerateWhiteShutterTexture(ShutterTexPath);
            AssetDatabase.ImportAsset(PaverTexPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(WoodDoorTexPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(ArchTileTexPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(ShutterTexPath, ImportAssetOptions.ForceUpdate);
            ConfigureTextureImporter(PaverTexPath, repeat: true);
            ConfigureTextureImporter(WoodDoorTexPath, repeat: false);
            ConfigureTextureImporter(ArchTileTexPath, repeat: false);
            ConfigureTextureImporter(ShutterTexPath, repeat: true);

            // Matte no-grazing-rim architectural materials
            Material whiteStuccoMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_WhiteStucco.mat",
                new UColor(0.89f, 0.88f, 0.85f), smoothness: 0.04f, metallic: 0.0f);
            Material zocaloMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_DarkZocalo.mat",
                new UColor(0.32f, 0.32f, 0.31f), smoothness: 0.05f, metallic: 0.0f);
            Material corniceMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_DentilCornice.mat",
                new UColor(0.42f, 0.41f, 0.39f), smoothness: 0.05f, metallic: 0.0f);
            Material roofMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_RoofGrey.mat",
                new UColor(0.56f, 0.55f, 0.52f), smoothness: 0.04f, metallic: 0.0f);
            Material beigeAwningMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_BeigeAwning.mat",
                new UColor(0.73f, 0.62f, 0.46f), smoothness: 0.04f, metallic: 0.0f);
            Material awningValanceMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_AwningValance.mat",
                new UColor(0.65f, 0.54f, 0.39f), smoothness: 0.04f, metallic: 0.0f);
            Material blackSteelMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_BlackSteel.mat",
                new UColor(0.14f, 0.14f, 0.15f), smoothness: 0.06f, metallic: 0.0f);
            Material whiteDoorMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_WhiteMetalDoor.mat",
                new UColor(0.84f, 0.84f, 0.82f), smoothness: 0.06f, metallic: 0.0f);
            Material darkRevealMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_DarkReveal.mat",
                new UColor(0.16f, 0.16f, 0.17f), smoothness: 0.04f, metallic: 0.0f);
            Material windowGlassMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_WindowGlass.mat",
                new UColor(0.28f, 0.31f, 0.33f), smoothness: 0.08f, metallic: 0.0f);
            Material windowFrameMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_WindowFrame.mat",
                new UColor(0.90f, 0.89f, 0.86f), smoothness: 0.05f, metallic: 0.0f);
            Material pipeOrangeMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_PipeOrange.mat",
                new UColor(0.72f, 0.28f, 0.15f), smoothness: 0.05f, metallic: 0.0f);
            Material utilityBoxMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_UtilityBox.mat",
                new UColor(0.78f, 0.77f, 0.74f), smoothness: 0.05f, metallic: 0.0f);
            Material coolerMat = GetOrCreateMat($"{MatDir}/SW_NorthBldg_RoofCooler.mat",
                new UColor(0.62f, 0.56f, 0.48f), smoothness: 0.05f, metallic: 0.0f);

            Material woodDoorMat = GetOrCreateTexturedMat($"{MatDir}/SW_NorthBldg_RusticWoodDoor.mat", WoodDoorTexPath, smoothness: 0.06f);
            Material archTileMat = GetOrCreateTexturedMat($"{MatDir}/SW_NorthBldg_ArchCheckered.mat", ArchTileTexPath, smoothness: 0.05f);
            Material whiteShutterMat = GetOrCreateTexturedMat($"{MatDir}/SW_NorthBldg_WhiteShutter.mat", ShutterTexPath, smoothness: 0.06f);
            GetOrCreateTexturedMat(PaverMatPath, PaverTexPath, smoothness: 0.04f);

            // Tree materials (strictly matte, no white grazing rim)
            Material barkDarkMat = GetOrCreateMat($"{MatDir}/SW_Tree_BarkDark.mat",
                new UColor(0.28f, 0.23f, 0.18f), smoothness: 0.03f, metallic: 0.0f);
            Material barkLightMat = GetOrCreateMat($"{MatDir}/SW_Tree_BarkLight.mat",
                new UColor(0.50f, 0.46f, 0.39f), smoothness: 0.03f, metallic: 0.0f);
            Material soilMat = GetOrCreateMat($"{MatDir}/SW_Tree_Soil.mat",
                new UColor(0.26f, 0.21f, 0.15f), smoothness: 0.02f, metallic: 0.0f);
            Material pitCurbMat = GetOrCreateMat($"{MatDir}/SW_Tree_PitCurb.mat",
                new UColor(0.62f, 0.61f, 0.58f), smoothness: 0.04f, metallic: 0.0f);
            Material leafDarkMat = GetOrCreateMat($"{MatDir}/SW_Tree_LeafDark.mat",
                new UColor(0.18f, 0.29f, 0.14f), smoothness: 0.03f, metallic: 0.0f);
            Material leafMidMat = GetOrCreateMat($"{MatDir}/SW_Tree_LeafMid.mat",
                new UColor(0.26f, 0.39f, 0.17f), smoothness: 0.03f, metallic: 0.0f);
            Material leafFreshMat = GetOrCreateMat($"{MatDir}/SW_Tree_LeafFresh.mat",
                new UColor(0.32f, 0.44f, 0.20f), smoothness: 0.03f, metallic: 0.0f);

            GameObject root = new GameObject(RootName);
            if (optionalParent != null) root.transform.SetParent(optionalParent, false);
            root.transform.position = Vector3.zero;

            // 1. Unified 1-Story North Building (East corner + West wing, plain white West wall — NO mural!)
            BuildNorthBuilding(root.transform, whiteStuccoMat, zocaloMat, corniceMat, roofMat,
                beigeAwningMat, awningValanceMat, blackSteelMat, whiteDoorMat, darkRevealMat,
                windowGlassMat, windowFrameMat, pipeOrangeMat, utilityBoxMat, coolerMat,
                woodDoorMat, archTileMat, whiteShutterMat);

            // 2. ONLY the 3 trees on the North promenade (NO stalls, booths, signs, benches, dumpsters, or vehicles)
            BuildThreePromenadeTrees(root.transform, barkDarkMat, barkLightMat, soilMat, pitCurbMat,
                leafDarkMat, leafMidMat, leafFreshMat);

            Debug.Log("[SouthWestAzucenasBuildingBuilder] Built SW north building (plain white west wall) & 3 trees cleanly.");
        }

        // =========================================================================
        // BUILDING: 1-STORY CHAMFERED CORNER + WEST WING TO MARISCAL
        // =========================================================================

        private static void BuildNorthBuilding(Transform root, Material whiteMat, Material zocaloMat,
            Material corniceMat, Material roofMat, Material beigeAwningMat, Material awningValanceMat,
            Material blackSteelMat, Material whiteDoorMat, Material darkRevealMat,
            Material windowGlassMat, Material windowFrameMat, Material pipeOrangeMat,
            Material utilityBoxMat, Material coolerMat, Material woodDoorMat,
            Material archTileMat, Material whiteShutterMat)
        {
            Transform bldg = new GameObject("SW_North_Corner_And_West_Building").transform;
            bldg.SetParent(root, false);

            // 5-sided chamfered main building mass (CCW in XZ: SW -> SE -> E-Chamfer -> N-Chamfer -> NW)
            var footprint = new List<Vector2>
            {
                new Vector2(WestFaceX, SouthFaceZ),
                new Vector2(EastFaceX, SouthFaceZ),
                new Vector2(EastFaceX, ChamferEastZ),
                new Vector2(ChamferNorthX, NorthFaceZ),
                new Vector2(WestFaceX, NorthFaceZ)
            };
            CreateFlatPrism("SW_NorthBldg_MainMass", bldg, footprint, BaseY, RoofDeckY, whiteMat, addCollider: true);

            // Recessed flat gravel roof deck inside perimeter parapet
            var roofInset = new List<Vector2>
            {
                new Vector2(WestFaceX + 0.32f, SouthFaceZ + 0.32f),
                new Vector2(EastFaceX - 0.32f, SouthFaceZ + 0.32f),
                new Vector2(EastFaceX - 0.32f, ChamferEastZ - 0.22f),
                new Vector2(ChamferNorthX - 0.22f, NorthFaceZ - 0.32f),
                new Vector2(WestFaceX + 0.32f, NorthFaceZ - 0.32f)
            };
            CreateFlatPrism("SW_NorthBldg_RoofDeck", bldg, roofInset, RoofDeckY - 0.01f, RoofDeckY + 0.05f, roofMat, addCollider: false);

            // Perimeter parapet walls (Y = 4.75..5.20m)
            const float pt = 0.34f;
            CreateSubdividedWallBox("SW_NorthBldg_Parapet_South", bldg, WestFaceX, EastFaceX, RoofDeckY, ParapetTopY, SouthFaceZ, SouthFaceZ + pt, whiteMat);
            CreateSubdividedWallBox("SW_NorthBldg_Parapet_West", bldg, WestFaceX, WestFaceX + pt, RoofDeckY, ParapetTopY, SouthFaceZ, NorthFaceZ, whiteMat);
            CreateSubdividedWallBox("SW_NorthBldg_Parapet_East", bldg, EastFaceX - pt, EastFaceX, RoofDeckY, ParapetTopY, SouthFaceZ, ChamferEastZ, whiteMat);
            CreateSubdividedWallBox("SW_NorthBldg_Parapet_North", bldg, WestFaceX, ChamferNorthX, RoofDeckY, ParapetTopY, NorthFaceZ - pt, NorthFaceZ, whiteMat);

            Vector2 cA = new Vector2(ChamferNorthX, NorthFaceZ);
            Vector2 cB = new Vector2(EastFaceX, ChamferEastZ);
            Vector2 cDir = (cB - cA).normalized;             // SE
            Vector2 cOut = new Vector2(-cDir.y, cDir.x);     // NE outward (+0.707, +0.707)
            Vector2 cMid = 0.5f * (cA + cB);
            float cLen = Vector2.Distance(cA, cB);           // ~5.232m
            float cYaw = Mathf.Atan2(cOut.x, cOut.y) * Mathf.Rad2Deg; // +45 deg

            CreateOrientedBox("SW_NorthBldg_Parapet_Chamfer", bldg,
                new Vector3((cMid - cOut * (pt * 0.5f)).x, 0.5f * (RoofDeckY + ParapetTopY), (cMid - cOut * (pt * 0.5f)).y),
                new Vector3(cLen + 0.14f, ParapetTopY - RoofDeckY, pt),
                cYaw, whiteMat, addCollider: false);

            // Continuous dark-gray dentil top cornice wrapping East, NE chamfer & North (matching photos!)
            CreateBoxBounds("SW_NorthBldg_Cornice_East", bldg,
                EastFaceX - 0.04f, EastFaceX + 0.14f, 4.92f, 5.24f, SouthFaceZ, ChamferEastZ + 0.06f, corniceMat, addCollider: false);
            CreateBoxBounds("SW_NorthBldg_Cornice_North", bldg,
                WestFaceX - 0.06f, ChamferNorthX + 0.06f, 4.92f, 5.24f, NorthFaceZ - 0.04f, NorthFaceZ + 0.14f, corniceMat, addCollider: false);
            CreateOrientedBox("SW_NorthBldg_Cornice_Chamfer", bldg,
                new Vector3((cMid + cOut * 0.05f).x, 5.08f, (cMid + cOut * 0.05f).y),
                new Vector3(cLen + 0.20f, 0.32f, 0.18f),
                cYaw, corniceMat, addCollider: false);

            // Crisp dentil corbel strip beneath top cornice
            BuildDentilRow(bldg, "SW_Dentil_East", new Vector3(EastFaceX + 0.10f, 4.86f, SouthFaceZ + 0.40f),
                new Vector3(EastFaceX + 0.10f, 4.86f, ChamferEastZ - 0.25f), 0.38f, 0.09f, 0.12f, 0.10f, corniceMat);
            BuildDentilRow(bldg, "SW_Dentil_North", new Vector3(WestFaceX + 0.30f, 4.86f, NorthFaceZ + 0.10f),
                new Vector3(ChamferNorthX - 0.20f, 4.86f, NorthFaceZ + 0.10f), 0.38f, 0.09f, 0.12f, 0.10f, corniceMat);
            Vector2 dA = cA + cDir * 0.20f + cOut * 0.10f;
            Vector2 dB = cB - cDir * 0.20f + cOut * 0.10f;
            BuildDentilRow(bldg, "SW_Dentil_Chamfer", new Vector3(dA.x, 4.86f, dA.y),
                new Vector3(dB.x, 4.86f, dB.y), 0.38f, 0.09f, 0.12f, 0.10f, corniceMat);

            // Dark-gray stone zócalo along East face, NE chamfer, and East/Center North face (stops at X=-38.80)
            CreateBoxBounds("SW_NorthBldg_Zocalo_East", bldg,
                EastFaceX - 0.02f, EastFaceX + 0.07f, BaseY, 1.15f, SouthFaceZ, ChamferEastZ + 0.04f, zocaloMat, addCollider: false);
            CreateBoxBounds("SW_NorthBldg_Zocalo_North", bldg,
                -38.80f, ChamferNorthX + 0.04f, BaseY, 1.15f, NorthFaceZ - 0.02f, NorthFaceZ + 0.07f, zocaloMat, addCollider: false);
            CreateOrientedBox("SW_NorthBldg_Zocalo_Chamfer", bldg,
                new Vector3((cMid + cOut * 0.025f).x, 0.5f * (BaseY + 1.15f), (cMid + cOut * 0.025f).y),
                new Vector3(cLen + 0.08f, 1.15f - BaseY, 0.09f),
                cYaw, zocaloMat, addCollider: false);

            // --- NE CHAMFERED ENTRANCE: Tall Arched Checkered Niche + Rustic Double Wooden Door ---
            BuildChamferArchedEntrance(bldg, cMid, cOut, cYaw, darkRevealMat, woodDoorMat, archTileMat);

            // --- EAST FACADE (Av. Benito Juárez, X = -12.00, Z = -62.50..-47.20) ---
            // Long beige/tan sloped wedge awning + closed white ribbed metal roll-up shutters
            BuildWedgeAwningAlongZ("SW_NorthBldg_EastAwning", bldg,
                wallX: EastFaceX, outSignX: +1f, zStart: -61.80f, zEnd: -47.60f,
                bottomY: 2.55f, topY: 3.45f, projection: 1.15f,
                beigeAwningMat, awningValanceMat, blackSteelMat);

            float[][] eastShutters =
            {
                new[] { -61.10f, -57.90f },
                new[] { -57.00f, -53.80f },
                new[] { -52.90f, -48.30f }
            };
            for (int i = 0; i < eastShutters.Length; i++)
            {
                float z0 = eastShutters[i][0];
                float z1 = eastShutters[i][1];
                float zMid = 0.5f * (z0 + z1);
                float w = z1 - z0;
                CreateBoxBounds($"SW_EastShutter_Frame_{i}", bldg,
                    EastFaceX + 0.04f, EastFaceX + 0.09f, RaisedFloorY, 2.56f, z0 - 0.10f, z1 + 0.10f, darkRevealMat, addCollider: false);
                CreateBoxBounds($"SW_EastShutter_Face_{i}", bldg,
                    EastFaceX + 0.08f, EastFaceX + 0.12f, RaisedFloorY, 2.50f, z0, z1, whiteShutterMat, addCollider: false);
                // Raised corrugated seam ribs for crisp silhouette
                for (float ry = RaisedFloorY + 0.25f; ry <= 2.40f; ry += 0.25f)
                {
                    CreateBox($"SW_EastShutter_Rib_{i}_{ry:F2}", bldg,
                        new Vector3(EastFaceX + 0.128f, ry, zMid), new Vector3(0.015f, 0.022f, w - 0.04f), whiteDoorMat, addCollider: false);
                }
            }

            // --- NORTH FACADE (Calle Azucenas, Z = -43.50, X = -52.00..-15.70) ---
            // A) East/Center Beige Sloped Wedge Awning (X = -38.80..-16.30)
            BuildWedgeAwningAlongX("SW_NorthBldg_NorthAwning", bldg,
                wallZ: NorthFaceZ, outSignZ: +1f, xStart: -38.80f, xEnd: -16.30f,
                bottomY: 2.55f, topY: 3.45f, projection: 1.15f,
                beigeAwningMat, awningValanceMat, blackSteelMat);

            // B) Two High Clerestory Windows (X = -42.60..-39.20, Y = 2.45..3.35, side-by-side white-framed gray glass)
            float[] winCentersX = { -41.78f, -40.02f };
            for (int i = 0; i < winCentersX.Length; i++)
            {
                float wx = winCentersX[i];
                CreateBox($"SW_NorthWin_Frame_{i}", bldg,
                    new Vector3(wx, 2.90f, NorthFaceZ + 0.04f), new Vector3(1.42f, 0.90f, 0.08f), windowFrameMat, addCollider: false);
                CreateBox($"SW_NorthWin_Glass_{i}", bldg,
                    new Vector3(wx, 2.90f, NorthFaceZ + 0.075f), new Vector3(1.26f, 0.74f, 0.03f), windowGlassMat, addCollider: false);
                CreateBox($"SW_NorthWin_Transom_{i}", bldg,
                    new Vector3(wx, 2.90f, NorthFaceZ + 0.092f), new Vector3(1.30f, 0.045f, 0.02f), windowFrameMat, addCollider: false);
            }

            // C) Bare Black Steel Awning Skeleton Frame (NO fabric! X = -51.80..-43.00, Y = 2.38..3.45)
            BuildBareSteelAwningSkeleton("SW_NorthBldg_BareAwningFrame", bldg,
                wallZ: NorthFaceZ, outSignZ: +1f, xStart: -51.80f, xEnd: -43.00f,
                bottomY: 2.38f, topY: 3.45f, projection: 1.15f, blackSteelMat);

            // D) Recessed White Double Metal Service Door (X = -50.10..-47.30, Y = 0.00..2.22)
            CreateBoxBounds("SW_NorthBldg_ServiceDoorReveal", bldg,
                -50.20f, -47.20f, FlushFloorY, 2.30f, NorthFaceZ + 0.01f, NorthFaceZ + 0.06f, darkRevealMat, addCollider: false);
            CreateBoxBounds("SW_NorthBldg_ServiceDoorLeft", bldg,
                -50.08f, -48.72f, FlushFloorY, 2.22f, NorthFaceZ + 0.05f, NorthFaceZ + 0.10f, whiteDoorMat, addCollider: false);
            CreateBoxBounds("SW_NorthBldg_ServiceDoorRight", bldg,
                -48.68f, -47.32f, FlushFloorY, 2.22f, NorthFaceZ + 0.05f, NorthFaceZ + 0.10f, whiteDoorMat, addCollider: false);
            CreateBoxBounds("SW_NorthBldg_ServiceDoorSeam", bldg,
                -48.72f, -48.68f, FlushFloorY, 2.22f, NorthFaceZ + 0.06f, NorthFaceZ + 0.11f, darkRevealMat, addCollider: false);

            // E) Small Wall Utility Details (2 framed electrical boxes + 4 short orange conduit stubs)
            CreateBox("SW_NorthBldg_UtilBoxFrame_0", bldg,
                new Vector3(-45.60f, 1.45f, NorthFaceZ + 0.04f), new Vector3(0.50f, 0.42f, 0.08f), darkRevealMat, addCollider: false);
            CreateBox("SW_NorthBldg_UtilBox_0", bldg,
                new Vector3(-45.60f, 1.45f, NorthFaceZ + 0.085f), new Vector3(0.44f, 0.36f, 0.09f), utilityBoxMat, addCollider: false);
            CreateBox("SW_NorthBldg_UtilBoxFrame_1", bldg,
                new Vector3(-44.50f, 1.45f, NorthFaceZ + 0.04f), new Vector3(0.36f, 0.38f, 0.08f), darkRevealMat, addCollider: false);
            CreateBox("SW_NorthBldg_UtilBox_1", bldg,
                new Vector3(-44.50f, 1.45f, NorthFaceZ + 0.085f), new Vector3(0.30f, 0.32f, 0.09f), utilityBoxMat, addCollider: false);
            float[] conduitXs = { -46.30f, -46.08f, -44.20f, -43.98f };
            for (int i = 0; i < conduitXs.Length; i++)
            {
                GameObject pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pipe.name = $"SW_NorthBldg_Conduit_{i}";
                pipe.transform.SetParent(bldg, false);
                pipe.transform.localPosition = new Vector3(conduitXs[i], FlushFloorY + 0.17f, NorthFaceZ + 0.055f);
                pipe.transform.localScale = new Vector3(0.055f, 0.17f, 0.055f);
                if (pipe.TryGetComponent<Renderer>(out var pr)) pr.sharedMaterial = pipeOrangeMat;
                if (pipe.TryGetComponent<Collider>(out var pc)) UnityEngine.Object.DestroyImmediate(pc);
            }

            // F) Subtle weathered rooftop evaporative coolers (matching 413 C. Ignacio Mariscal roof silhouette)
            CreateBox("SW_NorthBldg_RoofCooler_0", bldg,
                new Vector3(-48.50f, RoofDeckY + 0.62f, -47.20f), new Vector3(1.15f, 1.15f, 1.15f), coolerMat, addCollider: false);
            CreateBox("SW_NorthBldg_RoofCooler_1", bldg,
                new Vector3(-45.20f, RoofDeckY + 0.56f, -46.40f), new Vector3(1.00f, 1.02f, 1.00f), coolerMat, addCollider: false);
        }

        private static void BuildChamferArchedEntrance(Transform parent, Vector2 cMid, Vector2 cOut, float cYaw,
            Material revealMat, Material woodDoorMat, Material archTileMat)
        {
            Transform grp = new GameObject("SW_Chamfer_ArchedEntrance").transform;
            grp.SetParent(parent, false);
            grp.localPosition = new Vector3(cMid.x, 0f, cMid.y);
            grp.localRotation = Quaternion.Euler(0f, cYaw, 0f);

            const float w = 1.85f;
            const float doorTopY = 2.35f;
            const float archCenterY = 3.42f;
            const float archRadius = w * 0.5f; // 0.925m -> top of arch at Y = 4.345m!

            // Dark recessed outer framing border behind wooden door + arch niche
            CreateBox("Entrance_RevealLower", grp,
                new Vector3(0f, 0.5f * (RaisedFloorY + archCenterY), 0.04f),
                new Vector3(w + 0.16f, archCenterY - RaisedFloorY, 0.08f), revealMat, addCollider: false);

            // Rustic double wooden door (Y = 0.20..2.35m)
            CreateBox("Entrance_WoodDoorLeft", grp,
                new Vector3(-w * 0.252f, 0.5f * (RaisedFloorY + doorTopY), 0.085f),
                new Vector3(w * 0.488f, doorTopY - RaisedFloorY, 0.04f), woodDoorMat, addCollider: false);
            CreateBox("Entrance_WoodDoorRight", grp,
                new Vector3(w * 0.252f, 0.5f * (RaisedFloorY + doorTopY), 0.085f),
                new Vector3(w * 0.488f, doorTopY - RaisedFloorY, 0.04f), woodDoorMat, addCollider: false);
            CreateBox("Entrance_WoodDoorSeam", grp,
                new Vector3(0f, 0.5f * (RaisedFloorY + doorTopY), 0.095f),
                new Vector3(0.03f, doorTopY - RaisedFloorY, 0.03f), revealMat, addCollider: false);

            // Upper checkered gray/off-white arched mosaic panel (rectangular midsection + smooth semicircle cap!)
            Mesh archMesh = BuildArchPanelMesh("SW_Chamfer_ArchTileMesh", w, doorTopY, archCenterY, archRadius, 24);
            GameObject archGo = new GameObject("Entrance_ArchCheckeredPanel");
            archGo.transform.SetParent(grp, false);
            archGo.transform.localPosition = new Vector3(0f, 0f, 0.115f);
            archGo.AddComponent<MeshFilter>().sharedMesh = archMesh;
            var mr = archGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = archTileMat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;

            // Threshold sill plate resting cleanly at raised sidewalk height
            CreateBox("Entrance_Threshold", grp,
                new Vector3(0f, RaisedFloorY + 0.015f, 0.18f),
                new Vector3(w + 0.24f, 0.03f, 0.30f), revealMat, addCollider: false);
        }

        // =========================================================================
        // 3 TREES ON THE NORTH PROMENADE (STRICTLY NO OTHER PROPS!)
        // =========================================================================

        private static void BuildThreePromenadeTrees(Transform root, Material barkDarkMat, Material barkLightMat,
            Material soilMat, Material pitCurbMat, Material leafDarkMat, Material leafMidMat, Material leafFreshMat)
        {
            Transform treesGrp = new GameObject("SW_NorthPromenade_Trees").transform;
            treesGrp.SetParent(root, false);

            // Tree 1: Large broad-canopy shade tree on the raised East sidewalk just east of the truncated curb
            BuildLargeShadeTree(treesGrp, "SW_Tree_01_LargeShade",
                new Vector3(-23.80f, RaisedFloorY, -38.10f), barkDarkMat, soilMat, pitCurbMat, leafDarkMat, leafMidMat);

            // Tree 2: Young slender tree on the flush west paver promenade (mid-west)
            BuildYoungTree(treesGrp, "SW_Tree_02_YoungMid",
                new Vector3(-37.20f, FlushFloorY, -41.10f), 3.0f, 2.0f, 5.5f, barkLightMat, soilMat, pitCurbMat, leafMidMat, leafFreshMat);

            // Tree 3: Young slender tree on the flush west paver promenade (west near bare awning)
            BuildYoungTree(treesGrp, "SW_Tree_03_YoungWest",
                new Vector3(-44.20f, FlushFloorY, -41.10f), 2.6f, 1.6f, -7.0f, barkLightMat, soilMat, pitCurbMat, leafFreshMat, leafMidMat);
        }

        private static void BuildLargeShadeTree(Transform parent, string name, Vector3 basePos,
            Material barkMat, Material soilMat, Material pitCurbMat, Material leafDarkMat, Material leafMidMat)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = basePos;

            // Concrete-rimmed square tree pit (1.30 x 1.30 m) cleanly proud of paver overlay (Y = +0.04m)
            BuildTreePit(t, 1.30f, 0.04f, pitCurbMat, soilMat);

            // Main trunk collider + multi-stemmed spreading trunk
            GameObject trunkCol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunkCol.name = "Trunk_Main";
            trunkCol.transform.SetParent(t, false);
            trunkCol.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            trunkCol.transform.localScale = new Vector3(0.42f, 0.95f, 0.42f);
            ApplyMat(trunkCol, barkMat, twoSided: false);

            Vector3[] branchEnds =
            {
                new Vector3(-1.35f, 2.65f, 0.65f),
                new Vector3(1.25f, 2.75f, 0.50f),
                new Vector3(0.90f, 2.80f, -1.10f),
                new Vector3(-1.05f, 2.60f, -0.95f),
                new Vector3(0.10f, 3.15f, 0.15f)
            };
            Vector3 branchOrigin = new Vector3(0f, 1.25f, 0f);
            for (int i = 0; i < branchEnds.Length; i++)
            {
                CreateBranchCylinder(t, $"Branch_{i}", branchOrigin, branchEnds[i], 0.19f - i * 0.015f, barkMat);
            }

            // Dense broad organic matte multi-clustered canopy (~6.8 m span, ~5.2 m peak height)
            var lobes = new (Vector3 pos, Vector3 scale, Vector3 rot, Material mat)[]
            {
                (new Vector3(0.00f, 3.65f, 0.00f), new Vector3(3.10f, 1.55f, 2.95f), new Vector3(4f, 12f, -3f), leafDarkMat),
                (new Vector3(-1.85f, 3.22f, 0.45f), new Vector3(2.35f, 1.25f, 2.15f), new Vector3(-6f, 28f, 8f), leafDarkMat),
                (new Vector3(1.80f, 3.28f, 0.35f), new Vector3(2.30f, 1.22f, 2.05f), new Vector3(5f, -22f, -7f), leafDarkMat),
                (new Vector3(-0.90f, 3.18f, -1.45f), new Vector3(2.15f, 1.18f, 2.00f), new Vector3(8f, 40f, 4f), leafDarkMat),
                (new Vector3(1.10f, 3.20f, -1.35f), new Vector3(2.10f, 1.15f, 1.95f), new Vector3(-5f, -35f, 6f), leafDarkMat),
                (new Vector3(-0.40f, 3.40f, 1.50f), new Vector3(2.15f, 1.15f, 1.90f), new Vector3(6f, 15f, -6f), leafMidMat),
                (new Vector3(0.95f, 3.48f, 1.20f), new Vector3(1.95f, 1.08f, 1.75f), new Vector3(-8f, -18f, 5f), leafMidMat),
                (new Vector3(-2.35f, 3.65f, -0.45f), new Vector3(1.65f, 1.00f, 1.55f), new Vector3(3f, 52f, -9f), leafMidMat),
                (new Vector3(2.25f, 3.72f, -0.55f), new Vector3(1.60f, 0.96f, 1.50f), new Vector3(-4f, -48f, 7f), leafMidMat),
                (new Vector3(-1.10f, 4.10f, -0.10f), new Vector3(2.05f, 1.15f, 1.85f), new Vector3(5f, 19f, 4f), leafMidMat),
                (new Vector3(0.85f, 4.18f, -0.25f), new Vector3(1.95f, 1.10f, 1.80f), new Vector3(-6f, -24f, -5f), leafMidMat),
                (new Vector3(0.05f, 4.50f, 0.15f), new Vector3(1.75f, 0.95f, 1.65f), new Vector3(2f, 31f, -3f), leafMidMat),
                (new Vector3(-1.55f, 4.12f, 0.95f), new Vector3(1.45f, 0.88f, 1.40f), new Vector3(-7f, 64f, 6f), leafDarkMat),
                (new Vector3(1.45f, 4.08f, 0.85f), new Vector3(1.40f, 0.86f, 1.35f), new Vector3(6f, -58f, -4f), leafDarkMat),
                (new Vector3(0.00f, 4.15f, -1.25f), new Vector3(1.55f, 0.92f, 1.45f), new Vector3(-4f, 10f, 7f), leafMidMat),
                (new Vector3(-0.35f, 4.78f, -0.15f), new Vector3(1.20f, 0.72f, 1.15f), new Vector3(4f, -14f, -2f), leafDarkMat)
            };
            for (int i = 0; i < lobes.Length; i++)
            {
                GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = $"CanopyLobe_{i}";
                s.transform.SetParent(t, false);
                s.transform.localPosition = lobes[i].pos;
                s.transform.localRotation = Quaternion.Euler(lobes[i].rot);
                s.transform.localScale = lobes[i].scale;
                ApplyMat(s, lobes[i].mat, twoSided: false);
                if (s.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
            }
        }

        private static void BuildYoungTree(Transform parent, string name, Vector3 basePos,
            float height, float crownWidth, float leanDeg, Material barkMat, Material soilMat,
            Material pitCurbMat, Material leafMainMat, Material leafAccentMat)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = basePos;

            // Flush concrete-framed square tree pit (1.00 x 1.00 m)
            BuildTreePit(t, 1.00f, 0.025f, pitCurbMat, soilMat);

            // Slender forked trunk (collider on lower trunk)
            Vector3 fork = new Vector3(Mathf.Sin(leanDeg * Mathf.Deg2Rad) * 0.25f, height * 0.44f, 0.04f);
            GameObject trunk = CreateBranchCylinder(t, "Trunk_Lower", Vector3.zero, fork, 0.10f, barkMat);
            if (trunk != null && trunk.GetComponent<Collider>() == null) trunk.AddComponent<CapsuleCollider>();

            Vector3 topA = fork + new Vector3(-crownWidth * 0.24f, height * 0.34f, crownWidth * 0.14f);
            Vector3 topB = fork + new Vector3(crownWidth * 0.26f, height * 0.36f, -crownWidth * 0.12f);
            Vector3 topC = fork + new Vector3(0.02f, height * 0.42f, 0.04f);
            CreateBranchCylinder(t, "Branch_A", fork, topA, 0.06f, barkMat);
            CreateBranchCylinder(t, "Branch_B", fork, topB, 0.06f, barkMat);
            CreateBranchCylinder(t, "Branch_C", fork, topC, 0.055f, barkMat);

            // Airy asymmetric leafy crown clusters
            var clusters = new (Vector3 pos, Vector3 scale, Material mat)[]
            {
                (topA + new Vector3(-0.08f, 0.12f, 0.04f), new Vector3(crownWidth * 0.56f, height * 0.28f, crownWidth * 0.50f), leafMainMat),
                (topB + new Vector3(0.06f, 0.10f, -0.04f), new Vector3(crownWidth * 0.54f, height * 0.27f, crownWidth * 0.48f), leafAccentMat),
                (topC + new Vector3(0.00f, 0.18f, 0.02f), new Vector3(crownWidth * 0.58f, height * 0.30f, crownWidth * 0.52f), leafMainMat),
                (fork + new Vector3(0.18f, height * 0.24f, 0.20f), new Vector3(crownWidth * 0.42f, height * 0.22f, crownWidth * 0.38f), leafAccentMat),
                (fork + new Vector3(-0.18f, height * 0.22f, -0.18f), new Vector3(crownWidth * 0.40f, height * 0.20f, crownWidth * 0.36f), leafMainMat)
            };
            for (int i = 0; i < clusters.Length; i++)
            {
                GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = $"CrownCluster_{i}";
                s.transform.SetParent(t, false);
                s.transform.localPosition = clusters[i].pos;
                s.transform.localScale = clusters[i].scale;
                ApplyMat(s, clusters[i].mat, twoSided: false);
                if (s.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
            }
        }

        private static void BuildTreePit(Transform parent, float size, float rimHeight, Material curbMat, Material soilMat)
        {
            float half = size * 0.5f;
            float rw = 0.11f;
            CreateBox("PitRim_N", parent, new Vector3(0f, rimHeight * 0.5f, half - rw * 0.5f), new Vector3(size, rimHeight, rw), curbMat, addCollider: false);
            CreateBox("PitRim_S", parent, new Vector3(0f, rimHeight * 0.5f, -half + rw * 0.5f), new Vector3(size, rimHeight, rw), curbMat, addCollider: false);
            CreateBox("PitRim_E", parent, new Vector3(half - rw * 0.5f, rimHeight * 0.5f, 0f), new Vector3(rw, rimHeight, size - rw * 2f), curbMat, addCollider: false);
            CreateBox("PitRim_W", parent, new Vector3(-half + rw * 0.5f, rimHeight * 0.5f, 0f), new Vector3(rw, rimHeight, size - rw * 2f), curbMat, addCollider: false);
            CreateBox("PitSoil", parent, new Vector3(0f, rimHeight * 0.45f, 0f), new Vector3(size - rw * 2f, rimHeight * 0.90f, size - rw * 2f), soilMat, addCollider: false);
        }

        private static GameObject CreateBranchCylinder(Transform parent, string name, Vector3 a, Vector3 b, float diameter, Material mat)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.05f) return null;
            GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = name;
            cyl.transform.SetParent(parent, false);
            cyl.transform.localPosition = 0.5f * (a + b);
            cyl.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            cyl.transform.localScale = new Vector3(diameter, len * 0.5f, diameter);
            ApplyMat(cyl, mat, twoSided: false);
            if (cyl.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
            return cyl;
        }

        // =========================================================================
        // AWNING & DETAIL HELPERS
        // =========================================================================

        private static void BuildWedgeAwningAlongX(string name, Transform parent, float wallZ, float outSignZ,
            float xStart, float xEnd, float bottomY, float topY, float projection,
            Material fabricMat, Material valanceMat, Material steelMat)
        {
            Transform grp = new GameObject(name).transform;
            grp.SetParent(parent, false);

            float z0 = wallZ;
            float z1 = wallZ + outSignZ * projection;
            float valanceH = 0.24f;

            // Sloped wedge fabric mesh (watertight top slope + vertical end cheeks + front valance)
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            // Top slope
            AddQuadDouble(verts, tris, uvs,
                new Vector3(xStart, topY, z0), new Vector3(xEnd, topY, z0),
                new Vector3(xEnd, bottomY, z1), new Vector3(xStart, bottomY, z1));
            // Left & right triangular end cheeks
            AddTriDouble(verts, tris, uvs,
                new Vector3(xStart, topY, z0), new Vector3(xStart, bottomY, z1), new Vector3(xStart, bottomY, z0));
            AddTriDouble(verts, tris, uvs,
                new Vector3(xEnd, topY, z0), new Vector3(xEnd, bottomY, z0), new Vector3(xEnd, bottomY, z1));

            Mesh m = new Mesh { name = $"{name}_SlopeMesh" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateNormals();
            m.RecalculateBounds();

            GameObject slope = new GameObject($"{name}_Slope");
            slope.transform.SetParent(grp, false);
            slope.AddComponent<MeshFilter>().sharedMesh = m;
            var smr = slope.AddComponent<MeshRenderer>();
            smr.sharedMaterial = fabricMat;
            smr.shadowCastingMode = ShadowCastingMode.TwoSided;

            // Front valance skirt
            float w = Mathf.Abs(xEnd - xStart);
            CreateBox($"{name}_Valance", grp,
                new Vector3(0.5f * (xStart + xEnd), bottomY - valanceH * 0.5f, z1 - outSignZ * 0.02f),
                new Vector3(w, valanceH, 0.04f), valanceMat, addCollider: false);

            // Black steel end brackets
            foreach (float bx in new[] { xStart + 0.02f, xEnd - 0.02f })
            {
                CreateBranchCylinder(grp, $"{name}_BracketTop_{bx:F1}",
                    new Vector3(bx, topY - 0.02f, z0), new Vector3(bx, bottomY, z1), 0.03f, steelMat);
                CreateBranchCylinder(grp, $"{name}_BracketBot_{bx:F1}",
                    new Vector3(bx, bottomY, z0), new Vector3(bx, bottomY, z1), 0.03f, steelMat);
            }
        }

        private static void BuildWedgeAwningAlongZ(string name, Transform parent, float wallX, float outSignX,
            float zStart, float zEnd, float bottomY, float topY, float projection,
            Material fabricMat, Material valanceMat, Material steelMat)
        {
            Transform grp = new GameObject(name).transform;
            grp.SetParent(parent, false);

            float x0 = wallX;
            float x1 = wallX + outSignX * projection;
            float valanceH = 0.24f;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            AddQuadDouble(verts, tris, uvs,
                new Vector3(x0, topY, zStart), new Vector3(x0, topY, zEnd),
                new Vector3(x1, bottomY, zEnd), new Vector3(x1, bottomY, zStart));
            AddTriDouble(verts, tris, uvs,
                new Vector3(x0, topY, zStart), new Vector3(x1, bottomY, zStart), new Vector3(x0, bottomY, zStart));
            AddTriDouble(verts, tris, uvs,
                new Vector3(x0, topY, zEnd), new Vector3(x0, bottomY, zEnd), new Vector3(x1, bottomY, zEnd));

            Mesh m = new Mesh { name = $"{name}_SlopeMesh" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateNormals();
            m.RecalculateBounds();

            GameObject slope = new GameObject($"{name}_Slope");
            slope.transform.SetParent(grp, false);
            slope.AddComponent<MeshFilter>().sharedMesh = m;
            var smr = slope.AddComponent<MeshRenderer>();
            smr.sharedMaterial = fabricMat;
            smr.shadowCastingMode = ShadowCastingMode.TwoSided;

            float len = Mathf.Abs(zEnd - zStart);
            CreateBox($"{name}_Valance", grp,
                new Vector3(x1 - outSignX * 0.02f, bottomY - valanceH * 0.5f, 0.5f * (zStart + zEnd)),
                new Vector3(0.04f, valanceH, len), valanceMat, addCollider: false);

            foreach (float bz in new[] { zStart + 0.02f, zEnd - 0.02f })
            {
                CreateBranchCylinder(grp, $"{name}_BracketTop_{bz:F1}",
                    new Vector3(x0, topY - 0.02f, bz), new Vector3(x1, bottomY, bz), 0.03f, steelMat);
                CreateBranchCylinder(grp, $"{name}_BracketBot_{bz:F1}",
                    new Vector3(x0, bottomY, bz), new Vector3(x1, bottomY, bz), 0.03f, steelMat);
            }
        }

        private static void BuildBareSteelAwningSkeleton(string name, Transform parent, float wallZ, float outSignZ,
            float xStart, float xEnd, float bottomY, float topY, float projection, Material steelMat)
        {
            Transform grp = new GameObject(name).transform;
            grp.SetParent(parent, false);

            float z0 = wallZ + outSignZ * 0.02f;
            float z1 = wallZ + outSignZ * projection;
            float valanceBotY = bottomY - 0.20f;
            const float d = 0.035f;

            // Horizontal stringers (top wall bar, bottom wall bar, front top bar, front valance bar)
            CreateBranchCylinder(grp, "Bar_WallTop", new Vector3(xStart, topY, z0), new Vector3(xEnd, topY, z0), d, steelMat);
            CreateBranchCylinder(grp, "Bar_WallBot", new Vector3(xStart, bottomY, z0), new Vector3(xEnd, bottomY, z0), d, steelMat);
            CreateBranchCylinder(grp, "Bar_FrontTop", new Vector3(xStart, bottomY, z1), new Vector3(xEnd, bottomY, z1), d, steelMat);
            CreateBranchCylinder(grp, "Bar_FrontValanceBot", new Vector3(xStart, valanceBotY, z1), new Vector3(xEnd, valanceBotY, z1), d, steelMat);

            // Sloped ribs, horizontal bottom ties & vertical valance posts (matching 200 Azucenas / 413 Mariscal!)
            int ribCount = 8;
            for (int i = 0; i < ribCount; i++)
            {
                float x = Mathf.Lerp(xStart, xEnd, i / (float)(ribCount - 1));
                CreateBranchCylinder(grp, $"Rib_Slope_{i}", new Vector3(x, topY, z0), new Vector3(x, bottomY, z1), d * 0.9f, steelMat);
                CreateBranchCylinder(grp, $"Rib_Tie_{i}", new Vector3(x, bottomY, z0), new Vector3(x, bottomY, z1), d * 0.85f, steelMat);
                CreateBranchCylinder(grp, $"Rib_Valance_{i}", new Vector3(x, bottomY, z1), new Vector3(x, valanceBotY, z1), d * 0.85f, steelMat);
                if (i < ribCount - 1)
                {
                    float xNext = Mathf.Lerp(xStart, xEnd, (i + 1) / (float)(ribCount - 1));
                    // Subtle diagonal brace echoing the weathered bent steel skeleton in Photo 200 Azucenas
                    CreateBranchCylinder(grp, $"Rib_Diag_{i}", new Vector3(x, topY, z0), new Vector3(xNext, bottomY, z1), d * 0.7f, steelMat);
                }
            }
        }

        private static void BuildDentilRow(Transform parent, string name, Vector3 a, Vector3 b,
            float spacing, float bw, float bh, float bd, Material mat)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < spacing) return;
            int count = Mathf.Max(2, Mathf.FloorToInt(len / spacing));
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Transform grp = new GameObject(name).transform;
            grp.SetParent(parent, false);
            for (int i = 0; i <= count; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)count);
                CreateOrientedBox($"D_{i}", grp, p, new Vector3(bd, bh, bw), yaw, mat, addCollider: false);
            }
        }

        // =========================================================================
        // PROCEDURAL TEXTURE GENERATORS
        // =========================================================================

        private static void GeneratePaverGridTexture(string path)
        {
            const int size = 512;
            using (var bmp = new Bitmap(size, size, PixelFormat.Format24bppRgb))
            using (var g = GGraphics.FromImage(bmp))
            {
                // Dark charcoal-gray concrete paver field
                g.Clear(GColor.FromArgb(108, 110, 112));
                var rng = new System.Random(1750);
                int tile = 64; // 8x8 tiles per repeat (~3.2m x 3.2m world)
                for (int r = 0; r < 8; r++)
                {
                    for (int c = 0; c < 8; c++)
                    {
                        bool isBand = (r == 0 || c == 0);
                        int jitter = rng.Next(-9, 10);
                        GColor col = isBand
                            ? GColor.FromArgb(ClampByte(170 + jitter), ClampByte(142 + jitter), ClampByte(124 + jitter)) // terracotta/beige band
                            : GColor.FromArgb(ClampByte(106 + jitter), ClampByte(108 + jitter), ClampByte(111 + jitter)); // charcoal paver
                        using (var br = new SolidBrush(col))
                            g.FillRectangle(br, c * tile + 1, r * tile + 1, tile - 2, tile - 2);
                    }
                }
                using (var grout = new Pen(GColor.FromArgb(72, 73, 74), 2))
                {
                    for (int i = 0; i <= 8; i++)
                    {
                        g.DrawLine(grout, i * tile, 0, i * tile, size);
                        g.DrawLine(grout, 0, i * tile, size, i * tile);
                    }
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenerateRusticWoodDoorTexture(string path)
        {
            const int w = 256, h = 512;
            using (var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            using (var g = GGraphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(132, 92, 54));
                var rng = new System.Random(788);
                int cols = 4;
                int rows = 6;
                int cw = w / cols, rh = h / rows;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int j = rng.Next(-22, 22);
                        using (var br = new SolidBrush(GColor.FromArgb(ClampByte(138 + j), ClampByte(95 + (int)(j * 0.7)), ClampByte(52 + (int)(j * 0.5)))))
                            g.FillRectangle(br, c * cw + 2, r * rh + 2, cw - 4, rh - 4);
                        using (var grain = new Pen(GColor.FromArgb(88, 56, 30), 1))
                        {
                            for (int k = 0; k < 4; k++)
                            {
                                int gx = c * cw + 8 + k * 14 + rng.Next(-3, 4);
                                g.DrawLine(grain, gx, r * rh + 3, gx + rng.Next(-2, 3), (r + 1) * rh - 3);
                            }
                        }
                    }
                }
                using (var border = new Pen(GColor.FromArgb(58, 38, 22), 5))
                {
                    for (int c = 0; c <= cols; c++) g.DrawLine(border, c * cw, 0, c * cw, h);
                    for (int r = 0; r <= rows; r++) g.DrawLine(border, 0, r * rh, w, r * rh);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenerateArchCheckeredTileTexture(string path)
        {
            const int size = 256;
            using (var bmp = new Bitmap(size, size, PixelFormat.Format24bppRgb))
            using (var g = GGraphics.FromImage(bmp))
            {
                // Matches the distinctive gray/off-white checkered mosaic inside the arched corner niche (Photo 788 Av. Juárez)
                g.Clear(GColor.FromArgb(208, 206, 200));
                int cols = 4, rows = 4;
                int cw = size / cols, rh = size / rows;
                GColor[] palette =
                {
                    GColor.FromArgb(196, 194, 188),
                    GColor.FromArgb(118, 118, 116),
                    GColor.FromArgb(156, 155, 150),
                    GColor.FromArgb(100, 98, 95)
                };
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        GColor col = palette[(r * 3 + c) % palette.Length];
                        using (var br = new SolidBrush(col))
                            g.FillRectangle(br, c * cw, r * rh, cw, rh);
                        using (var pen = new Pen(GColor.FromArgb(84, 84, 82), 2))
                            g.DrawRectangle(pen, c * cw, r * rh, cw, rh);
                    }
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void GenerateWhiteShutterTexture(string path)
        {
            const int w = 256, h = 256;
            using (var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            using (var g = GGraphics.FromImage(bmp))
            {
                g.Clear(GColor.FromArgb(214, 213, 209));
                int slats = 16;
                int sh = h / slats;
                for (int i = 0; i < slats; i++)
                {
                    using (var top = new SolidBrush(GColor.FromArgb(224, 223, 219)))
                        g.FillRectangle(top, 0, i * sh, w, sh - 3);
                    using (var gap = new SolidBrush(GColor.FromArgb(150, 149, 146)))
                        g.FillRectangle(gap, 0, (i + 1) * sh - 3, w, 3);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        // =========================================================================
        // GEOMETRY & MATERIAL HELPERS
        // =========================================================================

        private static Mesh BuildArchPanelMesh(string name, float width, float baseY, float archCenterY, float radius, int segs)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            float halfW = width * 0.5f;
            float totalH = (archCenterY + radius) - baseY;

            // Rectangular lower fill (baseY -> archCenterY), facing +Z outward (separate front vertices!)
            verts.Add(new Vector3(-halfW, baseY, 0f));
            verts.Add(new Vector3(halfW, baseY, 0f));
            verts.Add(new Vector3(halfW, archCenterY, 0f));
            verts.Add(new Vector3(-halfW, archCenterY, 0f));
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, (archCenterY - baseY) / totalH));
            uvs.Add(new Vector2(0f, (archCenterY - baseY) / totalH));
            tris.AddRange(new[] { 0, 1, 2, 0, 2, 3 });

            // Semicircle cap, facing +Z outward
            int centerIdx = verts.Count;
            verts.Add(new Vector3(0f, archCenterY, 0f));
            uvs.Add(new Vector2(0.5f, (archCenterY - baseY) / totalH));
            for (int i = 0; i <= segs; i++)
            {
                float ang = Mathf.PI * i / segs; // 0 (right) -> PI (left)
                float px = Mathf.Cos(ang) * radius;
                float py = archCenterY + Mathf.Sin(ang) * radius;
                verts.Add(new Vector3(px, py, 0f));
                uvs.Add(new Vector2(0.5f + px / width, (py - baseY) / totalH));
            }
            for (int i = 0; i < segs; i++)
            {
                tris.Add(centerIdx);
                tris.Add(centerIdx + 1 + i);
                tris.Add(centerIdx + 1 + i + 1);
            }

            // Explicit +Z normals for Unity's left-handed frame facing chamfer outward
            var norms = new Vector3[verts.Count];
            for (int i = 0; i < norms.Length; i++) norms[i] = Vector3.forward;

            Mesh m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateBounds();
            return m;
        }

        private static void CreateSubdividedWallBox(string name, Transform parent,
            float x0, float x1, float y0, float y1, float z0, float z1, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0.5f * (x0 + x1), 0.5f * (y0 + y1), 0.5f * (z0 + z1));
            go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
            ApplyMat(go, mat, twoSided: true);
        }

        private static void CreateBoxBounds(string name, Transform parent,
            float x0, float x1, float y0, float y1, float z0, float z1, Material mat, bool addCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0.5f * (x0 + x1), 0.5f * (y0 + y1), 0.5f * (z0 + z1));
            go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
            ApplyMat(go, mat, twoSided: true);
            if (!addCollider && go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
        }

        private static void CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool addCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            ApplyMat(go, mat, twoSided: true);
            if (!addCollider && go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
        }

        private static GameObject CreateOrientedBox(string name, Transform parent, Vector3 pos, Vector3 scale, float yawDeg, Material mat, bool addCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = scale;
            ApplyMat(go, mat, twoSided: true);
            if (!addCollider && go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
            return go;
        }

        private static void CreateFlatPrism(string name, Transform parent, List<Vector2> poly, float y0, float y1, Material mat, bool addCollider)
        {
            if (poly == null || poly.Count < 3) return;
            var p = new List<Vector2>(poly);
            float area = 0f;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count];
                area += (a.x * b.y - b.x * a.y);
            }
            if (area < 0f) p.Reverse(); // CCW -> top cap (0, i+1, i) faces +Y

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var normals = new List<Vector3>();

            // Top cap
            int topStart = verts.Count;
            for (int i = 0; i < p.Count; i++)
            {
                verts.Add(new Vector3(p[i].x, y1, p[i].y));
                uvs.Add(p[i] * 0.25f);
                normals.Add(Vector3.up);
            }
            for (int i = 1; i < p.Count - 1; i++)
            {
                tris.Add(topStart); tris.Add(topStart + i + 1); tris.Add(topStart + i);
            }

            // Subdivided 6x3 side walls with clean analytical outward normals (zero diagonal dusk shading artifacts!)
            const int segU = 6, segV = 3;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i];
                Vector2 b = p[(i + 1) % p.Count];
                Vector2 edge = b - a;
                float edgeLen = edge.magnitude;
                if (edgeLen < 1e-4f) continue;
                Vector3 nOut = new Vector3(edge.y / edgeLen, 0f, -edge.x / edgeLen); // CCW right-hand outward

                int wallBase = verts.Count;
                for (int r = 0; r <= segV; r++)
                {
                    float fv = r / (float)segV;
                    float y = Mathf.Lerp(y0, y1, fv);
                    for (int c = 0; c <= segU; c++)
                    {
                        float fu = c / (float)segU;
                        Vector2 xz = Vector2.Lerp(a, b, fu);
                        verts.Add(new Vector3(xz.x, y, xz.y));
                        uvs.Add(new Vector2(fu * edgeLen * 0.25f, fv * (y1 - y0) * 0.25f));
                        normals.Add(nOut);
                    }
                }
                int stride = segU + 1;
                for (int r = 0; r < segV; r++)
                {
                    for (int c = 0; c < segU; c++)
                    {
                        int i0 = wallBase + r * stride + c;
                        int i1 = i0 + 1;
                        int i2 = i0 + stride + 1;
                        int i3 = i0 + stride;
                        tris.Add(i0); tris.Add(i2); tris.Add(i1);
                        tris.Add(i0); tris.Add(i3); tris.Add(i2);
                    }
                }
            }

            Mesh m = new Mesh { name = $"{name}_Mesh" };
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateTangents();
            m.RecalculateBounds();

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private static void AddQuadDouble(List<Vector3> v, List<int> t, List<Vector2> u, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            // Separate vertices for front and back faces so RecalculateNormals() NEVER cancels to zero!
            int kf = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            u.Add(Vector2.zero); u.Add(Vector2.right); u.Add(Vector2.one); u.Add(Vector2.up);
            t.AddRange(new[] { kf, kf + 1, kf + 2, kf, kf + 2, kf + 3 });

            int kb = v.Count;
            v.Add(a); v.Add(d); v.Add(c); v.Add(b);
            u.Add(Vector2.zero); u.Add(Vector2.up); u.Add(Vector2.one); u.Add(Vector2.right);
            t.AddRange(new[] { kb, kb + 1, kb + 2, kb, kb + 2, kb + 3 });
        }

        private static void AddTriDouble(List<Vector3> v, List<int> t, List<Vector2> u, Vector3 a, Vector3 b, Vector3 c)
        {
            int kf = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            u.Add(Vector2.zero); u.Add(Vector2.right); u.Add(Vector2.up);
            t.AddRange(new[] { kf, kf + 1, kf + 2 });

            int kb = v.Count;
            v.Add(a); v.Add(c); v.Add(b);
            u.Add(Vector2.zero); u.Add(Vector2.up); u.Add(Vector2.right);
            t.AddRange(new[] { kb, kb + 1, kb + 2 });
        }

        private static void ApplyMat(GameObject go, Material mat, bool twoSided)
        {
            if (go.TryGetComponent<Renderer>(out var r))
            {
                r.sharedMaterial = mat;
                if (twoSided) r.shadowCastingMode = ShadowCastingMode.TwoSided;
            }
        }

        private static Material GetOrCreateMat(string path, UColor color, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            DisableGrazingSpecular(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateTexturedMat(string path, string texPath, float smoothness)
        {
            Material mat = GetOrCreateMat(path, UColor.white, smoothness, 0.0f);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            DisableGrazingSpecular(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void DisableGrazingSpecular(Material mat)
        {
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0.0f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0.0f);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }

        private static void ConfigureTextureImporter(string path, bool repeat)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }

        private static void EnsureDir(string dir)
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }

        private static int ClampByte(int v) => v < 0 ? 0 : (v > 255 ? 255 : v);
    }
}
