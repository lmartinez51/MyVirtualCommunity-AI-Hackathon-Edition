using System;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class RemanenciaProductionFemaleEditModeTests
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
        public void ProductionScene_DeploysSingleFemaleAtSupplyStorage_WithBootstrapAndPureProtectedEvidence()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());

                var bootstraps = UnityEngine.Object.FindObjectsByType<RemanenciaProductionFemaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.AreEqual(1, bootstraps.Length, "Production scene must contain exactly one RemanenciaProductionFemaleBootstrap.");

                var evasiveFemales = UnityEngine.Object.FindObjectsByType<RemanenciaFemaleEvasiveBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.AreEqual(1, evasiveFemales.Length, "Production scene must contain exactly one Female creature instance.");

                var males = UnityEngine.Object.FindObjectsByType<RemanenciaMaleTerritorialBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.AreEqual(0, males.Length, "07.48A must NOT deploy a Male creature into production scene.");

                RemanenciaProductionFemaleBootstrap bootstrap = bootstraps[0];
                GameObject femaleGo = bootstrap.FemaleCreatureInstance;
                Assert.IsNotNull(femaleGo);
                Assert.AreEqual(RemanenciaProductionFemaleBuilder.FemaleInstanceName, femaleGo.name);
                Assert.AreSame(evasiveFemales[0].gameObject, femaleGo);

                GameObject anchorsObj = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
                Assert.IsNotNull(anchorsObj);
                Assert.AreSame(anchorsObj.transform, bootstrap.HabitatAnchorsRoot);

                var anchors = new RemanenciaCreatureHabitatAnchors();
                Assert.IsTrue(anchors.BindFromRoot(anchorsObj.transform), string.Join("; ", anchors.ValidationErrors));
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Renderer>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Collider>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Light>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<Rigidbody>(true).Length);
                Assert.AreEqual(0, anchorsObj.GetComponentsInChildren<MonoBehaviour>(true).Length);

                Assert.LessOrEqual(Vector3.Distance(femaleGo.transform.position, anchors.FemaleDenSupplyStorage.position), 0.02f,
                    "Production Female must start at Remanencia_Fauna_FemaleDen_SupplyStorage.");

                Assert.AreEqual(1, femaleGo.GetComponents<RemanenciaCreatureLocomotionMotor>().Length);
                Assert.AreEqual(1, femaleGo.GetComponents<RemanenciaCreatureAnimationDriver>().Length);
                Assert.AreEqual(1, femaleGo.GetComponents<RemanenciaCreaturePerceptionSensor>().Length);
                Assert.AreEqual(1, femaleGo.GetComponents<RemanenciaFemaleEvasiveBehavior>().Length);
                Assert.AreEqual(1, femaleGo.GetComponents<RemanenciaFemaleRemnantCarryBehavior>().Length);
                Assert.AreEqual(1, femaleGo.GetComponents<RemanenciaFemaleScavengingBehavior>().Length);

                var anim = femaleGo.GetComponent<Animator>();
                Assert.IsNotNull(anim);
                var expectedController = AssetDatabase.LoadAssetAtPath<AnimatorController>(RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath);
                Assert.AreEqual(expectedController, anim.runtimeAnimatorController);
                Assert.IsNotNull(FindChildRecursive(femaleGo.transform, RemanenciaFemaleRemnantCarryBehavior.MouthSocketName));
                Assert.IsFalse(femaleGo.GetComponent<RemanenciaFemaleScavengingBehavior>().IsAutonomousEnabled,
                    "Production scavenging must default to disabled.");

                // Protected narrative evidence invariant
                GameObject remains = GameObject.Find(RemanenciaProductionFemaleBuilder.ProtectedRemainsName);
                Assert.IsNotNull(remains);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, RemanenciaProductionFemaleBuilder.ProtectedRemainsExpectedPosition), 0.02f);
                Assert.IsNull(remains.GetComponent<RemanenciaScavengingTarget>(),
                    "Protected Hotel_Evidence_RiemannRemains must NOT carry RemanenciaScavengingTarget.");
                Assert.IsNotNull(remains.GetComponent<MeshFilter>());
                Assert.IsNotNull(remains.GetComponent<MeshRenderer>());
                Assert.IsNotNull(remains.GetComponent<BoxCollider>());
                Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<RemanenciaScavengingTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
                    "07.48A must not add any RemanenciaScavengingTarget objects to production scene.");

                // Scene light budget invariant
                Assert.AreEqual(18, UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
                    "BackroomsLevel1Scene must maintain exact 18 Unity Light components.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ProductionFemaleBuilder_IsIdempotent()
        {
            RemanenciaProductionFemaleBuilder.DeployProductionFemaleToBackroomsScene();
            RemanenciaProductionFemaleBuilder.DeployProductionFemaleToBackroomsScene();

            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            try
            {
                Assert.IsTrue(prodScene.IsValid());
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RemanenciaProductionFemaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RemanenciaFemaleEvasiveBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RemanenciaFemaleScavengingBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
                Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<RemanenciaMaleTerritorialBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);

                GameObject remains = GameObject.Find(RemanenciaProductionFemaleBuilder.ProtectedRemainsName);
                Assert.IsNotNull(remains);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, RemanenciaProductionFemaleBuilder.ProtectedRemainsExpectedPosition), 0.02f);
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
