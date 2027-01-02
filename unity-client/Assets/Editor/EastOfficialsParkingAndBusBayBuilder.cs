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
    /// Idempotent builder matching the real-world East Bridge Officials' Parking Lot
    /// (upscaled aerial reference media_1798351959322_1fef8797.jpg):
    ///   - No guard booth, masonry piers, barrier arm, or FV closure wall.
    ///   - Wide open asymmetric entrance connecting flush (Y=0.020m) to Av. Francisco Villa.
    ///   - Rounded SE bus-stop peninsula (BEFORE the bus bay, ~X=66.5..78.0) with continuous
    ///     yellow traffic curb, terracotta paver patch, white bus stop shelter, yellow overhead
    ///     traffic-signal gantry, tall CCTV mast &amp; dark vertical mupi box.
    ///   - Short L-shaped bus pull-out bay (~16m, X=37.5..53.5, depth=3.05m, no dashed line)
    ///     with smooth NW taper and sharp ~90-degree SE L-corner marked by a yellow twin-arm lamp.
    ///   - Wide Abasolo pedestrian sidewalk (~2.65m) ending in a yellow-curbed diagonal tip.
    ///   - Perimeter fence split (user-approved):
    ///       * West front ONLY (X=23.62): warm beige/sand steel &amp; privacy mesh fence.
    ///       * Gardenias / bus bay (X=23.62..67.0) &amp; Abasolo inner edge (X=35.15..83.2):
    ///         dark charcoal transparent vertical-bar metal fence (no stem wall), with a 3.4m
    ///         open gate leaf folded ~135 degrees inward at the Abasolo SE corner.
    ///   - Light-grey interior courtyard concrete/asphalt, 2 ADA Blue stalls, NW battery stalls,
    ///     parallel stalls behind the bus bay, and both white shade canopies (Carpas) tucked
    ///     strictly inside the wide Abasolo sidewalk with a seamless hip infill at the bend.
    /// </summary>
    public static class EastOfficialsParkingAndBusBayBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string RootName = "East_OfficialsParking_Complex_Root";
        private const string OutDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\east_parking_verify";

        // Unified elevations
        private const float RoadBotY = -0.10f;
        private const float RoadTopY = 0.000f;
        private const float SlabBotY = -0.05f;
        private const float SidewalkTopY = 0.200f;
        private const float CurbTopY = 0.205f;
        private const float LotBotY = -0.04f;
        private const float LotTopY = 0.020f;
        private const float PaintY = 0.025f;

        // Compact bus pull-out bay SOUTH-EAST (BEFORE the arched green shelter!)
        private const float BusBayStartX = 52.0f;         // sharp ~90° L-step at NW exit (yellow twin-arm lamp)
        private const float BusBayLCornerEndX = 53.2f;    // 1.2m crisp exit corner
        private const float BusBayEntryStartX = 62.0f;    // smooth rounded 1.5m SE entry curb
        private const float BusBayEndX = 63.5f;
        private const float BusBayDepth = 2.65f;

        // Sidewalk widths & key anchors (offset from UN-CARVED gardBoundFull so dark fence stays STRAIGHT!)
        private const float GardSidewalkNarrowW = 1.85f;
        private const float GardSidewalkWidenStartX = 26.0f;
        private const float GardSidewalkWidenEndX = 39.5f;
        private const float GardPeninsulaW = 3.65f;
        private const float GardPeninsulaNoseX = 78.2f;
        private const float GardBeigeFenceEndX = 77.2f; // aligned opposite North Abasolo gate post across East entrance!
        private const float WestPlazaGardOuterZ = 31.33f; // flush with Sidewalk_Gardenias_East_North_Transition

        // 3-section beige/sand fence anchors matching real-world convex corner (Photos 1-4)
        private static readonly Vector2 FenceStartPier = new Vector2(18.45f, 41.15f);
        private static readonly Vector2 FenceCorner1 = new Vector2(20.20f, 35.60f); // Tramo 1 runs SSE out into plaza!
        private const float FenceCorner2X = 27.40f; // Tramo 2 double gate sweeps ESE diagonally to Gardenias!

        // Relocated Elena Ramos kiosk backed flush against Tramo 1 (mirrored in NpcWaypointMovementController.cs & EastBridgeAdminBuildingBuilder.cs)
        private static readonly Vector3 ElenaKioskPos = new Vector3(18.50f, 0.20f, 37.48f);
        private const float ElenaKioskYaw = 72.5f;

        // Arched green-turquoise JuárezBus shelter NORTH of the bus bay
        private const float ShelterStartX = 40.2f;
        private const float ShelterEndX = 51.0f;

        private const float AbaSidewalkWidth = 2.65f;
        private const float AbaSidewalkStartX = 35.15f;
        private const float AbaSidewalkTipX = 85.8f;
        private const float AbaDarkFenceEndX = 83.2f;

        private const float WestPlazaSeamX = 23.50f;
        private const float WestFenceX = 23.62f;

        [MenuItem("MyVirtualCommunity/Build East Officials Parking, Bus Bay & Canopies")]
        public static void BuildAndVerify()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[EastOfficialsParking] Failed to open scene: {ScenePath}");
                return;
            }

            // 1. Materials
            Material concreteMat = LoadMat("Assets/Settings/ConcreteMaterial.mat", new Color(0.68f, 0.67f, 0.64f), 0f, 0.10f);
            Material curbMat = LoadMat("Assets/Settings/CurbMaterial.mat", new Color(0.80f, 0.78f, 0.75f), 0f, 0.05f);
            Material yellowCurbMat = LoadMat("Assets/Settings/YellowSafetyCurb.mat", new Color(0.95f, 0.78f, 0.10f), 0f, 0.18f);
            Material roadAsphaltMat = LoadMat("Assets/Settings/AsphaltMaterial.mat", new Color(0.18f, 0.18f, 0.20f), 0f, 0.12f);
            Material whiteStripeMat = LoadMat("Assets/Settings/WhiteStripeMaterial.mat", new Color(0.94f, 0.94f, 0.93f), 0f, 0.08f);
            Material yellowStripeMat = LoadMat("Assets/Settings/West_YellowStripe.mat", new Color(0.95f, 0.76f, 0.08f), 0f, 0.08f);
            Material adaBlueMat = LoadMat("Assets/Settings/AccessibilityBlue.mat", new Color(0.14f, 0.36f, 0.78f), 0f, 0.18f);
            Material whiteStuccoMat = LoadMat("Assets/Settings/BridgeAdmin_WhiteStucco.mat", new Color(0.91f, 0.91f, 0.90f), 0f, 0.10f);
            Material darkGlassMat = LoadMat("Assets/Settings/BridgeAdmin_DarkGlass.mat", new Color(0.09f, 0.12f, 0.15f), 0.15f, 0.85f);
            Material darkFrameMat = LoadMat("Assets/Settings/BridgeAdmin_DarkFrame.mat", new Color(0.16f, 0.17f, 0.19f), 0.35f, 0.30f);
            Material stainlessMat = LoadMat("Assets/Settings/BridgeAdmin_StainlessSteel.mat", new Color(0.74f, 0.76f, 0.79f), 0.78f, 0.62f);

            // Parking-specific materials
            Material lotLightMat = UpdateOrCreateLitMat("Assets/Settings/BridgeParking_ConcreteLight.mat", new Color(0.48f, 0.49f, 0.50f, 1f), 0f, 0.08f);
            Material terracottaPaverMat = UpdateOrCreateLitMat("Assets/Settings/BridgeParking_TerracottaPaver.mat", new Color(0.68f, 0.34f, 0.27f, 1f), 0f, 0.12f);
            Material darkMetalMat = UpdateOrCreateLitMat("Assets/Settings/BridgeParking_DarkMetal.mat", new Color(0.13f, 0.14f, 0.16f, 1f), 0.55f, 0.32f);
            Material beigeFenceMat = UpdateOrCreateLitMat("Assets/Settings/BridgeParking_BeigeFence.mat", new Color(0.79f, 0.67f, 0.52f, 1f), 0.0f, 0.06f);
            Material beigeMeshMat = UpdateOrCreateLitMat("Assets/Settings/BridgeParking_BeigeMesh.mat", new Color(0.73f, 0.61f, 0.47f, 1f), 0.0f, 0.05f);
            ApplyMatteNoRim(beigeFenceMat);
            ApplyMatteNoRim(beigeMeshMat);
            Material noParkingSignMat = GetOrCreateNoEstacionarseSignMat();
            Material gateIronDarkMat = UpdateOrCreateLitMat("Assets/Settings/BridgeParking_GateIronMatte.mat", new Color(0.32f, 0.25f, 0.20f, 1f), 0.0f, 0.06f);
            ApplyMatteNoRim(gateIronDarkMat);
            Material canopyWhiteMat = GetOrCreateLitMat("Assets/Settings/BridgeParking_CanopyWhite.mat", new Color(0.95f, 0.95f, 0.94f, 1f), 0.10f, 0.22f);
            Material signBlueMat = GetOrCreateLitMat("Assets/Settings/BridgeParking_BusSignBlue.mat", new Color(0.10f, 0.30f, 0.68f, 1f), 0.1f, 0.35f);
            Material benchWoodMat = GetOrCreateLitMat("Assets/Settings/BridgeParking_BenchWood.mat", new Color(0.55f, 0.36f, 0.22f, 1f), 0f, 0.18f);
            Material streetSignGreenMat = UpdateOrCreateLitMat("Assets/Settings/BridgeParking_StreetSignGreen.mat", new Color(0.12f, 0.26f, 0.18f, 1f), 0.08f, 0.28f);
            Material shelterTealRoofMat = UpdateOrCreateLitMat("Assets/Settings/BridgeParking_ShelterTealRoof.mat", new Color(0.12f, 0.56f, 0.44f, 1f), 0.15f, 0.48f);
            Material shelterTealAccentMat = UpdateOrCreateLitMat("Assets/Settings/BridgeParking_ShelterTealAccent.mat", new Color(0.09f, 0.50f, 0.35f, 1f), 0.05f, 0.25f);
            Material treeTrunkMat = LoadMat("Assets/Settings/TreeTrunkBrown.mat", new Color(0.36f, 0.26f, 0.18f), 0f, 0.08f);
            Material treeFoliageMat = LoadMat("Assets/Settings/TreeFoliage.mat", new Color(0.26f, 0.42f, 0.22f), 0f, 0.10f);
            Material treeFoliageLightMat = UpdateOrCreateLitMat("Assets/Settings/TreeFoliageLight.mat", new Color(0.36f, 0.50f, 0.24f, 1f), 0f, 0.10f);
            Material bollardBlackMat = LoadMat("Assets/Settings/West_Azucenas_BollardBlack.mat", new Color(0.08f, 0.09f, 0.10f), 0.35f, 0.35f);
            Material bollardSilverMat = LoadMat("Assets/Settings/West_Azucenas_BollardSilver.mat", new Color(0.88f, 0.90f, 0.92f), 0.65f, 0.55f);

            // 2. Cleanup legacy objects & previous build + ensure underground sewer DarkBacking sits below asphalt
            CleanupLegacyObjects();
            FixGardeniasSewerDarkBacking();
            WestTriangleAndAbasoloBuilder.RefreshEastOsmMarkingsInOpenScene(whiteStripeMat, yellowStripeMat);

            // 3. Query exact OSM street boundaries
            WestTriangleAndAbasoloBuilder.GetOfficialsParkingOsmBounds(
                out List<Vector2> abaSouthRaw,
                out List<Vector2> gardNorthRaw,
                out List<Vector2> fvWestRaw);

            var fvShift = new List<Vector2>(fvWestRaw.Count);
            for (int i = 0; i < fvWestRaw.Count; i++)
                fvShift.Add(new Vector2(fvWestRaw[i].x - 0.15f, fvWestRaw[i].y));

            List<Vector2> abaBoundFull = ClipPolylineXRangeAndFv(abaSouthRaw, WestPlazaSeamX, fvShift, out Vector2 neCorner);
            List<Vector2> gardBoundFull = ClipPolylineXRangeAndFv(gardNorthRaw, WestPlazaSeamX, fvShift, out Vector2 seCorner);
            List<Vector2> fvBound = ExtractFvSegmentBetweenZ(fvShift, neCorner.y, seCorner.y, neCorner, seCorner);

            // Blend NW start smoothly to flush-match Sidewalk_Gardenias_East_North_Transition at (23.50, 31.33)
            BlendStartZFlush(gardBoundFull, WestPlazaSeamX, WestPlazaGardOuterZ, 26.50f);

            // Trim Gardenias outer curbline with compact bus bay SOUTH-EAST (X = 52.0 .. 63.5, BEFORE shelter!)
            List<Vector2> gardWithBayFull = CarveShortLBusBay(gardBoundFull, out List<Vector2> bayRoadEdge, out List<Vector2> bayCurbEdge);
            List<Vector2> gardPenOuter = TrimPolylineMaxX(gardWithBayFull, GardPeninsulaNoseX);
            // Offset inner fence line from UN-CARVED gardBoundFull so Fence_Gardenias_DarkMetal stays STRAIGHT (zero zig-zag!)
            List<Vector2> gardBoundTrimmed = TrimPolylineMaxX(gardBoundFull, GardPeninsulaNoseX);
            List<Vector2> gardPenInner = BuildGardeniasInnerEdge(gardBoundTrimmed);

            // Wide Abasolo sidewalk along X = 35.15 .. AbaSidewalkTipX
            List<Vector2> abaSwOuter = TrimPolylineXRange(abaBoundFull, AbaSidewalkStartX, AbaSidewalkTipX);
            List<Vector2> abaSwInner = OffsetPolylineNormal(abaSwOuter, AbaSidewalkWidth, inwardLeft: false);

            // Also compute full abaInner & straight gardInnerFull for lot & stall placement
            List<Vector2> abaInnerFull = OffsetPolylineNormal(abaBoundFull, AbaSidewalkWidth, inwardLeft: false);
            List<Vector2> gardInnerFull = BuildGardeniasInnerEdge(gardBoundFull);

            Vector2 penNoseOuter = gardPenOuter[gardPenOuter.Count - 1];
            Vector2 penNoseInner = gardPenInner[gardPenInner.Count - 1];
            Vector2 abaTipOuter = abaSwOuter[abaSwOuter.Count - 1];
            Vector2 abaTipInner = abaSwInner[abaSwInner.Count - 1];
            float mouthWidth = Vector2.Distance(penNoseInner, abaTipInner);

            Debug.Log($"[EastOfficialsParking] NE={neCorner}, SE={seCorner}, PenNose={penNoseOuter}, AbaTip={abaTipOuter}, AsymmetricMouth={mouthWidth:F1}m");

            Transform envParent = GameObject.Find("Environment")?.transform;
            var root = new GameObject(RootName);
            if (envParent != null) root.transform.SetParent(envParent);
            root.transform.position = Vector3.zero;

            // 4. Short L-shaped Bus Pull-Out Bay Asphalt Pad (flush Y = -0.10..0.000m, NO dashed white line!)
            var bayPadPoly = BuildClosedStripPoly(bayRoadEdge, bayCurbEdge);
            if (bayPadPoly.Count >= 3)
            {
                BuildExtrudedPolygon("Gardenias_BusBay_AsphaltPad", root.transform, bayPadPoly,
                    RoadBotY, RoadTopY, roadAsphaltMat, addCollider: true, uvScale: 0.25f);
            }

            // 5. Light-Grey Interior Parking Courtyard Floor (Y = -0.04..0.020m, continuous all the way west to X=18.45 behind Tramo 1 & Tramo 2!)
            float gardInnerWestZ = EvalPolyZAtX(gardPenInner, WestPlazaSeamX);
            Vector2 fenceCorner2 = new Vector2(FenceCorner2X, EvalPolyZAtX(gardPenInner, FenceCorner2X));

            var lotPoly = new List<Vector2>();
            lotPoly.Add(new Vector2(18.45f, 41.65f)); // tucked 5cm under Volume 2 South wall
            lotPoly.Add(new Vector2(WestFenceX, 41.65f));
            lotPoly.Add(new Vector2(WestFenceX, EvalPolyZAtX(abaInnerFull, WestFenceX)));
            for (int i = 0; i < abaBoundFull.Count; i++)
                if (abaBoundFull[i].x >= WestFenceX && abaBoundFull[i].x <= AbaSidewalkTipX)
                    lotPoly.Add(abaBoundFull[i]);
            lotPoly.Add(neCorner);
            for (int i = 1; i < fvBound.Count; i++)
                lotPoly.Add(fvBound[i]);
            for (int i = gardWithBayFull.Count - 1; i >= 0; i--)
                if (gardWithBayFull[i].x >= FenceCorner2X)
                    lotPoly.Add(gardWithBayFull[i]);
            lotPoly.Add(fenceCorner2);
            lotPoly.Add(FenceCorner1);
            lotPoly.Add(FenceStartPier);
            lotPoly = CleanupCloseVertices(lotPoly, 0.06f);

            BuildExtrudedPolygon("ParkingBlock_InteriorLot", root.transform, lotPoly,
                LotBotY, LotTopY, lotLightMat, addCollider: true, uvScale: 0.14f);

            // Unified outer pedestrian plaza apron strictly OUTSIDE (SW of) Tramo 1 & Tramo 2 at Y=0.200m
            var outerApronPoly = new List<Vector2>
            {
                FenceStartPier,
                FenceCorner1,
                fenceCorner2
            };
            for (int i = gardPenInner.Count - 1; i >= 0; i--)
            {
                if (gardPenInner[i].x < FenceCorner2X && gardPenInner[i].x >= WestPlazaSeamX)
                    outerApronPoly.Add(gardPenInner[i]);
            }
            outerApronPoly.Add(new Vector2(WestPlazaSeamX, gardInnerWestZ));
            outerApronPoly.Add(new Vector2(WestPlazaSeamX, 34.00f));
            outerApronPoly.Add(new Vector2(18.45f, 34.00f));
            outerApronPoly = CleanupCloseVertices(outerApronPoly, 0.05f);

            BuildExtrudedPolygon("Plaza_OuterApron_Unified", root.transform, outerApronPoly,
                SlabBotY, SidewalkTopY, concreteMat, addCollider: true, uvScale: 0.18f);

            // Concrete curb steps directly underneath Tramo 1 & Tramo 2 separating outer plaza (0.200m) from inner lot (0.020m)
            Vector2 t1Mid = 0.5f * (FenceStartPier + FenceCorner1);
            Vector2 t1Dir = (FenceCorner1 - FenceStartPier).normalized;
            float t1Len = Vector2.Distance(FenceStartPier, FenceCorner1);
            CreateOrientedBox("Plaza_Tramo1_CurbStep", root.transform, t1Mid, t1Dir, t1Len + 0.18f, 0.26f, LotBotY, SidewalkTopY, concreteMat, true);

            Vector2 t2Mid = 0.5f * (FenceCorner1 + fenceCorner2);
            Vector2 t2Dir = (fenceCorner2 - FenceCorner1).normalized;
            float t2Len = Vector2.Distance(FenceCorner1, fenceCorner2);
            CreateOrientedBox("Plaza_Tramo2_CurbStep", root.transform, t2Mid, t2Dir, t2Len + 0.18f, 0.26f, LotBotY, SidewalkTopY, concreteMat, true);

            // 6. Gardenias Sidewalk & Rounded SE Bus-Stop Peninsula (Y=0.200m, continuous bright yellow curb!)
            var penNoseArc = BuildSemicircularCap(penNoseOuter, penNoseInner, forwardDir: ComputeTangent(gardPenOuter, gardPenOuter.Count - 1), steps: 10);
            var penPoly = new List<Vector2>();
            penPoly.AddRange(gardPenOuter);
            penPoly.AddRange(penNoseArc);
            for (int i = gardPenInner.Count - 1; i >= 0; i--)
                penPoly.Add(gardPenInner[i]);
            penPoly = CleanupCloseVertices(penPoly, 0.06f);
            BuildExtrudedPolygon("Gardenias_Sidewalk_Peninsula", root.transform, penPoly,
                SlabBotY, SidewalkTopY, concreteMat, addCollider: true, uvScale: 0.18f);

            // Continuous extruded yellow traffic curb ribbon inset STRICTLY inside sidewalk edge (0cm protrusion into road!)
            var gardYellowCurbGrp = new GameObject("Gardenias_YellowCurbs");
            gardYellowCurbGrp.transform.SetParent(root.transform);
            var fullGardOuterEdge = new List<Vector2>(gardPenOuter);
            fullGardOuterEdge.AddRange(penNoseArc);
            fullGardOuterEdge.Add(penNoseInner);
            BuildContinuousCurbRibbon("Curb_GardOuter_Ribbon", gardYellowCurbGrp.transform, fullGardOuterEdge, 0.22f, insetLeft: true, SlabBotY, CurbTopY, yellowCurbMat, addCollider: true);
            var penEastInner = TrimPolylineMinX(gardPenInner, 72.2f);
            BuildContinuousCurbRibbon("Curb_GardPenInner_Ribbon", gardYellowCurbGrp.transform, penEastInner, 0.20f, insetLeft: false, SlabBotY, CurbTopY, yellowCurbMat, addCollider: true);

            // 7. Wide Abasolo Pedestrian Sidewalk (~2.65m) ending in a diagonal yellow-curbed triangular tip
            Vector2 abaEndTan = ComputeTangent(abaSwOuter, abaSwOuter.Count - 1);
            Vector2 abaDiagonalPoint = abaTipOuter + abaEndTan * 2.10f + (abaTipInner - abaTipOuter).normalized * 1.15f;
            var abaPoly = new List<Vector2>();
            abaPoly.AddRange(abaSwOuter);
            abaPoly.Add(abaDiagonalPoint);
            for (int i = abaSwInner.Count - 1; i >= 0; i--)
                abaPoly.Add(abaSwInner[i]);
            abaPoly = CleanupCloseVertices(abaPoly, 0.06f);
            BuildExtrudedPolygon("Abasolo_Wide_Sidewalk", root.transform, abaPoly,
                SlabBotY, SidewalkTopY, concreteMat, addCollider: true, uvScale: 0.18f);

            var abaCurbGrp = new GameObject("Abasolo_Curbs");
            abaCurbGrp.transform.SetParent(root.transform);
            var abaConcretePts = TrimPolylineMaxX(abaSwOuter, 68.5f);
            BuildContinuousCurbRibbon("Curb_AbaOuter_Concrete", abaCurbGrp.transform, abaConcretePts, 0.22f, insetLeft: false, SlabBotY, CurbTopY, curbMat, addCollider: true);
            var abaYellowPts = TrimPolylineMinX(abaSwOuter, 68.0f);
            abaYellowPts.Add(abaDiagonalPoint);
            abaYellowPts.Add(abaTipInner);
            BuildContinuousCurbRibbon("Curb_AbaOuter_YellowTip", abaCurbGrp.transform, abaYellowPts, 0.22f, insetLeft: false, SlabBotY, CurbTopY, yellowCurbMat, addCollider: true);

            // Subtle yellow warning/apron edge stripes near the Abasolo entrance side matching upscale photo
            BuildAsymmetricApronStripes(root.transform, abaDiagonalPoint, abaTipInner, fvBound, yellowStripeMat);

            // 8A. Authentic arched green-turquoise bus shelter NORTH of the bay (X = 40.2 .. 51.0)
            BuildArchedGreenBusShelter(root.transform, gardBoundTrimmed,
                shelterTealRoofMat, shelterTealAccentMat, whiteStuccoMat, darkFrameMat,
                stainlessMat, benchWoodMat, signBlueMat);

            // 8B. SE Peninsula props (compact white parasol, terracotta paver, yellow gantry, CCTV & mupi)
            BuildPeninsulaBusStopAndSignals(root.transform, gardPenOuter, gardPenInner,
                darkFrameMat, canopyWhiteMat,
                whiteStuccoMat, stainlessMat, yellowCurbMat, streetSignGreenMat, terracottaPaverMat);

            // Yellow twin-arm streetlamp right on the protruding L-corner between the bay and arched shelter (X ≈ 52.0)
            BuildBusBayLCornerLamp(root.transform, gardBoundTrimmed, yellowCurbMat, darkFrameMat, whiteStuccoMat);

            // 9. Aligned beige/sand privacy-mesh fences along BOTH Gardenias (South) and Abasolo (North)
            // framing the functional East Av. Francisco Villa double gates!
            // Keep T2_Diagonal_DoubleGate (SW plaza behind Elena Ramos) closed & untouched.
            ComputeAlignedEastGatePosts(gardPenInner, abaSwInner, GardBeigeFenceEndX,
                out Vector2 southGatePostXZ, out Vector2 northGatePostXZ);
            float eastGateSpan = Vector2.Distance(southGatePostXZ, northGatePostXZ);
            Debug.Log($"[EastOfficialsParking] Aligned East Gate posts: South={southGatePostXZ}, North={northGatePostXZ}, Span={eastGateSpan:F2}m");

            List<Vector2> gardBeigePts = TrimPolylineXRange(gardPenInner, FenceCorner2X, southGatePostXZ.x);
            if (gardBeigePts.Count == 0 || Vector2.Distance(gardBeigePts[gardBeigePts.Count - 1], southGatePostXZ) > 0.05f)
                gardBeigePts.Add(southGatePostXZ);
            BuildThreeSectionBeigeGardeniasFence(root.transform, FenceStartPier, FenceCorner1, fenceCorner2, gardBeigePts,
                beigeFenceMat, beigeMeshMat, darkFrameMat, bollardBlackMat, bollardSilverMat);

            // 9C. North Abasolo wide sidewalk inner edge: aligned matching BEIGE privacy-mesh fence
            // meeting the North gate post cleanly (replaces dark metal fence & removes static open leaf!)
            List<Vector2> abaBeigePts = TrimPolylineXRange(abaSwInner, AbaSidewalkStartX, northGatePostXZ.x);
            if (abaBeigePts.Count == 0 || Vector2.Distance(abaBeigePts[abaBeigePts.Count - 1], northGatePostXZ) > 0.05f)
                abaBeigePts.Add(northGatePostXZ);
            BuildAlignedAbasoloBeigeFence(root.transform, abaBeigePts, beigeFenceMat, beigeMeshMat, SidewalkTopY);

            // 9C-2. Functional ornamental wrought-iron + beige privacy-mesh double gates (World Core Mon-Fri 08:00-17:00)
            BuildEastMainDoubleGates(root.transform, southGatePostXZ, northGatePostXZ,
                beigeFenceMat, beigeMeshMat, gateIronDarkMat, concreteMat, noParkingSignMat,
                out MyVirtualCommunity.Client.World.StorefrontDoorScheduleController southGateCtrl,
                out MyVirtualCommunity.Client.World.StorefrontDoorScheduleController northGateCtrl);

            // 9D. Mature leafy tree inside enclosed front yard behind Tramo 1 / Tramo 2 (grounded flush on ParkingBlock_InteriorLot Y=0.020!)
            BuildCornerTree(root.transform, new Vector2(22.6f, 39.2f), concreteMat, treeTrunkMat, treeFoliageMat, treeFoliageLightMat);

            // 9E. Relocate Elena Ramos's Border_Information_Kiosk to clear corner plaza in front of diagonal gate
            GameObject kiosk = FindInScene("Border_Information_Kiosk");
            if (kiosk != null)
            {
                kiosk.transform.position = ElenaKioskPos;
                kiosk.transform.rotation = Quaternion.Euler(0f, ElenaKioskYaw, 0f);
                EditorUtility.SetDirty(kiosk);
                Debug.Log($"[EastOfficialsParking] Relocated Border_Information_Kiosk to {ElenaKioskPos} (yaw={ElenaKioskYaw}°).");
            }

            // 10. Two White Sloped Shade Canopies (Carpas) tucked inside the wide Abasolo sidewalk + seamless hip infill
            BuildParkingCanopies(root.transform, abaInnerFull, canopyWhiteMat, darkFrameMat, stainlessMat, whiteStripeMat);

            // 11. Interior Markings (PaintY = 0.025f on light-grey courtyard)
            BuildAdaBlueStalls(root.transform, gardInnerFull, adaBlueMat, whiteStripeMat, yellowStripeMat);
            BuildInteriorBatteryAndParallelStalls(root.transform, gardInnerFull, whiteStripeMat);

            // 12. Save scene
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[EastOfficialsParking] Rebuilt East Officials' Parking Lot matching upscaled aerial reference.");

            // 13. Render verification PNGs (including CLOSED & OPEN INWARD shots of the East double gates!)
            RenderVerificationShots(neCorner, penNoseOuter, abaDiagonalPoint, southGatePostXZ, northGatePostXZ, southGateCtrl, northGateCtrl);
        }

        // -------------------------------------------------------------------
        // CLEANUP
        // -------------------------------------------------------------------

        private static void CleanupLegacyObjects()
        {
            string[] names =
            {
                RootName,
                "Roadway_Service_LineaExpress",
                "East_CentralEnclosedBlock_Root",
                "Parking_GuardBooth_SE",
                "Portal_AccessibleSign_Border",
                "Portal_AccessibleSign_Plate",
                "Portal_AccessibleSign_Head",
                "Portal_AccessibleSign_Torso",
                "Portal_AccessibleSign_Seat",
                "Portal_AccessibleSign_Leg",
                "Portal_AccessibleSign_Wheel"
            };
            int count = 0;
            foreach (string n in names)
            {
                GameObject go = FindInScene(n);
                if (go != null)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                    count++;
                }
            }
            Debug.Log($"[EastOfficialsParking] Cleaned up {count} legacy objects.");
        }

        private static void FixGardeniasSewerDarkBacking()
        {
            GameObject grate = GameObject.Find("Underground_Sewer_Network_Root/Sewer_Tunnels_Root/EndGrate_Gardenias_East");
            if (grate == null) grate = FindInScene("EndGrate_Gardenias_East");
            if (grate == null)
            {
                Debug.LogWarning("[EastOfficialsParking] EndGrate_Gardenias_East not found; skipped DarkBacking fix.");
                return;
            }
            Transform backing = grate.transform.Find("DarkBacking");
            if (backing == null)
            {
                Debug.LogWarning("[EastOfficialsParking] EndGrate_Gardenias_East/DarkBacking not found.");
                return;
            }
            // Match EndGrate_Azucenas_East/DarkBacking so top stays cleanly underground at Y = -0.345m
            backing.localPosition = new Vector3(0f, 1.38f, 1.15f);
            backing.localScale = new Vector3(4.0f, 2.95f, 0.30f);
            EditorUtility.SetDirty(backing.gameObject);
            Debug.Log("[EastOfficialsParking] Lowered EndGrate_Gardenias_East/DarkBacking underground (top Y=-0.345m).");
        }

        private static void BlendStartZFlush(List<Vector2> pts, float xStart, float targetZ, float xFadeEnd)
        {
            if (pts == null || pts.Count == 0) return;
            float deltaZ = targetZ - pts[0].y;
            if (Mathf.Abs(deltaZ) < 1e-4f) return;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 p = pts[i];
                if (p.x >= xFadeEnd) break;
                float t = Mathf.InverseLerp(xStart, xFadeEnd, p.x);
                float w = 1f - (t * t * (3f - 2f * t));
                pts[i] = new Vector2(p.x, p.y + deltaZ * w);
            }
        }

        private static void BuildContinuousCurbRibbon(
            string name, Transform parent, List<Vector2> rawPts, float width, bool insetLeft,
            float botY, float topY, Material mat, bool addCollider)
        {
            List<Vector2> pts = CleanupCloseVertices(rawPts, 0.04f);
            if (pts.Count < 2) return;
            if (!insetLeft) pts.Reverse();

            int n = pts.Count;
            var outer = new Vector2[n];
            var inner = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                outer[i] = pts[i];
                Vector2 prevN, nextN;
                if (i == 0)
                {
                    Vector2 t = (pts[1] - pts[0]).normalized;
                    prevN = nextN = new Vector2(-t.y, t.x);
                }
                else if (i == n - 1)
                {
                    Vector2 t = (pts[n - 1] - pts[n - 2]).normalized;
                    prevN = nextN = new Vector2(-t.y, t.x);
                }
                else
                {
                    Vector2 t0 = (pts[i] - pts[i - 1]).normalized;
                    Vector2 t1 = (pts[i + 1] - pts[i]).normalized;
                    prevN = new Vector2(-t0.y, t0.x);
                    nextN = new Vector2(-t1.y, t1.x);
                }
                Vector2 m = prevN + nextN;
                m = m.sqrMagnitude > 1e-6f ? m.normalized : nextN;
                float denom = Mathf.Max(0.45f, Vector2.Dot(m, nextN));
                float off = Mathf.Min(width * 1.85f, width / denom);
                // Push outer curb face 8mm outward to prevent coplanar z-fighting against concrete slab skirt
                const float skin = 0.008f;
                outer[i] = pts[i] - m * (skin / denom);
                inner[i] = pts[i] + m * off;
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            for (int i = 0; i < n - 1; i++)
            {
                Vector3 o0T = new Vector3(outer[i].x, topY, outer[i].y);
                Vector3 o1T = new Vector3(outer[i + 1].x, topY, outer[i + 1].y);
                Vector3 n0T = new Vector3(inner[i].x, topY, inner[i].y);
                Vector3 n1T = new Vector3(inner[i + 1].x, topY, inner[i + 1].y);
                Vector3 o0B = new Vector3(outer[i].x, botY, outer[i].y);
                Vector3 o1B = new Vector3(outer[i + 1].x, botY, outer[i + 1].y);
                Vector3 n0B = new Vector3(inner[i].x, botY, inner[i].y);
                Vector3 n1B = new Vector3(inner[i + 1].x, botY, inner[i + 1].y);

                AddQuad(verts, tris, uvs, o0T, n0T, n1T, o1T); // top (+Y)
                AddQuad(verts, tris, uvs, o0T, o1T, o1B, o0B); // outer street-facing
                AddQuad(verts, tris, uvs, n1T, n0T, n0B, n1B); // inner sidewalk-facing
            }
            // Start & end caps
            AddQuad(verts, tris, uvs,
                new Vector3(inner[0].x, topY, inner[0].y), new Vector3(outer[0].x, topY, outer[0].y),
                new Vector3(outer[0].x, botY, outer[0].y), new Vector3(inner[0].x, botY, inner[0].y));
            int last = n - 1;
            AddQuad(verts, tris, uvs,
                new Vector3(outer[last].x, topY, outer[last].y), new Vector3(inner[last].x, topY, inner[last].y),
                new Vector3(inner[last].x, botY, inner[last].y), new Vector3(outer[last].x, botY, outer[last].y));

            var mesh = new Mesh { name = name + "_Mesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // -------------------------------------------------------------------
        // SHORT L-SHAPED BUS PULL-OUT BAY & PENINSULA GEOMETRY
        // -------------------------------------------------------------------

        private static List<Vector2> CarveShortLBusBay(List<Vector2> gardOrig, out List<Vector2> bayRoadEdge, out List<Vector2> bayCurbEdge)
        {
            bayRoadEdge = new List<Vector2>();
            bayCurbEdge = new List<Vector2>();
            var result = new List<Vector2>(gardOrig.Count);

            for (int i = 0; i < gardOrig.Count; i++)
            {
                Vector2 p = gardOrig[i];
                Vector2 tan = ComputeTangent(gardOrig, i);
                Vector2 inward = new Vector2(-tan.y, tan.x).normalized; // NE into parking lot

                float depth = 0f;
                if (p.x > BusBayStartX && p.x < BusBayEndX)
                {
                    if (p.x < BusBayLCornerEndX)
                    {
                        // Sharp ~90° L-step at NW exit (X = 52.0 .. 53.2)
                        float t = Mathf.InverseLerp(BusBayStartX, BusBayLCornerEndX, p.x);
                        depth = BusBayDepth * Mathf.Clamp01(t);
                    }
                    else if (p.x > BusBayEntryStartX)
                    {
                        // Smooth rounded entry curb at SE end (X = 62.0 .. 63.5)
                        float t = Mathf.InverseLerp(BusBayEndX, BusBayEntryStartX, p.x);
                        depth = BusBayDepth * (t * t * (3f - 2f * t));
                    }
                    else
                    {
                        depth = BusBayDepth;
                    }
                }

                Vector2 shifted = p + inward * depth;
                result.Add(shifted);

                if (p.x >= BusBayStartX - 0.5f && p.x <= BusBayEndX + 0.5f)
                {
                    bayRoadEdge.Add(p);
                    bayCurbEdge.Add(shifted);
                }
            }
            return result;
        }

        private static List<Vector2> BuildGardeniasInnerEdge(List<Vector2> gardWithBay)
        {
            var res = new List<Vector2>(gardWithBay.Count);
            for (int i = 0; i < gardWithBay.Count; i++)
            {
                Vector2 p = gardWithBay[i];
                Vector2 tan = ComputeTangent(gardWithBay, i);
                Vector2 inward = new Vector2(-tan.y, tan.x).normalized;
                float w = GardSidewalkNarrowW;
                if (p.x >= GardSidewalkWidenStartX)
                {
                    float t = Mathf.InverseLerp(GardSidewalkWidenStartX, GardSidewalkWidenEndX, p.x);
                    w = Mathf.Lerp(GardSidewalkNarrowW, GardPeninsulaW, t * t * (3f - 2f * t));
                }
                res.Add(p + inward * w);
            }
            // Seal NW corner flush along X = WestPlazaSeamX so zero triangular depression remains behind plaza transition
            if (res.Count > 0 && Mathf.Abs(gardWithBay[0].x - WestPlazaSeamX) < 0.25f)
            {
                res[0] = new Vector2(WestPlazaSeamX, Mathf.Max(33.18f, res[0].y));
            }
            return res;
        }

        private static List<Vector2> BuildSemicircularCap(Vector2 outerPt, Vector2 innerPt, Vector2 forwardDir, int steps)
        {
            var pts = new List<Vector2>();
            Vector2 center = 0.5f * (outerPt + innerPt);
            Vector2 rVec = outerPt - center;
            float r = rVec.magnitude;
            if (r < 0.05f) return pts;
            Vector2 u = rVec / r;
            Vector2 fwd = forwardDir.sqrMagnitude > 1e-6f ? forwardDir.normalized : Vector2.right;
            for (int i = 1; i < steps; i++)
            {
                float ang = Mathf.PI * i / steps;
                pts.Add(center + u * (Mathf.Cos(ang) * r) + fwd * (Mathf.Sin(ang) * r));
            }
            return pts;
        }

        private static List<Vector2> BuildConnectedChain(Vector2 start, List<Vector2> mid, Vector2 end)
        {
            var c = new List<Vector2>(mid.Count + 2) { start };
            c.AddRange(mid);
            c.Add(end);
            return c;
        }

        private static void BuildCurbChain(string prefix, Transform parent, List<Vector2> pts, float width, float topY,
            Material defaultMat, Func<Vector2, Material> matSelector)
        {
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                float len = Vector2.Distance(a, b);
                if (len < 0.04f) continue;
                Vector2 mid = 0.5f * (a + b);
                Vector2 dir = (b - a).normalized;
                Material m = matSelector != null ? matSelector(mid) : defaultMat;
                CreateOrientedBox($"{prefix}_{i}", parent, mid, dir, len + 0.05f, width, SlabBotY, topY, m, addCollider: true);
            }
        }

        private static void BuildAsymmetricApronStripes(Transform parent, Vector2 abaDiagPt, Vector2 abaInnerTip, List<Vector2> fvBound, Material yellowMat)
        {
            var grp = new GameObject("Entrance_AsymmetricApron_Lines");
            grp.transform.SetParent(parent);

            // Single crisp painted yellow edge line hugging the Abasolo sidewalk tip cleanly inside the lot floor
            Vector2 pA = abaInnerTip + new Vector2(-0.15f, -0.60f);
            Vector2 pB = abaDiagPt + new Vector2(-0.30f, -1.60f);
            Vector2 dir = (pB - pA).normalized;
            float len = Mathf.Min(3.4f, Vector2.Distance(pA, pB));
            CreateOrientedFlatStrip("Apron_TipGuide", grp.transform, pA + dir * (len * 0.5f), dir, len, 0.14f, 0.005f, yellowMat);
        }

        // -------------------------------------------------------------------
        // ARCHED GREEN-TURQUOISE BUS SHELTER (NORTH, AFTER THE BAY)
        // -------------------------------------------------------------------

        private static void BuildArchedGreenBusShelter(
            Transform parent, List<Vector2> gardBound,
            Material tealRoofMat, Material tealAccentMat, Material whiteMat,
            Material darkFrameMat, Material steelMat, Material benchWoodMat, Material signBlueMat)
        {
            int i0 = FindClosestIndexByX(gardBound, ShelterStartX);
            int i1 = FindClosestIndexByX(gardBound, ShelterEndX);
            if (i1 <= i0) return;

            Vector2 p0 = gardBound[i0];
            Vector2 p1 = gardBound[i1];
            Vector2 chord = p1 - p0;
            float sLen = Mathf.Clamp(chord.magnitude, 8.5f, 11.4f);
            Vector2 tan = chord.normalized;
            Vector2 inward = new Vector2(-tan.y, tan.x).normalized; // NE toward straight dark fence

            // Center cleanly on the 3.65m concrete platform (0.5m..2.95m from curb => 0.70m clearance to fence!)
            Vector2 center = 0.5f * (p0 + p1) + inward * 1.92f;
            // Negate tangent so local +Z runs SE->NW, local -Z faces SE (bus bay approach!), local +X faces fence, local -X faces road
            float yaw = Mathf.Atan2(-tan.x, -tan.y) * Mathf.Rad2Deg;

            var shelter = new GameObject("Gardenias_ArchedGreen_BusShelter");
            shelter.transform.SetParent(parent);
            shelter.transform.position = new Vector3(center.x, SidewalkTopY, center.y);
            shelter.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            const float sDepth = 2.40f;
            const float halfD = sDepth * 0.5f;
            const float eaveY = 2.48f;
            const float crownRise = 0.50f;
            const int ribs = 6;
            const int arcSegs = 7;

            // Steel column pairs & curved barrel-vault ribs
            for (int r = 0; r < ribs; r++)
            {
                float zOff = Mathf.Lerp(-sLen * 0.48f, sLen * 0.48f, (float)r / (ribs - 1));
                CreateLocalBox($"Col_Road_{r}", shelter.transform, new Vector3(-halfD + 0.14f, eaveY * 0.5f, zOff), new Vector3(0.08f, eaveY, 0.08f), darkFrameMat, true);
                CreateLocalBox($"Col_Fence_{r}", shelter.transform, new Vector3(halfD - 0.14f, eaveY * 0.5f, zOff), new Vector3(0.08f, eaveY, 0.08f), darkFrameMat, true);
            }

            // Longitudinal eave beams
            CreateLocalBox("Beam_Road", shelter.transform, new Vector3(-halfD + 0.14f, eaveY - 0.04f, 0f), new Vector3(0.08f, 0.08f, sLen), darkFrameMat, false);
            CreateLocalBox("Beam_Fence", shelter.transform, new Vector3(halfD - 0.14f, eaveY - 0.04f, 0f), new Vector3(0.08f, 0.08f, sLen), darkFrameMat, false);

            // 7-chord curved green-turquoise barrel vault roof + ribs
            for (int s = 0; s < arcSegs; s++)
            {
                float t0 = (float)s / arcSegs;
                float t1 = (float)(s + 1) / arcSegs;
                float x0 = Mathf.Lerp(-halfD - 0.08f, halfD + 0.08f, t0);
                float x1 = Mathf.Lerp(-halfD - 0.08f, halfD + 0.08f, t1);
                float y0 = eaveY + crownRise * Mathf.Sin(t0 * Mathf.PI);
                float y1 = eaveY + crownRise * Mathf.Sin(t1 * Mathf.PI);
                float dx = x1 - x0;
                float dy = y1 - y0;
                float segW = Mathf.Sqrt(dx * dx + dy * dy) + 0.03f;
                float tiltDeg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;

                var panel = CreateLocalBox($"Vault_Seg_{s}", shelter.transform,
                    new Vector3(0.5f * (x0 + x1), 0.5f * (y0 + y1), 0f),
                    new Vector3(segW, 0.06f, sLen + 0.24f), tealRoofMat, false);
                panel.transform.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);

                // Dark steel ribs at both ends and middle
                foreach (float zRib in new[] { -sLen * 0.48f, 0f, sLen * 0.48f })
                {
                    var rib = CreateLocalBox($"Rib_{s}_{zRib:F1}", shelter.transform,
                        new Vector3(0.5f * (x0 + x1), 0.5f * (y0 + y1) - 0.045f, zRib),
                        new Vector3(segW, 0.055f, 0.065f), darkFrameMat, false);
                    rib.transform.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);
                }
            }

            // White lower windbreak half-wall facing SE (approaching traffic from bus bay, -Z) with green wave accent & bus emblem!
            float seZ = -sLen * 0.48f;
            CreateLocalBox("FrontHalfWall_White", shelter.transform,
                new Vector3(0.08f, 0.72f, seZ), new Vector3(sDepth - 0.30f, 1.28f, 0.08f), whiteMat, true);
            // Green-turquoise diagonal/horizontal accent band matching JuárezBus shelter photo
            var greenBand = CreateLocalBox("FrontHalfWall_GreenStripe", shelter.transform,
                new Vector3(0.18f, 0.96f, seZ - 0.048f), new Vector3(sDepth - 0.48f, 0.32f, 0.02f), tealAccentMat, false);
            greenBand.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            // Small dark bus silhouette emblem on white SE face
            CreateLocalBox("FrontHalfWall_BusEmblem", shelter.transform,
                new Vector3(-0.48f, 0.52f, seZ - 0.048f), new Vector3(0.62f, 0.34f, 0.02f), darkFrameMat, false);
            CreateLocalBox("FrontHalfWall_BusWindow", shelter.transform,
                new Vector3(-0.48f, 0.58f, seZ - 0.060f), new Vector3(0.48f, 0.14f, 0.01f), whiteMat, false);

            // Partial white back windbreak panels along fence side (+X) leaving sightlines open
            CreateLocalBox("BackPanel_White_SE", shelter.transform,
                new Vector3(halfD - 0.14f, 0.74f, -sLen * 0.22f), new Vector3(0.07f, 1.32f, sLen * 0.46f), whiteMat, true);
            CreateLocalBox("BackPanel_TealBand_SE", shelter.transform,
                new Vector3(halfD - 0.18f, 0.92f, -sLen * 0.22f), new Vector3(0.02f, 0.28f, sLen * 0.44f), tealAccentMat, false);
            CreateLocalBox("BackPanel_White_NW", shelter.transform,
                new Vector3(halfD - 0.14f, 0.74f, sLen * 0.26f), new Vector3(0.07f, 1.32f, sLen * 0.38f), whiteMat, true);

            // Slanted upper white signboard panel perched along the east/fence side of the roof (matches aerial & street photos!)
            var signboard = CreateLocalBox("Roof_UpperSignboard", shelter.transform,
                new Vector3(halfD - 0.16f, eaveY + 0.78f, -sLen * 0.06f), new Vector3(0.09f, 0.96f, sLen * 0.78f), whiteMat, false);
            signboard.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            // Support struts for upper signboard
            for (int i = -1; i <= 1; i++)
            {
                CreateLocalBox($"SignStrut_{i}", shelter.transform,
                    new Vector3(halfD - 0.04f, eaveY + 0.32f, i * sLen * 0.28f), new Vector3(0.06f, 0.72f, 0.06f), steelMat, false);
            }

            // Two interior waiting benches
            foreach (float bz in new[] { -sLen * 0.22f, sLen * 0.20f })
            {
                CreateLocalBox("BenchSeat", shelter.transform, new Vector3(0.45f, 0.46f, bz), new Vector3(0.48f, 0.06f, 2.40f), benchWoodMat, true);
                CreateLocalBox("BenchBack", shelter.transform, new Vector3(0.67f, 0.76f, bz), new Vector3(0.05f, 0.28f, 2.40f), benchWoodMat, false);
                CreateLocalBox("BenchLegA", shelter.transform, new Vector3(0.48f, 0.22f, bz - 0.95f), new Vector3(0.38f, 0.44f, 0.06f), darkFrameMat, false);
                CreateLocalBox("BenchLegB", shelter.transform, new Vector3(0.48f, 0.22f, bz + 0.95f), new Vector3(0.38f, 0.44f, 0.06f), darkFrameMat, false);
            }

            // Small blue route sign mounted near SE corner post
            CreateLocalBox("RouteSign_Plate", shelter.transform,
                new Vector3(-halfD + 0.14f, 2.15f, seZ - 0.06f), new Vector3(0.48f, 0.42f, 0.04f), signBlueMat, false);
            CreateLocalBox("RouteSign_Accent", shelter.transform,
                new Vector3(-halfD + 0.14f, 2.28f, seZ - 0.085f), new Vector3(0.42f, 0.10f, 0.01f), whiteMat, false);
        }

        // -------------------------------------------------------------------
        // SE PENINSULA PROPS (LIGHTWEIGHT WHITE PARASOL, TERRACOTTA, GANTRY, CCTV & MUPI)
        // -------------------------------------------------------------------

        private static void BuildPeninsulaBusStopAndSignals(
            Transform parent, List<Vector2> gardPenOuter, List<Vector2> gardPenInner,
            Material darkFrameMat, Material whiteRoofMat,
            Material whiteMat, Material steelMat, Material yellowMat, Material signGreenMat, Material terracottaMat)
        {
            var grp = new GameObject("Gardenias_SE_Peninsula_Props");
            grp.transform.SetParent(parent);

            // 1. Compact lightweight open white shade canopy/parasol (no enclosed dark walls!) near X ≈ 71.0
            int sIdx = FindClosestIndexByX(gardPenOuter, 71.0f);
            Vector2 sp = gardPenOuter[sIdx];
            Vector2 stan = ComputeTangent(gardPenOuter, sIdx);
            Vector2 sinward = new Vector2(-stan.y, stan.x).normalized;
            Vector2 sCenter = sp + sinward * 1.45f;
            float sYaw = Mathf.Atan2(-stan.x, -stan.y) * Mathf.Rad2Deg;

            var parasol = new GameObject("Peninsula_WhiteParasol_Canopy");
            parasol.transform.SetParent(grp.transform);
            parasol.transform.position = new Vector3(sCenter.x, SidewalkTopY, sCenter.y);
            parasol.transform.rotation = Quaternion.Euler(0f, sYaw, 0f);

            const float pLen = 2.20f;
            const float pDepth = 1.80f;
            const float postH = 2.25f;
            foreach (float px in new[] { -pDepth * 0.36f, pDepth * 0.36f })
                foreach (float pz in new[] { -pLen * 0.36f, pLen * 0.36f })
                    CreateLocalBox("Parasol_Leg", parasol.transform, new Vector3(px, postH * 0.5f, pz), new Vector3(0.055f, postH, 0.055f), steelMat, true);
            var roof = CreateLocalBox("Parasol_Roof", parasol.transform, new Vector3(0f, postH + 0.06f, 0f), new Vector3(pDepth, 0.07f, pLen), whiteRoofMat, false);
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, -6.0f);

            // 2. Terracotta paver patch near the SE tip (X ≈ 75.5)
            int tIdx = FindClosestIndexByX(gardPenOuter, 75.5f);
            Vector2 tp = gardPenOuter[tIdx];
            Vector2 ttan = ComputeTangent(gardPenOuter, tIdx);
            Vector2 tinw = new Vector2(-ttan.y, ttan.x).normalized;
            var paver = CreateOrientedBox("Peninsula_TerracottaPaver", grp.transform, tp + tinw * 1.65f, ttan, 3.20f, 2.05f, SidewalkTopY, SidewalkTopY + 0.008f, terracottaMat, false);
            paver.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // 3. Yellow overhead traffic-signal gantry + dark street-name sign plate + signal heads (X ≈ 73.8)
            int gIdx = FindClosestIndexByX(gardPenOuter, 73.8f);
            Vector2 gp = gardPenOuter[gIdx];
            Vector2 gtan = ComputeTangent(gardPenOuter, gIdx);
            Vector2 ginw = new Vector2(-gtan.y, gtan.x).normalized;
            Vector2 gCenter = gp + ginw * 1.60f;
            float gYaw = Mathf.Atan2(-gtan.x, -gtan.y) * Mathf.Rad2Deg;

            var gantry = new GameObject("Peninsula_TrafficSignal_Gantry");
            gantry.transform.SetParent(grp.transform);
            gantry.transform.position = new Vector3(gCenter.x, SidewalkTopY, gCenter.y);
            gantry.transform.rotation = Quaternion.Euler(0f, gYaw, 0f);

            const float legSpan = 2.60f;
            const float gantryH = 4.65f;
            CreateLocalBox("Leg_SW", gantry.transform, new Vector3(-legSpan * 0.48f, gantryH * 0.5f, 0f), new Vector3(0.22f, gantryH, 0.22f), yellowMat, true);
            CreateLocalBox("Leg_NE", gantry.transform, new Vector3(legSpan * 0.48f, gantryH * 0.5f, 0f), new Vector3(0.22f, gantryH, 0.22f), yellowMat, true);
            CreateLocalBox("CrossBeam", gantry.transform, new Vector3(0f, gantryH - 0.14f, 0f), new Vector3(legSpan + 0.40f, 0.24f, 0.22f), yellowMat, false);
            CreateLocalBox("StreetSign_Board", gantry.transform, new Vector3(0f, gantryH - 0.14f, -0.15f), new Vector3(2.35f, 0.46f, 0.05f), signGreenMat, false);
            // Signal head on SW leg + side mast arm reaching east toward the asymmetric lot entrance
            CreateLocalBox("SignalHead_Main", gantry.transform, new Vector3(-legSpan * 0.48f, 3.25f, -0.22f), new Vector3(0.32f, 0.85f, 0.26f), darkFrameMat, false);
            CreateLocalBox("SideArm_Yellow", gantry.transform, new Vector3(legSpan * 0.48f + 1.90f, 4.15f, 0f), new Vector3(3.80f, 0.16f, 0.16f), yellowMat, false);
            CreateLocalBox("SignalHead_Arm", gantry.transform, new Vector3(legSpan * 0.48f + 3.45f, 3.72f, -0.18f), new Vector3(0.28f, 0.72f, 0.24f), darkFrameMat, false);

            // 4. Tall galvanized CCTV camera mast (H = 7.5m) & dark vertical mupi box near X ≈ 67.8
            int mIdx = FindClosestIndexByX(gardPenOuter, 68.0f);
            Vector2 mp = gardPenOuter[mIdx];
            Vector2 mtan = ComputeTangent(gardPenOuter, mIdx);
            Vector2 minw = new Vector2(-mtan.y, mtan.x).normalized;

            Vector2 mastPos = mp + minw * 1.45f;
            CreateBox("Peninsula_CCTV_Base", grp.transform, mastPos.x - 0.18f, mastPos.x + 0.18f, SidewalkTopY, SidewalkTopY + 0.55f, mastPos.y - 0.18f, mastPos.y + 0.18f, darkFrameMat, true);
            CreateBox("Peninsula_CCTV_Mast", grp.transform, mastPos.x - 0.07f, mastPos.x + 0.07f, SidewalkTopY + 0.55f, SidewalkTopY + 7.55f, mastPos.y - 0.07f, mastPos.y + 0.07f, steelMat, false);
            CreateBox("Peninsula_CCTV_Cam", grp.transform, mastPos.x - 0.14f, mastPos.x + 0.14f, SidewalkTopY + 7.45f, SidewalkTopY + 7.70f, mastPos.y - 0.28f, mastPos.y + 0.12f, whiteMat, false);

            Vector2 mupiPos = mp + minw * 2.15f - mtan * 1.50f;
            CreateOrientedBox("Peninsula_Mupi_Stand", grp.transform, mupiPos, mtan, 0.95f, 0.18f, SidewalkTopY, SidewalkTopY + 2.10f, darkFrameMat, true);
        }

        private static void BuildBusBayLCornerLamp(
            Transform parent, List<Vector2> gardBound, Material yellowMat, Material darkMat, Material whiteMat)
        {
            // Placed right on the protruding L-corner (X ≈ 52.0) between the SE bus bay and the arched green shelter
            int idx = FindClosestIndexByX(gardBound, BusBayStartX);
            Vector2 p = gardBound[idx];
            Vector2 tan = ComputeTangent(gardBound, idx);
            Vector2 inward = new Vector2(-tan.y, tan.x).normalized;
            Vector2 lp = p + inward * 0.62f;
            float yaw = Mathf.Atan2(-tan.x, -tan.y) * Mathf.Rad2Deg;

            var lamp = new GameObject("BusBay_LCorner_YellowLamp");
            lamp.transform.SetParent(parent);
            lamp.transform.position = new Vector3(lp.x, SidewalkTopY, lp.y);
            lamp.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            CreateLocalBox("Base", lamp.transform, new Vector3(0f, 0.28f, 0f), new Vector3(0.24f, 0.56f, 0.24f), yellowMat, true);
            CreateLocalBox("Pole", lamp.transform, new Vector3(0f, 3.25f, 0f), new Vector3(0.12f, 6.50f, 0.12f), yellowMat, true);
            CreateLocalBox("Arm_Road", lamp.transform, new Vector3(-0.78f, 6.45f, 0f), new Vector3(1.65f, 0.09f, 0.09f), yellowMat, false);
            CreateLocalBox("Arm_Lot", lamp.transform, new Vector3(0.78f, 6.45f, 0f), new Vector3(1.65f, 0.09f, 0.09f), yellowMat, false);
            CreateLocalBox("Head_Road", lamp.transform, new Vector3(-1.55f, 6.38f, 0f), new Vector3(0.42f, 0.08f, 0.22f), whiteMat, false);
            CreateLocalBox("Head_Lot", lamp.transform, new Vector3(1.55f, 6.38f, 0f), new Vector3(0.42f, 0.08f, 0.22f), darkMat, false);
        }

        // -------------------------------------------------------------------
        // 3-SECTION BEIGE/SAND FENCE (ALL OF CALLE GARDENIAS TO SE ENTRANCE)
        // -------------------------------------------------------------------

        private static void BuildThreeSectionBeigeGardeniasFence(
            Transform parent, Vector2 pStart, Vector2 pCorner1, Vector2 pCorner2, List<Vector2> gardPts,
            Material steelMat, Material meshMat, Material darkMat, Material bollardBlackMat, Material bollardSilverMat)
        {
            var grp = new GameObject("Fence_Gardenias_Beige_Root");
            grp.transform.SetParent(parent);

            var fVerts = new List<Vector3>();
            var fTris = new List<int>();
            var fUvs = new List<Vector2>();
            var mVerts = new List<Vector3>();
            var mTris = new List<int>();
            var mUvs = new List<Vector2>();

            const float baseY = SidewalkTopY;
            const float fenceH = 2.18f;

            // TRAMO 1: pStart (18.45, 41.15) -> pCorner1 (20.20, 35.60) running SSE out into plaza!
            // Continuous solid beige privacy mesh + metal spear tips + narrow pedestrian door (NO obstructing bollards!)
            AppendBeigeSolidRun(fVerts, fTris, fUvs, mVerts, mTris, mUvs, grp.transform,
                "T1", new List<Vector2> { pStart, pCorner1 }, fenceH, baseY, addSpears: true, bayLen: 1.94f);
            // Pedestrian door frame detail along first ~1.15m near East turnstile pier
            Vector2 t1Dir = (pCorner1 - pStart).normalized;
            CreateOrientedBox("T1_PedDoor_Split", grp.transform, pStart + t1Dir * 1.15f, t1Dir, 0.06f, 0.08f, baseY + 0.05f, baseY + fenceH + 0.06f, darkMat, false);
            CreateOrientedBox("T1_PedDoor_Latch", grp.transform, pStart + t1Dir * 1.04f, t1Dir, 0.14f, 0.10f, baseY + 0.96f, baseY + 1.04f, darkMat, false);

            // TRAMO 2: pCorner1 -> pCorner2 (DIAGONAL double vehicular gate, NO spear tips, horizontal open glimpse band!)
            BuildDiagonalDoubleGate(grp.transform, pCorner1, pCorner2, 2.28f, baseY, steelMat, meshMat, darkMat);

            // TRAMO 3: gardPts (X = 26.40 .. 72.50 along ALL of Calle Gardenias to SE parking entrance!)
            // Continuous solid beige privacy mesh (no horizontal slit!) + spear tips along top
            AppendBeigeSolidRun(fVerts, fTris, fUvs, mVerts, mTris, mUvs, grp.transform,
                "T3", gardPts, fenceH, baseY, addSpears: true, bayLen: 2.65f);

            // Combine Tramo 1 & Tramo 3 steel frames/spears and privacy mesh into 2 clean draw calls
            CreateCombinedMeshChild("BeigeFence_SteelFrame_Combined", grp.transform, fVerts, fTris, fUvs, steelMat);
            CreateCombinedMeshChild("BeigeFence_PrivacyMesh_Combined", grp.transform, mVerts, mTris, mUvs, meshMat);
        }

        private static void AppendBeigeSolidRun(
            List<Vector3> fVerts, List<int> fTris, List<Vector2> fUvs,
            List<Vector3> mVerts, List<int> mTris, List<Vector2> mUvs,
            Transform colParent, string prefix, List<Vector2> rawPts, float height, float baseY, bool addSpears, float bayLen)
        {
            List<Vector2> posts = ResampleByArcLength(rawPts, bayLen);
            if (posts.Count < 2) return;

            for (int i = 0; i < posts.Count - 1; i++)
            {
                Vector2 a = posts[i], b = posts[i + 1];
                float len = Vector2.Distance(a, b);
                if (len < 0.20f) continue;
                Vector2 dir = (b - a).normalized;
                Vector2 mid = 0.5f * (a + b);

                // Post + pyramidal finial cap
                AppendOrientedBox(fVerts, fTris, fUvs, a, dir, 0.09f, 0.09f, baseY, baseY + height + 0.14f);
                AppendOrientedBox(fVerts, fTris, fUvs, a, dir, 0.125f, 0.125f, baseY + height + 0.14f, baseY + height + 0.22f);

                // Top, mid & bottom rails
                AppendOrientedBox(fVerts, fTris, fUvs, mid, dir, len, 0.06f, baseY + height - 0.06f, baseY + height);
                AppendOrientedBox(fVerts, fTris, fUvs, mid, dir, len, 0.045f, baseY + height * 0.50f - 0.025f, baseY + height * 0.50f + 0.025f);
                AppendOrientedBox(fVerts, fTris, fUvs, mid, dir, len, 0.06f, baseY + 0.05f, baseY + 0.11f);

                // Solid continuous beige privacy mesh panel (no open horizontal slit!)
                AppendOrientedBox(mVerts, mTris, mUvs, mid, dir, len - 0.06f, 0.026f, baseY + 0.11f, baseY + height - 0.06f);

                // Metal spear tips (puntas de lanza) along top of Tramo 1 & Tramo 3
                if (addSpears)
                {
                    int spears = Mathf.Max(2, Mathf.FloorToInt(len / 0.24f));
                    for (int k = 1; k < spears; k++)
                    {
                        Vector2 sp = Vector2.Lerp(a, b, (float)k / spears);
                        AppendOrientedBox(fVerts, fTris, fUvs, sp, dir, 0.026f, 0.026f, baseY + height, baseY + height + 0.16f);
                        AppendOrientedBox(fVerts, fTris, fUvs, sp, dir, 0.055f, 0.032f, baseY + height + 0.11f, baseY + height + 0.18f);
                    }
                }

                // Lightweight invisible BoxCollider per bay
                var col = new GameObject($"{prefix}_Col_{i}");
                col.transform.SetParent(colParent);
                col.transform.position = new Vector3(mid.x, baseY + height * 0.5f, mid.y);
                col.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0f);
                col.AddComponent<BoxCollider>().size = new Vector3(0.10f, height, len);
            }

            // Final end post
            Vector2 last = posts[posts.Count - 1];
            Vector2 lastDir = (last - posts[posts.Count - 2]).normalized;
            AppendOrientedBox(fVerts, fTris, fUvs, last, lastDir, 0.10f, 0.10f, baseY, baseY + height + 0.16f);
            AppendOrientedBox(fVerts, fTris, fUvs, last, lastDir, 0.14f, 0.14f, baseY + height + 0.16f, baseY + height + 0.25f);
        }

        private static void BuildDiagonalDoubleGate(
            Transform parent, Vector2 pA, Vector2 pB, float height, float baseY,
            Material steelMat, Material meshMat, Material darkMat)
        {
            var g = new GameObject("T2_Diagonal_DoubleGate");
            g.transform.SetParent(parent);

            Vector2 dir = (pB - pA).normalized;
            float totalLen = Vector2.Distance(pA, pB);
            Vector2 mid = 0.5f * (pA + pB);

            // Tall corner posts with pyramidal caps matching Photos 2 & 3
            CreateBeigePost("GatePost_NW", g.transform, pA, height + 0.22f, steelMat);
            CreateBeigePost("GatePost_SE", g.transform, pB, height + 0.22f, steelMat);

            // Two large rectangular vehicular gate leaves (NO spear tips on top!)
            float leafLen = (totalLen - 0.14f) * 0.5f;
            float botPanelTop = baseY + height * 0.43f;
            float topPanelBot = baseY + height * 0.55f;

            for (int leaf = 0; leaf < 2; leaf++)
            {
                Vector2 lc = leaf == 0
                    ? pA + dir * (0.05f + leafLen * 0.5f)
                    : pB - dir * (0.05f + leafLen * 0.5f);

                CreateOrientedBox($"Leaf{leaf}_BotRail", g.transform, lc, dir, leafLen, 0.07f, baseY + 0.06f, baseY + 0.13f, steelMat, true);
                CreateOrientedBox($"Leaf{leaf}_TopRail", g.transform, lc, dir, leafLen, 0.075f, baseY + height - 0.07f, baseY + height, steelMat, false);
                CreateOrientedBox($"Leaf{leaf}_MidLo", g.transform, lc, dir, leafLen, 0.055f, botPanelTop, botPanelTop + 0.045f, steelMat, false);
                CreateOrientedBox($"Leaf{leaf}_MidHi", g.transform, lc, dir, leafLen, 0.055f, topPanelBot - 0.045f, topPanelBot, steelMat, false);

                // Solid lower & upper beige privacy mesh leaves leaving middle open glimpse band
                CreateOrientedBox($"Leaf{leaf}_MeshLo", g.transform, lc, dir, leafLen - 0.08f, 0.028f, baseY + 0.13f, botPanelTop, meshMat, true);
                CreateOrientedBox($"Leaf{leaf}_MeshHi", g.transform, lc, dir, leafLen - 0.08f, 0.028f, topPanelBot, baseY + height - 0.07f, meshMat, true);

                // Subtle dark vertical inner bars visible right inside the horizontal glimpse band
                int bars = Mathf.Max(3, Mathf.FloorToInt(leafLen / 0.28f));
                for (int b = 1; b < bars; b++)
                {
                    Vector2 bp = lc + dir * (Mathf.Lerp(-leafLen * 0.46f, leafLen * 0.46f, (float)b / bars));
                    CreateOrientedBox($"Leaf{leaf}_Bar_{b}", g.transform, bp, dir, 0.022f, 0.022f, botPanelTop, topPanelBot, darkMat, false);
                }
            }

            // Center vertical meeting stile
            CreateOrientedBox("Gate_CenterMeet", g.transform, mid, dir, 0.09f, 0.09f, baseY + 0.06f, baseY + height + 0.04f, steelMat, true);
        }

        private static void CreateCombinedMeshChild(string name, Transform parent, List<Vector3> verts, List<int> tris, List<Vector2> uvs, Material mat)
        {
            if (verts.Count == 0 || tris.Count == 0) return;
            var mesh = new Mesh { name = name + "_Mesh", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreateSimpleBollard(string name, Transform parent, Vector3 basePos, Material blackMat, Material silverMat)
        {
            var r = new GameObject(name);
            r.transform.SetParent(parent);
            r.transform.position = basePos;
            var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            p.transform.SetParent(r.transform, false);
            p.transform.localPosition = new Vector3(0f, 0.44f, 0f);
            p.transform.localScale = new Vector3(0.12f, 0.44f, 0.12f);
            p.GetComponent<MeshRenderer>().sharedMaterial = blackMat;
            var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            b.transform.SetParent(r.transform, false);
            b.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            b.transform.localScale = new Vector3(0.126f, 0.045f, 0.126f);
            b.GetComponent<MeshRenderer>().sharedMaterial = silverMat;
            UnityEngine.Object.DestroyImmediate(b.GetComponent<Collider>());
        }

        // -------------------------------------------------------------------
        // MATURE LEAFY TREE BEHIND FENCE CORNER (PHOTOS 1-3)
        // -------------------------------------------------------------------

        private static void BuildCornerTree(Transform parent, Vector2 posXZ, Material concreteMat, Material trunkMat, Material foliageMat, Material foliageLightMat)
        {
            var tree = new GameObject("Parking_CornerTree_MainBldg");
            tree.transform.SetParent(parent);
            tree.transform.position = new Vector3(posXZ.x, LotTopY, posXZ.y);

            // Low concrete planter ring around tree base
            var curb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            curb.name = "Tree_PlanterRing";
            curb.transform.SetParent(tree.transform, false);
            curb.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            curb.transform.localScale = new Vector3(1.50f, 0.11f, 1.50f);
            curb.GetComponent<MeshRenderer>().sharedMaterial = concreteMat;

            // Main organic trunk
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Tree_Trunk";
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            trunk.transform.localRotation = Quaternion.Euler(4f, 15f, -5f);
            trunk.transform.localScale = new Vector3(0.36f, 1.55f, 0.36f);
            trunk.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;

            // 4 forked upper limbs leaning gently above the beige fence
            (Vector3 pos, Vector3 rot, Vector3 scl)[] limbs =
            {
                (new Vector3(-0.35f, 2.85f, -0.25f), new Vector3(-24f, 18f,  26f), new Vector3(0.18f, 1.05f, 0.18f)),
                (new Vector3( 0.40f, 2.95f, -0.20f), new Vector3(-18f, -15f,-28f), new Vector3(0.17f, 1.00f, 0.17f)),
                (new Vector3(-0.15f, 3.15f,  0.30f), new Vector3( 22f, 12f,  14f), new Vector3(0.15f, 0.90f, 0.15f)),
                (new Vector3( 0.28f, 3.25f, -0.55f), new Vector3(-32f, 8f, -18f), new Vector3(0.14f, 0.95f, 0.14f))
            };
            for (int i = 0; i < limbs.Length; i++)
            {
                var l = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                l.name = $"Tree_Limb_{i}";
                l.transform.SetParent(tree.transform, false);
                l.transform.localPosition = limbs[i].pos;
                l.transform.localRotation = Quaternion.Euler(limbs[i].rot);
                l.transform.localScale = limbs[i].scl;
                l.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;
                UnityEngine.Object.DestroyImmediate(l.GetComponent<Collider>());
            }

            // 18 varied irregular olive/sage canopy clusters (natural asymmetric silhouette matching real tree!)
            (Vector3 pos, Vector3 rot, Vector3 scl, bool light)[] blobs =
            {
                (new Vector3( 0.00f, 4.55f, -0.15f), new Vector3( 8f,  15f, -5f), new Vector3(1.95f, 1.25f, 1.80f), false),
                (new Vector3(-1.15f, 4.10f, -0.45f), new Vector3(-10f, 42f, 12f), new Vector3(1.65f, 1.10f, 1.45f), true),
                (new Vector3( 1.25f, 4.25f, -0.35f), new Vector3( 12f,-25f, -8f), new Vector3(1.60f, 1.05f, 1.50f), false),
                (new Vector3(-0.65f, 5.25f, -0.55f), new Vector3(-6f,  70f, 10f), new Vector3(1.55f, 1.05f, 1.35f), true),
                (new Vector3( 0.85f, 5.15f, -0.05f), new Vector3( 14f, 18f,-12f), new Vector3(1.45f, 1.00f, 1.30f), true),
                (new Vector3(-0.05f, 5.80f, -0.25f), new Vector3( 4f, -38f,  6f), new Vector3(1.50f, 0.95f, 1.40f), false),
                (new Vector3(-1.75f, 4.45f,  0.05f), new Vector3(-16f, 22f, 18f), new Vector3(1.30f, 0.95f, 1.15f), false),
                (new Vector3( 1.65f, 4.65f, -0.80f), new Vector3( 9f,  55f,-14f), new Vector3(1.35f, 0.92f, 1.25f), true),
                (new Vector3( 0.25f, 3.95f, -1.15f), new Vector3(-12f,-15f,  7f), new Vector3(1.45f, 0.98f, 1.20f), false),
                (new Vector3(-0.85f, 4.75f,  0.65f), new Vector3( 11f, 33f, -9f), new Vector3(1.35f, 0.95f, 1.20f), true),
                (new Vector3( 0.65f, 4.40f,  0.60f), new Vector3(-7f, -48f, 11f), new Vector3(1.28f, 0.90f, 1.18f), false),
                (new Vector3(-1.35f, 5.10f, -0.95f), new Vector3( 15f, 10f,-16f), new Vector3(1.20f, 0.85f, 1.10f), true),
                (new Vector3( 1.25f, 5.45f, -0.55f), new Vector3(-14f, 65f,  8f), new Vector3(1.15f, 0.82f, 1.05f), false),
                (new Vector3(-0.35f, 3.85f,  0.95f), new Vector3( 8f, -20f, 12f), new Vector3(1.25f, 0.88f, 1.10f), false),
                (new Vector3( 0.40f, 6.05f,  0.15f), new Vector3(-9f,  30f, -6f), new Vector3(1.10f, 0.78f, 1.00f), true),
                (new Vector3(-0.95f, 5.75f,  0.25f), new Vector3( 12f,-52f, 10f), new Vector3(1.05f, 0.75f, 0.98f), false),
                (new Vector3( 1.95f, 4.10f, -0.10f), new Vector3(-11f, 14f,-15f), new Vector3(1.05f, 0.78f, 0.95f), true),
                (new Vector3(-0.20f, 4.95f, -1.35f), new Vector3( 7f,  44f,  9f), new Vector3(1.22f, 0.84f, 1.05f), true)
            };
            for (int i = 0; i < blobs.Length; i++)
            {
                var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                f.name = $"Tree_Foliage_{i}";
                f.transform.SetParent(tree.transform, false);
                f.transform.localPosition = blobs[i].pos;
                f.transform.localRotation = Quaternion.Euler(blobs[i].rot);
                f.transform.localScale = blobs[i].scl;
                f.GetComponent<MeshRenderer>().sharedMaterial = blobs[i].light ? foliageLightMat : foliageMat;
                UnityEngine.Object.DestroyImmediate(f.GetComponent<Collider>());
            }
        }

        private static void CreateBeigePost(string name, Transform parent, Vector2 p, float height, Material steelMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(p.x, SidewalkTopY + height * 0.5f, p.y);
            go.transform.localScale = new Vector3(0.085f, height, 0.085f);
            go.GetComponent<MeshRenderer>().sharedMaterial = steelMat;

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = $"{name}_Cap";
            cap.transform.SetParent(parent);
            cap.transform.position = new Vector3(p.x, SidewalkTopY + height + 0.055f, p.y);
            cap.transform.localScale = new Vector3(0.115f, 0.11f, 0.115f);
            cap.GetComponent<MeshRenderer>().sharedMaterial = steelMat;
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        /// <summary>
        /// Combines all posts, horizontal rails, and vertical steel pickets (every 0.22m)
        /// into a single crisp mesh per fence run (transparent, zero stem wall, 1 draw call).
        /// </summary>
        private static void BuildDarkVerticalBarFence(
            Transform parent, string groupName, List<Vector2> pts, float height, Material darkMat, float baseY)
        {
            List<Vector2> posts = ResampleByArcLength(pts, 2.60f);
            if (posts.Count < 2) return;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            for (int i = 0; i < posts.Count - 1; i++)
            {
                Vector2 a = posts[i], b = posts[i + 1];
                float len = Vector2.Distance(a, b);
                if (len < 0.15f) continue;
                Vector2 dir = (b - a).normalized;
                Vector2 mid = 0.5f * (a + b);

                // Post at a
                AppendOrientedBox(verts, tris, uvs, a, dir, 0.075f, 0.075f, baseY, baseY + height + 0.06f);
                // Top, mid & bottom rails
                AppendOrientedBox(verts, tris, uvs, mid, dir, len, 0.05f, baseY + height - 0.05f, baseY + height);
                AppendOrientedBox(verts, tris, uvs, mid, dir, len, 0.04f, baseY + height * 0.50f - 0.02f, baseY + height * 0.50f + 0.02f);
                AppendOrientedBox(verts, tris, uvs, mid, dir, len, 0.045f, baseY + 0.08f, baseY + 0.13f);

                // Thin vertical pickets every 0.22m
                int pickets = Mathf.Max(2, Mathf.FloorToInt(len / 0.22f));
                for (int k = 1; k < pickets; k++)
                {
                    Vector2 pp = Vector2.Lerp(a, b, (float)k / pickets);
                    AppendOrientedBox(verts, tris, uvs, pp, dir, 0.024f, 0.024f, baseY + 0.10f, baseY + height - 0.02f);
                }
            }
            // Final post
            Vector2 last = posts[posts.Count - 1];
            Vector2 lastDir = (last - posts[posts.Count - 2]).normalized;
            AppendOrientedBox(verts, tris, uvs, last, lastDir, 0.08f, 0.08f, baseY, baseY + height + 0.08f);

            var mesh = new Mesh { name = groupName + "_Mesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(groupName);
            go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = darkMat;
            // Lightweight invisible rail collision segment
            for (int i = 0; i < posts.Count - 1; i++)
            {
                Vector2 a = posts[i], b = posts[i + 1];
                float len = Vector2.Distance(a, b);
                if (len < 0.2f) continue;
                var col = new GameObject($"Col_{i}");
                col.transform.SetParent(go.transform);
                col.transform.position = new Vector3(0.5f * (a.x + b.x), baseY + height * 0.5f, 0.5f * (a.y + b.y));
                col.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2((b - a).x, (b - a).y) * Mathf.Rad2Deg, 0f);
                var bc = col.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.10f, height, len);
            }
        }

            // 9C. Replaced static dark metal fence + open gate leaf helper with aligned beige privacy-mesh fence
        private static void BuildAlignedAbasoloBeigeFence(
            Transform parent, List<Vector2> abaPts, Material steelMat, Material meshMat, float baseY)
        {
            var grp = new GameObject("Fence_Abasolo_Beige_Root");
            grp.transform.SetParent(parent);

            var fVerts = new List<Vector3>();
            var fTris = new List<int>();
            var fUvs = new List<Vector2>();
            var mVerts = new List<Vector3>();
            var mTris = new List<int>();
            var mUvs = new List<Vector2>();

            AppendBeigeSolidRun(fVerts, fTris, fUvs, mVerts, mTris, mUvs, grp.transform,
                "AbaBeige", abaPts, height: 2.18f, baseY: baseY, addSpears: true, bayLen: 2.65f);

            CreateCombinedMeshChild("AbaBeigeFence_SteelFrame_Combined", grp.transform, fVerts, fTris, fUvs, steelMat);
            CreateCombinedMeshChild("AbaBeigeFence_PrivacyMesh_Combined", grp.transform, mVerts, mTris, mUvs, meshMat);
        }

        private static void ComputeAlignedEastGatePosts(
            List<Vector2> gardPenInner, List<Vector2> abaSwInner, float preferredSouthX,
            out Vector2 southPostXZ, out Vector2 northPostXZ)
        {
            float maxGardX = gardPenInner[gardPenInner.Count - 1].x;
            float maxAbaX = abaSwInner[abaSwInner.Count - 1].x;
            float southX = Mathf.Min(preferredSouthX, maxGardX - 0.35f);
            southPostXZ = new Vector2(southX, EvalPolyZAtX(gardPenInner, southX));

            // Find the perpendicular point across the driveway on abaSwInner
            int sIdx = FindClosestIndexByX(gardPenInner, southX);
            Vector2 gardTan = ComputeTangent(gardPenInner, sIdx);
            Vector2 crossDir = new Vector2(-gardTan.y, gardTan.x).normalized;
            if (crossDir.y < 0f) crossDir = -crossDir; // point North toward Abasolo

            // Intersect ray (southPostXZ + t * crossDir) with abaSwInner polyline segments
            bool found = false;
            Vector2 bestHit = new Vector2(Mathf.Min(southX + 4.0f, maxAbaX - 0.35f), EvalPolyZAtX(abaSwInner, Mathf.Min(southX + 4.0f, maxAbaX - 0.35f)));
            for (int i = 0; i < abaSwInner.Count - 1; i++)
            {
                Vector2 a = abaSwInner[i];
                Vector2 b = abaSwInner[i + 1];
                Vector2 seg = b - a;
                float denom = crossDir.x * seg.y - crossDir.y * seg.x;
                if (Mathf.Abs(denom) < 1e-5f) continue;
                Vector2 diff = a - southPostXZ;
                float tRay = (diff.x * seg.y - diff.y * seg.x) / denom;
                float uSeg = (diff.x * crossDir.y - diff.y * crossDir.x) / denom;
                if (tRay > 2.0f && uSeg >= 0f && uSeg <= 1f)
                {
                    bestHit = a + seg * uSeg;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                // Clamp cleanly along abaSwInner near its east end and re-verify reasonable span
                float nx = Mathf.Min(maxAbaX - 0.60f, southX + 5.5f);
                bestHit = new Vector2(nx, EvalPolyZAtX(abaSwInner, nx));
            }
            northPostXZ = bestHit;
        }

        private static void BuildEastMainDoubleGates(
            Transform parent, Vector2 southPostXZ, Vector2 northPostXZ,
            Material beigeSteelMat, Material beigeMeshMat, Material gateIronMat, Material concreteMat, Material noParkingSignMat,
            out MyVirtualCommunity.Client.World.StorefrontDoorScheduleController southCtrl,
            out MyVirtualCommunity.Client.World.StorefrontDoorScheduleController northCtrl)
        {
            var root = new GameObject("EastParking_MainGate_Root");
            root.transform.SetParent(parent);

            const float baseY = LotTopY;       // 0.020f
            const float gateBotY = 0.09f;      // realistic ~7cm ground clearance matching real photo
            const float gateTopY = 2.34f;      // 2.25m tall leaves
            const float postTopY = 2.48f;
            const float postGap = 0.14f;
            const float centerSeam = 0.06f;

            Vector2 gateDir = (northPostXZ - southPostXZ).normalized; // South -> North across driveway
            float totalSpan = Vector2.Distance(southPostXZ, northPostXZ);
            float leafLen = Mathf.Max(1.5f, (totalSpan - postGap * 2f - centerSeam) * 0.5f);

            // Inward normal pointing WEST into the parking lot
            Vector2 inwardXZ = new Vector2(-gateDir.y, gateDir.x);
            if (inwardXZ.x > 0f) inwardXZ = -inwardXZ;

            // Compute exact inward swing sign mathematically:
            // For a hinge frame whose local +Z = forwardDir, +Y rotation turns +Z toward +X (Vector3.Cross(Up, forwardDir))
            Vector3 sFwd3 = new Vector3(gateDir.x, 0f, gateDir.y);
            Vector3 sRight3 = Vector3.Cross(Vector3.up, sFwd3);
            Vector3 inward3 = new Vector3(inwardXZ.x, 0f, inwardXZ.y);
            float southSwingSign = Vector3.Dot(sRight3, inward3) >= 0f ? 1f : -1f;
            float southOpenYaw = 95f * southSwingSign;

            Vector3 nFwd3 = -sFwd3;
            Vector3 nRight3 = Vector3.Cross(Vector3.up, nFwd3);
            float northSwingSign = Vector3.Dot(nRight3, inward3) >= 0f ? 1f : -1f;
            float northOpenYaw = 95f * northSwingSign;

            // Heavy outer hinge posts + concrete footing collars
            BuildGateHingePost("EastParking_GatePost_South", root.transform, southPostXZ, baseY, postTopY, beigeSteelMat, concreteMat);
            BuildGateHingePost("EastParking_GatePost_North", root.transform, northPostXZ, baseY, postTopY, beigeSteelMat, concreteMat);

            // Safe interior bounds inside the East parking lot so a player inside isn't trapped at 5:00 PM
            float gateMinX = Mathf.Min(southPostXZ.x, northPostXZ.x);
            float safeMinX = 19.2f;
            float safeMaxX = gateMinX - 0.6f;
            float safeMinZ = 31.8f;
            float safeMaxZ = 60.5f;
            Vector3 safeCenter = new Vector3(0.5f * (safeMinX + safeMaxX), 2.0f, 0.5f * (safeMinZ + safeMaxZ));
            Vector3 safeSize = new Vector3(Mathf.Max(4f, safeMaxX - safeMinX), 5.0f, Mathf.Max(4f, safeMaxZ - safeMinZ));

            // South hinged leaf (local +Z points South -> North)
            Vector2 southHingeXZ = southPostXZ + gateDir * postGap;
            southCtrl = BuildSingleOrnamentalGateLeaf(
                root.transform, "EastParking_MainGate_SouthHingeFrame", "EastParking_MainGate_SouthPivot",
                southHingeXZ, sFwd3, baseY, leafLen, gateBotY, gateTopY, southOpenYaw,
                safeCenter, safeSize, beigeSteelMat, beigeMeshMat, gateIronMat, noParkingSignMat,
                flipSignFacingOutward: southSwingSign > 0f);

            // North hinged leaf (local +Z points North -> South)
            Vector2 northHingeXZ = northPostXZ - gateDir * postGap;
            northCtrl = BuildSingleOrnamentalGateLeaf(
                root.transform, "EastParking_MainGate_NorthHingeFrame", "EastParking_MainGate_NorthPivot",
                northHingeXZ, nFwd3, baseY, leafLen, gateBotY, gateTopY, northOpenYaw,
                safeCenter, safeSize, beigeSteelMat, beigeMeshMat, gateIronMat, noParkingSignMat,
                flipSignFacingOutward: northSwingSign > 0f);

            // Verify in logs that swinging OPEN moves both leaf tips strictly WEST (INWARD into lot!)
            southCtrl.SetClosedImmediate(false);
            Vector3 sOpenTip = southCtrl.transform.TransformPoint(new Vector3(0f, 1.0f, leafLen));
            southCtrl.SetClosedImmediate(true);
            northCtrl.SetClosedImmediate(false);
            Vector3 nOpenTip = northCtrl.transform.TransformPoint(new Vector3(0f, 1.0f, leafLen));
            northCtrl.SetClosedImmediate(true);

            Debug.Log($"[EastOfficialsParking] Built East Double Gates: span={totalSpan:F2}m, leafLen={leafLen:F2}m, " +
                      $"southOpenYaw={southOpenYaw:F0}° (tipX {sOpenTip.x:F2} < hingeX {southHingeXZ.x:F2}), " +
                      $"northOpenYaw={northOpenYaw:F0}° (tipX {nOpenTip.x:F2} < hingeX {northHingeXZ.x:F2}).");
        }

        private static void BuildGateHingePost(
            string name, Transform parent, Vector2 posXZ, float baseY, float topY, Material steelMat, Material concreteMat)
        {
            var grp = new GameObject(name);
            grp.transform.SetParent(parent);
            grp.transform.position = new Vector3(posXZ.x, 0f, posXZ.y);

            float h = topY - baseY;
            CreateLocalBox($"{name}_Steel", grp.transform, new Vector3(0f, baseY + h * 0.5f, 0f), new Vector3(0.14f, h, 0.14f), steelMat, true);
            CreateLocalBox($"{name}_Cap", grp.transform, new Vector3(0f, topY + 0.045f, 0f), new Vector3(0.19f, 0.09f, 0.19f), steelMat, false);
            CreateLocalBox($"{name}_Footing", grp.transform, new Vector3(0f, baseY + 0.07f, 0f), new Vector3(0.24f, 0.14f, 0.24f), concreteMat, true);
        }

        private static MyVirtualCommunity.Client.World.StorefrontDoorScheduleController BuildSingleOrnamentalGateLeaf(
            Transform parent, string frameName, string pivotName,
            Vector2 hingeXZ, Vector3 closedForwardDir, float baseY, float leafLen,
            float gateBotY, float gateTopY, float openLocalYaw,
            Vector3 safeCenter, Vector3 safeSize,
            Material beigeSteelMat, Material beigeMeshMat, Material gateIronMat, Material noParkingSignMat,
            bool flipSignFacingOutward)
        {
            var frame = new GameObject(frameName);
            frame.transform.SetParent(parent);
            frame.transform.position = new Vector3(hingeXZ.x, baseY, hingeXZ.y);
            frame.transform.rotation = Quaternion.LookRotation(closedForwardDir, Vector3.up);

            var pivot = new GameObject(pivotName);
            pivot.transform.SetParent(frame.transform, false);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.identity;

            // Single clean blocking BoxCollider owned by StorefrontDoorScheduleController
            var colGo = new GameObject("GateLeaf_MainCollider");
            colGo.transform.SetParent(pivot.transform, false);
            float h = gateTopY - gateBotY;
            colGo.transform.localPosition = new Vector3(0f, gateBotY + h * 0.5f, leafLen * 0.5f);
            var leafCol = colGo.AddComponent<BoxCollider>();
            leafCol.size = new Vector3(0.12f, h, leafLen);

            // Frame steel & wrought-iron ornament combined meshes (local space: hinge at Z=0, leaf ends at Z=leafLen)
            var frameVerts = new List<Vector3>();
            var frameTris = new List<int>();
            var frameUvs = new List<Vector2>();

            var ironVerts = new List<Vector3>();
            var ironTris = new List<int>();
            var ironUvs = new List<Vector2>();

            var meshVerts = new List<Vector3>();
            var meshTris = new List<int>();
            var meshUvs = new List<Vector2>();

            float botRailLo = gateBotY;
            float botRailHi = gateBotY + 0.06f;
            float botFriezeTop = gateBotY + 0.24f;
            float midLoBot = 0.94f;
            float midLoTop = 0.99f;
            float midHiBot = 1.30f;
            float midHiTop = 1.35f;
            float topFriezeBot = gateTopY - 0.24f;
            float topRailLo = gateTopY - 0.06f;
            float topRailHi = gateTopY;

            // Perimeter frame stiles & horizontal rails
            AppendLocalBox(frameVerts, frameTris, frameUvs, new Vector3(0f, gateBotY + h * 0.5f, 0.035f), new Vector3(0.07f, h, 0.07f));
            AppendLocalBox(frameVerts, frameTris, frameUvs, new Vector3(0f, gateBotY + h * 0.5f, leafLen - 0.035f), new Vector3(0.07f, h, 0.07f));
            AppendLocalBox(frameVerts, frameTris, frameUvs, new Vector3(0f, 0.5f * (botRailLo + botRailHi), leafLen * 0.5f), new Vector3(0.065f, 0.06f, leafLen));
            AppendLocalBox(frameVerts, frameTris, frameUvs, new Vector3(0f, botFriezeTop, leafLen * 0.5f), new Vector3(0.045f, 0.035f, leafLen));
            AppendLocalBox(frameVerts, frameTris, frameUvs, new Vector3(0f, 0.5f * (midLoBot + midLoTop), leafLen * 0.5f), new Vector3(0.055f, 0.05f, leafLen));
            AppendLocalBox(frameVerts, frameTris, frameUvs, new Vector3(0f, 0.5f * (midHiBot + midHiTop), leafLen * 0.5f), new Vector3(0.055f, 0.05f, leafLen));
            AppendLocalBox(frameVerts, frameTris, frameUvs, new Vector3(0f, topFriezeBot, leafLen * 0.5f), new Vector3(0.045f, 0.035f, leafLen));
            AppendLocalBox(frameVerts, frameTris, frameUvs, new Vector3(0f, 0.5f * (topRailLo + topRailHi), leafLen * 0.5f), new Vector3(0.065f, 0.06f, leafLen));

            // Beige privacy-mesh backing panels leaving open horizontal glimpse band (0.99 .. 1.30m)
            float loPanelH = midLoBot - botRailHi;
            AppendLocalBox(meshVerts, meshTris, meshUvs, new Vector3(0f, botRailHi + loPanelH * 0.5f, leafLen * 0.5f), new Vector3(0.022f, loPanelH, leafLen - 0.10f));
            float hiPanelH = topRailLo - midHiTop;
            AppendLocalBox(meshVerts, meshTris, meshUvs, new Vector3(0f, midHiTop + hiPanelH * 0.5f, leafLen * 0.5f), new Vector3(0.022f, hiPanelH, leafLen - 0.10f));

            // Vertical wrought-iron pickets every ~0.18m across full leaf width
            int pickets = Mathf.Max(6, Mathf.FloorToInt((leafLen - 0.12f) / 0.18f));
            for (int k = 1; k < pickets; k++)
            {
                float z = Mathf.Lerp(0.08f, leafLen - 0.08f, (float)k / pickets);
                AppendLocalBox(ironVerts, ironTris, ironUvs, new Vector3(0f, gateBotY + h * 0.5f, z), new Vector3(0.038f, h - 0.08f, 0.018f));
            }

            // Ornamental top & bottom circle frieze rings (O O O O) matching real photo
            const float ringR = 0.072f;
            int ringCount = Mathf.Max(4, Mathf.FloorToInt((leafLen - 0.16f) / (ringR * 2.30f)));
            for (int r = 0; r < ringCount; r++)
            {
                float rz = Mathf.Lerp(0.16f, leafLen - 0.16f, (float)r / Mathf.Max(1, ringCount - 1));
                AppendLocalRing(ironVerts, ironTris, ironUvs, 0f, botRailHi + 0.09f, rz, ringR, 0.016f, 0.046f, 10);
                AppendLocalRing(ironVerts, ironTris, ironUvs, 0f, topRailLo - 0.09f, rz, ringR, 0.016f, 0.046f, 10);
            }

            // Twin sweeping curved X-arch iron ribs across full leaf height & width (mirrored arches!)
            const int arcSegs = 22;
            for (int s = 0; s < arcSegs; s++)
            {
                float t0 = (float)s / arcSegs;
                float t1 = (float)(s + 1) / arcSegs;
                float z0 = Mathf.Lerp(0.06f, leafLen - 0.06f, t0);
                float z1 = Mathf.Lerp(0.06f, leafLen - 0.06f, t1);
                float arch0 = Mathf.Sin(t0 * Mathf.PI);
                float arch1 = Mathf.Sin(t1 * Mathf.PI);

                // Lower sweeping arch (rises from bottom corners toward mid-top)
                float yLo0 = Mathf.Lerp(botRailHi + 0.12f, midHiTop + 0.25f, arch0);
                float yLo1 = Mathf.Lerp(botRailHi + 0.12f, midHiTop + 0.25f, arch1);
                AppendLocalBeamBetween(ironVerts, ironTris, ironUvs, new Vector3(0f, yLo0, z0), new Vector3(0f, yLo1, z1), 0.048f, 0.022f);

                // Upper inverted sweeping arch (dips from top corners toward mid-bottom)
                float yHi0 = Mathf.Lerp(topRailLo - 0.12f, midLoBot - 0.25f, arch0);
                float yHi1 = Mathf.Lerp(topRailLo - 0.12f, midLoBot - 0.25f, arch1);
                AppendLocalBeamBetween(ironVerts, ironTris, ironUvs, new Vector3(0f, yHi0, z0), new Vector3(0f, yHi1, z1), 0.048f, 0.022f);
            }

            CreateCombinedMeshChild("Leaf_BeigeFrame_Combined", pivot.transform, frameVerts, frameTris, frameUvs, beigeSteelMat);
            CreateCombinedMeshChild("Leaf_IronOrnament_Combined", pivot.transform, ironVerts, ironTris, ironUvs, gateIronMat);
            CreateCombinedMeshChild("Leaf_BeigeMesh_Combined", pivot.transform, meshVerts, meshTris, meshUvs, beigeMeshMat);

            // Crisp double-sided "NO ESTACIONARSE" sign mounted centered on the upper panel
            const float signSize = 0.56f;
            float signY = 1.64f;
            float signZ = leafLen * 0.5f;
            // Face +X side
            var signPos = GameObject.CreatePrimitive(PrimitiveType.Quad);
            signPos.name = "Leaf_NoEstacionarse_SignA";
            signPos.transform.SetParent(pivot.transform, false);
            signPos.transform.localPosition = new Vector3(0.044f, signY, signZ);
            signPos.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            signPos.transform.localScale = new Vector3(signSize, signSize, 1f);
            signPos.GetComponent<MeshRenderer>().sharedMaterial = noParkingSignMat;
            UnityEngine.Object.DestroyImmediate(signPos.GetComponent<Collider>());

            // Face -X side
            var signNeg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            signNeg.name = "Leaf_NoEstacionarse_SignB";
            signNeg.transform.SetParent(pivot.transform, false);
            signNeg.transform.localPosition = new Vector3(-0.044f, signY, signZ);
            signNeg.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            signNeg.transform.localScale = new Vector3(signSize, signSize, 1f);
            signNeg.GetComponent<MeshRenderer>().sharedMaterial = noParkingSignMat;
            UnityEngine.Object.DestroyImmediate(signNeg.GetComponent<Collider>());

            // Wire authoritative World Core schedule controller (Mon-Fri 08:00-17:00, closed weekends)
            var ctrl = pivot.AddComponent<MyVirtualCommunity.Client.World.StorefrontDoorScheduleController>();
            ctrl.linkedBusinessId = "government:bridge-east-offices-parking";
            ctrl.businessStatusPollIntervalSeconds = 5.0f;
            ctrl.closedLocalYaw = 0.0f;
            ctrl.openLocalYaw = openLocalYaw;
            ctrl.swingSpeedDegreesPerSecond = 55.0f;
            ctrl.doorLeafCollider = leafCol;
            ctrl.protectPlayerInteriorExit = true;
            ctrl.interiorSafeBoundsCenter = safeCenter;
            ctrl.interiorSafeBoundsSize = safeSize;
            ctrl.controlInteriorLighting = false;
            ctrl.SetClosedImmediate(true);

            return ctrl;
        }

        private static void AppendLocalBox(List<Vector3> verts, List<int> tris, List<Vector2> uvs, Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3 p000 = center + new Vector3(-h.x, -h.y, -h.z);
            Vector3 p001 = center + new Vector3(-h.x, -h.y,  h.z);
            Vector3 p010 = center + new Vector3(-h.x,  h.y, -h.z);
            Vector3 p011 = center + new Vector3(-h.x,  h.y,  h.z);
            Vector3 p100 = center + new Vector3( h.x, -h.y, -h.z);
            Vector3 p101 = center + new Vector3( h.x, -h.y,  h.z);
            Vector3 p110 = center + new Vector3( h.x,  h.y, -h.z);
            Vector3 p111 = center + new Vector3( h.x,  h.y,  h.z);

            AddQuad(verts, tris, uvs, p111, p011, p001, p101); // +Z (outward LH CW)
            AddQuad(verts, tris, uvs, p010, p110, p100, p000); // -Z (outward LH CW)
            AddQuad(verts, tris, uvs, p110, p111, p101, p100); // +X (outward LH CW)
            AddQuad(verts, tris, uvs, p011, p010, p000, p001); // -X (outward LH CW)
            AddQuad(verts, tris, uvs, p010, p011, p111, p110); // +Y (outward LH CW)
            AddQuad(verts, tris, uvs, p001, p000, p100, p101); // -Y (outward LH CW)
        }

        private static void AppendLocalBeamBetween(
            List<Vector3> verts, List<int> tris, List<Vector2> uvs,
            Vector3 a, Vector3 b, float widthX, float thicknessYZ)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 1e-4f) return;
            dir /= len;
            Vector3 perp = new Vector3(0f, dir.z, -dir.y).normalized * (thicknessYZ * 0.5f);
            Vector3 xOff = new Vector3(widthX * 0.5f, 0f, 0f);

            Vector3 aL0 = a - xOff - perp, aL1 = a - xOff + perp, aR0 = a + xOff - perp, aR1 = a + xOff + perp;
            Vector3 bL0 = b - xOff - perp, bL1 = b - xOff + perp, bR0 = b + xOff - perp, bR1 = b + xOff + perp;

            AddQuad(verts, tris, uvs, bR0, aR0, aR1, bR1); // +X (outward LH CW)
            AddQuad(verts, tris, uvs, aL0, bL0, bL1, aL1); // -X (outward LH CW)
            AddQuad(verts, tris, uvs, aR1, aL1, bL1, bR1); // +perp (outward LH CW)
            AddQuad(verts, tris, uvs, aL0, aR0, bR0, bL0); // -perp (outward LH CW)
        }

        private static void AppendLocalRing(
            List<Vector3> verts, List<int> tris, List<Vector2> uvs,
            float cx, float cy, float cz, float radius, float thickness, float widthX, int segs)
        {
            for (int i = 0; i < segs; i++)
            {
                float a0 = (Mathf.PI * 2f * i) / segs;
                float a1 = (Mathf.PI * 2f * (i + 1)) / segs;
                Vector3 p0 = new Vector3(cx, cy + Mathf.Sin(a0) * radius, cz + Mathf.Cos(a0) * radius);
                Vector3 p1 = new Vector3(cx, cy + Mathf.Sin(a1) * radius, cz + Mathf.Cos(a1) * radius);
                AppendLocalBeamBetween(verts, tris, uvs, p0, p1, widthX, thickness);
            }
        }

        private static Material GetOrCreateNoEstacionarseSignMat()
        {
            const string texDir = "Assets/GeneratedTextures";
            const string texPath = "Assets/GeneratedTextures/T_EastParking_NoEstacionarse.png";
            const string matPath = "Assets/Settings/BridgeParking_NoEstacionarseSign.mat";

            if (!Directory.Exists(texDir)) Directory.CreateDirectory(texDir);

            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];

            Color bg = new Color(0.95f, 0.95f, 0.94f, 1f);
            Color border = new Color(0.14f, 0.14f, 0.15f, 1f);
            Color red = new Color(0.76f, 0.10f, 0.10f, 1f);
            Color black = new Color(0.08f, 0.08f, 0.09f, 1f);

            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;
            float outerR = size * 0.40f;
            float innerR = size * 0.305f;
            float slashHalfW = size * 0.045f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color c = bg;
                    // Thin outer dark border frame
                    int edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    if (edge >= 14 && edge <= 20)
                    {
                        c = border;
                    }

                    // Bold black sans-serif 'E'
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);
                    bool inE = false;
                    // Vertical spine
                    if (nx >= -0.24f && nx <= -0.10f && ny >= -0.34f && ny <= 0.34f) inE = true;
                    // Top bar
                    if (nx >= -0.24f && nx <= 0.23f && ny >= 0.21f && ny <= 0.34f) inE = true;
                    // Middle bar
                    if (nx >= -0.24f && nx <= 0.19f && ny >= -0.06f && ny <= 0.07f) inE = true;
                    // Bottom bar
                    if (nx >= -0.24f && nx <= 0.23f && ny >= -0.34f && ny <= -0.21f) inE = true;
                    if (inE) c = black;

                    // Bold red prohibition circle & diagonal slash (top-left to bottom-right)
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    bool onRing = dist >= innerR && dist <= outerR;
                    // Diagonal slash y = -x => |(dx + dy)| / sqrt(2) <= slashHalfW
                    bool onSlash = dist <= outerR && (Mathf.Abs(dx + dy) * 0.70710678f <= slashHalfW);
                    if (onRing || onSlash) c = red;

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            var importedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            Material mat = UpdateOrCreateLitMat(matPath, Color.white, 0.0f, 0.05f);
            ApplyMatteNoRim(mat);
            if (importedTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", importedTex);
                mat.mainTexture = importedTex;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ApplyMatteNoRim(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.05f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0f);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(mat);
        }

        // -------------------------------------------------------------------
        // TWO WHITE PARKING SHADE CANOPIES (CARPAS) INSIDE WIDE ABASOLO SIDEWALK
        // -------------------------------------------------------------------

        private static void BuildParkingCanopies(
            Transform parent, List<Vector2> abaInner,
            Material canopyWhiteMat, Material darkFrameMat, Material stainlessMat, Material whiteStripeMat)
        {
            var grp = new GameObject("Parking_ShadeCanopies_Root");
            grp.transform.SetParent(parent);

            // Carpa 1: Smaller NW canopy tucked East of 1-story SE annex (X = 38.0 .. 45.6) clear of dark fence
            BuildCanopySegment("Carpa_1_NW", grp.transform, abaInner,
                38.0f, 45.6f, 4.75f, 0.75f, 3.05f, 3.50f,
                canopyWhiteMat, darkFrameMat, stainlessMat, whiteStripeMat, stalls: 3, out _, out _, out _, out _);

            // Carpa 2: Shortened two-segment bent canopy (SE ends at X=65.0 leaving wide open asymmetric entrance!)
            BuildCanopySegment("Carpa_2A_Mid", grp.transform, abaInner,
                46.6f, 56.0f, 5.80f, 0.60f, 3.05f, 3.68f,
                canopyWhiteMat, darkFrameMat, stainlessMat, whiteStripeMat, stalls: 4,
                out Vector2 aHighEnd, out Vector2 aLowEnd, out _, out _);
            BuildCanopySegment("Carpa_2B_East", grp.transform, abaInner,
                55.6f, 65.0f, 5.80f, 0.60f, 3.05f, 3.68f,
                canopyWhiteMat, darkFrameMat, stainlessMat, whiteStripeMat, stalls: 4,
                out _, out _, out Vector2 bHighStart, out Vector2 bLowStart);

            // Seamless hip roof infill closing the triangular outer wedge between Carpa_2A & Carpa_2B
            BuildSlopedRoofQuad("Carpa_2_BendInfill", grp.transform, aHighEnd, bHighStart, bLowStart, aLowEnd, 3.68f, 3.05f, canopyWhiteMat);
        }

        private static void BuildCanopySegment(
            string name, Transform parent, List<Vector2> abaInner,
            float xStart, float xEnd, float depth, float northInset, float lowY, float highY,
            Material roofMat, Material frameMat, Material steelMat, Material whiteStripeMat, int stalls,
            out Vector2 highEndXZ, out Vector2 lowEndXZ, out Vector2 highStartXZ, out Vector2 lowStartXZ)
        {
            highEndXZ = lowEndXZ = highStartXZ = lowStartXZ = Vector2.zero;
            int i0 = FindClosestIndexByX(abaInner, xStart);
            int i1 = FindClosestIndexByX(abaInner, xEnd);
            if (i1 <= i0) return;

            Vector2 p0 = abaInner[i0];
            Vector2 p1 = abaInner[i1];
            Vector2 chord = p1 - p0;
            float len = chord.magnitude;
            if (len < 2.0f) return;

            Vector2 tan = chord / len;
            Vector2 inward = new Vector2(tan.y, -tan.x).normalized;
            if (inward.y > 0f) inward = -inward;

            float maxChordBulgeInward = 0f;
            for (int k = i0; k <= i1; k++)
            {
                float d = Vector2.Dot(abaInner[k] - p0, inward);
                if (d > maxChordBulgeInward) maxChordBulgeInward = d;
            }

            Vector2 center = 0.5f * (p0 + p1) + inward * (maxChordBulgeInward + northInset + depth * 0.5f);
            float yaw = Mathf.Atan2(-tan.x, -tan.y) * Mathf.Rad2Deg;

            // Export world corners for seamless bend infill
            Vector2 halfTan = tan * (len * 0.5f);
            Vector2 halfOut = -inward * (depth * 0.5f);
            highStartXZ = center - halfTan + halfOut;
            lowStartXZ = center - halfTan - halfOut;
            highEndXZ = center + halfTan + halfOut;
            lowEndXZ = center + halfTan - halfOut;

            var seg = new GameObject(name);
            seg.transform.SetParent(parent);
            seg.transform.position = new Vector3(center.x, 0f, center.y);
            seg.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            float midY = 0.5f * (lowY + highY);
            float pitchDeg = Mathf.Atan2(highY - lowY, depth) * Mathf.Rad2Deg;

            var deck = CreateLocalBox($"{name}_Roof", seg.transform,
                new Vector3(0f, midY, 0f), new Vector3(depth, 0.09f, len), roofMat, false);
            deck.transform.localRotation = Quaternion.Euler(0f, 0f, pitchDeg);

            var trimFront = CreateLocalBox($"{name}_TrimFront", seg.transform,
                new Vector3(-depth * 0.5f, lowY, 0f), new Vector3(0.08f, 0.14f, len + 0.06f), frameMat, false);
            trimFront.transform.localRotation = Quaternion.Euler(0f, 0f, pitchDeg);
            var trimBack = CreateLocalBox($"{name}_TrimBack", seg.transform,
                new Vector3(depth * 0.5f, highY, 0f), new Vector3(0.08f, 0.14f, len + 0.06f), frameMat, false);
            trimBack.transform.localRotation = Quaternion.Euler(0f, 0f, pitchDeg);

            int cols = Mathf.Max(2, Mathf.CeilToInt(len / 4.2f) + 1);
            for (int c = 0; c < cols; c++)
            {
                float zLocal = Mathf.Lerp(-len * 0.45f, len * 0.45f, (float)c / (cols - 1));
                CreateLocalBox($"{name}_ColBack_{c}", seg.transform,
                    new Vector3(depth * 0.40f, 0.5f * (LotTopY + highY), zLocal),
                    new Vector3(0.11f, highY - LotTopY, 0.11f), steelMat, true);
                CreateLocalBox($"{name}_ColFront_{c}", seg.transform,
                    new Vector3(-depth * 0.36f, 0.5f * (LotTopY + lowY), zLocal),
                    new Vector3(0.11f, lowY - LotTopY, 0.11f), steelMat, true);
                var purlin = CreateLocalBox($"{name}_Rafter_{c}", seg.transform,
                    new Vector3(0f, midY - 0.08f, zLocal),
                    new Vector3(depth * 0.94f, 0.10f, 0.09f), frameMat, false);
                purlin.transform.localRotation = Quaternion.Euler(0f, 0f, pitchDeg);
            }

            CreateLocalBox($"{name}_GirderBack", seg.transform,
                new Vector3(depth * 0.40f, highY - 0.12f, 0f), new Vector3(0.10f, 0.12f, len * 0.92f), frameMat, false);
            CreateLocalBox($"{name}_GirderFront", seg.transform,
                new Vector3(-depth * 0.36f, lowY - 0.12f, 0f), new Vector3(0.10f, 0.12f, len * 0.92f), frameMat, false);

            float stallW = len / Mathf.Max(1, stalls);
            for (int s = 0; s <= stalls; s++)
            {
                float zOff = -len * 0.5f + s * stallW;
                var stripe = CreateLocalBox($"{name}_StallLine_{s}", seg.transform,
                    new Vector3(0f, PaintY, zOff), new Vector3(depth - 0.35f, 0.005f, 0.12f), whiteStripeMat, false);
                stripe.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void BuildSlopedRoofQuad(string name, Transform parent,
            Vector2 hA, Vector2 hB, Vector2 lB, Vector2 lA, float highY, float lowY, Material mat)
        {
            const float t = 0.09f;
            Vector3[] top =
            {
                new Vector3(hA.x, highY + t * 0.5f, hA.y),
                new Vector3(hB.x, highY + t * 0.5f, hB.y),
                new Vector3(lB.x, lowY + t * 0.5f, lB.y),
                new Vector3(lA.x, lowY + t * 0.5f, lA.y)
            };
            Vector3[] bot =
            {
                new Vector3(hA.x, highY - t * 0.5f, hA.y),
                new Vector3(hB.x, highY - t * 0.5f, hB.y),
                new Vector3(lB.x, lowY - t * 0.5f, lB.y),
                new Vector3(lA.x, lowY - t * 0.5f, lA.y)
            };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            // Top face
            for (int i = 0; i < 4; i++) { verts.Add(top[i]); uvs.Add(new Vector2(top[i].x, top[i].z) * 0.25f); }
            tris.Add(0); tris.Add(1); tris.Add(2);
            tris.Add(0); tris.Add(2); tris.Add(3);
            // Bottom face
            for (int i = 0; i < 4; i++) { verts.Add(bot[i]); uvs.Add(new Vector2(bot[i].x, bot[i].z) * 0.25f); }
            tris.Add(4); tris.Add(6); tris.Add(5);
            tris.Add(4); tris.Add(7); tris.Add(6);

            var mesh = new Mesh { name = name + "_Mesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // -------------------------------------------------------------------
        // INTERIOR STALL MARKINGS (2 ADA BLUE + NW BATTERY + PARALLEL BAY)
        // -------------------------------------------------------------------

        private static void BuildAdaBlueStalls(
            Transform parent, List<Vector2> gardInner,
            Material blueMat, Material whiteStripeMat, Material yellowStripeMat)
        {
            var grp = new GameObject("Parking_ADA_BlueStalls");
            grp.transform.SetParent(parent);

            const float stallW = 2.65f;
            const float aisleW = 1.35f;
            const float stallLen = 4.90f;
            float baseZ = 32.35f;
            float startX = 27.6f;

            float gardZ = EvalPolyZAtX(gardInner, startX);
            if (baseZ < gardZ + 0.90f) baseZ = gardZ + 0.90f;

            CreateFlatPaintRect("ADA_Stall1_Blue", grp.transform, startX, startX + stallW, baseZ, baseZ + stallLen, blueMat);
            CreateFlatPaintRect("ADA_Stall1_BorderL", grp.transform, startX - 0.10f, startX, baseZ, baseZ + stallLen, whiteStripeMat);
            CreateFlatPaintRect("ADA_Stall1_BorderBack", grp.transform, startX - 0.10f, startX + stallW + 0.10f, baseZ + stallLen, baseZ + stallLen + 0.10f, whiteStripeMat);
            CreateWheelchairGlyph("ADA_Glyph1", grp.transform, startX + stallW * 0.5f, baseZ + stallLen * 0.5f, whiteStripeMat);

            float ax0 = startX + stallW;
            float ax1 = ax0 + aisleW;
            for (float hz = baseZ + 0.25f; hz < baseZ + stallLen - 0.15f; hz += 0.60f)
                CreateFlatPaintRect($"ADA_AisleHatch_{hz:F1}", grp.transform, ax0 + 0.06f, ax1 - 0.06f, hz, hz + 0.14f, yellowStripeMat);
            CreateFlatPaintRect("ADA_AisleBorderL", grp.transform, ax0, ax0 + 0.09f, baseZ, baseZ + stallLen, yellowStripeMat);
            CreateFlatPaintRect("ADA_AisleBorderR", grp.transform, ax1 - 0.09f, ax1, baseZ, baseZ + stallLen, yellowStripeMat);

            float s2x = ax1;
            CreateFlatPaintRect("ADA_Stall2_Blue", grp.transform, s2x, s2x + stallW, baseZ, baseZ + stallLen, blueMat);
            CreateFlatPaintRect("ADA_Stall2_BorderR", grp.transform, s2x + stallW, s2x + stallW + 0.10f, baseZ, baseZ + stallLen, whiteStripeMat);
            CreateFlatPaintRect("ADA_Stall2_BorderBack", grp.transform, s2x - 0.10f, s2x + stallW + 0.10f, baseZ + stallLen, baseZ + stallLen + 0.10f, whiteStripeMat);
            CreateWheelchairGlyph("ADA_Glyph2", grp.transform, s2x + stallW * 0.5f, baseZ + stallLen * 0.5f, whiteStripeMat);
        }

        private static void CreateWheelchairGlyph(string name, Transform parent, float cx, float cz, Material whiteMat)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent);
            float gy = PaintY + 0.004f;
            // Hollow octagonal-feel wheel ring using 4 crisp thin bars (replaces clunky solid white square!)
            float wx = cx - 0.14f, wz = cz - 0.18f, wr = 0.21f, bt = 0.06f;
            CreateBox($"{name}_WheelTop", g.transform, wx - wr, wx + wr * 0.45f, gy, gy + 0.003f, wz + wr - bt, wz + wr, whiteMat, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            CreateBox($"{name}_WheelBot", g.transform, wx - wr, wx + wr, gy, gy + 0.003f, wz - wr, wz - wr + bt, whiteMat, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            CreateBox($"{name}_WheelL", g.transform, wx - wr, wx - wr + bt, gy, gy + 0.003f, wz - wr, wz + wr, whiteMat, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            CreateBox($"{name}_WheelR", g.transform, wx + wr - bt, wx + wr, gy, gy + 0.003f, wz - wr, wz + wr * 0.15f, whiteMat, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Backrest/torso, head, seat, leg & tiny footplate
            CreateBox($"{name}_Torso", g.transform, cx - 0.06f, cx + 0.04f, gy, gy + 0.003f, cz - 0.01f, cz + 0.40f, whiteMat, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var head = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            head.name = $"{name}_Head";
            head.transform.SetParent(g.transform, false);
            head.transform.position = new Vector3(cx - 0.01f, gy + 0.0015f, cz + 0.54f);
            head.transform.localScale = new Vector3(0.20f, 0.0015f, 0.20f);
            var hmr = head.GetComponent<MeshRenderer>();
            hmr.sharedMaterial = whiteMat;
            hmr.shadowCastingMode = ShadowCastingMode.Off;
            UnityEngine.Object.DestroyImmediate(head.GetComponent<Collider>());

            CreateBox($"{name}_Seat", g.transform, cx - 0.06f, cx + 0.30f, gy, gy + 0.003f, cz - 0.03f, cz + 0.07f, whiteMat, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            CreateBox($"{name}_Leg", g.transform, cx + 0.22f, cx + 0.32f, gy, gy + 0.003f, cz - 0.32f, cz + 0.07f, whiteMat, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            CreateBox($"{name}_Foot", g.transform, cx + 0.22f, cx + 0.39f, gy, gy + 0.003f, cz - 0.34f, cz - 0.26f, whiteMat, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildInteriorBatteryAndParallelStalls(Transform parent, List<Vector2> gardInner, Material whiteStripeMat)
        {
            var grp = new GameObject("Parking_InteriorStalls");
            grp.transform.SetParent(parent);

            // Short battery stalls in the NW courtyard facing the dark Gardenias fence (X = 35.5 .. 45.5)
            var nwSub = TrimPolylineXRange(gardInner, 35.5f, 45.5f);
            var nwSamples = ResampleByArcLength(nwSub, 2.65f);
            for (int i = 0; i < nwSamples.Count; i++)
            {
                Vector2 p = nwSamples[i];
                Vector2 tan = ComputeTangent(nwSamples, i);
                Vector2 inward = new Vector2(-tan.y, tan.x).normalized;
                Vector2 mid = p + inward * 2.55f;
                CreateOrientedFlatStrip($"NW_Battery_{i}", grp.transform, mid, inward, 4.60f, 0.12f, 0.005f, whiteStripeMat);
            }

            // Uninterrupted parallel curbside bays along the newly STRAIGHTENED dark Gardenias fence (X = 47.5 .. 65.5)
            BuildParallelRun(grp.transform, "ParBay", TrimPolylineXRange(gardInner, 47.5f, 65.5f), 5.00f, whiteStripeMat);
        }

        private static void BuildParallelRun(Transform parent, string prefix, List<Vector2> sub, float step, Material whiteStripeMat)
        {
            if (sub.Count < 2) return;
            var samples = ResampleByArcLength(sub, step);
            for (int i = 0; i < samples.Count - 1; i++)
            {
                Vector2 a = samples[i], b = samples[i + 1];
                float segLen = Vector2.Distance(a, b);
                if (segLen < 1.5f) continue;
                Vector2 tan = (b - a).normalized;
                Vector2 inward = new Vector2(-tan.y, tan.x).normalized;
                Vector2 mid = 0.5f * (a + b) + inward * 2.40f;
                CreateOrientedFlatStrip($"{prefix}_Outer_{i}", parent, mid, tan, segLen * 0.90f, 0.12f, 0.005f, whiteStripeMat);
                CreateOrientedFlatStrip($"{prefix}_Tick_{i}", parent, a + inward * 1.25f, inward, 2.30f, 0.12f, 0.005f, whiteStripeMat);
            }
            if (samples.Count >= 2)
            {
                Vector2 last = samples[samples.Count - 1];
                Vector2 tan = (last - samples[samples.Count - 2]).normalized;
                Vector2 inward = new Vector2(-tan.y, tan.x).normalized;
                CreateOrientedFlatStrip($"{prefix}_EndTick", parent, last + inward * 1.25f, inward, 2.30f, 0.12f, 0.005f, whiteStripeMat);
            }
        }

        // -------------------------------------------------------------------
        // VERIFICATION SCREENSHOTS
        // -------------------------------------------------------------------

        private static void RenderVerificationShots(
            Vector2 neCorner, Vector2 penNoseOuter, Vector2 abaDiagPt,
            Vector2 southGatePostXZ, Vector2 northGatePostXZ,
            MyVirtualCommunity.Client.World.StorefrontDoorScheduleController southGateCtrl,
            MyVirtualCommunity.Client.World.StorefrontDoorScheduleController northGateCtrl)
        {
            Directory.CreateDirectory(OutDir);

            // 1. High vertical/elevated angle matching upscaled reference (looking NW straight up Calle Gardenias)
            RenderShot(new Vector3(86.0f, 26.0f, -34.0f), new Vector3(44.0f, 1.5f, 16.0f),
                Path.Combine(OutDir, "01_upscale_angle_match.png"), fov: 50f);

            // 2. Top-down map overview
            RenderShot(new Vector3(49.0f, 78.0f, 16.0f), new Vector3(49.0f, 0.0f, 16.2f),
                Path.Combine(OutDir, "02_topdown_parking_overview.png"), fov: 54f);

            // 5. Av. Francisco Villa view into East entrance & aligned beige fences
            RenderShot(new Vector3(neCorner.x + 16.0f, 7.2f, -22.5f), new Vector3(64.0f, 1.8f, 12.0f),
                Path.Combine(OutDir, "05_asymmetric_entrance_and_abasolo_sidewalk.png"), fov: 58f);

            // 8. Street-level view from Av. Francisco Villa looking straight at CLOSED double gates (matches real photo!)
            Vector2 gateMid = 0.5f * (southGatePostXZ + northGatePostXZ);
            Vector2 gateDir = (northGatePostXZ - southGatePostXZ).normalized;
            Vector2 outwardXZ = new Vector2(gateDir.y, -gateDir.x);
            if (outwardXZ.x < 0f) outwardXZ = -outwardXZ; // point East toward Av. Francisco Villa
            float span = Vector2.Distance(southGatePostXZ, northGatePostXZ);
            float camDist = Mathf.Max(8.5f, span * 1.15f);
            Vector3 gateCamPos = new Vector3(gateMid.x + outwardXZ.x * camDist, 1.75f, gateMid.y + outwardXZ.y * camDist);
            Vector3 gateLookAt = new Vector3(gateMid.x, 1.25f, gateMid.y);

            southGateCtrl.SetClosedImmediate(true);
            northGateCtrl.SetClosedImmediate(true);
            RenderShot(gateCamPos, gateLookAt, Path.Combine(OutDir, "08_east_gate_closed_street.png"), fov: 55f);

            // 9. Same angle with both leaves swung OPEN INWARD (±95°) to verify zero clipping!
            southGateCtrl.SetClosedImmediate(false);
            northGateCtrl.SetClosedImmediate(false);
            RenderShot(gateCamPos, gateLookAt, Path.Combine(OutDir, "09_east_gate_open_inward_street.png"), fov: 55f);

            // 10. Elevated oblique aerial of East entrance showing both aligned beige side fences meeting gate posts
            RenderShot(new Vector3(gateMid.x + outwardXZ.x * 16.0f, 13.5f, gateMid.y + outwardXZ.y * 10.0f - 8.0f),
                new Vector3(gateMid.x - outwardXZ.x * 4.0f, 1.2f, gateMid.y),
                Path.Combine(OutDir, "10_east_gate_aerial_alignment.png"), fov: 55f);

            // Restore CLOSED rest pose in scene
            southGateCtrl.SetClosedImmediate(true);
            northGateCtrl.SetClosedImmediate(true);

            Debug.Log($"[EastOfficialsParking] Rendered verification PNGs (including East double gates closed/open/aerial) to {OutDir}");
        }

        private static void RenderShot(Vector3 camPos, Vector3 lookAt, string path, float fov = 55f)
        {
            var go = new GameObject("EastParkingVerifyCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 500f;
            go.transform.position = camPos;
            go.transform.LookAt(lookAt);

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;

            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(go);
        }

        // -------------------------------------------------------------------
        // POLYGON / EAR-CLIPPING / GEOMETRY HELPERS
        // -------------------------------------------------------------------

        private static List<Vector2> ClipPolylineXRangeAndFv(List<Vector2> raw, float minX, List<Vector2> fvWest, out Vector2 fvHit)
        {
            var outPts = new List<Vector2>();
            fvHit = raw[raw.Count - 1];
            for (int i = 0; i < raw.Count - 1; i++)
            {
                Vector2 a = raw[i], b = raw[i + 1];
                if (b.x < minX) continue;
                if (a.x < minX && b.x >= minX) a = Vector2.Lerp(a, b, Mathf.InverseLerp(a.x, b.x, minX));
                if (outPts.Count == 0) outPts.Add(a);

                float fvXb = EvalPolyXAtZ(fvWest, b.y);
                if (b.x >= fvXb)
                {
                    float fvXa = EvalPolyXAtZ(fvWest, a.y);
                    float da = a.x - fvXa, db = b.x - fvXb;
                    float t = Mathf.Abs(db - da) > 1e-5f ? Mathf.Clamp01(-da / (db - da)) : 0.5f;
                    fvHit = Vector2.Lerp(a, b, t);
                    outPts.Add(fvHit);
                    return CleanupCloseVertices(outPts, 0.08f);
                }
                outPts.Add(b);
            }
            if (outPts.Count > 0) fvHit = outPts[outPts.Count - 1];
            return CleanupCloseVertices(outPts, 0.08f);
        }

        private static List<Vector2> ExtractFvSegmentBetweenZ(List<Vector2> fvWest, float zHigh, float zLow, Vector2 neCorner, Vector2 seCorner)
        {
            var seg = new List<Vector2> { neCorner };
            for (int i = 0; i < fvWest.Count; i++)
                if (fvWest[i].y < zHigh - 0.1f && fvWest[i].y > zLow + 0.1f) seg.Add(fvWest[i]);
            seg.Add(seCorner);
            seg.Sort((a, b) => b.y.CompareTo(a.y));
            return CleanupCloseVertices(seg, 0.08f);
        }

        private static List<Vector2> OffsetPolylineNormal(List<Vector2> pts, float offsetMag, bool inwardLeft)
        {
            var res = new List<Vector2>(pts.Count);
            float sign = inwardLeft ? 1f : -1f;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 tan = ComputeTangent(pts, i);
                res.Add(pts[i] + new Vector2(-tan.y, tan.x).normalized * (sign * Mathf.Abs(offsetMag)));
            }
            return res;
        }

        private static List<Vector2> BuildClosedStripPoly(List<Vector2> a, List<Vector2> b)
        {
            var poly = new List<Vector2>(a.Count + b.Count);
            poly.AddRange(a);
            for (int i = b.Count - 1; i >= 0; i--) poly.Add(b[i]);
            return CleanupCloseVertices(poly, 0.05f);
        }

        private static List<Vector2> TrimPolylineMinX(List<Vector2> pts, float minX)
            => TrimPolylineXRange(pts, minX, float.MaxValue);

        private static List<Vector2> TrimPolylineMaxX(List<Vector2> pts, float maxX)
            => TrimPolylineXRange(pts, float.MinValue, maxX);

        private static List<Vector2> TrimPolylineXRange(List<Vector2> pts, float minX, float maxX)
        {
            var res = new List<Vector2>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                if (b.x < minX && a.x < minX) continue;
                if (a.x > maxX && b.x > maxX) break;
                if (a.x < minX && b.x >= minX) a = Vector2.Lerp(a, b, Mathf.InverseLerp(a.x, b.x, minX));
                if (a.x <= maxX && b.x > maxX)
                {
                    if (res.Count == 0) res.Add(a);
                    res.Add(Vector2.Lerp(a, b, Mathf.InverseLerp(a.x, b.x, maxX)));
                    break;
                }
                if (res.Count == 0) res.Add(a);
                res.Add(b);
            }
            return CleanupCloseVertices(res, 0.08f);
        }

        private static List<Vector2> ResampleByArcLength(List<Vector2> pts, float step)
        {
            var res = new List<Vector2>();
            if (pts == null || pts.Count == 0) return res;
            res.Add(pts[0]);
            float rem = 0f;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                float seg = Vector2.Distance(a, b);
                if (seg < 1e-4f) continue;
                float dist = step - rem;
                while (dist <= seg) { res.Add(Vector2.Lerp(a, b, dist / seg)); dist += step; }
                rem = (rem + seg) % step;
            }
            Vector2 last = pts[pts.Count - 1];
            if (Vector2.Distance(res[res.Count - 1], last) > 0.35f) res.Add(last);
            return res;
        }

        private static Vector2 ComputeTangent(List<Vector2> pts, int i)
        {
            if (pts.Count < 2) return Vector2.right;
            if (i == 0) return (pts[1] - pts[0]).normalized;
            if (i == pts.Count - 1) return (pts[i] - pts[i - 1]).normalized;
            Vector2 d = pts[i + 1] - pts[i - 1];
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.right;
        }

        private static float EvalPolyXAtZ(List<Vector2> pts, float targetZ)
        {
            float bestX = pts[0].x, bestDiff = float.MaxValue;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                if ((a.y >= targetZ && b.y <= targetZ) || (a.y <= targetZ && b.y >= targetZ))
                {
                    float dz = b.y - a.y;
                    return Mathf.Lerp(a.x, b.x, Mathf.Abs(dz) < 1e-6f ? 0f : (targetZ - a.y) / dz);
                }
                float d = Mathf.Abs(a.y - targetZ);
                if (d < bestDiff) { bestDiff = d; bestX = a.x; }
            }
            return bestX;
        }

        private static float EvalPolyZAtX(List<Vector2> pts, float targetX)
        {
            float bestZ = pts[0].y, bestDiff = float.MaxValue;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                if ((a.x <= targetX && b.x >= targetX) || (a.x >= targetX && b.x <= targetX))
                {
                    float dx = b.x - a.x;
                    return Mathf.Lerp(a.y, b.y, Mathf.Abs(dx) < 1e-6f ? 0f : (targetX - a.x) / dx);
                }
                float d = Mathf.Abs(a.x - targetX);
                if (d < bestDiff) { bestDiff = d; bestZ = a.y; }
            }
            return bestZ;
        }

        private static int FindClosestIndexByX(List<Vector2> pts, float targetX)
        {
            int best = 0; float bestD = float.MaxValue;
            for (int i = 0; i < pts.Count; i++)
            {
                float d = Mathf.Abs(pts[i].x - targetX);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private static List<Vector2> CleanupCloseVertices(List<Vector2> pts, float eps)
        {
            var outPts = new List<Vector2>(pts.Count);
            foreach (var p in pts)
                if (outPts.Count == 0 || Vector2.Distance(outPts[outPts.Count - 1], p) > eps) outPts.Add(p);
            if (outPts.Count > 2 && Vector2.Distance(outPts[0], outPts[outPts.Count - 1]) <= eps)
                outPts.RemoveAt(outPts.Count - 1);
            return outPts;
        }

        private static GameObject BuildExtrudedPolygon(
            string name, Transform parent, List<Vector2> rawPoly, float botY, float topY,
            Material mat, bool addCollider, float uvScale)
        {
            List<Vector2> poly = CleanupCloseVertices(rawPoly, 0.04f);
            if (poly.Count < 3) return null;

            float area = 0f;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                area += a.x * b.y - b.x * a.y;
            }
            if (area < 0f) poly.Reverse();

            List<int> topTris = EarClip(poly);
            if (topTris.Count < 3)
            {
                Debug.LogWarning($"[EastOfficialsParking] EarClip returned empty for {name} (pts={poly.Count}).");
                return null;
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i < poly.Count; i++) { verts.Add(new Vector3(poly[i].x, topY, poly[i].y)); uvs.Add(poly[i] * uvScale); }
            for (int i = 0; i < topTris.Count; i += 3) { tris.Add(topTris[i]); tris.Add(topTris[i + 2]); tris.Add(topTris[i + 1]); }

            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                int bi = verts.Count;
                verts.Add(new Vector3(a.x, topY, a.y));
                verts.Add(new Vector3(b.x, topY, b.y));
                verts.Add(new Vector3(b.x, botY, b.y));
                verts.Add(new Vector3(a.x, botY, a.y));
                float segL = Vector2.Distance(a, b);
                uvs.Add(new Vector2(0f, topY * uvScale));
                uvs.Add(new Vector2(segL * uvScale, topY * uvScale));
                uvs.Add(new Vector2(segL * uvScale, botY * uvScale));
                uvs.Add(new Vector2(0f, botY * uvScale));
                tris.Add(bi); tris.Add(bi + 1); tris.Add(bi + 2);
                tris.Add(bi); tris.Add(bi + 2); tris.Add(bi + 3);
            }

            var mesh = new Mesh { name = name + "_Mesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        private static List<int> EarClip(List<Vector2> poly)
        {
            var tris = new List<int>();
            var idx = new List<int>(poly.Count);
            for (int i = 0; i < poly.Count; i++) idx.Add(i);

            int guard = 0;
            while (idx.Count > 3 && guard < 4096)
            {
                guard++;
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int iPrev = idx[(i - 1 + idx.Count) % idx.Count];
                    int iCurr = idx[i];
                    int iNext = idx[(i + 1) % idx.Count];
                    Vector2 a = poly[iPrev], b = poly[iCurr], c = poly[iNext];
                    float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (cross <= 1e-6f) continue;

                    bool anyInside = false;
                    for (int j = 0; j < idx.Count; j++)
                    {
                        int k = idx[j];
                        if (k == iPrev || k == iCurr || k == iNext) continue;
                        if (PointInTri(poly[k], a, b, c)) { anyInside = true; break; }
                    }
                    if (!anyInside)
                    {
                        tris.Add(iPrev); tris.Add(iCurr); tris.Add(iNext);
                        idx.RemoveAt(i);
                        clipped = true;
                        break;
                    }
                }
                if (!clipped) break;
            }
            if (idx.Count == 3) { tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]); }
            return tris;
        }

        private static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b), d2 = Sign(p, b, c), d3 = Sign(p, c, a);
            return !(((d1 < -1e-6f) || (d2 < -1e-6f) || (d3 < -1e-6f)) && ((d1 > 1e-6f) || (d2 > 1e-6f) || (d3 > 1e-6f)));
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
            => (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);

        private static void AppendOrientedBox(
            List<Vector3> verts, List<int> tris, List<Vector2> uvs,
            Vector2 midXZ, Vector2 dirXZ, float len, float width, float y0, float y1)
        {
            Vector3 f = new Vector3(dirXZ.x, 0f, dirXZ.y).normalized * (len * 0.5f);
            Vector3 r = new Vector3(dirXZ.y, 0f, -dirXZ.x).normalized * (width * 0.5f);
            Vector3 c = new Vector3(midXZ.x, 0.5f * (y0 + y1), midXZ.y);
            Vector3 u = Vector3.up * (0.5f * (y1 - y0));

            Vector3 p000 = c - r - u - f, p001 = c - r - u + f, p010 = c - r + u - f, p011 = c - r + u + f;
            Vector3 p100 = c + r - u - f, p101 = c + r - u + f, p110 = c + r + u - f, p111 = c + r + u + f;

            AddQuad(verts, tris, uvs, p011, p111, p101, p001); // +f
            AddQuad(verts, tris, uvs, p110, p010, p000, p100); // -f
            AddQuad(verts, tris, uvs, p111, p110, p100, p101); // +r
            AddQuad(verts, tris, uvs, p010, p011, p001, p000); // -r
            AddQuad(verts, tris, uvs, p010, p011, p111, p110); // +u (CW looking down from +Y)
        }

        private static void AddQuad(List<Vector3> verts, List<int> tris, List<Vector2> uvs, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(0, 0));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        // -------------------------------------------------------------------
        // PRIMITIVE & MATERIAL HELPERS
        // -------------------------------------------------------------------

        private static GameObject CreateOrientedBox(
            string name, Transform parent, Vector2 midXZ, Vector2 dirXZ,
            float len, float width, float y0, float y1, Material mat, bool addCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(midXZ.x, 0.5f * (y0 + y1), midXZ.y);
            go.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dirXZ.x, dirXZ.y) * Mathf.Rad2Deg, 0f);
            go.transform.localScale = new Vector3(width, Mathf.Abs(y1 - y0), len);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!addCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void CreateOrientedFlatStrip(
            string name, Transform parent, Vector2 midXZ, Vector2 dirXZ,
            float len, float width, float h, Material mat)
        {
            var go = CreateOrientedBox(name, parent, midXZ, dirXZ, len, width, PaintY, PaintY + h, mat, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void CreateFlatPaintRect(string name, Transform parent, float x0, float x1, float z0, float z1, Material mat)
        {
            var go = CreateBox(name, parent, x0, x1, PaintY, PaintY + 0.004f, z0, z1, mat, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static GameObject CreateBox(
            string name, Transform parent, float x0, float x1, float y0, float y1, float z0, float z1,
            Material mat, bool addCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(0.5f * (x0 + x1), 0.5f * (y0 + y1), 0.5f * (z0 + z1));
            go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!addCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject CreateLocalBox(
            string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool addCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!addCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject FindInScene(string name)
        {
            var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in all)
                if (t != null && t.gameObject.name == name) return t.gameObject;
            return null;
        }

        private static Material LoadMat(string path, Color fallbackColor, float metallic, float smoothness)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            return GetOrCreateLitMat(path, new Color(fallbackColor.r, fallbackColor.g, fallbackColor.b, 1f), metallic, smoothness);
        }

        private static Material UpdateOrCreateLitMat(string path, Color color, float metallic, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) return GetOrCreateLitMat(path, color, metallic, smoothness);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateLitMat(string path, Color color, float metallic, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh) { name = Path.GetFileNameWithoutExtension(path) };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
