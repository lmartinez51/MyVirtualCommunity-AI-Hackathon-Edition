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

        [Test]
        public void ProductionMale_TerritoryBounds_ContainAllMaleAnchors()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                GameObject anchorsObj = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
                Assert.IsNotNull(anchorsObj);

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(anchorsObj.transform), string.Join("; ", anchors.ValidationErrors));

                Bounds runtimeBounds = anchors.ComputeMaleTerritoryBounds(1.25f, 2.5f);
                Bounds defaultBounds = anchors.ComputeMaleTerritoryBounds();

                Transform[] maleAnchors =
                {
                    anchors.MaleDenUnfinishedBay,
                    anchors.MaleTerritoryUnfinishedBay,
                    anchors.MalePatrolServiceSpine,
                    anchors.MalePatrolMaintenanceWorkshop,
                    anchors.MalePassageM1,
                };

                for (int i = 0; i < maleAnchors.Length; i++)
                {
                    Transform anchor = maleAnchors[i];
                    Assert.IsNotNull(anchor);
                    Assert.IsTrue(
                        runtimeBounds.Contains(anchor.position),
                        $"Male runtime TerritoryBounds {runtimeBounds} must contain '{anchor.name}' at {anchor.position}.");
                    Assert.IsTrue(
                        defaultBounds.Contains(anchor.position),
                        $"Male default TerritoryBounds {defaultBounds} must contain '{anchor.name}' at {anchor.position}.");
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ProductionMale_TerritoryBounds_ExcludeFemaleHabitatAnchors()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                GameObject anchorsObj = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
                Assert.IsNotNull(anchorsObj);

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(anchorsObj.transform), string.Join("; ", anchors.ValidationErrors));

                Bounds runtimeBounds = anchors.ComputeMaleTerritoryBounds(1.25f, 2.5f);
                Bounds defaultBounds = anchors.ComputeMaleTerritoryBounds();

                Transform[] femaleAnchors =
                {
                    anchors.FemaleDenSupplyStorage,
                    anchors.FemalePassageF1,
                    anchors.FemaleHideoutLinen,
                    anchors.FemalePassageF2,
                    anchors.FemaleHideoutRoom201,
                    anchors.FemalePassageF3,
                    anchors.FemaleHideoutRoom203,
                    anchors.FemaleVerticalChase,
                };

                for (int i = 0; i < femaleAnchors.Length; i++)
                {
                    Transform anchor = femaleAnchors[i];
                    Assert.IsNotNull(anchor);
                    Assert.IsFalse(
                        runtimeBounds.Contains(anchor.position),
                        $"Male runtime TerritoryBounds {runtimeBounds} must NOT contain Female anchor '{anchor.name}' at {anchor.position}.");
                    Assert.IsFalse(
                        defaultBounds.Contains(anchor.position),
                        $"Male default TerritoryBounds {defaultBounds} must NOT contain Female anchor '{anchor.name}' at {anchor.position}.");
                }

                string[] femaleProductionObjects =
                {
                    RemanenciaProductionFemaleBuilder.ProductionDenCacheName,
                    RemanenciaProductionFemaleBuilder.LinenForagingPointName,
                    RemanenciaProductionFemaleBuilder.ScavengedFragmentName,
                    RemanenciaProductionMaleBuilder.ProtectedRemainsName,
                };

                for (int i = 0; i < femaleProductionObjects.Length; i++)
                {
                    GameObject obj = GameObject.Find(femaleProductionObjects[i]);
                    Assert.IsNotNull(obj, $"Expected production object '{femaleProductionObjects[i]}'.");
                    Assert.IsFalse(
                        runtimeBounds.Contains(obj.transform.position),
                        $"Male runtime TerritoryBounds {runtimeBounds} must NOT contain '{obj.name}' at {obj.transform.position}.");
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ProductionMale_TerritorialMode_RemainsDisabledInSerializedProductionScene()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                var males = UnityEngine.Object.FindObjectsByType<RemanenciaMaleTerritorialBehavior>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                Assert.AreEqual(1, males.Length, "Expected exactly one RemanenciaMaleTerritorialBehavior in production scene.");

                RemanenciaMaleTerritorialBehavior male = males[0];
                Assert.IsFalse(male.IsTerritorialModeEnabled, "Production Male must serialize territorialModeEnabled = false.");

                var serialized = new SerializedObject(male);
                SerializedProperty modeProp = serialized.FindProperty("territorialModeEnabled");
                Assert.IsNotNull(modeProp, "Expected serialized field 'territorialModeEnabled' on RemanenciaMaleTerritorialBehavior.");
                Assert.IsFalse(modeProp.boolValue, "Serialized 'territorialModeEnabled' property in BackroomsLevel1Scene must be false.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ProductionMale_SerializedDenArrivalTolerance_AndReturnTimeout_AreConfigured_WithTerritorialDisabled()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                var males = UnityEngine.Object.FindObjectsByType<RemanenciaMaleTerritorialBehavior>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                Assert.AreEqual(1, males.Length);

                RemanenciaMaleTerritorialBehavior male = males[0];
                Assert.IsFalse(male.IsTerritorialModeEnabled, "Production Male territorial mode must remain disabled by default.");
                Assert.AreEqual(0.45f, male.DenArrivalTolerance, 1e-4f,
                    "Expected default production Male DenArrivalTolerance = 0.45 m.");
                Assert.AreEqual(30.0f, male.ReturnToDenTimeoutSeconds, 1e-4f,
                    "Expected default production Male ReturnToDenTimeoutSeconds = 30.0 s.");

                var serialized = new SerializedObject(male);
                SerializedProperty modeProp = serialized.FindProperty("territorialModeEnabled");
                SerializedProperty tolProp = serialized.FindProperty("denArrivalTolerance");
                SerializedProperty timeoutProp = serialized.FindProperty("returnToDenTimeoutSeconds");

                Assert.IsNotNull(modeProp);
                Assert.IsNotNull(tolProp);
                Assert.IsNotNull(timeoutProp);
                Assert.IsFalse(modeProp.boolValue);
                Assert.AreEqual(0.45f, tolProp.floatValue, 1e-4f);
                Assert.AreEqual(30.0f, timeoutProp.floatValue, 1e-4f);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ProductionMale_SerializedPatrolDwellDurations_AreConfigured_WithTerritorialDisabled()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                var males = UnityEngine.Object.FindObjectsByType<RemanenciaMaleTerritorialBehavior>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                Assert.AreEqual(1, males.Length);

                RemanenciaMaleTerritorialBehavior male = males[0];
                Assert.IsFalse(male.IsTerritorialModeEnabled, "Production Male territorial mode must remain disabled by default.");
                Assert.AreEqual(1.6f, male.WaypointDwellDuration, 1e-4f,
                    "Expected default production Male WaypointDwellDuration = 1.6 s.");
                Assert.AreEqual(2.4f, male.DenPatrolDwellDuration, 1e-4f,
                    "Expected default production Male DenPatrolDwellDuration = 2.4 s.");

                var serialized = new SerializedObject(male);
                SerializedProperty modeProp = serialized.FindProperty("territorialModeEnabled");
                SerializedProperty waypointDwellProp = serialized.FindProperty("waypointDwellDuration");
                SerializedProperty denDwellProp = serialized.FindProperty("denPatrolDwellDuration");

                Assert.IsNotNull(modeProp);
                Assert.IsNotNull(waypointDwellProp);
                Assert.IsNotNull(denDwellProp);
                Assert.IsFalse(modeProp.boolValue);
                Assert.AreEqual(1.6f, waypointDwellProp.floatValue, 1e-4f);
                Assert.AreEqual(2.4f, denDwellProp.floatValue, 1e-4f);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
    }
}
