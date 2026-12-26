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
    /// Fixes two visual defects observed at the Paso del Norte bridge entrance & corridor:
    /// 1. Eliminates Z-fighting/flickering at the accessible ramp mouth by lifting
    ///    Sidewalk_Ramp_ExitLip_Z54_55, Sidewalk_Ramp_BlueExitLanding_Z54_55, and the
    ///    south edge of Sidewalk_Ramp_BlueChute_Z54_56 cleanly from Y=0.400m to Y=0.404m
    ///    (4 mm above Bridge_Span_Deck at Y=0.400m) and disabling shadow casting on the lip.
    /// 2. Flattens painted road markings (crosswalk bars, lane lines, dividers, dashes,
    ///    and pavement arrows) across BorderCorridorScene to thin 2 mm paint films flush
    ///    with the asphalt/deck and turns off shadow casting so they read as paint instead
    ///    of raised steps.
    /// </summary>
    public static class BridgeRampAndRoadMarkingsFixer
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const float PaintThickness = 0.002f;
        private const float PaintCenterOffsetAboveSurface = 0.0025f;
        private const float RampMouthTopY = 0.404f;
        private const float RampMidTopY = 0.400f + (56.70f - 55.20f) / 2.80f * (0.520f - 0.400f); // 0.4642857f

        [MenuItem("MyVirtualCommunity/Fix Bridge Ramp Flickering & Flatten Road Markings")]
        public static void ApplyAndSave()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            int rampSlabsUpdated = FixAccessibleRampEntranceFlickering();
            int markingsFlattened = FlattenAllRoadMarkings();
            int shadowsDisabled = DisableShadowCastingOnCombinedMarkings();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log($"[BridgeRampAndRoadMarkingsFixer] DONE | rampSlabsUpdated={rampSlabsUpdated} | markingsFlattened={markingsFlattened} | combinedShadowsOff={shadowsDisabled}");

            CaptureVerificationScreenshots();
        }

        private static int FixAccessibleRampEntranceFlickering()
        {
            int count = 0;

            GameObject exitLip = GameObject.Find("Sidewalk_Ramp_ExitLip_Z54_55");
            if (exitLip != null)
            {
                UpdateSlabMesh(exitLip, 13.85f, 14.00f, 54.00f, 55.20f, RampMouthTopY, RampMouthTopY, 0.350f);
                var mr = exitLip.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                }
                count++;
                Debug.Log("[BridgeRampAndRoadMarkingsFixer] Lifted Sidewalk_Ramp_ExitLip_Z54_55 to Y=0.404m (shadowCasting Off).");
            }

            GameObject blueLanding = GameObject.Find("Sidewalk_Ramp_BlueExitLanding_Z54_55");
            if (blueLanding != null)
            {
                UpdateSlabMesh(blueLanding, 14.00f, 15.05f, 54.00f, 55.20f, RampMouthTopY, RampMouthTopY, 0.200f);
                count++;
                Debug.Log("[BridgeRampAndRoadMarkingsFixer] Lifted Sidewalk_Ramp_BlueExitLanding_Z54_55 to Y=0.404m.");
            }

            GameObject blueChute = GameObject.Find("Sidewalk_Ramp_BlueChute_Z54_56");
            if (blueChute != null)
            {
                UpdateSlabMesh(blueChute, 14.00f, 15.05f, 55.20f, 56.70f, RampMouthTopY, RampMidTopY, 0.200f);
                count++;
                Debug.Log("[BridgeRampAndRoadMarkingsFixer] Connected Sidewalk_Ramp_BlueChute_Z54_56 south edge to Y=0.404m.");
            }

            return count;
        }

        private static int FlattenAllRoadMarkings()
        {
            int flattened = 0;
            MeshRenderer[] renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null) continue;
                GameObject go = mr.gameObject;
                string name = go.name;
                string parentName = go.transform.parent != null ? go.transform.parent.name : string.Empty;

                bool isSpanFlatMarking =
                    name.StartsWith("Span_Crosswalk_Bar_", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("Span_Divider12_Dash_", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("Span_Divider34_Solid_", StringComparison.OrdinalIgnoreCase);

                bool isStreetFlatMarking =
                    name.StartsWith("Crosswalk_Gardenias_East_Bar_", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("Crosswalk_Gardenias_West_Bar_", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("LaneDash_X", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("SolidLine_Main_Divider_", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("SolidLine_South_Divider_", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("TaxiLane_Divider_", StringComparison.OrdinalIgnoreCase);

                bool isBridgeSlopedMarking =
                    name.StartsWith("Bridge_LaneLine_", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("Plaza_LaneLine_", StringComparison.OrdinalIgnoreCase) ||
                    (name.Contains("_Divider12_Dash_") && !name.StartsWith("Span_", StringComparison.OrdinalIgnoreCase)) ||
                    (name.Contains("_Divider34_Solid") && !name.StartsWith("Span_", StringComparison.OrdinalIgnoreCase));

                bool isArrowChild =
                    (parentName.StartsWith("Span_Arrow_", StringComparison.OrdinalIgnoreCase) ||
                     parentName.Contains("_Arrow_Lane") ||
                     parentName.StartsWith("Ramp_Arrow_", StringComparison.OrdinalIgnoreCase)) &&
                    mr.GetComponent<MeshFilter>() != null;

                bool isArrowSelf =
                    name.StartsWith("Span_Arrow_", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("_Arrow_Lane") ||
                    name.StartsWith("Ramp_Arrow_", StringComparison.OrdinalIgnoreCase);

                if (isSpanFlatMarking)
                {
                    Vector3 p = go.transform.position;
                    Vector3 s = go.transform.localScale;
                    go.transform.position = new Vector3(p.x, 0.400f + PaintCenterOffsetAboveSurface, p.z);
                    go.transform.localScale = new Vector3(s.x, PaintThickness, s.z);
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    flattened++;
                }
                else if (isStreetFlatMarking)
                {
                    Vector3 p = go.transform.position;
                    Vector3 s = go.transform.localScale;
                    go.transform.position = new Vector3(p.x, PaintCenterOffsetAboveSurface, p.z);
                    go.transform.localScale = new Vector3(s.x, PaintThickness, s.z);
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    flattened++;
                }
                else if (isBridgeSlopedMarking)
                {
                    Vector3 s = go.transform.localScale;
                    float oldSy = s.y;
                    if (oldSy > PaintThickness)
                    {
                        float deltaDown = (oldSy - PaintThickness) * 0.5f;
                        go.transform.position += go.transform.up * (-deltaDown);
                        go.transform.localScale = new Vector3(s.x, PaintThickness, s.z);
                    }
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    flattened++;
                }
                else if (isArrowChild || isArrowSelf)
                {
                    Vector3 s = go.transform.localScale;
                    if (s.y > 0.004f && s.y < 0.08f)
                    {
                        float deltaDown = (s.y - PaintThickness) * 0.5f;
                        go.transform.position += go.transform.up * (-deltaDown);
                        go.transform.localScale = new Vector3(s.x, PaintThickness, s.z);
                    }
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    flattened++;
                }
            }

            // Also flatten any non-scaled baked arrow meshes right on the flat Span deck to Y = 0.4025m
            foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go.name.StartsWith("Span_Arrow_", StringComparison.OrdinalIgnoreCase))
                {
                    Vector3 p = go.transform.position;
                    if (p.y > 0.405f && p.y < 0.430f)
                    {
                        go.transform.position = new Vector3(p.x, 0.403f, p.z);
                    }
                }
            }

            return flattened;
        }

        private static int DisableShadowCastingOnCombinedMarkings()
        {
            string[] combinedNames =
            {
                "Markings_East_AllStreets_White",
                "Markings_East_AllStreets_Yellow",
                "Markings_Gardenias_West",
                "Roadway_Calle_Azucenas_West_Markings",
                "Roadway_IgnacioMariscal_Markings",
                "Abasolo_Continuous_Markings",
                "Abasolo_Yellow_LaneDividers",
                "Ramp_Corner_NE_Tactile_Pavers",
                "Ramp_Corner_SE_Tactile_Pavers",
                "TactilePad_Manzana_NW_Mariscal",
                "TactilePad_Manzana_SW_Azucenas",
                "TactilePad_Manzana_SW_Mariscal"
            };

            int count = 0;
            foreach (string objName in combinedNames)
            {
                GameObject go = GameObject.Find(objName);
                if (go == null) continue;
                var mrs = go.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var mr in mrs)
                {
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    count++;
                }
                if (objName.Contains("Tactile"))
                {
                    Vector3 s = go.transform.localScale;
                    if (s.y > 0.004f && s.y <= 0.02f)
                    {
                        float deltaDown = (s.y - 0.003f) * 0.5f;
                        go.transform.position += Vector3.down * deltaDown;
                        go.transform.localScale = new Vector3(s.x, 0.003f, s.z);
                    }
                }
            }

            return count;
        }

        private static void UpdateSlabMesh(
            GameObject go,
            float xMin, float xMax, float zMin, float zMax,
            float yStart, float yEnd, float yBottom)
        {
            MeshFilter mf = go.GetComponent<MeshFilter>();
            if (mf == null) return;
            Mesh mesh = new Mesh { name = $"{go.name}_Mesh" };
            Vector3 vNW = new Vector3(xMin, yEnd, zMax);
            Vector3 vNE = new Vector3(xMax, yEnd, zMax);
            Vector3 vSE = new Vector3(xMax, yStart, zMin);
            Vector3 vSW = new Vector3(xMin, yStart, zMin);
            Vector3 vbNW = new Vector3(xMin, yBottom, zMax);
            Vector3 vbNE = new Vector3(xMax, yBottom, zMax);
            Vector3 vbSE = new Vector3(xMax, yBottom, zMin);
            Vector3 vbSW = new Vector3(xMin, yBottom, zMin);

            mesh.vertices = new Vector3[]
            {
                vNW, vNE, vSE, vSW,
                vbSW, vbSE, vbNE, vbNW,
                vSW, vSE, vbSE, vbSW,
                vNE, vNW, vbNW, vbNE,
                vNW, vSW, vbSW, vbNW,
                vSE, vNE, vbNE, vbSE
            };
            int[] tris = new int[36];
            for (int f = 0; f < 6; f++)
            {
                int b = f * 4;
                tris[f * 6 + 0] = b; tris[f * 6 + 1] = b + 1; tris[f * 6 + 2] = b + 2;
                tris[f * 6 + 3] = b; tris[f * 6 + 4] = b + 2; tris[f * 6 + 5] = b + 3;
            }
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;

            var mc = go.GetComponent<MeshCollider>();
            if (mc != null) mc.sharedMesh = mesh;
        }

        private static void CaptureVerificationScreenshots()
        {
            string outDir = Environment.GetEnvironmentVariable("MVC_FIX_SHOTS_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                outDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "BridgeRampFix_Verification");
            }
            Directory.CreateDirectory(outDir);

            // Shot 1: Matching user angle at the blue accessible ramp mouth & yellow railing
            CaptureShot(
                new Vector3(11.30f, 1.85f, 52.35f),
                new Vector3(14.55f, 0.72f, 55.25f),
                Path.Combine(outDir, "01_ramp_mouth_and_crosswalk_fixed.png"));

            // Shot 2: Close-up grazing shot of crosswalk stripes on Bridge_Span_Deck (confirm flat paint, no step shadow)
            CaptureShot(
                new Vector3(9.50f, 0.85f, 52.60f),
                new Vector3(12.20f, 0.41f, 54.60f),
                Path.Combine(outDir, "02_crosswalk_paint_closeup.png"));

            // Shot 3: Bridge lane lines & arrows looking north
            CaptureShot(
                new Vector3(4.20f, 2.20f, 52.00f),
                new Vector3(4.20f, 0.80f, 76.00f),
                Path.Combine(outDir, "03_bridge_markings_north.png"));
        }

        private static void CaptureShot(Vector3 camPos, Vector3 lookAt, string savePath)
        {
            const int w = 1280, h = 720;
            var camGo = new GameObject("TempRampFixCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 450f;
            camGo.transform.position = camPos;
            camGo.transform.LookAt(lookAt);

            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(savePath, tex.EncodeToPNG());
            RenderTexture.active = prev;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
