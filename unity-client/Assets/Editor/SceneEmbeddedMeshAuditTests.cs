using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class SceneEmbeddedMeshAuditTests
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string AnnexPrefabPath = "Assets/Prefabs/Buildings/NWCorner_AnnexBuilding.prefab";
        private const string ContainersDir = "Assets/GeneratedMeshes";

        [Test]
        public void BorderCorridorScene_And_AnnexPrefab_ContainZeroEmbeddedMeshes()
        {
            Assert.IsTrue(File.Exists(ScenePath), $"Scene not found: {ScenePath}");
            int sceneEmbedded = CountEmbeddedMeshDocuments(ScenePath);
            Assert.AreEqual(0, sceneEmbedded,
                $"{ScenePath} must contain 0 embedded Mesh (!u!43) YAML documents, found {sceneEmbedded}. " +
                "Run MyVirtualCommunity/Scene Maintenance/Externalize Embedded Scene Meshes.");

            if (File.Exists(AnnexPrefabPath))
            {
                int prefabEmbedded = CountEmbeddedMeshDocuments(AnnexPrefabPath);
                Assert.AreEqual(0, prefabEmbedded,
                    $"{AnnexPrefabPath} must contain 0 embedded Mesh (!u!43) YAML documents, found {prefabEmbedded}.");
            }
        }

        [Test]
        public void GeneratedMeshLibraries_HaveUniqueKeysAndNonNullSubAssets()
        {
            if (!Directory.Exists(ContainersDir))
            {
                Assert.Fail($"Missing mesh containers directory: {ContainersDir}");
            }

            string[] assetFiles = Directory.GetFiles(ContainersDir, "*.asset", SearchOption.TopDirectoryOnly);
            Assert.Greater(assetFiles.Length, 0, $"Expected at least one ProceduralMeshLibrary container in {ContainersDir}.");

            int totalEntries = 0;
            foreach (string file in assetFiles)
            {
                string assetPath = file.Replace('\\', '/');
                ProceduralMeshLibrary lib = AssetDatabase.LoadAssetAtPath<ProceduralMeshLibrary>(assetPath);
                Assert.IsNotNull(lib, $"Container at {assetPath} could not be loaded as ProceduralMeshLibrary.");

                var seenKeys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in lib.Entries)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(entry.key), $"Empty mesh key in {assetPath}.");
                    Assert.IsTrue(seenKeys.Add(entry.key), $"Duplicate mesh key '{entry.key}' in {assetPath}.");
                    Assert.IsNotNull(entry.mesh, $"Null mesh sub-asset for key '{entry.key}' in {assetPath}.");
                    Assert.IsTrue(AssetDatabase.Contains(entry.mesh), $"Mesh '{entry.key}' in {assetPath} is not persisted in AssetDatabase.");
                    totalEntries++;
                }
            }

            Assert.Greater(totalEntries, 0, "Expected non-empty ProceduralMeshLibrary entries.");
        }

        private static int CountEmbeddedMeshDocuments(string path)
        {
            int count = 0;
            using (var sr = new StreamReader(path))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.StartsWith("--- !u!43 ", StringComparison.Ordinal))
                        count++;
                }
            }
            return count;
        }
    }
}
