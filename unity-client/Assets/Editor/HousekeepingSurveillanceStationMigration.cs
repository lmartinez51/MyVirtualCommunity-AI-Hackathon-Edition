using System;
using System.Reflection;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Targeted, idempotent spatial migration for Remanencia Level 0 (Revision 4.0):
    /// 1. Restores Service / Utility Room (Z=18..23.4) by removing the incorrect NorthWallInfill
    ///    so the original 1.40 m Utility <-> Linen internal doorway at Z=23.40 is open & traversable.
    /// 2. Relocates the Surveillance Station into Housekeeping Storage (X=-16..-12, Z=12..18,
    ///    new narrative identity: Hotel Surveillance Room / Sala de Vigilancia del Hotel),
    ///    centered on its longest uninterrupted west wall (interior face X = -15.8700, Z = 15.00).
    /// 3. Relocates RealityBridge_CctvPhotoFrame onto that west wall at (-15.8475, -48.50, 15.00),
    ///    yaw +90 deg so the optical screen normal faces east (+1, 0, 0) into the room.
    /// 4. Builds an enlarged 2.30 m x 0.72 m x 0.76 m open-frame industrial worktable
    ///    (Housekeeping_SurveillanceConsole at (-15.48, -49.62, 15.00), top Y = -49.24) with open
    ///    knee space, keyboard, mouse, analog control module, and the single reused Hotel_AuxDeskPhone.
    /// 5. Creates bilingual entrance sign Hotel_Sign_SurveillanceRoom ("SALA DE VIGILANCIA /
    ///    SECURITY MONITORING ROOM") above the Housekeeping Storage entrance matching the
    ///    Maintenance Area signage system.
    /// Preserves all validated optical settings (m=0.090, payload=108-B, flipHorizontalUv=0).
    /// </summary>
    public static class HousekeepingSurveillanceStationMigration
    {
        private const string ScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        private const string CctvPath = "BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame";
        private const string WorkstationPath = "BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation";
        private const string HousekeepingPath = "BackroomsLevel1_Root/Backrooms_Architecture/Hotel_NorthWing_M1/NorthWing_HousekeepingCore";
        private const string ObsoleteInfillName = "SurveillanceRoom_NorthWallInfill";
        private const string ConsoleName = "Housekeeping_SurveillanceConsole";
        private const string PhoneName = "Hotel_AuxDeskPhone";
        private const string SignName = "Hotel_Sign_SurveillanceRoom";
        private const string SignTexPath = "Assets/Textures/Environment/T_Remanencia_Sign_Surveillance.png";
        private const string SignMatPath = "Assets/Settings/Remanencia_Sign_Surveillance.mat";

        public static void ApplySurveillanceStationToBackroomsScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open scene: {ScenePath}");
            }

            GameObject housekeepingGo = GameObject.Find(HousekeepingPath);
            if (housekeepingGo == null)
            {
                throw new InvalidOperationException($"Missing Housekeeping root: {HousekeepingPath}");
            }

            // 1. Restore Service / Utility Room's original open Utility <-> Linen framed doorway (remove prior infill)
            Transform obsoleteInfillTr = housekeepingGo.transform.Find(ObsoleteInfillName);
            if (obsoleteInfillTr != null)
            {
                UnityEngine.Object.DestroyImmediate(obsoleteInfillTr.gameObject);
            }

            Material industrialMetal = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.IndustrialMetalMatPath);
            Material deckMetal = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.ElevatorDoorMetalMatPath);
            Material baseboardMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Backrooms_Baseboard.mat");
            Material indicatorRedMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Backrooms_FireExtinguisherRed.mat");
            Material indicatorAmberMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Backrooms_RadioAmberDial.mat");
            if (deckMetal == null) deckMetal = industrialMetal;
            if (baseboardMat == null) baseboardMat = industrialMetal;
            if (indicatorRedMat == null) indicatorRedMat = industrialMetal;
            if (indicatorAmberMat == null) indicatorAmberMat = industrialMetal;

            // 2. Relocate existing CCTV monitor onto Housekeeping Storage west wall (interior face X = -15.8700, Z = 15.00)
            // Bezel back is local z = -0.0225 -> root X = -15.8700 + 0.0225 = -15.8475; screen plane at X = -15.8145
            GameObject cctvGo = GameObject.Find(CctvPath);
            if (cctvGo == null)
            {
                throw new InvalidOperationException($"Missing target CCTV monitor: {CctvPath}");
            }

            cctvGo.transform.position = new Vector3(-15.8475f, -48.50f, 15.00f);
            cctvGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            cctvGo.transform.localScale = Vector3.one;

            Transform feedTr = cctvGo.transform.Find("CctvFrame_Feed");
            if (feedTr == null || feedTr.GetComponent<RemanenciaTemporalOpticalReveal>() == null)
            {
                throw new InvalidOperationException("CctvFrame_Feed or RemanenciaTemporalOpticalReveal missing.");
            }

            // 3. Relocate & enlarge Housekeeping_SurveillanceConsole as a 2.30 m x 0.72 m x 0.76 m open-frame worktable
            Transform existingConsoleTr = housekeepingGo.transform.Find(ConsoleName);
            GameObject consoleGo;
            if (existingConsoleTr != null)
            {
                consoleGo = existingConsoleTr.gameObject;
                for (int i = consoleGo.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = consoleGo.transform.GetChild(i);
                    if (!string.Equals(child.name, PhoneName, StringComparison.Ordinal))
                    {
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                    }
                }
                Collider oldRootCol = consoleGo.GetComponent<Collider>();
                if (oldRootCol != null) UnityEngine.Object.DestroyImmediate(oldRootCol);
            }
            else
            {
                consoleGo = new GameObject(ConsoleName);
                consoleGo.transform.SetParent(housekeepingGo.transform, false);
            }

            // Center: X = -15.48 (rear X=-15.84 leaving 0.03m gap to west wall X=-15.87; front X=-15.12),
            // Y = -49.62 (floor Y=-50.00 to top Y=-49.24, height 0.76m), Z = 15.00 (length 2.30m along Z = 13.85..16.15)
            consoleGo.transform.position = new Vector3(-15.48f, -49.62f, 15.00f);
            consoleGo.transform.rotation = Quaternion.identity;
            consoleGo.transform.localScale = Vector3.one;

            // Continuous tabletop with BoxCollider (top flush at Y = -49.24, underside Y = -49.29)
            CreatePrimitivePart("Worktable_TopSlab", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(0f, 0.355f, 0f), Quaternion.identity, new Vector3(0.72f, 0.05f, 2.30f),
                deckMetal, keepCollider: true);

            // Narrow rear structural apron & lower rear cross-brace (preserves open knee space in front/center)
            CreatePrimitivePart("Worktable_ApronRailRear", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(-0.31f, 0.305f, 0f), Quaternion.identity, new Vector3(0.04f, 0.05f, 2.20f),
                industrialMetal, keepCollider: false);
            CreatePrimitivePart("Worktable_RearCrossBrace", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(-0.31f, -0.26f, 0f), Quaternion.identity, new Vector3(0.035f, 0.035f, 2.16f),
                baseboardMat, keepCollider: false);

            // South & North open end-frame leg assemblies at z = +-1.09 (2.12m open knee width between +-1.06)
            BuildEndFrameLegs(consoleGo.transform, -1.09f, "S", industrialMetal, baseboardMat);
            BuildEndFrameLegs(consoleGo.transform,  1.09f, "N", industrialMetal, baseboardMat);

            // Restrained industrial keyboard & mouse centered directly in front of the optical monitor (Z = 15.00)
            CreatePrimitivePart("Worktable_Keyboard", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(0.06f, 0.392f, 0f), Quaternion.identity, new Vector3(0.16f, 0.024f, 0.44f),
                baseboardMat, keepCollider: false);
            CreatePrimitivePart("Worktable_KeyboardKeys", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(0.06f, 0.405f, 0f), Quaternion.identity, new Vector3(0.12f, 0.006f, 0.38f),
                industrialMetal, keepCollider: false);
            CreatePrimitivePart("Worktable_Mouse", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(0.06f, 0.391f, 0.31f), Quaternion.identity, new Vector3(0.11f, 0.022f, 0.065f),
                baseboardMat, keepCollider: false);

            // Restrained analog control/selector module on the north-rear right zone (leaves side room for future auxiliary monitors)
            CreatePrimitivePart("Worktable_AnalogControlUnit", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(-0.14f, 0.425f, 0.76f), Quaternion.identity, new Vector3(0.24f, 0.09f, 0.34f),
                industrialMetal, keepCollider: false);
            CreatePrimitivePart("Worktable_AnalogBezelFace", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(-0.018f, 0.428f, 0.76f), Quaternion.identity, new Vector3(0.01f, 0.065f, 0.30f),
                deckMetal, keepCollider: false);

            Quaternion dialRotEast = Quaternion.Euler(0f, 0f, 90f);
            CreatePrimitivePart("Worktable_RotaryDial_A", PrimitiveType.Cylinder, consoleGo.transform,
                new Vector3(-0.008f, 0.43f, 0.66f), dialRotEast, new Vector3(0.028f, 0.01f, 0.028f), baseboardMat, keepCollider: false);
            CreatePrimitivePart("Worktable_RotaryDial_B", PrimitiveType.Cylinder, consoleGo.transform,
                new Vector3(-0.008f, 0.43f, 0.72f), dialRotEast, new Vector3(0.028f, 0.01f, 0.028f), baseboardMat, keepCollider: false);
            CreatePrimitivePart("Worktable_Toggle_1", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(-0.009f, 0.425f, 0.79f), Quaternion.Euler(0f, 0f, -16f), new Vector3(0.012f, 0.022f, 0.01f), deckMetal, keepCollider: false);
            CreatePrimitivePart("Worktable_Toggle_2", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(-0.009f, 0.425f, 0.83f), Quaternion.Euler(0f, 0f,  16f), new Vector3(0.012f, 0.022f, 0.01f), deckMetal, keepCollider: false);
            CreatePrimitivePart("Worktable_Indicator_Power", PrimitiveType.Cylinder, consoleGo.transform,
                new Vector3(-0.010f, 0.44f, 0.87f), dialRotEast, new Vector3(0.014f, 0.006f, 0.014f), indicatorRedMat, keepCollider: false);
            CreatePrimitivePart("Worktable_Indicator_Line", PrimitiveType.Cylinder, consoleGo.transform,
                new Vector3(-0.010f, 0.412f, 0.87f), dialRotEast, new Vector3(0.014f, 0.006f, 0.014f), indicatorAmberMat, keepCollider: false);

            // Compact rear conduit & junction box toward wall
            CreatePrimitivePart("Worktable_SignalJunction", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(-0.24f, 0.41f, 0.38f), Quaternion.identity, new Vector3(0.10f, 0.06f, 0.14f),
                baseboardMat, keepCollider: false);

            // 4. Reuse the single existing Hotel_AuxDeskPhone on the south side of the tabletop (Y = -49.24)
            Transform phoneTr = consoleGo.transform.Find(PhoneName);
            if (phoneTr == null)
            {
                GameObject workstationGo = GameObject.Find(WorkstationPath);
                if (workstationGo != null) phoneTr = workstationGo.transform.Find(PhoneName);
            }
            if (phoneTr == null)
            {
                GameObject fallbackPhone = GameObject.Find(PhoneName);
                if (fallbackPhone != null) phoneTr = fallbackPhone.transform;
            }
            if (phoneTr == null)
            {
                throw new InvalidOperationException($"Could not locate existing desk telephone '{PhoneName}' in scene.");
            }

            phoneTr.SetParent(consoleGo.transform, false);
            phoneTr.localPosition = new Vector3(0.02f, 0.38f, -0.70f);
            phoneTr.localRotation = Quaternion.Euler(0f, -102f, 0f);
            phoneTr.localScale = Vector3.one;

            var auxPhoneComp = phoneTr.GetComponent<RemanenciaAuxDeskPhone>();
            if (auxPhoneComp != null) auxPhoneComp.enabled = false;

            // 5. Bilingual entrance sign above Housekeeping Storage doorway (Z=14.2..15.6, center Z=14.90)
            Material signMat = EnsureSurveillanceSignMaterial();
            Transform existingSignTr = housekeepingGo.transform.Find(SignName);
            if (existingSignTr != null)
            {
                UnityEngine.Object.DestroyImmediate(existingSignTr.gameObject);
            }
            // Exterior corridor-facing east face of StorageWallE is at X = -11.89; mount flush at X = -11.878, Y = -47.50, Z = 14.90
            CreatePrimitivePart(SignName, PrimitiveType.Cube, housekeepingGo.transform,
                new Vector3(-11.878f, -47.50f, 14.90f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.44f, 0.24f, 0.020f),
                signMat, keepCollider: false);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            if (!saved)
            {
                throw new InvalidOperationException($"Failed to save scene: {ScenePath}");
            }

            Debug.Log(
                $"[HousekeepingSurveillanceStationMigration] Applied Revision 4.0 (Housekeeping Storage -> Hotel Surveillance Room). " +
                $"CCTV={cctvGo.transform.position}, Worktable={consoleGo.transform.position}, Phone={phoneTr.position}");
        }

        private static Material EnsureSurveillanceSignMaterial()
        {
            Type builderType = typeof(BackroomsLevel1Builder);
            MethodInfo ensureTex = builderType.GetMethod("EnsureArchitecturalSignTexture", BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo cfgImp = builderType.GetMethod("ConfigureSignTextureImporter", BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo createMat = builderType.GetMethod("CreateTexturedMat", BindingFlags.Static | BindingFlags.NonPublic);

            if (ensureTex != null && cfgImp != null && createMat != null)
            {
                string texPath = (string)ensureTex.Invoke(null, new object[]
                {
                    SignTexPath, 512, 112,
                    "SALA DE VIGILANCIA",
                    "SECURITY MONITORING ROOM",
                    false, true, false
                });
                AssetDatabase.Refresh();
                cfgImp.Invoke(null, new object[] { texPath });
                return (Material)createMat.Invoke(null, new object[] { SignMatPath, texPath, Color.white, 0.24f, Vector2.one });
            }

            return AssetDatabase.LoadAssetAtPath<Material>(SignMatPath)
                ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Remanencia_Sign_Maintenance.mat");
        }

        private static void BuildEndFrameLegs(Transform parent, float zOffset, string suffix, Material legMat, Material braceMat)
        {
            CreatePrimitivePart($"Worktable_Leg{suffix}West", PrimitiveType.Cube, parent,
                new Vector3(-0.31f, -0.025f, zOffset), Quaternion.identity, new Vector3(0.045f, 0.71f, 0.045f), legMat, keepCollider: false);
            CreatePrimitivePart($"Worktable_Leg{suffix}East", PrimitiveType.Cube, parent,
                new Vector3( 0.31f, -0.025f, zOffset), Quaternion.identity, new Vector3(0.045f, 0.71f, 0.045f), legMat, keepCollider: false);
            CreatePrimitivePart($"Worktable_SideTieTop{suffix}", PrimitiveType.Cube, parent,
                new Vector3(0f, 0.305f, zOffset), Quaternion.identity, new Vector3(0.665f, 0.04f, 0.045f), braceMat, keepCollider: false);
            CreatePrimitivePart($"Worktable_SideTieBot{suffix}", PrimitiveType.Cube, parent,
                new Vector3(0f, -0.36f, zOffset), Quaternion.identity, new Vector3(0.665f, 0.04f, 0.045f), braceMat, keepCollider: false);

            GameObject colGo = new GameObject($"Worktable_EndFrame{suffix}_Collider");
            colGo.transform.SetParent(parent, false);
            colGo.transform.localPosition = new Vector3(0f, -0.025f, zOffset);
            BoxCollider bc = colGo.AddComponent<BoxCollider>();
            bc.center = Vector3.zero;
            bc.size = new Vector3(0.68f, 0.71f, 0.06f);
            bc.isTrigger = false;
        }

        private static void CreatePrimitivePart(
            string name,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material mat,
            bool keepCollider)
        {
            GameObject part = GameObject.CreatePrimitive(primitiveType);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localRotation = localRot;
            part.transform.localScale = localScale;

            Collider col = part.GetComponent<Collider>();
            if (!keepCollider && col != null)
            {
                UnityEngine.Object.DestroyImmediate(col);
            }

            MeshRenderer mr = part.GetComponent<MeshRenderer>();
            if (mr != null && mat != null)
            {
                mr.sharedMaterial = mat;
            }
        }
    }
}
