#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    public static class AzucenasRampZFightMigration
    {
        public static void ApplyAndSave()
        {
            Scene surface = EditorSceneManager.OpenScene("Assets/Scenes/BorderCorridorScene.unity", OpenSceneMode.Single);
            if (!surface.IsValid())
            {
                Debug.LogError("[RampFix] Failed to open BorderCorridorScene.unity");
                EditorApplication.Exit(1);
                return;
            }

            int updated = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                string n = mf.gameObject.name;
                if (n != "Azucenas_West_NW_Ramp_SlopeDeck" && n != "Azucenas_West_SW_Ramp_SlopeDeck") continue;

                Mesh mesh = mf.sharedMesh;
                Vector3[] verts = mesh.vertices;
                bool changed = false;
                for (int i = 0; i < verts.Length; i++)
                {
                    if (verts[i].y >= 0.195f && verts[i].y <= 0.201f)
                    {
                        verts[i].y = 0.204f;
                        changed = true;
                    }
                }
                if (changed)
                {
                    mesh.vertices = verts;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                    EditorUtility.SetDirty(mf);
                    updated++;
                    Debug.Log($"[RampFix] Lifted upper vertices of {n} to Y=0.204m (+4mm).");
                }
            }

            EditorSceneManager.SaveScene(surface);
            AssetDatabase.SaveAssets();
            Debug.Log($"[RampFix] Done. Updated {updated} ramp deck mesh(es).");
            EditorApplication.Exit(0);
        }
    }
}
#endif
