using System;
using System.Collections.Generic;
using System.IO;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class RemanenciaCreatureCarryEditModeTests
    {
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

        [Test]
        public void FemalePrefab_HasCalibratedMouthSocketUnderHead_AndCarryBehavior_MaleAndBaseUntouched()
        {
            // Female prefab
            GameObject femalePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath);
            Assert.IsNotNull(femalePrefab);

            Transform headBone = FindChildRecursive(femalePrefab.transform, "Head");
            Assert.IsNotNull(headBone, "Head bone missing on Female prefab.");

            Transform socket = headBone.Find(RemanenciaFemaleRemnantCarryBehavior.MouthSocketName);
            Assert.IsNotNull(socket, $"'{RemanenciaFemaleRemnantCarryBehavior.MouthSocketName}' must be parented directly under Head bone.");

            var carry = femalePrefab.GetComponent<RemanenciaFemaleRemnantCarryBehavior>();
            Assert.IsNotNull(carry, "Female prefab missing RemanenciaFemaleRemnantCarryBehavior.");
            Assert.AreEqual(socket, carry.MouthCarrySocket);
            Assert.IsFalse(carry.IsInitialized, "Carry behavior must start inactive until initialized.");
            Assert.IsFalse(carry.IsCarrying);
            Assert.IsNull(femalePrefab.GetComponent<RemanenciaFemaleScavengingBehavior>(),
                "07.47A scavenging component must live on BehaviorLab instance only, not production Female prefab.");

            var femaleMotor = femalePrefab.GetComponent<RemanenciaCreatureLocomotionMotor>();
            Assert.IsNotNull(femaleMotor);
            Assert.Greater(femaleMotor.Profile.carrySpeed, 0.05f);
            Assert.Less(femaleMotor.Profile.carrySpeed, femaleMotor.Profile.runSpeed,
                "Carrying speed must be slower than full running speed.");

            // Male prefab must NOT have MouthCarrySocket or Female carry behavior
            GameObject malePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.MalePrefabAssetPath);
            Assert.IsNotNull(malePrefab);
            Assert.IsNull(FindChildRecursive(malePrefab.transform, RemanenciaFemaleRemnantCarryBehavior.MouthSocketName),
                "Male prefab must NOT have Female MouthCarrySocket.");
            Assert.IsNull(malePrefab.GetComponent<RemanenciaFemaleRemnantCarryBehavior>(),
                "Male prefab must NOT carry RemanenciaFemaleRemnantCarryBehavior.");

            // Canonical Base prototype must remain 100% pure
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.PrefabAssetPath);
            Assert.IsNotNull(basePrefab);
            Assert.AreEqual(0, basePrefab.GetComponentsInChildren<MonoBehaviour>(true).Length);
            Assert.AreEqual(0, basePrefab.GetComponentsInChildren<Animator>(true).Length);
            Assert.IsNull(FindChildRecursive(basePrefab.transform, RemanenciaFemaleRemnantCarryBehavior.MouthSocketName));
        }

        [Test]
        public void CarryAnimationFbx_AndSharedAnimatorController_IncludeThreeNewClips_AndKeepAllNineOriginals()
        {
            Avatar baseAvatar = RemanenciaCreatureModelLabBuilder.LoadBaseCreatureAvatar();
            Assert.IsNotNull(baseAvatar);

            GameObject carryFbx = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureCarryBuilder.CarryAnimationsFbxAssetPath);
            Assert.IsNotNull(carryFbx, $"Missing carry animations FBX at '{RemanenciaCreatureCarryBuilder.CarryAnimationsFbxAssetPath}'.");
            Assert.AreEqual(0, carryFbx.GetComponentsInChildren<MeshFilter>(true).Length, "Carry FBX must have 0 meshes.");
            Assert.AreEqual(0, carryFbx.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length);

            var importer = AssetImporter.GetAtPath(RemanenciaCreatureCarryBuilder.CarryAnimationsFbxAssetPath) as ModelImporter;
            Assert.IsNotNull(importer);
            Assert.IsTrue(importer.importAnimation);
            Assert.AreEqual(ModelImporterAnimationType.Generic, importer.animationType);
            Assert.AreEqual(ModelImporterAvatarSetup.CopyFromOther, importer.avatarSetup);
            Assert.AreEqual(baseAvatar, importer.sourceAvatar);

            Transform rigRoot = FindChildRecursive(carryFbx.transform, "Root");
            Assert.IsNotNull(rigRoot);
            Assert.AreEqual(104, rigRoot.GetComponentsInChildren<Transform>(true).Length,
                "Carry animations FBX must match exact 104 deform bones.");

            var loadedCarryClips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(RemanenciaCreatureCarryBuilder.CarryAnimationsFbxAssetPath))
            {
                if (sub is AnimationClip c && !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    loadedCarryClips[c.name] = c;
                }
            }
            Assert.AreEqual(4, loadedCarryClips.Count);

            foreach (var (name, expectedLoop, expectedSec) in RemanenciaCreatureCarryBuilder.ExpectedCarryAnimationClips)
            {
                Assert.IsTrue(loadedCarryClips.TryGetValue(name, out AnimationClip clip), $"Missing carry clip '{name}'.");
                Assert.AreEqual(expectedLoop, clip.isLooping, $"Clip '{name}' loop mismatch.");
                Assert.AreEqual(expectedSec, clip.length, 0.08f, $"Clip '{name}' length mismatch.");
                Assert.AreEqual(30f, clip.frameRate, 0.01f);
            }

            // Verify shared AnimatorController has ALL 9 originals + ALL 3 new states
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath);
            Assert.IsNotNull(controller);
            var controllerClips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (ChildAnimatorState cs in controller.layers[0].stateMachine.states)
            {
                controllerClips[cs.state.name] = cs.state.motion as AnimationClip;
            }
            Assert.AreEqual(13, controllerClips.Count, "Shared AnimatorController must expose 9 baseline + 4 carry states (13 total).");

            foreach (var (name, _, _) in RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips)
            {
                Assert.IsTrue(controllerClips.ContainsKey(name), $"Baseline state '{name}' missing.");
            }
            foreach (var (name, _, _) in RemanenciaCreatureCarryBuilder.ExpectedCarryAnimationClips)
            {
                Assert.IsTrue(controllerClips.ContainsKey(name), $"Carry state '{name}' missing.");
                Assert.IsNotNull(controllerClips[name]);
            }
        }

        [Test]
        public void BehaviorLab_ContainsLabOnlyRiemannRemnant_AndRemainsExcludedFromBuildSettings()
        {
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                Assert.IsFalse(string.Equals(s.path, RemanenciaCreatureBehaviorBuilder.BehaviorLabScenePath, StringComparison.OrdinalIgnoreCase),
                    "BehaviorLab must stay excluded from EditorBuildSettings.");
            }

            Scene lab = EditorSceneManager.OpenScene(RemanenciaCreatureBehaviorBuilder.BehaviorLabScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(lab.IsValid());
                GameObject remnant = GameObject.Find(RemanenciaCreatureCarryBuilder.LabRemnantName);
                Assert.IsNotNull(remnant, $"Missing '{RemanenciaCreatureCarryBuilder.LabRemnantName}' in BehaviorLab.");
                Assert.IsNull(GameObject.Find("Hotel_Evidence_RiemannRemains"),
                    "Production Hotel_Evidence_RiemannRemains must NOT be placed inside BehaviorLab.");

                var mf = remnant.GetComponent<MeshFilter>();
                Assert.IsNotNull(mf);
                Mesh expectedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ElRimanSkeletalLegMeshGenerator.MeshAssetPath);
                Assert.AreEqual(expectedMesh, mf.sharedMesh, "Lab remnant must reuse M_Remanencia_ElRimanSkeletalLeftLeg.");

                var mr = remnant.GetComponent<MeshRenderer>();
                Assert.IsNotNull(mr);
                Material expectedMat = AssetDatabase.LoadAssetAtPath<Material>(PrimaryHotelEvidenceMigration.BoneMatPath);
                Assert.AreEqual(expectedMat, mr.sharedMaterial, "Lab remnant must reuse Remanencia_RiemannBone material.");

                Assert.IsNotNull(remnant.GetComponent<Collider>());
                Assert.IsNotNull(remnant.GetComponent<Rigidbody>());
                var targetMarker = remnant.GetComponent<RemanenciaScavengingTarget>();
                Assert.IsNotNull(targetMarker, "BehaviorLab_RiemannRemnant must have RemanenciaScavengingTarget attached.");
                Assert.IsTrue(targetMarker.InitiallyAvailable);
                Assert.LessOrEqual(Vector3.Distance(remnant.transform.position, new Vector3(2.50f, 0.00f, 4.40f)), 0.02f,
                    "Default BehaviorLab_RiemannRemnant position must sit outside 1.45 m pickup range so approach runs by default.");

                GameObject cachePoint = GameObject.Find(RemanenciaCreatureCarryBuilder.LabCachePointName);
                Assert.IsNotNull(cachePoint, $"Missing '{RemanenciaCreatureCarryBuilder.LabCachePointName}' in BehaviorLab.");
                Assert.AreEqual(0, cachePoint.GetComponentsInChildren<Renderer>(true).Length,
                    "BehaviorLab_FemaleDenCachePoint should be a pure Transform without visible mesh.");
                Assert.AreEqual(0, cachePoint.GetComponentsInChildren<Collider>(true).Length,
                    "BehaviorLab_FemaleDenCachePoint should not have colliders.");

                GameObject anchorsRoot = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
                Assert.IsNotNull(anchorsRoot);
                Assert.IsFalse(cachePoint.transform.IsChildOf(anchorsRoot.transform),
                    "BehaviorLab_FemaleDenCachePoint must NOT be part of Remanencia_Fauna_Anchors.");

                var harness = UnityEngine.Object.FindFirstObjectByType<RemanenciaCreatureBehaviorLabHarness>();
                Assert.IsNotNull(harness);
                Assert.AreEqual(remnant, harness.LabRemnant);
                Assert.AreEqual(cachePoint.transform, harness.FemaleDenCachePoint);
                Assert.IsNotNull(harness.FemaleForagingPoints);
                Assert.AreEqual(RemanenciaCreatureCarryBuilder.ExpectedForagingPoints.Length, harness.FemaleForagingPoints.Count);
                for (int i = 0; i < RemanenciaCreatureCarryBuilder.ExpectedForagingPoints.Length; i++)
                {
                    var (ptName, _) = RemanenciaCreatureCarryBuilder.ExpectedForagingPoints[i];
                    GameObject ptGo = GameObject.Find(ptName);
                    Assert.IsNotNull(ptGo, $"Missing foraging point '{ptName}' in BehaviorLab.");
                    Assert.AreEqual(0, ptGo.GetComponentsInChildren<Renderer>(true).Length);
                    Assert.AreEqual(0, ptGo.GetComponentsInChildren<Collider>(true).Length);
                    Assert.IsFalse(ptGo.transform.IsChildOf(anchorsRoot.transform),
                        $"'{ptName}' must NOT be part of Remanencia_Fauna_Anchors.");
                    Assert.AreSame(ptGo.transform, harness.FemaleForagingPoints[i]);
                }
                Assert.IsNotNull(harness.FemaleCarryBehavior);
                Assert.IsNotNull(harness.FemaleScavengingBehavior, "BehaviorLab Female instance must carry RemanenciaFemaleScavengingBehavior.");
                Assert.IsFalse(harness.IsAutonomousScavengingEnabled, "Autonomous scavenging must default to disabled.");
                Assert.IsFalse(harness.FemaleScavengingBehavior.IsAutonomousEnabled);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void AnimationDriver_FullPathAndShortNameHashes_MatchSerializedControllerStatesAndMotions()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath);
            Assert.IsNotNull(controller, "Shared AC_Remanencia_Creature.controller is missing.");
            Assert.Greater(controller.layers.Length, RemanenciaCreatureAnimationDriver.BaseLayerIndex);

            AnimatorControllerLayer baseLayer = controller.layers[RemanenciaCreatureAnimationDriver.BaseLayerIndex];
            Assert.AreEqual(RemanenciaCreatureAnimationDriver.BaseLayerName, baseLayer.name,
                "Layer 0 name must match RemanenciaCreatureAnimationDriver.BaseLayerName.");
            Assert.AreEqual(0, baseLayer.stateMachine.stateMachines.Length,
                "AC_Remanencia_Creature Base Layer is expected to have no sub-state machines.");

            var serializedStatesByFullPath = new Dictionary<string, AnimatorState>(StringComparer.Ordinal);
            foreach (ChildAnimatorState child in baseLayer.stateMachine.states)
            {
                string fullPath = baseLayer.name + "." + child.state.name;
                serializedStatesByFullPath[fullPath] = child.state;
            }
            Assert.AreEqual(13, serializedStatesByFullPath.Count,
                "AC_Remanencia_Creature must expose all 13 root states on Base Layer.");

            foreach (RemanenciaCreatureLocomotionState loc in Enum.GetValues(typeof(RemanenciaCreatureLocomotionState)))
            {
                string fullPath = RemanenciaCreatureAnimationDriver.GetStateFullPathName(loc);
                Assert.IsTrue(serializedStatesByFullPath.TryGetValue(fullPath, out AnimatorState state),
                    $"Locomotion state '{loc}' full path '{fullPath}' does not exist in AC_Remanencia_Creature.");
                Assert.IsNotNull(state.motion,
                    $"Locomotion state '{fullPath}' must reference a valid Motion asset.");

                int expectedShortHash = Animator.StringToHash(state.name);
                int expectedFullPathHash = Animator.StringToHash(fullPath);
                Assert.AreEqual(expectedShortHash, RemanenciaCreatureAnimationDriver.GetStateHash(loc),
                    $"Short-name hash mismatch for locomotion state '{loc}'.");
                Assert.AreEqual(expectedFullPathHash, RemanenciaCreatureAnimationDriver.GetStateFullPathHash(loc),
                    $"Full-path hash mismatch for locomotion state '{loc}'.");
                Assert.AreNotEqual(expectedShortHash, expectedFullPathHash,
                    $"Full-path hash and short-name hash must remain distinct for '{fullPath}'.");
            }

            foreach (RemanenciaCreatureOneShotAction action in Enum.GetValues(typeof(RemanenciaCreatureOneShotAction)))
            {
                if (action == RemanenciaCreatureOneShotAction.None) continue;

                string fullPath = RemanenciaCreatureAnimationDriver.GetOneShotFullPathName(action);
                Assert.IsTrue(serializedStatesByFullPath.TryGetValue(fullPath, out AnimatorState state),
                    $"One-shot action '{action}' full path '{fullPath}' does not exist in AC_Remanencia_Creature.");
                Assert.IsNotNull(state.motion,
                    $"One-shot state '{fullPath}' must reference a valid Motion asset.");

                int expectedShortHash = Animator.StringToHash(state.name);
                int expectedFullPathHash = Animator.StringToHash(fullPath);
                Assert.AreEqual(expectedShortHash, RemanenciaCreatureAnimationDriver.GetOneShotHash(action),
                    $"Short-name hash mismatch for one-shot action '{action}'.");
                Assert.AreEqual(expectedFullPathHash, RemanenciaCreatureAnimationDriver.GetOneShotFullPathHash(action),
                    $"Full-path hash mismatch for one-shot action '{action}'.");
                Assert.AreNotEqual(expectedShortHash, expectedFullPathHash,
                    $"Full-path hash and short-name hash must remain distinct for '{fullPath}'.");
            }

            Assert.AreEqual(
                Animator.StringToHash("Base Layer.RC_Carry_Climb_Loop"),
                RemanenciaCreatureAnimationDriver.CarryClimbLoopFullPathHash);
            Assert.AreEqual(
                Animator.StringToHash("RC_Carry_Climb_Loop"),
                RemanenciaCreatureAnimationDriver.CarryClimbLoopHash);
        }
    }
}
