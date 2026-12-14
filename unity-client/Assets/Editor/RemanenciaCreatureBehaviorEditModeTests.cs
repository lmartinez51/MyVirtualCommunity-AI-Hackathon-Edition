using System;
using System.Collections.Generic;
using System.IO;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class RemanenciaCreatureBehaviorEditModeTests
    {
        [Test]
        public void VariantPrefabs_HaveSensorAndDistinctBehaviors_InactiveByDefault_BasePrototypeUntouched()
        {
            // 1. Base canonical prototype MUST stay 100% pure (zero MonoBehaviours, zero Animators)
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.PrefabAssetPath);
            Assert.IsNotNull(basePrefab, "Base prototype prefab missing.");
            Assert.AreEqual(0, basePrefab.GetComponentsInChildren<MonoBehaviour>(true).Length,
                "Canonical base prototype prefab must remain completely untouched with 0 MonoBehaviours.");
            Assert.AreEqual(0, basePrefab.GetComponentsInChildren<Animator>(true).Length,
                "Canonical base prototype prefab must remain untouched with 0 Animators.");

            // 2. Male prefab: Sensor + MaleTerritorialBehavior (inactive & territorial OFF by default), no Female behavior
            GameObject malePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.MalePrefabAssetPath);
            Assert.IsNotNull(malePrefab, "Male prefab missing.");
            var maleDriver = malePrefab.GetComponent<RemanenciaCreatureAnimationDriver>();
            var maleMotor = malePrefab.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var maleSensor = malePrefab.GetComponent<RemanenciaCreaturePerceptionSensor>();
            var maleBehavior = malePrefab.GetComponent<RemanenciaMaleTerritorialBehavior>();
            Assert.IsNotNull(maleDriver);
            Assert.IsNotNull(maleMotor);
            Assert.IsNotNull(maleSensor, "Male prefab must have RemanenciaCreaturePerceptionSensor.");
            Assert.IsNotNull(maleBehavior, "Male prefab must have RemanenciaMaleTerritorialBehavior.");
            Assert.IsNull(malePrefab.GetComponent<RemanenciaFemaleEvasiveBehavior>(), "Male prefab must NOT carry Female behavior.");
            Assert.AreEqual(RemanenciaMaleBehaviorState.Inactive, maleBehavior.CurrentState);
            Assert.IsFalse(maleBehavior.IsInitialized);
            Assert.IsFalse(maleBehavior.IsTerritorialModeEnabled, "Male must default to cautious initial phase (territorial=false).");

            // 3. Female prefab: Sensor + FemaleEvasiveBehavior (inactive by default), no Male behavior
            GameObject femalePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath);
            Assert.IsNotNull(femalePrefab, "Female prefab missing.");
            var femaleDriver = femalePrefab.GetComponent<RemanenciaCreatureAnimationDriver>();
            var femaleMotor = femalePrefab.GetComponent<RemanenciaCreatureLocomotionMotor>();
            var femaleSensor = femalePrefab.GetComponent<RemanenciaCreaturePerceptionSensor>();
            var femaleBehavior = femalePrefab.GetComponent<RemanenciaFemaleEvasiveBehavior>();
            Assert.IsNotNull(femaleDriver);
            Assert.IsNotNull(femaleMotor);
            Assert.IsNotNull(femaleSensor, "Female prefab must have RemanenciaCreaturePerceptionSensor.");
            Assert.IsNotNull(femaleBehavior, "Female prefab must have RemanenciaFemaleEvasiveBehavior.");
            Assert.IsNull(femalePrefab.GetComponent<RemanenciaMaleTerritorialBehavior>(), "Female prefab must NOT carry Male behavior.");
            Assert.AreEqual(RemanenciaFemaleBehaviorState.Inactive, femaleBehavior.CurrentState);
            Assert.IsFalse(femaleBehavior.IsInitialized);

            // 4. Shared AnimatorController + no Rigidbody/NavMeshAgent
            var maleAnim = malePrefab.GetComponent<Animator>();
            var femaleAnim = femalePrefab.GetComponent<Animator>();
            var expectedController = AssetDatabase.LoadAssetAtPath<AnimatorController>(RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath);
            Assert.AreEqual(expectedController, maleAnim.runtimeAnimatorController);
            Assert.AreEqual(expectedController, femaleAnim.runtimeAnimatorController);
            Assert.AreEqual(0, malePrefab.GetComponentsInChildren<Rigidbody>(true).Length);
            Assert.AreEqual(0, femalePrefab.GetComponentsInChildren<Rigidbody>(true).Length);
            Assert.AreEqual(0, malePrefab.GetComponentsInChildren<NavMeshAgent>(true).Length);
            Assert.AreEqual(0, femalePrefab.GetComponentsInChildren<NavMeshAgent>(true).Length);
        }

        [Test]
        public void AnchorBinding_DetectsMissingAndDuplicateAnchors()
        {
            var tempRoot = new GameObject("TempAnchorTestRoot");
            try
            {
                // Empty root -> detects all 13 missing
                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsFalse(anchors.BindFromRoot(tempRoot.transform));
                Assert.AreEqual(13, anchors.ValidationErrors.Count);

                // Populate 13 valid anchors
                foreach (string name in RemanenciaCreatureHabitatAnchors.RequiredAnchorNames)
                {
                    var child = new GameObject(name);
                    child.transform.SetParent(tempRoot.transform, false);
                }
                Assert.IsTrue(anchors.BindFromRoot(tempRoot.transform), string.Join("; ", anchors.ValidationErrors));
                Assert.IsTrue(anchors.IsMaleComplete);
                Assert.IsTrue(anchors.IsFemaleComplete);

                // Add a duplicate anchor -> validation catches duplicate clearly
                var dup = new GameObject(RemanenciaCreatureHabitatAnchors.RequiredAnchorNames[0]);
                dup.transform.SetParent(tempRoot.transform, false);
                Assert.IsFalse(anchors.BindFromRoot(tempRoot.transform));
                Assert.IsTrue(anchors.ValidationErrors.Count >= 1);
                StringAssert.Contains("Duplicate", anchors.ValidationErrors[0]);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }
        }

        [Test]
        public void BehaviorLab_Exists_ExcludedFromBuildSettings_HasValid13Anchors_AndCleanComponents()
        {
            string fullScenePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", RemanenciaCreatureBehaviorBuilder.BehaviorLabScenePath));
            Assert.IsTrue(File.Exists(fullScenePath), $"Missing BehaviorLab at '{fullScenePath}'.");

            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                Assert.IsFalse(string.Equals(s.path, RemanenciaCreatureBehaviorBuilder.BehaviorLabScenePath, StringComparison.OrdinalIgnoreCase),
                    "BehaviorLab must NEVER be included in EditorBuildSettings.scenes.");
            }

            Scene scene = EditorSceneManager.OpenScene(RemanenciaCreatureBehaviorBuilder.BehaviorLabScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(scene.IsValid());

                GameObject anchorsObj = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
                Assert.IsNotNull(anchorsObj, "BehaviorLab missing Remanencia_Fauna_HabitatAnchors root.");

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(anchorsObj.transform), string.Join("; ", anchors.ValidationErrors));

                // Production invariant check: anchor GameObjects carry zero renderers/colliders/lights/rigidbodies
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Renderer>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Collider>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Light>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Rigidbody>(true).Length);

                var harness = UnityEngine.Object.FindFirstObjectByType<RemanenciaCreatureBehaviorLabHarness>();
                Assert.IsNotNull(harness, "BehaviorLab_Harness missing.");
                Assert.IsNotNull(harness.MaleBehavior);
                Assert.IsNotNull(harness.FemaleBehavior);
                Assert.IsNotNull(harness.DummyObserver);
                Assert.IsNotNull(harness.SimulatedFlashlight);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ProductionScene_13Anchors_BindCleanly_AndRemainPure()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                GameObject anchorsObj = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
                Assert.IsNotNull(anchorsObj, "Production BackroomsLevel1Scene missing Remanencia_Fauna_HabitatAnchors.");

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(anchorsObj.transform),
                    $"Production anchor binding failed: {string.Join("; ", anchors.ValidationErrors)}");

                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Renderer>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Collider>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Light>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Rigidbody>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<MonoBehaviour>(true).Length);
            }
            finally
            {
                // Leave production scene completely unmodified
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
    }
}
