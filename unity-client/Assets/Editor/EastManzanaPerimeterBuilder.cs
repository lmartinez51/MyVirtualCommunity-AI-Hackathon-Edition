using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent builder for Phases 1 & 2 of the Manzana Este (East Block) reconstruction:
    /// - Phase 1 (Av. Benito Juarez x Calle Azucenas SW corner):
    ///   * Eliminates the triangular asphalt void between Road_AvenidaJuarez, Roadway_Calle_Azucenas_East,
    ///     and the corner curb by tying the Bezier corner curve directly to OSM net.azNorthEdge.
    ///   * Removes the 5 conflicting overlapping sidewalk slabs (Y=0.196m / 0.200m / 0.205m) and the
    ///     truncated curb + fake transverse interior curb at X=12.00m.
    ///   * Builds a recessed accessible pedestrian curb ramp (vado peatonal) with yellow ADA/NOM tactile
    ///     warning pavers aligned directly with the Calle Azucenas East crosswalk.
    /// - Phase 2 (Unified East Manzana Perimeter, Gardenias NE Curb & Pico Este Island P8):
    ///   * Restores the missing continuous south curb along Calle Gardenias East from Ramp_Corner_SE
    ///     (X=10.70m, Z=25.40m) to the East apex and eliminates the V-notch at X=24..25m.
    ///   * Replaces fragmented slabs and 63m of fake interior curbs with a single manifold C-shaped
    ///     sidewalk prism at exact TopY=0.200m and continuous street-facing curbs.
    ///   * Shapes the authentic open triangular Pico Este concrete island (P8, X=73..85m) with rounded
    ///     yellow safety nose curb, protective bollards, and a cleanly demarcated Phase 3 buildable pad
    ///     (X=24..73m) while preserving 100% of the 5 West storefronts, NPCs, Digital Arch, and Sewers.
    /// </summary>
    public static class EastManzanaPerimeterBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string RootName = "East_Manzana_Perimeter_Root";
        private const string ArtifactDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\renders_manzana_este_p12";

        // Unified vertical elevation standards (0 Z-fighting, 0 step against Sidewalk_East & Curb_East)
        private const float RoadBotY = -0.10f;
        private const float RoadTopY = 0.000f;
        private const float AzucenasRoadTopY = -0.0015f; // matches Roadway_Calle_Azucenas_East (strictly under Av. Juarez Y=0.000)
        private const float SidewalkBotY = -0.06f;
        private const float SidewalkTopY = 0.200f;
        private const float CurbTopY = 0.200f;
        private const float BuildablePadTopY = 0.204f;

        // Corridor & corner parameters
        private const float JuarezEastCurbFaceX = 6.80f;
        private const float CurbWidth = 0.20f;
        private const float SidewalkEastInnerX = 7.00f;
        private const float WestBuildingFrontX = 12.00f;
        private const float WestBuildingBackX = 24.00f;
        private const float WestBuildingSouthZ = -26.80f;
        private const float WestBuildingNorthZ = 22.00f;
        private const float GardeniasRampEastX = 10.70f;
        private const float GardeniasRampLipZ = 25.40f;

        // SW Corner Fillet & Accessible Ramp (homologated with Calle Gardenias & West Azucenas)
        private const float SwFilletRadius = 2.60f;      // X=6.80 -> X=9.40
        private const float RampClearWestX = 9.90f;      // 2.20m clear ramp width (aligned with crosswalk X=10.1..12.1)
        private const float RampClearEastX = 12.10f;
        private const float RampWingWidth = 0.30f;       // Outer mouth X=9.60..12.40
        private const float RampSlopeDepth = 1.35f;      // Leaves ~0.83m flat landing before DentalBlock Z=-26.80m

        // Phase 2 Pico Este Island (P8) & Phase 3 Buildable Lot boundary
        private const float Phase3EastCapX = 71.10f;     // Matches P7 blunted East nose exactly (0 stray pad poking onto P8 island!)
        private const float PicoYellowNoseSplitX = 80.50f;
        private const float AzucenasSidewalkInset = 2.35f;  // Matches real satellite 2.38m south sidewalk
        private const float GardeniasSidewalkInset = 2.60f; // Matches real diagonal sidewalk along Gardenias

        [MenuItem("MyVirtualCommunity/Rebuild East Manzana Perimeter (Phases 1-2)")]
        public static void RebuildAndSave()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[EastManzanaPerimeterBuilder] Failed to open scene: {ScenePath}");
                return;
            }

            BuildInOpenScene();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[EastManzanaPerimeterBuilder] Rebuilt and saved Phases 1-2 cleanly to BorderCorridorScene.unity.");
        }

        [MenuItem("MyVirtualCommunity/Rebuild, Verify & Capture East Manzana (Phases 1-2)")]
        public static void RebuildVerifyAndCapture()
        {
            RebuildAndSave();
            bool ok = VerifyInOpenScene();
            CapturePhase1And2VerificationScreenshots();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        public static void VerifyOnlyBatch()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[EastManzanaPerimeterBuilder] Failed to open scene: {ScenePath}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            bool ok = VerifyInOpenScene();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        /// <summary>
        /// Safe, idempotent Phases 1-2 rebuild inside an already-open BorderCorridorScene (does not save).
        /// </summary>
        public static void BuildInOpenScene()
        {
            CleanupLegacyAndPreviousObjects();

            // Load existing project materials so visual style matches Av. Juarez & Calle Gardenias seamlessly
            Material asphaltMat = LoadOrFallbackMat("Assets/Settings/AsphaltMaterial.mat", new Color(0.18f, 0.18f, 0.20f), 0.12f);
            Material concreteMat = LoadOrFallbackMat("Assets/Settings/ConcreteMaterial.mat", new Color(0.68f, 0.67f, 0.64f), 0.10f);
            Material curbMat = LoadOrFallbackMat("Assets/Settings/CurbMaterial.mat", new Color(0.82f, 0.80f, 0.78f), 0.10f);
            Material yellowSafetyMat = LoadOrFallbackMat("Assets/Settings/YellowSafetyCurb.mat", new Color(0.95f, 0.78f, 0.10f), 0.30f);
            Material whiteStripeMat = LoadOrFallbackMat("Assets/Settings/WhiteStripeMaterial.mat", new Color(0.95f, 0.95f, 0.95f), 0.15f);
            Material yellowStripeMat = LoadOrFallbackMat("Assets/Settings/West_YellowStripe.mat", new Color(0.95f, 0.76f, 0.08f), 0.05f);
            Material urbanLotMat = LoadOrFallbackMat("Assets/Settings/West_UrbanLotSurface.mat", new Color(0.36f, 0.35f, 0.34f), 0.05f);
            Material lotBorderMat = LoadOrFallbackMat("Assets/Settings/West_LotDemarcationBorder.mat", new Color(0.52f, 0.51f, 0.49f), 0.08f);
            Material bollardBlackMat = LoadOrFallbackMat("Assets/Settings/West_Azucenas_BollardBlack.mat", new Color(0.08f, 0.09f, 0.10f), 0.35f);
            Material bollardSilverMat = LoadOrFallbackMat("Assets/Settings/West_Azucenas_BollardSilver.mat", new Color(0.88f, 0.90f, 0.92f), 0.65f);
            Material lampPoleMat = LoadOrFallbackMat("Assets/Settings/BridgeSteel.mat", new Color(0.35f, 0.38f, 0.40f), 0.45f);

            // Fetch bit-identical OSM road edges from WestTriangleAndAbasoloBuilder
            WestTriangleAndAbasoloBuilder.GetEastManzanaOsmEdges(
                out List<Vector2> gardSouthEdge,
                out List<Vector2> azNorthEdge,
                out List<Vector2> _,
                out List<Vector2> _);

            Transform envParent = GameObject.Find("Environment")?.transform;
            GameObject root = new GameObject(RootName);
            if (envParent != null) root.transform.SetParent(envParent);
            root.transform.position = Vector3.zero;

            // =========================================================================
            // 1. EXACT GEOMETRY OF SW CORNER (AV. BENITO JUAREZ x CALLE AZUCENAS)
            // =========================================================================
            float xArcEnd = JuarezEastCurbFaceX + SwFilletRadius; // 9.40f
            Vector2 pArcEnd = EvalPolyAtX(azNorthEdge, xArcEnd, out Vector2 azTanAtArcEnd);
            float zArcStart = pArcEnd.y + SwFilletRadius; // ~ -26.571f

            // Trim Sidewalk_East and Curb_East cleanly to exact zArcStart (TopY = 0.200m)
            TrimEastCorridorSidewalkAndCurb(zArcStart);

            // Smooth cubic Bezier quarter-arc tangent to Av. Juarez (0,-1) and azNorthEdge (azTanAtArcEnd)
            List<Vector2> swArc = SampleBezierChain(
                new Vector2(JuarezEastCurbFaceX, zArcStart), Vector2.down,
                pArcEnd, azTanAtArcEnd,
                0.5523f * SwFilletRadius, 20);

            // Accessible Ramp mouth points evaluated directly ON azNorthEdge (zero angular mismatch!)
            float xWingW = RampClearWestX - RampWingWidth; // 9.60f
            float xWingE = RampClearEastX + RampWingWidth; // 12.40f
            Vector2 pWingW = EvalPolyAtX(azNorthEdge, xWingW, out Vector2 tanW);
            Vector2 pRampW = EvalPolyAtX(azNorthEdge, RampClearWestX, out _);
            Vector2 pRampE = EvalPolyAtX(azNorthEdge, RampClearEastX, out _);
            Vector2 pWingE = EvalPolyAtX(azNorthEdge, xWingE, out Vector2 tanE);

            Vector2 rampTan = (pWingE - pWingW).normalized;
            Vector2 rampInNorm = new Vector2(-rampTan.y, rampTan.x); // points Northward (+Z) into sidewalk

            Vector2 inWingW = pWingW + rampInNorm * CurbWidth;
            Vector2 inRampW = pRampW + rampInNorm * CurbWidth;
            Vector2 inRampE = pRampE + rampInNorm * CurbWidth;
            Vector2 inWingE = pWingE + rampInNorm * CurbWidth;
            Vector2 backRampW = inRampW + rampInNorm * RampSlopeDepth;
            Vector2 backRampE = inRampE + rampInNorm * RampSlopeDepth;

            // =========================================================================
            // 2. EXACT EAST APEX ("PICO ESTE") & STREET-EDGE CHAINS
            // =========================================================================
            bool hasNose = FindPolylinePolylineIntersection(gardSouthEdge, azNorthEdge, 14, 0,
                out Vector2 nosePt, out int gCut, out int aCut);
            int gLim = hasNose ? gCut : gardSouthEdge.Count - 1;
            int aLim = hasNose ? aCut : azNorthEdge.Count - 1;

            // Build Gardenias south street edge starting flush at Ramp_Corner_SE east edge (10.70, 25.40)
            List<Vector2> gardFull = new List<Vector2>();
            gardFull.Add(new Vector2(GardeniasRampEastX, GardeniasRampLipZ));
            Vector2 gStartJoin = EvalPolyAtX(gardSouthEdge, 11.60f, out _);
            gardFull.Add(gStartJoin);

            Vector2 gTipPt = gStartJoin;
            Vector2 aTipPt = azNorthEdge[aLim];
            int aTipIdx = Mathf.Max(0, aLim - 1);
            for (int i = 0; i <= gLim; i++)
            {
                Vector2 p = gardSouthEdge[i];
                if (p.x <= 11.75f) continue;
                float d = MinDistToPoly(p, azNorthEdge, 0, aLim, out int mIdx, out Vector2 q);
                if (d < 1.85f && p.x > 65.0f) break;
                gardFull.Add(p);
                gTipPt = p;
                aTipIdx = mIdx;
                aTipPt = q;
            }

            // Smooth rounded Pico Este curb nose arc (tangent to Gardenias south edge -> tangent to reversed Azucenas north edge)
            Vector2 gTipTan = (gardFull[gardFull.Count - 1] - gardFull[gardFull.Count - 2]).normalized;
            Vector2 aTipTanRev = (azNorthEdge[Mathf.Max(0, aTipIdx)] - azNorthEdge[Mathf.Min(azNorthEdge.Count - 1, aTipIdx + 1)]).normalized;
            float noseHandle = Mathf.Clamp(Vector2.Distance(gTipPt, aTipPt) * 0.58f, 0.45f, 1.35f);
            List<Vector2> picoNoseArc = SampleBezierChain(gTipPt, gTipTan, aTipPt, aTipTanRev, noseHandle, 10);

            // Build Azucenas north street edge from aTipPt Westward to pWingE (X=12.40)
            List<Vector2> azFullW = new List<Vector2>();
            azFullW.Add(aTipPt);
            for (int j = aTipIdx; j >= 0; j--)
            {
                Vector2 p = azNorthEdge[j];
                if (p.x > xWingE + 0.15f && Vector2.Distance(p, azFullW[azFullW.Count - 1]) > 0.08f)
                {
                    azFullW.Add(p);
                }
            }
            azFullW.Add(pWingE);

            // =========================================================================
            // 3. PHASE 1 & 2: SUB-SURFACE SAFETY SLAB & ZERO-HOLE ASPHALT APRONS
            // =========================================================================
            BuildSubsurfaceSafetySlabs(root.transform, asphaltMat);
            BuildZeroHoleAsphaltAprons(root.transform, swArc, pWingE, rampInNorm, azNorthEdge, gardFull, picoNoseArc, nosePt, hasNose, asphaltMat);

            // =========================================================================
            // 4. PHASE 1: ACCESSIBLE PEDESTRIAN RAMP WITH YELLOW TACTILE PAVERS
            // =========================================================================
            BuildAccessibleRamp(root.transform, pWingW, pRampW, pRampE, pWingE,
                inWingW, inRampW, inRampE, inWingE, backRampW, backRampE,
                rampInNorm, concreteMat, curbMat, yellowSafetyMat);

            // =========================================================================
            // 5. PHASE 1 & 2: CONTINUOUS STREET-FACING CURBS (0 FAKE INTERIOR CURBS)
            // =========================================================================
            // 5A. SW Corner Curb Chain: (6.80, zArcStart) -> swArc -> pWingW
            List<Vector2> swCurbOuter = new List<Vector2>(swArc);
            if (Vector2.Distance(swCurbOuter[swCurbOuter.Count - 1], pWingW) > 0.02f)
                swCurbOuter.Add(pWingW);
            List<Vector2> swCurbInner = OffsetOpenChainLeft(swCurbOuter, CurbWidth);
            // Pin start & end inner points cleanly to Sidewalk_East (7.00, zArcStart) and ramp inWingW
            swCurbInner[0] = new Vector2(SidewalkEastInnerX, zArcStart);
            swCurbInner[swCurbInner.Count - 1] = inWingW;
            BuildQuadStripPrism("EastManzana_Curb_SW_CornerArc", root.transform,
                swCurbOuter, swCurbInner, SidewalkBotY, CurbTopY, curbMat, addCollider: true);

            // 5B. Full East perimeter street chain from Gardenias Ramp_Corner_SE (10.70, 25.40) -> Pico Este -> Azucenas Ramp pWingE (12.40)
            List<Vector2> eastOuterAll = new List<Vector2>();
            AppendDeduplicated(eastOuterAll, gardFull);
            AppendDeduplicated(eastOuterAll, picoNoseArc);
            AppendDeduplicated(eastOuterAll, azFullW);

            // Moving clockwise along eastOuterAll (East along Gardenias -> South around Pico -> West along Azucenas),
            // interior of Manzana Este is strictly to the RIGHT!
            List<Vector2> eastInnerAll = OffsetOpenChainRight(eastOuterAll, CurbWidth);
            // Pin exact start (10.70, 25.20) and exact end (inWingE) for watertight zero-gap junctions
            eastInnerAll[0] = new Vector2(GardeniasRampEastX, GardeniasRampLipZ - CurbWidth);
            eastInnerAll[eastInnerAll.Count - 1] = inWingE;

            // Split cleanly into 3 non-overlapping visual curb segments:
            //   (i) Calle Gardenias NE curb (curbMat) from X=10.70 -> X=PicoYellowNoseSplitX
            //   (ii) Pico Este rounded safety nose curb (yellowSafetyMat) wrapping the tip X >= PicoYellowNoseSplitX
            //   (iii) Calle Azucenas North curb (curbMat) from X=PicoYellowNoseSplitX -> pWingE (X=12.40)
            int splitGardIdx = FindFirstIndexPastX(eastOuterAll, 0, gardFull.Count, PicoYellowNoseSplitX);
            int splitAzIdx = FindFirstIndexBelowX(eastOuterAll, gardFull.Count + picoNoseArc.Count - 2, eastOuterAll.Count - 1, PicoYellowNoseSplitX);

            if (splitGardIdx > 1 && splitAzIdx > splitGardIdx && splitAzIdx < eastOuterAll.Count - 1)
            {
                BuildQuadStripPrism("EastManzana_Curb_Gardenias_NE", root.transform,
                    eastOuterAll.GetRange(0, splitGardIdx + 1),
                    eastInnerAll.GetRange(0, splitGardIdx + 1),
                    SidewalkBotY, CurbTopY, curbMat, addCollider: true);

                BuildQuadStripPrism("EastManzana_Curb_PicoEste_YellowNose", root.transform,
                    eastOuterAll.GetRange(splitGardIdx, splitAzIdx - splitGardIdx + 1),
                    eastInnerAll.GetRange(splitGardIdx, splitAzIdx - splitGardIdx + 1),
                    SidewalkBotY, CurbTopY, yellowSafetyMat, addCollider: true);

                BuildQuadStripPrism("EastManzana_Curb_Azucenas_North", root.transform,
                    eastOuterAll.GetRange(splitAzIdx, eastOuterAll.Count - splitAzIdx),
                    eastInnerAll.GetRange(splitAzIdx, eastInnerAll.Count - splitAzIdx),
                    SidewalkBotY, CurbTopY, curbMat, addCollider: true);
            }
            else
            {
                BuildQuadStripPrism("EastManzana_Curb_Perimeter_Continuous", root.transform,
                    eastOuterAll, eastInnerAll, SidewalkBotY, CurbTopY, curbMat, addCollider: true);
            }

            // =========================================================================
            // 6. PHASE 1 & 2: SINGLE UNIFIED C-SHAPED MANIFOLD SIDEWALK (TopY = 0.200m)
            // =========================================================================
            // Traces strictly outside the 5 preserved West buildings (X=12..24, Z=-26.80..+22.00)
            // and abuts Sidewalk_East (Z=zArcStart) and Corner_SE_RampBackInfill (X=10.70) with 0 overlap!
            List<Vector2> unifiedSwPoly = new List<Vector2>();
            // Start at Sidewalk_East south seam (7.00, zArcStart) -> wrap behind existing West block
            unifiedSwPoly.Add(new Vector2(SidewalkEastInnerX, zArcStart));
            unifiedSwPoly.Add(new Vector2(WestBuildingFrontX, zArcStart));
            unifiedSwPoly.Add(new Vector2(WestBuildingFrontX, WestBuildingSouthZ));
            unifiedSwPoly.Add(new Vector2(WestBuildingBackX, WestBuildingSouthZ));
            unifiedSwPoly.Add(new Vector2(WestBuildingBackX, WestBuildingNorthZ));
            unifiedSwPoly.Add(new Vector2(GardeniasRampEastX, WestBuildingNorthZ));
            // Follow inner curb from Gardenias Ramp_Corner_SE (10.70, 25.20) -> Pico Este -> Azucenas Ramp inWingE
            for (int i = 0; i < eastInnerAll.Count; i++)
            {
                AddPointIfDistinct(unifiedSwPoly, eastInnerAll[i]);
            }
            // Cut cleanly around accessible ramp pocket (backRampE -> backRampW -> inWingW)
            AddPointIfDistinct(unifiedSwPoly, backRampE);
            AddPointIfDistinct(unifiedSwPoly, backRampW);
            AddPointIfDistinct(unifiedSwPoly, inWingW);
            // Follow SW corner inner arc back to (7.00, zArcStart)
            for (int i = swCurbInner.Count - 2; i >= 1; i--)
            {
                AddPointIfDistinct(unifiedSwPoly, swCurbInner[i]);
            }

            CreateFlatPrism("EastManzana_UnifiedSidewalk", root.transform, unifiedSwPoly, SidewalkBotY, SidewalkTopY, concreteMat, addCollider: true);

            // =========================================================================
            // 7. PHASE 2: DEMARCATED PHASE 3 BUILDABLE PAD (X=24..73m) & PICO ESTE P8
            // =========================================================================
            BuildDemarcatedPhase3Pad(root.transform, gardFull, azFullW, urbanLotMat, lotBorderMat);
            BuildCornerAndPicoFurniture(root.transform, swCurbInner, picoNoseArc, gardFull, azFullW, bollardBlackMat, bollardSilverMat, lampPoleMat);

            // =========================================================================
            // 8. REFRESH EAST STREET MARKINGS (ALIGNING AZUCENAS CROSSWALK TO NEW RAMP)
            // =========================================================================
            WestTriangleAndAbasoloBuilder.RefreshEastOsmMarkingsInOpenScene(whiteStripeMat, yellowStripeMat);

            Debug.Log($"[EastManzanaPerimeterBuilder] Built unified Phases 1-2 East Manzana perimeter (zArcStart={zArcStart:F3}, rampX=[{RampClearWestX:F2},{RampClearEastX:F2}], picoTipX={picoNoseArc[picoNoseArc.Count / 2].x:F2}).");
        }

        /// <summary>
        /// Exposes the exact inset Gardenias (NE) and Azucenas (S) building-line polylines
        /// used to generate EastManzana_Phase3_BuildablePad so Phase 3 buildings fit with 0mm overhang.
        /// </summary>
        internal static void GetPhase3BuildableGuides(
            out List<Vector2> gardBuildableEdge,
            out List<Vector2> azBuildableEdge,
            out float westBackX,
            out float southWallZ,
            out float northWallZ,
            out float eastCapX)
        {
            WestTriangleAndAbasoloBuilder.GetEastManzanaOsmEdges(
                out List<Vector2> gardSouthEdge,
                out List<Vector2> azNorthEdge,
                out List<Vector2> _,
                out List<Vector2> _);

            bool hasNose = FindPolylinePolylineIntersection(gardSouthEdge, azNorthEdge, 14, 0,
                out _, out int gCut, out int aCut);
            int gLim = hasNose ? gCut : gardSouthEdge.Count - 1;
            int aLim = hasNose ? aCut : azNorthEdge.Count - 1;

            List<Vector2> gardFull = new List<Vector2> { new Vector2(GardeniasRampEastX, GardeniasRampLipZ) };
            gardFull.Add(EvalPolyAtX(gardSouthEdge, 11.60f, out _));
            int aTipIdx = Mathf.Max(0, aLim - 1);
            Vector2 aTipPt = azNorthEdge[aLim];
            for (int i = 0; i <= gLim; i++)
            {
                Vector2 p = gardSouthEdge[i];
                if (p.x <= 11.75f) continue;
                float d = MinDistToPoly(p, azNorthEdge, 0, aLim, out int mIdx, out Vector2 q);
                if (d < 1.85f && p.x > 65.0f) break;
                gardFull.Add(p);
                aTipIdx = mIdx;
                aTipPt = q;
            }

            List<Vector2> azFullW = new List<Vector2> { aTipPt };
            for (int j = aTipIdx; j >= 0; j--)
            {
                Vector2 p = azNorthEdge[j];
                if (p.x > 12.55f && Vector2.Distance(p, azFullW[azFullW.Count - 1]) > 0.08f)
                    azFullW.Add(p);
            }

            // Extra 0.14m margin inside the lot demarcation border so buildings sit cleanly inside the pad
            gardBuildableEdge = OffsetOpenChainRight(gardFull, GardeniasSidewalkInset + 0.14f);
            azBuildableEdge = OffsetOpenChainRight(azFullW, AzucenasSidewalkInset + 0.14f);
            westBackX = WestBuildingBackX;
            southWallZ = WestBuildingSouthZ + 0.14f;
            northWallZ = WestBuildingNorthZ - 0.14f;
            eastCapX = Phase3EastCapX;
        }

        // =========================================================================
        // CLEANUP & CORRIDOR TRIM
        // =========================================================================

        private static void CleanupLegacyAndPreviousObjects()
        {
            HashSet<string> killNames = new HashSet<string>
            {
                RootName,
                // Legacy broken SW corner objects & conflicting Y=0.196m patches
                "Roadway_Azucenas_Juarez_NW_Apron",
                "Azucenas_NW_Corner_Curb",
                "Azucenas_NW_Corner_Sidewalk",
                "Sidewalk_East_Azucenas_CornerInfill",
                "Sidewalk_East_CornerConnector_West",
                // Legacy empty irregular Manzana with 63m of fake interior curbs
                "East_AzucenasManzana_Root",
                "EastManzana_Irregular_SidewalkConcrete",
                "EastManzana_Irregular_DelimitedLotPad",
                "EastManzana_Irregular_PerimeterCurb",
                // Legacy Gardenias south sidewalk prism (replaced seamlessly by EastManzana_UnifiedSidewalk)
                // and disabled orphaned legacy Gardenias stubs
                "Sidewalk_Gardenias_East_South_Building",
                "Roadway_Gardenias_East",
                "Sidewalk_Gardenias_East_South_Extension",
                "Curb_Gardenias_East_South",
                "Curb_Gardenias_East_North",
                "Sidewalk_Gardenias_East_North"
            };

            int destroyed = 0;
            Transform[] all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Transform tr in all)
            {
                if (tr != null && tr.gameObject.scene.IsValid() && killNames.Contains(tr.name))
                {
                    UnityEngine.Object.DestroyImmediate(tr.gameObject);
                    destroyed++;
                }
            }
            Debug.Log($"[EastManzanaPerimeterBuilder] Removed {destroyed} previous/legacy East Manzana perimeter objects.");
        }

        private static void TrimEastCorridorSidewalkAndCurb(float zArcStart)
        {
            GameObject swEast = GameObject.Find("Sidewalk_East");
            if (swEast != null)
            {
                float swLen = WestBuildingNorthZ - zArcStart;
                swEast.transform.position = new Vector3(9.50f, SidewalkTopY * 0.5f, 0.5f * (WestBuildingNorthZ + zArcStart));
                swEast.transform.localScale = new Vector3(5.00f, SidewalkTopY, swLen);
            }

            GameObject curbEast = GameObject.Find("Curb_East");
            if (curbEast != null)
            {
                const float curbNorthZ = 24.00f; // meets Corner_SE arc at (6.90, 24.00)
                float curbLen = curbNorthZ - zArcStart;
                curbEast.transform.position = new Vector3(JuarezEastCurbFaceX + CurbWidth * 0.5f, CurbTopY * 0.5f, 0.5f * (curbNorthZ + zArcStart));
                curbEast.transform.localScale = new Vector3(CurbWidth, CurbTopY, curbLen);
            }
        }

        // =========================================================================
        // PHASE 1: SUB-SURFACE SAFETY & ZERO-HOLE ASPHALT APRONS
        // =========================================================================

        private static void BuildSubsurfaceSafetySlabs(Transform parent, Material asphaltMat)
        {
            // Invisible continuous collision safety net strictly above UndergroundSewerBuilder ArchCrownY (-0.60m)
            GameObject safetyGo = CreateBox("EastManzana_SubsurfaceSafetySlab", parent,
                new Vector3(47.50f, -0.19f, -3.50f), new Vector3(85.00f, 0.22f, 61.00f), asphaltMat, keepCollider: true);
            if (safetyGo.TryGetComponent<MeshRenderer>(out MeshRenderer mr))
            {
                mr.enabled = false;
            }

            // Visible dark asphalt sub-base under the SW Av. Juarez x Azucenas intersection apron (TopY = -0.045m)
            // Guarantees zero void flicker even at extreme oblique grazing angles beneath curbs.
            CreateBox("EastManzana_SW_AsphaltSubbase", parent,
                new Vector3(15.50f, -0.165f, -30.50f), new Vector3(19.00f, 0.24f, 11.00f), asphaltMat, keepCollider: false);
        }

        private static void BuildZeroHoleAsphaltAprons(Transform parent, List<Vector2> swArc, Vector2 pWingE,
            Vector2 rampInNorm, List<Vector2> azNorthEdge, List<Vector2> gardFull,
            List<Vector2> picoNoseArc, Vector2 nosePt, bool hasNose, Material asphaltMat)
        {
            // 1. Continuous SW Corner & Ramp Approach Asphalt Apron:
            //    Starts at X=6.55m (0.45m inside Road_AvenidaJuarez) and follows the exact swArc + azNorthEdge
            //    tucked 0.08m UNDER the curb face all the way past the accessible ramp to X=13.40m.
            float zStart = swArc[0].y;
            List<Vector2> apronPoly = new List<Vector2>();
            apronPoly.Add(new Vector2(6.55f, zStart + 0.12f));
            apronPoly.Add(new Vector2(JuarezEastCurbFaceX + 0.08f, zStart + 0.12f));

            List<Vector2> swArcTucked = OffsetOpenChainLeft(swArc, 0.08f);
            for (int i = 0; i < swArcTucked.Count; i++)
            {
                AddPointIfDistinct(apronPoly, swArcTucked[i]);
            }

            Vector2 pPastRamp = EvalPolyAtX(azNorthEdge, 13.40f, out Vector2 tanPast);
            Vector2 inPast = new Vector2(-tanPast.y, tanPast.x);
            AddPointIfDistinct(apronPoly, pWingE + rampInNorm * 0.08f);
            AddPointIfDistinct(apronPoly, pPastRamp + inPast * 0.08f);

            // Drop 1.40m south into Roadway_Calle_Azucenas_East so there is 100% continuous asphalt coverage
            AddPointIfDistinct(apronPoly, pPastRamp - inPast * 1.40f);
            AddPointIfDistinct(apronPoly, new Vector2(6.55f, pPastRamp.y - 1.40f));

            CreateFlatPrism("Roadway_Azucenas_Juarez_NE_Apron", parent, apronPoly, RoadBotY, AzucenasRoadTopY, asphaltMat, addCollider: true);

            // 2. Clean Gardenias South Curb Underfill Strip (X = 10.65..24.50m) bridging Ramp_Corner_SE lip
            //    to Roadway_Gardenias_East_Curved with zero seam under the restored Gardenias curb.
            List<Vector2> gardUnderPoly = new List<Vector2>();
            for (int i = 0; i < gardFull.Count; i++)
            {
                if (gardFull[i].x > 25.00f) break;
                gardUnderPoly.Add(gardFull[i] + new Vector2(0f, -0.10f)); // 10cm under curb
            }
            for (int i = gardFull.Count - 1; i >= 0; i--)
            {
                if (gardFull[i].x > 25.00f) continue;
                gardUnderPoly.Add(gardFull[i] + new Vector2(0f, 0.90f));  // 90cm into Gardenias roadway
            }
            if (gardUnderPoly.Count >= 4)
            {
                CreateFlatPrism("Roadway_Gardenias_SouthCurb_Underfill", parent, gardUnderPoly, RoadBotY, -0.0020f, asphaltMat, addCollider: false);
            }

            // 3. Pico Este Apex Asphalt Apron: fills the triangular road pocket immediately East of the
            //    rounded yellow nose curb up to the convergence of Calle Gardenias and Calle Azucenas
            //    so zero pale sand ground peeks out in front of the Pico Este nose!
            if (picoNoseArc != null && picoNoseArc.Count >= 3)
            {
                List<Vector2> noseTucked = OffsetOpenChainRight(picoNoseArc, 0.12f); // tucked 12cm inside yellow curb
                Vector2 tipApex = hasNose ? nosePt + new Vector2(1.40f, 0f) : picoNoseArc[picoNoseArc.Count / 2] + new Vector2(3.80f, 0f);
                Vector2 gBack = noseTucked[0] + new Vector2(-0.50f, 0.95f);
                Vector2 aBack = noseTucked[noseTucked.Count - 1] + new Vector2(-0.50f, -0.95f);

                List<Vector2> picoAsphalt = new List<Vector2>();
                picoAsphalt.Add(gBack);
                picoAsphalt.Add(tipApex);
                picoAsphalt.Add(aBack);
                for (int i = noseTucked.Count - 1; i >= 0; i--)
                {
                    AddPointIfDistinct(picoAsphalt, noseTucked[i]);
                }
                CreateFlatPrism("Roadway_PicoEste_ApexApron", parent, picoAsphalt, RoadBotY, -0.0020f, asphaltMat, addCollider: true);
            }
        }

        // =========================================================================
        // PHASE 1: ACCESSIBLE PEDESTRIAN RAMP (VADO PEATONAL CON TÁCTIL AMARILLO)
        // =========================================================================

        private static void BuildAccessibleRamp(Transform parent,
            Vector2 pWingW, Vector2 pRampW, Vector2 pRampE, Vector2 pWingE,
            Vector2 inWingW, Vector2 inRampW, Vector2 inRampE, Vector2 inWingE,
            Vector2 backRampW, Vector2 backRampE, Vector2 inNorm,
            Material concreteMat, Material curbMat, Material yellowTactileMat)
        {
            GameObject rampRoot = new GameObject("Ramp_Corner_Azucenas_East");
            rampRoot.transform.SetParent(parent);
            rampRoot.transform.position = Vector3.zero;

            const float yLip = RoadTopY + 0.015f; // 1.5cm flush ADA/NOM street lip

            // 1. Flush lowered street-edge curb lip across clear ramp mouth [pRampW..pRampE]
            List<Vector2> lipPoly = new List<Vector2> { pRampW, pRampE, inRampE, inRampW };
            CreateFlatPrism("Ramp_Azucenas_FlushLip", rampRoot.transform, lipPoly, SidewalkBotY, yLip, curbMat, addCollider: true);

            // 1B. Smoothly sloped curb-return transition wings along the 20cm curb band [pWingW..pRampW] & [pRampE..pWingE]
            //     so the full 20cm curb tapers cleanly down into the 1.5cm flush street lip with zero abrupt vertical notch!
            BuildCurbTaperWing("Ramp_Azucenas_CurbTaper_West", rampRoot.transform,
                pWingW, inWingW, pRampW, inRampW, SidewalkTopY, yLip, SidewalkBotY, curbMat);
            BuildCurbTaperWing("Ramp_Azucenas_CurbTaper_East", rampRoot.transform,
                pWingE, inWingE, pRampE, inRampE, SidewalkTopY, yLip, SidewalkBotY, curbMat);

            // 2. Solid 3D Manifold Sloped Concrete Ramp Deck + Flared Side Cheeks (with solid skirts to SidewalkBotY)
            GameObject deckGo = new GameObject("Ramp_Azucenas_SlopeDeck");
            deckGo.transform.SetParent(rampRoot.transform);
            MeshFilter mf = deckGo.AddComponent<MeshFilter>();
            MeshRenderer mr = deckGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = concreteMat;

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();

            void AddTri(Vector3 a, Vector3 b, Vector3 c)
            {
                // Enforce +Y upward / outward winding cleanly
                int idx = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                uvs.Add(new Vector2(a.x * 0.4f, a.z * 0.4f));
                uvs.Add(new Vector2(b.x * 0.4f, b.z * 0.4f));
                uvs.Add(new Vector2(c.x * 0.4f, c.z * 0.4f));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }

            void AddUpQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.y >= 0f) { AddTri(a, b, c); AddTri(a, c, d); }
                else { AddTri(a, c, b); AddTri(a, d, c); }
            }

            void AddUpTri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.y >= 0f) AddTri(a, b, c);
                else AddTri(a, c, b);
            }

            Vector3 vInRampW = new Vector3(inRampW.x, yLip, inRampW.y);
            Vector3 vInRampE = new Vector3(inRampE.x, yLip, inRampE.y);
            Vector3 vBackRampE = new Vector3(backRampE.x, SidewalkTopY, backRampE.y);
            Vector3 vBackRampW = new Vector3(backRampW.x, SidewalkTopY, backRampW.y);
            Vector3 vInWingWLow = new Vector3(inWingW.x, yLip, inWingW.y);
            Vector3 vInWingWHigh = new Vector3(inWingW.x, SidewalkTopY, inWingW.y);
            Vector3 vInWingELow = new Vector3(inWingE.x, yLip, inWingE.y);
            Vector3 vInWingEHigh = new Vector3(inWingE.x, SidewalkTopY, inWingE.y);

            // Main sloped walking deck
            AddUpQuad(vInRampW, vBackRampW, vBackRampE, vInRampE);

            // West & East flared concrete wings (smooth ramp cheek from street lip to sidewalk top!)
            AddUpTri(vInWingWLow, vInWingWHigh, vBackRampW);
            AddUpTri(vInWingWLow, vBackRampW, vInRampW);
            AddUpTri(vInRampE, vBackRampE, vInWingEHigh);
            AddUpTri(vInRampE, vInWingEHigh, vInWingELow);

            // Front vertical sealing triangles on the West & East curb-return edges (prevents any slit at curb transition)
            Vector3 vFrontBotW = new Vector3(inWingW.x, SidewalkBotY, inWingW.y);
            Vector3 vFrontBotE = new Vector3(inWingE.x, SidewalkBotY, inWingE.y);
            AddTri(vInWingWLow, vFrontBotW, vInWingWHigh);
            AddTri(vInWingWHigh, vFrontBotW, vInWingWLow); // double-safe seal facing street
            AddTri(vInWingELow, vInWingEHigh, vFrontBotE);
            AddTri(vInWingEHigh, vInWingELow, vFrontBotE);

            Mesh deckMesh = new Mesh { name = "Ramp_Azucenas_SlopeDeck_Mesh" };
            deckMesh.vertices = verts.ToArray();
            deckMesh.triangles = tris.ToArray();
            deckMesh.uv = uvs.ToArray();
            deckMesh.RecalculateNormals();
            deckMesh.RecalculateBounds();
            mf.sharedMesh = deckMesh;
            deckGo.AddComponent<MeshCollider>().sharedMesh = deckMesh;

            // 3. Yellow ADA/NOM Tactile Warning Paver Strip (homologated with Calle Gardenias Ramp_Corner_SE)
            //    0.50m deep along the lower half of the slope, recessed 0.04m from side flares, raised +6mm above deck
            float u0 = 0.06f / RampSlopeDepth;
            float u1 = 0.56f / RampSlopeDepth;
            Vector2 rampRightDir = (inRampE - inRampW).normalized;

            Vector2 t0W = Vector2.Lerp(inRampW, backRampW, u0) + rampRightDir * 0.04f;
            Vector2 t0E = Vector2.Lerp(inRampE, backRampE, u0) - rampRightDir * 0.04f;
            Vector2 t1E = Vector2.Lerp(inRampE, backRampE, u1) - rampRightDir * 0.04f;
            Vector2 t1W = Vector2.Lerp(inRampW, backRampW, u1) + rampRightDir * 0.04f;

            float yT0 = Mathf.Lerp(yLip, SidewalkTopY, u0);
            float yT1 = Mathf.Lerp(yLip, SidewalkTopY, u1);
            BuildSlopedSlab("Ramp_Azucenas_Tactile_Pavers", rampRoot.transform,
                t0W, t0E, t1E, t1W, yT0 + 0.001f, yT1 + 0.001f, 0.008f, yellowTactileMat);

            // Subtle tactile relief strips across the yellow warning pad for authentic street-level readability
            for (int r = 0; r < 5; r++)
            {
                float ru0 = Mathf.Lerp(u0 + 0.03f, u1 - 0.06f, r / 4.0f);
                float ru1 = ru0 + 0.025f;
                Vector2 rb0W = Vector2.Lerp(inRampW, backRampW, ru0) + rampRightDir * 0.08f;
                Vector2 rb0E = Vector2.Lerp(inRampE, backRampE, ru0) - rampRightDir * 0.08f;
                Vector2 rb1E = Vector2.Lerp(inRampE, backRampE, ru1) - rampRightDir * 0.08f;
                Vector2 rb1W = Vector2.Lerp(inRampW, backRampW, ru1) + rampRightDir * 0.08f;
                float ry0 = Mathf.Lerp(yLip, SidewalkTopY, ru0) + 0.009f;
                float ry1 = Mathf.Lerp(yLip, SidewalkTopY, ru1) + 0.009f;
                BuildSlopedSlab($"Ramp_Azucenas_TactileRib_{r}", rampRoot.transform,
                    rb0W, rb0E, rb1E, rb1W, ry0, ry1, 0.004f, yellowTactileMat);
            }
        }

        // =========================================================================
        // PHASE 2: DEMARCATED PHASE 3 BUILDABLE PAD & PICO ESTE URBAN FURNITURE
        // =========================================================================

        private static void BuildDemarcatedPhase3Pad(Transform parent, List<Vector2> gardFull, List<Vector2> azFullW,
            Material urbanLotMat, Material lotBorderMat)
        {
            // Inset 2.60m from Calle Gardenias south edge and 2.35m from Calle Azucenas north edge,
            // bounded on West at X=24.00m (rear of preserved West storefronts) and capped on East
            // at X=73.00m (preserving the authentic ~12m open triangular Pico Este concrete island P8!).
            List<Vector2> gardIn = OffsetOpenChainRight(gardFull, GardeniasSidewalkInset);
            List<Vector2> azIn = OffsetOpenChainRight(azFullW, AzucenasSidewalkInset); // azFullW goes E->W so RIGHT is North (+Z)!

            List<Vector2> lotPoly = new List<Vector2>();
            Vector2 gAt24 = EvalPolyAtX(gardIn, WestBuildingBackX, out _);
            float zTop24 = Mathf.Min(WestBuildingNorthZ - 0.10f, gAt24.y);
            lotPoly.Add(new Vector2(WestBuildingBackX, WestBuildingSouthZ + 0.10f));
            lotPoly.Add(new Vector2(WestBuildingBackX, zTop24));

            // Walk East along inset Gardenias edge up to Phase3EastCapX (73.00m)
            for (int i = 0; i < gardIn.Count; i++)
            {
                Vector2 p = gardIn[i];
                if (p.x <= WestBuildingBackX + 0.15f) continue;
                if (p.x >= Phase3EastCapX) break;
                if (p.y > WestBuildingNorthZ) continue;
                AddPointIfDistinct(lotPoly, p);
            }

            // Cap East edge cleanly at Phase3EastCapX (blunted ~2.3m nose matching satellite Parcel P7!)
            Vector2 gCap = EvalPolyAtX(gardIn, Phase3EastCapX, out _);
            Vector2 aCap = EvalPolyAtX(azIn, Phase3EastCapX, out _);
            if (gCap.y > aCap.y + 0.80f)
            {
                AddPointIfDistinct(lotPoly, gCap);
                AddPointIfDistinct(lotPoly, aCap);
            }
            else
            {
                // If lines converge before 73m, intersect them cleanly
                if (FindPolylinePolylineIntersection(gardIn, azIn, 0, 0, out Vector2 hitIn, out _, out _))
                {
                    AddPointIfDistinct(lotPoly, hitIn);
                }
            }

            // Walk West along inset Azucenas edge back to X=24.00m
            for (int i = 0; i < azIn.Count; i++)
            {
                Vector2 p = azIn[i];
                if (p.x >= Phase3EastCapX - 0.15f) continue;
                if (p.x <= WestBuildingBackX + 0.15f) continue;
                float zClamped = Mathf.Max(p.y, WestBuildingSouthZ + 0.05f);
                AddPointIfDistinct(lotPoly, new Vector2(p.x, zClamped));
            }

            if (lotPoly.Count >= 4 && Mathf.Abs(PolySignedAreaXZ(lotPoly)) > 10.0f)
            {
                CreateFlatPrism("EastManzana_Phase3_BuildablePad", parent, lotPoly, SidewalkTopY - 0.01f, BuildablePadTopY, urbanLotMat, addCollider: true);

                // Clean perimeter demarcation border (0.14m wide flush coping) separating walkable sidewalk from future building footprint
                List<Vector2> outerRing = new List<Vector2>(lotPoly); outerRing.Add(lotPoly[0]);
                List<Vector2> innerRing = InsetClosedPolygon(lotPoly, 0.14f); innerRing.Add(innerRing[0]);
                BuildQuadStripPrism("EastManzana_Phase3_LotBorder", parent, outerRing, innerRing,
                    SidewalkTopY, BuildablePadTopY + 0.002f, lotBorderMat, addCollider: false);
            }
        }

        private static void BuildCornerAndPicoFurniture(Transform parent, List<Vector2> swCurbInner, List<Vector2> picoNoseArc,
            List<Vector2> gardFull, List<Vector2> azFullW,
            Material bollardBlackMat, Material bollardSilverMat, Material lampPoleMat)
        {
            GameObject furnRoot = new GameObject("EastManzana_Perimeter_Furniture");
            furnRoot.transform.SetParent(parent);

            // 1. Protective Corner Bollards on Av. Juarez x Azucenas SW curve (strictly clear of ramp & Digital Arch!)
            int nSw = swCurbInner.Count;
            if (nSw >= 8)
            {
                int[] indices = { nSw / 4, nSw / 2, (3 * nSw) / 4 };
                for (int k = 0; k < indices.Length; k++)
                {
                    int idx = indices[k];
                    Vector2 p = swCurbInner[idx];
                    Vector2 tan = (swCurbInner[Mathf.Min(nSw - 1, idx + 1)] - swCurbInner[Mathf.Max(0, idx - 1)]).normalized;
                    Vector2 inward = new Vector2(-tan.y, tan.x);
                    Vector2 pos = p + inward * 0.42f;
                    CreateBollard($"Bollard_EastAzucenas_Corner_{k + 1}", furnRoot.transform,
                        new Vector3(pos.x, SidewalkTopY, pos.y), bollardBlackMat, bollardSilverMat);
                }
            }

            // 2. Protective Bollards & Municipal Service Pole centered cleanly along the TRUE angle bisector of Pico Este (P8)
            if (picoNoseArc != null && picoNoseArc.Count >= 5)
            {
                Vector2 noseTip = picoNoseArc[picoNoseArc.Count / 2];
                Vector2 gRef = EvalPolyAtX(gardFull, Phase3EastCapX, out _);
                Vector2 aRef = EvalPolyAtX(azFullW, Phase3EastCapX, out _);
                Vector2 islandMidAt73 = 0.5f * (gRef + aRef);
                Vector2 noseBackDir = (islandMidAt73 - noseTip).normalized;
                Vector2 sidePerp = new Vector2(-noseBackDir.y, noseBackDir.x);

                CreateBollard("Bollard_PicoEste_Tip_Center", furnRoot.transform,
                    new Vector3(noseTip.x + noseBackDir.x * 1.15f, SidewalkTopY, noseTip.y + noseBackDir.y * 1.15f),
                    bollardBlackMat, bollardSilverMat);
                CreateBollard("Bollard_PicoEste_Tip_North", furnRoot.transform,
                    new Vector3(noseTip.x + noseBackDir.x * 2.55f + sidePerp.x * 0.68f, SidewalkTopY, noseTip.y + noseBackDir.y * 2.55f + sidePerp.y * 0.68f),
                    bollardBlackMat, bollardSilverMat);
                CreateBollard("Bollard_PicoEste_Tip_South", furnRoot.transform,
                    new Vector3(noseTip.x + noseBackDir.x * 2.55f - sidePerp.x * 0.68f, SidewalkTopY, noseTip.y + noseBackDir.y * 2.55f - sidePerp.y * 0.68f),
                    bollardBlackMat, bollardSilverMat);

                // Utility / Streetlamp anchor post centered symmetrically inside the P8 triangular apron
                Vector2 polePos = noseTip + noseBackDir * 4.80f;
                GameObject poleGo = new GameObject("PicoEste_UtilityPost");
                poleGo.transform.SetParent(furnRoot.transform);
                poleGo.transform.position = new Vector3(polePos.x, SidewalkTopY, polePos.y);

                GameObject plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                plinth.name = "Post_Plinth";
                plinth.transform.SetParent(poleGo.transform, false);
                plinth.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                plinth.transform.localScale = new Vector3(0.36f, 0.14f, 0.36f);
                SetMat(plinth, lampPoleMat);

                GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shaft.name = "Post_Shaft";
                shaft.transform.SetParent(poleGo.transform, false);
                shaft.transform.localPosition = new Vector3(0f, 3.40f, 0f);
                shaft.transform.localScale = new Vector3(0.16f, 3.40f, 0.16f);
                SetMat(shaft, lampPoleMat);
            }
        }

        // =========================================================================
        // AUTOMATED ZERO-HOLE RAYCAST AUDIT & INTEGRITY VERIFICATION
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
                    Debug.Log($"[EastManzanaVerify] PASS: {label}" + (string.IsNullOrEmpty(detail) ? "" : $" ({detail})"));
                }
                else
                {
                    Debug.LogError($"[EastManzanaVerify] FAIL: {label}" + (string.IsNullOrEmpty(detail) ? "" : $" ({detail})"));
                }
            }

            // 1. Legacy broken objects & conflicting Y=0.196m slabs must be completely absent
            string[] forbidden =
            {
                "Sidewalk_East_Azucenas_CornerInfill",
                "Sidewalk_East_CornerConnector_West",
                "Azucenas_NW_Corner_Curb",
                "Azucenas_NW_Corner_Sidewalk",
                "Roadway_Azucenas_Juarez_NW_Apron",
                "EastManzana_Irregular_PerimeterCurb",
                "Sidewalk_Gardenias_East_South_Building",
                "Curb_Gardenias_East_South",
                "Sidewalk_Gardenias_East_South_Extension",
                "Roadway_Gardenias_East"
            };
            List<string> leftover = new List<string>();
            Transform[] allTr = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Transform tr in allTr)
            {
                if (tr == null || !tr.gameObject.scene.IsValid()) continue;
                for (int i = 0; i < forbidden.Length; i++)
                {
                    if (tr.name == forbidden[i]) leftover.Add(tr.name);
                }
            }
            Check("Legacy broken corner/perimeter slabs completely removed", leftover.Count == 0,
                leftover.Count == 0 ? "0 leftover objects" : "Found: " + string.Join(", ", leftover));

            // 2. Protected West storefronts, NPCs, Arch, Gardenias Ramp, and Manholes intact
            string[] protectedObjs =
            {
                "Sidewalk_East",
                "Curb_East",
                "Storefront_FarmaciasBenavides",
                "Benavides_MainBuilding",
                "NorthBlock_MainMass",
                "Michoacana_MainMass",
                "DentalBlock_MainMass",
                "AvJuarez_DigitalArch_Root",
                "Ramp_Corner_SE",
                "Corner_SE",
                "Manhole_01_Juarez_Azucenas",
                "Manhole_04_Gardenias_East",
                "Manhole_05_Azucenas_East"
            };
            List<string> missingProt = new List<string>();
            foreach (string name in protectedObjs)
            {
                if (GameObject.Find(name) == null) missingProt.Add(name);
            }
            Check("All 13 protected storefronts, landmarks & manholes preserved", missingProt.Count == 0,
                missingProt.Count == 0 ? "13/13 intact" : "Missing: " + string.Join(", ", missingProt));

            // 3. New Phase 1-2 core objects present
            string[] requiredNew =
            {
                RootName,
                "Roadway_Azucenas_Juarez_NE_Apron",
                "Ramp_Corner_Azucenas_East",
                "Ramp_Azucenas_SlopeDeck",
                "Ramp_Azucenas_Tactile_Pavers",
                "EastManzana_Curb_SW_CornerArc",
                "EastManzana_Curb_Gardenias_NE",
                "EastManzana_Curb_PicoEste_YellowNose",
                "EastManzana_Curb_Azucenas_North",
                "EastManzana_UnifiedSidewalk",
                "EastManzana_Phase3_BuildablePad"
            };
            List<string> missingNew = new List<string>();
            foreach (string name in requiredNew)
            {
                if (GameObject.Find(name) == null) missingNew.Add(name);
            }
            Check("All Phase 1-2 unified perimeter & accessible ramp objects created", missingNew.Count == 0,
                missingNew.Count == 0 ? "11/11 present" : "Missing: " + string.Join(", ", missingNew));

            // 4. Dense 5cm Raycast Grid Audit across the entire Av. Juarez x Azucenas SW corner (ZERO holes!)
            int cornerSamples = 0;
            int cornerVoids = 0;
            int cornerOutOfRange = 0;
            string firstBadSample = "";

            for (float x = 6.20f; x <= 14.50f; x += 0.05f)
            {
                for (float z = -30.50f; z <= -24.50f; z += 0.05f)
                {
                    // Skip inside DentalBlock_MainMass building footprint (X >= 12.00 && Z >= -26.80)
                    if (x >= 11.95f && z >= -26.85f) continue;
                    // Skip Digital Arch East column pedestal & corner bollards (vertical furniture)
                    cornerSamples++;

                    RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, 0.55f, z), Vector3.down, 1.20f);
                    float bestSurfaceY = float.NegativeInfinity;
                    bool hitWalkableSurface = false;
                    foreach (RaycastHit h in hits)
                    {
                        if (h.collider == null || h.collider.isTrigger) continue;
                        if (h.collider.name == "EastManzana_SubsurfaceSafetySlab") continue; // verify ACTUAL visible road/sidewalk/curb/ramp geometry!
                        if (h.collider.name.Contains("Bollard") || h.collider.name.Contains("Post") || h.collider.name.Contains("Pedestal")) continue;
                        if (h.point.y > bestSurfaceY)
                        {
                            bestSurfaceY = h.point.y;
                            hitWalkableSurface = true;
                        }
                    }

                    if (!hitWalkableSurface)
                    {
                        cornerVoids++;
                        if (string.IsNullOrEmpty(firstBadSample)) firstBadSample = $"VOID at ({x:F2}, {z:F2})";
                    }
                    else if (bestSurfaceY < -0.004f || bestSurfaceY > 0.210f)
                    {
                        cornerOutOfRange++;
                        if (string.IsNullOrEmpty(firstBadSample)) firstBadSample = $"HEIGHT={bestSurfaceY:F4} at ({x:F2}, {z:F2})";
                    }
                }
            }
            Check("Dense 5cm raycast grid on Av. Juarez x Azucenas corner has ZERO visible-surface holes",
                cornerVoids == 0 && cornerOutOfRange == 0,
                $"{cornerSamples} samples, voids={cornerVoids}, outOfRange={cornerOutOfRange}" + (string.IsNullOrEmpty(firstBadSample) ? "" : $", first={firstBadSample}"));

            // 5. Verify flat sidewalk elevation uniformity (0.200m exact, zero 4mm step across Sidewalk_East seam)
            Vector2[] flatChecks =
            {
                new Vector2(8.50f, -25.00f), // Sidewalk_East just north of seam
                new Vector2(8.50f, -27.20f), // EastManzana_UnifiedSidewalk just south of seam
                new Vector2(11.00f, -27.10f),// Flat landing behind new accessible ramp
                new Vector2(15.00f, -27.80f),// Azucenas north sidewalk east of X=12
                new Vector2(30.00f, -28.00f),// Azucenas north sidewalk mid-block
                new Vector2(16.00f, 23.00f), // Gardenias south sidewalk north of Curiosidades Azteca
                new Vector2(24.50f, 22.40f), // Former V-notch at X=24.5m!
                new Vector2(78.00f, -27.50f) // Pico Este open concrete island (P8)
            };
            int flatPass = 0;
            string flatFailDetail = "";
            foreach (Vector2 pt in flatChecks)
            {
                if (Physics.Raycast(new Vector3(pt.x, 1.50f, pt.y), Vector3.down, out RaycastHit hit, 2.50f) &&
                    Mathf.Abs(hit.point.y - SidewalkTopY) <= 0.003f)
                {
                    flatPass++;
                }
                else
                {
                    float yVal = Physics.Raycast(new Vector3(pt.x, 1.50f, pt.y), Vector3.down, out RaycastHit h2, 2.50f) ? h2.point.y : -999f;
                    flatFailDetail += $"({pt.x:F1},{pt.y:F1})->Y={yVal:F3} ";
                }
            }
            Check("Unified sidewalk elevation is flush Y=0.200m across SW seam, former Gardenias V-notch & Pico Este P8",
                flatPass == flatChecks.Length,
                flatPass == flatChecks.Length ? $"{flatPass}/{flatChecks.Length} flush at 0.200m" : flatFailDetail);

            // 6. Verify accessible ramp slope progression (monotonically rising from street lip to 0.200m sidewalk)
            WestTriangleAndAbasoloBuilder.GetEastManzanaOsmEdges(out _, out List<Vector2> azN, out _, out _);
            Vector2 pMid = EvalPolyAtX(azN, 11.00f, out Vector2 tMid);
            Vector2 nMid = new Vector2(-tMid.y, tMid.x);
            float[] rampDists = { 0.10f, 0.45f, 0.90f, 1.30f, 1.75f };
            float prevY = -1f;
            bool mono = true;
            string rampProfile = "";
            foreach (float d in rampDists)
            {
                Vector2 q = pMid + nMid * d;
                if (Physics.Raycast(new Vector3(q.x, 1.20f, q.y), Vector3.down, out RaycastHit rh, 2.0f))
                {
                    rampProfile += $"{d:F2}m->Y={rh.point.y:F3} ";
                    if (rh.point.y < prevY - 0.002f) mono = false;
                    prevY = rh.point.y;
                }
                else
                {
                    mono = false;
                    rampProfile += $"{d:F2}m->MISS ";
                }
            }
            Check("Accessible ramp slope rises smoothly from street lip to Y=0.200m landing",
                mono && prevY >= 0.197f && prevY <= 0.203f, rampProfile.Trim());

            Debug.Log($"[EastManzanaVerify] SUMMARY: {passed}/{total} checks passed.");
            return passed == total;
        }

        // =========================================================================
        // DIAGNOSTIC SCREENSHOT SUITE (PHASES 1-2)
        // =========================================================================

        public static void CapturePhase1And2VerificationScreenshots()
        {
            Directory.CreateDirectory(ArtifactDir);

            // Ensure crisp daytime visibility for engineering inspection without modifying saved scene
            GameObject camGo = new GameObject("Temp_EastManzanaPhase12VerifyCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.Skybox;

            // Add temporary soft fill light so dark asphalt/curb seams are 100% legible even if scene saved at night
            GameObject fillLightGo = new GameObject("Temp_EastManzanaVerifySun");
            Light fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 1.6f;
            fillLight.color = new Color(1.0f, 0.97f, 0.92f);
            fillLight.shadows = LightShadows.Soft;
            fillLightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            try
            {
                // Warm up URP render pipeline
                cam.fieldOfView = 50f;
                cam.transform.position = new Vector3(4.5f, 2.6f, -32.2f);
                cam.transform.LookAt(new Vector3(10.5f, 0.2f, -27.5f));
                RenderToFile(cam, 640, 360, Path.Combine(ArtifactDir, "_warmup.png"));
                if (File.Exists(Path.Combine(ArtifactDir, "_warmup.png"))) File.Delete(Path.Combine(ArtifactDir, "_warmup.png"));

                // Shot 1: Exact matching angle of user's screenshot (Av. Juarez x Azucenas SW corner close-up)
                cam.fieldOfView = 50f;
                cam.transform.position = new Vector3(5.3f, 2.15f, -30.6f);
                cam.transform.LookAt(new Vector3(10.1f, 0.18f, -27.2f));
                RenderToFile(cam, 1440, 810, Path.Combine(ArtifactDir, "p12_01_juarez_azucenas_corner_closeup.png"));

                // Shot 2: Street-level view of the new Accessible Ramp with Yellow Tactile Pavers + Crosswalk alignment
                cam.fieldOfView = 48f;
                cam.transform.position = new Vector3(11.6f, 2.20f, -34.2f);
                cam.transform.LookAt(new Vector3(10.8f, 0.15f, -27.8f));
                RenderToFile(cam, 1440, 810, Path.Combine(ArtifactDir, "p12_02_accessible_ramp_and_crosswalk.png"));

                // Shot 3: Restored Calle Gardenias NE corner & continuous curb (proving 0 V-notch at X=24m & restored curb from X=10.7m)
                cam.fieldOfView = 50f;
                cam.transform.position = new Vector3(11.5f, 4.20f, 31.8f);
                cam.transform.LookAt(new Vector3(24.5f, 0.20f, 22.8f));
                RenderToFile(cam, 1440, 810, Path.Combine(ArtifactDir, "p12_03_gardenias_ne_curb_restored.png"));

                // Shot 4: Pico Este open concrete island (P8), yellow safety nose curb, bollards & Phase 3 buildable pad
                cam.fieldOfView = 48f;
                cam.transform.position = new Vector3(92.0f, 6.50f, -35.5f);
                cam.transform.LookAt(new Vector3(74.5f, 0.25f, -26.5f));
                RenderToFile(cam, 1440, 810, Path.Combine(ArtifactDir, "p12_04_pico_este_island_p8.png"));

                // Shot 5: Top-down orthographic-like plan view of entire Manzana Este (matching satellite framing!)
                cam.fieldOfView = 44f;
                cam.transform.position = new Vector3(45.5f, 118.0f, -3.5f);
                cam.transform.LookAt(new Vector3(45.5f, 0.0f, -3.3f));
                RenderToFile(cam, 1600, 900, Path.Combine(ArtifactDir, "p12_05_manzana_este_topdown_overview.png"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(fillLightGo);
            }
        }

        // =========================================================================
        // GEOMETRY & MESH HELPERS
        // =========================================================================

        private static List<Vector2> SampleBezierChain(Vector2 p0, Vector2 t0, Vector2 p3, Vector2 t3, float handleLen, int steps)
        {
            Vector2 p1 = p0 + t0.normalized * handleLen;
            Vector2 p2 = p3 - t3.normalized * handleLen;
            List<Vector2> pts = new List<Vector2>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float u = (float)i / steps;
                float om = 1f - u;
                Vector2 p = om * om * om * p0 + 3f * om * om * u * p1 + 3f * om * u * u * p2 + u * u * u * p3;
                pts.Add(p);
            }
            return pts;
        }

        private static Vector2 EvalPolyAtX(List<Vector2> poly, float targetX, out Vector2 unitTangent)
        {
            for (int i = 0; i < poly.Count - 1; i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[i + 1];
                if ((a.x <= targetX && b.x >= targetX) || (a.x >= targetX && b.x <= targetX))
                {
                    float dx = b.x - a.x;
                    float t = Mathf.Abs(dx) < 1e-6f ? 0f : (targetX - a.x) / dx;
                    unitTangent = (b - a).sqrMagnitude > 1e-8f ? (b - a).normalized : Vector2.right;
                    return Vector2.Lerp(a, b, Mathf.Clamp01(t));
                }
            }
            unitTangent = (poly[poly.Count - 1] - poly[0]).normalized;
            return targetX <= poly[0].x ? poly[0] : poly[poly.Count - 1];
        }

        private static List<Vector2> OffsetOpenChainLeft(List<Vector2> chain, float dist)
        {
            return OffsetOpenChain(chain, dist, +1f);
        }

        private static List<Vector2> OffsetOpenChainRight(List<Vector2> chain, float dist)
        {
            return OffsetOpenChain(chain, dist, -1f);
        }

        private static List<Vector2> OffsetOpenChain(List<Vector2> chain, float dist, float leftSign)
        {
            int n = chain.Count;
            List<Vector2> res = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 dPrev = i > 0 ? (chain[i] - chain[i - 1]) : (chain[1] - chain[0]);
                Vector2 dNext = i < n - 1 ? (chain[i + 1] - chain[i]) : dPrev;
                if (dPrev.sqrMagnitude < 1e-8f) dPrev = dNext;
                if (dNext.sqrMagnitude < 1e-8f) dNext = dPrev;
                dPrev.Normalize();
                dNext.Normalize();

                Vector2 n0 = new Vector2(-dPrev.y, dPrev.x) * leftSign;
                Vector2 n1 = new Vector2(-dNext.y, dNext.x) * leftSign;
                Vector2 avg = n0 + n1;
                avg = avg.sqrMagnitude < 1e-5f ? n1 : avg.normalized;
                float miter = Mathf.Clamp(1f / Mathf.Max(0.45f, Vector2.Dot(avg, n1)), 1f, 2.0f);
                res.Add(chain[i] + avg * (dist * miter));
            }
            return res;
        }

        private static List<Vector2> InsetClosedPolygon(List<Vector2> poly, float dist)
        {
            int n = poly.Count;
            float sArea = PolySignedAreaXZ(poly);
            float leftSign = sArea >= 0f ? 1f : -1f;
            List<Vector2> res = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 pPrev = poly[(i - 1 + n) % n];
                Vector2 pCur = poly[i];
                Vector2 pNext = poly[(i + 1) % n];
                Vector2 d0 = (pCur - pPrev).normalized;
                Vector2 d1 = (pNext - pCur).normalized;
                Vector2 n0 = new Vector2(-d0.y, d0.x) * leftSign;
                Vector2 n1 = new Vector2(-d1.y, d1.x) * leftSign;
                Vector2 avg = n0 + n1;
                avg = avg.sqrMagnitude < 1e-5f ? n1 : avg.normalized;
                float miter = Mathf.Clamp(1f / Mathf.Max(0.45f, Vector2.Dot(avg, n1)), 1f, 2.0f);
                res.Add(pCur + avg * (dist * miter));
            }
            return res;
        }

        private static void AppendDeduplicated(List<Vector2> dst, List<Vector2> src)
        {
            for (int i = 0; i < src.Count; i++) AddPointIfDistinct(dst, src[i]);
        }

        private static void AddPointIfDistinct(List<Vector2> list, Vector2 p)
        {
            if (list.Count == 0 || Vector2.Distance(list[list.Count - 1], p) > 0.015f)
            {
                list.Add(p);
            }
        }

        private static int FindFirstIndexPastX(List<Vector2> pts, int start, int end, float xThresh)
        {
            int lim = Mathf.Min(end, pts.Count - 1);
            for (int i = Mathf.Max(0, start); i <= lim; i++)
            {
                if (pts[i].x >= xThresh) return i;
            }
            return lim;
        }

        private static int FindFirstIndexBelowX(List<Vector2> pts, int start, int end, float xThresh)
        {
            int lim = Mathf.Min(end, pts.Count - 1);
            for (int i = Mathf.Max(0, start); i <= lim; i++)
            {
                if (pts[i].x <= xThresh) return i;
            }
            return lim;
        }

        private static bool SegmentsIntersectXZ(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 hit)
        {
            Vector2 r = b - a, s = d - c;
            float den = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(den) < 1e-6f) { hit = Vector2.zero; return false; }
            Vector2 qmp = c - a;
            float t = (qmp.x * s.y - qmp.y * s.x) / den;
            float u = (qmp.x * r.y - qmp.y * r.x) / den;
            if (t >= 0f && t <= 1f && u >= 0f && u <= 1f) { hit = a + r * t; return true; }
            hit = Vector2.zero;
            return false;
        }

        private static bool FindPolylinePolylineIntersection(List<Vector2> a, List<Vector2> b, int startA, int startB,
            out Vector2 hit, out int idxA, out int idxB)
        {
            for (int i = startA; i < a.Count - 1; i++)
            {
                for (int j = startB; j < b.Count - 1; j++)
                {
                    if (SegmentsIntersectXZ(a[i], a[i + 1], b[j], b[j + 1], out hit))
                    {
                        idxA = i; idxB = j; return true;
                    }
                }
            }
            hit = Vector2.zero; idxA = -1; idxB = -1;
            return false;
        }

        private static float MinDistToPoly(Vector2 p, List<Vector2> poly, int i0, int i1, out int segIdx, out Vector2 closestPt)
        {
            float best = float.MaxValue;
            segIdx = Mathf.Clamp(i0, 0, Mathf.Max(0, poly.Count - 2));
            closestPt = poly[segIdx];
            int lo = Mathf.Clamp(i0, 0, Mathf.Max(0, poly.Count - 2));
            int hi = Mathf.Clamp(i1 - 1, lo, Mathf.Max(0, poly.Count - 2));
            for (int i = lo; i <= hi; i++)
            {
                Vector2 a = poly[i], b = poly[i + 1], ab = b - a;
                float l2 = ab.sqrMagnitude;
                float t = l2 < 1e-8f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                Vector2 q = a + ab * t;
                float d = Vector2.Distance(p, q);
                if (d < best) { best = d; segIdx = i; closestPt = q; }
            }
            return best;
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

            int guard = 0;
            int idx = 0;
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
            if (avail.Count == 3)
            {
                result.Add(avail[0]); result.Add(avail[1]); result.Add(avail[2]);
            }
            return result;
        }

        private static void CreateFlatPrism(string name, Transform parent, List<Vector2> polyInput,
            float yBot, float yTop, Material mat, bool addCollider)
        {
            if (polyInput == null || polyInput.Count < 3) return;

            List<Vector2> pts = new List<Vector2>(polyInput.Count);
            for (int i = 0; i < polyInput.Count; i++)
            {
                Vector2 p = polyInput[i];
                if (pts.Count == 0 || (p - pts[pts.Count - 1]).sqrMagnitude > 1e-6f) pts.Add(p);
            }
            if (pts.Count >= 3 && (pts[pts.Count - 1] - pts[0]).sqrMagnitude <= 1e-6f) pts.RemoveAt(pts.Count - 1);
            int n = pts.Count;
            if (n < 3) return;

            if (PolySignedAreaXZ(pts) > 0f) pts.Reverse(); // CW in XZ faces +Y

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = Vector3.zero;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            List<Vector3> verts = new List<Vector3>(n * 6);
            List<int> tris = new List<int>(n * 12);
            List<Vector2> uvs = new List<Vector2>(n * 6);

            for (int i = 0; i < n; i++) { verts.Add(new Vector3(pts[i].x, yTop, pts[i].y)); uvs.Add(new Vector2(pts[i].x * 0.25f, pts[i].y * 0.25f)); }
            for (int i = 0; i < n; i++) { verts.Add(new Vector3(pts[i].x, yBot, pts[i].y)); uvs.Add(new Vector2(pts[i].x * 0.25f, pts[i].y * 0.25f)); }

            List<int> capTris = TriangulatePolygonCW(pts);
            for (int t = 0; t + 2 < capTris.Count; t += 3)
            {
                int a = capTris[t], b = capTris[t + 1], c = capTris[t + 2];
                tris.AddRange(new[] { a, b, c });
                tris.AddRange(new[] { n + a, n + c, n + b });
            }

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                int b = verts.Count;
                verts.Add(new Vector3(pts[i].x, yTop, pts[i].y));
                verts.Add(new Vector3(pts[next].x, yTop, pts[next].y));
                verts.Add(new Vector3(pts[next].x, yBot, pts[next].y));
                verts.Add(new Vector3(pts[i].x, yBot, pts[i].y));
                uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0f, 0f));
                tris.AddRange(new[] { b + 0, b + 2, b + 1, b + 0, b + 3, b + 2 });
            }

            Mesh m = new Mesh { name = $"{name}_Mesh" };
            m.vertices = verts.ToArray();
            m.triangles = tris.ToArray();
            m.uv = uvs.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private static void BuildQuadStripPrism(string name, Transform parent, List<Vector2> edgeA, List<Vector2> edgeB,
            float yBot, float yTop, Material mat, bool addCollider)
        {
            int n = Mathf.Min(edgeA.Count, edgeB.Count);
            if (n < 2) return;

            Vector2 dSeg = edgeA[1] - edgeA[0];
            Vector2 dCross = edgeB[0] - edgeA[0];
            bool swapSides = (dSeg.x * dCross.y - dSeg.y * dCross.x) > 0f;
            List<Vector2> left = swapSides ? edgeB : edgeA;
            List<Vector2> right = swapSides ? edgeA : edgeB;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = Vector3.zero;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();

            for (int i = 0; i < n; i++)
            {
                Vector2 lt = left[i], rt = right[i];
                verts.Add(new Vector3(lt.x, yTop, lt.y)); uvs.Add(new Vector2(lt.x * 0.2f, lt.y * 0.2f));
                verts.Add(new Vector3(rt.x, yTop, rt.y)); uvs.Add(new Vector2(rt.x * 0.2f, rt.y * 0.2f));
                verts.Add(new Vector3(rt.x, yBot, rt.y)); uvs.Add(new Vector2(rt.x * 0.2f, rt.y * 0.2f));
                verts.Add(new Vector3(lt.x, yBot, lt.y)); uvs.Add(new Vector2(lt.x * 0.2f, lt.y * 0.2f));
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = i * 4, b = (i + 1) * 4;
                tris.AddRange(new[] { a + 0, b + 0, b + 1, a + 0, b + 1, a + 1 });
                tris.AddRange(new[] { a + 2, b + 2, b + 3, a + 2, b + 3, a + 3 });
            }

            void AddSideQuad(Vector2 p0, Vector2 p1, bool flip)
            {
                int b = verts.Count;
                Vector2 a = flip ? p1 : p0;
                Vector2 c = flip ? p0 : p1;
                verts.Add(new Vector3(a.x, yTop, a.y)); uvs.Add(new Vector2(0f, 1f));
                verts.Add(new Vector3(c.x, yTop, c.y)); uvs.Add(new Vector2(1f, 1f));
                verts.Add(new Vector3(c.x, yBot, c.y)); uvs.Add(new Vector2(1f, 0f));
                verts.Add(new Vector3(a.x, yBot, a.y)); uvs.Add(new Vector2(0f, 0f));
                tris.AddRange(new[] { b + 0, b + 1, b + 2, b + 0, b + 2, b + 3 });
            }

            for (int i = 0; i < n - 1; i++)
            {
                AddSideQuad(right[i], right[i + 1], flip: false);
                AddSideQuad(left[i], left[i + 1], flip: true);
            }
            AddSideQuad(left[0], right[0], flip: true);
            AddSideQuad(left[n - 1], right[n - 1], flip: false);

            Mesh m = new Mesh { name = $"{name}_Mesh" };
            m.vertices = verts.ToArray();
            m.triangles = tris.ToArray();
            m.uv = uvs.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private static void BuildSlopedSlab(string name, Transform parent, Vector2 p0W, Vector2 p0E, Vector2 p1E, Vector2 p1W,
            float y0, float y1, float thick, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            Vector3 b0 = new Vector3(p0W.x, y0, p0W.y);
            Vector3 b1 = new Vector3(p0E.x, y0, p0E.y);
            Vector3 b2 = new Vector3(p1E.x, y1, p1E.y);
            Vector3 b3 = new Vector3(p1W.x, y1, p1W.y);
            Vector3 t0 = b0 + Vector3.up * thick;
            Vector3 t1 = b1 + Vector3.up * thick;
            Vector3 t2 = b2 + Vector3.up * thick;
            Vector3 t3 = b3 + Vector3.up * thick;

            List<Vector3> v = new List<Vector3>();
            List<int> tr = new List<int>();
            List<Vector2> uv = new List<Vector2>();

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int k = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
                tr.AddRange(new[] { k + 0, k + 1, k + 2, k + 0, k + 2, k + 3 });
            }

            // Ensure top faces +Y
            Vector3 topN = Vector3.Cross(t3 - t0, t2 - t0);
            if (topN.y >= 0f) Quad(t0, t3, t2, t1);
            else Quad(t0, t1, t2, t3);

            // Side skirts
            Quad(b0, b1, t1, t0);
            Quad(b1, b2, t2, t1);
            Quad(b2, b3, t3, t2);
            Quad(b3, b0, t0, t3);

            Mesh m = new Mesh { name = $"{name}_Mesh" };
            m.vertices = v.ToArray();
            m.triangles = tr.ToArray();
            m.uv = uv.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
        }

        private static void CreateBollard(string name, Transform parent, Vector3 basePos, Material blackMat, Material silverMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = basePos;

            GameObject basePlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basePlate.name = "BasePlate";
            basePlate.transform.SetParent(root.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            basePlate.transform.localScale = new Vector3(0.22f, 0.02f, 0.22f);
            SetMat(basePlate, blackMat);
            UnityEngine.Object.DestroyImmediate(basePlate.GetComponent<Collider>());

            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "Post";
            post.transform.SetParent(root.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.44f, 0f);
            post.transform.localScale = new Vector3(0.14f, 0.44f, 0.14f);
            SetMat(post, blackMat);

            GameObject collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            collar.name = "ReflectiveCollar";
            collar.transform.SetParent(root.transform, false);
            collar.transform.localPosition = new Vector3(0f, 0.74f, 0f);
            collar.transform.localScale = new Vector3(0.146f, 0.06f, 0.146f);
            SetMat(collar, silverMat);
            UnityEngine.Object.DestroyImmediate(collar.GetComponent<Collider>());
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;
            SetMat(go, mat);
            if (!keepCollider && go.TryGetComponent<Collider>(out Collider col))
            {
                UnityEngine.Object.DestroyImmediate(col);
            }
            return go;
        }

        private static void SetMat(GameObject go, Material mat)
        {
            if (go != null && mat != null && go.TryGetComponent<Renderer>(out Renderer r))
            {
                r.sharedMaterial = mat;
            }
        }

        private static Material LoadOrFallbackMat(string path, Color fallback, float smoothness)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(s);
            m.SetColor("_BaseColor", fallback);
            m.SetColor("_Color", fallback);
            m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void BuildCurbTaperWing(string name, Transform parent,
            Vector2 pHighOut, Vector2 pHighIn, Vector2 pLowOut, Vector2 pLowIn,
            float yHigh, float yLow, float yBot, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            Vector3 hoT = new Vector3(pHighOut.x, yHigh, pHighOut.y);
            Vector3 hiT = new Vector3(pHighIn.x, yHigh, pHighIn.y);
            Vector3 loT = new Vector3(pLowOut.x, yLow, pLowOut.y);
            Vector3 liT = new Vector3(pLowIn.x, yLow, pLowIn.y);

            Vector3 hoB = new Vector3(pHighOut.x, yBot, pHighOut.y);
            Vector3 hiB = new Vector3(pHighIn.x, yBot, pHighIn.y);
            Vector3 loB = new Vector3(pLowOut.x, yBot, pLowOut.y);
            Vector3 liB = new Vector3(pLowIn.x, yBot, pLowIn.y);

            List<Vector3> v = new List<Vector3>();
            List<int> tr = new List<int>();
            List<Vector2> uv = new List<Vector2>();

            void AddDoubleSidedQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int k = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
                tr.AddRange(new[] { k + 0, k + 1, k + 2, k + 0, k + 2, k + 3 });
                // Backface for guaranteed watertight shading regardless of left/right wing handedness
                int k2 = v.Count;
                v.Add(a); v.Add(d); v.Add(c); v.Add(b);
                uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
                tr.AddRange(new[] { k2 + 0, k2 + 1, k2 + 2, k2 + 0, k2 + 2, k2 + 3 });
            }

            // Sloped top ramp surface of the curb taper
            Vector3 topN = Vector3.Cross(loT - hoT, liT - hoT);
            int kt = v.Count;
            if (topN.y >= 0f) { v.Add(hoT); v.Add(loT); v.Add(liT); v.Add(hiT); }
            else { v.Add(hoT); v.Add(hiT); v.Add(liT); v.Add(loT); }
            uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
            tr.AddRange(new[] { kt + 0, kt + 1, kt + 2, kt + 0, kt + 2, kt + 3 });

            // Street-facing front wall, sidewalk-facing back wall, and end caps
            AddDoubleSidedQuad(hoT, loT, loB, hoB);
            AddDoubleSidedQuad(hiT, liT, liB, hiB);
            AddDoubleSidedQuad(hoT, hiT, hiB, hoB);
            AddDoubleSidedQuad(loT, liT, liB, loB);

            Mesh m = new Mesh { name = $"{name}_Mesh" };
            m.vertices = v.ToArray();
            m.triangles = tr.ToArray();
            m.uv = uv.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
            go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private static void RenderToFile(Camera cam, int w, int h, string filePath)
        {
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render(); // Second pass settles URP batchmode intermediate color buffers cleanly

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);

            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log($"[EastManzanaPerimeterBuilder] Saved screenshot: {filePath}");
        }
    }
}
