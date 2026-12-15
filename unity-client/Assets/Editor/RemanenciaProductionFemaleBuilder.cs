using System;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent builder deploying the single production Remanencia Female creature
    /// and its RemanenciaProductionFemaleBootstrap inside BackroomsLevel1Scene.unity.
    /// Leaves Female prefab, Male creature, habitat anchors, and Hotel_Evidence_RiemannRemains untouched.
    /// </summary>
    public static class RemanenciaProductionFemaleBuilder
    {
        public const string FaunaRuntimeRootName = "Remanencia_Fauna_Runtime";
        public const string FemaleInstanceName = "Remanencia_FemaleCreature";
        public const string ProtectedRemainsName = "Hotel_Evidence_RiemannRemains";
        public static readonly Vector3 ProtectedRemainsExpectedPosition = new Vector3(-10.10f, -50.00f, 22.10f);

        [MenuItem("My Virtual Community/Remanencia/07.48A Deploy Production Female Runtime")]
        public static void DeployProductionFemaleToBackroomsScene()
        {
            Scene prodScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            if (!prodScene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open production scene '{BackroomsLevel1Builder.ScenePath}'.");
            }

            GameObject anchorsGo = GameObject.Find(RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName);
            if (anchorsGo == null)
            {
                throw new InvalidOperationException($"Production scene missing '{RemanenciaCreatureHabitatAnchors.DefaultAnchorsRootName}'.");
            }

            var anchors = new RemanenciaCreatureHabitatAnchors();
            if (!anchors.BindFromRoot(anchorsGo.transform) || !anchors.IsFemaleComplete)
            {
                throw new InvalidOperationException(
                    $"Production habitat anchor validation failed: {string.Join("; ", anchors.ValidationErrors)}");
            }

            GameObject protectedRemains = GameObject.Find(ProtectedRemainsName);
            if (protectedRemains == null)
            {
                throw new InvalidOperationException($"Protected evidence '{ProtectedRemainsName}' missing in production scene.");
            }
            if (Vector3.Distance(protectedRemains.transform.position, ProtectedRemainsExpectedPosition) > 0.05f)
            {
                throw new InvalidOperationException(
                    $"Protected evidence '{ProtectedRemainsName}' expected near {ProtectedRemainsExpectedPosition}, found {protectedRemains.transform.position}.");
            }
            if (protectedRemains.GetComponent<RemanenciaScavengingTarget>() != null)
            {
                throw new InvalidOperationException($"Protected evidence '{ProtectedRemainsName}' must never carry RemanenciaScavengingTarget.");
            }

            GameObject femalePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath);
            if (femalePrefab == null)
            {
                throw new InvalidOperationException($"Female prefab missing at '{RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath}'.");
            }

            // Idempotent cleanup of prior runtime container or stray Female instances in production scene
            foreach (RemanenciaProductionFemaleBootstrap oldBootstrap in UnityEngine.Object.FindObjectsByType<RemanenciaProductionFemaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (oldBootstrap != null) UnityEngine.Object.DestroyImmediate(oldBootstrap.gameObject);
            }
            foreach (RemanenciaFemaleEvasiveBehavior strayFemale in UnityEngine.Object.FindObjectsByType<RemanenciaFemaleEvasiveBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (strayFemale != null) UnityEngine.Object.DestroyImmediate(strayFemale.gameObject);
            }
            GameObject strayRuntimeRoot = GameObject.Find(FaunaRuntimeRootName);
            if (strayRuntimeRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(strayRuntimeRoot);
            }

            var runtimeRoot = new GameObject(FaunaRuntimeRootName);
            SceneManager.MoveGameObjectToScene(runtimeRoot, prodScene);
            GameObject backroomsRoot = GameObject.Find("BackroomsLevel1_Root");
            if (backroomsRoot != null)
            {
                runtimeRoot.transform.SetParent(backroomsRoot.transform, worldPositionStays: true);
            }

            var femaleInstance = PrefabUtility.InstantiatePrefab(femalePrefab, prodScene) as GameObject;
            if (femaleInstance == null)
            {
                throw new InvalidOperationException("Failed to instantiate Remanencia_FemaleCreature prefab in production scene.");
            }

            femaleInstance.name = FemaleInstanceName;
            femaleInstance.transform.SetParent(runtimeRoot.transform, worldPositionStays: true);
            femaleInstance.transform.SetPositionAndRotation(anchors.FemaleDenSupplyStorage.position, Quaternion.identity);

            var scavenging = femaleInstance.GetComponent<RemanenciaFemaleScavengingBehavior>();
            if (scavenging == null)
            {
                scavenging = femaleInstance.AddComponent<RemanenciaFemaleScavengingBehavior>();
            }
            var soScav = new SerializedObject(scavenging);
            soScav.FindProperty("autonomousScavengingEnabled").boolValue = false;
            soScav.ApplyModifiedPropertiesWithoutUndo();

            var bootstrap = runtimeRoot.AddComponent<RemanenciaProductionFemaleBootstrap>();
            bootstrap.ConfigureReferences(anchorsGo.transform, femaleInstance);

            EditorUtility.SetDirty(bootstrap);
            EditorUtility.SetDirty(femaleInstance);
            EditorSceneManager.MarkSceneDirty(prodScene);
            if (!EditorSceneManager.SaveScene(prodScene, BackroomsLevel1Builder.ScenePath))
            {
                throw new InvalidOperationException($"Failed to save '{BackroomsLevel1Builder.ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[RemanenciaProductionFemaleBuilder] Deployed single production Female runtime and bootstrap into BackroomsLevel1Scene cleanly.");
        }
    }
}
