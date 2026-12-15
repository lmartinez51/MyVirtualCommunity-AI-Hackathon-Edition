using System;
using System.Collections.Generic;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent builder deploying the single production Remanencia Female creature,
    /// RemanenciaProductionFemaleBootstrap, and 07.48B non-narrative production ecology
    /// (ScavengedFragment_01, ProductionDenCachePoint, and Linen foraging point)
    /// inside BackroomsLevel1Scene.unity.
    /// Leaves Female prefab, Male creature, 13 habitat anchors, and Hotel_Evidence_RiemannRemains untouched.
    /// </summary>
    public static class RemanenciaProductionFemaleBuilder
    {
        public const string FaunaRuntimeRootName = "Remanencia_Fauna_Runtime";
        public const string ProductionEcologyRootName = "Remanencia_Fauna_ProductionEcology";
        public const string FemaleInstanceName = "Remanencia_FemaleCreature";
        public const string ProtectedRemainsName = "Hotel_Evidence_RiemannRemains";
        public static readonly Vector3 ProtectedRemainsExpectedPosition = new Vector3(-10.10f, -50.00f, 22.10f);

        public const string ScavengedFragmentName = "Remanencia_Fauna_ScavengedFragment_01";
        public const string ProductionDenCacheName = "Remanencia_FemaleProductionDenCachePoint";
        public const string LinenForagingPointName = "Remanencia_FemaleProductionForagingPoint_Linen";
        public const string ScavengedFragmentMeshAssetPath = "Assets/Models/Remanencia/Fauna/M_Remanencia_ScavengedFragment_01.asset";

        // Geometry-derived coordinates (Ground FloorY = -50.000 m):
        // - Supply Storage clear floor NW of Den (-17.50, -50, 26.80), clearing FloorCurbN & F1 aisle:
        public static readonly Vector3 ProductionDenCachePosition = new Vector3(-18.35f, -50.00f, 27.15f);
        // - Linen Room SE clear search stance beyond Den's 4.50 m discovery radius:
        public static readonly Vector3 LinenForagingPointPosition = new Vector3(-13.45f, -50.00f, 24.85f);
        // - Non-narrative scavenged bone fragment resting flat in Linen SE floor:
        //   5.37 m from Den (> DiscoveryRadius 4.50 m + 0.50 m), 0.89 m from Linen foraging point, >= 0.75 m from Linen walls.
        public static readonly Vector3 ScavengedFragmentPosition = new Vector3(-12.75f, -49.975f, 24.30f);

        [MenuItem("My Virtual Community/Remanencia/07.48C Deploy Production Female & Ecology")]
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

            Material boneMat = AssetDatabase.LoadAssetAtPath<Material>(PrimaryHotelEvidenceMigration.BoneMatPath);
            if (boneMat == null)
            {
                throw new InvalidOperationException($"Bone material missing at '{PrimaryHotelEvidenceMigration.BoneMatPath}'.");
            }

            Mesh fragmentMesh = GetOrCreateScavengedFragmentMesh();

            // Idempotent cleanup of prior runtime & ecology containers or stray instances in production scene
            foreach (RemanenciaProductionFemaleBootstrap oldBootstrap in UnityEngine.Object.FindObjectsByType<RemanenciaProductionFemaleBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (oldBootstrap != null) UnityEngine.Object.DestroyImmediate(oldBootstrap.gameObject);
            }
            foreach (RemanenciaFemaleEvasiveBehavior strayFemale in UnityEngine.Object.FindObjectsByType<RemanenciaFemaleEvasiveBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (strayFemale != null) UnityEngine.Object.DestroyImmediate(strayFemale.gameObject);
            }
            foreach (RemanenciaScavengingTarget strayTarget in UnityEngine.Object.FindObjectsByType<RemanenciaScavengingTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (strayTarget != null && !string.Equals(strayTarget.gameObject.name, ProtectedRemainsName, StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(strayTarget.gameObject);
                }
            }
            DestroyIfFound(FaunaRuntimeRootName);
            DestroyIfFound(ProductionEcologyRootName);
            DestroyIfFound(ProductionDenCacheName);
            DestroyIfFound(LinenForagingPointName);
            DestroyIfFound(ScavengedFragmentName);

            GameObject backroomsRoot = GameObject.Find("BackroomsLevel1_Root");

            var runtimeRoot = new GameObject(FaunaRuntimeRootName);
            SceneManager.MoveGameObjectToScene(runtimeRoot, prodScene);
            if (backroomsRoot != null)
            {
                runtimeRoot.transform.SetParent(backroomsRoot.transform, worldPositionStays: true);
            }

            var ecologyRoot = new GameObject(ProductionEcologyRootName);
            SceneManager.MoveGameObjectToScene(ecologyRoot, prodScene);
            if (backroomsRoot != null)
            {
                ecologyRoot.transform.SetParent(backroomsRoot.transform, worldPositionStays: true);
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
            soScav.FindProperty("autonomousScavengingEnabled").boolValue = true;
            soScav.ApplyModifiedPropertiesWithoutUndo();

            // Production Den Cache Point (pure Transform on clear Supply Storage floor)
            var cachePointGo = new GameObject(ProductionDenCacheName);
            cachePointGo.transform.SetParent(ecologyRoot.transform, worldPositionStays: false);
            cachePointGo.transform.SetPositionAndRotation(ProductionDenCachePosition, Quaternion.identity);

            // Production Linen Room Foraging Point (pure Transform near Linen SE target)
            var linenPointGo = new GameObject(LinenForagingPointName);
            linenPointGo.transform.SetParent(ecologyRoot.transform, worldPositionStays: false);
            linenPointGo.transform.SetPositionAndRotation(LinenForagingPointPosition, Quaternion.identity);

            // Non-narrative Scavenged Fragment in Linen Room (distinct small procedural fragment lying flat on floor)
            var fragmentGo = new GameObject(ScavengedFragmentName);
            fragmentGo.transform.SetParent(ecologyRoot.transform, worldPositionStays: false);
            fragmentGo.transform.SetPositionAndRotation(ScavengedFragmentPosition, Quaternion.Euler(86f, -32f, 0f));

            var mf = fragmentGo.AddComponent<MeshFilter>();
            mf.sharedMesh = fragmentMesh;
            var mr = fragmentGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = boneMat;
            var col = fragmentGo.AddComponent<MeshCollider>();
            col.sharedMesh = fragmentMesh;
            col.convex = true;

            var rb = fragmentGo.AddComponent<Rigidbody>();
            rb.mass = 0.35f;
            rb.linearDamping = 0.8f;
            rb.angularDamping = 0.3f;
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            fragmentGo.AddComponent<RemanenciaScavengingTarget>();

            var foragingRoute = new Transform[]
            {
                anchors.FemalePassageF1,
                anchors.FemaleHideoutLinen,
                linenPointGo.transform,
            };

            var bootstrap = runtimeRoot.AddComponent<RemanenciaProductionFemaleBootstrap>();
            bootstrap.ConfigureReferences(
                anchorsGo.transform,
                femaleInstance,
                cachePointGo.transform,
                foragingRoute,
                enableAutonomousScavenging: true);

            EditorUtility.SetDirty(bootstrap);
            EditorUtility.SetDirty(femaleInstance);
            EditorUtility.SetDirty(ecologyRoot);
            EditorSceneManager.MarkSceneDirty(prodScene);
            if (!EditorSceneManager.SaveScene(prodScene, BackroomsLevel1Builder.ScenePath))
            {
                throw new InvalidOperationException($"Failed to save '{BackroomsLevel1Builder.ScenePath}'.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[RemanenciaProductionFemaleBuilder] Deployed production Female runtime, autonomous scavenging configuration, cache point, F1->Linen route, and non-narrative fragment cleanly.");
        }

        public static Mesh GetOrCreateScavengedFragmentMesh()
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(ScavengedFragmentMeshAssetPath);
            if (existing != null)
            {
                return existing;
            }

            string dir = System.IO.Path.GetDirectoryName(ScavengedFragmentMeshAssetPath);
            if (!string.IsNullOrEmpty(dir) && !AssetDatabase.IsValidFolder(dir))
            {
                AssetDatabase.CreateFolder("Assets/Models/Remanencia", "Fauna");
            }

            // Procedural irregular non-narrative weathered bone/organic shard (~0.18 m long x 0.044 m wide x 0.036 m high).
            // Origin sits near bottom-center so resting at Y = -50.00 rests cleanly on floor slab and fits mouth carry + F1.
            var mesh = new Mesh
            {
                name = "M_Remanencia_ScavengedFragment_01"
            };

            const int rings = 6;
            const int sides = 8;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float[] ringY = { 0.000f, 0.034f, 0.072f, 0.112f, 0.150f, 0.182f };
            float[] ringRx = { 0.015f, 0.022f, 0.019f, 0.017f, 0.021f, 0.011f };
            float[] ringRz = { 0.012f, 0.018f, 0.016f, 0.014f, 0.017f, 0.009f };
            float[] bendX = { -0.002f, 0.003f, 0.006f, 0.004f, -0.001f, -0.005f };

            for (int r = 0; r < rings; r++)
            {
                float v = (float)r / (rings - 1);
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    float irregular = 1f + 0.14f * Mathf.Sin(ang * 2f + r * 1.1f) + 0.08f * Mathf.Cos(ang * 3f - r * 0.7f);
                    float x = bendX[r] + Mathf.Cos(ang) * ringRx[r] * irregular;
                    float z = Mathf.Sin(ang) * ringRz[r] * irregular;
                    verts.Add(new Vector3(x, ringY[r], z));
                    uvs.Add(new Vector2(s / (float)sides, v));
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                int rowA = r * sides;
                int rowB = (r + 1) * sides;
                for (int s = 0; s < sides; s++)
                {
                    int sNext = (s + 1) % sides;
                    tris.Add(rowA + s);
                    tris.Add(rowB + s);
                    tris.Add(rowB + sNext);

                    tris.Add(rowA + s);
                    tris.Add(rowB + sNext);
                    tris.Add(rowA + sNext);
                }
            }

            int botCenter = verts.Count;
            verts.Add(new Vector3(bendX[0], 0f, 0f));
            uvs.Add(new Vector2(0.5f, 0f));
            for (int s = 0; s < sides; s++)
            {
                int sNext = (s + 1) % sides;
                tris.Add(botCenter);
                tris.Add(sNext);
                tris.Add(s);
            }

            int topCenter = verts.Count;
            int topRow = (rings - 1) * sides;
            verts.Add(new Vector3(bendX[rings - 1], ringY[rings - 1] + 0.003f, 0f));
            uvs.Add(new Vector2(0.5f, 1f));
            for (int s = 0; s < sides; s++)
            {
                int sNext = (s + 1) % sides;
                tris.Add(topCenter);
                tris.Add(topRow + s);
                tris.Add(topRow + sNext);
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, ScavengedFragmentMeshAssetPath);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        private static void DestroyIfFound(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
