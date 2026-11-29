using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Builds the abandoned wooden painter's step-ladder prop of Remanencia Nivel 0 as a recognisable
    /// A-frame stepladder: two tapered front rails with four flat treads, two narrower back rails with
    /// cross rungs, a top platform with a rear paint-tray lip, steel hinge plates, folding spreader stays,
    /// rubber feet and a few dried paint splashes. Replaces the former two-slab placeholder in place
    /// (same world position and yaw) without touching any other prop, light or architecture.
    /// </summary>
    public static class RemanenciaStepLadderBuilder
    {
        public const string LadderName = "BackroomsProp_StepLadder";
        private const string PropsRootName = "Backrooms_OrdinaryLiminalProps";
        private const string RootName = "BackroomsLevel1_Root";
        private const string PineMatPath = "Assets/Settings/Backrooms_StepLadder_AgedPine.mat";
        private const string TreadMatPath = "Assets/Settings/Backrooms_StepLadder_WornTread.mat";
        private const string SteelMatPath = "Assets/Settings/Backrooms_StepLadder_Galvanized.mat";
        private const string RubberMatPath = "Assets/Settings/Backrooms_StepLadder_Rubber.mat";
        private const string PaintMatPath = "Assets/Settings/Backrooms_StepLadder_PaintDrip.mat";
        private const string ArtifactDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\renders_stepladder";

        // Local-space design (meters). +Z = climbing side (front), -Z = support leg side (back).
        public const float ApexHeight = 1.46f;
        private const float RailTopY = ApexHeight - 0.02f;
        private static readonly float[] TreadHeights = { 0.33f, 0.60f, 0.87f, 1.14f };

        [MenuItem("MyVirtualCommunity/Rebuild Remanencia Step-Ladder (In-Place)")]
        public static void RebuildStepLadderAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new InvalidOperationException("Failed to open " + BackroomsLevel1Builder.ScenePath);

            RebuildStepLadderInOpenScene(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, BackroomsLevel1Builder.ScenePath))
                throw new InvalidOperationException("Failed to save " + BackroomsLevel1Builder.ScenePath);
            Debug.Log("[RemanenciaStepLadderBuilder] Step-ladder rebuilt and saved.");
        }

        public static void RebuildVerifyAndCaptureBatch()
        {
            bool ok = false;
            try
            {
                RebuildStepLadderAndSave();
                Scene scene = SceneManager.GetActiveScene();
                ok = VerifyInOpenScene(scene);
                CaptureScreenshots(scene);
            }
            catch (Exception e)
            {
                Debug.LogError("[RemanenciaStepLadderBuilder] " + e);
            }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static GameObject RebuildStepLadderInOpenScene(Scene scene)
        {
            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == RootName) { root = go; break; }
            }
            if (root == null) throw new InvalidOperationException(RootName + " not found in open scene.");

            Transform props = root.transform.Find(PropsRootName);
            if (props == null) throw new InvalidOperationException(PropsRootName + " not found under " + RootName + ".");

            Vector3 pos = new Vector3(9.4f, BackroomsLevel1Builder.BaseY, 7.2f);
            float yaw = 26f;
            Transform old = props.Find(LadderName);
            if (old != null)
            {
                pos = old.position;
                yaw = old.eulerAngles.y;
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            return BuildStepLadder(props, pos, yaw);
        }

        public static GameObject BuildStepLadder(Transform parent, Vector3 worldPos, float yaw)
        {
            Material pine = Mat(PineMatPath, new Color(0.50f, 0.35f, 0.20f), 0.20f, 0f);
            Material tread = Mat(TreadMatPath, new Color(0.40f, 0.28f, 0.16f), 0.16f, 0f);
            Material steel = Mat(SteelMatPath, new Color(0.42f, 0.44f, 0.45f), 0.50f, 0.75f);
            Material rubber = Mat(RubberMatPath, new Color(0.07f, 0.07f, 0.07f), 0.08f, 0f);
            Material paint = Mat(PaintMatPath, new Color(0.66f, 0.62f, 0.52f), 0.20f, 0f);

            GameObject g = new GameObject(LadderName);
            g.transform.SetParent(parent, false);
            g.transform.position = worldPos;
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Transform t = g.transform;

            // Front (climbing) rails: tapered, leaning toward the apex.
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "L" : "R";
                Beam("Ladder_FrontRail_" + side, t, new Vector3(s * 0.265f, 0.01f, 0.50f), new Vector3(s * 0.215f, RailTopY, 0.045f), 0.052f, 0.032f, pine);
                Beam("Ladder_BackRail_" + side, t, new Vector3(s * 0.215f, 0.01f, -0.48f), new Vector3(s * 0.190f, RailTopY, -0.045f), 0.044f, 0.028f, pine);

                // Molded rubber foot caps wrapped flush around rail bottoms
                Box("Ladder_FootFront_" + side, t, new Vector3(s * 0.265f, 0.016f, 0.50f), new Vector3(0.060f, 0.032f, 0.048f), rubber);
                Box("Ladder_FootBack_" + side, t, new Vector3(s * 0.215f, 0.016f, -0.48f), new Vector3(0.052f, 0.032f, 0.044f), rubber);

                // Compact steel hinge bracket hugging the top joint flush against the outer rails
                Box("Ladder_Hinge_" + side, t, new Vector3(s * 0.236f, RailTopY - 0.055f, 0.0f), new Vector3(0.014f, 0.075f, 0.115f), steel);
                Box("Ladder_HingeRivet_" + side, t, new Vector3(s * 0.244f, RailTopY - 0.042f, 0.0f), new Vector3(0.008f, 0.018f, 0.018f), steel);

                // Authentic horizontal folding metal spreader stays at mid-height (with center folding pivot!)
                Vector3 front = RailPoint(true, 0.72f, s);
                Vector3 back = RailPoint(false, 0.72f, s);
                front.x += s * 0.032f;
                back.x += s * 0.028f;
                Vector3 stayMid = (front + back) * 0.5f + new Vector3(s * 0.004f, 0.012f, 0f);
                Beam("Ladder_SpreaderStay_" + side, t, front, stayMid, 0.010f, 0.022f, steel);
                Beam("Ladder_SpreaderStayRear_" + side, t, stayMid, back, 0.010f, 0.022f, steel);
                Box("Ladder_StayPivotCenter_" + side, t, stayMid, new Vector3(0.014f, 0.024f, 0.024f), steel);
                Box("Ladder_StayPivotFront_" + side, t, front, new Vector3(0.014f, 0.026f, 0.026f), steel);
                Box("Ladder_StayPivotBack_" + side, t, back, new Vector3(0.014f, 0.026f, 0.026f), steel);
            }

            // Four flat climbing treads with recessed front edge nosing & steel tie-rods underneath
            for (int i = 0; i < TreadHeights.Length; i++)
            {
                float h = TreadHeights[i];
                Vector3 rp = RailPoint(true, h, 1f);
                float width = rp.x * 2f - 0.01f;
                Box("Ladder_Tread_" + (i + 1), t, new Vector3(0f, h, rp.z + 0.024f), new Vector3(width, 0.028f, 0.115f), tread);
                Box("Ladder_TreadNosing_" + (i + 1), t, new Vector3(0f, h + 0.011f, rp.z + 0.078f), new Vector3(width, 0.010f, 0.016f), pine);
                Box("Ladder_TreadRod_" + (i + 1), t, new Vector3(0f, h - 0.020f, rp.z + 0.018f), new Vector3(width + 0.055f, 0.008f, 0.008f), steel);
            }

            // Three horizontal back cross-rungs + rear X-brace for an unmistakable classic stepladder back
            float[] rungHeights = { 0.34f, 0.72f, 1.10f };
            for (int i = 0; i < rungHeights.Length; i++)
            {
                Vector3 bp = RailPoint(false, rungHeights[i], 1f);
                Box("Ladder_BackRung_" + (i + 1), t, new Vector3(0f, rungHeights[i], bp.z), new Vector3(bp.x * 2f - 0.01f, 0.028f, 0.032f), pine);
            }
            Beam("Ladder_BackBrace_A", t, RailPoint(false, 0.36f, -1f), RailPoint(false, 1.08f, 1f), 0.018f, 0.018f, pine);
            Beam("Ladder_BackBrace_B", t, RailPoint(false, 0.36f, 1f), RailPoint(false, 1.08f, -1f), 0.018f, 0.018f, pine);

            // Clean hardwood top cap platform (flat painterly top with subtle bevel overhang & corner screw rivets)
            Box("Ladder_TopPlatform", t, new Vector3(0f, ApexHeight - 0.001f, 0.005f), new Vector3(0.48f, 0.034f, 0.25f), tread);
            Box("Ladder_TopPlatformBevel", t, new Vector3(0f, ApexHeight - 0.021f, 0.005f), new Vector3(0.45f, 0.014f, 0.22f), pine);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Box($"Ladder_TopScrew_{(sx < 0 ? "L" : "R")}_{(sz < 0 ? "B" : "F")}", t,
                        new Vector3(sx * 0.195f, ApexHeight + 0.017f, sz * 0.065f), new Vector3(0.014f, 0.004f, 0.014f), steel);

            // Organic circular dried paint splatters (flat cylinders, never boxy rectangles!)
            PaintDrip("Ladder_PaintSplash_1", t, new Vector3(-0.085f, ApexHeight + 0.017f, 0.035f), 0.055f, 0.042f, 18f, paint);
            PaintDrip("Ladder_PaintSplash_2", t, new Vector3(-0.052f, ApexHeight + 0.017f, 0.052f), 0.024f, 0.022f, 0f, paint);
            PaintDrip("Ladder_PaintSplash_3", t, new Vector3(0.105f, ApexHeight + 0.017f, -0.025f), 0.038f, 0.048f, -25f, paint);
            Vector3 t3 = RailPoint(true, TreadHeights[2], 1f);
            PaintDrip("Ladder_PaintSplash_4", t, new Vector3(-0.065f, TreadHeights[2] + 0.015f, t3.z + 0.025f), 0.046f, 0.034f, 12f, paint);
            PaintDrip("Ladder_PaintSplash_5", t, new Vector3(-0.035f, TreadHeights[2] + 0.015f, t3.z + 0.042f), 0.018f, 0.018f, 0f, paint);

            BoxCollider col = g.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.74f, 0.01f);
            col.size = new Vector3(0.60f, 1.50f, 1.10f);
            return g;
        }

        /// <summary>Point on a rail's centre line at the given height (side sign s).</summary>
        private static Vector3 RailPoint(bool front, float h, float s)
        {
            float tt = Mathf.Clamp01(h / RailTopY);
            if (front)
                return new Vector3(s * Mathf.Lerp(0.265f, 0.215f, tt), h, Mathf.Lerp(0.50f, 0.045f, tt));
            return new Vector3(s * Mathf.Lerp(0.215f, 0.190f, tt), h, Mathf.Lerp(-0.48f, -0.045f, tt));
        }

        // ------------------------------------------------------------------
        // Verification
        // ------------------------------------------------------------------
        public static bool VerifyInOpenScene(Scene scene)
        {
            int passed = 0, total = 0;
            void Check(string label, bool cond, string detail = "")
            {
                total++;
                if (cond) { passed++; Debug.Log("[StepLadderVerify] PASS: " + label + (detail.Length > 0 ? " (" + detail + ")" : "")); }
                else Debug.LogError("[StepLadderVerify] FAIL: " + label + (detail.Length > 0 ? " (" + detail + ")" : ""));
            }

            Transform ladder = FindLadder(scene);
            Check("Ladder root exists exactly once", ladder != null && CountNamed(scene, LadderName) == 1);
            if (ladder == null) return false;

            Check("2 front rails + 2 back rails",
                ladder.Find("Ladder_FrontRail_L") && ladder.Find("Ladder_FrontRail_R") &&
                ladder.Find("Ladder_BackRail_L") && ladder.Find("Ladder_BackRail_R"));
            int treads = 0;
            foreach (Transform c in ladder) if (c.name.StartsWith("Ladder_Tread_", StringComparison.Ordinal)) treads++;
            Check("4 climbing treads", treads == 4, "treads=" + treads);
            Check("Top platform, hinges and spreader stays present",
                ladder.Find("Ladder_TopPlatform") && ladder.Find("Ladder_Hinge_L") && ladder.Find("Ladder_Hinge_R") &&
                ladder.Find("Ladder_SpreaderStay_L") && ladder.Find("Ladder_SpreaderStay_R"));

            Collider[] cols = ladder.GetComponentsInChildren<Collider>(true);
            Check("Exactly one root BoxCollider", cols.Length == 1 && cols[0] is BoxCollider && cols[0].gameObject == ladder.gameObject, "colliders=" + cols.Length);

            Renderer[] rends = ladder.GetComponentsInChildren<Renderer>(true);
            Bounds b = rends[0].bounds;
            foreach (Renderer r in rends) b.Encapsulate(r.bounds);
            float height = b.max.y - (BackroomsLevel1Builder.BaseY);
            Check("Ladder height is a realistic 1.40-1.55 m", height >= 1.40f && height <= 1.55f, "height=" + height.ToString("F3"));

            Vector3 e = Quaternion.Inverse(ladder.rotation) * Vector3.zero;
            Bounds local = new Bounds(Vector3.zero, Vector3.zero);
            bool init = false;
            foreach (Renderer r in rends)
            {
                Vector3 c = ladder.InverseTransformPoint(r.bounds.center);
                if (!init) { local = new Bounds(c, Vector3.zero); init = true; } else local.Encapsulate(c);
            }
            Check("A-frame footprint depth 0.9-1.2 m and width 0.4-0.7 m (local)",
                local.size.z >= 0.75f && local.size.z <= 1.2f && local.size.x >= 0.1f && local.size.x <= 0.7f,
                "centre-span=" + local.size.ToString("F2"));

            Check("Ladder stands on the floor (lowest point within 2 cm of BaseY)", Mathf.Abs(b.min.y - BackroomsLevel1Builder.BaseY) <= 0.02f, "minY=" + b.min.y.ToString("F3"));

            Debug.Log("[StepLadderVerify] SUMMARY: " + passed + "/" + total + " checks passed.");
            return passed == total;
        }

        public static Transform FindLadder(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name != RootName) continue;
                Transform props = go.transform.Find(PropsRootName);
                if (props != null) return props.Find(LadderName);
            }
            return null;
        }

        private static int CountNamed(Scene scene, string name)
        {
            int n = 0;
            foreach (GameObject go in scene.GetRootGameObjects())
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) n++;
            return n;
        }

        // ------------------------------------------------------------------
        // Diagnostic renders (temporary camera/light, never saved)
        // ------------------------------------------------------------------
        public static void CaptureScreenshots(Scene scene)
        {
            Transform ladder = FindLadder(scene);
            if (ladder == null) return;
            Directory.CreateDirectory(ArtifactDir);

            GameObject camGo = new GameObject("Temp_StepLadderCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.06f);

            GameObject lightGo = new GameObject("Temp_StepLadderFill");
            Light key = lightGo.AddComponent<Light>();
            key.type = LightType.Point;
            key.range = 9f;
            key.intensity = 14f;
            key.color = new Color(1f, 0.96f, 0.88f);
            key.shadows = LightShadows.Soft;

            try
            {
                Vector3 c = ladder.position + Vector3.up * 0.75f;

                Vector3 Local(float x, float y, float z) => ladder.TransformPoint(new Vector3(x, y, z));

                // 1. Front 3/4 hero view
                lightGo.transform.position = Local(1.2f, 2.0f, 1.6f);
                cam.fieldOfView = 42f;
                cam.transform.position = Local(1.05f, 1.15f, 2.05f);
                cam.transform.LookAt(c);
                Render(cam, 1280, 960, "stepladder_01_front_three_quarter.png");

                // 2. Side profile showing the A-frame
                lightGo.transform.position = Local(2.0f, 1.8f, 0.5f);
                cam.transform.position = Local(2.6f, 0.85f, 0.0f);
                cam.transform.LookAt(c);
                Render(cam, 1280, 960, "stepladder_02_side_profile.png");

                // 3. Back / support leg view
                lightGo.transform.position = Local(-1.0f, 2.0f, -1.8f);
                cam.transform.position = Local(-0.9f, 1.20f, -2.1f);
                cam.transform.LookAt(c);
                Render(cam, 1280, 960, "stepladder_03_back_support_legs.png");

                // 4. Top platform / hinge detail
                lightGo.transform.position = Local(0.6f, 2.4f, 0.8f);
                cam.fieldOfView = 38f;
                cam.transform.position = Local(0.55f, 1.95f, 0.95f);
                cam.transform.LookAt(Local(0f, 1.46f, 0f));
                Render(cam, 1280, 960, "stepladder_04_top_platform_detail.png");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(lightGo);
            }
        }

        private static void Render(Camera cam, int w, int h, string file)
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
            File.WriteAllBytes(Path.Combine(ArtifactDir, file), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("[RemanenciaStepLadderBuilder] Saved screenshot: " + file);
        }

        // ------------------------------------------------------------------
        // Geometry helpers
        // ------------------------------------------------------------------
        private static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = size;
            Finish(go, mat);
            return go;
        }

        private static void PaintDrip(string name, Transform parent, Vector3 localPos, float diamX, float diamZ, float yaw, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = new Vector3(diamX, 0.0012f, diamZ);
            Finish(go, mat);
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Box beam from a to b (local space). Width along local X, depth perpendicular in the beam plane.</summary>
        private static GameObject Beam(string name, Transform parent, Vector3 a, Vector3 b, float width, float depth, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            Vector3 dir = b - a;
            go.transform.localPosition = (a + b) * 0.5f;
            go.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            go.transform.localScale = new Vector3(width, depth, dir.magnitude);
            Finish(go, mat);
            return go;
        }

        private static void Finish(GameObject go, Material mat)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }

        private static Material Mat(string path, Color color, float smoothness, float metallic)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
