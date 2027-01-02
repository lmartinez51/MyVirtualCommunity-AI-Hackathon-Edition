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
        private const float Se1EmptyLotNorthZ = -63.40f;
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
            ApplyMatteNoGrazingRim(bollardBlackMat);
            ApplyMatteNoGrazingRim(bollardSilverMat);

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
            List<Vector2> dobladEastEdge = OffsetChainEastFallback(dobladWestEdge, 6.80f);

            // 3. Manzana Sur-Oeste (SW): Mariscal -> Juárez, Azucenas -> Tlaxcala (ZERO buildings)
            BuildManzanaSW(root.transform, concreteMat, curbMat, urbanLotMat, lotBorderMat, bollardBlackMat, bollardSilverMat);

            // 4. Manzana Sur-Este 1 (SE-1): Juárez -> Manuel Doblado, Azucenas -> Tlaxcala (ZERO buildings)
            BuildManzanaSE1(root.transform, azSouthEdge, dobladWestEdge, concreteMat, curbMat, urbanLotMat, lotBorderMat, bollardBlackMat, bollardSilverMat);

            // 5. Manzana Sur-Este 2 (SE-2): Manuel Doblado -> Av. Francisco Villa, Azucenas -> Tlaxcala (ZERO buildings)
            BuildManzanaSE2(root.transform, azSouthEdge, dobladEastEdge, concreteMat, curbMat, urbanLotMat, lotBorderMat);

            // 6. Two northern buildings of Manzana SE-1 (Juarez Race & Sports + 123 Azucenas Yellow-Ochre Building)
            SouthEastAzucenasBuildingsBuilder.BuildInOpenScene();

            // 7. Life-size Monumento a Francisco Villarreal Torres on the SE corner bulb-out
            FranciscoVillarrealMonumentBuilder.BuildInOpenScene();

            Debug.Log("[SouthAzucenasManzanasBuilder] Built SW (reconfigured sidewalk + truncated curb + north building + 3 trees), SE-1, SE-2 & Calle Tlaxcala cleanly.");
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
            AddCrosswalkNS(46.6f, 52.8f, TlaxcalaNorthCurbZ + 1.4f, 2.0f, 6);

            // Subtle dashed white centerline on Calle Tlaxcala
            float tMidZ = 0.5f * (TlaxcalaNorthCurbZ + TlaxcalaSouthCurbZ);
            for (float x = -89.0f; x <= 90.0f; x += 5.0f)
            {
                if ((x > -66.0f && x < -52.5f) || (x > -4.5f && x < 8.5f) || (x > 44.5f && x < 54.5f)) continue;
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
                new[] { JuarezEastCurbX, 46.30f },
                new[] { 53.10f, 87.5f }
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
            // Build SW North Building (plain white west wall — NO mural!) & 3 promenade trees once;
            // also generates the procedural charcoal/terracotta paver grid texture & material.
            SouthWestAzucenasBuildingBuilder.BuildInOpenScene();
            Material paverMat = LoadOrFallbackMat(SouthWestAzucenasBuildingBuilder.PaverMatPath, new Color(0.45f, 0.44f, 0.43f));
            ApplyMatteNoGrazingRim(paverMat);

            Transform grp = new GameObject("Manzana_SW_Empty").transform;
            grp.SetParent(root, false);

            const float swNorthBuildingZ = -43.50f;
            const float swEmptyLotNorthZ = -63.00f;
            const float swCurbEndX = -25.60f;
            const float swChamferEndX = -27.20f;
            const float swFlushY = 0.005f;
            const float mariscalRampStartZ = -49.50f;
            const float mariscalRampEndZ = -48.00f;

            // Raised West & South wing sidewalk (Y = 0.200m):
            //   - South of building face (X=-54.50..-38.00, Z=-97.30..-49.50)
            //   - East of Mariscal raised sidewalk (X=-52.00..-38.00, Z=-49.50..-43.50)
            // Leaves NW corner apron (X=-54.50..-52.00, Z=-48.00..-43.50) AND north promenade
            // (X=-54.50..-25.60, Z=-43.50..-36.71) flush at Y=0.005m with ZERO north curb!
            CreateBoxBounds("ManzanaSW_Sidewalk_WestWing_South", grp,
                MariscalEastCurbX, -38.00f, SidewalkBotY, SidewalkTopY, TlaxcalaNorthCurbZ, mariscalRampStartZ, concreteMat, addCollider: true);
            CreateBoxBounds("ManzanaSW_Sidewalk_WestWing_NorthPad", grp,
                SwLotMinX, -38.00f, SidewalkBotY, SidewalkTopY, mariscalRampStartZ, swNorthBuildingZ, concreteMat, addCollider: true);

            // Curbs framing West (Mariscal East starting south of NW flush ramp!), South (Tlaxcala North)
            // NO ManzanaSW_Curb_North: north curb intentionally stops at X = -25.60 right past the big shade tree!
            CreateBoxBounds("ManzanaSW_Curb_West", grp,
                MariscalEastCurbX, MariscalEastCurbX + CurbWidth, SidewalkBotY, CurbTopY, TlaxcalaNorthCurbZ, mariscalRampStartZ, curbMat, addCollider: false);
            CreateBoxBounds("ManzanaSW_Curb_South", grp,
                MariscalEastCurbX, JuarezWestCurbX, SidewalkBotY, CurbTopY, TlaxcalaNorthCurbZ, TlaxcalaNorthCurbZ + CurbWidth, curbMat, addCollider: false);

            // Flush street-level charcoal/terracotta paver promenade (Y = 0.005m, NO north curb!)
            var flushPromPoly = new List<Vector2>
            {
                new Vector2(MariscalEastCurbX, swNorthBuildingZ),
                new Vector2(swChamferEndX, swNorthBuildingZ),
                new Vector2(swChamferEndX, -38.60f),
                new Vector2(swCurbEndX, AzSouthCurbZ),
                new Vector2(MariscalEastCurbX, AzSouthCurbZ)
            };
            CreateFlatPrism("ManzanaSW_FlushPromenade_North", grp, flushPromPoly, RoadBotY, swFlushY, paverMat, addCollider: true);

            // Flush NW Mariscal corner apron (X = -54.50..-52.00, Z = -48.00..-43.50, Y = 0.005m)
            CreateBoxBounds("ManzanaSW_FlushPromenade_MariscalApron", grp,
                MariscalEastCurbX, SwLotMinX, RoadBotY, swFlushY, mariscalRampEndZ, swNorthBuildingZ, paverMat, addCollider: true);

            // Smooth concrete transition ramp along Mariscal (Z = -49.50..-48.00, Y = 0.200 -> 0.005)
            BuildSlopedQuadRamp("ManzanaSW_Mariscal_CurbTransitionRamp", grp,
                new Vector2(MariscalEastCurbX, mariscalRampStartZ),
                new Vector2(SwLotMinX, mariscalRampStartZ),
                new Vector2(SwLotMinX, mariscalRampEndZ),
                new Vector2(MariscalEastCurbX, mariscalRampEndZ),
                SidewalkTopY, swFlushY, RoadBotY, concreteMat);

            // Smooth concrete transition ramp & truncated angled return curb where raised sidewalk drops to flush promenade
            BuildSlopedQuadRamp("ManzanaSW_NorthCurb_DropRamp_South", grp,
                new Vector2(swChamferEndX, swNorthBuildingZ),
                new Vector2(swChamferEndX, -38.60f),
                new Vector2(swChamferEndX - 1.10f, -38.60f),
                new Vector2(swChamferEndX - 1.10f, swNorthBuildingZ),
                SidewalkTopY, swFlushY, RoadBotY, concreteMat);
            BuildSlopedQuadRamp("ManzanaSW_NorthCurb_DropRamp_Diag", grp,
                new Vector2(swCurbEndX, -36.91f),
                new Vector2(swChamferEndX, -38.60f),
                new Vector2(swChamferEndX - 1.10f, -38.60f),
                new Vector2(swCurbEndX - 1.05f, -36.71f),
                SidewalkTopY, swFlushY, RoadBotY, concreteMat);
            // Crisp angled concrete return curb edge flush with raised chamfer (matching 171 Azucenas)
            BuildThickSegment("ManzanaSW_Curb_TerminusReturn", grp,
                new Vector2(swCurbEndX, AzSouthCurbZ - CurbWidth * 0.5f),
                new Vector2(swChamferEndX, -38.60f),
                CurbWidth, SidewalkBotY, CurbTopY, curbMat);

            // Matching charcoal/terracotta paver grid overlay on raised East corner promenade (Y = 0.2045m, flush with building East wall X = -12.00)
            var raisedPaverPoly = new List<Vector2>
            {
                new Vector2(swChamferEndX, swNorthBuildingZ),
                new Vector2(-12.00f, swNorthBuildingZ),
                new Vector2(-12.00f, AzSouthCurbZ - CurbWidth - 0.08f),
                new Vector2(swCurbEndX, AzSouthCurbZ - CurbWidth - 0.08f),
                new Vector2(swChamferEndX, -38.60f)
            };
            CreateFlatPrism("ManzanaSW_RaisedPaverOverlay_East", grp, raisedPaverPoly, SidewalkTopY - 0.002f, SidewalkTopY + 0.0045f, paverMat, addCollider: false);
            Transform raisedOverlayTr = grp.Find("ManzanaSW_RaisedPaverOverlay_East");
            if (raisedOverlayTr != null && raisedOverlayTr.TryGetComponent<MeshRenderer>(out var raisedOverlayMr))
                raisedOverlayMr.shadowCastingMode = ShadowCastingMode.Off;

            // Separate convex right-triangle paver extension filling the chamfer entrance pocket flush with the diagonal door wall
            var chamferTriPoly = new List<Vector2>
            {
                new Vector2(-15.70f, swNorthBuildingZ),
                new Vector2(-12.00f, -47.20f),
                new Vector2(-12.00f, swNorthBuildingZ)
            };
            CreateFlatPrism("ManzanaSW_RaisedPaverOverlay_ChamferTriangle", grp, chamferTriPoly, SidewalkTopY - 0.002f, SidewalkTopY + 0.0045f, paverMat, addCollider: false);
            Transform triOverlayTr = grp.Find("ManzanaSW_RaisedPaverOverlay_ChamferTriangle");
            if (triOverlayTr != null && triOverlayTr.TryGetComponent<MeshRenderer>(out var triOverlayMr))
                triOverlayMr.shadowCastingMode = ShadowCastingMode.Off;

            // Trimmed Empty Urban Lot Pad (ONLY south of the new north building: Z = -95.00 .. -63.00)
            BuildUrbanLotWithBorder("Manzana_SW", grp, SwLotMinX, SwLotMaxX, LotSouthZ, swEmptyLotNorthZ, urbanLotMat, lotBorderMat);

            // 4 steel bollards along the yellow SW corner curve (Av. Juárez x Azucenas, matching Photo 788 Av. Juárez)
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

            // 4 matte steel bollards along the raised North curb between the SW ramp and the big shade tree
            float[] northCurbBollardXs = { -15.50f, -17.60f, -19.70f, -21.80f };
            for (int i = 0; i < northCurbBollardXs.Length; i++)
            {
                CreateBollard($"Bollard_SW_AzucenasCurb_{i}", grp, new Vector3(northCurbBollardXs[i], SidewalkTopY, AzSouthCurbZ - 0.34f), bollardBlackMat, bollardSilverMat);
            }
        }

        private static void BuildManzanaSE1(Transform root, List<Vector2> azSouthEdge, List<Vector2> dobladWestEdge,
            Material concreteMat, Material curbMat, Material urbanLotMat, Material lotBorderMat,
            Material bollardBlackMat, Material bollardSilverMat)
        {
            // Remove legacy straight east curb & sidewalk so they do NOT cut across the new recessed parking bay
            string[] legacyAzEast =
            {
                "AzucenasSouth_EastOfRamp_Curb",
                "AzucenasSouth_EastOfRamp_Sidewalk"
            };
            foreach (string legacyName in legacyAzEast)
            {
                GameObject leg = GameObject.Find(legacyName);
                if (leg != null) UnityEngine.Object.DestroyImmediate(leg);
            }

            Material asphaltMat = LoadOrFallbackMat("Assets/Settings/AsphaltMaterial.mat", new Color(0.16f, 0.16f, 0.18f));
            Material whiteStripeMat = LoadOrFallbackMat("Assets/Settings/WhiteStripeMaterial.mat", new Color(0.95f, 0.95f, 0.95f));
            const float AzucenasAsphaltTopY = -0.0015f;

            Transform grp = new GameObject("Manzana_SE1_Empty").transform;
            grp.SetParent(root, false);

            // Key geometry coordinates for widened corner bulb-out + indented diagonal parking bay
            // xRampWingE = 11.15m matches narrowed & symmetrically aligned Azucenas_East_SE_Ramp (center X = 10.30m)
            const float xRampWingE = 11.15f;
            const float xBulbEnd = 19.20f;
            const float xBayStart = 20.00f;
            const float zBayBackW = -41.25f;
            const float zBayBackE = -41.85f;

            float zBulbW = EvalCurveZAtX(azSouthEdge, xRampWingE, -36.73f);
            float zBulbE = EvalCurveZAtX(azSouthEdge, xBulbEnd, -36.85f);
            float eastEdgeN = EvalCurveXAtZ(dobladWestEdge, zBayBackE, 46.50f);
            float eastEdgeS = EvalCurveXAtZ(dobladWestEdge, TlaxcalaNorthCurbZ, 44.30f);
            float eastCornerAzX = EvalCurveXAtZ(dobladWestEdge, -37.55f, 46.60f);
            float zEastCornerAz = EvalCurveZAtX(azSouthEdge, eastCornerAzX, -37.55f);

            // 1. Main SE-1 Sidewalk Body (south of parking bay back curb down to Calle Tlaxcala)
            var mainBodyPoly = new List<Vector2>
            {
                new Vector2(12.00f, TlaxcalaNorthCurbZ),
                new Vector2(eastEdgeS, TlaxcalaNorthCurbZ),
                new Vector2(eastEdgeN, zBayBackE),
                new Vector2(xBayStart, zBayBackW),
                new Vector2(12.00f, zBayBackW)
            };
            CreateFlatPrism("ManzanaSE1_Sidewalk_MainBody", grp, mainBodyPoly, SidewalkBotY, SidewalkTopY, concreteMat, addCollider: true);

            // 2. Widened Corner Pedestrian Bulb-Out (X = 11.15 .. 19.20/20.00, Z = zBayBackW .. zBulb)
            //    West edge matches the exact rampInNorm line from pWingE so there is zero triangular crack.
            Vector2 pWingW = new Vector2(9.45f, EvalCurveZAtX(azSouthEdge, 9.45f, -36.71f));
            Vector2 pWingE = new Vector2(xRampWingE, zBulbW);
            Vector2 rampTan = (pWingE - pWingW).normalized;
            Vector2 rampInNorm = new Vector2(rampTan.y, -rampTan.x); // South (-Z) along ramp wing edge
            Vector2 inWingE = pWingE + rampInNorm * CurbWidth;
            Vector2 swBotW = new Vector2(xRampWingE, zBayBackW);
            if (inWingE.y > zBayBackW + 0.05f)
            {
                float tDrop = (zBayBackW - inWingE.y) / Mathf.Min(-0.1f, rampInNorm.y);
                swBotW = new Vector2(Mathf.Clamp(inWingE.x + rampInNorm.x * tDrop, xRampWingE - 0.15f, 12.00f), zBayBackW);
            }
            var bulbPoly = new List<Vector2>
            {
                swBotW,
                new Vector2(xBayStart, zBayBackW),
                new Vector2(xBulbEnd, zBulbE),
                new Vector2(xRampWingE, zBulbW)
            };
            CreateFlatPrism("ManzanaSE1_Sidewalk_BulbOut", grp, bulbPoly, SidewalkBotY, SidewalkTopY, concreteMat, addCollider: true);

            // Watertight sub-seam backing plate underneath the ramp-to-bulb-out junction (eliminates any hairline crack)
            CreateBoxBounds("ManzanaSE1_Sidewalk_SeamBacking", grp,
                10.85f, 12.30f, SidewalkBotY, SidewalkTopY - 0.002f, zBayBackW, -37.82f, concreteMat, addCollider: false);

            // Exact gap fill directly south of Sidewalk_East_SE_Azucenas_Infill (only needed if ramp east wing > 12.00)
            float infillSouthZ = zBulbW - 2.00f;
            GameObject infillGo = GameObject.Find("Sidewalk_East_SE_Azucenas_Infill");
            if (infillGo != null && infillGo.TryGetComponent<MeshFilter>(out var infMf) && infMf.sharedMesh != null)
            {
                float bestZ = infillSouthZ;
                foreach (Vector3 v in infMf.sharedMesh.vertices)
                {
                    if (v.y > SidewalkTopY - 0.02f && v.x > xRampWingE - 0.15f && v.z < zBulbW - 0.50f && v.z > -41.20f)
                    {
                        if (v.z < bestZ || Mathf.Approximately(bestZ, infillSouthZ)) bestZ = v.z;
                    }
                }
                infillSouthZ = bestZ;
            }
            if (xRampWingE > 12.02f && infillSouthZ > zBayBackW + 0.05f)
            {
                CreateBoxBounds("ManzanaSE1_Sidewalk_RampBridge", grp,
                    12.00f, xRampWingE, SidewalkBotY, SidewalkTopY, zBayBackW, infillSouthZ, concreteMat, addCollider: true);
            }

            // 3. Curbs framing the Bulb-Out, step-back, Parking Bay, Manuel Doblado & Tlaxcala
            BuildThickSegment("ManzanaSE1_Curb_BulbNorth", grp,
                new Vector2(xRampWingE, zBulbW - CurbWidth * 0.5f),
                new Vector2(xBulbEnd, zBulbE - CurbWidth * 0.5f),
                CurbWidth, SidewalkBotY, CurbTopY, curbMat);
            BuildThickSegment("ManzanaSE1_Curb_BulbStepBack", grp,
                new Vector2(xBulbEnd - 0.08f, zBulbE),
                new Vector2(xBayStart - 0.08f, zBayBackW),
                CurbWidth, SidewalkBotY, CurbTopY, curbMat);
            BuildThickSegment("ManzanaSE1_Curb_ParkingBayBack", grp,
                new Vector2(xBayStart, zBayBackW - CurbWidth * 0.5f),
                new Vector2(eastEdgeN, zBayBackE - CurbWidth * 0.5f),
                CurbWidth, SidewalkBotY, CurbTopY, curbMat);
            CreateBoxBounds("ManzanaSE1_Curb_South", grp,
                JuarezEastCurbX, eastEdgeS, SidewalkBotY, CurbTopY, TlaxcalaNorthCurbZ, TlaxcalaNorthCurbZ + CurbWidth, curbMat, addCollider: false);
            BuildThickSegment("ManzanaSE1_Curb_East", grp,
                new Vector2(eastEdgeS, TlaxcalaNorthCurbZ),
                new Vector2(eastEdgeN, zBayBackE),
                CurbWidth, SidewalkBotY, CurbTopY, curbMat);

            // 4. Recessed Asphalt Parking Bay (indented south of Calle Azucenas, flush at Y = -0.0015f)
            var bayPoly = new List<Vector2>
            {
                new Vector2(xBayStart - 0.12f, zBayBackW - 0.10f),
                new Vector2(eastEdgeN + 0.55f, zBayBackE - 0.10f),
                new Vector2(eastCornerAzX + 0.55f, zEastCornerAz + 0.30f),
                new Vector2(xBulbEnd - 0.15f, zBulbE + 0.30f)
            };
            CreateFlatPrism("ManzanaSE1_ParkingBay_Asphalt", grp, bayPoly, RoadBotY, AzucenasAsphaltTopY, asphaltMat, addCollider: true);

            // 5. Painted Diagonal Parking Stall Markings (cajones de estacionamiento a 45°)
            var mVerts = new List<Vector3>();
            var mTris = new List<int>();
            var mUvs = new List<Vector2>();
            const float stallHalfW = 0.055f;
            int stallCount = 8;
            for (int i = 0; i < stallCount; i++)
            {
                float backX = Mathf.Lerp(21.2f, 41.6f, i / (float)(stallCount - 1));
                float tBay = Mathf.InverseLerp(xBayStart, eastEdgeN, backX);
                float backZ = Mathf.Lerp(zBayBackW, zBayBackE, tBay) + 0.32f;
                // Angled ~45 deg facing NW/SE matching the parked vehicles in Street View Jun 2019
                Vector2 pBack = new Vector2(backX, backZ);
                Vector2 dir = new Vector2(-0.55f, 0.835f).normalized;
                Vector2 pFront = pBack + dir * 4.05f;
                // Clamp front point inside bay north edge
                float maxFrontZ = Mathf.Lerp(zBulbE, zEastCornerAz, Mathf.InverseLerp(xBulbEnd, eastCornerAzX, pFront.x)) - 0.28f;
                if (pFront.y > maxFrontZ)
                {
                    float frac = (maxFrontZ - pBack.y) / Mathf.Max(0.1f, pFront.y - pBack.y);
                    pFront = Vector2.Lerp(pBack, pFront, Mathf.Clamp01(frac));
                }
                Vector2 perp = new Vector2(-dir.y, dir.x) * stallHalfW;
                AddQuadXZ(mVerts, mTris, mUvs,
                    pBack - perp, pBack + perp, pFront + perp, pFront - perp, MarkingsY);
            }
            // Subtle front boundary line along north edge of parking stalls (separating Azucenas lane from parking bay)
            Vector2 laneEdgeStart = new Vector2(xBulbEnd + 0.35f, zBulbE - 0.08f);
            Vector2 laneEdgeEnd = new Vector2(eastCornerAzX - 1.25f, zEastCornerAz - 0.08f);
            Vector2 lDir = (laneEdgeEnd - laneEdgeStart).normalized;
            Vector2 lPerp = new Vector2(-lDir.y, lDir.x) * 0.06f;
            AddQuadXZ(mVerts, mTris, mUvs,
                laneEdgeStart - lPerp, laneEdgeStart + lPerp, laneEdgeEnd + lPerp, laneEdgeEnd - lPerp, MarkingsY);

            CreateMeshObject("ManzanaSE1_ParkingBay_Markings", grp, mVerts, mTris, mUvs, whiteStripeMat);

            // 6. Trimmed Empty Urban Lot Pad (ONLY south of the 2 new northern buildings: Z = -95.00 .. -63.40)
            float lotEastN = EvalCurveXAtZ(dobladWestEdge, Se1EmptyLotNorthZ, 45.40f) - 2.30f;
            float lotEastS = eastEdgeS - 2.30f;
            var lotPoly = new List<Vector2>
            {
                new Vector2(12.00f, LotSouthZ),
                new Vector2(lotEastS, LotSouthZ),
                new Vector2(lotEastN, Se1EmptyLotNorthZ),
                new Vector2(12.00f, Se1EmptyLotNorthZ)
            };
            CreateFlatPrism("Manzana_SE1_UrbanLot", grp, lotPoly, SidewalkTopY - 0.01f, LotPadTopY, urbanLotMat, addCollider: false);
            BuildLotBorderPoly("Manzana_SE1_LotBorder", grp, lotPoly, 0.18f, SidewalkTopY, LotBorderTopY, lotBorderMat);

            // Only the 2 southern steel bollards remain on the SE corner (2 northernmost removed per user request)
            Vector2[] seBollards =
            {
                new Vector2(7.35f, AzSouthCurbZ - 3.35f),
                new Vector2(7.90f, AzSouthCurbZ - 2.05f)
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
            Check("Manzana_SE1_North_Buildings_Root exists & legacy straight sidewalk removed",
                GameObject.Find(SouthEastAzucenasBuildingsBuilder.RootName) != null &&
                GameObject.Find("AzucenasSouth_EastOfRamp_Sidewalk") == null);
            Check("Both SE-1 north buildings exist with colliders and empty southern lot remains",
                GameObject.Find("Juarez_Race_And_Sports_Building") != null &&
                GameObject.Find("Azucenas_123_YellowOchre_Building") != null &&
                GameObject.Find("JuarezRace_MainMass")?.GetComponent<Collider>() != null &&
                GameObject.Find("Yellow123_CoreMass")?.GetComponent<Collider>() != null &&
                GameObject.Find("Manzana_SW_UrbanLot") != null &&
                GameObject.Find("Manzana_SE1_UrbanLot") != null &&
                GameObject.Find("Manzana_SE2_UrbanLot") != null &&
                GameObject.Find("Roadway_Calle_Tlaxcala") != null);

            // Walkable sidewalk grounding checks on raised SW, SE-1 bulb-out & behind parking bay, and SE-2
            // (Note: (-46.0, -38.0) is now the intentionally flush street-level promenade at Y=0.005m, checked below.)
            Vector2[] swChecks =
            {
                new Vector2(-53.2f, -66.0f), // Mariscal East SW raised sidewalk
                new Vector2(-32.0f, -96.2f), // Tlaxcala North SW sidewalk
                new Vector2(16.5f, -39.5f),  // SE-1 widened pedestrian bulb-out (open east of monument)
                new Vector2(26.0f, -42.4f),  // SE-1 sidewalk behind parking bay (Juarez Race & Sports)
                new Vector2(38.0f, -42.6f),  // SE-1 sidewalk behind parking bay (Yellow 123 Azucenas)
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
            Check("All SW/SE-1 (bulb-out + parking bay sidewalk)/SE-2 sidewalks grounded at Y=0.200m", swOk);

            // Recessed parking bay must be open roadway asphalt (Y < 0.02m)
            bool bayOk =
                Physics.Raycast(new Vector3(26.0f, 1.5f, -39.5f), Vector3.down, out var hBay1, 2.5f) && hBay1.point.y < 0.02f &&
                Physics.Raycast(new Vector3(38.0f, 1.5f, -39.8f), Vector3.down, out var hBay2, 2.5f) && hBay2.point.y < 0.02f;
            Check("Recessed SE-1 parking bay is open asphalt at (26,-39.5) and (38,-39.8)", bayOk);

            // SE-1 trimmed empty lot must NOT overlap beneath the new northern buildings
            GameObject se1Lot = GameObject.Find("Manzana_SE1_UrbanLot");
            bool lotClear = se1Lot != null && se1Lot.TryGetComponent<Renderer>(out var lr) && lr.bounds.max.z < -63.1f;
            Check("Manzana_SE1_UrbanLot north edge sits south of new buildings (Z < -63.1m)", lotClear);

            // Azucenas single-lane 5.20m clear roadway check at Juárez mouth
            bool azWidthOk = Physics.Raycast(new Vector3(-15.0f, 1.0f, -34.11f), Vector3.down, out var hAz, 2.0f) && hAz.point.y < 0.02f;
            Check("Calle Azucenas centerline Z=-34.11m is open roadway asphalt", azWidthOk);

            // Francisco Villarreal Torres Monument presence, grounding, West-facing alignment & ramp clearance
            GameObject mon = GameObject.Find(FranciscoVillarrealMonumentBuilder.RootName);
            bool monOk = false;
            if (mon != null && Mathf.Abs(mon.transform.position.y - SidewalkTopY) < 0.01f &&
                mon.GetComponentsInChildren<Collider>().Length >= 4 &&
                Vector3.Dot(mon.transform.forward, Vector3.left) > 0.99f)
            {
                Bounds mb = new Bounds(mon.transform.position, Vector3.zero);
                foreach (var r in mon.GetComponentsInChildren<Renderer>()) mb.Encapsulate(r.bounds);
                monOk = mb.max.z < -37.80f;
            }
            Check("Monumento a Francisco Villarreal Torres straight West-facing, grounded & clear of ramp", monOk);

            // SW North Building, truncated curb, flush west promenade & 3 trees checks
            Check("Manzana_SW_North_Building_Root exists & ManzanaSW_Curb_North removed",
                GameObject.Find(SouthWestAzucenasBuildingBuilder.RootName) != null &&
                GameObject.Find("ManzanaSW_Curb_North") == null);
            bool swFlushOk =
                Physics.Raycast(new Vector3(-46.0f, 1.5f, -38.0f), Vector3.down, out var hSwF0, 2.5f) && Mathf.Abs(hSwF0.point.y - 0.005f) < 0.03f &&
                Physics.Raycast(new Vector3(-34.0f, 1.5f, -40.5f), Vector3.down, out var hSwF1, 2.5f) && Mathf.Abs(hSwF1.point.y - 0.005f) < 0.03f &&
                Physics.Raycast(new Vector3(-48.0f, 1.5f, -40.5f), Vector3.down, out var hSwF2, 2.5f) && Mathf.Abs(hSwF2.point.y - 0.005f) < 0.03f;
            bool swRaisedOk =
                Physics.Raycast(new Vector3(-18.0f, 1.5f, -40.5f), Vector3.down, out var hSwR1, 2.5f) && Mathf.Abs(hSwR1.point.y - SidewalkTopY) < 0.03f;
            Check("SW promenade raised east (Y=0.20m) & flush west (Y=0.005m) grounded accurately", swFlushOk && swRaisedOk);
            GameObject swLot = GameObject.Find("Manzana_SW_UrbanLot");
            bool swLotClear = swLot != null && swLot.TryGetComponent<Renderer>(out var swLr) && swLr.bounds.max.z < -62.7f;
            Check("Manzana_SW_UrbanLot trimmed south of SW north building (Z < -62.7m)", swLotClear);
            Check("Exactly 3 SW promenade trees present",
                GameObject.Find("SW_Tree_01_LargeShade") != null &&
                GameObject.Find("SW_Tree_02_YoungMid") != null &&
                GameObject.Find("SW_Tree_03_YoungWest") != null);

            Check("Chamfer right-triangle paver overlay present & beige apron/gray strip removed",
                GameObject.Find("ManzanaSW_RaisedPaverOverlay_ChamferTriangle") != null &&
                GameObject.Find("Sidewalk_West_SW_FlagstoneApron") == null &&
                GameObject.Find("Sidewalk_West_SW_TactileGuideStrip") == null);

            Check("All 4 Av. Juárez E↔W crossing ramps & 2 zebra crosswalks present",
                GameObject.Find("AvJuarez_Cross_NW_Ramp") != null &&
                GameObject.Find("AvJuarez_Cross_NE_Ramp") != null &&
                GameObject.Find("AvJuarez_Cross_SW_Ramp") != null &&
                GameObject.Find("AvJuarez_Cross_SE_Ramp") != null &&
                GameObject.Find("AvJuarez_Crosswalk_Azucenas_North") != null &&
                GameObject.Find("AvJuarez_Crosswalk_Azucenas_South") != null);

            GameObject mh1 = GameObject.Find("Manhole_01_Juarez_Azucenas");
            MyVirtualCommunity.Client.World.SewerManholeInteractable mh1Comp = mh1 != null
                ? mh1.GetComponent<MyVirtualCommunity.Client.World.SewerManholeInteractable>()
                : null;
            Check("Manhole_01_Juarez_Azucenas centered on lidPivot with interactionRadius == 1.0m",
                mh1Comp != null &&
                Mathf.Abs(mh1Comp.interactionRadius - 1.0f) < 0.001f &&
                mh1Comp.lidPivot != null &&
                Mathf.Abs(mh1Comp.lidPivot.localPosition.x) < 0.001f &&
                Mathf.Abs(mh1Comp.lidPivot.localPosition.z) < 0.001f);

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

                // 4. SE corner Juarez Race & Sports (matching Street View Sep 2018)
                cam.fieldOfView = 62f;
                cam.transform.position = new Vector3(-1.5f, 2.6f, -33.5f);
                cam.transform.LookAt(new Vector3(16.5f, 3.2f, -46.5f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "04_se_corner_juarez_race_sports.png"));

                // 5. 123 Azucenas looking West from Manuel Doblado (matching Street View Jun 2019)
                cam.fieldOfView = 62f;
                cam.transform.position = new Vector3(52.0f, 2.5f, -36.5f);
                cam.transform.LookAt(new Vector3(34.0f, 3.2f, -44.5f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "05_123_azucenas_looking_west.png"));

                // 6. Oblique closeup of bulb-out step-back, parking bay curbs, stall markings & roof steel grid
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(24.5f, 11.5f, -34.2f);
                cam.transform.LookAt(new Vector3(28.5f, 0.5f, -42.5f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "06_azucenas_parking_bay_closeup.png"));

                // 7. Calle Manuel Doblado looking straight South (matching user screenshot)
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(49.7f, 2.2f, -37.5f);
                cam.transform.LookAt(new Vector3(49.7f, 1.8f, -68.0f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "07_manuel_doblado_looking_south.png"));

                // 8. Monumento a Francisco Villarreal Torres — close-up straight front view (sculpture + legible plaque)
                GameObject mon = GameObject.Find(FranciscoVillarrealMonumentBuilder.RootName);
                if (mon != null)
                {
                    cam.fieldOfView = 46f;
                    Vector3 mCenter = mon.transform.position + Vector3.up * 1.18f;
                    cam.transform.position = mCenter + mon.transform.forward * 4.10f + Vector3.up * 0.25f;
                    cam.transform.LookAt(mCenter);
                    RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "08_monument_villarreal_front.png"));
                }

                // 9. Monumento a Francisco Villarreal Torres in corner context (looking East across 2 bollards)
                cam.fieldOfView = 55f;
                cam.transform.position = new Vector3(4.0f, 1.85f, -40.5f);
                cam.transform.LookAt(new Vector3(13.0f, 1.45f, -39.9f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "09_monument_villarreal_corner_context.png"));

                // 10. Top-down nadir alignment check (matching user drone screenshot)
                cam.fieldOfView = 56f;
                cam.transform.position = new Vector3(11.5f, 22.0f, -40.0f);
                cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "10_se_corner_topdown_alignment.png"));

                // 11. Portrait close-up of seated statue (SW gaze, raised right arm, pointing index finger & open glasses)
                if (mon != null)
                {
                    cam.fieldOfView = 36f;
                    Vector3 sPos = mon.transform.TransformPoint(new Vector3(0.64f, 0.88f, 0.40f));
                    cam.transform.position = mon.transform.TransformPoint(new Vector3(0.32f, 1.05f, 2.25f));
                    cam.transform.LookAt(sPos);
                    RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "11_monument_villarreal_statue_closeup.png"));
                }

                // 12. Side alignment check looking straight South along X=12.00 (matching user screenshot)
                cam.fieldOfView = 52f;
                cam.transform.position = new Vector3(12.2f, 1.50f, -35.2f);
                cam.transform.LookAt(new Vector3(12.0f, 1.45f, -45.0f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "12_monument_side_alignment_check.png"));

                // 13. NE Azucenas accessible ramp close-up (matching user bug report screenshot)
                cam.fieldOfView = 50f;
                cam.transform.position = new Vector3(12.2f, 1.50f, -33.2f);
                cam.transform.LookAt(new Vector3(10.3f, 0.10f, -30.8f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "13_ne_azucenas_ramp_closeup.png"));

                // 14. Chihuas entrance pasillo interior view (matching user screenshot 1)
                cam.fieldOfView = 62f;
                cam.transform.position = new Vector3(-14.30f, 1.55f, -17.75f);
                cam.transform.LookAt(new Vector3(-11.80f, 1.38f, -18.00f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "14_chihuas_pasillo_fix.png"));

                // 15. SW corner 788 Av. Juárez (chamfered arch entrance, bollards, big tree & truncated curb)
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(0.5f, 2.25f, -33.2f);
                cam.transform.LookAt(new Vector3(-16.5f, 2.35f, -44.5f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "15_sw_788_juarez_corner.png"));

                // 16. 171 Azucenas curb termination + drop ramp + big tree close-up
                cam.fieldOfView = 62f;
                cam.transform.position = new Vector3(-28.8f, 2.15f, -34.2f);
                cam.transform.LookAt(new Vector3(-23.2f, 1.45f, -39.2f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "16_sw_171_azucenas_curb_end.png"));

                // 17. 175 Azucenas looking East down single-lane street
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(-42.0f, 2.25f, -34.5f);
                cam.transform.LookAt(new Vector3(-16.0f, 2.10f, -39.0f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "17_sw_175_azucenas_east.png"));

                // 18. 200 Azucenas bare steel awning skeleton + white double door + young tree
                cam.fieldOfView = 60f;
                cam.transform.position = new Vector3(-48.5f, 2.10f, -34.8f);
                cam.transform.LookAt(new Vector3(-46.8f, 2.00f, -43.5f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "18_sw_200_azucenas_bare_awning.png"));

                // 19. 413 C. Ignacio Mariscal NW corner (plain white West wall, flush plaza & Mariscal curb ramp)
                cam.fieldOfView = 62f;
                cam.transform.position = new Vector3(-63.5f, 2.35f, -33.8f);
                cam.transform.LookAt(new Vector3(-49.5f, 2.25f, -45.5f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "19_sw_413_mariscal_nw.png"));

                // 20. SW aerial drone view showing full Manzana SW north building, flush/raised transition & 3 trees
                cam.fieldOfView = 55f;
                cam.transform.position = new Vector3(-32.0f, 44.0f, -26.0f);
                cam.transform.LookAt(new Vector3(-32.0f, 0.5f, -46.0f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "20_sw_aerial_overview.png"));

                // 21. Top-down shot of uniform light-gray SW East sidewalk, chamfer paver triangle, blue ramps & Av. Juárez crosswalks
                cam.fieldOfView = 58f;
                cam.transform.position = new Vector3(-4.0f, 28.0f, -38.5f);
                cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "21_sw_sidewalk_topdown_uniform_and_triangle.png"));

                // 22. Low close-up of Azucenas_West_SW_Ramp cheeks & blue surface (zero flickering check)
                cam.fieldOfView = 52f;
                cam.transform.position = new Vector3(-5.0f, 1.55f, -35.0f);
                cam.transform.LookAt(new Vector3(-7.7f, 0.14f, -37.5f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "22_west_sw_ramp_cheek_closeup.png"));

                // 23. Street-level shot of North Av. Juárez E↔W crossing (NW↔NE ramps + zebra + trimmed lane lines)
                cam.fieldOfView = 62f;
                cam.transform.position = new Vector3(2.1f, 3.2f, -33.2f);
                cam.transform.LookAt(new Vector3(2.1f, 0.15f, -26.8f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "23_avjuarez_north_crossing_ew.png"));

                // 24. Street-level shot of South Av. Juárez E↔W crossing (SW↔SE ramps + zebra + trimmed lane lines)
                cam.fieldOfView = 62f;
                cam.transform.position = new Vector3(2.1f, 3.2f, -35.2f);
                cam.transform.LookAt(new Vector3(2.1f, 0.15f, -41.6f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "24_avjuarez_south_crossing_ew.png"));

                // 25. NW corner South wall close-up matching user screenshot (zero wall/soffit/zocalo flickering check)
                cam.fieldOfView = 52f;
                cam.transform.position = new Vector3(-11.4f, 1.85f, -33.2f);
                cam.transform.LookAt(new Vector3(-12.3f, 1.95f, -29.2f));
                RenderToFile(cam, 1600, 900, Path.Combine(VerifyShotsDir, "25_nw_corner_wall_no_flicker.png"));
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

        private static void BuildSlopedQuadRamp(string name, Transform parent,
            Vector2 highA, Vector2 highB, Vector2 lowB, Vector2 lowA,
            float highY, float lowY, float botY, Material mat)
        {
            var verts = new List<Vector3>
            {
                new Vector3(highA.x, highY, highA.y),
                new Vector3(highB.x, highY, highB.y),
                new Vector3(lowB.x, lowY, lowB.y),
                new Vector3(lowA.x, lowY, lowA.y),
                new Vector3(highA.x, botY, highA.y),
                new Vector3(highB.x, botY, highB.y),
                new Vector3(lowB.x, botY, lowB.y),
                new Vector3(lowA.x, botY, lowA.y)
            };
            var uvs = new List<Vector2>();
            for (int i = 0; i < verts.Count; i++) uvs.Add(new Vector2(verts[i].x * 0.25f, verts[i].z * 0.25f));
            var tris = new List<int>();
            Vector3 nTop = Vector3.Cross(verts[1] - verts[0], verts[2] - verts[0]);
            if (nTop.y >= 0f) { tris.AddRange(new[] { 0, 1, 2, 0, 2, 3 }); }
            else { tris.AddRange(new[] { 0, 2, 1, 0, 3, 2 }); }
            // Side skirts (double-sided safe)
            int[][] edges = { new[] { 0, 1 }, new[] { 1, 2 }, new[] { 2, 3 }, new[] { 3, 0 } };
            foreach (var e in edges)
            {
                int a = e[0], b = e[1];
                tris.AddRange(new[] { a, b, b + 4, a, b + 4, a + 4 });
                tris.AddRange(new[] { a, b + 4, b, a, a + 4, b + 4 });
            }
            Mesh m = new Mesh { name = $"{name}_Mesh" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            go.AddComponent<MeshCollider>().sharedMesh = m;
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

        private static void ApplyMatteNoGrazingRim(Material m)
        {
            if (m == null) return;
            m.SetFloat("_Metallic", 0.0f);
            m.SetFloat("_Smoothness", 0.04f);
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0.0f);
            if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0.0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(m);
        }
    }
}
