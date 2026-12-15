using System;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent builder deploying the single production Remanencia Male creature
    /// and its RemanenciaProductionMaleBootstrap inside BackroomsLevel1Scene.unity.
    /// Preserves Male prefab, Female runtime/ecology, 13 habitat anchors, and Hotel_Evidence_RiemannRemains.
    /// </summary>
    public static class RemanenciaProductionMaleBuilder
    {
        public const string MaleRuntimeRootName = "Remanencia_Fauna_MaleRuntime";
        public const string MaleInstanceName = "Remanencia_MaleCreature";
        public const string ProtectedRemainsName = "Hotel_Evidence_RiemannRemains";
        public static readonly Vector3 ProtectedRemainsExpectedPosition = new Vector3(-10.10f, -50.00f, 22.10f);

        [MenuItem("My Virtual Community/Remanencia/07.49A Deploy Production Male Runtime")]
        public static void DeployProductionMaleToBackroomsScene()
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
            if (!anchors.BindFromRoot(anchorsGo.transform) || !anchors.IsMaleComplete)
            {
                throw new InvalidOperationException(
                    $"Production Male habitat anchor validation failed: {string.Join("; ", anchors.ValidationErrors)}");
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

            GameObject malePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.MalePrefabAssetPath);
            if (malePrefab == null)
            {
                throw new InvalidOperationException($"Male prefab missing at '{RemanenciaCreatureModelLabBuilder.MalePrefabAssetPath}'.");
            }

            // Idempotent cleanup of prior Male runtime container or stray Male instances only
            foreach (RemanenciaProductionMaleBootstrap oldBootstrap in UnityEngine.Object.FindObjectsByType<RemanenciaProductionMaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (oldBootstrap != null) UnityEngine.Object.DestroyImmediate(oldBootstrap.gameObject);
            }
            foreach (RemanenciaMaleTerritorialBehavior strayMale in UnityEngine.Object.FindObjectsByType<RemanenciaMaleTerritorialBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (strayMale != null) UnityEngine.Object.DestroyImmediate(strayMale.gameObject);
            }
            GameObject strayRuntimeRoot = GameObject.Find(MaleRuntimeRootName);
            if (strayRuntimeRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(strayRuntimeRoot);
            }

            var runtimeRoot = new GameObject(MaleRuntimeRootName);
            SceneManager.MoveGameObjectToScene(runtimeRoot, prodScene);
            GameObject backroomsRoot = GameObject.Find("BackroomsLevel1_Root");
            if (backroomsRoot != null)
            {
                runtimeRoot.transform.SetParent(backroomsRoot.transform, worldPositionStays: true);
            }

            var maleInstance = PrefabUtility.InstantiatePrefab(malePrefab, prodScene) as GameObject;
            if (maleInstance == null)
            {
                throw new InvalidOperationException("Failed to instantiate Remanencia_MaleCreature prefab in production scene.");
            }

            maleInstance.name = MaleInstanceName;
            maleInstance.transform.SetParent(runtimeRoot.transform, worldPositionStays: true);
            maleInstance.transform.SetPositionAndRotation(anchors.MaleDenUnfinishedBay.position, Quaternion.identity);

            var bootstrap = runtimeRoot.AddComponent<RemanenciaProductionMaleBootstrap>();
            bootstrap.ConfigureReferences(anchorsGo.transform, maleInstance);

            EditorUtility.SetDirty(bootstrap);
            EditorUtility.SetDirty(maleInstance);
            EditorSceneManager.MarkSceneDirty(prodScene);
            if (!EditorSceneManager.SaveScene(prodScene, BackroomsLevel1Builder.ScenePath))
            {
                throw new InvalidOperationException($"Failed to save '{BackroomsLevel1Builder.ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[RemanenciaProductionMaleBuilder] Deployed single production Male runtime and bootstrap into BackroomsLevel1Scene cleanly.");
        }
    }
}
