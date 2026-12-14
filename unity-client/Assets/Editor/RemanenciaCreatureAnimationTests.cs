using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace MyVirtualCommunity.Editor.Tests
{
    public class RemanenciaCreatureAnimationTests
    {
        private static Dictionary<string, AnimationClip> LoadExportedClips()
        {
            var dict = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(RemanenciaCreatureModelLabBuilder.AnimationsFbxAssetPath))
            {
                if (sub is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    Assert.IsFalse(dict.ContainsKey(clip.name), $"Duplicate AnimationClip name '{clip.name}' in animation FBX.");
                    dict[clip.name] = clip;
                }
            }
            return dict;
        }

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

        private static Dictionary<string, Transform> BuildTransformPathMap(Transform root)
        {
            var map = new Dictionary<string, Transform>(StringComparer.Ordinal)
            {
                { "", root }
            };
            void Walk(Transform tr, string prefix)
            {
                foreach (Transform ch in tr)
                {
                    string path = string.IsNullOrEmpty(prefix) ? ch.name : $"{prefix}/{ch.name}";
                    map[path] = ch;
                    Walk(ch, path);
                }
            }
            Walk(root, "");
            return map;
        }

        [Test]
        public void AnimationFbx_AssetIntegrity_GenericCopyAvatar_AndClipsMatchSpec()
        {
            // Base FBX must remain pure (no animation import)
            var baseImporter = AssetImporter.GetAtPath(RemanenciaCreatureModelLabBuilder.FbxAssetPath) as ModelImporter;
            Assert.IsNotNull(baseImporter, "Base FBX importer missing.");
            Assert.IsFalse(baseImporter.importAnimation, "Base model FBX must keep importAnimation disabled.");
            Assert.AreEqual(ModelImporterAnimationType.Generic, baseImporter.animationType);
            Assert.IsFalse(baseImporter.optimizeGameObjects);

            Avatar baseAvatar = RemanenciaCreatureModelLabBuilder.LoadBaseCreatureAvatar();
            Assert.IsNotNull(baseAvatar, "Base creature Avatar missing on base FBX.");

            GameObject animFbx = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.AnimationsFbxAssetPath);
            Assert.IsNotNull(animFbx, $"Missing animations FBX at '{RemanenciaCreatureModelLabBuilder.AnimationsFbxAssetPath}'.");

            var animImporter = AssetImporter.GetAtPath(RemanenciaCreatureModelLabBuilder.AnimationsFbxAssetPath) as ModelImporter;
            Assert.IsNotNull(animImporter, "Animations FBX importer missing.");
            Assert.IsTrue(animImporter.importAnimation, "Animations FBX must enable importAnimation.");
            Assert.AreEqual(ModelImporterAnimationType.Generic, animImporter.animationType);
            Assert.AreEqual(ModelImporterAvatarSetup.CopyFromOther, animImporter.avatarSetup);
            Assert.AreEqual(baseAvatar, animImporter.sourceAvatar, "Animations FBX must use the existing base creature Avatar.");
            Assert.IsFalse(animImporter.optimizeGameObjects);

            Dictionary<string, AnimationClip> clips = LoadExportedClips();
            Assert.AreEqual(RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips.Length, clips.Count,
                $"Expected {RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips.Length} clips, got {clips.Count}.");

            foreach (var (name, expectedLoop, expectedSec) in RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips)
            {
                Assert.IsTrue(clips.TryGetValue(name, out AnimationClip clip), $"Missing AnimationClip '{name}'.");
                Assert.AreEqual(expectedLoop, clip.isLooping, $"Clip '{name}' loop setting mismatch.");
                Assert.AreEqual(30f, clip.frameRate, 0.01f, $"Clip '{name}' expected 30 FPS.");
                Assert.AreEqual(expectedSec, clip.length, 0.08f, $"Clip '{name}' duration out of range.");
            }
        }

        [Test]
        public void AnimationFbx_SkeletonMatchesBase104DeformBones_AndBindingsResolveCleanly()
        {
            GameObject baseFbx = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.FbxAssetPath);
            GameObject animFbx = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.AnimationsFbxAssetPath);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.PrefabAssetPath);
            Assert.IsNotNull(baseFbx);
            Assert.IsNotNull(animFbx);
            Assert.IsNotNull(prefab);

            // Animations FBX must carry 0 meshes and 0 CTRL_/MCH_ bones
            Assert.AreEqual(0, animFbx.GetComponentsInChildren<MeshFilter>(true).Length, "Animations FBX must not duplicate meshes.");
            Assert.AreEqual(0, animFbx.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, "Animations FBX must not contain SkinnedMeshRenderers.");

            Transform animRoot = FindChildRecursive(animFbx.transform, "Root");
            Transform baseRoot = FindChildRecursive(baseFbx.transform, "Root");
            Assert.IsNotNull(animRoot, "Root bone missing in animation FBX.");
            Assert.IsNotNull(baseRoot, "Root bone missing in base FBX.");

            var animBones = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Transform t in animRoot.GetComponentsInChildren<Transform>(true))
            {
                Assert.IsFalse(t.name.StartsWith("CTRL_", StringComparison.OrdinalIgnoreCase), $"Control '{t.name}' leaked into animation FBX.");
                Assert.IsFalse(t.name.StartsWith("MCH_", StringComparison.OrdinalIgnoreCase), $"Helper '{t.name}' leaked into animation FBX.");
                animBones[t.name] = t == animRoot ? null : t.parent.name;
            }
            Assert.AreEqual(104, animBones.Count, $"Expected 104 deform bones in animation FBX, found {animBones.Count}.");

            foreach (Transform b in baseRoot.GetComponentsInChildren<Transform>(true))
            {
                Assert.IsTrue(animBones.ContainsKey(b.name), $"Base bone '{b.name}' missing from animation FBX.");
                string expectedParent = b == baseRoot ? null : b.parent.name;
                Assert.AreEqual(expectedParent, animBones[b.name], $"Parent mismatch for bone '{b.name}'.");
            }

            // Verify every animation curve binding resolves on the prototype prefab (with no Animator saved on prefab)
            Assert.IsNull(prefab.GetComponentInChildren<Animator>(true), "Prototype prefab must NOT contain an Animator.");
            Assert.IsNull(prefab.GetComponentInChildren<Animation>(true), "Prototype prefab must NOT contain a legacy Animation component.");
            Assert.IsNull(prefab.GetComponentInChildren<NavMeshAgent>(true), "Prototype prefab must NOT contain NavMeshAgent.");
            Assert.IsNull(prefab.GetComponentInChildren<Rigidbody>(true), "Prototype prefab must NOT contain Rigidbody.");

            Dictionary<string, Transform> prefabPaths = BuildTransformPathMap(prefab.transform);
            Dictionary<string, AnimationClip> clips = LoadExportedClips();

            foreach (var kv in clips)
            {
                EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(kv.Value);
                Assert.Greater(bindings.Length, 100, $"Clip '{kv.Key}' has unexpectedly few curves ({bindings.Length}).");
                foreach (EditorCurveBinding b in bindings)
                {
                    Assert.IsTrue(prefabPaths.ContainsKey(b.path), $"Binding path '{b.path}' in '{kv.Key}' failed to resolve on prefab.");
                    Assert.IsFalse(b.path.Contains("CTRL_") || b.path.Contains("MCH_"), $"Blender-only curve '{b.path}' leaked into '{kv.Key}'.");

                    AnimationCurve curve = AnimationUtility.GetEditorCurve(kv.Value, b);
                    Assert.IsNotNull(curve);
                    foreach (Keyframe kf in curve.keys)
                    {
                        Assert.IsFalse(float.IsNaN(kf.value) || float.IsInfinity(kf.value),
                            $"Non-finite keyframe value in '{kv.Key}' on '{b.path}.{b.propertyName}'.");
                    }
                }
            }
        }

        [Test]
        public void AnimationClips_LoopContinuity_RootMotion_AndSkinnedMeshSampling_AreValid()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.PrefabAssetPath);
            Assert.IsNotNull(prefab);

            Dictionary<string, AnimationClip> clips = LoadExportedClips();
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            instance.name = "AnimTestPreviewInstance";

            try
            {
                Transform instRoot = FindChildRecursive(instance.transform, "Root");
                Assert.IsNotNull(instRoot);
                List<string> boneNames = new List<string>();
                foreach (Transform t in instRoot.GetComponentsInChildren<Transform>(true))
                {
                    boneNames.Add(t.name);
                }
                Assert.AreEqual(104, boneNames.Count);

                Dictionary<string, Transform> byName = new Dictionary<string, Transform>(StringComparer.Ordinal);
                foreach (Transform t in instRoot.GetComponentsInChildren<Transform>(true))
                {
                    byName[t.name] = t;
                }

                Dictionary<string, (Vector3 pos, Quaternion rot)> CaptureBones()
                {
                    var d = new Dictionary<string, (Vector3, Quaternion)>(boneNames.Count);
                    foreach (string n in boneNames)
                    {
                        Transform t = byName[n];
                        d[n] = (t.position, t.rotation);
                    }
                    return d;
                }

                SkinnedMeshRenderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert.AreEqual(9, renderers.Length);

                float[] turnEndYaws = new float[2]; // [0]=Left, [1]=Right
                int turnIdx = 0;

                foreach (var (name, isLoop, _) in RemanenciaCreatureModelLabBuilder.ExpectedAnimationClips)
                {
                    AnimationClip clip = clips[name];

                    instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    clip.SampleAnimation(instance, 0f);
                    var poseStart = CaptureBones();
                    // Choose a horizontal axis perpendicular to world Up so SignedAngle is well-defined regardless of bone roll
                    Vector3 localRefAxis = Vector3.ProjectOnPlane(instRoot.forward, Vector3.up).sqrMagnitude > 0.25f
                        ? Vector3.forward
                        : Vector3.right;
                    Vector3 fwd0 = Vector3.ProjectOnPlane(instRoot.TransformDirection(localRefAxis), Vector3.up).normalized;

                    float maxMotion = 0f;
                    float maxRootTrans = 0f;
                    float maxYaw = 0f;

                    float[] samples = { 0f, 0.25f, 0.50f, 0.75f, 1.00f };
                    foreach (float frac in samples)
                    {
                        clip.SampleAnimation(instance, frac * clip.length);
                        var poseCur = CaptureBones();

                        maxRootTrans = Mathf.Max(maxRootTrans, instRoot.localPosition.magnitude);
                        Vector3 fwdCur = Vector3.ProjectOnPlane(instRoot.TransformDirection(localRefAxis), Vector3.up).normalized;
                        float yaw = Mathf.Abs(Vector3.SignedAngle(fwd0, fwdCur, Vector3.up));
                        maxYaw = Mathf.Max(maxYaw, yaw);

                        foreach (string bn in boneNames)
                        {
                            maxMotion = Mathf.Max(maxMotion, Vector3.Distance(poseStart[bn].pos, poseCur[bn].pos));
                        }

                        // Bake every SkinnedMeshRenderer at sampled frame to ensure finite non-collapsed bounds
                        Bounds total = new Bounds();
                        bool init = false;
                        foreach (SkinnedMeshRenderer smr in renderers)
                        {
                            Mesh tmp = new Mesh();
                            try
                            {
                                smr.BakeMesh(tmp);
                                Vector3[] verts = tmp.vertices;
                                Assert.Greater(verts.Length, 0);
                                foreach (Vector3 v in verts)
                                {
                                    Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z),
                                        $"NaN vertex during BakeMesh of '{name}' at {frac:P0}.");
                                    Vector3 wp = smr.transform.TransformPoint(v);
                                    if (!init) { total = new Bounds(wp, Vector3.zero); init = true; }
                                    else total.Encapsulate(wp);
                                }
                            }
                            finally
                            {
                                UnityEngine.Object.DestroyImmediate(tmp);
                            }
                        }
                        Assert.IsTrue(total.size.x > 0.10f && total.size.y > 0.10f && total.size.z > 0.20f,
                            $"Collapsed bounds in '{name}' at {frac:P0}: {total.size}");
                    }

                    Assert.Greater(maxMotion, 0.003f, $"Clip '{name}' produced negligible bone motion ({maxMotion:F4} m).");
                    Assert.Less(maxRootTrans, 0.002f, $"Unexpected Root translation in '{name}': {maxRootTrans:F4} m.");

                    if (isLoop)
                    {
                        clip.SampleAnimation(instance, clip.length);
                        var poseEnd = CaptureBones();
                        float loopPosErr = 0f;
                        float loopAngErr = 0f;
                        foreach (string bn in boneNames)
                        {
                            loopPosErr = Mathf.Max(loopPosErr, Vector3.Distance(poseStart[bn].pos, poseEnd[bn].pos));
                            loopAngErr = Mathf.Max(loopAngErr, Quaternion.Angle(poseStart[bn].rot, poseEnd[bn].rot));
                        }
                        Assert.Less(loopPosErr, 0.002f, $"Loop pos mismatch in '{name}': {loopPosErr * 1000f:F2} mm.");
                        Assert.Less(loopAngErr, 1.0f, $"Loop rot mismatch in '{name}': {loopAngErr:F2} deg.");
                        Assert.Less(maxYaw, 1.5f, $"Unexpected Root yaw inside loop '{name}': {maxYaw:F2} deg.");
                    }
                    else if (name.StartsWith("RC_Turn_", StringComparison.Ordinal))
                    {
                        clip.SampleAnimation(instance, clip.length);
                        Vector3 fwdEnd = Vector3.ProjectOnPlane(instRoot.TransformDirection(localRefAxis), Vector3.up).normalized;
                        float signedYaw = Vector3.SignedAngle(fwd0, fwdEnd, Vector3.up);
                        Assert.AreEqual(90f, Mathf.Abs(signedYaw), 3.0f, $"Turn '{name}' expected ~90 deg yaw, got {signedYaw:F2} deg.");
                        turnEndYaws[turnIdx++] = signedYaw;
                    }
                }

                // Ensure Left vs Right turns rotate in opposite directions
                Assert.Less(turnEndYaws[0] * turnEndYaws[1], 0f,
                    $"Turn Left ({turnEndYaws[0]:F1} deg) and Turn Right ({turnEndYaws[1]:F1} deg) must rotate oppositely.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }
    }
}
