using System;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent in-place scene migration for 07.40 / 07.41 Remanencia Hotel Evidence &amp; Discovery Loop:
    /// 1) Replaces the retired 07.40 E/R newspaper interactable on RealityBridge_UmbralFronterizoPedestal
    ///    with <see cref="RemanenciaNewspaperAttentionDetector"/> (07.41 silent visual attention detection).
    /// 2) Wires <see cref="RemanenciaLaptopActivationController"/> onto RealityBridge_LaptopWorkstation
    ///    pointing to Laptop_DisplayScreen and the pedestal attention detector, while leaving the separate
    ///    07.39 optical reveal system untouched and disabled.
    /// 3) Preserves Hotel_Evidence_RiemannRemains (RemanenciaPrimaryClueInteractable.RiemannRemains),
    ///    Housekeeping surveillance station (18 lights), optical calibration, and ElRiman_AbandonedLeftShoe.
    /// </summary>
    public static class PrimaryHotelEvidenceMigration
    {
        public const string ScenePath = "Assets/Scenes/BackroomsLevel1Scene.unity";
        public const string BoneMatPath = "Assets/Settings/Remanencia_RiemannBone.mat";
        public const string BadgeMatPath = "Assets/Settings/Remanencia_RiemannBadge.mat";
        public const string BadgeTexPath = "Assets/Textures/Environment/T_Remanencia_RiemannBadge.png";
        public const string LaptopScreenTexPath = "Assets/Textures/Environment/T_Backrooms_Laptop_Screen.png";
        public const string LaptopScreenMatPath = "Assets/Settings/Backrooms_LaptopScreen.mat";

        [MenuItem("MyVirtualCommunity/Migrate 07.40-07.41 Primary Hotel Evidence & Discovery Loop (In-Place)")]
        public static void MigrateAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {ScenePath}");
            }

            MigrateInOpenScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save {ScenePath}");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[PrimaryHotelEvidenceMigration] 07.40/07.41 scene migration saved.");
        }

        public static void MigrateInOpenScene(Scene scene)
        {
            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in open scene.");
            }

            // 1. Replace 07.40 E/R Newspaper interactable with 07.41 silent visual-attention detector
            Transform pedestal = root.transform.Find("Backrooms_RealityBridgeObjects/RealityBridge_UmbralFronterizoPedestal");
            if (pedestal == null)
            {
                throw new InvalidOperationException("RealityBridge_UmbralFronterizoPedestal not found.");
            }

            var retiredInteractable = pedestal.GetComponent<RemanenciaPrimaryClueInteractable>();
            if (retiredInteractable != null)
            {
                UnityEngine.Object.DestroyImmediate(retiredInteractable);
            }

            BoxCollider pedTriggerCol = pedestal.GetComponent<BoxCollider>();
            if (pedTriggerCol != null)
            {
                UnityEngine.Object.DestroyImmediate(pedTriggerCol);
            }

            var attentionDetector = pedestal.GetComponent<RemanenciaNewspaperAttentionDetector>();
            if (attentionDetector == null)
            {
                attentionDetector = pedestal.gameObject.AddComponent<RemanenciaNewspaperAttentionDetector>();
            }
            Transform frontPage = pedestal.Find("Newspaper_TiltedBoard/Newspaper_Copy1_FrontPage");
            attentionDetector.AttentionTarget = frontPage != null ? frontPage : pedestal;

            // 2. Wire 07.41 delayed diegetic laptop activation onto existing RealityBridge_LaptopWorkstation
            Transform laptopWorkstation = root.transform.Find("Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            if (laptopWorkstation == null)
            {
                throw new InvalidOperationException("RealityBridge_LaptopWorkstation not found.");
            }

            Transform screenTf = laptopWorkstation.Find("RealityBridge_Laptop/Laptop_LidPivot/Laptop_DisplayScreen");
            if (screenTf == null || screenTf.GetComponent<MeshRenderer>() == null)
            {
                throw new InvalidOperationException("Laptop_DisplayScreen MeshRenderer not found under RealityBridge_LaptopWorkstation.");
            }

            var laptopActivation = laptopWorkstation.GetComponent<RemanenciaLaptopActivationController>();
            if (laptopActivation == null)
            {
                laptopActivation = laptopWorkstation.gameObject.AddComponent<RemanenciaLaptopActivationController>();
            }
            laptopActivation.TargetScreenRenderer = screenTf.GetComponent<MeshRenderer>();
            laptopActivation.NewspaperAttentionDetector = attentionDetector;

            // 2B. Apply 07.41A 17.8-inch form factor, player-facing desk orientation, and 16:10 chat UI texture/material
            BackroomsLevel1Builder.ConfigureLaptopScreenTextureImporter(LaptopScreenTexPath);
            Texture2D laptopTex = AssetDatabase.LoadAssetAtPath<Texture2D>(LaptopScreenTexPath);
            Material laptopMat = AssetDatabase.LoadAssetAtPath<Material>(LaptopScreenMatPath);
            if (laptopMat != null)
            {
                if (laptopTex != null)
                {
                    if (laptopMat.HasProperty("_BaseMap")) laptopMat.SetTexture("_BaseMap", laptopTex);
                    if (laptopMat.HasProperty("_MainTex")) laptopMat.SetTexture("_MainTex", laptopTex);
                    if (laptopMat.HasProperty("_EmissionMap")) laptopMat.SetTexture("_EmissionMap", laptopTex);
                }
                if (laptopMat.HasProperty("_BaseColor")) laptopMat.SetColor("_BaseColor", Color.white);
                if (laptopMat.HasProperty("_Color")) laptopMat.SetColor("_Color", Color.white);
                if (laptopMat.HasProperty("_Smoothness")) laptopMat.SetFloat("_Smoothness", 0.18f);
                EditorUtility.SetDirty(laptopMat);
            }

            Transform laptopTr = laptopWorkstation.Find("RealityBridge_Laptop");
            if (laptopTr != null)
            {
                laptopTr.localPosition = new Vector3(-0.12f, 0.765f, 0.03f);
                laptopTr.localRotation = Quaternion.Euler(0f, 22f, 0f);
                laptopTr.localScale = Vector3.one;

                SetLocal(laptopTr, "Laptop_Base", new Vector3(0f, 0.009f, 0f), Quaternion.identity, new Vector3(0.416f, 0.018f, 0.282f));
                SetLocal(laptopTr, "Laptop_Keyboard", new Vector3(0f, 0.0195f, 0.024f), Quaternion.identity, new Vector3(0.376f, 0.004f, 0.136f));
                BackroomsLevel1Builder.EnsureLaptopKeyboardKeycaps(laptopTr);
                SetLocal(laptopTr, "Laptop_Trackpad", new Vector3(-0.015f, 0.0195f, -0.092f), Quaternion.identity, new Vector3(0.124f, 0.0035f, 0.072f));

                Transform lidPivot = laptopTr.Find("Laptop_LidPivot");
                if (lidPivot != null)
                {
                    lidPivot.localPosition = new Vector3(0f, 0.018f, 0.139f);
                    lidPivot.localRotation = Quaternion.Euler(18f, 0f, 0f);
                    lidPivot.localScale = Vector3.one;

                    SetLocal(lidPivot, "Laptop_LidBack", new Vector3(0f, 0.138f, 0f), Quaternion.identity, new Vector3(0.416f, 0.276f, 0.011f));
                    SetLocal(lidPivot, "Laptop_DisplayScreen", new Vector3(0f, 0.143f, -0.0068f), Quaternion.Euler(0f, 0f, 180f), new Vector3(0.384f, 0.240f, 0.003f));
                }

                // Trigger volume on laptop body so aiming at screen hits RemanenciaLaptopChatController
                BoxCollider lapTrig = laptopTr.GetComponent<BoxCollider>();
                if (lapTrig == null)
                {
                    lapTrig = laptopTr.gameObject.AddComponent<BoxCollider>();
                }
                lapTrig.isTrigger = true;
                lapTrig.center = new Vector3(0f, 0.14f, 0.02f);
                lapTrig.size = new Vector3(0.44f, 0.30f, 0.32f);
            }

            // 2C. Wire 07.42 interactive laptop chat controller onto RealityBridge_LaptopWorkstation
            var laptopChat = laptopWorkstation.GetComponent<RemanenciaLaptopChatController>();
            if (laptopChat == null)
            {
                laptopChat = laptopWorkstation.gameObject.AddComponent<RemanenciaLaptopChatController>();
            }
            laptopChat.ActivationController = laptopActivation;
            laptopChat.DisplayScreenRenderer = screenTf.GetComponent<MeshRenderer>();

            // 2. Preserve and relocate Hotel_Evidence_RiemannRemains into the canonical male den (07.53D).
            // Never destroy an existing instance or recreate it in the old corridor location.
            Transform denParent = root.transform.Find(RemanenciaMaleTerritorialStashBuilder.StashRootName);
            if (denParent == null)
            {
                var stashGo = new GameObject(RemanenciaMaleTerritorialStashBuilder.StashRootName);
                stashGo.transform.SetParent(root.transform, worldPositionStays: false);
                stashGo.transform.position = RemanenciaMaleTerritorialStashBuilder.StashAnchorWorldPos;
                stashGo.transform.rotation = Quaternion.identity;
                denParent = stashGo.transform;
            }

            EnsureRiemannRemainsInDen(denParent);
        }

        /// <summary>
        /// Searches the active scene (including inactive objects) for Hotel_Evidence_RiemannRemains.
        /// Relocates the exact existing instance into <paramref name="denParent"/>, or creates the
        /// authoritative instance directly under <paramref name="denParent"/> if missing.
        /// Idempotent and deterministic regardless of builder/migration order.
        /// </summary>
        public static GameObject EnsureRiemannRemainsInDen(Transform denParent)
        {
            if (denParent == null)
            {
                throw new ArgumentNullException(nameof(denParent));
            }

            GameObject existingRemains = FindSceneObjectIncludingInactive("Hotel_Evidence_RiemannRemains");
            if (existingRemains != null)
            {
                if (existingRemains.transform.parent != denParent)
                {
                    existingRemains.transform.SetParent(denParent, worldPositionStays: true);
                }
                existingRemains.transform.position = new Vector3(-26.42f, -50.00f, 14.68f);
                existingRemains.transform.rotation = Quaternion.Euler(0f, 32f, 0f);
                return existingRemains;
            }

            Material boneMat = EnsureSolidMat(BoneMatPath, Color.white, 0.08f);
            Texture2D boneAlbedo = ElRimanSkeletalLegMeshGenerator.EnsureBoneAlbedoTexture();
            Texture2D boneNormal = ElRimanSkeletalLegMeshGenerator.EnsureBoneNormalTexture();
            if (boneAlbedo != null)
            {
                if (boneMat.HasProperty("_BaseMap")) boneMat.SetTexture("_BaseMap", boneAlbedo);
                if (boneMat.HasProperty("_MainTex")) boneMat.SetTexture("_MainTex", boneAlbedo);
            }
            if (boneNormal != null && boneMat.HasProperty("_BumpMap"))
            {
                boneMat.SetTexture("_BumpMap", boneNormal);
                if (boneMat.HasProperty("_BumpScale")) boneMat.SetFloat("_BumpScale", 0.55f);
                boneMat.EnableKeyword("_NORMALMAP");
            }
            if (boneMat.HasProperty("_Metallic")) boneMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(boneMat);
            AssetDatabase.SaveAssetIfDirty(boneMat);

            Mesh legMesh = ElRimanSkeletalLegMeshGenerator.GetOrCreateLegMeshAsset();

            var remainsRoot = new GameObject("Hotel_Evidence_RiemannRemains");
            remainsRoot.transform.SetParent(denParent, false);
            remainsRoot.transform.position = new Vector3(-26.42f, -50.00f, 14.68f);
            remainsRoot.transform.rotation = Quaternion.Euler(0f, 32f, 0f);

            var mf = remainsRoot.AddComponent<MeshFilter>();
            mf.sharedMesh = legMesh;
            var mr = remainsRoot.AddComponent<MeshRenderer>();
            mr.sharedMaterial = boneMat;

            BoxCollider remCol = remainsRoot.AddComponent<BoxCollider>();
            remCol.isTrigger = true;
            Bounds legBounds = legMesh.bounds;
            remCol.center = legBounds.center;
            remCol.size = legBounds.size + new Vector3(0.08f, 0.08f, 0.08f);

            var remInteractable = remainsRoot.AddComponent<RemanenciaPrimaryClueInteractable>();
            remInteractable.Configure(PrimaryClueKind.RiemannRemains);
            return remainsRoot;
        }

        private static GameObject FindSceneObjectIncludingInactive(string targetName)
        {
            Scene active = SceneManager.GetActiveScene();
            if (!active.IsValid()) return GameObject.Find(targetName);
            GameObject[] roots = active.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] all = roots[i].GetComponentsInChildren<Transform>(includeInactive: true);
                for (int j = 0; j < all.Length; j++)
                {
                    if (all[j].name == targetName) return all[j].gameObject;
                }
            }
            return null;
        }

        private static void CreateBonePart(string name, Transform parent, PrimitiveType type, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
        }

        private static Material EnsureSolidMat(string path, Color color, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(Path.Combine(Application.dataPath, "..", path))));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureTexturedMat(string path, Texture2D tex, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(Path.Combine(Application.dataPath, "..", path))));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D EnsureDamagedBadgeTexture(string assetPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            const int w = 256, h = 160;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Color baseCol = new Color(0.84f, 0.81f, 0.72f);
            Color stainCol = new Color(0.46f, 0.41f, 0.34f);
            Color headerCol = new Color(0.18f, 0.24f, 0.30f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = (y > h - 34) ? headerCol : baseCol;
                    // Wear/damage obscuring the 'e' region in "Jorg_ Bernardo Riemann"
                    if (x > 68 && x < 92 && y > 62 && y < 94)
                    {
                        c = stainCol;
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void SetLocal(Transform parent, string childName, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            Transform t = parent.Find(childName);
            if (t == null) return;
            t.localPosition = localPos;
            t.localRotation = localRot;
            t.localScale = localScale;
        }

        public static void CaptureLaptopVisualValidationShots()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {ScenePath}");
            }

            string outDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\renders_0741a";
            Directory.CreateDirectory(outDir);

            GameObject workstation = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            Transform screenTf = workstation != null
                ? workstation.transform.Find("RealityBridge_Laptop/Laptop_LidPivot/Laptop_DisplayScreen")
                : null;
            var activation = workstation != null ? workstation.GetComponent<RemanenciaLaptopActivationController>() : null;
            if (screenTf == null || activation == null)
            {
                throw new InvalidOperationException("Laptop workstation or activation controller missing.");
            }

            GameObject camGo = new GameObject("TempValidationCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;

            string tempDir = Path.Combine(Path.GetTempPath(), "mvc_0741a_capture_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            try
            {
                // 1 & 2: Activated state views
                var activeSvc = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
                activeSvc.RecordRemanenciaNewspaperAttended(false);
                activeSvc.RecordRemanenciaLaptopActivated(false);
                activation.SyncFromProgression(activeSvc);

                Vector3 lookTarget = screenTf.position + new Vector3(0f, -0.02f, 0f);
                RenderShot(cam, new Vector3(6.45f, -48.35f, -1.75f), lookTarget, Path.Combine(outDir, "01_approach_activated.png"));
                RenderShot(cam, new Vector3(6.95f, -48.38f, -2.25f), screenTf.position, Path.Combine(outDir, "02_closeup_activated.png"));

                // 3: Dormant state view
                string tempDirDormant = Path.Combine(tempDir, "dormant");
                Directory.CreateDirectory(tempDirDormant);
                var dormantSvc = new PlayerProgressionService(new LocalProgressionStorage(tempDirDormant));
                activation.SyncFromProgression(dormantSvc);
                RenderShot(cam, new Vector3(6.95f, -48.38f, -2.25f), screenTf.position, Path.Combine(outDir, "03_closeup_dormant.png"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }

            Debug.Log("[PrimaryHotelEvidenceMigration] Captured 07.41A validation screenshots to " + outDir);
        }

        private static void RenderShot(Camera cam, Vector3 camPos, Vector3 lookAt, string outputPath)
        {
            const int w = 1280;
            const int h = 720;
            cam.transform.position = camPos;
            cam.transform.LookAt(lookAt);

            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            RenderTexture prev = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = prev;
            UnityEngine.Object.DestroyImmediate(rt);

            File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
