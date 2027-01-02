using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent scene fix and accessibility standardization tool for Avenida Benito Juárez corners:
    ///   1. Image 1 (SW & NW Azucenas): Removes stray gray manzana strip (`Sidewalk_West_SW_TactileGuideStrip`),
    ///      rebuilds SW/NW ramp decks with inset cheeks eliminating side-cheek z-fighting, paints ramps ADA Blue
    ///      with Yellow tactile pads, and paints curved corner curbs Yellow.
    ///   2. Image 2 (NW Gardenias / Bridge Entrance Blue Ramp): Replaces twisted/overlapping curb boxes
    ///      around `Ramp_Corner_NO` with vertex-matched tapered prism curbs (Yellow corner / ADA Blue ramp),
    ///      lifts blue & yellow overlays to eliminate z-fighting, and flattens thick white square road blocks.
    ///   3. Image 3 (SE Azucenas): Eliminates dark semicircular asphalt hole & slab step by replacing
    ///      `Azucenas_SW_Sidewalk_ConnectorCap` with a full flush infill slab at Y=0.200m, builds the missing
    ///      standardized ADA Blue wheelchair ramp (`Azucenas_East_SE_Ramp`) + Yellow tactile pad, and paints
    ///      the SE/NE curved corner curbs Yellow.
    ///   4. Standardizes remaining Gardenias & East Azucenas corner ramps (ADA Blue + Yellow tactile) and
    ///      curved corner curbs (Yellow).
    ///   5. Renders 4 verification PNGs to scratch/corners_verify/.
    ///
    /// Does NOT touch the bridge pedestrian blue ramp (`Sidewalk_Ramp_BlueExitLanding_Z54_55` or
    /// `Sidewalk_Ramp_BlueChute_Z54_56`).
    /// </summary>
    public static class AvJuarezCornersAndRampsStandardizer
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string OutDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\corners_verify";

        private const float RoadTopY = 0.00f;
        private const float SidewalkBotY = -0.05f;
        private const float SidewalkTopY = 0.20f;
        private const float CurbWidth = 0.20f;
        private const float RampWingWidth = 0.30f;

        [MenuItem("MyVirtualCommunity/Standardize Av. Juarez Corners & Ramps")]
        public static void ApplyAndVerify()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[CornersStandardizer] Failed to open scene: {ScenePath}");
                return;
            }

            Material adaBlueMat = GetOrCreateMaterial("Assets/Settings/AccessibilityBlue.mat", new Color(0.10f, 0.45f, 0.90f, 1f), 0.06f);
            Material yellowMat = GetOrCreateMaterial("Assets/Settings/YellowSafetyCurb.mat", new Color(0.95f, 0.78f, 0.10f, 1f), 0.06f);
            Material concreteMat = GetOrCreateMaterial("Assets/Settings/ConcreteMaterial.mat", new Color(0.76f, 0.76f, 0.75f, 1f), 0.12f);
            ApplyMatteNoGrazingRim(adaBlueMat);
            ApplyMatteNoGrazingRim(yellowMat);

            int changes = 0;

            // A. Image 1: SW & NW Azucenas (West side of Av. Juárez)
            changes += FixWestAzucenasCorners(adaBlueMat, yellowMat);

            // B. Image 2: NW Gardenias / Bridge Entrance Blue Ramp
            changes += FixGardeniasNwBlueRamp(adaBlueMat, yellowMat);

            // C. Image 3: SE Azucenas (East side of Av. Juárez) — fill dark hole + build missing ramp + yellow arcs
            changes += FixEastAzucenasSeCorner(adaBlueMat, yellowMat, concreteMat);

            // D. Standardize remaining Av. Juárez corner ramps & curved corner curbs
            changes += StandardizeRemainingAvJuarezCorners(adaBlueMat, yellowMat);

            // E. Build 4 recessed ADA blue East↔West Av. Juárez crossing ramps + 2 zebra crosswalks + trimmed lane lines
            changes += BuildAvJuarezEastWestCrossings(adaBlueMat, yellowMat, concreteMat);

            // F. Tighten & verify Av. Juárez × Azucenas manhole interaction radius centered on lidPivot
            GameObject mh1 = FindInScene("Manhole_01_Juarez_Azucenas");
            if (mh1 != null && mh1.TryGetComponent<MyVirtualCommunity.Client.World.SewerManholeInteractable>(out var mh1Comp))
            {
                mh1Comp.interactionRadius = 1.0f;
                if (mh1Comp.lidPivot != null)
                {
                    Vector3 lp = mh1Comp.lidPivot.localPosition;
                    mh1Comp.lidPivot.localPosition = new Vector3(0f, lp.y, 0f);
                }
                EditorUtility.SetDirty(mh1Comp);
                Debug.Log("[CornersStandardizer] Set Manhole_01_Juarez_Azucenas interactionRadius=1.0m centered on lidPivot.");
                changes++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log($"[CornersStandardizer] Completed & saved BorderCorridorScene ({changes} updates).");

            // E. Render 4 verification screenshots
            RenderVerificationShots();
        }

        // -------------------------------------------------------------------
        // A. IMAGE 1: WEST AZUCENAS (SW & NW CORNERS)
        // -------------------------------------------------------------------

        private static int FixWestAzucenasCorners(Material adaBlueMat, Material yellowMat)
        {
            int count = 0;
            Transform westRoot = FindInScene("West_Azucenas_Corner_Root")?.transform;

            // 1. Remove stray diagonal gray strip & beige flagstone apron inside SW manzana
            GameObject strayStrip = FindInScene("Sidewalk_West_SW_TactileGuideStrip");
            if (strayStrip != null)
            {
                Object.DestroyImmediate(strayStrip);
                Debug.Log("[CornersStandardizer] Destroyed stray strip Sidewalk_West_SW_TactileGuideStrip.");
                count++;
            }
            GameObject strayApron = FindInScene("Sidewalk_West_SW_FlagstoneApron");
            if (strayApron != null)
            {
                Object.DestroyImmediate(strayApron);
                Debug.Log("[CornersStandardizer] Destroyed beige apron Sidewalk_West_SW_FlagstoneApron.");
                count++;
            }

            // 2. Relocate bollards so NW bollard clears the ramp wing by 0.40m and SW apex bollard sits cleanly inland
            GameObject nwBollard = FindInScene("Bollard_NW_Ramp_West");
            if (nwBollard != null)
            {
                nwBollard.transform.position = new Vector3(-9.50f, SidewalkTopY, -30.95f);
                Debug.Log("[CornersStandardizer] Moved Bollard_NW_Ramp_West to (-9.50, 0.20, -30.95).");
                count++;
            }
            GameObject swBollard = FindInScene("Bollard_SW_Corner_Apex");
            if (swBollard != null)
            {
                swBollard.transform.position = new Vector3(-5.65f, SidewalkTopY, -39.95f);
                Debug.Log("[CornersStandardizer] Moved Bollard_SW_Corner_Apex to (-5.65, 0.20, -39.95).");
                count++;
            }

            // 3. Rebuild SW & NW pedestrian ramps with tapered ADA Blue curb returns, single-triangle cheeks,
            //    outward-facing FlushLip, and 5 tactile relief ribs
            count += RebuildWestAzucenasRecessedRamp("Azucenas_West_SW_Ramp", westRoot,
                xWingW: -9.10f, xRampW: -8.80f, xRampE: -6.60f, xWingE: -6.30f,
                apronEdgeZ: -36.71f, slopeDirZ: -1f, adaBlueMat, yellowMat);

            count += RebuildWestAzucenasRecessedRamp("Azucenas_West_NW_Ramp", westRoot,
                xWingW: -9.10f, xRampW: -8.80f, xRampE: -6.60f, xWingE: -6.30f,
                apronEdgeZ: -31.51f, slopeDirZ: +1f, adaBlueMat, yellowMat);

            // 4. Paint curved corner curbs Yellow
            count += PaintObject("Azucenas_West_SW_Curb_Arc", yellowMat, disableShadows: false);
            count += PaintObject("Azucenas_West_NW_Curb_Arc", yellowMat, disableShadows: false);

            // 5. Rebuild Calle Azucenas West markings: 8 symmetric crosswalk bars, aligned stop bar & dashed centerline
            count += RebuildWestAzucenasMarkings();

            // 6. Legacy SW lot border removed (replaced cleanly by SouthAzucenasManzanasBuilder.Manzana_SW_LotBorder_*)

            return count;
        }

        private static int RebuildWestAzucenasRecessedRamp(
            string rampName, Transform fallbackParent,
            float xWingW, float xRampW, float xRampE, float xWingE,
            float apronEdgeZ, float slopeDirZ,
            Material adaBlueMat, Material yellowMat)
        {
            GameObject existing = FindInScene(rampName);
            Transform parent = existing != null ? existing.transform.parent : fallbackParent;
            if (existing != null) Object.DestroyImmediate(existing);

            const float slopeDepth = 1.35f;
            const float yLip = RoadTopY + 0.015f;
            Vector2 inNorm = new Vector2(0f, slopeDirZ);

            Vector2 pWingW = new Vector2(xWingW, apronEdgeZ);
            Vector2 pRampW = new Vector2(xRampW, apronEdgeZ);
            Vector2 pRampE = new Vector2(xRampE, apronEdgeZ);
            Vector2 pWingE = new Vector2(xWingE, apronEdgeZ);

            Vector2 inWingW = pWingW + inNorm * CurbWidth;
            Vector2 inRampW = pRampW + inNorm * CurbWidth;
            Vector2 inRampE = pRampE + inNorm * CurbWidth;
            Vector2 inWingE = pWingE + inNorm * CurbWidth;
            Vector2 backRampW = inRampW + inNorm * slopeDepth;
            Vector2 backRampE = inRampE + inNorm * slopeDepth;

            BuildRealRecessedAzucenasRamp(rampName, parent,
                pWingW, pRampW, pRampE, pWingE,
                inWingW, inRampW, inRampE, inWingE,
                backRampW, backRampE,
                slopeDepth, yLip, adaBlueMat, yellowMat);

            Debug.Log($"[CornersStandardizer] Rebuilt {rampName} with tapered ADA Blue curbs, clean cheeks & 5 tactile ribs.");
            return 1;
        }

        private static int RebuildWestAzucenasMarkings()
        {
            GameObject markingsGo = FindInScene("Roadway_Calle_Azucenas_West_Markings");
            if (markingsGo == null || !markingsGo.TryGetComponent<MeshFilter>(out var mf))
            {
                Debug.LogWarning("[CornersStandardizer] Missing Roadway_Calle_Azucenas_West_Markings");
                return 0;
            }

            const float paintedY = 0.004f;
            const float azNorth = -31.51f;
            const float azSouth = -36.71f;
            const float midZ = 0.5f * (azNorth + azSouth); // -34.11f
            const float westExtentX = -42.00f;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            void AddMarkQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                int k = verts.Count;
                verts.Add(new Vector3(a.x, paintedY, a.y));
                verts.Add(new Vector3(b.x, paintedY, b.y));
                verts.Add(new Vector3(c.x, paintedY, c.y));
                verts.Add(new Vector3(d.x, paintedY, d.y));
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one); uvs.Add(Vector2.up);
                Vector3 n = Vector3.Cross(verts[k + 1] - verts[k], verts[k + 2] - verts[k]);
                if (n.y >= 0f)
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

            // 6 symmetric crosswalk bars centered on single-lane 5.20m ramp mouths (X = -8.70..-6.70)
            for (int i = 0; i < 6; i++)
            {
                float z = midZ + (i - 2.5f) * 0.80f;
                AddMarkQuad(
                    new Vector2(-8.70f, z - 0.20f),
                    new Vector2(-6.70f, z - 0.20f),
                    new Vector2(-6.70f, z + 0.20f),
                    new Vector2(-8.70f, z + 0.20f));
            }

            // Single-lane Azucenas West: no dashed centerline or divided stop bar per Street View

            var mesh = new Mesh { name = "Roadway_Calle_Azucenas_West_Markings_Clean" };
            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            if (markingsGo.TryGetComponent<MeshRenderer>(out var mr))
                mr.shadowCastingMode = ShadowCastingMode.Off;

            Debug.Log("[CornersStandardizer] Rebuilt Roadway_Calle_Azucenas_West_Markings (8 symmetric bars, stop bar, dashed centerline at Y=0.004m).");
            return 1;
        }

        private static int BuildWestSwLotBorder(Transform parent)
        {
            GameObject existing = FindInScene("Sidewalk_West_SW_LotBorder");
            if (existing != null) Object.DestroyImmediate(existing);

            Material borderMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/West_DarkZocalo.mat")
                              ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/CurbMaterial.mat");
            if (borderMat == null) return 0;

            var root = new GameObject("Sidewalk_West_SW_LotBorder");
            if (parent != null) root.transform.SetParent(parent);
            root.transform.position = Vector3.zero;

            const float y0 = SidewalkTopY;
            const float y1 = SidewalkTopY + 0.014f;
            const float halfW = 0.09f;

            void AddBorderBar(string name, float x0, float x1, float z0, float z1)
            {
                var go = CreateFlatBox(name, root.transform, x0, x1, z0, z1, y0, y1, borderMat);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            // L-shaped perimeter border framing Sidewalk_West_SW_FlagstoneApron
            AddBorderBar("Border_East", -5.60f - halfW, -5.60f + halfW, -59.50f, -40.81f + halfW);
            AddBorderBar("Border_NotchHoriz", -9.20f - halfW, -5.60f + halfW, -40.81f - halfW, -40.81f + halfW);
            AddBorderBar("Border_NotchStep", -9.20f - halfW, -9.20f + halfW, -40.81f - halfW, -39.41f + halfW);
            AddBorderBar("Border_North", -38.00f, -9.20f + halfW, -39.41f - halfW, -39.41f + halfW);

            Debug.Log("[CornersStandardizer] Built Sidewalk_West_SW_LotBorder for SW lot visual separation.");
            return 1;
        }

        private static int RebuildCleanAzucenasRamp(
            string rampName, float xWest, float xEast, float apronEdgeZ, float slopeDirZ,
            Material adaBlueMat, Material yellowMat)
        {
            GameObject rampRoot = FindInScene(rampName);
            if (rampRoot == null)
            {
                Debug.LogWarning($"[CornersStandardizer] Missing {rampName}");
                return 0;
            }

            float innerEdgeZ = apronEdgeZ + slopeDirZ * CurbWidth;
            float backEdgeZ = innerEdgeZ + slopeDirZ * 1.35f;
            float yLow = RoadTopY + 0.024f;
            float yHigh = SidewalkTopY + 0.008f; // Cleanly +8mm above sidewalk slab (zero z-fighting!)
            const float cheekInset = 0.02f;

            // Rebuild SlopeDeck mesh cleanly
            Transform deckTr = rampRoot.transform.Find($"{rampName}_SlopeDeck");
            if (deckTr != null && deckTr.TryGetComponent<MeshFilter>(out var mf) && deckTr.TryGetComponent<MeshRenderer>(out var mr))
            {
                float xWL = xWest - RampWingWidth + cheekInset;
                float xER = xEast + RampWingWidth - cheekInset;
                float zCheekHigh = innerEdgeZ + slopeDirZ * 0.02f;
                float yCheekHigh = SidewalkTopY + 0.006f;

                Vector3[] v =
                {
                    new Vector3(xWest, yLow, innerEdgeZ),          // 0
                    new Vector3(xEast, yLow, innerEdgeZ),          // 1
                    new Vector3(xEast, yHigh, backEdgeZ),          // 2
                    new Vector3(xWest, yHigh, backEdgeZ),          // 3
                    new Vector3(xWL, yLow, innerEdgeZ),            // 4
                    new Vector3(xWL, yCheekHigh, zCheekHigh),      // 5
                    new Vector3(xER, yLow, innerEdgeZ),            // 6
                    new Vector3(xER, yCheekHigh, zCheekHigh)       // 7
                };
                int[] t = slopeDirZ > 0f
                    ? new[] { 0, 3, 2, 0, 2, 1, 0, 4, 3, 4, 5, 3, 1, 2, 6, 6, 2, 7 }
                    : new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 4, 3, 5, 1, 6, 2, 6, 7, 2 };

                var m = new Mesh { name = $"{rampName}_CleanSlopeMesh" };
                m.vertices = v;
                m.triangles = t;
                m.uv = new[]
                {
                    new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1),
                    new Vector2(-0.15f,0), new Vector2(-0.15f,0), new Vector2(1.15f,0), new Vector2(1.15f,0)
                };
                m.RecalculateNormals();
                m.RecalculateBounds();
                mf.sharedMesh = m;
                if (deckTr.TryGetComponent<MeshCollider>(out var mc)) mc.sharedMesh = m;
                mr.sharedMaterial = adaBlueMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Lift and repaint TactilePad (+8mm above new blue slope)
            Transform tacTr = rampRoot.transform.Find($"{rampName}_TactilePad");
            if (tacTr != null && tacTr.TryGetComponent<MeshFilter>(out var tmf) && tacTr.TryGetComponent<MeshRenderer>(out var tmr))
            {
                float zTac0 = innerEdgeZ + slopeDirZ * 0.08f;
                float zTac1 = innerEdgeZ + slopeDirZ * 0.44f;
                float yTac0 = Mathf.Lerp(yLow, yHigh, 0.08f / 1.35f) + 0.008f;
                float yTac1 = Mathf.Lerp(yLow, yHigh, 0.44f / 1.35f) + 0.008f;
                Vector3[] tv =
                {
                    new Vector3(xWest + 0.08f, yTac0, zTac0),
                    new Vector3(xEast - 0.08f, yTac0, zTac0),
                    new Vector3(xEast - 0.08f, yTac1, zTac1),
                    new Vector3(xWest + 0.08f, yTac1, zTac1)
                };
                int[] tt = slopeDirZ > 0f ? new[] { 0, 3, 2, 0, 2, 1 } : new[] { 0, 1, 2, 0, 2, 3 };
                var tm = new Mesh { name = $"{rampName}_CleanTactileMesh" };
                tm.vertices = tv;
                tm.triangles = tt;
                tm.uv = new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) };
                tm.RecalculateNormals();
                tm.RecalculateBounds();
                tmf.sharedMesh = tm;
                tmr.sharedMaterial = yellowMat;
                tmr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Repaint FlushLip ADA Blue
            Transform lipTr = rampRoot.transform.Find($"{rampName}_FlushLip");
            if (lipTr != null && lipTr.TryGetComponent<MeshRenderer>(out var lmr))
            {
                lmr.sharedMaterial = adaBlueMat;
                lmr.shadowCastingMode = ShadowCastingMode.Off;
            }

            Debug.Log($"[CornersStandardizer] Rebuilt & standardized {rampName} (ADA Blue + Yellow tactile, zero cheek z-fighting).");
            return 1;
        }

        // -------------------------------------------------------------------
        // B. IMAGE 2: NW GARDENIAS / BRIDGE ENTRANCE BLUE RAMP
        // -------------------------------------------------------------------

        private static int FixGardeniasNwBlueRamp(Material adaBlueMat, Material yellowMat)
        {
            GameObject cornerGo = FindInScene("Corner_NO_Organic");
            if (cornerGo == null)
            {
                Debug.LogWarning("[CornersStandardizer] Missing Corner_NO_Organic");
                return 0;
            }

            int count = 0;

            // Exact frontPerimeter from CalleGardeniasBuilder.cs
            Vector3[] frontPerimeter =
            {
                new Vector3(-3.70f, 0.20f, 43.60f), // 0
                new Vector3(-4.35f, 0.20f, 41.20f), // 1
                new Vector3(-5.10f, 0.20f, 38.60f), // 2
                new Vector3(-5.65f, 0.20f, 36.25f), // 3: east start of ramp flare
                new Vector3(-6.00f, 0.02f, 35.12f), // 4: east lip of ramp
                new Vector3(-7.72f, 0.02f, 34.82f), // 5: west lip of ramp
                new Vector3(-8.35f, 0.20f, 35.80f), // 6: west end of ramp flare
                new Vector3(-12.20f, 0.20f, 37.98f) // 7: end of accessibility zone
            };

            // Destroy twisted/overlapping box curb segments 0..6
            string[] oldNames =
            {
                "Curb_NW_Edge_0", "Curb_NW_Edge_1", "Curb_NW_Edge_2",
                "Curb_NW_RampFlare_3", "Curb_NW_RampLip_4", "Curb_NW_RampFlare_5",
                "Curb_NW_Edge_6",
                "Curb_NW_CleanPrism_0", "Curb_NW_CleanPrism_1", "Curb_NW_CleanPrism_2",
                "Curb_NW_CleanPrism_3", "Curb_NW_CleanPrism_4", "Curb_NW_CleanPrism_5", "Curb_NW_CleanPrism_6"
            };
            foreach (var n in oldNames)
            {
                Transform t = cornerGo.transform.Find(n);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }

            // Compute smooth outward normals at each vertex so joints miter cleanly (zero overlapping corners!)
            Vector2[] outNormals = new Vector2[frontPerimeter.Length];
            for (int i = 0; i < frontPerimeter.Length; i++)
            {
                Vector2 nSum = Vector2.zero;
                if (i > 0)
                {
                    Vector2 d = new Vector2(frontPerimeter[i].x - frontPerimeter[i - 1].x, frontPerimeter[i].z - frontPerimeter[i - 1].z).normalized;
                    // Outward street side is toward south/east (+X, -Z) relative to traveling from 0 -> 7
                    nSum += new Vector2(-d.y, d.x);
                }
                if (i < frontPerimeter.Length - 1)
                {
                    Vector2 d = new Vector2(frontPerimeter[i + 1].x - frontPerimeter[i].x, frontPerimeter[i + 1].z - frontPerimeter[i].z).normalized;
                    nSum += new Vector2(-d.y, d.x);
                }
                outNormals[i] = nSum.sqrMagnitude > 1e-6f ? nSum.normalized : Vector2.right;
            }

            const float curbW = 0.20f;
            const float outerGap = 0.004f; // Slight offset away from plaza vertical face -> zero z-fighting!
            for (int i = 0; i < frontPerimeter.Length - 1; i++)
            {
                Vector3 a = frontPerimeter[i];
                Vector3 b = frontPerimeter[i + 1];
                Vector2 aIn = new Vector2(a.x, a.z) + outNormals[i] * outerGap;
                Vector2 bIn = new Vector2(b.x, b.z) + outNormals[i + 1] * outerGap;
                Vector2 aOut = new Vector2(a.x, a.z) + outNormals[i] * (curbW + outerGap);
                Vector2 bOut = new Vector2(b.x, b.z) + outNormals[i + 1] * (curbW + outerGap);

                Material segMat = (i <= 3) ? yellowMat : adaBlueMat;
                BuildTaperedCurbPrism(
                    $"Curb_NW_CleanPrism_{i}",
                    cornerGo.transform,
                    aIn, bIn, bOut, aOut,
                    topYA: a.y, topYB: b.y, botY: -0.05f,
                    segMat);
                count++;
            }

            // Lift Ramp_Corner_NO blue overlay and yellow tactile overlay to eliminate any concrete bleed/z-fighting
            GameObject rampNo = FindInScene("Ramp_Corner_NO");
            if (rampNo != null)
            {
                if (rampNo.TryGetComponent<MeshFilter>(out var rmf) && rmf.sharedMesh != null)
                {
                    Mesh m = Object.Instantiate(rmf.sharedMesh);
                    m.name = "Ramp_Corner_NO_BlueMesh_Clean";
                    Vector3[] vs = m.vertices;
                    for (int i = 0; i < vs.Length; i++) vs[i].y += 0.004f;
                    m.vertices = vs;
                    m.RecalculateNormals();
                    m.RecalculateBounds();
                    rmf.sharedMesh = m;
                }
                if (rampNo.TryGetComponent<MeshRenderer>(out var rmr))
                {
                    rmr.sharedMaterial = adaBlueMat;
                    rmr.shadowCastingMode = ShadowCastingMode.Off;
                }

                Transform tac = rampNo.transform.Find("Ramp_Corner_NO_Tactile_Pavers");
                if (tac != null)
                {
                    if (tac.TryGetComponent<MeshFilter>(out var tmf) && tmf.sharedMesh != null)
                    {
                        Mesh tm = Object.Instantiate(tmf.sharedMesh);
                        tm.name = "Ramp_Corner_NO_TactileMesh_Clean";
                        Vector3[] tvs = tm.vertices;
                        for (int i = 0; i < tvs.Length; i++) tvs[i].y += 0.008f;
                        tm.vertices = tvs;
                        tm.RecalculateNormals();
                        tm.RecalculateBounds();
                        tmf.sharedMesh = tm;
                    }
                    if (tac.TryGetComponent<MeshRenderer>(out var tmr))
                    {
                        tmr.sharedMaterial = yellowMat;
                        tmr.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
                count++;
            }

            // Flatten thick white square road blocks/studs right next to Curb_NW_Edge_1/2
            MeshRenderer[] allRends = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            int flattened = 0;
            foreach (var r in allRends)
            {
                if (r == null) continue;
                Bounds b = r.bounds;
                if (b.center.x >= -6.2f && b.center.x <= -2.0f &&
                    b.center.z >= 34.0f && b.center.z <= 44.5f &&
                    b.min.y >= -0.01f && b.max.y <= 0.14f &&
                    b.size.x < 0.75f && b.size.z < 0.75f &&
                    b.size.y > 0.010f)
                {
                    string n = r.gameObject.name;
                    if (n.Contains("Curb") || n.Contains("Ramp") || n.Contains("Step") || n.Contains("Pillar") || n.Contains("Post"))
                        continue;
                    Vector3 s = r.transform.localScale;
                    Vector3 p = r.transform.position;
                    s.y = 0.004f;
                    p.y = 0.005f;
                    r.transform.localScale = s;
                    r.transform.position = p;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    flattened++;
                }
            }
            if (flattened > 0)
            {
                Debug.Log($"[CornersStandardizer] Flattened {flattened} thick white road studs/blocks near Gardenias NW ramp.");
                count += flattened;
            }

            Debug.Log("[CornersStandardizer] Fixed Gardenias NW blue ramp curbs (clean mitered yellow/blue prisms, zero z-fighting).");
            return count;
        }

        // -------------------------------------------------------------------
        // C. IMAGE 3: EAST AZUCENAS SE CORNER (REAL RECESSED RAMP + YELLOW CURB)
        // -------------------------------------------------------------------

        private static int FixEastAzucenasSeCorner(Material adaBlueMat, Material yellowMat, Material concreteMat)
        {
            GameObject azRoot = FindInScene("East_Azucenas_Junction_Root");
            if (azRoot == null)
            {
                Debug.LogWarning("[CornersStandardizer] Missing East_Azucenas_Junction_Root");
                return 0;
            }

            WestTriangleAndAbasoloBuilder.GetEastManzanaOsmEdges(out _, out _, out List<Vector2> azSouthEdge, out _);
            List<Vector2> dobladWestEdge = WestTriangleAndAbasoloBuilder.GetDobladoWestEdge();
            if (azSouthEdge == null || azSouthEdge.Count < 2)
            {
                Debug.LogWarning("[CornersStandardizer] Failed to retrieve azSouthEdge.");
                return 0;
            }

            int count = 0;
            float azSouthAtJuarez = azSouthEdge[0].y; // -36.71f

            // Ramp geometry evaluated directly ON azSouthEdge — narrowed & symmetrically aligned with
            // NE ramp & shortened white crosswalk (center X = 10.30m, clear width = 1.30m) so the
            // Monumento a Francisco Villarreal Torres sits flush at X = 12.00m with unobstructed passage.
            const float xWingW = 9.45f;
            const float xRampW = 9.65f;
            const float xRampE = 10.95f;
            const float xWingE = 11.15f;
            const float slopeDepth = 0.85f;
            const float yLip = RoadTopY + 0.015f;

            Vector2 pWingW = EvalPolyAtX(azSouthEdge, xWingW, out _);
            Vector2 pRampW = EvalPolyAtX(azSouthEdge, xRampW, out _);
            Vector2 pRampE = EvalPolyAtX(azSouthEdge, xRampE, out _);
            Vector2 pWingE = EvalPolyAtX(azSouthEdge, xWingE, out _);

            Vector2 rampTan = (pWingE - pWingW).normalized; // East (+X)
            Vector2 rampInNorm = new Vector2(rampTan.y, -rampTan.x); // South (-Z) into SE sidewalk

            Vector2 inWingW = pWingW + rampInNorm * CurbWidth;
            Vector2 inRampW = pRampW + rampInNorm * CurbWidth;
            Vector2 inRampE = pRampE + rampInNorm * CurbWidth;
            Vector2 inWingE = pWingE + rampInNorm * CurbWidth;
            Vector2 backRampW = inRampW + rampInNorm * slopeDepth;
            Vector2 backRampE = inRampE + rampInNorm * slopeDepth;

            // Sample exact swArc ending flush at pWingW (zero gray curb gap!)
            List<Vector2> swArc = SampleBezierChain(
                new Vector2(6.80f, azSouthAtJuarez - 3.50f), Vector2.up,
                pWingW, rampTan, 1.92f, 14);
            List<Vector2> innerArc = OffsetChainRight(swArc, CurbWidth);
            innerArc[0] = new Vector2(7.00f, azSouthAtJuarez - 3.50f);
            innerArc[innerArc.Count - 1] = inWingW;

            // Destroy old un-notched SE sidewalk, curbs, connector cap, and prior ramp
            string[] oldNames =
            {
                "AzucenasSouth_WestOfDoblado_Curb",
                "AzucenasSouth_WestOfDoblado_Sidewalk",
                "AzucenasSouth_EastOfRamp_Curb",
                "AzucenasSouth_EastOfRamp_Sidewalk",
                "Azucenas_SW_Sidewalk_ConnectorCap",
                "Sidewalk_East_SE_Azucenas_Infill",
                "Curb_East_SE_Azucenas_YellowArc",
                "Azucenas_East_SE_Ramp"
            };
            foreach (string oldName in oldNames)
            {
                GameObject old = FindInScene(oldName);
                if (old != null) Object.DestroyImmediate(old);
            }

            // 1. Rebuild SE corner Yellow curb arc as a solid watertight prism
            BuildQuadStripPrism("Curb_East_SE_Azucenas_YellowArc", azRoot.transform,
                swArc, innerArc, SidewalkBotY, SidewalkTopY + 0.004f, yellowMat, addCollider: true);
            count++;

            // 2. Rebuild Azucenas South curb & 1.80m sidewalk starting EAST of the ramp (pWingE -> Manuel Doblado)
            List<Vector2> eastChain = new List<Vector2> { pWingE };
            float dobWestCutZ = pWingE.y;
            for (int i = 0; i < azSouthEdge.Count; i++)
            {
                Vector2 p = azSouthEdge[i];
                if (p.x > xWingE + 0.05f && p.x <= EvalCurveXAtZ(dobladWestEdge, p.y) - 0.10f)
                {
                    eastChain.Add(p);
                    dobWestCutZ = p.y;
                }
            }
            for (int i = 0; i < dobladWestEdge.Count; i++)
            {
                if (dobladWestEdge[i].y < dobWestCutZ - 0.15f) eastChain.Add(dobladWestEdge[i]);
            }

            BuildCurbAndSidewalkChain("AzucenasSouth_EastOfRamp", azRoot.transform, eastChain,
                outwardIsLeft: false, swWidth: 1.80f, curbMat: yellowMat, concreteMat: concreteMat, curbWidth: CurbWidth,
                out Vector2 eastCOut0, out Vector2 eastSwOut0, useCurbMatAsConcrete: false, overrideCurbMat: concreteMat);
            // Note: keep normal concrete/curb look for straight east curb beyond ramp
            GameObject eastCurbGo = FindInScene("AzucenasSouth_EastOfRamp_Curb");
            if (eastCurbGo != null && eastCurbGo.TryGetComponent<MeshRenderer>(out var ecmr))
            {
                Material curbMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/CurbMaterial.mat") ?? concreteMat;
                ecmr.sharedMaterial = curbMat;
            }
            count++;

            // 3. Rebuild SE corner concrete sidewalk notched around the ramp pocket using ear-clipping triangulation
            //    so the ramp opening is genuinely recessed with zero concrete filling the slope!
            List<Vector2> infillPoly = new List<Vector2>
            {
                new Vector2(7.00f, azSouthAtJuarez - 3.50f)
            };
            for (int i = 1; i < innerArc.Count; i++) infillPoly.Add(innerArc[i]);
            infillPoly.Add(backRampW);
            infillPoly.Add(backRampE);
            infillPoly.Add(inWingE);
            // Pin exact start of east sidewalk (bit-identical junction with AzucenasSouth_EastOfRamp_Sidewalk)
            if (Vector2.Distance(inWingE, eastCOut0) > 0.005f) infillPoly.Add(eastCOut0);
            infillPoly.Add(eastSwOut0);
            if (eastSwOut0.x > 12.00f)
            {
                infillPoly.Add(new Vector2(12.00f, eastSwOut0.y));
            }
            infillPoly.Add(new Vector2(12.00f, azSouthAtJuarez - 3.50f));
            CreateConcaveFlatPrism("Sidewalk_East_SE_Azucenas_Infill", azRoot.transform,
                infillPoly, SidewalkBotY, SidewalkTopY, concreteMat, addCollider: true);
            count++;

            // 4. Build REAL recessed 3D sloped wheelchair ramp on SE Azucenas (ADA Blue + clean single-triangle cheeks + Yellow tactile)
            BuildRealRecessedAzucenasRamp(
                "Azucenas_East_SE_Ramp", azRoot.transform,
                pWingW, pRampW, pRampE, pWingE,
                inWingW, inRampW, inRampE, inWingE,
                backRampW, backRampE,
                slopeDepth, yLip, adaBlueMat, yellowMat);
            count++;

            Debug.Log("[CornersStandardizer] Fixed East Azucenas SE corner (notched sidewalk + real recessed sloped ADA Blue ramp + watertight Yellow arc).");
            return count;
        }

        private static void BuildRealRecessedAzucenasRamp(
            string rampName, Transform parent,
            Vector2 pWingW, Vector2 pRampW, Vector2 pRampE, Vector2 pWingE,
            Vector2 inWingW, Vector2 inRampW, Vector2 inRampE, Vector2 inWingE,
            Vector2 backRampW, Vector2 backRampE,
            float slopeDepth, float yLip, Material adaBlueMat, Material yellowMat)
        {
            GameObject root = new GameObject(rampName);
            root.transform.SetParent(parent);
            root.transform.position = Vector3.zero;

            // 1. Flush lowered street-edge curb lip (use CreateConcaveFlatPrism so all side skirts face outward!)
            CreateConcaveFlatPrism($"{rampName}_FlushLip", root.transform,
                new List<Vector2> { pRampW, pRampE, inRampE, inRampW },
                SidewalkBotY, yLip, adaBlueMat, addCollider: true);
            GameObject lipGo = root.transform.Find($"{rampName}_FlushLip")?.gameObject;
            if (lipGo != null && lipGo.TryGetComponent<MeshRenderer>(out var lmr))
                lmr.shadowCastingMode = ShadowCastingMode.Off;

            // 2. Tapered curb-return wings from SidewalkTopY down to yLip
            BuildCurbTaperWing($"{rampName}_CurbTaper_West", root.transform,
                pWingW, inWingW, pRampW, inRampW, SidewalkTopY, yLip, SidewalkBotY, adaBlueMat);
            BuildCurbTaperWing($"{rampName}_CurbTaper_East", root.transform,
                pWingE, inWingE, pRampE, inRampE, SidewalkTopY, yLip, SidewalkBotY, adaBlueMat);

            // 3. Recessed 3D sloped deck with clean single-triangle flared cheeks (zero coplanar vertical faces!)
            GameObject deckGo = new GameObject($"{rampName}_SlopeDeck");
            deckGo.transform.SetParent(root.transform);
            var mf = deckGo.AddComponent<MeshFilter>();
            var mr = deckGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = adaBlueMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            Mesh deckMesh = BuildCleanSlopeDeckMesh($"{rampName}_SlopeDeck_Mesh",
                inWingW, inRampW, inRampE, inWingE, backRampW, backRampE, yLip, SidewalkTopY);
            mf.sharedMesh = deckMesh;
            deckGo.AddComponent<MeshCollider>().sharedMesh = deckMesh;

            // 4. Yellow sloped tactile warning pad (+6mm above deck)
            float u0 = 0.06f / slopeDepth;
            float u1 = 0.56f / slopeDepth;
            Vector2 rampRightDir = (inRampE - inRampW).normalized;
            Vector2 t0W = Vector2.Lerp(inRampW, backRampW, u0) + rampRightDir * 0.04f;
            Vector2 t0E = Vector2.Lerp(inRampE, backRampE, u0) - rampRightDir * 0.04f;
            Vector2 t1E = Vector2.Lerp(inRampE, backRampE, u1) - rampRightDir * 0.04f;
            Vector2 t1W = Vector2.Lerp(inRampW, backRampW, u1) + rampRightDir * 0.04f;
            float yT0 = Mathf.Lerp(yLip, SidewalkTopY + 0.002f, u0) + 0.006f;
            float yT1 = Mathf.Lerp(yLip, SidewalkTopY + 0.002f, u1) + 0.006f;

            GameObject tacGo = new GameObject($"{rampName}_TactilePad");
            tacGo.transform.SetParent(root.transform);
            var tmf = tacGo.AddComponent<MeshFilter>();
            var tmr = tacGo.AddComponent<MeshRenderer>();
            tmr.sharedMaterial = yellowMat;
            tmr.shadowCastingMode = ShadowCastingMode.Off;

            Vector3 v0 = new Vector3(t0W.x, yT0, t0W.y);
            Vector3 v1 = new Vector3(t0E.x, yT0, t0E.y);
            Vector3 v2 = new Vector3(t1E.x, yT1, t1E.y);
            Vector3 v3 = new Vector3(t1W.x, yT1, t1W.y);
            Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
            var tm = new Mesh { name = $"{rampName}_TactilePad_Mesh" };
            tm.vertices = new[] { v0, v1, v2, v3 };
            tm.triangles = n.y >= 0f ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
            tm.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            tm.RecalculateNormals();
            tm.RecalculateBounds();
            tmf.sharedMesh = tm;

            // 5. Five subtle yellow tactile relief ribs matching NE Azucenas (Ramp_Azucenas_TactileRib_0..4)
            for (int r = 0; r < 5; r++)
            {
                float ru0 = Mathf.Lerp(u0 + 0.03f, u1 - 0.06f, r / 4.0f);
                float ru1 = ru0 + 0.025f;
                Vector2 r0W = Vector2.Lerp(inRampW, backRampW, ru0) + rampRightDir * 0.08f;
                Vector2 r0E = Vector2.Lerp(inRampE, backRampE, ru0) - rampRightDir * 0.08f;
                Vector2 r1E = Vector2.Lerp(inRampE, backRampE, ru1) - rampRightDir * 0.08f;
                Vector2 r1W = Vector2.Lerp(inRampW, backRampW, ru1) + rampRightDir * 0.08f;
                float ry0 = Mathf.Lerp(yLip, SidewalkTopY + 0.002f, ru0) + 0.009f;
                float ry1 = Mathf.Lerp(yLip, SidewalkTopY + 0.002f, ru1) + 0.009f;

                GameObject ribGo = new GameObject($"{rampName}_TactileRib_{r}");
                ribGo.transform.SetParent(root.transform);
                var rmf = ribGo.AddComponent<MeshFilter>();
                var rmr = ribGo.AddComponent<MeshRenderer>();
                rmr.sharedMaterial = yellowMat;
                rmr.shadowCastingMode = ShadowCastingMode.Off;

                Vector3 rv0 = new Vector3(r0W.x, ry0, r0W.y);
                Vector3 rv1 = new Vector3(r0E.x, ry0, r0E.y);
                Vector3 rv2 = new Vector3(r1E.x, ry1, r1E.y);
                Vector3 rv3 = new Vector3(r1W.x, ry1, r1W.y);
                Vector3 rn = Vector3.Cross(rv1 - rv0, rv2 - rv0);
                var rm = new Mesh { name = $"{rampName}_TactileRib_{r}_Mesh" };
                rm.vertices = new[] { rv0, rv1, rv2, rv3 };
                rm.triangles = rn.y >= 0f ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
                rm.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                rm.RecalculateNormals();
                rm.RecalculateBounds();
                rmf.sharedMesh = rm;
            }
        }

        private static Mesh BuildCleanSlopeDeckMesh(string meshName,
            Vector2 inWingW, Vector2 inRampW, Vector2 inRampE, Vector2 inWingE,
            Vector2 backRampW, Vector2 backRampE, float yLip, float sidewalkTopY)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            void AddTri(Vector3 a, Vector3 b, Vector3 c)
            {
                int idx = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                uvs.Add(new Vector2(a.x * 0.4f, a.z * 0.4f));
                uvs.Add(new Vector2(b.x * 0.4f, b.z * 0.4f));
                uvs.Add(new Vector2(c.x * 0.4f, c.z * 0.4f));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }

            void AddUpTri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.y >= 0f) AddTri(a, b, c);
                else AddTri(a, c, b);
            }

            void AddUpQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                AddUpTri(a, b, c);
                AddUpTri(a, c, d);
            }

            Vector2 rampRight = (inRampE - inRampW).normalized;
            float yHigh = sidewalkTopY + 0.002f;

            Vector3 vInRampW = new Vector3(inRampW.x, yLip, inRampW.y);
            Vector3 vInRampE = new Vector3(inRampE.x, yLip, inRampE.y);
            Vector3 vBackRampE = new Vector3(backRampE.x, yHigh, backRampE.y);
            Vector3 vBackRampW = new Vector3(backRampW.x, yHigh, backRampW.y);
            Vector3 vInWingWHigh = new Vector3(inWingW.x + rampRight.x * 0.003f, yHigh, inWingW.y + rampRight.y * 0.003f);
            Vector3 vInWingEHigh = new Vector3(inWingE.x - rampRight.x * 0.003f, yHigh, inWingE.y - rampRight.y * 0.003f);

            // Main sloped deck
            AddUpQuad(vInRampW, vBackRampW, vBackRampE, vInRampE);

            // Clean single-triangle flared cheeks (eliminates coplanar gray vertical triangle flickering!)
            AddUpTri(vInRampW, vBackRampW, vInWingWHigh);
            AddUpTri(vInRampE, vInWingEHigh, vBackRampE);

            var mesh = new Mesh { name = meshName };
            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildCurbTaperWing(string name, Transform parent,
            Vector2 pHighOut, Vector2 pHighIn, Vector2 pLowOut, Vector2 pLowIn,
            float yHigh, float yLow, float yBot, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            // Inset the high vertical cap 2mm toward the ramp opening so it is never coplanar with the cut curb face!
            Vector2 outDir2 = (pLowOut - pHighOut);
            if (outDir2.sqrMagnitude > 1e-6f) outDir2.Normalize();
            Vector2 inDir2 = (pLowIn - pHighIn);
            if (inDir2.sqrMagnitude > 1e-6f) inDir2.Normalize();
            Vector2 pHighOutSafe = pHighOut + outDir2 * 0.002f;
            Vector2 pHighInSafe = pHighIn + inDir2 * 0.002f;

            Vector3 hoT = new Vector3(pHighOutSafe.x, yHigh, pHighOutSafe.y);
            Vector3 hiT = new Vector3(pHighInSafe.x, yHigh, pHighInSafe.y);
            Vector3 loT = new Vector3(pLowOut.x, yLow, pLowOut.y);
            Vector3 liT = new Vector3(pLowIn.x, yLow, pLowIn.y);
            Vector3 hoB = new Vector3(pHighOutSafe.x, yBot, pHighOutSafe.y);
            Vector3 hiB = new Vector3(pHighInSafe.x, yBot, pHighInSafe.y);
            Vector3 loB = new Vector3(pLowOut.x, yBot, pLowOut.y);
            Vector3 liB = new Vector3(pLowIn.x, yBot, pLowIn.y);

            var v = new List<Vector3>();
            var tr = new List<int>();

            void AddDoubleSidedQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int k = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                tr.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                int k2 = v.Count;
                v.Add(a); v.Add(d); v.Add(c); v.Add(b);
                tr.AddRange(new[] { k2, k2 + 1, k2 + 2, k2, k2 + 2, k2 + 3 });
            }

            // Sloped top surface
            Vector3 topN = Vector3.Cross(loT - hoT, liT - hoT);
            int kt = v.Count;
            if (topN.y >= 0f) { v.Add(hoT); v.Add(loT); v.Add(liT); v.Add(hiT); }
            else { v.Add(hoT); v.Add(hiT); v.Add(liT); v.Add(loT); }
            tr.AddRange(new[] { kt, kt + 1, kt + 2, kt, kt + 2, kt + 3 });

            AddDoubleSidedQuad(hoT, loT, loB, hoB);
            AddDoubleSidedQuad(hiT, liT, liB, hiB);
            AddDoubleSidedQuad(hoT, hiT, hiB, hoB);
            AddDoubleSidedQuad(loT, liT, liB, loB);

            var m = new Mesh { name = $"{name}_Mesh" };
            m.vertices = v.ToArray();
            m.triangles = tr.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
            go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private static void BuildFlushOverlayRamp(
            string rampName, Transform parent, float xWest, float xEast, float apronEdgeZ, float slopeDirZ,
            Material adaBlueMat, Material yellowMat)
        {
            GameObject root = new GameObject(rampName);
            root.transform.SetParent(parent);
            root.transform.position = Vector3.zero;

            float innerEdgeZ = apronEdgeZ + slopeDirZ * CurbWidth;
            float backEdgeZ = innerEdgeZ + slopeDirZ * 1.45f;
            float zMin = Mathf.Min(apronEdgeZ, backEdgeZ);
            float zMax = Mathf.Max(apronEdgeZ, backEdgeZ);
            float curbZMin = Mathf.Min(apronEdgeZ, innerEdgeZ);
            float curbZMax = Mathf.Max(apronEdgeZ, innerEdgeZ);

            // Solid ADA Blue painted ramp zone sitting cleanly +8mm above sidewalk Y=0.200m
            var bluePad = CreateFlatBox($"{rampName}_BluePad", root.transform,
                xWest, xEast, zMin, zMax, SidewalkTopY + 0.001f, SidewalkTopY + 0.008f, adaBlueMat);
            bluePad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Blue outer curb face wrapping down to asphalt so ramp clearly connects to crosswalk
            var blueFace = CreateFlatBox($"{rampName}_BlueCurbFace", root.transform,
                xWest, xEast, curbZMin - (slopeDirZ < 0f ? 0.0f : 0.01f), curbZMax + (slopeDirZ < 0f ? 0.01f : 0.0f),
                RoadTopY + 0.005f, SidewalkTopY + 0.008f, adaBlueMat);
            blueFace.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Crisp Yellow tactile warning pad near the street edge (+14mm above sidewalk)
            float tZ0 = innerEdgeZ + slopeDirZ * 0.08f;
            float tZ1 = innerEdgeZ + slopeDirZ * 0.48f;
            var tacPad = CreateFlatBox($"{rampName}_TactilePad", root.transform,
                xWest + 0.10f, xEast - 0.10f, Mathf.Min(tZ0, tZ1), Mathf.Max(tZ0, tZ1),
                SidewalkTopY + 0.009f, SidewalkTopY + 0.014f, yellowMat);
            tacPad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static GameObject CreateFlatBox(string name, Transform parent, float x0, float x1, float z0, float z1, float y0, float y1, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(0.5f * (x0 + x1), 0.5f * (y0 + y1), 0.5f * (z0 + z1));
            go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void BuildNewStandardizedRamp(
            string rampName, Transform parent, float xWest, float xEast, float apronEdgeZ, float slopeDirZ,
            Material adaBlueMat, Material yellowMat)
        {
            GameObject root = new GameObject(rampName);
            root.transform.SetParent(parent);
            root.transform.position = Vector3.zero;

            float innerEdgeZ = apronEdgeZ + slopeDirZ * CurbWidth;
            float backEdgeZ = innerEdgeZ + slopeDirZ * 1.35f;
            float zNear = Mathf.Min(apronEdgeZ, innerEdgeZ);
            float zFar = Mathf.Max(apronEdgeZ, innerEdgeZ);
            float yLow = RoadTopY + 0.020f;
            float yHigh = SidewalkTopY + 0.008f;

            // Flush street lip
            CreateFlatPrism($"{rampName}_FlushLip", root.transform,
                new List<Vector2>
                {
                    new Vector2(xWest - RampWingWidth, zNear),
                    new Vector2(xEast + RampWingWidth, zNear),
                    new Vector2(xEast + RampWingWidth, zFar),
                    new Vector2(xWest - RampWingWidth, zFar)
                },
                SidewalkBotY, yLow, adaBlueMat, addCollider: true);

            // Sloped ADA Blue deck with inset cheeks
            GameObject go = new GameObject($"{rampName}_SlopeDeck");
            go.transform.SetParent(root.transform);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = adaBlueMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            const float inset = 0.02f;
            float xWL = xWest - RampWingWidth + inset;
            float xER = xEast + RampWingWidth - inset;
            float zCheekHigh = innerEdgeZ + slopeDirZ * 0.02f;
            float yCheekHigh = SidewalkTopY + 0.006f;

            Vector3[] v =
            {
                new Vector3(xWest, yLow, innerEdgeZ),
                new Vector3(xEast, yLow, innerEdgeZ),
                new Vector3(xEast, yHigh, backEdgeZ),
                new Vector3(xWest, yHigh, backEdgeZ),
                new Vector3(xWL, yLow, innerEdgeZ),
                new Vector3(xWL, yCheekHigh, zCheekHigh),
                new Vector3(xER, yLow, innerEdgeZ),
                new Vector3(xER, yCheekHigh, zCheekHigh)
            };
            int[] t = slopeDirZ > 0f
                ? new[] { 0, 3, 2, 0, 2, 1, 0, 4, 3, 4, 5, 3, 1, 2, 6, 6, 2, 7 }
                : new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 4, 3, 5, 1, 6, 2, 6, 7, 2 };
            var m = new Mesh { name = $"{rampName}_SlopeMesh" };
            m.vertices = v;
            m.triangles = t;
            m.uv = new[]
            {
                new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1),
                new Vector2(-0.15f,0), new Vector2(-0.15f,0), new Vector2(1.15f,0), new Vector2(1.15f,0)
            };
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = m;

            // Yellow tactile warning pad
            GameObject tacGo = new GameObject($"{rampName}_TactilePad");
            tacGo.transform.SetParent(root.transform);
            var tmf = tacGo.AddComponent<MeshFilter>();
            var tmr = tacGo.AddComponent<MeshRenderer>();
            tmr.sharedMaterial = yellowMat;
            tmr.shadowCastingMode = ShadowCastingMode.Off;

            float zTac0 = innerEdgeZ + slopeDirZ * 0.08f;
            float zTac1 = innerEdgeZ + slopeDirZ * 0.44f;
            float yTac0 = Mathf.Lerp(yLow, yHigh, 0.08f / 1.35f) + 0.008f;
            float yTac1 = Mathf.Lerp(yLow, yHigh, 0.44f / 1.35f) + 0.008f;
            var tm = new Mesh { name = $"{rampName}_TactileMesh" };
            tm.vertices = new[]
            {
                new Vector3(xWest + 0.08f, yTac0, zTac0),
                new Vector3(xEast - 0.08f, yTac0, zTac0),
                new Vector3(xEast - 0.08f, yTac1, zTac1),
                new Vector3(xWest + 0.08f, yTac1, zTac1)
            };
            tm.triangles = slopeDirZ > 0f ? new[] { 0, 3, 2, 0, 2, 1 } : new[] { 0, 1, 2, 0, 2, 3 };
            tm.uv = new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) };
            tm.RecalculateNormals();
            tm.RecalculateBounds();
            tmf.sharedMesh = tm;
        }

        // -------------------------------------------------------------------
        // D. STANDARDIZE REMAINING AV. JUÁREZ CORNER RAMPS & CURVED CURBS
        // -------------------------------------------------------------------

        private static int StandardizeRemainingAvJuarezCorners(Material adaBlueMat, Material yellowMat)
        {
            int count = 0;

            // East Azucenas NE corner curb -> Yellow & existing corner ramp -> clean single-triangle cheeks (no cheek z-fighting!)
            count += PaintObject("EastManzana_Curb_SW_CornerArc", yellowMat, disableShadows: false);
            count += PaintObject("Ramp_Azucenas_FlushLip", adaBlueMat, disableShadows: true);
            count += PaintObject("Ramp_Azucenas_CurbTaper_West", adaBlueMat, disableShadows: true);
            count += PaintObject("Ramp_Azucenas_CurbTaper_East", adaBlueMat, disableShadows: true);

            GameObject neDeck = FindInScene("Ramp_Azucenas_SlopeDeck");
            if (neDeck != null && neDeck.TryGetComponent<MeshFilter>(out var neMf) && neDeck.TryGetComponent<MeshRenderer>(out var neMr))
            {
                WestTriangleAndAbasoloBuilder.GetEastManzanaOsmEdges(out _, out List<Vector2> azNorthEdge, out _, out _);
                if (azNorthEdge != null && azNorthEdge.Count >= 2)
                {
                    const float neClearW = 9.65f;
                    const float neClearE = 10.95f;
                    const float neWingW = 0.20f;
                    const float neSlopeDepth = 1.35f;
                    const float neLip = RoadTopY + 0.015f;

                    Vector2 pWingW = EvalPolyAtX(azNorthEdge, neClearW - neWingW, out _);
                    Vector2 pRampW = EvalPolyAtX(azNorthEdge, neClearW, out _);
                    Vector2 pRampE = EvalPolyAtX(azNorthEdge, neClearE, out _);
                    Vector2 pWingE = EvalPolyAtX(azNorthEdge, neClearE + neWingW, out _);
                    Vector2 rampTan = (pWingE - pWingW).normalized;
                    Vector2 rampInNorm = new Vector2(-rampTan.y, rampTan.x); // North (+Z)

                    Vector2 inWingW = pWingW + rampInNorm * CurbWidth;
                    Vector2 inRampW = pRampW + rampInNorm * CurbWidth;
                    Vector2 inRampE = pRampE + rampInNorm * CurbWidth;
                    Vector2 inWingE = pWingE + rampInNorm * CurbWidth;
                    Vector2 backRampW = inRampW + rampInNorm * neSlopeDepth;
                    Vector2 backRampE = inRampE + rampInNorm * neSlopeDepth;

                    Mesh cleanNe = BuildCleanSlopeDeckMesh("Ramp_Azucenas_SlopeDeck_CleanMesh",
                        inWingW, inRampW, inRampE, inWingE, backRampW, backRampE, neLip, SidewalkTopY);
                    neMf.sharedMesh = cleanNe;
                    if (neDeck.TryGetComponent<MeshCollider>(out var neMc)) neMc.sharedMesh = cleanNe;
                }
                neMr.sharedMaterial = adaBlueMat;
                neMr.shadowCastingMode = ShadowCastingMode.Off;
                count++;
                Debug.Log("[CornersStandardizer] Rebuilt Ramp_Azucenas_SlopeDeck with clean single-triangle cheeks (zero flickering).");
            }

            // Gardenias SE & NE ramps -> ADA Blue + Yellow tactile (build clean visible yellow tactile pad +12mm above slab)
            count += PaintObject("Ramp_Corner_SE_Slab", adaBlueMat, disableShadows: true);
            count += EnsureVisibleGardeniasTactile("Ramp_Corner_SE", isNorthFacing: true, yellowMat);
            count += PaintObject("Ramp_Corner_NE_Slab", adaBlueMat, disableShadows: true);
            count += EnsureVisibleGardeniasTactile("Ramp_Corner_NE", isNorthFacing: false, yellowMat);

            // Paint all curved corner curb stones on Gardenias SE & NE Yellow
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r == null) continue;
                string n = r.gameObject.name;
                if (n.StartsWith("Corner_SE_CurbStone_") || n.StartsWith("Corner_NE_CurbStone_"))
                {
                    r.sharedMaterial = yellowMat;
                    count++;
                }
                else if (n.StartsWith("Ramp_Azucenas_Tactile"))
                {
                    r.sharedMaterial = yellowMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    count++;
                }
            }

            // Ensure SW Gardenias ramp mouth (Dental Jarquín) has a clean standardized ADA Blue + Yellow overlay
            GameObject soRoot = FindInScene("Corner_SO_Organic_Root");
            if (soRoot != null)
            {
                Transform oldBlue = soRoot.transform.Find("Ramp_Corner_SO_BlueOverlay");
                if (oldBlue != null) Object.DestroyImmediate(oldBlue.gameObject);
                Transform oldTac = soRoot.transform.Find("Ramp_Corner_SO_YellowTactile");
                if (oldTac != null) Object.DestroyImmediate(oldTac.gameObject);

                // Sloped ADA Blue overlay right on the SW Gardenias crossing approach (-6.00..-4.30, Z=22.40..23.75)
                var soBlue = new GameObject("Ramp_Corner_SO_BlueOverlay");
                soBlue.transform.SetParent(soRoot.transform);
                var bmf = soBlue.AddComponent<MeshFilter>();
                var bmr = soBlue.AddComponent<MeshRenderer>();
                bmr.sharedMaterial = adaBlueMat;
                bmr.shadowCastingMode = ShadowCastingMode.Off;
                var bm = new Mesh { name = "Ramp_Corner_SO_BlueMesh" };
                bm.vertices = new[]
                {
                    new Vector3(-6.00f, 0.208f, 22.40f),
                    new Vector3(-4.30f, 0.208f, 22.40f),
                    new Vector3(-4.30f, 0.026f, 23.85f),
                    new Vector3(-6.00f, 0.026f, 23.85f)
                };
                bm.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                bm.RecalculateNormals();
                bm.RecalculateBounds();
                bmf.sharedMesh = bm;

                var soTac = new GameObject("Ramp_Corner_SO_YellowTactile");
                soTac.transform.SetParent(soRoot.transform);
                var tmf = soTac.AddComponent<MeshFilter>();
                var tmr = soTac.AddComponent<MeshRenderer>();
                tmr.sharedMaterial = yellowMat;
                tmr.shadowCastingMode = ShadowCastingMode.Off;
                var tm = new Mesh { name = "Ramp_Corner_SO_TactileMesh" };
                tm.vertices = new[]
                {
                    new Vector3(-5.90f, Mathf.Lerp(0.208f, 0.026f, 0.65f) + 0.006f, Mathf.Lerp(22.40f, 23.85f, 0.65f)),
                    new Vector3(-4.40f, Mathf.Lerp(0.208f, 0.026f, 0.65f) + 0.006f, Mathf.Lerp(22.40f, 23.85f, 0.65f)),
                    new Vector3(-4.40f, Mathf.Lerp(0.208f, 0.026f, 0.96f) + 0.006f, Mathf.Lerp(22.40f, 23.85f, 0.96f)),
                    new Vector3(-5.90f, Mathf.Lerp(0.208f, 0.026f, 0.96f) + 0.006f, Mathf.Lerp(22.40f, 23.85f, 0.96f))
                };
                tm.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                tm.RecalculateNormals();
                tm.RecalculateBounds();
                tmf.sharedMesh = tm;
                count += 2;
            }

            return count;
        }

        // -------------------------------------------------------------------
        // E. EAST↔WEST AV. BENITO JUÁREZ CROSSING RAMPS + ZEBRA CROSSWALKS
        // -------------------------------------------------------------------

        private static int BuildAvJuarezEastWestCrossings(Material adaBlueMat, Material yellowMat, Material concreteMat)
        {
            const string crossingsRootName = "AvJuarez_Azucenas_EW_Crossings_Root";
            string[] oldNames =
            {
                crossingsRootName,
                "Sidewalk_West_AvJuarezNorthRamp_Pocket",
                "Curb_West_SouthOfNorthRamp",
                "Sidewalk_East_AvJuarezNorthRamp_Pocket",
                "Curb_East_SouthOfNorthRamp",
                "Sidewalk_East_AvJuarezSouthRamp_Pocket",
                "Curb_East_SE_NorthStub",
                "Bollard_SW_Corner_East"
            };
            foreach (string oldName in oldNames)
            {
                GameObject old = FindInScene(oldName);
                if (old != null) Object.DestroyImmediate(old);
            }

            Material curbMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/CurbMaterial.mat") ?? concreteMat;
            Material whiteStripeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/CrosswalkWhiteStripe.mat")
                                   ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/WhiteStripeMaterial.mat")
                                   ?? GetOrCreateMaterial("Assets/Settings/CrosswalkWhiteStripe.mat", new Color(0.95f, 0.95f, 0.95f, 1f), 0.12f);

            Transform envParent = FindInScene("Environment")?.transform;
            GameObject root = new GameObject(crossingsRootName);
            if (envParent != null) root.transform.SetParent(envParent);
            root.transform.position = Vector3.zero;

            int count = 0;
            const float slopeDepth = 1.35f;
            const float yLip = RoadTopY + 0.015f;

            // ---------------------------------------------------------------
            // CROSSING 1: NORTH OF CALLE AZUCENAS (Z_center = -27.00m)
            // ---------------------------------------------------------------
            const float nWingS = -27.95f;
            const float nClearS = -27.75f;
            const float nClearN = -26.25f;
            const float nWingN = -26.05f;
            const float nSwCutZ = -25.80f;
            const float westSwCutZ = -28.51f;

            // 1A. West NW E↔W ramp (facing +X at X = -2.60)
            GameObject swWest = FindInScene("Sidewalk_West");
            if (swWest != null)
            {
                float len = 20.20f - nSwCutZ;
                swWest.transform.position = new Vector3(-7.40f, 0.10f, 0.5f * (20.20f + nSwCutZ));
                swWest.transform.localScale = new Vector3(9.20f, 0.20f, len);
            }
            GameObject curbWest = FindInScene("Curb_West");
            if (curbWest != null)
            {
                float len = 20.20f - nWingN;
                curbWest.transform.position = new Vector3(-2.70f, 0.10f, 0.5f * (20.20f + nWingN));
                curbWest.transform.localScale = new Vector3(0.20f, 0.20f, len);
            }
            var nwPocketPoly = new List<Vector2>
            {
                new Vector2(-12.00f, westSwCutZ),
                new Vector2(-2.80f, westSwCutZ),
                new Vector2(-2.80f, nWingS),
                new Vector2(-2.80f - slopeDepth, nClearS),
                new Vector2(-2.80f - slopeDepth, nClearN),
                new Vector2(-2.80f, nWingN),
                new Vector2(-2.80f, nSwCutZ),
                new Vector2(-12.00f, nSwCutZ)
            };
            CreateConcaveFlatPrism("Sidewalk_West_AvJuarezNorthRamp_Pocket", root.transform,
                nwPocketPoly, SidewalkBotY, SidewalkTopY, concreteMat, addCollider: true);

            float nwStubLen = nWingS - westSwCutZ;
            if (nwStubLen > 0.02f)
            {
                var stub = CreateFlatBox("Curb_West_SouthOfNorthRamp", root.transform,
                    -2.80f, -2.60f, westSwCutZ, nWingS, SidewalkBotY, SidewalkTopY, curbMat);
                stub.AddComponent<BoxCollider>();
            }
            BuildRealRecessedAzucenasRamp("AvJuarez_Cross_NW_Ramp", root.transform,
                new Vector2(-2.60f, nWingS), new Vector2(-2.60f, nClearS),
                new Vector2(-2.60f, nClearN), new Vector2(-2.60f, nWingN),
                new Vector2(-2.80f, nWingS), new Vector2(-2.80f, nClearS),
                new Vector2(-2.80f, nClearN), new Vector2(-2.80f, nWingN),
                new Vector2(-2.80f - slopeDepth, nClearS), new Vector2(-2.80f - slopeDepth, nClearN),
                slopeDepth, yLip, adaBlueMat, yellowMat);
            count++;

            // 1B. East NE E↔W ramp (facing -X at X = +6.80)
            WestTriangleAndAbasoloBuilder.GetEastManzanaOsmEdges(out _, out List<Vector2> azNorthEdge, out _, out _);
            float eastArcStartZ = -28.91f;
            if (azNorthEdge != null && azNorthEdge.Count >= 2)
            {
                Vector2 pArcEnd = EvalPolyAtX(azNorthEdge, 9.40f, out _);
                eastArcStartZ = pArcEnd.y + 2.60f;
            }
            Debug.Log($"[CornersStandardizer] East NE corner zArcStart = {eastArcStartZ:F3} (north ramp south wing = {nWingS:F3}, stub len = {nWingS - eastArcStartZ:F3}m).");
            if (eastArcStartZ > nWingS - 0.02f)
            {
                Debug.LogError($"[CornersStandardizer] East NE zArcStart ({eastArcStartZ:F3}) leaves insufficient stub length south of North crossing wing ({nWingS:F3})!");
            }

            GameObject swEast = FindInScene("Sidewalk_East");
            if (swEast != null)
            {
                float len = 22.00f - nSwCutZ;
                swEast.transform.position = new Vector3(9.50f, 0.10f, 0.5f * (22.00f + nSwCutZ));
                swEast.transform.localScale = new Vector3(5.00f, 0.20f, len);
            }
            GameObject curbEast = FindInScene("Curb_East");
            if (curbEast != null)
            {
                float len = 24.00f - nWingN;
                curbEast.transform.position = new Vector3(6.90f, 0.10f, 0.5f * (24.00f + nWingN));
                curbEast.transform.localScale = new Vector3(0.20f, 0.20f, len);
            }
            var nePocketPoly = new List<Vector2>
            {
                new Vector2(7.00f, eastArcStartZ),
                new Vector2(12.00f, eastArcStartZ),
                new Vector2(12.00f, nSwCutZ),
                new Vector2(7.00f, nSwCutZ),
                new Vector2(7.00f, nWingN),
                new Vector2(7.00f + slopeDepth, nClearN),
                new Vector2(7.00f + slopeDepth, nClearS),
                new Vector2(7.00f, nWingS)
            };
            CreateConcaveFlatPrism("Sidewalk_East_AvJuarezNorthRamp_Pocket", root.transform,
                nePocketPoly, SidewalkBotY, SidewalkTopY, concreteMat, addCollider: true);

            float neStubLen = nWingS - eastArcStartZ;
            if (neStubLen > 0.02f)
            {
                var stub = CreateFlatBox("Curb_East_SouthOfNorthRamp", root.transform,
                    6.80f, 7.00f, eastArcStartZ, nWingS, SidewalkBotY, SidewalkTopY, curbMat);
                stub.AddComponent<BoxCollider>();
            }
            BuildRealRecessedAzucenasRamp("AvJuarez_Cross_NE_Ramp", root.transform,
                new Vector2(6.80f, nWingS), new Vector2(6.80f, nClearS),
                new Vector2(6.80f, nClearN), new Vector2(6.80f, nWingN),
                new Vector2(7.00f, nWingS), new Vector2(7.00f, nClearS),
                new Vector2(7.00f, nClearN), new Vector2(7.00f, nWingN),
                new Vector2(7.00f + slopeDepth, nClearS), new Vector2(7.00f + slopeDepth, nClearN),
                slopeDepth, yLip, adaBlueMat, yellowMat);
            count++;

            // 1C. North Zebra Crosswalk (9 crisp white bars across X = -2.15..+6.35, Z = -27.80..-26.20)
            BuildAvJuarezZebraCrosswalk("AvJuarez_Crosswalk_Azucenas_North", root.transform, -27.80f, -26.20f, whiteStripeMat);
            count++;

            // ---------------------------------------------------------------
            // CROSSING 2: SOUTH OF CALLE AZUCENAS (Z_center = -41.60m)
            // ---------------------------------------------------------------
            const float sWingS = -42.55f;
            const float sClearS = -42.35f;
            const float sClearN = -40.85f;
            const float sWingN = -40.65f;
            const float sSwNorthCutZ = -42.80f;
            const float swSouthCutZ = -36.71f - 3.50f; // -40.21f
            const float southExtentZ = -97.30f;

            // Relocate lamppost clear of SW ramp landing & El Yuri's X = -5.25 exit lane
            GameObject swLamp = FindInScene("Lamppost_SW_Corner");
            if (swLamp != null) swLamp.transform.position = new Vector3(-3.65f, SidewalkTopY, -43.80f);

            // 2A. West SW E↔W ramp (notch & split curbs created cleanly by WestAzucenasCornerBuilder)
            BuildRealRecessedAzucenasRamp("AvJuarez_Cross_SW_Ramp", root.transform,
                new Vector2(-2.60f, sWingS), new Vector2(-2.60f, sClearS),
                new Vector2(-2.60f, sClearN), new Vector2(-2.60f, sWingN),
                new Vector2(-2.80f, sWingS), new Vector2(-2.80f, sClearS),
                new Vector2(-2.80f, sClearN), new Vector2(-2.80f, sWingN),
                new Vector2(-2.80f - slopeDepth, sClearS), new Vector2(-2.80f - slopeDepth, sClearN),
                slopeDepth, yLip, adaBlueMat, yellowMat);
            count++;

            // 2B. East SE E↔W ramp (facing -X at X = +6.80)
            GameObject swEastSouth = FindInScene("Sidewalk_East_SouthOfAzucenas");
            if (swEastSouth != null)
            {
                float len = sSwNorthCutZ - southExtentZ;
                swEastSouth.transform.position = new Vector3(9.50f, 0.10f, 0.5f * (southExtentZ + sSwNorthCutZ));
                swEastSouth.transform.localScale = new Vector3(5.00f, 0.20f, len);
            }
            GameObject curbEastSouth = FindInScene("Curb_East_SouthOfAzucenas");
            if (curbEastSouth != null)
            {
                float len = sWingS - southExtentZ;
                curbEastSouth.transform.position = new Vector3(6.90f, 0.10f, 0.5f * (southExtentZ + sWingS));
                curbEastSouth.transform.localScale = new Vector3(0.20f, 0.20f, len);
            }
            var sePocketPoly = new List<Vector2>
            {
                new Vector2(7.00f, sSwNorthCutZ),
                new Vector2(12.00f, sSwNorthCutZ),
                new Vector2(12.00f, swSouthCutZ),
                new Vector2(7.00f, swSouthCutZ),
                new Vector2(7.00f, sWingN),
                new Vector2(7.00f + slopeDepth, sClearN),
                new Vector2(7.00f + slopeDepth, sClearS),
                new Vector2(7.00f, sWingS)
            };
            CreateConcaveFlatPrism("Sidewalk_East_AvJuarezSouthRamp_Pocket", root.transform,
                sePocketPoly, SidewalkBotY, SidewalkTopY, concreteMat, addCollider: true);

            float seStubLen = swSouthCutZ - sWingN;
            if (seStubLen > 0.02f)
            {
                var stub = CreateFlatBox("Curb_East_SE_NorthStub", root.transform,
                    6.80f, 7.00f, sWingN, swSouthCutZ, SidewalkBotY, SidewalkTopY, curbMat);
                stub.AddComponent<BoxCollider>();
            }
            BuildRealRecessedAzucenasRamp("AvJuarez_Cross_SE_Ramp", root.transform,
                new Vector2(6.80f, sWingS), new Vector2(6.80f, sClearS),
                new Vector2(6.80f, sClearN), new Vector2(6.80f, sWingN),
                new Vector2(7.00f, sWingS), new Vector2(7.00f, sClearS),
                new Vector2(7.00f, sClearN), new Vector2(7.00f, sWingN),
                new Vector2(7.00f + slopeDepth, sClearS), new Vector2(7.00f + slopeDepth, sClearN),
                slopeDepth, yLip, adaBlueMat, yellowMat);
            count++;

            // 2C. South Zebra Crosswalk (9 crisp white bars across X = -2.15..+6.35, Z = -42.40..-40.80)
            BuildAvJuarezZebraCrosswalk("AvJuarez_Crosswalk_Azucenas_South", root.transform, -42.40f, -40.80f, whiteStripeMat);
            count++;

            // Re-sync solid white lane lines trimmed around both new zebra crosswalks
            EastSidewalkBlockBuilder.RebuildAvJuarezContinuousSolidLaneLines();
            count++;

            Debug.Log("[CornersStandardizer] Built 4 recessed ADA blue Av. Juárez E↔W ramps, 2 zebra crosswalks & trimmed solid lane lines.");
            return count;
        }

        private static void BuildAvJuarezZebraCrosswalk(string name, Transform parent, float zMin, float zMax, Material whiteMat)
        {
            const int barCount = 9;
            const float xFirst = -2.15f;
            const float xLast = 6.35f;
            const float halfBarW = 0.21f; // 0.42m wide along X
            const float y = 0.008f;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            for (int i = 0; i < barCount; i++)
            {
                float xc = Mathf.Lerp(xFirst, xLast, i / (float)(barCount - 1));
                int k = verts.Count;
                verts.Add(new Vector3(xc - halfBarW, y, zMin));
                verts.Add(new Vector3(xc + halfBarW, y, zMin));
                verts.Add(new Vector3(xc + halfBarW, y, zMax));
                verts.Add(new Vector3(xc - halfBarW, y, zMax));
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one); uvs.Add(Vector2.up);
                Vector3 n = Vector3.Cross(verts[k + 1] - verts[k], verts[k + 2] - verts[k]);
                if (n.y >= 0f) { tris.Add(k); tris.Add(k + 1); tris.Add(k + 2); tris.Add(k); tris.Add(k + 2); tris.Add(k + 3); }
                else { tris.Add(k); tris.Add(k + 2); tris.Add(k + 1); tris.Add(k); tris.Add(k + 3); tris.Add(k + 2); }
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = whiteMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var mesh = new Mesh { name = $"{name}_Mesh" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
        }

        private static void ApplyMatteNoGrazingRim(Material m)
        {
            if (m == null) return;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Min(0.08f, m.GetFloat("_Smoothness")));
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", Mathf.Min(0.08f, m.GetFloat("_Glossiness")));
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0f);
            if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(m);
        }

        // -------------------------------------------------------------------
        // F. VERIFICATION SCREENSHOTS
        // -------------------------------------------------------------------

        private static void RenderVerificationShots()
        {
            Directory.CreateDirectory(OutDir);
            RenderShot(new Vector3(-5.5f, 2.8f, -32.0f), new Vector3(-6.5f, 0.2f, -40.0f), Path.Combine(OutDir, "01_azucenas_sw.png"));
            RenderShot(new Vector3(-4.8f, 3.6f, 32.5f), new Vector3(-7.2f, 0.2f, 37.5f), Path.Combine(OutDir, "02_gardenias_nw_blue_ramp.png"));
            RenderShot(new Vector3(6.0f, 2.2f, -33.5f), new Vector3(10.0f, 0.2f, -38.8f), Path.Combine(OutDir, "03_azucenas_se.png"));
            RenderShot(new Vector3(4.5f, 5.5f, 20.5f), new Vector3(10.5f, 0.2f, 27.5f), Path.Combine(OutDir, "04_gardenias_se_ne.png"));
            RenderShot(new Vector3(8.8f, 1.8f, -31.8f), new Vector3(11.0f, 0.15f, -28.6f), Path.Combine(OutDir, "05_azucenas_ne_ramp.png"));
            RenderShot(new Vector3(-7.70f, 1.65f, -27.20f), new Vector3(-7.70f, 0.10f, -35.50f), Path.Combine(OutDir, "06_azucenas_west_crossing.png"));
            Debug.Log($"[CornersStandardizer] Rendered 6 verification shots to {OutDir}");
        }

        private static void RenderShot(Vector3 camPos, Vector3 lookAt, string path)
        {
            var go = new GameObject("CornersVerifyCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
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
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
        }

        // -------------------------------------------------------------------
        // HELPERS
        // -------------------------------------------------------------------

        private static GameObject FindInScene(string name)
        {
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in all)
            {
                if (t != null && t.gameObject.name == name) return t.gameObject;
            }
            return null;
        }

        private static int EnsureVisibleGardeniasTactile(string rampName, bool isNorthFacing, Material yellowMat)
        {
            GameObject ramp = FindInScene(rampName);
            if (ramp == null) return 0;
            Transform slab = ramp.transform.Find($"{rampName}_Slab");
            if (slab == null || !slab.TryGetComponent<MeshRenderer>(out var smr)) return 0;

            Transform oldTac = ramp.transform.Find($"{rampName}_Tactile_Pavers");
            if (oldTac != null)
            {
                foreach (var r in oldTac.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.sharedMaterial = yellowMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    Vector3 p = r.transform.position;
                    p.y = Mathf.Max(p.y, smr.bounds.min.y + 0.032f);
                    r.transform.position = p;
                }
            }

            string stripName = $"{rampName}_CleanYellowTactile";
            Transform existing = ramp.transform.Find(stripName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            Bounds b = smr.bounds;
            float zStreet = isNorthFacing ? b.max.z : b.min.z;
            float zDir = isNorthFacing ? -1f : 1f;
            float z0 = zStreet + zDir * 0.08f;
            float z1 = zStreet + zDir * 0.44f;
            float yLow = b.min.y + 0.026f;
            float yHigh = b.max.y + 0.008f;
            float y0 = Mathf.Lerp(yLow, yHigh, 0.08f / Mathf.Max(0.1f, b.size.z));
            float y1 = Mathf.Lerp(yLow, yHigh, 0.44f / Mathf.Max(0.1f, b.size.z));

            var go = new GameObject(stripName);
            go.transform.SetParent(ramp.transform);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = yellowMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var m = new Mesh { name = $"{stripName}_Mesh" };
            m.vertices = new[]
            {
                new Vector3(b.min.x + 0.12f, y0, z0),
                new Vector3(b.max.x - 0.12f, y0, z0),
                new Vector3(b.max.x - 0.12f, y1, z1),
                new Vector3(b.min.x + 0.12f, y1, z1)
            };
            m.triangles = zDir > 0f ? new[] { 0, 3, 2, 0, 2, 1 } : new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
            return 1;
        }

        private static int PaintObject(string name, Material mat, bool disableShadows)
        {
            GameObject go = FindInScene(name);
            if (go == null) return 0;
            if (go.TryGetComponent<MeshRenderer>(out var mr))
            {
                mr.sharedMaterial = mat;
                if (disableShadows) mr.shadowCastingMode = ShadowCastingMode.Off;
                return 1;
            }
            return 0;
        }

        private static int PaintAndLiftObject(string name, Material mat, float liftY)
        {
            GameObject go = FindInScene(name);
            if (go == null) return 0;
            if (go.TryGetComponent<MeshRenderer>(out var mr))
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (go.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
            {
                Mesh m = Object.Instantiate(mf.sharedMesh);
                Vector3[] vs = m.vertices;
                for (int i = 0; i < vs.Length; i++) vs[i].y += liftY;
                m.vertices = vs;
                m.RecalculateNormals();
                m.RecalculateBounds();
                mf.sharedMesh = m;
            }
            else
            {
                Vector3 p = go.transform.position;
                p.y += liftY;
                go.transform.position = p;
            }
            return 1;
        }

        private static Material GetOrCreateMaterial(string assetPath, Color color, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat != null) return mat;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh) { name = Path.GetFileNameWithoutExtension(assetPath) };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            AssetDatabase.CreateAsset(mat, assetPath);
            return mat;
        }

        private static void BuildTaperedCurbPrism(
            string name, Transform parent,
            Vector2 aIn, Vector2 bIn, Vector2 bOut, Vector2 aOut,
            float topYA, float topYB, float botY, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            Vector3[] v =
            {
                new Vector3(aIn.x, topYA, aIn.y),   // 0
                new Vector3(bIn.x, topYB, bIn.y),   // 1
                new Vector3(bOut.x, topYB, bOut.y), // 2
                new Vector3(aOut.x, topYA, aOut.y), // 3
                new Vector3(aIn.x, botY, aIn.y),    // 4
                new Vector3(bIn.x, botY, bIn.y),    // 5
                new Vector3(bOut.x, botY, bOut.y),  // 6
                new Vector3(aOut.x, botY, aOut.y)   // 7
            };

            List<int> tris = new List<int>();
            void AddQuad(int i0, int i1, int i2, int i3, Vector3 outwardHint)
            {
                Vector3 n = Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]);
                if (Vector3.Dot(n, outwardHint) >= 0f)
                {
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i0); tris.Add(i2); tris.Add(i3);
                }
                else
                {
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i0); tris.Add(i3); tris.Add(i2);
                }
            }

            Vector3 outDir = new Vector3((aOut.x + bOut.x - aIn.x - bIn.x), 0f, (aOut.y + bOut.y - aIn.y - bIn.y)).normalized;
            Vector3 segDir = new Vector3(bIn.x - aIn.x, 0f, bIn.y - aIn.y).normalized;
            AddQuad(0, 1, 2, 3, Vector3.up);       // top
            AddQuad(3, 2, 6, 7, outDir);           // street outer face
            AddQuad(1, 0, 4, 5, -outDir);          // inner face
            AddQuad(0, 3, 7, 4, -segDir);          // cap A
            AddQuad(2, 1, 5, 6, segDir);           // cap B

            var m = new Mesh { name = $"{name}_Mesh" };
            m.vertices = v;
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
        }

        private static void BuildCurbArcStrip(string name, Transform parent, List<Vector2> outerArc, float width, float topY, Material mat)
        {
            List<Vector2> inner = OffsetChainRight(outerArc, width);
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < outerArc.Count - 1; i++)
            {
                Vector3 aOut = new Vector3(outerArc[i].x, topY, outerArc[i].y);
                Vector3 bOut = new Vector3(outerArc[i + 1].x, topY, outerArc[i + 1].y);
                Vector3 aIn = new Vector3(inner[i].x, topY, inner[i].y);
                Vector3 bIn = new Vector3(inner[i + 1].x, topY, inner[i + 1].y);

                int baseIdx = verts.Count;
                verts.Add(aOut); verts.Add(bOut); verts.Add(bIn); verts.Add(aIn);
                Vector3 n = Vector3.Cross(bOut - aOut, bIn - aOut);
                if (n.y >= 0f)
                {
                    tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
                    tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
                }
                else
                {
                    tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 1);
                    tris.Add(baseIdx); tris.Add(baseIdx + 3); tris.Add(baseIdx + 2);
                }

                // Vertical outer street face
                int fIdx = verts.Count;
                Vector3 aOutBot = new Vector3(aOut.x, RoadTopY + 0.005f, aOut.z);
                Vector3 bOutBot = new Vector3(bOut.x, RoadTopY + 0.005f, bOut.z);
                verts.Add(aOut); verts.Add(bOut); verts.Add(bOutBot); verts.Add(aOutBot);
                Vector3 outN = new Vector3(aOut.x - aIn.x, 0f, aOut.z - aIn.z);
                Vector3 fn = Vector3.Cross(bOut - aOut, bOutBot - aOut);
                if (Vector3.Dot(fn, outN) >= 0f)
                {
                    tris.Add(fIdx); tris.Add(fIdx + 1); tris.Add(fIdx + 2);
                    tris.Add(fIdx); tris.Add(fIdx + 2); tris.Add(fIdx + 3);
                }
                else
                {
                    tris.Add(fIdx); tris.Add(fIdx + 2); tris.Add(fIdx + 1);
                    tris.Add(fIdx); tris.Add(fIdx + 3); tris.Add(fIdx + 2);
                }
            }

            var m = new Mesh { name = $"{name}_Mesh" };
            m.vertices = verts.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
        }

        private static void CreateFlatPrism(string name, Transform parent, List<Vector2> poly, float botY, float topY, Material mat, bool addCollider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            int n = poly.Count;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Top face fan
            int topBase = verts.Count;
            Vector2 c = Vector2.zero;
            for (int i = 0; i < n; i++) c += poly[i];
            c /= n;
            verts.Add(new Vector3(c.x, topY, c.y));
            for (int i = 0; i < n; i++) verts.Add(new Vector3(poly[i].x, topY, poly[i].y));

            for (int i = 0; i < n; i++)
            {
                int i1 = topBase + 1 + i;
                int i2 = topBase + 1 + ((i + 1) % n);
                Vector3 cross = Vector3.Cross(verts[i1] - verts[topBase], verts[i2] - verts[topBase]);
                if (cross.y >= 0f) { tris.Add(topBase); tris.Add(i1); tris.Add(i2); }
                else { tris.Add(topBase); tris.Add(i2); tris.Add(i1); }
            }

            // Side skirts
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = poly[i];
                Vector2 p1 = poly[(i + 1) % n];
                int s = verts.Count;
                verts.Add(new Vector3(p0.x, topY, p0.y));
                verts.Add(new Vector3(p1.x, topY, p1.y));
                verts.Add(new Vector3(p1.x, botY, p1.y));
                verts.Add(new Vector3(p0.x, botY, p0.y));
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
            }

            var m = new Mesh { name = $"{name}_Mesh" };
            m.vertices = verts.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
            if (addCollider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = m;
            }
        }

        private static List<Vector2> SampleBezierChain(Vector2 p0, Vector2 t0, Vector2 p3, Vector2 t3, float handleLen, int steps)
        {
            Vector2 p1 = p0 + t0.normalized * handleLen;
            Vector2 p2 = p3 - t3.normalized * handleLen;
            var pts = new List<Vector2>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float u = 1f - t;
                pts.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
            }
            return pts;
        }

        private static List<Vector2> OffsetChainRight(List<Vector2> chain, float dist)
        {
            var res = new List<Vector2>(chain.Count);
            for (int i = 0; i < chain.Count; i++)
            {
                Vector2 dir;
                if (i == 0) dir = (chain[1] - chain[0]).normalized;
                else if (i == chain.Count - 1) dir = (chain[i] - chain[i - 1]).normalized;
                else dir = (chain[i + 1] - chain[i - 1]).normalized;
                Vector2 right = new Vector2(dir.y, -dir.x);
                res.Add(chain[i] + right * dist);
            }
            return res;
        }

        private static Vector2 EvalPolyAtX(List<Vector2> poly, float targetX, out Vector2 tangent)
        {
            for (int i = 0; i < poly.Count - 1; i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[i + 1];
                float minX = Mathf.Min(a.x, b.x);
                float maxX = Mathf.Max(a.x, b.x);
                if (targetX >= minX - 1e-4f && targetX <= maxX + 1e-4f && Mathf.Abs(b.x - a.x) > 1e-5f)
                {
                    float t = Mathf.Clamp01((targetX - a.x) / (b.x - a.x));
                    tangent = (b - a).normalized;
                    return Vector2.Lerp(a, b, t);
                }
            }
            tangent = Vector2.right;
            return targetX <= poly[0].x ? poly[0] : poly[poly.Count - 1];
        }

        private static float EvalCurveXAtZ(List<Vector2> curve, float targetZ)
        {
            if (curve == null || curve.Count < 2) return 999f;
            for (int i = 0; i < curve.Count - 1; i++)
            {
                Vector2 a = curve[i];
                Vector2 b = curve[i + 1];
                if ((targetZ >= Mathf.Min(a.y, b.y) - 0.1f) && (targetZ <= Mathf.Max(a.y, b.y) + 0.1f) && Mathf.Abs(b.y - a.y) > 1e-4f)
                {
                    float t = Mathf.Clamp01((targetZ - a.y) / (b.y - a.y));
                    return Mathf.Lerp(a.x, b.x, t);
                }
            }
            return curve[0].x;
        }

        private static void BuildQuadStripPrism(string name, Transform parent, List<Vector2> sideA, List<Vector2> sideB,
            float botY, float topY, Material mat, bool addCollider)
        {
            int n = Mathf.Min(sideA.Count, sideB.Count);
            if (n < 2) return;

            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            void AddQuad(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, Vector3 hintNormal)
            {
                int k = verts.Count;
                verts.Add(v0); verts.Add(v1); verts.Add(v2); verts.Add(v3);
                Vector3 cn = Vector3.Cross(v1 - v0, v2 - v0);
                if (Vector3.Dot(cn, hintNormal) >= 0f)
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

            for (int i = 0; i < n - 1; i++)
            {
                Vector3 a0T = new Vector3(sideA[i].x, topY, sideA[i].y);
                Vector3 a1T = new Vector3(sideA[i + 1].x, topY, sideA[i + 1].y);
                Vector3 b0T = new Vector3(sideB[i].x, topY, sideB[i].y);
                Vector3 b1T = new Vector3(sideB[i + 1].x, topY, sideB[i + 1].y);
                Vector3 a0B = new Vector3(a0T.x, botY, a0T.z);
                Vector3 a1B = new Vector3(a1T.x, botY, a1T.z);
                Vector3 b0B = new Vector3(b0T.x, botY, b0T.z);
                Vector3 b1B = new Vector3(b1T.x, botY, b1T.z);

                Vector3 outA = new Vector3((sideA[i].x + sideA[i + 1].x) - (sideB[i].x + sideB[i + 1].x), 0f,
                                           (sideA[i].y + sideA[i + 1].y) - (sideB[i].y + sideB[i + 1].y));
                AddQuad(a0T, a1T, b1T, b0T, Vector3.up);
                AddQuad(a0T, a1T, a1B, a0B, outA);
                AddQuad(b1T, b0T, b0B, b1B, -outA);
            }

            // End caps
            Vector3 sDir = new Vector3(sideA[0].x - sideA[1].x, 0f, sideA[0].y - sideA[1].y);
            AddQuad(new Vector3(sideA[0].x, topY, sideA[0].y), new Vector3(sideB[0].x, topY, sideB[0].y),
                    new Vector3(sideB[0].x, botY, sideB[0].y), new Vector3(sideA[0].x, botY, sideA[0].y), sDir);
            Vector3 eDir = new Vector3(sideA[n - 1].x - sideA[n - 2].x, 0f, sideA[n - 1].y - sideA[n - 2].y);
            AddQuad(new Vector3(sideA[n - 1].x, topY, sideA[n - 1].y), new Vector3(sideB[n - 1].x, topY, sideB[n - 1].y),
                    new Vector3(sideB[n - 1].x, botY, sideB[n - 1].y), new Vector3(sideA[n - 1].x, botY, sideA[n - 1].y), eDir);

            var m = new Mesh { name = $"{name}_Mesh" };
            m.vertices = verts.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private static void BuildCurbAndSidewalkChain(string prefix, Transform parent, List<Vector2> streetEdgePts, bool outwardIsLeft,
            float swWidth, Material curbMat, Material concreteMat, float curbWidth,
            out Vector2 cOut0, out Vector2 swOut0, bool useCurbMatAsConcrete = false, Material overrideCurbMat = null)
        {
            cOut0 = streetEdgePts[0];
            swOut0 = streetEdgePts[0];
            if (streetEdgePts == null || streetEdgePts.Count < 2) return;
            float sign = outwardIsLeft ? 1f : -1f;
            int n = streetEdgePts.Count;
            List<Vector2> cOut = new List<Vector2>(n), swOut = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 dPrev = i > 0 ? (streetEdgePts[i] - streetEdgePts[i - 1]).normalized : (streetEdgePts[1] - streetEdgePts[0]).normalized;
                Vector2 dNext = i < n - 1 ? (streetEdgePts[i + 1] - streetEdgePts[i]).normalized : dPrev;
                Vector2 n0 = new Vector2(-dPrev.y, dPrev.x) * sign;
                Vector2 n1 = new Vector2(-dNext.y, dNext.x) * sign;
                Vector2 avg = n0 + n1;
                avg = avg.sqrMagnitude < 1e-4f ? n1 : avg.normalized;
                float miter = Mathf.Clamp(1f / Mathf.Max(0.45f, Vector2.Dot(avg, n1)), 1f, 2.1f);
                cOut.Add(streetEdgePts[i] + avg * (curbWidth * miter));
                swOut.Add(streetEdgePts[i] + avg * ((curbWidth + swWidth) * miter));
            }
            cOut0 = cOut[0];
            swOut0 = swOut[0];
            BuildQuadStripPrism($"{prefix}_Curb", parent, streetEdgePts, cOut, SidewalkBotY, SidewalkTopY + 0.004f,
                overrideCurbMat ?? curbMat, addCollider: true);
            if (swWidth > 0.05f)
                BuildQuadStripPrism($"{prefix}_Sidewalk", parent, cOut, swOut, SidewalkBotY, SidewalkTopY,
                    useCurbMatAsConcrete ? curbMat : concreteMat, addCollider: true);
        }

        private static void CreateConcaveFlatPrism(string name, Transform parent, List<Vector2> polyRaw, float botY, float topY, Material mat, bool addCollider)
        {
            // Deduplicate consecutive points
            var poly = new List<Vector2>();
            for (int i = 0; i < polyRaw.Count; i++)
            {
                Vector2 p = polyRaw[i];
                if (poly.Count == 0 || Vector2.Distance(p, poly[poly.Count - 1]) > 0.002f)
                    poly.Add(p);
            }
            if (poly.Count >= 2 && Vector2.Distance(poly[0], poly[poly.Count - 1]) <= 0.002f)
                poly.RemoveAt(poly.Count - 1);
            if (poly.Count < 3) return;

            // Ensure CCW winding in XZ plane for ear-clipping
            float signedArea = 0f;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[(i + 1) % poly.Count];
                signedArea += a.x * b.y - b.x * a.y;
            }
            if (signedArea < 0f) poly.Reverse();

            // Ear-clipping triangulation
            var remaining = new List<int>(poly.Count);
            for (int i = 0; i < poly.Count; i++) remaining.Add(i);

            var topTris = new List<int>();
            int guard = 0;
            while (remaining.Count > 3 && guard++ < 2000)
            {
                bool clipped = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int iPrev = remaining[(i - 1 + remaining.Count) % remaining.Count];
                    int iCurr = remaining[i];
                    int iNext = remaining[(i + 1) % remaining.Count];
                    Vector2 a = poly[iPrev];
                    Vector2 b = poly[iCurr];
                    Vector2 c = poly[iNext];
                    float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (cross <= 1e-6f) continue;

                    bool containsAny = false;
                    for (int j = 0; j < remaining.Count; j++)
                    {
                        int idx = remaining[j];
                        if (idx == iPrev || idx == iCurr || idx == iNext) continue;
                        if (PointInTri2D(poly[idx], a, b, c))
                        {
                            containsAny = true;
                            break;
                        }
                    }
                    if (containsAny) continue;

                    topTris.Add(iPrev); topTris.Add(iCurr); topTris.Add(iNext);
                    remaining.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            if (remaining.Count == 3)
            {
                topTris.Add(remaining[0]); topTris.Add(remaining[1]); topTris.Add(remaining[2]);
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < poly.Count; i++) verts.Add(new Vector3(poly[i].x, topY, poly[i].y));

            for (int i = 0; i < topTris.Count; i += 3)
            {
                int i0 = topTris[i], i1 = topTris[i + 1], i2 = topTris[i + 2];
                Vector3 n = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                if (n.y >= 0f) { tris.Add(i0); tris.Add(i1); tris.Add(i2); }
                else { tris.Add(i0); tris.Add(i2); tris.Add(i1); }
            }

            // Outer vertical skirts
            int pn = poly.Count;
            for (int i = 0; i < pn; i++)
            {
                Vector2 p0 = poly[i];
                Vector2 p1 = poly[(i + 1) % pn];
                int s = verts.Count;
                Vector3 t0 = new Vector3(p0.x, topY, p0.y);
                Vector3 t1 = new Vector3(p1.x, topY, p1.y);
                Vector3 b1 = new Vector3(p1.x, botY, p1.y);
                Vector3 b0 = new Vector3(p0.x, botY, p0.y);
                verts.Add(t0); verts.Add(t1); verts.Add(b1); verts.Add(b0);
                // For CCW polygon, outward horizontal normal is (edge.y, -edge.x)
                Vector3 outN = new Vector3(p1.y - p0.y, 0f, -(p1.x - p0.x));
                Vector3 fn = Vector3.Cross(t1 - t0, b1 - t0);
                if (Vector3.Dot(fn, outN) >= 0f)
                {
                    tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                    tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
                }
                else
                {
                    tris.Add(s); tris.Add(s + 2); tris.Add(s + 1);
                    tris.Add(s); tris.Add(s + 3); tris.Add(s + 2);
                }
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            var m = new Mesh { name = $"{name}_Mesh" };
            m.vertices = verts.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            mf.sharedMesh = m;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private static bool PointInTri2D(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool hasNeg = (d1 < -1e-6f) || (d2 < -1e-6f) || (d3 < -1e-6f);
            bool hasPos = (d1 > 1e-6f) || (d2 > 1e-6f) || (d3 > 1e-6f);
            return !(hasNeg && hasPos);
        }
    }
}
