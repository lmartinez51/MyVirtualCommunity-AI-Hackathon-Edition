using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    public static class ElYuriVisualVerifier
    {
        private const string OutDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\el_yuri_shots";

        [MenuItem("MyVirtualCommunity/Verify El Yuri Visuals")]
        public static void RenderVerificationShots()
        {
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Ground plane + bright daytime sun lighting
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material gMat = new Material(lit);
            if (gMat.HasProperty("_BaseColor")) gMat.SetColor("_BaseColor", new Color(0.66f, 0.65f, 0.62f));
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
            fill.intensity = 0.55f;
            fill.color = new Color(0.84f, 0.90f, 1.0f);
            fillGo.transform.rotation = Quaternion.Euler(18f, 35f, 0f);

            var ctrl = ElYuriRuntimeSpawner.EnsureSpawned(forceEvenOutsideBorderScene: true);
            ctrl.transform.position = Vector3.zero;
            ctrl.transform.rotation = Quaternion.identity;

            // Ensure all renderers visible for studio inspection
            Renderer[] rends = ctrl.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++) rends[i].enabled = true;

            // Pose left arm gripping pole handle
            if (ctrl.Character != null)
            {
                if (ctrl.Character.LeftArmRoot != null) ctrl.Character.LeftArmRoot.localRotation = Quaternion.Euler(-24f, 6f, -18f);
                if (ctrl.Character.LeftForearm != null) ctrl.Character.LeftForearm.localRotation = Quaternion.Euler(-44f, 8f, 6f);
            }

            // Shot 1: 3/4 Front Close-Up (face, long blonde hair, thick dark mustache, printed shirt, cotton candy pole)
            RenderShot(
                new Vector3(1.25f, 1.56f, 2.95f),
                new Vector3(-0.18f, 1.48f, 0.05f),
                Path.Combine(OutDir, "01_el_yuri_front_34.png"),
                960, 760);

            // Shot 2: Rear / Side View (shoulder-length flowing blonde locks & cotton-candy pole silhouette)
            RenderShot(
                new Vector3(-1.55f, 1.58f, -2.55f),
                new Vector3(-0.18f, 1.48f, 0.0f),
                Path.Combine(OutDir, "02_el_yuri_rear_side.png"),
                960, 760);

            // Shot 3: Tight Front Close-Up (hairline, forward shoulder locks, mustache, all 4 bold chest lines)
            RenderShot(
                new Vector3(0.35f, 1.38f, 2.05f),
                new Vector3(0.0f, 1.24f, 0.05f),
                Path.Combine(OutDir, "03_el_yuri_closeup.png"),
                960, 760);

            // Shot 4: Side Profile Close-Up (verify eyebrows & volumetric mustache sit flush with zero air gap)
            RenderShot(
                new Vector3(1.75f, 1.48f, 0.35f),
                new Vector3(0.0f, 1.42f, 0.08f),
                Path.Combine(OutDir, "04_el_yuri_side_profile.png"),
                960, 760);

            // Export Day & Night spiky comic shout bubble textures for visual inspection
            var dayBurst = NpcComicBubbleRenderer.BuildShoutBurstTexture(isNight: false);
            File.WriteAllBytes(Path.Combine(OutDir, "05_shout_bubble_day.png"), dayBurst.EncodeToPNG());
            Object.DestroyImmediate(dayBurst);

            var nightBurst = NpcComicBubbleRenderer.BuildShoutBurstTexture(isNight: true);
            File.WriteAllBytes(Path.Combine(OutDir, "06_shout_bubble_night.png"), nightBurst.EncodeToPNG());
            Object.DestroyImmediate(nightBurst);

            Debug.Log($"[ElYuriVisualVerifier] Wrote verification shots to {OutDir}");
        }

        private static void RenderShot(Vector3 camPos, Vector3 lookAt, string path, int w, int h)
        {
            GameObject camGo = new GameObject("VerifyCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.56f, 0.72f, 0.88f, 1f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 50f;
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
