using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MyVirtualCommunity.Character;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Resets the baked -30° forearm rotations on the 4 attendant NPC prefabs
    /// (Carlos, Valeria, Elena, Patricia) back to Quaternion.identity so that
    /// NpcAnimationController and BobbleheadAnimator no longer stack idle angles
    /// on top of a baked palm-up counter pose.
    /// </summary>
    public static class NpcPrefabArmRestFixer
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";

        private static readonly string[] PrefabPaths =
        {
            "Assets/Prefabs/Characters/NPCs/CarlosMendez_Bobblehead.prefab",
            "Assets/Prefabs/Characters/NPCs/ValeriaDominguez_Bobblehead.prefab",
            "Assets/Prefabs/Characters/NPCs/ElenaRamos_Bobblehead.prefab",
            "Assets/Prefabs/Characters/NPCs/PatriciaMorales_Bobblehead.prefab"
        };

        private static readonly string[] ArmBoneNames =
        {
            "UpperArm_L", "UpperArm_R",
            "Forearm_L", "Forearm_R",
            "Hand_L", "Hand_R"
        };

        [MenuItem("MyVirtualCommunity/Reset Baked NPC Forearm Rotations")]
        public static void ResetBakedForearms()
        {
            int prefabsUpdated = 0;
            int bonesReset = 0;

            foreach (string path in PrefabPaths)
            {
                if (!File.Exists(path))
                {
                    Debug.LogWarning($"[NpcPrefabArmRestFixer] Missing prefab: {path}");
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool changed = false;
                    Transform[] all = root.GetComponentsInChildren<Transform>(true);
                    foreach (Transform t in all)
                    {
                        if (t == null) continue;
                        if (Array.IndexOf(ArmBoneNames, t.name) >= 0)
                        {
                            if (Quaternion.Angle(t.localRotation, Quaternion.identity) > 0.01f)
                            {
                                Debug.Log($"[NpcPrefabArmRestFixer] {Path.GetFileName(path)} -> {t.name} reset from {t.localEulerAngles} to (0,0,0)");
                                t.localRotation = Quaternion.identity;
                                bonesReset++;
                                changed = true;
                            }
                        }
                    }

                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        prefabsUpdated++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();

            // Open BorderCorridorScene and ensure no scene instance has local arm rotation overrides
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            int sceneBonesReset = 0;
            var bobbles = UnityEngine.Object.FindObjectsByType<BobbleheadCharacter>(FindObjectsSortMode.None);
            foreach (var b in bobbles)
            {
                if (b == null) continue;
                Transform[] all = b.GetComponentsInChildren<Transform>(true);
                foreach (Transform t in all)
                {
                    if (t == null) continue;
                    if (Array.IndexOf(ArmBoneNames, t.name) >= 0 &&
                        Quaternion.Angle(t.localRotation, Quaternion.identity) > 0.01f)
                    {
                        t.localRotation = Quaternion.identity;
                        sceneBonesReset++;
                    }
                }

                var animator = b.GetComponent<BobbleheadAnimator>() ?? b.GetComponentInChildren<BobbleheadAnimator>();
                if (animator != null)
                {
                    animator.CacheInitialPoses(forceRecache: true);
                    animator.ForcePoseDirect();
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log($"[NpcPrefabArmRestFixer] DONE | prefabsUpdated={prefabsUpdated} | prefabBonesReset={bonesReset} | sceneBonesReset={sceneBonesReset}");

            CaptureVerificationScreenshots();
        }

        private static void CaptureVerificationScreenshots()
        {
            string outDir = Environment.GetEnvironmentVariable("MVC_ARM_FIX_SHOTS_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                outDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "NpcArmFix_Verification");
            }
            Directory.CreateDirectory(outDir);

            CaptureNpc("carlos-farmacia-attendant", "01_carlos_relaxed_arms.png", outDir);
            CaptureNpc("valeria-optica-attendant", "02_valeria_relaxed_arms.png", outDir);
        }

        private static void CaptureNpc(string characterId, string filename, string outDir)
        {
            var points = UnityEngine.Object.FindObjectsByType<MyVirtualCommunity.Client.World.InteractionPoint>(FindObjectsSortMode.None);
            Transform target = null;
            foreach (var p in points)
            {
                if (p != null && string.Equals(p.characterId, characterId, StringComparison.OrdinalIgnoreCase))
                {
                    var b = p.GetComponentInChildren<BobbleheadCharacter>(true)
                        ?? (p.transform.parent != null ? p.transform.parent.GetComponentInChildren<BobbleheadCharacter>(true) : null);
                    target = b != null ? b.transform : p.transform;
                    break;
                }
            }
            if (target == null) return;

            Vector3 fwd = target.forward;
            Vector3 right = target.right;
            Vector3 camPos = target.position + fwd * 2.2f + right * 1.15f + Vector3.up * 1.25f;
            Vector3 lookAt = target.position + Vector3.up * 0.90f;

            const int w = 960, h = 720;
            var camGo = new GameObject("TempArmFixCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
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
            File.WriteAllBytes(Path.Combine(outDir, filename), tex.EncodeToPNG());
            RenderTexture.active = prev;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
