using System;
using System.IO;
using System.Reflection;
using MyVirtualCommunity.Client.Remanencia;
using MyVirtualCommunity.Client.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Targeted, idempotent spatial & visual migration for Remanencia Level 0 (Revision 4.0 + Visual Polish):
    /// 1. Restores Service / Utility Room (Z=18..23.4) by removing the incorrect NorthWallInfill.
    /// 2. Keeps RealityBridge_CctvPhotoFrame on the Housekeeping Storage west wall (-15.8475, -48.50, 15.00),
    ///    preserving all validated ORE-03 optical settings without modifying CctvFrame_Feed.
    /// 3. Builds an upgraded 1990s-styled Housekeeping_SurveillanceConsole (2.30 m x 0.72 m x 0.76 m open-frame
    ///    worktable, top flush at Y = -49.24):
    ///    - Detailed 1990s business/hotel desk telephone (Hotel_AuxDeskPhone, enabled = true) with handset,
    ///      coiled spiral cord, monochrome LCD, 12-key tactile keypad, directory strip, and 3 lower illuminated
    ///      narrative-ready buttons (SPEAKER / MSG / CALL) wired to RemanenciaAuxDeskPhone.
    ///    - Upgraded 90s mechanical keyboard with status LED, mousepad & sculpted 2-button ball mouse,
    ///      4-channel analog CCTV switcher with rotary dials/toggles/LEDs, metal BNC junction box,
    ///      security logbook with pen, and matte ceramic coffee mug.
    /// 4. Under-desk electrical infrastructure & 3D procedural cables (all non-colliding):
    ///    - Duplex wall outlet and modular RJ11 phone jack on the west wall under the desk.
    ///    - 6-outlet floor power strip with glowing red rocker switch and green PROTECTED LED.
    ///    - Procedural Catmull-Rom tube cables routing power/coax/RJ11/peripherals cleanly behind the desk.
    /// 5. Syncs the 106-B plaque texture, room ledger texture, and Hotel_Evidence_RoomRegistrationRecord lore.
    /// Preserves the exact 18-light budget (zero added Unity Light components; emissive URP Lit materials only).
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

        private const string MatDir = "Assets/Settings/Surveillance";
        private const string MeshDir = "Assets/Meshes/Remanencia/Surveillance";
        private const string TexDir = "Assets/Textures/Environment";

        private const string PhoneLcdTexPath = TexDir + "/T_Remanencia_90sPhone_LCD.png";
        private const string PhoneLabelsTexPath = TexDir + "/T_Remanencia_90sPhone_Labels.png";
        private const string PhoneDirectoryTexPath = TexDir + "/T_Remanencia_90sPhone_Directory.png";
        private const string LogbookTexPath = TexDir + "/T_Remanencia_90sDesk_LogbookPage.png";
        private const string SwitcherFaceTexPath = TexDir + "/T_Remanencia_90sSwitcher_Labels.png";
        private const string KeyboardKeysTexPath = TexDir + "/T_Remanencia_90sKeyboard_Keys.png";
        private const string PhoneKeypadTexPath = TexDir + "/T_Remanencia_90sPhone_Keypad.png";
        private const string Cam03RecepcionTexPath = TexDir + "/Surveillance/T_Remanencia_Cctv_Cam03_Recepcion.jpg";
        private const string Cam03FallB1TexPath = TexDir + "/Surveillance/T_Remanencia_Cctv_Cam03_FallB1.jpg";
        private const string Cam03FallB2TexPath = TexDir + "/Surveillance/T_Remanencia_Cctv_Cam03_FallB2.jpg";
        private const string Cam03FallenCTexPath = TexDir + "/Surveillance/T_Remanencia_Cctv_Cam03_FallenC.jpg";
        private const string Cam03TubeMaskTexPath = TexDir + "/Surveillance/T_Remanencia_Cctv_Cam03_TubeMask.png";
        private const string ReceptionEntranceVestibulePath = "BackroomsLevel1_Root/Backrooms_Architecture/Hotel_Root/Hotel_Entrance_Vestibule";
        private const string ReceptionStepLadderPath = "BackroomsLevel1_Root/Backrooms_OrdinaryLiminalProps/BackroomsProp_StepLadder";
        private const string ExternalFilesDir = @"C:\Users\leolm\Desktop\Proyectos_AI\files";

        private const float TabletopTopY = 0.38f;   // World Y = -49.24
        private const float FloorLocalY = -0.38f;   // World Y = -50.00
        private const float WestWallLocalX = -0.39f; // World X = -15.87

        [MenuItem("MyVirtualCommunity/Remanencia/Apply Surveillance Desk & 106-B Visual Polish")]
        public static void ApplySurveillanceStationToBackroomsScene()
        {
            Directory.CreateDirectory(GetFullPath(MatDir));
            Directory.CreateDirectory(GetFullPath(MeshDir));
            Directory.CreateDirectory(GetFullPath(TexDir));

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

            // Create / load shared URP Lit materials & procedural textures
            SurveillancePalette pal = CreateOrLoadPalette();

            // 2. Keep existing CCTV monitor on Housekeeping Storage west wall (interior face X = -15.8700, Z = 15.00)
            //    without altering CctvFrame_Feed ORE-03 settings.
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

            // 3. Relocate & rebuild Housekeeping_SurveillanceConsole (2.30 m x 0.72 m x 0.76 m open-frame worktable)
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

            consoleGo.transform.position = new Vector3(-15.48f, -49.62f, 15.00f);
            consoleGo.transform.rotation = Quaternion.identity;
            consoleGo.transform.localScale = Vector3.one;

            // Continuous tabletop with BoxCollider (top flush at Y = -49.24, underside Y = -49.29)
            CreatePrimitivePart("Worktable_TopSlab", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(0f, 0.355f, 0f), Quaternion.identity, new Vector3(0.72f, 0.05f, 2.30f),
                pal.DeckMetal, keepCollider: true);

            // Narrow rear structural apron & lower rear cross-brace (preserves open knee space in front/center)
            CreatePrimitivePart("Worktable_ApronRailRear", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(-0.31f, 0.305f, 0f), Quaternion.identity, new Vector3(0.04f, 0.05f, 2.20f),
                pal.IndustrialMetal, keepCollider: false);
            CreatePrimitivePart("Worktable_RearCrossBrace", PrimitiveType.Cube, consoleGo.transform,
                new Vector3(-0.31f, -0.26f, 0f), Quaternion.identity, new Vector3(0.035f, 0.035f, 2.16f),
                pal.BaseboardMat, keepCollider: false);

            // South & North open end-frame leg assemblies at z = +-1.09 (2.12m open knee width between +-1.06)
            BuildEndFrameLegs(consoleGo.transform, -1.09f, "S", pal.IndustrialMetal, pal.BaseboardMat);
            BuildEndFrameLegs(consoleGo.transform,  1.09f, "N", pal.IndustrialMetal, pal.BaseboardMat);

            // Upgraded 1990s surveillance desk items (all keepCollider: false)
            BuildKeyboard90s(consoleGo.transform, new Vector3(0.09f, TabletopTopY, 0.00f), pal);
            BuildMouseAndPad90s(consoleGo.transform, new Vector3(0.10f, TabletopTopY, 0.33f), pal);
            BuildAnalogSwitcher90s(consoleGo.transform, new Vector3(-0.14f, TabletopTopY, 0.76f), pal);
            BuildSignalJunctionBox(consoleGo.transform, new Vector3(-0.24f, TabletopTopY, 0.38f), pal);
            BuildSecurityLogbookAndPen(consoleGo.transform, new Vector3(0.05f, TabletopTopY, -0.39f), pal);
            BuildCoffeeMug(consoleGo.transform, new Vector3(0.18f, TabletopTopY, 0.57f), pal);

            // 4. Reuse & visually upgrade the single existing Hotel_AuxDeskPhone on the south side of the tabletop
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
            phoneTr.localPosition = new Vector3(0.02f, TabletopTopY, -0.70f);
            phoneTr.localRotation = Quaternion.Euler(0f, -102f, 0f);
            phoneTr.localScale = Vector3.one;

            Rebuild90sDeskPhoneVisuals(phoneTr, pal);

            // 4B. Side wall surveillance monitors (flanking untouched center RealityBridge_CctvPhotoFrame)
            BuildAuxWallMonitors(consoleGo.transform, pal);

            // 4C. Ensure RemanenciaReceptionLadderController on Reception stepladder (stays standing in scene asset!)
            //     and build the physical 1990s CAM 03 security camera prop mounted in Reception.
            WireReceptionLadderController();
            BuildReceptionCam03Prop(pal);

            // 5. Under-desk electrical infrastructure & 3D procedural cables (all non-colliding)
            BuildElectricalAndCables(consoleGo.transform, phoneTr, pal);

            // 6. Bilingual entrance sign above Housekeeping Storage doorway (Z=14.2..15.6, center Z=14.90)
            Material signMat = EnsureSurveillanceSignMaterial();
            Transform existingSignTr = housekeepingGo.transform.Find(SignName);
            if (existingSignTr != null)
            {
                UnityEngine.Object.DestroyImmediate(existingSignTr.gameObject);
            }
            CreatePrimitivePart(SignName, PrimitiveType.Cube, housekeepingGo.transform,
                new Vector3(-11.878f, -47.50f, 14.90f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.44f, 0.24f, 0.020f),
                signMat, keepCollider: false);

            // 7. Sync 106-B plaque texture, room ledger texture, and Hotel_Evidence_RoomRegistrationRecord lore
            Sync106BAssetsAndSceneLore();

            // 8. Upgrade Room 106-B "Threshold of Trust" exit portal to real Av. Benito Juárez view
            ApplyJuarezPortalUpgradeInOpenScene();

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            if (!saved)
            {
                throw new InvalidOperationException($"Failed to save scene: {ScenePath}");
            }
            AssetDatabase.SaveAssets();

            int lightCount = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Debug.Log(
                $"[HousekeepingSurveillanceStationMigration] Applied 90s surveillance desk polish, electrical/cables & 106-B sync. " +
                $"CCTV={cctvGo.transform.position}, Worktable={consoleGo.transform.position}, Phone={phoneTr.position}, Lights={lightCount}");
        }

        // =========================================================================
        // 1990s BUSINESS / HOTEL DESK TELEPHONE (Hotel_AuxDeskPhone)
        // Orientation: local -Z faces player (front), +Z rear, -X left (handset), +X right (keypad/LCD)
        // =========================================================================
        private static void Rebuild90sDeskPhoneVisuals(Transform phoneRoot, SurveillancePalette pal)
        {
            for (int i = phoneRoot.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(phoneRoot.GetChild(i).gameObject);
            }

            // Rubber feet (sit flush on y = 0)
            Vector3[] footOffsets =
            {
                new Vector3(-0.095f, 0.003f, -0.095f),
                new Vector3( 0.095f, 0.003f, -0.095f),
                new Vector3(-0.095f, 0.003f,  0.095f),
                new Vector3( 0.095f, 0.003f,  0.095f)
            };
            for (int i = 0; i < footOffsets.Length; i++)
            {
                CreatePrimitivePart($"AuxPhone_Foot_{i}", PrimitiveType.Cylinder, phoneRoot,
                    footOffsets[i], Quaternion.identity, new Vector3(0.020f, 0.003f, 0.020f),
                    pal.DarkPlastic, keepCollider: false);
            }

            // Solid molded warm-beige 1990s lower chassis (no open gap between base and slope)
            CreatePrimitivePart("AuxPhone_LowerBase", PrimitiveType.Cube, phoneRoot,
                new Vector3(0f, 0.024f, 0.002f), Quaternion.identity, new Vector3(0.236f, 0.038f, 0.226f),
                pal.PhoneBeige, keepCollider: false);

            // Subtle dark seam groove wrapping the front/sides
            CreatePrimitivePart("AuxPhone_BaseSeam", PrimitiveType.Cube, phoneRoot,
                new Vector3(0f, 0.0135f, 0.002f), Quaternion.identity, new Vector3(0.239f, 0.0028f, 0.229f),
                pal.PhoneCharcoal, keepCollider: false);

            // Elevated rear wedge backing (LOW enough on right half so LCD is fully exposed!)
            CreatePrimitivePart("AuxPhone_RearRiserFull", PrimitiveType.Cube, phoneRoot,
                new Vector3(0f, 0.050f, 0.068f), Quaternion.identity, new Vector3(0.234f, 0.044f, 0.092f),
                pal.PhoneBeige, keepCollider: false);

            // Elevated handset cradle shoulder ONLY on the left half (-X)
            CreatePrimitivePart("AuxPhone_CradleRiserL", PrimitiveType.Cube, phoneRoot,
                new Vector3(-0.074f, 0.057f, 0.012f), Quaternion.identity, new Vector3(0.082f, 0.036f, 0.204f),
                pal.PhoneBeige, keepCollider: false);

            // Sloped control deck on the RIGHT half (+X), tilted cleanly toward the player (-Z)
            Transform deck = new GameObject("AuxPhone_SlopedDeck").transform;
            deck.SetParent(phoneRoot, false);
            deck.localPosition = new Vector3(0.040f, 0.055f, -0.004f);
            deck.localRotation = Quaternion.Euler(-16f, 0f, 0f); // negative X tilts +Y normal toward -Z (player)!

            // Solid deck housing tilted seamlessly into lower base
            CreatePrimitivePart("AuxPhone_SlopedFace", PrimitiveType.Cube, deck,
                new Vector3(0f, -0.010f, 0f), Quaternion.identity, new Vector3(0.146f, 0.036f, 0.204f),
                pal.PhoneBeige, keepCollider: false);

            // Top recessed dark bezel + monochrome 90s LCD screen (clearly visible on top third of slope!)
            CreatePrimitivePart("AuxPhone_LcdBezel", PrimitiveType.Cube, deck,
                new Vector3(0f, 0.0105f, 0.068f), Quaternion.identity, new Vector3(0.128f, 0.006f, 0.048f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("AuxPhone_LcdScreen", PrimitiveType.Quad, deck,
                new Vector3(0f, 0.0142f, 0.068f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.114f, 0.036f, 1f),
                pal.PhoneLcd, keepCollider: false);

            // Middle-left 12-key tactile keypad with recessed dark bezel & printed digit legends
            CreatePrimitivePart("AuxPhone_KeypadWell", PrimitiveType.Cube, deck,
                new Vector3(-0.031f, 0.0108f, -0.002f), Quaternion.identity, new Vector3(0.068f, 0.006f, 0.078f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("AuxPhone_KeypadLabels", PrimitiveType.Quad, deck,
                new Vector3(-0.031f, 0.0142f, -0.002f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.062f, 0.072f, 1f),
                pal.PhoneKeypadFace, keepCollider: false);

            // Subtle physical keycap bases slightly below the crisp digit plate for silhouette depth
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    float kx = -0.031f + (col - 1) * 0.0195f;
                    float kz = -0.002f + (1.5f - row) * 0.0175f;
                    CreatePrimitivePart($"AuxPhone_Key_{row}_{col}", PrimitiveType.Cube, deck,
                        new Vector3(kx, 0.0110f, kz), Quaternion.identity, new Vector3(0.0140f, 0.0040f, 0.0110f),
                        pal.PhoneKeycap, keepCollider: false);
                }
            }

            // Middle-right hotel extension paper directory strip + 4 small quick-dial function keys
            CreatePrimitivePart("AuxPhone_DirectoryFrame", PrimitiveType.Cube, deck,
                new Vector3(0.042f, 0.0098f, -0.002f), Quaternion.identity, new Vector3(0.050f, 0.004f, 0.078f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("AuxPhone_DirectoryStrip", PrimitiveType.Quad, deck,
                new Vector3(0.042f, 0.0126f, -0.002f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.042f, 0.070f, 1f),
                pal.PhoneDirectory, keepCollider: false);

            for (int i = 0; i < 4; i++)
            {
                float fz = -0.002f + (1.5f - i) * 0.0175f;
                CreatePrimitivePart($"AuxPhone_FuncKey_{i}", PrimitiveType.Cube, deck,
                    new Vector3(0.012f, 0.0138f, fz), Quaternion.identity, new Vector3(0.0075f, 0.0055f, 0.0095f),
                    pal.PhoneCharcoal, keepCollider: false);
            }

            // Lower front illuminated narrative-ready button strip: SPKR (left) | MSG (center) | CALL (right)
            CreatePrimitivePart("AuxPhone_LowerBtnStrip", PrimitiveType.Cube, deck,
                new Vector3(0f, 0.0102f, -0.072f), Quaternion.identity, new Vector3(0.132f, 0.005f, 0.040f),
                pal.PhoneCharcoal, keepCollider: false);

            // Printed button legends strip cleanly visible above the three illuminated lenses
            CreatePrimitivePart("AuxPhone_LowerBtnLegends", PrimitiveType.Quad, deck,
                new Vector3(0f, 0.0134f, -0.059f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.124f, 0.013f, 1f),
                pal.PhoneLabels, keepCollider: false);

            Renderer speakerLed = BuildIlluminatedPhoneButton(deck, "PhoneBtn_Speaker", new Vector3(-0.040f, 0.0136f, -0.077f), pal.PhoneKeycap, pal.LedSpeaker);
            Renderer messageLed = BuildIlluminatedPhoneButton(deck, "PhoneBtn_Message", new Vector3( 0.000f, 0.0136f, -0.077f), pal.PhoneKeycap, pal.LedMessage);
            Renderer callLed    = BuildIlluminatedPhoneButton(deck, "PhoneBtn_Call",    new Vector3( 0.040f, 0.0136f, -0.077f), pal.PhoneKeycap, pal.LedCall);

            // Left-side cradle well, fork rails & twin hookswitch plungers
            CreatePrimitivePart("AuxPhone_CradleWell", PrimitiveType.Cube, phoneRoot,
                new Vector3(-0.074f, 0.074f, 0.012f), Quaternion.identity, new Vector3(0.066f, 0.008f, 0.194f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("AuxPhone_CradleForkFront", PrimitiveType.Cube, phoneRoot,
                new Vector3(-0.074f, 0.083f, -0.070f), Quaternion.identity, new Vector3(0.064f, 0.018f, 0.016f),
                pal.PhoneBeige, keepCollider: false);
            CreatePrimitivePart("AuxPhone_CradleForkRear", PrimitiveType.Cube, phoneRoot,
                new Vector3(-0.074f, 0.089f, 0.092f), Quaternion.identity, new Vector3(0.064f, 0.024f, 0.016f),
                pal.PhoneBeige, keepCollider: false);
            CreatePrimitivePart("AuxPhone_HookPlungerL", PrimitiveType.Cube, phoneRoot,
                new Vector3(-0.086f, 0.081f, 0.014f), Quaternion.identity, new Vector3(0.010f, 0.009f, 0.014f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart("AuxPhone_HookPlungerR", PrimitiveType.Cube, phoneRoot,
                new Vector3(-0.062f, 0.081f, 0.014f), Quaternion.identity, new Vector3(0.010f, 0.009f, 0.014f),
                pal.DarkPlastic, keepCollider: false);

            // Classic sculpted 90s handset seated firmly in the cradle
            CreatePrimitivePart("AuxPhone_HandsetGrip", PrimitiveType.Cube, phoneRoot,
                new Vector3(-0.074f, 0.109f, 0.010f), Quaternion.Euler(2.0f, 0f, 0f), new Vector3(0.042f, 0.022f, 0.148f),
                pal.PhoneBeige, keepCollider: false);
            CreatePrimitivePart("AuxPhone_HandsetEarCup", PrimitiveType.Cube, phoneRoot,
                new Vector3(-0.074f, 0.098f, 0.072f), Quaternion.Euler(2.0f, 0f, 0f), new Vector3(0.056f, 0.030f, 0.052f),
                pal.PhoneBeige, keepCollider: false);
            CreatePrimitivePart("AuxPhone_HandsetEarGrille", PrimitiveType.Cylinder, phoneRoot,
                new Vector3(-0.074f, 0.082f, 0.072f), Quaternion.identity, new Vector3(0.036f, 0.002f, 0.036f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart("AuxPhone_HandsetMicCup", PrimitiveType.Cube, phoneRoot,
                new Vector3(-0.074f, 0.095f, -0.056f), Quaternion.Euler(2.0f, 0f, 0f), new Vector3(0.054f, 0.028f, 0.048f),
                pal.PhoneBeige, keepCollider: false);
            CreatePrimitivePart("AuxPhone_HandsetMicGrille", PrimitiveType.Cylinder, phoneRoot,
                new Vector3(-0.074f, 0.080f, -0.056f), Quaternion.identity, new Vector3(0.032f, 0.002f, 0.032f),
                pal.DarkPlastic, keepCollider: false);

            // Subtle rear modular jack recess (where wall RJ11 & power adapter cords connect)
            CreatePrimitivePart("AuxPhone_RearPortBlock", PrimitiveType.Cube, phoneRoot,
                new Vector3(0.020f, 0.022f, 0.114f), Quaternion.identity, new Vector3(0.060f, 0.022f, 0.010f),
                pal.PhoneCharcoal, keepCollider: false);

            // Helical 90s coiled handset cord looping visibly along the left side of the phone
            Mesh coilMesh = CreateOrUpdateCoiledCordMeshAsset(
                $"{MeshDir}/Mesh_AuxPhone_CoiledCord.asset",
                new Vector3(-0.118f, 0.024f, -0.035f),
                new Vector3(-0.098f, 0.082f, -0.088f),
                sag: 0.022f,
                coilRadius: 0.0090f,
                wireRadius: 0.0025f,
                coils: 18);
            CreateMeshPart("AuxPhone_CoiledCord", phoneRoot, coilMesh, pal.DarkPlastic);

            // Also offset coiled cord slightly left & forward so the iconic spiral sits completely clear of the bezel
            Transform coilTr = phoneRoot.Find("AuxPhone_CoiledCord");
            if (coilTr != null) coilTr.localPosition = new Vector3(-0.024f, 0f, -0.010f);

            // Keep RemanenciaAuxDeskPhone ENABLED so Start() auto-bootstraps HotelNarrativeCoordinator on load!
            var auxPhoneComp = phoneRoot.GetComponent<RemanenciaAuxDeskPhone>();
            if (auxPhoneComp != null)
            {
                auxPhoneComp.enabled = true;
                var so = new SerializedObject(auxPhoneComp);
                so.FindProperty("speakerLedRenderer").objectReferenceValue = speakerLed;
                so.FindProperty("messageLedRenderer").objectReferenceValue = messageLed;
                so.FindProperty("callLedRenderer").objectReferenceValue = callLed;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(auxPhoneComp);
            }
        }

        private static Renderer BuildIlluminatedPhoneButton(
            Transform parent, string baseName, Vector3 localPos, Material capMat, Material ledMat)
        {
            GameObject btn = new GameObject(baseName);
            btn.transform.SetParent(parent, false);
            btn.transform.localPosition = localPos;
            btn.transform.localRotation = Quaternion.identity;

            // Button housing/cap
            CreatePrimitivePart($"{baseName}_Cap", PrimitiveType.Cube, btn.transform,
                Vector3.zero, Quaternion.identity, new Vector3(0.030f, 0.0085f, 0.0155f),
                capMat, keepCollider: false);

            // Illuminated lens bar recessed along the top-front face of the button
            GameObject led = CreatePrimitivePart($"{baseName}_Led", PrimitiveType.Cube, btn.transform,
                new Vector3(0f, 0.0046f, 0.001f), Quaternion.identity, new Vector3(0.022f, 0.0024f, 0.0075f),
                ledMat, keepCollider: false);

            return led.GetComponent<MeshRenderer>();
        }

        // =========================================================================
        // UPGRADED 1990s SURVEILLANCE DESK ITEMS
        // =========================================================================
        private static void BuildKeyboard90s(Transform parent, Vector3 localBasePos, SurveillancePalette pal)
        {
            GameObject root = new GameObject("Worktable_Keyboard");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localBasePos;
            root.transform.localRotation = Quaternion.Euler(0f, 0f, -4.5f); // slightly raised rear (-X) toward west wall

            // Classic wide beige AT/PS2 chassis
            CreatePrimitivePart("Keyboard_Chassis", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.013f, 0f), Quaternion.identity, new Vector3(0.185f, 0.026f, 0.455f),
                pal.KeyboardBeige, keepCollider: false);
            // Dark keywell plate
            CreatePrimitivePart("Keyboard_Keywell", PrimitiveType.Cube, root.transform,
                new Vector3(0.005f, 0.0265f, 0f), Quaternion.identity, new Vector3(0.155f, 0.003f, 0.425f),
                pal.PhoneCharcoal, keepCollider: false);
            // Textured crisp keycap grid across the entire mechanical keywell (real 1990s Model-M look!)
            CreatePrimitivePart("Keyboard_KeysOverlay", PrimitiveType.Quad, root.transform,
                new Vector3(0.005f, 0.0305f, 0f), Quaternion.Euler(90f, -90f, 0f), new Vector3(0.422f, 0.150f, 1f),
                pal.KeyboardKeys, keepCollider: false);
            // Raised tactile spacebar ridge
            CreatePrimitivePart("Keyboard_Spacebar", PrimitiveType.Cube, root.transform,
                new Vector3(0.064f, 0.0320f, -0.085f), Quaternion.identity, new Vector3(0.016f, 0.007f, 0.112f),
                pal.KeyboardBeige, keepCollider: false);
            // Top-right Num/Caps/Scroll lock LED panel
            CreatePrimitivePart("Keyboard_LedPanel", PrimitiveType.Cube, root.transform,
                new Vector3(-0.056f, 0.0322f, 0.168f), Quaternion.identity, new Vector3(0.018f, 0.004f, 0.068f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("Keyboard_Led_NumLock", PrimitiveType.Cube, root.transform,
                new Vector3(-0.056f, 0.0348f, 0.152f), Quaternion.identity, new Vector3(0.006f, 0.002f, 0.006f),
                pal.GreenLedEmissive, keepCollider: false);
        }

        private static void BuildMouseAndPad90s(Transform parent, Vector3 localBasePos, SurveillancePalette pal)
        {
            CreatePrimitivePart("Worktable_Mousepad", PrimitiveType.Cube, parent,
                localBasePos + new Vector3(0f, 0.0025f, 0f), Quaternion.identity, new Vector3(0.22f, 0.005f, 0.19f),
                pal.Mousepad, keepCollider: false);

            GameObject mouse = new GameObject("Worktable_Mouse");
            mouse.transform.SetParent(parent, false);
            mouse.transform.localPosition = localBasePos + new Vector3(0.005f, 0.005f, 0.008f);
            mouse.transform.localRotation = Quaternion.Euler(0f, -6f, 0f);

            CreatePrimitivePart("Mouse_Body", PrimitiveType.Cube, mouse.transform,
                new Vector3(0f, 0.013f, 0f), Quaternion.identity, new Vector3(0.108f, 0.024f, 0.064f),
                pal.PhoneBeige, keepCollider: false);
            CreatePrimitivePart("Mouse_Dome", PrimitiveType.Sphere, mouse.transform,
                new Vector3(0.006f, 0.016f, 0f), Quaternion.identity, new Vector3(0.102f, 0.030f, 0.062f),
                pal.PhoneBeige, keepCollider: false);
            // Classic 2-button seam (no scroll wheel)
            CreatePrimitivePart("Mouse_ButtonSeam", PrimitiveType.Cube, mouse.transform,
                new Vector3(-0.030f, 0.027f, 0f), Quaternion.identity, new Vector3(0.036f, 0.003f, 0.003f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("Mouse_FrontSplit", PrimitiveType.Cube, mouse.transform,
                new Vector3(-0.011f, 0.025f, 0f), Quaternion.identity, new Vector3(0.003f, 0.004f, 0.056f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("Mouse_StrainRelief", PrimitiveType.Cylinder, mouse.transform,
                new Vector3(-0.056f, 0.008f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.007f, 0.008f, 0.007f),
                pal.DarkPlastic, keepCollider: false);
        }

        private static void BuildAnalogSwitcher90s(Transform parent, Vector3 localBasePos, SurveillancePalette pal)
        {
            GameObject unit = new GameObject("Worktable_AnalogControlUnit");
            unit.transform.SetParent(parent, false);
            unit.transform.localPosition = localBasePos;
            unit.transform.localRotation = Quaternion.identity;

            // Rubber feet
            Vector3[] feet =
            {
                new Vector3(-0.10f, 0.004f, -0.15f),
                new Vector3( 0.10f, 0.004f, -0.15f),
                new Vector3(-0.10f, 0.004f,  0.15f),
                new Vector3( 0.10f, 0.004f,  0.15f)
            };
            for (int i = 0; i < feet.Length; i++)
            {
                CreatePrimitivePart($"Switcher_Foot_{i}", PrimitiveType.Cylinder, unit.transform,
                    feet[i], Quaternion.identity, new Vector3(0.022f, 0.004f, 0.022f), pal.DarkPlastic, keepCollider: false);
            }

            // Matte steel housing & top ventilation louvers
            CreatePrimitivePart("Switcher_Chassis", PrimitiveType.Cube, unit.transform,
                new Vector3(0f, 0.053f, 0f), Quaternion.identity, new Vector3(0.24f, 0.090f, 0.34f),
                pal.IndustrialMetal, keepCollider: false);
            for (int i = 0; i < 4; i++)
            {
                CreatePrimitivePart($"Switcher_Vent_{i}", PrimitiveType.Cube, unit.transform,
                    new Vector3(-0.045f + i * 0.028f, 0.099f, 0f), Quaternion.identity, new Vector3(0.009f, 0.002f, 0.24f),
                    pal.DarkPlastic, keepCollider: false);
            }

            // Recessed front faceplate facing east (+X) toward player
            CreatePrimitivePart("Worktable_AnalogBezelFace", PrimitiveType.Cube, unit.transform,
                new Vector3(0.122f, 0.054f, 0f), Quaternion.identity, new Vector3(0.010f, 0.074f, 0.312f),
                pal.DeckMetal, keepCollider: false);

            // Printed 4-channel label strip (lifted proud of faceplate for crisp readability)
            CreatePrimitivePart("Switcher_Labels", PrimitiveType.Quad, unit.transform,
                new Vector3(0.1295f, 0.076f, -0.02f), Quaternion.Euler(0f, 90f, 0f), new Vector3(0.24f, 0.022f, 1f),
                pal.SwitcherFace, keepCollider: false);

            // 4 channel pushbuttons (CH1..CH4), CH2 subtly amber-lit
            for (int ch = 0; ch < 4; ch++)
            {
                float cz = -0.115f + ch * 0.036f;
                Material capMat = (ch == 1) ? pal.IndicatorAmber : pal.PhoneKeycap;
                CreatePrimitivePart($"Switcher_CHBtn_{ch + 1}", PrimitiveType.Cube, unit.transform,
                    new Vector3(0.130f, 0.042f, cz), Quaternion.identity, new Vector3(0.012f, 0.016f, 0.024f),
                    capMat, keepCollider: false);
            }

            Quaternion dialRotEast = Quaternion.Euler(0f, 0f, 90f);
            CreatePrimitivePart("Worktable_RotaryDial_A", PrimitiveType.Cylinder, unit.transform,
                new Vector3(0.132f, 0.046f, 0.042f), dialRotEast, new Vector3(0.028f, 0.010f, 0.028f), pal.BaseboardMat, keepCollider: false);
            CreatePrimitivePart("Worktable_RotaryDial_B", PrimitiveType.Cylinder, unit.transform,
                new Vector3(0.132f, 0.046f, 0.088f), dialRotEast, new Vector3(0.028f, 0.010f, 0.028f), pal.BaseboardMat, keepCollider: false);
            CreatePrimitivePart("Worktable_Toggle_1", PrimitiveType.Cube, unit.transform,
                new Vector3(0.131f, 0.044f, 0.120f), Quaternion.Euler(0f, 0f, -16f), new Vector3(0.012f, 0.022f, 0.008f), pal.DeckMetal, keepCollider: false);
            CreatePrimitivePart("Worktable_Indicator_Power", PrimitiveType.Cylinder, unit.transform,
                new Vector3(0.128f, 0.068f, 0.132f), dialRotEast, new Vector3(0.012f, 0.005f, 0.012f), pal.RedSwitchEmissive, keepCollider: false);
            CreatePrimitivePart("Worktable_Indicator_Line", PrimitiveType.Cylinder, unit.transform,
                new Vector3(0.128f, 0.036f, 0.132f), dialRotEast, new Vector3(0.012f, 0.005f, 0.012f), pal.IndicatorAmber, keepCollider: false);

            // Rear BNC jack & IEC power socket
            CreatePrimitivePart("Switcher_RearBnc", PrimitiveType.Cylinder, unit.transform,
                new Vector3(-0.125f, 0.040f, -0.09f), dialRotEast, new Vector3(0.014f, 0.010f, 0.014f), pal.BrassBnc, keepCollider: false);
            CreatePrimitivePart("Switcher_RearPowerPlug", PrimitiveType.Cube, unit.transform,
                new Vector3(-0.127f, 0.036f, 0.07f), Quaternion.identity, new Vector3(0.022f, 0.018f, 0.024f), pal.DarkPlastic, keepCollider: false);
        }

        private static void BuildSignalJunctionBox(Transform parent, Vector3 localBasePos, SurveillancePalette pal)
        {
            GameObject box = new GameObject("Worktable_SignalJunction");
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localBasePos;

            CreatePrimitivePart("Junction_Body", PrimitiveType.Cube, box.transform,
                new Vector3(0f, 0.028f, 0f), Quaternion.identity, new Vector3(0.10f, 0.056f, 0.14f),
                pal.BaseboardMat, keepCollider: false);
            CreatePrimitivePart("Junction_Lid", PrimitiveType.Cube, box.transform,
                new Vector3(0f, 0.058f, 0f), Quaternion.identity, new Vector3(0.106f, 0.006f, 0.146f),
                pal.IndustrialMetal, keepCollider: false);
            // Brass BNC ports (west for monitor feed, north for switcher jumper)
            CreatePrimitivePart("Junction_BncIn", PrimitiveType.Cylinder, box.transform,
                new Vector3(-0.055f, 0.030f, -0.03f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.016f, 0.010f, 0.016f),
                pal.BrassBnc, keepCollider: false);
            CreatePrimitivePart("Junction_BncOut", PrimitiveType.Cylinder, box.transform,
                new Vector3(0f, 0.030f, 0.076f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.016f, 0.010f, 0.016f),
                pal.BrassBnc, keepCollider: false);
        }

        private static void BuildSecurityLogbookAndPen(Transform parent, Vector3 localBasePos, SurveillancePalette pal)
        {
            GameObject book = new GameObject("Worktable_SecurityLogbook");
            book.transform.SetParent(parent, false);
            book.transform.localPosition = localBasePos;
            book.transform.localRotation = Quaternion.Euler(0f, 8f, 0f);

            // Hardcover backing
            CreatePrimitivePart("Logbook_Cover", PrimitiveType.Cube, book.transform,
                new Vector3(0f, 0.004f, 0f), Quaternion.identity, new Vector3(0.22f, 0.008f, 0.28f),
                pal.PhoneCharcoal, keepCollider: false);
            // Thick ruled paper block
            CreatePrimitivePart("Logbook_Pages", PrimitiveType.Cube, book.transform,
                new Vector3(0f, 0.011f, 0f), Quaternion.identity, new Vector3(0.205f, 0.008f, 0.265f),
                pal.LogbookPage, keepCollider: false);
            CreatePrimitivePart("Logbook_TopSheet", PrimitiveType.Quad, book.transform,
                new Vector3(0f, 0.0155f, 0f), Quaternion.Euler(90f, -90f, 0f), new Vector3(0.255f, 0.195f, 1f),
                pal.LogbookPage, keepCollider: false);
            // Spiral spine
            CreatePrimitivePart("Logbook_Spine", PrimitiveType.Cylinder, book.transform,
                new Vector3(-0.105f, 0.012f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.012f, 0.135f, 0.012f),
                pal.DarkPlastic, keepCollider: false);
            // Ballpoint pen resting diagonally on logbook
            CreatePrimitivePart("Logbook_Pen", PrimitiveType.Cylinder, book.transform,
                new Vector3(0.045f, 0.020f, 0.055f), Quaternion.Euler(90f, -28f, 0f), new Vector3(0.008f, 0.070f, 0.008f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("Logbook_PenTip", PrimitiveType.Cylinder, book.transform,
                new Vector3(0.012f, 0.020f, 0.117f), Quaternion.Euler(90f, -28f, 0f), new Vector3(0.005f, 0.008f, 0.005f),
                pal.BrassBnc, keepCollider: false);
        }

        private static void BuildCoffeeMug(Transform parent, Vector3 localBasePos, SurveillancePalette pal)
        {
            GameObject mug = new GameObject("Worktable_CoffeeMug");
            mug.transform.SetParent(parent, false);
            mug.transform.localPosition = localBasePos;

            CreatePrimitivePart("Mug_Body", PrimitiveType.Cylinder, mug.transform,
                new Vector3(0f, 0.048f, 0f), Quaternion.identity, new Vector3(0.078f, 0.048f, 0.078f),
                pal.MugCeramic, keepCollider: false);
            CreatePrimitivePart("Mug_Coffee", PrimitiveType.Cylinder, mug.transform,
                new Vector3(0f, 0.089f, 0f), Quaternion.identity, new Vector3(0.068f, 0.006f, 0.068f),
                pal.DarkPlastic, keepCollider: false);
            // Simple C-handle facing +Z
            CreatePrimitivePart("Mug_HandleTop", PrimitiveType.Cube, mug.transform,
                new Vector3(0f, 0.072f, 0.045f), Quaternion.identity, new Vector3(0.010f, 0.010f, 0.022f),
                pal.MugCeramic, keepCollider: false);
            CreatePrimitivePart("Mug_HandleBot", PrimitiveType.Cube, mug.transform,
                new Vector3(0f, 0.028f, 0.045f), Quaternion.identity, new Vector3(0.010f, 0.010f, 0.022f),
                pal.MugCeramic, keepCollider: false);
            CreatePrimitivePart("Mug_HandleBar", PrimitiveType.Cube, mug.transform,
                new Vector3(0f, 0.050f, 0.056f), Quaternion.identity, new Vector3(0.010f, 0.052f, 0.010f),
                pal.MugCeramic, keepCollider: false);
        }

        // =========================================================================
        // 3-MONITOR WALL SURVEILLANCE BANK (LEFT = LIVE CAM 03, RIGHT = STANDBY)
        // Center RealityBridge_CctvPhotoFrame remains 100% untouched at (-15.8475, -48.50, 15.00).
        // =========================================================================
        private static void BuildAuxWallMonitors(Transform consoleRoot, SurveillancePalette pal)
        {
            GameObject bank = new GameObject("Worktable_AuxWallMonitors");
            bank.transform.SetParent(consoleRoot, false);
            bank.transform.localPosition = Vector3.zero;
            bank.transform.localRotation = Quaternion.identity;

            // Ensure textures imported correctly before wiring channels
            Texture2D cam03Main = AssetDatabase.LoadAssetAtPath<Texture2D>(Cam03RecepcionTexPath);
            Texture2D cam03B1   = AssetDatabase.LoadAssetAtPath<Texture2D>(Cam03FallB1TexPath);
            Texture2D cam03B2   = AssetDatabase.LoadAssetAtPath<Texture2D>(Cam03FallB2TexPath);
            Texture2D cam03C    = AssetDatabase.LoadAssetAtPath<Texture2D>(Cam03FallenCTexPath);
            Texture2D cam03Mask = AssetDatabase.LoadAssetAtPath<Texture2D>(Cam03TubeMaskTexPath);

            // Left (South) monitor: live photorealistic CAM 03 (Recepción), angled +9 deg inward
            CctvChannelConfig[] leftChannels =
            {
                new CctvChannelConfig
                {
                    channelLabel = "CAM 03",
                    mainTexture = cam03Main,
                    lightMask = cam03Mask,
                    anomalyTexture = null,
                    baseGray = 0.86f
                }
            };
            RemanenciaLiveCctvMonitor leftMonitorCtrl = BuildSingleAuxMonitor(
                bank.transform,
                "Monitor_AuxLeft_LiveCctv",
                new Vector3(-0.325f, 1.12f, -0.78f),
                Quaternion.Euler(0f, 81f, 0f),
                pal.CctvScreenLive,
                pal.GreenLedEmissive,
                poweredOn: true,
                channels: leftChannels,
                pal: pal);
            leftMonitorCtrl.ConfigureLadderFallEvent(enabled: true, cam03B1, cam03B2, cam03C);
            EditorUtility.SetDirty(leftMonitorCtrl);

            // Right (North) monitor: powered-off standby, angled -9 deg inward (ready for future narrative)
            BuildSingleAuxMonitor(
                bank.transform,
                "Monitor_AuxRight_Standby",
                new Vector3(-0.325f, 1.12f, 0.78f),
                Quaternion.Euler(0f, 99f, 0f),
                pal.CctvScreenStandby,
                pal.StandbyAmberLed,
                poweredOn: false,
                channels: Array.Empty<CctvChannelConfig>(),
                pal: pal);
        }

        private static RemanenciaLiveCctvMonitor BuildSingleAuxMonitor(
            Transform parent,
            string monitorName,
            Vector3 localPos,
            Quaternion localRot,
            Material screenMat,
            Material ledMat,
            bool poweredOn,
            CctvChannelConfig[] channels,
            SurveillancePalette pal)
        {
            GameObject mon = new GameObject(monitorName);
            mon.transform.SetParent(parent, false);
            mon.transform.localPosition = localPos;
            mon.transform.localRotation = localRot;

            // Industrial 1990s surveillance monitor housing (16:9 screen inside)
            CreatePrimitivePart("Monitor_HousingRear", PrimitiveType.Cube, mon.transform,
                new Vector3(0f, 0f, -0.028f), Quaternion.identity, new Vector3(0.56f, 0.34f, 0.056f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("Monitor_BezelFrame", PrimitiveType.Cube, mon.transform,
                new Vector3(0f, 0f, 0.008f), Quaternion.identity, new Vector3(0.64f, 0.40f, 0.028f),
                pal.IndustrialMetal, keepCollider: false);
            CreatePrimitivePart("Monitor_InnerTrim", PrimitiveType.Cube, mon.transform,
                new Vector3(0f, 0f, 0.020f), Quaternion.identity, new Vector3(0.60f, 0.346f, 0.008f),
                pal.DarkPlastic, keepCollider: false);

            // 16:9 screen Quad (rotated Y=180 so its front -Z normal points out along monitor +Z, upright & unmirrored!)
            GameObject screenGo = CreatePrimitivePart("Monitor_Screen", PrimitiveType.Quad, mon.transform,
                new Vector3(0f, 0.004f, 0.0252f), Quaternion.Euler(0f, 180f, 0f), new Vector3(0.58f, 0.326f, 1f),
                screenMat, keepCollider: false);

            // Tiny status LED on lower-right bezel corner (from viewer perspective = local -X)
            GameObject ledGo = CreatePrimitivePart("Monitor_StatusLed", PrimitiveType.Cylinder, mon.transform,
                new Vector3(-0.265f, -0.178f, 0.023f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.011f, 0.003f, 0.011f),
                ledMat, keepCollider: false);

            // Wall mount plate & articulated arm anchored cleanly to the west wall (console local X = -0.39)
            float zOffset = localPos.z;
            CreatePrimitivePart($"{monitorName}_WallMountPlate", PrimitiveType.Cube, parent,
                new Vector3(WestWallLocalX + 0.006f, localPos.y, zOffset), Quaternion.identity, new Vector3(0.012f, 0.22f, 0.24f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart($"{monitorName}_WallMountArm", PrimitiveType.Cube, parent,
                new Vector3((WestWallLocalX + localPos.x) * 0.5f, localPos.y, zOffset), Quaternion.identity, new Vector3(Mathf.Abs(localPos.x - WestWallLocalX), 0.055f, 0.070f),
                pal.PhoneCharcoal, keepCollider: false);

            // Wire RemanenciaLiveCctvMonitor runtime controller
            var ctrl = mon.AddComponent<RemanenciaLiveCctvMonitor>();
            ctrl.ConfigureForSetup(
                screenGo.GetComponent<MeshRenderer>(),
                ledGo.GetComponent<MeshRenderer>(),
                poweredOn,
                channels,
                autoSequence: true,
                dwellSeconds: 11f,
                temporalGlitch: true);
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void WireReceptionLadderController()
        {
            GameObject ladderGo = GameObject.Find(ReceptionStepLadderPath);
            if (ladderGo == null)
            {
                ladderGo = GameObject.Find("BackroomsProp_StepLadder");
            }
            if (ladderGo == null)
            {
                throw new InvalidOperationException($"Missing Reception step-ladder: {ReceptionStepLadderPath}");
            }

            var ctrl = ladderGo.GetComponent<RemanenciaReceptionLadderController>();
            if (ctrl == null)
            {
                ctrl = ladderGo.AddComponent<RemanenciaReceptionLadderController>();
            }
            EditorUtility.SetDirty(ctrl);
        }

        private static void BuildReceptionCam03Prop(SurveillancePalette pal)
        {
            GameObject vestibuleGo = GameObject.Find(ReceptionEntranceVestibulePath);
            if (vestibuleGo == null)
            {
                vestibuleGo = GameObject.Find("Hotel_Entrance_Vestibule");
            }
            if (vestibuleGo == null)
            {
                throw new InvalidOperationException($"Missing Reception vestibule root: {ReceptionEntranceVestibulePath}");
            }

            const string camName = "Hotel_SecurityCamera_Cam03";
            Transform old = vestibuleGo.transform.Find(camName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            // Mounted flush on the west face (X = 16.04) of Hotel_Entrance_ArchTransom, facing West (-X) toward elevators & stepladder
            GameObject camRoot = new GameObject(camName);
            camRoot.transform.SetParent(vestibuleGo.transform, false);
            camRoot.transform.position = new Vector3(16.04f, -47.42f, 7.15f);
            camRoot.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // local +Z -> world -X (West)

            // Wall mount plate & L-bracket arm
            CreatePrimitivePart("Cam03_WallPlate", PrimitiveType.Cube, camRoot.transform,
                new Vector3(0f, 0f, 0.008f), Quaternion.identity, new Vector3(0.090f, 0.110f, 0.014f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart("Cam03_MountArm", PrimitiveType.Cube, camRoot.transform,
                new Vector3(0f, -0.025f, 0.075f), Quaternion.identity, new Vector3(0.032f, 0.028f, 0.130f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("Cam03_MountPivot", PrimitiveType.Cylinder, camRoot.transform,
                new Vector3(0f, -0.005f, 0.130f), Quaternion.identity, new Vector3(0.036f, 0.028f, 0.036f),
                pal.PhoneCharcoal, keepCollider: false);

            // Pivoted 1990s box CCTV camera head (pitched 9 deg downward toward the Reception floor & stepladder)
            Transform head = new GameObject("Cam03_Head").transform;
            head.SetParent(camRoot.transform, false);
            head.localPosition = new Vector3(0f, 0.018f, 0.165f);
            head.localRotation = Quaternion.Euler(9f, 0f, 0f);

            // Classic warm-beige/grey rectangular camera body
            CreatePrimitivePart("Cam03_Body", PrimitiveType.Cube, head,
                Vector3.zero, Quaternion.identity, new Vector3(0.095f, 0.084f, 0.215f),
                pal.StripBody, keepCollider: false);
            // Overhanging top sunshield hood
            CreatePrimitivePart("Cam03_Hood", PrimitiveType.Cube, head,
                new Vector3(0f, 0.047f, 0.030f), Quaternion.identity, new Vector3(0.106f, 0.012f, 0.265f),
                pal.PhoneBeige, keepCollider: false);
            // Dark front faceplate
            CreatePrimitivePart("Cam03_FrontPlate", PrimitiveType.Cube, head,
                new Vector3(0f, 0f, 0.109f), Quaternion.identity, new Vector3(0.088f, 0.074f, 0.008f),
                pal.PhoneCharcoal, keepCollider: false);
            // Matte black lens barrel & recessed dark optic glass
            CreatePrimitivePart("Cam03_LensBarrel", PrimitiveType.Cylinder, head,
                new Vector3(0f, -0.004f, 0.138f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.048f, 0.028f, 0.048f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart("Cam03_LensGlass", PrimitiveType.Cylinder, head,
                new Vector3(0f, -0.004f, 0.164f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.034f, 0.003f, 0.034f),
                pal.Mousepad, keepCollider: false);
            // Subtle red recording indicator LED (emissive material only — zero Unity Light)
            CreatePrimitivePart("Cam03_RecLed", PrimitiveType.Cylinder, head,
                new Vector3(0.028f, 0.022f, 0.114f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.009f, 0.002f, 0.009f),
                pal.RedSwitchEmissive, keepCollider: false);

            // Short curved coax/power whip tucked neatly back into the transom
            CreateCableAsset(camRoot.transform, "Cam03_CableWhip", $"{MeshDir}/Cable_Cam03_Whip.asset",
                new[]
                {
                    new Vector3(-0.022f, 0.018f, 0.060f),
                    new Vector3(-0.032f, -0.055f, 0.042f),
                    new Vector3(-0.028f, -0.062f, 0.004f)
                }, 0.0052f, pal.CableBlack);
        }

        // =========================================================================
        // UNDER-DESK ELECTRICAL INFRASTRUCTURE & PROCEDURAL 3D CABLES
        // =========================================================================
        private static void BuildElectricalAndCables(Transform consoleRoot, Transform phoneTr, SurveillancePalette pal)
        {
            GameObject elec = new GameObject("Worktable_ElectricalAndCables");
            elec.transform.SetParent(consoleRoot, false);
            elec.transform.localPosition = Vector3.zero;
            elec.transform.localRotation = Quaternion.identity;

            // 1. Duplex NEMA 5-15R Wall Outlet on west wall (Y = -49.66, 0.34 m above floor)
            Vector3 outletPos = new Vector3(WestWallLocalX + 0.006f, -0.04f, -0.32f);
            BuildWallOutlet(elec.transform, outletPos, pal);

            // 2. Modular RJ11 Telephone Wall Jack adjacent to outlet
            Vector3 jackPos = new Vector3(WestWallLocalX + 0.006f, -0.04f, -0.52f);
            BuildPhoneWallJack(elec.transform, jackPos, pal);

            // 3. 6-outlet 1990s Surge Protector Power Strip resting flat on floor under the desk
            Vector3 stripPos = new Vector3(-0.22f, FloorLocalY + 0.018f, 0.14f);
            Quaternion stripRot = Quaternion.Euler(0f, 6f, 0f);
            Transform stripTr = BuildPowerStrip(elec.transform, stripPos, stripRot, pal);

            // World-to-console-local helpers for exact socket/plug endpoints
            Vector3 StripWorldToConsole(Vector3 stripLocal)
            {
                return stripPos + (stripRot * stripLocal);
            }

            Vector3 outletLowerPlug = outletPos + new Vector3(0.018f, -0.022f, 0f);
            Vector3 stripCordExit   = StripWorldToConsole(new Vector3(0f, 0.006f, -0.175f));
            Vector3 stripSocket1    = StripWorldToConsole(new Vector3(0f, 0.028f, -0.072f)); // Center monitor power
            Vector3 stripSocket2    = StripWorldToConsole(new Vector3(0f, 0.028f, -0.024f)); // Analog switcher
            Vector3 stripSocket3    = StripWorldToConsole(new Vector3(0f, 0.042f,  0.024f)); // Phone power brick
            Vector3 stripSocket4    = StripWorldToConsole(new Vector3(0f, 0.028f,  0.072f)); // Left live monitor (CAM 03)
            Vector3 stripSocket5    = StripWorldToConsole(new Vector3(0f, 0.028f,  0.120f)); // Right standby monitor

            // Wall cable clips matched tightly to actual cables at each height
            CreatePrimitivePart("WallClip_Monitor_Top", PrimitiveType.Cube, elec.transform,
                new Vector3(WestWallLocalX + 0.008f, 0.65f, 0.21f), Quaternion.identity, new Vector3(0.014f, 0.016f, 0.122f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("WallClip_Monitor_Mid", PrimitiveType.Cube, elec.transform,
                new Vector3(WestWallLocalX + 0.008f, 0.20f, 0.16f), Quaternion.identity, new Vector3(0.014f, 0.016f, 0.028f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("WallClip_MonitorLeft", PrimitiveType.Cube, elec.transform,
                new Vector3(WestWallLocalX + 0.008f, 0.65f, -0.78f), Quaternion.identity, new Vector3(0.014f, 0.016f, 0.112f),
                pal.PhoneCharcoal, keepCollider: false);
            CreatePrimitivePart("WallClip_MonitorRight", PrimitiveType.Cube, elec.transform,
                new Vector3(WestWallLocalX + 0.008f, 0.65f, 0.78f), Quaternion.identity, new Vector3(0.014f, 0.016f, 0.112f),
                pal.PhoneCharcoal, keepCollider: false);

            // Molded plugs at wall outlet & jack
            CreatePrimitivePart("Plug_PowerStrip_Wall", PrimitiveType.Cube, elec.transform,
                outletLowerPlug + new Vector3(0.004f, 0f, 0f), Quaternion.identity, new Vector3(0.026f, 0.028f, 0.026f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart("Plug_Phone_WallJack", PrimitiveType.Cube, elec.transform,
                jackPos + new Vector3(0.015f, 0f, 0f), Quaternion.identity, new Vector3(0.016f, 0.014f, 0.014f),
                pal.CableGrey, keepCollider: false);

            // Cable 1: Power strip -> Wall outlet lower receptacle
            CreateCableAsset(elec.transform, "Cable_PowerStrip_To_WallOutlet", $"{MeshDir}/Cable_PowerStrip_Wall.asset",
                new[]
                {
                    stripCordExit,
                    new Vector3(-0.26f, FloorLocalY + 0.014f, -0.14f),
                    new Vector3(-0.33f, FloorLocalY + 0.014f, -0.27f),
                    new Vector3(-0.36f, -0.20f, -0.32f),
                    new Vector3(-0.355f, -0.07f, -0.32f),
                    outletLowerPlug + new Vector3(0.010f, 0f, 0f)
                }, 0.0055f, pal.CableBlack);

            // Cable 2: Monitor (CctvFrame_Bezel bottom-rear) -> straight down west wall behind desk -> power strip Socket 1
            CreateCableAsset(elec.transform, "Cable_Monitor_To_PowerStrip", $"{MeshDir}/Cable_Monitor_Power.asset",
                new[]
                {
                    new Vector3(-0.372f, 0.892f, 0.16f),
                    new Vector3(-0.376f, 0.65f, 0.16f),
                    new Vector3(-0.376f, 0.36f, 0.16f),
                    new Vector3(-0.376f, 0.10f, 0.16f),
                    new Vector3(-0.360f, FloorLocalY + 0.025f, 0.12f),
                    new Vector3(-0.295f, FloorLocalY + 0.020f, 0.06f),
                    new Vector3(-0.235f, FloorLocalY + 0.055f, 0.06f),
                    stripSocket1
                }, 0.0050f, pal.CableBlack);

            // Cable 3: Analog CCTV switcher rear IEC -> rear desk gap -> power strip Socket 2
            CreateCableAsset(elec.transform, "Cable_AnalogUnit_To_PowerStrip", $"{MeshDir}/Cable_Switcher_Power.asset",
                new[]
                {
                    new Vector3(-0.275f, TabletopTopY + 0.036f, 0.83f),
                    new Vector3(-0.355f, TabletopTopY + 0.025f, 0.82f),
                    new Vector3(-0.374f, 0.33f, 0.72f),
                    new Vector3(-0.374f, 0.10f, 0.56f),
                    new Vector3(-0.340f, FloorLocalY + 0.025f, 0.36f),
                    new Vector3(-0.285f, FloorLocalY + 0.022f, 0.18f),
                    new Vector3(-0.230f, FloorLocalY + 0.058f, 0.12f),
                    stripSocket2
                }, 0.0046f, pal.CableBlack);

            // Cable 4: Desk telephone power cord -> rear desk edge -> power adapter brick in Socket 3
            Vector3 phoneRearLeft  = phoneTr.localPosition + (phoneTr.localRotation * new Vector3(0.010f, 0.020f, 0.118f));
            Vector3 phoneRearRight = phoneTr.localPosition + (phoneTr.localRotation * new Vector3(0.035f, 0.020f, 0.118f));

            CreateCableAsset(elec.transform, "Cable_Phone_To_PowerStrip", $"{MeshDir}/Cable_Phone_Power.asset",
                new[]
                {
                    phoneRearLeft,
                    new Vector3(-0.18f, TabletopTopY + 0.014f, -0.60f),
                    new Vector3(-0.355f, TabletopTopY + 0.012f, -0.50f),
                    new Vector3(-0.374f, 0.30f, -0.44f),
                    new Vector3(-0.370f, 0.02f, -0.26f),
                    new Vector3(-0.320f, FloorLocalY + 0.018f, -0.02f),
                    new Vector3(-0.240f, FloorLocalY + 0.052f, 0.15f),
                    stripSocket3
                }, 0.0036f, pal.CableBlack);

            // Cable 5: Desk telephone modular RJ11 line cord (grey) -> wall phone jack
            CreateCableAsset(elec.transform, "Cable_Phone_To_WallJack", $"{MeshDir}/Cable_Phone_RJ11.asset",
                new[]
                {
                    phoneRearRight,
                    new Vector3(-0.20f, TabletopTopY + 0.014f, -0.66f),
                    new Vector3(-0.358f, TabletopTopY + 0.010f, -0.62f),
                    new Vector3(-0.376f, 0.28f, -0.58f),
                    new Vector3(-0.376f, 0.05f, -0.54f),
                    jackPos + new Vector3(0.016f, 0f, 0f)
                }, 0.0030f, pal.CableGrey);

            // Cable 6: Monitor coax -> Signal junction box
            CreateCableAsset(elec.transform, "Cable_Monitor_To_SignalJunction", $"{MeshDir}/Cable_Monitor_Coax.asset",
                new[]
                {
                    new Vector3(-0.372f, 0.892f, 0.26f),
                    new Vector3(-0.376f, 0.65f, 0.26f),
                    new Vector3(-0.372f, 0.45f, 0.29f),
                    new Vector3(-0.325f, TabletopTopY + 0.032f, 0.35f),
                    new Vector3(-0.295f, TabletopTopY + 0.030f, 0.35f)
                }, 0.0044f, pal.CableBlack);

            // Cable 7: Signal junction box -> Analog switcher rear BNC
            CreateCableAsset(elec.transform, "Cable_Junction_To_AnalogUnit", $"{MeshDir}/Cable_Junction_Switcher.asset",
                new[]
                {
                    new Vector3(-0.24f, TabletopTopY + 0.030f, 0.456f),
                    new Vector3(-0.26f, TabletopTopY + 0.026f, 0.56f),
                    new Vector3(-0.295f, TabletopTopY + 0.032f, 0.64f),
                    new Vector3(-0.268f, TabletopTopY + 0.040f, 0.67f)
                }, 0.0044f, pal.CableBlack);

            // Cable 8 & 9: Keyboard & mouse cords routed neatly to rear apron
            CreateCableAsset(elec.transform, "Cable_Keyboard_To_Unit", $"{MeshDir}/Cable_Keyboard.asset",
                new[]
                {
                    new Vector3(-0.002f, TabletopTopY + 0.012f, 0.00f),
                    new Vector3(-0.18f, TabletopTopY + 0.008f, 0.06f),
                    new Vector3(-0.33f, TabletopTopY + 0.008f, 0.20f),
                    new Vector3(-0.362f, TabletopTopY - 0.015f, 0.26f)
                }, 0.0032f, pal.CableGrey);

            CreateCableAsset(elec.transform, "Cable_Mouse_To_Unit", $"{MeshDir}/Cable_Mouse.asset",
                new[]
                {
                    new Vector3(0.044f, TabletopTopY + 0.010f, 0.33f),
                    new Vector3(-0.12f, TabletopTopY + 0.008f, 0.34f),
                    new Vector3(-0.28f, TabletopTopY + 0.008f, 0.43f),
                    new Vector3(-0.362f, TabletopTopY - 0.015f, 0.44f)
                }, 0.0028f, pal.CableGrey);

            // Cables 10 & 11: Left live monitor (CAM 03) power -> Socket 4, coax -> Signal junction
            CreateCableAsset(elec.transform, "Cable_MonitorLeft_Power", $"{MeshDir}/Cable_MonitorLeft_Power.asset",
                new[]
                {
                    new Vector3(-0.355f, 0.92f, -0.74f),
                    new Vector3(-0.376f, 0.65f, -0.74f),
                    new Vector3(-0.376f, 0.35f, -0.72f),
                    new Vector3(-0.376f, 0.04f, -0.60f),
                    new Vector3(-0.345f, FloorLocalY + 0.020f, -0.26f),
                    new Vector3(-0.275f, FloorLocalY + 0.020f, 0.06f),
                    new Vector3(-0.215f, FloorLocalY + 0.055f, 0.20f),
                    stripSocket4
                }, 0.0046f, pal.CableBlack);

            CreateCableAsset(elec.transform, "Cable_MonitorLeft_Coax", $"{MeshDir}/Cable_MonitorLeft_Coax.asset",
                new[]
                {
                    new Vector3(-0.355f, 0.92f, -0.82f),
                    new Vector3(-0.376f, 0.65f, -0.82f),
                    new Vector3(-0.368f, 0.44f, -0.74f),
                    new Vector3(-0.342f, TabletopTopY + 0.018f, -0.20f),
                    new Vector3(-0.320f, TabletopTopY + 0.026f, 0.28f),
                    new Vector3(-0.295f, TabletopTopY + 0.030f, 0.35f)
                }, 0.0040f, pal.CableBlack);

            // Cables 12 & 13: Right standby monitor power -> Socket 5, coax -> Analog switcher rear
            CreateCableAsset(elec.transform, "Cable_MonitorRight_Power", $"{MeshDir}/Cable_MonitorRight_Power.asset",
                new[]
                {
                    new Vector3(-0.355f, 0.92f, 0.74f),
                    new Vector3(-0.376f, 0.65f, 0.74f),
                    new Vector3(-0.376f, 0.35f, 0.72f),
                    new Vector3(-0.376f, 0.06f, 0.62f),
                    new Vector3(-0.340f, FloorLocalY + 0.022f, 0.42f),
                    new Vector3(-0.268f, FloorLocalY + 0.022f, 0.30f),
                    new Vector3(-0.210f, FloorLocalY + 0.055f, 0.27f),
                    stripSocket5
                }, 0.0046f, pal.CableBlack);

            CreateCableAsset(elec.transform, "Cable_MonitorRight_Coax", $"{MeshDir}/Cable_MonitorRight_Coax.asset",
                new[]
                {
                    new Vector3(-0.355f, 0.92f, 0.82f),
                    new Vector3(-0.376f, 0.65f, 0.82f),
                    new Vector3(-0.365f, 0.48f, 0.76f),
                    new Vector3(-0.320f, TabletopTopY + 0.042f, 0.71f),
                    new Vector3(-0.268f, TabletopTopY + 0.040f, 0.69f)
                }, 0.0040f, pal.CableBlack);
        }

        private static void BuildWallOutlet(Transform parent, Vector3 localPos, SurveillancePalette pal)
        {
            GameObject outlet = new GameObject("Surveillance_WallOutlet");
            outlet.transform.SetParent(parent, false);
            outlet.transform.localPosition = localPos;

            // Ivory wall plate flush on west wall facing east (+X)
            CreatePrimitivePart("Outlet_Faceplate", PrimitiveType.Cube, outlet.transform,
                Vector3.zero, Quaternion.identity, new Vector3(0.012f, 0.122f, 0.078f), pal.IvoryPlate, keepCollider: false);
            // Center screw
            CreatePrimitivePart("Outlet_Screw", PrimitiveType.Cylinder, outlet.transform,
                new Vector3(0.007f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.006f, 0.002f, 0.006f),
                pal.DeckMetal, keepCollider: false);
            // Upper & lower NEMA 5-15R receptacles
            float[] ys = { 0.024f, -0.024f };
            for (int i = 0; i < ys.Length; i++)
            {
                float ry = ys[i];
                CreatePrimitivePart($"Outlet_Receptacle_{i}", PrimitiveType.Cube, outlet.transform,
                    new Vector3(0.005f, ry, 0f), Quaternion.identity, new Vector3(0.006f, 0.032f, 0.036f),
                    pal.PhoneBeige, keepCollider: false);
                CreatePrimitivePart($"Outlet_SlotL_{i}", PrimitiveType.Cube, outlet.transform,
                    new Vector3(0.0082f, ry + 0.004f, -0.008f), Quaternion.identity, new Vector3(0.002f, 0.012f, 0.003f),
                    pal.DarkPlastic, keepCollider: false);
                CreatePrimitivePart($"Outlet_SlotR_{i}", PrimitiveType.Cube, outlet.transform,
                    new Vector3(0.0082f, ry + 0.004f, 0.008f), Quaternion.identity, new Vector3(0.002f, 0.010f, 0.003f),
                    pal.DarkPlastic, keepCollider: false);
                CreatePrimitivePart($"Outlet_Ground_{i}", PrimitiveType.Cylinder, outlet.transform,
                    new Vector3(0.0082f, ry - 0.009f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.006f, 0.002f, 0.006f),
                    pal.DarkPlastic, keepCollider: false);
            }
        }

        private static void BuildPhoneWallJack(Transform parent, Vector3 localPos, SurveillancePalette pal)
        {
            GameObject jack = new GameObject("Surveillance_PhoneWallJack");
            jack.transform.SetParent(parent, false);
            jack.transform.localPosition = localPos;

            CreatePrimitivePart("PhoneJack_Faceplate", PrimitiveType.Cube, jack.transform,
                Vector3.zero, Quaternion.identity, new Vector3(0.012f, 0.118f, 0.074f), pal.IvoryPlate, keepCollider: false);
            CreatePrimitivePart("PhoneJack_Port", PrimitiveType.Cube, jack.transform,
                new Vector3(0.0065f, 0f, 0f), Quaternion.identity, new Vector3(0.004f, 0.018f, 0.016f),
                pal.DarkPlastic, keepCollider: false);
        }

        private static Transform BuildPowerStrip(Transform parent, Vector3 localPos, Quaternion localRot, SurveillancePalette pal)
        {
            GameObject strip = new GameObject("Surveillance_PowerStrip");
            strip.transform.SetParent(parent, false);
            strip.transform.localPosition = localPos;
            strip.transform.localRotation = localRot;

            // Main 6-outlet surge-protector body (long axis along Z)
            CreatePrimitivePart("PowerStrip_Body", PrimitiveType.Cube, strip.transform,
                Vector3.zero, Quaternion.identity, new Vector3(0.068f, 0.034f, 0.340f), pal.StripBody, keepCollider: false);
            // Dark recessed socket channel
            CreatePrimitivePart("PowerStrip_SocketChannel", PrimitiveType.Cube, strip.transform,
                new Vector3(0f, 0.0165f, 0.025f), Quaternion.identity, new Vector3(0.044f, 0.004f, 0.258f),
                pal.PhoneCharcoal, keepCollider: false);

            // Illuminated red rocker power switch at south end
            CreatePrimitivePart("PowerStrip_SwitchBezel", PrimitiveType.Cube, strip.transform,
                new Vector3(0f, 0.017f, -0.132f), Quaternion.identity, new Vector3(0.028f, 0.008f, 0.036f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart("PowerStrip_RedSwitch", PrimitiveType.Cube, strip.transform,
                new Vector3(0f, 0.022f, -0.132f), Quaternion.Euler(9f, 0f, 0f), new Vector3(0.020f, 0.009f, 0.028f),
                pal.RedSwitchEmissive, keepCollider: false);

            // Subtle green PROTECTED indicator dot
            CreatePrimitivePart("PowerStrip_ProtectedLed", PrimitiveType.Cylinder, strip.transform,
                new Vector3(0.020f, 0.0185f, -0.112f), Quaternion.identity, new Vector3(0.006f, 0.002f, 0.006f),
                pal.GreenLedEmissive, keepCollider: false);

            // 6 outlets spaced along Z
            for (int i = 0; i < 6; i++)
            {
                float sz = -0.072f + i * 0.048f;
                CreatePrimitivePart($"PowerStrip_Outlet_{i}", PrimitiveType.Cube, strip.transform,
                    new Vector3(0f, 0.0185f, sz), Quaternion.identity, new Vector3(0.036f, 0.003f, 0.034f),
                    pal.StripBody, keepCollider: false);
                if (i >= 5)
                {
                    // Empty socket 6 shows dark slots
                    CreatePrimitivePart($"PowerStrip_Slots_{i}", PrimitiveType.Cube, strip.transform,
                        new Vector3(0f, 0.0205f, sz), Quaternion.identity, new Vector3(0.016f, 0.002f, 0.012f),
                        pal.DarkPlastic, keepCollider: false);
                }
            }

            // Seated plugs in sockets 0 (Center Monitor), 1 (Analog Switcher), 2 (Phone brick), 3 (Left CAM 03), 4 (Right Standby)
            CreatePrimitivePart("PowerStrip_Plug_Monitor", PrimitiveType.Cube, strip.transform,
                new Vector3(0f, 0.028f, -0.072f), Quaternion.identity, new Vector3(0.028f, 0.022f, 0.028f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart("PowerStrip_Plug_Switcher", PrimitiveType.Cube, strip.transform,
                new Vector3(0f, 0.028f, -0.024f), Quaternion.identity, new Vector3(0.028f, 0.022f, 0.028f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart("PowerStrip_Adapter_Phone", PrimitiveType.Cube, strip.transform,
                new Vector3(0.004f, 0.038f, 0.024f), Quaternion.identity, new Vector3(0.044f, 0.044f, 0.048f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart("PowerStrip_Plug_MonitorLeft", PrimitiveType.Cube, strip.transform,
                new Vector3(0f, 0.028f, 0.072f), Quaternion.identity, new Vector3(0.028f, 0.022f, 0.028f),
                pal.DarkPlastic, keepCollider: false);
            CreatePrimitivePart("PowerStrip_Plug_MonitorRight", PrimitiveType.Cube, strip.transform,
                new Vector3(0f, 0.028f, 0.120f), Quaternion.identity, new Vector3(0.028f, 0.022f, 0.028f),
                pal.DarkPlastic, keepCollider: false);

            return strip.transform;
        }

        // =========================================================================
        // 106-B TEXTURES & SCENE LORE SYNC
        // =========================================================================
        private static void Sync106BAssetsAndSceneLore()
        {
            Type builderType = typeof(BackroomsLevel1Builder);
            MethodInfo ensurePlaque = builderType.GetMethod("EnsureRoom111BPlaqueTexture", BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo ensureRegister = builderType.GetMethod("EnsureEvidenceRoomRegisterTexture", BindingFlags.Static | BindingFlags.NonPublic);

            if (ensurePlaque != null)
            {
                ensurePlaque.Invoke(null, new object[] { BackroomsLevel1Builder.RoomPlaque111BTexPath });
            }
            if (ensureRegister != null)
            {
                ensureRegister.Invoke(null, new object[] { "Assets/Textures/Environment/T_Remanencia_Evidence_RoomRegister.png" });
            }
            AssetDatabase.Refresh();

            GameObject regGo = GameObject.Find("BackroomsLevel1_Root/Hotel_Narrative_Evidence/Hotel_Evidence_RoomRegistrationRecord");
            if (regGo != null)
            {
                var desc = regGo.GetComponent<SecretContainmentArtifactDescriptor>();
                if (desc != null)
                {
                    UnityEngine.Object.DestroyImmediate(desc);
                }
                var col = regGo.GetComponent<Collider>();
                if (col != null)
                {
                    UnityEngine.Object.DestroyImmediate(col);
                }
                EditorUtility.SetDirty(regGo);
            }
        }

        // =========================================================================
        // PROCEDURAL MESHES (CATMULL-ROM TUBE CABLES & HELICAL COILED CORD)
        // =========================================================================
        private static void CreateCableAsset(
            Transform parent, string objName, string assetPath, Vector3[] controlPoints, float radius, Material mat)
        {
            Mesh mesh = CreateOrUpdateTubeMeshAsset(assetPath, controlPoints, radius, radialSegments: 8, samplesPerSegment: 8);
            CreateMeshPart(objName, parent, mesh, mat);
        }

        private static Mesh CreateOrUpdateTubeMeshAsset(
            string assetPath, Vector3[] controlPoints, float radius, int radialSegments, int samplesPerSegment)
        {
            int segCount = controlPoints.Length - 1;
            int totalPts = segCount * samplesPerSegment + 1;
            Vector3[] path = new Vector3[totalPts];

            int idx = 0;
            for (int i = 0; i < segCount; i++)
            {
                Vector3 p0 = controlPoints[Mathf.Max(0, i - 1)];
                Vector3 p1 = controlPoints[i];
                Vector3 p2 = controlPoints[i + 1];
                Vector3 p3 = controlPoints[Mathf.Min(controlPoints.Length - 1, i + 2)];
                int steps = (i == segCount - 1) ? samplesPerSegment + 1 : samplesPerSegment;
                for (int s = 0; s < steps; s++)
                {
                    float t = (float)s / samplesPerSegment;
                    path[idx++] = CatmullRom(p0, p1, p2, p3, t);
                }
            }

            return BuildOrSaveTubeAlongPath(assetPath, path, radius, radialSegments);
        }

        private static Mesh CreateOrUpdateCoiledCordMeshAsset(
            string assetPath, Vector3 start, Vector3 end, float sag, float coilRadius, float wireRadius, int coils)
        {
            int steps = coils * 10;
            Vector3[] path = new Vector3[steps + 1];
            Vector3 axis = (end - start).normalized;
            Vector3 upRef = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 sideA = Vector3.Cross(axis, upRef).normalized;
            Vector3 sideB = Vector3.Cross(axis, sideA).normalized;

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Vector3 center = Vector3.Lerp(start, end, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * sag);
                float angle = t * coils * Mathf.PI * 2f;
                float rEnvelope = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 5.0f);
                path[i] = center + (sideA * Mathf.Cos(angle) + sideB * Mathf.Sin(angle)) * (coilRadius * rEnvelope);
            }

            return BuildOrSaveTubeAlongPath(assetPath, path, wireRadius, radialSegments: 6);
        }

        private static Mesh BuildOrSaveTubeAlongPath(string assetPath, Vector3[] path, float radius, int radialSegments)
        {
            int ringCount = path.Length;
            int vertsPerRing = radialSegments + 1;
            var verts = new Vector3[ringCount * vertsPerRing];
            var norms = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[(ringCount - 1) * radialSegments * 6];

            Vector3 prevTangent = (path[1] - path[0]).normalized;
            Vector3 normal = Vector3.Cross(prevTangent, Mathf.Abs(prevTangent.y) > 0.9f ? Vector3.right : Vector3.up).normalized;

            float accumLen = 0f;
            for (int i = 0; i < ringCount; i++)
            {
                Vector3 tangent;
                if (i == 0) tangent = (path[1] - path[0]).normalized;
                else if (i == ringCount - 1) tangent = (path[i] - path[i - 1]).normalized;
                else tangent = (path[i + 1] - path[i - 1]).normalized;

                if (tangent.sqrMagnitude < 1e-8f) tangent = prevTangent;

                // Parallel transport frame to prevent twisting along tight curves
                Quaternion deltaRot = Quaternion.FromToRotation(prevTangent, tangent);
                normal = (deltaRot * normal).normalized;
                Vector3 binormal = Vector3.Cross(tangent, normal).normalized;
                prevTangent = tangent;

                if (i > 0) accumLen += Vector3.Distance(path[i], path[i - 1]);

                for (int s = 0; s <= radialSegments; s++)
                {
                    float u = (float)s / radialSegments;
                    float a = u * Mathf.PI * 2f;
                    Vector3 n = (normal * Mathf.Cos(a) + binormal * Mathf.Sin(a)).normalized;
                    int vi = i * vertsPerRing + s;
                    verts[vi] = path[i] + n * radius;
                    norms[vi] = n;
                    uvs[vi] = new Vector2(u, accumLen * 2f);
                }
            }

            int ti = 0;
            for (int i = 0; i < ringCount - 1; i++)
            {
                int r0 = i * vertsPerRing;
                int r1 = (i + 1) * vertsPerRing;
                for (int s = 0; s < radialSegments; s++)
                {
                    tris[ti++] = r0 + s;
                    tris[ti++] = r0 + s + 1;
                    tris[ti++] = r1 + s;
                    tris[ti++] = r1 + s;
                    tris[ti++] = r0 + s + 1;
                    tris[ti++] = r1 + s + 1;
                }
            }

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            Mesh mesh = existing != null ? existing : new Mesh();
            mesh.Clear();
            mesh.name = Path.GetFileNameWithoutExtension(assetPath);
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();

            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        // =========================================================================
        // PROCEDURAL TEXTURES & MATERIALS
        // =========================================================================
        private sealed class SurveillancePalette
        {
            public Material IndustrialMetal;
            public Material DeckMetal;
            public Material BaseboardMat;
            public Material IndicatorAmber;

            public Material PhoneBeige;
            public Material PhoneCharcoal;
            public Material PhoneKeycap;
            public Material DarkPlastic;
            public Material PhoneLcd;
            public Material PhoneLabels;
            public Material PhoneDirectory;
            public Material PhoneKeypadFace;
            public Material LedSpeaker;
            public Material LedMessage;
            public Material LedCall;

            public Material KeyboardBeige;
            public Material KeyboardKeys;
            public Material Mousepad;
            public Material LogbookPage;
            public Material MugCeramic;
            public Material SwitcherFace;

            public Material IvoryPlate;
            public Material StripBody;
            public Material RedSwitchEmissive;
            public Material GreenLedEmissive;
            public Material CableBlack;
            public Material CableGrey;
            public Material BrassBnc;

            public Material CctvScreenLive;
            public Material CctvScreenStandby;
            public Material StandbyAmberLed;
        }

        private static SurveillancePalette CreateOrLoadPalette()
        {
            Directory.CreateDirectory(GetFullPath($"{TexDir}/Surveillance"));
            CopyIfSourceExists(Path.Combine(ExternalFilesDir, "base_2048x1152.jpg"), Cam03RecepcionTexPath);
            CopyIfSourceExists(Path.Combine(ExternalFilesDir, "Recepcion_caida_B1_2048x1152.jpg"), Cam03FallB1TexPath);
            CopyIfSourceExists(Path.Combine(ExternalFilesDir, "Recepcion_caida_B2_2048x1152.jpg"), Cam03FallB2TexPath);
            CopyIfSourceExists(Path.Combine(ExternalFilesDir, "Recepcion_escalera_caida_2048x1152.jpg"), Cam03FallenCTexPath);
            string srcMask = Path.Combine(ExternalFilesDir, "tube_mask.png");
            string dstMask = GetFullPath(Cam03TubeMaskTexPath);
            if (!File.Exists(dstMask) && File.Exists(srcMask)) File.Copy(srcMask, dstMask, overwrite: true);

            GeneratePhoneLcdTexture(PhoneLcdTexPath);
            GeneratePhoneLabelsTexture(PhoneLabelsTexPath);
            GeneratePhoneDirectoryTexture(PhoneDirectoryTexPath);
            GenerateLogbookPageTexture(LogbookTexPath);
            GenerateSwitcherFaceTexture(SwitcherFaceTexPath);
            GenerateKeyboardKeysTexture(KeyboardKeysTexPath);
            GeneratePhoneKeypadTexture(PhoneKeypadTexPath);
            AssetDatabase.Refresh();

            ConfigureCrispTextureImporter(PhoneLcdTexPath);
            ConfigureCrispTextureImporter(PhoneLabelsTexPath);
            ConfigureCrispTextureImporter(PhoneDirectoryTexPath);
            ConfigureCrispTextureImporter(LogbookTexPath);
            ConfigureCrispTextureImporter(SwitcherFaceTexPath);
            ConfigureCrispTextureImporter(KeyboardKeysTexPath);
            ConfigureCrispTextureImporter(PhoneKeypadTexPath);
            ConfigureCctvTextureImporter(Cam03RecepcionTexPath, isLinearMask: false);
            ConfigureCctvTextureImporter(Cam03FallB1TexPath, isLinearMask: false);
            ConfigureCctvTextureImporter(Cam03FallB2TexPath, isLinearMask: false);
            ConfigureCctvTextureImporter(Cam03FallenCTexPath, isLinearMask: false);
            ConfigureCctvTextureImporter(Cam03TubeMaskTexPath, isLinearMask: true);

            Material industrialMetal = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.IndustrialMetalMatPath);
            Material deckMetal = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.ElevatorDoorMetalMatPath) ?? industrialMetal;
            Material baseboardMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Backrooms_Baseboard.mat") ?? industrialMetal;
            Material indicatorAmber = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Backrooms_RadioAmberDial.mat") ?? industrialMetal;

            return new SurveillancePalette
            {
                IndustrialMetal = industrialMetal,
                DeckMetal = deckMetal,
                BaseboardMat = baseboardMat,
                IndicatorAmber = indicatorAmber,

                PhoneBeige = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_90sPhone_Beige.mat", Hex(0xC9C2B2), 0.0f, 0.34f, false, Color.black),
                PhoneCharcoal = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_90sPhone_Charcoal.mat", Hex(0x2A2D31), 0.05f, 0.28f, false, Color.black),
                PhoneKeycap = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_90sPhone_Keycap.mat", Hex(0xDCD7CA), 0.0f, 0.28f, false, Color.black),
                DarkPlastic = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_90sPhone_DarkPlastic.mat", Hex(0x1B1C1E), 0.0f, 0.20f, false, Color.black),
                PhoneLcd = CreateOrUpdateTexturedMat($"{MatDir}/Mat_90sPhone_LcdScreen.mat", PhoneLcdTexPath, 0.10f),
                PhoneLabels = CreateOrUpdateTexturedMat($"{MatDir}/Mat_90sPhone_LabelStrip.mat", PhoneLabelsTexPath, 0.15f),
                PhoneDirectory = CreateOrUpdateTexturedMat($"{MatDir}/Mat_90sPhone_Directory.mat", PhoneDirectoryTexPath, 0.12f),
                PhoneKeypadFace = CreateOrUpdateTexturedMat($"{MatDir}/Mat_90sPhone_KeypadFace.mat", PhoneKeypadTexPath, 0.18f),

                LedSpeaker = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_90sPhone_Led_Speaker.mat", new Color(0.10f, 0.16f, 0.12f), 0.0f, 0.65f, true, Color.black),
                LedMessage = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_90sPhone_Led_Message.mat", new Color(0.18f, 0.11f, 0.08f), 0.0f, 0.65f, true, Color.black),
                LedCall = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_90sPhone_Led_Call.mat", new Color(0.20f, 0.07f, 0.07f), 0.0f, 0.65f, true, Color.black),

                KeyboardBeige = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_90sDesk_KeyboardBeige.mat", Hex(0xC4BEB0), 0.0f, 0.28f, false, Color.black),
                KeyboardKeys = CreateOrUpdateTexturedMat($"{MatDir}/Mat_90sDesk_KeyboardKeys.mat", KeyboardKeysTexPath, 0.22f),
                Mousepad = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_90sDesk_Mousepad.mat", Hex(0x242C36), 0.0f, 0.12f, false, Color.black),
                LogbookPage = CreateOrUpdateTexturedMat($"{MatDir}/Mat_90sDesk_LogbookPage.mat", LogbookTexPath, 0.08f),
                MugCeramic = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_90sDesk_MugCeramic.mat", Hex(0xD2CFC6), 0.0f, 0.58f, false, Color.black),
                SwitcherFace = CreateOrUpdateTexturedMat($"{MatDir}/Mat_90sDesk_SwitcherFace.mat", SwitcherFaceTexPath, 0.18f),

                IvoryPlate = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_Electrical_IvoryPlate.mat", Hex(0xD8D2C2), 0.0f, 0.36f, false, Color.black),
                StripBody = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_Electrical_StripBody.mat", Hex(0xB8B3A6), 0.0f, 0.28f, false, Color.black),
                RedSwitchEmissive = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_Electrical_RedSwitchEmissive.mat", new Color(0.88f, 0.14f, 0.08f), 0.0f, 0.55f, true, new Color(1.9f, 0.26f, 0.10f)),
                GreenLedEmissive = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_Electrical_GreenLedEmissive.mat", new Color(0.18f, 0.78f, 0.32f), 0.0f, 0.60f, true, new Color(0.25f, 1.15f, 0.40f)),
                CableBlack = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_Electrical_CableBlack.mat", Hex(0x18191B), 0.0f, 0.26f, false, Color.black),
                CableGrey = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_Electrical_CableGrey.mat", Hex(0x707276), 0.0f, 0.26f, false, Color.black),
                BrassBnc = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_Electrical_BrassBnc.mat", Hex(0xB8A878), 0.78f, 0.52f, false, Color.black),

                CctvScreenLive = CreateOrUpdateLiveCctvMat($"{MatDir}/Mat_CctvScreen_Cam03.mat", Cam03RecepcionTexPath, Cam03TubeMaskTexPath, poweredOn: true),
                CctvScreenStandby = CreateOrUpdateLiveCctvMat($"{MatDir}/Mat_CctvScreen_StandbyOff.mat", null, null, poweredOn: false),
                StandbyAmberLed = CreateOrUpdateUrpLitMat($"{MatDir}/Mat_Monitor_StandbyAmberLed.mat", new Color(0.68f, 0.42f, 0.14f), 0.0f, 0.65f, true, new Color(0.55f, 0.26f, 0.06f))
            };
        }

        private static Material CreateOrUpdateLiveCctvMat(string path, string mainTexPath, string maskTexPath, bool poweredOn)
        {
            Shader cctvShader = Shader.Find("Remanencia/LiveCctvScreen");
            if (cctvShader == null)
            {
                throw new InvalidOperationException("Shader 'Remanencia/LiveCctvScreen' not found. Check compilation.");
            }
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(cctvShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = cctvShader;
            if (!string.IsNullOrEmpty(mainTexPath))
                mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(mainTexPath));
            if (!string.IsNullOrEmpty(maskTexPath))
                mat.SetTexture("_LightMask", AssetDatabase.LoadAssetAtPath<Texture2D>(maskTexPath));
            mat.SetFloat("_Power", poweredOn ? 1f : 0f);
            mat.SetFloat("_Lamp", 1f);
            mat.SetFloat("_Gain", 1f);
            mat.SetFloat("_Gray", 0.86f);
            mat.SetFloat("_Noise", 0.028f);
            mat.SetFloat("_Brightness", 1.15f);
            mat.SetFloat("_ScanlineStrength", 0.045f);
            mat.SetFloat("_VignetteStrength", 0.18f);
            mat.SetFloat("_Curvature", 0.022f);
            mat.SetColor("_NightTint", new Color(0.94f, 1.00f, 0.96f, 1f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureCctvTextureImporter(string assetPath, bool isLinearMask)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = !isLinearMask;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.mipmapEnabled = !isLinearMask;
            imp.maxTextureSize = 2048;
            imp.SaveAndReimport();
        }

        private static Material CreateOrUpdateUrpLitMat(
            string path, Color baseColor, float metallic, float smoothness, bool emissive, Color emissionColor)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = urpLit;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateTexturedMat(string path, string texPath, float smoothness)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = urpLit;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureCrispTextureImporter(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }

        private static void GeneratePhoneLcdTexture(string assetPath)
        {
            const int w = 160, h = 56;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color bg = new Color(0.27f, 0.33f, 0.26f);
            Color fg = new Color(0.08f, 0.11f, 0.08f);
            Color border = new Color(0.18f, 0.22f, 0.18f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, (x < 3 || x >= w - 3 || y < 3 || y >= h - 3) ? border : bg);

            DrawText(tex, "EXT 104  L1", 10, 32, 2, fg);
            DrawText(tex, "STANDBY", 10, 12, 2, fg);
            SaveTex(tex, assetPath);
        }

        private static void GeneratePhoneLabelsTexture(string assetPath)
        {
            const int w = 256, h = 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color bg = new Color(0.16f, 0.18f, 0.20f);
            Color fg = new Color(0.88f, 0.86f, 0.80f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, bg);

            DrawTextCentered(tex, "SPKR", 42, 6, 2, fg);
            DrawTextCentered(tex, "MSG", 128, 6, 2, fg);
            DrawTextCentered(tex, "CALL", 214, 6, 2, fg);
            SaveTex(tex, assetPath);
        }

        private static void GeneratePhoneDirectoryTexture(string assetPath)
        {
            const int w = 96, h = 144;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color paper = new Color(0.86f, 0.83f, 0.75f);
            Color line = new Color(0.45f, 0.43f, 0.39f);
            Color ink = new Color(0.16f, 0.16f, 0.18f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, (y % 36 == 0 || x < 2 || x >= w - 2) ? line : paper);

            DrawText(tex, "RECEPC", 8, 118, 2, ink);
            DrawText(tex, "MANTEN", 8, 82, 2, ink);
            DrawText(tex, "SEGUR", 8, 46, 2, ink);
            DrawText(tex, "EXT-0", 8, 10, 2, ink);
            SaveTex(tex, assetPath);
        }

        private static void GenerateLogbookPageTexture(string assetPath)
        {
            const int w = 160, h = 200;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color paper = new Color(0.87f, 0.84f, 0.77f);
            Color rule = new Color(0.62f, 0.65f, 0.70f);
            Color ink = new Color(0.16f, 0.18f, 0.24f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = paper;
                    if (x == 36) c = new Color(0.72f, 0.46f, 0.46f);
                    else if (y > 16 && y < h - 22 && y % 14 == 0) c = rule;
                    else if (y > 40 && y < h - 38 && (y % 14 >= 5 && y % 14 <= 7) && x > 42 && x < 142)
                    {
                        if (((x * 13 + y * 7) % 11) > 4) c = ink;
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            DrawText(tex, "BITACORA", 42, h - 18, 1, ink);
            SaveTex(tex, assetPath);
        }

        private static void GenerateSwitcherFaceTexture(string assetPath)
        {
            const int w = 224, h = 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color bg = new Color(0.22f, 0.24f, 0.26f);
            Color fg = new Color(0.86f, 0.84f, 0.78f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, bg);

            DrawText(tex, "CH1 CH2 CH3 CH4", 6, 8, 1, fg);
            DrawText(tex, "GAIN BAL", 142, 8, 1, fg);
            SaveTex(tex, assetPath);
        }

        private static void GeneratePhoneKeypadTexture(string assetPath)
        {
            const int w = 120, h = 144;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color well = new Color(0.14f, 0.15f, 0.17f);
            Color key = new Color(0.85f, 0.83f, 0.77f);
            Color keyShadow = new Color(0.62f, 0.60f, 0.55f);
            Color ink = new Color(0.12f, 0.13f, 0.15f);

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, well);

            string[] labels = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "*", "0", "#" };
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    int x0 = 6 + col * 38;
                    int y0 = 108 - row * 34;
                    int kw = 30, kh = 26;
                    for (int dy = 0; dy < kh; dy++)
                        for (int dx = 0; dx < kw; dx++)
                            tex.SetPixel(x0 + dx, y0 + dy, (dy < 3 || dx >= kw - 2) ? keyShadow : key);
                    DrawTextCentered(tex, labels[row * 3 + col], x0 + kw / 2, y0 + 8, 2, ink);
                }
            }
            SaveTex(tex, assetPath);
        }

        private static void GenerateKeyboardKeysTexture(string assetPath)
        {
            const int w = 320, h = 112;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color plate = new Color(0.16f, 0.17f, 0.19f);
            Color keyLight = new Color(0.84f, 0.81f, 0.74f);
            Color keyMod = new Color(0.69f, 0.66f, 0.59f);
            Color keyBevel = new Color(0.50f, 0.48f, 0.43f);
            Color legend = new Color(0.20f, 0.21f, 0.23f);

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, plate);

            void DrawKey(int x0, int y0, int kw, int kh, Color face)
            {
                for (int dy = 0; dy < kh; dy++)
                {
                    for (int dx = 0; dx < kw; dx++)
                    {
                        Color c = (dy < 2 || dx == kw - 1) ? keyBevel : face;
                        tex.SetPixel(x0 + dx, y0 + dy, c);
                    }
                }
                // Tiny top-left legend mark
                if (kw >= 10 && kh >= 10)
                {
                    tex.SetPixel(x0 + 3, y0 + kh - 4, legend);
                    tex.SetPixel(x0 + 4, y0 + kh - 4, legend);
                }
            }

            // Function row (F1-F12)
            for (int i = 0; i < 12; i++)
            {
                int gap = (i >= 4 ? 6 : 0) + (i >= 8 ? 6 : 0);
                DrawKey(6 + i * 14 + gap, 92, 12, 13, keyMod);
            }
            // Esc
            DrawKey(6, 72, 14, 14, keyMod);
            // Main alphanumeric rows (4 rows)
            for (int r = 0; r < 4; r++)
            {
                int ry = 72 - r * 16;
                int offset = r * 4;
                for (int c = 0; c < 13; c++)
                {
                    bool isEdge = (c == 0 && r > 0) || (c == 12);
                    DrawKey(6 + offset + c * 14, ry, 12, 14, isEdge ? keyMod : keyLight);
                }
            }
            // Spacebar row
            DrawKey(6, 8, 22, 14, keyMod);
            DrawKey(30, 8, 18, 14, keyMod);
            DrawKey(50, 8, 92, 14, keyLight);
            DrawKey(144, 8, 18, 14, keyMod);
            DrawKey(164, 8, 22, 14, keyMod);

            // Navigation cluster
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 3; c++)
                    DrawKey(206 + c * 14, 72 - r * 16, 12, 14, keyMod);
            // Arrow keys (inverted-T)
            DrawKey(220, 24, 12, 14, keyMod);
            for (int c = 0; c < 3; c++) DrawKey(206 + c * 14, 8, 12, 14, keyMod);

            // Numpad
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    DrawKey(256 + c * 14, 72 - r * 16, 12, 14, (c == 3 || r == 0) ? keyMod : keyLight);
            DrawKey(256, 8, 26, 14, keyLight);
            DrawKey(284, 8, 12, 14, keyLight);
            DrawKey(298, 8, 12, 14, keyMod);

            SaveTex(tex, assetPath);
        }

        private static void SaveTex(Texture2D tex, string assetPath)
        {
            tex.Apply();
            string fullPath = GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            byte[] png = tex.EncodeToPNG();
            if (!File.Exists(fullPath) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(fullPath), png))
            {
                File.WriteAllBytes(fullPath, png);
            }
            UnityEngine.Object.DestroyImmediate(tex);
        }

        // Minimal 5x7 uppercase bitmap font (self-contained, zero external font dependency)
        private static void DrawTextCentered(Texture2D tex, string text, int centerX, int y, int scale, Color col)
        {
            int width = text.Length * 6 * scale - scale;
            DrawText(tex, text, centerX - width / 2, y, scale, col);
        }

        private static void DrawText(Texture2D tex, string text, int startX, int startY, int scale, Color col)
        {
            int cx = startX;
            foreach (char ch in text)
            {
                string[] g = Glyph5x7(ch);
                for (int row = 0; row < 7; row++)
                {
                    for (int bx = 0; bx < 5; bx++)
                    {
                        if (g[row][bx] != '#') continue;
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int px = cx + bx * scale + sx;
                                int py = startY + (6 - row) * scale + sy;
                                if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                                    tex.SetPixel(px, py, col);
                            }
                    }
                }
                cx += 6 * scale;
            }
        }

        private static string[] Glyph5x7(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'A': return new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" };
                case 'B': return new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." };
                case 'C': return new[] { ".####", "#....", "#....", "#....", "#....", "#....", ".####" };
                case 'D': return new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." };
                case 'E': return new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" };
                case 'G': return new[] { ".####", "#....", "#....", "#.###", "#...#", "#...#", ".###." };
                case 'H': return new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" };
                case 'I': return new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." };
                case 'K': return new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" };
                case 'L': return new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" };
                case 'M': return new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" };
                case 'N': return new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" };
                case 'O': return new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." };
                case 'P': return new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." };
                case 'R': return new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" };
                case 'S': return new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." };
                case 'T': return new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." };
                case 'U': return new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." };
                case 'X': return new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" };
                case 'Y': return new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." };
                case '0': return new[] { ".###.", "#..##", "#.#.#", "#.#.#", "##..#", "#...#", ".###." };
                case '1': return new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." };
                case '2': return new[] { ".###.", "#...#", "....#", "..##.", ".#...", "#....", "#####" };
                case '3': return new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." };
                case '4': return new[] { "#...#", "#...#", "#...#", "#####", "....#", "....#", "....#" };
                case '5': return new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." };
                case '6': return new[] { ".###.", "#....", "####.", "#...#", "#...#", "#...#", ".###." };
                case '7': return new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." };
                case '8': return new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." };
                case '9': return new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." };
                case '*': return new[] { ".....", "#.#.#", ".###.", "#####", ".###.", "#.#.#", "....." };
                case '#': return new[] { ".#.#.", ".#.#.", "#####", ".#.#.", "#####", ".#.#.", ".#.#." };
                case '-': return new[] { ".....", ".....", ".....", ".###.", ".....", ".....", "....." };
                default:  return new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." };
            }
        }

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        private static string GetFullPath(string assetPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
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

        private static GameObject CreatePrimitivePart(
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
            return part;
        }

        private static GameObject CreateMeshPart(string name, Transform parent, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// Strictly read-only Editor helper that captures 5 inspection PNGs into the specified output directory
        /// (passed via environment variable SURVEILLANCE_RENDER_DIR) without modifying the scene.
        /// </summary>
        public static void RenderSurveillanceInspectionViews()
        {
            string outDir = Environment.GetEnvironmentVariable("SURVEILLANCE_RENDER_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                throw new InvalidOperationException("Set SURVEILLANCE_RENDER_DIR env var before calling RenderSurveillanceInspectionViews.");
            }
            Directory.CreateDirectory(outDir);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open scene: {ScenePath}");
            }

            // Close-up of 1990s phone (lower fill intensity so warm beige & button colors render accurately)
            RenderCameraView(Path.Combine(outDir, "01_phone_90s_closeup.png"),
                new Vector3(-15.16f, -48.94f, 14.37f),
                new Vector3(-15.46f, -49.18f, 14.30f), 40f, 1024, 768, fillIntensity: 0.42f);

            // Surveillance desk overview (wider framing capturing all 3 wall monitors + full desk + floor strip)
            RenderCameraView(Path.Combine(outDir, "02_surveillance_desk_overview.png"),
                new Vector3(-13.45f, -48.42f, 15.00f),
                new Vector3(-15.55f, -48.88f, 15.00f), 66f, 1280, 720, fillIntensity: 1.15f);

            // Under-desk view (wall outlet, phone jack, floor power strip with glowing red switch, cables)
            RenderCameraView(Path.Combine(outDir, "03_under_desk_electrical.png"),
                new Vector3(-14.62f, -49.55f, 14.68f),
                new Vector3(-15.74f, -49.84f, 14.84f), 56f, 1280, 720, fillIntensity: 1.15f);

            // 106-B room plaque close-up
            RenderCameraView(Path.Combine(outDir, "04_room_plaque_106B.png"),
                new Vector3(18.18f, -48.40f, 23.45f),
                new Vector3(18.89f, -48.42f, 23.45f), 34f, 800, 480, fillIntensity: 0.85f);

            // North corridor registration ledger paper (106-B)
            RenderCameraView(Path.Combine(outDir, "05_corridor_ledger_106B.png"),
                new Vector3(-3.85f, -48.56f, 27.92f),
                new Vector3(-3.85f, -48.56f, 28.67f), 42f, 800, 600, fillIntensity: 0.85f);

            // Left live CCTV monitor (CAM 03) close-up directly along its angled screen normal
            RenderCameraView(Path.Combine(outDir, "06_monitor_cam03_closeup.png"),
                new Vector3(-15.06f, -48.50f, 14.34f),
                new Vector3(-15.805f, -48.50f, 14.22f), 36f, 1280, 720, fillIntensity: 0.30f);

            // Physical CAM 03 security camera prop mounted in Reception
            RenderCameraView(Path.Combine(outDir, "07_reception_cam03_prop.png"),
                new Vector3(15.20f, -47.72f, 6.62f),
                new Vector3(15.92f, -47.41f, 7.15f), 42f, 1024, 640, fillIntensity: 0.85f);

            // Temporary non-saved CAM 03 lens view of Reception with 3D ladder snapped to its fallen pose
            GameObject ladderGo = GameObject.Find("BackroomsProp_StepLadder");
            RemanenciaReceptionLadderController ladderCtrl = ladderGo != null
                ? ladderGo.GetComponent<RemanenciaReceptionLadderController>()
                : null;
            if (ladderCtrl != null)
            {
                ladderCtrl.ApplyFallenPose();
            }
            RenderCameraView(Path.Combine(outDir, "08_reception_ladder_fallen_cam03view.png"),
                new Vector3(15.70f, -47.52f, 7.15f),
                new Vector3(5.50f, -49.15f, 7.15f), 54f, 1280, 720, fillIntensity: 0.90f);
            if (ladderCtrl != null)
            {
                ladderCtrl.RestoreStandingPose();
            }

            // Room 106-B "Threshold of Trust" portal inspection (Day, Night, and Angled Parallax)
            GameObject portalPlaneGo = GameObject.Find("Threshold_OvercastDaylightPlane");
            RemanenciaJuarezPortalController portalCtrl = portalPlaneGo != null
                ? portalPlaneGo.GetComponent<RemanenciaJuarezPortalController>()
                : null;
            if (portalCtrl != null)
            {
                // Day preview (straight on from inside Room 106-B)
                portalCtrl.SetTimeOfDayOverrideForPreview(nightBlend: 0.0f, goldenHour: 0.0f, proximity01: 0.45f);
                RenderCameraView(Path.Combine(outDir, "09_portal_106B_day.png"),
                    new Vector3(20.60f, -48.55f, 22.40f),
                    new Vector3(24.49f, -48.80f, 22.40f), 54f, 1280, 720, fillIntensity: 0.35f);

                // Night preview (straight on from inside Room 106-B)
                portalCtrl.SetTimeOfDayOverrideForPreview(nightBlend: 1.0f, goldenHour: 0.0f, proximity01: 0.70f);
                RenderCameraView(Path.Combine(outDir, "10_portal_106B_night.png"),
                    new Vector3(20.60f, -48.55f, 22.40f),
                    new Vector3(24.49f, -48.80f, 22.40f), 54f, 1280, 720, fillIntensity: 0.30f);

                // Angled parallax preview (offset South near the bed looking diagonally into doorway, Day)
                portalCtrl.SetTimeOfDayOverrideForPreview(nightBlend: 0.0f, goldenHour: 0.35f, proximity01: 0.75f);
                RenderCameraView(Path.Combine(outDir, "11_portal_106B_angled_parallax.png"),
                    new Vector3(21.65f, -48.55f, 21.15f),
                    new Vector3(24.49f, -48.82f, 22.40f), 54f, 1280, 720, fillIntensity: 0.35f);

                portalCtrl.ClearPreviewOverride();
            }

            // Main Entrance blocked door smoked glass preview (Day & Night) + empty Room 106-B with mirror only
            GameObject entGlassGo = GameObject.Find("InteriorEntrance_GlassPane_Unified");
            RemanenciaJuarezPortalController entPortalCtrl = entGlassGo != null
                ? entGlassGo.GetComponent<RemanenciaJuarezPortalController>()
                : null;
            if (entPortalCtrl != null)
            {
                entPortalCtrl.SetTimeOfDayOverrideForPreview(nightBlend: 0.0f, goldenHour: 0.0f, proximity01: 0.55f);
                RenderCameraView(Path.Combine(outDir, "12_entrance_smoked_glass_day.png"),
                    new Vector3(17.10f, -48.55f, 8.80f),
                    new Vector3(19.80f, -48.75f, 8.80f), 54f, 1280, 720, fillIntensity: 0.50f);

                entPortalCtrl.SetTimeOfDayOverrideForPreview(nightBlend: 1.0f, goldenHour: 0.0f, proximity01: 0.55f);
                RenderCameraView(Path.Combine(outDir, "13_entrance_smoked_glass_night.png"),
                    new Vector3(17.10f, -48.55f, 8.80f),
                    new Vector3(19.80f, -48.75f, 8.80f), 54f, 1280, 720, fillIntensity: 0.45f);

                entPortalCtrl.ClearPreviewOverride();
            }

            if (portalCtrl != null)
            {
                portalCtrl.SetTimeOfDayOverrideForPreview(nightBlend: 0.0f, goldenHour: 0.0f, proximity01: 0.50f);
            }
            RenderCameraView(Path.Combine(outDir, "14_room106B_cleared_mirror_only.png"),
                new Vector3(19.85f, -48.45f, 20.85f),
                new Vector3(22.40f, -48.75f, 23.60f), 64f, 1280, 720, fillIntensity: 0.85f);
            if (portalCtrl != null)
            {
                portalCtrl.ClearPreviewOverride();
            }

            // Concealed 106-B corridor entrance camouflage: far approach vs close reveal
            RenderCameraView(Path.Combine(outDir, "15_concealed_opening_far.png"),
                new Vector3(11.40f, -48.40f, 27.65f),
                new Vector3(16.00f, -48.55f, 27.60f), 56f, 1280, 720, fillIntensity: 0.45f);
            RenderCameraView(Path.Combine(outDir, "16_concealed_opening_close.png"),
                new Vector3(16.45f, -48.45f, 27.65f),
                new Vector3(17.55f, -48.65f, 23.80f), 62f, 1280, 720, fillIntensity: 0.55f);

            Debug.Log($"[HousekeepingSurveillanceStationMigration] Rendered 16 inspection views to {outDir}");
        }

        [MenuItem("MyVirtualCommunity/Remanencia/Apply Room 106-B Juarez Portal")]
        public static void ApplyJuarezPortalUpgradeToBackroomsScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new InvalidOperationException($"Failed to open scene: {ScenePath}");
            ApplyJuarezPortalUpgradeInOpenScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"Failed to save scene: {ScenePath}");
            AssetDatabase.SaveAssets();
        }

        private static void ApplyJuarezPortalUpgradeInOpenScene()
        {
            const string portalTexDir = "Assets/Textures/Environment/Portal";
            const string portalMatDir = "Assets/Settings/Portal";
            const string dayTexPath = portalTexDir + "/T_Remanencia_Portal_Juarez_Day.jpg";
            const string nightTexPath = portalTexDir + "/T_Remanencia_Portal_Juarez_Night.jpg";
            const string portalMatPath = portalMatDir + "/Mat_Remanencia_JuarezPortal.mat";
            const string spillMatPath = portalMatDir + "/Mat_Remanencia_PortalFloorSpill.mat";

            Directory.CreateDirectory(GetFullPath(portalMatDir));
            AssetDatabase.Refresh();
            ConfigureCctvTextureImporter(dayTexPath, isLinearMask: false);
            ConfigureCctvTextureImporter(nightTexPath, isLinearMask: false);

            Texture2D dayTex = AssetDatabase.LoadAssetAtPath<Texture2D>(dayTexPath);
            Texture2D nightTex = AssetDatabase.LoadAssetAtPath<Texture2D>(nightTexPath);
            if (dayTex == null || nightTex == null)
            {
                throw new InvalidOperationException($"Missing portal textures: day={dayTex != null}, night={nightTex != null}");
            }

            Shader portalShader = Shader.Find("Remanencia/JuarezThresholdPortal");
            if (portalShader == null)
            {
                throw new InvalidOperationException("Shader 'Remanencia/JuarezThresholdPortal' not found. Check compilation.");
            }
            Shader spillShader = Shader.Find("Remanencia/PortalFloorSpill");
            if (spillShader == null)
            {
                throw new InvalidOperationException("Shader 'Remanencia/PortalFloorSpill' not found. Check compilation.");
            }

            Material portalMat = AssetDatabase.LoadAssetAtPath<Material>(portalMatPath);
            if (portalMat == null)
            {
                portalMat = new Material(portalShader);
                AssetDatabase.CreateAsset(portalMat, portalMatPath);
            }
            portalMat.shader = portalShader;
            portalMat.SetTexture("_DayTex", dayTex);
            portalMat.SetTexture("_NightTex", nightTex);
            portalMat.SetFloat("_NightBlend", 0f);
            portalMat.SetFloat("_GoldenHour", 0f);
            portalMat.SetFloat("_Proximity01", 0f);
            portalMat.SetFloat("_ParallaxStrength", 0.14f);
            portalMat.SetFloat("_HorizontalSliceWidth", 0.38f);
            portalMat.SetFloat("_FlipX", 0f);
            portalMat.SetFloat("_ShimmerAmp", 0.0024f);
            portalMat.SetFloat("_MistDensity", 0.44f);
            portalMat.SetFloat("_Exposure", 1.12f);
            EditorUtility.SetDirty(portalMat);

            Material spillMat = AssetDatabase.LoadAssetAtPath<Material>(spillMatPath);
            if (spillMat == null)
            {
                spillMat = new Material(spillShader);
                AssetDatabase.CreateAsset(spillMat, spillMatPath);
            }
            spillMat.shader = spillShader;
            spillMat.SetColor("_SpillColor", new Color(0.98f, 0.95f, 0.86f, 1f));
            spillMat.SetFloat("_Intensity", 0.34f);
            EditorUtility.SetDirty(spillMat);

            GameObject thresholdGroupGo = GameObject.Find("Room111B_ThresholdOfTrust");
            if (thresholdGroupGo == null)
            {
                throw new InvalidOperationException("Missing Room111B_ThresholdOfTrust group in scene.");
            }
            Transform thresholdGroup = thresholdGroupGo.transform;

            Transform planeTr = thresholdGroup.Find("Threshold_OvercastDaylightPlane");
            if (planeTr == null)
            {
                throw new InvalidOperationException("Missing Threshold_OvercastDaylightPlane under Room111B_ThresholdOfTrust.");
            }

            MeshRenderer planeMr = planeTr.GetComponent<MeshRenderer>();
            if (planeMr != null)
            {
                planeMr.sharedMaterial = portalMat;
                EditorUtility.SetDirty(planeMr);
            }

            // Remove old floor spill if re-running, then recreate cleanly as a sibling inside Room111B_ThresholdOfTrust
            Transform oldSpill = thresholdGroup.Find("Threshold_FloorLightSpill");
            if (oldSpill != null) UnityEngine.Object.DestroyImmediate(oldSpill.gameObject);

            GameObject spillGo = CreatePrimitivePart(
                "Threshold_FloorLightSpill",
                PrimitiveType.Quad,
                thresholdGroup,
                new Vector3(0f, 0f, 0f),
                Quaternion.identity,
                new Vector3(1.44f, 2.22f, 1f),
                spillMat,
                keepCollider: false);
            // World-space flush floor spill right in front of doorway sill (X=24.49 -> 22.27, Y=-49.991)
            spillGo.transform.position = new Vector3(23.38f, -49.991f, 22.40f);
            spillGo.transform.rotation = Quaternion.Euler(90f, 90f, 0f);
            spillGo.transform.localScale = new Vector3(1.44f, 2.22f, 1f);

            var ctrl = planeTr.GetComponent<RemanenciaJuarezPortalController>();
            if (ctrl == null) ctrl = planeTr.gameObject.AddComponent<RemanenciaJuarezPortalController>();
            ctrl.ConfigureForSetup(planeMr, spillGo.GetComponent<MeshRenderer>(), dayTex, nightTex);
            EditorUtility.SetDirty(ctrl);

            // Also apply smoked-glass Av. Juárez view to the permanently blocked Main Entrance door
            // (reusing the exact same two Day/Night textures & existing Remanencia_Entrance_OneWayGlass.mat asset!)
            const string oneWayMatPath = BackroomsLevel1Builder.EntranceOneWayGlassMatPath;
            Material smokedMat = AssetDatabase.LoadAssetAtPath<Material>(oneWayMatPath);
            if (smokedMat != null)
            {
                smokedMat.shader = portalShader;
                smokedMat.SetTexture("_DayTex", dayTex);
                smokedMat.SetTexture("_NightTex", nightTex);
                smokedMat.SetFloat("_NightBlend", 0f);
                smokedMat.SetFloat("_GoldenHour", 0f);
                smokedMat.SetFloat("_Proximity01", 0.55f);
                smokedMat.SetFloat("_ParallaxStrength", 0.12f);
                smokedMat.SetFloat("_HorizontalSliceWidth", 0.44f);
                smokedMat.SetFloat("_FlipX", 0f);
                smokedMat.SetFloat("_ShimmerAmp", 0f);
                smokedMat.SetFloat("_MistDensity", 0.12f);
                smokedMat.SetFloat("_Exposure", 0.78f);
                smokedMat.SetFloat("_SmokedGlass", 1.0f);
                smokedMat.SetFloat("_GlassDirt", 0.55f);
                EditorUtility.SetDirty(smokedMat);
            }

            GameObject entGlassGo = GameObject.Find("InteriorEntrance_GlassPane_Unified");
            if (entGlassGo != null)
            {
                MeshRenderer entMr = entGlassGo.GetComponent<MeshRenderer>();
                if (entMr != null && smokedMat != null)
                {
                    entMr.sharedMaterial = smokedMat;
                    EditorUtility.SetDirty(entMr);
                }
                var entCtrl = entGlassGo.GetComponent<RemanenciaJuarezPortalController>();
                if (entCtrl == null) entCtrl = entGlassGo.AddComponent<RemanenciaJuarezPortalController>();
                entCtrl.ConfigureForSmokedGlassEntrance(entMr, dayTex, nightTex);
                EditorUtility.SetDirty(entCtrl);
            }

            // Clear Room 106-B furniture, keeping ONLY FloorFinish and WallMirror
            GameObject furnGroupGo = GameObject.Find("Room111B_FurnitureAndFinishes");
            if (furnGroupGo != null)
            {
                string[] retiredFurn =
                {
                    "Room111B_Furn_DoubleBed",
                    "Room111B_Furn_BedsideW",
                    "Room111B_Furn_BedsideE",
                    "Room111B_Furn_Wardrobe",
                    "Room111B_Furn_Desk",
                    "Room111B_Furn_Chair"
                };
                int removed = 0;
                for (int i = 0; i < retiredFurn.Length; i++)
                {
                    Transform t = furnGroupGo.transform.Find(retiredFurn[i]);
                    if (t != null)
                    {
                        UnityEngine.Object.DestroyImmediate(t.gameObject);
                        removed++;
                    }
                }
                bool hasMirror = furnGroupGo.transform.Find("Room111B_Furn_WallMirror") != null;
                bool hasFloor = furnGroupGo.transform.Find("Room111B_Interior_FloorFinish") != null;
                Debug.Log($"[HousekeepingSurveillanceStationMigration] Room 106-B cleanup: removed={removed}, hasMirror={hasMirror}, hasFloor={hasFloor}");
            }

            // Remove dark floor strip inside Room 106-B (Threshold_FloorSeam) while keeping Threshold_SillPlate
            Transform oldFloorSeam = thresholdGroup.Find("Threshold_FloorSeam");
            if (oldFloorSeam != null)
            {
                UnityEngine.Object.DestroyImmediate(oldFloorSeam.gameObject);
            }

            // Camouflage concealed 106-B corridor entrance & align concrete wall/floor patterns in world space
            ApplyConcealed106BEntranceCamouflage();

            // Regenerate 106-B room register texture (106-B at top, plain ink) & remove [E] interaction popup
            Sync106BAssetsAndSceneLore();

            Debug.Log("[HousekeepingSurveillanceStationMigration] Room 106-B Juarez Threshold Portal & Main Entrance smoked glass applied.");
        }

        private static void ApplyConcealed106BEntranceCamouflage()
        {
            const string meshOutDir = "Assets/Meshes/Remanencia/ConcealedOpening";
            Directory.CreateDirectory(GetFullPath(meshOutDir));

            // 1. Delete dark doorway frame strips & floor expansion seam cue
            GameObject openingGo = GameObject.Find("Room111B_ConcealedOpening");
            if (openingGo != null)
            {
                string[] retiredParts =
                {
                    "Room111B_Opening_RevealS",
                    "Room111B_Opening_RevealN",
                    "Room111B_Opening_RevealTop",
                    "Room111B_Opening_FloorJointCue"
                };
                int removed = 0;
                for (int i = 0; i < retiredParts.Length; i++)
                {
                    Transform t = openingGo.transform.Find(retiredParts[i]);
                    if (t != null)
                    {
                        UnityEngine.Object.DestroyImmediate(t.gameObject);
                        removed++;
                    }
                }
                Debug.Log($"[HousekeepingSurveillanceStationMigration] Concealed 106-B opening frame cleanup: removed={removed}");
            }

            // 2. Apply world-space aligned concrete wall UVs so formwork seams align across outer wall, transom, and baffle
            //    Backrooms_YellowWallpaper.mat has _BaseMap tiling (1.25, 1.0); texture has 4 H rows x 2 staggered V cols per repeat.
            //    Vertical repeat 2.933333m puts v=0.75 exactly on Y=-47.80 (transom bottom edge).
            //    Horizontal divisor 4.0m * (1/1.25) = 3.20m per repeat -> each 256px panel = 1.60m (Z=26.80..28.40).
            Func<Vector3, Vector3, Vector2> wallWorldUv = (wp, wn) =>
            {
                if (Mathf.Abs(wn.x) > 0.5f)
                    return new Vector2((wp.z - 26.80f) / 4.0f, (wp.y + 50.0f) / 2.933333f);
                if (Mathf.Abs(wn.z) > 0.5f)
                    return new Vector2((wp.x - 16.0f) / 4.0f, (wp.y + 50.0f) / 2.933333f);
                // Keep horizontal underside/top faces centered in mid-slab concrete (away from y<104 lowerDust tint)
                return new Vector2((wp.z - 26.80f) / 4.0f, 0.5f + (wp.x - 16.0f) / 4.0f);
            };

            (string objName, string assetName)[] wallTargets =
            {
                ("NorthWing_OuterWall_East", "Wall_NorthWingOuterEast.asset"),
                ("Room111B_OuterWallEast_NorthStub", "Wall_Room111BNorthStub.asset"),
                ("Room111B_Opening_Transom", "Wall_Room111BTransom.asset"),
                ("Room111B_ConcealedBaffle_Wall", "Wall_Room111BBaffle.asset"),
                ("Room111B_Opening_NorthSeal", "Wall_Room111BNorthSeal.asset")
            };
            for (int i = 0; i < wallTargets.Length; i++)
            {
                GameObject go = GameObject.Find(wallTargets[i].objName);
                if (go == null)
                {
                    Debug.LogWarning($"[HousekeepingSurveillanceStationMigration] Missing wall target: {wallTargets[i].objName}");
                    continue;
                }
                AssignWorldAlignedBoxMesh(go, $"{meshOutDir}/{wallTargets[i].assetName}", wallWorldUv);
            }

            // 3. Match Room111B_EastCorr_FloorSlab UVs to NorthWing_FloorSlab's exact world-space UV projection
            GameObject refFloor = GameObject.Find("NorthWing_FloorSlab");
            GameObject eastFloor = GameObject.Find("Room111B_EastCorr_FloorSlab");
            if (refFloor != null && eastFloor != null)
            {
                MeshFilter refMf = refFloor.GetComponent<MeshFilter>();
                Mesh refMesh = refMf != null ? refMf.sharedMesh : null;
                if (refMesh != null)
                {
                    Vector3[] rVerts = refMesh.vertices;
                    Vector3[] rNorms = refMesh.normals;
                    Vector2[] rUvs = refMesh.uv;

                    Vector3 originPos = Vector3.zero;
                    Vector2 originUv = Vector2.zero;
                    Vector3 xPos = Vector3.zero;
                    Vector2 xUv = Vector2.zero;
                    Vector3 zPos = Vector3.zero;
                    Vector2 zUv = Vector2.zero;
                    bool hasOrigin = false, hasX = false, hasZ = false;

                    // Collect top-face vertices of NorthWing_FloorSlab
                    var topPts = new System.Collections.Generic.List<(Vector3 wp, Vector2 uv)>(4);
                    for (int i = 0; i < rVerts.Length; i++)
                    {
                        Vector3 wn = refFloor.transform.TransformDirection(rNorms[i]).normalized;
                        if (wn.y > 0.5f)
                        {
                            topPts.Add((refFloor.transform.TransformPoint(rVerts[i]), rUvs[i]));
                        }
                    }

                    if (topPts.Count >= 3)
                    {
                        originPos = topPts[0].wp;
                        originUv = topPts[0].uv;
                        hasOrigin = true;
                        for (int i = 1; i < topPts.Count; i++)
                        {
                            Vector3 d = topPts[i].wp - originPos;
                            if (!hasX && Mathf.Abs(d.x) > 0.1f && Mathf.Abs(d.z) < 0.05f)
                            {
                                xPos = topPts[i].wp;
                                xUv = topPts[i].uv;
                                hasX = true;
                            }
                            else if (!hasZ && Mathf.Abs(d.z) > 0.1f && Mathf.Abs(d.x) < 0.05f)
                            {
                                zPos = topPts[i].wp;
                                zUv = topPts[i].uv;
                                hasZ = true;
                            }
                        }
                    }

                    if (hasOrigin && hasX && hasZ)
                    {
                        Vector2 dUvDx = (xUv - originUv) / (xPos.x - originPos.x);
                        Vector2 dUvDz = (zUv - originUv) / (zPos.z - originPos.z);

                        Func<Vector3, Vector3, Vector2> floorWorldUv = (wp, wn) =>
                        {
                            Vector2 proj = originUv + (wp.x - originPos.x) * dUvDx + (wp.z - originPos.z) * dUvDz;
                            if (Mathf.Abs(wn.y) > 0.5f) return proj;
                            return new Vector2(proj.x, wp.y * 0.2f);
                        };
                        AssignWorldAlignedBoxMesh(eastFloor, $"{meshOutDir}/Floor_Room111BEastCorr.asset", floorWorldUv);
                    }
                    else
                    {
                        Debug.LogWarning("[HousekeepingSurveillanceStationMigration] Could not derive top-face UV basis from NorthWing_FloorSlab.");
                    }
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static void AssignWorldAlignedBoxMesh(
            GameObject target, string assetPath, Func<Vector3, Vector3, Vector2> worldUvFunc)
        {
            MeshFilter mf = target.GetComponent<MeshFilter>();
            if (mf == null) return;

            GameObject tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh baseCube = tempCube.GetComponent<MeshFilter>().sharedMesh;
            Mesh newMesh = UnityEngine.Object.Instantiate(baseCube);
            UnityEngine.Object.DestroyImmediate(tempCube);

            newMesh.name = Path.GetFileNameWithoutExtension(assetPath);
            Vector3[] verts = newMesh.vertices;
            Vector3[] norms = newMesh.normals;
            Vector2[] uvs = new Vector2[verts.Length];

            Transform tr = target.transform;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 wp = tr.TransformPoint(verts[i]);
                Vector3 wn = tr.TransformDirection(norms[i]).normalized;
                uvs[i] = worldUvFunc(wp, wn);
            }
            newMesh.uv = uvs;

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(newMesh, assetPath);
                existing = newMesh;
            }
            else
            {
                EditorUtility.CopySerialized(newMesh, existing);
                UnityEngine.Object.DestroyImmediate(newMesh);
                EditorUtility.SetDirty(existing);
            }

            mf.sharedMesh = existing;
            EditorUtility.SetDirty(mf);
        }

        private static void CopyIfSourceExists(string srcPath, string dstAssetPath)
        {
            string dstFull = GetFullPath(dstAssetPath);
            if (!File.Exists(dstFull) && File.Exists(srcPath))
            {
                File.Copy(srcPath, dstFull, overwrite: false);
            }
        }

        private static void RenderCameraView(string filePath, Vector3 pos, Vector3 lookAt, float fov, int width, int height, float fillIntensity = 1.0f)
        {
            GameObject camGo = new GameObject("Temp_InspectionCamera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.10f, 0.10f, 1f);
            camGo.transform.position = pos;
            camGo.transform.LookAt(lookAt, Vector3.up);

            // Temporary inspection fill light so dark under-desk/corridor corners are clearly readable in screenshot (NOT saved!)
            GameObject fillGo = new GameObject("Temp_InspectionFill");
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 8f;
            fill.intensity = fillIntensity;
            fill.color = new Color(1.0f, 0.96f, 0.88f);
            fillGo.transform.position = pos + Vector3.up * 0.15f;

            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prev = RenderTexture.active;
            cam.targetTexture = rt;
            RenderTexture.active = rt;
            cam.Render();

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = prev;
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(fillGo);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
