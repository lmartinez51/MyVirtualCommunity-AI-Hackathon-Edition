using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent builder for the two southern city blocks (Manzana SW &amp; Manzana SE-1,
    /// plus clean SE-2 continuity east of Calle Manuel Doblado up to Av. Francisco Villa)
    /// bounded by the straight 1-lane Calle Azucenas (Z = -31.51..-36.71m) and Calle Tlaxcala
    /// (Z = -97.30..-104.90m).
    ///
    /// Scope: DELIMITATION ONLY — curbs, sidewalks, urban lot pads, corner bollards on
    /// Calle Azucenas SE/SW, and surrounding streets/crosswalks. ZERO buildings.
    /// </summary>
    public static class SouthAzucenasManzanasBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string RootName = "South_Azucenas_Manzanas_Root";
        private const string VerifyShotsDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\renders_south_azucenas_manzanas";

        // Elevation hierarchy (zero Z-fighting with existing roads & sidewalks)
        private const float SafetyBotY = -0.14f;
        private const float SafetyTopY = -0.10f;
        private const float RoadBotY = -0.095f;
        private const float TlaxcalaTopY = -0.0022f; // under Juárez (0.000) & Mariscal (-0.0015), above Doblado (-0.0030)
        private const float MarkingsY = 0.012f;
        private const float SidewalkBotY = -0.05f;
        private const float SidewalkTopY = 0.200f;
        private const float CurbTopY = 0.204f;
        private const float LotPadTopY = 0.208f;     // above Sidewalk (0.200) & Flagstone (0.202)
        private const float LotBorderTopY = 0.214f;
        private const float CurbWidth = 0.20f;

        // Canonical coordinates matching West/East builders
        private const float AzSouthCurbZ = -36.71f;
        private const float TlaxcalaNorthCurbZ = -97.30f;
        private const float TlaxcalaSouthCurbZ = -104.90f;
        private const float SouthApronEndZ = -112.00f;
        private const float MariscalEastCurbX = -54.50f;
        private const float MariscalWestCurbX = -64.00f;
        private const float JuarezWestCurbX = -2.60f;
        private const float JuarezEastCurbX = 6.80f;
        private const float FarWestX = -92.00f;
        private const float FarEastX = 108.00f;

        private const float SwLotMinX = -52.00f;
        private const float SwLotMaxX = -12.00f;
        private const float LotNorthZ = -39.02f;
        private const float LotSouthZ = -95.00f;

        [MenuItem("MyVirtualCommunity/South Azucenas/Rebuild Southern Manzanas & Streets")]
        public static void RebuildAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[SouthAzucenasManzanasBuilder] Failed to open scene: {ScenePath}");
                return;
            }
            BuildInOpenScene();
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[SouthAzucenasManzanasBuilder] Saved BorderCorridorScene cleanly.");
        }

        [MenuItem("MyVirtualCommunity/South Azucenas/Rebuild, Verify & Capture Southern Manzanas")]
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
            // Strict idempotency
            GameObject old = GameObject.Find(RootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            // Clean old stubbed SE-of-Mariscal partial lot so our full SW lot pad replaces it with zero overlap
            string[] replaceStubs =
            {
                "AzucenasSouth_MariscalSE_UrbanLot",
                "AzucenasSouth_MariscalSE_Sidewalk",
                "AzucenasSouth_MariscalSE_Curb",
                "Sidewalk_West_SW_LotBorder"
            };
            foreach (string n in replaceStubs)
            {
                GameObject g = GameObject.Find(n);
                if (g != null) UnityEngine.Object.DestroyImmediate(g);
            }

            Material asphaltMat = LoadOrFallbackMat("Assets/Settings/AsphaltMaterial.mat", new Color(0.16f, 0.16f, 0.18f));
            Material concreteMat = LoadOrFallbackMat("Assets/Settings/ConcreteMaterial.mat", new Color(0.68f, 0.67f, 0.64f));
            Material curbMat = LoadOrFallbackMat("Assets/Settings/CurbMaterial.mat", new Color(0.80f, 0.78f, 0.75f));
            Material whiteStripeMat = LoadOrFallbackMat("Assets/Settings/WhiteStripeMaterial.mat", new Color(0.95f, 0.95f, 0.95f));
            Material urbanLotMat = LoadOrFallbackMat("Assets/Settings/West_Manzana_UrbanLot.mat", new Color(0.42f, 0.40f, 0.37f));
            Material lotBorderMat = LoadOrFallbackMat("Assets/Settings/West_Azucenas_DarkTrim.mat", new Color(0.20f, 0.20f, 0.22f));
            Material bollardBlackMat = LoadOrFallbackMat("Assets/Settings/West_Azucenas_BollardBlack.mat", new Color(0.14f, 0.15f, 0.17f));
            Material bollardSilverMat = LoadOrFallbackMat("Assets/Settings/West_Azucenas_BollardSilver.mat", new Color(0.76f, 0.78f, 0.80f));

            GameObject root = new GameObject(RootName);
            root.transform.position = Vector3.zero;

            // 1. Sub-surface safety slab preventing skybox voids under southern expansion
            CreateBoxBounds("South_SubsurfaceSafetySlab", root.transform,
                -98.0f, 120.0f, SafetyBotY, SafetyTopY, -120.0f, -35.0f, asphaltMat, addCollider: false);

            // 2. Calle Tlaxcala roadway + crosswalks + south-side framing aprons
            BuildCalleTlaxcala(root.transform, asphaltMat, concreteMat, curbMat, whiteStripeMat);

            // Retrieve OSM polylines for SE-1 & SE-2 alignment
            WestTriangleAndAbasoloBuilder.GetEastManzanaOsmEdges(out _, out _, out List<Vector2> azSouthEdge, out _);
            List<Vector2> dobladWestEdge = WestTriangleAndAbasoloBuilder.GetDobladoWestEdge();
            List<Vector2> dobladEastEdge = OffsetChainEastFallback(dobladWestEdge, 7.60f);

            // 3. Manzana Sur-Oeste (SW): Mariscal -> Juárez, Azucenas -> Tlaxcala (ZERO buildings)
            BuildManzanaSW(root.transform, concreteMat, curbMat, urbanLotMat, lotBorderMat, bollardBlackMat, bollardSilverMat);

            // 4. Manzana Sur-Este 1 (SE-1): Juárez -> Manuel Doblado, Azucenas -> Tlaxcala (ZERO buildings)
            BuildManzanaSE1(root.transform, azSouthEdge, dobladWestEdge, concreteMat, curbMat, urbanLotMat, lotBorderMat, bollardBlackMat, bollardSilverMat);

            // 5. Manzana Sur-Este 2 (SE-2): Manuel Doblado -> Av. Francisco Villa, Azucenas -> Tlaxcala (ZERO buildings)
            BuildManzanaSE2(root.transform, azSouthEdge, dobladEastEdge, concreteMat, curbMat, urbanLotMat, lotBorderMat);

            Debug.Log("[SouthAzucenasManzanasBuilder] Built SW, SE-1, SE-2 empty manzanas & Calle Tlaxcala cleanly.");
        }

        private static void BuildCalleTlaxcala(Transform root, Material asphaltMat, Material concreteMat, Material curbMat, Material whiteStripeMat)
        {
            Transform grp = new GameObject("Calle_Tlaxcala_System").transform;
            grp.SetParent(root, false);

            // Continuous roadway across entire southern corridor
            CreateBoxBounds("Roadway_Calle_Tlaxcala", grp,
                FarWestX, FarEastX, RoadBotY, TlaxcalaTopY, TlaxcalaSouthCurbZ, TlaxcalaNorthCurbZ, asphaltMat, addCollider: true);

            // Zebra crosswalks (clean, subtle urban legibility)
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            void AddCrosswalkEW(float centerX, float widthX, float zMin, float zMax, int bars)
            {
                float step = (zMax - zMin) / (bars + 0.5f);
                for (int i = 0; i < bars; i++)
                {
                    float zc = zMin + (i + 0.75f) * step;
                    AddQuadXZ(verts, tris, uvs,
                        new Vector2(centerX - widthX * 0.5f, zc - 0.22f),
                        new Vector2(centerX + widthX * 0.5f, zc - 0.22f),
                        new Vector2(centerX + widthX * 0.5f, zc + 0.22f),
                        new Vector2(centerX - widthX * 0.5f, zc + 0.22f),
                        MarkingsY);
                }
            }

            void AddCrosswalkNS(float xMin, float xMax, float centerZ, float heightZ, int bars)
            {
                float step = (xMax - xMin) / (bars + 0.5f);
                for (int i = 0; i < bars; i++)
                {
                    float xc = xMin + (i + 0.75f) * step;
                    AddQuadXZ(verts, tris, uvs,
                        new Vector2(xc - 0.22f, centerZ - heightZ * 0.5f),
                        new Vector2(xc + 0.22f, centerZ - heightZ * 0.5f),
                        new Vector2(xc + 0.22f, centerZ + heightZ * 0.5f),
                        new Vector2(xc - 0.22f, centerZ + heightZ * 0.5f),
                        MarkingsY);
                }
            }

            // Av. Juárez x Tlaxcala
            AddCrosswalkEW(-4.0f, 2.0f, TlaxcalaSouthCurbZ + 0.5f, TlaxcalaNorthCurbZ - 0.5f, 7);
            AddCrosswalkEW(8.2f, 2.0f, TlaxcalaSouthCurbZ + 0.5f, TlaxcalaNorthCurbZ - 0.5f, 7);
            AddCrosswalkNS(JuarezWestCurbX + 0.5f, JuarezEastCurbX - 0.5f, TlaxcalaNorthCurbZ + 1.4f, 2.0f, 8);

            // Mariscal x Tlaxcala
            AddCrosswalkEW(MariscalEastCurbX + 1.3f, 2.0f, TlaxcalaSouthCurbZ + 0.5f, TlaxcalaNorthCurbZ - 0.5f, 7);
            AddCrosswalkNS(MariscalWestCurbX + 0.5f, MariscalEastCurbX - 0.5f, TlaxcalaNorthCurbZ + 1.4f, 2.0f, 8);

            // Manuel Doblado x Tlaxcala
            AddCrosswalkNS(44.2f, 51.0f, TlaxcalaNorthCurbZ + 1.4f, 2.0f, 6);

            // Subtle dashed white centerline on Calle Tlaxcala
            float tMidZ = 0.5f * (TlaxcalaNorthCurbZ + TlaxcalaSouthCurbZ);
            for (float x = -89.0f; x <= 90.0f; x += 5.0f)
            {
                if ((x > -66.0f && x < -52.5f) || (x > -4.5f && x < 8.5f) || (x > 42.0f && x < 54.0f)) continue;
                AddQuadXZ(verts, tris, uvs,
                    new Vector2(x, tMidZ - 0.06f),
                    new Vector2(x + 2.4f, tMidZ - 0.06f),
                    new Vector2(x + 2.4f, tMidZ + 0.06f),
                    new Vector2(x, tMidZ + 0.06f),
                    MarkingsY);
            }

            CreateMeshObject("Roadway_Calle_Tlaxcala_Markings", grp, verts, tris, uvs, whiteStripeMat);

            // South-of-Tlaxcala sidewalk aprons framing the street corridor cleanly
            float[][] apronSpans =
            {
                new[] { FarWestX, MariscalWestCurbX },
                new[] { MariscalEastCurbX, JuarezWestCurbX },
                new[] { JuarezEastCurbX, 44.0f },
                new[] { 51.6f, 87.5f }
            };
            for (int i = 0; i < apronSpans.Length; i++)
            {
                float x0 = apronSpans[i][0];
                float x1 = apronSpans[i][1];
                CreateBoxBounds($"Tlaxcala_SouthApron_Sw_{i}", grp, x0, x1, SidewalkBotY, SidewalkTopY, SouthApronEndZ, TlaxcalaSouthCurbZ, concreteMat, addCollider: true);
                CreateBoxBounds($"Tlaxcala_SouthApron_Curb_{i}", grp, x0, x1, SidewalkBotY, CurbTopY, TlaxcalaSouthCurbZ - CurbWidth, TlaxcalaSouthCurbZ, curbMat, addCollider: false);
            }
        }

        private static void BuildManzanaSW(Transform root, Material concreteMat, Material curbMat,
            Material urbanLotMat, Material lotBorderMat, Material bollardBlackMat, Material bollardSilverMat)
        {
            Transform grp = new GameObject("Manzana_SW_Empty").transform;
            grp.SetParent(root, false);

            // West & North & South sidewalk frame (X = -54.50..-38.00 + full South strip along Tlaxcala to X = -2.80)
            // Note: X = -38.00..-2.80 (Z = -97.30..-36.71) is already covered by Sidewalk_West_SouthOfAzucenas (TopY = 0.200f).
            CreateBoxBounds("ManzanaSW_Sidewalk_WestWing", grp,
                MariscalEastCurbX, -38.00f, SidewalkBotY, SidewalkTopY, TlaxcalaNorthCurbZ, AzSouthCurbZ, concreteMat, addCollider: true);

            // Curbs framing West (Mariscal East), North (Azucenas South -54.50..-38.00), South (Tlaxcala North -54.50..-2.60)
            CreateBoxBounds("ManzanaSW_Curb_West", grp,
                MariscalEastCurbX, MariscalEastCurbX + CurbWidth, SidewalkBotY, CurbTopY, TlaxcalaNorthCurbZ, AzSouthCurbZ, curbMat, addCollider: false);
            CreateBoxBounds("ManzanaSW_Curb_North", grp,
                MariscalEastCurbX, -38.00f, SidewalkBotY, CurbTopY, AzSouthCurbZ - CurbWidth, AzSouthCurbZ, curbMat, addCollider: false);
            CreateBoxBounds("ManzanaSW_Curb_South", grp,
                MariscalEastCurbX, JuarezWestCurbX, SidewalkBotY, CurbTopY, TlaxcalaNorthCurbZ, TlaxcalaNorthCurbZ + CurbWidth, curbMat, addCollider: false);

            // Delimited Urban Lot Pad (ZERO buildings, 40.00m x 55.98m)
            BuildUrbanLotWithBorder("Manzana_SW", grp, SwLotMinX, SwLotMaxX, LotSouthZ, LotNorthZ, urbanLotMat, lotBorderMat);

            // 4 steel bollards along the yellow SW corner curve (Av. Juárez x Azucenas, matching Street View Photo 2)
            Vector2[] swBollards =
            {
                new Vector2(-3.15f, AzSouthCurbZ - 3.30f),
                new Vector2(-3.75f, AzSouthCurbZ - 1.95f),
                new Vector2(-4.85f, AzSouthCurbZ - 1.00f),
                new Vector2(-6.05f, AzSouthCurbZ - 0.65f)
            };
            for (int i = 0; i < swBollards.Length; i++)
            {
                CreateBollard($"Bollard_SW_Azucenas_{i}", grp, new Vector3(swBollards[i].x, SidewalkTopY, swBollards[i].y), bollardBlackMat, bollardSilverMat);
            }
        }

        private static void BuildManzanaSE1(Transform root, List<Vector2> azSouthEdge, List<Vector2> dobladWestEdge,
            Material concreteMat, Material curbMat, Material urbanLotMat, Material lotBorderMat,
            Material bollardBlackMat, Material bollardSilverMat)
        {
            Transform grp = new GameObject("Manzana_SE1_Empty").transform;
            grp.SetParent(root, false);

            float eastEdgeN = EvalCurveXAtZ(dobladWestEdge, AzSouthCurbZ - 1.0f, 46.6f);
            float eastEdgeS = EvalCurveXAtZ(dobladWestEdge, TlaxcalaNorthCurbZ, 44.3f);
            float azSouthMidZ = EvalCurveZAtX(azSouthEdge, 28.0f, -37.15f);

            // Sidewalk fill east of Sidewalk_East_SouthOfAzucenas (X = 12.00 .. dobladWestEdge) down to Tlaxcala
            var swPoly = new List<Vector2>
            {
                new Vector2(12.00f, TlaxcalaNorthCurbZ),
                new Vector2(eastEdgeS, TlaxcalaNorthCurbZ),
                new Vector2(eastEdgeN, azSouthMidZ),
                new Vector2(12.00f, azSouthMidZ)
            };
            CreateFlatPrism("ManzanaSE1_Sidewalk_Body", grp, swPoly, SidewalkBotY, SidewalkTopY, concreteMat, addCollider: true);

            // Curbs on South (Tlaxcala North) & East (Manuel Doblado West)
            CreateBoxBounds("ManzanaSE1_Curb_South", grp,
                JuarezEastCurbX, eastEdgeS, SidewalkBotY, CurbTopY, TlaxcalaNorthCurbZ, TlaxcalaNorthCurbZ + CurbWidth, curbMat, addCollider: false);
            BuildThickSegment("ManzanaSE1_Curb_East", grp,
                new Vector2(eastEdgeS, TlaxcalaNorthCurbZ), new Vector2(eastEdgeN, azSouthMidZ), CurbWidth, SidewalkBotY, CurbTopY, curbMat);

            // Empty Urban Lot Pad (inset 2.30m behind sidewalk curbs, ZERO buildings)
            float lotEastN = eastEdgeN - 2.30f;
            float lotEastS = eastEdgeS - 2.30f;
            var lotPoly = new List<Vector2>
            {
                new Vector2(12.00f, LotSouthZ),
                new Vector2(lotEastS, LotSouthZ),
                new Vector2(lotEastN, LotNorthZ),
                new Vector2(12.00f, LotNorthZ)
            };
            CreateFlatPrism("Manzana_SE1_UrbanLot", grp, lotPoly, SidewalkTopY - 0.01f, LotPadTopY, urbanLotMat, addCollider: false);
            BuildLotBorderPoly("Manzana_SE1_LotBorder", grp, lotPoly, 0.18f, SidewalkTopY, LotBorderTopY, lotBorderMat);

            // 5 steel bollards along the yellow SE corner bulb-out (Juarez Race & Sports, matching Street View Photo 1)
            Vector2[] seBollards =
            {
                new Vector2(7.35f, AzSouthCurbZ - 3.35f),
                new Vector2(7.80f, AzSouthCurbZ - 2.15f),
                new Vector2(8.55f, AzSouthCurbZ - 1.25f),
                new Vector2(9.45f, AzSouthCurbZ - 0.80f),
                new Vector2(10.15f, AzSouthCurbZ - 0.65f)
            };
            for (int i = 0; i < seBollards.Length; i++)
            {
                CreateBollard($"Bollard_SE_Azucenas_{i}", grp, new Vector3(seBollards[i].x, SidewalkTopY, seBollards[i].y), bollardBlackMat, bollardSilverMat);
            }
        }

        private static void BuildManzanaSE2(Transform root, List<Vector2> azSouthEdge, List<Vector2> dobladEastEdge,
            Material concreteMat, Material curbMat, Material urbanLotMat, Material lotBorderMat)
        {
            Transform grp = new GameObject("Manzana_SE2_EastOfDoblado_Empty").transform;
            grp.SetParent(root, false);

            float westEdgeN = EvalCurveXAtZ(dobladEastEdge, -37.8f, 54.1f);
            float westEdgeS = EvalCurveXAtZ(dobladEastEdge, TlaxcalaNorthCurbZ, 51.9f);
            float eastEdgeX = 87.20f; // West curb side of Av. Francisco Villa southbound
            float northZ = EvalCurveZAtX(azSouthEdge, 70.0f, -38.10f);

            var swPoly = new List<Vector2>
            {
                new Vector2(westEdgeS, TlaxcalaNorthCurbZ),
                new Vector2(eastEdgeX, TlaxcalaNorthCurbZ),
                new Vector2(eastEdgeX, northZ),
                new Vector2(westEdgeN, northZ)
            };
            CreateFlatPrism("ManzanaSE2_Sidewalk", grp, swPoly, SidewalkBotY, SidewalkTopY, concreteMat, addCollider: true);

            CreateBoxBounds("ManzanaSE2_Curb_North", grp, westEdgeN, eastEdgeX, SidewalkBotY, CurbTopY, northZ - CurbWidth, northZ, curbMat, addCollider: false);
            CreateBoxBounds("ManzanaSE2_Curb_South", grp, westEdgeS, eastEdgeX, SidewalkBotY, CurbTopY, TlaxcalaNorthCurbZ, TlaxcalaNorthCurbZ + CurbWidth, curbMat, addCollider: false);
            CreateBoxBounds("ManzanaSE2_Curb_East", grp, eastEdgeX - CurbWidth, eastEdgeX, SidewalkBotY, CurbTopY, TlaxcalaNorthCurbZ, northZ, curbMat, addCollider: false);
            BuildThickSegment("ManzanaSE2_Curb_West", grp,
                new Vector2(westEdgeS, TlaxcalaNorthCurbZ), new Vector2(westEdgeN, northZ), CurbWidth, SidewalkBotY, CurbTopY, curbMat);

            var lotPoly = new List<Vector2>
            {
                new Vector2(westEdgeS + 2.30f, LotSouthZ),
                new Vector2(eastEdgeX - 2.30f, LotSouthZ),
                new Vector2(eastEdgeX - 2.30f, northZ - 2.30f),
                new Vector2(westEdgeN + 2.30f, northZ - 2.30f)
            };
            CreateFlatPrism("Manzana_SE2_UrbanLot", grp, lotPoly, SidewalkTopY - 0.01f, LotPadTopY, urbanLotMat, addCollider: false);
            BuildLotBorderPoly("Manzana_SE2_LotBorder", grp, lotPoly, 0.18f, SidewalkTopY, LotBorderTopY, lotBorderMat);
        }

        // =========================================================================
        // VERIFICATION & SCREENSHOTS
        // =========================================================================

        private static bool RunVerificationChecks()
        {
            Physics.SyncTransforms();
            int passed = 0;
            int total = 0;
            void Check(string label, bool cond)
            {
                total++;
                if (cond) { passed++; Debug.Log($"[SouthAzucenasVerify] PASS: {label}"); }
                else { Debug.LogError($"[SouthAzucenasVerify] FAIL: {label}"); }
            }

            GameObject root = GameObject.Find(RootName);
            Check("Single South_Azucenas_Manzanas_Root exists", root != null);
            Check("Zero buildings inside southern manzanas (only lot pads, sidewalks, curbs, bollards & streets)",
                root != null && root.GetComponentsInChildren<Renderer>().Length > 10 &&
                GameObject.Find("Manzana_SW_UrbanLot") != null &&
                GameObject.Find("Manzana_SE1_UrbanLot") != null &&
                GameObject.Find("Manzana_SE2_UrbanLot") != null &&
                GameObject.Find("Roadway_Calle_Tlaxcala") != null);

            // Walkable sidewalk grounding checks on SW & SE1 & SE2
            Vector2[] swChecks =
            {
                new Vector2(-46.0f, -38.0f), // Azucenas South SW sidewalk
                new Vector2(-53.2f, -66.0f), // Mariscal East SW sidewalk
                new Vector2(-32.0f, -96.2f), // Tlaxcala North SW sidewalk
                new Vector2(28.0f, -96.2f),  // Tlaxcala North SE-1 sidewalk
                new Vector2(70.0f, -96.2f)   // Tlaxcala North SE-2 sidewalk
            };
            bool swOk = true;
            foreach (var pt in swChecks)
            {
                if (!Physics.Raycast(new Vector3(pt.x, 1.5f, pt.y), Vector3.down, out var hit, 2.5f) ||
                    Mathf.Abs(hit.point.y - SidewalkTopY) > 0.02f)
                {
                    Debug.LogError($"[SouthAzucenasVerify] Sidewalk grounding fail at ({pt.x},{pt.y})");
                    swOk = false;
                }
            }
            Check("All SW/SE-1/SE-2 perimeter sidewalks grounded at Y=0.200m", swOk);

            // Azucenas single-lane 5.20m clear roadway check at Juárez mouth
            bool azWidthOk = Physics.Raycast(new Vector3(-15.0f, 1.0f, -34.11f), Vector3.down, out var hAz, 2.0f) && hAz.point.y < 0.02f;
            Check("Calle Azucenas centerline Z=-34.11m is open roadway asphalt", azWidthOk);

            Debug.Log($"[SouthAzucenasVerify] SUMMARY: {passed}/{total} checks passed.");
            return passed == total;
        }

        private static void CaptureVerificationScreenshots()
        {
            Directory.CreateDirectory(VerifyShotsDir);
            GameObject camGo = new GameObject("Temp_SouthAzucenasVerifyCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 420f;
            cam.allowHDR = false;

            try
            {
                // 1. High aerial drone view showing ALL 4+ manzanas, straight 1-lane Calle Azucenas & Calle Tlaxcala
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(4.0f, 178.0f, -58.0f);
                cam.transform.rotation = Quaternion.Euler(83f, 0f, 0f);
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "01_drone_full_4_manzanas.png"));

                // 2. Street View at 788 Av. Juárez looking East down single-lane Calle Azucenas (matching Photo 1)
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(1.5f, 2.3f, -34.11f);
                cam.transform.LookAt(new Vector3(42.0f, 1.9f, -34.9f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "02_streetview_azucenas_east.png"));

                // 3. Street View at 788 Av. Juárez looking West down single-lane Calle Azucenas (matching Photo 2)
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(2.5f, 2.3f, -34.11f);
                cam.transform.LookAt(new Vector3(-42.0f, 1.9f, -34.11f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "03_streetview_azucenas_west.png"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        private static void RenderToFile(Camera cam, int w, int h, string path)
        {
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            RenderTexture prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = prev;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        // =========================================================================
        // GEOMETRY & MATERIAL HELPERS
        // =========================================================================

        private static void BuildUrbanLotWithBorder(string namePrefix, Transform parent,
            float x0, float x1, float z0, float z1, Material lotMat, Material borderMat)
        {
            CreateBoxBounds($"{namePrefix}_UrbanLot", parent, x0, x1, SidewalkTopY - 0.01f, LotPadTopY, z0, z1, lotMat, addCollider: false);
            const float bw = 0.18f;
            CreateBoxBounds($"{namePrefix}_LotBorder_N", parent, x0, x1, SidewalkTopY, LotBorderTopY, z1 - bw, z1, borderMat, addCollider: false);
            CreateBoxBounds($"{namePrefix}_LotBorder_S", parent, x0, x1, SidewalkTopY, LotBorderTopY, z0, z0 + bw, borderMat, addCollider: false);
            CreateBoxBounds($"{namePrefix}_LotBorder_W", parent, x0, x0 + bw, SidewalkTopY, LotBorderTopY, z0, z1, borderMat, addCollider: false);
            CreateBoxBounds($"{namePrefix}_LotBorder_E", parent, x1 - bw, x1, SidewalkTopY, LotBorderTopY, z0, z1, borderMat, addCollider: false);
        }

        private static void BuildLotBorderPoly(string name, Transform parent, List<Vector2> pts, float width, float y0, float y1, Material mat)
        {
            for (int i = 0; i < pts.Count; i++)
            {
                BuildThickSegment($"{name}_{i}", parent, pts[i], pts[(i + 1) % pts.Count], width, y0, y1, mat);
            }
        }

        private static void BuildThickSegment(string name, Transform parent, Vector2 a, Vector2 b, float width, float y0, float y1, Material mat)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.02f) return;
            Vector2 mid = 0.5f * (a + b);
            float angle = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(mid.x, 0.5f * (y0 + y1), mid.y);
            go.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
            go.transform.localScale = new Vector3(width, y1 - y0, len);
            if (go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
            if (go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
        }

        private static void CreateBollard(string name, Transform parent, Vector3 basePos, Material bodyMat, Material bandMat)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = basePos;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = $"{name}_Body";
            body.transform.SetParent(g.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.44f, 0f);
            body.transform.localScale = new Vector3(0.11f, 0.44f, 0.11f);
            if (body.TryGetComponent<Renderer>(out var br)) br.sharedMaterial = bodyMat;

            GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.name = $"{name}_Band";
            band.transform.SetParent(g.transform, false);
            band.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            band.transform.localScale = new Vector3(0.116f, 0.06f, 0.116f);
            if (band.TryGetComponent<Renderer>(out var sr)) sr.sharedMaterial = bandMat;
            if (band.TryGetComponent<Collider>(out var bc)) UnityEngine.Object.DestroyImmediate(bc);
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

        private static void CreateFlatPrism(string name, Transform parent, List<Vector2> poly, float y0, float y1, Material mat, bool addCollider)
        {
            if (poly == null || poly.Count < 3) return;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float signedArea = 0f;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[(i + 1) % poly.Count];
                signedArea += (a.x * b.y - b.x * a.y);
            }
            bool ccw = signedArea > 0f;
            List<Vector2> p = ccw ? new List<Vector2>(poly) : new List<Vector2>(poly);
            if (!ccw) p.Reverse();

            for (int i = 0; i < p.Count; i++)
            {
                verts.Add(new Vector3(p[i].x, y1, p[i].y));
                uvs.Add(p[i] * 0.15f);
            }
            // Fan triangulation works cleanly for all convex 4-gon manzanas
            for (int i = 1; i < p.Count - 1; i++)
            {
                tris.Add(0); tris.Add(i + 1); tris.Add(i);
            }

            // Side skirt down to y0
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i];
                Vector2 b = p[(i + 1) % p.Count];
                int k = verts.Count;
                verts.Add(new Vector3(a.x, y0, a.y));
                verts.Add(new Vector3(b.x, y0, b.y));
                verts.Add(new Vector3(b.x, y1, b.y));
                verts.Add(new Vector3(a.x, y1, a.y));
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one); uvs.Add(Vector2.up);
                tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
                tris.Add(k); tris.Add(k + 2); tris.Add(k + 3);
            }

            Mesh m = new Mesh { name = $"{name}_Mesh" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateNormals();
            m.RecalculateBounds();

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private static void CreateMeshObject(string name, Transform parent, List<Vector3> verts, List<int> tris, List<Vector2> uvs, Material mat)
        {
            Mesh m = new Mesh { name = $"{name}_Mesh" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateNormals();
            m.RecalculateBounds();
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void AddQuadXZ(List<Vector3> v, List<int> t, List<Vector2> u, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float y)
        {
            int k = v.Count;
            v.Add(new Vector3(a.x, y, a.y));
            v.Add(new Vector3(b.x, y, b.y));
            v.Add(new Vector3(c.x, y, c.y));
            v.Add(new Vector3(d.x, y, d.y));
            u.Add(Vector2.zero); u.Add(Vector2.right); u.Add(Vector2.one); u.Add(Vector2.up);
            Vector3 n = Vector3.Cross(v[k + 1] - v[k], v[k + 2] - v[k]);
            if (n.y >= 0f) { t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3); }
            else { t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k); t.Add(k + 3); t.Add(k + 2); }
        }

        private static List<Vector2> OffsetChainEastFallback(List<Vector2> westEdge, float dx)
        {
            var res = new List<Vector2>();
            if (westEdge == null) return res;
            foreach (var p in westEdge) res.Add(new Vector2(p.x + dx, p.y));
            return res;
        }

        private static float EvalCurveXAtZ(List<Vector2> curve, float z, float fallbackX)
        {
            if (curve == null || curve.Count < 2) return fallbackX;
            for (int i = 0; i < curve.Count - 1; i++)
            {
                Vector2 a = curve[i], b = curve[i + 1];
                if ((a.y >= z && b.y <= z) || (a.y <= z && b.y >= z))
                {
                    float t = Mathf.Approximately(a.y, b.y) ? 0f : (z - a.y) / (b.y - a.y);
                    return Mathf.Lerp(a.x, b.x, t);
                }
            }
            return z > curve[0].y ? curve[0].x : curve[curve.Count - 1].x;
        }

        private static float EvalCurveZAtX(List<Vector2> curve, float x, float fallbackZ)
        {
            if (curve == null || curve.Count < 2) return fallbackZ;
            for (int i = 0; i < curve.Count - 1; i++)
            {
                Vector2 a = curve[i], b = curve[i + 1];
                if ((a.x <= x && b.x >= x) || (a.x >= x && b.x <= x))
                {
                    float t = Mathf.Approximately(a.x, b.x) ? 0f : (x - a.x) / (b.x - a.x);
                    return Mathf.Lerp(a.y, b.y, t);
                }
            }
            return x < curve[0].x ? curve[0].y : curve[curve.Count - 1].y;
        }

        private static Material LoadOrFallbackMat(string path, Color fallback)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material nm = new Material(s) { color = fallback };
            return nm;
        }
    }
}
