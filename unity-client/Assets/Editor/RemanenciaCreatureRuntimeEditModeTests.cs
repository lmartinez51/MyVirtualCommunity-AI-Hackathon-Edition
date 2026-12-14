using System;
using System.Collections.Generic;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class RemanenciaCreatureRuntimeEditModeTests
    {
        [Test]
        public void SharedAnimatorController_HasAllNineClips_AndProperLoopConfiguration()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath);
            Assert.IsNotNull(controller, $"Missing shared AnimatorController at '{RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath}'.");
            Assert.GreaterOrEqual(controller.layers.Length, 1);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            Assert.IsNotNull(sm.defaultState);
            Assert.AreEqual("RC_Idle_Rest_Loop", sm.defaultState.name);

            var stateClips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (ChildAnimatorState cs in sm.states)
            {
                stateClips[cs.state.name] = cs.state.motion as AnimationClip;
            }

            Assert.GreaterOrEqual(stateClips.Count, RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips.Length,
                "AnimatorController must expose all 9 baseline RC_* states.");

            foreach (var (name, isLoop, expectedSec) in RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips)
            {
                Assert.IsTrue(stateClips.TryGetValue(name, out AnimationClip clip), $"Missing state '{name}' in controller.");
                Assert.IsNotNull(clip, $"State '{name}' has null motion clip.");
                Assert.AreEqual(name, clip.name);
                Assert.AreEqual(isLoop, clip.isLooping, $"Clip '{name}' loop setting mismatch.");
                Assert.AreEqual(expectedSec, clip.length, 0.08f);
            }
        }

        [Test]
        public void VariantPrefabs_HaveSharedController_BaseAvatar_Driver_AndDistinctProfiles()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath);
            Avatar baseAvatar = RemanenciaCreatureModelLabBuilder.LoadBaseCreatureAvatar();
            Assert.IsNotNull(controller);
            Assert.IsNotNull(baseAvatar);

            // Base prototype prefab must stay untouched (0 Animators, 0 MonoBehaviours)
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.PrefabAssetPath);
            Assert.IsNotNull(basePrefab);
            Assert.AreEqual(0, basePrefab.GetComponentsInChildren<Animator>(true).Length, "Canonical base prototype must stay free of Animator.");
            Assert.AreEqual(0, basePrefab.GetComponentsInChildren<MonoBehaviour>(true).Length, "Canonical base prototype must stay free of MonoBehaviours.");

            var profiles = new Dictionary<string, RemanenciaCreatureMovementProfile>();
            foreach (var (label, path) in new[]
            {
                ("Male", RemanenciaCreatureModelLabBuilder.MalePrefabAssetPath),
                ("Female", RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath),
            })
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing {label} prefab.");

                Animator[] animators = prefab.GetComponentsInChildren<Animator>(true);
                Assert.AreEqual(1, animators.Length, $"{label} prefab must have exactly 1 root Animator.");
                Assert.AreEqual(prefab, animators[0].gameObject);
                Assert.AreEqual(controller, animators[0].runtimeAnimatorController);
                Assert.AreEqual(baseAvatar, animators[0].avatar);
                Assert.IsFalse(animators[0].applyRootMotion, $"{label} Animator must enforce single-authority applyRootMotion=false.");

                var driver = prefab.GetComponent<RemanenciaCreatureAnimationDriver>();
                var motor = prefab.GetComponent<RemanenciaCreatureLocomotionMotor>();
                Assert.IsNotNull(driver, $"{label} prefab missing RemanenciaCreatureAnimationDriver.");
                Assert.IsNotNull(motor, $"{label} prefab missing RemanenciaCreatureLocomotionMotor.");
                Assert.IsNotNull(motor.Profile);
                Assert.Greater(motor.Profile.walkSpeed, 0.05f);
                Assert.Greater(motor.Profile.creepSpeed, 0.05f);
                Assert.Greater(motor.Profile.runSpeed, motor.Profile.walkSpeed);
                Assert.Greater(motor.Profile.climbSpeed, 0.05f);
                profiles[label] = motor.Profile;
            }

            Assert.AreNotEqual(profiles["Male"].runSpeed, profiles["Female"].runSpeed,
                "Male and Female variants should expose distinct serialized movement profiles.");
        }

        [Test]
        public void RuntimeLabScene_HasBothVariants_MP1_FP_And360mFR1Wall_AndExcludedFromBuild()
        {
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                Assert.IsFalse(string.Equals(s.path, RemanenciaCreatureRuntimeBuilder.RuntimeLabScenePath, StringComparison.OrdinalIgnoreCase),
                    "RemanenciaCreatureRuntimeLab must remain excluded from EditorBuildSettings.");
            }

            Scene lab = EditorSceneManager.OpenScene(RemanenciaCreatureRuntimeBuilder.RuntimeLabScenePath, OpenSceneMode.Single);
            Assert.IsTrue(lab.IsValid());

            Assert.IsNotNull(GameObject.Find("Remanencia_MaleCreature"));
            Assert.IsNotNull(GameObject.Find("Remanencia_FemaleCreature"));
            Assert.IsNotNull(GameObject.Find("BreachFrame_MP1"));
            Assert.IsNotNull(GameObject.Find("BreachFrame_FP1"));
            Assert.IsNotNull(GameObject.Find("BreachFrame_FP2"));
            Assert.IsNotNull(GameObject.Find("BreachFrame_FP3"));

            GameObject wall = GameObject.Find("VerticalClimbWall_FR1");
            Assert.IsNotNull(wall, "F-R1 vertical climb wall missing in RuntimeLab.");
            Assert.AreEqual(3.60f, wall.transform.localScale.y, 0.02f, "F-R1 wall must represent ~3.60 m vertical elevation.");

            var harness = UnityEngine.Object.FindFirstObjectByType<RemanenciaCreatureRuntimeLabHarness>();
            Assert.IsNotNull(harness, "RuntimeLab_Harness missing.");
        }
    }
}
