using System;
using System.Collections.Generic;
using System.IO;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Builds and wires Task 07.46D skeletal-remnant carry prototype assets:
    ///   - Configures importer for Remanencia_BaseCreature_CarryAnimations.fbx (Generic, CopyFromOther baseAvatar).
    ///   - Extends shared AC_Remanencia_Creature.controller with RC_Pickup_Remnant, RC_Carry_Loop, RC_Drop_Remnant
    ///     while preserving all 9 baseline RC_* states intact.
    ///   - Adds calibrated Remanencia_MouthCarrySocket under Head bone and RemanenciaFemaleRemnantCarryBehavior
    ///     strictly on Remanencia_FemaleCreature.prefab (Male & Base Prototype untouched).
    ///   - Adds lab-only BehaviorLab_RiemannRemnant using existing M_Remanencia_ElRimanSkeletalLeftLeg + Remanencia_RiemannBone
    ///     to Assets/Scenes/Dev/RemanenciaCreatureBehaviorLab.unity and wires BehaviorLab_Harness.
    /// </summary>
    public static class RemanenciaCreatureCarryBuilder
    {
        public const string CarryAnimationsFbxAssetPath = "Assets/Models/Remanencia/Fauna/Remanencia_BaseCreature_CarryAnimations.fbx";
        public const string LabRemnantName = "BehaviorLab_RiemannRemnant";
        public const string LabCachePointName = "BehaviorLab_FemaleDenCachePoint";

        public static readonly (string name, Vector3 position)[] ExpectedForagingPoints =
        {
            ("BehaviorLab_FemaleForagingPoint_01", new Vector3(1.10f, 0.00f, 4.80f)),
            ("BehaviorLab_FemaleForagingPoint_02", new Vector3(-0.60f, 0.00f, 5.40f)),
            ("BehaviorLab_FemaleForagingPoint_03", new Vector3(0.80f, 0.00f, 2.80f)),
        };

        public static readonly (string name, bool isLoop, float expectedSec)[] ExpectedCarryAnimationClips =
        {
            ("RC_Pickup_Remnant", false, 1.60f),
            ("RC_Carry_Loop", true, 1.40f),
            ("RC_Drop_Remnant", false, 1.20f),
            ("RC_Carry_Climb_Loop", true, 1.50f),
        };

        [MenuItem("My Virtual Community/Remanencia/07.47A Update BehaviorLab Scavenging Scene Only")]
        public static void UpdateBehaviorLabScavengingOnly()
        {
            AddOrUpdateBehaviorLabRemnant();
            RemanenciaCreatureBehaviorBuilder.VerifyBehaviorLabNotInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[RemanenciaCreatureCarryBuilder] 07.47A BehaviorLab scavenging wiring updated cleanly (prefabs untouched).");
        }

        [MenuItem("My Virtual Community/Remanencia/07.46D Build Carry Animations, Socket & BehaviorLab Remnant")]
        public static void Build0746DCarryPrototypeAndLab()
        {
            ConfigureCarryAnimationImporter();
            ExtendSharedAnimatorController();
            WireFemaleCarryPrefab();
            AddOrUpdateBehaviorLabRemnant();
            RemanenciaCreatureBehaviorBuilder.VerifyBehaviorLabNotInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[RemanenciaCreatureCarryBuilder] 07.46D Carry animations, Female mouth socket, and BehaviorLab remnant wired cleanly.");
        }

        public static void ConfigureCarryAnimationImporter()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Avatar baseAvatar = RemanenciaCreatureModelLabBuilder.LoadBaseCreatureAvatar();
            if (baseAvatar == null)
            {
                throw new InvalidOperationException($"Base creature Avatar missing on '{RemanenciaCreatureModelLabBuilder.FbxAssetPath}'.");
            }

            AvatarMask deformMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(RemanenciaCreatureModelLabBuilder.AnimationMaskAssetPath);
            if (deformMask == null)
            {
                throw new InvalidOperationException($"Deform AvatarMask missing at '{RemanenciaCreatureModelLabBuilder.AnimationMaskAssetPath}'.");
            }

            if (!(AssetImporter.GetAtPath(CarryAnimationsFbxAssetPath) is ModelImporter mi))
            {
                throw new InvalidOperationException($"Missing ModelImporter at '{CarryAnimationsFbxAssetPath}'.");
            }

            bool dirty = false;
            if (Mathf.Abs(mi.globalScale - 1.0f) > 1e-4f) { mi.globalScale = 1.0f; dirty = true; }
            if (!mi.useFileScale) { mi.useFileScale = true; dirty = true; }
            if (mi.bakeAxisConversion) { mi.bakeAxisConversion = false; dirty = true; }
            if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; dirty = true; }
            if (mi.avatarSetup != ModelImporterAvatarSetup.CopyFromOther) { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; dirty = true; }
            if (mi.sourceAvatar != baseAvatar) { mi.sourceAvatar = baseAvatar; dirty = true; }
            if (mi.optimizeGameObjects) { mi.optimizeGameObjects = false; dirty = true; }
            if (!mi.importAnimation) { mi.importAnimation = true; dirty = true; }
            if (mi.importCameras) { mi.importCameras = false; dirty = true; }
            if (mi.importLights) { mi.importLights = false; dirty = true; }
            if (mi.animationCompression != ModelImporterAnimationCompression.Off) { mi.animationCompression = ModelImporterAnimationCompression.Off; dirty = true; }
            if (dirty) mi.SaveAndReimport();

            ModelImporterClipAnimation[] defaults = mi.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0)
            {
                throw new InvalidOperationException($"No default takes found inside '{CarryAnimationsFbxAssetPath}'.");
            }

            var configured = new List<ModelImporterClipAnimation>();
            foreach (var spec in ExpectedCarryAnimationClips)
            {
                ModelImporterClipAnimation match = null;
                foreach (var src in defaults)
                {
                    if (src.takeName.Contains(spec.name, StringComparison.Ordinal) ||
                        src.name.Contains(spec.name, StringComparison.Ordinal))
                    {
                        match = src;
                        break;
                    }
                }
                if (match == null)
                {
                    throw new InvalidOperationException($"Take '{spec.name}' missing in '{CarryAnimationsFbxAssetPath}'.");
                }

                configured.Add(new ModelImporterClipAnimation
                {
                    takeName = match.takeName,
                    name = spec.name,
                    firstFrame = match.firstFrame,
                    lastFrame = match.lastFrame,
                    loop = spec.isLoop,
                    loopTime = spec.isLoop,
                    loopPose = spec.isLoop,
                    maskType = ClipAnimationMaskType.CopyFromOther,
                    maskSource = deformMask,
                    keepOriginalPositionXZ = false,
                    keepOriginalPositionY = false,
                    keepOriginalOrientation = false,
                    lockRootRotation = false,
                    lockRootHeightY = false,
                    lockRootPositionXZ = false,
                });
            }

            mi.clipAnimations = configured.ToArray();
            mi.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        public static void ExtendSharedAnimatorController()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath);
            if (controller == null)
            {
                throw new InvalidOperationException($"Missing shared AnimatorController at '{RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath}'.");
            }

            var carryClips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(CarryAnimationsFbxAssetPath))
            {
                if (sub is AnimationClip c && !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    carryClips[c.name] = c;
                }
            }

            foreach (var (name, _, _) in ExpectedCarryAnimationClips)
            {
                if (!carryClips.ContainsKey(name))
                {
                    throw new InvalidOperationException($"Missing clip '{name}' inside '{CarryAnimationsFbxAssetPath}'.");
                }
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            var existingStates = new Dictionary<string, AnimatorState>(StringComparer.Ordinal);
            foreach (ChildAnimatorState cs in sm.states)
            {
                existingStates[cs.state.name] = cs.state;
            }

            AnimatorState idleAlertState = existingStates.TryGetValue("RC_Idle_Alert_Loop", out AnimatorState alertSt)
                ? alertSt
                : sm.defaultState;

            for (int i = 0; i < ExpectedCarryAnimationClips.Length; i++)
            {
                var (clipName, isLoop, _) = ExpectedCarryAnimationClips[i];
                if (!existingStates.TryGetValue(clipName, out AnimatorState st))
                {
                    st = sm.AddState(clipName, new Vector3(i * 260f, -260f, 0f));
                    existingStates[clipName] = st;
                }
                st.motion = carryClips[clipName];
                st.speed = 1f;

                if (!isLoop && idleAlertState != null)
                {
                    // Remove duplicate transitions and ensure single clean exit-time return fallback
                    foreach (AnimatorStateTransition old in st.transitions)
                    {
                        st.RemoveTransition(old);
                    }
                    AnimatorStateTransition tr = st.AddTransition(idleAlertState);
                    tr.hasExitTime = true;
                    tr.exitTime = 1.0f;
                    tr.hasFixedDuration = true;
                    tr.duration = 0.05f;
                }
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        public static void WireFemaleCarryPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath);
            try
            {
                Transform headBone = FindChildRecursive(root.transform, "Head");
                if (headBone == null)
                {
                    throw new InvalidOperationException("Head bone not found on Female prefab.");
                }

                Transform jawBone = FindChildRecursive(root.transform, "Jaw");
                Debug.Log($"[RemanenciaCreatureCarryBuilder] Female Head worldPos={headBone.position:F4}, Jaw localInHead={(jawBone != null ? headBone.InverseTransformPoint(jawBone.position).ToString("F4") : "N/A")}");

                Transform socket = headBone.Find(RemanenciaFemaleRemnantCarryBehavior.MouthSocketName);
                if (socket == null)
                {
                    var sockGo = new GameObject(RemanenciaFemaleRemnantCarryBehavior.MouthSocketName);
                    socket = sockGo.transform;
                    socket.SetParent(headBone, false);
                }

                // Calibrated inside the Female's anterior muzzle bite plane between upper maxilla & lower jaw,
                // far enough forward along the snout so gripped bone ends never penetrate cranial skin/eyes.
                Vector3 jawWorld = jawBone != null ? jawBone.position : headBone.position;
                Vector3 creatureSnoutWorldDir = -root.transform.forward; // snout faces -Z in creature rest space
                Vector3 desiredBiteWorld = Vector3.Lerp(headBone.position, jawWorld, 0.52f)
                    + creatureSnoutWorldDir * 0.116f
                    + Vector3.up * -0.012f;

                socket.position = desiredBiteWorld;
                socket.rotation = Quaternion.LookRotation(creatureSnoutWorldDir, Vector3.up);

                // Ensure carry behavior attached on Female root with calibrated proximal-shaft pose
                var carry = root.GetComponent<RemanenciaFemaleRemnantCarryBehavior>();
                if (carry == null)
                {
                    carry = root.AddComponent<RemanenciaFemaleRemnantCarryBehavior>();
                }

                // Orient remnant obliquely downward & outward from the front bite so the proximal fracture sits flush
                // between upper/lower teeth (zero skull penetration) and ankle/foot hang clear of floor & chest.
                Vector3 gripEuler = new Vector3(46f, 68f, 14f);
                Vector3 proximalShaftInRemnantLocal = new Vector3(0.002f, 0.068f, 0.008f);
                Vector3 gripLocalPos = -(Quaternion.Euler(gripEuler) * proximalShaftInRemnantLocal) + new Vector3(0f, -0.012f, 0.008f);

                var soCarry = new SerializedObject(carry);
                soCarry.FindProperty("mouthCarrySocket").objectReferenceValue = socket;
                soCarry.FindProperty("calibratedLocalPosition").vector3Value = gripLocalPos;
                soCarry.FindProperty("calibratedLocalEulerAngles").vector3Value = gripEuler;
                soCarry.ApplyModifiedPropertiesWithoutUndo();

                // Ensure Female movement profile includes conservative carrySpeed = 0.36f
                var motor = root.GetComponent<RemanenciaCreatureLocomotionMotor>();
                if (motor != null)
                {
                    var soMotor = new SerializedObject(motor);
                    SerializedProperty profProp = soMotor.FindProperty("profile");
                    if (profProp != null)
                    {
                        SerializedProperty carrySpeedProp = profProp.FindPropertyRelative("carrySpeed");
                        if (carrySpeedProp != null) carrySpeedProp.floatValue = 0.36f;
                        SerializedProperty carryClimbSpeedProp = profProp.FindPropertyRelative("carryClimbSpeed");
                        if (carryClimbSpeedProp != null) carryClimbSpeedProp.floatValue = 0.28f;
                    }
                    soMotor.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void AddOrUpdateBehaviorLabRemnant()
        {
            Scene scene = EditorSceneManager.OpenScene(RemanenciaCreatureBehaviorBuilder.BehaviorLabScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open '{RemanenciaCreatureBehaviorBuilder.BehaviorLabScenePath}'.");
            }

            Mesh legMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ElRimanSkeletalLegMeshGenerator.MeshAssetPath);
            if (legMesh == null)
            {
                throw new InvalidOperationException($"Skeletal leg mesh missing at '{ElRimanSkeletalLegMeshGenerator.MeshAssetPath}'.");
            }

            Material boneMat = AssetDatabase.LoadAssetAtPath<Material>(PrimaryHotelEvidenceMigration.BoneMatPath);
            if (boneMat == null)
            {
                throw new InvalidOperationException($"Bone material missing at '{PrimaryHotelEvidenceMigration.BoneMatPath}'.");
            }

            GameObject existing = GameObject.Find(LabRemnantName);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            var remnantGo = new GameObject(LabRemnantName);
            SceneManager.MoveGameObjectToScene(remnantGo, scene);
            // Placed 2.40 m south (-Z) of Female Supply Storage Den (+2.50, 0, +6.80), outside 1.45 m pickup range,
            // so the full autonomous approach, pickup, return, and den-cache deposit sequence runs by default.
            remnantGo.transform.position = new Vector3(2.50f, 0.00f, 4.40f);
            remnantGo.transform.rotation = Quaternion.Euler(0f, 38f, 0f);

            var mf = remnantGo.AddComponent<MeshFilter>();
            mf.sharedMesh = legMesh;

            var mr = remnantGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = boneMat;

            var col = remnantGo.AddComponent<MeshCollider>();
            col.sharedMesh = legMesh;
            col.convex = true;

            var rb = remnantGo.AddComponent<Rigidbody>();
            rb.mass = 0.8f;
            rb.linearDamping = 0.8f;
            rb.angularDamping = 0.25f;
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            remnantGo.AddComponent<RemanenciaScavengingTarget>();

            var harness = UnityEngine.Object.FindFirstObjectByType<RemanenciaCreatureBehaviorLabHarness>();
            if (harness == null)
            {
                throw new InvalidOperationException("BehaviorLab_Harness missing in BehaviorLab scene.");
            }

            GameObject existingCache = GameObject.Find(LabCachePointName);
            if (existingCache != null) UnityEngine.Object.DestroyImmediate(existingCache);

            var cachePointGo = new GameObject(LabCachePointName);
            SceneManager.MoveGameObjectToScene(cachePointGo, scene);
            // Clear Supply Storage northwest floor area (~1.01 m from Den (+2.50, 0, +6.80)), well clear of
            // the East F-P1 refuge route (X = +4.00, Z = +6.75) and South approach lane (X = +2.50).
            cachePointGo.transform.position = new Vector3(1.65f, 0.00f, 7.35f);
            cachePointGo.transform.rotation = Quaternion.identity;

            var foragingTransforms = new Transform[ExpectedForagingPoints.Length];
            for (int i = 0; i < ExpectedForagingPoints.Length; i++)
            {
                var (ptName, ptPos) = ExpectedForagingPoints[i];
                GameObject existingPt = GameObject.Find(ptName);
                if (existingPt != null) UnityEngine.Object.DestroyImmediate(existingPt);

                var ptGo = new GameObject(ptName);
                SceneManager.MoveGameObjectToScene(ptGo, scene);
                ptGo.transform.position = ptPos;
                ptGo.transform.rotation = Quaternion.identity;
                foragingTransforms[i] = ptGo.transform;
            }

            GameObject femaleObj = GameObject.Find("Remanencia_FemaleCreature");
            RemanenciaFemaleRemnantCarryBehavior carry = femaleObj != null
                ? femaleObj.GetComponent<RemanenciaFemaleRemnantCarryBehavior>()
                : null;
            harness.ConfigureCarryReferences(carry, remnantGo);

            RemanenciaFemaleScavengingBehavior scavenging = null;
            if (femaleObj != null)
            {
                scavenging = femaleObj.GetComponent<RemanenciaFemaleScavengingBehavior>();
                if (scavenging == null)
                {
                    scavenging = femaleObj.AddComponent<RemanenciaFemaleScavengingBehavior>();
                }
                var soScav = new SerializedObject(scavenging);
                soScav.FindProperty("autonomousScavengingEnabled").boolValue = false;
                soScav.ApplyModifiedPropertiesWithoutUndo();
            }
            harness.ConfigureScavengingReference(scavenging, enableAutonomous: false, cachePoint: cachePointGo.transform);
            harness.ConfigureForagingPoints(foragingTransforms);
            EditorUtility.SetDirty(harness);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, RemanenciaCreatureBehaviorBuilder.BehaviorLabScenePath))
            {
                throw new InvalidOperationException($"Failed to save '{RemanenciaCreatureBehaviorBuilder.BehaviorLabScenePath}'.");
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (string.Equals(root.name, targetName, StringComparison.Ordinal)) return root;
            foreach (Transform ch in root)
            {
                Transform hit = FindChildRecursive(ch, targetName);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
