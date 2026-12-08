using System;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    public static class RemanenciaLaptopVisualVerifier
    {
        private const string OutputDir =
            @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\laptop_0746_verify";

        [MenuItem("MyVirtualCommunity/Verify 07.46 Laptop Visual States")]
        public static void CaptureLaptopStates()
        {
            Directory.CreateDirectory(OutputDir);

            Scene scene = EditorSceneManager.OpenScene(PrimaryHotelEvidenceMigration.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {PrimaryHotelEvidenceMigration.ScenePath}");
            }

            // Save shared taskbar tray texture directly for close inspection
            Texture2D trayTex = RemanenciaLaptopTaskbarVisual.GetOrCreateTaskbarTexture();
            File.WriteAllBytes(Path.Combine(OutputDir, "00_taskbar_tray_texture.png"), trayTex.EncodeToPNG());

            GameObject workstation = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            if (workstation == null) throw new InvalidOperationException("RealityBridge_LaptopWorkstation not found.");

            var activation = workstation.GetComponent<RemanenciaLaptopActivationController>();
            var chat = workstation.GetComponent<RemanenciaLaptopChatController>();
            Transform laptopTf = workstation.transform.Find("RealityBridge_Laptop");
            Transform screenTf = laptopTf.Find("Laptop_LidPivot/Laptop_DisplayScreen");

            // Frame laptop screen + physical keyboard deck clearly from player perspective
            var camGo = new GameObject("TempLaptopVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.Skybox;

            Vector3 focusTarget = Vector3.Lerp(screenTf.position, laptopTf.position + Vector3.up * 0.02f, 0.35f);
            Vector3 outward = chat.GetScreenOutwardNormal();
            Vector3 camPos = focusTarget + outward * 0.50f + Vector3.up * 0.14f;
            camGo.transform.position = camPos;
            camGo.transform.rotation = Quaternion.LookRotation((focusTarget - camPos).normalized, Vector3.up);

            string tempSaveDir = Path.Combine(Path.GetTempPath(), "mvc_0746_visual_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSaveDir);
            var svc = new PlayerProgressionService(new LocalProgressionStorage(tempSaveDir));

            try
            {
                // 1. Dormant (black screen + physical keyboard keycaps)
                activation.SyncFromProgression(svc);
                RenderToPng(cam, Path.Combine(OutputDir, "01_dormant_black_and_keycaps.png"), 1280, 720);

                // 2. Active Idle (wallpaper + red 5% low-battery system tray)
                svc.RecordRemanenciaNewspaperAttended(false);
                svc.RecordRemanenciaLaptopActivated(false);
                activation.SyncFromProgression(svc);
                RenderToPng(cam, Path.Combine(OutputDir, "02_active_idle_wallpaper_and_tray.png"), 1280, 720);

                // 3. Depleted (black screen + tray hidden)
                svc.RecordRemanenciaLaptopBatteryDepleted(false);
                activation.SyncFromProgression(svc);
                RenderToPng(cam, Path.Combine(OutputDir, "03_depleted_black.png"), 1280, 720);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
                if (Directory.Exists(tempSaveDir)) Directory.Delete(tempSaveDir, true);
                EditorSceneManager.OpenScene(PrimaryHotelEvidenceMigration.ScenePath, OpenSceneMode.Single);
            }

            Debug.Log($"[RemanenciaLaptopVisualVerifier] Captured verification PNGs in {OutputDir}");
        }

        private static void RenderToPng(Camera cam, string path, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            RenderTexture.active = rt;
            cam.Render();

            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(rt);

            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
