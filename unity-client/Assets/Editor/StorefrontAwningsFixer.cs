using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Removes the protruding rectangular side-cap boxes (Canvas_Side_0, Canvas_Side_1,
    /// BarrelEnd_0, BarrelEnd_1) from storefront awnings along both sides of Av. Benito Juárez
    /// in BorderCorridorScene.unity.
    /// </summary>
    public static class StorefrontAwningsFixer
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";

        [MenuItem("MyVirtualCommunity/Fix Storefront Awning Side Rectangles")]
        public static void FixAndSave()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var toDelete = new List<GameObject>();
            Transform[] allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (Transform t in allTransforms)
            {
                if (t == null || t.parent == null) continue;
                string parentName = t.parent.name;
                string childName = t.name;

                if (parentName.IndexOf("Awning", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (string.Equals(childName, "Canvas_Side_0", StringComparison.Ordinal) ||
                        string.Equals(childName, "Canvas_Side_1", StringComparison.Ordinal) ||
                        string.Equals(childName, "BarrelEnd_0", StringComparison.Ordinal) ||
                        string.Equals(childName, "BarrelEnd_1", StringComparison.Ordinal))
                    {
                        toDelete.Add(t.gameObject);
                    }
                }
            }

            var affectedAwnings = new HashSet<string>(StringComparer.Ordinal);
            foreach (GameObject go in toDelete)
            {
                if (go == null) continue;
                if (go.transform.parent != null)
                {
                    affectedAwnings.Add(go.transform.parent.name);
                }
                Debug.Log($"[StorefrontAwningsFixer] Removing {go.transform.parent?.name}/{go.name}");
                UnityEngine.Object.DestroyImmediate(go);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log($"[StorefrontAwningsFixer] DONE | removed={toDelete.Count} | affectedAwnings={affectedAwnings.Count} ({string.Join(", ", affectedAwnings)})");

            CaptureVerificationScreenshots();
        }

        private static void CaptureVerificationScreenshots()
        {
            string outDir = Environment.GetEnvironmentVariable("MVC_AWNING_SHOTS_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                outDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "StorefrontAwnings_Verification");
            }
            Directory.CreateDirectory(outDir);

            // Shot 1: East facade — La Michoacana / Consultorio / Farmacias Benavides (matching user's screenshot #2)
            CaptureShot(
                new Vector3(4.20f, 2.25f, 12.20f),
                new Vector3(11.80f, 2.25f, 12.20f),
                Path.Combine(outDir, "01_east_la_michoacana_and_consultorio.png"));

            // Shot 2: West facade — Óptica Fashion / Farmacia Juárez / Dental México
            CaptureShot(
                new Vector3(-3.20f, 2.25f, 1.50f),
                new Vector3(-11.80f, 2.30f, -1.50f),
                Path.Combine(outDir, "02_west_optica_farmacia_dental.png"));

            // Shot 3: AppleDental curved corner awning (confirm BarrelEnd_0/1 removed cleanly)
            GameObject curved = GameObject.Find("AppleDental_CornerAwning_Curved");
            if (curved != null)
            {
                Vector3 c = curved.transform.position;
                CaptureShot(
                    c + new Vector3(-5.20f, 0.25f, 5.20f),
                    c + new Vector3(0f, -0.35f, 0f),
                    Path.Combine(outDir, "03_appledental_curved_awning.png"));
            }
            else
            {
                CaptureShot(
                    new Vector3(4.20f, 2.25f, 2.00f),
                    new Vector3(11.80f, 2.25f, 2.00f),
                    Path.Combine(outDir, "03_east_benavides_facade.png"));
            }
        }

        private static void CaptureShot(Vector3 camPos, Vector3 lookAt, string savePath)
        {
            const int w = 1280, h = 720;
            var camGo = new GameObject("TempAwningCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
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
