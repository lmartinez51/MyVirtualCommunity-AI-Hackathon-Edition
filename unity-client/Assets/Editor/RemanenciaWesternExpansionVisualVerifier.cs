using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    public static class RemanenciaWesternExpansionVisualVerifier
    {
        private const string OutputDir =
            @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\western_expansion_verify";

        [MenuItem("My Virtual Community/Remanencia/Verify Western Expansion Visuals")]
        public static void CaptureVerificationViews()
        {
            Directory.CreateDirectory(OutputDir);

            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {BackroomsLevel1Builder.ScenePath}.");
            }

            var camGo = new GameObject("TempWesternExpansionVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.03f, 0.035f, 1f);

            // Subtle temporary camera-mounted inspection light (never saved to scene)
            // so concrete/plaster relief and clearances read clearly in unlit interior bays.
            var fillLight = camGo.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.color = new Color(0.96f, 0.94f, 0.90f, 1f);
            fillLight.intensity = 2.4f;
            fillLight.range = 18f;
            fillLight.shadows = LightShadows.None;

            try
            {
                // 1. Utility Room -> West Anchor Portal (FutureAnchor frames & risers intact)
                RenderLookAt(cam,
                    new Vector3(-13.40f, -48.35f, 19.60f),
                    new Vector3(-17.80f, -48.65f, 20.70f),
                    "01_utility_west_portal.png");

                // 2. Module A Spine Corridor (N -> S view along 2.20 m clear corridor)
                RenderLookAt(cam,
                    new Vector3(-20.50f, -48.35f, 27.90f),
                    new Vector3(-20.50f, -48.65f, 14.50f),
                    "02_annex_spine_corridor.png");

                // 3. Module A Workshop & Unfinished Bays
                RenderLookAt(cam,
                    new Vector3(-20.50f, -48.35f, 16.90f),
                    new Vector3(-17.40f, -48.75f, 15.60f),
                    "03_annex_workshop_bay.png");
                RenderLookAt(cam,
                    new Vector3(-20.50f, -48.35f, 17.60f),
                    new Vector3(-24.80f, -48.70f, 16.60f),
                    "03b_annex_unfinished_bay.png");

                // 4. NW Staircase Upper Landing -> South Portal into West Upper Wing
                RenderLookAt(cam,
                    new Vector3(-12.20f, -44.75f, 31.60f),
                    new Vector3(-10.50f, -45.05f, 24.50f),
                    "04_nw_stair_upper_portal.png");

                // 5. West Upper Guest Wing Main Corridor (N -> S)
                RenderLookAt(cam,
                    new Vector3(-10.50f, -44.75f, 27.90f),
                    new Vector3(-10.50f, -45.05f, 15.20f),
                    "05_west_upper_corridor_rooms.png");

                // 6. Guest Room 201 Interior & Guest Room 203 Rough-In Interior
                RenderLookAt(cam,
                    new Vector3(-10.60f, -44.80f, 26.75f),
                    new Vector3(-14.20f, -45.10f, 25.80f),
                    "06_guest_room_201_shell.png");
                RenderLookAt(cam,
                    new Vector3(-10.60f, -44.80f, 17.75f),
                    new Vector3(-13.80f, -45.10f, 16.80f),
                    "06b_guest_room_203_roughin.png");

                // 7. Transverse Connector (W -> E toward Upper Elevator Approach)
                RenderLookAt(cam,
                    new Vector3(-9.30f, -44.75f, 16.00f),
                    new Vector3(6.60f, -44.95f, 16.00f),
                    "07_transverse_connector.png");

                // 8. East Corridor Junction + Plan-Oblique Upper Floor & Lightwell Clearance View
                RenderLookAt(cam,
                    new Vector3(7.20f, -44.75f, 18.60f),
                    new Vector3(4.00f, -45.00f, 15.60f),
                    "08b_east_corr_connector_portal.png");

                // Temporarily hide upper ceiling slabs in memory so the top-down oblique plan
                // clearly exposes West Wing, Transverse Connector, East Corridor & SkylightCap gap.
                string[] tempHideCeiling =
                {
                    "WestUpper_WestWing_CeilingSlab",
                    "WestUpper_EastRooms_CeilingSlab",
                    "WestUpper_Transverse_CeilingSlab",
                    "NWStair_UpperShell_CeilingSlab",
                    "UpperElev_EastCorr_Ceiling",
                    "NorthGallery_CeilingSlab"
                };
                foreach (string name in tempHideCeiling)
                {
                    GameObject go = GameObject.Find(name);
                    if (go != null) go.SetActive(false);
                }

                fillLight.intensity = 3.2f;
                fillLight.range = 48f;
                cam.fieldOfView = 56f;
                RenderLookAt(cam,
                    new Vector3(-2.80f, -29.00f, 21.50f),
                    new Vector3(-2.80f, -46.40f, 21.50f),
                    "08_upper_plan_lightwell_clearance.png");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
                EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            }

            Debug.Log($"[RemanenciaWesternExpansionVisualVerifier] Captured verification PNGs in {OutputDir}");
        }

        private static void RenderLookAt(Camera cam, Vector3 pos, Vector3 target, string fileName)
        {
            cam.transform.position = pos;
            Vector3 dir = (target - pos).normalized;
            Vector3 up = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.98f ? Vector3.forward : Vector3.up;
            cam.transform.rotation = Quaternion.LookRotation(dir, up);

            const int width = 1280;
            const int height = 720;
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
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);

            File.WriteAllBytes(Path.Combine(OutputDir, fileName), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
