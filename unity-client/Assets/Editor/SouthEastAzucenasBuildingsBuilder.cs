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
    /// Idempotent builder for the two northern buildings of Manzana SE-1
    /// (bounded by Calle Azucenas on the North, Av. Benito Juárez on the West,
    /// and Calle Manuel Doblado on the East):
    ///   1. Juarez Race &amp; Sports (SE corner, white stucco, chamfered NW corner,
    ///      sweeping concave parapet rising to rounded crest, procedural jaguar sign)
    ///   2. 123 Azucenas Yellow-Ochre Building (NE corner of SE-1, taller boxy stucco
    ///      with recessed north wall panel, projecting weathered parapet, and rooftop
    ///      open steel truss grid + triangular antenna frame)
    /// </summary>
    public static class SouthEastAzucenasBuildingsBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string RootName = "Manzana_SE1_North_Buildings_Root";
        private const string TexDir = "Assets/GeneratedTextures";
        private const string MatDir = "Assets/Settings";
        private const string SignTexPath = "Assets/GeneratedTextures/Sign_JuarezRaceAndSports.png";

        // Canonical grounding & footprint coordinates (sitting directly on SidewalkTopY = 0.200m)
        public const float BaseY = 0.200f;
        public const float NorthFaceZ = -43.50f;
        public const float JuarezWestX = 12.00f;
        public const float SharedWallX = 29.00f;
        public const float JuarezSouthZ = -63.00f;
        public const float YellowEastX = 44.70f;
        public const float YellowSouthZ = -62.50f;

        // Chamfered NW corner of Juarez Race & Sports
        public const float ChamferWestZ = -47.50f;
        public const float ChamferNorthX = 16.00f;

        [MenuItem("MyVirtualCommunity/South Azucenas/Rebuild SE-1 North Buildings")]
        public static void RebuildAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[SouthEastAzucenasBuildingsBuilder] Failed to open scene: {ScenePath}");
                return;
            }
            BuildInOpenScene();
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[SouthEastAzucenasBuildingsBuilder] Saved SE-1 north buildings cleanly.");
        }

        public static void BuildInOpenScene(Transform optionalParent = null)
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            EnsureDir(TexDir);
            EnsureDir(MatDir);

            // Generate crisp procedural signage texture for Juarez Race & Sports
            GenerateJuarezRaceAndSportsSignTexture(SignTexPath);
            AssetDatabase.ImportAsset(SignTexPath, ImportAssetOptions.ForceUpdate);
            ConfigureAlphaTextureImporter(SignTexPath);

            // Create / reuse matte architectural materials matching real photos
            Material whiteStuccoMat = GetOrCreateMat($"{MatDir}/SE1_JuarezRace_WhiteStucco.mat",
                new UColor(0.89f, 0.88f, 0.86f), smoothness: 0.08f, metallic: 0.0f);
            Material whiteTrimMat = GetOrCreateMat($"{MatDir}/SE1_JuarezRace_Trim.mat",
                new UColor(0.82f, 0.81f, 0.78f), smoothness: 0.08f, metallic: 0.0f);
            Material shutterDarkMat = GetOrCreateMat($"{MatDir}/SE1_JuarezRace_DarkShutter.mat",
                new UColor(0.24f, 0.25f, 0.27f), smoothness: 0.18f, metallic: 0.25f);
            Material alcoveDarkMat = GetOrCreateMat($"{MatDir}/SE1_JuarezRace_AlcoveDark.mat",
                new UColor(0.11f, 0.11f, 0.12f), smoothness: 0.05f, metallic: 0.0f);
            Material plaqueDarkMat = GetOrCreateMat($"{MatDir}/SE1_JuarezRace_Plaque.mat",
                new UColor(0.12f, 0.18f, 0.15f), smoothness: 0.16f, metallic: 0.15f);
            Material roofGreyMat = GetOrCreateMat($"{MatDir}/SE1_JuarezRace_RoofGrey.mat",
                new UColor(0.62f, 0.61f, 0.59f), smoothness: 0.06f, metallic: 0.0f);
            Material concreteThresholdMat = GetOrCreateMat($"{MatDir}/SE1_ConcreteThreshold.mat",
                new UColor(0.55f, 0.54f, 0.51f), smoothness: 0.08f, metallic: 0.0f);

            Material yellowOchreMat = GetOrCreateMat($"{MatDir}/SE1_123Az_YellowOchre.mat",
                new UColor(0.76f, 0.62f, 0.37f), smoothness: 0.08f, metallic: 0.0f);
            Material yellowOchreLightMat = GetOrCreateMat($"{MatDir}/SE1_123Az_YellowOchreLight.mat",
                new UColor(0.82f, 0.70f, 0.44f), smoothness: 0.08f, metallic: 0.0f);
            Material yellowParapetMat = GetOrCreateMat($"{MatDir}/SE1_123Az_YellowParapet.mat",
                new UColor(0.66f, 0.54f, 0.34f), smoothness: 0.06f, metallic: 0.0f);
            Material steelDarkMat = GetOrCreateMat($"{MatDir}/SE1_SteelDark.mat",
                new UColor(0.22f, 0.23f, 0.25f), smoothness: 0.28f, metallic: 0.55f);
            Material utilityGreyMat = GetOrCreateMat($"{MatDir}/SE1_UtilityGrey.mat",
                new UColor(0.46f, 0.47f, 0.48f), smoothness: 0.15f, metallic: 0.20f);

            Material signMat = GetOrCreateAlphaCutoutMat($"{MatDir}/SE1_JuarezRace_Sign.mat", SignTexPath);

            GameObject root = new GameObject(RootName);
            if (optionalParent != null) root.transform.SetParent(optionalParent, false);
            root.transform.position = Vector3.zero;

            // 1. Juarez Race & Sports (SE corner Av. Juárez x Calle Azucenas)
            BuildJuarezRaceAndSports(root.transform, whiteStuccoMat, whiteTrimMat, shutterDarkMat,
                alcoveDarkMat, plaqueDarkMat, roofGreyMat, concreteThresholdMat, signMat, steelDarkMat);

            // 2. 123 Azucenas Yellow-Ochre Building (SW corner Calle Azucenas x Manuel Doblado)
            BuildYellowOchreBuilding(root.transform, yellowOchreMat, yellowOchreLightMat, yellowParapetMat,
                roofGreyMat, steelDarkMat, shutterDarkMat, utilityGreyMat);

            Debug.Log("[SouthEastAzucenasBuildingsBuilder] Built Juarez Race & Sports + 123 Azucenas yellow-ochre building.");
        }

        // =========================================================================
        // BUILDING 1: JUAREZ RACE & SPORTS
        // =========================================================================

        private static void BuildJuarezRaceAndSports(
            Transform root, Material whiteMat, Material trimMat, Material shutterMat,
            Material alcoveMat, Material plaqueMat, Material roofMat, Material thresholdMat,
            Material signMat, Material steelMat)
        {
            GameObject bldg = new GameObject("Juarez_Race_And_Sports_Building");
            bldg.transform.SetParent(root, false);

            const float roofDeckY = 5.05f;
            const float parapetThick = 0.34f;
            const float eavesTopY = 5.28f;
            const float cornerRiseY = 7.25f;
            const float crestPeakY = 7.62f;

            // 5-sided chamfered main building mass (CCW in XZ: SW -> SE -> NE -> N-Chamfer -> W-Chamfer)
            var footprint = new List<Vector2>
            {
                new Vector2(JuarezWestX, JuarezSouthZ),
                new Vector2(SharedWallX, JuarezSouthZ),
                new Vector2(SharedWallX, NorthFaceZ),
                new Vector2(ChamferNorthX, NorthFaceZ),
                new Vector2(JuarezWestX, ChamferWestZ)
            };
            CreateFlatPrism("JuarezRace_MainMass", bldg.transform, footprint, BaseY, roofDeckY, whiteMat, addCollider: true);

            // Slightly recessed flat roof slab just above main mass inside the parapet
            var roofInset = new List<Vector2>
            {
                new Vector2(JuarezWestX + 0.35f, JuarezSouthZ + 0.35f),
                new Vector2(SharedWallX - 0.15f, JuarezSouthZ + 0.35f),
                new Vector2(SharedWallX - 0.15f, NorthFaceZ - 0.35f),
                new Vector2(ChamferNorthX + 0.25f, NorthFaceZ - 0.35f),
                new Vector2(JuarezWestX + 0.35f, ChamferWestZ - 0.25f)
            };
            CreateFlatPrism("JuarezRace_RoofDeck", bldg.transform, roofInset, roofDeckY - 0.01f, roofDeckY + 0.04f, roofMat, addCollider: false);

            // Low parapet cap on South & East (abutting yellow building)
            CreateBoxBounds("JuarezRace_Parapet_South", bldg.transform,
                JuarezWestX, SharedWallX, roofDeckY, eavesTopY, JuarezSouthZ, JuarezSouthZ + parapetThick, whiteMat, addCollider: false);
            CreateBoxBounds("JuarezRace_Parapet_East", bldg.transform,
                SharedWallX - parapetThick, SharedWallX, roofDeckY, eavesTopY, JuarezSouthZ, NorthFaceZ, whiteMat, addCollider: false);

            // Sweeping Concave North Parapet (X = 16.00 -> 29.00, rising gracefully toward chamfered corner!)
            Vector2 nStart = new Vector2(ChamferNorthX, NorthFaceZ);
            Vector2 nEnd = new Vector2(SharedWallX, NorthFaceZ);
            BuildCurvedTopWall("JuarezRace_Parapet_North_Concave", bldg.transform,
                nStart, nEnd, parapetThick, inwardRight: true, roofDeckY - 0.02f,
                t =>
                {
                    // t=0 at corner (X=16.00), t=1 at east (X=29.00) -> concave curve sweeping down fast then flattening
                    float u = 1f - t;
                    return Mathf.Lerp(eavesTopY, cornerRiseY, u * u * u * 0.55f + u * u * 0.45f);
                },
                segments: 24, whiteMat);

            // Sweeping Concave West Parapet (Z = -63.00 -> -47.50, rising gracefully toward chamfered corner!)
            Vector2 wStart = new Vector2(JuarezWestX, JuarezSouthZ);
            Vector2 wEnd = new Vector2(JuarezWestX, ChamferWestZ);
            BuildCurvedTopWall("JuarezRace_Parapet_West_Concave", bldg.transform,
                wStart, wEnd, parapetThick, inwardRight: true, roofDeckY - 0.02f,
                t =>
                {
                    // t=0 at south (Z=-63.00), t=1 at corner (Z=-47.50)
                    return Mathf.Lerp(eavesTopY, cornerRiseY, t * t * t * 0.55f + t * t * 0.45f);
                },
                segments: 24, whiteMat);

            // NW Chamfered Corner Arch Crest ((12.00,-47.50) -> (16.00,-43.50))
            Vector2 cStart = new Vector2(JuarezWestX, ChamferWestZ);
            Vector2 cEnd = new Vector2(ChamferNorthX, NorthFaceZ);
            Vector2 chamferDir = (cEnd - cStart).normalized; // NE
            Vector2 chamferOut = new Vector2(-chamferDir.y, chamferDir.x); // NW outward (-0.707, +0.707)
            Vector2 chamferMid = 0.5f * (cStart + cEnd);
            float chamferLen = Vector2.Distance(cStart, cEnd); // ~5.657m

            BuildCurvedTopWall("JuarezRace_Corner_ArchCrest", bldg.transform,
                cStart, cEnd, 0.42f, inwardRight: true, roofDeckY - 0.02f,
                t =>
                {
                    float s = (t - 0.5f) * 2f; // -1..+1
                    float arch = Mathf.Sqrt(Mathf.Max(0f, 1f - s * s * 0.88f));
                    return Mathf.Lerp(cornerRiseY - 0.05f, crestPeakY, arch);
                },
                segments: 22, whiteMat);

            // Twin projecting vertical white pilasters framing the chamfered corner entrance & crest
            float pilasterWidth = 0.72f;
            float pilasterDepth = 0.36f;
            float chamferYaw = Mathf.Atan2(chamferOut.x, chamferOut.y) * Mathf.Rad2Deg; // -45 deg (faces NW)
            foreach (float sideSign in new[] { -1f, 1f })
            {
                Vector2 pCenter = chamferMid + chamferDir * (sideSign * (chamferLen * 0.5f - pilasterWidth * 0.42f))
                                  + chamferOut * (pilasterDepth * 0.35f);
                GameObject pil = CreateOrientedBox(sideSign < 0f ? "JuarezRace_CornerPilaster_W" : "JuarezRace_CornerPilaster_N",
                    bldg.transform,
                    new Vector3(pCenter.x, 0.5f * (BaseY + cornerRiseY + 0.12f), pCenter.y),
                    new Vector3(pilasterWidth, cornerRiseY + 0.12f - BaseY, pilasterDepth),
                    chamferYaw, whiteMat, addCollider: true);
            }

            // Continuous projecting eyebrow cornice/molding wrapping West, Corner wings & North (Y = 4.70..4.92f)
            CreateBoxBounds("JuarezRace_Cornice_North", bldg.transform,
                ChamferNorthX - 0.08f, SharedWallX, 4.72f, 4.94f, NorthFaceZ - 0.05f, NorthFaceZ + 0.22f, trimMat, addCollider: false);
            CreateBoxBounds("JuarezRace_Cornice_West", bldg.transform,
                JuarezWestX - 0.22f, JuarezWestX + 0.05f, 4.72f, 4.94f, JuarezSouthZ, ChamferWestZ + 0.08f, trimMat, addCollider: false);
            // Subtle stepped cornice shadow lip on the crest base above entrance
            Vector2 eyebrowPos = chamferMid + chamferOut * 0.08f;
            CreateOrientedBox("JuarezRace_Cornice_CornerCrest", bldg.transform,
                new Vector3(eyebrowPos.x, 4.42f, eyebrowPos.y),
                new Vector3(chamferLen - 0.40f, 0.16f, 0.24f),
                chamferYaw, trimMat, addCollider: false);

            // Chamfered NW corner recessed entrance alcove + ribbed dark metallic roll-up shutter
            Vector2 doorFramePos = chamferMid + chamferOut * 0.06f;
            float doorW = 2.75f;
            float doorH = 2.85f;
            // Threshold apron at sidewalk level
            CreateOrientedBox("JuarezRace_CornerEntrance_Threshold", bldg.transform,
                new Vector3((chamferMid + chamferOut * 0.24f).x, BaseY + 0.02f, (chamferMid + chamferOut * 0.24f).y),
                new Vector3(doorW + 0.50f, 0.04f, 0.50f),
                chamferYaw, thresholdMat, addCollider: false);
            // Dark recessed backing box (strictly proud of solid chamfer wall)
            CreateOrientedBox("JuarezRace_CornerEntrance_Frame", bldg.transform,
                new Vector3(doorFramePos.x, BaseY + doorH * 0.5f, doorFramePos.y),
                new Vector3(doorW + 0.24f, doorH + 0.14f, 0.10f),
                chamferYaw, alcoveMat, addCollider: false);
            // Metallic shutter plane slightly proud of frame backing (no Z-fighting)
            Vector2 shutPos = chamferMid + chamferOut * 0.115f;
            CreateOrientedBox("JuarezRace_CornerEntrance_Shutter", bldg.transform,
                new Vector3(shutPos.x, BaseY + doorH * 0.5f, shutPos.y),
                new Vector3(doorW, doorH, 0.05f),
                chamferYaw, shutterMat, addCollider: false);
            // Horizontal ribs across shutter for crisp corrugated steel look
            for (int r = 0; r < 14; r++)
            {
                float ry = BaseY + 0.14f + r * 0.19f;
                Vector2 ribPos = chamferMid + chamferOut * 0.150f;
                CreateOrientedBox($"JuarezRace_CornerShutterRib_{r}", bldg.transform,
                    new Vector3(ribPos.x, ry, ribPos.y),
                    new Vector3(doorW - 0.04f, 0.055f, 0.025f),
                    chamferYaw, trimMat, addCollider: false);
            }
            // Small shutter header hood
            Vector2 hoodPos = chamferMid + chamferOut * 0.17f;
            CreateOrientedBox("JuarezRace_CornerEntrance_HeaderHood", bldg.transform,
                new Vector3(hoodPos.x, BaseY + doorH + 0.16f, hoodPos.y),
                new Vector3(doorW + 0.34f, 0.28f, 0.28f),
                chamferYaw, trimMat, addCollider: false);

            // Procedural "Juarez RACE & SPORTS" sign mounted cleanly on the rounded crest above entrance
            Vector2 signPos = chamferMid + chamferOut * 0.12f;
            CreateSignQuad("JuarezRace_MainSign_Quad", bldg.transform,
                new Vector3(signPos.x, 5.95f, signPos.y),
                width: 3.65f, height: 2.85f,
                yawDeg: chamferYaw,
                signMat);

            // Flanking small arched dark wall plaques/sconces (seen in Street View Sep 2018)
            CreateBoxBounds("JuarezRace_Plaque_North", bldg.transform,
                17.65f, 18.18f, 3.05f, 3.60f, NorthFaceZ - 0.02f, NorthFaceZ + 0.09f, plaqueMat, addCollider: false);
            CreateBoxBounds("JuarezRace_Plaque_North_Trim", bldg.transform,
                17.61f, 18.22f, 3.01f, 3.64f, NorthFaceZ - 0.01f, NorthFaceZ + 0.05f, trimMat, addCollider: false);

            CreateBoxBounds("JuarezRace_Plaque_West", bldg.transform,
                JuarezWestX - 0.09f, JuarezWestX + 0.02f, 3.05f, 3.60f, -49.55f, -49.02f, plaqueMat, addCollider: false);
            CreateBoxBounds("JuarezRace_Plaque_West_Trim", bldg.transform,
                JuarezWestX - 0.05f, JuarezWestX + 0.01f, 3.01f, 3.64f, -49.59f, -48.98f, trimMat, addCollider: false);

            // Secondary recessed roll-up doorway along Av. Juárez (West facade)
            CreateBoxBounds("JuarezRace_WestDoor_Frame", bldg.transform,
                JuarezWestX - 0.09f, JuarezWestX + 0.02f, BaseY, BaseY + 2.85f, -57.30f, -54.70f, alcoveMat, addCollider: false);
            CreateBoxBounds("JuarezRace_WestDoor_Shutter", bldg.transform,
                JuarezWestX - 0.13f, JuarezWestX - 0.07f, BaseY + 0.02f, BaseY + 2.75f, -57.18f, -54.82f, shutterMat, addCollider: false);
            for (int r = 0; r < 12; r++)
            {
                float ry = BaseY + 0.18f + r * 0.21f;
                CreateBoxBounds($"JuarezRace_WestDoorRib_{r}", bldg.transform,
                    JuarezWestX - 0.145f, JuarezWestX - 0.125f, ry - 0.025f, ry + 0.025f, -57.16f, -54.84f, trimMat, addCollider: false);
            }
            CreateBoxBounds("JuarezRace_WestDoor_Hood", bldg.transform,
                JuarezWestX - 0.22f, JuarezWestX + 0.02f, BaseY + 2.78f, BaseY + 3.06f, -57.42f, -54.58f, trimMat, addCollider: false);

            // Rooftop HVAC & mechanical units matching satellite reference
            CreateBoxBounds("JuarezRace_RoofHVAC_1", bldg.transform, 16.4f, 18.2f, roofDeckY, roofDeckY + 0.95f, -52.2f, -50.4f, utilityBoxFallback(roofMat), addCollider: false);
            CreateBoxBounds("JuarezRace_RoofHVAC_2", bldg.transform, 21.8f, 23.6f, roofDeckY, roofDeckY + 0.80f, -50.8f, -49.2f, shutterMat, addCollider: false);
            CreateBoxBounds("JuarezRace_RoofHVAC_3", bldg.transform, 23.2f, 25.0f, roofDeckY, roofDeckY + 1.05f, -58.5f, -56.4f, trimMat, addCollider: false);
            CreateBoxBounds("JuarezRace_RoofHVAC_4", bldg.transform, 15.0f, 16.4f, roofDeckY, roofDeckY + 0.65f, -59.0f, -57.2f, steelMat, addCollider: false);
        }

        private static Material utilityBoxFallback(Material m) => m;

        // =========================================================================
        // BUILDING 2: 123 AZUCENAS YELLOW-OCHRE BUILDING
        // =========================================================================

        private static void BuildYellowOchreBuilding(
            Transform root, Material ochreMat, Material ochreLightMat, Material parapetMat,
            Material roofMat, Material steelMat, Material shutterMat, Material utilityMat)
        {
            GameObject bldg = new GameObject("Azucenas_123_YellowOchre_Building");
            bldg.transform.SetParent(root, false);

            const float roofDeckY = 7.45f;
            const float topParapetY = 8.10f;
            const float friezeBotY = 6.95f;
            const float wallThick = 0.42f;

            // Solid boxy core mass (X = 29.00..44.70, Z = -62.50..-43.50, BaseY..roofDeckY)
            CreateBoxBounds("Yellow123_CoreMass", bldg.transform,
                SharedWallX, YellowEastX, BaseY, roofDeckY, YellowSouthZ, NorthFaceZ, ochreMat, addCollider: true);

            // Recessed flat roof slab
            CreateBoxBounds("Yellow123_RoofDeck", bldg.transform,
                SharedWallX + 0.35f, YellowEastX - 0.35f, roofDeckY - 0.01f, roofDeckY + 0.04f, YellowSouthZ + 0.35f, NorthFaceZ - 0.35f, roofMat, addCollider: false);

            // North Facade 3D relief (recessed central rectangular wall panel matching Street View Jun 2019!)
            // Left pilaster (west), right corner pilaster (east), and projecting weathered upper parapet frieze
            CreateBoxBounds("Yellow123_NorthPilaster_W", bldg.transform,
                SharedWallX, 31.10f, BaseY, friezeBotY, NorthFaceZ - 0.05f, NorthFaceZ + 0.22f, ochreMat, addCollider: false);
            CreateBoxBounds("Yellow123_NorthPilaster_E", bldg.transform,
                43.30f, YellowEastX + 0.08f, BaseY, friezeBotY, NorthFaceZ - 0.05f, NorthFaceZ + 0.22f, ochreLightMat, addCollider: false);
            CreateBoxBounds("Yellow123_NorthParapet_Frieze", bldg.transform,
                SharedWallX, YellowEastX + 0.16f, friezeBotY, topParapetY, NorthFaceZ - wallThick, NorthFaceZ + 0.24f, parapetMat, addCollider: false);

            // Subtle plinth band along north base
            CreateBoxBounds("Yellow123_NorthBaseTrim", bldg.transform,
                31.05f, 43.35f, BaseY, BaseY + 0.22f, NorthFaceZ - 0.02f, NorthFaceZ + 0.08f, parapetMat, addCollider: false);

            // Perimeter roof parapets (West, South, East)
            CreateBoxBounds("Yellow123_Parapet_West", bldg.transform,
                SharedWallX, SharedWallX + wallThick, roofDeckY, topParapetY, YellowSouthZ, NorthFaceZ, parapetMat, addCollider: false);
            CreateBoxBounds("Yellow123_Parapet_South", bldg.transform,
                SharedWallX, YellowEastX, roofDeckY, topParapetY, YellowSouthZ, YellowSouthZ + wallThick, parapetMat, addCollider: false);
            CreateBoxBounds("Yellow123_Parapet_East", bldg.transform,
                YellowEastX - wallThick, YellowEastX + 0.04f, roofDeckY, topParapetY - 0.24f, YellowSouthZ, NorthFaceZ - wallThick, ochreLightMat, addCollider: false);

            // East Facade facing Calle Manuel Doblado (slightly sunlit lighter yellow-ochre)
            CreateBoxBounds("Yellow123_EastFacade_Panel", bldg.transform,
                YellowEastX - 0.02f, YellowEastX + 0.04f, BaseY, friezeBotY, YellowSouthZ, NorthFaceZ, ochreLightMat, addCollider: false);
            // 3 vertical structural pilasters along Manuel Doblado (skip NE corner to avoid overlapping NorthPilaster_E)
            float[] pilZs = { -49.60f, -55.80f, -62.05f };
            for (int i = 0; i < pilZs.Length; i++)
            {
                CreateBoxBounds($"Yellow123_EastPilaster_{i}", bldg.transform,
                    YellowEastX, YellowEastX + 0.14f, BaseY, friezeBotY, pilZs[i] - 0.35f, pilZs[i] + 0.35f, ochreLightMat, addCollider: false);
            }
            // Subtle cornice drip edge along East facade flush with North frieze
            CreateBoxBounds("Yellow123_EastCornice", bldg.transform,
                YellowEastX - 0.02f, YellowEastX + 0.16f, friezeBotY, topParapetY, YellowSouthZ, NorthFaceZ - wallThick + 0.02f, parapetMat, addCollider: false);

            // Utility conduit & recessed service door along Manuel Doblado
            CreateBoxBounds("Yellow123_EastServiceDoor", bldg.transform,
                YellowEastX + 0.01f, YellowEastX + 0.09f, BaseY, BaseY + 2.25f, -57.85f, -56.45f, shutterMat, addCollider: false);
            CreateBoxBounds("Yellow123_EastUtilityBox", bldg.transform,
                YellowEastX + 0.02f, YellowEastX + 0.18f, BaseY + 0.35f, BaseY + 1.15f, -45.25f, -44.65f, utilityMat, addCollider: false);
            CreateBoxBounds("Yellow123_EastConduitPipe", bldg.transform,
                YellowEastX + 0.04f, YellowEastX + 0.10f, BaseY + 0.20f, BaseY + 5.80f, -44.98f, -44.92f, utilityMat, addCollider: false);

            // Open Steel Rooftop Truss Grid (clearly visible in satellite photo media_1798745501332_4902e721.jpg!)
            GameObject trussGrp = new GameObject("Yellow123_Roof_SteelGrid");
            trussGrp.transform.SetParent(bldg.transform, false);
            const float beamY = 7.72f;
            const float beamH = 0.14f;
            const float beamW = 0.10f;

            // 5 N-S steel beams
            for (int ix = 0; ix < 5; ix++)
            {
                float bx = Mathf.Lerp(SharedWallX + 1.2f, YellowEastX - 1.2f, ix / 4f);
                CreateBoxBounds($"RoofBeam_NS_{ix}", trussGrp.transform,
                    bx - beamW * 0.5f, bx + beamW * 0.5f, beamY, beamY + beamH, YellowSouthZ + 1.0f, NorthFaceZ - 1.0f, steelMat, addCollider: false);
                // Vertical support posts down to roof deck
                for (int ip = 0; ip < 3; ip++)
                {
                    float pz = Mathf.Lerp(YellowSouthZ + 2.5f, NorthFaceZ - 2.5f, ip / 2f);
                    CreateBoxBounds($"RoofPost_{ix}_{ip}", trussGrp.transform,
                        bx - 0.05f, bx + 0.05f, roofDeckY, beamY, pz - 0.05f, pz + 0.05f, steelMat, addCollider: false);
                }
            }
            // 7 E-W steel purlins
            for (int iz = 0; iz < 7; iz++)
            {
                float bz = Mathf.Lerp(YellowSouthZ + 1.2f, NorthFaceZ - 1.2f, iz / 6f);
                CreateBoxBounds($"RoofPurlin_EW_{iz}", trussGrp.transform,
                    SharedWallX + 1.0f, YellowEastX - 1.0f, beamY + beamH, beamY + beamH + 0.08f, bz - 0.04f, bz + 0.04f, steelMat, addCollider: false);
            }

            // Triangular steel antenna/sign frame peeking above north-central parapet (matching BOTH Street View photos!)
            Vector3 triBaseL = new Vector3(34.9f, topParapetY - 0.25f, -46.2f);
            Vector3 triBaseR = new Vector3(38.9f, topParapetY - 0.25f, -46.2f);
            Vector3 triApex = new Vector3(36.9f, topParapetY + 2.55f, -46.2f);
            CreateSteelStrut("RoofFrame_Leg_L", trussGrp.transform, triBaseL, triApex, 0.055f, steelMat);
            CreateSteelStrut("RoofFrame_Leg_R", trussGrp.transform, triBaseR, triApex, 0.055f, steelMat);
            CreateSteelStrut("RoofFrame_Base", trussGrp.transform, triBaseL, triBaseR, 0.045f, steelMat);
            CreateSteelStrut("RoofFrame_MidBrace", trussGrp.transform,
                Vector3.Lerp(triBaseL, triApex, 0.45f), Vector3.Lerp(triBaseR, triApex, 0.45f), 0.04f, steelMat);
            CreateSteelStrut("RoofFrame_BackStay", trussGrp.transform,
                new Vector3(36.9f, roofDeckY, -49.2f), triApex, 0.045f, steelMat);
            CreateSteelStrut("RoofFrame_Mast", trussGrp.transform,
                triApex + new Vector3(0f, -0.3f, 0f), triApex + new Vector3(0f, 1.35f, 0f), 0.03f, steelMat);
        }

        // =========================================================================
        // PROCEDURAL SIGN TEXTURE: "Juarez RACE & SPORTS"
        // =========================================================================

        private static void GenerateJuarezRaceAndSportsSignTexture(string outputPath)
        {
            const int w = 1024;
            const int h = 1024;
            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(GColor.Transparent);

                // Dark shield/crest silhouette backing behind lettering
                using (GraphicsPath crest = new GraphicsPath())
                {
                    crest.AddPolygon(new[]
                    {
                        new PointF(85, 360),
                        new PointF(200, 175),
                        new PointF(490, 155),
                        new PointF(855, 225),
                        new PointF(935, 365),
                        new PointF(895, 585),
                        new PointF(900, 740),
                        new PointF(790, 815),
                        new PointF(515, 845),
                        new PointF(175, 825),
                        new PointF(90, 765),
                        new PointF(120, 560)
                    });
                    using (SolidBrush crestFill = new SolidBrush(GColor.FromArgb(255, 28, 28, 30)))
                    {
                        g.FillPath(crestFill, crest);
                    }
                    using (Pen crestRim = new Pen(GColor.FromArgb(255, 14, 14, 16), 18f))
                    {
                        crestRim.LineJoin = LineJoin.Round;
                        g.DrawPath(crestRim, crest);
                    }
                }

                // Subtle silver/grey leaping jaguar silhouette perched on the top-right curve
                using (GraphicsPath cat = new GraphicsPath())
                {
                    cat.AddClosedCurve(new[]
                    {
                        new PointF(480, 158),
                        new PointF(565, 108),
                        new PointF(685, 92),
                        new PointF(770, 118),
                        new PointF(825, 168),
                        new PointF(845, 205),
                        new PointF(795, 212),
                        new PointF(745, 166),
                        new PointF(665, 154),
                        new PointF(600, 165),
                        new PointF(535, 192)
                    }, 0.45f);
                    using (LinearGradientBrush catBrush = new LinearGradientBrush(
                        new Rectangle(460, 75, 400, 150),
                        GColor.FromArgb(255, 215, 215, 218),
                        GColor.FromArgb(255, 72, 72, 76),
                        LinearGradientMode.Vertical))
                    {
                        g.FillPath(catBrush, cat);
                    }
                    using (Pen catOutline = new Pen(GColor.FromArgb(255, 20, 20, 22), 10f))
                    {
                        g.DrawPath(catOutline, cat);
                    }
                    // Jaguar ear & stylized dark spots
                    using (SolidBrush spot = new SolidBrush(GColor.FromArgb(230, 26, 26, 28)))
                    {
                        g.FillEllipse(spot, 780, 112, 22, 18); // ear
                        g.FillEllipse(spot, 610, 118, 16, 12);
                        g.FillEllipse(spot, 650, 108, 18, 12);
                        g.FillEllipse(spot, 692, 116, 15, 12);
                        g.FillEllipse(spot, 728, 130, 16, 11);
                        g.FillEllipse(spot, 575, 134, 15, 11);
                        g.FillEllipse(spot, 642, 132, 14, 10);
                    }
                    // Tail arc curling left
                    using (Pen tailPen = new Pen(GColor.FromArgb(255, 160, 162, 166), 16f))
                    {
                        tailPen.StartCap = LineCap.Round;
                        tailPen.EndCap = LineCap.Round;
                        g.DrawBezier(tailPen, 505, 166, 440, 175, 395, 120, 448, 86);
                    }
                }

                // Golden-yellow dynamic swoosh curve behind "Juarez"
                using (GraphicsPath swoosh = new GraphicsPath())
                {
                    swoosh.AddBezier(240, 395, 420, 285, 690, 290, 865, 390);
                    swoosh.AddBezier(865, 390, 690, 355, 420, 360, 240, 450);
                    swoosh.CloseFigure();
                    using (LinearGradientBrush gold = new LinearGradientBrush(
                        new Rectangle(230, 280, 650, 180),
                        GColor.FromArgb(255, 250, 206, 52),
                        GColor.FromArgb(255, 214, 152, 22),
                        LinearGradientMode.Horizontal))
                    {
                        g.FillPath(gold, swoosh);
                    }
                }

                // Large tilted stylized red-orange "Juarez" with thick black stroke
                GraphicsState st = g.Save();
                g.TranslateTransform(515, 325);
                g.RotateTransform(-7.5f);
                DrawStrokedText(g, "Juarez", "Arial Black", 195f,
                    GColor.FromArgb(255, 208, 42, 28), GColor.FromArgb(255, 16, 12, 12), 20f,
                    new PointF(0, 0), GFontStyle.Bold | GFontStyle.Italic);
                g.Restore(st);

                // Bold white italic "RACE" centered in dark middle band
                DrawStrokedText(g, "RACE", "Arial Black", 168f,
                    GColor.FromArgb(255, 248, 246, 242), GColor.FromArgb(255, 15, 15, 18), 14f,
                    new PointF(515, 535), GFontStyle.Bold | GFontStyle.Italic);

                // White "&" right under RACE
                DrawStrokedText(g, "&", "Arial Black", 104f,
                    GColor.FromArgb(255, 248, 246, 242), GColor.FromArgb(255, 15, 15, 18), 10f,
                    new PointF(508, 650), GFontStyle.Bold | GFontStyle.Italic);

                // Curved lower red "SPORTS" banner
                using (GraphicsPath ribbon = new GraphicsPath())
                {
                    ribbon.AddBezier(95, 735, 310, 680, 710, 680, 915, 735);
                    ribbon.AddLine(915, 735, 895, 830);
                    ribbon.AddBezier(895, 830, 700, 780, 310, 780, 115, 830);
                    ribbon.CloseFigure();
                    using (SolidBrush darkRib = new SolidBrush(GColor.FromArgb(255, 26, 26, 28)))
                    {
                        g.FillPath(darkRib, ribbon);
                    }
                    using (Pen goldTrim = new Pen(GColor.FromArgb(255, 232, 178, 36), 8f))
                    {
                        g.DrawPath(goldTrim, ribbon);
                    }
                }
                DrawStrokedText(g, "SPORTS", "Arial Black", 92f,
                    GColor.FromArgb(255, 212, 46, 30), GColor.FromArgb(255, 12, 12, 14), 12f,
                    new PointF(508, 760), GFontStyle.Bold | GFontStyle.Italic);

                bmp.Save(outputPath, ImageFormat.Png);
            }
        }

        private static void DrawStrokedText(System.Drawing.Graphics g, string text, string family, float sizePx,
            GColor fill, GColor stroke, float strokeWidth, PointF center, GFontStyle style)
        {
            using (GraphicsPath path = new GraphicsPath())
            using (StringFormat fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                FontFamily ff;
                try { ff = new FontFamily(family); }
                catch { ff = FontFamily.GenericSansSerif; }
                using (ff)
                {
                    path.AddString(text, ff, (int)style, sizePx, center, fmt);
                    using (Pen pen = new Pen(stroke, strokeWidth) { LineJoin = LineJoin.Round })
                    {
                        g.DrawPath(pen, path);
                    }
                    using (SolidBrush brush = new SolidBrush(fill))
                    {
                        g.FillPath(brush, path);
                    }
                }
            }
        }

        private static void ConfigureAlphaTextureImporter(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
        }

        // =========================================================================
        // MESH & MATERIAL HELPERS
        // =========================================================================

        private static void BuildCurvedTopWall(string name, Transform parent,
            Vector2 pStart, Vector2 pEnd, float thickness, bool inwardRight, float baseY,
            Func<float, float> topYFunc, int segments, Material mat)
        {
            Vector2 dir = (pEnd - pStart).normalized;
            // Right-hand normal when walking from pStart to pEnd points inward for CW exterior loops
            Vector2 normalIn = inwardRight ? new Vector2(dir.y, -dir.x) : new Vector2(-dir.y, dir.x);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float totalLen = Vector2.Distance(pStart, pEnd);
            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int k = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one); uvs.Add(Vector2.up);
                tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
                tris.Add(k); tris.Add(k + 2); tris.Add(k + 3);
            }

            for (int i = 0; i < segments; i++)
            {
                float t0 = i / (float)segments;
                float t1 = (i + 1) / (float)segments;
                Vector2 o0 = Vector2.Lerp(pStart, pEnd, t0);
                Vector2 o1 = Vector2.Lerp(pStart, pEnd, t1);
                Vector2 in0 = o0 + normalIn * thickness;
                Vector2 in1 = o1 + normalIn * thickness;
                float y0 = topYFunc(t0);
                float y1 = topYFunc(t1);

                // Outer face (facing street / outward)
                Vector3 ob0 = new Vector3(o0.x, baseY, o0.y);
                Vector3 ob1 = new Vector3(o1.x, baseY, o1.y);
                Vector3 ot0 = new Vector3(o0.x, y0, o0.y);
                Vector3 ot1 = new Vector3(o1.x, y1, o1.y);

                // Inner face
                Vector3 ib0 = new Vector3(in0.x, baseY, in0.y);
                Vector3 ib1 = new Vector3(in1.x, baseY, in1.y);
                Vector3 it0 = new Vector3(in0.x, y0, in0.y);
                Vector3 it1 = new Vector3(in1.x, y1, in1.y);

                // Compute correct outward winding dynamically using cross product
                Vector3 outDir3 = new Vector3(-normalIn.x, 0f, -normalIn.y);
                if (Vector3.Dot(Vector3.Cross(ob1 - ob0, ot0 - ob0), outDir3) >= 0f)
                {
                    AddQuad(ob0, ob1, ot1, ot0); // outer
                    AddQuad(ib1, ib0, it0, it1); // inner
                    AddQuad(ot0, ot1, it1, it0); // top
                }
                else
                {
                    AddQuad(ob0, ot0, ot1, ob1); // outer
                    AddQuad(ib1, it1, it0, ib0); // inner
                    AddQuad(ot0, it0, it1, ot1); // top
                }

                // End caps
                if (i == 0) AddQuad(ib0, ob0, ot0, it0);
                if (i == segments - 1) AddQuad(ob1, ib1, it1, ot1);
            }

            Mesh m = new Mesh { name = $"{name}_Mesh" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
        }

        private static void CreateFlatPrism(string name, Transform parent, List<Vector2> poly, float y0, float y1, Material mat, bool addCollider)
        {
            if (poly == null || poly.Count < 3) return;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float signedArea = 0f;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[(i + 1) % poly.Count];
                signedArea += (a.x * b.y - b.x * a.y);
            }
            List<Vector2> p = new List<Vector2>(poly);
            if (signedArea < 0f) p.Reverse();

            for (int i = 0; i < p.Count; i++)
            {
                verts.Add(new Vector3(p[i].x, y1, p[i].y));
                norms.Add(Vector3.up);
                uvs.Add(p[i] * 0.15f);
            }
            // Top face — enforce upward normal (+Y) explicitly
            for (int i = 1; i < p.Count - 1; i++)
            {
                Vector3 nTop = Vector3.Cross(verts[i + 1] - verts[0], verts[i] - verts[0]);
                if (nTop.y >= 0f) { tris.Add(0); tris.Add(i + 1); tris.Add(i); }
                else { tris.Add(0); tris.Add(i); tris.Add(i + 1); }
            }

            // Compute polygon centroid in XZ to guarantee outward-facing side skirts
            Vector2 centroid = Vector2.zero;
            for (int i = 0; i < p.Count; i++) centroid += p[i];
            centroid /= p.Count;

            // Subdivide each side wall into a clean 6x3 quad grid with exact analytical outward normals
            // (prevents huge diagonal triangle interpolation and evening shadow-cascade artifacts)
            const int hSegs = 6;
            const int vSegs = 3;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i];
                Vector2 b = p[(i + 1) % p.Count];
                Vector2 dEdge = b - a;
                Vector2 edgeMid = 0.5f * (a + b);
                Vector3 nEdge = new Vector3(-dEdge.y, 0f, dEdge.x).normalized;
                Vector3 toOut = new Vector3(edgeMid.x - centroid.x, 0f, edgeMid.y - centroid.y);
                if (Vector3.Dot(nEdge, toOut) < 0f) nEdge = -nEdge;

                for (int ix = 0; ix < hSegs; ix++)
                {
                    float tx0 = ix / (float)hSegs;
                    float tx1 = (ix + 1) / (float)hSegs;
                    Vector2 p0 = Vector2.Lerp(a, b, tx0);
                    Vector2 p1 = Vector2.Lerp(a, b, tx1);
                    for (int iy = 0; iy < vSegs; iy++)
                    {
                        float ty0 = iy / (float)vSegs;
                        float ty1 = (iy + 1) / (float)vSegs;
                        float yy0 = Mathf.Lerp(y0, y1, ty0);
                        float yy1 = Mathf.Lerp(y0, y1, ty1);

                        int k = verts.Count;
                        Vector3 v0 = new Vector3(p0.x, yy0, p0.y);
                        Vector3 v1 = new Vector3(p1.x, yy0, p1.y);
                        Vector3 v2 = new Vector3(p1.x, yy1, p1.y);
                        Vector3 v3 = new Vector3(p0.x, yy1, p0.y);
                        verts.Add(v0); verts.Add(v1); verts.Add(v2); verts.Add(v3);
                        norms.Add(nEdge); norms.Add(nEdge); norms.Add(nEdge); norms.Add(nEdge);
                        uvs.Add(new Vector2(tx0, ty0)); uvs.Add(new Vector2(tx1, ty0));
                        uvs.Add(new Vector2(tx1, ty1)); uvs.Add(new Vector2(tx0, ty1));

                        Vector3 nTri = Vector3.Cross(v1 - v0, v2 - v0);
                        if (Vector3.Dot(nTri, nEdge) >= 0f)
                        {
                            tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
                            tris.Add(k); tris.Add(k + 2); tris.Add(k + 3);
                        }
                        else
                        {
                            tris.Add(k); tris.Add(k + 2); tris.Add(k + 1);
                            tris.Add(k); tris.Add(k + 3); tris.Add(k + 2);
                        }
                    }
                }
            }

            Mesh m = new Mesh { name = $"{name}_Mesh" };
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateTangents();
            m.RecalculateBounds();

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private static GameObject CreateOrientedBox(string name, Transform parent, Vector3 pos, Vector3 scale, float yawDeg, Material mat, bool addCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = scale;
            if (go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
            if (!addCollider && go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
            return go;
        }

        private static void CreateBoxBounds(string name, Transform parent,
            float x0, float x1, float y0, float y1, float z0, float z1, Material mat, bool addCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0.5f * (x0 + x1), 0.5f * (y0 + y1), 0.5f * (z0 + z1));
            go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
            if (go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
            if (!addCollider && go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
        }

        private static void CreateSteelStrut(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = 0.5f * (a + b);
            go.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            go.transform.localScale = new Vector3(thickness, thickness, len);
            if (go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
            if (go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
        }

        private static void CreateSignQuad(string name, Transform parent, Vector3 pos, float width, float height, float yawDeg, Material mat)
        {
            // Unity's Quad faces -Z locally; rotate by yawDeg + 180 so its visible front faces +outward
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg + 180f, 0f);
            go.transform.localScale = new Vector3(width, height, 1f);
            if (go.TryGetComponent<Renderer>(out var r))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
        }

        private static Material GetOrCreateMat(string path, UColor color, float smoothness, float metallic)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.color = color;
            m.SetFloat("_Smoothness", 0.04f);
            m.SetFloat("_Metallic", 0.0f);
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0.0f);
            if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0.0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material GetOrCreateAlphaCutoutMat(string path, string texPath)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            m.SetColor("_BaseColor", UColor.white);
            m.color = UColor.white;
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.35f);
            m.SetFloat("_Smoothness", 0.12f);
            m.SetFloat("_Metallic", 0.0f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void EnsureDir(string dir)
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }
    }
}
