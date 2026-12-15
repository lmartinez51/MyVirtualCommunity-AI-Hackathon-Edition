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
                Assert.AreEqual(1, males.Length, "07.49A production scene must contain one Male creature instance alongside Female.");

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

                var scav = femaleGo.GetComponent<RemanenciaFemaleScavengingBehavior>();
                var anim = femaleGo.GetComponent<Animator>();
                Assert.IsNotNull(anim);
                var expectedController = AssetDatabase.LoadAssetAtPath<AnimatorController>(RemanenciaCreatureRuntimeBuilder.AnimatorControllerPath);
                Assert.AreEqual(expectedController, anim.runtimeAnimatorController);
                Assert.IsNotNull(FindChildRecursive(femaleGo.transform, RemanenciaFemaleRemnantCarryBehavior.MouthSocketName));
                Assert.IsTrue(bootstrap.AutonomousScavengingEnabled, "07.48C production bootstrap must have autonomousScavengingEnabled = true.");
                Assert.IsTrue(scav.IsAutonomousEnabled, "07.48C production Female scavenging must be enabled by default.");

                // Protected narrative evidence invariant
                GameObject remains = GameObject.Find(RemanenciaProductionFemaleBuilder.ProtectedRemainsName);
                Assert.IsNotNull(remains);
                Assert.LessOrEqual(Vector3.Distance(remains.transform.position, RemanenciaProductionFemaleBuilder.ProtectedRemainsExpectedPosition), 0.02f);
                Assert.IsNull(remains.GetComponent<RemanenciaScavengingTarget>(),
                    "Protected Hotel_Evidence_RiemannRemains must NOT carry RemanenciaScavengingTarget.");
                Assert.IsNotNull(remains.GetComponent<MeshFilter>());
                Assert.IsNotNull(remains.GetComponent<MeshRenderer>());
                Assert.IsNotNull(remains.GetComponent<BoxCollider>());

                // 07.48B Independent production scavenging target invariants
                var targets = UnityEngine.Object.FindObjectsByType<RemanenciaScavengingTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.AreEqual(1, targets.Length, "07.48B requires exactly one production RemanenciaScavengingTarget.");
                GameObject fragmentGo = targets[0].gameObject;
                Assert.AreEqual(RemanenciaProductionFemaleBuilder.ScavengedFragmentName, fragmentGo.name);
                Assert.AreNotSame(remains, fragmentGo);
                Assert.IsTrue(targets[0].InitiallyAvailable);
                Assert.IsFalse(fragmentGo.transform.IsChildOf(anchorsObj.transform));

                var fragMeshFilter = fragmentGo.GetComponent<MeshFilter>();
                Mesh expectedFragMesh = AssetDatabase.LoadAssetAtPath<Mesh>(RemanenciaProductionFemaleBuilder.ScavengedFragmentMeshAssetPath);
                Mesh humanLegMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ElRimanSkeletalLegMeshGenerator.MeshAssetPath);
                Assert.IsNotNull(expectedFragMesh);
                Assert.IsNotNull(fragMeshFilter);
                Assert.AreEqual(expectedFragMesh, fragMeshFilter.sharedMesh);
                Assert.AreNotEqual(humanLegMesh, fragMeshFilter.sharedMesh, "Production target must NOT reuse El Riman leg mesh.");

                var fragCol = fragmentGo.GetComponent<MeshCollider>();
                var fragRb = fragmentGo.GetComponent<Rigidbody>();
                Assert.IsNotNull(fragCol);
                Assert.IsTrue(fragCol.convex);
                Assert.IsNotNull(fragRb);
                Assert.IsFalse(fragRb.isKinematic);

                float distFromDenXZ = Vector2.Distance(
                    new Vector2(fragmentGo.transform.position.x, fragmentGo.transform.position.z),
                    new Vector2(anchors.FemaleDenSupplyStorage.position.x, anchors.FemaleDenSupplyStorage.position.z));
                Assert.GreaterOrEqual(distFromDenXZ, scav.DiscoveryRadius + 0.50f,
                    "Production target must sit outside FemaleDenSupplyStorage DiscoveryRadius by at least 0.50 m.");

                // Production Den Cache Point invariants
                Transform cachePt = bootstrap.ProductionDenCachePoint;
                Assert.IsNotNull(cachePt);
                Assert.AreEqual(RemanenciaProductionFemaleBuilder.ProductionDenCacheName, cachePt.name);
                Assert.IsFalse(cachePt.IsChildOf(anchorsObj.transform));
                Assert.AreEqual(0, cachePt.GetComponentsInChildren<Renderer>(true).Length);
                Assert.AreEqual(0, cachePt.GetComponentsInChildren<Collider>(true).Length);
                float cacheToDenXZ = Vector2.Distance(
                    new Vector2(cachePt.position.x, cachePt.position.z),
                    new Vector2(anchors.FemaleDenSupplyStorage.position.x, anchors.FemaleDenSupplyStorage.position.z));
                Assert.LessOrEqual(cacheToDenXZ, 2.0f, "Production cache point should sit near Supply Storage den.");

                // Ordered Production Foraging Route invariants
                Assert.IsNotNull(bootstrap.ProductionForagingPoints);
                Assert.AreEqual(3, bootstrap.ProductionForagingPoints.Count);
                Assert.AreSame(anchors.FemalePassageF1, bootstrap.ProductionForagingPoints[0]);
                Assert.AreSame(anchors.FemaleHideoutLinen, bootstrap.ProductionForagingPoints[1]);
                Assert.IsNotNull(bootstrap.ProductionForagingPoints[2]);
                Assert.AreEqual(RemanenciaProductionFemaleBuilder.LinenForagingPointName, bootstrap.ProductionForagingPoints[2].name);
                Assert.IsFalse(bootstrap.ProductionForagingPoints[2].IsChildOf(anchorsObj.transform));

                bool routeCanDiscover = false;
                for (int i = 0; i < bootstrap.ProductionForagingPoints.Count; i++)
                {
                    Transform pt = bootstrap.ProductionForagingPoints[i];
                    Assert.IsNotNull(pt);
                    float dXZ = Vector2.Distance(
                        new Vector2(pt.position.x, pt.position.z),
                        new Vector2(fragmentGo.transform.position.x, fragmentGo.transform.position.z));
                    if (dXZ <= scav.DiscoveryRadius) routeCanDiscover = true;
                }
                Assert.IsTrue(routeCanDiscover, "At least one production route point must be within DiscoveryRadius of the fragment.");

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
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RemanenciaScavengingTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
                Assert.IsTrue(UnityEngine.Object.FindFirstObjectByType<RemanenciaProductionFemaleBootstrap>().AutonomousScavengingEnabled);
                Assert.IsTrue(UnityEngine.Object.FindFirstObjectByType<RemanenciaFemaleScavengingBehavior>().IsAutonomousEnabled);
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RemanenciaMaleTerritorialBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
                Assert.IsNotNull(GameObject.Find(RemanenciaProductionFemaleBuilder.ProductionDenCacheName));
                Assert.IsNotNull(GameObject.Find(RemanenciaProductionFemaleBuilder.LinenForagingPointName));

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
