using System;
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
        public const float DoorCenterX = 21.0f;    // door centre X (branch spans 10.35-24.00)
        public const float DoorFloorY = -3.20f;    // walkway Y
        public const float DoorWallZ = 29.70f;     // inner face of Wall_North (28.00 + 1.70)
        public const float DoorHingeX = 20.5f;     // west jamb / hinge axis X
        public const float DoorWidth = 1.0f;       // leaf width (X)
        public const float DoorHeight = 2.0f;      // leaf height (Y)
        public const float BranchCenterZ = 28.0f;  // GardeniasAxisZ

        // --- Materials (created by code, no large textures; scene stays light) ---
        private const string DoorSteelMatPath = "Assets/Settings/SewerTunnel_DoorSteel.mat";
        private const string DoorDarkMatPath = "Assets/Settings/SewerTunnel_DoorDark.mat";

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

            // Materials (created by code, deterministic values).
            Material steelMat = CreateOrGetColorMat(DoorSteelMatPath, new Color(0.25f, 0.25f, 0.26f), 0.35f, 0.5f);
            Material darkMat = CreateOrGetColorMat(DoorDarkMatPath, new Color(0.02f, 0.02f, 0.02f), 0.1f, 0f);

            BuildDoor(branch.transform, steelMat, darkMat);
        }

        private static void BuildDoor(Transform branch, Material steelMat, Material darkMat)
        {
            // Root at the door centre, on the wall face. Children use local coords.
            GameObject doorRoot = EnsureChild(branch, DoorRootName);
            doorRoot.transform.position = new Vector3(DoorCenterX, DoorFloorY, DoorWallZ);
            doorRoot.transform.rotation = Quaternion.identity;

            // Steel frame: jambs + lintel, protruding 0.12 m south of the wall face
            // (local Z -0.12..0). Opening is X 20.5-21.5, Y -3.20..-1.20.
            EnsureBox("Frame_JambWest", doorRoot.transform,
                new Vector3(-0.56f, 1.00f, -0.06f),
                new Vector3(0.12f, 2.00f, 0.12f),
                Quaternion.identity, steelMat, true);
            EnsureBox("Frame_JambEast", doorRoot.transform,
                new Vector3(0.56f, 1.00f, -0.06f),
                new Vector3(0.12f, 2.00f, 0.12f),
                Quaternion.identity, steelMat, true);
            EnsureBox("Frame_Lintel", doorRoot.transform,
                new Vector3(0f, 2.06f, -0.06f),
                new Vector3(1.24f, 0.12f, 0.12f),
                Quaternion.identity, steelMat, true);

            // Hinge pivot on the west jamb (empty Transform; the leaf hangs off it).
            GameObject pivot = EnsureChild(doorRoot.transform, "DoorHingePivot");
            pivot.transform.localPosition = new Vector3(-0.50f, 0f, -0.02f);
            pivot.transform.localRotation = Quaternion.identity;

            // Leaf: 1.0 x 2.0 x 0.08, solid collider. Local (0.5, 1.0, 0) puts its
            // west edge on the hinge axis and its centre at (21, -2.20, 29.68).
            // Its north face (Z 29.72) sits 2 cm inside the wall — hidden, never
            // coplanar with the wall face (29.70).
            EnsureBox("DoorLeaf", pivot.transform,
                new Vector3(0.5f, 1.0f, 0f),
                new Vector3(DoorWidth, DoorHeight, 0.08f),
                Quaternion.identity, steelMat, true);

            // Leaf furniture, as children of the PIVOT (identity scale — children
            // of the scaled leaf would inherit its 2.0 Y scale). All sit on the
            // leaf's south face (pivot-local Z -0.04) with their back face at
            // -0.05, a 1 cm gap so no face is ever coplanar with the leaf.
            EnsureBox("DoorLeaf_BraceTop", pivot.transform,
                new Vector3(0.5f, 1.72f, -0.065f),
                new Vector3(0.96f, 0.10f, 0.03f),
                Quaternion.identity, darkMat, false);
            EnsureBox("DoorLeaf_BraceBottom", pivot.transform,
                new Vector3(0.5f, 0.28f, -0.065f),
                new Vector3(0.96f, 0.10f, 0.03f),
                Quaternion.identity, darkMat, false);
            EnsureBox("DoorLeaf_Handle", pivot.transform,
                new Vector3(0.90f, 1.05f, -0.075f),
                new Vector3(0.05f, 0.22f, 0.05f),
                Quaternion.identity, darkMat, false);
            EnsureBox("DoorLeaf_Lock", pivot.transform,
                new Vector3(0.90f, 0.82f, -0.07f),
                new Vector3(0.10f, 0.12f, 0.04f),
                Quaternion.identity, darkMat, false);

            // Dark recess behind the leaf: when the door opens, the player sees
            // darkness, not concrete. 1 cm in front of the wall face (29.70) and
            // 4 cm behind the leaf front (29.64) — no coplanar faces anywhere.
            // NO collider: it is a visual panel only.
            EnsureBox("DoorRecess", doorRoot.transform,
                new Vector3(0f, 1.0f, -0.015f),
                new Vector3(DoorWidth, DoorHeight, 0.01f),
                Quaternion.identity, darkMat, false);

            // Controller on the root, wired to the hinge pivot. Created BEFORE
            // the trigger wiring below so doorController is never null.
            var controller = doorRoot.GetComponent<SewerTunnelDoorController>();
            if (controller == null) controller = doorRoot.AddComponent<SewerTunnelDoorController>();
            controller.doorHingePivot = pivot.transform;

            // Entry trigger, JUST IN FRONT of the door on the branch side
            // (world Z 28.6-29.7, X 20.5-21.5). Never north of the wall face:
            // the player can never stand there.
            GameObject trigger = EnsureTrigger("EntryTrigger", doorRoot.transform,
                new Vector3(0f, 0.9f, -0.55f),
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
    }
}
