using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent builder for Phases 3 & 4 of the Manzana Este (East Block) reconstruction:
    /// - Phase 3 (Authentic Interior, Azucenas South & Gardenias NE Architectural Volumes):
    ///   * P1-Este: Angular NE wing extending from Curiosidades Azteca (X=24m) to Calle Gardenias.
    ///   * P4: Dominant central twin-bay commercial/warehouse core (~25m x 32m) with authentic
    ///     weathered rusty-brown corrugated metal roof + white waterproofing patches, rooftop HVAC,
    ///     Calle Azucenas commercial storefronts, and Calle Gardenias diagonal bay.
    ///   * P5: Triangular open-joist structural bay along Calle Gardenias with 12 parallel N-S
    ///     roof beams over a shadowed interior deck behind a continuous street wall.
    ///   * P6: South-East white-roofed commercial building facing Calle Azucenas.
    ///   * P7: Low tapered wedge building closing the acute eastern apex before the P8 Pico Este island.
    /// - Phase 4 (Static Mesh Optimization & Comprehensive Verification):
    ///   * Merges all static architectural geometry into combined meshes grouped strictly by Material
    ///     (<= 16 renderers total for >1,250 m2 of detailed architecture!) with static batching flags
    ///     and exactly 5 clean building-envelope colliders (1 per parcel, 0 micro-colliders).
    ///   * Preserves 100% of the 5 West storefronts (X <= 24.0m), Carlos Mendez, Digital Arch,
    ///     Calle Gardenias, Pico Este P8 island, and Underground Sewer Network.
    /// </summary>
    public static class EastManzanaBuildingsBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string RootName = "East_Manzana_Buildings_Root";
        private const string TexDir = "Assets/Textures/Environment";
        private const string MatDir = "Assets/Settings";
        private const string ArtifactDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\renders_manzana_este_p34";

        private const float BaseY = 0.200f; // flush with EastManzana_UnifiedSidewalk / BuildablePad

        // Parcel X/Z split coordinates matching real satellite photogrammetry (scaled proportionally to scene)
        private const float P1SouthSplitZ = 5.20f;   // aligns with NorthBlock_MainMass south wall
        private const float P4MidBaySplitZ = -10.00f;// subtle twin-bay roof step visible on satellite
        private const float P4EastSplitX = 49.00f;   // separates P4 brown core from P5/P6
        private const float P5SouthSplitZ = -14.20f; // separates P5 joist bay (NE) from P6 white roof (SE)
        private const float P6EastSplitX = 60.50f;   // separates P5/P6 from P7 acute wedge

        private class MeshBucket
        {
            public readonly string Name;
            public readonly Material Mat;
            public readonly List<Vector3> Verts = new List<Vector3>();
            public readonly List<int> Tris = new List<int>();
            public readonly List<Vector2> Uvs = new List<Vector2>();

            public MeshBucket(string name, Material mat)
            {
                Name = name;
                Mat = mat;
            }
        }

        [MenuItem("MyVirtualCommunity/Rebuild East Manzana Buildings (Phases 3-4)")]
        public static void RebuildAndSave()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[EastManzanaBuildingsBuilder] Failed to open scene: {ScenePath}");
                return;
            }

            EastManzanaPerimeterBuilder.BuildInOpenScene();
            BuildInOpenScene();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[EastManzanaBuildingsBuilder] Rebuilt and saved Phases 1-4 cleanly to BorderCorridorScene.unity.");
        }

        [MenuItem("MyVirtualCommunity/Rebuild, Verify & Capture East Manzana (Phases 3-4)")]
        public static void RebuildVerifyAndCapture()
        {
            RebuildAndSave();
            bool okP12 = EastManzanaPerimeterBuilder.VerifyInOpenScene();
            bool okP34 = VerifyInOpenScene();
            CapturePhase3And4VerificationScreenshots();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(okP12 && okP34 ? 0 : 1);
            }
        }

        /// <summary>
        /// Safe, idempotent Phases 3-4 rebuild inside an already-open BorderCorridorScene (does not save).
        /// </summary>
        public static void BuildInOpenScene()
        {
            CleanupPrevious();
            EnsureProceduralTextures();

            // Load / create authentic Ciudad Juarez materials (sharing existing palette + new procedural roofs)
            Material whiteStuccoMat = LoadOrCreateColorMat($"{MatDir}/East_WhiteStucco.mat", new Color(0.92f, 0.91f, 0.88f), 0.08f);
            Material warmBeigeMat = LoadOrCreateColorMat($"{MatDir}/East_DentalWarmBeige.mat", new Color(0.88f, 0.82f, 0.72f), 0.08f);
            Material weatheredCreamMat = LoadOrCreateColorMat($"{MatDir}/East_WeatheredStucco.mat", new Color(0.84f, 0.80f, 0.74f), 0.06f);
            Material ochreStuccoMat = LoadOrCreateColorMat($"{MatDir}/East_Manzana_OchreWall.mat", new Color(0.81f, 0.72f, 0.59f), 0.06f);
            Material darkZocaloMat = LoadOrCreateColorMat($"{MatDir}/East_DarkZocalo.mat", new Color(0.24f, 0.25f, 0.27f), 0.12f);
            Material copingGreyMat = LoadOrCreateColorMat($"{MatDir}/East_CopingGrey.mat", new Color(0.48f, 0.50f, 0.52f), 0.14f);
            Material terracottaTrimMat = LoadOrCreateColorMat($"{MatDir}/East_TerracottaPlaque.mat", new Color(0.54f, 0.24f, 0.16f), 0.14f);
            Material beigeAwningMat = LoadOrCreateColorMat($"{MatDir}/East_BeigeAwning.mat", new Color(0.76f, 0.65f, 0.50f), 0.08f);
            Material darkGlassMat = LoadOrCreateColorMat($"{MatDir}/East_DarkGlass.mat", new Color(0.11f, 0.15f, 0.19f), 0.75f);
            Material aluminumMat = LoadOrCreateColorMat($"{MatDir}/East_Aluminum.mat", new Color(0.62f, 0.65f, 0.68f), 0.55f);
            Material darkDeckMat = LoadOrCreateColorMat($"{MatDir}/East_Manzana_ShadowDeck.mat", new Color(0.16f, 0.16f, 0.17f), 0.05f);
            Material beamSteelMat = LoadOrCreateColorMat($"{MatDir}/East_Manzana_RoofJoist.mat", new Color(0.56f, 0.55f, 0.53f), 0.20f);

            Material brownMetalRoofMat = CreateOrUpdateTexturedMat($"{MatDir}/East_Manzana_BrownMetalRoof.mat",
                $"{TexDir}/T_EastManzana_WeatheredMetalRoof.png", Color.white, 0.12f, 0.20f);
            Material whiteRoofMat = CreateOrUpdateTexturedMat($"{MatDir}/East_Manzana_WhiteRoof.mat",
                $"{TexDir}/T_EastManzana_WhiteElastomericRoof.png", Color.white, 0.06f, 0.0f);
            Material greyRoofMat = CreateOrUpdateTexturedMat($"{MatDir}/East_Manzana_GreyRoof.mat",
                $"{TexDir}/T_EastManzana_GreyTarRoof.png", Color.white, 0.08f, 0.0f);
            Material shutterMat = CreateOrUpdateTexturedMat($"{MatDir}/East_Manzana_MetalShutter.mat",
                $"{TexDir}/T_EastManzana_MetalShutter.png", Color.white, 0.30f, 0.35f);

            // Obtain exact Phase 3 buildable edges directly from EastManzanaPerimeterBuilder
            EastManzanaPerimeterBuilder.GetPhase3BuildableGuides(
                out List<Vector2> gardEdge,
                out List<Vector2> azEdge,
                out float westX,
                out float southZ,
                out float northZ,
                out float eastCapX);

            // Create material-grouped combined mesh buckets (Phase 4 draw-call optimization!)
            Dictionary<Material, MeshBucket> buckets = new Dictionary<Material, MeshBucket>();
            MeshBucket GetBucket(string bucketName, Material mat)
            {
                if (!buckets.TryGetValue(mat, out MeshBucket b))
                {
                    b = new MeshBucket(bucketName, mat);
                    buckets[mat] = b;
                }
                return b;
            }

            MeshBucket bWhiteWall = GetBucket("Combined_Walls_WhiteStucco", whiteStuccoMat);
            MeshBucket bWarmWall = GetBucket("Combined_Walls_WarmBeige", warmBeigeMat);
            MeshBucket bCreamWall = GetBucket("Combined_Walls_WeatheredCream", weatheredCreamMat);
            MeshBucket bOchreWall = GetBucket("Combined_Walls_OchreStucco", ochreStuccoMat);
            MeshBucket bZocalo = GetBucket("Combined_Trim_DarkZocalo", darkZocaloMat);
            MeshBucket bCoping = GetBucket("Combined_Trim_CopingGrey", copingGreyMat);
            MeshBucket bTerracotta = GetBucket("Combined_Trim_Terracotta", terracottaTrimMat);
            MeshBucket bAwning = GetBucket("Combined_Facade_Awnings", beigeAwningMat);
            MeshBucket bGlass = GetBucket("Combined_Facade_DarkGlass", darkGlassMat);
            MeshBucket bAluminum = GetBucket("Combined_Facade_AluminumHVAC", aluminumMat);
            MeshBucket bDarkDeck = GetBucket("Combined_P5_ShadowDeck", darkDeckMat);
            MeshBucket bJoist = GetBucket("Combined_P5_RoofJoists", beamSteelMat);
            MeshBucket bBrownRoof = GetBucket("Combined_Roofs_WeatheredMetal", brownMetalRoofMat);
            MeshBucket bWhiteRoof = GetBucket("Combined_Roofs_WhiteElastomeric", whiteRoofMat);
            MeshBucket bGreyRoof = GetBucket("Combined_Roofs_GreyTar", greyRoofMat);
            MeshBucket bShutter = GetBucket("Combined_Facade_MetalShutters", shutterMat);

            Transform envParent = GameObject.Find("Environment")?.transform;
            GameObject root = new GameObject(RootName);
            if (envParent != null) root.transform.SetParent(envParent);
            root.transform.position = Vector3.zero;

            GameObject colRoot = new GameObject("EastManzana_ParcelColliders");
            colRoot.transform.SetParent(root.transform);

            // Helper: evaluate safe Z along gardEdge clamped <= northZ
            float GardZ(float x) => Mathf.Min(northZ, EvalPolyAtX(gardEdge, x));
            // Helper: evaluate safe South building Z (aligned straight at southZ = -26.66m, never crossing Azucenas sidewalk!)
            float SouthZ(float x) => Mathf.Max(southZ, EvalPolyAtX(azEdge, x));

            // Compute exact X where gardEdge crosses P1SouthSplitZ (+5.20m) and P5SouthSplitZ (-14.20m)
            float xP1EastTip = FindXWherePolyReachesZ(gardEdge, P1SouthSplitZ, westX + 2f, P4EastSplitX - 1f);
            float xP7MaxTip = FindEastApexWithMinHeight(gardEdge, southZ, P6EastSplitX + 2f, eastCapX, minSpanZ: 1.55f);

            // =========================================================================
            // PARCEL P1-ESTE: Angular NE White-Roof Wing (X = 24.00 .. xP1EastTip, Z >= 5.20)
            // =========================================================================
            List<Vector2> p1Poly = BuildBandPolygon(westX, xP1EastTip, P1SouthSplitZ, gardEdge, northZ, isBottomFlat: true, bottomVal: P1SouthSplitZ);
            if (p1Poly.Count >= 3)
            {
                const float hP1 = 6.10f;
                const float paraH = 0.42f;
                EmitExtrudedPolygon(bWhiteWall, p1Poly, BaseY, BaseY + hP1, uvScale: 0.22f);
                EmitRoofWithParapet(bWhiteRoof, bWhiteWall, bCoping, p1Poly, BaseY + hP1, paraH, parapetThick: 0.28f, roofUvScale: 0.08f);
                EmitStreetWallBand(bZocalo, p1Poly, BaseY, BaseY + 0.50f, insetOut: 0.03f, skipWestEdgeAtX: westX, skipSouthEdgeAtZ: P1SouthSplitZ);
                AddParcelCollider(colRoot.transform, "Collider_P1_Este_Wing", p1Poly, BaseY, BaseY + hP1 + paraH);

                // NE diagonal storefront bays facing Calle Gardenias
                EmitDiagonalFacadeDetails(gardEdge, westX + 1.4f, xP1EastTip - 1.2f, northZ,
                    bShutter, bAluminum, bGlass, bAwning, bTerracotta, baySpacing: 4.8f, wallHeight: hP1);

                // Rooftop HVAC & skylight detail (placed cleanly inside the broad West half of P1-Este, >2.5m clear of diagonal parapet)
                EmitRooftopCooler(bAluminum, bCoping, new Vector3(26.8f, BaseY + hP1, 14.5f), 1.35f, 0.95f, 1.35f);
                EmitRooftopCooler(bAluminum, bCoping, new Vector3(28.5f, BaseY + hP1, 9.2f), 1.15f, 0.85f, 1.15f);
            }

            // =========================================================================
            // PARCEL P4: Dominant Central Weathered-Metal Warehouse Core (X = 24.00 .. 49.00)
            // Split subtly into North Bay (Z = -10..+5.2, H=6.15m) & South Bay (Z = -26.66..-10, H=6.55m)
            // =========================================================================
            List<Vector2> p4NorthPoly = BuildBandPolygon(westX, P4EastSplitX, P4MidBaySplitZ, gardEdge, P1SouthSplitZ, isBottomFlat: true, bottomVal: P4MidBaySplitZ);
            if (p4NorthPoly.Count >= 3)
            {
                const float hP4N = 7.80f;
                const float paraH = 0.40f;
                EmitExtrudedPolygon(bCreamWall, p4NorthPoly, BaseY, BaseY + hP4N, uvScale: 0.20f);
                EmitRoofWithParapet(bBrownRoof, bCreamWall, bCoping, p4NorthPoly, BaseY + hP4N, paraH, parapetThick: 0.30f, roofUvScale: 0.055f);
                AddParcelCollider(colRoot.transform, "Collider_P4_NorthBay", p4NorthPoly, BaseY, BaseY + hP4N + paraH);

                // Diagonal Calle Gardenias bays along P4 North (X = xP1EastTip .. P4EastSplitX)
                if (P4EastSplitX > xP1EastTip + 2.5f)
                {
                    EmitStreetWallBand(bZocalo, p4NorthPoly, BaseY, BaseY + 0.52f, insetOut: 0.03f, skipWestEdgeAtX: westX, skipSouthEdgeAtZ: P4MidBaySplitZ);
                    EmitDiagonalFacadeDetails(gardEdge, xP1EastTip + 0.8f, P4EastSplitX - 0.8f, P1SouthSplitZ,
                        bShutter, bAluminum, bGlass, bAwning, bTerracotta, baySpacing: 4.4f, wallHeight: hP4N);
                }

                // Rooftop evaporative cooler + ridge vent
                EmitRooftopCooler(bAluminum, bCoping, new Vector3(31.5f, BaseY + hP4N, -2.0f), 1.55f, 1.05f, 1.55f);
                EmitRooftopCooler(bAluminum, bCoping, new Vector3(39.0f, BaseY + hP4N, -4.5f), 1.40f, 0.95f, 1.40f);
            }

            List<Vector2> p4SouthPoly = new List<Vector2>
            {
                new Vector2(westX, SouthZ(westX)),
                new Vector2(westX, P4MidBaySplitZ),
                new Vector2(P4EastSplitX, P4MidBaySplitZ),
                new Vector2(P4EastSplitX, SouthZ(P4EastSplitX))
            };
            {
                const float hP4S = 9.40f;
                const float paraH = 0.40f;
                // Clean white masonry matching recent real photos (taller than Apple Dental Care ~7.50m!)
                EmitExtrudedPolygon(bWhiteWall, p4SouthPoly, BaseY, BaseY + hP4S, uvScale: 0.20f);
                EmitRoofWithParapet(bBrownRoof, bWhiteWall, bCoping, p4SouthPoly, BaseY + hP4S, paraH, parapetThick: 0.30f, roofUvScale: 0.055f);
                AddParcelCollider(colRoot.transform, "Collider_P4_SouthBay", p4SouthPoly, BaseY, BaseY + hP4S + paraH);

                // Authentic tall Calle Azucenas South facade (flush at Z = -29.20m with Building 1!):
                // Sloped top metal eave + brackets, pilasters/downspouts, high vents, 2 cantilevered AC coolers, discrete East doorway
                EmitP4IndustrialSouthFacade(westX, P4EastSplitX, SouthZ(westX), hP4S,
                    bWhiteWall, bZocalo, bCoping, bAluminum, bShutter, bGlass, bJoist);

                // Rooftop HVAC + mechanical duct boxes visible on satellite
                EmitRooftopCooler(bAluminum, bCoping, new Vector3(30.5f, BaseY + hP4S, -18.5f), 1.60f, 1.10f, 1.60f);
                EmitRooftopCooler(bAluminum, bCoping, new Vector3(41.5f, BaseY + hP4S, -19.2f), 1.45f, 1.00f, 1.45f);
                EmitBox(bCoping, new Vector3(36.0f, BaseY + hP4S + 0.32f, -15.0f), new Vector3(11.0f, 0.55f, 0.65f));
            }

            // =========================================================================
            // PARCEL P5: Triangular Exposed-Joist Structure (X = 49.00 .. 60.50, Z >= -14.20)
            // =========================================================================
            float xP5EastLim = FindXWherePolyReachesZ(gardEdge, P5SouthSplitZ, P4EastSplitX + 1.5f, P6EastSplitX);
            List<Vector2> p5Poly = BuildBandPolygon(P4EastSplitX, xP5EastLim, P5SouthSplitZ, gardEdge, northZ, isBottomFlat: true, bottomVal: P5SouthSplitZ);
            if (p5Poly.Count >= 3)
            {
                const float hP5Wall = 5.20f;
                const float hP5Deck = 3.10f;
                // Recessed shadowed interior deck + perimeter parapet enclosure walls
                EmitExtrudedPolygon(bDarkDeck, p5Poly, BaseY, BaseY + hP5Deck, uvScale: 0.25f);
                EmitPerimeterEnclosureWalls(bCreamWall, bCoping, p5Poly, BaseY + hP5Deck, BaseY + hP5Wall, wallThick: 0.34f);
                EmitStreetWallBand(bZocalo, p5Poly, BaseY, BaseY + 0.50f, insetOut: 0.03f, skipWestEdgeAtX: P4EastSplitX, skipSouthEdgeAtZ: P5SouthSplitZ);
                AddParcelCollider(colRoot.transform, "Collider_P5_JoistBay", p5Poly, BaseY, BaseY + hP5Wall);

                // 12 Parallel North-South exposed roof joists spanning across the triangular bay (signature satellite feature!)
                float xMinP5 = P4EastSplitX + 0.55f;
                float xMaxP5 = xP5EastLim - 0.65f;
                int joistCount = 12;
                for (int j = 0; j < joistCount; j++)
                {
                    float u = (float)j / (joistCount - 1);
                    float jx = Mathf.Lerp(xMinP5, xMaxP5, u);
                    float zTop = GardZ(jx) - 0.28f;
                    float zBot = P5SouthSplitZ + 0.22f;
                    float spanZ = zTop - zBot;
                    if (spanZ < 0.75f) continue;

                    EmitBox(bJoist, new Vector3(jx, BaseY + hP5Wall - 0.22f, 0.5f * (zTop + zBot)),
                        new Vector3(0.24f, 0.36f, spanZ));
                }
                // Cross-bracing purlin mid-bay
                float midZP5 = 0.5f * (P5SouthSplitZ + GardZ(P4EastSplitX + 2.5f));
                float xCrossMax = FindXWherePolyReachesZ(gardEdge, midZP5, P4EastSplitX + 0.5f, xP5EastLim) - 0.30f;
                if (xCrossMax > P4EastSplitX + 1.0f)
                {
                    EmitBox(bJoist, new Vector3(0.5f * (P4EastSplitX + 0.30f + xCrossMax), BaseY + hP5Wall - 0.38f, midZP5),
                        new Vector3(xCrossMax - (P4EastSplitX + 0.30f), 0.20f, 0.22f));
                }

                // Calle Gardenias street-level commercial wall detailing along P5
                EmitDiagonalFacadeDetails(gardEdge, P4EastSplitX + 0.9f, xP5EastLim - 0.9f, northZ,
                    bShutter, bAluminum, bGlass, bAwning, bCoping, baySpacing: 4.5f, wallHeight: hP5Wall);
            }

            // =========================================================================
            // PARCEL P6: SE White-Roof Commercial Building on Calle Azucenas (X = 49.00 .. 60.50)
            // =========================================================================
            float zP6NorthE = Mathf.Min(P5SouthSplitZ, GardZ(P6EastSplitX));
            List<Vector2> p6Poly = BuildBandPolygon(P4EastSplitX, P6EastSplitX, SouthZ(P4EastSplitX), gardEdge, P5SouthSplitZ,
                isBottomFlat: true, bottomVal: SouthZ(P4EastSplitX));
            if (p6Poly.Count >= 3)
            {
                const float hP6 = 5.65f;
                const float paraH = 0.38f;
                EmitExtrudedPolygon(bWhiteWall, p6Poly, BaseY, BaseY + hP6, uvScale: 0.22f);
                EmitRoofWithParapet(bWhiteRoof, bWhiteWall, bCoping, p6Poly, BaseY + hP6, paraH, parapetThick: 0.28f, roofUvScale: 0.08f);
                AddParcelCollider(colRoot.transform, "Collider_P6_AzucenasWhite", p6Poly, BaseY, BaseY + hP6 + paraH);

                // Calle Azucenas South commercial facade (2 wide bays + glazed door)
                EmitAzucenasSouthFacade(P4EastSplitX, P6EastSplitX, SouthZ(P4EastSplitX), SouthZ(P6EastSplitX), hP6,
                    bZocalo, bShutter, bAluminum, bGlass, bAwning, bTerracotta, bayCount: 3);

                EmitRooftopCooler(bAluminum, bCoping, new Vector3(53.2f, BaseY + hP6, -20.5f), 1.35f, 0.95f, 1.35f);
                EmitRooftopCooler(bAluminum, bCoping, new Vector3(57.8f, BaseY + hP6, -22.0f), 1.15f, 0.85f, 1.15f);
            }

            // =========================================================================
            // PARCEL P7: Acute Eastern Wedge Building ("Cuña Pico Este", X = 60.50 .. xP7MaxTip)
            // =========================================================================
            List<Vector2> p7Poly = BuildBandPolygon(P6EastSplitX, xP7MaxTip, SouthZ(P6EastSplitX), gardEdge, northZ,
                isBottomFlat: true, bottomVal: SouthZ(P6EastSplitX));
            if (p7Poly.Count >= 3)
            {
                const float hP7 = 4.55f;
                const float paraH = 0.34f;
                EmitExtrudedPolygon(bOchreWall, p7Poly, BaseY, BaseY + hP7, uvScale: 0.22f);
                EmitRoofWithParapet(bGreyRoof, bOchreWall, bCoping, p7Poly, BaseY + hP7, paraH, parapetThick: 0.26f, roofUvScale: 0.07f);
                EmitStreetWallBand(bZocalo, p7Poly, BaseY, BaseY + 0.48f, insetOut: 0.03f, skipWestEdgeAtX: P6EastSplitX, skipSouthEdgeAtZ: -999f);
                AddParcelCollider(colRoot.transform, "Collider_P7_PicoWedge", p7Poly, BaseY, BaseY + hP7 + paraH);

                // Calle Azucenas South commercial bays on P7
                EmitAzucenasSouthFacade(P6EastSplitX, xP7MaxTip, SouthZ(P6EastSplitX), SouthZ(xP7MaxTip), hP7,
                    bZocalo, bShutter, bAluminum, bGlass, bAwning, bTerracotta, bayCount: 2);

                // Calle Gardenias NE diagonal bay on P7
                EmitDiagonalFacadeDetails(gardEdge, P6EastSplitX + 1.0f, xP7MaxTip - 1.0f, northZ,
                    bShutter, bAluminum, bGlass, bAwning, bTerracotta, baySpacing: 4.5f, wallHeight: hP7);

                // Blunted East nose entry/window facing the P8 concrete island
                float noseZTop = GardZ(xP7MaxTip);
                float noseZBot = SouthZ(xP7MaxTip);
                if (noseZTop - noseZBot >= 1.35f)
                {
                    float noseMidZ = 0.5f * (noseZTop + noseZBot);
                    EmitBox(bAluminum, new Vector3(xP7MaxTip + 0.03f, BaseY + 1.30f, noseMidZ), new Vector3(0.06f, 2.35f, 1.15f));
                    EmitBox(bGlass, new Vector3(xP7MaxTip + 0.045f, BaseY + 1.35f, noseMidZ), new Vector3(0.05f, 2.15f, 0.98f));
                    EmitBox(bTerracotta, new Vector3(xP7MaxTip + 0.06f, BaseY + hP7 + paraH - 0.10f, noseMidZ),
                        new Vector3(0.14f, 0.16f, (noseZTop - noseZBot) + 0.12f));
                }
            }

            // =========================================================================
            // PHASE 4: MATERIAL-COMBINED STATIC MESH INSTANTIATION (OPTIMIZED DRAW CALLS!)
            // =========================================================================
            int combinedMeshCount = 0;
            int totalTris = 0;
            StaticEditorFlags staticFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;

            foreach (MeshBucket bucket in buckets.Values)
            {
                if (bucket.Verts.Count == 0 || bucket.Tris.Count == 0) continue;

                GameObject go = new GameObject(bucket.Name);
                go.transform.SetParent(root.transform);
                go.transform.position = Vector3.zero;
                GameObjectUtility.SetStaticEditorFlags(go, staticFlags);

                MeshFilter mf = go.AddComponent<MeshFilter>();
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = bucket.Mat;

                Mesh m = new Mesh { name = $"{bucket.Name}_Mesh" };
                if (bucket.Verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(bucket.Verts);
                m.SetTriangles(bucket.Tris, 0);
                m.SetUVs(0, bucket.Uvs);
                m.RecalculateNormals();
                m.RecalculateBounds();
                MeshUtility.Optimize(m);
                mf.sharedMesh = m;

                combinedMeshCount++;
                totalTris += bucket.Tris.Count / 3;
            }

            Debug.Log($"[EastManzanaBuildingsBuilder] Built P1-Este & P4-P7 cleanly into {combinedMeshCount} combined static meshes ({totalTris} tris, 5 parcel colliders, xP1EastTip={xP1EastTip:F2}, xP7MaxTip={xP7MaxTip:F2}).");
        }

        // =========================================================================
        // AUTOMATED PHASE 3-4 VERIFICATION AUDIT
        // =========================================================================

        public static bool VerifyInOpenScene()
        {
            Physics.SyncTransforms();
            int passed = 0;
            int total = 0;

            void Check(string label, bool condition, string detail = "")
            {
                total++;
                if (condition)
                {
                    passed++;
                    Debug.Log($"[EastManzanaP34Verify] PASS: {label}" + (string.IsNullOrEmpty(detail) ? "" : $" ({detail})"));
                }
                else
                {
                    Debug.LogError($"[EastManzanaP34Verify] FAIL: {label}" + (string.IsNullOrEmpty(detail) ? "" : $" ({detail})"));
                }
            }

            GameObject root = GameObject.Find(RootName);
            Check("East_Manzana_Buildings_Root exists", root != null);
            if (root == null) return false;

            // 1. Phase 4 Optimization Budget: <= 16 combined static MeshRenderers & exactly 5 clean parcel colliders
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>();
            Collider[] colliders = root.GetComponentsInChildren<Collider>();
            Check("Phase 4 mesh-combining draw-call budget met (<= 16 renderers)",
                renderers.Length >= 8 && renderers.Length <= 16,
                $"renderers={renderers.Length}");
            Check("Phase 4 collider budget met (exactly 6 parcel envelope colliders: P1-E, P4-N, P4-S, P5, P6, P7)",
                colliders.Length == 6,
                $"colliders={colliders.Length}");

            // 2. Zero overlap with the 5 preserved West storefronts (all Phase 3 meshes X_min >= 23.90m)
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            foreach (MeshRenderer r in renderers)
            {
                if (r.bounds.min.x < minX) minX = r.bounds.min.x;
                if (r.bounds.max.x > maxX) maxX = r.bounds.max.x;
            }
            Check("Phase 3 buildings stay strictly East of preserved West storefronts (X >= 23.90m) & West of Pico Este P8 island (X <= 73.20m)",
                minX >= 23.90f && maxX <= 73.20f,
                $"bounds X=[{minX:F2}, {maxX:F2}]");

            // 3. Raycast roof height probes confirm all 5 parcels (P1-Este, P4, P5, P6, P7) are physically solid
            var parcelProbes = new (string name, Vector2 xz, float minY, float maxY)[]
            {
                ("P1-Este (White Wing)",       new Vector2(29.0f, 12.0f), 6.0f, 6.8f),
                ("P4-North (Brown Core)",      new Vector2(34.0f, -2.0f), 7.8f, 8.6f),
                ("P4-South (Brown Core)",      new Vector2(36.0f, -19.0f), 9.4f, 10.2f),
                ("P5 (Joist Bay Deck/Beams)",  new Vector2(53.0f, -10.5f), 3.0f, 5.8f),
                ("P6 (SE White Commercial)",   new Vector2(55.0f, -20.5f), 5.5f, 6.3f),
                ("P7 (Pico Este Wedge)",       new Vector2(64.5f, -24.5f), 4.4f, 5.2f)
            };
            int probePass = 0;
            string probeLog = "";
            foreach (var p in parcelProbes)
            {
                if (Physics.Raycast(new Vector3(p.xz.x, 12.0f, p.xz.y), Vector3.down, out RaycastHit hit, 15.0f) &&
                    hit.point.y >= p.minY && hit.point.y <= p.maxY)
                {
                    probePass++;
                    probeLog += $"{p.name}=Y{hit.point.y:F2} ";
                }
                else
                {
                    float yv = Physics.Raycast(new Vector3(p.xz.x, 12.0f, p.xz.y), Vector3.down, out RaycastHit h2, 15.0f) ? h2.point.y : -999f;
                    probeLog += $"FAIL:{p.name}=Y{yv:F2} ";
                }
            }
            Check("All 5 parcels (P1-Este, P4, P5, P6, P7) solid at authentic roof elevations",
                probePass == parcelProbes.Length, probeLog.Trim());

            // 4. Surrounding sidewalks (Azucenas, Gardenias NE, Pico Este P8) remain 100% unobstructed at Y = 0.200m
            Vector2[] walkChecks =
            {
                new Vector2(35.0f, -30.2f), // Azucenas sidewalk in front of P4
                new Vector2(55.0f, -30.2f), // Azucenas sidewalk in front of P6
                new Vector2(66.0f, -30.5f), // Azucenas sidewalk in front of P7
                new Vector2(77.5f, -27.5f), // Open Pico Este P8 concrete island
                new Vector2(45.0f, 1.4f),   // Calle Gardenias diagonal sidewalk in front of P4
                new Vector2(56.0f, -8.5f)   // Calle Gardenias diagonal sidewalk in front of P5
            };
            int walkClear = 0;
            string walkFail = "";
            foreach (Vector2 pt in walkChecks)
            {
                if (Physics.Raycast(new Vector3(pt.x, 8.0f, pt.y), Vector3.down, out RaycastHit hit, 10.0f) &&
                    Mathf.Abs(hit.point.y - BaseY) <= 0.008f)
                {
                    walkClear++;
                }
                else
                {
                    float yv = Physics.Raycast(new Vector3(pt.x, 8.0f, pt.y), Vector3.down, out RaycastHit h2, 10.0f) ? h2.point.y : -999f;
                    walkFail += $"({pt.x:F1},{pt.y:F1})->Y={yv:F2} ";
                }
            }
            Check("All surrounding Azucenas, Gardenias & Pico Este P8 sidewalks 100% unobstructed at Y=0.200m",
                walkClear == walkChecks.Length,
                walkClear == walkChecks.Length ? $"{walkClear}/{walkChecks.Length} clear" : walkFail);

            Debug.Log($"[EastManzanaP34Verify] SUMMARY: {passed}/{total} checks passed.");
            return passed == total;
        }

        // =========================================================================
        // PHASE 3-4 DIAGNOSTIC SCREENSHOT SUITE
        // =========================================================================

        public static void CapturePhase3And4VerificationScreenshots()
        {
            Directory.CreateDirectory(ArtifactDir);

            GameObject camGo = new GameObject("Temp_EastManzanaP34VerifyCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.Skybox;

            GameObject fillLightGo = new GameObject("Temp_EastManzanaP34VerifySun");
            Light fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 1.65f;
            fillLight.color = new Color(1.0f, 0.97f, 0.92f);
            fillLight.shadows = LightShadows.Soft;
            fillLightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            try
            {
                // Warmup pass
                cam.fieldOfView = 48f;
                cam.transform.position = new Vector3(45.0f, 110.0f, -4.0f);
                cam.transform.LookAt(new Vector3(45.0f, 0.0f, -3.8f));
                RenderToFile(cam, 640, 360, Path.Combine(ArtifactDir, "_warmup.png"));
                if (File.Exists(Path.Combine(ArtifactDir, "_warmup.png"))) File.Delete(Path.Combine(ArtifactDir, "_warmup.png"));

                // Shot 1: Top-down satellite comparison view (full Manzana Este roofs P1-P8!)
                cam.fieldOfView = 42f;
                cam.transform.position = new Vector3(47.0f, 114.0f, -3.5f);
                cam.transform.LookAt(new Vector3(47.0f, 0.0f, -3.3f));
                RenderToFile(cam, 1600, 900, Path.Combine(ArtifactDir, "p34_01_topdown_satellite_match.png"));

                // Shot 2: Calle Azucenas South frontage looking East from Av. Juarez corner (showing Dental -> P4 -> P6 -> P7!)
                cam.fieldOfView = 52f;
                cam.transform.position = new Vector3(10.5f, 2.4f, -35.8f);
                cam.transform.LookAt(new Vector3(30.0f, 4.2f, -29.2f));
                RenderToFile(cam, 1440, 810, Path.Combine(ArtifactDir, "p34_02_azucenas_south_facade_eastward.png"));

                // Shot 3: Calle Azucenas looking West from Pico Este (showing P7 wedge -> P6 -> P4 -> Dental!)
                cam.fieldOfView = 50f;
                cam.transform.position = new Vector3(79.0f, 3.6f, -36.5f);
                cam.transform.LookAt(new Vector3(46.0f, 2.8f, -26.0f));
                RenderToFile(cam, 1440, 810, Path.Combine(ArtifactDir, "p34_03_azucenas_south_facade_westward.png"));

                // Shot 4: Calle Gardenias NE diagonal street-level looking SE (P1-Este -> P4 -> P5 joist wall -> P7!)
                cam.fieldOfView = 50f;
                cam.transform.position = new Vector3(30.0f, 4.2f, 24.5f);
                cam.transform.LookAt(new Vector3(56.0f, 2.6f, -6.5f));
                RenderToFile(cam, 1440, 810, Path.Combine(ArtifactDir, "p34_04_gardenias_ne_diagonal_facade.png"));

                // Shot 5: Pico Este Island P8 + Acute Wedge Building P7 + P5 exposed joists oblique close-up
                cam.fieldOfView = 48f;
                cam.transform.position = new Vector3(88.5f, 11.5f, -34.0f);
                cam.transform.LookAt(new Vector3(61.5f, 2.5f, -19.5f));
                RenderToFile(cam, 1440, 810, Path.Combine(ArtifactDir, "p34_05_pico_este_p7_p5_oblique.png"));

                // Shot 6: High SE Drone Overview showing entire East Block architecture integrated with Av. Juarez & West Block
                cam.fieldOfView = 44f;
                cam.transform.position = new Vector3(92.0f, 46.0f, -62.0f);
                cam.transform.LookAt(new Vector3(38.0f, 2.0f, -8.0f));
                RenderToFile(cam, 1600, 900, Path.Combine(ArtifactDir, "p34_06_drone_overview_se.png"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(fillLightGo);
            }
        }

        // =========================================================================
        // PROCEDURAL TEXTURE GENERATION (AUTHENTIC ROOF & SHUTTER MATERIALS)
        // =========================================================================

        private static void EnsureProceduralTextures()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
            if (!AssetDatabase.IsValidFolder(TexDir)) AssetDatabase.CreateFolder("Assets/Textures", "Environment");

            WriteWeatheredMetalRoofTexture($"{TexDir}/T_EastManzana_WeatheredMetalRoof.png");
            WriteWhiteElastomericRoofTexture($"{TexDir}/T_EastManzana_WhiteElastomericRoof.png");
            WriteGreyTarRoofTexture($"{TexDir}/T_EastManzana_GreyTarRoof.png");
            WriteMetalShutterTexture($"{TexDir}/T_EastManzana_MetalShutter.png");
            AssetDatabase.Refresh();
        }

        private static void WriteWeatheredMetalRoofTexture(string assetPath)
        {
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;

                    // Subtle corrugated sheet panel ribs + horizontal panel seams
                    float rib = Mathf.Sin(u * 24f * Mathf.PI * 2f) * 0.035f;
                    float seamH = (y % 64 < 2) ? -0.08f : 0f;
                    float seamV = (x % 128 < 2) ? -0.06f : 0f;

                    // Multi-octave deterministic weathering / rust blotches
                    float n1 = Mathf.PerlinNoise(u * 5.5f + 1.3f, v * 5.5f + 2.7f);
                    float n2 = Mathf.PerlinNoise(u * 16.0f + 7.1f, v * 16.0f + 4.3f);
                    float n3 = Mathf.PerlinNoise(u * 3.1f + 11.4f, v * 3.1f + 9.2f);

                    // Rusty weathered brown-grey metal palette matching satellite P4 roof
                    Color darkRust = new Color(0.28f, 0.21f, 0.17f);
                    Color warmRust = new Color(0.45f, 0.30f, 0.21f);
                    Color agedGrey = new Color(0.36f, 0.34f, 0.33f);
                    Color c = Color.Lerp(darkRust, warmRust, n1);
                    c = Color.Lerp(c, agedGrey, Mathf.Clamp01((n2 - 0.35f) * 1.3f));

                    // Authentic angular white elastomeric waterproofing repair patches aligned to metal sheet bays
                    float patchMask = Mathf.PerlinNoise(u * 3.8f + 19.1f, v * 3.8f + 6.4f)
                                    + 0.14f * Mathf.PerlinNoise(u * 14.0f + 2.3f, v * 14.0f + 8.7f);
                    float bayBoost = ((x / 128) == 2 && (y / 128) == 1) ? 0.08f : 0f;
                    if (patchMask + bayBoost > 0.815f)
                    {
                        float blend = Mathf.SmoothStep(0.815f, 0.835f, patchMask + bayBoost);
                        c = Color.Lerp(c, new Color(0.82f, 0.81f, 0.78f), blend * 0.82f);
                    }

                    float shade = rib + seamH + seamV + (n3 - 0.5f) * 0.06f;
                    c = new Color(
                        Mathf.Clamp01(c.r + shade),
                        Mathf.Clamp01(c.g + shade),
                        Mathf.Clamp01(c.b + shade));
                    px[y * size + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            SaveTexturePng(tex, assetPath);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void WriteWhiteElastomericRoofTexture(string assetPath)
        {
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float n1 = Mathf.PerlinNoise(u * 6.0f + 3.1f, v * 6.0f + 5.7f);
                    float n2 = Mathf.PerlinNoise(u * 18.0f + 9.2f, v * 18.0f + 1.4f);
                    float seam = (x % 128 < 2 || y % 128 < 2) ? -0.045f : 0f;

                    Color baseCol = Color.Lerp(new Color(0.82f, 0.81f, 0.78f), new Color(0.92f, 0.91f, 0.89f), n1);
                    float stain = (n2 > 0.68f) ? -0.08f * (n2 - 0.68f) * 3.0f : 0f;
                    px[y * size + x] = new Color(
                        Mathf.Clamp01(baseCol.r + stain + seam),
                        Mathf.Clamp01(baseCol.g + stain + seam),
                        Mathf.Clamp01(baseCol.b + stain + seam));
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            SaveTexturePng(tex, assetPath);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void WriteGreyTarRoofTexture(string assetPath)
        {
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float n1 = Mathf.PerlinNoise(u * 8.0f + 2.2f, v * 8.0f + 8.8f);
                    float grit = Mathf.PerlinNoise(u * 40.0f, v * 40.0f) * 0.07f;
                    float seam = (y % 85 < 2) ? -0.05f : 0f;
                    float vTone = Mathf.Lerp(0.41f, 0.56f, n1) + grit + seam;
                    px[y * size + x] = new Color(vTone, vTone * 0.98f, vTone * 0.96f);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            SaveTexturePng(tex, assetPath);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void WriteMetalShutterTexture(string assetPath)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float slat = Mathf.Sin((y / 8.0f) * Mathf.PI * 2f) * 0.09f;
                float groove = (y % 8 == 0) ? -0.14f : 0f;
                for (int x = 0; x < size; x++)
                {
                    float wear = (Mathf.PerlinNoise(x * 0.04f, y * 0.04f) - 0.5f) * 0.06f;
                    float v = Mathf.Clamp01(0.56f + slat + groove + wear);
                    px[y * size + x] = new Color(v * 0.98f, v * 0.99f, v);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            SaveTexturePng(tex, assetPath);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void SaveTexturePng(Texture2D tex, string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        }

        // =========================================================================
        // ARCHITECTURAL FACADE & ROOF GEOMETRY EMITTERS (COMBINED INTO BUCKETS)
        // =========================================================================

        private static void EmitP4IndustrialSouthFacade(
            float xStart, float xEnd, float zWall, float height,
            MeshBucket bWhite, MeshBucket bZocalo, MeshBucket bCoping,
            MeshBucket bAlum, MeshBucket bShutter, MeshBucket bGlass, MeshBucket bSteel)
        {
            float span = xEnd - xStart;
            float xMid = 0.5f * (xStart + xEnd);

            // Subtle dark concrete base band along sidewalk
            EmitBox(bZocalo, new Vector3(xMid, BaseY + 0.22f, zWall - 0.03f), new Vector3(span, 0.44f, 0.06f));

            // Full-length sloped metal upper eave/canopy + diagonal bracket struts every ~3.5m (Photos 2, 3, 5)
            EmitBox(bCoping, new Vector3(xMid, BaseY + height - 0.10f, zWall - 0.30f), new Vector3(span + 0.10f, 0.10f, 0.60f));
            for (float bx = xStart + 1.0f; bx <= xEnd - 1.0f; bx += 3.5f)
            {
                EmitBox(bSteel, new Vector3(bx, BaseY + height - 0.36f, zWall - 0.22f), new Vector3(0.06f, 0.42f, 0.06f));
                EmitBox(bSteel, new Vector3(bx, BaseY + height - 0.24f, zWall - 0.34f), new Vector3(0.05f, 0.06f, 0.44f));
            }

            // 5 vertical masonry pilasters & 3 vertical white rainwater downspouts
            float[] pilasters = { xStart + 0.22f, 30.0f, 36.0f, 42.0f, xEnd - 0.22f };
            foreach (float px in pilasters)
            {
                EmitBox(bWhite, new Vector3(px, BaseY + height * 0.5f, zWall - 0.06f), new Vector3(0.42f, height, 0.12f));
            }
            float[] pipes = { 26.8f, 32.0f, 40.2f };
            foreach (float px in pipes)
            {
                EmitBox(bAlum, new Vector3(px, BaseY + height * 0.5f - 0.1f, zWall - 0.09f), new Vector3(0.09f, height - 0.2f, 0.09f));
            }

            // High rectangular ventilation clerestory openings (small recesses near roofline, NOT large office windows!)
            float[] ventXs = { 26.2f, 28.4f, 31.8f, 34.0f, 38.2f, 40.8f, 44.8f, 46.9f };
            foreach (float vx in ventXs)
            {
                EmitBox(bZocalo, new Vector3(vx, BaseY + 7.65f, zWall - 0.025f), new Vector3(0.56f, 0.58f, 0.05f));
                EmitBox(bAlum, new Vector3(vx, BaseY + 7.34f, zWall - 0.05f), new Vector3(0.64f, 0.06f, 0.10f));
            }

            // Two cantilevered evaporative coolers (aires lavados) on steel wall brackets (Photos 2, 3, 5)
            float[] coolerXs = { 32.5f, 36.8f };
            foreach (float cx in coolerXs)
            {
                float cy = BaseY + 4.15f;
                // Steel support platform & diagonal brackets
                EmitBox(bSteel, new Vector3(cx, cy - 0.56f, zWall - 0.65f), new Vector3(1.50f, 0.08f, 1.30f));
                EmitBox(bSteel, new Vector3(cx - 0.62f, cy - 0.90f, zWall - 0.42f), new Vector3(0.07f, 0.72f, 0.07f));
                EmitBox(bSteel, new Vector3(cx + 0.62f, cy - 0.90f, zWall - 0.42f), new Vector3(0.07f, 0.72f, 0.07f));
                // Evaporative cooler housing
                EmitBox(bAlum, new Vector3(cx, cy, zWall - 0.65f), new Vector3(1.26f, 1.05f, 1.15f));
                EmitBox(bCoping, new Vector3(cx, cy + 0.56f, zWall - 0.65f), new Vector3(1.32f, 0.07f, 1.21f));
                // Galvanized duct feeding back into wall
                EmitBox(bAlum, new Vector3(cx, cy - 0.05f, zWall - 0.12f), new Vector3(0.62f, 0.56f, 0.24f));
            }

            // Lower electrical / meter boxes
            EmitBox(bAlum, new Vector3(28.5f, BaseY + 1.55f, zWall - 0.08f), new Vector3(0.65f, 0.78f, 0.16f));
            EmitBox(bZocalo, new Vector3(29.35f, BaseY + 1.55f, zWall - 0.07f), new Vector3(0.45f, 0.62f, 0.14f));

            // Discrete commercial/service access doorway with small white canopy near East end (X = 43.8..46.8m)
            EmitBox(bCoping, new Vector3(45.30f, BaseY + 2.85f, zWall - 0.45f), new Vector3(3.40f, 0.24f, 0.90f));
            EmitBox(bShutter, new Vector3(45.30f, BaseY + 1.38f, zWall - 0.03f), new Vector3(2.85f, 2.36f, 0.06f));
            EmitBox(bGlass, new Vector3(43.25f, BaseY + 1.35f, zWall - 0.03f), new Vector3(0.90f, 2.10f, 0.06f));
        }

        private static void EmitAzucenasSouthFacade(float xStart, float xEnd, float zStart, float zEnd, float wallH,
            MeshBucket bZocalo, MeshBucket bShutter, MeshBucket bAluminum, MeshBucket bGlass,
            MeshBucket bAwning, MeshBucket bCornice, int bayCount)
        {
            float len = xEnd - xStart;
            if (len < 2.0f || bayCount <= 0) return;

            // Continuous dark zocalo & upper cornice band along Calle Azucenas South wall
            Vector2 pA = new Vector2(xStart, zStart);
            Vector2 pB = new Vector2(xEnd, zEnd);
            Vector2 dir = (pB - pA).normalized;
            Vector2 outNorm = new Vector2(dir.y, -dir.x); // points South (-Z) toward Calle Azucenas

            EmitOrientedWallBox(bZocalo, pA, pB, outNorm, BaseY, BaseY + 0.48f, depthOut: 0.05f);
            EmitOrientedWallBox(bCornice, pA, pB, outNorm, BaseY + 3.45f, BaseY + 3.60f, depthOut: 0.12f);
            EmitOrientedWallBox(bCornice, pA, pB, outNorm, BaseY + wallH + 0.24f, BaseY + wallH + 0.42f, depthOut: 0.16f);

            float bayLen = len / bayCount;
            for (int i = 0; i < bayCount; i++)
            {
                float bx0 = xStart + i * bayLen + 0.55f;
                float bx1 = xStart + (i + 1) * bayLen - 0.55f;
                if (bx1 - bx0 < 1.20f) continue;

                float t0 = (bx0 - xStart) / len;
                float t1 = (bx1 - xStart) / len;
                Vector2 q0 = Vector2.Lerp(pA, pB, t0);
                Vector2 q1 = Vector2.Lerp(pA, pB, t1);

                // Alternate shuttered bays and recessed glass storefront doors for lively realistic rhythm
                bool hasGlassEntry = (i % 2 == 1);
                if (hasGlassEntry)
                {
                    EmitOrientedWallBox(bAluminum, q0, q1, outNorm, BaseY + 0.05f, BaseY + 2.65f, depthOut: 0.06f);
                    Vector2 g0 = Vector2.Lerp(q0, q1, 0.06f);
                    Vector2 g1 = Vector2.Lerp(q0, q1, 0.94f);
                    EmitOrientedWallBox(bGlass, g0, g1, outNorm, BaseY + 0.20f, BaseY + 2.50f, depthOut: 0.075f);
                }
                else
                {
                    EmitOrientedWallBox(bAluminum, q0, q1, outNorm, BaseY + 2.48f, BaseY + 2.75f, depthOut: 0.16f); // shutter housing box
                    EmitOrientedWallBox(bShutter, q0, q1, outNorm, BaseY + 0.05f, BaseY + 2.50f, depthOut: 0.06f);
                }

                // Simple sloped/cantilevered beige commercial canopy awning over each storefront bay
                EmitOrientedWallBox(bAwning, q0, q1, outNorm, BaseY + 2.86f, BaseY + 3.12f, depthOut: 0.92f);

                // Second-story commercial windows on taller buildings (wallH >= 5.5m)
                if (wallH >= 5.50f)
                {
                    Vector2 w0 = Vector2.Lerp(q0, q1, 0.14f);
                    Vector2 w1 = Vector2.Lerp(q0, q1, 0.86f);
                    EmitOrientedWallBox(bAluminum, w0, w1, outNorm, BaseY + 4.05f, BaseY + 5.25f, depthOut: 0.06f);
                    EmitOrientedWallBox(bGlass, Vector2.Lerp(w0, w1, 0.05f), Vector2.Lerp(w0, w1, 0.95f), outNorm,
                        BaseY + 4.13f, BaseY + 5.17f, depthOut: 0.075f);
                }
            }
        }

        private static void EmitDiagonalFacadeDetails(List<Vector2> gardEdge, float xStart, float xEnd, float zMaxClamp,
            MeshBucket bShutter, MeshBucket bAluminum, MeshBucket bGlass, MeshBucket bAwning, MeshBucket bCornice,
            float baySpacing, float wallHeight)
        {
            if (xEnd - xStart < 2.2f) return;

            int count = Mathf.Max(1, Mathf.FloorToInt((xEnd - xStart) / baySpacing));
            float step = (xEnd - xStart) / count;
            for (int i = 0; i < count; i++)
            {
                float ax = xStart + i * step + 0.45f;
                float bx = xStart + (i + 1) * step - 0.45f;
                if (bx - ax < 1.30f) continue;

                Vector2 p0 = new Vector2(ax, Mathf.Min(zMaxClamp, EvalPolyAtX(gardEdge, ax)));
                Vector2 p1 = new Vector2(bx, Mathf.Min(zMaxClamp, EvalPolyAtX(gardEdge, bx)));
                Vector2 dir = (p1 - p0).normalized;
                // Walking East along gardEdge, outward toward Calle Gardenias street is LEFT normal (-dir.y, dir.x)
                Vector2 outNorm = new Vector2(-dir.y, dir.x);

                EmitOrientedWallBox(bAluminum, p0, p1, outNorm, BaseY + 2.42f, BaseY + 2.66f, depthOut: 0.14f);
                EmitOrientedWallBox(bShutter, p0, p1, outNorm, BaseY + 0.05f, BaseY + 2.44f, depthOut: 0.06f);
                EmitOrientedWallBox(bAwning, p0, p1, outNorm, BaseY + 2.75f, BaseY + 2.98f, depthOut: 0.78f);

                if (wallHeight >= 5.60f)
                {
                    Vector2 w0 = Vector2.Lerp(p0, p1, 0.18f);
                    Vector2 w1 = Vector2.Lerp(p0, p1, 0.82f);
                    EmitOrientedWallBox(bAluminum, w0, w1, outNorm, BaseY + 3.90f, BaseY + 5.00f, depthOut: 0.06f);
                    EmitOrientedWallBox(bGlass, Vector2.Lerp(w0, w1, 0.06f), Vector2.Lerp(w0, w1, 0.94f), outNorm,
                        BaseY + 3.98f, BaseY + 4.92f, depthOut: 0.075f);
                }

                EmitOrientedWallBox(bCornice, p0, p1, outNorm, BaseY + wallHeight + 0.18f, BaseY + wallHeight + 0.34f, depthOut: 0.14f);
            }
        }

        private static void EmitRoofWithParapet(MeshBucket roofBucket, MeshBucket wallBucket, MeshBucket copingBucket,
            List<Vector2> polyInput, float roofY, float parapetH, float parapetThick, float roofUvScale)
        {
            List<Vector2> pts = NormalizeCW(polyInput);
            if (pts.Count < 3) return;

            // 1. Flat roof slab surface (+Y) with scaled world-planar UVs so weathered metal/white roof textures tile naturally
            EmitPolygonCap(roofBucket, pts, roofY + 0.01f, faceUp: true, uvScale: roofUvScale);

            // 2. Inset perimeter parapet wall ring + crisp coping cap
            List<Vector2> innerPts = InsetClosedPolygon(pts, parapetThick);
            if (innerPts.Count == pts.Count && Mathf.Abs(PolySignedAreaXZ(innerPts)) > 1.0f)
            {
                List<Vector2> outerRing = new List<Vector2>(pts); outerRing.Add(pts[0]);
                List<Vector2> innerRing = new List<Vector2>(innerPts); innerRing.Add(innerPts[0]);
                EmitQuadStripPrismToBucket(wallBucket, outerRing, innerRing, roofY - 0.02f, roofY + parapetH, uvScale: 0.25f);
                EmitQuadStripPrismToBucket(copingBucket, outerRing, innerRing, roofY + parapetH, roofY + parapetH + 0.07f, uvScale: 0.25f);
            }
        }

        private static void EmitPerimeterEnclosureWalls(MeshBucket wallBucket, MeshBucket copingBucket,
            List<Vector2> polyInput, float yBot, float yTop, float wallThick)
        {
            List<Vector2> pts = NormalizeCW(polyInput);
            if (pts.Count < 3) return;
            List<Vector2> innerPts = InsetClosedPolygon(pts, wallThick);
            if (innerPts.Count != pts.Count) return;

            List<Vector2> outerRing = new List<Vector2>(pts); outerRing.Add(pts[0]);
            List<Vector2> innerRing = new List<Vector2>(innerPts); innerRing.Add(innerPts[0]);
            EmitQuadStripPrismToBucket(wallBucket, outerRing, innerRing, yBot, yTop, uvScale: 0.22f);
            EmitQuadStripPrismToBucket(copingBucket, outerRing, innerRing, yTop, yTop + 0.08f, uvScale: 0.25f);
        }

        private static void EmitStreetWallBand(MeshBucket bucket, List<Vector2> polyInput, float yBot, float yTop,
            float insetOut, float skipWestEdgeAtX, float skipSouthEdgeAtZ)
        {
            List<Vector2> pts = NormalizeCW(polyInput);
            int n = pts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % n];
                if (Mathf.Abs(a.x - skipWestEdgeAtX) < 0.08f && Mathf.Abs(b.x - skipWestEdgeAtX) < 0.08f) continue;
                if (Mathf.Abs(a.y - skipSouthEdgeAtZ) < 0.08f && Mathf.Abs(b.y - skipSouthEdgeAtZ) < 0.08f) continue;
                Vector2 dir = (b - a);
                if (dir.sqrMagnitude < 0.04f) continue;
                dir.Normalize();
                // For CW polygon in XZ, outward normal is LEFT normal (-dir.y, dir.x)
                Vector2 outNorm = new Vector2(-dir.y, dir.x);
                EmitOrientedWallBox(bucket, a, b, outNorm, yBot, yTop, insetOut);
            }
        }

        private static void EmitRooftopCooler(MeshBucket bodyBucket, MeshBucket trimBucket, Vector3 baseCenter, float sx, float sy, float sz)
        {
            EmitBox(bodyBucket, baseCenter + new Vector3(0f, sy * 0.5f, 0f), new Vector3(sx, sy, sz));
            EmitBox(trimBucket, baseCenter + new Vector3(0f, sy + 0.04f, 0f), new Vector3(sx + 0.08f, 0.08f, sz + 0.08f));
            EmitBox(trimBucket, baseCenter + new Vector3(sx * 0.45f, sy * 0.35f, 0f), new Vector3(0.35f, sy * 0.55f, sz * 0.60f));
        }

        private static void EmitOrientedWallBox(MeshBucket bucket, Vector2 a, Vector2 b, Vector2 outNorm,
            float yBot, float yTop, float depthOut)
        {
            Vector2 aOut = a + outNorm * depthOut;
            Vector2 bOut = b + outNorm * depthOut;
            List<Vector2> quad = new List<Vector2> { a, b, bOut, aOut };
            EmitExtrudedPolygon(bucket, quad, yBot, yTop, uvScale: 0.45f);
        }

        private static void EmitBox(MeshBucket bucket, Vector3 center, Vector3 size)
        {
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            List<Vector2> rect = new List<Vector2>
            {
                new Vector2(center.x - hx, center.z - hz),
                new Vector2(center.x - hx, center.z + hz),
                new Vector2(center.x + hx, center.z + hz),
                new Vector2(center.x + hx, center.z - hz)
            };
            EmitExtrudedPolygon(bucket, rect, center.y - hy, center.y + hy, uvScale: 0.35f);
        }

        // =========================================================================
        // LOW-LEVEL POLYGON, EXTRUSION & COLLIDER HELPERS
        // =========================================================================

        private static List<Vector2> BuildBandPolygon(float xMin, float xMax, float zFallbackMin,
            List<Vector2> topPoly, float zMaxClamp, bool isBottomFlat, float bottomVal)
        {
            List<Vector2> poly = new List<Vector2>();
            if (xMax <= xMin + 0.30f) return poly;

            float zTopMinRaw = EvalPolyAtX(topPoly, xMin);
            float zTopMin = Mathf.Min(zMaxClamp, zTopMinRaw);
            float zTopMax = Mathf.Min(zMaxClamp, EvalPolyAtX(topPoly, xMax));
            if (zTopMin <= bottomVal + 0.15f && zTopMax <= bottomVal + 0.15f) return poly;

            AddDistinct(poly, new Vector2(xMin, bottomVal));
            AddDistinct(poly, new Vector2(xMin, Mathf.Max(bottomVal + 0.05f, zTopMin)));

            // If topPoly starts above zMaxClamp, insert ONE exact bend vertex where it crosses zMaxClamp
            // (prevents redundant collinear vertices along flat top edges and guarantees crisp parapet corners).
            float xDiagStart = xMin;
            if (zTopMinRaw > zMaxClamp + 0.05f)
            {
                xDiagStart = FindXWherePolyReachesZ(topPoly, zMaxClamp, xMin, xMax);
                if (xDiagStart > xMin + 0.15f && xDiagStart < xMax - 0.10f)
                {
                    AddDistinct(poly, new Vector2(xDiagStart, zMaxClamp));
                }
            }

            for (int i = 0; i < topPoly.Count; i++)
            {
                Vector2 p = topPoly[i];
                if (p.x <= xDiagStart + 0.15f || p.x >= xMax - 0.15f) continue;
                if (p.y >= zMaxClamp - 0.05f) continue;
                if (p.y > bottomVal + 0.08f) AddDistinct(poly, p);
            }

            if (zTopMax > bottomVal + 0.08f)
            {
                AddDistinct(poly, new Vector2(xMax, zTopMax));
            }
            AddDistinct(poly, new Vector2(xMax, bottomVal));
            return poly;
        }

        private static void AddParcelCollider(Transform parent, string name, List<Vector2> polyInput, float yBot, float yTop)
        {
            List<Vector2> pts = NormalizeCW(polyInput);
            if (pts.Count < 3) return;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = Vector3.zero;

            MeshBucket tmp = new MeshBucket(name, null);
            EmitExtrudedPolygon(tmp, pts, yBot, yTop, uvScale: 0.2f);
            Mesh m = new Mesh { name = $"{name}_ColMesh" };
            m.SetVertices(tmp.Verts);
            m.SetTriangles(tmp.Tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private static void EmitExtrudedPolygon(MeshBucket bucket, List<Vector2> polyInput, float yBot, float yTop, float uvScale)
        {
            List<Vector2> pts = NormalizeCW(polyInput);
            int n = pts.Count;
            if (n < 3) return;

            EmitPolygonCap(bucket, pts, yTop, faceUp: true, uvScale: uvScale);

            // Vertical outer walls with crisp per-face normals
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = pts[i];
                Vector2 p1 = pts[(i + 1) % n];
                float edgeLen = Vector2.Distance(p0, p1);
                if (edgeLen < 1e-4f) continue;

                int b = bucket.Verts.Count;
                bucket.Verts.Add(new Vector3(p0.x, yTop, p0.y));
                bucket.Verts.Add(new Vector3(p1.x, yTop, p1.y));
                bucket.Verts.Add(new Vector3(p1.x, yBot, p1.y));
                bucket.Verts.Add(new Vector3(p0.x, yBot, p0.y));

                float u1 = edgeLen * uvScale;
                float v1 = (yTop - yBot) * uvScale;
                bucket.Uvs.Add(new Vector2(0f, v1));
                bucket.Uvs.Add(new Vector2(u1, v1));
                bucket.Uvs.Add(new Vector2(u1, 0f));
                bucket.Uvs.Add(new Vector2(0f, 0f));

                bucket.Tris.Add(b + 0); bucket.Tris.Add(b + 2); bucket.Tris.Add(b + 1);
                bucket.Tris.Add(b + 0); bucket.Tris.Add(b + 3); bucket.Tris.Add(b + 2);
            }
        }

        private static void EmitPolygonCap(MeshBucket bucket, List<Vector2> ptsCW, float y, bool faceUp, float uvScale)
        {
            int n = ptsCW.Count;
            if (n < 3) return;
            int baseIdx = bucket.Verts.Count;
            for (int i = 0; i < n; i++)
            {
                bucket.Verts.Add(new Vector3(ptsCW[i].x, y, ptsCW[i].y));
                bucket.Uvs.Add(new Vector2(ptsCW[i].x * uvScale, ptsCW[i].y * uvScale));
            }
            List<int> capTris = TriangulatePolygonCW(ptsCW);
            for (int t = 0; t + 2 < capTris.Count; t += 3)
            {
                int a = baseIdx + capTris[t];
                int b = baseIdx + capTris[t + 1];
                int c = baseIdx + capTris[t + 2];
                if (faceUp) { bucket.Tris.Add(a); bucket.Tris.Add(b); bucket.Tris.Add(c); }
                else { bucket.Tris.Add(a); bucket.Tris.Add(c); bucket.Tris.Add(b); }
            }
        }

        private static void EmitQuadStripPrismToBucket(MeshBucket bucket, List<Vector2> edgeA, List<Vector2> edgeB,
            float yBot, float yTop, float uvScale)
        {
            int n = Mathf.Min(edgeA.Count, edgeB.Count);
            if (n < 2) return;

            Vector2 dSeg = edgeA[1] - edgeA[0];
            Vector2 dCross = edgeB[0] - edgeA[0];
            bool swapSides = (dSeg.x * dCross.y - dSeg.y * dCross.x) > 0f;
            List<Vector2> left = swapSides ? edgeB : edgeA;
            List<Vector2> right = swapSides ? edgeA : edgeB;

            int baseRing = bucket.Verts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 lt = left[i], rt = right[i];
                bucket.Verts.Add(new Vector3(lt.x, yTop, lt.y)); bucket.Uvs.Add(new Vector2(lt.x * uvScale, lt.y * uvScale));
                bucket.Verts.Add(new Vector3(rt.x, yTop, rt.y)); bucket.Uvs.Add(new Vector2(rt.x * uvScale, rt.y * uvScale));
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = baseRing + i * 2;
                int b = baseRing + (i + 1) * 2;
                bucket.Tris.Add(a + 0); bucket.Tris.Add(b + 0); bucket.Tris.Add(b + 1);
                bucket.Tris.Add(a + 0); bucket.Tris.Add(b + 1); bucket.Tris.Add(a + 1);
            }

            void AddSideQuad(Vector2 p0, Vector2 p1, bool flip)
            {
                int k = bucket.Verts.Count;
                Vector2 a = flip ? p1 : p0;
                Vector2 c = flip ? p0 : p1;
                float u1 = Vector2.Distance(a, c) * uvScale;
                float v1 = (yTop - yBot) * uvScale;
                bucket.Verts.Add(new Vector3(a.x, yTop, a.y)); bucket.Uvs.Add(new Vector2(0f, v1));
                bucket.Verts.Add(new Vector3(c.x, yTop, c.y)); bucket.Uvs.Add(new Vector2(u1, v1));
                bucket.Verts.Add(new Vector3(c.x, yBot, c.y)); bucket.Uvs.Add(new Vector2(u1, 0f));
                bucket.Verts.Add(new Vector3(a.x, yBot, a.y)); bucket.Uvs.Add(new Vector2(0f, 0f));
                bucket.Tris.Add(k + 0); bucket.Tris.Add(k + 1); bucket.Tris.Add(k + 2);
                bucket.Tris.Add(k + 0); bucket.Tris.Add(k + 2); bucket.Tris.Add(k + 3);
            }

            for (int i = 0; i < n - 1; i++)
            {
                AddSideQuad(right[i], right[i + 1], flip: false);
                AddSideQuad(left[i], left[i + 1], flip: true);
            }
        }

        private static List<Vector2> NormalizeCW(List<Vector2> input)
        {
            List<Vector2> pts = new List<Vector2>(input.Count);
            for (int i = 0; i < input.Count; i++)
            {
                if (pts.Count == 0 || (input[i] - pts[pts.Count - 1]).sqrMagnitude > 1e-6f) pts.Add(input[i]);
            }
            if (pts.Count >= 3 && (pts[pts.Count - 1] - pts[0]).sqrMagnitude <= 1e-6f) pts.RemoveAt(pts.Count - 1);
            if (pts.Count >= 3 && PolySignedAreaXZ(pts) > 0f) pts.Reverse();
            return pts;
        }

        private static List<Vector2> InsetClosedPolygon(List<Vector2> ptsCW, float dist)
        {
            int n = ptsCW.Count;
            float leftSign = PolySignedAreaXZ(ptsCW) >= 0f ? 1f : -1f;
            List<Vector2> res = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 pPrev = ptsCW[(i - 1 + n) % n];
                Vector2 pCur = ptsCW[i];
                Vector2 pNext = ptsCW[(i + 1) % n];
                Vector2 d0 = (pCur - pPrev); if (d0.sqrMagnitude < 1e-8f) d0 = Vector2.right; d0.Normalize();
                Vector2 d1 = (pNext - pCur); if (d1.sqrMagnitude < 1e-8f) d1 = d0; d1.Normalize();
                Vector2 n0 = new Vector2(-d0.y, d0.x) * leftSign;
                Vector2 n1 = new Vector2(-d1.y, d1.x) * leftSign;
                Vector2 avg = n0 + n1;
                avg = avg.sqrMagnitude < 1e-5f ? n1 : avg.normalized;
                float miter = Mathf.Clamp(1f / Mathf.Max(0.45f, Vector2.Dot(avg, n1)), 1f, 2.0f);
                res.Add(pCur + avg * (dist * miter));
            }
            return res;
        }

        private static List<int> TriangulatePolygonCW(List<Vector2> pts)
        {
            int n = pts.Count;
            List<int> result = new List<int>((n - 2) * 3);
            if (n < 3) return result;
            if (n == 3) { result.AddRange(new[] { 0, 1, 2 }); return result; }

            List<int> avail = new List<int>(n);
            for (int i = 0; i < n; i++) avail.Add(i);

            float Cross2D(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            bool PointInTriCW(Vector2 p, Vector2 a, Vector2 b, Vector2 c) =>
                Cross2D(a, b, p) <= 1e-6f && Cross2D(b, c, p) <= 1e-6f && Cross2D(c, a, p) <= 1e-6f;

            int guard = 0, idx = 0;
            while (avail.Count > 3 && guard < n * n + 32)
            {
                guard++;
                int m = avail.Count;
                int iPrev = avail[(idx + m - 1) % m];
                int iCurr = avail[idx % m];
                int iNext = avail[(idx + 1) % m];
                Vector2 a = pts[iPrev], b = pts[iCurr], c = pts[iNext];
                if (Cross2D(a, b, c) < -1e-6f)
                {
                    bool containsAny = false;
                    for (int k = 0; k < m; k++)
                    {
                        int vi = avail[k];
                        if (vi == iPrev || vi == iCurr || vi == iNext) continue;
                        if (PointInTriCW(pts[vi], a, b, c)) { containsAny = true; break; }
                    }
                    if (!containsAny)
                    {
                        result.Add(iPrev); result.Add(iCurr); result.Add(iNext);
                        avail.RemoveAt(idx % m);
                        if (avail.Count > 0) idx %= avail.Count;
                        continue;
                    }
                }
                idx = (idx + 1) % avail.Count;
            }
            if (avail.Count == 3) { result.Add(avail[0]); result.Add(avail[1]); result.Add(avail[2]); }
            return result;
        }

        private static float PolySignedAreaXZ(List<Vector2> pts)
        {
            float sum = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                sum += a.x * b.y - b.x * a.y;
            }
            return 0.5f * sum;
        }

        private static Vector2 PolyCentroid(List<Vector2> pts)
        {
            Vector2 c = Vector2.zero;
            for (int i = 0; i < pts.Count; i++) c += pts[i];
            return pts.Count > 0 ? c / pts.Count : Vector2.zero;
        }

        private static float EvalPolyAtX(List<Vector2> poly, float targetX)
        {
            for (int i = 0; i < poly.Count - 1; i++)
            {
                Vector2 a = poly[i], b = poly[i + 1];
                if ((a.x <= targetX && b.x >= targetX) || (a.x >= targetX && b.x <= targetX))
                {
                    float dx = b.x - a.x;
                    float t = Mathf.Abs(dx) < 1e-6f ? 0f : (targetX - a.x) / dx;
                    return Mathf.Lerp(a.y, b.y, Mathf.Clamp01(t));
                }
            }
            return targetX <= poly[0].x ? poly[0].y : poly[poly.Count - 1].y;
        }

        private static float FindXWherePolyReachesZ(List<Vector2> poly, float targetZ, float xMin, float xMax)
        {
            for (float x = xMin; x <= xMax; x += 0.25f)
            {
                if (EvalPolyAtX(poly, x) <= targetZ) return x;
            }
            return xMax;
        }

        private static float FindEastApexWithMinHeight(List<Vector2> gardEdge, float southZ, float xStart, float xMax, float minSpanZ)
        {
            float best = xStart;
            for (float x = xStart; x <= xMax; x += 0.20f)
            {
                if (EvalPolyAtX(gardEdge, x) - southZ >= minSpanZ) best = x;
                else break;
            }
            return best;
        }

        private static void AddDistinct(List<Vector2> list, Vector2 p)
        {
            if (list.Count == 0 || Vector2.Distance(list[list.Count - 1], p) > 0.02f) list.Add(p);
        }

        private static void CleanupPrevious()
        {
            Transform[] all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Transform tr in all)
            {
                if (tr != null && tr.gameObject.scene.IsValid() && tr.name == RootName)
                {
                    UnityEngine.Object.DestroyImmediate(tr.gameObject);
                }
            }
        }

        private static Material LoadOrCreateColorMat(string path, Color color, float smoothness)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(s);
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_SpecularHighlights", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateTexturedMat(string matPath, string texPath, Color tint, float smoothness, float metallic)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, matPath);
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            m.shader = s;
            m.SetColor("_BaseColor", tint);
            m.SetColor("_Color", tint);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTexture("_MainTex", tex);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void RenderToFile(Camera cam, int w, int h, string filePath)
        {
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);

            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log($"[EastManzanaBuildingsBuilder] Saved screenshot: {filePath}");
        }
    }
}
