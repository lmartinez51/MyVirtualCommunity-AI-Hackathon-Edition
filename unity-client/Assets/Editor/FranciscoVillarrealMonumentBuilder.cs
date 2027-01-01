using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UColor = UnityEngine.Color;
using GColor = System.Drawing.Color;
using GFont = System.Drawing.Font;
using GFontStyle = System.Drawing.FontStyle;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent builder for the life-size Monumento a Francisco Villarreal Torres
    /// on the SE corner bulb-out of Av. Benito Juárez × Calle Azucenas, aligned straight
    /// North–South (facing due West) inline with the West wall of Juarez Race &amp; Sports:
    ///   - Architectural warm taupe/olive concrete backdrop wall + right wing + protruding left bench
    ///   - Tall polished black granite biographical stele with high-res verbatim engraved text &amp; sponsors
    ///   - Continuous sculpted cast-bronze statue built from lofted/spline-swept organic meshes
    ///     (NO primitive spheres/boxes torso or limbs) seated on a slender metal chair.
    /// </summary>
    public static class FranciscoVillarrealMonumentBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string RootName = "Monument_FranciscoVillarrealTorres_Root";
        private const string TexDir = "Assets/GeneratedTextures";
        private const string MatDir = "Assets/Settings";
        private const string PlaqueTexPath = "Assets/GeneratedTextures/Monument_FranciscoVillarreal_Plaque.png";

        // Straight North–South placement matching user's red rectangle inline with Juarez Race & Sports (X=12.00)
        // Local +Z faces due WEST (-1, 0, 0). In Unity left-handed coords, viewer standing at +Z looking -Z has:
        //   +X on viewer's LEFT (due NORTH: bench & statue, max Z = -39.95 + 2.08 = -37.87m, clear of ramp back -37.76m!)
        //   -X on viewer's RIGHT (due SOUTH: tall black granite stele & right wall wing, min Z = -41.85m)
        public const float BaseY = 0.200f;
        // Front West face of taupe wall (local Z = 0) sits at EXACT X = 12.00m, flush with Juarez Race & Sports!
        public static readonly Vector3 MonumentPos = new Vector3(12.00f, BaseY, -39.95f);
        public const float MonumentYawDeg = -90f;

        [MenuItem("MyVirtualCommunity/South Azucenas/Rebuild Francisco Villarreal Monument")]
        public static void RebuildAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[FranciscoVillarrealMonumentBuilder] Failed to open scene: {ScenePath}");
                return;
            }
            BuildInOpenScene();
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[FranciscoVillarrealMonumentBuilder] Saved BorderCorridorScene cleanly.");
        }

        public static void BuildInOpenScene()
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            EnsureDir(TexDir);
            EnsureDir(MatDir);

            GeneratePlaqueTexture(PlaqueTexPath);
            AssetDatabase.ImportAsset(PlaqueTexPath, ImportAssetOptions.ForceUpdate);
            ConfigurePlaqueTextureImporter(PlaqueTexPath);

            // Dignified matte patinated bronze & architectural materials (zero grazing white Fresnel rim)
            Material taupeWallMat = GetOrCreateMat($"{MatDir}/SE1_Monument_TaupeWall.mat",
                new UColor(0.50f, 0.49f, 0.42f), smoothness: 0.04f, metallic: 0.0f);
            Material graniteMat = GetOrCreateMat($"{MatDir}/SE1_Monument_BlackGranite.mat",
                new UColor(0.08f, 0.085f, 0.09f), smoothness: 0.08f, metallic: 0.0f);
            Material graniteBarMat = GetOrCreateMat($"{MatDir}/SE1_Monument_GraniteHeaderBar.mat",
                new UColor(0.14f, 0.145f, 0.15f), smoothness: 0.08f, metallic: 0.0f);
            Material bronzeMainMat = GetOrCreateMat($"{MatDir}/SE1_Monument_BronzeMain.mat",
                new UColor(0.36f, 0.30f, 0.22f), smoothness: 0.05f, metallic: 0.0f);
            Material bronzeHiMat = GetOrCreateMat($"{MatDir}/SE1_Monument_BronzeHighlight.mat",
                new UColor(0.52f, 0.44f, 0.32f), smoothness: 0.06f, metallic: 0.0f);
            Material bronzeDarkMat = GetOrCreateMat($"{MatDir}/SE1_Monument_BronzeDark.mat",
                new UColor(0.20f, 0.17f, 0.13f), smoothness: 0.04f, metallic: 0.0f);
            Material lensDarkMat = GetOrCreateMat($"{MatDir}/SE1_Monument_LensDark.mat",
                new UColor(0.10f, 0.11f, 0.12f), smoothness: 0.06f, metallic: 0.0f);
            Material plaqueFaceMat = GetOrCreateTexMat($"{MatDir}/SE1_Monument_PlaqueFace.mat", PlaqueTexPath, smoothness: 0.06f);

            GameObject root = new GameObject(RootName);
            root.transform.position = MonumentPos;
            root.transform.rotation = Quaternion.Euler(0f, MonumentYawDeg, 0f);

            // =================================================================
            // 1. ARCHITECTURAL TAUPE/OLIVE CONCRETE BACKDROP WALL & BENCH
            // =================================================================
            GameObject archGrp = new GameObject("Monument_BackdropWall_And_Bench");
            archGrp.transform.SetParent(root.transform, false);

            // Main north backdrop wall (behind bench & seated bronze statue)
            CreateBoxBounds("Monument_Wall_MainLeft", archGrp.transform,
                -0.35f, 1.65f, 0.00f, 2.00f, -0.42f, 0.00f, taupeWallMat, addCollider: true, twoSidedShadows: true);

            // Right wall wing (south of black granite stele, ending cleanly at local X = -1.90 -> world Z = -41.85)
            CreateBoxBounds("Monument_Wall_RightWing", archGrp.transform,
                -1.90f, -1.45f, 0.00f, 2.00f, -0.42f, 0.00f, taupeWallMat, addCollider: true, twoSidedShadows: true);

            // Integrated low concrete bench (ends cleanly at local X = +2.08 -> world Z = -37.87, 11cm clear of ramp)
            CreateBoxBounds("Monument_Concrete_Bench", archGrp.transform,
                1.00f, 2.08f, 0.00f, 0.46f, -0.42f, 0.58f, taupeWallMat, addCollider: true);

            // =================================================================
            // 2. TALL POLISHED BLACK GRANITE BIOGRAPHICAL STELE
            // =================================================================
            GameObject steleGrp = new GameObject("Monument_Granite_Stele");
            steleGrp.transform.SetParent(root.transform, false);

            CreateBoxBounds("Monument_Stele_Body", steleGrp.transform,
                -1.45f, -0.35f, 0.00f, 2.38f, -0.42f, 0.16f, graniteMat, addCollider: true, twoSidedShadows: true);
            CreateBoxBounds("Monument_Stele_BaseTrim", steleGrp.transform,
                -1.45f, -0.35f, 0.00f, 0.06f, 0.16f, 0.19f, graniteBarMat, addCollider: false);

            GameObject plaqueQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plaqueQuad.name = "Monument_Stele_PlaqueQuad";
            plaqueQuad.transform.SetParent(steleGrp.transform, false);
            plaqueQuad.transform.localPosition = new Vector3(-0.90f, 1.19f, 0.168f);
            plaqueQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            plaqueQuad.transform.localScale = new Vector3(1.06f, 2.32f, 1f);
            if (plaqueQuad.TryGetComponent<Renderer>(out var pr))
            {
                pr.sharedMaterial = plaqueFaceMat;
                pr.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (plaqueQuad.TryGetComponent<Collider>(out var pc)) UnityEngine.Object.DestroyImmediate(pc);

            CreateBoxBounds("Monument_Stele_NameBar_Top", steleGrp.transform,
                -1.36f, -0.44f, 2.23f, 2.25f, 0.16f, 0.188f, graniteBarMat, addCollider: false);
            CreateBoxBounds("Monument_Stele_NameBar_Bot", steleGrp.transform,
                -1.36f, -0.44f, 2.09f, 2.11f, 0.16f, 0.188f, graniteBarMat, addCollider: false);

            // =================================================================
            // 3. SCULPTED CAST-BRONZE STATUE (CONTINUOUS LOFTED/SWEPT MESHES)
            // =================================================================
            BuildSculptedBronzeStatue(root.transform, bronzeMainMat, bronzeHiMat, bronzeDarkMat, lensDarkMat);

            Debug.Log("[FranciscoVillarrealMonumentBuilder] Built straight West-facing Monumento a Francisco Villarreal Torres with sculpted lofted meshes.");
        }

        // =========================================================================
        // CONTINUOUS SCULPTED CAST-BRONZE STATUE
        // =========================================================================

        private static void BuildSculptedBronzeStatue(
            Transform root, Material bronzeMain, Material bronzeHi, Material bronzeDark, Material lensDark)
        {
            // Pivot sits at (0.64, 0, 0.30) rotated -12° around Y so Don Francisco faces West-Southwest
            // (world yaw = -102°) while the backdrop wall & granite stele remain straight North–South (-90°).
            GameObject statue = new GameObject("Monument_Bronze_Statue_FranciscoVillarreal");
            statue.transform.SetParent(root, false);
            statue.transform.localPosition = new Vector3(0.64f, 0f, 0.30f);
            statue.transform.localRotation = Quaternion.Euler(0f, -12f, 0f);

            const float sx = 0f;

            // Single clean enclosing BoxCollider (relative to statue pivot)
            BoxCollider col = statue.AddComponent<BoxCollider>();
            col.center = new Vector3(0.08f, 0.65f, 0.16f);
            col.size = new Vector3(0.95f, 1.30f, 0.80f);

            // --- Slender 4-legged metal chair (Y = 0.00 .. 0.45m, centered at pivot Z = -0.03) ---
            const float chairW = 0.40f;
            const float chairD = 0.38f;
            const float chairZ = -0.03f;
            float legX = chairW * 0.45f;
            float legZ0 = chairZ - chairD * 0.45f;
            float legZ1 = chairZ + chairD * 0.45f;
            CreateBox("Chair_Seat", statue.transform, new Vector3(sx, 0.44f, chairZ), new Vector3(chairW, 0.028f, chairD), bronzeDark);
            CreateBox("Chair_Leg_FL", statue.transform, new Vector3(sx + legX, 0.22f, legZ1), new Vector3(0.020f, 0.44f, 0.020f), bronzeDark);
            CreateBox("Chair_Leg_FR", statue.transform, new Vector3(sx - legX, 0.22f, legZ1), new Vector3(0.020f, 0.44f, 0.020f), bronzeDark);
            CreateBox("Chair_Leg_BL", statue.transform, new Vector3(sx + legX, 0.22f, legZ0), new Vector3(0.020f, 0.44f, 0.020f), bronzeDark);
            CreateBox("Chair_Leg_BR", statue.transform, new Vector3(sx - legX, 0.22f, legZ0), new Vector3(0.020f, 0.44f, 0.020f), bronzeDark);
            CreateStrut("Chair_Cross_Front", statue.transform, new Vector3(sx - legX, 0.19f, legZ1 - 0.05f), new Vector3(sx + legX, 0.19f, legZ1 - 0.05f), 0.014f, bronzeDark);
            CreateStrut("Chair_Cross_DiagL", statue.transform, new Vector3(sx + legX, 0.14f, legZ0), new Vector3(sx + legX, 0.28f, legZ1), 0.014f, bronzeDark);
            CreateStrut("Chair_Cross_DiagR", statue.transform, new Vector3(sx - legX, 0.14f, legZ0), new Vector3(sx - legX, 0.28f, legZ1), 0.014f, bronzeDark);

            // Offset wrapper so lofted torso/limbs written around Z=+0.30 sit cleanly at pivot Z=0.00
            GameObject fig = new GameObject("Statue_Figure_MeshGroup");
            fig.transform.SetParent(statue.transform, false);
            fig.transform.localPosition = new Vector3(0f, 0f, -0.30f);

            // --- 1. Continuous Lofted Torso & Open Tailored Blazer ---
            Mesh torsoMesh = BuildLoftedTorsoAndBlazerMesh(sx);
            CreateMeshChild("Statue_Lofted_TorsoBlazer", fig.transform, torsoMesh, bronzeMain);

            // Recessed turtleneck sweater panel nested cleanly inside the blazer V-opening + ribbed high collar
            Mesh turtleMesh = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(sx, 0.56f, 0.345f),
                    new Vector3(sx, 0.72f, 0.355f),
                    new Vector3(sx, 0.89f, 0.335f),
                    new Vector3(sx, 1.00f, 0.295f),
                    new Vector3(sx, 1.06f, 0.268f),
                    new Vector3(sx, 1.105f, 0.265f)
                },
                new[]
                {
                    new Vector2(0.088f, 0.055f),
                    new Vector2(0.095f, 0.062f),
                    new Vector2(0.084f, 0.058f),
                    new Vector2(0.075f, 0.068f),
                    new Vector2(0.072f, 0.070f),
                    new Vector2(0.068f, 0.068f)
                },
                radialSegs: 18, samplesPerSeg: 4, foldAmp: 0.018f, foldFreq: 7, capStart: true, capEnd: true);
            CreateMeshChild("Statue_Turtleneck_And_Collar", fig.transform, turtleMesh, bronzeDark);

            // Sculpted curved blazer lapels sweeping gracefully around neck & down open chest
            Mesh lapelR = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(sx + 0.02f, 1.045f, 0.195f),
                    new Vector3(sx + 0.085f, 1.015f, 0.275f),
                    new Vector3(sx + 0.095f, 0.905f, 0.375f),
                    new Vector3(sx + 0.078f, 0.745f, 0.405f),
                    new Vector3(sx + 0.068f, 0.625f, 0.398f)
                },
                new[]
                {
                    new Vector2(0.028f, 0.012f),
                    new Vector2(0.036f, 0.014f),
                    new Vector2(0.042f, 0.016f),
                    new Vector2(0.030f, 0.014f),
                    new Vector2(0.018f, 0.012f)
                },
                radialSegs: 12, samplesPerSeg: 5, foldAmp: 0f, foldFreq: 1, capStart: true, capEnd: true);
            CreateMeshChild("Statue_Lapel_R", fig.transform, lapelR, bronzeHi);

            Mesh lapelL = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(sx - 0.02f, 1.045f, 0.195f),
                    new Vector3(sx - 0.085f, 1.015f, 0.275f),
                    new Vector3(sx - 0.095f, 0.905f, 0.375f),
                    new Vector3(sx - 0.078f, 0.745f, 0.405f),
                    new Vector3(sx - 0.068f, 0.625f, 0.398f)
                },
                new[]
                {
                    new Vector2(0.028f, 0.012f),
                    new Vector2(0.036f, 0.014f),
                    new Vector2(0.042f, 0.016f),
                    new Vector2(0.030f, 0.014f),
                    new Vector2(0.018f, 0.012f)
                },
                radialSegs: 12, samplesPerSeg: 5, foldAmp: 0f, foldFreq: 1, capStart: true, capEnd: true);
            CreateMeshChild("Statue_Lapel_L", fig.transform, lapelL, bronzeHi);

            // --- 2. RAISED Right Arm & Iconic Pointing Index Finger ("¡Aquí estoy yo!") ---
            // Matching media_1798751617880_5489e612.jpg & media_1798751691697_884ecdce.jpg:
            // elbow lifted outward-forward (~Y=0.79m), forearm angled forward-inward to wrist (~Y=0.74m)
            Mesh rightArmMesh = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(sx + 0.195f, 0.910f, 0.240f),
                    new Vector3(sx + 0.285f, 0.875f, 0.300f),
                    new Vector3(sx + 0.365f, 0.790f, 0.405f),
                    new Vector3(sx + 0.340f, 0.755f, 0.495f),
                    new Vector3(sx + 0.275f, 0.735f, 0.560f)
                },
                new[]
                {
                    new Vector2(0.092f, 0.088f),
                    new Vector2(0.084f, 0.080f),
                    new Vector2(0.075f, 0.072f),
                    new Vector2(0.066f, 0.064f),
                    new Vector2(0.056f, 0.052f)
                },
                radialSegs: 18, samplesPerSeg: 5, foldAmp: 0.030f, foldFreq: 5, capStart: true, capEnd: true);
            CreateMeshChild("Statue_Swept_RightArm", fig.transform, rightArmMesh, bronzeMain);

            BuildPointingRightHand(fig.transform, new Vector3(sx + 0.275f, 0.735f, 0.560f), bronzeHi);

            // --- 3. Continuous Spline-Swept Left Arm (bent naturally resting on left thigh) ---
            Mesh leftArmMesh = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(sx - 0.195f, 0.905f, 0.235f),
                    new Vector3(sx - 0.250f, 0.840f, 0.265f),
                    new Vector3(sx - 0.280f, 0.680f, 0.345f),
                    new Vector3(sx - 0.242f, 0.605f, 0.455f),
                    new Vector3(sx - 0.155f, 0.585f, 0.555f),
                    new Vector3(sx - 0.105f, 0.578f, 0.585f)
                },
                new[]
                {
                    new Vector2(0.092f, 0.088f),
                    new Vector2(0.084f, 0.080f),
                    new Vector2(0.075f, 0.072f),
                    new Vector2(0.068f, 0.064f),
                    new Vector2(0.060f, 0.056f),
                    new Vector2(0.050f, 0.046f)
                },
                radialSegs: 18, samplesPerSeg: 5, foldAmp: 0.030f, foldFreq: 5, capStart: true, capEnd: true);
            CreateMeshChild("Statue_Swept_LeftArm", fig.transform, leftArmMesh, bronzeMain);

            Mesh lHand = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(sx - 0.105f, 0.578f, 0.585f),
                    new Vector3(sx - 0.058f, 0.568f, 0.608f),
                    new Vector3(sx - 0.035f, 0.545f, 0.600f)
                },
                new[]
                {
                    new Vector2(0.044f, 0.036f),
                    new Vector2(0.048f, 0.038f),
                    new Vector2(0.032f, 0.026f)
                },
                radialSegs: 14, samplesPerSeg: 4, foldAmp: 0.03f, foldFreq: 4, capStart: true, capEnd: true);
            CreateMeshChild("Statue_LeftHand_Lap", fig.transform, lHand, bronzeHi);

            // --- 4. Continuous Spline-Swept Trousers ---
            Mesh rightLeg = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(sx + 0.115f, 0.525f, 0.255f),
                    new Vector3(sx + 0.155f, 0.515f, 0.435f),
                    new Vector3(sx + 0.195f, 0.495f, 0.615f),
                    new Vector3(sx + 0.205f, 0.425f, 0.668f),
                    new Vector3(sx + 0.210f, 0.255f, 0.685f),
                    new Vector3(sx + 0.215f, 0.085f, 0.700f)
                },
                new[]
                {
                    new Vector2(0.115f, 0.108f),
                    new Vector2(0.106f, 0.098f),
                    new Vector2(0.094f, 0.090f),
                    new Vector2(0.088f, 0.086f),
                    new Vector2(0.082f, 0.080f),
                    new Vector2(0.074f, 0.072f)
                },
                radialSegs: 20, samplesPerSeg: 5, foldAmp: 0.030f, foldFreq: 6, capStart: true, capEnd: true);
            CreateMeshChild("Statue_Swept_RightLeg", fig.transform, rightLeg, bronzeMain);

            Mesh leftLeg = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(sx - 0.115f, 0.525f, 0.255f),
                    new Vector3(sx - 0.145f, 0.515f, 0.435f),
                    new Vector3(sx - 0.175f, 0.495f, 0.615f),
                    new Vector3(sx - 0.185f, 0.425f, 0.668f),
                    new Vector3(sx - 0.190f, 0.255f, 0.685f),
                    new Vector3(sx - 0.195f, 0.085f, 0.700f)
                },
                new[]
                {
                    new Vector2(0.115f, 0.108f),
                    new Vector2(0.106f, 0.098f),
                    new Vector2(0.094f, 0.090f),
                    new Vector2(0.088f, 0.086f),
                    new Vector2(0.082f, 0.080f),
                    new Vector2(0.074f, 0.072f)
                },
                radialSegs: 20, samplesPerSeg: 5, foldAmp: 0.030f, foldFreq: 6, capStart: true, capEnd: true);
            CreateMeshChild("Statue_Swept_LeftLeg", fig.transform, leftLeg, bronzeMain);

            CreateSculptedShoe("Statue_RightShoe", fig.transform, new Vector3(sx + 0.222f, 0.00f, 0.71f), yawDeg: 10f, bronzeHi);
            CreateSculptedShoe("Statue_LeftShoe", fig.transform, new Vector3(sx - 0.200f, 0.00f, 0.71f), yawDeg: -8f, bronzeHi);

            // --- 5. Portrait Head Pivot — turned slightly chin-up toward South-West (total world yaw = -118°) ---
            GameObject headPivot = new GameObject("Statue_Head_Pivot");
            headPivot.transform.SetParent(fig.transform, false);
            headPivot.transform.localPosition = new Vector3(sx, 1.158f, 0.268f);
            headPivot.transform.localRotation = Quaternion.Euler(-5f, -16f, 0f);

            Mesh headMesh = BuildSculptedHeadMesh(36, 26);
            CreateMeshChild("Statue_Sculpted_PortraitHead", headPivot.transform, headMesh, bronzeHi);

            // Open thick-framed rectangular bronze eyeglasses (NO opaque dark lenses, matching Photo 2)
            float gz = 0.114f;
            float gy = 0.018f;
            BuildEyeglassFrame(headPivot.transform, "Glasses_R", new Vector3(0.046f, gy, gz), 0.056f, 0.044f, bronzeHi);
            BuildEyeglassFrame(headPivot.transform, "Glasses_L", new Vector3(-0.046f, gy, gz), 0.056f, 0.044f, bronzeHi);
            CreateBox("Glasses_Bridge", headPivot.transform, new Vector3(0f, gy + 0.008f, gz + 0.002f), new Vector3(0.024f, 0.008f, 0.008f), bronzeHi);
            CreateStrut("Glasses_Temple_R", headPivot.transform, new Vector3(0.074f, gy + 0.008f, gz), new Vector3(0.112f, gy + 0.004f, -0.005f), 0.007f, bronzeHi);
            CreateStrut("Glasses_Temple_L", headPivot.transform, new Vector3(-0.074f, gy + 0.008f, gz), new Vector3(-0.112f, gy + 0.004f, -0.005f), 0.007f, bronzeHi);
        }

        private static void BuildPointingRightHand(Transform parent, Vector3 wristPos, Material mat)
        {
            GameObject hand = new GameObject("Statue_RightHand_Pointing");
            hand.transform.SetParent(parent, false);
            hand.transform.localPosition = wristPos;

            // Arched back-of-hand / palm extending forward-downward from wrist
            Mesh palm = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(0.000f, 0.000f, 0.000f),
                    new Vector3(-0.012f, -0.018f, 0.042f),
                    new Vector3(-0.018f, -0.048f, 0.072f)
                },
                new[]
                {
                    new Vector2(0.044f, 0.032f),
                    new Vector2(0.048f, 0.030f),
                    new Vector2(0.044f, 0.024f)
                },
                radialSegs: 14, samplesPerSeg: 3, foldAmp: 0.02f, foldFreq: 4, capStart: true, capEnd: true);
            CreateMeshChild("RightHand_Palm", hand.transform, palm, mat);

            // ICONIC extended Index Finger (dedo índice) — straight, clearly separated, pointing downward-inward!
            Mesh indexFinger = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(-0.030f, -0.046f, 0.068f),
                    new Vector3(-0.042f, -0.095f, 0.088f),
                    new Vector3(-0.048f, -0.145f, 0.098f)
                },
                new[]
                {
                    new Vector2(0.013f, 0.013f),
                    new Vector2(0.011f, 0.011f),
                    new Vector2(0.0085f, 0.0085f)
                },
                radialSegs: 12, samplesPerSeg: 3, foldAmp: 0f, foldFreq: 1, capStart: true, capEnd: true);
            CreateMeshChild("RightHand_IndexFinger_Extended", hand.transform, indexFinger, mat);

            // 3 Curled fingers (middle, ring, pinky) tucked downward-back so the index finger pops clearly
            float[] fx = { -0.006f, 0.016f, 0.036f };
            float[] drop = { 0.052f, 0.048f, 0.040f };
            for (int i = 0; i < 3; i++)
            {
                Mesh curl = BuildSweptTubeMesh(
                    new[]
                    {
                        new Vector3(fx[i], -0.044f, 0.068f),
                        new Vector3(fx[i] + 0.004f, -0.044f - drop[i] * 0.72f, 0.072f),
                        new Vector3(fx[i] + 0.008f, -0.044f - drop[i], 0.048f)
                    },
                    new[]
                    {
                        new Vector2(0.012f, 0.012f),
                        new Vector2(0.0105f, 0.0105f),
                        new Vector2(0.008f, 0.008f)
                    },
                    radialSegs: 10, samplesPerSeg: 3, foldAmp: 0f, foldFreq: 1, capStart: true, capEnd: true);
                CreateMeshChild($"RightHand_CurledFinger_{i}", hand.transform, curl, mat);
            }

            // Thumb tucked on inner (-X) edge of palm
            Mesh thumb = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(-0.040f, -0.024f, 0.040f),
                    new Vector3(-0.062f, -0.052f, 0.060f),
                    new Vector3(-0.066f, -0.078f, 0.058f)
                },
                new[]
                {
                    new Vector2(0.014f, 0.013f),
                    new Vector2(0.012f, 0.011f),
                    new Vector2(0.009f, 0.009f)
                },
                radialSegs: 10, samplesPerSeg: 3, foldAmp: 0f, foldFreq: 1, capStart: true, capEnd: true);
            CreateMeshChild("RightHand_Thumb", hand.transform, thumb, mat);
        }

        // =========================================================================
        // PROCEDURAL SCULPTING MESH GENERATORS
        // =========================================================================

        private static Mesh BuildLoftedTorsoAndBlazerMesh(float sx)
        {
            const int rings = 18;
            const int segs = 28;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float[] ringY = new float[rings];
            Vector3[] ringCenter = new Vector3[rings];

            for (int r = 0; r < rings; r++)
            {
                float t = r / (float)(rings - 1); // 0 = bottom seat (0.45m), 1 = neck/collar base (1.03m)
                float y = Mathf.Lerp(0.45f, 1.03f, t);
                // Relaxed seated posture leaning very slightly back near shoulders
                float zOff = 0.255f + 0.032f * Mathf.Sin(t * Mathf.PI) - 0.025f * t;
                ringY[r] = y;
                ringCenter[r] = new Vector3(sx, y, zOff);

                // Width profile: seat hips -> slight waist taper -> broad tailored shoulders -> smooth neck base
                float rx;
                if (t < 0.35f) rx = Mathf.Lerp(0.245f, 0.228f, t / 0.35f);
                else if (t < 0.72f) rx = Mathf.Lerp(0.228f, 0.268f, Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.37f));
                else if (t < 0.88f) rx = Mathf.Lerp(0.268f, 0.252f, (t - 0.72f) / 0.16f);
                else rx = Mathf.Lerp(0.252f, 0.105f, Mathf.SmoothStep(0f, 1f, (t - 0.88f) / 0.12f));

                // Depth profile (front-back)
                float rz;
                if (t < 0.45f) rz = Mathf.Lerp(0.185f, 0.165f, t / 0.45f);
                else if (t < 0.80f) rz = Mathf.Lerp(0.165f, 0.145f, (t - 0.45f) / 0.35f);
                else rz = Mathf.Lerp(0.145f, 0.088f, Mathf.SmoothStep(0f, 1f, (t - 0.80f) / 0.20f));

                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a); // +1 = front (+Z)

                    float fold = 1f + 0.024f * Mathf.Sin(a * 6f + t * 2.5f) * (1f - t * 0.4f);

                    // Subtle recessed open-blazer V-channel along the front (+Z)
                    float frontCarve = 1f;
                    if (sa > 0.70f && t > 0.18f && t < 0.96f)
                    {
                        float halfOpening = Mathf.Lerp(0.12f, 0.28f, Mathf.Clamp01((t - 0.18f) / 0.72f));
                        float absX = Mathf.Abs(ca);
                        if (absX < halfOpening)
                        {
                            float d = 1f - absX / halfOpening;
                            frontCarve = 1f - 0.20f * d * d;
                        }
                    }

                    // Flatten bottom slightly so seated coat skirt meets chair cleanly
                    float vx = ringCenter[r].x + ca * rx * fold;
                    float vz = ringCenter[r].z + sa * rz * fold * frontCarve;
                    verts.Add(new Vector3(vx, y, vz));
                    uvs.Add(new Vector2(s / (float)segs, t));
                }
            }

            // Side quads with explicit outward winding check
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int s1 = (s + 1) % segs;
                    int i00 = r * segs + s;
                    int i01 = r * segs + s1;
                    int i10 = (r + 1) * segs + s;
                    int i11 = (r + 1) * segs + s1;
                    Vector3 mid = 0.25f * (verts[i00] + verts[i01] + verts[i10] + verts[i11]);
                    Vector3 refC = 0.5f * (ringCenter[r] + ringCenter[r + 1]);
                    Vector3 outDir = (mid - refC); outDir.y = 0f;
                    Vector3 n = Vector3.Cross(verts[i01] - verts[i00], verts[i10] - verts[i00]);
                    if (Vector3.Dot(n, outDir) >= 0f)
                    {
                        tris.Add(i00); tris.Add(i01); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i10);
                    }
                    else
                    {
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                    }
                }
            }

            // Bottom & top caps
            AddRingCap(verts, uvs, tris, 0, segs, ringCenter[0], Vector3.down);
            AddRingCap(verts, uvs, tris, (rings - 1) * segs, segs, ringCenter[rings - 1], Vector3.up);

            Mesh m = new Mesh { name = "LoftedTorsoBlazer_Mesh" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildSweptTubeMesh(
            Vector3[] ctrlPts, Vector2[] ctrlRadii,
            int radialSegs, int samplesPerSeg, float foldAmp, int foldFreq,
            bool capStart, bool capEnd)
        {
            var pts = new List<Vector3>();
            var rads = new List<Vector2>();
            int n = ctrlPts.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 p0 = ctrlPts[Mathf.Max(0, i - 1)];
                Vector3 p1 = ctrlPts[i];
                Vector3 p2 = ctrlPts[i + 1];
                Vector3 p3 = ctrlPts[Mathf.Min(n - 1, i + 2)];
                int steps = i == n - 2 ? samplesPerSeg + 1 : samplesPerSeg;
                for (int k = 0; k < steps; k++)
                {
                    float u = k / (float)samplesPerSeg;
                    pts.Add(CatmullRom(p0, p1, p2, p3, u));
                    rads.Add(Vector2.Lerp(ctrlRadii[i], ctrlRadii[i + 1], u));
                }
            }

            int rings = pts.Count;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Parallel-transport (Bishop) frames to prevent cross-section twisting
            Vector3 tangent0 = (pts[1] - pts[0]).normalized;
            Vector3 refUp = Mathf.Abs(Vector3.Dot(tangent0, Vector3.up)) > 0.92f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(refUp, tangent0).normalized;
            Vector3 up = Vector3.Cross(tangent0, right).normalized;

            for (int r = 0; r < rings; r++)
            {
                Vector3 tan = r == 0 ? (pts[1] - pts[0]).normalized
                    : (r == rings - 1 ? (pts[r] - pts[r - 1]).normalized : (pts[r + 1] - pts[r - 1]).normalized);
                if (r > 0)
                {
                    Quaternion rot = Quaternion.FromToRotation(Vector3.Cross(right, up).normalized, tan);
                    right = (rot * right).normalized;
                    up = Vector3.Cross(tan, right).normalized;
                }

                float vFrac = r / (float)Mathf.Max(1, rings - 1);
                for (int s = 0; s < radialSegs; s++)
                {
                    float a = (s / (float)radialSegs) * Mathf.PI * 2f;
                    float mod = 1f + foldAmp * Mathf.Sin(a * foldFreq + vFrac * 9.0f);
                    Vector3 offset = right * (Mathf.Cos(a) * rads[r].x * mod) + up * (Mathf.Sin(a) * rads[r].y * mod);
                    verts.Add(pts[r] + offset);
                    uvs.Add(new Vector2(s / (float)radialSegs, vFrac));
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < radialSegs; s++)
                {
                    int s1 = (s + 1) % radialSegs;
                    int i00 = r * radialSegs + s;
                    int i01 = r * radialSegs + s1;
                    int i10 = (r + 1) * radialSegs + s;
                    int i11 = (r + 1) * radialSegs + s1;
                    Vector3 mid = 0.25f * (verts[i00] + verts[i01] + verts[i10] + verts[i11]);
                    Vector3 refC = 0.5f * (pts[r] + pts[r + 1]);
                    Vector3 outDir = mid - refC;
                    Vector3 normal = Vector3.Cross(verts[i01] - verts[i00], verts[i10] - verts[i00]);
                    if (Vector3.Dot(normal, outDir) >= 0f)
                    {
                        tris.Add(i00); tris.Add(i01); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i10);
                    }
                    else
                    {
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                    }
                }
            }

            if (capStart) AddRingCap(verts, uvs, tris, 0, radialSegs, pts[0], -(pts[1] - pts[0]).normalized);
            if (capEnd) AddRingCap(verts, uvs, tris, (rings - 1) * radialSegs, radialSegs, pts[rings - 1], (pts[rings - 1] - pts[rings - 2]).normalized);

            Mesh m = new Mesh { name = "SweptTube_Mesh" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildSculptedHeadMesh(int lonSegs, int latSegs)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int la = 0; la <= latSegs; la++)
            {
                float v = la / (float)latSegs;
                float phi = (v - 0.5f) * Mathf.PI; // -pi/2 bottom .. +pi/2 top
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);

                for (int lo = 0; lo <= lonSegs; lo++)
                {
                    float u = lo / (float)lonSegs;
                    float theta = u * Mathf.PI * 2f; // 0=+Z front
                    float nx = cp * Mathf.Sin(theta);
                    float ny = sp;
                    float nz = cp * Mathf.Cos(theta);

                    // Fuller natural anatomical cranium & warm bearded jaw proportions
                    float x = nx * 0.112f;
                    float y = ny * 0.128f;
                    float z = nz * 0.118f;

                    // Slightly fuller balding cranium crown back & rounded cheeks
                    if (ny > 0.25f && nz < 0f) z *= 1.04f;
                    if (ny < 0.0f && ny > -0.65f && nz > 0.1f)
                    {
                        float cheek = Mathf.Exp(-Mathf.Pow((ny + 0.22f) / 0.30f, 2f)) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(nx) - 0.52f) / 0.32f, 2f));
                        x += Mathf.Sign(nx) * cheek * 0.008f;
                        z += cheek * 0.006f;
                    }

                    // Brow ridge & subtly recessed eye sockets
                    if (nz > 0.35f)
                    {
                        float brow = Mathf.Exp(-Mathf.Pow((ny - 0.24f) / 0.10f, 2f)) * Mathf.Exp(-Mathf.Pow(nx / 0.60f, 2f));
                        z += brow * 0.011f;
                        float eyeSocket = Mathf.Exp(-Mathf.Pow((ny - 0.10f) / 0.11f, 2f)) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(nx) - 0.34f) / 0.18f, 2f));
                        z -= eyeSocket * 0.009f;

                        // Smooth organic nose bridge & tip extruded right from mesh
                        float noseBridge = Mathf.Exp(-Mathf.Pow(nx / 0.14f, 2f)) * Mathf.Exp(-Mathf.Pow((ny + 0.03f) / 0.20f, 2f));
                        float noseTip = Mathf.Exp(-Mathf.Pow(nx / 0.13f, 2f)) * Mathf.Exp(-Mathf.Pow((ny + 0.14f) / 0.09f, 2f));
                        z += noseBridge * 0.018f + noseTip * 0.016f;

                        // Mustache & subtle lip crease
                        float mustache = Mathf.Exp(-Mathf.Pow(nx / 0.34f, 2f)) * Mathf.Exp(-Mathf.Pow((ny + 0.30f) / 0.075f, 2f));
                        z += mustache * 0.010f;
                        float mouthLine = Mathf.Exp(-Mathf.Pow(nx / 0.26f, 2f)) * Mathf.Exp(-Mathf.Pow((ny + 0.40f) / 0.035f, 2f));
                        z -= mouthLine * 0.007f;
                    }

                    // Fuller trimmed beard & jawline wrapping chin (Don Francisco's likeness!)
                    if (ny < -0.18f && nz > -0.35f)
                    {
                        float beard = Mathf.SmoothStep(0f, 1f, (-0.18f - ny) / 0.48f) * Mathf.Clamp01((nz + 0.35f) / 1.0f);
                        z += beard * 0.014f;
                        x *= 1f + beard * 0.06f;
                    }

                    // Subtle side hair tufts behind/above ears
                    if (Mathf.Abs(nx) > 0.72f && ny > -0.25f && ny < 0.28f && nz < 0.25f)
                    {
                        x += Mathf.Sign(nx) * 0.007f;
                    }

                    // Sculpted ears
                    float earMask = Mathf.Exp(-Mathf.Pow((Mathf.Abs(nx) - 0.96f) / 0.10f, 2f))
                                  * Mathf.Exp(-Mathf.Pow((ny + 0.02f) / 0.20f, 2f))
                                  * Mathf.Exp(-Mathf.Pow((nz + 0.02f) / 0.16f, 2f));
                    x += Mathf.Sign(nx) * earMask * 0.018f;

                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = lonSegs + 1;
            for (int la = 0; la < latSegs; la++)
            {
                for (int lo = 0; lo < lonSegs; lo++)
                {
                    int i00 = la * stride + lo;
                    int i01 = i00 + 1;
                    int i10 = (la + 1) * stride + lo;
                    int i11 = i10 + 1;
                    Vector3 mid = 0.25f * (verts[i00] + verts[i01] + verts[i10] + verts[i11]);
                    Vector3 n = Vector3.Cross(verts[i01] - verts[i00], verts[i10] - verts[i00]);
                    if (Vector3.Dot(n, mid) >= 0f)
                    {
                        tris.Add(i00); tris.Add(i01); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i10);
                    }
                    else
                    {
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                    }
                }
            }

            Mesh m = new Mesh { name = "SculptedPortraitHead_Mesh" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void CreateSculptedShoe(string name, Transform parent, Vector3 baseCenter, float yawDeg, Material mat)
        {
            GameObject shoe = new GameObject(name);
            shoe.transform.SetParent(parent, false);
            shoe.transform.localPosition = baseCenter;
            shoe.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            Mesh shoeMesh = BuildSweptTubeMesh(
                new[]
                {
                    new Vector3(0f, 0.044f, -0.055f),
                    new Vector3(0f, 0.046f, 0.025f),
                    new Vector3(0f, 0.036f, 0.115f),
                    new Vector3(0f, 0.026f, 0.180f)
                },
                new[]
                {
                    new Vector2(0.044f, 0.044f),
                    new Vector2(0.050f, 0.046f),
                    new Vector2(0.048f, 0.036f),
                    new Vector2(0.032f, 0.024f)
                },
                radialSegs: 16, samplesPerSeg: 4, foldAmp: 0f, foldFreq: 1, capStart: true, capEnd: true);
            CreateMeshChild($"{name}_Mesh", shoe.transform, shoeMesh, mat);
        }

        private static void BuildEyeglassFrame(Transform parent, string name, Vector3 center, float w, float h, Material rimMat)
        {
            const float rim = 0.0075f;
            const float d = 0.010f;
            CreateBox($"{name}_Top", parent, center + new Vector3(0f, h * 0.5f, 0f), new Vector3(w + rim, rim, d), rimMat);
            CreateBox($"{name}_Bot", parent, center + new Vector3(0f, -h * 0.5f, 0f), new Vector3(w + rim, rim, d), rimMat);
            CreateBox($"{name}_Out", parent, center + new Vector3(w * 0.5f, 0f, 0f), new Vector3(rim, h, d), rimMat);
            CreateBox($"{name}_In", parent, center + new Vector3(-w * 0.5f, 0f, 0f), new Vector3(rim, h, d), rimMat);
        }

        private static void AddRingCap(List<Vector3> verts, List<Vector2> uvs, List<int> tris, int ringStart, int segs, Vector3 center, Vector3 expectedNormal)
        {
            int cIdx = verts.Count;
            verts.Add(center);
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int s = 0; s < segs; s++)
            {
                int i0 = ringStart + s;
                int i1 = ringStart + ((s + 1) % segs);
                Vector3 n = Vector3.Cross(verts[i0] - center, verts[i1] - center);
                if (Vector3.Dot(n, expectedNormal) >= 0f)
                {
                    tris.Add(cIdx); tris.Add(i0); tris.Add(i1);
                }
                else
                {
                    tris.Add(cIdx); tris.Add(i1); tris.Add(i0);
                }
            }
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) +
                           (-p0 + p2) * t +
                           (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                           (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static GameObject CreateMeshChild(string name, Transform parent, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // =========================================================================
        // HIGH-RES ENGRAVED BLACK GRANITE PLAQUE TEXTURE (1024 × 2048)
        // =========================================================================

        private static void GeneratePlaqueTexture(string outputPath)
        {
            const int w = 1024;
            const int h = 2048;
            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                g.Clear(GColor.FromArgb(255, 19, 21, 23));
                var rng = new System.Random(19921995);
                for (int i = 0; i < 42000; i++)
                {
                    int px = rng.Next(w);
                    int py = rng.Next(h);
                    int v = rng.Next(12, 72);
                    int sz = rng.Next(100) < 12 ? 3 : (rng.Next(100) < 40 ? 2 : 1);
                    using (SolidBrush sb = new SolidBrush(GColor.FromArgb(115, v, v + 2, v + 3)))
                    {
                        g.FillRectangle(sb, px, py, sz, sz);
                    }
                }

                using (LinearGradientBrush sheen = new LinearGradientBrush(
                    new Rectangle(0, 0, w, h),
                    GColor.FromArgb(28, 255, 255, 255),
                    GColor.FromArgb(0, 255, 255, 255),
                    42f))
                {
                    g.FillRectangle(sheen, 0, 0, w, h);
                }

                GColor engravedSilver = GColor.FromArgb(245, 224, 224, 218);
                GColor headerBarColor = GColor.FromArgb(255, 34, 36, 38);

                Rectangle titleRect = new Rectangle(78, 96, w - 156, 128);
                using (SolidBrush hb = new SolidBrush(headerBarColor)) g.FillRectangle(hb, titleRect);
                using (Pen hp = new Pen(GColor.FromArgb(180, 110, 112, 112), 4f)) g.DrawRectangle(hp, titleRect);

                using (GFont titleFont = MakeSerifFont(42f, GFontStyle.Regular))
                using (SolidBrush tb = new SolidBrush(GColor.FromArgb(255, 232, 230, 224)))
                using (StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString("FRANCISCO VILLARREAL TORRES", titleFont, tb, titleRect, centerFmt);
                }

                string bioText =
                    "Fue un ciudadano mexicano en toda la extensión\n" +
                    "de la palabra, amoroso hijo, esposo y padre.\n" +
                    "Hombre de Fe con una sólida formación\n" +
                    "filosófica. El gran amigo de sus amigos, amante de\n" +
                    "la cultura en general, especialmente la pintura, la\n" +
                    "escultura, la arquitectura, la gastronomía y el teatro.\n" +
                    "Mecenas de múltiples proyectos de servicio a la\n" +
                    "comunidad, hombre visionario, emprendedor y\n" +
                    "creador de múltiples empresas. Líder de su\n" +
                    "comunidad, político promotor de la democracia\n" +
                    "y Presidente del Municipio de Juárez durante el\n" +
                    "periodo 1992-1995. Creador de instituciones como\n" +
                    "SOCOSEMA, El Colegio Montessori, El Instituto\n" +
                    "Municipal de Planeación y COPARMEX Cd. Juárez\n" +
                    "entre otras. Promotor del Federalismo y el Municipio\n" +
                    "Libre, reclamando recursos para satisfacer las\n" +
                    "demandas de la comunidad y también libertad\n" +
                    "para tomar decisiones, nunca se sintió más libre que\n" +
                    "cuando estuvo preso (por la toma del puente\n" +
                    "Santa Fe) en la celda 16, por que la cárcel se\n" +
                    "convirtió en tribuna para denunciar el centralismo\n" +
                    "aplastante que ahoga a los mexicanos y denunciar la\n" +
                    "injusticia del gobierno central con los municipios\n" +
                    "de todo el país.";

                using (GFont bioFont = MakeSerifFont(35.5f, GFontStyle.Regular))
                using (SolidBrush bb = new SolidBrush(engravedSilver))
                using (StringFormat bioFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
                {
                    RectangleF bioRect = new RectangleF(48f, 258f, w - 96f, 1265f);
                    g.DrawString(bioText, bioFont, bb, bioRect, bioFmt);
                }

                using (Pen seamPen = new Pen(GColor.FromArgb(255, 8, 9, 10), 10f))
                    g.DrawLine(seamPen, 0, 1546, w, 1546);
                using (Pen bevelPen = new Pen(GColor.FromArgb(140, 120, 122, 120), 3f))
                    g.DrawLine(bevelPen, 0, 1553, w, 1553);

                string donorHeader =
                    "LA CIUDADANÍA JUARENSE AGRADECE EL GENEROSO\n" +
                    "PATROCINIO PARA LA ELABORACIÓN DE ÉSTE\n" +
                    "MONUMENTO A LAS SIGUIENTES PERSONAS Y EMPRESAS:";
                using (GFont dhFont = MakeSerifFont(22f, GFontStyle.Regular))
                using (SolidBrush db = new SolidBrush(GColor.FromArgb(230, 214, 214, 206)))
                using (StringFormat dhFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
                {
                    g.DrawString(donorHeader, dhFont, db, new RectangleF(60f, 1580f, w - 120f, 120f), dhFmt);
                }

                string[] col1 = { "ALEJANDRA DE LA VEGA ARIZPE", "CARLOS ANGULO", "RICARDO MORA", "JOSÉ ANTONIO GONZÁLEZ", "GRUPO RUBA", "RICARDO MORA" };
                string[] col2 = { "ÁLVARO BUSTILLOS", "CIUDADANO DE JUÁREZ", "ISMAEL RODRÍGUEZ GALLEGOS", "JUAN CARLOS SAFIÉN DE ANDA", "OSCAR R. IBÁÑEZ H.", "SALVADOR ALMEIDA VALDÉS" };
                string[] col3 = { "AUSTRIA GALINDO", "CRUZ PÉREZ CUÉLLAR", "JORGE MEJÍA GONZÁLEZ", "LUIS E. AYALA D.", "RAMÓN H. AGUILAR", "COMUNIDAD JUARENSE" };

                using (GFont dFont = MakeSerifFont(15.5f, GFontStyle.Bold))
                using (SolidBrush db = new SolidBrush(GColor.FromArgb(215, 202, 202, 194)))
                using (StringFormat cFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    float[] colXs = { 188f, 512f, 836f };
                    string[][] cols = { col1, col2, col3 };
                    for (int c = 0; c < 3; c++)
                    {
                        for (int r = 0; r < cols[c].Length; r++)
                        {
                            float ry = 1712f + r * 36f;
                            g.DrawString(cols[c][r], dFont, db, new RectangleF(colXs[c] - 154f, ry, 308f, 32f), cFmt);
                        }
                    }
                }

                bmp.Save(outputPath, ImageFormat.Png);
            }
        }

        private static GFont MakeSerifFont(float sizePx, GFontStyle style)
        {
            string[] candidates = { "Georgia", "Times New Roman", "Palatino Linotype" };
            foreach (string name in candidates)
            {
                try
                {
                    using (FontFamily probe = new FontFamily(name)) { }
                    return new GFont(name, sizePx, style, GraphicsUnit.Pixel);
                }
                catch { }
            }
            return new GFont(FontFamily.GenericSerif, sizePx, style, GraphicsUnit.Pixel);
        }

        private static void ConfigurePlaqueTextureImporter(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 2048;
                ti.filterMode = FilterMode.Bilinear;
                ti.anisoLevel = 8;
                ti.SaveAndReimport();
            }
        }

        // =========================================================================
        // PRIMITIVE & MATERIAL HELPERS
        // =========================================================================

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
            if (go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
            return go;
        }

        private static void CreateBoxBounds(string name, Transform parent,
            float x0, float x1, float y0, float y1, float z0, float z1, Material mat, bool addCollider, bool twoSidedShadows = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0.5f * (x0 + x1), 0.5f * (y0 + y1), 0.5f * (z0 + z1));
            go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
            if (go.TryGetComponent<Renderer>(out var r))
            {
                r.sharedMaterial = mat;
                if (twoSidedShadows) r.shadowCastingMode = ShadowCastingMode.TwoSided;
            }
            if (!addCollider && go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
        }

        private static void CreateStrut(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.005f) return;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = 0.5f * (a + b);
            go.transform.localRotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            go.transform.localScale = new Vector3(thickness, thickness, len);
            if (go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
            if (go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
        }

        private static Material GetOrCreateMat(string path, UColor color, float smoothness, float metallic)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.color = color;
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0.0f);
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0.0f);
            if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0.0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material GetOrCreateTexMat(string path, string texPath, float smoothness)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            m.SetColor("_BaseColor", UColor.white);
            m.color = UColor.white;
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0.0f);
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0.0f);
            if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0.0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void EnsureDir(string dir)
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }
    }
}
