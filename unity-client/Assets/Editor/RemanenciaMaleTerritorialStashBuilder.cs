using System.IO;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent production builder for the Male Remanencia territorial stash (07.53B.1).
    /// Places an independent stash root under BackroomsLevel1_Root (never under
    /// Remanencia_Fauna_MaleRuntime so it survives male runtime redeployment).
    /// Does not enable male territorial AI or add any interaction/progression components.
    /// </summary>
    public static class RemanenciaMaleTerritorialStashBuilder
    {
        public const string ProductionScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        public const string RootObjectName = "BackroomsLevel1_Root";
        public const string StashRootName = "Remanencia_MaleTerritorialStash";
        public const string StashAnchorName = "Remanencia_Fauna_MaleStashAnchor";
        public const string RiemannBadgeName = "Stash_RiemannBadge";
        public const string JmasBadgeName = "Stash_JMASBadge";
        public const string ShoeName = "ElRiman_AbandonedLeftShoe";
        public const string DebrisGroupName = "Stash_CollectedDebris";

        public const string RiemannBadgeTexPath = "Assets/Textures/Environment/T_Remanencia_StashRiemannBadge.png";
        public const string RiemannBadgeMatPath = "Assets/Settings/Remanencia_StashRiemannBadge.mat";
        public const string JmasBadgeTexPath = "Assets/Textures/Environment/T_Remanencia_StashJMASBadge.png";
        public const string JmasBadgeMatPath = "Assets/Settings/Remanencia_StashJMASBadge.mat";

        // Southwest corner floor pocket of Unfinished Construction Bay:
        // X in [-27.00, -21.82], Z in [13.00, 20.89], floor Y = -50.00.
        // Offset ~1.27m from MaleDen_UnfinishedBay (-25.20, -50.00, 15.20).
        public static readonly Vector3 StashAnchorWorldPos = new Vector3(-26.15f, -50.00f, 14.35f);

        [MenuItem("Tools/Remanencia/Build Male Territorial Stash (07.53B.1)")]
        public static void BuildMaleTerritorialStashInProductionScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ProductionScenePath, OpenSceneMode.Single);
            BuildIntoActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void BuildIntoActiveScene()
        {
            GameObject rootGo = GameObject.Find(RootObjectName);
            Transform parent = rootGo != null ? rootGo.transform : null;

            GameObject stashRoot = FindDirectOrScene(parent, StashRootName);
            if (stashRoot == null)
            {
                stashRoot = new GameObject(StashRootName);
            }
            if (parent != null && stashRoot.transform.parent != parent)
            {
                stashRoot.transform.SetParent(parent, worldPositionStays: false);
            }
            stashRoot.transform.position = StashAnchorWorldPos;
            stashRoot.transform.rotation = Quaternion.identity;

            // Independent stash anchor transform
            Transform anchor = EnsureChild(stashRoot.transform, StashAnchorName);
            anchor.position = StashAnchorWorldPos;
            anchor.rotation = Quaternion.identity;

            // Materials
            Material riemannMat = EnsureBadgeMaterial(RiemannBadgeTexPath, RiemannBadgeMatPath, "Remanencia_StashRiemannBadge");
            Material jmasMat = EnsureBadgeMaterial(JmasBadgeTexPath, JmasBadgeMatPath, "Remanencia_StashJMASBadge");

            // 1. Riemann badge (07.53C: third primary evidence, separate from Hotel_Evidence_RiemannRemains)
            GameObject riemannBadge = EnsureBadgeQuad(
                stashRoot.transform,
                RiemannBadgeName,
                riemannMat,
                new Vector3(-26.32f, -49.996f, 14.22f),
                Quaternion.Euler(90f, 28f, 0f),
                new Vector3(0.11f, 0.07f, 1f));
            var badgeClue = riemannBadge.GetComponent<RemanenciaPrimaryClueInteractable>();
            if (badgeClue == null)
            {
                badgeClue = riemannBadge.AddComponent<RemanenciaPrimaryClueInteractable>();
            }
            badgeClue.Configure(PrimaryClueKind.RiemannBadge);
            // Strictly guarantee exactly one fitted BoxCollider (trigger, enabled) on the badge quad.
            // Quad local scale is (0.11, 0.07, 1.0), so local Z=0.06 yields a 6 cm raycast thickness.
            var existingColliders = riemannBadge.GetComponents<Collider>();
            BoxCollider badgeBox = null;
            for (int i = 0; i < existingColliders.Length; i++)
            {
                if (badgeBox == null && existingColliders[i] is BoxCollider bc)
                {
                    badgeBox = bc;
                }
                else
                {
                    Object.DestroyImmediate(existingColliders[i]);
                }
            }
            if (badgeBox == null)
            {
                badgeBox = riemannBadge.AddComponent<BoxCollider>();
            }
            badgeBox.enabled = true;
            badgeBox.isTrigger = true;
            badgeBox.center = Vector3.zero;
            badgeBox.size = new Vector3(1.0f, 1.0f, 0.06f);

            // 2. Relocate exact existing ElRiman_AbandonedLeftShoe without duplication.
            // During a fresh canonical rebuild, Room 111-B migration hasn't run yet, so invoke the
            // authoritative creator directly into stashRoot once.
            GameObject shoe = GameObject.Find(ShoeName);
            if (shoe == null)
            {
                BackroomsLevel1Builder.BuildOrUpdateElRimanAbandonedLeftShoe(stashRoot.transform);
                shoe = GameObject.Find(ShoeName);
            }
            if (shoe != null)
            {
                if (shoe.transform.parent != stashRoot.transform)
                {
                    shoe.transform.SetParent(stashRoot.transform, worldPositionStays: true);
                }
                shoe.transform.position = new Vector3(-26.02f, -49.998f, 14.52f);
                shoe.transform.rotation = Quaternion.Euler(0f, -118f, 0f);
            }
            else
            {
                Debug.LogError($"[07.53B.1] Authoritative '{ShoeName}' could not be found or created.");
            }

            // 3. JMAS badge (ONLY blue initials JMAS, NO name/photo/interactable)
            GameObject jmasBadge = EnsureBadgeQuad(
                stashRoot.transform,
                JmasBadgeName,
                jmasMat,
                new Vector3(-25.88f, -49.996f, 14.20f),
                Quaternion.Euler(90f, -42f, 0f),
                new Vector3(0.105f, 0.068f, 1f));
            StripIfAnyCollider(jmasBadge);

            // 4. Subordinate secondary debris (irregular accumulation, no colliders)
            Transform debrisGroup = EnsureChild(stashRoot.transform, DebrisGroupName);
            debrisGroup.position = StashAnchorWorldPos;
            debrisGroup.rotation = Quaternion.identity;

            EnsureDebrisPiece(debrisGroup, "Debris_ConcreteShard_A",
                new Vector3(-26.22f, -49.982f, 14.41f), Quaternion.Euler(6f, 34f, -4f),
                new Vector3(0.16f, 0.036f, 0.11f), new Color(0.47f, 0.46f, 0.43f));
            EnsureDebrisPiece(debrisGroup, "Debris_ConcreteShard_B",
                new Vector3(-25.95f, -49.986f, 14.34f), Quaternion.Euler(-3f, -62f, 5f),
                new Vector3(0.11f, 0.028f, 0.09f), new Color(0.50f, 0.48f, 0.44f));
            EnsureDebrisPiece(debrisGroup, "Debris_RustedMetalOffcut",
                new Vector3(-26.18f, -49.992f, 14.12f), Quaternion.Euler(2f, 19f, 0f),
                new Vector3(0.24f, 0.014f, 0.045f), new Color(0.32f, 0.21f, 0.16f));
            EnsureDebrisPiece(debrisGroup, "Debris_BrokenPlasticCasing",
                new Vector3(-25.82f, -49.988f, 14.44f), Quaternion.Euler(0f, -27f, 8f),
                new Vector3(0.12f, 0.024f, 0.08f), new Color(0.26f, 0.27f, 0.28f));
            EnsureDebrisPiece(debrisGroup, "Debris_LooseWireSegment",
                new Vector3(-26.11f, -49.994f, 14.28f), Quaternion.Euler(0f, 71f, 0f),
                new Vector3(0.28f, 0.010f, 0.014f), new Color(0.18f, 0.19f, 0.20f));

            // 5. 07.53D: Ensure the exact existing Hotel_Evidence_RiemannRemains is relocated into the den
            // (or created directly there on a fresh canonical build) without duplicating or altering its EvidenceId.
            PrimaryHotelEvidenceMigration.EnsureRiemannRemainsInDen(stashRoot.transform);
        }

        private static GameObject FindDirectOrScene(Transform parent, string name)
        {
            if (parent != null)
            {
                Transform direct = parent.Find(name);
                if (direct != null) return direct.gameObject;
            }
            return GameObject.Find(name);
        }

        private static Transform EnsureChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                var go = new GameObject(name);
                child = go.transform;
                child.SetParent(parent, worldPositionStays: false);
            }
            return child;
        }

        private static GameObject EnsureBadgeQuad(
            Transform parent,
            string name,
            Material mat,
            Vector3 worldPos,
            Quaternion worldRot,
            Vector3 localScale)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = name;
                go.transform.SetParent(parent, worldPositionStays: false);
            }
            else
            {
                go = existing.gameObject;
            }
            go.transform.position = worldPos;
            go.transform.rotation = worldRot;
            go.transform.localScale = localScale;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
            }
            return go;
        }

        private static void EnsureDebrisPiece(
            Transform parent,
            string name,
            Vector3 worldPos,
            Quaternion worldRot,
            Vector3 localScale,
            Color albedo)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, worldPositionStays: false);
            }
            else
            {
                go = existing.gameObject;
            }
            go.transform.position = worldPos;
            go.transform.rotation = worldRot;
            go.transform.localScale = localScale;
            StripIfAnyCollider(go);

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var m = renderer.sharedMaterial;
                if (m == null || m.name != $"Mat_{name}")
                {
                    m = new Material(shader) { name = $"Mat_{name}" };
                }
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", albedo);
                if (m.HasProperty("_Color")) m.SetColor("_Color", albedo);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.18f);
                renderer.sharedMaterial = m;
            }
        }

        private static void StripIfAnyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }

        private static Material EnsureBadgeMaterial(string texPath, string matPath, string matName)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = matName };
                string dir = Path.GetDirectoryName(matPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                AssetDatabase.CreateAsset(mat, matPath);
            }

            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.16f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
