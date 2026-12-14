using System;
using System.IO;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Builds Task 07.46C assets:
    ///   - Attaches RemanenciaCreaturePerceptionSensor and variant-specific behavior components
    ///     (RemanenciaMaleTerritorialBehavior / RemanenciaFemaleEvasiveBehavior) strictly to the
    ///     Male and Female variant prefabs while leaving Remanencia_BaseCreature_Prototype untouched.
    ///   - Generates isolated Assets/Scenes/Dev/RemanenciaCreatureBehaviorLab.unity
    ///     (excluded from EditorBuildSettings.scenes) containing simplified territory/refuge geometry,
    ///     all 13 named test anchors, both variant prefabs, controllable DummyObserver + simulated
    ///     flashlight, and RemanenciaCreatureBehaviorLabHarness.
    /// </summary>
    public static class RemanenciaCreatureBehaviorBuilder
    {
        public const string BehaviorLabScenePath = "Assets/Scenes/Dev/RemanenciaCreatureBehaviorLab.unity";

        private const float MaleWallHeight = 2.00f;
        private const float FemaleUpperWallHeight = 1.25f;

        [MenuItem("My Virtual Community/Remanencia/07.46C Build Perception & Behavior Foundation + BehaviorLab")]
        public static void Build0746CBehaviorFoundationAndLab()
        {
            WireVariantBehaviorPrefabs();
            BuildBehaviorLabScene();
            VerifyBehaviorLabNotInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[RemanenciaCreatureBehaviorBuilder] 07.46C Variant behavior prefabs and BehaviorLab built cleanly.");
        }

        public static void WireVariantBehaviorPrefabs()
        {
            WireVariantPrefab<RemanenciaMaleTerritorialBehavior>(RemanenciaCreatureModelLabBuilder.MalePrefabAssetPath, isMale: true);
            WireVariantPrefab<RemanenciaFemaleEvasiveBehavior>(RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath, isMale: false);
        }

        private static void WireVariantPrefab<TBehavior>(string prefabPath, bool isMale) where TBehavior : MonoBehaviour
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                // Keep variant exclusivity clean
                if (isMale)
                {
                    var wrong = root.GetComponent<RemanenciaFemaleEvasiveBehavior>();
                    if (wrong != null) UnityEngine.Object.DestroyImmediate(wrong);
                }
                else
                {
                    var wrong = root.GetComponent<RemanenciaMaleTerritorialBehavior>();
                    if (wrong != null) UnityEngine.Object.DestroyImmediate(wrong);
                }

                if (root.GetComponent<RemanenciaCreaturePerceptionSensor>() == null)
                {
                    root.AddComponent<RemanenciaCreaturePerceptionSensor>();
                }

                var behavior = root.GetComponent<TBehavior>();
                if (behavior == null)
                {
                    behavior = root.AddComponent<TBehavior>();
                }

                if (behavior is RemanenciaMaleTerritorialBehavior male)
                {
                    var so = new SerializedObject(male);
                    so.FindProperty("territorialModeEnabled").boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static Scene BuildBehaviorLabScene()
        {
            string fullScenePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", BehaviorLabScenePath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullScenePath));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.34f, 0.38f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.23f, 0.25f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.12f, 0.14f);

            Material floorMat = AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.LabFloorMatPath);
            Material wallMat = AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.LabBackdropMatPath);
            Material gaugeMat = AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.LabScaleRefMatPath);

            // Lighting (clear readability without washing out contrast)
            var lightsRoot = new GameObject("BehaviorLab_Lights");
            CreateDirLight(lightsRoot.transform, "KeyLight", new Vector3(44f, -34f, 0f), new Color(1f, 0.96f, 0.91f), 1.15f, true);
            CreateDirLight(lightsRoot.transform, "FillLight", new Vector3(28f, 140f, 0f), new Color(0.84f, 0.90f, 1f), 0.50f, false);

            // Simplified territory & refuge geometry
            var envRoot = new GameObject("BehaviorLab_Environment");
            BuildSimplifiedEnvironment(envRoot.transform, floorMat, wallMat, gaugeMat);

            // 13 Named Test Anchors (pure Transform hierarchy: no renderers, colliders, lights, or rigidbodies)
            var anchorsRoot = new GameObject(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
            BuildTestAnchors(anchorsRoot.transform, envRoot.transform, gaugeMat);

            var boundAnchors = new RemanenciaCreatureHabitatAnchors();
            if (!boundAnchors.BindFromRoot(anchorsRoot.transform))
            {
                throw new InvalidOperationException($"BehaviorLab anchor validation failed: {string.Join("; ", boundAnchors.ValidationErrors)}");
            }

            // Spawn Male & Female Prefabs at their respective dens
            GameObject malePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.MalePrefabAssetPath);
            GameObject femalePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath);

            GameObject maleGo = (GameObject)PrefabUtility.InstantiatePrefab(malePrefab, scene);
            maleGo.name = "Remanencia_MaleCreature";
            maleGo.transform.position = boundAnchors.MaleDenUnfinishedBay.position;
            maleGo.transform.rotation = Quaternion.identity;

            GameObject femaleGo = (GameObject)PrefabUtility.InstantiatePrefab(femalePrefab, scene);
            femaleGo.name = "Remanencia_FemaleCreature";
            femaleGo.transform.position = boundAnchors.FemaleDenSupplyStorage.position;
            femaleGo.transform.rotation = Quaternion.identity;

            // Dummy Observer + Simulated Flashlight
            var observerGo = new GameObject("DummyObserver");
            observerGo.transform.position = new Vector3(-2.50f, 0f, -8.50f);
            observerGo.transform.rotation = Quaternion.identity;

            GameObject obsBody = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            obsBody.name = "ObserverBody";
            obsBody.transform.SetParent(observerGo.transform, false);
            obsBody.transform.localPosition = new Vector3(0f, 0.90f, 0f);
            obsBody.transform.localScale = new Vector3(0.52f, 0.90f, 0.52f);
            if (gaugeMat != null) obsBody.GetComponent<Renderer>().sharedMaterial = gaugeMat;

            var observerEyeGo = new GameObject("ObserverEye");
            observerEyeGo.transform.SetParent(observerGo.transform, false);
            observerEyeGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);

            var flashGo = new GameObject("SimulatedFlashlight");
            flashGo.transform.SetParent(observerEyeGo.transform, false);
            flashGo.transform.localPosition = Vector3.zero;
            Light flashLight = flashGo.AddComponent<Light>();
            flashLight.type = LightType.Spot;
            flashLight.range = 24f;
            flashLight.spotAngle = 48f;
            flashLight.innerSpotAngle = 22f;
            flashLight.intensity = 55f;
            flashLight.color = new Color(1.0f, 0.96f, 0.88f);
            flashLight.shadows = LightShadows.None;
            flashLight.enabled = false;

            // Main Observation Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.085f, 0.095f, 1f);
            camGo.transform.position = new Vector3(-1.50f, 5.20f, -12.00f);
            camGo.transform.rotation = Quaternion.LookRotation((new Vector3(0f, 1.0f, 1.0f) - camGo.transform.position).normalized, Vector3.up);

            // Lab Harness
            var harnessGo = new GameObject("BehaviorLab_Harness");
            var harness = harnessGo.AddComponent<RemanenciaCreatureBehaviorLabHarness>();
            harness.ConfigureReferences(
                maleGo.GetComponent<RemanenciaMaleTerritorialBehavior>(),
                femaleGo.GetComponent<RemanenciaFemaleEvasiveBehavior>(),
                anchorsRoot.transform,
                observerGo.transform,
                observerEyeGo.transform,
                flashLight,
                cam);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, BehaviorLabScenePath))
            {
                throw new InvalidOperationException($"Failed to save BehaviorLab scene at '{BehaviorLabScenePath}'.");
            }

            VerifyBehaviorLabNotInBuildSettings();
            return scene;
        }

        private static void BuildSimplifiedEnvironment(Transform envRoot, Material floorMat, Material wallMat, Material gaugeMat)
        {
            // Main ground floor slab (covers Male Bay/Spine/Workshop + Female Supply/Linen)
            CreateBox(envRoot, "GroundFloor_Slab", new Vector3(-7.6f, -0.10f, -6.5f), new Vector3(8.0f, 0.00f, 9.6f), floorMat);

            // Male North Divider at Z = +1.00 with genuine M-P1 breach (0.60 x 0.46 m at X = -3.60)
            // Serves both as M-P1 architectural opening and an occluding wall for LOS tests at Z > 1.15.
            BuildWallWithBreachZPlane(
                envRoot,
                "MaleWing_NorthDivider_MP1",
                wallZ: 1.00f,
                thickness: 0.24f,
                minX: -6.80f,
                maxX: 2.00f,
                breachCenterX: -3.60f,
                clearWidth: RemanenciaCreatureRuntimeBuilder.MaleBreachClearWidth,
                clearHeight: RemanenciaCreatureRuntimeBuilder.MaleBreachClearHeight,
                floorY: 0.00f,
                wallHeight: MaleWallHeight,
                wallMat,
                gaugeMat);

            // Female Supply Storage <-> Linen Divider at X = +4.00 with genuine F-P1 breach (0.46 x 0.36 m at Z = +6.75)
            BuildWallWithBreachXPlane(
                envRoot,
                "FemaleGround_Divider_FP1",
                wallX: 4.00f,
                thickness: 0.24f,
                minZ: 4.20f,
                maxZ: 8.60f,
                breachCenterZ: 6.75f,
                clearWidth: RemanenciaCreatureRuntimeBuilder.FemaleBreachClearWidth,
                clearHeight: RemanenciaCreatureRuntimeBuilder.FemaleBreachClearHeight,
                floorY: 0.00f,
                wallHeight: MaleWallHeight,
                wallMat,
                gaugeMat);

            // Vertical F-R1 climbing column (just West of (+4.70, Y, +5.10) spanning 0.00 .. 3.60 m)
            CreateBox(envRoot, "FemaleVerticalChase_WallColumn_FR1",
                new Vector3(4.24f, 0.00f, 4.75f),
                new Vector3(4.48f, 3.60f, 5.45f),
                wallMat);

            // Upper floor slabs at Y = 3.60 m surrounding the F-R1 chase cutout around (+4.70, +3.60, +5.10)
            // Cutout bounds: X [4.38, 5.02], Z [4.78, 5.42]
            float uTop = 3.60f;
            float uBot = 3.48f;
            CreateBox(envRoot, "UpperFloor_NorthChunk", new Vector3(3.60f, uBot, 5.42f), new Vector3(7.40f, uTop, 7.60f), floorMat);
            CreateBox(envRoot, "UpperFloor_WestStrip", new Vector3(3.60f, uBot, 4.78f), new Vector3(4.38f, uTop, 5.42f), floorMat);
            CreateBox(envRoot, "UpperFloor_EastStrip", new Vector3(5.02f, uBot, 4.78f), new Vector3(7.40f, uTop, 5.42f), floorMat);
            CreateBox(envRoot, "UpperFloor_SouthChunk", new Vector3(3.60f, uBot, -3.80f), new Vector3(7.40f, uTop, 4.78f), floorMat);

            // Upper Floor Room 201 <-> Room 202 divider at Z = +4.19 with F-P2 breach (0.46 x 0.36 m at X = +5.30)
            BuildWallWithBreachZPlane(
                envRoot,
                "UpperWing_Divider_FP2",
                wallZ: 4.19f,
                thickness: 0.22f,
                minX: 3.60f,
                maxX: 7.40f,
                breachCenterX: 5.30f,
                clearWidth: RemanenciaCreatureRuntimeBuilder.FemaleBreachClearWidth,
                clearHeight: RemanenciaCreatureRuntimeBuilder.FemaleBreachClearHeight,
                floorY: uTop,
                wallHeight: FemaleUpperWallHeight,
                wallMat,
                gaugeMat);

            // Upper Floor Room 202 <-> Room 203 divider at Z = -0.31 with F-P3 breach (0.46 x 0.36 m at X = +5.30)
            BuildWallWithBreachZPlane(
                envRoot,
                "UpperWing_Divider_FP3",
                wallZ: -0.31f,
                thickness: 0.22f,
                minX: 3.60f,
                maxX: 7.40f,
                breachCenterX: 5.30f,
                clearWidth: RemanenciaCreatureRuntimeBuilder.FemaleBreachClearWidth,
                clearHeight: RemanenciaCreatureRuntimeBuilder.FemaleBreachClearHeight,
                floorY: uTop,
                wallHeight: FemaleUpperWallHeight,
                wallMat,
                gaugeMat);
        }

        private static void BuildTestAnchors(Transform anchorsRoot, Transform envRoot, Material markerMat)
        {
            // Mirrors the 13 production anchors' exact relative geometry shifted by (+20, +50, -20)
            // so Ground Y = 0.00 m and Upper Floor Y = +3.60 m around world origin.
            var anchorDefs = new (string name, Vector3 pos)[]
            {
                ("Remanencia_Fauna_MaleDen_UnfinishedBay", new Vector3(-5.20f, 0.00f, -4.80f)),
                ("Remanencia_Fauna_MaleTerritory_UnfinishedBay", new Vector3(-4.20f, 0.00f, -1.80f)),
                ("Remanencia_Fauna_MalePatrol_ServiceSpine", new Vector3(-0.50f, 0.00f, -1.50f)),
                ("Remanencia_Fauna_MalePatrol_MaintenanceWorkshop", new Vector3(2.40f, 0.00f, -3.50f)),
                ("Remanencia_Fauna_MalePassage_M1", new Vector3(-3.60f, 0.00f, 1.00f)),

                ("Remanencia_Fauna_FemaleDen_SupplyStorage", new Vector3(2.50f, 0.00f, 6.80f)),
                ("Remanencia_Fauna_FemaleHideout_Linen", new Vector3(5.50f, 0.00f, 6.10f)),
                ("Remanencia_Fauna_FemaleHideout_Room201", new Vector3(5.50f, 3.60f, 6.20f)),
                ("Remanencia_Fauna_FemaleHideout_Room203", new Vector3(5.50f, 3.60f, -2.50f)),
                ("Remanencia_Fauna_FemalePassage_F1", new Vector3(4.00f, 0.00f, 6.75f)),
                ("Remanencia_Fauna_FemalePassage_F2", new Vector3(5.30f, 3.60f, 4.19f)),
                ("Remanencia_Fauna_FemalePassage_F3", new Vector3(5.30f, 3.60f, -0.31f)),
                ("Remanencia_Fauna_FemaleVerticalChase", new Vector3(4.70f, 1.80f, 5.10f)),
            };

            var markersGroup = new GameObject("AnchorVisualPads");
            markersGroup.transform.SetParent(envRoot, false);

            foreach (var (name, pos) in anchorDefs)
            {
                var anchorGo = new GameObject(name);
                anchorGo.transform.SetParent(anchorsRoot, false);
                anchorGo.transform.position = pos;
                anchorGo.transform.rotation = Quaternion.identity;

                // Visual pad is strictly separate under Environment so anchor Transforms stay component-free.
                // Place VerticalChase visual pad at ground level (Y=0) so it does not float across the climb shaft.
                Vector3 padPos = name == "Remanencia_Fauna_FemaleVerticalChase"
                    ? new Vector3(pos.x, 0f, pos.z)
                    : pos;
                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pad.name = $"Pad_{name}";
                pad.transform.SetParent(markersGroup.transform, false);
                pad.transform.position = padPos + new Vector3(0f, 0.004f, 0f);
                pad.transform.localScale = new Vector3(0.28f, 0.008f, 0.28f);
                UnityEngine.Object.DestroyImmediate(pad.GetComponent<Collider>());
                if (markerMat != null) pad.GetComponent<Renderer>().sharedMaterial = markerMat;
            }
        }

        private static void BuildWallWithBreachZPlane(
            Transform parent,
            string name,
            float wallZ,
            float thickness,
            float minX,
            float maxX,
            float breachCenterX,
            float clearWidth,
            float clearHeight,
            float floorY,
            float wallHeight,
            Material wallMat,
            Material gaugeMat)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            float zMin = wallZ - thickness * 0.5f;
            float zMax = wallZ + thickness * 0.5f;
            float holeMinX = breachCenterX - clearWidth * 0.5f;
            float holeMaxX = breachCenterX + clearWidth * 0.5f;

            CreateBox(group.transform, "Wall_West", new Vector3(minX, floorY, zMin), new Vector3(holeMinX, floorY + wallHeight, zMax), wallMat);
            CreateBox(group.transform, "Wall_East", new Vector3(holeMaxX, floorY, zMin), new Vector3(maxX, floorY + wallHeight, zMax), wallMat);
            CreateBox(group.transform, "Wall_Lintel", new Vector3(holeMinX, floorY + clearHeight, zMin), new Vector3(holeMaxX, floorY + wallHeight, zMax), wallMat);
            CreateBox(group.transform, "BreachMarker",
                new Vector3(holeMinX, floorY + clearHeight, zMin - 0.01f),
                new Vector3(holeMaxX, floorY + clearHeight + 0.025f, zMax + 0.01f),
                gaugeMat, withCollider: false);
        }

        private static void BuildWallWithBreachXPlane(
            Transform parent,
            string name,
            float wallX,
            float thickness,
            float minZ,
            float maxZ,
            float breachCenterZ,
            float clearWidth,
            float clearHeight,
            float floorY,
            float wallHeight,
            Material wallMat,
            Material gaugeMat)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            float xMin = wallX - thickness * 0.5f;
            float xMax = wallX + thickness * 0.5f;
            float holeMinZ = breachCenterZ - clearWidth * 0.5f;
            float holeMaxZ = breachCenterZ + clearWidth * 0.5f;

            CreateBox(group.transform, "Wall_South", new Vector3(xMin, floorY, minZ), new Vector3(xMax, floorY + wallHeight, holeMinZ), wallMat);
            CreateBox(group.transform, "Wall_North", new Vector3(xMin, floorY, holeMaxZ), new Vector3(xMax, floorY + wallHeight, maxZ), wallMat);
            CreateBox(group.transform, "Wall_Lintel", new Vector3(xMin, floorY + clearHeight, holeMinZ), new Vector3(xMax, floorY + wallHeight, holeMaxZ), wallMat);
            CreateBox(group.transform, "BreachMarker",
                new Vector3(xMin - 0.01f, floorY + clearHeight, holeMinZ),
                new Vector3(xMax + 0.01f, floorY + clearHeight + 0.025f, holeMaxZ),
                gaugeMat, withCollider: false);
        }

        private static void CreateBox(Transform parent, string name, Vector3 min, Vector3 max, Material mat, bool withCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = (min + max) * 0.5f;
            go.transform.localScale = new Vector3(
                Mathf.Max(0.01f, max.x - min.x),
                Mathf.Max(0.01f, max.y - min.y),
                Mathf.Max(0.01f, max.z - min.z));
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!withCollider)
            {
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            }
        }

        private static void CreateDirLight(Transform parent, string name, Vector3 euler, Color col, float intensity, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(euler);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = col;
            l.intensity = intensity;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        public static void VerifyBehaviorLabNotInBuildSettings()
        {
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (string.Equals(s.path, BehaviorLabScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Isolated BehaviorLab '{BehaviorLabScenePath}' must NOT be in EditorBuildSettings.");
                }
            }
        }
    }
}
