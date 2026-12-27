using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent builder for the East Bridge Administrative Building Complex &amp; Metro Turnstile Portal:
    ///   - Removes the 3 obsolete plaza planters (Plaza_Planter_Z37/42/47) and old translucent
    ///     Pedestrian_Queue_Canopy + Canopy_Support_Post_1..4.
    ///   - Adds flush front apron slab unifying Plaza_Pavement_Extension and CentralBlock_NE.
    ///   - Volume 1: Pedestrian Turnstile Portal (maroon-fascia canopy + upper white parapet bridging
    ///     Pillar_Arch_5 at X=12.0 to the 2-story main block at X=18.40) with 4 brushed-stainless + blue-hood
    ///     metro-style turnstile consoles leaving wide friction-free walkable lanes aligned with Mateo,
    ///     Sofía, and Don Héctor (X=14.98 &amp; 15.42).
    ///   - Volume 2: 2-story main white stucco administrative block (X=18.40..29.80, Z=41.60..52.80,
    ///     H=6.90m + parapet to 7.38m) with maroon zócalo, subtle yellow accent stripe, rooftop equipment
    ///     &amp; satellite dish, and basic upper/lower window openings.
    ///   - Volume 3: 1-story SE annex in "L" (X=29.80..35.20, Z=38.40..47.60, H=3.65m + parapet)
    ///     with small sloped terracotta roof accent in the interior L-notch.
    ///   - Compacts &amp; relocates Elena Ramos's Border_Information_Kiosk to (20.40, 0.20, 37.80)
    ///     facing South-West (yaw=32°), restyled in white/maroon/yellow matching the new building.
    /// </summary>
    public static class EastBridgeAdminBuildingBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string RootName = "East_Bridge_AdminComplex_Root";
        private const string OutDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\east_bridge_bldg";

        // Updated Elena kiosk anchor (mirrored in NpcWaypointMovementController.cs)
        public static readonly Vector3 ElenaKioskPosition = new Vector3(18.50f, 0.20f, 37.48f);
        public const float ElenaKioskYawDegrees = 72.5f;

        private const float PlazaTopY = 0.20f;
        private const float BaseBotY = 0.00f;

        [MenuItem("MyVirtualCommunity/Build East Bridge Admin Building & Turnstile Portal")]
        public static void BuildAndVerify()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[EastBridgeAdmin] Failed to open scene: {ScenePath}");
                return;
            }

            // 1. Materials
            Material whiteStuccoMat = GetOrCreateLitMat("Assets/Settings/BridgeAdmin_WhiteStucco.mat", new Color(0.91f, 0.91f, 0.90f, 1f), 0.0f, 0.10f);
            Material maroonMat = GetOrCreateLitMat("Assets/Settings/BridgeAdmin_MaroonZocalo.mat", new Color(0.48f, 0.08f, 0.14f, 1f), 0.0f, 0.18f);
            Material yellowTrimMat = GetOrCreateLitMat("Assets/Settings/BridgeAdmin_YellowTrim.mat", new Color(0.94f, 0.76f, 0.10f, 1f), 0.0f, 0.22f);
            Material roofConcreteMat = GetOrCreateLitMat("Assets/Settings/BridgeAdmin_RoofConcrete.mat", new Color(0.78f, 0.78f, 0.77f, 1f), 0.0f, 0.08f);
            Material darkGlassMat = GetOrCreateLitMat("Assets/Settings/BridgeAdmin_DarkGlass.mat", new Color(0.09f, 0.12f, 0.15f, 1f), 0.15f, 0.85f);
            Material terracottaMat = GetOrCreateLitMat("Assets/Settings/BridgeAdmin_TerracottaTile.mat", new Color(0.66f, 0.31f, 0.20f, 1f), 0.0f, 0.14f);
            Material stainlessMat = GetOrCreateLitMat("Assets/Settings/BridgeAdmin_StainlessSteel.mat", new Color(0.74f, 0.76f, 0.79f, 1f), 0.78f, 0.62f);
            Material turnstileBlueMat = GetOrCreateLitMat("Assets/Settings/BridgeAdmin_TurnstileBlue.mat", new Color(0.14f, 0.24f, 0.66f, 1f), 0.12f, 0.38f);
            Material greenLedMat = GetOrCreateEmissiveMat("Assets/Settings/BridgeAdmin_GreenLed.mat", new Color(0.15f, 0.95f, 0.35f, 1f), 1.4f);
            Material ceilingLedMat = GetOrCreateEmissiveMat("Assets/Settings/BridgeAdmin_CeilingLed.mat", new Color(0.98f, 0.96f, 0.90f, 1f), 0.9f);
            Material darkFrameMat = GetOrCreateLitMat("Assets/Settings/BridgeAdmin_DarkFrame.mat", new Color(0.16f, 0.17f, 0.19f, 1f), 0.35f, 0.30f);

            Material concreteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/ConcreteMaterial.mat") ?? roofConcreteMat;
            Material bollardBlackMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/West_Azucenas_BollardBlack.mat") ?? darkFrameMat;
            Material bollardSilverMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/West_Azucenas_BollardSilver.mat") ?? stainlessMat;

            // 2. Cleanup legacy planters, old queue canopy & previous build
            CleanupLegacyObjects();

            GameObject borderPlaza = GameObject.Find("Border_Crossing_Plaza");
            GameObject root = new GameObject(RootName);
            if (borderPlaza != null) root.transform.SetParent(borderPlaza.transform);
            root.transform.position = Vector3.zero;

            // 3. Trim legacy Plaza_Pavement_Extension (X=17..23.5, Z=34..65) to X=17.00..18.45 so it never protrudes into the courtyard!
            GameObject plazaExt = FindInScene("Plaza_Pavement_Extension");
            if (plazaExt != null)
            {
                plazaExt.transform.position = new Vector3(17.725f, 0.10f, 53.30f);
                plazaExt.transform.localScale = new Vector3(1.45f, 0.20f, 23.40f);
                EditorUtility.SetDirty(plazaExt);
                Debug.Log("[EastBridgeAdmin] Trimmed Plaza_Pavement_Extension to X=17.00..18.45, Z=41.60..65.00.");
            }

            // Flush front concrete apron strictly west of FenceStartPier (X=18.45) so it never protrudes into the enclosed parking yard!
            CreateBox("EastBridge_FrontApron_Slab", root.transform,
                17.00f, 18.45f, BaseBotY, PlazaTopY, 34.00f, 41.60f, concreteMat, addCollider: true);

            // 4. Volume 1: Pedestrian Turnstile Portal & Metro Gates
            BuildTurnstilePortal(root.transform, whiteStuccoMat, maroonMat, yellowTrimMat,
                roofConcreteMat, darkGlassMat, darkFrameMat, ceilingLedMat, stainlessMat,
                turnstileBlueMat, greenLedMat, bollardBlackMat, bollardSilverMat);

            // 5. Volume 2: 2-Story Main Administrative Building
            BuildMainTwoStoryBuilding(root.transform, whiteStuccoMat, maroonMat, yellowTrimMat,
                roofConcreteMat, darkGlassMat, darkFrameMat, stainlessMat, concreteMat, ceilingLedMat);

            // 6. Volume 3: 1-Story SE Annex in "L" + ribbed terracotta portico & rooftop satellite dish
            BuildOneStorySeAnnex(root.transform, whiteStuccoMat, maroonMat, yellowTrimMat,
                roofConcreteMat, terracottaMat, darkFrameMat, darkGlassMat, concreteMat, stainlessMat, ceilingLedMat);

            // 7. Compact & relocate Elena Ramos's Border Information Module
            RelocateAndCompactElenaKiosk(whiteStuccoMat, maroonMat, yellowTrimMat, darkFrameMat);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[EastBridgeAdmin] Built East Bridge Admin Building, Turnstile Portal, and compacted Elena Kiosk.");

            // 8. Render 4 verification screenshots
            RenderVerificationShots();
        }

        // -------------------------------------------------------------------
        // CLEANUP
        // -------------------------------------------------------------------

        private static void CleanupLegacyObjects()
        {
            string[] destroyNames =
            {
                RootName,
                "Plaza_Planter_Z37",
                "Plaza_Planter_Z42",
                "Plaza_Planter_Z47",
                "Pedestrian_Queue_Canopy",
                "Canopy_Support_Post_1",
                "Canopy_Support_Post_2",
                "Canopy_Support_Post_3",
                "Canopy_Support_Post_4",
                "Queue_Rail_L_36", "Queue_Rail_R_36",
                "Queue_Rail_L_39", "Queue_Rail_R_39",
                "Queue_Rail_L_42", "Queue_Rail_R_42",
                "Queue_Rail_L_45", "Queue_Rail_R_45",
                "Queue_Rail_L_48", "Queue_Rail_R_48"
            };

            int removed = 0;
            foreach (string name in destroyNames)
            {
                GameObject go = FindInScene(name);
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                    removed++;
                }
            }
            Debug.Log($"[EastBridgeAdmin] Removed {removed} legacy planters/canopy objects.");
        }

        // -------------------------------------------------------------------
        // VOLUME 1: TURNSTILE PORTAL & MAROON CANOPY
        // -------------------------------------------------------------------

        private static void BuildTurnstilePortal(
            Transform parent,
            Material whiteStuccoMat, Material maroonMat, Material yellowTrimMat,
            Material roofConcreteMat, Material darkGlassMat, Material darkFrameMat, Material ceilingLedMat,
            Material stainlessMat, Material turnstileBlueMat, Material greenLedMat,
            Material bollardBlackMat, Material bollardSilverMat)
        {
            var portal = new GameObject("Volume1_TurnstilePortal");
            portal.transform.SetParent(parent);
            portal.transform.position = Vector3.zero;

            // Projecting horizontal marquee canopy (white soffit + maroon fascia + thin yellow underside accent)
            CreateBox("Portal_Canopy_Deck", portal.transform,
                12.20f, 18.40f, 3.28f, 3.52f, 40.40f, 49.40f, whiteStuccoMat, addCollider: false);
            CreateBox("Portal_Canopy_MaroonFascia_South", portal.transform,
                12.16f, 18.44f, 3.22f, 3.60f, 40.32f, 40.48f, maroonMat, addCollider: false);
            CreateBox("Portal_Canopy_MaroonFascia_West", portal.transform,
                12.16f, 12.30f, 3.22f, 3.60f, 40.32f, 49.40f, maroonMat, addCollider: false);
            CreateBox("Portal_Canopy_YellowEdge_South", portal.transform,
                12.18f, 18.42f, 3.18f, 3.22f, 40.34f, 40.46f, yellowTrimMat, addCollider: false);

            // Recessed ceiling LED strips under white soffit
            float[] ledZs = { 42.0f, 45.0f, 48.0f };
            for (int i = 0; i < ledZs.Length; i++)
            {
                CreateBox($"Portal_CeilingLed_{i + 1}", portal.transform,
                    13.20f, 17.60f, 3.25f, 3.28f, ledZs[i] - 0.08f, ledZs[i] + 0.08f, ceilingLedMat, addCollider: false);
            }

            // Continuous upper white parapet connecting Pillar_Arch_5 (X=12.0) to 2-story Main Block (X=18.40)
            // Uses concrete flat roof deck + thin perimeter coping trim (matches Volumes 2 & 3!)
            CreateBox("Portal_UpperParapet_Wall", portal.transform,
                12.20f, 18.40f, 3.52f, 5.35f, 41.30f, 49.40f, whiteStuccoMat, addCollider: true);
            CreateBox("Portal_RoofDeck", portal.transform,
                12.44f, 18.16f, 5.32f, 5.38f, 41.54f, 49.16f, roofConcreteMat, addCollider: false);
            CreateBox("Portal_Coping_South", portal.transform,
                12.16f, 18.44f, 5.35f, 5.44f, 41.26f, 41.54f, darkFrameMat, addCollider: false);
            CreateBox("Portal_Coping_North", portal.transform,
                12.16f, 18.44f, 5.35f, 5.44f, 49.16f, 49.44f, darkFrameMat, addCollider: false);
            CreateBox("Portal_Coping_West", portal.transform,
                12.16f, 12.44f, 5.35f, 5.44f, 41.54f, 49.16f, darkFrameMat, addCollider: false);

            // Subtle security spikes along top of the South portal parapet (matching real video frame)
            var spikesRoot = new GameObject("Portal_ParapetSpikes");
            spikesRoot.transform.SetParent(portal.transform);
            CreateSpikeRow(spikesRoot.transform, "PortalSpike", 12.35f, 18.25f, 5.44f, 41.32f, 0.26f, 0.13f, darkFrameMat);

            // East Portal front pier (white + maroon zócalo + yellow stripe, matching Photos 3 & 4)
            CreateBox("Portal_EastPier_Base", portal.transform,
                18.00f, 18.44f, BaseBotY, 1.10f, 41.18f, 41.80f, maroonMat, addCollider: true);
            CreateBox("Portal_EastPier_Stripe", portal.transform,
                17.99f, 18.45f, 1.10f, 1.16f, 41.17f, 41.81f, yellowTrimMat, addCollider: false);
            CreateBox("Portal_EastPier_Upper", portal.transform,
                18.00f, 18.44f, 1.16f, 3.28f, 41.18f, 41.80f, whiteStuccoMat, addCollider: true);

            // Subtle west support column aligned just inside X=12.20 (leaves sidewalk & toll lane completely clear!)
            CreateBox("Portal_WestColumn_Base", portal.transform,
                12.20f, 12.56f, BaseBotY, 1.10f, 41.22f, 41.58f, maroonMat, addCollider: true);
            CreateBox("Portal_WestColumn_Stripe", portal.transform,
                12.19f, 12.57f, 1.10f, 1.16f, 41.21f, 41.59f, yellowTrimMat, addCollider: false);
            CreateBox("Portal_WestColumn_Upper", portal.transform,
                12.20f, 12.56f, 1.16f, 3.28f, 41.22f, 41.58f, whiteStuccoMat, addCollider: true);

            // Toll/security control window recessed on West face of Main Block (behind turnstiles)
            CreateBox("Portal_ControlWindow_Frame", portal.transform,
                18.30f, 18.42f, 1.15f, 2.48f, 44.00f, 47.40f, darkFrameMat, addCollider: false);
            CreateBox("Portal_ControlWindow_Glass", portal.transform,
                18.34f, 18.40f, 1.24f, 2.39f, 44.10f, 47.30f, darkGlassMat, addCollider: false);
            for (float bz = 44.35f; bz <= 47.05f; bz += 0.30f)
            {
                CreateBox($"Portal_WindowBar_{bz:F1}", portal.transform,
                    18.28f, 18.32f, 1.24f, 2.39f, bz - 0.015f, bz + 0.015f, darkFrameMat, addCollider: false);
            }

            // Metro-Style Turnstile Battery at Z = 43.20m
            // Central wide corridor (X = 14.08..16.32, 2.24m clear!) fully clears BRIDGE_PATROL_DOMAIN.polygonXZ (14.35..16.25).
            var gatesRoot = new GameObject("Metro_Turnstiles_Root");
            gatesRoot.transform.SetParent(portal.transform);
            const float gateZ = 43.20f;
            float floorY = GetSouthQueueFloorY(gateZ);
            float[] consoleXs = { 12.95f, 13.95f, 16.45f, 17.75f };

            for (int i = 0; i < consoleXs.Length; i++)
            {
                float cx = consoleXs[i];
                var unit = new GameObject($"Turnstile_Console_{i + 1}");
                unit.transform.SetParent(gatesRoot.transform);
                unit.transform.position = Vector3.zero;

                // Brushed stainless cabinet (only the slim 0.26m console has a BoxCollider; lanes stay 100% open!)
                CreateBox($"Console_Body_{i + 1}", unit.transform,
                    cx - 0.13f, cx + 0.13f, BaseBotY, floorY + 0.94f, gateZ - 0.56f, gateZ + 0.56f, stainlessMat, addCollider: true);
                // Top royal-blue reader hood
                CreateBox($"Console_BlueHood_{i + 1}", unit.transform,
                    cx - 0.14f, cx + 0.14f, floorY + 0.94f, floorY + 1.07f, gateZ - 0.58f, gateZ + 0.58f, turnstileBlueMat, addCollider: false);
                // South-facing tap/payment plate
                CreateBox($"Console_ReaderPlate_{i + 1}", unit.transform,
                    cx - 0.10f, cx + 0.10f, floorY + 0.97f, floorY + 1.08f, gateZ - 0.62f, gateZ - 0.55f, darkFrameMat, addCollider: false);
                // Green "ready / open" status LED strip
                CreateBox($"Console_ReadyLed_{i + 1}", unit.transform,
                    cx - 0.08f, cx + 0.08f, floorY + 1.01f, floorY + 1.05f, gateZ - 0.64f, gateZ - 0.61f, greenLedMat, addCollider: false);

                // Retracted/open modular gate arm pivot (NO blocking collider; ready for future paid-gate animation)
                if (i < consoleXs.Length - 1)
                {
                    var gatePivot = new GameObject($"Turnstile_GatePivot_{i + 1}_Open");
                    gatePivot.transform.SetParent(unit.transform);
                    gatePivot.transform.position = new Vector3(cx + 0.13f, floorY + 0.68f, gateZ + 0.40f);
                    // Retracted flush alongside the console pointing North (+Z), leaving 100% clear lane width
                    var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    arm.name = $"Turnstile_RetractedBar_{i + 1}";
                    arm.transform.SetParent(gatePivot.transform, false);
                    arm.transform.localPosition = new Vector3(0.03f, 0f, -0.26f);
                    arm.transform.localScale = new Vector3(0.035f, 0.22f, 0.52f);
                    arm.GetComponent<MeshRenderer>().sharedMaterial = stainlessMat;
                    Object.DestroyImmediate(arm.GetComponent<Collider>());
                }
            }

            // 4 black protective bollards aligned strictly with consoles at Z = 40.20m
            for (int i = 0; i < consoleXs.Length; i++)
            {
                float bx = consoleXs[i];
                float bFloorY = GetSouthQueueFloorY(40.20f);
                CreateBollard($"Portal_Bollard_{i + 1}", portal.transform, new Vector3(bx, bFloorY, 40.20f), bollardBlackMat, bollardSilverMat);
            }
        }

        // -------------------------------------------------------------------
        // VOLUME 2: 2-STORY MAIN ADMINISTRATIVE BUILDING
        // -------------------------------------------------------------------

        private static void BuildMainTwoStoryBuilding(
            Transform parent,
            Material whiteStuccoMat, Material maroonMat, Material yellowTrimMat,
            Material roofConcreteMat, Material darkGlassMat, Material darkFrameMat, Material stainlessMat,
            Material concreteMat, Material ceilingLedMat)
        {
            var main = new GameObject("Volume2_MainAdminBuilding_2Story");
            main.transform.SetParent(parent);
            main.transform.position = Vector3.zero;

            const float x0 = 18.40f, x1 = 29.80f;
            const float z0 = 41.60f, z1 = 52.80f;
            const float roofY = 6.90f;
            const float parapetTopY = 7.38f;
            const float wallT = 0.28f;

            // Lower institutional maroon zócalo + yellow trim band
            CreateBox("Main_MaroonZocalo", main.transform,
                x0 - 0.03f, x1 + 0.03f, BaseBotY, 1.10f, z0 - 0.03f, z1 + 0.03f, maroonMat, addCollider: true);
            CreateBox("Main_YellowStripe", main.transform,
                x0 - 0.04f, x1 + 0.04f, 1.10f, 1.16f, z0 - 0.04f, z1 + 0.04f, yellowTrimMat, addCollider: false);

            // Core 2-story white stucco mass
            CreateBox("Main_StuccoBody", main.transform,
                x0, x1, 1.16f, roofY, z0, z1, whiteStuccoMat, addCollider: true);

            // Flat rooftop deck
            CreateBox("Main_RoofSlab", main.transform,
                x0 + wallT, x1 - wallT, roofY - 0.04f, roofY + 0.06f, z0 + wallT, z1 - wallT, roofConcreteMat, addCollider: false);

            // Perimeter roof parapet walls + thin coping trim
            CreateBox("Main_Parapet_South", main.transform, x0, x1, roofY, parapetTopY, z0, z0 + wallT, whiteStuccoMat, addCollider: false);
            CreateBox("Main_Parapet_North", main.transform, x0, x1, roofY, parapetTopY, z1 - wallT, z1, whiteStuccoMat, addCollider: false);
            CreateBox("Main_Parapet_West", main.transform, x0, x0 + wallT, roofY, parapetTopY, z0 + wallT, z1 - wallT, whiteStuccoMat, addCollider: false);
            CreateBox("Main_Parapet_East", main.transform, x1 - wallT, x1, roofY, parapetTopY, z0 + wallT, z1 - wallT, whiteStuccoMat, addCollider: false);

            CreateBox("Main_Coping_South", main.transform, x0 - 0.04f, x1 + 0.04f, parapetTopY, parapetTopY + 0.08f, z0 - 0.04f, z0 + wallT + 0.04f, darkFrameMat, addCollider: false);
            CreateBox("Main_Coping_North", main.transform, x0 - 0.04f, x1 + 0.04f, parapetTopY, parapetTopY + 0.08f, z1 - wallT - 0.04f, z1 + 0.04f, darkFrameMat, addCollider: false);
            CreateBox("Main_Coping_West", main.transform, x0 - 0.04f, x0 + wallT + 0.04f, parapetTopY, parapetTopY + 0.08f, z0 + wallT, z1 - wallT, darkFrameMat, addCollider: false);
            CreateBox("Main_Coping_East", main.transform, x1 - wallT - 0.04f, x1 + 0.04f, parapetTopY, parapetTopY + 0.08f, z0 + wallT, z1 - wallT, darkFrameMat, addCollider: false);

            // Rooftop service penthouse, HVAC unit & evaporative cooler (satellite dish moved to Volume 3 SE roof!)
            CreateBox("Main_Rooftop_ServiceBox", main.transform,
                20.20f, 23.40f, roofY + 0.06f, roofY + 1.15f, 47.20f, 50.80f, whiteStuccoMat, addCollider: false);
            CreateBox("Main_Rooftop_HvacUnit", main.transform,
                25.50f, 27.60f, roofY + 0.06f, roofY + 0.85f, 48.00f, 49.60f, stainlessMat, addCollider: false);
            CreateBox("Main_Rooftop_Cooler", main.transform,
                25.40f, 26.60f, roofY + 0.06f, roofY + 0.92f, 43.80f, 45.00f, whiteStuccoMat, addCollider: false);
            CreateBox("Main_Rooftop_CoolerGrille", main.transform,
                25.52f, 26.48f, roofY + 0.22f, roofY + 0.78f, 43.76f, 43.82f, darkFrameMat, addCollider: false);

            // Subtle security spikes along lower SW trim ledge above portal edge
            CreateSpikeRow(main.transform, "MainSwLedgeSpike", 18.50f, 20.30f, 3.55f, z0 - 0.08f, 0.22f, 0.12f, darkFrameMat);

            // SW upper-floor dark rectangular window with center mullion & white sill
            CreateWindowSouth(main.transform, "Main_Window_SW", 19.60f, 21.65f, 5.10f, 6.22f, z0,
                darkFrameMat, darkGlassMat, whiteStuccoMat, addCenterMullion: true);

            // Two additional South upper-floor windows eliminating the blank facade
            CreateWindowSouth(main.transform, "Main_Window_S2", 23.90f, 25.60f, 5.05f, 6.15f, z0,
                darkFrameMat, darkGlassMat, whiteStuccoMat, addCenterMullion: true);
            CreateWindowSouth(main.transform, "Main_Window_S3", 26.70f, 28.40f, 5.05f, 6.15f, z0,
                darkFrameMat, darkGlassMat, whiteStuccoMat, addCenterMullion: true);

            // East face upper-floor paired tall narrow dark-framed windows (matching street video frame!)
            CreateWindowEast(main.transform, "Main_Window_EastPairA", 43.35f, 44.10f, 4.90f, 6.15f, x1,
                darkFrameMat, darkGlassMat, whiteStuccoMat, addCenterMullion: false);
            CreateWindowEast(main.transform, "Main_Window_EastPairB", 44.40f, 45.15f, 4.90f, 6.15f, x1,
                darkFrameMat, darkGlassMat, whiteStuccoMat, addCenterMullion: false);
            CreateWindowEast(main.transform, "Main_Window_East2", 47.60f, 49.20f, 4.95f, 6.05f, x1,
                darkFrameMat, darkGlassMat, whiteStuccoMat, addCenterMullion: true);

            // Upgraded South entrance door grounded to LotTopY=0.02f via concrete threshold step
            CreateBox("Main_SouthDoor_Step", main.transform,
                24.10f, 26.90f, BaseBotY, 0.18f, 40.95f, z0, concreteMat, addCollider: true);
            CreateBox("Main_SouthDoor_StepYellow", main.transform,
                24.10f, 26.90f, 0.14f, 0.185f, 40.91f, 40.97f, yellowTrimMat, addCollider: false);

            CreateBox("Main_SouthDoor_Frame", main.transform,
                24.40f, 26.60f, 0.18f, 2.72f, z0 - 0.06f, z0 + 0.02f, darkFrameMat, addCollider: false);
            CreateBox("Main_SouthDoor_Glass", main.transform,
                24.52f, 26.48f, 0.24f, 2.60f, z0 - 0.08f, z0 - 0.02f, darkGlassMat, addCollider: false);
            // Center vertical stile, mid-rail, top transom mullion, and brushed stainless push bar
            CreateBox("Main_SouthDoor_CenterStile", main.transform,
                25.47f, 25.53f, 0.24f, 2.60f, z0 - 0.10f, z0 - 0.02f, darkFrameMat, addCollider: false);
            CreateBox("Main_SouthDoor_MidRail", main.transform,
                24.52f, 26.48f, 1.26f, 1.35f, z0 - 0.10f, z0 - 0.02f, darkFrameMat, addCollider: false);
            CreateBox("Main_SouthDoor_TransomRail", main.transform,
                24.52f, 26.48f, 2.22f, 2.28f, z0 - 0.10f, z0 - 0.02f, darkFrameMat, addCollider: false);
            CreateBox("Main_SouthDoor_PushBar", main.transform,
                24.64f, 26.36f, 1.06f, 1.11f, z0 - 0.14f, z0 - 0.08f, stainlessMat, addCollider: false);

            // Exterior wall sconce light (right of door) & small plaque (left of door)
            CreateBox("Main_SouthDoor_SconceHousing", main.transform,
                26.80f, 26.96f, 2.22f, 2.40f, z0 - 0.16f, z0, darkFrameMat, addCollider: false);
            CreateBox("Main_SouthDoor_SconceLens", main.transform,
                26.82f, 26.94f, 2.20f, 2.24f, z0 - 0.14f, z0 - 0.03f, ceilingLedMat, addCollider: false);
            CreateBox("Main_SouthDoor_Plaque", main.transform,
                23.68f, 24.02f, 1.50f, 1.80f, z0 - 0.06f, z0, stainlessMat, addCollider: false);

            // Wall-mounted mini-split AC condenser unit (metallic grey housing contrasts cleanly against white stucco!)
            CreateBox("Main_MiniSplit_Body", main.transform,
                21.75f, 22.65f, 2.65f, 3.25f, z0 - 0.38f, z0, stainlessMat, addCollider: false);
            CreateBox("Main_MiniSplit_TopLip", main.transform,
                21.73f, 22.67f, 3.23f, 3.27f, z0 - 0.40f, z0, darkFrameMat, addCollider: false);
            CreateBox("Main_MiniSplit_FanGrille", main.transform,
                21.85f, 22.33f, 2.74f, 3.14f, z0 - 0.41f, z0 - 0.37f, darkFrameMat, addCollider: false);
            CreateBox("Main_MiniSplit_ServicePanel", main.transform,
                22.40f, 22.58f, 2.74f, 3.14f, z0 - 0.40f, z0 - 0.37f, darkFrameMat, addCollider: false);
            CreateBox("Main_MiniSplit_BracketL", main.transform,
                21.84f, 21.90f, 2.52f, 2.65f, z0 - 0.36f, z0, darkFrameMat, addCollider: false);
            CreateBox("Main_MiniSplit_BracketR", main.transform,
                22.50f, 22.56f, 2.52f, 2.65f, z0 - 0.36f, z0, darkFrameMat, addCollider: false);

            // Vertical rainwater downspout pipe cleanly on open wall strip (X=23.10..23.20, clear of door, plaque, mini-split & upper windows)
            CreateBox("Main_Downspout_Pipe", main.transform,
                23.10f, 23.20f, 0.02f, roofY, z0 - 0.10f, z0 - 0.01f, stainlessMat, addCollider: false);
        }

        // -------------------------------------------------------------------
        // VOLUME 3: 1-STORY SE ANNEX IN "L"
        // -------------------------------------------------------------------

        private static void BuildOneStorySeAnnex(
            Transform parent,
            Material whiteStuccoMat, Material maroonMat, Material yellowTrimMat,
            Material roofConcreteMat, Material terracottaMat, Material darkFrameMat, Material darkGlassMat,
            Material concreteMat, Material stainlessMat, Material ceilingLedMat)
        {
            var annex = new GameObject("Volume3_SeAnnex_1Story");
            annex.transform.SetParent(parent);
            annex.transform.position = Vector3.zero;

            const float x0 = 29.80f, x1 = 35.20f;
            const float z0 = 38.40f, z1 = 47.60f;
            const float roofY = 3.65f;
            const float parapetTopY = 4.02f;
            const float wallT = 0.24f;

            // Maroon zócalo + yellow stripe
            CreateBox("Annex_MaroonZocalo", annex.transform,
                x0 - 0.03f, x1 + 0.03f, BaseBotY, 1.10f, z0 - 0.03f, z1 + 0.03f, maroonMat, addCollider: true);
            CreateBox("Annex_YellowStripe", annex.transform,
                x0 - 0.04f, x1 + 0.04f, 1.10f, 1.16f, z0 - 0.04f, z1 + 0.04f, yellowTrimMat, addCollider: false);

            // White stucco volume
            CreateBox("Annex_StuccoBody", annex.transform,
                x0, x1, 1.16f, roofY, z0, z1, whiteStuccoMat, addCollider: true);

            // Flat rooftop + raised parapet
            CreateBox("Annex_RoofSlab", annex.transform,
                x0 + wallT, x1 - wallT, roofY - 0.04f, roofY + 0.06f, z0 + wallT, z1 - wallT, roofConcreteMat, addCollider: false);
            CreateBox("Annex_Parapet_South", annex.transform, x0, x1, roofY, parapetTopY, z0, z0 + wallT, whiteStuccoMat, addCollider: false);
            CreateBox("Annex_Parapet_North", annex.transform, x0, x1, roofY, parapetTopY, z1 - wallT, z1, whiteStuccoMat, addCollider: false);
            CreateBox("Annex_Parapet_East", annex.transform, x1 - wallT, x1, roofY, parapetTopY, z0 + wallT, z1 - wallT, whiteStuccoMat, addCollider: false);
            CreateBox("Annex_Parapet_West", annex.transform, x0, x0 + wallT, roofY, parapetTopY, z0 + wallT, z1 - wallT, whiteStuccoMat, addCollider: false);
            CreateBox("Annex_Coping_South", annex.transform, x0 - 0.04f, x1 + 0.04f, parapetTopY, parapetTopY + 0.07f, z0 - 0.04f, z0 + wallT + 0.04f, darkFrameMat, addCollider: false);
            CreateBox("Annex_Coping_North", annex.transform, x0 - 0.04f, x1 + 0.04f, parapetTopY, parapetTopY + 0.07f, z1 - wallT - 0.04f, z1 + 0.04f, darkFrameMat, addCollider: false);
            CreateBox("Annex_Coping_East", annex.transform, x1 - wallT - 0.04f, x1 + 0.04f, parapetTopY, parapetTopY + 0.07f, z0 + wallT, z1 - wallT, darkFrameMat, addCollider: false);

            // L-Notch covered portico with grounded pad, beams, ribbed terracotta tile roof & vertical black iron bars
            BuildLNotchTerracottaPortico(annex.transform, concreteMat, yellowTrimMat, whiteStuccoMat, terracottaMat, darkFrameMat, ceilingLedMat);

            // Low 1.0m concrete porch apron with yellow safety edge wrapping south face of annex (matches drone shot!)
            CreateBox("Annex_SouthPorch_Apron", annex.transform,
                x0, 35.30f, BaseBotY, 0.16f, 37.38f, z0, concreteMat, addCollider: true);
            CreateBox("Annex_SouthPorch_YellowEdge", annex.transform,
                x0, 35.34f, BaseBotY, 0.165f, 37.32f, 37.46f, yellowTrimMat, addCollider: false);
            CreateBox("Annex_SouthPorch_YellowEdgeEast", annex.transform,
                35.24f, 35.34f, BaseBotY, 0.165f, 37.32f, z0, yellowTrimMat, addCollider: false);

            // South annex window with white sill/lintel, center mullion & black metal security burglar-bar grid
            CreateWindowSouth(annex.transform, "Annex_SouthWindow", 31.30f, 33.70f, 1.45f, 2.75f, z0,
                darkFrameMat, darkGlassMat, whiteStuccoMat, addCenterMullion: true);
            CreateBox("Annex_SouthWindow_Lintel", annex.transform,
                31.22f, 33.78f, 2.75f, 2.83f, z0 - 0.12f, z0 + 0.02f, whiteStuccoMat, addCollider: false);
            BuildSouthBurglarBars(annex.transform, "Annex_SouthWinBars", 31.32f, 33.68f, 1.47f, 2.73f, z0 - 0.11f, 9, darkFrameMat);

            // East face compact barred window + metallic service door
            CreateWindowEast(annex.transform, "Annex_EastWindow", 40.50f, 42.00f, 1.50f, 2.55f, x1,
                darkFrameMat, darkGlassMat, whiteStuccoMat, addCenterMullion: false);
            BuildEastBurglarBars(annex.transform, "Annex_EastWinBars", 40.52f, 41.98f, 1.52f, 2.53f, x1 + 0.11f, 5, darkFrameMat);

            CreateBox("Annex_EastServiceDoor_Frame", annex.transform,
                x1 - 0.02f, x1 + 0.06f, 0.02f, 2.28f, 44.30f, 45.30f, darkFrameMat, addCollider: false);
            CreateBox("Annex_EastServiceDoor_Panel", annex.transform,
                x1 + 0.02f, x1 + 0.08f, 0.05f, 2.22f, 44.38f, 45.22f, stainlessMat, addCollider: false);

            // Prominent large white parabolic satellite dish on SE rooftop corner (matches aerial drone photo!)
            BuildRooftopSatelliteDish(annex.transform, new Vector3(33.35f, roofY + 0.06f, 40.55f),
                whiteStuccoMat, stainlessMat, darkFrameMat);

            // Compact rooftop evaporative cooler / HVAC box
            CreateBox("Annex_Rooftop_Cooler", annex.transform,
                30.78f, 31.93f, roofY + 0.06f, roofY + 0.91f, 43.42f, 44.57f, whiteStuccoMat, addCollider: false);
            CreateBox("Annex_Rooftop_CoolerGrille", annex.transform,
                30.90f, 31.81f, roofY + 0.20f, roofY + 0.78f, 43.38f, 43.44f, darkFrameMat, addCollider: false);
        }

        private static void BuildLNotchTerracottaPortico(
            Transform parent, Material concreteMat, Material yellowTrimMat, Material whiteStuccoMat,
            Material terracottaMat, Material darkFrameMat, Material ceilingLedMat)
        {
            var portico = new GameObject("Annex_LNotch_Portico");
            portico.transform.SetParent(parent);

            const float px0 = 27.55f, px1 = 29.82f;
            const float pz0 = 39.45f, pz1 = 41.62f;
            const float padTopY = 0.18f;
            const float beamBotY = 3.04f, beamTopY = 3.16f;

            // Grounded concrete porch pad + yellow front edge
            CreateBox("Annex_Notch_FloorPad", portico.transform,
                px0, px1, BaseBotY, padTopY, pz0, pz1, concreteMat, addCollider: true);
            CreateBox("Annex_Notch_YellowEdge", portico.transform,
                px0, px1, BaseBotY, padTopY + 0.005f, pz0 - 0.05f, pz0 + 0.03f, yellowTrimMat, addCollider: false);

            // Sturdy corner posts grounded strictly on padTopY up to the beam
            CreateBox("Annex_Notch_PostWest", portico.transform,
                27.62f, 27.74f, padTopY, beamBotY + 0.08f, 39.50f, 39.62f, darkFrameMat, addCollider: true);
            CreateBox("Annex_Notch_PostEast", portico.transform,
                29.66f, 29.78f, padTopY, beamBotY + 0.08f, 39.50f, 39.62f, darkFrameMat, addCollider: true);

            // Front & west structural header beams
            CreateBox("Annex_Notch_BeamFront", portico.transform,
                27.56f, 29.82f, beamBotY, beamTopY, 39.48f, 39.64f, darkFrameMat, addCollider: false);
            CreateBox("Annex_Notch_BeamWest", portico.transform,
                27.60f, 27.74f, beamBotY, beamTopY, 39.58f, 41.60f, darkFrameMat, addCollider: false);

            // Sloped ribbed terracotta tile roof (negative X pitch raises +Z north edge against wall & drops -Z south edge onto beam!)
            var roofPivot = new GameObject("Annex_Notch_RibbedRoofPivot");
            roofPivot.transform.SetParent(portico.transform);
            roofPivot.transform.position = new Vector3(28.69f, 3.44f, 40.55f);
            roofPivot.transform.rotation = Quaternion.Euler(-15f, 0f, 0f);

            const float roofW = 2.40f;
            const float roofD = 2.38f;
            var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "Roof_TerracottaBase";
            deck.transform.SetParent(roofPivot.transform, false);
            deck.transform.localPosition = Vector3.zero;
            deck.transform.localScale = new Vector3(roofW, 0.09f, roofD);
            deck.GetComponent<MeshRenderer>().sharedMaterial = terracottaMat;
            Object.DestroyImmediate(deck.GetComponent<Collider>());

            // White fascia / eave trim along lower front (-Z) edge
            var fascia = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fascia.name = "Roof_WhiteFasciaFront";
            fascia.transform.SetParent(roofPivot.transform, false);
            fascia.transform.localPosition = new Vector3(0f, -0.02f, -roofD * 0.5f - 0.02f);
            fascia.transform.localScale = new Vector3(roofW + 0.04f, 0.14f, 0.06f);
            fascia.GetComponent<MeshRenderer>().sharedMaterial = whiteStuccoMat;
            Object.DestroyImmediate(fascia.GetComponent<Collider>());

            // 11 parallel ridge/barrel ribs running down the slope
            const int ribCount = 11;
            for (int r = 0; r < ribCount; r++)
            {
                float rx = Mathf.Lerp(-roofW * 0.45f, roofW * 0.45f, (float)r / (ribCount - 1));
                var rib = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rib.name = $"Roof_TileRib_{r}";
                rib.transform.SetParent(roofPivot.transform, false);
                rib.transform.localPosition = new Vector3(rx, 0.065f, 0f);
                rib.transform.localScale = new Vector3(0.08f, 0.065f, roofD + 0.02f);
                rib.GetComponent<MeshRenderer>().sharedMaterial = terracottaMat;
                Object.DestroyImmediate(rib.GetComponent<Collider>());
            }

            // Recessed soffit light inside the portico
            CreateBox("Annex_Notch_PorchLight", portico.transform,
                28.50f, 28.88f, 3.16f, 3.22f, 40.35f, 40.73f, ceilingLedMat, addCollider: false);

            // Black vertical wrought-iron security bars/gate enclosing front & west side of portico
            var bars = new GameObject("Annex_Notch_IronBars");
            bars.transform.SetParent(portico.transform);

            // Front horizontal rails
            CreateBox("Front_RailTop", bars.transform, 27.74f, 29.66f, 2.98f, 3.04f, 39.54f, 39.59f, darkFrameMat, false);
            CreateBox("Front_RailMid", bars.transform, 27.74f, 29.66f, 1.56f, 1.61f, 39.54f, 39.59f, darkFrameMat, false);
            CreateBox("Front_RailBot", bars.transform, 27.74f, 29.66f, padTopY + 0.06f, padTopY + 0.12f, 39.54f, 39.59f, darkFrameMat, false);
            for (float bx = 27.86f; bx <= 29.56f; bx += 0.15f)
            {
                CreateBox($"Front_Bar_{bx:F2}", bars.transform, bx - 0.014f, bx + 0.014f, padTopY + 0.08f, 3.02f, 39.55f, 39.58f, darkFrameMat, false);
            }

            // West side horizontal rails & vertical bars
            CreateBox("West_RailTop", bars.transform, 27.64f, 27.70f, 2.98f, 3.04f, 39.64f, 41.58f, darkFrameMat, false);
            CreateBox("West_RailMid", bars.transform, 27.64f, 27.70f, 1.56f, 1.61f, 39.64f, 41.58f, darkFrameMat, false);
            CreateBox("West_RailBot", bars.transform, 27.64f, 27.70f, padTopY + 0.06f, padTopY + 0.12f, 39.64f, 41.58f, darkFrameMat, false);
            for (float bz = 39.76f; bz <= 41.48f; bz += 0.15f)
            {
                CreateBox($"West_Bar_{bz:F2}", bars.transform, 27.655f, 27.685f, padTopY + 0.08f, 3.02f, bz - 0.014f, bz + 0.014f, darkFrameMat, false);
            }
        }

        private static void BuildRooftopSatelliteDish(
            Transform parent, Vector3 basePos, Material whiteMat, Material steelMat, Material darkMat)
        {
            var root = new GameObject("Annex_Rooftop_SatelliteDishRoot");
            root.transform.SetParent(parent);
            root.transform.position = basePos;

            // Pedestal plate & pole
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Dish_BasePlate";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            plate.transform.localScale = new Vector3(0.65f, 0.08f, 0.65f);
            plate.GetComponent<MeshRenderer>().sharedMaterial = darkMat;
            Object.DestroyImmediate(plate.GetComponent<Collider>());

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Dish_Pole";
            pole.transform.SetParent(root.transform, false);
            pole.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            pole.transform.localScale = new Vector3(0.14f, 0.58f, 0.14f);
            pole.GetComponent<MeshRenderer>().sharedMaterial = steelMat;
            Object.DestroyImmediate(pole.GetComponent<Collider>());

            // Dish assembly tilted SW (exact orientation from drone photo!)
            var dishPivot = new GameObject("Dish_Pivot");
            dishPivot.transform.SetParent(root.transform, false);
            dishPivot.transform.localPosition = new Vector3(0f, 1.28f, 0f);
            dishPivot.transform.localRotation = Quaternion.Euler(36f, -142f, 0f);

            var dish = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dish.name = "Dish_MainParabolic";
            dish.transform.SetParent(dishPivot.transform, false);
            dish.transform.localPosition = Vector3.zero;
            dish.transform.localScale = new Vector3(2.15f, 0.10f, 2.15f);
            dish.GetComponent<MeshRenderer>().sharedMaterial = whiteMat;
            Object.DestroyImmediate(dish.GetComponent<Collider>());

            var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "Dish_RimBacking";
            rim.transform.SetParent(dishPivot.transform, false);
            rim.transform.localPosition = new Vector3(0f, -0.055f, 0f);
            rim.transform.localScale = new Vector3(2.20f, 0.03f, 2.20f);
            rim.GetComponent<MeshRenderer>().sharedMaterial = darkMat;
            Object.DestroyImmediate(rim.GetComponent<Collider>());

            // 3 feedhorn tripod struts converging on LNB feedhorn
            Vector3 lnbPos = new Vector3(0f, 0.78f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float ang = i * 120f * Mathf.Deg2Rad;
                Vector3 anchor = new Vector3(Mathf.Cos(ang) * 0.86f, 0.04f, Mathf.Sin(ang) * 0.86f);
                Vector3 mid = 0.5f * (anchor + lnbPos);
                Vector3 dir = lnbPos - anchor;
                var strut = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                strut.name = $"Dish_Strut_{i}";
                strut.transform.SetParent(dishPivot.transform, false);
                strut.transform.localPosition = mid;
                strut.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                strut.transform.localScale = new Vector3(0.03f, dir.magnitude * 0.5f, 0.03f);
                strut.GetComponent<MeshRenderer>().sharedMaterial = steelMat;
                Object.DestroyImmediate(strut.GetComponent<Collider>());
            }

            var lnb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lnb.name = "Dish_LNB";
            lnb.transform.SetParent(dishPivot.transform, false);
            lnb.transform.localPosition = lnbPos;
            lnb.transform.localScale = new Vector3(0.14f, 0.12f, 0.14f);
            lnb.GetComponent<MeshRenderer>().sharedMaterial = darkMat;
            Object.DestroyImmediate(lnb.GetComponent<Collider>());
        }

        private static void CreateWindowSouth(
            Transform parent, string prefix, float x0, float x1, float y0, float y1, float wallZ,
            Material frameMat, Material glassMat, Material sillMat, bool addCenterMullion)
        {
            CreateBox($"{prefix}_Frame", parent, x0, x1, y0, y1, wallZ - 0.06f, wallZ + 0.02f, frameMat, false);
            CreateBox($"{prefix}_Glass", parent, x0 + 0.10f, x1 - 0.10f, y0 + 0.10f, y1 - 0.10f, wallZ - 0.08f, wallZ - 0.02f, glassMat, false);
            CreateBox($"{prefix}_Sill", parent, x0 - 0.08f, x1 + 0.08f, y0 - 0.08f, y0, wallZ - 0.13f, wallZ + 0.02f, sillMat, false);
            if (addCenterMullion)
            {
                float mx = 0.5f * (x0 + x1);
                CreateBox($"{prefix}_Mullion", parent, mx - 0.03f, mx + 0.03f, y0 + 0.10f, y1 - 0.10f, wallZ - 0.095f, wallZ - 0.02f, frameMat, false);
            }
        }

        private static void CreateWindowEast(
            Transform parent, string prefix, float z0, float z1, float y0, float y1, float wallX,
            Material frameMat, Material glassMat, Material sillMat, bool addCenterMullion)
        {
            CreateBox($"{prefix}_Frame", parent, wallX - 0.02f, wallX + 0.06f, y0, y1, z0, z1, frameMat, false);
            CreateBox($"{prefix}_Glass", parent, wallX + 0.02f, wallX + 0.08f, y0 + 0.10f, y1 - 0.10f, z0 + 0.10f, z1 - 0.10f, glassMat, false);
            CreateBox($"{prefix}_Sill", parent, wallX - 0.02f, wallX + 0.13f, y0 - 0.08f, y0, z0 - 0.06f, z1 + 0.06f, sillMat, false);
            if (addCenterMullion)
            {
                float mz = 0.5f * (z0 + z1);
                CreateBox($"{prefix}_Mullion", parent, wallX + 0.02f, wallX + 0.095f, y0 + 0.10f, y1 - 0.10f, mz - 0.03f, mz + 0.03f, frameMat, false);
            }
        }

        private static void BuildSouthBurglarBars(
            Transform parent, string prefix, float x0, float x1, float y0, float y1, float zPos, int vBars, Material darkMat)
        {
            var g = new GameObject(prefix);
            g.transform.SetParent(parent);
            CreateBox($"{prefix}_Top", g.transform, x0, x1, y1 - 0.035f, y1, zPos - 0.02f, zPos + 0.02f, darkMat, false);
            CreateBox($"{prefix}_Bot", g.transform, x0, x1, y0, y0 + 0.035f, zPos - 0.02f, zPos + 0.02f, darkMat, false);
            CreateBox($"{prefix}_Mid1", g.transform, x0, x1, Mathf.Lerp(y0, y1, 0.35f) - 0.016f, Mathf.Lerp(y0, y1, 0.35f) + 0.016f, zPos - 0.018f, zPos + 0.018f, darkMat, false);
            CreateBox($"{prefix}_Mid2", g.transform, x0, x1, Mathf.Lerp(y0, y1, 0.68f) - 0.016f, Mathf.Lerp(y0, y1, 0.68f) + 0.016f, zPos - 0.018f, zPos + 0.018f, darkMat, false);
            for (int i = 0; i < vBars; i++)
            {
                float bx = Mathf.Lerp(x0 + 0.02f, x1 - 0.02f, (float)i / Mathf.Max(1, vBars - 1));
                CreateBox($"{prefix}_V_{i}", g.transform, bx - 0.015f, bx + 0.015f, y0, y1, zPos - 0.016f, zPos + 0.016f, darkMat, false);
            }
        }

        private static void BuildEastBurglarBars(
            Transform parent, string prefix, float z0, float z1, float y0, float y1, float xPos, int vBars, Material darkMat)
        {
            var g = new GameObject(prefix);
            g.transform.SetParent(parent);
            CreateBox($"{prefix}_Top", g.transform, xPos - 0.02f, xPos + 0.02f, y1 - 0.035f, y1, z0, z1, darkMat, false);
            CreateBox($"{prefix}_Bot", g.transform, xPos - 0.02f, xPos + 0.02f, y0, y0 + 0.035f, z0, z1, darkMat, false);
            CreateBox($"{prefix}_Mid", g.transform, xPos - 0.018f, xPos + 0.018f, 0.5f * (y0 + y1) - 0.016f, 0.5f * (y0 + y1) + 0.016f, z0, z1, darkMat, false);
            for (int i = 0; i < vBars; i++)
            {
                float bz = Mathf.Lerp(z0 + 0.02f, z1 - 0.02f, (float)i / Mathf.Max(1, vBars - 1));
                CreateBox($"{prefix}_V_{i}", g.transform, xPos - 0.016f, xPos + 0.016f, y0, y1, bz - 0.015f, bz + 0.015f, darkMat, false);
            }
        }

        private static void CreateSpikeRow(
            Transform parent, string prefix, float x0, float x1, float baseY, float zPos, float step, float height, Material darkMat)
        {
            for (float x = x0; x <= x1; x += step)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s.name = $"{prefix}_{x:F2}";
                s.transform.SetParent(parent);
                s.transform.position = new Vector3(x, baseY + height * 0.5f, zPos);
                s.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                s.transform.localScale = new Vector3(height * 0.65f, height * 0.65f, 0.025f);
                s.GetComponent<MeshRenderer>().sharedMaterial = darkMat;
                Object.DestroyImmediate(s.GetComponent<Collider>());
            }
        }

        // -------------------------------------------------------------------
        // ELENA RAMOS COMPACTED BORDER INFORMATION MODULE
        // -------------------------------------------------------------------

        private static void RelocateAndCompactElenaKiosk(
            Material whiteStuccoMat, Material maroonMat, Material yellowTrimMat, Material darkFrameMat)
        {
            GameObject kiosk = FindInScene("Border_Information_Kiosk");
            if (kiosk == null)
            {
                Debug.LogWarning("[EastBridgeAdmin] Border_Information_Kiosk not found!");
                return;
            }

            kiosk.transform.position = ElenaKioskPosition;
            kiosk.transform.rotation = Quaternion.Euler(0f, ElenaKioskYawDegrees, 0f);

            void SetChild(string name, Vector3 localPos, Vector3 localScale, Material mat = null, Quaternion? localRot = null)
            {
                Transform ch = kiosk.transform.Find(name);
                if (ch == null) return;
                ch.localPosition = localPos;
                ch.localScale = localScale;
                if (localRot.HasValue) ch.localRotation = localRot.Value;
                if (mat != null && ch.TryGetComponent<MeshRenderer>(out var mr))
                {
                    mr.sharedMaterial = mat;
                }
            }

            // Compacted counter & roof restyled to match the Paso del Norte white/maroon/yellow palette
            SetChild("Kiosk_Desk", new Vector3(0f, 0.48f, -0.22f), new Vector3(2.00f, 0.96f, 0.52f), maroonMat, Quaternion.identity);
            SetChild("Kiosk_Countertop", new Vector3(0f, 0.99f, -0.22f), new Vector3(2.16f, 0.06f, 0.66f), whiteStuccoMat, Quaternion.identity);
            SetChild("Kiosk_Roof", new Vector3(0f, 2.62f, 0.12f), new Vector3(2.45f, 0.16f, 1.85f), whiteStuccoMat, Quaternion.identity);

            // Clean yellow stripe hugging desk top edge
            Transform oldStripe = kiosk.transform.Find("Kiosk_Desk_YellowStripe");
            if (oldStripe != null) Object.DestroyImmediate(oldStripe.gameObject);
            var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stripe.name = "Kiosk_Desk_YellowStripe";
            stripe.transform.SetParent(kiosk.transform, false);
            stripe.transform.localPosition = new Vector3(0f, 0.92f, -0.22f);
            stripe.transform.localScale = new Vector3(2.03f, 0.05f, 0.55f);
            stripe.GetComponent<MeshRenderer>().sharedMaterial = yellowTrimMat;
            Object.DestroyImmediate(stripe.GetComponent<Collider>());

            // Maroon trim wrapping kiosk roof front/sides
            Transform oldTrim = kiosk.transform.Find("Kiosk_Roof_MaroonTrim");
            if (oldTrim != null) Object.DestroyImmediate(oldTrim.gameObject);
            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "Kiosk_Roof_MaroonTrim";
            trim.transform.SetParent(kiosk.transform, false);
            trim.transform.localPosition = new Vector3(0f, 2.54f, 0.12f);
            trim.transform.localScale = new Vector3(2.49f, 0.07f, 1.89f);
            trim.GetComponent<MeshRenderer>().sharedMaterial = maroonMat;
            Object.DestroyImmediate(trim.GetComponent<Collider>());

            // 4 corner pillars neatly seated under the roof corners (fixing any legacy world-space offsets)
            Vector3[] pillarLocalPos =
            {
                new Vector3(-1.04f, 1.31f, -0.68f),
                new Vector3( 1.04f, 1.31f, -0.68f),
                new Vector3(-1.04f, 1.31f,  0.88f),
                new Vector3( 1.04f, 1.31f,  0.88f)
            };
            for (int i = 0; i < 4; i++)
            {
                Transform p = kiosk.transform.Find($"Kiosk_Pillar_{i + 1}");
                if (p != null)
                {
                    p.localPosition = pillarLocalPos[i];
                    p.localRotation = Quaternion.identity;
                    // Unity primitive cylinder is 2m tall, cube is 1m tall
                    bool isCyl = p.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null && mf.sharedMesh.name.Contains("Cylinder");
                    p.localScale = isCyl ? new Vector3(0.10f, 1.31f, 0.10f) : new Vector3(0.10f, 2.62f, 0.10f);
                    if (p.TryGetComponent<MeshRenderer>(out var pmr)) pmr.sharedMaterial = darkFrameMat;
                }
            }

            // Front fascia sign board & readable border texture facing South-West
            SetChild("Kiosk_Front_Fascia_Backing", new Vector3(0f, 2.68f, -0.82f), new Vector3(2.40f, 0.36f, 0.04f), maroonMat, Quaternion.identity);
            SetChild("Kiosk_Front_Fascia_Sign", new Vector3(0f, 2.68f, -0.848f), new Vector3(2.34f, 0.32f, 1.0f), null, Quaternion.identity);

            // Soften internal kiosk lights so the red roof trim & concrete floor don't blow out
            foreach (var light in kiosk.GetComponentsInChildren<Light>(true))
            {
                if (light == null) continue;
                light.intensity = Mathf.Min(light.intensity, 1.15f);
                light.range = Mathf.Min(light.range, 3.2f);
                light.color = new Color(1.0f, 0.96f, 0.90f);
            }

            Debug.Log($"[EastBridgeAdmin] Relocated & compacted Border_Information_Kiosk to {ElenaKioskPosition} (yaw={ElenaKioskYawDegrees}°).");
        }

        // -------------------------------------------------------------------
        // VERIFICATION SCREENSHOTS
        // -------------------------------------------------------------------

        private static void RenderVerificationShots()
        {
            Directory.CreateDirectory(OutDir);
            RenderShot(new Vector3(12.0f, 24.0f, 14.0f), new Vector3(24.0f, 2.0f, 44.0f), Path.Combine(OutDir, "01_drone_overview.png"));
            RenderShot(new Vector3(11.8f, 1.85f, 34.5f), new Vector3(17.5f, 2.6f, 44.5f), Path.Combine(OutDir, "02_street_portal_turnstiles.png"));
            RenderShot(new Vector3(16.5f, 1.75f, 33.5f), new Vector3(20.8f, 1.4f, 38.8f), Path.Combine(OutDir, "03_elena_kiosk_sw.png"));
            RenderShot(new Vector3(46.0f, 16.0f, 24.0f), new Vector3(23.0f, 2.5f, 45.0f), Path.Combine(OutDir, "04_aerial_east_angle.png"));
            Debug.Log($"[EastBridgeAdmin] Rendered 4 verification shots to {OutDir}");
        }

        private static void RenderShot(Vector3 camPos, Vector3 lookAt, string path)
        {
            var go = new GameObject("EastBridgeVerifyCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 450f;
            go.transform.position = camPos;
            go.transform.LookAt(lookAt);

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
        }

        // -------------------------------------------------------------------
        // HELPERS
        // -------------------------------------------------------------------

        private static float GetSouthQueueFloorY(float z)
        {
            float t = Mathf.Clamp01((z - 34.00f) / 20.00f);
            return 0.200f + t * 0.320f;
        }

        private static GameObject CreateBox(
            string name, Transform parent,
            float x0, float x1, float y0, float y1, float z0, float z1,
            Material mat, bool addCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(0.5f * (x0 + x1), 0.5f * (y0 + y1), 0.5f * (z0 + z1));
            go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!addCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void CreateBollard(string name, Transform parent, Vector3 basePos, Material blackMat, Material silverMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = basePos;

            var baseDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseDisc.name = "Bollard_Base";
            baseDisc.transform.SetParent(root.transform, false);
            baseDisc.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            baseDisc.transform.localScale = new Vector3(0.22f, 0.025f, 0.22f);
            baseDisc.GetComponent<MeshRenderer>().sharedMaterial = blackMat;
            Object.DestroyImmediate(baseDisc.GetComponent<Collider>());

            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "Bollard_Post";
            post.transform.SetParent(root.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.44f, 0f);
            post.transform.localScale = new Vector3(0.13f, 0.44f, 0.13f);
            post.GetComponent<MeshRenderer>().sharedMaterial = blackMat;

            var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.name = "Bollard_ReflectiveBand";
            band.transform.SetParent(root.transform, false);
            band.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            band.transform.localScale = new Vector3(0.135f, 0.05f, 0.135f);
            band.GetComponent<MeshRenderer>().sharedMaterial = silverMat;
            Object.DestroyImmediate(band.GetComponent<Collider>());
        }

        private static GameObject FindInScene(string name)
        {
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in all)
            {
                if (t != null && t.gameObject.name == name) return t.gameObject;
            }
            return null;
        }

        private static Material GetOrCreateLitMat(string path, Color color, float metallic, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh) { name = Path.GetFileNameWithoutExtension(path) };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material GetOrCreateEmissiveMat(string path, Color color, float intensity)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh) { name = Path.GetFileNameWithoutExtension(path) };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * intensity);
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
