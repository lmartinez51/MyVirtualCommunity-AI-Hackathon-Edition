#if UNITY_EDITOR
using System;
using System.IO;
using MyVirtualCommunity.Client.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    public static class MaintenanceAndAzucenasMigration
    {
        public static void ApplyAndSave()
        {
            // 1. BackroomsLevel1Scene: regenerate legible maintenance log texture & remove descriptor/collider
            string texPath = "Assets/Textures/Environment/T_Remanencia_Evidence_MaintenanceLog.png";
            RegenerateMaintenanceLogTexture(texPath);
            AssetDatabase.Refresh();

            Scene backrooms = EditorSceneManager.OpenScene("Assets/Scenes/BackroomsLevel1Scene.unity", OpenSceneMode.Single);
            if (!backrooms.IsValid()) throw new Exception("Failed to open BackroomsLevel1Scene.unity");

            GameObject evMaint = GameObject.Find("BackroomsLevel1_Root/Backrooms_HotelNarrative/Hotel_Evidence_MaintenanceRecord");
            if (evMaint == null)
            {
                foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (go.name == "Hotel_Evidence_MaintenanceRecord") { evMaint = go; break; }
                }
            }
            if (evMaint != null)
            {
                var desc = evMaint.GetComponent<SecretContainmentArtifactDescriptor>();
                if (desc != null) UnityEngine.Object.DestroyImmediate(desc);
                var col = evMaint.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                EditorUtility.SetDirty(evMaint);
                Debug.Log("[Migration] Removed descriptor/collider from Hotel_Evidence_MaintenanceRecord.");
            }
            else
            {
                Debug.LogWarning("[Migration] Hotel_Evidence_MaintenanceRecord not found.");
            }
            EditorSceneManager.SaveScene(backrooms);

            // 2. BorderCorridorScene: lower EndGrate_Azucenas_East/DarkBacking below asphalt & clear dashed centerline on Azucenas East
            Scene surface = EditorSceneManager.OpenScene("Assets/Scenes/BorderCorridorScene.unity", OpenSceneMode.Single);
            if (!surface.IsValid()) throw new Exception("Failed to open BorderCorridorScene.unity");

            GameObject endGrate = GameObject.Find("EndGrate_Azucenas_East");
            if (endGrate == null)
            {
                foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (go.name == "EndGrate_Azucenas_East") { endGrate = go; break; }
                }
            }
            if (endGrate != null)
            {
                Transform darkBacking = endGrate.transform.Find("DarkBacking");
                if (darkBacking != null)
                {
                    darkBacking.localPosition = new Vector3(0f, 1.375f, 1.15f);
                    darkBacking.localScale = new Vector3(4.0f, 2.95f, 0.30f);
                    EditorUtility.SetDirty(darkBacking.gameObject);
                    Debug.Log("[Migration] Lowered EndGrate_Azucenas_East/DarkBacking below asphalt (top Y = -0.35m).");
                }
            }

            // Strip dashed white centerline vertices from East_RoadNetwork markings mesh where X in [13, 84], Z in [-37, -29]
            int removedTris = StripAzucenasEastDashedCenterline();
            Debug.Log($"[Migration] Removed {removedTris} triangles from Calle Azucenas East dashed centerline.");

            EditorSceneManager.SaveScene(surface);
            AssetDatabase.SaveAssets();
            Debug.Log("[Migration] MaintenanceAndAzucenasMigration completed cleanly.");
            EditorApplication.Exit(0);
        }

        private static int StripAzucenasEastDashedCenterline()
        {
            int totalRemoved = 0;
            foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                string n = mf.gameObject.name;
                if (!n.Contains("Markings") && !n.Contains("White")) continue;

                Mesh mesh = mf.sharedMesh;
                Vector3[] verts = mesh.vertices;
                int[] tris = mesh.triangles;
                if (tris == null || tris.Length < 3) continue;

                Transform t = mf.transform;
                var keepTris = new System.Collections.Generic.List<int>(tris.Length);
                int removedHere = 0;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 a = t.TransformPoint(verts[tris[i]]);
                    Vector3 b = t.TransformPoint(verts[tris[i + 1]]);
                    Vector3 c = t.TransformPoint(verts[tris[i + 2]]);
                    Vector3 mid = (a + b + c) / 3f;
                    // Calle Azucenas East centerline runs roughly along Z = -32.9..-33.8 from X = 13..84;
                    // edge stripes sit +/-3.5m away (Z ~ -29.4 and Z ~ -36.4) so |mid.z - (-32.91)| < 1.2m isolates the center dashes cleanly.
                    float expectedCenterZ = -32.91f - (mid.x - 21.5f) * 0.015f;
                    bool isAzCenterDash = mid.x >= 12.8f && mid.x <= 84.2f && Mathf.Abs(mid.z - expectedCenterZ) < 1.2f && mid.y > -0.1f && mid.y < 0.2f;
                    if (isAzCenterDash)
                    {
                        removedHere++;
                    }
                    else
                    {
                        keepTris.Add(tris[i]);
                        keepTris.Add(tris[i + 1]);
                        keepTris.Add(tris[i + 2]);
                    }
                }
                if (removedHere > 0)
                {
                    mesh.triangles = keepTris.ToArray();
                    mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                    EditorUtility.SetDirty(mf);
                    totalRemoved += removedHere;
                }
            }
            return totalRemoved;
        }

        private static void RegenerateMaintenanceLogTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 512, h = 640;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            Color paper = new Color(0.76f, 0.75f, 0.71f);
            Color rule = new Color(0.54f, 0.55f, 0.53f);
            Color ink = new Color(0.13f, 0.14f, 0.16f);
            Color smudge = new Color(0.46f, 0.47f, 0.45f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float hVal = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
                    float grain = ((hVal - Mathf.Floor(hVal)) - 0.5f) * 0.04f;
                    Color c = paper;
                    if (x < 14 || x >= w - 14 || y < 14 || y >= h - 14) c = rule * 0.85f;
                    else if (y == h - 98 || y == h - 100) c = ink * 0.85f;
                    else if (y > 88 && y < h - 140 && (y % 54 == 0)) c = rule;
                    float dx = (x - 90f) / 88f;
                    float dy = (y - 96f) / 76f;
                    if (dx * dx + dy * dy < 1.0f) c = Color.Lerp(c, smudge, 0.38f * (1f - (dx * dx + dy * dy)));
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(c.r + grain), Mathf.Clamp01(c.g + grain), Mathf.Clamp01(c.b + grain)));
                }
            }

            // Use BackroomsLevel1Builder's exact bitmap font via reflection so text is 100% consistent
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            var mi = typeof(BackroomsLevel1Builder).GetMethod("DrawBitmapTextCentered", flags);
            void Draw(string s, int y, int sc) => mi?.Invoke(null, new object[] { tex, w, h, s, y, sc, ink, false });

            Draw("MANTENIMIENTO", h - 58, 4);
            Draw("OBRA ALA NORTE", h - 92, 2);
            Draw("14 OCT  MANCHAS EN JUNTAS", h - 148, 2);
            Draw("14 OCT  CORTE ELECTRICO", h - 202, 2);
            Draw("14 OCT  SIN FALLA EN LINEA", h - 256, 2);
            Draw("15 OCT  RESANES PREVIOS", h - 310, 2);
            Draw("15 OCT  AL DANO REPORTADO", h - 364, 2);
            Draw("16 OCT  PASILLO +1.4 M", h - 418, 2);
            Draw("17 OCT  REVISAR TABLERO", h - 472, 2);
            Draw("FIRMA: JEFE DE TURNO", h - 548, 2);

            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
#endif
