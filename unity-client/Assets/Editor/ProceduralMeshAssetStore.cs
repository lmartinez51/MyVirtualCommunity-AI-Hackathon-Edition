using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Central mesh externalization utility.
    /// Moves embedded procedural meshes inside a scene into one Force-Text
    /// <see cref="ProceduralMeshLibrary"/> container .asset per top-level builder/root
    /// category under Assets/GeneratedMeshes/, using deterministic unique sub-asset keys
    /// while preserving exact GameObject hierarchy, names, colliders, and shared references.
    /// </summary>
    public static class ProceduralMeshAssetStore
    {
        public const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        public const string ContainersDir = "Assets/GeneratedMeshes";

        [MenuItem("MyVirtualCommunity/Scene Maintenance/Externalize Embedded Scene Meshes")]
        public static void ExternalizeBorderCorridorSceneMeshes()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[ProceduralMeshAssetStore] Failed to open scene: {ScenePath}");
                return;
            }

            ExternalizeStats stats = ExternalizeAllEmbeddedMeshesInOpenScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log(
                $"[ProceduralMeshAssetStore] DONE: containers={stats.ContainersTouched}, " +
                $"meshesExternalized={stats.MeshesExternalized}, " +
                $"subAssetsCreated={stats.SubAssetsCreated}, " +
                $"subAssetsUpdated={stats.SubAssetsUpdated}, " +
                $"sharedRefsReused={stats.SharedRefsReused}, " +
                $"componentsRewired={stats.ComponentsRewired}, " +
                $"skippedBuiltInOrAsset={stats.SkippedBuiltInOrAsset}");
        }

        public static void ExternalizeEmbeddedMeshesInSceneBatch()
        {
            ExternalizeBorderCorridorSceneMeshes();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        public struct ExternalizeStats
        {
            public int ContainersTouched;
            public int MeshesExternalized;
            public int SubAssetsCreated;
            public int SubAssetsUpdated;
            public int SharedRefsReused;
            public int ComponentsRewired;
            public int SkippedBuiltInOrAsset;
        }

        public static ExternalizeStats ExternalizeAllEmbeddedMeshesInOpenScene()
        {
            EnsureFolderExists(ContainersDir);
            var stats = new ExternalizeStats();

            // Cache libraries by category name
            var libraries = new Dictionary<string, ProceduralMeshLibrary>(StringComparer.Ordinal);
            // Track already-externalized source Mesh instances so shared references reuse ONE sub-asset
            var instanceMap = new Dictionary<int, Mesh>();
            // Track keys assigned in this run per category to guarantee strict uniqueness
            var usedKeysByCategory = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            // Deterministic traversal order across all MeshFilters & MeshColliders (including inactive)
            MeshFilter[] meshFilters = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Array.Sort(meshFilters, (a, b) => string.CompareOrdinal(GetHierarchyPath(a.transform), GetHierarchyPath(b.transform)));

            MeshCollider[] meshColliders = UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Array.Sort(meshColliders, (a, b) => string.CompareOrdinal(GetHierarchyPath(a.transform), GetHierarchyPath(b.transform)));

            // 1. MeshFilters first
            for (int i = 0; i < meshFilters.Length; i++)
            {
                MeshFilter mf = meshFilters[i];
                if (mf == null) continue;
                Mesh src = mf.sharedMesh;
                if (src == null) continue;

                if (IsAlreadyExternalOrBuiltIn(src))
                {
                    stats.SkippedBuiltInOrAsset++;
                    continue;
                }

                Mesh ext = ResolveOrExternalize(src, mf.transform, "mf", libraries, instanceMap, usedKeysByCategory, ref stats);
                if (ext != null && mf.sharedMesh != ext)
                {
                    mf.sharedMesh = ext;
                    EditorUtility.SetDirty(mf);
                    stats.ComponentsRewired++;
                }
            }

            // 2. MeshColliders second (reuses exact same sub-asset if same Mesh instance as MeshFilter)
            for (int i = 0; i < meshColliders.Length; i++)
            {
                MeshCollider mc = meshColliders[i];
                if (mc == null) continue;
                Mesh src = mc.sharedMesh;
                if (src == null) continue;

                if (IsAlreadyExternalOrBuiltIn(src))
                {
                    stats.SkippedBuiltInOrAsset++;
                    continue;
                }

                Mesh ext = ResolveOrExternalize(src, mc.transform, "col", libraries, instanceMap, usedKeysByCategory, ref stats);
                if (ext != null && mc.sharedMesh != ext)
                {
                    mc.sharedMesh = ext;
                    EditorUtility.SetDirty(mc);
                    stats.ComponentsRewired++;
                }
            }

            // Mark all touched libraries dirty so Force-Text YAML flushes cleanly
            foreach (var kvp in libraries)
            {
                EditorUtility.SetDirty(kvp.Value);
            }
            stats.ContainersTouched = libraries.Count;
            return stats;
        }

        private static Mesh ResolveOrExternalize(
            Mesh src,
            Transform target,
            string compTag,
            Dictionary<string, ProceduralMeshLibrary> libraries,
            Dictionary<int, Mesh> instanceMap,
            Dictionary<string, HashSet<string>> usedKeysByCategory,
            ref ExternalizeStats stats)
        {
            int instId = src.GetInstanceID();
            if (instanceMap.TryGetValue(instId, out Mesh already))
            {
                stats.SharedRefsReused++;
                return already;
            }

            string category = GetCategoryFromTransform(target);
            if (!libraries.TryGetValue(category, out ProceduralMeshLibrary lib))
            {
                lib = LoadOrCreateLibrary(category);
                libraries[category] = lib;
            }
            if (!usedKeysByCategory.TryGetValue(category, out HashSet<string> usedKeys))
            {
                usedKeys = new HashSet<string>(StringComparer.Ordinal);
                usedKeysByCategory[category] = usedKeys;
            }

            string relPath = GetRelativePathUnderRoot(target);
            string meshName = string.IsNullOrWhiteSpace(src.name) ? "UnnamedMesh" : src.name;
            string baseKey = SanitizeKey($"{relPath}__{meshName}");
            string key = baseKey;
            if (usedKeys.Contains(key))
            {
                key = SanitizeKey($"{baseKey}__{compTag}");
            }
            int suffix = 2;
            while (usedKeys.Contains(key))
            {
                key = SanitizeKey($"{baseKey}__{compTag}_{suffix}");
                suffix++;
            }
            usedKeys.Add(key);

            Mesh subAsset = SaveOrUpdateMeshSubAsset(lib, key, src, out bool created);
            if (created) stats.SubAssetsCreated++;
            else stats.SubAssetsUpdated++;
            stats.MeshesExternalized++;

            instanceMap[instId] = subAsset;
            return subAsset;
        }

        public static Mesh SaveOrUpdateMeshSubAsset(ProceduralMeshLibrary lib, string key, Mesh source, out bool created)
        {
            if (lib.TryGet(key, out Mesh existing) && existing != null && AssetDatabase.Contains(existing))
            {
                CopyMeshData(source, existing);
                existing.name = key;
                EditorUtility.SetDirty(existing);
                created = false;
                return existing;
            }

            Mesh subMesh = new Mesh { name = key };
            CopyMeshData(source, subMesh);
            AssetDatabase.AddObjectToAsset(subMesh, lib);
            lib.Set(key, subMesh);
            EditorUtility.SetDirty(subMesh);
            EditorUtility.SetDirty(lib);
            created = true;
            return subMesh;
        }

        private static void CopyMeshData(Mesh src, Mesh dst)
        {
            dst.Clear(false);
            dst.indexFormat = src.indexFormat;

            Vector3[] verts = src.vertices;
            dst.vertices = verts;

            Vector3[] normals = src.normals;
            if (normals != null && normals.Length == verts.Length) dst.normals = normals;

            Vector4[] tangents = src.tangents;
            if (tangents != null && tangents.Length == verts.Length) dst.tangents = tangents;

            Color[] colors = src.colors;
            if (colors != null && colors.Length == verts.Length) dst.colors = colors;

            var uvList = new List<Vector2>();
            for (int ch = 0; ch < 8; ch++)
            {
                uvList.Clear();
                src.GetUVs(ch, uvList);
                if (uvList.Count == verts.Length && uvList.Count > 0)
                {
                    dst.SetUVs(ch, uvList);
                }
            }

            int subCount = src.subMeshCount;
            dst.subMeshCount = subCount;
            for (int s = 0; s < subCount; s++)
            {
                MeshTopology topo = src.GetTopology(s);
                int[] indices = src.GetIndices(s);
                dst.SetIndices(indices, topo, s, calculateBounds: false);
            }

            dst.bounds = src.bounds;
            if (normals == null || normals.Length != verts.Length) dst.RecalculateNormals();
        }

        private static ProceduralMeshLibrary LoadOrCreateLibrary(string category)
        {
            string assetPath = $"{ContainersDir}/{category}.asset";
            ProceduralMeshLibrary lib = AssetDatabase.LoadAssetAtPath<ProceduralMeshLibrary>(assetPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<ProceduralMeshLibrary>();
                lib.name = category;
                AssetDatabase.CreateAsset(lib, assetPath);
            }
            return lib;
        }

        private static bool IsAlreadyExternalOrBuiltIn(Mesh mesh)
        {
            if (mesh == null) return true;
            string p = AssetDatabase.GetAssetPath(mesh);
            if (!string.IsNullOrEmpty(p))
            {
                // Meshes embedded inside a .unity scene MUST be externalized
                if (p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    return false;
                // Built-ins (Library/unity default resources, Resources/), Packages/, or already-external .asset/.fbx/.prefab
                return true;
            }
            // No asset path -> in-memory or scene-embedded procedural mesh
            return false;
        }

        private static string GetCategoryFromTransform(Transform t)
        {
            if (t == null) return "SceneRoot";
            Transform cur = t;
            while (cur.parent != null) cur = cur.parent;
            string s = SanitizeKey(cur.name);
            return string.IsNullOrEmpty(s) ? "SceneRoot" : s;
        }

        private static string GetRelativePathUnderRoot(Transform t)
        {
            var stack = new Stack<string>();
            Transform cur = t;
            while (cur != null && cur.parent != null)
            {
                stack.Push(cur.name);
                cur = cur.parent;
            }
            if (stack.Count == 0) return t != null ? t.name : "Object";
            return string.Join("/", stack);
        }

        private static string GetHierarchyPath(Transform t)
        {
            var stack = new Stack<string>();
            Transform cur = t;
            while (cur != null)
            {
                stack.Push(cur.name);
                cur = cur.parent;
            }
            return string.Join("/", stack);
        }

        public static string SanitizeKey(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Mesh";
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-')
                    sb.Append(c);
                else if (c == '/' || c == '\\' || c == ' ' || c == '.')
                    sb.Append('_');
            }
            string res = sb.ToString().Trim('_');
            return string.IsNullOrEmpty(res) ? "Mesh" : res;
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string[] parts = assetFolderPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
