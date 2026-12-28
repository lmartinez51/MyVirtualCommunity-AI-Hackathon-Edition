using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    public static class ElGueroMustangVisualVerifier
    {
        private const string OutDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\el_guero_mustang_shots";
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";

        [MenuItem("MyVirtualCommunity/Verify El Güero Mustang Visuals")]
        public static void RenderVerificationShots()
        {
            Directory.CreateDirectory(OutDir);

            // Part 1: Clean studio close-ups
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material gMat = new Material(lit);
            if (gMat.HasProperty("_BaseColor")) gMat.SetColor("_BaseColor", new Color(0.55f, 0.55f, 0.54f));
            ground.GetComponent<MeshRenderer>().sharedMaterial = gMat;

            GameObject sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.45f;
            sun.color = new Color(1.0f, 0.96f, 0.90f);
            sunGo.transform.rotation = Quaternion.Euler(32f, -155f, 0f);

            GameObject fillGo = new GameObject("Fill");
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.65f;
            fill.color = new Color(0.84f, 0.90f, 1.0f);
            fillGo.transform.rotation = Quaternion.Euler(18f, 35f, 0f);

            var ctrl = ElGueroMustangRuntimeSpawner.EnsureSpawned(forceEvenOutsideBorderScene: true);
            ctrl.transform.position = Vector3.zero;
            ctrl.transform.rotation = Quaternion.identity;
            foreach (var r in ctrl.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            ctrl.ApplyDrivingPoseImmediate();

            RenderShot(new Vector3(1.15f, 1.40f, 2.55f), new Vector3(0.0f, 1.05f, 0.15f),
                Path.Combine(OutDir, "01_front_34.png"), 960, 760);
            RenderShot(new Vector3(0.32f, 0.88f, 1.48f), new Vector3(0.0f, 0.68f, 0.30f),
                Path.Combine(OutDir, "02_wheel_hands_closeup.png"), 960, 760);
            RenderShot(new Vector3(0.28f, 1.48f, 1.38f), new Vector3(0.0f, 1.38f, 0.0f),
                Path.Combine(OutDir, "07_head_hair_closeup.png"), 960, 760);
            RenderShot(new Vector3(1.85f, 1.05f, 0.30f), new Vector3(0.0f, 0.90f, 0.15f),
                Path.Combine(OutDir, "03_side_profile.png"), 960, 760);
            RenderShot(new Vector3(-1.35f, 1.48f, -2.05f), new Vector3(0.0f, 1.28f, 0.0f),
                Path.Combine(OutDir, "04_rear_hair.png"), 960, 760);

            // Part 2: Live BorderCorridorScene street checks
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var sceneCtrl = ElGueroMustangRuntimeSpawner.EnsureSpawned(forceEvenOutsideBorderScene: true);
            sceneCtrl.ApplyDeterministicSecondsOfDay(10 * 3600 + 35, forceResync: true); // Av. Juárez X=-1.60
            sceneCtrl.ApplyDrivingPoseImmediate();
            foreach (var r in sceneCtrl.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            Vector3 pJuarez = sceneCtrl.transform.position;
            RenderShot(pJuarez + new Vector3(2.8f, 1.75f, 4.8f), pJuarez + new Vector3(-0.3f, 0.95f, 0.0f),
                Path.Combine(OutDir, "05_scene_juarez_street.png"), 1280, 720, sky: true);

            sceneCtrl.ApplyDeterministicSecondsOfDay(10 * 3600 + 95, forceResync: true); // Gardenias Z=25.30
            sceneCtrl.ApplyDrivingPoseImmediate();
            foreach (var r in sceneCtrl.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            Vector3 pGard = sceneCtrl.transform.position;
            RenderShot(pGard + new Vector3(-4.2f, 1.85f, 3.2f), pGard + new Vector3(0.0f, 0.90f, -0.4f),
                Path.Combine(OutDir, "06_scene_gardenias_street.png"), 1280, 720, sky: true);

            Debug.Log($"[ElGueroMustangVisualVerifier] Wrote 6 verification PNGs to {OutDir}");
        }

        private static void RenderShot(Vector3 camPos, Vector3 lookAt, string path, int w, int h, bool sky = false)
        {
            GameObject camGo = new GameObject("MustangVerifyCam");
            Camera cam = camGo.AddComponent<Camera>();
            if (!sky)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.56f, 0.72f, 0.88f, 1f);
            }
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 450f;
            camGo.transform.position = camPos;
            camGo.transform.LookAt(lookAt);

            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camGo);
        }
    }
}
