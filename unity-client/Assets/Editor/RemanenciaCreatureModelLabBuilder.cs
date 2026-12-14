using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Isolated Visual Development Lab builder for Implementations 07.44A-07.45A:
    /// Configures Generic FBX &amp; texture imports (no animation clips), creates URP materials,
    /// builds the reusable <c>Remanencia_BaseCreature_Prototype</c> rigged prefab
    /// (<c>SkinnedMeshRenderer</c>s bound to 104 deform bones, strictly NO Animator or AI scripts),
    /// creates the isolated <c>Assets/Scenes/Dev/RemanenciaCreatureModelLab.unity</c> scene
    /// (kept OUTSIDE EditorBuildSettings.scenes), and renders Unity rig-validation views.
    /// </summary>
    public static class RemanenciaCreatureModelLabBuilder
    {
        public const string FbxAssetPath = "Assets/Models/Remanencia/Fauna/Remanencia_BaseCreature_Prototype.fbx";
        public const string MaleFbxAssetPath = "Assets/Models/Remanencia/Fauna/Remanencia_MaleCreature.fbx";
        public const string FemaleFbxAssetPath = "Assets/Models/Remanencia/Fauna/Remanencia_FemaleCreature.fbx";
        public const string AnimationsFbxAssetPath = "Assets/Models/Remanencia/Fauna/Remanencia_BaseCreature_Animations.fbx";
        public const string AnimationMaskAssetPath = "Assets/Models/Remanencia/Fauna/Remanencia_BaseCreature_DeformMask.mask";
        public const string PrefabAssetPath = "Assets/Prefabs/Remanencia/Fauna/Remanencia_BaseCreature_Prototype.prefab";
        public const string MalePrefabAssetPath = "Assets/Prefabs/Remanencia/Fauna/Remanencia_MaleCreature.prefab";
        public const string FemalePrefabAssetPath = "Assets/Prefabs/Remanencia/Fauna/Remanencia_FemaleCreature.prefab";
        public const string LabScenePath = "Assets/Scenes/Dev/RemanenciaCreatureModelLab.unity";

        public static readonly (string name, bool isLoop, float expectedSec)[] ExpectedAnimationClips =
        {
            ("RC_Idle_Rest_Loop", true, 3.50f),
            ("RC_Idle_Alert_Loop", true, 3.00f),
            ("RC_Walk_Loop", true, 1.20f),
            ("RC_Creep_Loop", true, 2.20f),
            ("RC_Run_Loop", true, 0.80f),
            ("RC_Climb_Up_Loop", true, 1.50f),
            ("RC_Turn_Left_90", false, 1.00f),
            ("RC_Turn_Right_90", false, 1.00f),
            ("RC_Startle_Recoil", false, 0.70f),
        };

        public const string SkinAlbedoPath = "Assets/Textures/Remanencia/Fauna/T_Remanencia_BaseCreature_Skin_Albedo.png";
        public const string SkinNormalPath = "Assets/Textures/Remanencia/Fauna/T_Remanencia_BaseCreature_Skin_Normal.png";
        public const string SkinMaskPath = "Assets/Textures/Remanencia/Fauna/T_Remanencia_BaseCreature_Skin_Mask.png";
        public const string JawAlbedoPath = "Assets/Textures/Remanencia/Fauna/T_Remanencia_BaseCreature_Jaw_Albedo.png";
        public const string JawNormalPath = "Assets/Textures/Remanencia/Fauna/T_Remanencia_BaseCreature_Jaw_Normal.png";
        public const string JawMaskPath = "Assets/Textures/Remanencia/Fauna/T_Remanencia_BaseCreature_Jaw_Mask.png";
        public const string EyeAlbedoPath = "Assets/Textures/Remanencia/Fauna/T_Remanencia_BaseCreature_Eye_Albedo.png";
        public const string EyeEmissionPath = "Assets/Textures/Remanencia/Fauna/T_Remanencia_BaseCreature_Eye_Emission.png";
        public const string LabGridTexPath = "Assets/Textures/Remanencia/Fauna/T_Remanencia_ModelLab_ScaleGrid.png";

        public const string SkinMatPath = "Assets/Materials/Remanencia/Fauna/M_Remanencia_BaseCreature_Skin.mat";
        public const string JawSkinMatPath = "Assets/Materials/Remanencia/Fauna/M_Remanencia_BaseCreature_LowerJawSkin.mat";
        public const string ClawsMatPath = "Assets/Materials/Remanencia/Fauna/M_Remanencia_BaseCreature_Claws.mat";
        public const string EyesMatPath = "Assets/Materials/Remanencia/Fauna/M_Remanencia_BaseCreature_Eyes.mat";
        public const string OralMatPath = "Assets/Materials/Remanencia/Fauna/M_Remanencia_BaseCreature_OralCavity.mat";
        public const string TongueMatPath = "Assets/Materials/Remanencia/Fauna/M_Remanencia_BaseCreature_Tongue.mat";
        public const string TeethMatPath = "Assets/Materials/Remanencia/Fauna/M_Remanencia_BaseCreature_Teeth.mat";
        public const string LabFloorMatPath = "Assets/Materials/Remanencia/Fauna/M_Remanencia_ModelLab_Floor.mat";
        public const string LabBackdropMatPath = "Assets/Materials/Remanencia/Fauna/M_Remanencia_ModelLab_Backdrop.mat";
        public const string LabScaleRefMatPath = "Assets/Materials/Remanencia/Fauna/M_Remanencia_ModelLab_ScaleRef.mat";

        [MenuItem("My Virtual Community/Remanencia/07.45A Build Rigged Creature & Capture Lab Visuals")]
        public static void BuildRiggedLabAndCapture0745AVisuals()
        {
            ConfigureAssetImporters();
            EnsureAllMaterials(
                out Material skinMat,
                out Material jawSkinMat,
                out Material clawsMat,
                out Material eyesMat,
                out Material oralMat,
                out Material tongueMat,
                out Material teethMat,
                out Material floorMat,
                out Material backdropMat,
                out Material scaleRefMat);

            GameObject prefab = BuildOrUpdatePrefab(skinMat, jawSkinMat, clawsMat, eyesMat, oralMat, tongueMat, teethMat);
            BuildLabScene(prefab, floorMat, backdropMat, scaleRefMat);

            // Reopen the saved scene cleanly so all newly configured SkinnedMeshRenderers initialize full GPU bone palettes before Camera.Render()
            Scene labScene = EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            Capture0745ARigValidationVisualsInOpenScene(labScene);
        }

        [MenuItem("My Virtual Community/Remanencia/07.44H Build Creature Prototype & Capture Lab Visuals")]
        public static void BuildLabAndCaptureVisuals()
        {
            BuildRiggedLabAndCapture0745AVisuals();
        }

        [MenuItem("My Virtual Community/Remanencia/07.45B Configure Animations & Capture Lab Previews")]
        public static void BuildAndCapture0745BAnimationValidationVisuals()
        {
            ConfigureAssetImporters();
            ConfigureAnimationAssetImporter();
            VerifyLabNotInBuildSettings();

            Scene labScene = EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            Capture0745BAnimationValidationVisualsInOpenScene(labScene);
        }

        [MenuItem("My Virtual Community/Remanencia/07.46A Build Variants & Capture Comparison Lab")]
        public static void Build0746AVariantComparisonLabAndCapture()
        {
            ConfigureVariantImporters();
            EnsureAllMaterials(
                out Material skinMat,
                out Material jawSkinMat,
                out Material clawsMat,
                out Material eyesMat,
                out Material oralMat,
                out Material tongueMat,
                out Material teethMat,
                out Material floorMat,
                out Material backdropMat,
                out Material scaleRefMat);

            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabAssetPath);
            if (basePrefab == null) throw new InvalidOperationException($"Base creature prefab missing at '{PrefabAssetPath}'.");

            GameObject malePrefab = BuildOrUpdatePrefabFromFbx(
                MaleFbxAssetPath, MalePrefabAssetPath, "Remanencia_MaleCreature",
                skinMat, jawSkinMat, clawsMat, eyesMat, oralMat, tongueMat, teethMat);
            GameObject femalePrefab = BuildOrUpdatePrefabFromFbx(
                FemaleFbxAssetPath, FemalePrefabAssetPath, "Remanencia_FemaleCreature",
                skinMat, jawSkinMat, clawsMat, eyesMat, oralMat, tongueMat, teethMat);

            BuildLabScene(basePrefab, floorMat, backdropMat, scaleRefMat, malePrefab, femalePrefab);

            Scene labScene = EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            Capture0746AVariantComparisonVisualsInOpenScene(labScene, basePrefab, malePrefab, femalePrefab);
        }

        public static void ConfigureVariantImporters()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Avatar baseAvatar = LoadBaseCreatureAvatar();
            if (baseAvatar == null)
            {
                throw new InvalidOperationException($"Base creature Avatar missing on '{FbxAssetPath}'.");
            }

            foreach (string fbxPath in new[] { MaleFbxAssetPath, FemaleFbxAssetPath })
            {
                if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter mi)
                {
                    throw new FileNotFoundException($"Missing exported variant FBX at '{fbxPath}'.");
                }
                bool dirty = false;
                if (Mathf.Abs(mi.globalScale - 1.0f) > 1e-4f) { mi.globalScale = 1.0f; dirty = true; }
                if (!mi.useFileScale) { mi.useFileScale = true; dirty = true; }
                if (mi.bakeAxisConversion) { mi.bakeAxisConversion = false; dirty = true; }
                if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
                if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; dirty = true; }
                if (mi.avatarSetup != ModelImporterAvatarSetup.CopyFromOther) { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; dirty = true; }
                if (mi.sourceAvatar != baseAvatar) { mi.sourceAvatar = baseAvatar; dirty = true; }
                if (mi.skinWeights != ModelImporterSkinWeights.Standard) { mi.skinWeights = ModelImporterSkinWeights.Standard; dirty = true; }
                if (mi.optimizeGameObjects) { mi.optimizeGameObjects = false; dirty = true; }
                if (mi.importBlendShapes) { mi.importBlendShapes = false; dirty = true; }
                if (mi.importCameras) { mi.importCameras = false; dirty = true; }
                if (mi.importLights) { mi.importLights = false; dirty = true; }
                if (mi.importNormals != ModelImporterNormals.Import) { mi.importNormals = ModelImporterNormals.Import; dirty = true; }
                if (mi.importTangents != ModelImporterTangents.CalculateMikk) { mi.importTangents = ModelImporterTangents.CalculateMikk; dirty = true; }
                if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
                if (dirty) mi.SaveAndReimport();
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        public static Avatar LoadBaseCreatureAvatar()
        {
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(FbxAssetPath))
            {
                if (sub is Avatar av) return av;
            }
            return null;
        }

        public static void ConfigureAnimationAssetImporter()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Avatar baseAvatar = LoadBaseCreatureAvatar();
            if (baseAvatar == null)
            {
                throw new InvalidOperationException($"Base creature Avatar missing on '{FbxAssetPath}'.");
            }

            if (AssetImporter.GetAtPath(AnimationsFbxAssetPath) is not ModelImporter mi)
            {
                throw new FileNotFoundException($"Missing animations FBX at '{AnimationsFbxAssetPath}'.");
            }

            bool dirty = false;
            if (Mathf.Abs(mi.globalScale - 1.0f) > 1e-4f) { mi.globalScale = 1.0f; dirty = true; }
            if (!mi.useFileScale) { mi.useFileScale = true; dirty = true; }
            if (mi.bakeAxisConversion) { mi.bakeAxisConversion = false; dirty = true; }
            if (!mi.importAnimation) { mi.importAnimation = true; dirty = true; }
            if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; dirty = true; }
            if (mi.avatarSetup != ModelImporterAvatarSetup.CopyFromOther) { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; dirty = true; }
            if (mi.sourceAvatar != baseAvatar) { mi.sourceAvatar = baseAvatar; dirty = true; }
            if (mi.optimizeGameObjects) { mi.optimizeGameObjects = false; dirty = true; }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
            if (mi.importBlendShapes) { mi.importBlendShapes = false; dirty = true; }
            if (mi.importCameras) { mi.importCameras = false; dirty = true; }
            if (mi.importLights) { mi.importLights = false; dirty = true; }
            if (mi.animationCompression != ModelImporterAnimationCompression.Off) { mi.animationCompression = ModelImporterAnimationCompression.Off; dirty = true; }

            if (dirty) mi.SaveAndReimport();

            // Build or update an AvatarMask that retains strictly Remanencia_BaseCreature_Rig/Root/* deform paths
            // and excludes any export-anchor helper node from the imported AnimationClips.
            GameObject animFbxRoot = AssetDatabase.LoadAssetAtPath<GameObject>(AnimationsFbxAssetPath);
            AvatarMask deformMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(AnimationMaskAssetPath);
            if (deformMask == null)
            {
                deformMask = new AvatarMask();
                AssetDatabase.CreateAsset(deformMask, AnimationMaskAssetPath);
            }
            if (animFbxRoot != null)
            {
                deformMask.AddTransformPath(animFbxRoot.transform, true);
                for (int i = 0; i < deformMask.transformCount; i++)
                {
                    string tp = deformMask.GetTransformPath(i);
                    bool keep = string.Equals(tp, "Remanencia_BaseCreature_Rig", StringComparison.Ordinal) ||
                                tp.StartsWith("Remanencia_BaseCreature_Rig/Root", StringComparison.Ordinal);
                    deformMask.SetTransformActive(i, keep);
                }
                EditorUtility.SetDirty(deformMask);
                AssetDatabase.SaveAssets();
            }

            // Normalize take clip names (`RC_*`) and exact loopTime / loopPose flags
            ModelImporterClipAnimation[] defaults = mi.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0)
            {
                throw new InvalidOperationException($"No default clip animations detected inside '{AnimationsFbxAssetPath}'.");
            }

            var configured = new List<ModelImporterClipAnimation>();
            foreach (var spec in ExpectedAnimationClips)
            {
                ModelImporterClipAnimation match = null;
                foreach (var src in defaults)
                {
                    if (src.takeName.Contains(spec.name, StringComparison.Ordinal) ||
                        src.name.Contains(spec.name, StringComparison.Ordinal))
                    {
                        match = src;
                        break;
                    }
                }
                if (match == null)
                {
                    throw new InvalidOperationException($"Take '{spec.name}' missing in '{AnimationsFbxAssetPath}' defaults.");
                }

                var clip = new ModelImporterClipAnimation
                {
                    takeName = match.takeName,
                    name = spec.name,
                    firstFrame = match.firstFrame,
                    lastFrame = match.lastFrame,
                    loop = spec.isLoop,
                    loopTime = spec.isLoop,
                    loopPose = spec.isLoop,
                    maskType = ClipAnimationMaskType.CopyFromOther,
                    maskSource = deformMask,
                    keepOriginalPositionXZ = false,
                    keepOriginalPositionY = false,
                    keepOriginalOrientation = false,
                    lockRootRotation = false,
                    lockRootHeightY = false,
                    lockRootPositionXZ = false,
                };
                configured.Add(clip);
            }

            mi.clipAnimations = configured.ToArray();
            mi.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        public static void ConfigureAssetImporters()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureTexture(SkinAlbedoPath, isNormal: false, sRGB: true, maxSize: 2048);
            ConfigureTexture(SkinNormalPath, isNormal: true, sRGB: false, maxSize: 2048);
            ConfigureTexture(SkinMaskPath, isNormal: false, sRGB: false, maxSize: 2048);
            ConfigureTexture(JawAlbedoPath, isNormal: false, sRGB: true, maxSize: 1024);
            ConfigureTexture(JawNormalPath, isNormal: true, sRGB: false, maxSize: 1024);
            ConfigureTexture(JawMaskPath, isNormal: false, sRGB: false, maxSize: 1024);
            ConfigureTexture(EyeAlbedoPath, isNormal: false, sRGB: true, maxSize: 512);
            ConfigureTexture(EyeEmissionPath, isNormal: false, sRGB: true, maxSize: 512);
            EnsureMetricGridTexture(LabGridTexPath);

            if (AssetImporter.GetAtPath(FbxAssetPath) is ModelImporter mi)
            {
                bool dirty = false;
                if (Mathf.Abs(mi.globalScale - 1.0f) > 1e-4f) { mi.globalScale = 1.0f; dirty = true; }
                if (!mi.useFileScale) { mi.useFileScale = true; dirty = true; }
                if (mi.bakeAxisConversion) { mi.bakeAxisConversion = false; dirty = true; }
                if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
                if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; dirty = true; }
                if (mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; dirty = true; }
                if (mi.skinWeights != ModelImporterSkinWeights.Standard) { mi.skinWeights = ModelImporterSkinWeights.Standard; dirty = true; }
                if (mi.optimizeGameObjects) { mi.optimizeGameObjects = false; dirty = true; }
                if (mi.importBlendShapes) { mi.importBlendShapes = false; dirty = true; }
                if (mi.importCameras) { mi.importCameras = false; dirty = true; }
                if (mi.importLights) { mi.importLights = false; dirty = true; }
                if (mi.importNormals != ModelImporterNormals.Import) { mi.importNormals = ModelImporterNormals.Import; dirty = true; }
                if (mi.importTangents != ModelImporterTangents.CalculateMikk) { mi.importTangents = ModelImporterTangents.CalculateMikk; dirty = true; }
                if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
                if (dirty) mi.SaveAndReimport();
            }
            else
            {
                throw new FileNotFoundException($"Missing exported creature FBX at '{FbxAssetPath}'.");
            }
        }

        private static void ConfigureTexture(string assetPath, bool isNormal, bool sRGB, int maxSize)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                bool dirty = false;
                TextureImporterType targetType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (ti.textureType != targetType) { ti.textureType = targetType; dirty = true; }
                if (!isNormal && ti.sRGBTexture != sRGB) { ti.sRGBTexture = sRGB; dirty = true; }
                if (ti.maxTextureSize != maxSize) { ti.maxTextureSize = maxSize; dirty = true; }
                if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }
                if (ti.filterMode != FilterMode.Bilinear) { ti.filterMode = FilterMode.Bilinear; dirty = true; }
                if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
        }

        private static void EnsureMetricGridTexture(string assetPath)
        {
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(full));

            const int sz = 512;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, true, false);
            var bg = new Color(0.145f, 0.150f, 0.160f, 1f);
            var minor = new Color(0.195f, 0.205f, 0.218f, 1f);
            var major = new Color(0.285f, 0.305f, 0.325f, 1f);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    bool isMajor = x < 3 || y < 3 || x >= sz - 2 || y >= sz - 2;
                    int cell = sz / 10; // 10 subdivisions => 0.10 m per 1.00 m tile
                    bool isMinor = (x % cell) < 2 || (y % cell) < 2;
                    tex.SetPixel(x, y, isMajor ? major : (isMinor ? minor : bg));
                }
            }
            tex.Apply();
            File.WriteAllBytes(full, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Bilinear;
                ti.anisoLevel = 8;
                ti.SaveAndReimport();
            }
        }

        public static void EnsureAllMaterials(
            out Material skinMat,
            out Material jawSkinMat,
            out Material clawsMat,
            out Material eyesMat,
            out Material oralMat,
            out Material tongueMat,
            out Material teethMat,
            out Material floorMat,
            out Material backdropMat,
            out Material scaleRefMat)
        {
            EnsureDir(SkinMatPath);

            skinMat = ConfigureTexturedSkinMat(SkinMatPath, SkinAlbedoPath, SkinNormalPath, SkinMaskPath, bumpScale: 1.45f);
            jawSkinMat = ConfigureTexturedSkinMat(JawSkinMatPath, JawAlbedoPath, JawNormalPath, JawMaskPath, bumpScale: 1.35f);

            Texture2D grid = AssetDatabase.LoadAssetAtPath<Texture2D>(LabGridTexPath);

            clawsMat = LoadOrCreateUrpLitMat(ClawsMatPath);
            ConfigureOpaqueUrpLit(clawsMat, new Color(0.18f, 0.15f, 0.125f, 1f), smoothness: 0.44f, metallic: 0.02f);
            EditorUtility.SetDirty(clawsMat);

            // Nocturnal predator ocular surface: murky iris, vertical pupil, restrained tapetum glint
            Texture2D eyeAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(EyeAlbedoPath);
            Texture2D eyeEmission = AssetDatabase.LoadAssetAtPath<Texture2D>(EyeEmissionPath);
            eyesMat = LoadOrCreateUrpLitMat(EyesMatPath);
            ConfigureOpaqueUrpLit(eyesMat, Color.white, smoothness: 0.82f, metallic: 0.0f);
            if (eyeAlbedo != null) eyesMat.SetTexture("_BaseMap", eyeAlbedo);
            if (eyeEmission != null)
            {
                eyesMat.SetTexture("_EmissionMap", eyeEmission);
                if (eyesMat.HasProperty("_EmissionColor")) eyesMat.SetColor("_EmissionColor", Color.white);
                eyesMat.EnableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(eyesMat);

            oralMat = LoadOrCreateUrpLitMat(OralMatPath);
            ConfigureOpaqueUrpLit(oralMat, new Color(0.24f, 0.11f, 0.12f, 1f), smoothness: 0.42f, metallic: 0.0f);
            EditorUtility.SetDirty(oralMat);

            tongueMat = LoadOrCreateUrpLitMat(TongueMatPath);
            ConfigureOpaqueUrpLit(tongueMat, new Color(0.46f, 0.25f, 0.25f, 1f), smoothness: 0.52f, metallic: 0.0f);
            EditorUtility.SetDirty(tongueMat);

            teethMat = LoadOrCreateUrpLitMat(TeethMatPath);
            ConfigureOpaqueUrpLit(teethMat, new Color(0.68f, 0.63f, 0.50f, 1f), smoothness: 0.56f, metallic: 0.0f);
            EditorUtility.SetDirty(teethMat);

            floorMat = LoadOrCreateUrpLitMat(LabFloorMatPath);
            ConfigureOpaqueUrpLit(floorMat, Color.white, smoothness: 0.12f, metallic: 0.0f);
            if (grid != null)
            {
                floorMat.SetTexture("_BaseMap", grid);
                floorMat.SetTextureScale("_BaseMap", new Vector2(8f, 8f));
            }
            EditorUtility.SetDirty(floorMat);

            backdropMat = LoadOrCreateUrpLitMat(LabBackdropMatPath);
            ConfigureOpaqueUrpLit(backdropMat, new Color(0.115f, 0.122f, 0.132f, 1f), smoothness: 0.05f, metallic: 0.0f);
            EditorUtility.SetDirty(backdropMat);

            scaleRefMat = LoadOrCreateUrpLitMat(LabScaleRefMatPath);
            ConfigureOpaqueUrpLit(scaleRefMat, new Color(0.24f, 0.28f, 0.34f, 1f), smoothness: 0.22f, metallic: 0.05f);
            EditorUtility.SetDirty(scaleRefMat);

            AssetDatabase.SaveAssets();
        }

        private static Material ConfigureTexturedSkinMat(string matPath, string albedoPath, string normalPath, string maskPath, float bumpScale)
        {
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);

            Material mat = LoadOrCreateUrpLitMat(matPath);
            ConfigureOpaqueUrpLit(mat, Color.white, smoothness: 0.86f, metallic: 0.0f);
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mask != null)
            {
                mat.SetTexture("_MetallicGlossMap", mask);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadOrCreateUrpLitMat(string assetPath)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (urpLit != null && mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }
            return mat;
        }

        private static void ConfigureOpaqueUrpLit(Material mat, Color baseColor, float smoothness, float metallic)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            if (mat.HasProperty("_BlendModePreserveSpecular")) mat.SetFloat("_BlendModePreserveSpecular", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);

            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_EMISSION");
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = 2000;
        }

        public static GameObject BuildOrUpdatePrefab(
            Material skinMat,
            Material jawSkinMat,
            Material clawsMat,
            Material eyesMat,
            Material oralMat,
            Material tongueMat,
            Material teethMat)
        {
            return BuildOrUpdatePrefabFromFbx(
                FbxAssetPath, PrefabAssetPath, "Remanencia_BaseCreature_Prototype",
                skinMat, jawSkinMat, clawsMat, eyesMat, oralMat, tongueMat, teethMat);
        }

        public static GameObject BuildOrUpdatePrefabFromFbx(
            string fbxPath,
            string prefabPath,
            string rootName,
            Material skinMat,
            Material jawSkinMat,
            Material clawsMat,
            Material eyesMat,
            Material oralMat,
            Material tongueMat,
            Material teethMat)
        {
            EnsureDir(prefabPath);
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null) throw new InvalidOperationException($"Failed to load FBX at '{fbxPath}'.");

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            try
            {
                instance.name = rootName;
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                // Scope exclusions: NO Animator or runtime scripts in 07.45A
                foreach (Animator anim in instance.GetComponentsInChildren<Animator>(true))
                {
                    UnityEngine.Object.DestroyImmediate(anim);
                }

                // Wire explicit URP materials cleanly across all SkinnedMeshRenderers & MeshRenderers
                void ApplyRoleMaterial(Renderer ren)
                {
                    string n = ren.gameObject.name;
                    if (n.IndexOf("Claw", StringComparison.OrdinalIgnoreCase) >= 0)
                        ren.sharedMaterials = new[] { clawsMat };
                    else if (n.IndexOf("Eye", StringComparison.OrdinalIgnoreCase) >= 0)
                        ren.sharedMaterials = new[] { eyesMat };
                    else if (n.IndexOf("Teeth", StringComparison.OrdinalIgnoreCase) >= 0)
                        ren.sharedMaterials = new[] { teethMat };
                    else if (n.IndexOf("Tongue", StringComparison.OrdinalIgnoreCase) >= 0)
                        ren.sharedMaterials = new[] { tongueMat };
                    else if (n.IndexOf("Oral", StringComparison.OrdinalIgnoreCase) >= 0)
                        ren.sharedMaterials = new[] { oralMat };
                    else if (n.IndexOf("LowerJaw", StringComparison.OrdinalIgnoreCase) >= 0)
                        ren.sharedMaterials = new[] { jawSkinMat };
                    else
                        ren.sharedMaterials = new[] { skinMat };

                    ren.shadowCastingMode = ShadowCastingMode.On;
                    ren.receiveShadows = true;
                }

                foreach (MeshRenderer mr in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    ApplyRoleMaterial(mr);
                }

                Transform pelvisBone = FindChildRecursive(instance.transform, "Pelvis");
                Transform headBone = FindChildRecursive(instance.transform, "Head");
                Transform jawBone = FindChildRecursive(instance.transform, "Jaw");
                Transform rootBoneFallback = FindChildRecursive(instance.transform, "Root");

                // Ground neutral creature at Y = 0 before configuring deformation-safe SkinnedMeshRenderer bounds
                Bounds b = ComputeCombinedBounds(instance);
                if (Mathf.Abs(b.min.y) > 1e-4f)
                {
                    foreach (Transform child in instance.transform)
                    {
                        child.localPosition += new Vector3(0f, -b.min.y, 0f);
                    }
                    b = ComputeCombinedBounds(instance);
                }

                // Expanded world-space deformation envelope preventing frustum culling during full tail/limb/climb poses
                Bounds worldDeformEnvelope = new Bounds(
                    new Vector3(0f, 0.25f, -0.35f),
                    new Vector3(1.60f, 1.40f, 2.70f));

                foreach (SkinnedMeshRenderer smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    ApplyRoleMaterial(smr);
                    smr.quality = SkinQuality.Bone4;
                    smr.updateWhenOffscreen = false;

                    string n = smr.gameObject.name;
                    if (n.IndexOf("LowerJaw", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("LowerOral", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("LowerTeeth", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Tongue", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (jawBone != null) smr.rootBone = jawBone;
                    }
                    else if (n.IndexOf("UpperOral", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             n.IndexOf("UpperTeeth", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             n.IndexOf("Eye", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (headBone != null) smr.rootBone = headBone;
                    }
                    else if (pelvisBone != null)
                    {
                        smr.rootBone = pelvisBone;
                    }
                    else if (smr.rootBone == null && rootBoneFallback != null)
                    {
                        smr.rootBone = rootBoneFallback;
                    }

                    Transform boundsSpace = smr.rootBone != null ? smr.rootBone : smr.transform;
                    smr.localBounds = TransformWorldBoundsToLocal(worldDeformEnvelope, boundsSpace);
                }

                if (jawBone != null)
                {
                    Debug.Log($"[RemanenciaCreatureModelLabBuilder] Jaw deform bone worldPos={jawBone.position:F4}, localPos={jawBone.localPosition:F4}, pelvisPos={(pelvisBone != null ? pelvisBone.position : Vector3.zero):F4}");
                }

                Debug.Log($"[RemanenciaCreatureModelLabBuilder] Prefab '{rootName}' combined neutral mesh bounds: min={b.min:F4}, max={b.max:F4}, size={b.size:F4}");

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                if (saved == null) throw new InvalidOperationException($"Failed to save prefab at '{prefabPath}'.");
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        public static Scene BuildLabScene(
            GameObject prefab,
            Material floorMat,
            Material backdropMat,
            Material scaleRefMat,
            GameObject malePrefab = null,
            GameObject femalePrefab = null)
        {
            EnsureDir(LabScenePath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Studio Environment Ambient Settings (restrained neutral gray-blue, no washout)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.28f, 0.30f, 0.33f);
            RenderSettings.ambientEquatorColor = new Color(0.20f, 0.21f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.11f, 0.11f, 0.12f);

            // 1. Studio Floor (8m x 8m metric scale floor centered at Y=0)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ModelLab_MetricFloor";
            floor.transform.position = new Vector3(0f, -0.05f, 0f);
            floor.transform.localScale = new Vector3(8.0f, 0.10f, 8.0f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            // Neutral distant studio cyclorama backdrop walls
            BuildStudioEnclosure(backdropMat);

            // 2. Calibrated 3-Point Studio Lighting (reveals folds without blowing out pale skin)
            var lightsRoot = new GameObject("ModelLab_StudioLights");

            var keyGo = new GameObject("KeyLight_WarmDirectional");
            keyGo.transform.SetParent(lightsRoot.transform, false);
            keyGo.transform.rotation = Quaternion.Euler(42f, -40f, 0f);
            var keyLight = keyGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.96f, 0.91f);
            keyLight.intensity = 1.12f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowBias = 0.012f;
            keyLight.shadowNormalBias = 0.020f;

            var fillGo = new GameObject("FillLight_CoolSoft");
            fillGo.transform.SetParent(lightsRoot.transform, false);
            fillGo.transform.rotation = Quaternion.Euler(26f, 132f, 0f);
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.84f, 0.90f, 1.0f);
            fillLight.intensity = 0.48f;
            fillLight.shadows = LightShadows.None;

            var rimGo = new GameObject("RimLight_Silhouette");
            rimGo.transform.SetParent(lightsRoot.transform, false);
            rimGo.transform.rotation = Quaternion.Euler(24f, 215f, 0f);
            var rimLight = rimGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(0.95f, 0.97f, 1.0f);
            rimLight.intensity = 0.55f;
            rimLight.shadows = LightShadows.None;

            // 3. Instantiate Creature Prototype Prefab at Origin (plus optional Male/Female variants side by side)
            GameObject creature = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            creature.name = "Remanencia_BaseCreature_Prototype";
            creature.transform.position = Vector3.zero;
            creature.transform.rotation = Quaternion.identity;

            if (malePrefab != null)
            {
                GameObject maleGo = (GameObject)PrefabUtility.InstantiatePrefab(malePrefab, scene);
                maleGo.name = "Remanencia_MaleCreature";
                maleGo.transform.position = new Vector3(-0.56f, 0f, 0f);
                maleGo.transform.rotation = Quaternion.identity;
            }
            if (femalePrefab != null)
            {
                GameObject femaleGo = (GameObject)PrefabUtility.InstantiatePrefab(femalePrefab, scene);
                femaleGo.name = "Remanencia_FemaleCreature";
                femaleGo.transform.position = new Vector3(0.56f, 0f, 0f);
                femaleGo.transform.rotation = Quaternion.identity;
            }

            // 4. Metric Scale Reference Group (1.70m human reference + metric height gauge + male/female passage gauges)
            BuildScaleReferenceGroup(scaleRefMat);

            // 5. Default Lab Preview Camera (three-quarter view)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.095f, 0.105f, 1f);
            camGo.transform.position = new Vector3(1.10f, 0.52f, 0.85f);
            camGo.transform.rotation = Quaternion.LookRotation((new Vector3(0f, 0.15f, -0.35f) - camGo.transform.position).normalized, Vector3.up);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, LabScenePath))
            {
                throw new InvalidOperationException($"Failed to save isolated model lab scene at '{LabScenePath}'.");
            }

            // CRITICAL: Explicitly guarantee RemanenciaCreatureModelLab is NOT added to EditorBuildSettings.scenes
            VerifyLabNotInBuildSettings();

            return scene;
        }

        private static void BuildStudioEnclosure(Material backdropMat)
        {
            var bgRoot = new GameObject("ModelLab_Backdrop");
            void Wall(string name, Vector3 pos, Vector3 scale)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                w.name = name;
                w.transform.SetParent(bgRoot.transform, false);
                w.transform.position = pos;
                w.transform.localScale = scale;
                var mr = w.GetComponent<MeshRenderer>();
                mr.sharedMaterial = backdropMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            Wall("Backdrop_N", new Vector3(0f, 2f, 4.1f), new Vector3(8.4f, 4.2f, 0.2f));
            Wall("Backdrop_S", new Vector3(0f, 2f, -4.1f), new Vector3(8.4f, 4.2f, 0.2f));
            Wall("Backdrop_E", new Vector3(4.1f, 2f, 0f), new Vector3(0.2f, 4.2f, 8.4f));
            Wall("Backdrop_W", new Vector3(-4.1f, 2f, 0f), new Vector3(0.2f, 4.2f, 8.4f));
        }

        private static void BuildScaleReferenceGroup(Material scaleRefMat)
        {
            var grp = new GameObject("ScaleReference_Group");
            grp.SetActive(false); // Shown explicitly for shot 09_scale_comparison_human

            void Part(string name, PrimitiveType type, Vector3 pos, Vector3 scale)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = name;
                go.transform.SetParent(grp.transform, false);
                go.transform.position = pos;
                go.transform.localScale = scale;
                go.GetComponent<MeshRenderer>().sharedMaterial = scaleRefMat;
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            // Clean 1.70m standing human silhouette reference at X = +0.55, Z = -0.10
            float hx = 0.55f;
            float hz = -0.10f;
            Part("Human_FootL", PrimitiveType.Cube, new Vector3(hx - 0.08f, 0.04f, hz + 0.04f), new Vector3(0.08f, 0.08f, 0.22f));
            Part("Human_FootR", PrimitiveType.Cube, new Vector3(hx + 0.08f, 0.04f, hz + 0.04f), new Vector3(0.08f, 0.08f, 0.22f));
            Part("Human_LegL", PrimitiveType.Capsule, new Vector3(hx - 0.08f, 0.47f, hz), new Vector3(0.11f, 0.42f, 0.11f));
            Part("Human_LegR", PrimitiveType.Capsule, new Vector3(hx + 0.08f, 0.47f, hz), new Vector3(0.11f, 0.42f, 0.11f));
            Part("Human_Pelvis", PrimitiveType.Capsule, new Vector3(hx, 0.90f, hz), new Vector3(0.28f, 0.12f, 0.16f));
            Part("Human_Torso", PrimitiveType.Capsule, new Vector3(hx, 1.22f, hz), new Vector3(0.32f, 0.26f, 0.18f));
            Part("Human_ArmL", PrimitiveType.Capsule, new Vector3(hx - 0.21f, 1.15f, hz), new Vector3(0.085f, 0.30f, 0.085f));
            Part("Human_ArmR", PrimitiveType.Capsule, new Vector3(hx + 0.21f, 1.15f, hz), new Vector3(0.085f, 0.30f, 0.085f));
            Part("Human_Neck", PrimitiveType.Cylinder, new Vector3(hx, 1.47f, hz), new Vector3(0.085f, 0.05f, 0.085f));
            Part("Human_Head", PrimitiveType.Sphere, new Vector3(hx, 1.595f, hz), new Vector3(0.17f, 0.21f, 0.19f)); // top at 1.595 + 0.105 = 1.700 m!

            // Metric Height Pole (0..1.70m) with 0.50m, 1.00m, 1.50m, 1.70m bars at X = +0.92
            float gx = 0.92f;
            Part("MetricGauge_Post", PrimitiveType.Cube, new Vector3(gx, 0.85f, hz), new Vector3(0.02f, 1.70f, 0.02f));
            foreach (float tick in new[] { 0.35f, 0.50f, 1.00f, 1.50f, 1.70f })
            {
                Part($"MetricGauge_Tick_{tick:F2}m", PrimitiveType.Cube, new Vector3(gx - 0.06f, tick, hz), new Vector3(0.14f, 0.014f, 0.014f));
            }

            // Passage clearance frame references at X = -0.48 (Female 0.46x0.36m) and X = -1.08 (Male 0.60x0.46m)
            void PassageFrame(string label, float px, float w, float h)
            {
                float t = 0.016f;
                Part($"{label}_L", PrimitiveType.Cube, new Vector3(px - w * 0.5f, h * 0.5f, 0.10f), new Vector3(t, h, t));
                Part($"{label}_R", PrimitiveType.Cube, new Vector3(px + w * 0.5f, h * 0.5f, 0.10f), new Vector3(t, h, t));
                Part($"{label}_Top", PrimitiveType.Cube, new Vector3(px, h, 0.10f), new Vector3(w + t, t, t));
            }
            PassageFrame("FemalePassage_046x036", -0.52f, 0.46f, 0.36f);
            PassageFrame("MalePassage_060x046", -1.16f, 0.60f, 0.46f);
        }

        [MenuItem("My Virtual Community/Remanencia/07.44H Capture Lab Visual Screenshots")]
        public static void Capture0744HVisuals()
        {
            Scene scene = EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new InvalidOperationException($"Failed to open '{LabScenePath}'.");
            Capture0745ARigValidationVisualsInOpenScene(scene);
        }

        private static void Capture0745ARigValidationVisualsInOpenScene(Scene scene)
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "scratch", "creature_0745a_verify", "unity_renders"));
            Directory.CreateDirectory(outDir);

            GameObject creature = GameObject.Find("Remanencia_BaseCreature_Prototype");
            if (creature == null) throw new InvalidOperationException("Remanencia_BaseCreature_Prototype missing in lab scene.");

            // Snapshot EVERY child transform before posing so `finally` restores exact rest state
            var restSnapshot = new Dictionary<Transform, (Vector3 pos, Quaternion rot, Vector3 scale)>();
            foreach (Transform t in creature.GetComponentsInChildren<Transform>(true))
            {
                restSnapshot[t] = (t.localPosition, t.localRotation, t.localScale);
            }

            void RestoreRest()
            {
                foreach (var kv in restSnapshot)
                {
                    if (kv.Key != null)
                    {
                        kv.Key.localPosition = kv.Value.pos;
                        kv.Key.localRotation = kv.Value.rot;
                        kv.Key.localScale = kv.Value.scale;
                    }
                }
            }

            Bounds cb = ComputeCombinedBounds(creature);
            (float snoutZ, float tailZ, Vector3 headFocus, Vector3 forepawFocus, Vector3 hindFocus, Vector3 tailFocus) =
                AnalyzeCreatureLandmarks(creature, cb);

            float forwardSign = snoutZ > tailZ ? 1f : -1f; // +1 if facing +Z
            Vector3 fullCenter = cb.center;
            Vector3 mouthTarget = new Vector3(0f, 0.190f, snoutZ - forwardSign * 0.048f);

            Transform B(string name) => FindChildRecursive(creature.transform, name);

            Transform jawBone = B("Jaw");
            if (jawBone == null) throw new InvalidOperationException("Jaw deform bone missing in rigged prototype.");
            float jawOpenSign = DetermineJawOpenSign(jawBone, creature);

            // Pure world-space rotations around creature anatomical axes:
            //   creature.transform.right (+X): +deg swings -Z (snout/front) UP & -Y (limbs) FORWARD; +deg swings +Z (tail) DOWN
            void RotX(string boneName, float deg)
            {
                Transform b = B(boneName);
                if (b != null) b.Rotate(creature.transform.right, deg, Space.World);
            }
            void RotUp(string boneName, float deg)
            {
                Transform b = B(boneName);
                if (b != null) b.Rotate(creature.transform.up, deg, Space.World);
            }
            void RotFwd(string boneName, float deg)
            {
                Transform b = B(boneName);
                if (b != null) b.Rotate(creature.transform.forward, deg, Space.World);
            }

            GameObject scaleRef = FindSceneObjectIncludingInactive("ScaleReference_Group");
            if (scaleRef != null) scaleRef.SetActive(false);

            var camGo = new GameObject("Temp0745AVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.095f, 0.105f, 1f);

            GameObject skeletonOverlay = null;
            var savedMats = new Dictionary<Renderer, Material[]>();
            var tempMaterialsToDestroy = new List<Material>();
            var renderedFiles = new List<string>();

            foreach (SkinnedMeshRenderer smr in creature.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.forceMatrixRecalculationPerRender = true;
            }

            try
            {
                // 1. Neutral rigged creature
                RestoreRest();
                cam.fieldOfView = 33f;
                renderedFiles.Add(RenderLook(cam, outDir, new Vector3(1.38f, 0.60f, snoutZ + forwardSign * 0.65f), fullCenter + new Vector3(0f, 0.03f, -forwardSign * 0.05f), "01_unity_neutral_rigged.png"));

                // 2. Front paw flexion (lift left forelimb well off ground + flex elbow/wrist + curl all 5 digits & claws)
                RestoreRest();
                RotX("Scapula_L", 16f);
                RotX("UpperArm_L", 42f);
                RotX("Forearm_L", -12f);
                RotX("Wrist_L", -34f);
                RotX("ForePalm_L", -20f);
                for (int d = 1; d <= 5; d++)
                {
                    RotX($"ForeDigit0{d}_Prox_L", -28f - d * 2f);
                    RotX($"ForeDigit0{d}_Mid_L", -40f);
                    RotX($"ForeDigit0{d}_Dist_L", -30f);
                }
                Transform flWrist = B("Wrist_L");
                Vector3 flTarget = flWrist != null ? flWrist.position + new Vector3(0.0f, -0.02f, forwardSign * 0.03f) : forepawFocus;
                cam.fieldOfView = 24f;
                renderedFiles.Add(RenderLook(cam, outDir, flTarget + new Vector3(-0.34f, 0.08f, forwardSign * 0.24f), flTarget, "02_unity_front_paw_flexion.png"));

                // 3. Hind paw flexion (lift & flex right hindlimb cleanly above floor, unobstructed view of curled hind digits & claws)
                RestoreRest();
                RotX("Hip_R", 14f);
                RotX("Thigh_R", 46f);
                RotX("Shin_R", -50f);
                RotX("Hock_R", 32f);
                RotX("HindFoot_R", -26f);
                for (int d = 1; d <= 5; d++)
                {
                    RotX($"HindDigit0{d}_Prox_R", -24f);
                    RotX($"HindDigit0{d}_Mid_R", -38f);
                    RotX($"HindDigit0{d}_Dist_R", -28f);
                }
                Transform hrFoot = B("HindFoot_R");
                float sideX = hrFoot != null && hrFoot.position.x >= 0f ? 1f : -1f;
                Vector3 hrTarget = hrFoot != null ? hrFoot.position + new Vector3(0.0f, -0.015f, 0.0f) : hindFocus;
                cam.fieldOfView = 24f;
                renderedFiles.Add(RenderLook(cam, outDir, hrTarget + new Vector3(sideX * 0.44f, 0.12f, -0.18f), hrTarget, "03_unity_hind_paw_flexion.png"));

                // 4. Compact crouch (pelvis lowered in WORLD Y + deeply flexed fore/hind joints + tail held low)
                RestoreRest();
                Transform pelvis = B("Pelvis");
                if (pelvis != null) pelvis.position += new Vector3(0f, -0.048f, 0f);
                RotX("Spine_01", 5f);
                RotX("Spine_02", 5f);
                RotX("Neck_01", -10f);
                RotX("Head", 6f);
                foreach (string s in new[] { "L", "R" })
                {
                    RotX($"UpperArm_{s}", -18f);
                    RotX($"Forearm_{s}", 38f);
                    RotX($"Wrist_{s}", -20f);
                    RotX($"Thigh_{s}", 24f);
                    RotX($"Shin_{s}", -38f);
                    RotX($"Hock_{s}", 24f);
                    RotX($"HindFoot_{s}", -12f);
                }
                for (int ti = 1; ti <= 11; ti++) RotX($"Tail_{ti:D2}", -3.0f);
                cam.fieldOfView = 32f;
                renderedFiles.Add(RenderLook(cam, outDir, new Vector3(1.22f, 0.34f, snoutZ + forwardSign * 0.42f), new Vector3(0f, 0.12f, snoutZ - forwardSign * 0.35f), "04_unity_compact_crouch.png"));

                // 5. Climbing test pose (raised forequarters, asymmetric paw reach/grip)
                RestoreRest();
                if (pelvis != null) pelvis.position += new Vector3(0f, 0.015f, 0f);
                RotX("Pelvis", 12f);
                RotX("Spine_01", 10f);
                RotX("Spine_02", 12f);
                RotX("Spine_03", 10f);
                RotX("Neck_01", 8f);
                RotX("Head", -20f);
                RotX("Scapula_L", 18f);
                RotX("UpperArm_L", 36f);
                RotX("Forearm_L", -22f);
                RotX("Wrist_L", 20f);
                RotX("Scapula_R", 8f);
                RotX("UpperArm_R", 20f);
                RotX("Forearm_R", -14f);
                RotX("Wrist_R", 12f);
                RotX("Thigh_L", 12f);
                RotX("Shin_L", -22f);
                RotX("Thigh_R", -8f);
                RotX("Shin_R", -10f);
                cam.fieldOfView = 34f;
                renderedFiles.Add(RenderLook(cam, outDir, new Vector3(1.18f, 0.56f, snoutZ + forwardSign * 0.55f), new Vector3(0f, 0.22f, snoutZ - forwardSign * 0.25f), "05_unity_climbing_pose.png"));

                // 6. Curved tail (smooth 11-bone lateral + UPWARD 3D S-curve, verifying zero frustum culling!)
                RestoreRest();
                Transform t11 = B("Tail_11");
                Vector3 t11Before = t11 != null ? t11.position : Vector3.zero;
                for (int ti = 1; ti <= 11; ti++)
                {
                    Transform tb = B($"Tail_{ti:D2}");
                    if (tb == null) continue;
                    tb.Rotate(creature.transform.right, -6.5f, Space.World);
                    float phase = (ti - 1) / 10f;
                    tb.Rotate(creature.transform.up, 7.5f - 10.0f * Mathf.Sin(phase * Mathf.PI), Space.World);
                }
                if (t11 != null && t11.position.y < t11Before.y)
                {
                    RestoreRest();
                    for (int ti = 1; ti <= 11; ti++)
                    {
                        Transform tb = B($"Tail_{ti:D2}");
                        if (tb == null) continue;
                        tb.Rotate(creature.transform.right, +6.5f, Space.World);
                        float phase = (ti - 1) / 10f;
                        tb.Rotate(creature.transform.up, 7.5f - 10.0f * Mathf.Sin(phase * Mathf.PI), Space.World);
                    }
                }
                Debug.Log($"[RemanenciaCreatureModelLabBuilder] Shot6 Tail_11 before={t11Before:F4}, after={(t11 != null ? t11.position : Vector3.zero):F4}");
                cam.fieldOfView = 36f;
                renderedFiles.Add(RenderLook(cam, outDir, new Vector3(1.55f, 0.72f, tailZ - forwardSign * 0.10f), new Vector3(0.05f, 0.28f, Mathf.Lerp(snoutZ, tailZ, 0.56f)), "06_unity_curved_tail.png"));

                // 7. Head movement (turned laterally + elevated without muzzle distortion)
                RestoreRest();
                RotUp("Neck_01", 18f);
                RotUp("Neck_02", 20f);
                RotUp("Head", 14f);
                RotX("Neck_01", 10f);
                RotX("Neck_02", 10f);
                RotX("Head", 8f);
                RotFwd("Head", 10f);
                cam.fieldOfView = 28f;
                renderedFiles.Add(RenderLook(cam, outDir, headFocus + new Vector3(0.45f, 0.20f, forwardSign * 0.42f), headFocus + new Vector3(-0.04f, 0.04f, 0f), "07_unity_head_movement.png"));

                // 8. Open jaw (~32 deg via Jaw bone around posterior TMJ hinge)
                RestoreRest();
                RotX("Jaw", jawOpenSign * 32f);
                cam.fieldOfView = 24f;
                renderedFiles.Add(RenderLook(cam, outDir, new Vector3(0.22f, 0.24f, snoutZ + forwardSign * 0.22f), mouthTarget + new Vector3(0f, -0.004f, 0f), "08_unity_open_jaw.png"));

                // 9. Full skeleton hierarchy & bone-layout inspection view
                RestoreRest();
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material ghostMat = new Material(urpLit);
                tempMaterialsToDestroy.Add(ghostMat);
                ghostMat.SetFloat("_Surface", 1f);
                ghostMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                ghostMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                ghostMat.SetFloat("_ZWrite", 0f);
                ghostMat.SetColor("_BaseColor", new Color(0.75f, 0.72f, 0.70f, 0.24f));
                ghostMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                ghostMat.renderQueue = 3000;

                foreach (Renderer ren in creature.GetComponentsInChildren<Renderer>(true))
                {
                    savedMats[ren] = ren.sharedMaterials;
                    ren.sharedMaterials = new[] { ghostMat };
                    ren.shadowCastingMode = ShadowCastingMode.Off;
                }

                skeletonOverlay = BuildSkeletonVisualizer(creature.transform, tempMaterialsToDestroy);
                cam.fieldOfView = 33f;
                renderedFiles.Add(RenderLook(cam, outDir, new Vector3(1.32f, 0.64f, snoutZ + forwardSign * 0.56f), fullCenter + new Vector3(0f, 0.04f, -forwardSign * 0.04f), "09_unity_skeleton_hierarchy.png"));

                // Build crisp 3x3 Unity Contact Sheet (1920x1200)
                Assemble3x3ContactSheet(renderedFiles.ToArray(), Path.Combine(outDir, "contact_sheet_unity_0745a.png"));
                Debug.Log($"[RemanenciaCreatureModelLabBuilder] 07.45A captured {renderedFiles.Count} Unity renders + contact sheet in '{outDir}'.");
            }
            finally
            {
                if (skeletonOverlay != null) UnityEngine.Object.DestroyImmediate(skeletonOverlay);
                foreach (var kv in savedMats)
                {
                    if (kv.Key != null)
                    {
                        kv.Key.sharedMaterials = kv.Value;
                        kv.Key.shadowCastingMode = ShadowCastingMode.On;
                    }
                }
                foreach (Material tm in tempMaterialsToDestroy)
                {
                    if (tm != null) UnityEngine.Object.DestroyImmediate(tm);
                }
                RestoreRest();
                if (scaleRef != null) scaleRef.SetActive(false);
                UnityEngine.Object.DestroyImmediate(camGo);
                EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            }
        }

        private static GameObject BuildSkeletonVisualizer(Transform creatureRoot, List<Material> tempMats)
        {
            var root = new GameObject("Temp0745ASkeletonOverlay");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");

            Material MakeUnlit(Color col)
            {
                var m = new Material(unlit);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Color")) m.SetColor("_Color", col);
                tempMats.Add(m);
                return m;
            }

            Material matAxial = MakeUnlit(new Color(1.0f, 0.25f, 0.45f, 1f));
            Material matLimb = MakeUnlit(new Color(0.15f, 0.85f, 1.0f, 1f));
            Material matDigit = MakeUnlit(new Color(0.35f, 1.0f, 0.40f, 1f));
            Material matLink = MakeUnlit(new Color(1.0f, 0.88f, 0.18f, 1f));

            Transform rigRoot = FindChildRecursive(creatureRoot, "Root");
            if (rigRoot == null) return root;

            var joints = rigRoot.GetComponentsInChildren<Transform>(true);
            foreach (Transform j in joints)
            {
                bool isDigit = j.name.IndexOf("Digit", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isAxial = j.name == "Root" || j.name == "Pelvis" || j.name.StartsWith("Spine_") ||
                               j.name.StartsWith("Neck_") || j.name == "Head" || j.name == "Jaw" ||
                               j.name.StartsWith("Tail_") || j.name.StartsWith("Eye_") || j.name.StartsWith("Tongue_");

                var sp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sp.transform.SetParent(root.transform, false);
                sp.transform.position = j.position;
                float s = isDigit ? 0.0055f : (j.name.StartsWith("Tail_") ? 0.008f : 0.012f);
                sp.transform.localScale = new Vector3(s, s, s);
                var spMr = sp.GetComponent<MeshRenderer>();
                spMr.sharedMaterial = isDigit ? matDigit : (isAxial ? matAxial : matLimb);
                spMr.shadowCastingMode = ShadowCastingMode.Off;
                UnityEngine.Object.DestroyImmediate(sp.GetComponent<Collider>());

                if (j != rigRoot && j.parent != null)
                {
                    Vector3 a = j.parent.position;
                    Vector3 b = j.position;
                    Vector3 d = b - a;
                    float len = d.magnitude;
                    if (len > 1e-4f)
                    {
                        var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        rod.transform.SetParent(root.transform, false);
                        rod.transform.position = (a + b) * 0.5f;
                        rod.transform.up = d / len;
                        float r = isDigit ? 0.0022f : 0.0042f;
                        rod.transform.localScale = new Vector3(r, len * 0.5f, r);
                        var rodMr = rod.GetComponent<MeshRenderer>();
                        rodMr.sharedMaterial = matLink;
                        rodMr.shadowCastingMode = ShadowCastingMode.Off;
                        UnityEngine.Object.DestroyImmediate(rod.GetComponent<Collider>());
                    }
                }
            }

            return root;
        }

        private static void Assemble3x3ContactSheet(string[] pngPaths, string outPath)
        {
            const int tileW = 640;
            const int tileH = 400;
            const int cols = 3;
            const int rows = 3;
            int w = cols * tileW;
            int h = rows * tileH;

            var sheet = new Texture2D(w, h, TextureFormat.RGB24, false);
            var bg = new Color32[w * h];
            for (int i = 0; i < bg.Length; i++) bg[i] = new Color32(18, 19, 22, 255);
            sheet.SetPixels32(bg);

            for (int idx = 0; idx < Mathf.Min(9, pngPaths.Length); idx++)
            {
                if (!File.Exists(pngPaths[idx])) continue;
                var src = new Texture2D(2, 2, TextureFormat.RGB24, false);
                src.LoadImage(File.ReadAllBytes(pngPaths[idx]));

                var rt = RenderTexture.GetTemporary(tileW, tileH, 0, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var scaled = new Texture2D(tileW, tileH, TextureFormat.RGB24, false);
                scaled.ReadPixels(new Rect(0, 0, tileW, tileH), 0, 0);
                scaled.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);

                int r = idx / cols;
                int c = idx % cols;
                int x0 = c * tileW;
                int y0 = (rows - 1 - r) * tileH;
                sheet.SetPixels(x0, y0, tileW, tileH, scaled.GetPixels());

                UnityEngine.Object.DestroyImmediate(src);
                UnityEngine.Object.DestroyImmediate(scaled);
            }

            sheet.Apply();
            File.WriteAllBytes(outPath, sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheet);
        }

        private static Bounds TransformWorldBoundsToLocal(Bounds worldBounds, Transform targetSpace)
        {
            Vector3 c = worldBounds.center;
            Vector3 e = worldBounds.extents;
            Bounds local = new Bounds();
            bool init = false;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 wp = c + new Vector3(sx * e.x, sy * e.y, sz * e.z);
                Vector3 lp = targetSpace.InverseTransformPoint(wp);
                if (!init)
                {
                    local = new Bounds(lp, Vector3.zero);
                    init = true;
                }
                else
                {
                    local.Encapsulate(lp);
                }
            }
            return local;
        }

        private static float DetermineJawOpenSign(Transform jawBone, GameObject creatureRoot)
        {
            Quaternion orig = jawBone.localRotation;
            Transform lowerTeethTr = FindChildRecursive(creatureRoot.transform, "Remanencia_BaseCreature_LowerTeeth");
            SkinnedMeshRenderer teethSmr = lowerTeethTr != null ? lowerTeethTr.GetComponent<SkinnedMeshRenderer>() : null;

            float MeasureTeethY()
            {
                if (teethSmr == null) return jawBone.position.y;
                Mesh tmp = new Mesh();
                try
                {
                    teethSmr.BakeMesh(tmp);
                    Vector3[] verts = tmp.vertices;
                    if (verts.Length == 0) return jawBone.position.y;
                    float sumY = 0f;
                    foreach (Vector3 v in verts) sumY += lowerTeethTr.TransformPoint(v).y;
                    return sumY / verts.Length;
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tmp);
                }
            }

            float closedY = MeasureTeethY();
            jawBone.localRotation = orig;
            jawBone.Rotate(creatureRoot.transform.right, 30f, Space.World);
            float yPos = MeasureTeethY();
            jawBone.localRotation = orig;
            jawBone.Rotate(creatureRoot.transform.right, -30f, Space.World);
            float yNeg = MeasureTeethY();
            jawBone.localRotation = orig;

            float sign = yPos < yNeg ? 1f : -1f;
            Debug.Log($"[RemanenciaCreatureModelLabBuilder] Determined Jaw bone open sign={sign} (closedTeethY={closedY:F4}, +30Y={yPos:F4}, -30Y={yNeg:F4})");
            return sign;
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static (float snoutZ, float tailZ, Vector3 head, Vector3 forepaw, Vector3 hindlimb, Vector3 tail)
            AnalyzeCreatureLandmarks(GameObject creature, Bounds cb)
        {
            float zMin = cb.min.z;
            float zMax = cb.max.z;

            float spreadNearMin = 0f, spreadNearMax = 0f;
            void ScanVerts(Vector3[] verts, Transform t)
            {
                foreach (Vector3 lv in verts)
                {
                    Vector3 w = t.TransformPoint(lv);
                    if (Mathf.Abs(w.z - zMin) < 0.15f) spreadNearMin = Mathf.Max(spreadNearMin, Mathf.Abs(w.x));
                    if (Mathf.Abs(w.z - zMax) < 0.15f) spreadNearMax = Mathf.Max(spreadNearMax, Mathf.Abs(w.x));
                }
            }

            foreach (MeshFilter mf in creature.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null) ScanVerts(mf.sharedMesh.vertices, mf.transform);
            }
            foreach (SkinnedMeshRenderer smr in creature.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh tmp = new Mesh();
                try
                {
                    smr.BakeMesh(tmp);
                    ScanVerts(tmp.vertices, smr.transform);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tmp);
                }
            }

            bool facingPosZ = spreadNearMax >= spreadNearMin;
            float snoutZ = facingPosZ ? zMax : zMin;
            float tailZ = facingPosZ ? zMin : zMax;
            float s = facingPosZ ? 1f : -1f;

            Vector3 head = new Vector3(0f, 0.255f, snoutZ - s * 0.085f);
            Vector3 forepaw = new Vector3(0.092f, 0.024f, snoutZ - s * 0.255f);
            Vector3 hindlimb = new Vector3(0.095f, 0.115f, snoutZ - s * 0.605f);
            Vector3 tail = new Vector3(0f, 0.085f, Mathf.Lerp(snoutZ - s * 0.70f, tailZ, 0.50f));
            return (snoutZ, tailZ, head, forepaw, hindlimb, tail);
        }

        public static Bounds ComputeCombinedBounds(GameObject root)
        {
            Bounds b = new Bounds();
            bool initialized = false;

            foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!initialized) { b = mr.bounds; initialized = true; }
                else b.Encapsulate(mr.bounds);
            }

            foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh tmp = new Mesh();
                try
                {
                    smr.BakeMesh(tmp);
                    Transform t = smr.transform;
                    foreach (Vector3 lv in tmp.vertices)
                    {
                        Vector3 wp = t.TransformPoint(lv);
                        if (!initialized) { b = new Bounds(wp, Vector3.zero); initialized = true; }
                        else b.Encapsulate(wp);
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tmp);
                }
            }

            return b;
        }

        private static string RenderLook(Camera cam, string dir, Vector3 pos, Vector3 target, string fileName)
        {
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((target - pos).normalized, Vector3.up);
            var rt = new RenderTexture(1600, 1000, 24, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            cam.targetTexture = rt;
            RenderTexture.active = rt;
            cam.Render();
            var tex = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = prev;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            string fullPath = Path.Combine(dir, fileName);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            return fullPath;
        }

        private static GameObject FindSceneObjectIncludingInactive(string name)
        {
            foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t.name == name && t.gameObject.scene.IsValid()) return t.gameObject;
            }
            return null;
        }

        private static void Capture0745BAnimationValidationVisualsInOpenScene(Scene labScene)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string outDir = Path.Combine(projectRoot, "unity-client", "scratch", "creature_0745b_verify", "unity_anims");
            Directory.CreateDirectory(outDir);

            var clips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(AnimationsFbxAssetPath))
            {
                if (sub is AnimationClip c && !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    clips[c.name] = c;
                }
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabAssetPath);
            if (prefab == null) throw new InvalidOperationException("Prototype prefab missing.");

            GameObject sceneExisting = FindSceneObjectIncludingInactive("Remanencia_BaseCreature_Prototype");
            bool sceneWasActive = sceneExisting != null && sceneExisting.activeSelf;
            if (sceneExisting != null) sceneExisting.SetActive(false);

            GameObject scaleRef = FindSceneObjectIncludingInactive("ScaleReference_Group");
            bool scaleWasActive = scaleRef != null && scaleRef.activeSelf;
            if (scaleRef != null) scaleRef.SetActive(false);

            // Temporary non-saved preview instance strictly for Editor camera capture
            GameObject preview = UnityEngine.Object.Instantiate(prefab);
            preview.name = "Temp0745BPreviewInstance";
            preview.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (SkinnedMeshRenderer smr in preview.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.forceMatrixRecalculationPerRender = true;
            }

            var camGo = new GameObject("Temp0745BVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 33f;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.095f, 0.105f, 1f);

            GameObject climbWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            climbWall.name = "Temp0745BClimbWall";
            climbWall.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LabBackdropMatPath);
            climbWall.SetActive(false);

            try
            {
                string RenderSample(string clipName, float normT, Vector3 camPos, Vector3 camTarget, string fileName, bool showWall = false)
                {
                    AnimationClip clip = clips[clipName];
                    preview.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    clip.SampleAnimation(preview, Mathf.Clamp01(normT) * clip.length);

                    if (showWall)
                    {
                        Transform flWrist = FindChildRecursive(preview.transform, "Wrist_L");
                        float signZ = (flWrist != null && flWrist.position.z < 0f) ? -1f : 1f;
                        float wallFaceZ = (flWrist != null ? flWrist.position.z : signZ * 0.15f) + signZ * 0.028f;
                        climbWall.transform.localScale = new Vector3(1.2f, 1.1f, 0.05f);
                        climbWall.transform.position = new Vector3(0f, 0.55f, wallFaceZ + signZ * 0.025f);
                        climbWall.SetActive(true);
                    }
                    else
                    {
                        climbWall.SetActive(false);
                    }

                    return RenderLook(cam, outDir, camPos, camTarget, fileName);
                }

                // Determine creature facing direction at neutral idle for camera framing
                clips["RC_Idle_Rest_Loop"].SampleAnimation(preview, 0f);
                Transform headRest = FindChildRecursive(preview.transform, "Head");
                float fwdZ = (headRest != null && headRest.position.z < 0f) ? -1f : 1f;
                Vector3 center = new Vector3(0f, 0.16f, fwdZ * -0.10f);

                // Sheet 1: Idle, Alert, Turns & Startle (9 shots)
                var sheet1 = new List<string>
                {
                    RenderSample("RC_Idle_Rest_Loop", 0.25f, new Vector3(1.28f, 0.48f, fwdZ * 0.65f), center, "01_idle_rest.png"),
                    RenderSample("RC_Idle_Alert_Loop", 0.25f, new Vector3(0.85f, 0.40f, fwdZ * 0.72f), center + new Vector3(0f, 0.05f, fwdZ * 0.22f), "02_idle_alert_left.png"),
                    RenderSample("RC_Idle_Alert_Loop", 0.75f, new Vector3(-0.85f, 0.40f, fwdZ * 0.72f), center + new Vector3(0f, 0.05f, fwdZ * 0.22f), "03_idle_alert_right.png"),
                    RenderSample("RC_Turn_Left_90", 0.35f, new Vector3(1.25f, 0.66f, fwdZ * 0.70f), center, "04_turn_left_mid.png"),
                    RenderSample("RC_Turn_Left_90", 1.00f, new Vector3(1.25f, 0.66f, fwdZ * 0.70f), center, "05_turn_left_end.png"),
                    RenderSample("RC_Turn_Right_90", 0.45f, new Vector3(-1.25f, 0.66f, fwdZ * 0.70f), center, "06_turn_right_mid.png"),
                    RenderSample("RC_Turn_Right_90", 1.00f, new Vector3(-1.25f, 0.66f, fwdZ * 0.70f), center, "07_turn_right_end.png"),
                    RenderSample("RC_Startle_Recoil", 0.20f, new Vector3(1.05f, 0.42f, fwdZ * 0.62f), center + new Vector3(0f, 0.02f, fwdZ * 0.08f), "08_startle_peak.png"),
                    RenderSample("RC_Startle_Recoil", 1.00f, new Vector3(1.05f, 0.42f, fwdZ * 0.62f), center + new Vector3(0f, 0.02f, fwdZ * 0.08f), "09_startle_recover.png"),
                };
                Assemble3x3ContactSheet(sheet1.ToArray(), Path.Combine(outDir, "contact_sheet_0745b_idle_alert_turn_startle.png"));

                // Sheet 2: Walk (5 views) & Creep (4 views)
                var sheet2 = new List<string>
                {
                    RenderSample("RC_Walk_Loop", 0.00f, new Vector3(1.22f, 0.26f, fwdZ * 0.05f), center, "10_walk_00.png"),
                    RenderSample("RC_Walk_Loop", 0.25f, new Vector3(1.22f, 0.26f, fwdZ * 0.05f), center, "11_walk_25.png"),
                    RenderSample("RC_Walk_Loop", 0.50f, new Vector3(1.22f, 0.26f, fwdZ * 0.05f), center, "12_walk_50.png"),
                    RenderSample("RC_Walk_Loop", 0.75f, new Vector3(1.22f, 0.26f, fwdZ * 0.05f), center, "13_walk_75.png"),
                    RenderSample("RC_Walk_Loop", 0.40f, new Vector3(0.90f, 0.42f, fwdZ * 0.72f), center + new Vector3(0f, 0f, fwdZ * 0.05f), "14_walk_3q.png"),
                    RenderSample("RC_Creep_Loop", 0.00f, new Vector3(1.18f, 0.24f, fwdZ * 0.15f), center + new Vector3(0f, -0.02f, 0f), "15_creep_00.png"),
                    RenderSample("RC_Creep_Loop", 0.35f, new Vector3(1.18f, 0.24f, fwdZ * 0.15f), center + new Vector3(0f, -0.02f, 0f), "16_creep_35.png"),
                    RenderSample("RC_Creep_Loop", 0.70f, new Vector3(0.86f, 0.36f, fwdZ * 0.68f), center + new Vector3(0f, -0.02f, fwdZ * 0.05f), "17_creep_3q.png"),
                    RenderSample("RC_Creep_Loop", 0.20f, new Vector3(0.55f, 0.20f, fwdZ * 0.55f), new Vector3(0f, 0.07f, fwdZ * 0.16f), "18_creep_closeup.png"),
                };
                Assemble3x3ContactSheet(sheet2.ToArray(), Path.Combine(outDir, "contact_sheet_0745b_walk_creep.png"));

                // Sheet 3: Run (4 shots) & Climb (5 shots with dev vertical reference wall)
                var sheet3 = new List<string>
                {
                    RenderSample("RC_Run_Loop", 0.00f, new Vector3(1.25f, 0.32f, fwdZ * 0.05f), center, "19_run_00_gather.png"),
                    RenderSample("RC_Run_Loop", 0.25f, new Vector3(1.25f, 0.32f, fwdZ * 0.05f), center, "20_run_25_push.png"),
                    RenderSample("RC_Run_Loop", 0.50f, new Vector3(1.25f, 0.32f, fwdZ * 0.05f), center, "21_run_50_extend.png"),
                    RenderSample("RC_Run_Loop", 0.75f, new Vector3(1.05f, 0.42f, fwdZ * 0.65f), center, "22_run_75_3q.png"),
                    RenderSample("RC_Climb_Up_Loop", 0.00f, new Vector3(1.22f, 0.45f, fwdZ * -0.45f), new Vector3(0f, 0.36f, fwdZ * 0.02f), "23_climb_00.png", showWall: true),
                    RenderSample("RC_Climb_Up_Loop", 0.25f, new Vector3(1.22f, 0.45f, fwdZ * -0.45f), new Vector3(0f, 0.36f, fwdZ * 0.02f), "24_climb_25.png", showWall: true),
                    RenderSample("RC_Climb_Up_Loop", 0.50f, new Vector3(1.22f, 0.45f, fwdZ * -0.45f), new Vector3(0f, 0.36f, fwdZ * 0.02f), "25_climb_50.png", showWall: true),
                    RenderSample("RC_Climb_Up_Loop", 0.75f, new Vector3(-1.18f, 0.52f, fwdZ * -0.48f), new Vector3(0f, 0.38f, fwdZ * 0.02f), "26_climb_75_opp.png", showWall: true),
                    RenderSample("RC_Climb_Up_Loop", 0.35f, new Vector3(0.55f, 0.62f, fwdZ * -0.30f), new Vector3(0.08f, 0.54f, fwdZ * 0.14f), "27_climb_grip_closeup.png", showWall: true),
                };
                Assemble3x3ContactSheet(sheet3.ToArray(), Path.Combine(outDir, "contact_sheet_0745b_run_climb.png"));

                Debug.Log($"[RemanenciaCreatureModelLabBuilder] 07.45B captures complete in '{outDir}'.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(preview);
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(climbWall);
                if (sceneExisting != null) sceneExisting.SetActive(sceneWasActive);
                if (scaleRef != null) scaleRef.SetActive(scaleWasActive);
                AssetDatabase.Refresh();
            }
        }

        private static void Capture0746AVariantComparisonVisualsInOpenScene(
            Scene labScene,
            GameObject basePrefab,
            GameObject malePrefab,
            GameObject femalePrefab)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string outDir = Path.Combine(projectRoot, "unity-client", "scratch", "creature_0746a_verify", "unity_variants");
            Directory.CreateDirectory(outDir);

            GameObject baseGo = FindSceneObjectIncludingInactive("Remanencia_BaseCreature_Prototype");
            GameObject maleGo = FindSceneObjectIncludingInactive("Remanencia_MaleCreature");
            GameObject femaleGo = FindSceneObjectIncludingInactive("Remanencia_FemaleCreature");
            GameObject scaleRef = FindSceneObjectIncludingInactive("ScaleReference_Group");

            foreach (GameObject go in new[] { baseGo, maleGo, femaleGo })
            {
                if (go == null) continue;
                foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.forceMatrixRecalculationPerRender = true;
                }
            }

            var camGo = new GameObject("Temp0746AVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 33f;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.095f, 0.105f, 1f);

            Transform headRest = baseGo != null ? FindChildRecursive(baseGo.transform, "Head") : null;
            float fwdZ = (headRest != null && headRest.position.z < 0f) ? -1f : 1f;
            Vector3 trioCenter = new Vector3(0f, 0.16f, fwdZ * -0.18f);
            Vector3 frontMid = new Vector3(0f, 0.16f, fwdZ * 0.10f);

            var sheet1 = new List<string>();
            GameObject pairMale = null;
            GameObject pairFemale = null;
            GameObject climbWall = null;

            try
            {
                // 1-5: Trio comparison shots (with ScaleReference_Group hidden for clean silhouettes)
                if (scaleRef != null) scaleRef.SetActive(false);

                cam.fieldOfView = 32f;
                sheet1.Add(RenderLook(cam, outDir, new Vector3(0f, 0.28f, fwdZ * 1.48f), frontMid, "01_trio_front.png"));

                // Stagger Z slightly on side shot so Male, Base, and Female silhouettes can be compared side-by-side
                if (maleGo != null) maleGo.transform.position = new Vector3(-0.56f, 0f, fwdZ * 0.18f);
                if (femaleGo != null) femaleGo.transform.position = new Vector3(0.56f, 0f, fwdZ * -0.18f);
                sheet1.Add(RenderLook(cam, outDir, new Vector3(1.85f, 0.34f, fwdZ * -0.15f), trioCenter, "02_trio_side.png"));
                if (maleGo != null) maleGo.transform.position = new Vector3(-0.56f, 0f, 0f);
                if (femaleGo != null) femaleGo.transform.position = new Vector3(0.56f, 0f, 0f);

                sheet1.Add(RenderLook(cam, outDir, new Vector3(1.38f, 0.56f, fwdZ * 1.45f), trioCenter, "03_trio_3q_front.png"));
                sheet1.Add(RenderLook(cam, outDir, new Vector3(-1.38f, 0.58f, fwdZ * -1.45f), trioCenter, "04_trio_3q_rear.png"));
                sheet1.Add(RenderLook(cam, outDir, new Vector3(0f, 2.05f, fwdZ * -0.32f), trioCenter + new Vector3(0f, 0f, fwdZ * -0.04f), "05_trio_top_silhouette.png"));

                // 6: Trio + Human 1.70m ScaleReference_Group
                if (scaleRef != null) scaleRef.SetActive(true);
                cam.fieldOfView = 36f;
                sheet1.Add(RenderLook(cam, outDir, new Vector3(2.35f, 1.05f, fwdZ * 1.95f), new Vector3(0.15f, 0.65f, fwdZ * -0.15f), "06_trio_human_scale.png"));
                if (scaleRef != null) scaleRef.SetActive(false);

                // 7-8: Male solo & Female solo three-quarter closeups from identical framing
                cam.fieldOfView = 30f;
                if (baseGo != null) baseGo.SetActive(false);
                if (femaleGo != null) femaleGo.SetActive(false);
                if (maleGo != null)
                {
                    sheet1.Add(RenderLook(cam, outDir, new Vector3(-0.56f + 0.92f, 0.42f, fwdZ * 0.72f), new Vector3(-0.56f, 0.16f, fwdZ * 0.04f), "07_male_solo_3q.png"));
                    maleGo.SetActive(false);
                }
                if (femaleGo != null)
                {
                    femaleGo.SetActive(true);
                    sheet1.Add(RenderLook(cam, outDir, new Vector3(0.56f + 0.92f, 0.42f, fwdZ * 0.72f), new Vector3(0.56f, 0.16f, fwdZ * 0.04f), "08_female_solo_3q.png"));
                }

                // 9: Head + Thorax Male vs Female direct side-by-side pair
                if (maleGo != null) maleGo.SetActive(true);
                if (maleGo != null) maleGo.transform.position = new Vector3(-0.24f, 0f, 0f);
                if (femaleGo != null) femaleGo.transform.position = new Vector3(0.24f, 0f, 0f);
                cam.fieldOfView = 26f;
                sheet1.Add(RenderLook(cam, outDir, new Vector3(0.55f, 0.44f, fwdZ * 0.88f), new Vector3(0f, 0.18f, fwdZ * 0.14f), "09_male_female_closeup.png"));

                Assemble3x3ContactSheet(sheet1.ToArray(), Path.Combine(outDir, "contact_sheet_0746a_trio_comparison.png"));

                // Restore scene instance states before Sheet 2 shared-animation captures
                if (maleGo != null) { maleGo.SetActive(false); maleGo.transform.position = new Vector3(-0.56f, 0f, 0f); }
                if (femaleGo != null) { femaleGo.SetActive(false); femaleGo.transform.position = new Vector3(0.56f, 0f, 0f); }

                // Sheet 2: Sample shared RC_* animations on BOTH Male (left) & Female (right) simultaneously
                var clips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
                foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(AnimationsFbxAssetPath))
                {
                    if (sub is AnimationClip c && !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                    {
                        clips[c.name] = c;
                    }
                }

                pairMale = UnityEngine.Object.Instantiate(malePrefab);
                pairFemale = UnityEngine.Object.Instantiate(femalePrefab);
                foreach (GameObject g in new[] { pairMale, pairFemale })
                {
                    foreach (SkinnedMeshRenderer smr in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        smr.forceMatrixRecalculationPerRender = true;
                    }
                }

                climbWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                climbWall.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LabBackdropMatPath);
                climbWall.SetActive(false);

                string RenderPairAnim(string clipName, float normT, Vector3 camPos, Vector3 camTarget, string fileName, bool wall = false)
                {
                    AnimationClip clip = clips[clipName];
                    pairMale.transform.SetPositionAndRotation(new Vector3(-0.34f, 0f, 0f), Quaternion.identity);
                    pairFemale.transform.SetPositionAndRotation(new Vector3(0.34f, 0f, 0f), Quaternion.identity);
                    float st = Mathf.Clamp01(normT) * clip.length;
                    clip.SampleAnimation(pairMale, st);
                    clip.SampleAnimation(pairFemale, st);

                    if (wall)
                    {
                        Transform flW = FindChildRecursive(pairMale.transform, "Wrist_L");
                        float sz = (flW != null && flW.position.z < 0f) ? -1f : 1f;
                        float faceZ = (flW != null ? flW.position.z : sz * 0.15f) + sz * 0.028f;
                        climbWall.transform.localScale = new Vector3(1.6f, 1.1f, 0.05f);
                        climbWall.transform.position = new Vector3(0f, 0.55f, faceZ + sz * 0.025f);
                        climbWall.SetActive(true);
                    }
                    else
                    {
                        climbWall.SetActive(false);
                    }
                    return RenderLook(cam, outDir, camPos, camTarget, fileName);
                }

                cam.fieldOfView = 33f;
                var sheet2 = new List<string>
                {
                    RenderPairAnim("RC_Idle_Rest_Loop", 0.25f, new Vector3(0.95f, 0.45f, fwdZ * 1.12f), new Vector3(0f, 0.16f, 0f), "10_pair_idle_rest.png"),
                    RenderPairAnim("RC_Idle_Alert_Loop", 0.25f, new Vector3(0.75f, 0.40f, fwdZ * 1.15f), new Vector3(0f, 0.18f, fwdZ * 0.15f), "11_pair_idle_alert.png"),
                    RenderPairAnim("RC_Walk_Loop", 0.35f, new Vector3(1.18f, 0.32f, fwdZ * 0.90f), new Vector3(0f, 0.16f, 0f), "12_pair_walk.png"),
                    RenderPairAnim("RC_Creep_Loop", 0.50f, new Vector3(1.12f, 0.26f, fwdZ * 0.92f), new Vector3(0f, 0.12f, 0f), "13_pair_creep.png"),
                    RenderPairAnim("RC_Run_Loop", 0.50f, new Vector3(1.22f, 0.34f, fwdZ * 0.95f), new Vector3(0f, 0.16f, 0f), "14_pair_run_extend.png"),
                    RenderPairAnim("RC_Climb_Up_Loop", 0.25f, new Vector3(1.25f, 0.50f, fwdZ * -0.82f), new Vector3(0f, 0.36f, 0f), "15_pair_climb.png", wall: true),
                    RenderPairAnim("RC_Turn_Left_90", 0.60f, new Vector3(1.15f, 0.65f, fwdZ * 1.05f), new Vector3(0f, 0.16f, 0f), "16_pair_turn_left.png"),
                    RenderPairAnim("RC_Turn_Right_90", 0.60f, new Vector3(-1.15f, 0.65f, fwdZ * 1.05f), new Vector3(0f, 0.16f, 0f), "17_pair_turn_right.png"),
                    RenderPairAnim("RC_Startle_Recoil", 0.20f, new Vector3(0.95f, 0.42f, fwdZ * 1.08f), new Vector3(0f, 0.18f, fwdZ * 0.10f), "18_pair_startle.png"),
                };
                Assemble3x3ContactSheet(sheet2.ToArray(), Path.Combine(outDir, "contact_sheet_0746a_shared_anims.png"));

                Debug.Log($"[RemanenciaCreatureModelLabBuilder] 07.46A captures complete in '{outDir}'.");
            }
            finally
            {
                if (pairMale != null) UnityEngine.Object.DestroyImmediate(pairMale);
                if (pairFemale != null) UnityEngine.Object.DestroyImmediate(pairFemale);
                if (climbWall != null) UnityEngine.Object.DestroyImmediate(climbWall);
                UnityEngine.Object.DestroyImmediate(camGo);
                if (baseGo != null) baseGo.SetActive(true);
                if (maleGo != null) { maleGo.SetActive(true); maleGo.transform.position = new Vector3(-0.56f, 0f, 0f); }
                if (femaleGo != null) { femaleGo.SetActive(true); femaleGo.transform.position = new Vector3(0.56f, 0f, 0f); }
                if (scaleRef != null) scaleRef.SetActive(true);
                AssetDatabase.Refresh();
            }
        }

        private static void VerifyLabNotInBuildSettings()
        {
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (string.Equals(s.path, LabScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Isolated dev scene '{LabScenePath}' must NOT be in EditorBuildSettings.scenes.");
                }
            }
        }

        private static void EnsureDir(string assetPath)
        {
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(full));
        }
    }
}
