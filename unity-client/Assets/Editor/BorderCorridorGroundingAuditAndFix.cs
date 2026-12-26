#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Audits BorderCorridorScene.unity for missing MeshColliders on Sidewalk_Ramp_* / walkway
    /// slabs (specifically fixing Sidewalk_Ramp_BlueExitLanding_Z54_55) and records the exact
    /// hierarchy/offsets of all 7 main NPCs without modifying unrelated assets or scenes.
    /// </summary>
    public static class BorderCorridorGroundingAuditAndFix
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string ReportPath = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\border_corridor_grounding_audit.txt";

        [MenuItem("Tools/MyVirtualCommunity/Audit & Fix BorderCorridor Ramp Colliders")]
        public static void RunAuditAndFix()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var sb = new StringBuilder();
            sb.AppendLine("=== BORDER CORRIDOR GROUNDING AUDIT & FIX ===");
            sb.AppendLine($"Scene: {scene.path}");
            int fixedCount = 0;

            var allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            sb.AppendLine("\n--- RAMP & WALKWAY SLABS ---");
            foreach (var tr in allTransforms)
            {
                if (tr == null) continue;
                string name = tr.gameObject.name;
                bool isRampOrLanding =
                    name.StartsWith("Sidewalk_Ramp_", StringComparison.OrdinalIgnoreCase) ||
                    name.IndexOf("BlueExitLanding", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("BlueChute", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isRampOrLanding) continue;

                var mf = tr.GetComponent<MeshFilter>();
                var mc = tr.GetComponent<MeshCollider>();
                var bc = tr.GetComponent<BoxCollider>();
                bool hasAnyCollider = (mc != null && mc.enabled && mc.sharedMesh != null) || (bc != null && bc.enabled);

                if (mf != null && mf.sharedMesh != null && !hasAnyCollider)
                {
                    if (mc == null)
                    {
                        mc = tr.gameObject.AddComponent<MeshCollider>();
                    }
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                    mc.enabled = true;
                    mc.isTrigger = false;
                    EditorUtility.SetDirty(tr.gameObject);
                    fixedCount++;
                    sb.AppendLine($"[FIXED] {name} -> Added/Enabled MeshCollider (mesh={mf.sharedMesh.name}, bounds={mf.sharedMesh.bounds})");
                }
                else
                {
                    string boundsStr = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.ToString() : "no-mesh";
                    sb.AppendLine($"[OK] {name} | MeshCol={(mc != null && mc.enabled)} | BoxCol={(bc != null && bc.enabled)} | bounds={boundsStr}");
                }
            }

            sb.AppendLine("\n--- ALSO CHECK SIDEWALK/WALKWAY/CROSSWALK MESH OBJECTS MISSING COLLIDERS ---");
            int missingOtherCount = 0;
            foreach (var tr in allTransforms)
            {
                if (tr == null) continue;
                string name = tr.gameObject.name;
                bool isWalkableNamed =
                    (name.StartsWith("Sidewalk_", StringComparison.OrdinalIgnoreCase) ||
                     name.StartsWith("Bridge_Walkway", StringComparison.OrdinalIgnoreCase) ||
                     name.StartsWith("Crosswalk_", StringComparison.OrdinalIgnoreCase)) &&
                    !name.StartsWith("Sidewalk_Ramp_", StringComparison.OrdinalIgnoreCase) &&
                    name.IndexOf("Sign", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("Stripe", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("Paint", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("Line", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("Rail", StringComparison.OrdinalIgnoreCase) < 0 &&
                    name.IndexOf("Post", StringComparison.OrdinalIgnoreCase) < 0;
                if (!isWalkableNamed) continue;

                var mf = tr.GetComponent<MeshFilter>();
                var col = tr.GetComponent<Collider>();
                if (mf != null && mf.sharedMesh != null && col == null)
                {
                    missingOtherCount++;
                    sb.AppendLine($"[MISSING_COL_INFO] {name} | pos={tr.position} | bounds={mf.sharedMesh.bounds}");
                }
            }
            sb.AppendLine($"Total other Sidewalk/Walkway objects without collider: {missingOtherCount}");

            sb.AppendLine("\n--- 7 MAIN NPC HIERARCHIES ---");
            var points = UnityEngine.Object.FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None);
            foreach (var pt in points)
            {
                if (pt == null || string.IsNullOrEmpty(pt.characterId) ||
                    pt.category == InteractionCategory.Informational ||
                    pt.category == InteractionCategory.PeripheralResident) continue;

                var bobChild = pt.GetComponentInChildren<BobbleheadCharacter>(true);
                var bobSibling = (bobChild == null && pt.transform.parent != null)
                    ? pt.transform.parent.GetComponentInChildren<BobbleheadCharacter>(true)
                    : null;
                var bob = bobChild ?? bobSibling;
                var cap = pt.GetComponent<CapsuleCollider>() ?? (bob != null ? bob.GetComponent<CapsuleCollider>() : null);
                string parentName = pt.transform.parent != null ? pt.transform.parent.name : "<root>";
                string bobInfo = bob != null
                    ? $"{bob.name} (detached={bobSibling != null}, pos={bob.transform.position}, localPos={bob.transform.localPosition}, visualRoot={(bob.VisualRoot != null ? bob.VisualRoot.localPosition.ToString() : "null")}, footL={(bob.LeftFoot != null ? bob.LeftFoot.position.y.ToString("F3") : "null")})"
                    : "NONE";
                string capInfo = cap != null
                    ? $"h={cap.height:F2} r={cap.radius:F2} center={cap.center}"
                    : "NONE";
                sb.AppendLine($"NPC {pt.characterId} | go={pt.name} | parent={parentName} | pos={pt.transform.position} | cap=[{capInfo}] | bob=[{bobInfo}]");
            }

            if (fixedCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                sb.AppendLine($"\nSaved {ScenePath} with {fixedCount} collider fix(es).");
            }
            else
            {
                sb.AppendLine("\nNo missing ramp colliders required fixing.");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, sb.ToString());
            Debug.Log($"[BorderCorridorGroundingAuditAndFix] Done. fixedCount={fixedCount}, report={ReportPath}");
        }
    }
}
#endif
