using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Replaces the provisional Queue_Rail_R_Ext_57..66 guardrails along the east rim of the
    /// Abasolo underpass (Z = 55.80m to Z = 68.01m, X = 16.45m) with a continuous poured-concrete
    /// parapet wall topped by galvanized steel framing and double-sided chain-link safety mesh,
    /// seamlessly connecting Walkway_Fence_Seg01 (north) to Queue_Rail_R_48 (south).
    /// </summary>
    public static class EastOverpassParapetAndMeshBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string RootName = "EastWalkway_AbasoloOverpass_ParapetAndMesh";
        private const string ChainLinkTexPath = "Assets/Textures/Environment/T_BridgeOverpass_ChainLinkMesh.png";
        private const string ChainLinkMatPath = "Assets/Settings/BridgeOverpass_SafetyMesh.mat";

        private const float CenterX = 16.45f;
        private const float WallHalfWidth = 0.11f;     // X in [16.34, 16.56]
        private const float CopingHalfWidth = 0.14f;   // X in [16.31, 16.59]
        private const float CopingHeight = 0.06f;
        private const float ZStart = 55.80f;
        private const float ZMid = 64.50f;
        private const float ZEnd = 68.01f;
        private const float WallTopSouthY = 1.600f;
        private const float WallTopNorthY = 1.590f;
        private const float MeshTopY = 2.930f;

        private static readonly string[] LegacyRailNames =
        {
            "Queue_Rail_R_Ext_57_Post1", "Queue_Rail_R_Ext_57_Bar", "Queue_Rail_R_Ext_57_Post2",
            "Queue_Rail_R_Ext_60_Post1", "Queue_Rail_R_Ext_60_Bar", "Queue_Rail_R_Ext_60_Post2",
            "Queue_Rail_R_Ext_63_Post1", "Queue_Rail_R_Ext_63_Bar", "Queue_Rail_R_Ext_63_Post2",
            "Queue_Rail_R_Ext_66_Post1", "Queue_Rail_R_Ext_66_Bar", "Queue_Rail_R_Ext_66_Post2"
        };

        [MenuItem("MyVirtualCommunity/Build East Overpass Parapet & Safety Mesh")]
        public static void BuildAndSave()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 1. Remove legacy provisional guardrail pieces
            int removedLegacy = 0;
            foreach (string name in LegacyRailNames)
            {
                GameObject old = GameObject.Find(name);
                if (old != null)
                {
                    UnityEngine.Object.DestroyImmediate(old);
                    removedLegacy++;
                }
            }

            // Idempotency: destroy any previous build of this group
            GameObject existingRoot = GameObject.Find(RootName);
            if (existingRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(existingRoot);
            }

            // 2. Reuse coherent scene materials
            Material concreteMat = FindSharedMaterial("Walkway_Fence_Seg01")
                ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/ConcreteWall.mat")
                ?? CreateOrGetLitMat("Assets/Settings/BridgeOverpass_Concrete.mat", new Color(0.62f, 0.63f, 0.64f), 0.0f, 0.22f);

            Material copingMat = CreateOrGetLitMat(
                "Assets/Settings/BridgeOverpass_ConcreteCoping.mat",
                new Color(0.46f, 0.47f, 0.49f),
                0.0f,
                0.28f);

            Material steelMat = FindSharedMaterial("Walkway_Slab_Seg01_PostE_0")
                ?? CreateOrGetLitMat("Assets/Settings/BridgeOverpass_Steel.mat", new Color(0.66f, 0.68f, 0.70f), 0.65f, 0.50f);

            Material meshMat = EnsureChainLinkMaterial();

            // Parent cleanly under EastWalkway root if present, otherwise scene root
            GameObject root = new GameObject(RootName);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            // 3. Build continuous concrete parapet wall (Z = 55.80..68.01)
            BuildSlopedBoxSlab("Parapet_Main_Flat_Z55_64", root.transform,
                CenterX - WallHalfWidth, CenterX + WallHalfWidth,
                ZStart, ZMid,
                GetEastEdgeFloorY(ZStart) - 0.05f, GetEastEdgeFloorY(ZMid) - 0.05f,
                WallTopSouthY, WallTopSouthY,
                concreteMat, addCollider: true);

            BuildSlopedBoxSlab("Parapet_Transition_Z64_68", root.transform,
                CenterX - WallHalfWidth, CenterX + WallHalfWidth,
                ZMid, ZEnd,
                GetEastEdgeFloorY(ZMid) - 0.05f, GetEastEdgeFloorY(ZEnd) - 0.05f,
                WallTopSouthY, WallTopNorthY,
                concreteMat, addCollider: true);

            // Molded concrete coping cap crowning the parapet
            BuildSlopedBoxSlab("Parapet_Coping_Flat_Z55_64", root.transform,
                CenterX - CopingHalfWidth, CenterX + CopingHalfWidth,
                ZStart, ZMid,
                WallTopSouthY, WallTopSouthY,
                WallTopSouthY + CopingHeight, WallTopSouthY + CopingHeight,
                copingMat, addCollider: false);

            BuildSlopedBoxSlab("Parapet_Coping_Transition_Z64_68", root.transform,
                CenterX - CopingHalfWidth, CenterX + CopingHalfWidth,
                ZMid, ZEnd,
                WallTopSouthY, WallTopNorthY,
                WallTopSouthY + CopingHeight, WallTopNorthY + CopingHeight,
                copingMat, addCollider: false);

            // Terminal concrete pilasters anchoring south (junction to Queue_Rail_R_48) and north (junction to Walkway_Fence_Seg01)
            CreateBox("Parapet_Pilaster_South_Z55_80", root.transform,
                new Vector3(CenterX, (GetEastEdgeFloorY(ZStart) - 0.05f + WallTopSouthY + CopingHeight + 0.02f) * 0.5f, ZStart),
                new Vector3(0.30f, (WallTopSouthY + CopingHeight + 0.02f) - (GetEastEdgeFloorY(ZStart) - 0.05f), 0.30f),
                concreteMat, addCollider: true);

            CreateBox("Parapet_Pilaster_North_Z68_01", root.transform,
                new Vector3(CenterX, (GetEastEdgeFloorY(ZEnd) - 0.05f + WallTopNorthY + CopingHeight + 0.02f) * 0.5f, ZEnd),
                new Vector3(0.30f, (WallTopNorthY + CopingHeight + 0.02f) - (GetEastEdgeFloorY(ZEnd) - 0.05f), 0.30f),
                concreteMat, addCollider: true);

            // 4. Galvanized steel posts, base plates, 3 continuous horizontal rails, and 6 chain-link mesh panels
            const int postCount = 7;
            float[] postZ = new float[postCount];
            float[] postBaseY = new float[postCount];
            for (int i = 0; i < postCount; i++)
            {
                float t = i / (float)(postCount - 1);
                float z = Mathf.Lerp(ZStart, ZEnd, t);
                float baseY = GetWallTopY(z) + CopingHeight;
                postZ[i] = z;
                postBaseY[i] = baseY;

                float postHeight = MeshTopY - baseY + 0.04f;
                CreateBox($"SafetyMesh_Post_{i + 1}", root.transform,
                    new Vector3(CenterX, baseY + postHeight * 0.5f, z),
                    new Vector3(0.08f, postHeight, 0.08f),
                    steelMat, addCollider: false);

                CreateBox($"SafetyMesh_BasePlate_{i + 1}", root.transform,
                    new Vector3(CenterX, baseY + 0.0125f, z),
                    new Vector3(0.16f, 0.025f, 0.16f),
                    steelMat, addCollider: false);
            }

            float[] railHeightsFromTop = { MeshTopY, 2.28f, -1f }; // -1f = follow baseY + 0.04f (lower rail)
            string[] railNames = { "TopRail", "MidRail", "BottomRail" };
            for (int s = 0; s < postCount - 1; s++)
            {
                float zA = postZ[s];
                float zB = postZ[s + 1];
                float yBaseA = postBaseY[s] + 0.02f;
                float yBaseB = postBaseY[s + 1] + 0.02f;

                for (int r = 0; r < railHeightsFromTop.Length; r++)
                {
                    float yA = railHeightsFromTop[r] < 0f ? yBaseA : railHeightsFromTop[r];
                    float yB = railHeightsFromTop[r] < 0f ? yBaseB : railHeightsFromTop[r];
                    CreateSegmentBar($"SafetyMesh_{railNames[r]}_{s + 1}", root.transform,
                        new Vector3(CenterX, yA, zA),
                        new Vector3(CenterX, yB, zB),
                        r == 0 ? 0.065f : 0.045f,
                        steelMat);
                }

                // Chain-link safety mesh quad spanning between adjacent posts
                CreateVerticalMeshPanel($"SafetyMesh_Panel_{s + 1}", root.transform,
                    CenterX, zA, zB, yBaseA, yBaseB, MeshTopY, meshMat);
            }

            // Full-height invisible safety barrier collider preventing any fall into Abasolo underpass
            var barrier = new GameObject("SafetyMesh_BarrierCollider");
            barrier.transform.SetParent(root.transform);
            barrier.transform.position = new Vector3(CenterX, (0.50f + MeshTopY) * 0.5f, (ZStart + ZEnd) * 0.5f);
            var bc = barrier.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.24f, MeshTopY - 0.50f, ZEnd - ZStart + 0.10f);

            // 5. Clean junction flange receiving Queue_Rail_R_48 bar at Z = 55.80m
            GameObject queueRail48 = GameObject.Find("Queue_Rail_R_48");
            float flangeY = 1.22f;
            float flangeX = 16.48f;
            if (queueRail48 != null)
            {
                Transform bar = queueRail48.transform.Find("Rail_Bar");
                if (bar != null)
                {
                    flangeY = bar.position.y;
                    flangeX = bar.position.x;
                    // Nudge Rail_Bar slightly north only if there's any small gap to the pilaster face (Z=55.65)
                    Vector3 bp = bar.position;
                    float barNorthEnd = bp.z + bar.localScale.z * 0.5f;
                    float pilasterSouthFace = ZStart - 0.15f;
                    if (barNorthEnd < pilasterSouthFace - 0.01f)
                    {
                        float extra = pilasterSouthFace - barNorthEnd + 0.03f;
                        bar.localScale = new Vector3(bar.localScale.x, bar.localScale.y, bar.localScale.z + extra);
                        bar.position = new Vector3(bp.x, bp.y, bp.z + extra * 0.5f);
                    }
                }
            }
            CreateBox("SouthGuardrail_JunctionFlange", root.transform,
                new Vector3(flangeX, flangeY, ZStart - 0.155f),
                new Vector3(0.18f, 0.18f, 0.04f),
                steelMat, addCollider: false);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log($"[EastOverpassParapetAndMeshBuilder] DONE | removedLegacy={removedLegacy} | Z=[{ZStart:F2}, {ZEnd:F2}] | X={CenterX:F2} | wallTop={WallTopSouthY:F3}->{WallTopNorthY:F3} | meshTop={MeshTopY:F3}");

            CaptureVerificationScreenshots();
        }

        private static float GetEastEdgeFloorY(float z)
        {
            if (z <= ZMid) return 0.520f;
            float t = Mathf.Clamp01((z - ZMid) / (68.015f - ZMid));
            return Mathf.Lerp(0.520f, 0.4432f, t);
        }

        private static float GetWallTopY(float z)
        {
            if (z <= ZMid) return WallTopSouthY;
            float t = Mathf.Clamp01((z - ZMid) / (ZEnd - ZMid));
            return Mathf.Lerp(WallTopSouthY, WallTopNorthY, t);
        }

        private static Material FindSharedMaterial(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            if (go == null) return null;
            var mr = go.GetComponent<MeshRenderer>();
            return mr != null ? mr.sharedMaterial : null;
        }

        private static Material CreateOrGetLitMat(string path, Color color, float metallic, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureChainLinkMaterial()
        {
            // Generate crisp 256x256 galvanized diamond chain-link alpha texture
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color wireColor = new Color(0.76f, 0.78f, 0.81f, 1.0f);
            Color wireHighlight = new Color(0.90f, 0.92f, 0.94f, 1.0f);
            Color clear = new Color(0f, 0f, 0f, 0f);

            const int cells = 4; // 4x4 diamonds per tile -> ~0.32m tile -> crisp 8cm diamonds
            float cell = size / (float)cells;
            float halfThick = 2.6f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float fx = (x % cell) / cell;
                    float fy = (y % cell) / cell;
                    float d1 = Mathf.Abs(fx + fy - 1.0f) * cell * 0.7071f;
                    float d2 = Mathf.Abs(fx - fy) * cell * 0.7071f;
                    float d = Mathf.Min(d1, d2);

                    if (d <= halfThick)
                    {
                        float shade = 1.0f - (d / halfThick);
                        Color c = Color.Lerp(wireColor, wireHighlight, shade * 0.55f);
                        c.a = 1.0f;
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }
            tex.Apply();

            Directory.CreateDirectory(Path.GetDirectoryName(ChainLinkTexPath));
            File.WriteAllBytes(ChainLinkTexPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ChainLinkTexPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(ChainLinkTexPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            Texture2D importedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ChainLinkTexPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ChainLinkMatPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                Directory.CreateDirectory(Path.GetDirectoryName(ChainLinkMatPath));
                AssetDatabase.CreateAsset(mat, ChainLinkMatPath);
            }

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", importedTex);
            else if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", importedTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.72f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.48f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1.0f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.45f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0.0f); // Double-sided
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool addCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
            if (!addCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            return go;
        }

        private static void CreateSegmentBar(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.001f) return;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.forward, d.normalized);
            go.transform.localScale = new Vector3(thickness, thickness, len);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
        }

        private static void BuildSlopedBoxSlab(
            string name, Transform parent,
            float xMin, float xMax, float zMin, float zMax,
            float yBotS, float yBotN, float yTopS, float yTopN,
            Material mat, bool addCollider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;

            Mesh mesh = new Mesh { name = $"{name}_Mesh" };
            Vector3 vNW = new Vector3(xMin, yTopN, zMax);
            Vector3 vNE = new Vector3(xMax, yTopN, zMax);
            Vector3 vSE = new Vector3(xMax, yTopS, zMin);
            Vector3 vSW = new Vector3(xMin, yTopS, zMin);
            Vector3 vbNW = new Vector3(xMin, yBotN, zMax);
            Vector3 vbNE = new Vector3(xMax, yBotN, zMax);
            Vector3 vbSE = new Vector3(xMax, yBotS, zMin);
            Vector3 vbSW = new Vector3(xMin, yBotS, zMin);

            mesh.vertices = new[]
            {
                vNW, vNE, vSE, vSW,       // Top
                vbSW, vbSE, vbNE, vbNW,   // Bottom
                vSW, vSE, vbSE, vbSW,     // South
                vNE, vNW, vbNW, vbNE,     // North
                vNW, vSW, vbSW, vbNW,     // West
                vSE, vNE, vbNE, vbSE      // East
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

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (addCollider)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        private static void CreateVerticalMeshPanel(
            string name, Transform parent,
            float x, float zA, float zB,
            float yBaseA, float yBaseB, float yTop,
            Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;

            float width = Mathf.Abs(zB - zA);
            float avgHeight = yTop - (yBaseA + yBaseB) * 0.5f;
            float uScale = width / 0.36f;
            float vScale = avgHeight / 0.36f;

            Mesh mesh = new Mesh { name = $"{name}_Mesh" };
            mesh.vertices = new[]
            {
                new Vector3(x, yBaseA, zA),
                new Vector3(x, yBaseB, zB),
                new Vector3(x, yTop, zB),
                new Vector3(x, yTop, zA)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(uScale, 0f),
                new Vector2(uScale, vScale),
                new Vector2(0f, vScale)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        private static void CaptureVerificationScreenshots()
        {
            string outDir = Environment.GetEnvironmentVariable("MVC_PARAPET_SHOTS_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                outDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "EastOverpassParapet_Verification");
            }
            Directory.CreateDirectory(outDir);

            // Shot 1: Matching user's NE angle showing continuation into Walkway_Fence_Seg01
            CaptureShot(
                new Vector3(13.80f, 2.35f, 59.50f),
                new Vector3(16.60f, 1.55f, 65.50f),
                Path.Combine(outDir, "01_overpass_parapet_north_junction.png"));

            // Shot 2: Matching user's SE angle showing parapet + mesh meeting Queue_Rail_R_48
            CaptureShot(
                new Vector3(13.40f, 2.25f, 61.50f),
                new Vector3(16.60f, 1.45f, 55.80f),
                Path.Combine(outDir, "02_overpass_parapet_south_junction.png"));

            // Shot 3: Pedestrian eye-level corridor view looking North along the walkway
            CaptureShot(
                new Vector3(15.35f, 1.95f, 52.80f),
                new Vector3(16.15f, 1.75f, 66.50f),
                Path.Combine(outDir, "03_walkway_eye_level_full_span.png"));
        }

        private static void CaptureShot(Vector3 camPos, Vector3 lookAt, string savePath)
        {
            const int w = 1280, h = 720;
            var camGo = new GameObject("TempParapetCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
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
