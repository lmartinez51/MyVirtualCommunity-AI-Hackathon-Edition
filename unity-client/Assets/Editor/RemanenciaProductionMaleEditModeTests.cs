using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class RemanenciaProductionMaleEditModeTests
    {
        [Test]
        public void ProductionScene_DeploysSingleMaleAndFemale_IndependentComponents_AndPureAnchors()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());

                var maleBootstraps = UnityEngine.Object.FindObjectsByType<RemanenciaProductionMaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var femaleBootstraps = UnityEngine.Object.FindObjectsByType<RemanenciaProductionFemaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var males = UnityEngine.Object.FindObjectsByType<RemanenciaMaleTerritorialBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var females = UnityEngine.Object.FindObjectsByType<RemanenciaFemaleEvasiveBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None);

                Assert.AreEqual(1, maleBootstraps.Length, "Production scene must contain exactly one RemanenciaProductionMaleBootstrap.");
                Assert.AreEqual(1, femaleBootstraps.Length, "Production scene must contain exactly one RemanenciaProductionFemaleBootstrap.");
                Assert.AreEqual(1, males.Length, "Production scene must contain exactly one Male creature instance.");
                Assert.AreEqual(1, females.Length, "Production scene must contain exactly one Female creature instance.");

                RemanenciaProductionMaleBootstrap maleBootstrap = maleBootstraps[0];
                RemanenciaProductionFemaleBootstrap femaleBootstrap = femaleBootstraps[0];
                GameObject maleGo = maleBootstrap.MaleCreatureInstance;
                GameObject femaleGo = femaleBootstrap.FemaleCreatureInstance;

                Assert.IsNotNull(maleGo);
                Assert.IsNotNull(femaleGo);
                Assert.AreNotSame(maleGo, femaleGo);
                Assert.AreEqual(RemanenciaProductionMaleBuilder.MaleInstanceName, maleGo.name);
                Assert.AreSame(males[0].gameObject, maleGo);

                GameObject anchorsObj = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
                Assert.IsNotNull(anchorsObj);
                Assert.AreSame(anchorsObj.transform, maleBootstrap.HabitatAnchorsRoot);
                Assert.AreSame(anchorsObj.transform, femaleBootstrap.HabitatAnchorsRoot);

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(anchorsObj.transform), string.Join("; ", anchors.ValidationErrors));
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Renderer>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Collider>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Light>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Rigidbody>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<MonoBehaviour>(true).Length);

                Assert.LessOrEqual(Vector3.Distance(maleGo.transform.position, anchors.MaleDenUnfinishedBay.position), 0.02f,
                    "Production Male must start at Remanencia_Fauna_MaleDen_UnfinishedBay.");

                Assert.AreEqual(1, maleGo.GetComponents<RemanenciaCreatureLocomotionMotor>().Length);
                Assert.AreEqual(1, maleGo.GetComponents<RemanenciaCreatureAnimationDriver>().Length);
                Assert.AreEqual(1, maleGo.GetComponents<RemanenciaCreaturePerceptionSensor>().Length);
                Assert.AreEqual(1, maleGo.GetComponents<RemanenciaMaleTerritorialBehavior>().Length);
                Assert.AreEqual(0, maleGo.GetComponents<RemanenciaFemaleEvasiveBehavior>().Length);
                Assert.AreEqual(0, maleGo.GetComponents<RemanenciaFemaleRemnantCarryBehavior>().Length);
                Assert.AreEqual(0, maleGo.GetComponents<RemanenciaFemaleScavengingBehavior>().Length);

                var maleAnim = maleGo.GetComponent<Animator>();
                var expectedController = AssetDatabase.LoadAssetAtPath<AnimatorController>(RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath);
                Assert.IsNotNull(maleAnim);
                Assert.AreEqual(expectedController, maleAnim.runtimeAnimatorController);
                Assert.IsFalse(males[0].IsTerritorialModeEnabled, "Production Male should start in cautious initial phase.");

                // Independence of locomotion, animation, and perception components between Male and Female
                Assert.AreNotSame(
                    maleGo.GetComponent<RemanenciaCreatureLocomotionMotor>(),
                    femaleGo.GetComponent<RemanenciaCreatureLocomotionMotor>());
                Assert.AreNotSame(
                    maleGo.GetComponent<RemanenciaCreatureAnimationDriver>(),
                    femaleGo.GetComponent<RemanenciaCreatureAnimationDriver>());
                Assert.AreNotSame(
                    maleGo.GetComponent<RemanenciaCreaturePerceptionSensor>(),
                    femaleGo.GetComponent<RemanenciaCreaturePerceptionSensor>());

                // Preserve Female autonomous scavenging configuration & protected evidence
                Assert.IsTrue(femaleBootstrap.AutonomousScavengingEnabled);
                Assert.IsTrue(femaleGo.GetComponent<RemanenciaFemaleScavengingBehavior>().IsAutonomousEnabled);

                GameObject remains = GameObject.Find(RemanenciaProductionMaleBuilder.ProtectedRemainsName);
                Assert.IsNotNull(remains);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, RemanenciaProductionMaleBuilder.ProtectedRemainsExpectedPosition), 0.02f);
                Assert.IsNull(remains.GetComponent<RemanenciaScavengingTarget>());

                Assert.AreEqual(18, UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
                    "BackroomsLevel1Scene must maintain exact 18 Unity Light components.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ProductionMaleBuilder_IsIdempotent()
        {
            RemanenciaProductionMaleBuilder.DeployProductionMaleToBackroomsScene();
            RemanenciaProductionMaleBuilder.DeployProductionMaleToBackroomsScene();

            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RemanenciaProductionMaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RemanenciaProductionFemaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RemanenciaMaleTerritorialBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RemanenciaFemaleEvasiveBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RemanenciaFemaleScavengingBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);

                GameObject remains = GameObject.Find(RemanenciaProductionMaleBuilder.ProtectedRemainsName);
                Assert.IsNotNull(remains);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, RemanenciaProductionMaleBuilder.ProtectedRemainsExpectedPosition), 0.02f);
                Assert.IsNull(remains.GetComponent<RemanenciaScavengingTarget>());
                Assert.AreEqual(18, UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
    }
}
