using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Portable dual-mode visual verification suite for the Remanencia Western Hotel Expansion
    /// (Ground-Floor West Service Annex + First Upper-Floor West Guest Wing).
    ///
    /// Output resolution order (no machine- or developer-specific hardcoded paths):
    ///   1. Command-line flag: -verifyOutputDir &lt;path&gt;
    ///   2. Environment variable: MVC_VISUAL_VERIFY_DIR
    ///   3. Project-relative gitignored default: &lt;unity-client&gt;/scratch/western_expansion_verify
    ///
    /// Separates two strictly independent capture modes:
    ///   - diagnostic/    : Uses a temporary camera-mounted inspection PointLight (destroyed before cleanup)
    ///                      and an elevated ceiling-hidden cutaway view to inspect geometry &amp; clearances.
    ///   - scene-lighting/: Uses a temporary Editor camera with normal scene lighting and actual material
    ///                      settings (zero temporary lights or rendering overrides; does not simulate
    ///                      runtime player camera or post-processing).
    /// </summary>
    public static class RemanenciaWesternExpansionVisualVerifier
    {
        public static string ResolveOutputDirectory()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "-verifyOutputDir", StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    return Path.GetFullPath(args[i + 1]);
                }
            }

            string envDir = Environment.GetEnvironmentVariable("MVC_VISUAL_VERIFY_DIR");
            if (!string.IsNullOrWhiteSpace(envDir))
            {
                return Path.GetFullPath(envDir);
            }

            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "scratch", "western_expansion_verify"));
        }

        [MenuItem("My Virtual Community/Remanencia/Verify Western Expansion Visuals")]
        public static void CaptureVerificationViews()
        {
            string baseDir = ResolveOutputDirectory();
            string diagDir = Path.Combine(baseDir, "diagnostic");
            string slDir = Path.Combine(baseDir, "scene-lighting");
            Directory.CreateDirectory(diagDir);
            Directory.CreateDirectory(slDir);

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

            Light diagFillLight = null;
            try
            {
                // =========================================================================
                // PART A: SCENE-LIGHTING EDITOR CAPTURES (0 temporary lights, normal lighting)
                // =========================================================================
                Debug.Log($"[RemanenciaWesternExpansionVisualVerifier] Rendering SCENE-LIGHTING Editor captures (0 extra lights) -> {slDir}");

                // SL-01: Utility Room West Portal downward threshold & new entry signage + preserved fungi/risers
                RenderLookAt(cam, slDir,
                    new Vector3(-13.80f, -48.38f, 20.10f),
                    new Vector3(-16.10f, -49.55f, 20.70f),
                    "sl_01_utility_portal_and_threshold.png");

                // SL-02: Spine Corridor with real URP _EMISSION strips and functional bay signs
                RenderLookAt(cam, slDir,
                    new Vector3(-20.50f, -48.38f, 27.60f),
                    new Vector3(-20.50f, -48.55f, 15.00f),
                    "sl_02_annex_spine_and_signs.png");

                // SL-03: Housekeeping preserved surveillance station, CCTV, and Utility/Linen signs
                RenderLookAt(cam, slDir,
                    new Vector3(-10.20f, -48.38f, 21.50f),
                    new Vector3(-13.80f, -48.65f, 16.50f),
                    "sl_03_housekeeping_surveillance_intact.png");

                // SL-04: NW Staircase Upper Landing -> South Portal + West Wing & North Gallery signs
                RenderLookAt(cam, slDir,
                    new Vector3(-12.20f, -44.78f, 31.60f),
                    new Vector3(-10.30f, -45.05f, 25.50f),
                    "sl_04_nw_stair_upper_portal_and_signs.png");

                // SL-05: Downward threshold inspection of Rooms 201 & 202 (verifies zero SubfloorKick Z-fighting)
                RenderLookAt(cam, slDir,
                    new Vector3(-10.20f, -44.78f, 26.75f),
                    new Vector3(-12.10f, -46.40f, 26.65f),
                    "sl_05_room201_threshold_downward.png");

                // SL-06: Rooms 203, 204 & Support Room corridor thresholds + Room 202/204 plaques
                RenderLookAt(cam, slDir,
                    new Vector3(-10.50f, -44.78f, 24.40f),
                    new Vector3(-10.50f, -45.75f, 17.50f),
                    "sl_06_rooms202_204_corridor_and_plaques.png");

                // SL-07: Transverse Connector real URP _EMISSION utility strips looking East
                RenderLookAt(cam, slDir,
                    new Vector3(-9.30f, -44.78f, 16.00f),
                    new Vector3(6.60f, -44.90f, 16.00f),
                    "sl_07_transverse_connector_emissives.png");

                // SL-08: East Corridor junction downward threshold inspection + West Wing directional sign
                RenderLookAt(cam, slDir,
                    new Vector3(7.40f, -44.78f, 17.40f),
                    new Vector3(5.85f, -46.25f, 15.95f),
                    "sl_08_east_corr_portal_threshold.png");

                // SL-09: Lightwell Overlook glass, LightwellDiffuser emission & Overlook sign
                RenderLookAt(cam, slDir,
                    new Vector3(0.00f, -44.78f, 30.80f),
                    new Vector3(0.00f, -45.25f, 24.00f),
                    "sl_09_gallery_lightwell_overlook_return.png");

                // =========================================================================
                // PART B: DIAGNOSTIC GEOMETRY CAPTURES (temporary camera inspection light)
                // =========================================================================
                Debug.Log($"[RemanenciaWesternExpansionVisualVerifier] [Diagnostic Lighting] Rendering DIAGNOSTIC captures -> {diagDir}");

                diagFillLight = camGo.AddComponent<Light>();
                diagFillLight.type = LightType.Point;
                diagFillLight.color = new Color(0.96f, 0.94f, 0.90f, 1f);
                diagFillLight.intensity = 2.4f;
                diagFillLight.range = 18f;
                diagFillLight.shadows = LightShadows.None;

                RenderLookAt(cam, diagDir,
                    new Vector3(-13.40f, -48.35f, 19.60f),
                    new Vector3(-17.80f, -48.65f, 20.70f),
                    "diag_01_utility_west_portal.png");
                RenderLookAt(cam, diagDir,
                    new Vector3(-20.50f, -48.35f, 27.90f),
                    new Vector3(-20.50f, -48.65f, 14.50f),
                    "diag_02_annex_spine_corridor.png");
                RenderLookAt(cam, diagDir,
                    new Vector3(-20.50f, -48.35f, 16.90f),
                    new Vector3(-17.40f, -48.75f, 15.60f),
                    "diag_03_annex_workshop_bay.png");
                RenderLookAt(cam, diagDir,
                    new Vector3(-20.50f, -48.35f, 17.60f),
                    new Vector3(-24.80f, -48.70f, 16.60f),
                    "diag_03b_annex_unfinished_bay.png");
                RenderLookAt(cam, diagDir,
                    new Vector3(-20.50f, -48.35f, 24.30f),
                    new Vector3(-25.80f, -48.65f, 24.80f),
                    "diag_03c_annex_elec_mech_bay.png");
                RenderLookAt(cam, diagDir,
                    new Vector3(-20.50f, -48.35f, 24.30f),
                    new Vector3(-17.40f, -48.65f, 26.20f),
                    "diag_03d_annex_supply_storage_bay.png");

                RenderLookAt(cam, diagDir,
                    new Vector3(-12.20f, -44.75f, 31.60f),
                    new Vector3(-10.50f, -45.05f, 24.50f),
                    "diag_04_nw_stair_upper_portal.png");
                RenderLookAt(cam, diagDir,
                    new Vector3(-10.50f, -44.75f, 27.90f),
                    new Vector3(-10.50f, -45.05f, 15.20f),
                    "diag_05_west_upper_corridor_rooms.png");
                RenderLookAt(cam, diagDir,
                    new Vector3(-10.60f, -44.80f, 26.75f),
                    new Vector3(-14.20f, -45.10f, 25.80f),
                    "diag_06_guest_room_201_shell.png");
                RenderLookAt(cam, diagDir,
                    new Vector3(-10.60f, -44.80f, 17.75f),
                    new Vector3(-13.80f, -45.10f, 16.80f),
                    "diag_06b_guest_room_203_roughin.png");
                RenderLookAt(cam, diagDir,
                    new Vector3(-9.30f, -44.75f, 16.00f),
                    new Vector3(6.60f, -44.95f, 16.00f),
                    "diag_07_transverse_connector.png");
                RenderLookAt(cam, diagDir,
                    new Vector3(7.20f, -44.75f, 18.60f),
                    new Vector3(4.00f, -45.00f, 15.60f),
                    "diag_08b_east_corr_connector_portal.png");

                // Temporarily hide upper ceiling slabs in memory so the top-down cutaway exposes
                // the continuous upper loop and +0.480m Lightwell SkylightCap clearance clearly.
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

                diagFillLight.intensity = 3.2f;
                diagFillLight.range = 48f;
                cam.fieldOfView = 56f;
                RenderLookAt(cam, diagDir,
                    new Vector3(-2.80f, -29.00f, 21.50f),
                    new Vector3(-2.80f, -46.40f, 21.50f),
                    "diag_08_upper_plan_lightwell_clearance.png");
            }
            finally
            {
                if (diagFillLight != null) UnityEngine.Object.DestroyImmediate(diagFillLight);
                UnityEngine.Object.DestroyImmediate(camGo);
                EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
                foreach (Material loadedMat in Resources.FindObjectsOfTypeAll<Material>())
                {
                    if (EditorUtility.IsDirty(loadedMat))
                    {
                        EditorUtility.ClearDirty(loadedMat);
                    }
                }
            }

            int sceneLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            if (sceneLights != 18)
            {
                throw new InvalidOperationException($"Scene light budget contaminated after visual verification: expected 18, found {sceneLights}.");
            }

            Debug.Log($"[RemanenciaWesternExpansionVisualVerifier] Completed scene-lighting + diagnostic captures cleanly in {baseDir} (scene lights verified: {sceneLights}).");
        }

        private static void RenderLookAt(Camera cam, string dir, Vector3 pos, Vector3 target, string fileName)
        {
            cam.transform.position = pos;
            Vector3 dirVec = (target - pos).normalized;
            Vector3 up = Mathf.Abs(Vector3.Dot(dirVec, Vector3.up)) > 0.98f ? Vector3.forward : Vector3.up;
            cam.transform.rotation = Quaternion.LookRotation(dirVec, up);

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

            File.WriteAllBytes(Path.Combine(dir, fileName), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
