using System;
using System.Collections.Generic;
using System.IO;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Builds and wires Task 07.46B runtime foundation assets:
    /// - Shared AnimatorController (`AC_Remanencia_Creature.controller`) for all 9 `RC_*` clips.
    /// - Variant runtime wiring (`Animator`, `RemanenciaCreatureAnimationDriver`, `RemanenciaCreatureLocomotionMotor`)
    ///   strictly on `Remanencia_MaleCreature.prefab` and `Remanencia_FemaleCreature.prefab` (base prototype untouched).
    /// - Isolated runtime verification scene `Assets/Scenes/Dev/RemanenciaCreatureRuntimeLab.unity`
    ///   (excluded from `EditorBuildSettings.scenes`), exercising M-P1, F-P1..F-P3, and the 3.60 m F-R1 vertical climb.
    /// </summary>
    public static class RemanenciaCreatureRuntimeBuilder
    {
        public const string AnimatorControllerPath = "Assets/Animations/Remanencia/Fauna/AC_Remanencia_Creature.controller";
        public const string RuntimeLabScenePath = "Assets/Scenes/Dev/RemanenciaCreatureRuntimeLab.unity";

        // Approved habitat breach/climb reference envelopes from 07.43A
        public const float MaleBreachClearWidth = 0.60f;
        public const float MaleBreachClearHeight = 0.46f;
        public const float FemaleBreachClearWidth = 0.46f;
        public const float FemaleBreachClearHeight = 0.36f;
        public const float Fr1VerticalElevation = 3.60f;

        [MenuItem("My Virtual Community/Remanencia/07.46B Build Runtime Foundation & RuntimeLab")]
        public static void Build0746BRuntimeFoundationAndLab()
        {
            AnimatorController controller = BuildOrUpdateSharedAnimatorController();
            WireVariantPrefabs(controller);
            BuildRuntimeLabScene();
            VerifyRuntimeLabNotInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[RemanenciaCreatureRuntimeBuilder] 07.46B AnimatorController, variant prefabs & RuntimeLab built cleanly.");
        }

        public static AnimatorController BuildOrUpdateSharedAnimatorController()
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", AnimatorControllerPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            var clips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(RemanenciaCreatureModelLabBuilder.AnimationsFbxAssetPath))
            {
                if (sub is AnimationClip c && !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    clips[c.name] = c;
                }
            }

            foreach (var (name, _, _) in RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips)
            {
                if (!clips.ContainsKey(name))
                {
                    throw new InvalidOperationException($"Missing required AnimationClip '{name}' in '{RemanenciaCreatureModelLabBuilder.AnimationsFbxAssetPath}'.");
                }
            }

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorControllerPath);
            }

            // Rebuild Base Layer deterministically so state names & clips match cleanly
            while (controller.layers.Length > 1)
            {
                controller.RemoveLayer(controller.layers.Length - 1);
            }
            AnimatorControllerLayer baseLayer = controller.layers[0];
            AnimatorStateMachine sm = baseLayer.stateMachine;
            foreach (ChildAnimatorState existing in sm.states)
            {
                sm.RemoveState(existing.state);
            }

            var states = new Dictionary<string, AnimatorState>(StringComparer.Ordinal);
            for (int i = 0; i < RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips.Length; i++)
            {
                string clipName = RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips[i].name;
                Vector3 pos = new Vector3((i % 3) * 260f, -(i / 3) * 80f, 0f);
                AnimatorState st = sm.AddState(clipName, pos);
                st.motion = clips[clipName];
                st.speed = 1f;
                states[clipName] = st;
            }

            sm.defaultState = states["RC_Idle_Rest_Loop"];

            // Fallback exit-time return transitions for one-shots (driver handles exact return state explicitly)
            foreach (string oneShot in new[] { "RC_Turn_Left_90", "RC_Turn_Right_90", "RC_Startle_Recoil" })
            {
                AnimatorStateTransition tr = states[oneShot].AddTransition(states["RC_Idle_Rest_Loop"]);
                tr.hasExitTime = true;
                tr.exitTime = 1.0f;
                tr.hasFixedDuration = true;
                tr.duration = 0.05f;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        public static void WireVariantPrefabs(AnimatorController controller)
        {
            Avatar baseAvatar = RemanenciaCreatureModelLabBuilder.LoadBaseCreatureAvatar();
            if (baseAvatar == null)
            {
                throw new InvalidOperationException($"Base creature Avatar missing on '{RemanenciaCreatureModelLabBuilder.FbxAssetPath}'.");
            }

            ConfigureVariantPrefab(
                RemanenciaCreatureModelLabBuilder.MalePrefabAssetPath,
                controller,
                baseAvatar,
                RemanenciaCreatureMovementProfile.CreateMaleDefault());

            ConfigureVariantPrefab(
                RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath,
                controller,
                baseAvatar,
                RemanenciaCreatureMovementProfile.CreateFemaleDefault());
        }

        private static void ConfigureVariantPrefab(
            string prefabPath,
            AnimatorController controller,
            Avatar avatar,
            RemanenciaCreatureMovementProfile profile)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                // Strip any stale duplicate Animators on child nodes before configuring root Animator
                foreach (Animator extra in root.GetComponentsInChildren<Animator>(true))
                {
                    if (extra.gameObject != root)
                    {
                        UnityEngine.Object.DestroyImmediate(extra);
                    }
                }

                Animator anim = root.GetComponent<Animator>();
                if (anim == null) anim = root.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;
                anim.avatar = avatar;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.updateMode = AnimatorUpdateMode.Normal;

                RemanenciaCreatureAnimationDriver driver = root.GetComponent<RemanenciaCreatureAnimationDriver>();
                if (driver == null) driver = root.AddComponent<RemanenciaCreatureAnimationDriver>();
                var soDriver = new SerializedObject(driver);
                soDriver.FindProperty("targetAnimator").objectReferenceValue = anim;
                soDriver.ApplyModifiedPropertiesWithoutUndo();

                RemanenciaCreatureLocomotionMotor motor = root.GetComponent<RemanenciaCreatureLocomotionMotor>();
                if (motor == null) motor = root.AddComponent<RemanenciaCreatureLocomotionMotor>();
                motor.ConfigureProfile(profile);
                var soMotor = new SerializedObject(motor);
                soMotor.FindProperty("animationDriver").objectReferenceValue = driver;
                SerializedProperty profProp = soMotor.FindProperty("profile");
                profProp.FindPropertyRelative("walkSpeed").floatValue = profile.walkSpeed;
                profProp.FindPropertyRelative("creepSpeed").floatValue = profile.creepSpeed;
                profProp.FindPropertyRelative("runSpeed").floatValue = profile.runSpeed;
                profProp.FindPropertyRelative("climbSpeed").floatValue = profile.climbSpeed;
                profProp.FindPropertyRelative("rotationSpeedDeg").floatValue = profile.rotationSpeedDeg;
                profProp.FindPropertyRelative("arrivalTolerance").floatValue = profile.arrivalTolerance;
                soMotor.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static Scene BuildRuntimeLabScene()
        {
            string fullScenePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", RuntimeLabScenePath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullScenePath));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.28f, 0.30f, 0.33f);
            RenderSettings.ambientEquatorColor = new Color(0.20f, 0.21f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.11f, 0.11f, 0.12f);

            Material floorMat = AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.LabFloorMatPath);
            Material backdropMat = AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.LabBackdropMatPath);
            Material gaugeMat = AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.LabScaleRefMatPath);

            // Studio Floor (12m x 12m centered at Y=0)
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "RuntimeLab_Floor";
            floor.transform.position = new Vector3(0f, -0.05f, -1.2f);
            floor.transform.localScale = new Vector3(12.0f, 0.10f, 12.0f);
            if (floorMat != null) floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Studio Lights
            var lightsRoot = new GameObject("RuntimeLab_Lights");
            CreateDirLight(lightsRoot.transform, "KeyLight", new Vector3(42f, -38f, 0f), new Color(1f, 0.96f, 0.91f), 1.12f, true);
            CreateDirLight(lightsRoot.transform, "FillLight", new Vector3(26f, 132f, 0f), new Color(0.84f, 0.90f, 1f), 0.48f, false);

            // Male Lane (X = -2.20): Ground course + simplified M-P1 breach frame (0.60m x 0.46m)
            var maleCourse = new GameObject("MaleTestCourse_MP1");
            CreateBreachFrame(maleCourse.transform, "BreachFrame_MP1", new Vector3(-2.20f, 0f, -0.45f), MaleBreachClearWidth, MaleBreachClearHeight, backdropMat, gaugeMat);
            CreateFloorPad(maleCourse.transform, "MaleMarker_Start", new Vector3(-2.20f, 0.005f, 1.40f), 0.35f, gaugeMat);
            CreateFloorPad(maleCourse.transform, "MaleMarker_End", new Vector3(-2.20f, 0.005f, -3.20f), 0.35f, gaugeMat);

            // Female Lane (X = +2.20): Ground course + F-P1..F-P3 breaches (0.46m x 0.36m) + F-R1 3.60m vertical wall & upper deck
            var femaleCourse = new GameObject("FemaleTestCourse_FP_FR1");
            CreateBreachFrame(femaleCourse.transform, "BreachFrame_FP1", new Vector3(2.20f, 0f, 0.10f), FemaleBreachClearWidth, FemaleBreachClearHeight, backdropMat, gaugeMat);
            CreateBreachFrame(femaleCourse.transform, "BreachFrame_FP2", new Vector3(2.20f, 0f, -1.30f), FemaleBreachClearWidth, FemaleBreachClearHeight, backdropMat, gaugeMat);
            CreateBreachFrame(femaleCourse.transform, "BreachFrame_FP3", new Vector3(2.20f, 0f, -2.60f), FemaleBreachClearWidth, FemaleBreachClearHeight, backdropMat, gaugeMat);

            // Simplified F-R1 vertical climbing column (3.60m high above floor at Z = -3.96) + upper platform (Y = 3.60m)
            GameObject climbWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            climbWall.name = "VerticalClimbWall_FR1";
            climbWall.transform.SetParent(femaleCourse.transform, false);
            climbWall.transform.position = new Vector3(2.20f, Fr1VerticalElevation * 0.5f, -3.92f);
            climbWall.transform.localScale = new Vector3(1.20f, Fr1VerticalElevation, 0.24f);
            if (backdropMat != null) climbWall.GetComponent<Renderer>().sharedMaterial = backdropMat;

            GameObject upperPlatform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            upperPlatform.name = "UpperPlatform_FR1_Room201Ref";
            upperPlatform.transform.SetParent(femaleCourse.transform, false);
            upperPlatform.transform.position = new Vector3(2.20f, Fr1VerticalElevation - 0.05f, -4.60f);
            upperPlatform.transform.localScale = new Vector3(1.60f, 0.10f, 1.40f);
            if (floorMat != null) upperPlatform.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Spawn Male & Female Runtime Variants
            GameObject malePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.MalePrefabAssetPath);
            GameObject femalePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath);

            GameObject maleGo = (GameObject)PrefabUtility.InstantiatePrefab(malePrefab, scene);
            maleGo.name = "Remanencia_MaleCreature";
            maleGo.transform.position = new Vector3(-2.20f, 0f, 1.40f);
            maleGo.transform.rotation = Quaternion.identity;

            GameObject femaleGo = (GameObject)PrefabUtility.InstantiatePrefab(femalePrefab, scene);
            femaleGo.name = "Remanencia_FemaleCreature";
            femaleGo.transform.position = new Vector3(2.20f, 0f, 1.40f);
            femaleGo.transform.rotation = Quaternion.identity;

            // Harness controller
            var harnessGo = new GameObject("RuntimeLab_Harness");
            var harness = harnessGo.AddComponent<RemanenciaCreatureRuntimeLabHarness>();
            harness.AssignMotors(
                maleGo.GetComponent<RemanenciaCreatureLocomotionMotor>(),
                femaleGo.GetComponent<RemanenciaCreatureLocomotionMotor>());

            // Main Observation Camera covering both lanes + 3.60m vertical F-R1 tower
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.095f, 0.105f, 1f);
            camGo.transform.position = new Vector3(0.0f, 2.25f, 4.90f);
            camGo.transform.rotation = Quaternion.LookRotation((new Vector3(0f, 1.0f, -1.6f) - camGo.transform.position).normalized, Vector3.up);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, RuntimeLabScenePath))
            {
                throw new InvalidOperationException($"Failed to save runtime lab scene at '{RuntimeLabScenePath}'.");
            }

            VerifyRuntimeLabNotInBuildSettings();
            return scene;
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

        private static void CreateBreachFrame(Transform parent, string name, Vector3 centerPos, float clearW, float clearH, Material wallMat, Material frameMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = centerPos;

            float thick = 0.16f;
            float pillarW = 0.28f;
            float wallH = 1.15f;

            void Part(string pName, Vector3 localPos, Vector3 scale, Material mat)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = pName;
                cube.transform.SetParent(root.transform, false);
                cube.transform.localPosition = localPos;
                cube.transform.localScale = scale;
                if (mat != null) cube.GetComponent<Renderer>().sharedMaterial = mat;
            }

            Part("Jamb_L", new Vector3(-(clearW * 0.5f + pillarW * 0.5f), wallH * 0.5f, 0f), new Vector3(pillarW, wallH, thick), wallMat);
            Part("Jamb_R", new Vector3(clearW * 0.5f + pillarW * 0.5f, wallH * 0.5f, 0f), new Vector3(pillarW, wallH, thick), wallMat);
            float lintelH = wallH - clearH;
            Part("Lintel", new Vector3(0f, clearH + lintelH * 0.5f, 0f), new Vector3(clearW + pillarW * 2f, lintelH, thick), wallMat);
            Part("ClearanceGauge_Bar", new Vector3(0f, clearH + 0.01f, 0f), new Vector3(clearW, 0.02f, thick + 0.02f), frameMat);
        }

        private static void CreateFloorPad(Transform parent, string name, Vector3 pos, float size, Material mat)
        {
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = name;
            pad.transform.SetParent(parent, false);
            pad.transform.position = pos;
            pad.transform.localScale = new Vector3(size, 0.01f, size);
            if (mat != null) pad.GetComponent<Renderer>().sharedMaterial = mat;
        }

        public static void VerifyRuntimeLabNotInBuildSettings()
        {
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (string.Equals(s.path, RuntimeLabScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Isolated runtime lab '{RuntimeLabScenePath}' must NOT be in EditorBuildSettings.");
                }
            }
        }
    }
}
