using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class RemanenciaCreatureVariantTests
    {
        private static readonly (string label, string blendFile, string fbxPath, string prefabPath)[] Variants =
        {
            ("Male", "Remanencia_MaleCreature.blend", RemanenciaCreatureModelLabBuilder.MaleFbxAssetPath, RemanenciaCreatureModelLabBuilder.MalePrefabAssetPath),
            ("Female", "Remanencia_FemaleCreature.blend", RemanenciaCreatureModelLabBuilder.FemaleFbxAssetPath, RemanenciaCreatureModelLabBuilder.FemalePrefabAssetPath),
        };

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

        private static Dictionary<string, Transform> BuildBoneMap(Transform rigRoot)
        {
            var dict = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (Transform t in rigRoot.GetComponentsInChildren<Transform>(true))
            {
                if (string.Equals(t.name, MyVirtualCommunity.Client.Remanencia.RemanenciaFemaleRemnantCarryBehavior.MouthSocketName, StringComparison.Ordinal))
                {
                    continue;
                }
                Assert.IsFalse(dict.ContainsKey(t.name), $"Duplicate bone name '{t.name}'.");
                Assert.IsFalse(t.name.StartsWith("CTRL_", StringComparison.OrdinalIgnoreCase), $"Control '{t.name}' leaked.");
                Assert.IsFalse(t.name.StartsWith("MCH_", StringComparison.OrdinalIgnoreCase), $"Helper '{t.name}' leaked.");
                dict[t.name] = t;
            }
            return dict;
        }

        [Test]
        public void Variants_BlendFbxPrefabImporters_AndCanonical104BoneRestTransformsMatch()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            Avatar baseAvatar = RemanenciaCreatureModelLabBuilder.LoadBaseCreatureAvatar();
            Assert.IsNotNull(baseAvatar, "Canonical base Avatar missing.");

            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.PrefabAssetPath);
            Assert.IsNotNull(basePrefab);
            Transform baseRigRoot = FindChildRecursive(basePrefab.transform, "Root");
            Assert.IsNotNull(baseRigRoot);
            Dictionary<string, Transform> baseBones = BuildBoneMap(baseRigRoot);
            Assert.AreEqual(104, baseBones.Count);

            var baseMeshVerts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (SkinnedMeshRenderer smr in basePrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                baseMeshVerts[smr.sharedMesh.name] = smr.sharedMesh.vertexCount;
            }
            Assert.AreEqual(9, baseMeshVerts.Count);

            var variantBounds = new Dictionary<string, Bounds>();
            foreach (var (label, blendFile, fbxPath, prefabPath) in Variants)
            {
                string blendPath = Path.Combine(projectRoot, "art-source", "remanencia", "fauna", blendFile);
                Assert.IsTrue(File.Exists(blendPath), $"Missing {label} .blend at '{blendPath}'.");
                Assert.Greater(new FileInfo(blendPath).Length, 100_000, $"{label} .blend unexpectedly small.");

                GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                Assert.IsNotNull(fbx, $"Missing {label} FBX at '{fbxPath}'.");

                var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                Assert.IsNotNull(importer);
                Assert.AreEqual(ModelImporterAnimationType.Generic, importer.animationType);
                Assert.AreEqual(ModelImporterAvatarSetup.CopyFromOther, importer.avatarSetup);
                Assert.AreEqual(baseAvatar, importer.sourceAvatar, $"{label} FBX must CopyFromOther base Avatar.");
                Assert.IsFalse(importer.importAnimation, $"{label} FBX must keep importAnimation disabled.");
                Assert.IsFalse(importer.optimizeGameObjects, $"{label} FBX must keep optimizeGameObjects disabled.");
                Assert.AreEqual(ModelImporterSkinWeights.Standard, importer.skinWeights);

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Assert.IsNotNull(prefab, $"Missing {label} prefab at '{prefabPath}'.");
                Animator[] anims = prefab.GetComponentsInChildren<Animator>(true);
                Assert.AreEqual(1, anims.Length, $"{label} prefab must have exactly 1 Animator (07.46B runtime foundation).");
                Assert.IsFalse(anims[0].applyRootMotion, $"{label} Animator must enforce single-authority applyRootMotion=false.");
                Assert.AreEqual(0, prefab.GetComponentsInChildren<Animation>(true).Length);
                Assert.AreEqual(0, prefab.GetComponentsInChildren<Rigidbody>(true).Length);
                Assert.AreEqual(0, prefab.GetComponentsInChildren<NavMeshAgent>(true).Length);
                Assert.IsNotNull(prefab.GetComponent<MyVirtualCommunity.Client.Remanencia.RemanenciaCreatureAnimationDriver>());
                Assert.IsNotNull(prefab.GetComponent<MyVirtualCommunity.Client.Remanencia.RemanenciaCreatureLocomotionMotor>());

                // Skeleton & exact rest transform match
                Transform varRoot = FindChildRecursive(prefab.transform, "Root");
                Assert.IsNotNull(varRoot, $"{label} Root missing.");
                Dictionary<string, Transform> varBones = BuildBoneMap(varRoot);
                Assert.AreEqual(104, varBones.Count, $"{label} deform bone count mismatch.");

                foreach (var kv in baseBones)
                {
                    Assert.IsTrue(varBones.TryGetValue(kv.Key, out Transform vb), $"{label} missing bone '{kv.Key}'.");
                    if (kv.Key != "Root")
                    {
                        Assert.AreEqual(kv.Value.parent.name, vb.parent.name, $"{label} parent mismatch on '{kv.Key}'.");
                    }
                    Assert.Less(Vector3.Distance(kv.Value.localPosition, vb.localPosition), 0.0005f,
                        $"{label} rest localPosition drift on '{kv.Key}'.");
                    Assert.Less(Quaternion.Angle(kv.Value.localRotation, vb.localRotation), 0.1f,
                        $"{label} rest localRotation drift on '{kv.Key}'.");
                }

                // 9 SkinnedMeshRenderers matching topology
                SkinnedMeshRenderer[] smrs = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert.AreEqual(9, smrs.Length, $"{label} expected 9 SkinnedMeshRenderers.");
                foreach (SkinnedMeshRenderer smr in smrs)
                {
                    Mesh m = smr.sharedMesh;
                    Assert.IsNotNull(m);
                    Assert.IsTrue(baseMeshVerts.TryGetValue(m.name, out int baseVCount), $"{label} unexpected mesh '{m.name}'.");
                    Assert.AreEqual(baseVCount, m.vertexCount, $"{label} vertex count changed on '{m.name}'.");
                    Assert.IsNotNull(smr.rootBone);
                    Assert.IsTrue(smr.bones != null && smr.bones.Length > 0);
                }

                variantBounds[label] = RemanenciaCreatureModelLabBuilder.ComputeCombinedBounds(prefab);
            }

            // Confirm Male silhouette is broader/taller than Female while preserving same species scale
            Assert.Greater(variantBounds["Male"].size.x, variantBounds["Female"].size.x + 0.003f,
                "Expected Male overall width noticeably larger than Female.");
            Assert.Greater(variantBounds["Male"].size.y, variantBounds["Female"].size.y + 0.003f,
                "Expected Male overall height noticeably taller than Female.");
        }

        [Test]
        public void Variants_SkinWeights_Claws_AndZeroCrossLimbLeak_AreValid()
        {
            foreach (var (label, _, _, prefabPath) in Variants)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Assert.IsNotNull(prefab);

                var clawDistalSeen = new HashSet<string>(StringComparer.Ordinal);
                foreach (SkinnedMeshRenderer smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Mesh m = smr.sharedMesh;
                    Transform[] bones = smr.bones;
                    BoneWeight[] weights = m.boneWeights;
                    Assert.AreEqual(m.vertexCount, weights.Length, $"{label} '{m.name}' BoneWeight length mismatch.");

                    bool isBody = m.name.EndsWith("_Body", StringComparison.Ordinal);
                    bool isClaws = m.name.EndsWith("_Claws", StringComparison.Ordinal);

                    for (int i = 0; i < weights.Length; i++)
                    {
                        BoneWeight bw = weights[i];
                        float sum = bw.weight0 + bw.weight1 + bw.weight2 + bw.weight3;
                        Assert.AreEqual(1.0f, sum, 0.01f, $"{label} '{m.name}' v{i} unnormalized weights ({sum}).");

                        var infs = new List<(string bname, float w)>(4);
                        if (bw.weight0 > 1e-4f) infs.Add((bones[bw.boneIndex0].name, bw.weight0));
                        if (bw.weight1 > 1e-4f) infs.Add((bones[bw.boneIndex1].name, bw.weight1));
                        if (bw.weight2 > 1e-4f) infs.Add((bones[bw.boneIndex2].name, bw.weight2));
                        if (bw.weight3 > 1e-4f) infs.Add((bones[bw.boneIndex3].name, bw.weight3));

                        Assert.GreaterOrEqual(infs.Count, 1, $"{label} '{m.name}' v{i} has zero influences.");

                        if (isBody)
                        {
                            bool hasFL = false, hasFR = false, hasHL = false, hasHR = false;
                            foreach (var (bn, _) in infs)
                            {
                                if (bn.StartsWith("Fore", StringComparison.Ordinal) || bn.StartsWith("UpperArm", StringComparison.Ordinal) || bn.StartsWith("Wrist", StringComparison.Ordinal) || bn.StartsWith("Scapula", StringComparison.Ordinal))
                                {
                                    if (bn.EndsWith("_L", StringComparison.Ordinal)) hasFL = true;
                                    if (bn.EndsWith("_R", StringComparison.Ordinal)) hasFR = true;
                                }
                                if (bn.StartsWith("Hind", StringComparison.Ordinal) || bn.StartsWith("Thigh", StringComparison.Ordinal) || bn.StartsWith("Shin", StringComparison.Ordinal) || bn.StartsWith("Hock", StringComparison.Ordinal) || bn.StartsWith("Hip", StringComparison.Ordinal))
                                {
                                    if (bn.EndsWith("_L", StringComparison.Ordinal)) hasHL = true;
                                    if (bn.EndsWith("_R", StringComparison.Ordinal)) hasHR = true;
                                }
                            }
                            Assert.IsFalse(hasFL && hasFR, $"{label} Body v{i} cross-forelimb leak.");
                            Assert.IsFalse(hasHL && hasHR, $"{label} Body v{i} cross-hindlimb leak.");
                            Assert.IsFalse((hasFL || hasFR) && (hasHL || hasHR), $"{label} Body v{i} fore-to-hind leak.");
                        }
                        else if (isClaws)
                        {
                            Assert.AreEqual(1, infs.Count, $"{label} Claws v{i} expected single bone binding.");
                            StringAssert.Contains("Dist_", infs[0].bname, $"{label} Claws v{i} must map to distal digit.");
                            clawDistalSeen.Add(infs[0].bname);
                        }
                    }
                }
                Assert.AreEqual(20, clawDistalSeen.Count, $"{label} expected all 20 distal claw bone bindings.");
            }
        }

        [Test]
        public void Variants_SampleAllNineSharedAnimations_WithValidSkinnedBoundsAndDeformation()
        {
            var clips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(RemanenciaCreatureModelLabBuilder.AnimationsFbxAssetPath))
            {
                if (sub is AnimationClip c && !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    clips[c.name] = c;
                }
            }
            Assert.AreEqual(RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips.Length, clips.Count);

            foreach (var (label, _, _, prefabPath) in Variants)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                GameObject inst = UnityEngine.Object.Instantiate(prefab);
                try
                {
                    Transform rigRoot = FindChildRecursive(inst.transform, "Root");
                    Transform[] allBones = rigRoot.GetComponentsInChildren<Transform>(true);
                    SkinnedMeshRenderer[] smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);

                    foreach (var (clipName, _, _) in RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips)
                    {
                        AnimationClip clip = clips[clipName];
                        inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                        clip.SampleAnimation(inst, 0f);
                        var p0 = new Vector3[allBones.Length];
                        for (int i = 0; i < allBones.Length; i++) p0[i] = allBones[i].position;

                        float maxMotion = 0f;
                        foreach (float frac in new[] { 0f, 0.25f, 0.50f, 0.75f, 1.00f })
                        {
                            clip.SampleAnimation(inst, frac * clip.length);
                            for (int i = 0; i < allBones.Length; i++)
                            {
                                maxMotion = Mathf.Max(maxMotion, Vector3.Distance(p0[i], allBones[i].position));
                            }

                            Bounds combined = new Bounds();
                            bool init = false;
                            foreach (SkinnedMeshRenderer smr in smrs)
                            {
                                Mesh baked = new Mesh();
                                try
                                {
                                    smr.BakeMesh(baked);
                                    Vector3[] verts = baked.vertices;
                                    Assert.Greater(verts.Length, 0);
                                    foreach (Vector3 lv in verts)
                                    {
                                        Assert.IsFalse(float.IsNaN(lv.x) || float.IsNaN(lv.y) || float.IsNaN(lv.z),
                                            $"{label} NaN vert in '{clipName}' at {frac:P0}.");
                                        Vector3 wp = smr.transform.TransformPoint(lv);
                                        if (!init) { combined = new Bounds(wp, Vector3.zero); init = true; }
                                        else combined.Encapsulate(wp);
                                    }
                                }
                                finally
                                {
                                    UnityEngine.Object.DestroyImmediate(baked);
                                }
                            }
                            Assert.IsTrue(combined.size.x > 0.12f && combined.size.y > 0.12f && combined.size.z > 0.25f,
                                $"{label} collapsed bounds in '{clipName}' at {frac:P0}: {combined.size}");
                        }

                        Assert.Greater(maxMotion, 0.003f, $"{label} negligible motion in '{clipName}'.");
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(inst);
                }
            }
        }

        [Test]
        public void IsolatedModelLab_DisplaysTrioSideBySide_AndRemainsExcludedFromBuild()
        {
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                Assert.IsFalse(string.Equals(s.path, RemanenciaCreatureModelLabBuilder.LabScenePath, StringComparison.OrdinalIgnoreCase),
                    "RemanenciaCreatureModelLab must remain excluded from EditorBuildSettings.");
            }

            Scene lab = EditorSceneManager.OpenScene(RemanenciaCreatureModelLabBuilder.LabScenePath, OpenSceneMode.Single);
            Assert.IsTrue(lab.IsValid());

            GameObject baseObj = GameObject.Find("Remanencia_BaseCreature_Prototype");
            GameObject maleObj = GameObject.Find("Remanencia_MaleCreature");
            GameObject femaleObj = GameObject.Find("Remanencia_FemaleCreature");
            Assert.IsNotNull(baseObj, "Base creature missing in ModelLab.");
            Assert.IsNotNull(maleObj, "Male variant missing in ModelLab.");
            Assert.IsNotNull(femaleObj, "Female variant missing in ModelLab.");

            Assert.Greater(Vector3.Distance(baseObj.transform.position, maleObj.transform.position), 0.30f);
            Assert.Greater(Vector3.Distance(baseObj.transform.position, femaleObj.transform.position), 0.30f);
            Assert.Greater(Vector3.Distance(maleObj.transform.position, femaleObj.transform.position), 0.60f);
        }
    }
}
