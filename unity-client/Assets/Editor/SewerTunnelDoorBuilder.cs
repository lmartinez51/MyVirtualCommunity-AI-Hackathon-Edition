using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent Editor builder for the Sewer Tunnel steel door (Phase 2):
    /// heavy locked door in the north wall of the Gardenias East sewer branch,
    /// plus its entry trigger. The door is the only way into the hand-dug
    /// SewerTunnelScene; the 'SECTOR ESTE / CLAUSURADO' grate
    /// (EndGrate_Gardenias_East at 24, -3.20, 28) stays intact as the cover story.
    ///
    /// Verified geometry (UndergroundSewerBuilder, read 2026-12-09):
    ///   GardeniasAxisZ = 28.00, EastBranchEndX = 24.00, WalkwayY = -3.20,
    ///   TunnelHalfW = 1.70. Tunnel_Gardenias_East spans X 10.35-24.00.
    ///   Wall_North is centred at Z = 29.84 (0.28 thick) so its inner face is
    ///   Z = 29.70; the wall spans Y -3.275 to -1.675. The Manhole #4 chimney
    ///   bay (X 20.49-21.81) is on the SOUTH side (Z 26.86), so the north wall
    ///   at X = 21 is clean masonry — in the bay the upper wall runs solid
    ///   from the wall top up to the flat shaft ceiling (Y -0.60), so the
    ///   2.0 m door is fully backed by masonry.
    ///   UtilityPipe_North crosses the branch at Y = -1.70, Z = 29.56 with NO
    ///   collider: it passes in front of the upper part of the door, a visual
    ///   detail, not a blocker.
    ///
    /// Door (game coordinates, 1 unit = 1 m, north +Z, east +X):
    ///   root "SewerTunnel_Door" at (21.0, -3.20, 29.70), child of
    ///   Tunnel_Gardenias_East. Hinge pivot on the west jamb (20.5, -3.20,
    ///   29.68); the 1.0 x 2.0 x 0.08 leaf extends +X from the hinge and
    ///   swings to openYaw +100 (south, into the branch — see
    ///   SewerTunnelDoorController for the sign warning). A very dark recess
    ///   panel behind the leaf reads as darkness when the door opens; the
    ///   actual passage is the additive scene transition (entry trigger).
    ///
    /// Safety: the migrate opens BorderCorridorScene, builds/updates ONLY
    /// under SewerTunnel_Door, and saves. It never destroys or disables
    /// existing objects. Ensure helpers configure colliders/meshes/materials
    /// only at CREATION; on update they only move/resize and preserve
    /// existing state.
    /// </summary>
    public static class SewerTunnelDoorBuilder
    {
        public const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string BranchPath = "Underground_Sewer_Network_Root/Sewer_Tunnels_Root/Tunnel_Gardenias_East";
        public const string DoorRootName = "SewerTunnel_Door";

        // --- Door design constants (verified against UndergroundSewerBuilder) ---
        public const float DoorCenterX = 21.0f;    // root X preserved for BorderCorridorScenePostDoorGuard
        public const float BayCenterLocalOffsetX = 0.15f; // centers door cleanly inside [20.49, 21.81] masonry bay (world X = 21.15)
        public const float DoorFloorY = -3.20f;    // walkway Y
        public const float DoorWallZ = 29.70f;     // inner face of Wall_North (28.00 + 1.70)
        public const float DoorHingeX = 20.5f;     // legacy design constant kept for tests
        public const float DoorWidth = 1.0f;       // leaf width (X)
        public const float DoorHeight = 2.0f;      // leaf height (Y)
        public const float BranchCenterZ = 28.0f;  // GardeniasAxisZ

        // --- Materials & procedural weathered steel textures ---
        private const string DoorSteelMatPath = "Assets/Settings/SewerTunnel_DoorSteel.mat";
        private const string DoorFrameMatPath = "Assets/Settings/SewerTunnel_DoorFrame.mat";
        private const string DoorDarkMatPath = "Assets/Settings/SewerTunnel_DoorDark.mat";
        private const string DoorStencilMatPath = "Assets/Settings/SewerTunnel_DoorStencil.mat";
        private const string DoorSteelTexPath = "Assets/Textures/Sewer/T_Sewer_TunnelDoor_Steel.png";
        private const string DoorStencilTexPath = "Assets/Textures/Sewer/T_Sewer_TunnelDoor_Stencil.png";

        [MenuItem("My Virtual Community/Remanencia/Migrate Sewer Tunnel Door")]
        public static void MigrateSewerTunnelDoorAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {ScenePath}.");
            }

            MigrateInOpenScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save {ScenePath}.");
            }

            Debug.Log("[SewerTunnelDoorBuilder] Sewer Tunnel door migrated and saved cleanly.");
        }

        public static void MigrateInOpenScene(Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Refusing migration outside {ScenePath}.");
            }

            // Branch root: must already exist (built by UndergroundSewerBuilder).
            // Never create the sewer here — a missing branch means the wrong scene.
            GameObject branch = GameObject.Find(BranchPath);
            if (branch == null)
            {
                throw new InvalidOperationException(
                    $"SewerTunnelDoorBuilder: '{BranchPath}' not found in {ScenePath}. " +
                    "Run the underground sewer build first; this migrate only adds the door.");
            }

            // Procedural weathered steel & stencil textures (matte to avoid flashlight blowout)
            EnsureWeatheredDoorSteelTexture(DoorSteelTexPath);
            EnsureDoorStencilTexture(DoorStencilTexPath);
            AssetDatabase.Refresh();

            Material steelMat = CreateOrGetTexturedMat(DoorSteelMatPath, DoorSteelTexPath, new Color(0.76f, 0.77f, 0.78f), 0.16f, 0.35f);
            Material frameMat = CreateOrGetColorMat(DoorFrameMatPath, new Color(0.14f, 0.13f, 0.12f), 0.18f, 0.45f);
            Material darkMat = CreateOrGetColorMat(DoorDarkMatPath, new Color(0.02f, 0.02f, 0.02f), 0.10f, 0f);
            Material stencilMat = CreateOrGetTexturedMat(DoorStencilMatPath, DoorStencilTexPath, Color.white, 0.18f, 0.12f);

            BuildDoor(branch.transform, steelMat, frameMat, darkMat, stencilMat);
        }

        private static void BuildDoor(Transform branch, Material steelMat, Material frameMat, Material darkMat, Material stencilMat)
        {
            // Root stays at (21.0, -3.20, 29.70) per BorderCorridorScenePostDoorGuard.
            // All child parts shift by BayCenterLocalOffsetX (+0.15m -> world X=21.15) to center cleanly inside the masonry bay.
            GameObject doorRoot = EnsureChild(branch, DoorRootName);
            doorRoot.transform.position = new Vector3(DoorCenterX, DoorFloorY, DoorWallZ);
            doorRoot.transform.rotation = Quaternion.identity;

            float cx = BayCenterLocalOffsetX;

            // Heavy corroded iron frame + flush floor threshold sill (protrudes 0.12 m south of wall face)
            EnsureBox("Frame_JambWest", doorRoot.transform,
                new Vector3(cx - 0.56f, 1.00f, -0.06f),
                new Vector3(0.12f, 2.00f, 0.12f),
                Quaternion.identity, frameMat, true);
            EnsureBox("Frame_JambEast", doorRoot.transform,
                new Vector3(cx + 0.56f, 1.00f, -0.06f),
                new Vector3(0.12f, 2.00f, 0.12f),
                Quaternion.identity, frameMat, true);
            EnsureBox("Frame_Lintel", doorRoot.transform,
                new Vector3(cx, 2.06f, -0.06f),
                new Vector3(1.24f, 0.12f, 0.12f),
                Quaternion.identity, frameMat, true);
            EnsureBox("Frame_ThresholdSill", doorRoot.transform,
                new Vector3(cx, 0.02f, -0.07f),
                new Vector3(1.22f, 0.04f, 0.14f),
                Quaternion.identity, frameMat, false);

            // Hinge pivot on the centered west jamb
            GameObject pivot = EnsureChild(doorRoot.transform, "DoorHingePivot");
            pivot.transform.localPosition = new Vector3(cx - 0.50f, 0f, -0.02f);
            pivot.transform.localRotation = Quaternion.identity;

            // Weathered steel door leaf: 1.0 x 2.0 x 0.08, solid collider
            EnsureBox("DoorLeaf", pivot.transform,
                new Vector3(0.5f, 1.0f, 0f),
                new Vector3(DoorWidth, DoorHeight, 0.08f),
                Quaternion.identity, steelMat, true);

            // Perimeter stiles & 3 heavy riveted cross-braces (offset cleanly in -Z so zero coplanar faces)
            EnsureBox("DoorLeaf_StileWest", pivot.transform,
                new Vector3(0.055f, 1.00f, -0.052f),
                new Vector3(0.07f, 1.94f, 0.024f),
                Quaternion.identity, frameMat, false);
            EnsureBox("DoorLeaf_StileEast", pivot.transform,
                new Vector3(0.945f, 1.00f, -0.052f),
                new Vector3(0.07f, 1.94f, 0.024f),
                Quaternion.identity, frameMat, false);
            EnsureBox("DoorLeaf_BraceTop", pivot.transform,
                new Vector3(0.5f, 1.78f, -0.058f),
                new Vector3(0.96f, 0.10f, 0.028f),
                Quaternion.identity, frameMat, false);
            EnsureBox("DoorLeaf_BraceMid", pivot.transform,
                new Vector3(0.5f, 1.02f, -0.058f),
                new Vector3(0.96f, 0.08f, 0.026f),
                Quaternion.identity, frameMat, false);
            EnsureBox("DoorLeaf_BraceBottom", pivot.transform,
                new Vector3(0.5f, 0.24f, -0.058f),
                new Vector3(0.96f, 0.10f, 0.028f),
                Quaternion.identity, frameMat, false);

            // 3 cylindrical barrel hinges along west edge
            float[] hingeYs = { 0.34f, 1.02f, 1.70f };
            for (int h = 0; h < hingeYs.Length; h++)
            {
                EnsureCylinder($"DoorLeaf_Hinge_{h}", pivot.transform,
                    new Vector3(0.015f, hingeYs[h], -0.064f),
                    new Vector3(0.048f, 0.075f, 0.048f),
                    Quaternion.identity, frameMat);
            }

            // Heavy lever handle backplate, handle & padlock hasp/housing
            EnsureBox("DoorLeaf_HandlePlate", pivot.transform,
                new Vector3(0.86f, 1.02f, -0.056f),
                new Vector3(0.11f, 0.38f, 0.022f),
                Quaternion.identity, frameMat, false);
            EnsureBox("DoorLeaf_Handle", pivot.transform,
                new Vector3(0.80f, 1.06f, -0.088f),
                new Vector3(0.15f, 0.036f, 0.036f),
                Quaternion.identity, frameMat, false);
            EnsureBox("DoorLeaf_Lock", pivot.transform,
                new Vector3(0.86f, 0.85f, -0.080f),
                new Vector3(0.08f, 0.10f, 0.042f),
                Quaternion.identity, darkMat, false);

            // Weathered yellow/ochre municipal stencil plate cleanly below UtilityPipe_North (local Y=1.50) & rotated +Z toward player
            EnsureBox("DoorLeaf_StencilPlate", pivot.transform,
                new Vector3(0.50f, 1.26f, -0.048f),
                new Vector3(0.56f, 0.21f, 0.016f),
                Quaternion.Euler(0f, 180f, 0f), stencilMat, false);

            // Dark recess behind the leaf (reads as blackness when door swings open)
            EnsureBox("DoorRecess", doorRoot.transform,
                new Vector3(cx, 1.0f, -0.015f),
                new Vector3(DoorWidth, DoorHeight, 0.01f),
                Quaternion.identity, darkMat, false);

            // Controller on the root, wired to the hinge pivot.
            var controller = doorRoot.GetComponent<SewerTunnelDoorController>();
            if (controller == null) controller = doorRoot.AddComponent<SewerTunnelDoorController>();
            controller.doorHingePivot = pivot.transform;

            // Entry trigger centered right in front of the door on the branch side
            GameObject trigger = EnsureTrigger("EntryTrigger", doorRoot.transform,
                new Vector3(cx, 0.9f, -0.55f),
                new Vector3(1.0f, 1.8f, 1.1f));
            var entryTrigger = trigger.GetComponent<SewerTunnelEntryTrigger>();
            if (entryTrigger == null) entryTrigger = trigger.AddComponent<SewerTunnelEntryTrigger>();
            entryTrigger.doorController = controller;
        }

        private static GameObject EnsureChild(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null) return t.gameObject;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        // State-preserving box: at creation it gets a collider (per addCollider), a
        // material and TwoSided shadows; on update it only moves/resizes/re-materials
        // and NEVER touches enabled state or the collider.
        private static GameObject EnsureBox(string name, Transform parent, Vector3 localPos,
            Vector3 localScale, Quaternion localRot, Material mat, bool addCollider)
        {
            Transform t = parent.Find(name);
            GameObject go;
            if (t == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                if (!addCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            else
            {
                go = t.gameObject;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = mat;
            }
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRot;
            return go;
        }

        // Invisible trigger volume (no renderer, no visible mesh). At creation it
        // gets an isTrigger BoxCollider; on update it only moves/resizes and
        // preserves the component.
        private static GameObject EnsureTrigger(string name, Transform parent, Vector3 localPos, Vector3 size)
        {
            Transform t = parent.Find(name);
            GameObject go;
            if (t == null)
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var col = go.AddComponent<BoxCollider>();
                col.isTrigger = true;
            }
            else
            {
                go = t.gameObject;
                var col = go.GetComponent<BoxCollider>();
                if (col == null) col = go.AddComponent<BoxCollider>();
                col.isTrigger = true;
            }
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.GetComponent<BoxCollider>().size = size;
            return go;
        }

        private static Material CreateOrGetColorMat(string path, Color color, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                string dir = System.IO.Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject EnsureCylinder(string name, Transform parent, Vector3 localPos,
            Vector3 localScale, Quaternion localRot, Material mat)
        {
            Transform t = parent.Find(name);
            GameObject go;
            if (t == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = name;
                go.transform.SetParent(parent, false);
                var col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            else
            {
                go = t.gameObject;
            }
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRot;
            return go;
        }

        private static Material CreateOrGetTexturedMat(string matPath, string texPath, Color tint, float smoothness, float metallic)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Material mat = CreateOrGetColorMat(matPath, tint, smoothness, metallic);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureWeatheredDoorSteelTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 512, h = 512;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                float lowerGrime = v < 0.30f ? Mathf.Pow(1f - v / 0.30f, 1.6f) * 0.45f : 0f;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float n1 = Mathf.PerlinNoise(u * 6f + 3.1f, v * 6f + 1.7f);
                    float n2 = Mathf.PerlinNoise(u * 24f + 7.3f, v * 5f + 2.9f); // vertical rust streaks
                    float fine = Mathf.PerlinNoise(u * 40f + 11.2f, v * 40f + 5.4f) - 0.5f;

                    Color steel = new Color(0.24f, 0.255f, 0.27f) + new Color(fine * 0.05f, fine * 0.05f, fine * 0.05f);
                    float rustMask = Mathf.SmoothStep(0.56f, 0.80f, n2 * 0.72f + n1 * 0.28f + lowerGrime * 0.35f);
                    Color rust = new Color(0.28f, 0.145f, 0.085f);
                    Color c = Color.Lerp(steel, rust, rustMask * 0.62f);
                    c = Color.Lerp(c, new Color(0.09f, 0.095f, 0.08f), lowerGrime * 0.65f);

                    // Recessed panel border grooves + subtle rivets
                    bool groove = ((x == 48 || x == w - 48) && y > 40 && y < h - 40) ||
                                  ((y == 40 || y == h - 40) && x > 48 && x < w - 48);
                    if (groove) c *= 0.62f;
                    bool rivetCol = (x >= 32 && x <= 38) || (x >= w - 38 && x <= w - 32);
                    bool rivetRow = ((y + 12) % 48) < 6;
                    if (rivetCol && rivetRow) c *= 0.70f;

                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void EnsureDoorStencilTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color plate = new Color(0.11f, 0.105f, 0.10f);
            Color border = new Color(0.56f, 0.42f, 0.13f);
            Color text = new Color(0.76f, 0.60f, 0.18f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool isBorder = x < 5 || x >= w - 5 || y < 5 || y >= h - 5;
                    float chip = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                    Color c = isBorder && chip > 0.25f ? border : plate;
                    tex.SetPixel(x, y, c);
                }
            }
            DrawSimpleStencilText(tex, "ACCESO B-4", 58, 2, text);
            DrawSimpleStencilText(tex, "SOLO PERSONAL", 24, 2, border);
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void DrawSimpleStencilText(Texture2D tex, string msg, int bottomY, int scale, Color col)
        {
            int w = tex.width;
            int totalW = msg.Length * 6 * scale - scale;
            int startX = (w - totalW) / 2;
            for (int i = 0; i < msg.Length; i++)
            {
                string g = GetStencilGlyph(char.ToUpperInvariant(msg[i]));
                for (int row = 0; row < 7; row++)
                {
                    for (int c = 0; c < 5; c++)
                    {
                        if (g[row * 5 + c] != '#') continue;
                        int py = bottomY + (6 - row) * scale;
                        int px = startX + i * 6 * scale + c * scale;
                        for (int dy = 0; dy < scale; dy++)
                            for (int dx = 0; dx < scale; dx++)
                            {
                                int tx = px + dx, ty = py + dy;
                                if (tx >= 0 && tx < tex.width && ty >= 0 && ty < tex.height)
                                    if (Mathf.PerlinNoise(tx * 0.23f, ty * 0.23f) > 0.18f)
                                        tex.SetPixel(tx, ty, col);
                            }
                    }
                }
            }
        }

        private static string GetStencilGlyph(char ch)
        {
            switch (ch)
            {
                case 'A': return ".###.#...##...######...##...##...#.";
                case 'B': return "####.#...##...#####.#...##...#####.";
                case 'C': return ".####.#....#....#....#....#.....###";
                case 'E': return "#####.#....#....####.#....#....####";
                case 'L': return "#....#....#....#....#....#....#####";
                case 'N': return "#...###..##.#.##..###...##...##...#";
                case 'O': return ".###.#...##...##...##...##...#.###.";
                case 'P': return "####.#...##...#####.#....#....#....";
                case 'R': return "####.#...##...#####.#.#..#..#.#...#";
                case 'S': return ".####.#....#.....###.....##...####.";
                case '4': return "#...##...##...######....#....#....#";
                case '-': return "...............#####...............";
                default:  return "...................................";
            }
        }

        [MenuItem("My Virtual Community/Remanencia/Render Sewer Polish Views")]
        public static void RenderSewerPolishVerificationViews()
        {
            string outDir = Environment.GetEnvironmentVariable("SEWER_RENDER_DIR");
            if (string.IsNullOrEmpty(outDir))
                throw new InvalidOperationException("Set SEWER_RENDER_DIR env var first.");
            Directory.CreateDirectory(outDir);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new InvalidOperationException($"Failed to open {ScenePath}.");

            RenderView(Path.Combine(outDir, "sewer_01_door.png"), new Vector3(21.15f, -1.70f, 27.15f), new Vector3(21.15f, -2.05f, 29.70f), 60f, 2.2f);
            RenderView(Path.Combine(outDir, "sewer_02_ladder_wall.png"), new Vector3(19.35f, -1.65f, 27.65f), new Vector3(21.40f, -1.80f, 26.30f), 62f, 2.4f);
            RenderView(Path.Combine(outDir, "sewer_03_clausurado_cap.png"), new Vector3(21.30f, -1.65f, 28.00f), new Vector3(24.00f, -1.35f, 28.00f), 64f, 2.5f);
            RenderView(Path.Combine(outDir, "sewer_04_railings_above.png"), new Vector3(11.80f, -1.65f, 28.00f), new Vector3(6.20f, -2.55f, 28.00f), 64f, 3.0f);
            RenderView(Path.Combine(outDir, "sewer_05_railings_below.png"), new Vector3(2.15f, -4.65f, 28.00f), new Vector3(8.20f, -2.75f, 28.00f), 66f, 3.2f);

            // Runtime pipe/wall split view (NOT saved to scene)
            var doorGo = GameObject.Find(DoorRootName);
            var doorCtrl = doorGo != null ? doorGo.GetComponent<SewerTunnelDoorController>() : null;
            if (doorCtrl != null)
            {
                doorCtrl.EnsureTunnelPreviewAlcoveForRuntime();
                RenderView(Path.Combine(outDir, "sewer_01_door_split.png"), new Vector3(21.15f, -1.70f, 27.15f), new Vector3(21.15f, -2.05f, 29.70f), 60f, 2.2f);
            }

            // Look straight UP inside all 5 manhole chimneys to verify uniform dark cast-iron lids with zero slab bleed-through
            string[] manholes =
            {
                "Manhole_01_Juarez_Azucenas",
                "Manhole_02_Mariscal_Azucenas",
                "Manhole_03_Mariscal_Gardenias",
                "Manhole_04_Gardenias_East",
                "Manhole_05_Azucenas_East"
            };
            for (int i = 0; i < manholes.Length; i++)
            {
                GameObject shaft = GameObject.Find($"{manholes[i]}_UndergroundShaft");
                if (shaft == null)
                {
                    Debug.LogWarning($"[SewerTunnelDoorBuilder] Missing shaft: {manholes[i]}_UndergroundShaft");
                    continue;
                }
                Vector3 sp = shaft.transform.position;
                Vector3 camPos = new Vector3(sp.x, -2.10f, sp.z);
                Vector3 lookTarget = new Vector3(sp.x + 0.01f, -0.30f, sp.z + 0.01f);
                RenderView(Path.Combine(outDir, $"sewer_0{6 + i}_manhole_0{i + 1}.png"), camPos, lookTarget, 70f, 2.2f);
            }

            Debug.Log($"[SewerTunnelDoorBuilder] Rendered 11 sewer polish views to {outDir}");
        }

        private static void RenderView(string path, Vector3 pos, Vector3 lookAt, float fov, float lightIntensity)
        {
            var camGo = new GameObject("__TempSewerCam__");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.055f, 0.06f, 1f);
            camGo.transform.position = pos;
            camGo.transform.LookAt(lookAt, Vector3.up);

            var lightGo = new GameObject("__TempSewerLight__");
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.range = 14f;
            lt.intensity = lightIntensity;
            lt.color = new Color(1.0f, 0.95f, 0.86f);
            lightGo.transform.position = pos + Vector3.up * 0.1f;

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            cam.targetTexture = rt;
            RenderTexture.active = rt;
            cam.Render();

            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = prev;
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(lightGo);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
